# Visual wardrobe verification — 8 September 2026

Shop and Customize now display renders of the actual equipped character and candidate cosmetic, with a large animated preview. The design and cache limits are documented in `docs/design/visual-wardrobe-2026-09-08.md`.

- Unity PlayMode: 54/54 passed, zero failed or skipped, 10:00:42–10:00:56 UTC. Evidence: `Verification/playmode-wardrobe-visual.xml` and `.log`.
- macOS build: succeeded at 10:01:53.799576 UTC, zero errors, one warning, 308,053,427 bytes. Evidence: `Verification/build-wardrobe-visual.log` and `Verification/build-StandaloneOSX.txt`.
- Apple Development signing and strict signature verification succeeded using `NativeSource/sign-mac-playtest.sh`.
- Native GUI inspection verified transparent character, paint and headwear thumbnails, correct selection states, and rear-facing backpack previews. Selecting Special Delivery displayed the parcel and hid the tail without buying it.
- On the local smoke profile, the zero-cost Picnic Captain purchase/equip succeeded. Headwear ownership increased to two, wallet remained zero, and paint thumbnails refreshed to include the equipped hat.
- The empty owned backpack category displayed its Browse Shop action. Owned headwear displayed only the two owned items. No Headwear was re-equipped; returning from the rear backpack view restored front-facing Mallow in the lobby.
- Native log inspection found no `Cosmetic preview unavailable`, `Exception` or `Error` entries.

The two new tests cover real prefab composition without profile mutation and cache separation across outfits/camera sides. Actual GPU output was checked in the native player. Pagination is implemented but the current catalog does not exceed six items per category, so native pagination was not exercised. Backend code was unchanged in this pass; its suite was not rerun.

Remaining release scope includes other interfaces, world art, mode breadth, production hosting and current iOS/device/App Store validation. This checkpoint does not establish production readiness.
