using System.Collections.Specialized;
using MyVocaList.UI.Collections;

namespace MyVocaList.Tests.Unit.Collections;

/// <summary>
/// Regression tests for BUG-048: <see cref="ObservableRangeCollection{T}.AddRange"/> must raise
/// a single <see cref="NotifyCollectionChangedAction.Add"/> event (not Reset) so the collection view
/// appends new items instead of fully re-rendering and resetting scroll position on "load more".
/// </summary>
public class ObservableRangeCollectionTests
{
    [Fact]
    // [AC] BUG-048: AddRange on a populated collection raises exactly one Add event (not Reset) for the whole batch,
    // starting at the previous Count and carrying every added item.
    public void AddRange_RaisesOneAddEvent()
    {
        var sut = new ObservableRangeCollection<int>(new[] { 1, 2, 3 });
        var events = new List<NotifyCollectionChangedEventArgs>();
        sut.CollectionChanged += (_, e) => events.Add(e);

        sut.AddRange(new[] { 4, 5 });

        var raised = Assert.Single(events);
        Assert.Equal(NotifyCollectionChangedAction.Add, raised.Action);
        Assert.Equal(3, raised.NewStartingIndex);
        Assert.Equal(new[] { 4, 5 }, raised.NewItems!.Cast<int>());
        Assert.Equal(new[] { 1, 2, 3, 4, 5 }, sut);
    }
}
