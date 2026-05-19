param(
    [string]$Version = "0.1.0",
    [ValidateSet("osx-arm64", "osx-x64")]
    [string]$Runtime = "osx-arm64",
    [switch]$NoZip
)

$scriptArgs = @(
    "-ExecutionPolicy", "Bypass",
    "-File", "$PSScriptRoot\packaging\macos\build-app.ps1",
    "-Version", $Version,
    "-Runtime", $Runtime
)

if ($NoZip) {
    $scriptArgs += "-NoZip"
}

powershell @scriptArgs
exit $LASTEXITCODE
