using Microsoft.Extensions.DependencyInjection;
using MyVocaList.Navigation;

namespace MyVocaList.UI.Services;

/// <summary>
/// Singleton hand-off between the Android share target and the song form (REQ-MSRC-06, REQ-MSRC-11).
/// A song form that is open takes the link itself. With none open, the shared video opens the Song form: the stored
/// song's edit form when a song already holds the video, else the add form, which takes the pending link when it appears.
/// </summary>
public class SharedLinkInbox : ISharedLinkInbox
{
    private static readonly TimeSpan ReadyTimeout = TimeSpan.FromSeconds(30);

    private readonly IServiceScopeFactory _scopes;
    private readonly INavigationService _navigation;
    private readonly ILogger<SharedLinkInbox> _logger;
    private readonly object _gate = new();
    private string? _pending;

    public SharedLinkInbox(IServiceScopeFactory scopes, INavigationService navigation, ILogger<SharedLinkInbox> logger)
    {
        _scopes = scopes;
        _navigation = navigation;
        _logger = logger;
    }

    public event EventHandler? LinkReceived;

    private ISharedLinkForm? _openForm;

    public bool HasListener => _openForm is not null;

    public void RegisterOpenForm(ISharedLinkForm form) => _openForm = form;

    public void UnregisterOpenForm(ISharedLinkForm form)
    {
        if (ReferenceEquals(_openForm, form)) _openForm = null;
    }

    /// <summary>The routing of the last received link; completes when it navigated, was dropped or failed. Exposed for tests.</summary>
    public Task RoutingTask { get; private set; } = Task.CompletedTask;

    /// <summary>True once the Shell can navigate; a share that starts the app arrives before that.</summary>
    protected virtual bool IsNavigationReady => Shell.Current?.CurrentPage is not null;

    protected virtual TimeSpan ReadyPollInterval => TimeSpan.FromMilliseconds(200);

    /// <summary>Navigation runs on the main thread; the routing itself may continue on any thread.</summary>
    protected virtual Task RunOnMainThreadAsync(Func<Task> action) => MainThread.InvokeOnMainThreadAsync(action);

    private async Task<T> RunOnMainThreadWithResultAsync<T>(Func<Task<T>> action)
    {
        var result = default(T)!;
        await RunOnMainThreadAsync(async () => { result = await action(); });
        return result;
    }

    public string? TakePending()
    {
        lock (_gate)
        {
            var text = _pending;
            _pending = null;
            return text;
        }
    }

    public void Receive(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;

        lock (_gate) _pending = text;

        // REQ-MSRC-19: a share always resolves its target first, whatever page or form is open.
        RoutingTask = RouteAsync(text);
    }

    /// <summary>REQ-MSRC-11: opens the Song form for the shared video. Failures are logged; the link then stays pending.</summary>
    private async Task RouteAsync(string text)
    {
        try
        {
            if (!await WaitUntilReadyAsync())
            {
                _logger.LogWarning("Shared link not routed: the Shell was not ready within {Timeout}", ReadyTimeout);
                return;
            }

            SharedVideoTarget? target;
            using (var scope = _scopes.CreateScope())
                target = await scope.ServiceProvider.GetRequiredService<ISharedVideoService>().ResolveTargetAsync(text);

            if (target is null)
            {
                _logger.LogInformation("Shared text is not a YouTube link; ignored");
                ClearPendingIf(text);
                return;
            }

            var form = _openForm;

            // REQ-MSRC-20: the open form takes the link only when it is the target.
            if (form is not null && IsTargetOf(form, target))
            {
                await RunOnMainThreadAsync(() =>
                {
                    LinkReceived?.Invoke(this, EventArgs.Empty);
                    return Task.CompletedTask;
                });
                return;
            }

            // REQ-MSRC-22: leaving a form with unsaved changes asks first; keep editing drops the link.
            var formHadChanges = form is { HasUnsavedChanges: true };
            if (form is { HasUnsavedChanges: true })
            {
                var leave = await RunOnMainThreadWithResultAsync(form.ConfirmLeaveAsync);
                if (!leave)
                {
                    ClearPendingIf(text);
                    return;
                }
            }

            string route;
            if (target.SongId is { } songId)
            {
                if (target.LinkAttached)
                    ClearPendingIf(text);   // the stored song already holds the video: nothing is left to attach
                route = $"{Routes.SongForm}?songId={songId}";
            }
            else
            {
                route = Routes.SongForm;   // the add form takes the pending link when it appears
            }

            // REQ-MSRC-21: an open form is replaced ("../"), so the song that was open gets no link and no form stacks up.
            if (form is not null) route = $"../{route}";

            // BUG-101 (regression 2026-12-05): any open form that is replaced is reset, not only one left with changes;
            // Shell may reuse the instance, and an unedited edit form would otherwise keep its old song.
            var resetCalled = false;
            if (form is not null)
            {
                await RunOnMainThreadAsync(() =>
                {
                    form.ResetForm();
                    return Task.CompletedTask;
                });
                resetCalled = true;
            }

            await RunOnMainThreadAsync(() => _navigation.GoToAsync(route));

            // BUG-101: a reused form instance may not run its appearing logic again, and may have unregistered during the
            // navigation: the replaced form is handed the pending link here whatever happened to its registration.
            var delivered = false;
            if (form is not null)
            {
                await RunOnMainThreadAsync(() =>
                {
                    LinkReceived?.Invoke(this, EventArgs.Empty);
                    return Task.CompletedTask;
                });
                delivered = true;
            }

            _logger.LogInformation(
                "Shared link routed: target song {TargetSongId}, form song {FormSongId}, hadUnsavedChanges {HasUnsavedChanges}, resetCalled {ResetCalled}, delivered {Delivered}, route {Route}",
                target.SongId, form?.SongId, formHadChanges, resetCalled, delivered, route);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Opening the song form for a shared link failed");
        }
    }

    /// <summary>REQ-MSRC-20: the edit form of the matching song, or an add form with nothing in it when no stored song holds the video.</summary>
    private static bool IsTargetOf(ISharedLinkForm form, SharedVideoTarget target)
        => form.SongId is { } open
            ? target.SongId == open
            : target.SongId is null && !form.HasUnsavedChanges;

    private async Task<bool> WaitUntilReadyAsync()
    {
        var deadline = DateTime.UtcNow + ReadyTimeout;
        while (!IsNavigationReady)
        {
            if (DateTime.UtcNow >= deadline) return false;
            await Task.Delay(ReadyPollInterval);
        }

        return true;
    }

    private void ClearPendingIf(string text)
    {
        lock (_gate)
        {
            if (_pending == text) _pending = null;
        }
    }
}
