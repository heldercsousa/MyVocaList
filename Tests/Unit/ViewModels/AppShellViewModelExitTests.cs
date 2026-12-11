using Moq;
using MyVocaList.Navigation;
using MyVocaList.UI.Services;
using MyVocaList.UI.ViewModels;

namespace MyVocaList.Tests.Unit.ViewModels;

public class AppShellViewModelExitTests
{
    private readonly Mock<INavigationService> _navigation = new();
    private readonly List<string> _calls = [];
    private readonly AppShellViewModel _sut;

    public AppShellViewModelExitTests()
    {
        _navigation.Setup(n => n.GetChangedForms()).Returns([]);
        _navigation.Setup(n => n.PopToRootAsync())
            .Callback(() => _calls.Add("root"))
            .Returns(Task.CompletedTask);

        _sut = new AppShellViewModel(
            _navigation.Object,
            Mock.Of<IWhatsNewService>(),
            Mock.Of<IVersionCheckService>());
        _sut.ExitRequested += () => _calls.Add("exit");
    }

    // [AC] REQ-GUARD-08: with no changed form, Exit does not ask
    [Fact]
    public async Task Exit_NoChangedForm_ExitsDirectly()
    {
        await _sut.NavigateCommand.ExecuteAsync(Routes.Exit);

        Assert.Equal(["root", "exit"], _calls);
        _navigation.Verify(n => n.PopToAsync(It.IsAny<IUnsavedChangesForm>()), Times.Never);
    }

    // [AC] REQ-GUARD-08: Exit brings the changed form to the top and asks before leaving it
    [Fact]
    public async Task Exit_ChangedForm_BringsItToTopThenAsks()
    {
        var form = Form("form", leave: true);
        ChangedForms(form);

        await _sut.NavigateCommand.ExecuteAsync(Routes.Exit);

        Assert.Equal(["top form", "ask form", "root", "exit"], _calls);
    }

    // [AC] REQ-GUARD-08: "Keep editing" stays on that form
    [Fact]
    public async Task Exit_KeepEditing_StaysOnForm()
    {
        ChangedForms(Form("form", leave: false));

        await _sut.NavigateCommand.ExecuteAsync(Routes.Exit);

        Assert.Equal(["top form", "ask form"], _calls);
    }

    // [AC] REQ-GUARD-08: every changed form in the stack is asked about, topmost first
    [Fact]
    public async Task Exit_TwoChangedForms_AsksEachAndStopsAtKeepEditing()
    {
        ChangedForms(Form("upper", leave: true), Form("lower", leave: false));

        await _sut.NavigateCommand.ExecuteAsync(Routes.Exit);

        Assert.Equal(["top upper", "ask upper", "top lower", "ask lower"], _calls);
    }

    // [AC] REQ-GUARD-08: only Exit asks; other flyout destinations open on top of the form
    [Fact]
    public async Task OtherDestination_ChangedForm_DoesNotAsk()
    {
        ChangedForms(Form("form", leave: false));

        await _sut.NavigateCommand.ExecuteAsync(Routes.About);

        Assert.Empty(_calls);
        _navigation.Verify(n => n.PushAsync(Routes.About), Times.Once);
        _navigation.Verify(n => n.CloseFlyout(), Times.Once);
    }

    private void ChangedForms(params IUnsavedChangesForm[] forms)
    {
        _navigation.Setup(n => n.GetChangedForms()).Returns(forms);
        foreach (var form in forms)
        {
            _navigation.Setup(n => n.PopToAsync(form))
                .Callback(() => _calls.Add($"top {form}"))
                .Returns(Task.CompletedTask);
        }
    }

    private IUnsavedChangesForm Form(string name, bool leave)
    {
        var form = new Mock<IUnsavedChangesForm>();
        form.Setup(f => f.ToString()).Returns(name);
        form.Setup(f => f.ConfirmLeaveAsync())
            .Callback(() => _calls.Add($"ask {name}"))
            .ReturnsAsync(leave);
        return form.Object;
    }
}
