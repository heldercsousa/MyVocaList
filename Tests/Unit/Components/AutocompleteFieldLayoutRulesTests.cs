using MyVocaList.UI.Components.TextFields;

namespace MyVocaList.Tests.Unit.Components;

public class AutocompleteFieldLayoutRulesTests
{
    // F2 design, row 1 (no REQ id exists for it): menu rows share one height that fits two text lines.
    [Theory]
    [InlineData(1.0, 72)]
    [InlineData(1.3, 72)]
    [InlineData(2.0, 96)]
    public void DropDownRowHeight_FollowsFontScale(double fontScale, double expected) =>
        Assert.Equal(expected, AutocompleteFieldLogic.DropDownRowHeight(fontScale));

    // [AC] REQ-PIC-25: a pick raises both triggers (blur and menu close); editing ends once.
    [Fact]
    public void EditingSession_TwoTriggersAfterFocus_EndsOnce()
    {
        var session = new AutocompleteEditingSession();
        session.Start();

        Assert.True(session.TryEnd(isEditorFocused: false, isDropDownOpen: false));
        Assert.False(session.TryEnd(isEditorFocused: false, isDropDownOpen: false));
    }

    // [AC] REQ-PIC-25: the editor is still in use while focused or while its menu is open.
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void EditingSession_StillInUse_DoesNotEndUntilSettled(bool isEditorFocused, bool isDropDownOpen)
    {
        var session = new AutocompleteEditingSession();
        session.Start();

        Assert.False(session.TryEnd(isEditorFocused, isDropDownOpen));
        Assert.True(session.TryEnd(isEditorFocused: false, isDropDownOpen: false));
    }

    // [AC] REQ-PIC-25: a field that was never edited (X on a locked field, menu closed in code) ends nothing.
    [Fact]
    public void EditingSession_NeverStarted_DoesNotEnd() =>
        Assert.False(new AutocompleteEditingSession().TryEnd(isEditorFocused: false, isDropDownOpen: false));
}
