using System.Collections.Concurrent;

namespace MyVocaList.Tests.Infrastructure;

/// <summary>Records the requested artist ids and does nothing, so real-stack tests make no live requests.</summary>
public sealed class FakeArtistPhotoLookupQueue : IArtistPhotoLookupQueue
{
    private readonly ConcurrentQueue<int> _artistIds = new();

    public IReadOnlyList<int> ArtistIds => [.. _artistIds];

    public void Enqueue(int artistId) => _artistIds.Enqueue(artistId);

    public Task<(bool success, string message, string? imageReference)> RunAsync(int artistId, CancellationToken ct = default)
    {
        _artistIds.Enqueue(artistId);
        return Task.FromResult<(bool, string, string?)>((true, string.Empty, null));
    }
}
