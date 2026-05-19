param(
    [string]$Version = "0.1.0",
    [ValidateSet("osx-arm64", "osx-x64")]
    [string]$Runtime = "osx-arm64",
    [switch]$NoZip
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$root = Resolve-Path (Join-Path $PSScriptRoot "..\..")
$project = Join-Path $root "src\Pulseboard\Pulseboard.csproj"
$publishDir = Join-Path $root "dist\publish\$Runtime"
$projectExtensionsDir = Join-Path (Split-Path -Parent $project) "obj\macos\$Runtime\"
$appDir = Join-Path $root "dist\macos\$Runtime\Pulseboard.app"
$macosDir = Join-Path $appDir "Contents\MacOS"
$resourcesDir = Join-Path $appDir "Contents\Resources"
$zipPath = Join-Path $root "dist\macos\Pulseboard-$Version-$Runtime.zip"
$isWindowsPlatform = [System.Runtime.InteropServices.RuntimeInformation]::IsOSPlatform(
    [System.Runtime.InteropServices.OSPlatform]::Windows)

$env:DOTNET_CLI_HOME = Join-Path $root ".dotnet"
$env:NUGET_PACKAGES = Join-Path $root ".nuget\packages"
New-Item -ItemType Directory -Force -Path $env:DOTNET_CLI_HOME, $env:NUGET_PACKAGES | Out-Null

Remove-Item -LiteralPath $publishDir -Recurse -Force -ErrorAction SilentlyContinue
Remove-Item -LiteralPath $projectExtensionsDir -Recurse -Force -ErrorAction SilentlyContinue
Remove-Item -LiteralPath $appDir -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force -Path $publishDir, $projectExtensionsDir, $macosDir, (Join-Path $resourcesDir "assets\samples"), (Join-Path $resourcesDir "examples") | Out-Null

dotnet restore $project -r $Runtime --configfile (Join-Path $root "NuGet.Config") /p:MSBuildProjectExtensionsPath="$projectExtensionsDir"
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

dotnet publish $project -c Release -r $Runtime --self-contained true --no-restore `
  /p:PublishSingleFile=false /p:PublishTrimmed=false /p:MSBuildProjectExtensionsPath="$projectExtensionsDir" -o $publishDir
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Copy-Item (Join-Path $publishDir "*") $macosDir -Recurse -Force
Copy-Item (Join-Path $root "examples\demo.keymap") (Join-Path $resourcesDir "examples\demo.keymap") -Force
Copy-Item (Join-Path $root "assets\samples\*.wav") (Join-Path $resourcesDir "assets\samples") -Force

$plist = @"
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
  <key>CFBundleDevelopmentRegion</key>
  <string>en</string>
  <key>CFBundleExecutable</key>
  <string>Pulseboard</string>
  <key>CFBundleIdentifier</key>
  <string>com.pulseboard.app</string>
  <key>CFBundleInfoDictionaryVersion</key>
  <string>6.0</string>
  <key>CFBundleName</key>
  <string>Pulseboard</string>
  <key>CFBundlePackageType</key>
  <string>APPL</string>
  <key>CFBundleShortVersionString</key>
  <string>$Version</string>
  <key>CFBundleVersion</key>
  <string>$Version</string>
  <key>LSMinimumSystemVersion</key>
  <string>12.0</string>
  <key>NSMicrophoneUsageDescription</key>
  <string>Pulseboard records microphone input when you start input recording.</string>
</dict>
</plist>
"@
Set-Content -Path (Join-Path $appDir "Contents\Info.plist") -Value $plist -Encoding UTF8

if (-not $isWindowsPlatform) {
    & chmod +x (Join-Path $macosDir "Pulseboard")
}

if (-not $NoZip) {
    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $zipPath) | Out-Null
    Remove-Item -LiteralPath $zipPath -Force -ErrorAction SilentlyContinue
    if (-not $isWindowsPlatform -and (Get-Command ditto -ErrorAction SilentlyContinue)) {
        Push-Location (Split-Path -Parent $appDir)
        try {
            & ditto -c -k --sequesterRsrc --keepParent (Split-Path -Leaf $appDir) $zipPath
        }
        finally {
            Pop-Location
        }
    }
    else {
        Compress-Archive -Path $appDir -DestinationPath $zipPath -Force
    }

    Write-Host "macOS app archive created:" $zipPath
}
else {
    Write-Host "macOS app created:" $appDir
}
