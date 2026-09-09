#!/bin/sh
# Match release stripping, and let Xcode embed simulator Keychain entitlements.
set -eu
project_dir=$(CDPATH= cd -- "$(dirname -- "$0")/.." && pwd)
: "${TC_UNITY_EDITOR:=/Volumes/HermesData/Unity/Editors/6000.0.83f1/Unity.app/Contents/MacOS/Unity}"
cd "$project_dir"
mkdir -p Verification
"$TC_UNITY_EDITOR" -batchmode -quit -buildTarget iOS -projectPath "$project_dir" \
  -executeMethod TumbleCircuit.Editor.GameBuild.BuildIOSSimulator \
  -logFile "$project_dir/Verification/ios-simulator-export.log"
xcrun xcodebuild -project Builds/iOSSimulator/Unity-iPhone.xcodeproj \
  -scheme Unity-iPhone -configuration Release -sdk iphonesimulator \
  -destination 'generic/platform=iOS Simulator' \
  -derivedDataPath Builds/iOSSimulatorDerivedData ARCHS=arm64 ONLY_ACTIVE_ARCH=YES \
  CODE_SIGNING_ALLOWED=YES CODE_SIGN_IDENTITY=- \
  DEVELOPMENT_TEAM="${TC_APPLE_TEAM:-T5AFCHT6YV}" \
  DEBUG_INFORMATION_FORMAT=dwarf -jobs 3 build
