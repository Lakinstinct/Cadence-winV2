using System.Runtime.InteropServices;

namespace Cadence.Presence;

/// <summary>One reading of the machine: how long since any input, and whether the session is locked.</summary>
public readonly record struct PresenceReading(DateTimeOffset At, int IdleSeconds, bool Locked);

/// <summary>
/// Idle time on Windows: the milliseconds since the last input anywhere in the session, from <c>GetLastInputInfo</c>.
/// It needs no elevation and no accessibility permission, which is why the macOS app's presence engine maps onto it
/// directly. The reading is a count of seconds only: no keys, no window titles, no application names.
/// </summary>
public static class IdleClock
{
    [StructLayout(LayoutKind.Sequential)]
    private struct LastInputInfo
    {
        public uint Size;
        public uint Time;
    }

    [DllImport("user32.dll", SetLastError = false)]
    private static extern bool GetLastInputInfo(ref LastInputInfo info);

    [DllImport("kernel32.dll", SetLastError = false)]
    private static extern uint GetTickCount();

    /// <summary>Seconds since the last input, or null when this platform cannot say.</summary>
    public static int? IdleSeconds()
    {
        if (!OperatingSystem.IsWindows()) return null;
        var info = new LastInputInfo { Size = (uint)Marshal.SizeOf<LastInputInfo>() };
        if (!GetLastInputInfo(ref info)) return null;
        var now = GetTickCount();
        var idleMilliseconds = unchecked(now - info.Time);
        if (idleMilliseconds > int.MaxValue) return int.MaxValue / 1000;
        return (int)(idleMilliseconds / 1000);
    }

    /// <summary>
    /// Turns an idle reading into the same decision the macOS presence engine makes: active while input is under five
    /// seconds old, and a span closes once the machine has been idle for five minutes.
    /// </summary>
    public static bool IsActive(int idleSeconds, bool locked) => !locked && idleSeconds < ActiveThresholdSeconds;

    public const int ActiveThresholdSeconds = 5;
    public const int CloseAfterIdleSeconds = 300;

    /// <summary>The start of the activity this reading belongs to: now minus the idle time.</summary>
    public static DateTimeOffset ActivityStart(DateTimeOffset at, int idleSeconds) => at.AddSeconds(-Math.Max(0, idleSeconds));
}
