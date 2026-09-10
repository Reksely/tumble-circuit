using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace TumbleCircuit.Editor
{
    public static class CourierEmoteImport
    {
        const string Source = "Assets/Game/Art/Models/CourierEmotes.fbx";
        const string Destination = "Assets/Game/Resources/CourierEmotes.asset";
        [MenuItem("Tumble Circuit/Import Blender Emotes")]
        public static void Bake()
        {
            AssetDatabase.Refresh();
            var importer = AssetImporter.GetAtPath(Source) as ModelImporter;
            if(!importer) throw new InvalidOperationException("Missing Blender emote export");
            importer.animationType = ModelImporterAnimationType.Legacy;
            importer.importAnimation = true;
            importer.animationCompression = ModelImporterAnimationCompression.Off;
            importer.importCameras = false; importer.importLights = false;
            importer.SaveAndReimport();
            var animation = AssetDatabase.LoadAllAssetsAtPath(Source).OfType<AnimationClip>()
                .FirstOrDefault(c => !c.name.StartsWith("__preview__"));
            if(!animation) throw new InvalidOperationException("FBX has no authored animation");
            var model = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Source));
            try {
                var parts = model.GetComponentsInChildren<Transform>();
                var root = parts.First(t => t.name == "CourierBuddy");
                var left = parts.First(t => t.name == "LeftArm");
                var right = parts.First(t => t.name == "RightArm");
                var leftFoot=parts.First(t=>t.name=="LeftLeg");var rightFoot=parts.First(t=>t.name=="RightLeg");
                animation.SampleAnimation(model, 0);
                var bodyRest = Capture(root); var leftRest = Capture(left); var rightRest = Capture(right);
                var leftFootRest=Capture(leftFoot);var rightFootRest=Capture(rightFoot);
                var library = AssetDatabase.LoadAssetAtPath<CourierEmoteLibrary>(Destination);
                if(!library) { library = ScriptableObject.CreateInstance<CourierEmoteLibrary>(); AssetDatabase.CreateAsset(library, Destination); }
                // Preserve the original clips; the new Blender performances follow them.
                var ranges = new[]{ (CourierEmote.Hop, 1, 48), (CourierEmote.Wave, 49, 108), (CourierEmote.Cheer, 109, 168), (CourierEmote.Run, 169, 181),
                    (CourierEmote.Twirl,182,241),(CourierEmote.Hug,242,301),(CourierEmote.Shy,302,361) };
                if(animation.length*animation.frameRate<359)throw new InvalidOperationException("Blender export must include all emotes through frame 361");
                library.clips = ranges.Select(range => {
                    int count = range.Item3 - range.Item2 + 1;
                    var clip = new CourierEmoteLibrary.Clip { emote = range.Item1, duration = (count - 1) / animation.frameRate,
                        body = new CourierEmoteLibrary.Pose[count], leftHand = new CourierEmoteLibrary.Pose[count], rightHand = new CourierEmoteLibrary.Pose[count], leftFoot = new CourierEmoteLibrary.Pose[count], rightFoot = new CourierEmoteLibrary.Pose[count] };
                    for(int i = 0; i < count; i++) {
                        animation.SampleAnimation(model, (range.Item2 - 1 + i) / animation.frameRate);
                        clip.body[i] = Delta(Capture(root), bodyRest, Vector3.one);
                        clip.leftHand[i] = Delta(Capture(left), leftRest, bodyRest.scale);
                        clip.rightHand[i] = Delta(Capture(right), rightRest, bodyRest.scale);
                        clip.leftFoot[i] = Delta(Capture(leftFoot), leftFootRest, bodyRest.scale);
                        clip.rightFoot[i] = Delta(Capture(rightFoot), rightFootRest, bodyRest.scale);
                    }
                    return clip;
                }).ToArray();
                EditorUtility.SetDirty(library); AssetDatabase.SaveAssets();
                Debug.Log($"COURIER_EMOTES_IMPORTED fps={animation.frameRate} duration={animation.length} root={bodyRest.scale} clips={library.clips.Length}");
            } finally { UnityEngine.Object.DestroyImmediate(model); }
            // This rebuilds all seven clips from the emote sheet, including its old placeholder Run.
            // The real run cycle is authored in a separate file, so re-bake it here or importing the
            // emotes on its own would quietly put the wrong locomotion back.
            CourierRunImport.Bake();
        }
        static CourierEmoteLibrary.Pose Capture(Transform part) => new CourierEmoteLibrary.Pose {
            position = part.localPosition, rotation = part.localRotation, scale = part.localScale };
        static CourierEmoteLibrary.Pose Delta(CourierEmoteLibrary.Pose pose, CourierEmoteLibrary.Pose rest, Vector3 units) => new CourierEmoteLibrary.Pose {
            position = Vector3.Scale(pose.position - rest.position, units),
            rotation = pose.rotation * Quaternion.Inverse(rest.rotation),
            scale = new Vector3(pose.scale.x / rest.scale.x, pose.scale.y / rest.scale.y, pose.scale.z / rest.scale.z) };
    }
}
