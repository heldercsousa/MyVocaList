using MyVocaList.Contracts.Models;
using MyVocaList.UI.Components.TextFields;
using MyVocaList.UI.Models;

namespace MyVocaList.Tests.Unit.Components;

public class AutocompleteFieldLogicTests
{
    private static readonly IMenuOptionSource Source =
        new MenuOptionSource((_, _) => Task.FromResult<IReadOnlyList<AutocompleteSuggestion>>([]));

    private static readonly AutocompleteSuggestion Suggestion = new("John Doe", "JD", null!);

    // [AC] REQ-ACF-12b: read-only is always ReadOnly; REQ-ACF-02: locked with text is Locked;
    // REQ-ACF-05a: locked with blank text is Editable; REQ-ACF-03: unlocked with text is Editable;
    // REQ-ACF-29: with pick-lock opted out, a lock never applies (read-only still wins).
    [Theory]
    [InlineData(true, true, "Don't Cry", true, FieldMode.ReadOnly)]
    [InlineData(true, true, "", true, FieldMode.ReadOnly)]
    [InlineData(true, false, "Don't Cry", true, FieldMode.ReadOnly)]
    [InlineData(true, false, "", true, FieldMode.ReadOnly)]
    [InlineData(false, true, "Johnny Cash", true, FieldMode.Locked)]
    [InlineData(false, true, null, true, FieldMode.Editable)]
    [InlineData(false, true, "", true, FieldMode.Editable)]
    [InlineData(false, true, "   ", true, FieldMode.Editable)]
    [InlineData(false, false, "Johnny Cash", true, FieldMode.Editable)]
    [InlineData(false, true, "Ana Silva", false, FieldMode.Editable)]
    [InlineData(true, true, "x", false, FieldMode.ReadOnly)]
    public void Mode_ResolvesFieldModeFromReadOnlyLockAndText(
        bool isReadOnly, bool isLocked, string? text, bool isPickLockEnabled, object expected)
    {
        var mode = AutocompleteFieldLogic.Mode(isReadOnly, isLocked, text, isPickLockEnabled);

        Assert.Equal(expected, mode);
    }

    // [AC] REQ-ACF-12c: supporting text shows as-is without an error, and is suppressed (or empty) otherwise.
    [Theory]
    [InlineData(false, "Online search unavailable", "Online search unavailable")]
    [InlineData(true, "Online search unavailable", "")]
    [InlineData(false, null, "")]
    public void BottomSupportingText_ShowsTextOnlyWithoutError(bool hasError, string? text, string expected)
    {
        var result = AutocompleteFieldLogic.BottomSupportingText(hasError, text);

        Assert.Equal(expected, result);
    }

    // [AC] REQ-ACF-07: the clear icon shows for editable or locked text; REQ-ACF-12b: never in ReadOnly.
    [Theory]
    [InlineData(FieldMode.Editable, "jo", true)]
    [InlineData(FieldMode.Locked, "Johnny Cash", true)]
    [InlineData(FieldMode.Editable, null, false)]
    [InlineData(FieldMode.Editable, "", false)]
    [InlineData(FieldMode.ReadOnly, "Don't Cry", false)]
    public void ShowClearIcon_ShowsOnlyForEditableOrLockedText(object mode, string? text, bool expected)
    {
        var result = AutocompleteFieldLogic.ShowClearIcon((FieldMode)mode, text);

        Assert.Equal(expected, result);
    }

    // [AC] REQ-ACF-13: a trimmed query at or above the minimum local length requests options, below it never;
    // REQ-ACF-04: locked never; REQ-ACF-12a: search disabled never; REQ-ACF-12b: read-only never;
    // REQ-ACF-11: no source never.
    [Theory]
    [InlineData(FieldMode.Editable, true, true, "ab", true)]
    [InlineData(FieldMode.Editable, true, true, " ab ", true)]
    [InlineData(FieldMode.Editable, true, true, null, false)]
    [InlineData(FieldMode.Editable, true, true, "", false)]
    [InlineData(FieldMode.Editable, true, true, "a", false)]
    [InlineData(FieldMode.Editable, true, true, " a", false)]
    [InlineData(FieldMode.Editable, true, true, "a ", false)]
    [InlineData(FieldMode.Editable, true, true, "   ", false)]
    [InlineData(FieldMode.Editable, true, true, "  a", false)]
    [InlineData(FieldMode.Editable, true, true, "a  ", false)]
    [InlineData(FieldMode.Editable, true, true, "a\t", false)]
    [InlineData(FieldMode.Editable, true, true, " an ", true)]
    [InlineData(FieldMode.Locked, true, true, "Johnny Cash", false)]
    [InlineData(FieldMode.Editable, false, true, "ab", false)]
    [InlineData(FieldMode.ReadOnly, true, true, "ab", false)]
    [InlineData(FieldMode.Editable, true, false, "ab", false)]
    public void ShouldRequestOptions_OnlyForSearchableEditableQueryAtMinimumLength(
        object mode, bool isSearchEnabled, bool hasSource, string? query, bool expected)
    {
        var result = AutocompleteFieldLogic.ShouldRequestOptions((FieldMode)mode, isSearchEnabled, hasSource ? Source : null, query);

        Assert.Equal(expected, result);
    }

    // [AC] REQ-ACF-11: selecting an AutocompleteSuggestion routes to Select; (b) null or a non-suggestion routes to None.
    [Theory]
    [MemberData(nameof(PickRouteCases))]
    public void RoutePick_SuggestionSelectsOtherwiseNone(object? selectedItem, object expected)
    {
        var route = AutocompleteFieldLogic.RoutePick(selectedItem);

        Assert.Equal(expected, route);
    }

    public static TheoryData<object?, object> PickRouteCases => new()
    {
        { new AutocompleteSuggestion("John Doe", "JD", null!), PickRoute.Select },
        { null, PickRoute.None },
        { "text", PickRoute.None },
        { 42, PickRoute.None },
    };

    // [AC] REQ-ACF-01: a Select route locks the field, a None route does not; REQ-ACF-29: opting out of pick-lock never locks.
    [Theory]
    [InlineData(PickRoute.Select, true, true)]
    [InlineData(PickRoute.None, true, false)]
    [InlineData(PickRoute.Select, false, false)]
    [InlineData(PickRoute.None, false, false)]
    public void LockAfterPick_LocksOnlyOnSelectWithPickLockEnabled(object route, bool isPickLockEnabled, bool expected)
    {
        var result = AutocompleteFieldLogic.LockAfterPick((PickRoute)route, isPickLockEnabled);

        Assert.Equal(expected, result);
    }

    // [AC] REQ-ACF-17: blur is forwarded only when there is no pick and the field is editable;
    // REQ-ACF-11: a selected item or a locked/read-only field never forwards it;
    // REQ-ACF-30: the component's own pick blur is not forwarded, a real blur after a pick-then-edit is.
    [Theory]
    [InlineData(false, FieldMode.Editable, false, true)]
    [InlineData(true, FieldMode.Editable, false, false)]
    [InlineData(false, FieldMode.Locked, false, false)]
    [InlineData(false, FieldMode.ReadOnly, false, false)]
    [InlineData(false, FieldMode.Editable, true, false)]
    public void ShouldForwardBlur_ForwardsOnlyRealEditableBlurWithoutPick(
        bool hasSelectedItem, object mode, bool isPickBlur, bool expected)
    {
        var result = AutocompleteFieldLogic.ShouldForwardBlur(hasSelectedItem ? Suggestion : null, (FieldMode)mode, isPickBlur);

        Assert.Equal(expected, result);
    }

    // [AC] REQ-ACF-25: a request for the text written after a pick (the picked name, ignoring spacing) is an echo;
    // with no routed pick there is no echo; a query that differs from the picked text is not an echo.
    [Theory]
    [InlineData("Helder Sousa", "Helder Sousa", true)]
    [InlineData("  Helder   Sousa ", "Helder Sousa", true)]
    [InlineData("Helder Sousa", "  Helder Sousa  ", true)]
    [InlineData("Helder Sousa", null, false)]
    [InlineData("Helder Sousa Silva", "Helder Sousa", false)]
    public void IsPickEcho_MatchesOnlyTheTextWrittenAtPick(string query, string? textAtPick, bool expected)
    {
        var result = AutocompleteFieldLogic.IsPickEcho(query, textAtPick);

        Assert.Equal(expected, result);
    }

    // [AC] REQ-ACF-31: a null or empty result keeps the menu closed (no "Not found" row); at least one option opens it.
    [Theory]
    [InlineData(true, 0, false)]
    [InlineData(false, 0, false)]
    [InlineData(false, 1, true)]
    public void ShowsMenu_OpensOnlyWhenThereIsAnOption(bool isNull, int count, bool expected)
    {
        var options = isNull ? null : Enumerable.Repeat(Suggestion, count).ToList();

        var result = AutocompleteFieldLogic.ShowsMenu(options);

        Assert.Equal(expected, result);
    }
}
