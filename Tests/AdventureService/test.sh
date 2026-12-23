#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/../.."
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
cp Library/PackageCache/com.unity.nuget.newtonsoft-json@*/Runtime/Newtonsoft.Json.dll "$work/"
{
    echo 'using System; namespace ComboAdventure {'
    sed -n '/public sealed class RunRecord/,/^    }/p' Assets/Scripts/Adventure/AdventureSave.cs
    echo '}'
} > "$work/Run.cs"
mcs -sdk:4.7.2 -langversion:latest -r:Facades/netstandard -r:"$work/Newtonsoft.Json.dll" -out:"$work/Test.exe" \
   "$work/Run.cs" Assets/Scripts/Adventure/AdventureService.cs Assets/Scripts/GameData/Role.cs Tests/AdventureService/Tests.cs
mono "$work/Test.exe"
