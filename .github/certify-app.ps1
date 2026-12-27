# Runs the tests that the Microsoft Store also does on a package, and fails if one that is required fails.
param([string]$Package, [string]$Report)
$ErrorActionPreference = 'Stop'

$kit = "${env:ProgramFiles(x86)}\Windows Kits\10\App Certification Kit\appcert.exe"
& $kit reset | Out-Host
& $kit test -appxpackagepath $Package -reportoutputpath $Report | Out-Host
if (!(Test-Path $Report)) { Write-Host '::error::The certification kit made no report'; exit 1 }

$tests = ([xml](Get-Content $Report)).SelectNodes('//TEST')
$failed = $tests | Where-Object { $_.RESULT.InnerText.Trim() -ne 'PASS' }
foreach ($test in $failed) {
    $messages = $test.SelectNodes('MESSAGES/MESSAGE') | Select-Object -First 5 | ForEach-Object { $_.TEXT }
    $level = $test.RESULT.InnerText.Trim() -eq 'FAIL' -and $test.OPTIONAL -ne 'TRUE' ? 'error' : 'warning'
    Write-Host "::$level::$($test.NAME) ($($test.RESULT.InnerText.Trim()), optional: $($test.OPTIONAL)): $($messages -join ' | ')"
}
Write-Host "::notice::$($tests.Count - @($failed).Count) of $($tests.Count) certification tests passed"
if (!$tests.Count -or ($failed | Where-Object { $_.RESULT.InnerText.Trim() -eq 'FAIL' -and $_.OPTIONAL -ne 'TRUE' })) { exit 1 }
