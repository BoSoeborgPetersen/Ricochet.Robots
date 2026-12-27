# Builds the package for the Microsoft Store, and installs a copy of it that is signed with a temporary certificate.
# Returns what to start. The package in the folder is not signed, as the Store does that.
param([string]$Project, [string]$Folder)
$ErrorActionPreference = 'Stop'
trap { Write-Host "::error::$("$_ $($_.InvocationInfo.PositionMessage)" -replace '\r?\n', '%0A')"; exit 1 }

function Run($what, $command) {
    $output = & $command 2>&1
    $output | Out-Host
    if ($LASTEXITCODE) { throw "$what failed: $($output | Select-String 'error' | Select-Object -First 5)" }
}

$manifest = [xml](Get-Content "$(Split-Path $Project)/Package.appxmanifest")
$identity = $manifest.Package.Identity
$tools = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\10.*\x64\makeappx.exe" | Sort-Object { [version]$_.Directory.Parent.Name } | Select-Object -Last 1 -ExpandProperty DirectoryName

New-Item -ItemType Directory -Force "$Folder\packages", "$Folder\signed" | Out-Null
foreach ($platform in 'x64', 'ARM64') {
    Run "Building for $platform" {
        dotnet publish $Project -c Release -r "win-$($platform.ToLower())" --self-contained "-p:Platform=$platform" -p:WindowsAppSDKSelfContained=true -p:GenerateAppxPackageOnBuild=true -p:AppxBundle=Never -p:AppxPackageSigningEnabled=false "-p:AppxPackageDir=$Folder\$platform\"
    }
    $package = @(Get-ChildItem "$Folder\$platform" -Recurse -Filter *.msix | Where-Object FullName -NotLike '*\Dependencies\*')
    if ($package.Count -ne 1) { throw "Expected one package for ${platform}: $((Get-ChildItem "$Folder\$platform" -Recurse).FullName -join ', ')" }
    Copy-Item $package[0] "$Folder\packages\$platform.msix"
}
$bundle = "$Folder\Glidebots.msixbundle"
Run 'Making the bundle' { & "$tools\makeappx.exe" bundle /o /bv $identity.Version /d "$Folder\packages" /p $bundle }

$certificate = New-SelfSignedCertificate -Type CodeSigningCert -Subject $identity.Publisher -CertStoreLocation Cert:\CurrentUser\My
Export-Certificate -Cert $certificate -FilePath "$Folder\test.cer" | Out-Null
Import-Certificate -FilePath "$Folder\test.cer" -CertStoreLocation Cert:\LocalMachine\TrustedPeople | Out-Null
$signed = Copy-Item $bundle "$Folder\signed" -PassThru
Run 'Signing' { & "$tools\signtool.exe" sign /fd SHA256 /sha1 $certificate.Thumbprint $signed.FullName }
Add-AppxPackage $signed.FullName

$installed = Get-AppxPackage $identity.Name
if (!$installed) { throw 'The app is not installed' }
$licenses = Get-Content "$($installed.InstallLocation)\Licenses.txt" -Raw
foreach ($part in '.NET', 'CommunityToolkit.Mvvm', 'Microsoft.WindowsAppSDK.WinUI', 'Microsoft.WindowsAppSDK.Runtime', 'Microsoft.Web.WebView2') {
    if (!$licenses.Contains("===== $part")) { throw "The license of $part is not in the package" }
}
Write-Host "::notice::Installed $($manifest.Package.Properties.DisplayName) $($installed.Version) for $($installed.Architecture) from a package of $([int]($signed.Length / 1MB)) MB"
"shell:AppsFolder\$($installed.PackageFamilyName)!$($manifest.Package.Applications.Application.Id)"
