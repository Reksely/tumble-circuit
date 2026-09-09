using UnityEngine;

namespace TumbleCircuit
{
    public static partial class CourseFactory
    {
        static void BuildFeatureRace(CourseRuntime course)
        {
            course.SafeWidth=9;course.FinishZ=218;
            Landing(course,0,10,18,36);
            if(course.Index==11) {
                TippingLanding(course,0,37,8,16,0);Landing(course,-6.4f,37,3.5f,16);Landing(course,6.4f,37,3.5f,16);
                Landing(course,0,56,18,18);course.Checkpoints.Add(56);
                TippingLanding(course,-4.3f,77,7.5f,20,.8f);TippingLanding(course,4.3f,77,7.5f,20,3.9f);
                Landing(course,0,98,18,18);course.Checkpoints.Add(98);
                Landing(course,0,125,18,32);Roller(-4,120,0);Roller(3.8f,131,1.8f);RouteGate(-3,137,9);
                TippingLanding(course,0,153,8,20,1.7f);Landing(course,-6.4f,153,3.5f,20);Landing(course,6.4f,153,3.5f,20);
                Landing(course,0,174,18,18);course.Checkpoints.Add(174);
                Landing(course,0,202,18,36);PivotGate(0,197,10,.4f);Roller(-4,212,2);
            } else {
                IceLanding(course,0,47,18,34);CannonCrossing(course,-1,39,0);CannonCrossing(course,1,57,2.8f);
                Landing(course,0,70,18,10);course.Checkpoints.Add(70);
                IceLanding(course,-4.7f,92,8,30);IceLanding(course,4.7f,92,8,30);CannonCrossing(course,-1,88,1.2f);
                Landing(course,0,117,18,16);course.Checkpoints.Add(117);
                IceLanding(course,0,147,18,40);RouteGate(-4,135,8);RouteGate(4,151,8);CannonCrossing(course,1,159,3);
                Landing(course,0,177,18,16);course.Checkpoints.Add(177);
                IceLanding(course,0,197,14,20);CannonCrossing(course,-1,198,1.4f);
                Landing(course,0,215,16,12);
            }
            Arch(3,"DEPARTURES",GameCatalog.Cream);
            for(int i=0;i<course.Checkpoints.Count;i++) {
                float z=course.Checkpoints[i];Arch(z,"CHECKPOINT "+(i+1),GameCatalog.Cream);
                Zone(new Vector3(0,2,z),new Vector3(18,5,1.2f),i,false,false);
            }
            Arch(course.FinishZ,"DELIVERED!",GameCatalog.Cream);
            Zone(new Vector3(0,2,course.FinishZ),new Vector3(18,5,2),-1,true,false);
            for(int i=0;i<16;i++)WorldArt.Shape("Finish stripe",PrimitiveType.Cube,new Vector3(-7.5f+i,.055f,course.FinishZ-2),new Vector3(.95f,.04f,2),i%2==0?GameCatalog.Cream:GameCatalog.Ink,parent,false);
            DecorateFeatureRace(course);
        }
        static void TippingLanding(CourseRuntime course,float x,float z,float width,float length,float phase)
        {
            var root=Landing(course,x,z,width,length,false,.15f);
            var movement=root.gameObject.AddComponent<CourseHazard>();movement.Pattern=CourseHazard.Motion.Tip;movement.Speed=14;movement.Amplitude=9;movement.PhaseOffset=phase;movement.Configure(match);
            var authored=Resources.Load<GameObject>("TippingPlank");
            if(authored&&!(match.NetworkRace&&match.NetworkRace.IsServer)) {
                foreach(var renderer in root.GetComponentsInChildren<Renderer>())renderer.enabled=false;
                var model=Object.Instantiate(authored,root,false);model.transform.localScale=new Vector3(width/8,1,length/14);
            }
        }
        static void IceLanding(CourseRuntime course,float x,float z,float width,float length)
        {
            var root=Landing(course,x,z,width,length);
            course.IceZones.Add(new Bounds(new Vector3(x,.08f,z),new Vector3(width-.2f,.7f,length-.2f)));
            foreach(var renderer in root.GetComponentsInChildren<Renderer>())renderer.sharedMaterial=WorldArt.SoftMaterial(GameCatalog.Hex("B5E9F0"));
            for(int offset=-1;offset<=1;offset++)WorldArt.Sign("❄",new Vector3(x,.03f,z+offset*length*.28f),.22f,parent,GameCatalog.Cream);
        }
        static void CannonCrossing(CourseRuntime course,int side,float z,float phase)
        {
            var root=new GameObject("Snowball crossing "+z);root.transform.SetParent(parent,false);
            var projectile=root.AddComponent<CourseProjectile>();projectile.Initialize(match,new Vector3(side*11,0,z),new Vector3(-side*11,0,z+4),phase);
            var tick=root.AddComponent<CourseHazard>();tick.Projectile=projectile;tick.Configure(match);
            course.Projectiles.Add(projectile);
        }
        static void DecorateFeatureRace(CourseRuntime course)
        {
            if(match.NetworkRace&&match.NetworkRace.IsServer)return;
            var island=Resources.Load<GameObject>("CloudCrossing");var shrub=Resources.Load<GameObject>("MeadowShrub");if(!island||!shrub)return;
            for(int i=0;i<10;i++)foreach(int side in new[]{-1,1}) {
                var root=new GameObject("Feature garden overlook").transform;root.SetParent(parent,false);root.localPosition=new Vector3(side*(14+i%3),-2,12+i*21+side*3);
                Object.Instantiate(island,root,false).transform.localScale=Vector3.one*.8f;
                var plant=Object.Instantiate(shrub,root,false);plant.transform.localPosition=Vector3.up*.3f;plant.transform.localScale=Vector3.one*(3+i%3*.3f);
                if(course.Index==12)foreach(var renderer in plant.GetComponentsInChildren<Renderer>())renderer.sharedMaterial=WorldArt.SoftMaterial(GameCatalog.Hex("CBE5F3"));
            }
        }
        static void BuildBarrageArena(CourseRuntime course)
        {
            course.ArenaRadius=9;
            var arena=new GameObject("Barrage garden").transform;arena.SetParent(parent,false);course.Arena=arena;
            DiskPlatform("Arena foundation",new Vector3(0,-.6f,0),new Vector3(18.4f,.5f,18.4f),GameCatalog.Cream,arena);
            DiskPlatform("Arena surface",new Vector3(0,-.12f,0),new Vector3(18,.2f,18),GameCatalog.Hex("C6DFB0"),arena);
            course.Barrage=course.Root.AddComponent<SeedBarrage>();course.Barrage.Initialize(match);
            var tick=new GameObject("Barrage clock");tick.transform.SetParent(parent,false);var hazard=tick.AddComponent<CourseHazard>();hazard.Barrage=course.Barrage;hazard.Configure(match);
            if(!(match.NetworkRace&&match.NetworkRace.IsServer))PondGarden.Build(parent,match.Camera);
        }
    }
}
