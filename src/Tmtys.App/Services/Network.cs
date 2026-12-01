namespace Tmtys.App.Services;

/// <summary>
/// The Online/Offline sign. The program starts Offline every time. Online is only needed to send a report,
/// and it lasts until the program closes. Nothing goes online by itself.
/// </summary>
public static class Network
{
    public static bool Online { get; private set; }

    public static event Action? Changed;

    public static void Set(bool online)
    {
        if (Online == online) return;
        Online = online;
        Log.Info("Network: " + (online ? "Online" : "Offline"));
        Changed?.Invoke();
    }
}
