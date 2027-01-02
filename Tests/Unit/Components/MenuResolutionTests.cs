using MyVocaList.UI.Components.Menus;

namespace MyVocaList.Tests.Unit.Components;

public class MenuResolutionTests
{
    // [AC] REQ-OVFM-20: an explicit menu wins over any ancestor host menu; without one, the nearest ancestor host's menu
    // is used; a host with no menu is skipped for the next one; with neither, the result is null.
    [Theory]
    [MemberData(nameof(ResolveCases))]
    public void Resolve_ExplicitThenNearestHostWithMenu(string? explicitMenu, string[] ancestorNames, string? expected)
    {
        object[] ancestors = ancestorNames;

        var resolved = MenuResolution.Resolve<string>(explicitMenu, ancestors, HostMenuOf);

        Assert.Equal(expected, resolved);
    }

    public static TheoryData<string?, string[], string?> ResolveCases => new()
    {
        { "explicit", new[] { "host-a" }, "explicit" },
        { null, new[] { "host-near", "host-far" }, "menu-near" },
        { null, new[] { "host-empty", "host-far" }, "menu-far" },
        { null, new[] { "host-empty", "not-a-host" }, null },
    };

    private static string? HostMenuOf(object ancestor) => ancestor switch
    {
        "host-near" => "menu-near",
        "host-far" => "menu-far",
        _ => null,
    };
}
