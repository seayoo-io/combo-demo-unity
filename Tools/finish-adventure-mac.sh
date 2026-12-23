#!/bin/bash
# Package the local preview only. Keep original channel builds and vendor signatures intact.
set -euo pipefail
app=${1:?"Pass the path to the built Adventure preview .app"}
root=$(cd "$(dirname "$0")/.." && pwd)
if [[ $(plutil -extract CFBundleIdentifier raw "$app/Contents/Info.plist") != com.seayoo.combo.adventure.preview ]]; then
    echo 'Expected a Combo Adventure Mac preview.' >&2
    exit 1
fi
plugin=VuplexWebViewMac.bundle
source_dir="$root/Assets/Vuplex/WebView/Standalone/Mac/Plugins/$plugin"
target="$app/Contents/PlugIns/$plugin"
if [[ ! -f "$target/Contents/MacOS/VuplexWebViewMac" ]]; then
    if [[ ! -f "$source_dir/Contents/MacOS/VuplexWebViewMac" ]]; then
        echo "Missing $source_dir. Install the Standalone package specified in Jenkinsfile.windows." >&2
        exit 1
    fi
    echo "Installing the missing Mac WebView in the preview"
    mkdir -p "$target"
    rsync -a --exclude='*.meta' "$source_dir/" "$target/"
fi
# Some ZIP distributions of the plug-in lose executable bits on helper apps.
find "$target" -type f -path '*/Contents/MacOS/Vuplex*' -exec chmod 755 {} +
codesign --verify --deep "$target"
codesign --force --sign - "$app"
codesign --verify --deep "$app"
echo "Verified preview at $app"
