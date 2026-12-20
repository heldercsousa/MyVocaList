using System.Windows.Input;
using MyVocaList.UI.Models;
using Syncfusion.Maui.Toolkit.BottomSheet;
using SfSheetState = Syncfusion.Maui.Toolkit.BottomSheet.BottomSheetState;

namespace MyVocaList.UI.Components.Sheets;

/// <summary>
/// The Add-singer picker of the live queue (REQ-QUEUE-25, 26, 27, 27a). Bind <see cref="IsAddSingerOpen"/> to
/// <c>AddSingerSheetViewModel.IsOpen</c>, <see cref="TypedName"/> (two-way) to <c>TypedName</c>, <see cref="OptionSource"/>,
/// <see cref="SelectCommand"/>, <see cref="AddTypedNameCommand"/>, <see cref="OffersAddTypedName"/>,
/// <see cref="AddTypedNameText"/>, <see cref="Message"/> to the same-named ViewModel members and
/// <see cref="DismissCommand"/> to <c>CloseCommand</c>. The scrim and a drag down count as dismissal.
/// </summary>
public partial class AddSingerSheet : SfBottomSheet
{
    public static readonly BindableProperty IsAddSingerOpenProperty = BindableProperty.Create(
        nameof(IsAddSingerOpen), typeof(bool), typeof(AddSingerSheet), false,
        propertyChanged: (b, _, _) => ((AddSingerSheet)b).SyncState());

    public static readonly BindableProperty TypedNameProperty = BindableProperty.Create(
        nameof(TypedName), typeof(string), typeof(AddSingerSheet), string.Empty, BindingMode.TwoWay,
        propertyChanged: (b, _, n) => ((AddSingerSheet)b).nameField.Text = (string)n);

    public static readonly BindableProperty OptionSourceProperty = BindableProperty.Create(
        nameof(OptionSource), typeof(IMenuOptionSource), typeof(AddSingerSheet),
        propertyChanged: (b, _, n) => ((AddSingerSheet)b).nameField.OptionSource = (IMenuOptionSource)n);

    public static readonly BindableProperty SelectCommandProperty = BindableProperty.Create(
        nameof(SelectCommand), typeof(ICommand), typeof(AddSingerSheet),
        propertyChanged: (b, _, n) => ((AddSingerSheet)b).nameField.SelectCommand = (ICommand)n);

    public static readonly BindableProperty AddTypedNameCommandProperty = BindableProperty.Create(
        nameof(AddTypedNameCommand), typeof(ICommand), typeof(AddSingerSheet));

    public static readonly BindableProperty OffersAddTypedNameProperty = BindableProperty.Create(
        nameof(OffersAddTypedName), typeof(bool), typeof(AddSingerSheet), false,
        propertyChanged: (b, _, n) => ((AddSingerSheet)b).addTypedButton.IsVisible = (bool)n);

    public static readonly BindableProperty AddTypedNameTextProperty = BindableProperty.Create(
        nameof(AddTypedNameText), typeof(string), typeof(AddSingerSheet), string.Empty,
        propertyChanged: (b, _, n) => ((AddSingerSheet)b).addTypedButton.Text = (string)n);

    public static readonly BindableProperty MessageProperty = BindableProperty.Create(
        nameof(Message), typeof(string), typeof(AddSingerSheet), string.Empty,
        propertyChanged: (b, _, n) =>
        {
            var sheet = (AddSingerSheet)b;
            sheet.messageLabel.Text = (string)n;
            sheet.messageLabel.IsVisible = !string.IsNullOrEmpty((string)n);
        });

    public static readonly BindableProperty DismissCommandProperty = BindableProperty.Create(
        nameof(DismissCommand), typeof(ICommand), typeof(AddSingerSheet));

    // Re-entrancy guard for the two-way sheet-state sync (BUG-023).
    private bool _isSyncing;

    public AddSingerSheet()
    {
        InitializeComponent();
        StateChanged += OnSheetStateChanged;
        nameField.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(nameField.Text) && TypedName != nameField.Text)
                TypedName = nameField.Text;
        };
    }

    public bool IsAddSingerOpen
    {
        get => (bool)GetValue(IsAddSingerOpenProperty);
        set => SetValue(IsAddSingerOpenProperty, value);
    }

    public string TypedName
    {
        get => (string)GetValue(TypedNameProperty);
        set => SetValue(TypedNameProperty, value);
    }

    public IMenuOptionSource OptionSource
    {
        get => (IMenuOptionSource)GetValue(OptionSourceProperty);
        set => SetValue(OptionSourceProperty, value);
    }

    public ICommand SelectCommand
    {
        get => (ICommand)GetValue(SelectCommandProperty);
        set => SetValue(SelectCommandProperty, value);
    }

    public ICommand AddTypedNameCommand
    {
        get => (ICommand)GetValue(AddTypedNameCommandProperty);
        set => SetValue(AddTypedNameCommandProperty, value);
    }

    public bool OffersAddTypedName
    {
        get => (bool)GetValue(OffersAddTypedNameProperty);
        set => SetValue(OffersAddTypedNameProperty, value);
    }

    public string AddTypedNameText
    {
        get => (string)GetValue(AddTypedNameTextProperty);
        set => SetValue(AddTypedNameTextProperty, value);
    }

    public string Message
    {
        get => (string)GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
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
            if (IsAddSingerOpen)
            {
                nameField.Text = TypedName;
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
        if (closed && IsAddSingerOpen)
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

    private void OnAddTypedClicked(object? sender, EventArgs e) => AddTypedNameCommand?.Execute(null);

    private void OnCancelClicked(object? sender, EventArgs e) => DismissCommand?.Execute(null);
}
