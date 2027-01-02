namespace MyVocaList.UI.ViewModels.CrudList;

/// <summary>What <see cref="CrudListLoader{TItem}"/> reads and changes on its owner.</summary>
internal interface ICrudListLoadHost<TItem>
{
    string SearchText { get; }
    bool HasMoreItems { get; }
    int LoadedCount { get; }
    Task<(IEnumerable<TItem> items, int totalCount)> FetchPageAsync(int page, int pageSize, string query, CancellationToken ct);
    Task<(IEnumerable<TItem> items, int totalCount)> FetchMoreAsync(int page, int pageSize, string query, CancellationToken ct);
    void RunOnUiThread(Action action);
    void ApplyFirstPage(IReadOnlyList<TItem> rows, bool hasMore, bool endSkeleton);
    void AppendPage(IReadOnlyList<TItem> rows, bool hasMore);
    void SetInitialLoading(bool value);
    void SetRefreshing(bool value);
}

/// <summary>
/// Loads the pages of a CRUD list and drops the results a newer load has made stale. Calls every host member that
/// changes bound state inside <see cref="ICrudListLoadHost{TItem}.RunOnUiThread"/>.
/// </summary>
internal sealed class CrudListLoader<TItem>(ICrudListLoadHost<TItem> host, ILogger logger)
{
    private int _currentPage;
    private string _currentSearchQuery;
    private volatile bool _isLoading;
    // Bumped (on the UI thread) by every load that shows the skeleton; only the newest one may end it (REQ-DLH-05).
    private int _loadGeneration;
    private int _queryGeneration; // BUG-089: bumped by every first-page load (search, reload, refresh)

    private int CurrentLoadGeneration => Volatile.Read(ref _loadGeneration);

    /// <summary>
    /// Starts a load that replaces the rows and shows the skeleton (REQ-DLH-05). Returns its generation; only the newest
    /// generation may end the skeleton. Called on the UI thread.
    /// </summary>
    public int BeginSkeletonLoad()
    {
        var generation = Interlocked.Increment(ref _loadGeneration);
        host.RunOnUiThread(() => host.SetInitialLoading(true));
        return generation;
    }

    /// <summary>
    /// Fetches the first page and replaces the rows. <paramref name="skeletonGeneration"/> comes from
    /// <see cref="BeginSkeletonLoad"/> for a load that shows the skeleton (REQ-DLH-05); null is pull-to-refresh, which
    /// neither shows the skeleton nor takes the debug hold (REQ-DLH-05, REQ-DLH-01).
    /// </summary>
    public async Task LoadFirstPageAsync(CancellationToken ct, int? skeletonGeneration = null)
    {
        var applied = false;
        // BUG-089: every first-page load (search, reload, refresh) starts a new query generation. A load-more or a
        // refresh that started under an older generation must not change the rows.
        var queryGeneration = Interlocked.Increment(ref _queryGeneration);
        try
        {
            _currentPage = 1;
            _currentSearchQuery = string.IsNullOrWhiteSpace(host.SearchText) ? null : host.SearchText.Trim();

            // REQ-DLH-01: the hold starts with the fetch and is awaited after it, so the skeleton lasts max(fetch, hold)
            // and the UI thread never waits. Zero duration (every build but Debug, and every unit test) = completed task.
            var hold = skeletonGeneration.HasValue ? LoadingHold.WaitAsync(ct) : Task.CompletedTask;

            // SQLITE-WORKAROUND: Microsoft.Data.Sqlite completes async methods synchronously
            // on the calling thread — offload fetch AND enumeration (services return lazy
            // projections) to the thread pool so the query never runs on the UI thread.
            // Re-evaluate when SQLite is replaced (INFRA_MSSQL); a truly async provider
            // does not need this offload.
            var (list, totalCount) = await Task.Run(async () =>
            {
                var (itemsEnumerable, total) = await host.FetchPageAsync(
                    _currentPage, AppPagination.DefaultPageSize, _currentSearchQuery, ct);
                return (itemsEnumerable.ToList(), total);
            }, ct);

            await hold;

            // A superseded skeleton load (a newer search or reload started) applies nothing: the newest load owns the rows and the skeleton.
            if (ct.IsCancellationRequested || IsSuperseded(skeletonGeneration) || IsStaleQuery(queryGeneration)) return;

            var hasMore = totalCount > list.Count;

            host.RunOnUiThread(() =>
            {
                // BUG-089 B8: re-check on the UI thread, where the rows are applied; a newer load may have started since the check above.
                if (IsSuperseded(skeletonGeneration) || IsStaleQuery(queryGeneration)) return;

                // REQ-DLH-05: the newest skeleton load ends the skeleton in the same block that applies its rows.
                var endSkeleton = skeletonGeneration.HasValue && skeletonGeneration.Value == CurrentLoadGeneration;
                host.ApplyFirstPage(list, hasMore, endSkeleton);
            });
            applied = true;
        }
        catch (OperationCanceledException) { }
        finally
        {
            // A skeleton load that ends without applying its rows (cancelled or failed) ends the skeleton only while it is still the newest.
            if (!applied && skeletonGeneration.HasValue)
                host.RunOnUiThread(() =>
                {
                    if (skeletonGeneration.Value == CurrentLoadGeneration)
                        host.SetInitialLoading(false);
                });
        }
    }

    /// <summary>
    /// Fetches the next page and appends its rows; only ends the refresh state while another load-more runs or when there are no more rows.
    /// Logs its own failure.
    /// </summary>
    public async Task LoadMoreAsync()
    {
        if (_isLoading || !host.HasMoreItems)
        {
            host.RunOnUiThread(() => host.SetRefreshing(false));
            return;
        }

        _isLoading = true;
        var loadingPage = 0;

        try
        {
            loadingPage = _currentPage + 1;

            // BUG-089: the page belongs to the query captured here; a newer first-page load makes it stale.
            var queryGeneration = Volatile.Read(ref _queryGeneration);
            var query = _currentSearchQuery;

            // SQLITE-WORKAROUND: same offload as LoadFirstPageAsync — SQLite query + lazy
            // projection enumeration must not run on the UI thread.
            var (list, totalCount) = await Task.Run(async () =>
            {
                var (itemsEnumerable, total) = await host.FetchMoreAsync(
                    loadingPage, AppPagination.DefaultPageSize, query, CancellationToken.None);
                return (itemsEnumerable.ToList(), total);
            });

            if (IsStaleQuery(queryGeneration))
            {
                host.RunOnUiThread(() => host.SetRefreshing(false));
                return;
            }

            var hasMore = (list.Count + host.LoadedCount) < totalCount;
            _currentPage = loadingPage;

            host.RunOnUiThread(() =>
            {
                if (IsStaleQuery(queryGeneration)) // BUG-089: re-check on the UI thread, where the rows are appended
                {
                    host.SetRefreshing(false);
                    return;
                }

                host.AppendPage(list, hasMore);
                host.SetRefreshing(false);
            });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to load more items (page {Page})", loadingPage);
            host.RunOnUiThread(() => host.SetRefreshing(false));
        }
        finally
        {
            _isLoading = false;
        }
    }

    private bool IsSuperseded(int? skeletonGeneration) =>
        skeletonGeneration.HasValue && skeletonGeneration.Value != CurrentLoadGeneration;

    // BUG-089: true once a newer first-page load has started after the given query generation.
    private bool IsStaleQuery(int queryGeneration) => Volatile.Read(ref _queryGeneration) != queryGeneration;
}
