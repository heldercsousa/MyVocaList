using MyVocaList.Contracts.Models;
using MyVocaList.UI.Components.TextFields;

namespace MyVocaList.Tests.Unit.Components;

public class AutocompleteFilterSfTests
{
    private static readonly AutocompleteSuggestion First = new("Johnny Cash", "JC", null!);
    private static readonly AutocompleteSuggestion Second = new("John Denver", "JD", null!);

    // [AC] REQ-UIMIG-01: the Sf search runs for the text the user typed, and the Sf menu shows its own result in the same order (BUG-056).
    [Fact]
    public async Task Filter_PassesText_KeepsOrder()
    {
        string? searched = null;
        IReadOnlyList<AutocompleteSuggestion> options = [First, Second];
        var filter = new AutocompleteFilterSf((text, _) =>
        {
            searched = text;
            return Task.FromResult<IReadOnlyList<AutocompleteSuggestion>?>(options);
        });

        var result = await filter.FilterAsync("joh");

        Assert.Equal("joh", searched);
        Assert.Equal(options, Assert.IsAssignableFrom<IEnumerable<AutocompleteSuggestion>>(result));
    }

    // [AC] REQ-ACF-31: a search that returns no options (null) keeps the menu closed (no "Not found" row).
    [Fact]
    public async Task FilterAsync_SearchReturnsNull_ReturnsAnEmptyList()
    {
        var filter = new AutocompleteFilterSf((_, _) => Task.FromResult<IReadOnlyList<AutocompleteSuggestion>?>(null));

        var result = await filter.FilterAsync("zz");

        Assert.Empty(Assert.IsAssignableFrom<IEnumerable<AutocompleteSuggestion>>(result));
    }

    // [AC] REQ-ACF-26: latest query wins; a superseded search answers nothing.
    [Fact]
    public async Task FilterAsync_NewerQuery_CancelsThePreviousSearch()
    {
        var pending = new TaskCompletionSource<IReadOnlyList<AutocompleteSuggestion>?>();
        var calls = 0;
        var filter = new AutocompleteFilterSf(async (_, token) =>
        {
            if (++calls == 1)
            {
                using var registration = token.Register(() => pending.TrySetCanceled(token));
                return await pending.Task;
            }

            return [Second];
        });

        var older = filter.FilterAsync("jo");
        var newer = await filter.FilterAsync("john");

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => older);
        Assert.Equal(new[] { Second }, Assert.IsAssignableFrom<IEnumerable<AutocompleteSuggestion>>(newer));
    }

    // [AC] REQ-ACF-26: a search that ignores its token but finishes after a cancel still answers nothing.
    [Fact]
    public async Task FilterAsync_CancelledWhileSearchIgnoresToken_ThrowsOperationCanceled()
    {
        var pending = new TaskCompletionSource<IReadOnlyList<AutocompleteSuggestion>?>();
        var filter = new AutocompleteFilterSf((_, _) => pending.Task);

        var search = filter.FilterAsync("jo");
        filter.Cancel();
        pending.SetResult([First]);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => search);
    }

    // [AC] REQ-ACF-31: a failing search shows no options, never the stale options of an earlier query;
    // [AC] REQ-UIMIG-01: a failing search is logged.
    [Fact]
    public async Task FilterAsync_SearchFails_ReturnsEmptyListAndReportsTheException()
    {
        var failure = new InvalidOperationException("db down");
        Exception? reported = null;
        var filter = new AutocompleteFilterSf(
            (_, _) => Task.FromException<IReadOnlyList<AutocompleteSuggestion>?>(failure),
            ex => reported = ex);

        var result = await filter.FilterAsync("jo");

        Assert.Empty(Assert.IsAssignableFrom<IEnumerable<AutocompleteSuggestion>>(result));
        Assert.Same(failure, reported);
    }
}
