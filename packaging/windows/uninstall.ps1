Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$installRoot = Join-Path $env:LOCALAPPDATA "Programs\\Pulseboard"

Get-Process Pulseboard -ErrorAction SilentlyContinue | Stop-Process -Force

$startMenuDir = Join-Path $env:APPDATA "Microsoft\\Windows\\Start Menu\\Programs\\Pulseboard"
$desktopPath = [Environment]::GetFolderPath("Desktop")
$desktopLink = Join-Path $desktopPath "Pulseboard.lnk"

if (Test-Path $desktopLink) {
    Remove-Item $desktopLink -Force
}

if (Test-Path $startMenuDir) {
    Remove-Item $startMenuDir -Recurse -Force
}

if (Test-Path $installRoot) {
    Remove-Item $installRoot -Recurse -Force
}

$uninstallKey = "HKCU:\\Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\Pulseboard"
if (Test-Path $uninstallKey) {
    Remove-Item $uninstallKey -Recurse -Force
}
