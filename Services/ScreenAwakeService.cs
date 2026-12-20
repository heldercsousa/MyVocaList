using Microsoft.Maui.Devices;
using MyVocaList.Domain.ServicesInterfaces;

namespace MyVocaList.Services;

/// <summary>Platform wrapper over <see cref="DeviceDisplay"/>; no logic, so no unit test (Level C).</summary>
public sealed class ScreenAwakeService : IScreenAwakeService
{
    /// <inheritdoc />
    public void SetKeepScreenOn(bool on) => DeviceDisplay.Current.KeepScreenOn = on;
}
