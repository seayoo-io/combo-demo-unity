#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/../.."
work=$(mktemp -d)
trap 'rm -rf "$work"' EXIT
# Exercise the production request bodies, response handlers and shared checkout with no Unity or network.
awk '/^public class GameData/{exit} {print}' Assets/Scripts/GameClient.cs | sed '$d' > "$work/Client.cs"
awk '/^public static class GameClient/{keep=1} /public static void GetComplainTargets/{keep=0} /public static string\[\] GetLimitProduct/{keep=1} keep' Assets/Scripts/GameClient.cs >> "$work/Client.cs"
{ echo 'using Combo; using System; using UnityEngine;'; sed -n '/^namespace ComboAdventure/,$p' Assets/Scripts/Components/Controllers/ProductManager.cs; } > "$work/Checkout.cs"
{ echo 'class CategoryManager {'; grep 'readonly string\[\] Categories =' Assets/Scripts/Components/Controllers/CategoryManager.cs; echo '}'; } > "$work/Categories.cs"
for platform in UNITY_STANDALONE UNITY_ANDROID UNITY_IOS UNITY_WEBGL; do
    mcs -langversion:latest -define:"$platform" -out:"$work/Test.exe" \
        "$work"/*.cs Tests/AdventureStore/*.cs Assets/Scripts/Adventure/{MechStore,ListProductExtensions}.cs \
        Assets/Scripts/GameData/Role.cs Assets/Scripts/Model/JWTProductInfo.cs
    mono "$work/Test.exe"
done
