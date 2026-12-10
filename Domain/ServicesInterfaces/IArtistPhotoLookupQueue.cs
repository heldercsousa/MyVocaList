namespace MyVocaList.Domain.ServicesInterfaces;

/// <summary>Runs the artist photo lookup in the background, one running lookup per artist (REQ-WIKI-07).</summary>
public interface IArtistPhotoLookupQueue
{
    /// <summary>Starts the lookup for an artist and returns at once. Never throws.</summary>
    void Enqueue(int artistId);

    /// <summary>
    /// Starts the lookup, or joins the one already running for the artist, and waits for its result.
    /// Cancelling <paramref name="ct"/> stops this wait only; the lookup goes on.
    /// </summary>
    Task<(bool success, string message, string? imageReference)> RunAsync(int artistId, CancellationToken ct = default);
}
