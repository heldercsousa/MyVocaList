using MyVocaList.UI.Components.TextFields;

namespace MyVocaList.Tests.Unit.Components;

public class TapToEditFieldLogicTests
{
    // [AC] REQ-PIC-23: a non-blank value, not being edited and with no error, shows as text;
    // REQ-PIC-24: a blank value shows the input box; a field being edited, in error, or whose editor holds focus shows the input box, whatever the text.
    [Theory]
    [InlineData("Bohemian Rhapsody", false, false, false, true)]
    [InlineData(" Queen ", false, false, false, true)]
    [InlineData("x", false, false, false, true)]
    [InlineData(null, false, false, false, false)]
    [InlineData("", false, false, false, false)]
    [InlineData("   ", false, false, false, false)]
    [InlineData("\t\n", false, false, false, false)]
    [InlineData("Bohemian Rhapsody", true, false, false, false)]
    [InlineData("Bohemian Rhapsody", false, true, false, false)]
    [InlineData(null, true, true, false, false)]
    [InlineData("", true, false, false, false)]
    [InlineData("", false, true, false, false)]
    [InlineData("Queen", true, true, false, false)]
    [InlineData("   ", true, true, false, false)]
    [InlineData("d", false, false, true, false)]
    public void ShowsText_OnlyForNonBlankIdleValueWithoutErrorOrFocus(
        string? text, bool isEditing, bool hasError, bool isEditorFocused, bool expected)
    {
        var showsText = TapToEditFieldLogic.ShowsText(text, isEditing, hasError, isEditorFocused);

        Assert.Equal(expected, showsText);
    }

    // [AC] REQ-PIC-26: a tap on a picked value releases the picked state only when release is on and the field is locked;
    // REQ-PIC-30: with release turned off, or with no picked value, a tap leaves the lock as it is.
    [Theory]
    [InlineData(true, true, true)]
    [InlineData(false, true, false)]
    [InlineData(true, false, false)]
    [InlineData(false, false, false)]
    public void ShouldReleasePick_ReleasesOnlyWhenEnabledAndLocked(bool releasesPickOnEdit, bool isLocked, bool expected)
    {
        var release = TapToEditFieldLogic.ShouldReleasePick(releasesPickOnEdit, isLocked);

        Assert.Equal(expected, release);
    }

    // [AC] REQ-PIC-25: a blur ends the editor state only when the inner editor has not taken focus back
    // and the suggestions menu is not open (the menu steals focus while the user types the first character).
    [Theory]
    [InlineData(false, false, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, true, false)]
    public void ShouldEndEditingAfterBlur_ReturnsTrueOnlyWhenEditorUnfocusedAndMenuClosed(
        bool isEditorFocused, bool isDropDownOpen, bool expected)
    {
        var endEditing = TapToEditFieldLogic.ShouldEndEditingAfterBlur(isEditorFocused, isDropDownOpen);

        Assert.Equal(expected, endEditing);
    }
}
