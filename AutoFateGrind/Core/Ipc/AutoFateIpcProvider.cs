using ECommons.DalamudServices;
using ECommons.EzIpcManager;

namespace AutoFateGrind.Core.Ipc;

// Outward IPC control surface. Endpoints register under the plugin's internal name ("AutoFateGrind") via
// EzIPC and are torn down by ECommonsMain.Dispose, so no manual unregister is needed. Mutating endpoints
// marshal onto the framework thread; every endpoint swallows exceptions so none crosses the IPC boundary.
internal static class AutoFateIpcProvider
{
    public static void Register() => EzIPC.Init(typeof(AutoFateIpcProvider));

    [EzIPC("Control.APIVersion")]
    public static int ApiVersion() => AfgConstants.IpcApiVersion;

    [EzIPC("Control.IsRunning")]
    public static bool IsRunning()
    {
        try
        {
            return Plugin.Instance.Controller.Running;
        }
        catch (Exception ex)
        {
            Svc.Log.Warning(ex, $"{AfgConstants.LogPrefix} IPC IsRunning failed");
            return false;
        }
    }

    [EzIPC("Control.Start")]
    public static bool Start()
        => OnFramework(() => Plugin.Instance.Controller.IpcStart(), false, "Start");

    [EzIPC("Control.StartWith")]
    public static bool StartWith(List<uint>? zones, string? modeId, int? stopValue, int? gearsetIndex, List<uint>? avoidedFates)
        => OnFramework(() => Plugin.Instance.Controller.IpcStartWith(zones, modeId, stopValue, gearsetIndex, avoidedFates), false, "StartWith");

    [EzIPC("Control.Stop")]
    public static void Stop()
        => OnFramework(() => Plugin.Instance.Controller.IpcStop(), "Stop");

    [EzIPC("Control.Toggle")]
    public static bool Toggle()
        => OnFramework(() => Plugin.Instance.Controller.IpcToggle(), false, "Toggle");

    // Runs the work on the framework thread and blocks for its result. RunOnFrameworkThread executes inline
    // when the caller is already on the framework thread, so this does not deadlock for on-thread callers.
    private static T OnFramework<T>(Func<T> work, T fallback, string label)
    {
        try
        {
            return Svc.Framework.RunOnFrameworkThread(work).GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            Svc.Log.Warning(ex, $"{AfgConstants.LogPrefix} IPC {label} failed");
            return fallback;
        }
    }

    private static void OnFramework(Action work, string label)
    {
        try
        {
            Svc.Framework.RunOnFrameworkThread(work).GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            Svc.Log.Warning(ex, $"{AfgConstants.LogPrefix} IPC {label} failed");
        }
    }
}
