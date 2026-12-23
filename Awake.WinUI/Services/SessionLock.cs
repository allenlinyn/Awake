using System.Runtime.InteropServices;

namespace Awake.Modern.Services;

internal static class SessionLock
{
    [StructLayout(LayoutKind.Sequential)]
    private struct SessionInfo
    {
        public int Level;
        public int Reserved;
        public int SessionId;
        public int SessionState;
        public int SessionFlags;
    }

    [DllImport("wtsapi32.dll", EntryPoint = "WTSQuerySessionInformationW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool QuerySession(IntPtr server, int sessionId, int infoClass, out IntPtr buffer, out int bytes);

    [DllImport("wtsapi32.dll")]
    private static extern void WTSFreeMemory(IntPtr memory);

    public static bool IsLocked()
    {
        const int currentSession = -1;
        const int sessionInfoEx = 25;
        if (!QuerySession(IntPtr.Zero, currentSession, sessionInfoEx, out var buffer, out var bytes)) return false;
        try
        {
            if (buffer == IntPtr.Zero || bytes < Marshal.SizeOf<SessionInfo>()) return false;
            var info = Marshal.PtrToStructure<SessionInfo>(buffer);
            return info.Level == 1 && info.SessionFlags == 0;
        }
        finally { WTSFreeMemory(buffer); }
    }
}
