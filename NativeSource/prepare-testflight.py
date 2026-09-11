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

# Unity can log a postprocessor exception without failing the export command.
# Reject incomplete native configuration before archiving a distributable build.
entitlements = export / 'TumbleCircuit.entitlements'
if not entitlements.is_file() or plistlib.loads(entitlements.read_bytes()).get('com.apple.developer.applesignin') != ['Default']:
    raise SystemExit('Apple sign-in entitlement missing from iOS export.')
pbx = (export / 'Unity-iPhone.xcodeproj/project.pbxproj').read_text()
if 'CODE_SIGN_ENTITLEMENTS = TumbleCircuit.entitlements' not in pbx or '-fobjc-arc' not in pbx:
    raise SystemExit('Apple native bridge signing or ARC configuration missing.')
registration = export / 'Il2CppOutputProject/Source/il2cppOutput/UnityClassRegistration.cpp'
if not registration.is_file() or 'RegisterUnityClass<SphereCollider>("Physics")' not in registration.read_text():
    raise SystemExit('SphereCollider was stripped from the iOS player.')

info = export / 'Info.plist'
data = plistlib.loads(info.read_bytes())
# Without the scheme the Supabase OAuth callback has nowhere to return and sign-in hangs in Safari.
schemes = [scheme for entry in data.get('CFBundleURLTypes', []) for scheme in entry.get('CFBundleURLSchemes', [])]
if 'com.courierclub.tumblecircuit' not in schemes:
    raise SystemExit('OAuth callback URL scheme missing from iOS export.')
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
