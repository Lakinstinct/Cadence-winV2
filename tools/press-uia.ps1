# A real key press against the running app, and the resulting state read back out of the tree.
#
# This is the shape UI-WIN-09 needs and no sheet can carry: a picture of a window looks the same whichever section is showing, and a source
# scan only proves the key's case exists in the code. So this starts the real app, finds its window through UI Automation, sends the key to the
# focused window, and then reads back which section came up - the visible section carries its own automation name ("Section Insights") for
# exactly this, and for a screen reader.
#
# Every line it writes goes to the report file AND to the job summary as it happens, so a summary that does not begin with "HARNESS STARTED"
# means the script never ran. That distinction matters more than any single verdict: a harness that dies quietly looks exactly like a runner
# that could not press.
#
# A press only counts when the section moves to the one the key asks for. If the window is already showing it, the key could be dead and the
# tree would look identical, so that case has its own verdict and is never counted as pressed. Where a key asks for the section the app opens
# on, the caller gives a setup key whose section is checked first, so the press starts somewhere else.
#
# Exit codes, so the caller can tell the cases apart without reading prose:
#   0  PRESSED: the section moved to the one asked for, and the picture is usable
#   1  PRESSED BUT NO CHANGE: the app ran, the key was sent, the section did not move
#   2  COULD NOT PRESS: the app never showed a window, or the window never came to the front, so nothing was pressed
#   3  COULD NOT SET UP: the setup key did not reach its section, so the key under test was not pressed at all
#   4  PRESSED, PICTURE UNUSABLE: the tree moved but the frame is flat or black, so it proves nothing
#   5  HARNESS FAILED: an error in this script, reported with its line and message
#   6  ALREADY SHOWING: the window was on the section the key asks for before the key was sent, so nothing was proved
param(
    [Parameter(Mandatory = $true)][string]$Exe,
    [string]$Report = "",
    [string]$Summary = "",
    [string]$Screenshot = "",
    [string]$Key = "^3",
    [string]$Expect = "Insights",
    # A key pressed before the one under test, and the section it must reach. It exists so a key can be proved from a section that is not the
    # one the app opens on: Ctrl+1 asks for Today, and Today is where every launch starts.
    [string]$SetupKey = "",
    [string]$SetupExpect = "",
    [int]$AppTimeoutSeconds = 90,
    [int]$ChangeTimeoutSeconds = 20
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient
Add-Type -AssemblyName UIAutomationTypes
Add-Type -AssemblyName System.Windows.Forms
Add-Type -AssemblyName System.Drawing

Add-Type @'
using System;
using System.Runtime.InteropServices;

public static class PressWin32
{
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")]
    public static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

    [DllImport("user32.dll")]
    public static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    public static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    public static extern void SwitchToThisWindow(IntPtr hWnd, bool altTab);

    [DllImport("user32.dll")]
    public static extern bool ShowWindow(IntPtr hWnd, int command);

    public const int SW_RESTORE = 9;
}
'@

$script:lines = New-Object System.Collections.Generic.List[string]

function Say([string]$text) {
    $script:lines.Add($text)
    Write-Host $text
    if ($Summary -ne "") {
        try { Add-Content -Path $Summary -Value $text -ErrorAction Stop } catch { Write-Host "could not write the summary: $($_.Exception.Message)" }
    }
}

function Save-Report {
    if ($Report -ne "") {
        try { $script:lines -join [Environment]::NewLine | Set-Content -Path $Report -Encoding utf8 } catch { Write-Host "could not write the report: $($_.Exception.Message)" }
    }
}

function All-Names($root) {
    $all = $root.FindAll([System.Windows.Automation.TreeScope]::Descendants, [System.Windows.Automation.Condition]::TrueCondition)
    $names = @()
    foreach ($element in $all) {
        try { $n = $element.Current.Name } catch { $n = "" }
        if ($n) { $names += $n }
    }
    return $names
}

function Section-Names($root) {
    # Matched on the name rather than on a control type: which control type a named content host surfaces as is the framework's business,
    # and a filter on it would fail the press for a reason that is not the product's.
    $names = @(All-Names $root)
    $sections = @()
    foreach ($n in $names) { if ($n -like 'Section *') { $sections += $n } }
    return $sections
}

function Find-Named($root, [string]$name) {
    $condition = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::NameProperty, $name)
    return $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $condition)
}

function Set-Foreground([IntPtr]$handle) {
    # SendKeys goes to whatever window is in front, so "in front" is checked rather than assumed: a window can be restored and still not be the
    # one in front, and a key sent to another window moves nothing while the report blames the product. SwitchToThisWindow is the older call that
    # still works when SetForegroundWindow is refused for a process that is not already in front.
    for ($attempt = 1; $attempt -le 20; $attempt++) {
        [void][PressWin32]::SetForegroundWindow($handle)
        Start-Sleep -Milliseconds 250
        if ([PressWin32]::GetForegroundWindow() -eq $handle) { return $true }
        if ($attempt -eq 5) { try { [PressWin32]::SwitchToThisWindow($handle, $true) } catch { } }
    }
    return $false
}

function Stop-AppTree($process) {
    # A core the shell started is a child of the shell, and Stop-Process ends only the shell: on a hosted runner that leaves one core per
    # press holding the store and its own executable open, which is the shape that stopped an uninstall on 26 December. taskkill /T ends the
    # pair together, and Stop-Process stays as the fallback for the shell itself.
    try { & taskkill.exe /T /F /PID $process.Id 2>&1 | Out-Null } catch { }
    try { Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue } catch { }
}

try {
    Say ("HARNESS STARTED: press-uia.ps1 on PowerShell " + $PSVersionTable.PSVersion.ToString() + ", pressing " + $Key + " expecting Section " + $Expect)

    $process = Start-Process -FilePath $Exe -PassThru
    $deadline = (Get-Date).AddSeconds($AppTimeoutSeconds)
    $handle = [IntPtr]::Zero
    while ((Get-Date) -lt $deadline) {
        Start-Sleep -Milliseconds 500
        $process.Refresh()
        if ($process.HasExited) {
            Say "COULD NOT PRESS: the app exited before it showed a window (exit code $($process.ExitCode))"
            Save-Report
            exit 2
        }
        if ($process.MainWindowHandle -ne [IntPtr]::Zero) {
            $handle = $process.MainWindowHandle
            break
        }
    }

    if ($handle -eq [IntPtr]::Zero) {
        Say "COULD NOT PRESS: no window within $AppTimeoutSeconds seconds, so nothing could be pressed"
        Stop-AppTree $process
        Save-Report
        exit 2
    }

    Say "app pid $($process.Id), window handle 0x$($handle.ToString('X'))"
    [void][PressWin32]::ShowWindow($handle, [PressWin32]::SW_RESTORE)
    [void][PressWin32]::SetForegroundWindow($handle)

    $window = [System.Windows.Automation.AutomationElement]::FromHandle($handle)
    Say "window name: '$($window.Current.Name)'"
    $beforeNames = @(Section-Names $window)
    if ($beforeNames.Count -gt 0) { $before = $beforeNames -join ', ' } else { $before = '(none)' }
    Say "before: sections in the tree: $before"

    # A shell with no core draws no section at all - its window says "The core is not running, so there is no day to show" - so pressing a
    # key there would produce a true "nothing changed" about a window that could never change, and calling that a press is how a harness
    # starts lying. The check is the tree itself: no "Section ..." element means there is nothing for a key to change.
    if ($beforeNames.Count -eq 0) {
        # Not "because it has no core": on a store where setup has not been finished the shell opens first run, which has no sections either,
        # and a harness that names the wrong cause sends the next person to the wrong file. The names below say what the window does have.
        Say "COULD NOT PRESS: the shell has no section in its tree, so a key has nothing to change; what the tree does have is listed below"
        Say "window title: '$($window.Current.Name)'"
        $all = @(All-Names $window)
        $shown = 0
        foreach ($n in $all) {
            if ($shown -ge 40) { break }
            Say ("  - " + $n)
            $shown = $shown + 1
        }
        Stop-AppTree $process
        Save-Report
        exit 2
    }

    if (-not (Set-Foreground $handle)) {
        Say ("COULD NOT PRESS: the window never became the foreground window after 20 tries, so a key sent now would go to another one")
        Stop-AppTree $process
        Save-Report
        exit 2
    }
    Say ("focus: the window is in front (foreground handle 0x" + ([PressWin32]::GetForegroundWindow()).ToString('X') + ")")

    # A key reaches an application through the element that holds keyboard focus, and the window element itself cannot take focus through UI
    # Automation - "Target element cannot receive focus" on run 52018131303 - so the focus goes to the first element in the window that can hold
    # it, and which one that was is written down. A key that then moves nothing is read against where the focus actually was.
    $focusable = New-Object System.Windows.Automation.PropertyCondition([System.Windows.Automation.AutomationElement]::IsKeyboardFocusableProperty, $true)
    $focusTarget = $window.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $focusable)
    if ($focusTarget) {
        try {
            $focusTarget.SetFocus()
            Start-Sleep -Milliseconds 300
            $focused = [System.Windows.Automation.AutomationElement]::FocusedElement
            $focusedName = ""
            try { $focusedName = $focused.Current.Name } catch { $focusedName = "" }
            Say ("focus: set on '" + $focusTarget.Current.Name + "'; the focused element is now '" + $focusedName + "'")
        } catch {
            Say ("focus: the first focusable element would not take focus: " + $_.Exception.Message)
        }
    } else {
        Say "focus: the window has no keyboard-focusable element"
    }
    Start-Sleep -Milliseconds 700

    if ($SetupKey -ne "") {
        Say ("setup: sending " + $SetupKey + " to reach Section " + $SetupExpect)
        [System.Windows.Forms.SendKeys]::SendWait($SetupKey)
        $setupWanted = "Section $SetupExpect"
        $setupReached = $null
        $deadline = (Get-Date).AddSeconds($ChangeTimeoutSeconds)
        while ((Get-Date) -lt $deadline) {
            Start-Sleep -Milliseconds 500
            $setupReached = Find-Named $window $setupWanted
            if ($setupReached) { break }
        }
        if (-not $setupReached) {
            $setupNames = @(Section-Names $window)
            if ($setupNames.Count -gt 0) { $setupShown = $setupNames -join ', ' } else { $setupShown = '(none)' }
            Say ("COULD NOT SET UP: " + $SetupKey + " did not reach Section " + $SetupExpect + " (the tree shows " + $setupShown + "), so " + $Key + " was not pressed at all")
            Stop-AppTree $process
            Save-Report
            exit 3
        }
        Say ("setup: reached " + $setupWanted)
        $beforeNames = @(Section-Names $window)
        if ($beforeNames.Count -gt 0) { $before = $beforeNames -join ', ' } else { $before = '(none)' }
        Say "before the press: sections in the tree: $before"
    }

    $wanted = "Section $Expect"
    if (@(Section-Names $window) -contains $wanted) {
        # The one thing this harness must never do is count a key that had nothing to do. The section the key asks for is already showing, so the
        # key could be dead and the tree would look the same; that is named, and it is not a press.
        Say ("ALREADY SHOWING: the window was already on " + $wanted + " before " + $Key + " was sent, so this press proves nothing about the key")
        Stop-AppTree $process
        Save-Report
        exit 6
    }

    Say "sending $Key"
    [System.Windows.Forms.SendKeys]::SendWait($Key)

    $wanted = "Section $Expect"
    $found = $null
    $deadline = (Get-Date).AddSeconds($ChangeTimeoutSeconds)
    while ((Get-Date) -lt $deadline) {
        Start-Sleep -Milliseconds 500
        $found = Find-Named $window $wanted
        if ($found) { break }
    }

    $afterNames = @(Section-Names $window)
    if ($afterNames.Count -gt 0) { $after = $afterNames -join ', ' } else { $after = '(none)' }
    Say "after: sections in the tree: $after"

    $pictureUsable = $false
    if ($Screenshot -ne "") {
        $rect = New-Object PressWin32+RECT
        if ([PressWin32]::GetWindowRect($handle, [ref]$rect)) {
            $width = $rect.Right - $rect.Left
            $height = $rect.Bottom - $rect.Top
            if ($width -gt 0 -and $height -gt 0) {
                $bitmap = New-Object System.Drawing.Bitmap($width, $height)
                $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
                $graphics.CopyFromScreen($rect.Left, $rect.Top, 0, 0, $bitmap.Size)
                $bitmap.Save($Screenshot, [System.Drawing.Imaging.ImageFormat]::Png)
                $graphics.Dispose()

                # A picture that cannot be looked at is worse than no picture: on a hosted runner a window can be off-screen, minimised or
                # captured black, and an attached black rectangle would be read as evidence of something. So the picture is measured before
                # it is trusted, and a flat or black frame says so in its own words and stops the press counting.
                $colours = @{}
                $total = 0
                $sum = 0
                $step = [Math]::Max(1, [int]($width / 80))
                for ($y = 0; $y -lt $height; $y += $step) {
                    for ($x = 0; $x -lt $width; $x += $step) {
                        $pixel = $bitmap.GetPixel($x, $y)
                        $colours[$pixel.ToArgb()] = 1
                        $sum = $sum + $pixel.R + $pixel.G + $pixel.B
                        $total = $total + 1
                    }
                }
                $distinct = $colours.Count
                if ($total -gt 0) { $mean = [Math]::Round($sum / (3.0 * $total), 1) } else { $mean = 0 }
                $bitmap.Dispose()
                Say "screenshot: $Screenshot ($width x $height, $distinct distinct colours on a sample of $total pixels, mean brightness $mean of 255)"
                if ($distinct -le 1) {
                    Say "picture: one flat colour, so it is not evidence of anything"
                    $pictureUsable = $false
                } elseif ($mean -lt 8) {
                    Say "picture: black, so it is not evidence of anything"
                    $pictureUsable = $false
                } else {
                    Say "picture: usable, it carries $distinct distinct colours"
                    $pictureUsable = $true
                }
            } else {
                Say "picture: the window rect is empty, so there is nothing to look at"
            }
        } else {
            Say "picture: the window rect could not be read, so there is nothing to look at"
        }
    } else {
        Say "picture: none was asked for, so this press rests on the tree alone"
    }

    Stop-AppTree $process

    if ($found) {
        # The verdict carries both names, so "changed" cannot be true by accident: if before and after were the same string there would be
        # nothing to claim, and a verdict word on its own can be right for the wrong reason.
        if ($pictureUsable) {
            Say "PRESSED: before: $before, after: $after, the section moved to $wanted"
            Save-Report
            exit 0
        }
        Say "PRESSED, PICTURE UNUSABLE: before: $before, after: $after, the section changed but the frame is not usable, so this press proves nothing"
        Save-Report
        exit 4
    }

    if ($before -eq $after) {
        Say "PRESSED BUT NO CHANGE: before: $before, after: $after, the key was sent and the section did not move"
    } else {
        Say "PRESSED BUT NO CHANGE: before: $before, after: $after, the section moved to something other than $wanted"
    }
    Say "every name in the tree, so one run is enough to fix this:"
    $all = @(All-Names $window)
    if ($all.Count -eq 0) { Say "  (the tree held no names at all)" }
    $shown = 0
    foreach ($n in $all) {
        if ($shown -ge 120) { break }
        Say ("  - " + $n)
        $shown = $shown + 1
    }
    Save-Report
    exit 1
} catch {
    $line = $_.InvocationInfo.ScriptLineNumber
    $message = $_.Exception.Message
    Say "HARNESS FAILED: $message (at line $line)"
    Save-Report
    exit 5
}
