#!/bin/bash
# Builds the iPhone app and opens it in the iPhone simulator.
# Run it from the app folder: ./tools/iphone.sh
set -euo pipefail
cd "$(dirname "$0")/.."

# Use Xcode even if your Mac is set to Apple's smaller command line tools.
export DEVELOPER_DIR="${DEVELOPER_DIR:-/Applications/Xcode.app/Contents/Developer}"

dotnet build src/Meowtine.Phone

# Take a simulator that is already on, or else the first iPhone in the list.
phones=$(xcrun simctl list devices available | grep 'iPhone' || true)
phone=$(grep -m1 'Booted' <<< "$phones" || head -1 <<< "$phones")
id=$(grep -oE '[0-9A-F]{8}(-[0-9A-F]{4}){3}-[0-9A-F]{12}' <<< "$phone" || true)
if [ -z "$id" ]; then
    echo "No iPhone simulator found. Add one in Xcode: Settings, then Components."
    exit 1
fi

xcrun simctl bootstatus "$id" -b > /dev/null    # turns it on if needed, and waits
open -a "$DEVELOPER_DIR/Applications/Simulator.app"
xcrun simctl install "$id" src/Meowtine.Phone/bin/Debug/net10.0-ios/iossimulator-arm64/Meowtine.Phone.app
xcrun simctl launch "$id" com.unnotedme.meowtine > /dev/null
echo "Meowtine is open in the simulator."
