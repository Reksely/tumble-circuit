using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TumbleCircuit
{
    // Client-only dressing. Every part is built from the existing Blender library;
    // nothing here supplies walkable geometry or changes obstacle timing.
    internal static class RacePresentation
    {
        struct Theme { public Color Floor,Edge,Base,Foliage,Flower; }
        static Theme Palette(int index)
        {
            string[] colors;
            switch(index) {
                case 1:colors=new[]{"EFC6AE","F4A5AA","B27E8E","78BCAF","FFE0A0"};break;
                case 2:colors=new[]{"A8DCE4","77B5D1","688EB3","A1D5D4","FFE2AA"};break;
                case 5:colors=new[]{"D6C5EF","ADA8DD","8582B3","C2B1E5","FFE5B8"};break;
                case 6:colors=new[]{"E8C6D2","DB91B3","B780A4","A6CFB7","F5B5CC"};break;
                case 11:colors=new[]{"D9CEAB","E9AC94","B48E86","A9C696","FFD5A3"};break;
                case 12:colors=new[]{"D7EAF0","A9D9EB","8AA9C6","D8E8F2","BFAFDA"};break;
                default:colors=new[]{"B9D797","87C4B5","89A899","AAD4A1","F4B4C4"};break;
            }
            return new Theme{Floor=GameCatalog.Hex(colors[0]),Edge=GameCatalog.Hex(colors[1]),Base=GameCatalog.Hex(colors[2]),Foliage=GameCatalog.Hex(colors[3]),Flower=GameCatalog.Hex(colors[4])};
        }
        public static Color LandingColor(int index)=>Palette(index).Floor;
        public static void Build(CourseRuntime course)
        {
            var theme=Palette(course.Index);var owner=course.Root.transform;
            // Old repeated solitary islands are superseded by grouped gardens.
            foreach(Transform child in owner)if(child.name.StartsWith("Garden overlook")||child.name=="Feature garden overlook") {
                child.gameObject.SetActive(false);Object.Destroy(child.gameObject);
            }
            var dressing=new GameObject("Race presentation").transform;dressing.SetParent(owner,false);
            foreach(var box in owner.GetComponentsInChildren<BoxCollider>()) {
                if(box.name=="Departure deck surface"||box.name=="Transfer deck surface"||box.name=="Arrivals deck surface") {
                    var deck=new GameObject("Themed deck finish").transform;deck.SetParent(dressing,false);
                    var bounds=box.bounds;deck.position=new Vector3(bounds.center.x,bounds.max.y,bounds.center.z);
                    RoundedBlockVisual.Build(deck,new Vector3(bounds.size.x-.04f,.04f,bounds.size.z-.04f),theme.Floor,Vector3.down*.02f);
                    DressLanding(deck,bounds.size.x,bounds.size.z,theme);
                    continue;
                }
                if(!box.name.StartsWith("Landing "))continue;
                // A tipping plank already has its own authored layered silhouette.
                var motion=box.GetComponent<CourseHazard>();if(motion&&motion.Pattern==CourseHazard.Motion.Tip)continue;
                DressLanding(box.transform,box.size.x,box.size.z,theme);
            }
            Landmark(dressing,3,course.Index>=11?18:14,theme,false);
            foreach(float checkpoint in course.Checkpoints)Landmark(dressing,checkpoint,course.Index>=11?18:14,theme,false);
            Landmark(dressing,course.FinishZ,course.Index>=11?18:14,theme,true);
            // Four larger scenes punctuate the run; intervening space keeps hazards
            // legible. Extensions have equal visual weight to the departure zone.
            for(int group=0;group<5;group++) {
                float z=16+group*(course.FinishZ-24)/4;
                int side=group%2==0?-1:1;
                GardenGroup(dressing,new Vector3(side*(course.Index>=11?18:16),-3.6f,z),theme,group,course.Index);
                GardenGroup(dressing,new Vector3(-side*(course.Index>=11?23:21),-5.5f,z+13),theme,group+2,course.Index);
            }
        }
        static void DressLanding(Transform landing,float width,float length,Theme theme)
        {
            var root=new GameObject("Foundation bands").transform;root.SetParent(landing,false);
            RoundedBlockVisual.Build(root,new Vector3(width-.08f,.24f,length-.08f),theme.Base,Vector3.down*.68f);
            // Thin inlaid edging remains within the established platform footprint.
            foreach(int side in new[]{-1,1}) {
                RoundedBlockVisual.Build(root,new Vector3(.16f,.025f,length-.45f),theme.Edge,new Vector3(side*(width*.5f-.23f),.025f,0));
                RoundedBlockVisual.Build(root,new Vector3(width-.45f,.025f,.16f),theme.Edge,new Vector3(0,.025f,side*(length*.5f-.23f)));
            }
            // The facing fascia gets sparse cream seams, not gameplay obstacles.
            for(float z=-length*.5f+3;z<length*.5f-2;z+=7)foreach(int side in new[]{-1,1})
                RoundedBlockVisual.Build(root,new Vector3(.03f,.22f,.12f),GameCatalog.Cream,new Vector3(side*(width*.5f-.015f),-.41f,z));
            Batch(root);
        }
        static void Landmark(Transform owner,float z,float width,Theme theme,bool finish)
        {
            var root=new GameObject(finish?"Finish garden landmark":"Checkpoint garden landmark").transform;root.SetParent(owner,false);root.localPosition=Vector3.forward*z;
            // Frame the existing arch from below and outside the driving line.
            foreach(int side in new[]{-1,1}) {
                float x=side*(width*.5f+1.1f);
                RoundedBlockVisual.Build(root,new Vector3(1.25f,.6f,2),theme.Base,new Vector3(x,-.65f,0));
                RoundedBlockVisual.Build(root,new Vector3(1.4f,.2f,2.15f),GameCatalog.Cream,new Vector3(x,-.25f,0));
                Prop("MeadowShrub",root,new Vector3(x,.05f,.35f),Vector3.one*(finish?2.2f:1.35f),theme.Foliage);
                Prop("BloomPickup",root,new Vector3(x,finish?2.4f:1.65f,0),Vector3.one*(finish?1.2f:.75f),theme.Flower);
            }
            if(finish) {
                // Two large authored trophies are an unmistakable destination.
                foreach(int side in new[]{-1,1})Prop("HexTrophy",root,new Vector3(side*(width*.5f+3),.3f,2),Vector3.one*2,null);
            }
        }
        static void GardenGroup(Transform owner,Vector3 position,Theme theme,int group,int index)
        {
            var root=new GameObject("Grouped garden vista "+group).transform;root.SetParent(owner,false);root.localPosition=position;
            root.localRotation=Quaternion.Euler(0,group*31,0);
            Prop("GardenIslet",root,Vector3.zero,new Vector3(1.65f,1.5f,1.25f),index==12?GameCatalog.Cream:theme.Edge);
            // Broad overlapping lobes share a footprint; separate tall crowns read
            // as eggs rather than a bush. Alternate asymmetry without muddy blends.
            float spread=group%2==0?1.05f:.82f;
            Color leaf=index==12?GameCatalog.Hex("C8E2E9"):GameCatalog.Hex(group%2==0?"90C9AE":"A1D3B6");
            Color blossom=GameCatalog.Hex(group%3==0?"EAB4D1":"F1C1D3");
            for(int i=0;i<4;i++) {
                float size=i==0?4.2f:i==1?3.3f:i==2?3:2.4f;
                Vector3 p=i==0?new Vector3(-.35f,.35f,.3f):i==1?new Vector3(spread,.35f,.15f):i==2?new Vector3(-spread-.35f,.35f,-.45f):new Vector3(.35f,.35f,-.8f);
                Prop("MeadowShrub",root,p,new Vector3(size*1.08f,size*(.45f+.025f*(group%3)),size*.9f),group%3==1?blossom:leaf);
            }
            for(int i=0;i<3;i++)Prop("BloomPickup",root,new Vector3(-.85f+i*.9f,1.05f+(i==1?.25f:0),-1.8f),Vector3.one*(.85f+(i==1?.2f:0)),GameCatalog.Hex("F0ADC8"));
            if(index==1||index==11)Prop("PierRoller",root,new Vector3(1,.6f,1.5f),Vector3.one*.5f,theme.Flower);
            // Lower satellites read as background cloudbanks, never alternative routes.
            Prop("GardenIslet",root,new Vector3(5,-2.4f,2),new Vector3(.8f,1,.75f),GameCatalog.Cream);
            Batch(root);
        }
        static void Prop(string resource,Transform owner,Vector3 position,Vector3 scale,Color? color)
        {
            var source=Resources.Load<GameObject>(resource);
            if(!source&&resource=="GardenIslet")source=Resources.Load<GameObject>("CloudCrossing");
            if(!source)return;
            var prop=Object.Instantiate(source,owner,false);prop.transform.localPosition=position;prop.transform.localScale=Vector3.Scale(prop.transform.localScale,scale);
            foreach(var collider in prop.GetComponentsInChildren<Collider>()){collider.enabled=false;Object.Destroy(collider);}
            if(resource=="BloomPickup")prop.transform.localRotation=Quaternion.Euler(-50,0,0)*prop.transform.localRotation;
            if(color.HasValue)foreach(var renderer in prop.GetComponentsInChildren<Renderer>()) {
                Color tint=resource=="BloomPickup"&&renderer.name.Contains("Center")?GameCatalog.Hex("FFE5A5"):color.Value;
                renderer.sharedMaterial=WorldArt.SoftMaterial(tint);
            }
        }
        static void Batch(Transform root)
        {
            var groups=new Dictionary<Material,List<CombineInstance>>();
            var originals=new List<MeshRenderer>();
            foreach(var filter in root.GetComponentsInChildren<MeshFilter>()) {
                var mesh=filter.sharedMesh;var renderer=filter.GetComponent<MeshRenderer>();
                // Non-readable imported meshes keep rendering normally. No readback
                // or import mutation is needed during a match.
                if(!mesh||!mesh.isReadable||!renderer||!renderer.enabled)continue;
                var materials=renderer.sharedMaterials;
                if(materials.Length!=mesh.subMeshCount)continue;
                bool valid=true;foreach(var material in materials)if(!material)valid=false;
                if(!valid)continue;
                for(int sub=0;sub<mesh.subMeshCount;sub++) {
                    var material=materials[sub];
                    if(!groups.TryGetValue(material,out var pieces))groups[material]=pieces=new List<CombineInstance>();
                    pieces.Add(new CombineInstance{mesh=mesh,subMeshIndex=sub,transform=root.worldToLocalMatrix*filter.transform.localToWorldMatrix});
                }
                originals.Add(renderer);
            }
            foreach(var group in groups) {
                var mesh=new Mesh{name=root.name+" "+group.Key.name,indexFormat=IndexFormat.UInt32};
                mesh.CombineMeshes(group.Value.ToArray(),true,true);mesh.RecalculateBounds();
                var part=new GameObject("Authored decoration batch");part.transform.SetParent(root,false);
                part.AddComponent<MeshFilter>().sharedMesh=mesh;
                part.AddComponent<MeshRenderer>().sharedMaterial=group.Key;
                part.AddComponent<OwnedPresentationMesh>().Value=mesh;
            }
            foreach(var renderer in originals)renderer.enabled=false;
        }
    }
}
