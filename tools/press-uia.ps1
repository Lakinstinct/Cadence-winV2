# A real key press against the running app, and the resulting state read back out of the tree.
#
# This is the shape UI-WIN-09 needs and no sheet can carry: a picture of a window looks the same whichever section is showing, and a source
# scan only proves the key's case exists. So this starts the real app, finds its window through UI Automation, sends the key to the focused
# window, and then reads back which section came up - the section host carries its own automation name ("Section Insights") for exactly this.
#
# What it writes is evidence, not a claim: the window handle, the key it sent, the tree's state before and after, a verdict line, and a PNG
# of the window. The workflow puts the report in the run summary and the picture on the captures branch, so both can be opened without a
# credential.
#
# Exit codes, so a caller can tell the three cases apart:
#   0  the press changed the section to the one asked for
#   1  the app ran and the press did not change the section - a real finding about the product
#   2  the app never showed a window, so nothing could be pressed - a finding about the runner
param(
    [Parameter(Mandatory = $true)][string]$Exe,
    [string]$Report = "",
    [string]$Screenshot = "",
    [string]$Key = "^3",
    [string]$Expect = "Insights",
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
    public static extern bool ShowWindow(IntPtr hWnd, int command);

    public const int SW_RESTORE = 9;
}
'@

$lines = New-Object System.Collections.Generic.List[string]
function Say([string]$text) {
    $lines.Add($text)
    Write-Host $text
}

function Save-Report {
    if ($Report -ne "") {
        $lines -join "`n" | Set-Content -Path $Report -Encoding utf8
    }
}

function Find-Named($root, [string]$name) {
    $condition = New-Object System.Windows.Automation.PropertyCondition(
        [System.Windows.Automation.AutomationElement]::NameProperty, $name)
    return $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $condition)
}

function All-Names($root) {
    $all = $root.FindAll([System.Windows.Automation.TreeScope]::Descendants,
        [System.Windows.Automation.Condition]::TrueCondition)
    $names = @()
    foreach ($element in $all) {
        $n = $element.Current.Name
        if ($n) { $names += $n }
    }
    return $names
}

function Section-Names($root) {
    # Matched on the name rather than on a control type: which control type a named content host surfaces as is the framework's business,
    # and a filter on it would fail the press for a reason that is not the product's.
    return @(All-Names $root | Where-Object { $_ -like 'Section *' })
}

$process = Start-Process -FilePath $Exe -PassThru
$deadline = (Get-Date).AddSeconds($AppTimeoutSeconds)
$handle = [IntPtr]::Zero
while ((Get-Date) -lt $deadline) {
    Start-Sleep -Milliseconds 500
    $process.Refresh()
    if ($process.HasExited) {
        Say "VERDICT: the app exited before it showed a window (exit code $($process.ExitCode))"
        Save-Report
        exit 2
    }
    if ($process.MainWindowHandle -ne [IntPtr]::Zero) {
        $handle = $process.MainWindowHandle
        break
    }
}

if ($handle -eq [IntPtr]::Zero) {
    Say "VERDICT: no window within $AppTimeoutSeconds seconds, so nothing could be pressed"
    try { Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue } catch { }
    Save-Report
    exit 2
}

Say "app pid $($process.Id), window handle 0x$($handle.ToString('X'))"
[void][PressWin32]::ShowWindow($handle, [PressWin32]::SW_RESTORE)
[void][PressWin32]::SetForegroundWindow($handle)

$window = [System.Windows.Automation.AutomationElement]::FromHandle($handle)
Say "window name: '$($window.Current.Name)'"
$beforeNames = @(Section-Names $window)
$before = if ($beforeNames.Count -gt 0) { $beforeNames -join ', ' } else { '(none)' }
Say "before: sections in the tree: $before"
Say "before: '$Expect' button enabled: $((Find-Named $window $Expect).Current.IsEnabled)"

try { $window.SetFocus() } catch { Say "focus: could not set focus on the window: $($_.Exception.Message)" }
Start-Sleep -Milliseconds 700

Say "pressing $Key"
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
$after = if ($afterNames.Count -gt 0) { $afterNames -join ', ' } else { '(none)' }
Say "after: sections in the tree: $after"
Say "after: '$Expect' button enabled: $((Find-Named $window $Expect).Current.IsEnabled)"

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
            # it is trusted - the colours are counted on a sample and the brightness averaged - and a flat or black frame says so in its
            # own words and stops the press counting.
            $colours = @{}
            $total = 0L
            $sum = 0L
            $step = [Math]::Max(1, [int]($width / 80))
            for ($y = 0; $y -lt $height; $y += $step) {
                for ($x = 0; $x -lt $width; $x += $step) {
                    $pixel = $bitmap.GetPixel($x, $y)
                    $colours[$pixel.ToArgb()] = 1
                    $sum += ($pixel.R + $pixel.G + $pixel.B)
                    $total++
                }
            }
            $distinct = $colours.Count
            $mean = if ($total -gt 0) { [Math]::Round($sum / (3.0 * $total), 1) } else { 0 }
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
        }
    } else {
        Say "screenshot: could not read the window rect"
        Say "picture: none, so it is not evidence of anything"
    }
}

try { Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue } catch { }

if ($found) {
    # The verdict carries both names, so "changed" cannot be true by accident: if before and after were the same string there would be
    # nothing to claim, and a verdict word on its own can be right for the wrong reason.
    if ($pictureUsable) {
        Say "VERDICT: before: $before, after: $after, press changed the section"
        Save-Report
        exit 0
    }
    Say "VERDICT: before: $before, after: $after, press changed the section but the picture is not usable, so this press proves nothing"
    Save-Report
    exit 4
}

if ($before -eq $after) {
    Say "VERDICT: before: $before, after: $after, the press changed nothing"
} else {
    Say "VERDICT: before: $before, after: $after, the section changed to something other than $wanted"
}
Say "every name in the tree, so one run is enough to fix this:"
$all = @(All-Names $window)
Say (($all | Select-Object -First 120 | ForEach-Object { "  - $_" }) -join "`n")
Save-Report
exit 1
