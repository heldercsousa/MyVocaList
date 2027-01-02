using MyVocaList.Tests.Infrastructure;

namespace MyVocaList.Tests.Architecture;

/// <summary>
/// REQ-VEN-35 — the venue map picker SHALL NOT request the device location. Taps on the map are the only input,
/// so neither platform manifest asks for a location permission.
/// </summary>
public class NoLocationPermissionTests
{
    private static readonly string[] AndroidLocationPermissions =
    [
        "ACCESS_FINE_LOCATION",
        "ACCESS_COARSE_LOCATION",
        "ACCESS_BACKGROUND_LOCATION"
    ];

    // [AC] REQ-VEN-35: the Android manifest requests no location permission and the iOS Info.plist declares no location usage description.
    [Fact]
    public void Manifests_RequestNoLocation()
    {
        var manifest = File.ReadAllText(TestSourcePaths.LocateSource("MyVocaList/Platforms/Android/AndroidManifest.xml"));

        foreach (var permission in AndroidLocationPermissions)
            Assert.DoesNotContain(permission, manifest);

        var plist = File.ReadAllText(TestSourcePaths.LocateSource("MyVocaList/Platforms/iOS/Info.plist"));

        Assert.DoesNotContain("NSLocation", plist);
    }
}
