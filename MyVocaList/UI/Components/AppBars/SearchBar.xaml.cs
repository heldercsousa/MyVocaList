namespace MyVocaList.UI.Components.AppBars;

/// <summary>
/// MD3 "Search bar" (standalone/docked): persistent 56dp pill search input rendered inside
/// page content (not Shell.TitleView). No back arrow, no BackCommand, no auto-focus —
/// hardware/gesture back never touches search state.
/// </summary>
/// <remarks>
/// Subclasses <see cref="AppBarBase"/> for the shared IsElevated property, which does not change
/// this bar: MD3 keeps it SurfaceContainerHigh. Action1–3 slots are unused.
/// Name deliberately collides with stock Microsoft.Maui.Controls.SearchBar (MD3-name fidelity;
/// the stock control is never used in this codebase) — always use the appbars: prefix in XAML.
/// </remarks>
public partial class SearchBar : AppBarBase
{
    private const double UnfocusedHorizontalMargin = 24;
    private const double FocusedHorizontalMargin = 12;
    private const double VerticalMargin = 8;

    // ── SearchText ─────────────────────────────────────────────────────────

    public static readonly BindableProperty SearchTextProperty =
        BindableProperty.Create(nameof(SearchText), typeof(string), typeof(SearchBar), string.Empty,
            BindingMode.TwoWay);

    public string SearchText
    {
        get => (string)GetValue(SearchTextProperty);
        set => SetValue(SearchTextProperty, value);
    }

    // ── Placeholder ────────────────────────────────────────────────────────

    public static readonly BindableProperty PlaceholderProperty =
        BindableProperty.Create(nameof(Placeholder), typeof(string), typeof(SearchBar), "Search...");

    public string Placeholder
    {
        get => (string)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    // ── Constructor ────────────────────────────────────────────────────────

    public SearchBar()
    {
        InitializeComponent();

        // The keyboard's Search key ends typing.
        searchEdit.Completed += (_, _) => ClearSearchFocus();

        // Focus is raised by the inner Entry; it does not bubble up to SearchInputField.
        if (searchEdit.Content is VisualElement entry)
        {
            entry.Focused += (_, _) => SetHorizontalMargin(FocusedHorizontalMargin);
            entry.Unfocused += (_, _) => SetHorizontalMargin(UnfocusedHorizontalMargin);
        }
    }

    // ── AppBarBase implementation ──────────────────────────────────────────

    /// <summary>Drops focus from the search entry and closes the keyboard (selection start, Search key).</summary>
    public void ClearSearchFocus()
    {
        searchEdit.Unfocus();
        if (searchEdit.Content is Entry entry)
        {
            _ = entry.HideSoftInputAsync(CancellationToken.None);
            entry.Unfocus();
        }
    }

    private void SetHorizontalMargin(double horizontal) =>
        container.Margin = new Thickness(horizontal, VerticalMargin);

    /// <summary>No-op: the MD3 search bar keeps its colour when content scrolls under it.</summary>
    protected override void UpdateContainerColor()
    {
    }
}
