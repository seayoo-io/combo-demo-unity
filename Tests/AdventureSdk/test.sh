#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/../.."
test_dir=$(mktemp -d)
trap 'rm -rf "$test_dir"' EXIT
for platform in UNITY_ANDROID UNITY_IOS UNITY_STANDALONE; do
    mcs -langversion:latest -define:"$platform" -out:"$test_dir/$platform.exe" \
        Assets/Scripts/Adventure/Integration/*.cs \
        Assets/Scripts/Adventure/SocialChallenge.cs \
        Assets/Scripts/Components/Controllers/{AdManager,SharePlatformViewController}.cs \
        Assets/Scripts/Components/Events/ShareEvent.cs \
        Packages/combo-sdk-unity/Combo/Runtime/Model/Enums/{ShareTarget,ShareScene}.cs \
        Packages/combo-sdk-unity/Combo/Runtime/Model/Options/ShareOptions.cs \
        Packages/combo-sdk-unity/Combo/Runtime/Model/Error/ErrorCode.cs \
        Assets/Scripts/GameData/Role.cs Tests/AdventureSdk/*.cs
    echo "$platform"
    mono "$test_dir/$platform.exe"
done
