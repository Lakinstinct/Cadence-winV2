using System.Runtime.InteropServices;

namespace Cadence.UI.Shell;

/// <summary>
/// The panel's click-away: a low-level mouse hook, installed while the panel is open and unhooked on every close path.
/// <para>
/// It exists because the panel opens without taking focus, and a window that was never activated is never told that the
/// user clicked somewhere else. The hook sees the click that the panel cannot, and the panel closes on it - which is what
/// the Mac's popover does.
/// </para>
/// <para>
/// It is deliberately small and it never swallows a click: the click is passed on to whatever it landed on, and the hook
/// only decides whether the panel should close. A hook procedure that throws takes the process with it, so the callback is
/// wrapped, and if Windows refuses the hook the caller is told and the panel keeps every other way of closing.
/// </para>
/// </summary>
public sealed class ClickAwayHook : IDisposable
{
    private const int WH_MOUSE_LL = 14;
    private const int WM_LBUTTONDOWN = 0x0201;
    private const int WM_RBUTTONDOWN = 0x0204;
    private const int WM_MBUTTONDOWN = 0x0207;

    private static readonly object Gate = new();
    private static ClickAwayHook? _installed;

    private readonly Func<int, int, bool> _shouldDismiss;
    private readonly Action _dismiss;
    private readonly HookProc _proc;
    private IntPtr _handle;
    private bool _disposed;

    private ClickAwayHook(Func<int, int, bool> shouldDismiss, Action dismiss)
    {
        _shouldDismiss = shouldDismiss;
        _dismiss = dismiss;
        // Held in a field: a delegate the runtime can collect is a hook that crashes the next time a mouse moves.
        _proc = Callback;
    }

    /// <summary>
    /// Installs the hook, or reports why it could not be installed. <paramref name="shouldDismiss"/> is asked about a
    /// click's screen position; <paramref name="dismiss"/> is called once for a click it accepted.
    /// </summary>
    public static bool TryInstall(Func<int, int, bool> shouldDismiss, Action dismiss, out ClickAwayHook? hook, out string? error)
    {
        hook = null;
        error = null;

        lock (Gate)
        {
            if (_installed is not null)
            {
                error = "a click-away hook is already installed";
                return false;
            }

            var created = new ClickAwayHook(shouldDismiss, dismiss);
            created._handle = SetWindowsHookEx(WH_MOUSE_LL, created._proc, GetModuleHandle(null), 0);
            if (created._handle == IntPtr.Zero)
            {
                error = $"SetWindowsHookEx(WH_MOUSE_LL) failed with {Marshal.GetLastWin32Error()}";
                created._disposed = true;
                return false;
            }

            _installed = created;
            hook = created;
            return true;
        }
    }

    private IntPtr Callback(int code, IntPtr wParam, IntPtr lParam)
    {
        // A negative code means the hook must pass the message on untouched, whatever it is.
        if (code >= 0)
        {
            try
            {
                var message = (int)wParam;
                if (message is WM_LBUTTONDOWN or WM_RBUTTONDOWN or WM_MBUTTONDOWN)
                {
                    var point = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);
                    if (_shouldDismiss(point.pt.x, point.pt.y)) _dismiss();
                }
            }
            catch
            {
                // Nothing this hook does is worth a crash: if it cannot decide, the click is simply passed on.
            }
        }

        return CallNextHookEx(_handle, code, wParam, lParam);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        if (_handle != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_handle);
            _handle = IntPtr.Zero;
        }

        lock (Gate)
        {
            if (ReferenceEquals(_installed, this)) _installed = null;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int x;
        public int y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MSLLHOOKSTRUCT
    {
        public POINT pt;
        public uint mouseData;
        public uint flags;
        public uint time;
        public IntPtr dwExtraInfo;
    }

    private delegate IntPtr HookProc(int code, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int hook, HookProc proc, IntPtr instance, uint thread);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnhookWindowsHookEx(IntPtr hook);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string? name);
}
