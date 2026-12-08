<#
.SYNOPSIS
    Builds RoundScreen release artifacts: Native AOT exe, portable ZIP, MSI and SHA256SUMS.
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
$staging = Join-Path $artifacts ('.build-' + [guid]::NewGuid().ToString('N'))
$publish = Join-Path $staging 'publish'
$name = "RoundScreen-$Version-win-x64"

function Invoke-Step([string] $Title, [scriptblock] $Action) {
    Write-Host "==> $Title" -ForegroundColor Cyan
    & $Action
    if ($LASTEXITCODE -ne 0) { throw "$Title failed (exit code $LASTEXITCODE)." }
}

New-Item -ItemType Directory -Path $publish -Force | Out-Null
try {
    Invoke-Step 'Publish (Native AOT)' {
        dotnet publish (Join-Path $root 'src\RoundScreen\RoundScreen.csproj') -c $Configuration -r win-x64 `
            -p:Version=$Version -p:DebugType=none -o $publish --nologo
    }

    Write-Host '==> Portable ZIP' -ForegroundColor Cyan
    $zipDir = Join-Path $staging 'zip'
    New-Item -ItemType Directory -Path $zipDir | Out-Null
    Copy-Item (Join-Path $publish 'RoundScreen.exe'), (Join-Path $root 'README.md') $zipDir
    Compress-Archive -Path (Join-Path $zipDir '*') -DestinationPath (Join-Path $staging "$name.zip")

    Invoke-Step 'MSI' {
        dotnet build (Join-Path $root 'installer\RoundScreen.Installer.wixproj') -c $Configuration `
            -p:Version=$Version -p:RoundScreenPublishDir="$publish\" -o $staging --no-incremental --nologo
    }

    $releaseFiles = @("$name.zip", "$name.msi")
    foreach ($file in $releaseFiles) {
        Copy-Item (Join-Path $staging $file) (Join-Path $artifacts $file) -Force
    }

    Write-Host '==> Checksums' -ForegroundColor Cyan
    $releaseFiles | ForEach-Object {
        '{0}  {1}' -f (Get-FileHash (Join-Path $artifacts $_) -Algorithm SHA256).Hash.ToLowerInvariant(), $_
    } | Set-Content (Join-Path $artifacts 'SHA256SUMS.txt') -Encoding ascii
}
finally {
    Remove-Item -LiteralPath $staging -Recurse -Force
}

@($releaseFiles + 'SHA256SUMS.txt') | ForEach-Object {
    Get-Item -LiteralPath (Join-Path $artifacts $_)
} | Format-Table Name, Length -AutoSize
