#!/bin/sh
set -eu
# Use the same Apple Development identity on every build so macOS Keychain
# can recognize the app after updates. This is local development signing only.
identity=${1:?Pass the Apple Development certificate SHA-1 from security find-identity}
script_dir=$(CDPATH= cd -- "$(dirname -- "$0")" && pwd)
project_dir=$(dirname "$script_dir")
app="$project_dir/Builds/macOS/Tumble Circuit.app"
codesign --force --deep --sign "$identity" "$app"
codesign --verify --deep --strict "$app"
