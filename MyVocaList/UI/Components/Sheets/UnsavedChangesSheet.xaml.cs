using System.Windows.Input;
using Syncfusion.Maui.Toolkit.BottomSheet;
using SfSheetState = Syncfusion.Maui.Toolkit.BottomSheet.BottomSheetState;

namespace MyVocaList.UI.Components.Sheets;

/// <summary>
/// Asks whether to discard the changes of a form. Set <see cref="IsQuestionOpen"/> to show it; Back is the page's job
/// (execute <see cref="KeepEditingCommand"/>), the scrim and a drag down count as keep editing. The default texts are
/// <see cref="LeaveQuestion.DiscardChanges"/>.
/// </summary>
public partial class UnsavedChangesSheet : SfBottomSheet
{
    public static readonly BindableProperty IsQuestionOpenProperty = BindableProperty.Create(
        nameof(IsQuestionOpen), typeof(bool), typeof(UnsavedChangesSheet), false,
        propertyChanged: (b, _, _) => ((UnsavedChangesSheet)b).SyncState());

    public static readonly BindableProperty TitleTextProperty = BindableProperty.Create(
        nameof(TitleText), typeof(string), typeof(UnsavedChangesSheet), LeaveQuestion.DiscardChanges.Title,
        propertyChanged: (b, _, n) => ((UnsavedChangesSheet)b).titleLabel.Text = (string)n);

    public static readonly BindableProperty MessageTextProperty = BindableProperty.Create(
        nameof(MessageText), typeof(string), typeof(UnsavedChangesSheet), LeaveQuestion.DiscardChanges.Message,
        propertyChanged: (b, _, n) => ((UnsavedChangesSheet)b).messageLabel.Text = (string)n);

    public static readonly BindableProperty DiscardTextProperty = BindableProperty.Create(
        nameof(DiscardText), typeof(string), typeof(UnsavedChangesSheet), LeaveQuestion.DiscardChanges.DiscardText,
        propertyChanged: (b, _, n) => ((UnsavedChangesSheet)b).discardButton.Text = (string)n);

    public static readonly BindableProperty KeepTextProperty = BindableProperty.Create(
        nameof(KeepText), typeof(string), typeof(UnsavedChangesSheet), LeaveQuestion.DiscardChanges.KeepText,
        propertyChanged: (b, _, n) => ((UnsavedChangesSheet)b).keepButton.Text = (string)n);

    public static readonly BindableProperty DiscardCommandProperty = BindableProperty.Create(
        nameof(DiscardCommand), typeof(ICommand), typeof(UnsavedChangesSheet));

    public static readonly BindableProperty KeepEditingCommandProperty = BindableProperty.Create(
        nameof(KeepEditingCommand), typeof(ICommand), typeof(UnsavedChangesSheet));

    // Re-entrancy guard for the two-way sheet-state sync (BUG-023).
    private bool _isSyncing;

    public UnsavedChangesSheet()
    {
        InitializeComponent();
        titleLabel.Text = TitleText;
        messageLabel.Text = MessageText;
        discardButton.Text = DiscardText;
        keepButton.Text = KeepText;
        StateChanged += OnSheetStateChanged;
    }

    public bool IsQuestionOpen
    {
        get => (bool)GetValue(IsQuestionOpenProperty);
        set => SetValue(IsQuestionOpenProperty, value);
    }

    public string TitleText
    {
        get => (string)GetValue(TitleTextProperty);
        set => SetValue(TitleTextProperty, value);
    }

    public string MessageText
    {
        get => (string)GetValue(MessageTextProperty);
        set => SetValue(MessageTextProperty, value);
    }

    public string DiscardText
    {
        get => (string)GetValue(DiscardTextProperty);
        set => SetValue(DiscardTextProperty, value);
    }

    public string KeepText
    {
        get => (string)GetValue(KeepTextProperty);
        set => SetValue(KeepTextProperty, value);
    }

    public ICommand DiscardCommand
    {
        get => (ICommand)GetValue(DiscardCommandProperty);
        set => SetValue(DiscardCommandProperty, value);
    }

    public ICommand KeepEditingCommand
    {
        get => (ICommand)GetValue(KeepEditingCommandProperty);
        set => SetValue(KeepEditingCommandProperty, value);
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

    // BUG-094 (REQ-MSRC-22): the scrim or a drag down = keep editing.
    private void OnSheetStateChanged(object? sender, Syncfusion.Maui.Toolkit.BottomSheet.StateChangedEventArgs e)
    {
        if (_isSyncing) return;

        var closed = e.NewState is SfSheetState.Hidden or SfSheetState.Collapsed;
        if (closed && IsQuestionOpen)
        {
            _isSyncing = true;
            try
            {
                KeepEditingCommand?.Execute(null);
                Close();
            }
            finally
            {
                _isSyncing = false;
            }
        }
    }

    private void OnDiscardClicked(object? sender, EventArgs e) => DiscardCommand?.Execute(null);

    private void OnKeepClicked(object? sender, EventArgs e) => KeepEditingCommand?.Execute(null);
}
