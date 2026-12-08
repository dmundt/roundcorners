<#
.SYNOPSIS
    Builds RoundScreen release artifacts: Native AOT exe, portable ZIP, MSI, unsigned Command Palette MSIX and SHA256SUMS.
.EXAMPLE
    ./build.ps1 -Version 1.2.0
#>
[CmdletBinding()]
param(
    [ValidatePattern('^\d+\.\d+\.\d+$')]
    [string] $Version = '1.0.0',

    [string] $Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$root = $PSScriptRoot
$artifacts = Join-Path $root 'artifacts'
$publish = Join-Path $artifacts 'publish'
$companion = Join-Path $artifacts 'companion'
$name = "RoundScreen-$Version-win-x64"

function Invoke-Step([string] $Title, [scriptblock] $Action) {
    Write-Host "==> $Title" -ForegroundColor Cyan
    & $Action
    if ($LASTEXITCODE -ne 0) { throw "$Title failed (exit code $LASTEXITCODE)." }
}

if (Test-Path $artifacts) { Remove-Item $artifacts -Recurse -Force }
New-Item -ItemType Directory -Path $publish | Out-Null

Invoke-Step 'Publish (Native AOT)' {
    dotnet publish (Join-Path $root 'src\RoundScreen\RoundScreen.csproj') -c $Configuration -r win-x64 `
        -p:Version=$Version -p:DebugType=none -o $publish --nologo
}

Write-Host '==> Portable ZIP' -ForegroundColor Cyan
$zipDir = Join-Path $artifacts 'zip'
New-Item -ItemType Directory -Path $zipDir | Out-Null
Copy-Item (Join-Path $publish 'RoundScreen.exe'), (Join-Path $root 'README.md') $zipDir
Compress-Archive -Path (Join-Path $zipDir '*') -DestinationPath (Join-Path $artifacts "$name.zip")
Remove-Item $zipDir -Recurse -Force

Invoke-Step 'MSI' {
    dotnet build (Join-Path $root 'installer\RoundScreen.Installer.wixproj') -c $Configuration `
        -p:Version=$Version -p:RoundScreenPublishDir="$publish\" -o $artifacts --no-incremental --nologo
}

Write-Host '==> Prepare Command Palette package version' -ForegroundColor Cyan
$companionManifest = Join-Path $artifacts 'Package.appxmanifest'
[xml] $manifest = Get-Content (Join-Path $root 'src\RoundScreen.Companion\Package.appxmanifest') -Raw
$identity = $manifest.SelectSingleNode("/*[local-name()='Package']/*[local-name()='Identity']")
$identity.SetAttribute('Version', "$Version.0")
$manifest.Save($companionManifest)

try {
    Invoke-Step 'Command Palette MSIX (unsigned)' {
        dotnet build (Join-Path $root 'src\RoundScreen.Companion\RoundScreen.Companion.csproj') -c $Configuration `
            -p:Version=$Version -p:AppxPackageVersion="$Version.0" -p:AppxManifestPath="$companionManifest" `
            -p:AppxPackageDir="$companion\" --nologo
    }

    $companionPackage = Get-ChildItem $companion -File -Filter '*.msix' -Recurse | Select-Object -First 1
    if ($null -eq $companionPackage) { throw 'Command Palette MSIX was not produced.' }
    Copy-Item $companionPackage.FullName (Join-Path $artifacts "$name-cmdpal-unsigned.msix")
}
finally {
    Remove-Item $companionManifest -Force
}

Remove-Item $companion -Recurse -Force

Write-Host '==> Checksums' -ForegroundColor Cyan
Get-ChildItem $artifacts -File -Include *.zip, *.msi, *.msix -Recurse |
    ForEach-Object { '{0}  {1}' -f (Get-FileHash $_.FullName -Algorithm SHA256).Hash.ToLowerInvariant(), $_.Name } |
    Set-Content (Join-Path $artifacts 'SHA256SUMS.txt') -Encoding ascii

Get-ChildItem $artifacts -File | Format-Table Name, Length -AutoSize
