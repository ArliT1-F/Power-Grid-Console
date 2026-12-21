#!/usr/bin/env sh
# Build Energetics Applied for RimWorld 1.7 (Waylith, .NET 10 SDK):
#   RIMWORLD_DIR=/path/to/RimWorld ./build.sh
set -eu
ROOT=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)
[ -n "${RIMWORLD_DIR:-}" ] || { echo "Set RIMWORLD_DIR to the RimWorld 1.7 install folder." >&2; exit 2; }
echo "Building Energetics Applied for RimWorld 1.7"
dotnet build "$ROOT/Source/EnergeticsApplied/EnergeticsApplied.csproj" -c Release -p:RimWorldDir="$RIMWORLD_DIR" "$@"
echo "Output: $ROOT/1.7/Assemblies/EnergeticsApplied.dll"
