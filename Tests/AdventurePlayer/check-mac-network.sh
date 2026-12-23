#!/bin/bash
set -euo pipefail
unity=${1:?"Pass the Unity editor executable path"}
app=${2:?"Pass the path to the built Mac preview .app"}
mono_root=$(cd "$(dirname "$unity")/../MonoBleedingEdge" && pwd -P)
contents=$(cd "$app/Contents" && pwd -P)
work=$(mktemp -d)
trap 'rm -f "$work/network.exe" && rmdir "$work"' EXIT
mono="$mono_root/bin/mono"
"$mono" "$mono_root/lib/mono/4.5/mcs.exe" -r:System.Configuration \
    -out:"$work/network.exe" "$(dirname "$0")/CheckMacNetworking.cs"
MONO_PATH="$contents/Resources/Data/Managed" \
    MONO_CFG_DIR="$contents/MonoBleedingEdge/etc" \
    "$mono" "$work/network.exe"
