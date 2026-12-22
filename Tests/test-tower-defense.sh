#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/.."
test_dir=$(mktemp -d)
trap 'rm -rf "$test_dir"' EXIT
mcs -langversion:latest \
  -out:"$test_dir/TowerDefenseModelTests.exe" \
  Assets/Scripts/TowerDefense/TowerDefenseModel.cs Tests/TowerDefenseModelTests.cs
mono "$test_dir/TowerDefenseModelTests.exe"
