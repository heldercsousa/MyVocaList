using MyVocaList.UI.Collections;

namespace MyVocaList.Tests.Unit.ViewModels;

/// <summary>
/// Behaviour of the shared CRUD list code, asserted through its public members only, so it holds while the jobs move
/// into collaborators. Timing is controlled by gates; work done on other threads is waited for with a deadline.
/// </summary>
public class CrudListBehaviourTests
{
    private static readonly TimeSpan TestTimeout = TimeSpan.FromSeconds(5);

    // [AC] REQ-CLSP-09: confirming twice while the delete is still running deletes the selection once.
    [Fact]
    public async Task ConfirmTappedTwice_DeletesOnce()
    {
        var sut = new GatedCrudListViewModel();
        sut.PageFetch = _ => Page(2, "a", "b");
        await sut.InitializeAsync();
        var deleteGate = NewGate();
        var deleteStarted = NewGate();
        sut.Delete = () =>
        {
            deleteStarted.TrySetResult();
            return deleteGate.Task;
        };
        sut.SelectAllCommand.Execute(null);
        sut.DeleteSelectedCommand.Execute(null);

        sut.ConfirmActionCommand.Execute(null);
        var first = sut.ConfirmActionCommand.ExecutionTask!;
        await WaitFor(deleteStarted.Task);
        sut.ConfirmActionCommand.Execute(null);
        var second = sut.ConfirmActionCommand.ExecutionTask!;
        deleteGate.SetResult();
        await WaitFor(Task.WhenAll(first, second));

        Assert.Single(sut.DeletedBatches);
        Assert.Equal(["a", "b"], sut.DeletedBatches.Single());
    }

    // [AC] REQ-CLSP-06: a failed load-more appends nothing and does not advance the page; the next one fetches it again.
    [Fact]
    public async Task LoadMoreFails_NextLoadMoreFetchesTheSamePage()
    {
        var sut = new GatedCrudListViewModel();
        sut.PageFetch = _ => Page(4, "a", "b");
        await sut.InitializeAsync();
        var requestedPages = new List<int>();
        sut.MoreFetch = page =>
        {
            requestedPages.Add(page);
            return requestedPages.Count == 1
                ? throw new InvalidOperationException("db went away")
                : Page(4, "c", "d");
        };

        sut.IsRefreshing = true; // as the list control does when it asks for more
        sut.LoadMoreCommand.Execute(null);
        await WaitUntil(() => !sut.IsRefreshing);

        Assert.Equal(["a", "b"], sut.ItemsList);

        // The command is ignored until the failed load releases its in-progress flag, so it is repeated until the second
        // request is seen. Extra calls request nothing: they are ignored while that request runs and once all rows are in.
        await WaitUntil(() =>
        {
            sut.LoadMoreCommand.Execute(null);
            return requestedPages.Count >= 2;
        });
        await WaitUntil(() => sut.ItemsList.Count == 4);

        Assert.Equal([2, 2], requestedPages);
        Assert.Equal(["a", "b", "c", "d"], sut.ItemsList);
    }

    // [AC] REQ-CLSP-07: a failed first load ends the skeleton, and the failure reaches the caller.
    [Fact]
    public async Task FirstLoadFails_EndsTheSkeletonAndReachesTheCaller()
    {
        var sut = new GatedCrudListViewModel();
        var failure = new InvalidOperationException("db went away");
        sut.PageFetch = _ => throw failure;

        var init = sut.InitializeAsync();
        await WaitFor(Task.WhenAny(init));

        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(() => init);
        Assert.Same(failure, thrown);
        Assert.False(sut.IsInitialLoading);
    }

    // [AC] REQ-CLSP-09: select all after more rows have loaded selects the new rows too, instead of clearing.
    [Fact]
    public async Task SelectAll_AfterMoreRowsLoaded_SelectsTheNewRowsToo()
    {
        var sut = new GatedCrudListViewModel();
        sut.PageFetch = _ => Page(4, "a", "b");
        sut.MoreFetch = _ => Page(4, "c", "d");
        await sut.InitializeAsync();
        sut.SelectAllCommand.Execute(null);
        Assert.Equal(2, sut.SelectedCount);

        sut.LoadMoreCommand.Execute(null);
        await WaitUntil(() => sut.ItemsList.Count == 4);
        sut.SelectAllCommand.Execute(null);

        Assert.Equal(4, sut.SelectedCount);
        Assert.Equal(["a", "b", "c", "d"], sut.SelectedList);
    }

    // [AC] REQ-CLSP-08: a search text of spaces only is fetched as no query.
    [Fact]
    public async Task SearchTextOfSpaces_FetchesWithoutAQuery()
    {
        var sut = new GatedCrudListViewModel();
        var fetched = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        sut.PageFetch = query =>
        {
            fetched.TrySetResult(query);
            return Page(1, "a");
        };

        sut.SearchText = "   ";
        await WaitFor(fetched.Task);

        Assert.Null(await fetched.Task);
    }

    // [AC] REQ-CLSP-06, REQ-CLSP-07: a keystroke drops the rows of a load that is still fetching, and that load does not
    // end the skeleton. The first fetch is released inside the search delay, before the search starts its own load.
    [Fact]
    public async Task KeystrokeWhileAnOlderLoadFetches_DropsTheOlderRows()
    {
        var sut = new GatedCrudListViewModel();
        var firstGate = new TaskCompletionSource<(IEnumerable<string>, int)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var searchGate = new TaskCompletionSource<(IEnumerable<string>, int)>(TaskCreationOptions.RunContinuationsAsynchronously);
        var firstStarted = NewGate();
        sut.PageFetch = query =>
        {
            if (query is not null)
                return searchGate.Task;

            firstStarted.TrySetResult();
            return firstGate.Task;
        };
        var init = sut.InitializeAsync();
        await WaitFor(firstStarted.Task);

        sut.SearchText = "new";
        firstGate.SetResult((["old-1"], 1));
        await WaitFor(init);

        Assert.Empty(sut.ItemsList);
        Assert.True(sut.IsInitialLoading);
    }

    private static Task<(IEnumerable<string>, int)> Page(int totalCount, params string[] rows) =>
        Task.FromResult<(IEnumerable<string>, int)>((rows, totalCount));

    private static TaskCompletionSource NewGate() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    private static async Task WaitFor(Task task)
    {
        var completed = await Task.WhenAny(task, Task.Delay(TestTimeout));
        Assert.Same(task, completed); // guard: a regression must fail fast, not hang
        await task;
    }

    private static async Task WaitUntil(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow + TestTimeout;
        while (!condition() && DateTime.UtcNow < deadline)
            await Task.Delay(20);
        Assert.True(condition(), "Condition not reached before the timeout");
    }

    private sealed class GatedCrudListViewModel : CrudListViewModelBase<string>
    {
        public GatedCrudListViewModel()
            : base(Mock.Of<ILogger>())
        {
        }

        public Func<string?, Task<(IEnumerable<string>, int)>> PageFetch { get; set; } = _ => Page(0);
        public Func<int, Task<(IEnumerable<string>, int)>> MoreFetch { get; set; } = _ => Page(0);
        public Func<Task> Delete { get; set; } = () => Task.CompletedTask;
        public System.Collections.Concurrent.ConcurrentQueue<List<string>> DeletedBatches { get; } = new();

        public IList<string> ItemsList => Items.ToList();
        public IList<string> SelectedList => SelectedItems.ToList();

        protected override ObservableRangeCollection<string> Items { get; } = [];
        protected override ObservableRangeCollection<string> SelectedItems { get; } = [];

        protected override Task<(IEnumerable<string> items, int totalCount)> FetchPageAsync(
            int page, int pageSize, string query, CancellationToken ct) =>
            PageFetch(query);

        protected override Task<(IEnumerable<string> items, int totalCount)> FetchMoreAsync(
            int page, int pageSize, string query, CancellationToken ct = default) =>
            MoreFetch(page);

        protected override Task ExecuteDeleteAsync(IEnumerable<string> items)
        {
            DeletedBatches.Enqueue(items.ToList());
            return Delete();
        }

        protected override string BuildDeleteConfirmMessage(IList<string> items) => string.Empty;
        protected override Task NavigateToAddAsync() => Task.CompletedTask;
        protected override Task NavigateToEditAsync(string item) => Task.CompletedTask;
        protected override void RaiseEntityEmptyStateProperties() { }
    }
}
