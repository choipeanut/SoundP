#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
CONFIG="Debug"

if [[ "${1:-}" == "--release" ]]; then
  CONFIG="Release"
fi

export DOTNET_CLI_HOME="$ROOT/.dotnet"
export NUGET_PACKAGES="$ROOT/.nuget/packages"
mkdir -p "$DOTNET_CLI_HOME" "$NUGET_PACKAGES"

PROJECT="$ROOT/src/Pulseboard/Pulseboard.csproj"

dotnet restore "$PROJECT" --configfile "$ROOT/NuGet.Config"
dotnet build "$PROJECT" -c "$CONFIG" --no-restore
dotnet run --project "$PROJECT" --configuration "$CONFIG" --no-build
