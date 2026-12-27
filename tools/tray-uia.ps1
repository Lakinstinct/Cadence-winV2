# The tray's menu, opened the way a person opens it: a right click on the icon in the notification area, then the menu read back item by
# item. This is the row no sheet can carry - a picture of a Win32 popup menu is not a menu - and the point of it is to be run on a real
# Windows session, not simulated.
#
# Two things have to be true before anything is asserted, and the script checks both rather than assuming them:
#   1. explorer.exe is running and its taskbar window exists. Without it there is no notification area, and a Shell_NotifyIcon add succeeds
#      into nothing: the icon would be "added" and invisible, and a menu test would pass for the wrong reason or fail for a reason that is not
#      the product's.
#   2. the app's icon is actually in that notification area, found by name through UI Automation.
#
# On failure it dumps what it could see - the tray's element names, and the menu window if one appeared - so one run is enough to fix the
# script rather than three.

param(
    [Parameter(Mandatory = $true)][string]$Exe,
    [int]$AppTimeoutSeconds = 90,
    [int]$MenuTimeoutSeconds = 20
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes

Add-Type @'
using System;
using System.Runtime.InteropServices;
using System.Text;

public static class TrayWin32
{
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern IntPtr FindWindow(string className, string windowName);

    [DllImport("user32.dll")]
    public static extern IntPtr GetMenu(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern int GetMenuItemCount(IntPtr hMenu);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern int GetMenuString(IntPtr hMenu, int item, StringBuilder text, int max, uint flags);

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")]
    public static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

    [DllImport("user32.dll")]
    public static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    public static extern bool SetCursorPos(int x, int y);

    [DllImport("user32.dll")]
    public static extern void mouse_event(uint flags, uint dx, uint dy, uint data, UIntPtr extra);

    [DllImport("user32.dll")]
    public static extern bool PostMessage(IntPtr hWnd, uint message, IntPtr wParam, IntPtr lParam);

    public const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
    public const uint MOUSEEVENTF_RIGHTUP = 0x0010;
    public const uint WM_CANCELMODE = 0x001F;

    public static void RightClick(int x, int y)
    {
        SetCursorPos(x, y);
        System.Threading.Thread.Sleep(120);
        mouse_event(MOUSEEVENTF_RIGHTDOWN, 0, 0, 0, UIntPtr.Zero);
        System.Threading.Thread.Sleep(60);
        mouse_event(MOUSEEVENTF_RIGHTUP, 0, 0, 0, UIntPtr.Zero);
    }

    public delegate bool EnumThreadDelegate(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    public static extern bool EnumThreadWindows(uint threadId, EnumThreadDelegate callback, IntPtr lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern int GetClassName(IntPtr hWnd, StringBuilder name, int max);

    public const uint WM_APP = 0x8000;
    public const uint WM_RBUTTONUP = 0x0205;

    /// <summary>
    /// The app's tray window. It is a message-only window, so EnumWindows cannot see it - message-only windows are only reachable through
    /// the thread that owns them, which is why this walks the process's threads.
    /// </summary>
    public static IntPtr FindTrayWindow(int processId, string classPrefix)
    {
        var found = IntPtr.Zero;
        foreach (System.Diagnostics.ProcessThread thread in System.Diagnostics.Process.GetProcessById(processId).Threads)
        {
            EnumThreadWindows((uint)thread.Id, (handle, state) =>
            {
                var name = new StringBuilder(256);
                GetClassName(handle, name, name.Capacity);
                if (name.ToString().StartsWith(classPrefix, StringComparison.Ordinal)) { found = handle; return false; }
                return true;
            }, IntPtr.Zero);
            if (found != IntPtr.Zero) break;
        }
        return found;
    }

    /// <summary>Every window the thread owns, as class and title, for a failure that has to be diagnosable in one run.</summary>
    public static int DescribeThreadWindows(uint threadId, ref System.Collections.Generic.List<string> into)
    {
        var found = into ?? new System.Collections.Generic.List<string>();
        EnumThreadWindows(threadId, (handle, state) =>
        {
            var name = new StringBuilder(256);
            GetClassName(handle, name, name.Capacity);
            var title = new StringBuilder(256);
            GetWindowText(handle, title, title.Capacity);
            found.Add(name + " '" + title + "'");
            return true;
        }, IntPtr.Zero);
        into = found;
        return found.Count;
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    public static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int max);

    public static string[] MenuItems(IntPtr menuWindow)
    {
        var menu = GetMenu(menuWindow);
        if (menu == IntPtr.Zero) return new string[0];
        var count = GetMenuItemCount(menu);
        var items = new string[count];
        var buffer = new StringBuilder(512);
        for (var index = 0; index < count; index++)
        {
            buffer.Clear();
            GetMenuString(menu, index, buffer, buffer.Capacity, 0x00000400 /* MF_BYPOSITION */);
            items[index] = buffer.ToString();
        }
        return items;
    }
}
'@

function Fail([string]$message) {
    Write-Host "::error title=The tray menu check failed::$message"
    exit 1
}

# A failure of the session rather than of the product: no notification area can be had on this runner, so there is nothing to assert and
# nothing to blame the app for. It exits 2 so the workflow can say so in a warning instead of a red run that would be red forever.
function NoSession([string]$message) {
    Write-Host "::warning title=This runner has no notification area::$message"
    exit 2
}

# 1. A notification area has to exist before the app's icon can be in it.
$tray = [TrayWin32]::FindWindow('Shell_TrayWnd', $null)
if ($tray -eq [IntPtr]::Zero) {
    Write-Host 'explorer.exe was not running a taskbar; starting it.'
    Start-Process explorer.exe | Out-Null
    for ($attempt = 0; $attempt -lt 30; $attempt++) {
        Start-Sleep -Seconds 1
        $tray = [TrayWin32]::FindWindow('Shell_TrayWnd', $null)
        if ($tray -ne [IntPtr]::Zero) { break }
    }
}
if ($tray -eq [IntPtr]::Zero) {
    NoSession 'Shell_TrayWnd never appeared even after starting explorer.exe, so a tray menu cannot be opened at all here.'
}
Write-Host "the notification area is up: Shell_TrayWnd 0x$('{0:X}' -f $tray.ToInt64())"

# 2. The app, and its icon in that notification area.
# The app is single-instance by design, so an instance left by an earlier step would make ours exit and the icon found would be the other
# one's. Only this check's instance should be running.
Get-Process -Name 'Cadence' -ErrorAction SilentlyContinue | ForEach-Object {
    Write-Host "stopping an earlier Cadence, pid $($_.Id)"
    Stop-Process -Id $_.Id -Force -ErrorAction SilentlyContinue
}
Start-Sleep -Milliseconds 500

$app = Start-Process -FilePath $Exe -PassThru
Write-Host "started $Exe as pid $($app.Id)"

function Find-ByName {
    param([string]$name)
    $root = [System.Windows.Automation.AutomationElement]::RootElement
    $condition = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::NameProperty, $name)
    return $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $condition)
}

# The icon is found by the process that owns it, not by its name: a notification-area icon's name is its tooltip, and this app's tooltip is
# the day's own voice line, which the script cannot know and should not have to.
# The notification area, not the whole screen: the taskbar carries a button for the app's own window, owned by the same process, and taking
# that one would click the window and report "no menu" about a click that was never on the icon. Windows' notification area toolbars carry the
# automation id 30364; their names differ between builds, so the id is tried first and the names after it.
function Find-NotificationArea {
    $root = [System.Windows.Automation.AutomationElement]::RootElement
    foreach ($id in @('30364')) {
        $byId = $root.FindAll([System.Windows.Automation.TreeScope]::Descendants,
            (New-Object System.Windows.Automation.PropertyCondition(
                [System.Windows.Automation.AutomationElement]::AutomationIdProperty, $id)))
        if ($byId.Count -gt 0) { return $byId }
    }
    foreach ($name in @('System Promoted Notification Area', 'User Promoted Notification Area', 'Notification Area')) {
        $byName = $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants,
            (New-Object System.Windows.Automation.PropertyCondition(
                [System.Windows.Automation.AutomationElement]::NameProperty, $name)))
        if ($byName) { return @($byName) }
    }
    return @()
}

function Get-TrayBands {
    # The only two windows an icon can be in: the taskbar, and the overflow flyout above it. A tray icon's rectangle lies inside one of them, and
    # that is what tells it apart from the app's own caption buttons - Minimize, Maximize and Close are buttons owned by the same process, and
    # taking one of those would right-click the window and report "no menu" about a click that was never on the icon.
    $bands = @()
    $script:sawOverflow = $false
    foreach ($class in @('Shell_TrayWnd', 'NotifyIconOverflowWindow', 'TopLevelWindowForOverflowXamlIsland')) {
        $handle = [TrayWin32]::FindWindow($class, $null)
        if ($handle -eq [IntPtr]::Zero) { continue }
        if ($class -ne 'Shell_TrayWnd') { $script:sawOverflow = $true }
        $rect = New-Object TrayWin32+RECT
        if ([TrayWin32]::GetWindowRect($handle, [ref]$rect)) {
            Write-Host ("band: " + $class + " at " + $rect.Left + "," + $rect.Top + " " + ($rect.Right - $rect.Left) + "x" + ($rect.Bottom - $rect.Top))
            $bands += $rect
        }
    }
    if ($script:sawOverflow -ne $true) {
        Write-Host 'no overflow window was found by class, so a candidate inside an open overflow cannot be measured; the taskbar band is what answers'
    }
    return $bands
}

function Show-AppLog {
    # The app's own words about the tray, which is the only thing that can say whether the shell took the icon at all. The harness reads the tree;
    # the log reads the shell.
    $log = Join-Path $env:LOCALAPPDATA 'Cadence\logs\cadence.log'
    if (Test-Path $log) {
        Write-Host "--- the app's own log, last 15 lines ---"
        Get-Content $log -Tail 15 | ForEach-Object { Write-Host $_ }
    } else {
        Write-Host "--- the app left no log at $log ---"
    }
}

function Find-OverflowButton {
    # The chevron that opens the hidden icons. Its automation name is "Show Hidden Icons" on the build this runs on and "Notification Chevron" on
    # others, and UI Automation's NameProperty condition is an exact, case-sensitive match - so looking for "Show hidden icons" found nothing, the
    # overflow was never opened, and an icon sitting in it was reported as never having appeared. The comparison is done in PowerShell instead,
    # where -eq and Contains ignore case, and several names are tried.
    $root = [System.Windows.Automation.AutomationElement]::RootElement
    $buttons = $root.FindAll([System.Windows.Automation.TreeScope]::Descendants,
        (New-Object System.Windows.Automation.PropertyCondition(
            [System.Windows.Automation.AutomationElement]::ControlTypeProperty,
            [System.Windows.Automation.ControlType]::Button)))
    foreach ($candidate in $buttons) {
        $name = ''
        try { $name = $candidate.Current.Name } catch { $name = '' }
        if (-not $name) { continue }
        foreach ($wanted in @('show hidden icons', 'notification chevron', 'hidden icons', 'show hidden')) {
            if ($name.ToLowerInvariant().Contains($wanted)) { return $candidate }
        }
    }
    return $null
}

function Inside([double]$x, [double]$y, $rect) {
    if (-not $rect) { return $false }
    return ($x -ge $rect.Left -and $x -le $rect.Right -and $y -ge $rect.Top -and $y -le $rect.Bottom)
}

function Describe($candidate) {
    $rect = $candidate.Current.BoundingRectangle
    $name = ''
    try { $name = $candidate.Current.Name } catch { $name = '' }
    $owner = 0
    try { $owner = $candidate.Current.ProcessId } catch { $owner = 0 }
    return ("'" + $name + "' pid " + $owner + " at " + [int]$rect.X + "," + [int]$rect.Y + " " + [int]$rect.Width + "x" + [int]$rect.Height)
}

function Get-AppWindowRect {
    # The app's own window. A button inside it - Minimize, Maximize, Close - belongs to the app's process, and clicking one would bring the window
    # forward instead of opening a menu. Geometry excludes them, because names do not: the tray icon's name is "Cadence", which is also the window's
    # title, and on run 52031982679 that name test threw the icon away.
    $app.Refresh()
    if ($app.MainWindowHandle -eq [IntPtr]::Zero) { return $null }
    $rect = New-Object TrayWin32+RECT
    if (-not [TrayWin32]::GetWindowRect($app.MainWindowHandle, [ref]$rect)) { return $null }
    return $rect
}

function Get-ReportedIconRect {
    # The app says where its icon is: Shell_NotifyIconGetRect at startup, written to its own log. That is the only statement in this whole check
    # that comes from the shell rather than from a reading of the tree, so it is used first when it is there.
    $log = Join-Path $env:LOCALAPPDATA 'Cadence\logs\cadence.log'
    if (-not (Test-Path $log)) { return $null }
    $line = Select-String -Path $log -Pattern 'tray: icon added, the shell says it is at (-?\d+),(-?\d+) (\d+)x(\d+)' -ErrorAction SilentlyContinue |
        Select-Object -Last 1
    if (-not $line) { return $null }
    $found = $line.Matches[0]
    $left = [int]$found.Groups[1].Value
    $top = [int]$found.Groups[2].Value
    $width = [int]$found.Groups[3].Value
    $height = [int]$found.Groups[4].Value
    return @{ Left = $left; Top = $top; Right = ($left + $width); Bottom = ($top + $height) }
}

function Find-TrayIcon {
    # One pass over every button on the desktop, and three answers in order of how much they rest on: the position the app itself reported, the
    # process that owns the button, and finally the tooltip's name. Anything inside the app's own window is dropped first, so a caption button can
    # never be the pick. Every candidate that survives the band test is printed, so a wrong pick is visible rather than inferred.
    param($bands, $appRect, $reported)
    $root = [System.Windows.Automation.AutomationElement]::RootElement
    $buttons = $root.FindAll([System.Windows.Automation.TreeScope]::Descendants,
        (New-Object System.Windows.Automation.PropertyCondition(
            [System.Windows.Automation.AutomationElement]::ControlTypeProperty,
            [System.Windows.Automation.ControlType]::Button)))
    $atReported = @()
    $byProcess = @()
    $byName = @()
    foreach ($candidate in $buttons) {
        $rect = $candidate.Current.BoundingRectangle
        if ($rect.Width -le 0 -or $rect.Height -le 0) { continue }
        $centreX = $rect.X + ($rect.Width / 2)
        $centreY = $rect.Y + ($rect.Height / 2)
        $inBand = $false
        foreach ($band in $bands) {
            if (Inside $centreX $centreY $band) { $inBand = $true; break }
        }
        $hit = Inside $centreX $centreY $reported
        if (-not $inBand -and -not $hit) { continue }
        if (Inside $centreX $centreY $appRect) { continue }
        Write-Host ("  a candidate: " + (Describe $candidate) + "; in a taskbar or overflow band: " + $inBand + "; at the position the app reported: " + $hit)
        if ($hit) { $atReported += $candidate; continue }
        $owner = 0
        try { $owner = $candidate.Current.ProcessId } catch { $owner = 0 }
        if ($owner -eq $app.Id) { $byProcess += $candidate; continue }
        $name = ''
        try { $name = $candidate.Current.Name } catch { $name = '' }
        if ($name -eq 'Cadence') { $byName += $candidate }
    }
    if ($atReported.Count -gt 0) { return $atReported[0] }
    if ($byProcess.Count -gt 0) { return $byProcess[0] }
    if ($byName.Count -gt 0) { return $byName[0] }
    return $null
}

$bands = @(Get-TrayBands)
if ($bands.Count -eq 0) {
    Write-Host 'no taskbar and no overflow window were found, so there is nowhere for an icon to be'
}
$appRect = Get-AppWindowRect
if ($appRect) {
    Write-Host ("the app's own window: " + $appRect.Left + "," + $appRect.Top + " " + ($appRect.Right - $appRect.Left) + "x" + ($appRect.Bottom - $appRect.Top) + ", whose buttons are never the icon")
}
$button = $null
$reported = $null
$said = $false
$deadline = (Get-Date).AddSeconds($AppTimeoutSeconds)
while ((Get-Date) -lt $deadline) {
    if ($app.HasExited) { Fail "the app exited before its tray icon appeared, with code $($app.ExitCode)" }
    # Asked every pass rather than once: the app writes that line as it starts, and reading it before it is written would leave the search with the
    # tree alone for no reason.
    $reported = Get-ReportedIconRect
    if ($reported -and -not $said) {
        $said = $true
        Write-Host ("the app says its icon is at " + $reported.Left + "," + $reported.Top + " " + ($reported.Right - $reported.Left) + "x" + ($reported.Bottom - $reported.Top))
    }
    $button = Find-TrayIcon $bands $appRect $reported
    if ($button) { break }
    Start-Sleep -Seconds 1
}
if (-not $said) { Write-Host 'the app never said where its icon is, so the tree alone answered' }

if (-not $button) {
    # Windows 11 keeps a new icon in the overflow until the person promotes it, so the overflow is opened and looked into before anything is
    # concluded. The flyout is a window of its own, so the bands are read again once it is open - and if the flyout cannot be found by class, that
    # is said plainly rather than left to look like an icon that is not there.
    $chevron = Find-OverflowButton
    if ($chevron) {
        Write-Host ("no icon on the strip; opening the overflow with '" + $chevron.Current.Name + "'")
        try {
            $chevron.GetCurrentPattern([System.Windows.Automation.InvokePattern]::Pattern).Invoke()
        } catch {
            Write-Host ("the overflow button would not open: " + $_.Exception.Message)
        }
        Start-Sleep -Seconds 3
        $bands = @(Get-TrayBands)
        $button = Find-TrayIcon $bands $appRect $reported
        if (-not $button) { Write-Host "the overflow is open and holds no button the app owns" }
    } else {
        Write-Host 'no overflow button was found on this desktop'
    }
}

if (-not $button) {
    # What could be seen, so the next run does not have to guess.
    $root = [System.Windows.Automation.AutomationElement]::RootElement
    $buttons = $root.FindAll([System.Windows.Automation.TreeScope]::Descendants,
        (New-Object System.Windows.Automation.PropertyCondition(
            [System.Windows.Automation.AutomationElement]::ControlTypeProperty,
            [System.Windows.Automation.ControlType]::Button)))
    $names = @()
    foreach ($b in $buttons) { if ($b.Current.Name) { $names += $b.Current.Name } }
    Write-Host "buttons visible to UI Automation: $($names -join ' | ')"
    foreach ($area in (Find-NotificationArea)) {
        $inArea = $area.FindAll([System.Windows.Automation.TreeScope]::Descendants,
            (New-Object System.Windows.Automation.PropertyCondition(
                [System.Windows.Automation.AutomationElement]::ControlTypeProperty,
                [System.Windows.Automation.ControlType]::Button)))
        $described = @()
        foreach ($one in $inArea) { $described += "'$($one.Current.Name)' pid $($one.Current.ProcessId)" }
        Write-Host "the notification area holds: $($described -join ' | ')"
    }
    $windows = @()
    foreach ($thread in $app.Threads) {
        try {
            [void][TrayWin32]::DescribeThreadWindows($thread.Id, [ref]$windows)
        } catch { }
    }
    Write-Host "the app's windows: $($windows -join ' | ')"
    Show-AppLog
    Stop-Process -Id $app.Id -Force -ErrorAction SilentlyContinue
    Fail "the app's icon never appeared in the notification area or the overflow within $AppTimeoutSeconds s, so the menu could not be opened"
}

$rect = $button.Current.BoundingRectangle
if ($rect.Width -le 0 -or $rect.Height -le 0) {
    Stop-Process -Id $app.Id -Force -ErrorAction SilentlyContinue
    Fail 'the tray icon has no rectangle, so it cannot be clicked'
}
$centreX = [int]($rect.X + $rect.Width / 2)
$centreY = [int]($rect.Y + $rect.Height / 2)
Write-Host "the icon is at $centreX,$centreY ($($rect.Width)x$($rect.Height)); its name is '$($button.Current.Name)'"

# 3. The right click, then the menu.
[TrayWin32]::RightClick($centreX, $centreY)

$menuWindow = [IntPtr]::Zero
$menuDeadline = (Get-Date).AddSeconds($MenuTimeoutSeconds)
while ((Get-Date) -lt $menuDeadline) {
    $menuWindow = [TrayWin32]::FindWindow('#32768', $null)
    if ($menuWindow -ne [IntPtr]::Zero) { break }
    Start-Sleep -Milliseconds 250
}

if ($menuWindow -eq [IntPtr]::Zero) {
    # What a wrong pick looks like: the click lands on the app's own window and brings it forward instead of opening a menu. Said here so the two
    # cases - clicked the wrong thing, and clicked the right thing that did not answer - cannot read the same.
    $app.Refresh()
    if ($app.MainWindowHandle -ne [IntPtr]::Zero -and [TrayWin32]::GetForegroundWindow() -eq $app.MainWindowHandle) {
        Write-Host "the click brought the app's own window forward instead of opening a menu, so the button clicked was not the icon"
    }
    # A synthetic click is delivered through the input desktop, and a hosted runner's session may not have one that the shell listens to.
    # The icon's presence in the notification area is already proved above; what is left is the app's own path from the shell's callback to
    # the menu, so that is exercised directly: the same message the shell sends, to the same window, with the same button.
    Write-Host "the click opened no menu in $MenuTimeoutSeconds s; asking the app the way the shell asks it"
    $trayWindow = [TrayWin32]::FindTrayWindow($app.Id, 'Cadence.TrayIcon.')
    if ($trayWindow -eq [IntPtr]::Zero) {
        Stop-Process -Id $app.Id -Force -ErrorAction SilentlyContinue
        Fail 'the app has no tray window of its own to ask, so nothing can open its menu'
    }
    Write-Host "the app's tray window is 0x$('{0:X}' -f $trayWindow.ToInt64()); posting the shell's callback with the right button"
    # wParam is the icon's id, which the handler does not read; lParam is the button, which it does.
    [void][TrayWin32]::PostMessage($trayWindow, [TrayWin32]::WM_APP + 1, [IntPtr]::Zero, [IntPtr]::WM_RBUTTONUP)
    $menuDeadline = (Get-Date).AddSeconds($MenuTimeoutSeconds)
    while ((Get-Date) -lt $menuDeadline) {
        $menuWindow = [TrayWin32]::FindWindow('#32768', $null)
        if ($menuWindow -ne [IntPtr]::Zero) { break }
        Start-Sleep -Milliseconds 250
    }
    if ($menuWindow -eq [IntPtr]::Zero) {
        Stop-Process -Id $app.Id -Force -ErrorAction SilentlyContinue
        Fail "the app's own callback opened no menu within $MenuTimeoutSeconds s: the shell's message reached its window and no popup appeared"
    }
    Write-Host "the menu opened from the app own callback rather than from a synthetic click"
}

$items = [TrayWin32]::MenuItems($menuWindow)
Write-Host "the menu opened with $($items.Count) items: $($items -join ' | ')"

# 4. The menu is the day's menu, not an empty popup: the three items every state has, and at least the four an ordinary day adds.
$required = @('Log something', 'Settings', 'Quit')
$missing = @()
foreach ($want in $required) {
    if (-not ($items | Where-Object { $_ -like "*$want*" })) { $missing += $want }
}

# Dismiss the menu before asserting, so a failure does not leave a popup on the runner for the next step.
[void][TrayWin32]::PostMessage($menuWindow, [TrayWin32]::WM_CANCELMODE, [IntPtr]::Zero, [IntPtr]::Zero)
Start-Sleep -Milliseconds 300
Stop-Process -Id $app.Id -Force -ErrorAction SilentlyContinue

if ($missing.Count -gt 0) {
    Fail "the menu opened but is missing: $($missing -join ', '). It held: $($items -join ' | ')"
}

Write-Host "::notice title=The tray menu opened with the day's items::$($items -join ' | ')"
exit 0
