using MyVocaList.UI.Components.TextFields;

namespace MyVocaList.Tests.Unit.Components;

public class AutocompleteFieldLayoutRulesTests
{
    // [AC] REQ-PIC-25: a pick raises both triggers (blur and menu close); editing ends once.
    [Fact]
    public void EditingSession_TwoTriggersAfterFocus_EndsOnce()
    {
        var session = new AutocompleteEditingSession();
        session.Start();

        Assert.True(session.TryEnd(isEditorFocused: false, isDropDownOpen: false));
        Assert.False(session.TryEnd(isEditorFocused: false, isDropDownOpen: false));
    }

    // [AC] REQ-PIC-25: the editor is still in use while focused or while its menu is open; a field never
    // edited (X on a locked field, menu closed in code) ends nothing.
    [Theory]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    [InlineData(false, false, false)]
    public void EditingSession_NotEndedWhileInUseOrNeverStarted(bool isEditorFocused, bool isDropDownOpen, bool started)
    {
        var session = new AutocompleteEditingSession();
        if (started)
        {
            session.Start();
        }

        Assert.False(session.TryEnd(isEditorFocused, isDropDownOpen));
        if (started)
        {
            Assert.True(session.TryEnd(isEditorFocused: false, isDropDownOpen: false));
        }
    }
}
