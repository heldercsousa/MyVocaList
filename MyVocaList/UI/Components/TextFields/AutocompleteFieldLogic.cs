using MyVocaList.Contracts.Models;
using MyVocaList.Domain.Constants;
using MyVocaList.Extensions.Strings;
using MyVocaList.UI.Models;

namespace MyVocaList.UI.Components.TextFields;

/// <summary>
/// The current interaction mode of a shared autocomplete field. See `design.md § 4`.
/// </summary>
internal enum FieldMode
{
    /// <summary>The field accepts free text input and triggers search.</summary>
    Editable,

    /// <summary>A value is picked and locked; only a clear action re-opens the field.</summary>
    Locked,

    /// <summary>The field is read-only regardless of lock state.</summary>
    ReadOnly
}

/// <summary>
/// The routing decision made when the underlying selection changes. See `design.md § 4`.
/// </summary>
internal enum PickRoute
{
    /// <summary>No pick occurred; no lock transition.</summary>
    None,

    /// <summary>A suggestion was picked; the field should lock.</summary>
    Select
}

/// <summary>
/// Pure decision rules for the shared autocomplete field (`AutocompleteField`).
/// No component-library or MAUI types are referenced here — see `design.md § 4`.
/// </summary>
internal static class AutocompleteFieldLogic
{
    /// <summary>Height of a two-line menu row: 72 (MD3 two-line item), or more when large text needs it.</summary>
    public static double DropDownRowHeight(double fontScale) => Math.Max(72, 16 + 40 * fontScale);

    /// <summary>
    /// Computes the current <see cref="FieldMode"/>. With <paramref name="isPickLockEnabled"/> false the
    /// lock flag is ignored, so only read-only wins over Editable. REQ-ACF-02, -03, -05a, -12b, -29.
    /// </summary>
    internal static FieldMode Mode(bool isReadOnly, bool isLocked, string? text, bool isPickLockEnabled = true) =>
        isReadOnly
            ? FieldMode.ReadOnly
            : isPickLockEnabled && isLocked && !string.IsNullOrWhiteSpace(text)
                ? FieldMode.Locked
                : FieldMode.Editable;

    /// <summary>Computes the supporting text shown below the field. REQ-ACF-12c.</summary>
    internal static string BottomSupportingText(bool hasError, string? supportingText) =>
        hasError ? string.Empty : supportingText ?? string.Empty;

    /// <summary>Decides whether the clear icon is shown. REQ-ACF-07, -12b.</summary>
    internal static bool ShowClearIcon(FieldMode mode, string? text) =>
        mode != FieldMode.ReadOnly && !string.IsNullOrEmpty(text);

    /// <summary>
    /// The search text: edge-trimmed, inner whitespace runs collapsed to one space (app-wide helper,
    /// never a local re-implementation). Whitespace only; no case or diacritic folding (HARD RULE).
    /// REQ-ACF-13 (a)(b).
    /// </summary>
    internal static string SearchQuery(string? text) => (text ?? string.Empty).NormalizeSearchQuery();

    /// <summary>Decides whether a search request should be issued. REQ-ACF-04, -11, -12a, -12b, -13.</summary>
    internal static bool ShouldRequestOptions(FieldMode mode, bool isSearchEnabled, IMenuOptionSource? source, string? query) =>
        source != null
        && isSearchEnabled
        && mode == FieldMode.Editable
        && SearchQuery(query).Length >= SearchConstants.MinimumLocalQueryLength;

    /// <summary>
    /// Decides whether a request is the echo of a pick: its normalised query equals the normalised text the
    /// pick left in the editor. Such a request is for the picked name the consumer wrote, not for user
    /// input, so no search runs for it. The caller clears the pick text on the first real keystroke. REQ-ACF-25.
    /// </summary>
    internal static bool IsPickEcho(string? query, string? textAtPick) =>
        textAtPick is not null && SearchQuery(query) == SearchQuery(textAtPick);

    /// <summary>Routes a selection-changed value to a pick decision. REQ-ACF-11.</summary>
    internal static PickRoute RoutePick(object? selectedItem) =>
        selectedItem is AutocompleteSuggestion ? PickRoute.Select : PickRoute.None;

    /// <summary>Decides whether a pick should lock the field. REQ-ACF-01, -29.</summary>
    internal static bool LockAfterPick(PickRoute route, bool isPickLockEnabled = true) =>
        isPickLockEnabled && route == PickRoute.Select;

    /// <summary>
    /// Decides whether a blur event should be forwarded. <paramref name="isPickBlur"/> is true for the one
    /// blur the component causes itself after a pick (REQ-ACF-30c), which is never a blur without pick.
    /// REQ-ACF-11, -12b, -17, -30.
    /// </summary>
    internal static bool ShouldForwardBlur(object? selectedItem, FieldMode mode, bool isPickBlur = false) =>
        !isPickBlur && selectedItem is null && mode == FieldMode.Editable;

    /// <summary>
    /// Decides whether a search result opens the drop-down. A null or empty result keeps the menu closed, so
    /// the field never shows its "Not found" row. REQ-ACF-31.
    /// </summary>
    internal static bool ShowsMenu(IReadOnlyList<AutocompleteSuggestion>? options) => options is { Count: > 0 };
}

/// <summary>Raises "editing ended" once per focus session.</summary>
internal sealed class AutocompleteEditingSession
{
    private bool _isEditing;

    public void Start() => _isEditing = true;

    public bool TryEnd(bool isEditorFocused, bool isDropDownOpen)
    {
        if (!_isEditing || isEditorFocused || isDropDownOpen)
            return false;

        _isEditing = false;
        return true;
    }
}
