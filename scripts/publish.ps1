[CmdletBinding()]
param(
    [ValidateSet('Release', 'Debug')]
    [string]$Configuration = 'Release',
    [ValidateSet('win-x64')]
    [string]$Runtime = 'win-x64',
    [switch]$NoRestore
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$project = Join-Path $root 'src\Tesselware.UpdateRadar\Tesselware.UpdateRadar.csproj'
$publishRoot = Join-Path $root 'release\publish'
$publishDir = Join-Path $publishRoot $Runtime

New-Item -ItemType Directory -Force -Path $publishDir | Out-Null

$arguments = @(
    'publish', $project,
    '--configuration', $Configuration,
    '--runtime', $Runtime,
    '--self-contained', 'true',
    '--output', $publishDir,
    '-p:PublishSingleFile=false',
    '-p:DebugType=None',
    '-p:DebugSymbols=false'
)
if ($NoRestore) {
    $arguments += '--no-restore'
}

& dotnet @arguments
if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE"
}

$metadata = [ordered]@{
    product = 'Tesselware Update Radar'
    studio = 'Tesselware Labs'
    version = '0.3.0'
    runtime = $Runtime
    configuration = $Configuration
    publishedAtUtc = [DateTime]::UtcNow.ToString('O')
}
$metadata | ConvertTo-Json | Set-Content -Encoding UTF8 (Join-Path $publishDir 'release-metadata.json')
Write-Output "Published $project to $publishDir"


