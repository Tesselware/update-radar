[CmdletBinding()]
param(
    [switch]$SkipPackage
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
if (-not $SkipPackage) {
    & (Join-Path $PSScriptRoot 'package.ps1')
}

$compiler = Get-Command iscc.exe -ErrorAction SilentlyContinue
if ($null -eq $compiler) {
    Write-Warning 'Inno Setup compiler (ISCC.exe) is not installed. installer/Tesselware.UpdateRadar.iss is ready for a machine with Inno Setup.'
    exit 0
}

$iss = Join-Path $root 'installer\Tesselware.UpdateRadar.iss'
& $compiler.Source '/DAppVersion=0.1.0' $iss
if ($LASTEXITCODE -ne 0) {
    throw "Inno Setup failed with exit code $LASTEXITCODE"
}
Write-Output "Installer created under $(Join-Path $root 'release\installer')"
