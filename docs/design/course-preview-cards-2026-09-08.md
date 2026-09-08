# Course preview cards

Both local practice and private-party map selection now show captures of the seven actual playable environments. The chosen course has a yellow border; Race/Survival badges identify the objective. Private round cards use the same images at a smaller size. Local selection keeps bot/round controls and the three existing launch actions.

The development-only `DevelopmentArtCapture` fixture accepts `TC_ART_COURSE=all` with `TC_ART_CAPTURE` set to an output directory. It loads each existing course, freezes the follow camera, poses hazards, hides HUD/players, and renders a 768×432 image through the game's URP camera. It does not author new meshes or modify Blender files. The seven camera compositions are deliberately stored beside this fixture so the previews can be recaptured when the environments change.

Images are bundled under `Assets/Game/Resources/CourseCards`, with no mipmaps, CPU readback, or power-of-two rescaling on import. Picker views load these textures instead of constructing courses or running preview cameras. Their aspect ratio is preserved in full map and small round cards.

Local Team Practice is disabled for Orbital Sweep, which lacks team support, so selecting that arena cannot silently launch Parcel Panic instead. Team-compatible map filtering in private rooms remains intact.

These images show the current game honestly. They do not establish final environment-art quality. Most race courses still share the same garden set and need distinct composition, surface detail and scenery; the broader art and mode scope remains open.
