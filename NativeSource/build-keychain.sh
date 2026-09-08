#!/bin/sh
set -eu
script_dir=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)
project_dir=$(dirname "$script_dir")
xcrun clang++ -dynamiclib -fobjc-arc -arch arm64 -arch x86_64 -mmacosx-version-min=11.0 \
  -framework Foundation -framework Security \
  "$project_dir/Assets/Game/Plugins/iOS/CircuitKeychain.mm" \
  -o "$project_dir/Assets/Game/Plugins/macOS/libCircuitKeychain.dylib"
codesign --force --sign - "$project_dir/Assets/Game/Plugins/macOS/libCircuitKeychain.dylib"
