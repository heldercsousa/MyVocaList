namespace MyVocaList.UI.Services;

/// <summary>Closes the soft keyboard and drops input focus, so a bottom sheet is not opened under the keyboard.</summary>
public static class SoftKeyboard
{
    /// <summary>Call on the UI thread, before opening the sheet.</summary>
    /// <param name="page">The page whose input has the focus.</param>
    public static void Dismiss(Page page)
    {
#if ANDROID
        // Hidden through the activity window, not through one input: the focused EditText can be a native view inside a
        // third-party control that is not part of the MAUI visual tree. Done first, while the focus is still in place.
        var activity = Platform.CurrentActivity;
        var nativeFocus = activity?.CurrentFocus;
        if (activity?.GetSystemService(Android.Content.Context.InputMethodService)
                is Android.Views.InputMethods.InputMethodManager inputMethodManager)
        {
            inputMethodManager.HideSoftInputFromWindow(
                (nativeFocus ?? activity.Window?.DecorView)?.WindowToken,
                Android.Views.InputMethods.HideSoftInputFlags.None);
        }
#endif

        foreach (var element in page.GetVisualTreeDescendants().OfType<VisualElement>().Where(e => e.IsFocused).ToList())
            element.Unfocus();

#if ANDROID
        nativeFocus?.ClearFocus();
#elif IOS
        (page.Handler?.PlatformView as UIKit.UIView)?.EndEditing(true);
#endif
    }
}
