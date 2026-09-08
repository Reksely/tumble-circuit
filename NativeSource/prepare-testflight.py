#!/usr/bin/env python3
"""Prepare an exported Unity Xcode project; no credentials or upload side effects."""
import json
import plistlib
import shutil
import subprocess
from pathlib import Path

project = Path(__file__).resolve().parents[1]
export = project / 'Builds/iOS'
icon = project / 'Assets/Game/Art/Release/AppIcon.png'
if not icon.is_file() or not (export / 'Unity-iPhone.xcodeproj').is_dir():
    raise SystemExit('Export iOS and render Assets/Game/Art/Release/AppIcon.png first.')

info = export / 'Info.plist'
data = plistlib.loads(info.read_bytes())
# This client uses standard HTTPS and credential storage, with no proprietary encryption.
data['ITSAppUsesNonExemptEncryption'] = False
data['NSLocalNetworkUsageDescription'] = 'Connect to the Tumble Circuit multiplayer host during private beta testing.'
info.write_bytes(plistlib.dumps(data))

icons = export / 'Unity-iPhone/Images.xcassets/AppIcon.appiconset'
contents = icons / 'Contents.json'
catalog = json.loads(contents.read_text())
catalog['images'] = [item for item in catalog['images'] if item['idiom'] != 'ios-marketing']
for item in catalog['images']:
    size = int(float(item['size'].split('x')[0]) * float(item['scale'].rstrip('x')))
    subprocess.run(['sips', '-z', str(size), str(size), str(icon), '--out', str(icons / item['filename'])],
                   check=True, stdout=subprocess.DEVNULL)
shutil.copyfile(icon, icons / 'Icon-AppStore-1024.png')
catalog['images'].append({'filename': 'Icon-AppStore-1024.png', 'idiom': 'ios-marketing', 'scale': '1x', 'size': '1024x1024'})
contents.write_text(json.dumps(catalog, indent=2) + '\n')
print('TestFlight export prepared: icon and encryption declaration.')
