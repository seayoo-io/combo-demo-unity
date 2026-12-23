#!/usr/bin/env bash
# Exercise the exact simulation classes against Unity's managed math library.
# No Editor, native SDK calls, account or network required.
set -euo pipefail
cd "$(dirname "$0")/../.."
lib="${UNITY_MANAGED_DIR:-}"
if [[ -z "$lib" ]]; then
    version=$(awk '$1 == "m_EditorVersion:" {print $2}' ProjectSettings/ProjectVersion.txt)
    for root in /Applications/Unity/Hub/Editor/"$version"*/Unity.app/Contents "$HOME"/Unity/Hub/Editor/"$version"*/Editor/Data; do
        if [[ -f "$root/Managed/UnityEngine/UnityEngine.CoreModule.dll" ]]; then
            lib="$root/Managed/UnityEngine"
            break
        fi
    done
fi
if [[ ! -f "$lib/UnityEngine.CoreModule.dll" ]]; then
    echo 'Set UNITY_MANAGED_DIR to the directory containing UnityEngine.CoreModule.dll.' >&2
    exit 1
fi
scratch=$(mktemp -d)
trap 'rm -rf "$scratch"' EXIT
mcs -langversion:latest -lib:"$(pkg-config --variable=libdir mono)/mono/4.5/Facades" \
    -r:netstandard -r:"$lib/UnityEngine.CoreModule.dll" \
    -out:"$scratch/AdventureSimTests.exe" Assets/Scripts/Adventure/Sim/*.cs Tests/AdventureSim/BattleSimTests.cs
MONO_PATH="$lib" mono "$scratch/AdventureSimTests.exe" "$@"
