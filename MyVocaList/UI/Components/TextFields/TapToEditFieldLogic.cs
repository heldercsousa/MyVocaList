namespace MyVocaList.UI.Components.TextFields;

/// <summary>
/// Pure decision rules for <c>TapToEditField</c> (design.md § 2.5 of the form-pictures change).
/// No component-library or MAUI types are referenced here, so every rule is unit-tested.
/// </summary>
internal static class TapToEditFieldLogic
{
    /// <summary>
    /// The text state (REQ-PIC-23) shows WHILE the value is not blank, the field is not being edited, the inner
    /// editor does not hold focus and the field shows no error; otherwise the editor state shows (REQ-PIC-24).
    /// A focused editor always keeps the editor state: focus can arrive before the wrapper subscribed to it
    /// (so <paramref name="isEditing"/> was never set), and the first typed character must not hide the editor.
    /// </summary>
    public static bool ShowsText(string? text, bool isEditing, bool hasError, bool isEditorFocused = false)
        => !isEditing && !hasError && !isEditorFocused && !string.IsNullOrWhiteSpace(text);

    /// <summary>
    /// A tap on the text releases the picked state of the wrapped field when the wrapper is set to
    /// release it and the field is locked (REQ-PIC-26, REQ-PIC-30). The text is kept.
    /// </summary>
    public static bool ShouldReleasePick(bool releasesPickOnEdit, bool isLocked)
        => releasesPickOnEdit && isLocked;

    /// <summary>
    /// After a blur, the editor state ends only when the inner editor does not hold
    /// focus and the suggestions menu is closed (REQ-PIC-25). An open menu keeps the
    /// state: typing the first character opens it and may blur the editor, which must not switch to the text state.
    /// </summary>
    public static bool ShouldEndEditingAfterBlur(bool isEditorFocused, bool isDropDownOpen)
        => !isEditorFocused && !isDropDownOpen;
}
