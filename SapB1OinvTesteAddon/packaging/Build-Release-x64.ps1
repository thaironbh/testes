[CmdletBinding()]
param(
    [string]$SapClientDir = "C:\Program Files\SAP\SAP Business One",
    [string]$SapDiApiDir = "C:\Program Files\SAP\SAP Business One DI API\DI API 100",
    [switch]$UseSapUnifiedSdk,
    [switch]$OpenExtensionPackage
)

$ErrorActionPreference = "Stop"
$repoRoot = Split-Path -Parent $PSScriptRoot
$projectPath = Join-Path $repoRoot "SapB1OinvTesteAddon\SapB1OinvTesteAddon.csproj"
$releaseDir = Join-Path $repoRoot "SapB1OinvTesteAddon\bin\x64\Release"
$stagingDir = Join-Path $repoRoot "dist\x64"

$vswhere = Join-Path ${env:ProgramFiles(x86)} "Microsoft Visual Studio\Installer\vswhere.exe"
$msbuildPath = $null
if (Test-Path $vswhere) {
    $msbuildPath = & $vswhere -latest -requires Microsoft.Component.MSBuild -find "MSBuild\**\Bin\MSBuild.exe" | Select-Object -First 1
}
if (-not $msbuildPath) {
    $cmd = Get-Command msbuild.exe -ErrorAction SilentlyContinue
    if ($cmd) { $msbuildPath = $cmd.Source }
}
if (-not $msbuildPath) { throw "MSBuild.exe nao encontrado. Instale o Visual Studio 2022 ou Build Tools." }

$argsBuild = @($projectPath, "/t:Restore,Rebuild", "/p:Configuration=Release", "/p:Platform=x64", "/p:SapClientDir=$SapClientDir", "/p:SapDiApiDir=$SapDiApiDir")
if ($UseSapUnifiedSdk) { $argsBuild += "/p:UseSapUnifiedSdk=true" }
& $msbuildPath @argsBuild
if ($LASTEXITCODE -ne 0) { throw "Falha na compilacao MSBuild ($LASTEXITCODE)." }

if (Test-Path $stagingDir) { Remove-Item -Recurse -Force $stagingDir }
New-Item -ItemType Directory -Path $stagingDir | Out-Null
@("SapB1OinvTesteAddon.exe","SapB1OinvTesteAddon.exe.config","Interop.SAPbouiCOM.dll","Interop.SAPbobsCOM.dll") | ForEach-Object {
    $src = Join-Path $releaseDir $_
    if (Test-Path $src) { Copy-Item $src -Destination $stagingDir }
}
Write-Host "Build Release x64 concluido! Arquivos em: $stagingDir" -ForegroundColor Green

if ($OpenExtensionPackage) {
    $extPkg = @("C:\Program Files (x86)\SAP\SAP Business One SDK\Tools\ExtensionPackage\ExtensionPackage.exe","C:\Program Files\SAP\SAP Business One SDK\Tools\ExtensionPackage\ExtensionPackage.exe") | Where-Object { Test-Path $_ } | Select-Object -First 1
    if ($extPkg) { Start-Process $extPkg } else { Write-Warning "ExtensionPackage.exe nao encontrado nos caminhos padrao." }
}