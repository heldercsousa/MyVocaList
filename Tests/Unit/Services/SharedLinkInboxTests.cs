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

    // [AC] REQ-MSRC-20: the edit form of the matching song takes the link itself
    [Fact]
    public async Task Receive_EditFormOfMatchingSong_HandsLinkToFormWithoutNavigating()
    {
        var (sut, raised) = await ReceiveWithFormAsync(new FakeForm(42, dirty: false), target: 42);

        Assert.Equal(1, raised[0]);
        _navigation.Verify(n => n.GoToAsync(It.IsAny<string>()), Times.Never);
        Assert.Equal(Link, sut.TakePending());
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

    // [AC] REQ-MSRC-21: an edit form of another song does not get the link; the app opens the matching song instead
    [Fact]
    public async Task Receive_EditFormOfOtherSong_NavigatesToMatchingSongAndGivesFormNoLink()
    {
        var (sut, raised) = await ReceiveWithFormAsync(new FakeForm(7, dirty: false), target: 42);

        Assert.Equal(1, raised[0]);   // BUG-101 regression: the replaced form is reset and notified; the pending link (if any) is for the new page
        _navigation.Verify(n => n.GoToAsync("../song-form?songId=42"), Times.Once);
        Assert.Null(sut.TakePending());
    }

    // [AC] REQ-MSRC-21: an edit form is not the target of an unknown video; a new add form opens with the link pending
    [Fact]
    public async Task Receive_EditFormAndUnknownVideo_NavigatesToNewAddFormWithLinkPending()
    {
        var (sut, raised) = await ReceiveWithFormAsync(new FakeForm(7, dirty: false), target: null);

        Assert.Equal(1, raised[0]);   // BUG-101 regression: the replaced form is reset and notified; the pending link (if any) is for the new page
        _navigation.Verify(n => n.GoToAsync("../song-form"), Times.Once);
        Assert.Equal(Link, sut.TakePending());
    }

    // [AC] REQ-MSRC-21: an add form is not the target of a video a stored song holds; that song's edit form opens
    [Fact]
    public async Task Receive_AddFormAndStoredVideo_NavigatesToMatchingSong()
    {
        var (sut, raised) = await ReceiveWithFormAsync(new FakeForm(null, dirty: false), target: 42);

        Assert.Equal(1, raised[0]);   // BUG-101 regression: the replaced form is reset and notified; the pending link (if any) is for the new page
        _navigation.Verify(n => n.GoToAsync("../song-form?songId=42"), Times.Once);
        Assert.Null(sut.TakePending());
    }

    // [AC] REQ-MSRC-20: an add form that already holds user input is not the target; the user is asked first
    [Fact]
    public async Task Receive_AddFormWithInputAndUnknownVideo_AsksBeforeLeaving()
    {
        var form = new FakeForm(null, dirty: true, leave: false);

        var (_, raised) = await ReceiveWithFormAsync(form, target: null);

        Assert.Equal(0, raised[0]);
        Assert.Equal(1, form.Asked);
    }

    // [AC] REQ-MSRC-22: keep editing: the app stays, the link is dropped, the form gets nothing
    [Fact]
    public async Task Receive_UnsavedChangesAndKeepEditing_StaysAndDropsLink()
    {
        var form = new FakeForm(7, dirty: true, leave: false);

        var (sut, raised) = await ReceiveWithFormAsync(form, target: 42);

        Assert.Equal(1, form.Asked);
        Assert.Equal(0, raised[0]);
        _navigation.Verify(n => n.GoToAsync(It.IsAny<string>()), Times.Never);
        Assert.Null(sut.TakePending());
    }

    // [AC] REQ-MSRC-22: leave: the changes are discarded and the app navigates to the target
    [Fact]
    public async Task Receive_UnsavedChangesAndLeave_NavigatesToTarget()
    {
        var form = new FakeForm(7, dirty: true, leave: true);

        var (_, raised) = await ReceiveWithFormAsync(form, target: 42);

        Assert.Equal(1, form.Asked);
        Assert.Equal(1, raised[0]);   // BUG-101: the reset form that stays open takes the pending link after the navigation
        _navigation.Verify(n => n.GoToAsync("../song-form?songId=42"), Times.Once);
    }

    // [AC] REQ-MSRC-22: BUG-101: after Leave the form that is left is cleared before the app navigates, so it never shows its old data
    [Fact]
    public async Task Receive_UnsavedChangesAndLeave_ResetsFormBeforeNavigating()
    {
        var form = new FakeForm(7, dirty: true, leave: true);
        var order = new List<string>();
        form.OnReset = () => order.Add("reset");
        _navigation.Setup(n => n.GoToAsync(It.IsAny<string>())).Callback<string>(_ => order.Add("navigate")).Returns(Task.CompletedTask);

        await ReceiveWithFormAsync(form, target: 42);

        Assert.Equal(["reset", "navigate"], order);
    }

    // [AC] REQ-MSRC-22: BUG-101: keep editing leaves the form untouched
    [Fact]
    public async Task Receive_UnsavedChangesAndKeepEditing_DoesNotResetForm()
    {
        var form = new FakeForm(7, dirty: true, leave: false);

        await ReceiveWithFormAsync(form, target: 42);

        Assert.Equal(0, form.Resets);
    }

    // [AC] REQ-MSRC-22: BUG-101: when the same form instance stays open after the navigation, it takes the pending link itself
    [Fact]
    public async Task Receive_LeaveAndSameFormStaysOpen_RaisesLinkReceivedAfterNavigation()
    {
        var form = new FakeForm(null, dirty: true, leave: true);
        var raisedAtNavigation = -1;
        int[] raised = null!;
        _navigation.Setup(n => n.GoToAsync(It.IsAny<string>())).Callback<string>(_ => raisedAtNavigation = raised[0]).Returns(Task.CompletedTask);
        Resolves(null);
        var sut = CreateSut();
        raised = new int[1];
        sut.LinkReceived += (_, _) => raised[0]++;
        sut.RegisterOpenForm(form);
        sut.Receive(Link);
        await sut.RoutingTask;

        Assert.Equal(0, raisedAtNavigation);
        Assert.Equal(1, raised[0]);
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

    // [AC] REQ-MSRC-20: the matching-target form still takes the link without a reset or navigation
    [Fact]
    public async Task Receive_MatchingEditForm_DoesNotReset()
    {
        var form = new FakeForm(42, dirty: false);

        await ReceiveWithFormAsync(form, target: 42);

        Assert.Equal(0, form.Resets);
    }

    // [AC] REQ-MSRC-22: a form with nothing unsaved is left without asking
    [Fact]
    public async Task Receive_NoUnsavedChanges_DoesNotAsk()
    {
        var form = new FakeForm(7, dirty: false);

        await ReceiveWithFormAsync(form, target: 42);

        Assert.Equal(0, form.Asked);
    }

    // [AC] REQ-MSRC-23: with no song form open (Songs list, About, any other page) the share navigates to the target
    [Theory]
    [InlineData(null, "song-form")]
    [InlineData(42, "song-form?songId=42")]
    public async Task Receive_NoSongFormOpen_NavigatesLikeFromSongsList(int? target, string route)
    {
        Resolves(target);
        var sut = CreateSut();

        sut.Receive(Link);
        await sut.RoutingTask;

        _navigation.Verify(n => n.GoToAsync(route), Times.Once);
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

    // [AC] REQ-MSRC-11: blank text is ignored
    [Fact]
    public async Task Receive_BlankText_Ignored()
    {
        var sut = CreateSut();

        sut.Receive("  ");
        await sut.RoutingTask;

        _navigation.Verify(n => n.GoToAsync(It.IsAny<string>()), Times.Never);
        Assert.Null(sut.TakePending());
    }
}
