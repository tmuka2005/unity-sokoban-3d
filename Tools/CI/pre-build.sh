#!/usr/bin/env bash
set -euo pipefail

cd "$(dirname "$0")/../.."
if command -v cygpath >/dev/null && [[ -n "${UNITY_EXE:-}" ]]; then
  sdk="$(dirname "$(cygpath -u "$UNITY_EXE")")/Data/DotNetSdk"
  if [[ -x "$sdk/dotnet.exe" ]]; then
    export DOTNET_ROOT="$(cygpath -w "$sdk")"
    export PATH="$sdk:$PATH"
  fi
fi

mkdir -p Temp
tools=$(mktemp -d ./Temp/NuGet.XXXXXXXX)
dotnet tool install NuGetForUnity.Cli --version 4.5.0 --configfile Assets/NuGet.config --tool-path "$tools"
DOTNET_ROLL_FORWARD=Major "$tools/nugetforunity" restore .
