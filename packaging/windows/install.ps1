Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$source = Split-Path -Parent $MyInvocation.MyCommand.Path
$installRoot = Join-Path $env:LOCALAPPDATA "Programs\\Pulseboard"
$examplesDir = Join-Path $installRoot "examples"
$samplesDir = Join-Path $installRoot "assets\\samples"

New-Item -ItemType Directory -Force -Path $installRoot, $examplesDir, $samplesDir | Out-Null

$runtimeSkip = @(
    "install.ps1",
    "install.cmd",
    "uninstall.ps1",
    "demo.keymap",
    "pulse_hit.wav",
    "pulse_snap.wav",
    "pulse_whoosh.wav"
)
Get-ChildItem -Path $source -File |
    Where-Object { $runtimeSkip -notcontains $_.Name } |
    Copy-Item -Destination $installRoot -Force

Copy-Item (Join-Path $source "demo.keymap") (Join-Path $examplesDir "demo.keymap") -Force
Copy-Item (Join-Path $source "pulse_hit.wav") (Join-Path $samplesDir "pulse_hit.wav") -Force
Copy-Item (Join-Path $source "pulse_snap.wav") (Join-Path $samplesDir "pulse_snap.wav") -Force
Copy-Item (Join-Path $source "pulse_whoosh.wav") (Join-Path $samplesDir "pulse_whoosh.wav") -Force
Copy-Item (Join-Path $source "uninstall.ps1") (Join-Path $installRoot "uninstall.ps1") -Force

$uninstallCmd = @"
@echo off
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0uninstall.ps1"
"@
Set-Content -Path (Join-Path $installRoot "uninstall.cmd") -Value $uninstallCmd -Encoding ASCII

$shell = New-Object -ComObject WScript.Shell
$startMenuDir = Join-Path $env:APPDATA "Microsoft\\Windows\\Start Menu\\Programs\\Pulseboard"
New-Item -ItemType Directory -Force -Path $startMenuDir | Out-Null

$startLink = $shell.CreateShortcut((Join-Path $startMenuDir "Pulseboard.lnk"))
$startLink.TargetPath = Join-Path $installRoot "Pulseboard.exe"
$startLink.WorkingDirectory = $installRoot
$startLink.Save()

$desktopPath = [Environment]::GetFolderPath("Desktop")
$desktopLink = $shell.CreateShortcut((Join-Path $desktopPath "Pulseboard.lnk"))
$desktopLink.TargetPath = Join-Path $installRoot "Pulseboard.exe"
$desktopLink.WorkingDirectory = $installRoot
$desktopLink.Save()

$uninstallKey = "HKCU:\\Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\Pulseboard"
New-Item -Path $uninstallKey -Force | Out-Null
Set-ItemProperty -Path $uninstallKey -Name DisplayName -Value "Pulseboard"
Set-ItemProperty -Path $uninstallKey -Name DisplayVersion -Value "0.1.0"
Set-ItemProperty -Path $uninstallKey -Name Publisher -Value "Pulseboard Team"
Set-ItemProperty -Path $uninstallKey -Name InstallLocation -Value $installRoot
Set-ItemProperty -Path $uninstallKey -Name DisplayIcon -Value (Join-Path $installRoot "Pulseboard.exe")
Set-ItemProperty -Path $uninstallKey -Name UninstallString -Value (Join-Path $installRoot "uninstall.cmd")
Set-ItemProperty -Path $uninstallKey -Name NoModify -Value 1 -Type DWord
Set-ItemProperty -Path $uninstallKey -Name NoRepair -Value 1 -Type DWord

Start-Process (Join-Path $installRoot "Pulseboard.exe")
