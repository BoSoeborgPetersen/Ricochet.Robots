# Starts the app, clicks through a round, and fails if the app crashes or the buttons do not follow the game.
param([string]$Exe, [string]$Screenshots)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Drawing, System.Windows.Forms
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
    $bounds = [Windows.Forms.Screen]::PrimaryScreen.Bounds
    $bitmap = [Drawing.Bitmap]::new($bounds.Width, $bounds.Height)
    [Drawing.Graphics]::FromImage($bitmap).CopyFromScreen(0, 0, 0, 0, $bitmap.Size)
    $bitmap.Save("$Screenshots\$name.png")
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
    Save-Screenshot '2-in-progress'

    Click 'Skip Round'
    Assert-Text 'Round Done'
    Assert-Enabled 'New Game', 'New Round', 'Reset Round'

    Click 'New Round'
    Assert-Text 'Ready (2/17)'
    Assert-Enabled 'New Game', 'Start Round'

    Click 'New Game'
    Assert-Text 'Ready (1/17)'
    Start-Sleep 1
    Save-Screenshot '3-new-game'
    Write-Output '::notice::The app started and followed the game.'
}
catch { Write-Output "::error::$_"; exit 1 }
finally { if (!$app.HasExited) { $app.Kill() } }
