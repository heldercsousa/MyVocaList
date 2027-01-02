namespace MyVocaList.UI.ViewModels.CrudList;

/// <summary>Runs an action once the search text has been still for the delay; a newer keystroke cancels it.</summary>
internal sealed class SearchDebouncer(int delayMilliseconds, ILogger logger)
{
    private CancellationTokenSource _searchCts;

    /// <summary>Cancels the pending or running action, if any. Does not dispose: the cancelled task does.</summary>
    public void Cancel()
    {
        // Cancel only: the old task may still use its token, and its own finally disposes the source.
        try { _searchCts?.Cancel(); } catch (ObjectDisposedException) { /* already released by its task */ }
    }

    /// <summary>Starts the delayed action on the thread pool and logs its failure. Does not cancel an earlier one.</summary>
    public void Start(Func<CancellationToken, Task> action)
    {
        var cts = new CancellationTokenSource();
        _searchCts = cts;
        var token = cts.Token;

        // B9: the task is not given the token, so it always runs and its finally releases the last source
        // (a cancelled-before-start task would skip the finally). Every source is disposed there.
        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(delayMilliseconds, token);
                if (token.IsCancellationRequested) return;
                await action(token);
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                // B5: the full detail goes to the log only; the current rows stay. The CRUD list base has no user-message mechanism.
                logger.LogError(ex, "CRUD list search failed");
            }
            finally
            {
                if (ReferenceEquals(_searchCts, cts)) _searchCts = null;
                cts.Dispose();
            }
        });
    }
}
