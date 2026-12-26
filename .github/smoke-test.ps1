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
# The buttons that are not needed in the current state are disabled or not shown.
function Is-Enabled($name) { $button = Button $name; [bool]($button -and $button.Current.IsEnabled) }
function Assert-Enabled([string[]]$enabled) {
    foreach ($name in 'Start', 'Undo', 'Restart', 'Skip', 'Next round', 'Try again') {
        $expected = $name -in $enabled
        Wait-For "'$name' enabled = $expected" { (Is-Enabled $name) -eq $expected } | Out-Null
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
function Press($keys) {
    [Win32.Native]::SetForegroundWindow($app.MainWindowHandle) | Out-Null
    [Windows.Forms.SendKeys]::SendWait($keys)
}
function Get-Screen {
    $bounds = [Windows.Forms.Screen]::PrimaryScreen.Bounds
    $bitmap = [Drawing.Bitmap]::new($bounds.Width, $bounds.Height)
    [Drawing.Graphics]::FromImage($bitmap).CopyFromScreen(0, 0, 0, 0, $bitmap.Size)
    $bitmap
}
# The elements with a matching name. Their properties are read all at once, as reading them one by one is slow.
function Elements($type, $like) {
    $cache = [Windows.Automation.CacheRequest]::new()
    $cache.Add([Windows.Automation.AutomationElement]::NameProperty)
    $cache.Add([Windows.Automation.AutomationElement]::BoundingRectangleProperty)
    $isType = [Windows.Automation.PropertyCondition]::new([Windows.Automation.AutomationElement]::ControlTypeProperty, [Windows.Automation.ControlType]::$type)
    $active = $cache.Activate()
    try { $window.FindAll('Descendants', $isType) | ForEach-Object { $_.Cached } | Where-Object { $_.Name -like $like } }
    finally { $active.Dispose() }
}
function Fields($like) { Elements 'Image' $like }
# There is also a target for any robot, so look for the colors.
function Robots { Fields 'Row *' | Where-Object { $_.Name -match '(Purple|Blue|Green|Yellow|Red) robot' } }
function Click-Element($element) {
    $area = $element.BoundingRectangle
    Click-At ($area.X + $area.Width / 2) ($area.Y + $area.Height / 2)
    Start-Sleep 1
}
function Move-AnyRobot {
    $robots = @(Robots)
    if ($robots.Count -ne 5) { Save-Screenshot 'failure'; throw "Found $($robots.Count) robots. Fields: $((Fields '*' | Select-Object -First 5 -ExpandProperty Name) -join ' | ')" }
    foreach ($robot in $robots) {
        Click-Element $robot
        $arrow = Elements 'Button' 'Move *' | Select-Object -First 1
        if (!$arrow) { continue }

        Save-Screenshot '2-arrows'
        Click-Element $arrow
        if ((Get-Moves) -ne 1 -or (Fields $robot.Name)) { Save-Screenshot 'failure'; throw "Clicking '$($arrow.Name)' did not move the robot at '$($robot.Name)'" }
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
    Wait-For 'the buttons' { Button 'Start' } | Out-Null

    if ($window.GetCurrentPattern([Windows.Automation.WindowPattern]::Pattern).Current.WindowVisualState -ne 'Maximized') { throw 'The window is not maximized' }

    Assert-Text 'Round 1 of 17'
    Assert-Enabled 'Start'
    Save-Screenshot '1-ready'

    $robots = (Robots).Name | Sort-Object
    Press '{ENTER}'
    Assert-Enabled 'Skip'
    # Reading the window can take longer than a second, so accept any time after 0:00.
    Wait-For 'the timer to run' { Texts | Where-Object { $_ -like 'Time: *' -and $_ -ne 'Time: 0:00' } } | Out-Null
    Move-AnyRobot
    Assert-Enabled 'Undo', 'Restart', 'Skip'
    Save-Screenshot '3-moved'

    # The keys that come while a robot is still sliding are ignored, so this can be more than one move.
    Press 'b{LEFT}{UP}{RIGHT}{DOWN}'
    Start-Sleep 2
    $moves = Get-Moves
    if ($moves -lt 2) { Save-Screenshot 'failure'; throw 'The keyboard did not move a robot' }
    Save-Screenshot '4-moved-with-keyboard'

    # The round is already over if the robot happened to reach the goal.
    if (Is-Enabled 'Skip') {
        Press '{BACKSPACE}'
        Wait-For 'the move to be taken back' { (Get-Moves) -eq $moves - 1 } | Out-Null

        Click 'New game'
        Wait-For 'the question before a new game' { Button 'Keep playing' } | Out-Null
        Start-Sleep 1
        Save-Screenshot '5-question'
        Click 'Keep playing'
        Wait-For 'the question to close' { !(Button 'Keep playing') } | Out-Null
        Assert-Text 'Round 1 of 17'
        Click 'Restart'
    }
    else { Click 'Try again' }
    Wait-For 'the moves to start over' { (Get-Moves) -eq 0 } | Out-Null
    $robotsAfter = (Robots).Name | Sort-Object
    if ("$robotsAfter" -ne "$robots") { Save-Screenshot 'failure'; throw "Restarting the round did not move the robots back from '$robotsAfter' to '$robots'" }

    foreach ($round in 2..17) {
        Click 'Skip'
        Assert-Text "Round $round of 17"
    }
    Click 'Skip'
    Assert-Text 'Game over'
    Assert-Enabled 'Try again'
    Save-Screenshot '6-game-over'

    Press '{ENTER}'
    Assert-Text 'Round 1 of 17'
    Assert-Enabled 'Start'
    Start-Sleep 1
    Save-Screenshot '7-new-game'

    $window.GetCurrentPattern([Windows.Automation.WindowPattern]::Pattern).SetWindowVisualState('Normal')
    $window.GetCurrentPattern([Windows.Automation.TransformPattern]::Pattern).Resize(800, 560)
    Start-Sleep 2
    Save-Screenshot '8-small-window'
    Assert-Visible 'Round 1 of 17'
    $visible = $window.Current.BoundingRectangle
    $fields = @(Fields 'Row *' | Where-Object { $visible.Contains($_.BoundingRectangle) })
    if ($fields.Count -ne 256) { throw "Only $($fields.Count) fields are inside the small window" }
    Assert-Visible 'Select the Red robot'
    Write-Output '::notice::The app started and followed the game.'
}
catch { Write-Output "::error::$_"; exit 1 }
finally { if ($app -and !$app.HasExited) { $app.Kill() } }
