using System.Windows.Input;
using Syncfusion.Maui.Toolkit.BottomSheet;
using SfSheetState = Syncfusion.Maui.Toolkit.BottomSheet.BottomSheetState;

namespace MyVocaList.UI.Components.Sheets;

/// <summary>
/// Asks the admin to confirm ending the event (REQ-QUEUE-09). Set <see cref="IsQuestionOpen"/> to show it; the scrim
/// or a drag down counts as cancel.
/// </summary>
public partial class EndEventConfirmSheet : SfBottomSheet
{
    public static readonly BindableProperty IsQuestionOpenProperty = BindableProperty.Create(
        nameof(IsQuestionOpen), typeof(bool), typeof(EndEventConfirmSheet), false,
        propertyChanged: (b, _, _) => ((EndEventConfirmSheet)b).SyncState());

    public static readonly BindableProperty ConfirmCommandProperty = BindableProperty.Create(
        nameof(ConfirmCommand), typeof(ICommand), typeof(EndEventConfirmSheet));

    public static readonly BindableProperty CancelCommandProperty = BindableProperty.Create(
        nameof(CancelCommand), typeof(ICommand), typeof(EndEventConfirmSheet));

    // Re-entrancy guard for the two-way sheet-state sync (BUG-023).
    private bool _isSyncing;

    public EndEventConfirmSheet()
    {
        InitializeComponent();
        StateChanged += OnSheetStateChanged;
    }

    public bool IsQuestionOpen
    {
        get => (bool)GetValue(IsQuestionOpenProperty);
        set => SetValue(IsQuestionOpenProperty, value);
    }

    public ICommand ConfirmCommand
    {
        get => (ICommand)GetValue(ConfirmCommandProperty);
        set => SetValue(ConfirmCommandProperty, value);
    }

    public ICommand CancelCommand
    {
        get => (ICommand)GetValue(CancelCommandProperty);
        set => SetValue(CancelCommandProperty, value);
    }

    private void SyncState()
    {
        if (_isSyncing) return;

        _isSyncing = true;
        try
        {
            if (IsQuestionOpen)
            {
                State = SfSheetState.HalfExpanded;
                IsOpen = true;
            }
            else
            {
                IsOpen = false;
                State = SfSheetState.Hidden;
            }
        }
        finally
        {
            _isSyncing = false;
        }
    }

    private void OnSheetStateChanged(object? sender, Syncfusion.Maui.Toolkit.BottomSheet.StateChangedEventArgs e)
    {
        if (_isSyncing) return;

        var closed = e.NewState is SfSheetState.Hidden or SfSheetState.Collapsed;
        if (closed && IsQuestionOpen) CancelCommand?.Execute(null);
    }

    private void OnConfirmClicked(object? sender, EventArgs e) => ConfirmCommand?.Execute(null);

    private void OnCancelClicked(object? sender, EventArgs e) => CancelCommand?.Execute(null);
}
