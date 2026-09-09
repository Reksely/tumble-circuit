#!/bin/sh
# Select the target before URP imports and shader resource preprocessing.
set -eu
project_dir=$(CDPATH= cd -- "$(dirname -- "$0")/.." && pwd)
: "${TC_UNITY_EDITOR:=/Volumes/HermesData/Unity/Editors/6000.0.83f1/Unity.app/Contents/MacOS/Unity}"
cd "$project_dir"
mkdir -p Verification
"$TC_UNITY_EDITOR" -batchmode -quit -buildTarget OSXUniversal -projectPath "$project_dir" \
  -executeMethod TumbleCircuit.Editor.GameBuild.BuildMacCandidate \
  -logFile "$project_dir/Verification/mac-candidate-export.log"
