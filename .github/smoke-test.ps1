# Starts the app, clicks through a round, and fails if the app crashes or the buttons do not follow the game.
param([string]$Exe, [string]$Screenshots)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Drawing, System.Windows.Forms
Add-Type -Namespace Win32 -Name Native -MemberDefinition @'
[StructLayout(LayoutKind.Sequential)] public struct Rect { public int Left, Top, Right, Bottom; }
[DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr window, out Rect rect);
[DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr window, ref Rect point);
[DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr window);
[DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
[DllImport("user32.dll")] public static extern void mouse_event(uint flags, int x, int y, uint data, IntPtr extra);
'@
New-Item -ItemType Directory -Force $Screenshots | Out-Null

function Find($root, $property, $value) {
    $root.FindFirst('Descendants', [Windows.Automation.PropertyCondition]::new($property, $value))
}
function Wait-For($what, $condition) {
    foreach ($i in 1..60) {
        if ($app.HasExited) { throw "The app exited with code $($app.ExitCode) while waiting for: $what" }
        $result = & $condition
        if ($result) { return $result }
        Start-Sleep -Milliseconds 500
    }
    Save-Screenshot 'failure'
    throw "Timed out waiting for: $what. Texts: $((Texts | Select-Object -First 10) -join ' | ')"
}
function Save-Screenshot($name) {
    (Get-Screen).Save("$Screenshots\$name.png")
}
function Button($name) { Find $window ([Windows.Automation.AutomationElement]::NameProperty) $name }
function Texts {
    $isText = [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ControlTypeProperty, [Windows.Automation.ControlType]::Text)
    $window.FindAll('Descendants', $isText) | ForEach-Object { $_.Current.Name }
}
function Click($name) { (Button $name).GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke() }
function Assert-Enabled([string[]]$enabled) {
    foreach ($name in 'New Game', 'Start Round', 'Skip Round', 'New Round', 'Reset Round') {
        $expected = $name -in $enabled
        Wait-For "'$name' enabled = $expected" { (Button $name).Current.IsEnabled -eq $expected } | Out-Null
    }
}
function Assert-Text($text) { Wait-For "text '$text'" { Button $text } | Out-Null }

function Get-Moves { $texts = @(Texts); [int]$texts[[Array]::IndexOf($texts, ($texts | Where-Object { $_ -like 'Moves:*' })) + 1] }
function Click-At($x, $y) {
    [Win32.Native]::SetCursorPos($x, $y) | Out-Null
    Start-Sleep -Milliseconds 50
    [Win32.Native]::mouse_event(2, 0, 0, 0, 0)
    Start-Sleep -Milliseconds 80
    [Win32.Native]::mouse_event(4, 0, 0, 0, 0)
    Start-Sleep -Milliseconds 50
}
# The game is 1275 x 810 (see MainWindow.xaml), and is shrunk and centered in the area below the buttons.
function Get-Board {
    $rect = [Win32.Native+Rect]::new(); [Win32.Native]::GetClientRect($app.MainWindowHandle, [ref]$rect) | Out-Null
    $origin = [Win32.Native+Rect]::new(); [Win32.Native]::ClientToScreen($app.MainWindowHandle, [ref]$origin) | Out-Null
    $top = (Button 'Start Round').Current.BoundingRectangle.Bottom
    $height = $origin.Top + $rect.Bottom - $top
    $scale = [Math]::Min(1.0, [Math]::Min($rect.Right / 1275.0, $height / 810.0))
    @{ Left = $origin.Left + ($rect.Right - 1275 * $scale) / 2 + 5 * $scale; Top = $top + ($height - 810 * $scale) / 2 + 5 * $scale; Field = 50 * $scale }
}
function Get-Screen {
    $bounds = [Windows.Forms.Screen]::PrimaryScreen.Bounds
    $bitmap = [Drawing.Bitmap]::new($bounds.Width, $bounds.Height)
    [Drawing.Graphics]::FromImage($bitmap).CopyFromScreen(0, 0, 0, 0, $bitmap.Size)
    $bitmap
}
# UI Automation does not show the robots, so look for fields with a bright color in the middle and a gray corner (goals are bright there too).
function Find-Robots($board) {
    $screen = Get-Screen
    foreach ($row in 0..15) {
        foreach ($column in 0..15) {
            $x = [int]($board.Left + ($column + 0.5) * $board.Field); $y = [int]($board.Top + ($row + 0.5) * $board.Field); $corner = [int](0.36 * $board.Field)
            if ($screen.GetPixel($x, $y).GetSaturation() -gt 0.9 -and $screen.GetPixel($x + $corner, $y + $corner).GetSaturation() -lt 0.3) { @{ X = $x; Y = $y } }
        }
    }
}
# The number of pixels that differ between two screenshots around a point.
function Compare-Field($before, $after, $x, $y) {
    $changed = 0
    foreach ($dx in -12..12) { foreach ($dy in -12..12) { if ($before.GetPixel($x + $dx, $y + $dy) -ne $after.GetPixel($x + $dx, $y + $dy)) { $changed++ } } }
    $changed
}
function Move-AnyRobot {
    [Win32.Native]::SetForegroundWindow($app.MainWindowHandle) | Out-Null
    $board = Get-Board
    $robots = @(Find-Robots $board)
    $report = @()
    foreach ($robot in $robots) {
        $before = Get-Screen
        Click-At $robot.X $robot.Y
        Start-Sleep 1
        $after = Get-Screen
        foreach ($offset in (-1, 0), (0, -1), (1, 0), (0, 1)) {
            $x = [int]($robot.X + $offset[0] * $board.Field); $y = [int]($robot.Y + $offset[1] * $board.Field)
            if ($x -lt $board.Left -or $y -lt $board.Top -or $x -gt $board.Left + 16 * $board.Field -or $y -gt $board.Top + 16 * $board.Field) { continue }
            $changed = Compare-Field $before $after $x $y
            $report += "($($robot.X),$($robot.Y)) $($offset -join ','): $changed"
            if ($changed -lt 20) { continue }

            # There is an arrow, so clicking it must move the robot.
            Save-Screenshot '2-arrows'
            Click-At $x $y
            Start-Sleep 3
            if ((Get-Moves) -ne 1) { Save-Screenshot 'failure'; throw "Clicking the arrow at $x,$y did not move the robot. Changed pixels: $($report -join '; ')" }
            return
        }
    }
    Save-Screenshot 'failure'
    throw "No arrows appeared after clicking the robots. Changed pixels: $($report -join '; '). Found $($robots.Count) robots. Board: $($board.Left), $($board.Top), field $($board.Field). Window: $($window.Current.BoundingRectangle)"
}
function Assert-Visible($name) {
    $text = (Button $name).Current
    $visible = $window.Current.BoundingRectangle
    if ($text.IsOffscreen -or !$visible.Contains($text.BoundingRectangle)) { throw "'$name' is not inside the window: $($text.BoundingRectangle) in $visible" }
}

$app = Start-Process $Exe -PassThru
try {
    $window = Wait-For 'the main window' { $app.Refresh(); if ($app.MainWindowHandle -ne 0) { [Windows.Automation.AutomationElement]::FromHandle($app.MainWindowHandle) } }
    $window.GetCurrentPattern([Windows.Automation.WindowPattern]::Pattern).SetWindowVisualState('Maximized')
    Wait-For 'the buttons' { Button 'Start Round' } | Out-Null

    Assert-Text 'Ready (1/17)'
    Assert-Enabled 'New Game', 'Start Round'
    Save-Screenshot '1-ready'

    Click 'Start Round'
    Assert-Enabled 'New Game', 'Skip Round'
    # Reading the window can take longer than a second, so accept any time after 0:00.
    Wait-For 'the timer to run' { Texts | Where-Object { $_ -match '^\d+:\d\d$' -and $_ -ne '0:00' } } | Out-Null
    Move-AnyRobot
    Save-Screenshot '3-moved'

    # The round is already over if the robot happened to reach the goal.
    if ((Button 'Skip Round').Current.IsEnabled) {
        # Only the first arrow key that is not blocked moves the robot, as it is not selected after that.
        $moves = Get-Moves
        [Windows.Forms.SendKeys]::SendWait('b{LEFT}{UP}{RIGHT}{DOWN}')
        Start-Sleep 3
        if ((Get-Moves) -ne $moves + 1) { Save-Screenshot 'failure'; throw "Moving a robot with the keyboard changed the moves from $moves to $(Get-Moves)" }
        Save-Screenshot '4-moved-with-keyboard'
    }

    if ((Button 'Skip Round').Current.IsEnabled) { Click 'Skip Round' }
    Assert-Text 'Round Done'
    Assert-Enabled 'New Game', 'New Round', 'Reset Round'
    Save-Screenshot '5-round-done'

    Click 'New Round'
    Assert-Text 'Ready (2/17)'
    Assert-Enabled 'New Game', 'Start Round'

    # Skip the rest of the rounds. Finding a button is slow, so do it only once.
    $buttons = @{}
    foreach ($name in 'Start Round', 'Skip Round', 'New Round') { $buttons[$name] = Button $name }
    foreach ($round in 2..17) {
        foreach ($name in 'New Round', 'Start Round', 'Skip Round') {
            if ($round -eq 2 -and $name -eq 'New Round') { continue }
            Wait-For "'$name' in round $round" { $buttons[$name].Current.IsEnabled } | Out-Null
            $buttons[$name].GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
        }
    }
    Assert-Text 'Game Done'
    Assert-Enabled 'New Game', 'Reset Round'
    Save-Screenshot '6-game-done'

    Click 'New Game'
    Assert-Text 'Ready (1/17)'
    Start-Sleep 1
    Save-Screenshot '7-new-game'

    $window.GetCurrentPattern([Windows.Automation.WindowPattern]::Pattern).SetWindowVisualState('Normal')
    $window.GetCurrentPattern([Windows.Automation.TransformPattern]::Pattern).Resize(800, 560)
    Start-Sleep 2
    Save-Screenshot '8-small-window'
    Assert-Visible 'Ready (1/17)'
    Assert-Visible (Texts | Where-Object { $_ -like '*Ricochet Robots is a*' } | Select-Object -First 1)
    Write-Output '::notice::The app started and followed the game.'
}
catch { Write-Output "::error::$_"; exit 1 }
finally { if (!$app.HasExited) { $app.Kill() } }
