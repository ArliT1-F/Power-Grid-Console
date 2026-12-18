#!/usr/bin/env sh
# Build Energetics Applied for one RimWorld version.
#   RimWorld 1.7 (Waylith, .NET 10 SDK):  RIMWORLD_DIR=/path/to/RimWorld ./build.sh
#   RimWorld 1.6 (Unity/Mono, any SDK):   RIMWORLD_MANAGED_DIR=/path/to/RimWorld/RimWorldLinux_Data/Managed ./build.sh
# The version is read from Version.txt unless RIMWORLD_GAME_VERSION is set.
set -eu
ROOT=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)
VERSION=${RIMWORLD_GAME_VERSION:-}
ver() { head -n 1 "$1" 2>/dev/null | tr -d '\r' | cut -d. -f1,2; }
if [ -z "$VERSION" ]; then
  if [ -n "${RIMWORLD_DIR:-}" ] && [ -f "$RIMWORLD_DIR/Version.txt" ]; then VERSION=$(ver "$RIMWORLD_DIR/Version.txt")
  elif [ -n "${RIMWORLD_MANAGED_DIR:-}" ] && [ -f "$RIMWORLD_MANAGED_DIR/../../Version.txt" ]; then VERSION=$(ver "$RIMWORLD_MANAGED_DIR/../../Version.txt")
  elif [ -n "${RIMWORLD_MANAGED_DIR:-}" ]; then VERSION=1.6
  else VERSION=1.7; fi
fi
case "$VERSION" in
  1.6) [ -n "${RIMWORLD_MANAGED_DIR:-}" ] || { echo "Set RIMWORLD_MANAGED_DIR for RimWorld 1.6." >&2; exit 2; }
       set -- -p:RimWorldManagedDir="$RIMWORLD_MANAGED_DIR" ;;
  1.7) [ -n "${RIMWORLD_DIR:-}" ] || { echo "Set RIMWORLD_DIR for RimWorld 1.7." >&2; exit 2; }
       set -- -p:RimWorldDir="$RIMWORLD_DIR" ;;
  *) echo "Unsupported RimWorld version '$VERSION' (expected 1.6 or 1.7)." >&2; exit 2 ;;
esac
echo "Building Energetics Applied for RimWorld $VERSION"
dotnet build "$ROOT/Source/EnergeticsApplied/EnergeticsApplied.csproj" -c Release -p:RimWorldGameVersion="$VERSION" "$@"
echo "Output: $ROOT/$VERSION/Assemblies/EnergeticsApplied.dll"
