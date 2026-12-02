namespace MyVocaList.Domain.ServicesInterfaces;

/// <summary>Holds a link shared into the app (Android share target, REQ-MSRC-06) until a song form takes it.</summary>
public interface ISharedLinkInbox
{
    /// <summary>Returns the pending shared text and clears it, or null when nothing is pending.</summary>
    string? TakePending();

    /// <summary>Raised when a link arrives that the open song form is the target of (REQ-MSRC-20).</summary>
    event EventHandler? LinkReceived;

    /// <summary>Stores the shared text and raises <see cref="LinkReceived"/>.</summary>
    void Receive(string text);

    /// <summary>True while a song form is open and registered.</summary>
    bool HasListener { get; }

    /// <summary>Registers the song form that is now open; it is the form a share may be handed to (REQ-MSRC-20).</summary>
    void RegisterOpenForm(ISharedLinkForm form);

    /// <summary>Unregisters the form when it closes; a no-op when another form has registered since.</summary>
    void UnregisterOpenForm(ISharedLinkForm form);
}
