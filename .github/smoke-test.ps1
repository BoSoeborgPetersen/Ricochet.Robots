# Starts the app, clicks through a round, and fails if the app crashes or the buttons do not follow the game.
# Start is the path of an exe, or shell:AppsFolder\ and the id of an installed app.
param([string]$Start, [string]$Screenshots)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Drawing, System.Windows.Forms
Add-Type -Namespace Win32 -Name Native -MemberDefinition @'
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
        if ($app.HasExited) { throw "The app exited while waiting for: $what" }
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

function Get-Moves { [int]((Texts | Where-Object { $_ -like 'Moves: *' }) -replace 'Moves: ') }
function Click-At($x, $y) {
    [Win32.Native]::SetCursorPos($x, $y) | Out-Null
    Start-Sleep -Milliseconds 50
    [Win32.Native]::mouse_event(2, 0, 0, 0, 0)
    Start-Sleep -Milliseconds 80
    [Win32.Native]::mouse_event(4, 0, 0, 0, 0)
    Start-Sleep -Milliseconds 50
}
function Get-Screen {
    $bounds = [Windows.Forms.Screen]::PrimaryScreen.Bounds
    $bitmap = [Drawing.Bitmap]::new($bounds.Width, $bounds.Height)
    [Drawing.Graphics]::FromImage($bitmap).CopyFromScreen(0, 0, 0, 0, $bitmap.Size)
    $bitmap
}
# The fields and arrows with a matching description. Their properties are read all at once, as reading them one by one is slow.
function Images($like) {
    $cache = [Windows.Automation.CacheRequest]::new()
    $cache.Add([Windows.Automation.AutomationElement]::NameProperty)
    $cache.Add([Windows.Automation.AutomationElement]::BoundingRectangleProperty)
    $isImage = [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ControlTypeProperty, [Windows.Automation.ControlType]::Image)
    $active = $cache.Activate()
    try { $window.FindAll('Descendants', $isImage) | ForEach-Object { $_.Cached } | Where-Object { $_.Name -like $like } }
    finally { $active.Dispose() }
}
function Click-Image($image) {
    $area = $image.BoundingRectangle
    Click-At ($area.X + $area.Width / 2) ($area.Y + $area.Height / 2)
    Start-Sleep 1
}
function Move-AnyRobot {
    [Win32.Native]::SetForegroundWindow($app.MainWindowHandle) | Out-Null
    $robots = @(Images 'Row * robot*')
    if ($robots.Count -ne 5) { Save-Screenshot 'failure'; throw "Found $($robots.Count) robots. Images: $((Images '*' | Select-Object -First 5 -ExpandProperty Name) -join ' | ')" }
    foreach ($robot in $robots) {
        Click-Image $robot
        $arrow = Images 'Move *' | Select-Object -First 1
        if (!$arrow) { continue }

        Save-Screenshot '2-arrows'
        Click-Image $arrow
        Start-Sleep 2
        if ((Get-Moves) -ne 1 -or (Images $robot.Name)) { Save-Screenshot 'failure'; throw "Clicking '$($arrow.Name)' did not move the robot at '$($robot.Name)'" }
        return
    }
    Save-Screenshot 'failure'
    throw 'No arrows appeared after clicking the robots'
}
function Assert-Visible($name) {
    $text = (Button $name).Current
    $visible = $window.Current.BoundingRectangle
    if ($text.IsOffscreen -or !$visible.Contains($text.BoundingRectangle)) { throw "'$name' is not inside the window: $($text.BoundingRectangle) in $visible" }
}

Start-Process $Start
$app = $null
try {
    foreach ($i in 1..60) { if ($app = Get-Process Ricochet.Robots -ErrorAction Ignore) { break }; Start-Sleep -Milliseconds 500 }
    if (!$app) { throw 'The app did not start' }
    $window = Wait-For 'the main window' { $app.Refresh(); if ($app.MainWindowHandle -ne 0) { [Windows.Automation.AutomationElement]::FromHandle($app.MainWindowHandle) } }
    Wait-For 'the buttons' { Button 'Start Round' } | Out-Null

    if ($window.GetCurrentPattern([Windows.Automation.WindowPattern]::Pattern).Current.WindowVisualState -ne 'Maximized') { throw 'The window is not maximized' }

    Assert-Text 'Ready (1/17)'
    Assert-Enabled 'New Game', 'Start Round'
    Save-Screenshot '1-ready'

    $robots = (Images 'Row * robot*').Name | Sort-Object
    Click 'Start Round'
    Assert-Enabled 'New Game', 'Skip Round'
    # Reading the window can take longer than a second, so accept any time after 0:00.
    Wait-For 'the timer to run' { Texts | Where-Object { $_ -like 'Time: *' -and $_ -ne 'Time: 0:00' } } | Out-Null
    Move-AnyRobot
    Save-Screenshot '3-moved'

    # The round can not be over yet, as a robot has to turn before it reaches the goal.
    # Only the first arrow key that is not blocked moves the robot, as it is not selected after that.
    $moves = Get-Moves
    [Windows.Forms.SendKeys]::SendWait('b{LEFT}{UP}{RIGHT}{DOWN}')
    Start-Sleep 3
    if ((Get-Moves) -ne $moves + 1) { Save-Screenshot 'failure'; throw "Moving a robot with the keyboard changed the moves from $moves to $(Get-Moves)" }
    Save-Screenshot '4-moved-with-keyboard'

    # The round is already over if the robot happened to reach the goal.
    $skip = (Button 'Skip Round').Current.IsEnabled
    if ($skip) { Click 'Skip Round' }
    Assert-Text 'Round Done'
    $robotsAfter = (Images 'Row * robot*').Name | Sort-Object
    if ($skip -and "$robotsAfter" -ne "$robots") { Save-Screenshot 'failure'; throw "Skipping the round did not move the robots back from '$robotsAfter' to '$robots'" }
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
    $visible = $window.Current.BoundingRectangle
    $fields = @(Images 'Row *' | Where-Object { $visible.Contains($_.BoundingRectangle) })
    if ($fields.Count -ne 256) { throw "Only $($fields.Count) fields are inside the small window" }
    Assert-Visible (Texts | Where-Object { $_ -like '*Ricochet Robots is a*' } | Select-Object -First 1)
    Write-Output '::notice::The app started and followed the game.'
}
catch { Write-Output "::error::$_"; exit 1 }
finally { if ($app -and !$app.HasExited) { $app.Kill() } }
