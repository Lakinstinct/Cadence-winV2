using System.Runtime.InteropServices;
using Cadence.DesignSystem.Geometry;
using Cadence.DesignSystem.Panel;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Input;
using Windows.Graphics;

namespace Cadence.UI.Shell;

/// <summary>
/// The window the panel opens in: a tray flyout, which is the Windows surface that corresponds to the Mac's menu-bar
/// popover. No border, no title bar, not resizable, always on top, and deliberately absent from the taskbar and from
/// alt-tab, because a panel that appears in the switcher is a window and not a panel.
/// <para>
/// Focus, which is the part worth being exact about. The window opens with <c>SW_SHOWNOACTIVATE</c>, so it does not take
/// focus from whatever the user was doing - that is the parent's requirement and it is the Mac's behaviour too. It is not
/// marked <c>WS_EX_NOACTIVATE</c>, because a window that can never activate cannot take a keystroke: the log field would
/// be untypable and Escape could never reach it. So the sequence is: it opens without focus; the user's click gives it
/// focus, as clicking the Mac's popover does; from then on a click away or Escape closes it, and so does clicking the tray
/// icon again.
/// </para>
/// <para>
/// The one place this does not reach the Mac, named rather than glossed: while the panel is open and has never been
/// clicked, a click in another application does not close it, because the click goes to that application and this window
/// is never told. Seeing that click would take a global mouse hook. It is not worth a hook over every click on the machine
/// to close a panel that the next click on the tray icon also closes.
/// </para>
/// </summary>
public sealed class PanelFlyout : Window
{
    private const uint SW_SHOWNOACTIVATE = 4;
    private const uint SPI_GETWORKAREA = 0x0030;
    private const uint ABM_GETTASKBARPOS = 0x0005;
    private const int ABE_BOTTOM = 3;
    private const int ABE_TOP = 1;
    private const int ABE_LEFT = 0;
    private const int ABE_RIGHT = 2;

    private readonly FrameworkElement _content;
    private readonly KeyboardAccelerator _escape = new() { Key = Windows.System.VirtualKey.Escape };

    public PanelFlyout(FrameworkElement content)
    {
        _content = content ?? throw new ArgumentNullException(nameof(content));
        Title = "Cadence";

        Content = content;
        if (AppWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.IsResizable = false;
            presenter.IsMaximizable = false;
            presenter.IsMinimizable = false;
            presenter.IsAlwaysOnTop = true;
            presenter.SetBorderAndTitleBar(false, false);
        }

        AppWindow.IsShownInSwitchers = false;

        // Escape closes the panel whenever the panel has the keyboard, which is after the user has clicked into it.
        _escape.Invoked += (_, args) =>
        {
            args.Handled = true;
            Hide();
        };
        content.KeyboardAccelerators.Add(_escape);
        content.KeyboardAcceleratorPlacementMode = KeyboardAcceleratorPlacementMode.Hidden;

        Activated += OnActivated;
    }

    /// <summary>Raised after the panel has been hidden, however it was dismissed.</summary>
    public event Action? Dismissed;

    public bool IsOpen => AppWindow.IsVisible;

    private void OnActivated(object sender, WindowActivatedEventArgs args)
    {
        // Once the panel has been used, losing the keyboard means the user has gone elsewhere: that is the click-away.
        if (args.WindowActivationState == WindowActivationState.Deactivated) Hide();
    }

    /// <summary>Opens the panel against the tray icon, or closes it if it is already open.</summary>
    public void Toggle(ScreenRect? anchor)
    {
        if (IsOpen)
        {
            Hide();
            return;
        }

        Show(anchor);
    }

    /// <summary>Opens the panel against the tray icon. A null anchor falls back to the work area's near corner.</summary>
    public void Show(ScreenRect? anchor)
    {
        var work = WorkArea();
        var edge = EdgeOfTaskbar();

        // The panel's height is its content's, so it is measured before the window is placed rather than guessed.
        _content.Measure(new Windows.Foundation.Size(PanelMetrics.Width, double.PositiveInfinity));
        var height = _content.DesiredSize.Height;

        var icon = anchor ?? new ScreenRect(work.Right - 24, work.Bottom, 24, 24);
        var placed = PanelPlacement.Place(icon, work, PanelMetrics.Width, height, edge);

        AppWindow.MoveAndResize(new RectInt32(
            (int)Math.Round(placed.X),
            (int)Math.Round(placed.Y),
            (int)Math.Round(placed.Width),
            (int)Math.Round(placed.Height)));

        AppWindow.Show();
        ShowWindow(WinRT.Interop.WindowNative.GetWindowHandle(this), SW_SHOWNOACTIVATE);
    }

    public void Hide()
    {
        if (!IsOpen) return;
        AppWindow.Hide();
        Dismissed?.Invoke();
    }

    // MARK: where it is allowed to be

    /// <summary>The screen the icon is on, less the taskbar.</summary>
    private static ScreenRect WorkArea()
    {
        if (!SystemParametersInfo(SPI_GETWORKAREA, 0, out var rect, 0)) return new ScreenRect(0, 0, 1920, 1080);
        return new ScreenRect(rect.left, rect.top, rect.right - rect.left, rect.bottom - rect.top);
    }

    /// <summary>Which edge the taskbar is on, which is the edge the icon sits against.</summary>
    private static TaskbarEdge EdgeOfTaskbar()
    {
        var data = new APPBARDATA { cbSize = Marshal.SizeOf<APPBARDATA>() };
        if (SHAppBarMessage(ABM_GETTASKBARPOS, ref data) == nint.Zero) return TaskbarEdge.Bottom;

        return data.uEdge switch
        {
            ABE_TOP => TaskbarEdge.Top,
            ABE_LEFT => TaskbarEdge.Left,
            ABE_RIGHT => TaskbarEdge.Right,
            _ => TaskbarEdge.Bottom,
        };
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int left;
        public int top;
        public int right;
        public int bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct APPBARDATA
    {
        public int cbSize;
        public IntPtr hWnd;
        public uint uCallbackMessage;
        public uint uEdge;
        public RECT rc;
        public IntPtr lParam;
    }

    [DllImport("user32.dll")]
    private static extern bool SystemParametersInfo(uint action, uint param, out RECT rect, uint update);

    [DllImport("shell32.dll")]
    private static extern IntPtr SHAppBarMessage(uint message, ref APPBARDATA data);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hwnd, uint command);
}
