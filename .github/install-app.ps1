# Builds the installer, signs it with a temporary certificate, installs it, and returns what to start.
param([string]$Project, [string]$Folder)
$ErrorActionPreference = 'Stop'
trap { Write-Host "::error::$("$_ $($_.InvocationInfo.PositionMessage)" -replace '\r?\n', '%0A')"; exit 1 }
# This module does not work in PowerShell 7 itself.
Import-Module Appx -UseWindowsPowerShell -WarningAction Ignore

$manifest = [xml](Get-Content "$(Split-Path $Project)/Package.appxmanifest")
$identity = $manifest.Package.Identity

$certificate = New-SelfSignedCertificate -Type CodeSigningCert -Subject $identity.Publisher -CertStoreLocation Cert:\CurrentUser\My
New-Item -ItemType Directory -Force $Folder | Out-Null
Export-Certificate $certificate -FilePath "$Folder\test.cer" | Out-Null
Import-Certificate "$Folder\test.cer" -CertStoreLocation Cert:\LocalMachine\TrustedPeople | Out-Null

$output = dotnet publish $Project -c Release -r win-x64 --self-contained -p:Platform=x64 -p:WindowsAppSDKSelfContained=true -p:GenerateAppxPackageOnBuild=true -p:AppxBundle=Never -p:AppxPackageSigningEnabled=true -p:PackageCertificateThumbprint=$($certificate.Thumbprint) "-p:AppxPackageDir=$Folder\"
$output | Out-Host
if ($LASTEXITCODE) { throw "Building the installer failed: $($output | Select-String ' error ' | Select-Object -First 5)" }

$package = Get-ChildItem $Folder -Recurse -Filter *.msix | Where-Object FullName -NotLike '*\Dependencies\*' | Select-Object -First 1
if (!$package) { throw "No installer in: $((Get-ChildItem $Folder -Recurse).FullName -join ', ')" }
$dependencies = @(Get-ChildItem $Folder -Recurse -Filter *.msix | Where-Object FullName -Like '*\Dependencies\x64\*' | ForEach-Object FullName)
if ($dependencies) { Add-AppxPackage $package.FullName -DependencyPath $dependencies } else { Add-AppxPackage $package.FullName }

$installed = Get-AppxPackage $identity.Name
if (!$installed) { throw 'The app is not installed' }
Write-Host "::notice::Installed $($manifest.Package.Properties.DisplayName) $($installed.Version) from a package of $([int]($package.Length / 1MB)) MB"
"shell:AppsFolder\$($installed.PackageFamilyName)!$($manifest.Package.Applications.Application.Id)"
