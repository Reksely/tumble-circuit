# Original courier game assets

Created specifically for this project with Blender primitives and a reproducible Python script. No downloaded or copied game models, textures, logos, or character designs are included.

## Files

- `courier_assets.blend`: editable source scene and preview studio.
- `create_assets.py`: regenerates all FBX files, source scene and preview using Blender 4.5+.
- `courier_assets_preview.png`: rendered overview.
- `asset_manifest.json`: asset names and geometry counts.
- `../Assets/Game/Art/Models/*.fbx`: Unity runtime imports, separate exports at the origin in meters.

## Integration

The robot stands 1.84 meters to its antenna tip, 1.60 meters to its head shell. Its feet sit at Unity y=0 and it faces Unity +Z. The top-level CourierRobot contains pivot empties Body, Head, LeftArm, RightArm, LeftLeg and RightLeg. Rotate the arm/leg empties for running, hopping, waving or tumbling; individual meshes remain editable. Body pivot sits at y=0.83, head at y=1.35, arms at y=1.03 and legs at y=0.53.

All exports use material diffuse colors and geometric details without image textures. In URP, extract/remap FBX materials to Universal Render Pipeline/Lit or Simple Lit, retaining the diffuse/Base Color values. Robot materials named Courier_Orange and Courier_Teal are intended for outfit palette swaps. FBX meshes contain no collision components; create simple colliders in Unity for efficient gameplay.

The checkpoint has an approximately 4.5 meter clear opening. Bumper outer radius is 0.78 meters; trophy total height is approximately 1.26 meters. Render studio, lights and camera are source-scene-only and excluded from exports.

## Blender installation

Official Blender 4.5.13 LTS for Apple Silicon installed at `/Volumes/HermesData/Applications/Blender.app`.

Download: https://download.blender.org/release/Blender4.5/blender-4.5.13-macos-arm64.dmg

Official checksum: https://download.blender.org/release/Blender4.5/blender-4.5.13.sha256

Verified SHA-256: `663ce944257c61ff1d6aa09e15c8f57bbd8d59023adb2fa7edde33a9ed960b53`.

macOS deep/strict code signature verification passed; signer is Developer ID Application: Stichting Blender Foundation (68UA947AUU). CLI reports Blender 4.5.13 LTS, build hash `daeeeca98fb0`.

Installer and checksum retained on the external drive under `/Volumes/HermesData/Installers/Blender`. Generation temporary files directed to `/Volumes/HermesData/Temp/Blender`.

## Modular wardrobe

`create_wardrobe.py` generates five original FBXs plus the editable `courier_wardrobe.blend`: CaptainCap (1,576 triangles), SignalCrown (2,160), OrbitHeadphones (4,596), ParcelPack (1,128), and TwinJetPack (3,288). Head items use the robot's Head pivot; backpacks use Body. Both source files retain Blender-native local pivot axes. Unity removes the item's extra FBX root rotation when attaching below the already-converted robot. Hats hide the default antenna; backpacks replace the visible default battery. None has a collider or changes movement parameters.

The captain's cap is a free starter unlock. Other items use server catalog prices and earned bolts; previewing does not grant ownership. Antenna/battery entries restore the original look through the same equipment slots.

`render_wardrobe.py` renders the original models together into `wardrobe_preview.png`. This is an off-screen Blender art preview, not a gameplay screenshot.

## Current character direction: cloud courier

The owner requested a very cute, rounded Kirby-adventure-inspired world on 8 September. `create_buddy.py` generates our original petal-eared, pear-bodied `CourierBuddy.fbx`, its editable `courier_buddy.blend` and `buddy_preview.png`. It uses the existing Head/Body/limb pivots and stat-neutral wearable slots. The earlier robot source is retained as development history; the runtime now loads CourierBuddy. No Nintendo models, textures, maps, icons or audio are used.

`DevelopmentArtCapture` can render the actual Unity home scene in a separate batch editor with `TC_ART_CAPTURE` set to a local PNG path and `-executeMethod TumbleCircuit.Editor.GameBuild.Play` (omit `-nographics`). It renders into a texture without operating the owner's game window. Its UI is temporarily moved onto the render camera for the capture, so native screen-overlay sharpness should be checked separately.


## Bloom Hunt collectible

`bloom_pickup.blend` and `../Assets/Game/Art/Models/BloomPickup.fbx` were authored, saved and exported using Blender GUI computer use. The flower has six rounded petals in `BloomPetals` and a separate `BloomCenter`; no cameras, lights or collision meshes are exported. Unity assigns common, gold and mint palettes. Preserve the editable source; the older procedural asset scripts do not regenerate it.
