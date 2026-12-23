#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/../.."
scratch=$(mktemp -d)
trap 'rm -rf "$scratch"' EXIT
mcs -langversion:latest -r:System.Runtime.Serialization -out:"$scratch/AdventureSaveTests.exe" \
    Assets/Scripts/Adventure/AdventureSave.cs Tests/AdventureSave/*.cs
mono "$scratch/AdventureSaveTests.exe"
