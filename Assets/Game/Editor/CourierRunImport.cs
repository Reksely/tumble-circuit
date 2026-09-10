using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TumbleCircuit.Editor
{
    // The run cycle is authored separately from the emote sheet, in ArtSource/courier_run.blend:
    // frames 1-25 at 24fps, a true loop whose last frame repeats the first, keying only the four
    // limb pivots. The sampled clip drives legs and arms; the body is left to the runtime bob.
    //
    // The curves arrive as JSON evaluated straight out of Blender rather than through an FBX.
    // Exporting them produced a right leg wrong by a constant 16 degrees on every frame: that pivot
    // is the one whose object rest rotation was left at -6 degrees by keying, and Blender's FBX
    // exporter folds a non-identity rest into the curves it writes. The left leg, resting upright,
    // came through exactly. Reading the evaluated curves directly removes the exporter from the
    // path, and the numbers can be checked against the authored keys.
    public static class CourierRunImport
    {
        const string Source = "Assets/Game/Art/Animation/CourierRun.json";
        const string Model = "Assets/Game/Art/Models/CourierBuddy.fbx";
        const string Destination = "Assets/Game/Resources/CourierEmotes.asset";
        static readonly string[] Pivots = { "LeftArm", "RightArm", "LeftLeg", "RightLeg" };

        [Serializable] sealed class Sample { public float[] loc, rot, scale; }
        [Serializable] sealed class Frame { public Sample LeftArm, RightArm, LeftLeg, RightLeg;
            public Sample Of(string pivot) => pivot=="LeftArm"?LeftArm:pivot=="RightArm"?RightArm:pivot=="LeftLeg"?LeftLeg:RightLeg; }
        [Serializable] sealed class Cycle { public float fps; public int start, end; public Frame[] frames; }

        [MenuItem("Tumble Circuit/Import Blender Run")]
        public static void Bake()
        {
            AssetDatabase.Refresh();
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(Source);
            if(!json) throw new InvalidOperationException("Missing authored run cycle at " + Source);
            var cycle = JsonUtility.FromJson<Cycle>(json.text);
            if(cycle?.frames == null || cycle.frames.Length < 2) throw new InvalidOperationException("Run cycle has no frames");
            if(Mathf.RoundToInt(cycle.fps) != 24) throw new InvalidOperationException($"Run cycle must be authored at 24fps, found {cycle.fps}");
            int frames = cycle.frames.Length;

            var model = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Model));
            try {
                var parts = model.GetComponentsInChildren<Transform>();
                Transform Part(string name) {
                    var part = parts.FirstOrDefault(t => t.name == name);
                    if(!part) throw new InvalidOperationException($"Character model is missing the '{name}' pivot");
                    return part;
                }
                // Rest comes from the character model, never from the animation: it is what defines
                // the authored pivots and proportions the cycle has to preserve.
                var root = Part("LeftArm").parent;
                var units = root.localScale;
                if(Mathf.Abs(units.x) < 1e-4f) throw new InvalidOperationException("Character model root has no scale");
                foreach(var pivot in Pivots)
                    if(Quaternion.Angle(Part(pivot).localRotation, Quaternion.identity) > .01f)
                        throw new InvalidOperationException($"'{pivot}' does not rest upright in the character model; "+
                            "the authored cycle is absolute and assumes an upright rest");

                var library = AssetDatabase.LoadAssetAtPath<CourierEmoteLibrary>(Destination);
                if(!library) throw new InvalidOperationException("Import the emote sheet before the run cycle");
                var clip = library.Find(CourierEmote.Run);
                if(clip == null) throw new InvalidOperationException("Emote library has no Run clip to replace");

                // The last frame repeats the first, so the sampled duration is a whole cycle and
                // wrapping the phase modulo the duration lands back on the first pose exactly.
                clip.duration = (frames - 1) / cycle.fps;
                clip.body = Enumerable.Range(0, frames).Select(_ => Rest()).ToArray();
                clip.leftHand = Track(cycle, "LeftArm", Part("LeftArm"), units);
                clip.rightHand = Track(cycle, "RightArm", Part("RightArm"), units);
                clip.leftFoot = Track(cycle, "LeftLeg", Part("LeftLeg"), units);
                clip.rightFoot = Track(cycle, "RightLeg", Part("RightLeg"), units);
                EditorUtility.SetDirty(library); AssetDatabase.SaveAssets();
                Debug.Log($"COURIER_RUN_IMPORTED fps={cycle.fps} frames={frames} duration={clip.duration} clips={library.clips.Length}");
            } finally { UnityEngine.Object.DestroyImmediate(model); }
        }

        static CourierEmoteLibrary.Pose Rest() => new CourierEmoteLibrary.Pose {
            position = Vector3.zero, rotation = Quaternion.identity, scale = Vector3.one };

        // Blender's local space maps onto the courier's Unity local space by mirroring X and
        // dividing by the root scale; the authored X rotation carries across with its sign. This is
        // the mapping the character model itself already demonstrates: a pivot resting at Blender
        // (-0.315, 0, 0.27) sits at Unity (0.00315, 0, 0.0027) under a root scaled by 100.
        static CourierEmoteLibrary.Pose[] Track(Cycle cycle, string pivot, Transform rest, Vector3 units)
        {
            var poses = new CourierEmoteLibrary.Pose[cycle.frames.Length];
            for(int i = 0; i < poses.Length; i++) {
                var sample = cycle.frames[i].Of(pivot);
                if(sample?.loc == null || sample.rot == null || sample.scale == null)
                    throw new InvalidOperationException($"Frame {i} is missing '{pivot}'");
                if(Mathf.Abs(sample.rot[1]) > .01f || Mathf.Abs(sample.rot[2]) > .01f)
                    throw new InvalidOperationException($"'{pivot}' frame {i} is keyed off the pitch axis "+
                        $"({sample.rot[0]:F2},{sample.rot[1]:F2},{sample.rot[2]:F2}); this importer only converts pitch");
                if(Vector3.Distance(new Vector3(sample.scale[0],sample.scale[1],sample.scale[2]), Vector3.one) > .001f)
                    throw new InvalidOperationException($"'{pivot}' frame {i} is scaled; the run cycle must not pump the body");
                var local = new Vector3(-sample.loc[0], sample.loc[1], sample.loc[2]);
                var offset = new Vector3(local.x/units.x, local.y/units.y, local.z/units.z) - rest.localPosition;
                poses[i] = new CourierEmoteLibrary.Pose {
                    // Stored in the same units the emote bake uses, which the runtime divides back out.
                    position = Vector3.Scale(offset, units),
                    rotation = Quaternion.Euler(sample.rot[0], 0, 0),
                    scale = Vector3.one };
            }
            return poses;
        }
    }
}
