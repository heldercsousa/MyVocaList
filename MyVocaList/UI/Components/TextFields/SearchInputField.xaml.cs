using System.Windows.Input;

namespace MyVocaList.UI.Components.TextFields;

/// <summary>
/// Borderless search input built from stock MAUI (<see cref="ContentView"/> around an <see cref="Entry"/>).
/// Used inside the search bars, where <c>SfTextInputLayout</c> fails.
/// </summary>
public partial class SearchInputField : ContentView
{
    public static readonly BindableProperty TextProperty = BindableProperty.Create(
        nameof(Text), typeof(string), typeof(SearchInputField), string.Empty, BindingMode.TwoWay);

    public static readonly BindableProperty PlaceholderProperty = BindableProperty.Create(
        nameof(Placeholder), typeof(string), typeof(SearchInputField), string.Empty);

    public static readonly BindableProperty KeyboardProperty = BindableProperty.Create(
        nameof(Keyboard), typeof(Keyboard), typeof(SearchInputField), Keyboard.Default);

    public static readonly BindableProperty ReturnCommandProperty = BindableProperty.Create(
        nameof(ReturnCommand), typeof(ICommand), typeof(SearchInputField), null);

    public static readonly BindableProperty ClearButtonVisibilityProperty = BindableProperty.Create(
        nameof(ClearButtonVisibility), typeof(ClearButtonVisibility), typeof(SearchInputField),
        ClearButtonVisibility.Never);

    /// <summary>Backs <see cref="ReturnType"/>.</summary>
    public static readonly BindableProperty ReturnTypeProperty = BindableProperty.Create(
        nameof(ReturnType), typeof(ReturnType), typeof(SearchInputField), ReturnType.Default);

    public SearchInputField()
    {
        InitializeComponent();
    }

    /// <summary>The action key shown on the soft keyboard (for example <see cref="ReturnType.Search"/>), forwarded to the inner Entry.</summary>
    public ReturnType ReturnType
    {
        get => (ReturnType)GetValue(ReturnTypeProperty);
        set => SetValue(ReturnTypeProperty, value);
    }

    /// <summary>Raised when the user finishes input (return key), forwarded from the inner Entry.</summary>
    public event EventHandler? Completed;

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public string Placeholder
    {
        get => (string)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    public Keyboard Keyboard
    {
        get => (Keyboard)GetValue(KeyboardProperty);
        set => SetValue(KeyboardProperty, value);
    }

    public ICommand? ReturnCommand
    {
        get => (ICommand?)GetValue(ReturnCommandProperty);
        set => SetValue(ReturnCommandProperty, value);
    }

    public ClearButtonVisibility ClearButtonVisibility
    {
        get => (ClearButtonVisibility)GetValue(ClearButtonVisibilityProperty);
        set => SetValue(ClearButtonVisibilityProperty, value);
    }

    private void OnEntryCompleted(object? sender, EventArgs e) => Completed?.Invoke(this, e);
}

/// <summary>
/// Entry used only inside <see cref="SearchInputField"/>. The subclass lets a handler mapping strip the native
/// Android underline for this control alone, leaving every other <see cref="Entry"/> in the app untouched.
/// </summary>
public sealed class SearchInputFieldEntry : Entry
{
    static SearchInputFieldEntry()
    {
        Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping(
            nameof(SearchInputFieldEntry),
            static (handler, view) =>
            {
                if (view is not SearchInputFieldEntry)
                {
                    return;
                }
#if ANDROID
                handler.PlatformView.Background = null;
#elif IOS || MACCATALYST
                handler.PlatformView.BorderStyle = UIKit.UITextBorderStyle.None;
#endif
            });
    }
}
