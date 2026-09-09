#!/bin/sh
# Export and archive only. Upload is a separate explicit command in the release guide.
set -eu
project_dir=$(CDPATH= cd -- "$(dirname -- "$0")/.." && pwd)
: "${TC_UNITY_EDITOR:=/Volumes/HermesData/Unity/Editors/6000.0.83f1/Unity.app/Contents/MacOS/Unity}"
: "${TC_BUILD_NUMBER:?Set a new TC_BUILD_NUMBER for this beta upload}"
export TC_BUILD_NUMBER
cd "$project_dir"
mkdir -p Verification Builds/TestFlight
"$TC_UNITY_EDITOR" -batchmode -quit -buildTarget iOS -projectPath "$project_dir" \
  -executeMethod TumbleCircuit.Editor.GameBuild.BuildIOS -logFile "$project_dir/Verification/testflight-ios-export.log"
python3 NativeSource/prepare-testflight.py
xcrun xcodebuild -project Builds/iOS/Unity-iPhone.xcodeproj -scheme Unity-iPhone \
  -configuration Release -destination 'generic/platform=iOS' \
  -archivePath "Builds/TestFlight/TumbleCircuit-$TC_BUILD_NUMBER.xcarchive" \
  -derivedDataPath Builds/TestFlight/DerivedData -allowProvisioningUpdates \
  DEVELOPMENT_TEAM="${TC_APPLE_TEAM:-T5AFCHT6YV}" CODE_SIGN_STYLE=Automatic archive
