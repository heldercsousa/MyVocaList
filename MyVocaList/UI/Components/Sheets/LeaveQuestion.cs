namespace MyVocaList.UI.Components.Sheets;

/// <summary>The texts of one question shown by <c>UnsavedChangesSheet</c>.</summary>
public sealed record LeaveQuestion(string Title, string Message, string DiscardText, string KeepText)
{
    /// <summary>REQ-GUARD-04: the question asked by back and Cancel on a changed form.</summary>
    public static LeaveQuestion DiscardChanges { get; } =
        new("Discard changes?", "Your changes on this page are not saved.", "Discard", "Keep editing");
}
