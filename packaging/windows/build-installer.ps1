param(
    [string]$Version = "0.1.0"
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$root = Resolve-Path (Join-Path $PSScriptRoot "..\\..")
$publishDir = Join-Path $root "dist\\publish\\win-x64"
$stageDir = Join-Path $root "dist\\installer\\stage"
$outDir = Join-Path $root "dist\\installer"
$sedPath = Join-Path $outDir "PulseboardSetup.sed"
$setupPath = Join-Path $outDir ("Pulseboard-Setup-" + $Version + ".exe")

New-Item -ItemType Directory -Force -Path $publishDir, $stageDir, $outDir | Out-Null
Remove-Item $stageDir -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force -Path $stageDir | Out-Null

$env:DOTNET_CLI_HOME = Join-Path $root ".dotnet"
$env:NUGET_PACKAGES = Join-Path $root ".nuget\\packages"
$env:APPDATA = Join-Path $root ".appdata"
$env:USERPROFILE = Join-Path $root ".user"
New-Item -ItemType Directory -Force -Path $env:DOTNET_CLI_HOME, $env:NUGET_PACKAGES, $env:APPDATA, $env:USERPROFILE | Out-Null

dotnet restore (Join-Path $root "src\\Pulseboard\\Pulseboard.csproj") -r win-x64 --configfile (Join-Path $root "NuGet.Config")
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

dotnet publish (Join-Path $root "src\\Pulseboard\\Pulseboard.csproj") `
  -c Release -r win-x64 --self-contained true --no-restore `
  /p:PublishSingleFile=true /p:IncludeNativeLibrariesForSelfExtract=true /p:PublishTrimmed=false `
  -o $publishDir
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Get-ChildItem -Path $publishDir -File | Copy-Item -Destination $stageDir -Force
Copy-Item (Join-Path $root "examples\\demo.keymap") (Join-Path $stageDir "demo.keymap") -Force
Copy-Item (Join-Path $root "assets\\samples\\pulse_hit.wav") (Join-Path $stageDir "pulse_hit.wav") -Force
Copy-Item (Join-Path $root "assets\\samples\\pulse_snap.wav") (Join-Path $stageDir "pulse_snap.wav") -Force
Copy-Item (Join-Path $root "assets\\samples\\pulse_whoosh.wav") (Join-Path $stageDir "pulse_whoosh.wav") -Force
Copy-Item (Join-Path $PSScriptRoot "install.ps1") (Join-Path $stageDir "install.ps1") -Force
Copy-Item (Join-Path $PSScriptRoot "uninstall.ps1") (Join-Path $stageDir "uninstall.ps1") -Force

$installCmd = @"
@echo off
powershell -NoProfile -ExecutionPolicy Bypass -File install.ps1
"@
Set-Content -Path (Join-Path $stageDir "install.cmd") -Value $installCmd -Encoding ASCII

$stageFileEntries = (Get-ChildItem -Path $stageDir -File | Sort-Object Name | ForEach-Object { "$($_.Name)=" }) -join "`r`n"

$sed = @"
[Version]
Class=IEXPRESS
SEDVersion=3
[Options]
PackagePurpose=InstallApp
ShowInstallProgramWindow=1
HideExtractAnimation=1
UseLongFileName=1
InsideCompressed=0
CAB_FixedSize=0
CAB_ResvCodeSigning=0
RebootMode=N
InstallPrompt=
DisplayLicense=
FinishMessage=Pulseboard installation completed.
TargetName=$setupPath
FriendlyName=Pulseboard Setup
AppLaunched=install.cmd
PostInstallCmd=<None>
AdminQuietInstCmd=
UserQuietInstCmd=
SourceFiles=SourceFiles
[SourceFiles]
SourceFiles0=$stageDir
[SourceFiles0]
$stageFileEntries
"@

Set-Content -Path $sedPath -Value $sed -Encoding ASCII

& iexpress /N $sedPath | Out-Null
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host "Installer created:" $setupPath
