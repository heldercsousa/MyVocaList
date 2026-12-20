using System.Collections;
using System.Windows.Input;
using Syncfusion.Maui.Toolkit.BottomSheet;
using MyVocaList.Contracts.DTOs.List;
using SfSheetState = Syncfusion.Maui.Toolkit.BottomSheet.BottomSheetState;

namespace MyVocaList.UI.Components.Sheets;

/// <summary>
/// The song picker of the live queue. Bind <see cref="IsPickerOpen"/>, <see cref="Query"/> (two-way), <see cref="Results"/>,
/// <see cref="SearchCommand"/>, <see cref="PickCommand"/>, <see cref="NoSongCommand"/> and <see cref="DismissCommand"/>
/// to <c>SongPickerSheetViewModel</c> (<c>IsOpen</c>, <c>Query</c>, <c>Results</c>, <c>SearchCommand</c>, <c>PickCommand</c>,
/// <c>NoSongCommand</c>, <c>CloseCommand</c>).
/// </summary>
public partial class SongPickerSheet : SfBottomSheet
{
    public static readonly BindableProperty IsPickerOpenProperty = BindableProperty.Create(
        nameof(IsPickerOpen), typeof(bool), typeof(SongPickerSheet), false,
        propertyChanged: (b, _, _) => ((SongPickerSheet)b).SyncState());

    public static readonly BindableProperty QueryProperty = BindableProperty.Create(
        nameof(Query), typeof(string), typeof(SongPickerSheet), string.Empty, BindingMode.TwoWay);

    public static readonly BindableProperty ResultsProperty = BindableProperty.Create(
        nameof(Results), typeof(IEnumerable), typeof(SongPickerSheet));

    public static readonly BindableProperty SearchCommandProperty = BindableProperty.Create(
        nameof(SearchCommand), typeof(ICommand), typeof(SongPickerSheet));

    public static readonly BindableProperty PickCommandProperty = BindableProperty.Create(
        nameof(PickCommand), typeof(ICommand), typeof(SongPickerSheet));

    public static readonly BindableProperty NoSongCommandProperty = BindableProperty.Create(
        nameof(NoSongCommand), typeof(ICommand), typeof(SongPickerSheet));

    public static readonly BindableProperty DismissCommandProperty = BindableProperty.Create(
        nameof(DismissCommand), typeof(ICommand), typeof(SongPickerSheet));

    // Re-entrancy guard for the two-way sheet-state sync (BUG-023).
    private bool _isSyncing;

    public SongPickerSheet()
    {
        InitializeComponent();
        StateChanged += OnSheetStateChanged;
    }

    public bool IsPickerOpen { get => (bool)GetValue(IsPickerOpenProperty); set => SetValue(IsPickerOpenProperty, value); }
    public string Query { get => (string)GetValue(QueryProperty); set => SetValue(QueryProperty, value); }
    public IEnumerable? Results { get => (IEnumerable?)GetValue(ResultsProperty); set => SetValue(ResultsProperty, value); }
    public ICommand? SearchCommand { get => (ICommand?)GetValue(SearchCommandProperty); set => SetValue(SearchCommandProperty, value); }
    public ICommand? PickCommand { get => (ICommand?)GetValue(PickCommandProperty); set => SetValue(PickCommandProperty, value); }
    public ICommand? NoSongCommand { get => (ICommand?)GetValue(NoSongCommandProperty); set => SetValue(NoSongCommandProperty, value); }
    public ICommand? DismissCommand { get => (ICommand?)GetValue(DismissCommandProperty); set => SetValue(DismissCommandProperty, value); }

    private void SyncState()
    {
        if (_isSyncing) return;

        _isSyncing = true;
        try
        {
            if (IsPickerOpen)
            {
                State = SfSheetState.HalfExpanded;
                IsOpen = true;
            }
            else
            {
                Close();
            }
        }
        finally
        {
            _isSyncing = false;
        }
    }

    private void Close()
    {
        IsOpen = false;
        State = SfSheetState.Hidden;
    }

    private void OnSheetStateChanged(object? sender, Syncfusion.Maui.Toolkit.BottomSheet.StateChangedEventArgs e)
    {
        if (_isSyncing) return;

        var closed = e.NewState is SfSheetState.Hidden or SfSheetState.Collapsed;
        if (closed && IsPickerOpen)
        {
            _isSyncing = true;
            try
            {
                DismissCommand?.Execute(null);
                Close();
            }
            finally
            {
                _isSyncing = false;
            }
        }
    }

    private void OnQueryChanged(object? sender, TextChangedEventArgs e) => SearchCommand?.Execute(null);

    private void OnRowTapped(object? sender, TappedEventArgs e)
    {
        if ((sender as BindableObject)?.BindingContext is SongListItemDto song) PickCommand?.Execute(song);
    }

    private void OnNoSongClicked(object? sender, EventArgs e) => NoSongCommand?.Execute(null);

    private void OnCancelClicked(object? sender, EventArgs e) => DismissCommand?.Execute(null);
}
