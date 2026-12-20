using System.Windows.Input;
using Syncfusion.Maui.Toolkit.BottomSheet;
using SfSheetState = Syncfusion.Maui.Toolkit.BottomSheet.BottomSheetState;

namespace MyVocaList.UI.Components.Sheets;

/// <summary>
/// The Ready-check question of the live queue. Bind <see cref="IsReadyCheckOpen"/> to the ViewModel's
/// <c>IsReadyCheckSheetOpen</c>, <see cref="MoveToEndCommand"/> to <c>MoveToEndCommand</c> and
/// <see cref="DismissCommand"/> to <c>DismissReadyCheckCommand</c>. The scrim and a drag down count as dismissal.
/// </summary>
public partial class ReadyCheckSheet : SfBottomSheet
{
    public static readonly BindableProperty IsReadyCheckOpenProperty = BindableProperty.Create(
        nameof(IsReadyCheckOpen), typeof(bool), typeof(ReadyCheckSheet), false,
        propertyChanged: (b, _, _) => ((ReadyCheckSheet)b).SyncState());

    public static readonly BindableProperty MoveToEndCommandProperty = BindableProperty.Create(
        nameof(MoveToEndCommand), typeof(ICommand), typeof(ReadyCheckSheet));

    public static readonly BindableProperty DismissCommandProperty = BindableProperty.Create(
        nameof(DismissCommand), typeof(ICommand), typeof(ReadyCheckSheet));

    // Re-entrancy guard for the two-way sheet-state sync (BUG-023).
    private bool _isSyncing;

    public ReadyCheckSheet()
    {
        InitializeComponent();
        StateChanged += OnSheetStateChanged;
    }

    public bool IsReadyCheckOpen
    {
        get => (bool)GetValue(IsReadyCheckOpenProperty);
        set => SetValue(IsReadyCheckOpenProperty, value);
    }

    public ICommand MoveToEndCommand
    {
        get => (ICommand)GetValue(MoveToEndCommandProperty);
        set => SetValue(MoveToEndCommandProperty, value);
    }

    public ICommand DismissCommand
    {
        get => (ICommand)GetValue(DismissCommandProperty);
        set => SetValue(DismissCommandProperty, value);
    }

    private void SyncState()
    {
        if (_isSyncing) return;

        _isSyncing = true;
        try
        {
            if (IsReadyCheckOpen)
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
        if (closed && IsReadyCheckOpen)
        {
            _isSyncing = true;
            try
            {
                DismissCommand?.Execute("TapOutside");
                Close();
            }
            finally
            {
                _isSyncing = false;
            }
        }
    }

    private void OnMoveClicked(object? sender, EventArgs e) => MoveToEndCommand?.Execute(null);

    private void OnCancelClicked(object? sender, EventArgs e) => DismissCommand?.Execute("Cancel");
}
