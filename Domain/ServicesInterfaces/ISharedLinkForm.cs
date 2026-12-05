namespace MyVocaList.Domain.ServicesInterfaces;

/// <summary>
/// The song form that is open, as the shared-link inbox sees it (REQ-MSRC-19..22). The inbox decides whether the form
/// is the target of a shared video; the form only reports what it holds and asks the user before it is left.
/// </summary>
public interface ISharedLinkForm
{
    /// <summary>The stored song this form edits, or null for an add form.</summary>
    int? SongId { get; }

    /// <summary>
    /// True when leaving the form would lose something the user did: an edited field or a pending link in edit mode;
    /// any typed text or pending link in add mode.
    /// </summary>
    bool HasUnsavedChanges { get; }

    /// <summary>Asks the user (SfBottomSheet) whether to leave and discard the changes. True = leave, false = keep editing.</summary>
    Task<bool> ConfirmLeaveAsync();

    /// <summary>BUG-101: clears everything the form holds (fields, links, edit flag, song id) so a reused instance shows only its next target.</summary>
    void ResetForm();
}
