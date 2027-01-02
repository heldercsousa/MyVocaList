using System.Collections;
using System.Collections.ObjectModel;
using MyVocaList.UI.Components.Lists.CrudList;

namespace MyVocaList.Tests.Unit.Components;

public class ListSelectionMirrorTests
{
    // [AC] REQ-CLSP-09: the list holds the ViewModel's selection while it is selecting, and nothing otherwise.
    [Fact]
    public void SourceChange_IsCopiedToTheListOnlyWhileSelecting()
    {
        var host = new FakeHost { IsSelecting = true };
        var source = new ObservableCollection<object>();
        var sut = new ListSelectionMirror(host);
        host.ReportListChangesTo(sut);
        sut.Observe(source);

        source.Add("a");
        source.Add("b");

        Assert.Equal(["a", "b"], host.List);

        host.IsSelecting = false;
        source.Add("c");

        Assert.Empty(host.List);
        // Filling the list is not a user change.
        Assert.Equal(["a", "b", "c"], source);
        Assert.Empty(host.ReportedCounts);
    }

    // [AC] REQ-CLSP-09: a tap on a row leaves the ViewModel with the same selection and count as the list.
    [Fact]
    public void UserChange_UpdatesTheSourceOnceAndDoesNotRefillTheList()
    {
        var host = new FakeHost { IsSelecting = true };
        var source = new ObservableCollection<object> { "a", "b" };
        var sut = new ListSelectionMirror(host);
        sut.Observe(source);
        // The list has already applied the tap to its own selection.
        host.List.Remove("a");
        host.List.Add("c");
        var listChanges = 0;
        host.List.CollectionChanged += (_, _) => listChanges++;

        sut.ApplyUserChange(new object[] { "a" }, new object[] { "b", "c" });

        Assert.Equal(["b", "c"], source);
        Assert.Equal(0, listChanges);
        Assert.Equal([2], host.ReportedCounts);
    }

    // [AC] REQ-CLSP-09: the list dropping its selection on a mode switch leaves the ViewModel selection alone.
    [Fact]
    public void GuardedModeSwitch_ClearsTheListButNotTheSource()
    {
        var host = new FakeHost { IsSelecting = true };
        var source = new ObservableCollection<object> { "a", "b" };
        var sut = new ListSelectionMirror(host);
        sut.Observe(source);

        // A control that reports the clear on switching to None as a selection change: the guard protects against it.
        sut.RunGuarded(() =>
        {
            host.IsSelecting = false;
            host.List.Clear();
            sut.ApplyUserChange(new object[] { "a", "b" }, Array.Empty<object>());
        });

        Assert.Empty(host.List);
        Assert.Equal(["a", "b"], source);
        Assert.Empty(host.ReportedCounts);
    }

    // [AC] REQ-CLSP-09: after the selection collection is replaced, only the new one drives the list.
    [Fact]
    public void NewSource_StopsFollowingTheOldOne()
    {
        var host = new FakeHost { IsSelecting = true };
        var oldSource = new ObservableCollection<object> { "a" };
        var newSource = new ObservableCollection<object> { "b" };
        var sut = new ListSelectionMirror(host);
        sut.Observe(oldSource);
        sut.Observe(newSource);
        Assert.Equal(["b"], host.List);
        var listChanges = 0;
        host.List.CollectionChanged += (_, _) => listChanges++;

        oldSource.Add("c");

        Assert.Equal(0, listChanges);

        newSource.Add("d");

        Assert.Equal(["b", "d"], host.List);
    }

    private sealed class FakeHost : IListSelectionMirrorHost
    {
        public ObservableCollection<object> List { get; } = [];
        public List<int> ReportedCounts { get; } = [];
        public IList ListSelection => List;
        public bool IsSelecting { get; set; }
        public void RunOnView(Action action) => action();
        public void ReportSelectedCount() => ReportedCounts.Add(List.Count);

        /// <summary>Like the list control, reports every change of its own selection to <paramref name="mirror"/>.</summary>
        public void ReportListChangesTo(ListSelectionMirror mirror) =>
            List.CollectionChanged += (_, e) =>
                mirror.ApplyUserChange(e.OldItems ?? Array.Empty<object>(), e.NewItems ?? Array.Empty<object>());
    }
}
