using Microsoft.Extensions.DependencyInjection;
using MyVocaList.Contracts.DTOs;
using MyVocaList.UI.Services;

namespace MyVocaList.Tests.Unit.Services;

/// <summary>REQ-MSRC-11: a YouTube link shared into the app opens the Song form (edit mode when the video is stored, else add mode).</summary>
public class SharedLinkInboxTests
{
    private const string Link = "https://youtu.be/dQw4w9WgXcQ";

    private readonly Mock<ISharedVideoService> _sharedVideo = new();
    private readonly Mock<INavigationService> _navigation = new();

    /// <summary>Test seam: no Shell, no main thread; readiness is scripted.</summary>
    private sealed class TestInbox(
        IServiceScopeFactory scopes, INavigationService navigation, ILogger<SharedLinkInbox> logger, Func<bool> ready)
        : SharedLinkInbox(scopes, navigation, logger)
    {
        protected override bool IsNavigationReady => ready();
        protected override TimeSpan ReadyPollInterval => TimeSpan.FromMilliseconds(1);
        protected override Task RunOnMainThreadAsync(Func<Task> action) => action();
    }

    private TestInbox CreateSut(Func<bool>? ready = null)
    {
        var services = new ServiceCollection();
        services.AddScoped(_ => _sharedVideo.Object);
        var provider = services.BuildServiceProvider();
        return new TestInbox(
            provider.GetRequiredService<IServiceScopeFactory>(), _navigation.Object,
            new Mock<ILogger<SharedLinkInbox>>().Object, ready ?? (() => true));
    }

    private void Resolves(int? songId)
        => _sharedVideo.Setup(s => s.ResolveTargetAsync(Link, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SharedVideoTarget("dQw4w9WgXcQ", songId));

    // [AC] REQ-MSRC-11: a video no stored song holds opens the add form, and the link waits for the form to take it
    [Fact]
    public async Task Receive_UnknownVideo_OpensAddFormAndKeepsLinkPending()
    {
        Resolves(null);
        var sut = CreateSut();

        sut.Receive(Link);
        await sut.RoutingTask;

        _navigation.Verify(n => n.GoToAsync("song-form"), Times.Once);
        Assert.Equal(Link, sut.TakePending());
    }

    // [AC] REQ-MSRC-11: a video a stored song holds opens that song's edit form, and nothing stays pending
    [Fact]
    public async Task Receive_StoredVideo_OpensEditFormAndClearsPending()
    {
        Resolves(42);
        var sut = CreateSut();

        sut.Receive(Link);
        await sut.RoutingTask;

        _navigation.Verify(n => n.GoToAsync("song-form?songId=42"), Times.Once);
        Assert.Null(sut.TakePending());
    }

    // [AC] REQ-MSRC-29: a stored song with the same title and artist opens in edit mode and the link stays pending
    [Fact]
    public async Task Receive_SameTitleAndArtistSong_OpensEditFormAndKeepsLinkPending()
    {
        _sharedVideo.Setup(s => s.ResolveTargetAsync(Link, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SharedVideoTarget("dQw4w9WgXcQ", 42, LinkAttached: false));
        var sut = CreateSut();

        sut.Receive(Link);
        await sut.RoutingTask;

        _navigation.Verify(n => n.GoToAsync("song-form?songId=42"), Times.Once);
        Assert.Equal(Link, sut.TakePending());
    }

    // [AC] REQ-MSRC-11: shared text with no YouTube link opens nothing
    [Fact]
    public async Task Receive_NotAYouTubeLink_DoesNotNavigate()
    {
        _sharedVideo.Setup(s => s.ResolveTargetAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((SharedVideoTarget?)null);
        var sut = CreateSut();

        sut.Receive("hello");
        await sut.RoutingTask;

        _navigation.Verify(n => n.GoToAsync(It.IsAny<string>()), Times.Never);
        Assert.Null(sut.TakePending());
    }

    private sealed class FakeForm(int? songId, bool dirty, bool leave = true) : ISharedLinkForm
    {
        public int? SongId { get; } = songId;
        public bool HasUnsavedChanges { get; } = dirty;
        public int Asked { get; private set; }
        public Task<bool> ConfirmLeaveAsync() { Asked++; return Task.FromResult(leave); }
        public int Resets { get; private set; }
        public Action? OnReset { get; set; }
        public void ResetForm() { Resets++; OnReset?.Invoke(); }
    }

    private async Task<(TestInbox sut, int[] raised)> ReceiveWithFormAsync(FakeForm form, int? target)
    {
        Resolves(target);
        var sut = CreateSut();
        var raised = new int[1];
        sut.LinkReceived += (_, _) => raised[0]++;
        sut.RegisterOpenForm(form);
        sut.Receive(Link);
        await sut.RoutingTask;
        return (sut, raised);
    }

    // [AC] REQ-MSRC-20: an add form with no user input takes the link when no stored song holds the video
    [Fact]
    public async Task Receive_UntouchedAddFormAndUnknownVideo_HandsLinkToForm()
    {
        var (sut, raised) = await ReceiveWithFormAsync(new FakeForm(null, dirty: false), target: null);

        Assert.Equal(1, raised[0]);
        _navigation.Verify(n => n.GoToAsync(It.IsAny<string>()), Times.Never);
        Assert.Equal(Link, sut.TakePending());
    }

    // [AC] REQ-MSRC-22: BUG-101 regression: an unedited edit form replaced by a non-matching share is reset and the link is delivered
    [Fact]
    public async Task Receive_UneditedEditFormAndOtherTarget_ResetsFormAndDeliversLink()
    {
        var form = new FakeForm(7, dirty: false);
        var order = new List<string>();
        form.OnReset = () => order.Add("reset");
        _navigation.Setup(n => n.GoToAsync(It.IsAny<string>())).Callback<string>(_ => order.Add("navigate")).Returns(Task.CompletedTask);

        var (_, raised) = await ReceiveWithFormAsync(form, target: null);

        Assert.Equal(0, form.Asked);
        Assert.Equal(["reset", "navigate"], order);
        Assert.Equal(1, raised[0]);
        _navigation.Verify(n => n.GoToAsync("../song-form"), Times.Once);
    }

    // [AC] REQ-MSRC-22: BUG-101 regression: delivery does not depend on the form still being registered after the navigation
    [Fact]
    public async Task Receive_ReplacedFormUnregistersDuringNavigation_StillDeliversLink()
    {
        var form = new FakeForm(7, dirty: false);
        Resolves(null);
        var sut = CreateSut();
        var raised = 0;
        sut.LinkReceived += (_, _) => raised++;
        sut.RegisterOpenForm(form);
        _navigation.Setup(n => n.GoToAsync(It.IsAny<string>())).Callback<string>(_ => sut.UnregisterOpenForm(form)).Returns(Task.CompletedTask);

        sut.Receive(Link);
        await sut.RoutingTask;

        Assert.Equal(1, raised);
    }

    // [AC] REQ-MSRC-20: the matching edit form takes the link itself, without a reset or a navigation
    [Fact]
    public async Task Receive_EditFormOfMatchingSong_HandsLinkToFormWithoutNavigatingOrReset()
    {
        var form = new FakeForm(42, dirty: false);

        var (sut, raised) = await ReceiveWithFormAsync(form, target: 42);

        Assert.Equal(1, raised[0]);
        _navigation.Verify(n => n.GoToAsync(It.IsAny<string>()), Times.Never);
        Assert.Equal(0, form.Resets);
        Assert.Equal(Link, sut.TakePending());
    }

    // [AC] REQ-MSRC-21: a form that is not the target of the video is replaced by the matching song's edit form; BUG-101: the replaced form is reset and notified
    [Theory]
    [InlineData(7)]
    [InlineData(null)]
    public async Task Receive_OtherFormOrAddForm_NavigatesToMatchingSongAndGivesFormNoLink(int? formSongId)
    {
        var (sut, raised) = await ReceiveWithFormAsync(new FakeForm(formSongId, dirty: false), target: 42);

        Assert.Equal(1, raised[0]);   // BUG-101 regression: the replaced form is reset and notified; the pending link (if any) is for the new page
        _navigation.Verify(n => n.GoToAsync("../song-form?songId=42"), Times.Once);
        Assert.Null(sut.TakePending());
    }

    // [AC] REQ-MSRC-22: keep editing: the app stays, the link is dropped, the form is never reset; an add form with input asks the same way
    [Theory]
    [InlineData(7, 42)]
    [InlineData(null, null)]
    public async Task Receive_UnsavedChangesAndKeepEditing_StaysDropsLinkAndNeverResetsForm(int? formSongId, int? target)
    {
        var form = new FakeForm(formSongId, dirty: true, leave: false);

        var (sut, raised) = await ReceiveWithFormAsync(form, target);

        Assert.Equal(1, form.Asked);
        Assert.Equal(0, raised[0]);
        Assert.Equal(0, form.Resets);
        _navigation.Verify(n => n.GoToAsync(It.IsAny<string>()), Times.Never);
        Assert.Null(sut.TakePending());
    }

    // [AC] REQ-MSRC-22: BUG-101: leave clears the form before the app navigates, so the form never shows its old data; the link is raised only after the navigation
    [Fact]
    public async Task Receive_UnsavedChangesAndLeave_ResetsFormThenNavigatesAndRaisesLinkAfterward()
    {
        var form = new FakeForm(7, dirty: true, leave: true);
        var order = new List<string>();
        form.OnReset = () => order.Add("reset");
        var raised = new int[1];
        var raisedAtNavigation = -1;
        Resolves(42);
        var sut = CreateSut();
        sut.LinkReceived += (_, _) => raised[0]++;
        sut.RegisterOpenForm(form);
        _navigation.Setup(n => n.GoToAsync(It.IsAny<string>()))
            .Callback<string>(_ => { order.Add("navigate"); raisedAtNavigation = raised[0]; })
            .Returns(Task.CompletedTask);

        sut.Receive(Link);
        await sut.RoutingTask;

        Assert.Equal(1, form.Asked);
        Assert.Equal(["reset", "navigate"], order);
        Assert.Equal(0, raisedAtNavigation);
        Assert.Equal(1, raised[0]);
        _navigation.Verify(n => n.GoToAsync("../song-form?songId=42"), Times.Once);
    }

    // [AC] REQ-MSRC-23: a form that closed no longer counts as open (leaving a form for About)
    [Fact]
    public async Task Receive_FormUnregistered_NavigatesWithoutDotDot()
    {
        Resolves(42);
        var sut = CreateSut();
        var form = new FakeForm(42, dirty: false);
        sut.RegisterOpenForm(form);
        sut.UnregisterOpenForm(form);

        sut.Receive(Link);
        await sut.RoutingTask;

        _navigation.Verify(n => n.GoToAsync("song-form?songId=42"), Times.Once);
    }

    // [AC] REQ-MSRC-11: a share that starts the app waits for the Shell before it navigates
    [Fact]
    public async Task Receive_ShellNotReadyYet_WaitsThenNavigates()
    {
        Resolves(null);
        var polls = 0;
        var sut = CreateSut(ready: () => ++polls > 3);

        sut.Receive(Link);
        await sut.RoutingTask;

        Assert.True(polls > 3);
        _navigation.Verify(n => n.GoToAsync("song-form"), Times.Once);
    }
}
