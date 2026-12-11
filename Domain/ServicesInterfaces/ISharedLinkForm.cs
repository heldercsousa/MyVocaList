namespace MyVocaList.Domain.ServicesInterfaces;

/// <summary>
/// The song form that is open, as the shared-link inbox sees it (REQ-MSRC-19..22). The inbox decides whether the form
/// is the target of a shared video; the form only reports what it holds and asks the user before it is left.
/// </summary>
public interface ISharedLinkForm : IUnsavedChangesForm
{
    /// <summary>The stored song this form edits, or null for an add form.</summary>
    int? SongId { get; }

    /// <summary>
    /// Asks the user whether to leave for the song a shared link opens (REQ-GUARD-09: its own wording).
    /// True = leave, false = keep editing.
    /// </summary>
    new Task<bool> ConfirmLeaveAsync();

    /// <summary>BUG-101: clears everything the form holds (fields, links, edit flag, song id) so a reused instance shows only its next target.</summary>
    void ResetForm();
}
