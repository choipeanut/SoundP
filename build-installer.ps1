param(
    [string]$Version = "0.1.0"
)

powershell -ExecutionPolicy Bypass -File "$PSScriptRoot\packaging\windows\build-installer.ps1" -Version $Version
