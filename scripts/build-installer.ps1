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
    Write-Warning 'Inno Setup compiler (ISCC.exe) is not installed. Building the self-contained bootstrapper installer instead.'
    $bootstrapper = Join-Path $root 'installer\Bootstrapper\Tesselware.UpdateRadar.Bootstrapper.csproj'
    $outputDir = Join-Path $root 'release\installer'
    & dotnet publish $bootstrapper --configuration Release --runtime win-x64 --self-contained true --output $outputDir -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=None -p:DebugSymbols=false
    if ($LASTEXITCODE -ne 0) {
        throw "Bootstrapper publish failed with exit code $LASTEXITCODE"
    }
    Write-Output "Bootstrapper installer created under $outputDir"
    exit 0
}

$iss = Join-Path $root 'installer\Tesselware.UpdateRadar.iss'
& $compiler.Source '/DAppVersion=0.3.0' $iss
if ($LASTEXITCODE -ne 0) {
    throw "Inno Setup failed with exit code $LASTEXITCODE"
}
Write-Output "Installer created under $(Join-Path $root 'release\installer')"


