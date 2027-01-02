using MyVocaList.UI.ViewModels.CrudList;

namespace MyVocaList.Tests.Unit.ViewModels;

/// <summary>
/// The second stale check of <see cref="CrudListLoader{TItem}"/>, inside the UI block. The fake host queues the UI
/// blocks, so a newer load can start after a page was fetched and before its rows are applied.
/// </summary>
public class CrudListLoaderTests
{
    // [AC] REQ-CLSP-06: WHEN a newer first-page load starts, THEN rows from an older first-page load SHALL NOT be applied.
    [Theory]
    [InlineData(true)]  // a refresh: only the query generation moves
    [InlineData(false)] // a skeleton begins, its load still waits for the search delay: only the load generation moves
    public async Task FirstPage_NewerLoadStartsBeforeItsRowsApply_AppliesNothing(bool newerLoadIsRefresh)
    {
        var host = new QueuedUiHost();
        var loader = new CrudListLoader<string>(host, Mock.Of<ILogger>());
        await loader.LoadFirstPageAsync(CancellationToken.None, loader.BeginSkeletonLoad());

        host.FirstPage = NeverFetched();
        if (newerLoadIsRefresh)
            _ = loader.LoadFirstPageAsync(CancellationToken.None);
        else
            loader.BeginSkeletonLoad();
        host.DrainUiThread();

        Assert.Empty(host.Rows);
    }

    // [AC] REQ-CLSP-06: WHEN a newer first-page load starts, THEN rows from an older load-more SHALL NOT be applied.
    [Fact]
    public async Task LoadMore_NewerFirstPageStartsBeforeItsRowsApply_AppendsNothing()
    {
        var host = new QueuedUiHost { IsRefreshing = true };
        var loader = new CrudListLoader<string>(host, Mock.Of<ILogger>());
        await loader.LoadFirstPageAsync(CancellationToken.None, loader.BeginSkeletonLoad());
        host.DrainUiThread();
        await loader.LoadMoreAsync();

        host.FirstPage = NeverFetched();
        _ = loader.LoadFirstPageAsync(CancellationToken.None);
        host.DrainUiThread();

        Assert.Equal(["first-page"], host.Rows);
        Assert.False(host.IsRefreshing);
    }

    private static Task<(IEnumerable<string> items, int totalCount)> NeverFetched() =>
        new TaskCompletionSource<(IEnumerable<string> items, int totalCount)>().Task;

    private sealed class QueuedUiHost : ICrudListLoadHost<string>
    {
        private readonly Queue<Action> _uiBlocks = [];

        public Task<(IEnumerable<string> items, int totalCount)> FirstPage { get; set; } =
            Task.FromResult<(IEnumerable<string>, int)>((["first-page"], 2));

        public List<string> Rows { get; } = [];
        public bool IsRefreshing { get; set; }

        public string SearchText => string.Empty;
        public bool HasMoreItems { get; private set; }
        public int LoadedCount => Rows.Count;

        public Task<(IEnumerable<string> items, int totalCount)> FetchPageAsync(
            int page, int pageSize, string query, CancellationToken ct) => FirstPage;

        public Task<(IEnumerable<string> items, int totalCount)> FetchMoreAsync(
            int page, int pageSize, string query, CancellationToken ct) =>
            Task.FromResult<(IEnumerable<string>, int)>((["second-page"], 2));

        public void RunOnUiThread(Action action) => _uiBlocks.Enqueue(action);

        public void DrainUiThread()
        {
            while (_uiBlocks.TryDequeue(out var block))
                block();
        }

        public void ApplyFirstPage(IReadOnlyList<string> rows, bool hasMore, bool endSkeleton)
        {
            Rows.Clear();
            Rows.AddRange(rows);
            HasMoreItems = hasMore;
        }

        public void AppendPage(IReadOnlyList<string> rows, bool hasMore)
        {
            Rows.AddRange(rows);
            HasMoreItems = hasMore;
        }

        public void SetInitialLoading(bool value) { }
        public void SetRefreshing(bool value) => IsRefreshing = value;
    }
}
