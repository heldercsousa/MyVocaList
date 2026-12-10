using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using MyVocaList.Domain.ServicesInterfaces;

namespace MyVocaList.Services;

/// <inheritdoc />
public sealed class ArtistPhotoLookupQueue(IServiceScopeFactory scopeFactory, ILogger<ArtistPhotoLookupQueue> logger)
    : IArtistPhotoLookupQueue
{
    private const string FailureMessage = "The artist photo could not be looked up.";

    // One running lookup per artist. Lazy: GetOrAdd may build two values, only the stored one starts a task.
    private readonly ConcurrentDictionary<int, Lazy<Task<(bool success, string message, string? imageReference)>>> _running = new();

    /// <inheritdoc />
    public void Enqueue(int artistId) => _ = Start(artistId);

    /// <inheritdoc />
    public Task<(bool success, string message, string? imageReference)> RunAsync(int artistId, CancellationToken ct = default)
        => Start(artistId).WaitAsync(ct);

    private Task<(bool success, string message, string? imageReference)> Start(int artistId)
        => _running.GetOrAdd(artistId, CreateLookup).Value;

    private Lazy<Task<(bool success, string message, string? imageReference)>> CreateLookup(int artistId)
    {
        Lazy<Task<(bool success, string message, string? imageReference)>> lookup = null!;
        lookup = new(() =>
        {
            // The caller may be inside a unit of work, whose AsyncLocal ambient scope must not reach the lookup.
            using (ExecutionContext.SuppressFlow())
            {
                return Task.Run(() => LookupAsync(artistId, lookup));
            }
        });
        return lookup;
    }

    private async Task<(bool success, string message, string? imageReference)> LookupAsync(
        int artistId, Lazy<Task<(bool success, string message, string? imageReference)>> lookup)
    {
        try
        {
            await using var scope = scopeFactory.CreateAsyncScope();
            var profiles = scope.ServiceProvider.GetRequiredService<IArtistProfileService>();

            // No caller token: leaving a page must not cancel the lookup; HttpClient.Timeout bounds it.
            return await profiles.LookupAndAdoptAsync(artistId, CancellationToken.None);
        }
        catch (Exception ex)
        {
            // Nobody may be waiting for this task, so every failure ends here as a result.
            logger.LogWarning(ex, "Artist photo lookup failed for artist {ArtistId}", artistId);
            return (false, FailureMessage, null);
        }
        finally
        {
            // Removes this exact entry, never a newer one.
            _running.TryRemove(KeyValuePair.Create(artistId, lookup));
        }
    }
}
