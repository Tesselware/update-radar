[CmdletBinding()]
param(
    [ValidateSet('win-x64')]
    [string]$Runtime = 'win-x64'
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$publishScript = Join-Path $PSScriptRoot 'publish.ps1'
& $publishScript -Configuration Release -Runtime $Runtime
if ($LASTEXITCODE -ne 0) {
    throw "Publish step failed with exit code $LASTEXITCODE"
}

$publishDir = Join-Path $root "release\publish\$Runtime"
$packageRoot = Join-Path $root 'release\package'
$stage = Join-Path $packageRoot "Tesselware.UpdateRadar-0.3.0-$Runtime"
$zipPath = Join-Path $root "release\Tesselware.UpdateRadar-0.3.0-$Runtime.zip"

New-Item -ItemType Directory -Force -Path $stage | Out-Null
Copy-Item -Path (Join-Path $publishDir '*') -Destination $stage -Recurse -Force
Copy-Item -Path (Join-Path $root 'README.md'), (Join-Path $root 'LICENSE'), (Join-Path $root 'PRIVACY.md') -Destination $stage -Force

Add-Type -AssemblyName System.IO.Compression.FileSystem
if (Test-Path -LiteralPath $zipPath) {
    Remove-Item -LiteralPath $zipPath -Force
}
[System.IO.Compression.ZipFile]::CreateFromDirectory(
    $stage,
    $zipPath,
    [System.IO.Compression.CompressionLevel]::Optimal,
    $false)

Write-Output "Portable package created at $zipPath"


