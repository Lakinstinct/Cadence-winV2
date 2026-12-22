using System.Runtime.InteropServices;

namespace Cadence.Platform;

/// <summary>
/// The window the system posts <c>WM_HOTKEY</c> to (the Mac's registrar, <c>HotkeyCenter</c>'s other half).
///
/// It is a message-only window: nothing is drawn, it has no place on screen and it never appears in the taskbar. It exists
/// because <c>RegisterHotKey</c> needs a window to post a press to. The window class is registered here rather than borrowed
/// from a system class, so the procedure that receives the press is this app's own.
///
/// Every press arrives on the thread that created the window, which is the UI thread the app already pumps, so an action is
/// raised where the rest of the interface runs.
/// </summary>
public sealed class HotkeyWindow : IDisposable
{
    private const int WM_HOTKEY = 0x0312;
    private const int WM_DESTROY = 0x0002;
    private static readonly IntPtr HwndMessage = new(-3);

    private static readonly Dictionary<IntPtr, HotkeyWindow> Live = [];
    private static WndProcDelegate? _procedure;

    private readonly WndProcDelegate _keepAlive;
    private readonly string _className;
    private IntPtr _handle;
    private bool _disposed;

    private HotkeyWindow(string className)
    {
        _className = className;
        _keepAlive = Procedure;
    }

    /// <summary>A press, with the action it belongs to. Only actions the system actually took are ever raised.</summary>
    public event Action<GlobalHotkeyAction>? Pressed;

    /// <summary>The shortcuts this window holds. Null when the window could not be made, which the app says rather than hides.</summary>
    public HotkeyCenter? Center { get; private set; }

    /// <summary>Why the window could not be made, or null when it was.</summary>
    public string? Failure { get; private set; }

    /// <summary>
    /// Makes the window on the calling thread. Off Windows, and when the system refuses, it answers null and says why in
    /// <see cref="Failure"/>: a shortcut host that cannot exist is a fact to show, not a crash at start-up.
    /// </summary>
    public static HotkeyWindow Create()
    {
        var window = new HotkeyWindow($"CadenceHotkeys-{Guid.NewGuid():N}");
        if (!window.Open()) return window;

        window.Center = new HotkeyCenter(window.Register, window.Unregister);
        return window;
    }

    /// <summary>Applies a set of shortcuts and answers the ones another app holds.</summary>
    public IReadOnlyList<GlobalHotkeyClash> Apply(IReadOnlyList<GlobalHotkey> bindings) =>
        Center?.Apply(bindings) ?? [];

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        Center?.Release();
        Center = null;
        if (_handle != IntPtr.Zero)
        {
            Live.Remove(_handle);
            DestroyWindow(_handle);
            _handle = IntPtr.Zero;
        }

        UnregisterClass(_className, GetModuleHandle(null));
    }

    private bool Open()
    {
        if (!OperatingSystem.IsWindows())
        {
            Failure = "global shortcuts need Windows, and this build is not running on it";
            return false;
        }

        var instance = GetModuleHandle(null);
        _procedure ??= Procedure;

        var definition = new WindowClass
        {
            Size = Marshal.SizeOf<WindowClass>(),
            Style = 0,
            Procedure = _procedure,
            ExtraClassBytes = 0,
            ExtraWindowBytes = 0,
            Instance = instance,
            Icon = IntPtr.Zero,
            Cursor = IntPtr.Zero,
            Background = IntPtr.Zero,
            MenuName = null,
            ClassName = _className,
            SmallIcon = IntPtr.Zero,
        };

        if (RegisterClassEx(ref definition) == 0)
        {
            Failure = $"the shortcut window class could not be registered (error {Marshal.GetLastWin32Error()})";
            return false;
        }

        _handle = CreateWindowEx(0, _className, "Cadence shortcuts", 0, 0, 0, 0, 0, HwndMessage, IntPtr.Zero, instance, IntPtr.Zero);
        if (_handle == IntPtr.Zero)
        {
            Failure = $"the shortcut window could not be made (error {Marshal.GetLastWin32Error()})";
            UnregisterClass(_className, instance);
            return false;
        }

        Live[_handle] = this;
        return true;
    }

    private (bool Ok, int Status) Register(int id, HotkeyChord chord)
    {
        if (_handle == IntPtr.Zero) return (false, 0);
        if (RegisterHotKey(_handle, id, chord.Modifiers, chord.VirtualKey)) return (true, 0);
        return (false, Marshal.GetLastWin32Error());
    }

    private void Unregister(int id)
    {
        if (_handle != IntPtr.Zero) UnregisterHotKey(_handle, id);
    }

    private IntPtr Procedure(IntPtr window, uint message, IntPtr word, IntPtr data)
    {
        if (message == WM_HOTKEY && Live.TryGetValue(window, out var live))
        {
            var id = word.ToInt32();
            if (live.Center?.Action(id) is { } action) live.Pressed?.Invoke(action);
            return IntPtr.Zero;
        }

        if (message == WM_DESTROY) Live.Remove(window);
        return DefWindowProc(window, message, word, data);
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WindowClass
    {
        public int Size;
        public uint Style;
        public WndProcDelegate Procedure;
        public int ExtraClassBytes;
        public int ExtraWindowBytes;
        public IntPtr Instance;
        public IntPtr Icon;
        public IntPtr Cursor;
        public IntPtr Background;
        public string? MenuName;
        public string ClassName;
        public IntPtr SmallIcon;
    }

    private delegate IntPtr WndProcDelegate(IntPtr window, uint message, IntPtr word, IntPtr data);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern ushort RegisterClassEx(ref WindowClass definition);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool UnregisterClass(string className, IntPtr instance);

    [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr CreateWindowEx(
        uint extendedStyle, string className, string windowName, uint style,
        int x, int y, int width, int height,
        IntPtr parent, IntPtr menu, IntPtr instance, IntPtr parameters);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyWindow(IntPtr window);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr DefWindowProc(IntPtr window, uint message, IntPtr word, IntPtr data);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint virtualKey);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr window, int id);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string? name);
}
