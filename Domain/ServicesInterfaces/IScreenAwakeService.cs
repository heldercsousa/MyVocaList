namespace MyVocaList.Domain.ServicesInterfaces;

/// <summary>Keeps the device screen on while the live queue is open (REQ-QUEUE-43).</summary>
public interface IScreenAwakeService
{
    /// <summary>Turns the keep-screen-on behavior on or off.</summary>
    void SetKeepScreenOn(bool on);
}
