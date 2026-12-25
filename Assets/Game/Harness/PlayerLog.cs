using UnityEngine;

namespace Hardscope
{
    /// <summary>
    /// Makes ~/Library/Logs/Hardscope/HARDSCOPE/Player.log worth sending by hand: it starts with what the Mac is, plain messages come without a call stack, and an error that repeats every frame cannot fill the disk.
    /// Nothing leaves the Mac by itself.
    /// </summary>
    static class PlayerLog
    {
        const int MostErrors = 400; static int _errors;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Install()
        {
            if (Application.isEditor) return; Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None); Application.SetStackTraceLogType(LogType.Warning, StackTraceLogType.None);
            var r = Screen.currentResolution; Debug.Log($"{Application.productName} {Application.version}, {SystemInfo.operatingSystem}, {SystemInfo.deviceModel}, {SystemInfo.processorType}, {SystemInfo.systemMemorySize / 1024} GB, {SystemInfo.graphicsDeviceName}, {r.width}x{r.height} at {r.refreshRateRatio.value:0} Hz");
            _errors = 0; Application.logMessageReceived += Count;
        }
        static void Count(string message, string stack, LogType type)
        {
            if (type == LogType.Log || type == LogType.Warning || ++_errors < MostErrors) return;
            Application.logMessageReceived -= Count; Debug.Log($"{MostErrors} errors: the log stops here."); Debug.unityLogger.logEnabled = false;
        }
    }
}
