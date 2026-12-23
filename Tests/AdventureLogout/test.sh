#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/../.."
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
for defines in UNITY_STANDALONE UNITY_STANDALONE,COMBO_ADVENTURE_MAC; do
    csc -nologo -langversion:latest -define:"$defines" -out:"$work/logout.exe" \
        Assets/Scripts/Login.cs Assets/Scripts/Components/Controllers/SettingViewController.cs \
        Tests/AdventureLogout/*.cs
    echo "$defines"
    mono "$work/logout.exe"
done
