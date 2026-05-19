param(
    [switch]$NoRestore,
    [switch]$Release,
    [switch]$SandboxCompat
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$oldAppData = $null
$oldUserProfile = $null
Push-Location $root
try {
    $env:DOTNET_CLI_HOME = Join-Path $root ".dotnet"
    $env:NUGET_PACKAGES = Join-Path $root ".nuget\packages"

    New-Item -ItemType Directory -Force -Path $env:DOTNET_CLI_HOME | Out-Null
    New-Item -ItemType Directory -Force -Path $env:NUGET_PACKAGES | Out-Null

    $oldAppData = $env:APPDATA
    $oldUserProfile = $env:USERPROFILE
    if ($SandboxCompat) {
        $env:APPDATA = Join-Path $root ".appdata"
        $env:USERPROFILE = Join-Path $root ".user"
        New-Item -ItemType Directory -Force -Path $env:APPDATA | Out-Null
        New-Item -ItemType Directory -Force -Path $env:USERPROFILE | Out-Null
    }

    $project = "src\Pulseboard\Pulseboard.csproj"
    $config = if ($Release) { "Release" } else { "Debug" }

    if (-not $NoRestore) {
        dotnet restore $project --configfile NuGet.Config
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    }

    dotnet build $project -c $config --no-restore
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

    dotnet run --project $project --configuration $config --no-build
    exit $LASTEXITCODE
}
finally {
    if ($SandboxCompat) {
        $env:APPDATA = $oldAppData
        $env:USERPROFILE = $oldUserProfile
    }
    Pop-Location
}
