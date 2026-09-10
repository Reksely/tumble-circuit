using System.Collections.Generic;
using UnityEngine;

namespace TumbleCircuit
{
    public static class WorldArt
    {
        static readonly Dictionary<Color, Material> Mats = new Dictionary<Color, Material>();
        static readonly Dictionary<Color, Material> BodyMats = new Dictionary<Color, Material>();
        public static Material SoftMaterial(Color color)
        {
            if (BodyMats.TryGetValue(color, out var material) && material) return material;
            var shader=Resources.Load<Shader>("CloudCharacter");
            material=new Material(shader ? shader : Shader.Find("Universal Render Pipeline/Lit"));
            material.color=color; BodyMats[color]=material; return material;
        }
        public static Material Material(Color c)
        {
            if (Mats.TryGetValue(c, out var m) && m) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.color = c; m.SetFloat("_Metallic", 0); m.SetFloat("_Smoothness", .32f); Mats[c] = m; return m;
        }
        public static GameObject Shape(string name, PrimitiveType type, Vector3 position, Vector3 scale, Color color, Transform parent = null, bool collision = true)
        {
            var obj = GameObject.CreatePrimitive(type); obj.name = name;
            obj.transform.SetParent(parent, false); obj.transform.localPosition = position; obj.transform.localScale = scale;
            obj.GetComponent<Renderer>().sharedMaterial = Material(color);
            // Decorative primitives do not require a collider. Stripped players can
            // omit one, so never dereference it merely to remove it.
            if (!collision) { var c = obj.GetComponent<Collider>(); if(c){c.enabled = false; Object.Destroy(c);} }
            return obj;
        }
        public static Transform Robot(Transform parent, Color paint, TumbleCircuit.Services.EquippedSlots outfit=null)
        {
            if(MatchDirector.Instance&&MatchDirector.Instance.NetworkRace&&MatchDirector.Instance.NetworkRace.IsServer) {
                var placeholder=new GameObject("Server courier").transform;placeholder.SetParent(parent,false);return placeholder;
            }
            if(CourierSkins.Resolve(outfit,out var skin,out var skinPaint)){outfit=skin;paint=skinPaint;}
            var prefab = Resources.Load<GameObject>(outfit?.body=="body_mallow"?"CourierMallowRound":"CourierBuddy");
            if(!prefab)prefab=Resources.Load<GameObject>("CourierBuddy");
            if (prefab)
            {
                var instance = Object.Instantiate(prefab, parent).transform;
                instance.localPosition = Vector3.zero;
                // Keep both silhouettes compact after the wider authored mitten pass.
                instance.localScale=Vector3.Scale(instance.localScale,new Vector3(.88f,1,1));
                foreach (var r in instance.GetComponentsInChildren<Renderer>())
                {
                    if(r.name.StartsWith("Eye_")||r.name.StartsWith("Rosy_")||r.name.StartsWith("MallowInner_")||r.name=="Smile")
                        r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                    var materials = r.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++)
                        if (materials[i] && (materials[i].name.Contains("Courier_Orange")||materials[i].name.Contains("Buddy_Fur"))) materials[i] = SoftMaterial(paint);
                    r.sharedMaterials = materials;
                }
                foreach (var col in instance.GetComponentsInChildren<Collider>()) Object.Destroy(col);
                CourierWardrobe.Apply(instance,outfit);
                FestivalPresentation.ApplyMaterials(instance);
                instance.gameObject.AddComponent<CourierAnimation>().Initialize();
                return instance;
            }
            var root = new GameObject("Robot Visual").transform; root.SetParent(parent, false);
            Shape("Body", PrimitiveType.Capsule, new Vector3(0, .78f, 0), new Vector3(.69f, .38f, .5f), paint, root, false);
            Shape("Head", PrimitiveType.Sphere, new Vector3(0, 1.39f, 0), new Vector3(.9f, .77f, .7f), paint, root, false);
            Shape("Visor", PrimitiveType.Sphere, new Vector3(0, 1.42f, .285f), new Vector3(.71f, .38f, .2f), GameCatalog.Ink, root, false);
            for (int s = -1; s <= 1; s += 2)
            {
                Shape("Eye", PrimitiveType.Cube, new Vector3(s * .145f, 1.45f, .39f), new Vector3(.07f, .1f, .02f), GameCatalog.Mint, root, false);
                Shape(s < 0 ? "LeftArm" : "RightArm", PrimitiveType.Capsule, new Vector3(s * .48f, .76f, 0), new Vector3(.22f, .23f, .23f), paint, root, false);
                Shape(s < 0 ? "LeftLeg" : "RightLeg", PrimitiveType.Capsule, new Vector3(s * .21f, .22f, .05f), new Vector3(.26f, .19f, .38f), GameCatalog.Ink, root, false);
            }
            Shape("Antenna", PrimitiveType.Cylinder, new Vector3(0, 1.85f, 0), new Vector3(.045f, .12f, .045f), GameCatalog.Ink, root, false);
            Shape("Signal", PrimitiveType.Sphere, new Vector3(0, 1.99f, 0), Vector3.one * .13f, GameCatalog.Mint, root, false);
            Shape("Battery", PrimitiveType.Cube, new Vector3(0, .8f, -.3f), new Vector3(.39f, .5f, .24f), GameCatalog.Cream, root, false);
            return root;
        }
        // Wordless course marker: two bars meeting at an apex, in the XY plane so it
        // reads from the chase camera. Pure decoration, never a collider.
        public static void Chevron(string name, Vector3 position, float width, float height, float thickness, float depth, Color color, Transform parent)
        {
            float length = Mathf.Sqrt(width * width * .25f + height * height), angle = Mathf.Atan2(height, width * .5f) * Mathf.Rad2Deg;
            foreach (int side in new[] { -1, 1 })
            {
                var bar = Shape(name, PrimitiveType.Cube, position + new Vector3(side * width * .25f, 0, 0), new Vector3(length, thickness, depth), color, parent, false);
                bar.transform.localRotation = Quaternion.Euler(0, 0, -side * angle);
            }
        }
        static Font boardFont;
        public static void Sign(string words, Vector3 position, float size, Transform parent, Color color, float maxWidth=0, float maxHeight=0)
        {
            var obj = new GameObject(words); obj.transform.SetParent(parent, false); obj.transform.localPosition = position;
            obj.transform.localRotation = Quaternion.identity;
            var text = obj.AddComponent<TextMesh>(); text.text = words; text.characterSize = size; text.fontSize = 64;
            text.anchor = TextAnchor.MiddleCenter; text.alignment = TextAlignment.Center; text.color = color;
            text.fontStyle=FontStyle.Normal;text.richText=false;text.lineSpacing=1;
            // Lilita is the game's deliberately heavy display face. Keep the
            // default symbol font for lane arrows/snowflakes it does not contain.
            if(!boardFont)boardFont=Resources.Load<Font>("Fonts/LilitaOne-Regular");
            bool supported=boardFont;
            if(boardFont)foreach(char letter in words)if(!char.IsWhiteSpace(letter)&&!boardFont.HasCharacter(letter))supported=false;
            var renderer=obj.GetComponent<MeshRenderer>();
            if(supported) {
                boardFont.RequestCharactersInTexture(words,64,FontStyle.Normal);
                text.font=boardFont;renderer.sharedMaterial=boardFont.material;
            }
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
            if(maxWidth>0&&maxHeight>0) {
                // Fit both dimensions uniformly; never condense or stretch letters.
                var bounds=renderer.localBounds;
                if(bounds.size.x>.001f&&bounds.size.y>.001f) {
                    float fit=Mathf.Min(maxWidth/bounds.size.x,maxHeight/bounds.size.y);
                    obj.transform.localScale=Vector3.one*fit;
                    obj.transform.localPosition=position-bounds.center*fit;
                }
            }
        }
    }
}
