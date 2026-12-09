<#
.SYNOPSIS
    Builds RoundCorners release artifacts: Native AOT exe, portable ZIP, MSI and SHA256SUMS.
.EXAMPLE
    ./build.ps1 -Version 1.2.0
#>
[CmdletBinding()]
param(
    [ValidatePattern('^\d+\.\d+\.\d+$')]
    [string] $Version = '0.9.0',

    [string] $Configuration = 'Release',

    [ValidateSet('x64', 'arm64', 'all')]
    [string] $Architecture = 'x64'
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$root = $PSScriptRoot
$artifacts = Join-Path $root 'artifacts'
$architectures = if ($Architecture -eq 'all') { @('x64', 'arm64') } else { @($Architecture) }
$releaseFiles = @()

function Invoke-Step([string] $Title, [scriptblock] $Action) {
    Write-Host "==> $Title" -ForegroundColor Cyan
    & $Action
    if ($LASTEXITCODE -ne 0) { throw "$Title failed (exit code $LASTEXITCODE)." }
}

foreach ($targetArchitecture in $architectures) {
    $runtimeIdentifier = "win-$targetArchitecture"
    $platformTarget = if ($targetArchitecture -eq 'arm64') { 'ARM64' } else { 'x64' }
    $name = "RoundCorners-$Version-$runtimeIdentifier"
    $staging = Join-Path $artifacts ('.build-' + [guid]::NewGuid().ToString('N'))
    $publish = Join-Path $staging 'publish'

    New-Item -ItemType Directory -Path $publish -Force | Out-Null
    try {
        Invoke-Step "Publish Native AOT ($runtimeIdentifier)" {
            dotnet publish (Join-Path $root 'src\RoundCorners\RoundCorners.csproj') -c $Configuration -r $runtimeIdentifier `
                -p:PlatformTarget=$platformTarget -p:Version=$Version -p:DebugType=none -o $publish --nologo
        }

        Write-Host "==> Portable ZIP ($runtimeIdentifier)" -ForegroundColor Cyan
        $zipDir = Join-Path $staging 'zip'
        New-Item -ItemType Directory -Path $zipDir | Out-Null
        Copy-Item (Join-Path $publish 'RoundCorners.exe'), (Join-Path $root 'README.md') $zipDir
        Compress-Archive -Path (Join-Path $zipDir '*') -DestinationPath (Join-Path $staging "$name.zip")

        Invoke-Step "MSI ($runtimeIdentifier)" {
            dotnet build (Join-Path $root 'installer\RoundCorners.Installer.wixproj') -c $Configuration `
                -p:Version=$Version -p:InstallerPlatform=$targetArchitecture -p:RoundCornersPublishDir="$publish\" `
                -o $staging --no-incremental --nologo
        }

        $releaseFiles += @("$name.zip", "$name.msi")
        foreach ($file in @("$name.zip", "$name.msi")) {
            Copy-Item (Join-Path $staging $file) (Join-Path $artifacts $file) -Force
        }
    }
    finally {
        Remove-Item -LiteralPath $staging -Recurse -Force
    }
}

Write-Host '==> Checksums' -ForegroundColor Cyan
$releaseFiles | ForEach-Object {
    '{0}  {1}' -f (Get-FileHash (Join-Path $artifacts $_) -Algorithm SHA256).Hash.ToLowerInvariant(), $_
} | Set-Content (Join-Path $artifacts 'SHA256SUMS.txt') -Encoding ascii

@($releaseFiles + 'SHA256SUMS.txt') | ForEach-Object {
    Get-Item -LiteralPath (Join-Path $artifacts $_)
} | Format-Table Name, Length -AutoSize
