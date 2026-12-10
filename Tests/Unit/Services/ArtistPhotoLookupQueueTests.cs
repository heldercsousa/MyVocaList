using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyVocaList.Contracts.DTOs;
using MyVocaList.Domain.UnitOfWork;
using MyVocaList.Infra;
using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Unit.Services;

public class ArtistPhotoLookupQueueTests
{
    // Guard against a hung test only; no assertion depends on elapsed time.
    private static readonly TimeSpan HangGuard = TimeSpan.FromSeconds(30);

    [Fact]
    public async Task Enqueue_ReturnsBeforeLookupFinishes()
    {
        // [AC] REQ-WIKI-07: Save returns without waiting for the lookup
        var probe = new LookupProbe();
        await using var provider = BuildProvider(probe);
        var queue = provider.GetRequiredService<IArtistPhotoLookupQueue>();

        queue.Enqueue(7);
        await probe.Started.Task.WaitAsync(HangGuard);
        var running = queue.RunAsync(7);

        Assert.False(running.IsCompleted);
        Assert.Equal(0, probe.Disposed);

        probe.Release.SetResult();
        var result = await running.WaitAsync(HangGuard);

        Assert.Equal((true, string.Empty, "artist-7.jpg"), result);
        Assert.Equal(1, probe.Calls);
        Assert.Equal(1, probe.Disposed);
    }

    [Fact]
    public async Task Enqueue_InsideUnitOfWork_LookupUsesItsOwnScope()
    {
        // [AC] REQ-WIKI-07: a lookup started during a Save runs after it, on its own database context
        var probe = new LookupProbe();
        await using var host = UnitOfWorkTestHost.Create(services =>
        {
            services.AddSingleton<IArtistPhotoLookupQueue, ArtistPhotoLookupQueue>();
            services.AddSingleton(probe);
            services.AddScoped<IArtistProfileService, ProbeProfileService>();
        });
        var queue = host.Resolve<IArtistPhotoLookupQueue>();
        AppDbContext? saveContext = null;
        Task<(bool success, string message, string? imageReference)>? running = null;

        await host.Resolve<IUnitOfWork>().ExecuteAsync(sp =>
        {
            saveContext = sp.GetRequiredService<AppDbContext>();
            queue.Enqueue(1);
            running = queue.RunAsync(1);
            return Task.CompletedTask;
        });
        probe.Release.SetResult();
        var result = await running!.WaitAsync(HangGuard);

        Assert.True(result.success);
        Assert.NotNull(probe.LookupContext);
        Assert.NotSame(saveContext, probe.LookupContext);
    }

    [Fact]
    public async Task Run_TwiceSameArtist_OneLookup()
    {
        // [AC] REQ-WIKI-07: the photo is looked up once when Save and the artist page ask together
        var probe = new LookupProbe();
        await using var provider = BuildProvider(probe);
        var queue = provider.GetRequiredService<IArtistPhotoLookupQueue>();

        var first = queue.RunAsync(3);
        var second = queue.RunAsync(3);
        probe.Release.SetResult();
        var results = await Task.WhenAll(first, second).WaitAsync(HangGuard);

        Assert.Equal(results[0], results[1]);
        Assert.Equal(1, probe.Calls);
    }

    [Fact]
    public async Task Run_AfterCompletion_RunsAgain()
    {
        // [AC] REQ-WIKI-07: a later request looks the photo up again
        var probe = new LookupProbe();
        probe.Release.SetResult();
        await using var provider = BuildProvider(probe);
        var queue = provider.GetRequiredService<IArtistPhotoLookupQueue>();

        await queue.RunAsync(3).WaitAsync(HangGuard);
        await queue.RunAsync(3).WaitAsync(HangGuard);

        Assert.Equal(2, probe.Calls);
    }

    [Fact]
    public async Task Run_ServiceThrows_ReturnsFalse()
    {
        // [AC] REQ-WIKI-07: a failure never reaches the caller as an exception
        var probe = new LookupProbe { Failure = new InvalidOperationException("boom") };
        probe.Release.SetResult();
        await using var provider = BuildProvider(probe);
        var queue = provider.GetRequiredService<IArtistPhotoLookupQueue>();

        var (success, message, imageReference) = await queue.RunAsync(3).WaitAsync(HangGuard);

        Assert.False(success);
        Assert.NotEmpty(message);
        Assert.Null(imageReference);
    }

    [Fact]
    public async Task Run_WaiterCancelled_LookupCompletes()
    {
        // [AC] REQ-WIKI-07: leaving the artist page does not cancel the lookup
        var probe = new LookupProbe();
        await using var provider = BuildProvider(probe);
        var queue = provider.GetRequiredService<IArtistPhotoLookupQueue>();
        using var cts = new CancellationTokenSource();

        var waiter = queue.RunAsync(3, cts.Token);
        await probe.Started.Task.WaitAsync(HangGuard);
        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiter);
        var running = queue.RunAsync(3);
        probe.Release.SetResult();
        var result = await running.WaitAsync(HangGuard);

        Assert.True(result.success);
        Assert.False(probe.Token.CanBeCanceled);
        Assert.Equal(1, probe.Calls);
    }

    private static ServiceProvider BuildProvider(LookupProbe probe)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(probe);
        services.AddScoped<IArtistProfileService, ProbeProfileService>();
        services.AddSingleton<IArtistPhotoLookupQueue, ArtistPhotoLookupQueue>();
        return services.BuildServiceProvider(validateScopes: true);
    }

    /// <summary>Gate and observations shared with the fake profile service.</summary>
    private sealed class LookupProbe
    {
        private int _calls;
        private int _disposed;

        public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public Exception? Failure { get; init; }
        public CancellationToken Token { get; set; }
        public AppDbContext? LookupContext { get; set; }
        public int Calls => Volatile.Read(ref _calls);
        public int Disposed => Volatile.Read(ref _disposed);

        public void RecordCall() => Interlocked.Increment(ref _calls);
        public void RecordDispose() => Interlocked.Increment(ref _disposed);
    }

    private sealed class ProbeProfileService(LookupProbe probe, IServiceProvider scope) : IArtistProfileService, IDisposable
    {
        public async Task<(bool success, string message, string? imageReference)> LookupAndAdoptAsync(int artistId, CancellationToken ct = default)
        {
            probe.RecordCall();
            probe.Token = ct;
            probe.Started.TrySetResult();
            await probe.Release.Task;
            if (probe.Failure is not null) throw probe.Failure;

            // Only the composed host has a unit of work: read through it, as the real service does.
            if (scope.GetService<IUnitOfWork>() is { } uow)
            {
                await uow.ExecuteReadAsync(async sp =>
                {
                    probe.LookupContext = sp.GetRequiredService<AppDbContext>();
                    return await probe.LookupContext.Artists.CountAsync(ct);
                }, ct);
            }

            return (true, string.Empty, $"artist-{artistId}.jpg");
        }

        public void Dispose() => probe.RecordDispose();

        public Task<ArtistProfileDto?> GetAsync(string mbid, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<string?> AdoptPhotoIfMissingAsync(int artistId, ArtistProfileDto profile, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<ArtistProfileDto?> GetProfileAsync(string? wikidataId, string name, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<ArtistProfileDto?> GetProfileForArtistAsync(int artistId, CancellationToken ct = default) => throw new NotSupportedException();
        public Task<ArtistPictureDto?> PreviewAsync(int? artistId, string? name, string? wikidataId, CancellationToken ct = default) => throw new NotSupportedException();
    }
}
