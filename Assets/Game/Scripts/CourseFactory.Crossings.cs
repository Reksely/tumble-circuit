using UnityEngine;

namespace TumbleCircuit
{
    public static partial class CourseFactory
    {
        static void BuildCrossingRoute(CourseRuntime course)
        {
            if(course.Index==5) {
                Landing(course,0,3,14,26);
                for(int i=0;i<7;i++)Landing(course,i%2==0?-1.8f:1.8f,25+i*16,i%3==1?9:11,13);
                Landing(course,0,139,14,16);
                course.Checkpoints.Add(52);course.Checkpoints.Add(100);
                return;
            }
            Landing(course,0,14,14,48);
            if(course.Index==0) {
                Landing(course,0,48,12,14);
                Landing(course,-2,62,10,10,true);Landing(course,2,76,10,10,true);
                Landing(course,0,96,14,24);
                Landing(course,-2,116,10,11,true);Landing(course,2,129,10,10,true);
            } else {
                // Broad landings bracket two narrower raised shortcuts. The outer
                // pads offer more room at the cost of a longer lateral crossing.
                Landing(course,0,48,14,14);
                Landing(course,-3,63,7,12,false,.6f);Landing(course,4,65,4.5f,17,true);
                Landing(course,3,80,7,12,false,.6f);Landing(course,-4,81,4.5f,17,true);
                Landing(course,0,99,14,20);
                Landing(course,0,118,9,12,true);Landing(course,0,131,8,9,true);
            }
            Landing(course,0,141,14,14);
            course.Checkpoints.Add(48);course.Checkpoints.Add(93);
        }
        static void ExtendRace(CourseRuntime course)
        {
            course.FinishZ=232;
            course.Checkpoints.Add(156);course.Checkpoints.Add(203);
            int index=course.Index;
            if(index==0) {
                Landing(course,0,156,14,18);
                MovingLanding(course,0,177,18,18,CourseHazard.Motion.Turntable,18,true);
                MovingLanding(course,0,195,18,18,CourseHazard.Motion.Turntable,-20,true);
                Landing(course,0,222,14,38);PivotGate(0,217,8,1.3f);Roller(3,229,1);
            } else if(index==1) {
                Landing(course,0,158,14,22);
                Landing(course,-3.6f,180,6,18);Landing(course,3.6f,180,6,18);
                Roller(-3.6f,178,0);Roller(3.6f,184,1.7f);
                Landing(course,0,200,14,20);PivotGate(0,195,8,0);
                Landing(course,0,228,14,32);SwingCushion(220,2);RouteGate(2,233,8);
            } else if(index==2) {
                Landing(course,0,156,14,18);
                MovingLanding(course,-3.6f,180,6,28,CourseHazard.Motion.Conveyor,2.1f,false,.45f);
                MovingLanding(course,3.6f,180,6,28,CourseHazard.Motion.Conveyor,-1.6f,false,.45f);
                Landing(course,0,207,12,20);Bumper(-3,207);Bumper(3,207);
                Landing(course,0,230,14,22);PivotGate(0,226,8,1.4f);
            } else if(index==5) {
                Landing(course,0,156,14,18);
                Landing(course,-2,175,11,16);Landing(course,2,193,11,16);
                Landing(course,-2,211,11,16);Landing(course,0,232,14,26);
                LiftGate(-2,175,24);LiftGate(2,193,27);Spinner(-2,211,-35,7);
                PivotGate(0,231,8,.7f);
            } else {
                Landing(course,0,158,14,22);PivotGate(0,161,8,0);
                Landing(course,0,184,14,26);Roller(-3.2f,180,0);Roller(3.2f,189,1.7f);
                Landing(course,0,211,14,24);RouteGate(-2,213,8);
                Landing(course,0,235,14,20);PivotGate(0,232,8,1.6f);
            }
            DecorateExtension();
        }
        static void DecorateExtension()
        {
            if(match.NetworkRace&&match.NetworkRace.IsServer)return;
            var island=Resources.Load<GameObject>("CloudCrossing");var shrub=Resources.Load<GameObject>("MeadowShrub");
            if(!island||!shrub)return;
            // Reuse authored garden pieces beyond the original scenery's boundary.
            // These islands are scenery only and never alter the verified route.
            for(int i=0;i<5;i++)foreach(int side in new[]{-1,1}) {
                var root=new GameObject("Garden overlook "+i+" "+side).transform;root.SetParent(parent,false);
                root.localPosition=new Vector3(side*(12.5f+i%3*1.7f),-2.2f+(i%2)*.6f,155+i*18+side*3);
                root.localRotation=Quaternion.Euler(0,i*47+side*23,0);
                var baseModel=Object.Instantiate(island,root,false);baseModel.transform.localScale=new Vector3(.72f+i%2*.16f,1,.72f+i%2*.16f);
                var plant=Object.Instantiate(shrub,root,false);plant.transform.localPosition=Vector3.up*.32f;plant.transform.localScale=Vector3.one*(3.2f+i%3*.45f);
                foreach(var collider in root.GetComponentsInChildren<Collider>())Object.Destroy(collider);
            }
        }
        static void MovingLanding(CourseRuntime course,float x,float z,float width,float length,CourseHazard.Motion motion,float speed,bool disk=false,float height=0)
        {
            var root=Landing(course,x,z,width,length,disk,height);
            var movement=root.gameObject.AddComponent<CourseHazard>();movement.Pattern=motion;movement.Speed=speed;movement.Configure(match);
            if(motion==CourseHazard.Motion.Conveyor) {
                for(int i=-2;i<=2;i++)WorldArt.Sign(speed>0?"▲":"▼",new Vector3(x,height+.05f,z+i*4),.3f,parent,GameCatalog.Cream);
            } else {
                // Existing authored roller mesh provides a readable edge landmark
                // so the rotation is visible on an otherwise circular surface.
                foreach(int side in new[]{-1,1})RoundedBlockVisual.Build(root,new Vector3(.4f,.08f,2),GameCatalog.Mint,new Vector3(side*width*.3f,.05f,0));
            }
        }
        static void PivotGate(float x,float z,float width,float phase)
        {
            var gate=Hazard("Pivoting cushion",new Vector3(x,1.15f,z),CourseHazard.Motion.Pivot,24);
            gate.Amplitude=55;gate.PhaseOffset=phase;
            PaddedObstacle("Pivot gate",Vector3.zero,new Vector3(width,2.3f,.65f),GameCatalog.Hex("EFAACB"),gate.transform);
            gate.ApplyMotion(0);
        }
        static Transform Landing(CourseRuntime course,float x,float z,float width,float length,bool disk=false,float height=0)
        {
            var root=new GameObject("Landing "+course.Landings.Count);root.transform.SetParent(parent,false);
            root.transform.localPosition=new Vector3(x,height,z);
            course.Landings.Add(new RouteLanding{Center=root.transform.localPosition,Width=disk?width*.72f:width,Length=disk?length*.72f:length});
            if(disk) {
                var prefab=Resources.Load<GameObject>("CloudCrossing");
                if(prefab) {
                    var visual=Object.Instantiate(prefab,root.transform,false);
                    visual.transform.localScale=new Vector3(width/6,1,length/6);
                    // Imported source is centered with a .64-high soft rim.
                    visual.transform.localPosition=Vector3.down*.32f;
                    foreach(var filter in visual.GetComponentsInChildren<MeshFilter>()) {
                        var collider=filter.gameObject.AddComponent<MeshCollider>();collider.sharedMesh=filter.sharedMesh;
                    }
                    return root.transform;
                }
            }
            var box=root.AddComponent<BoxCollider>();box.center=Vector3.down*.37f;box.size=new Vector3(width,.74f,length);
            var baseRoot=new GameObject("Icing foundation").transform;baseRoot.SetParent(root.transform,false);baseRoot.localPosition=Vector3.down*.4f;
            RoundedBlockVisual.Build(baseRoot,new Vector3(width,.8f,length),GameCatalog.Cream);
            var surface=new GameObject("Soft landing surface").transform;surface.SetParent(root.transform,false);surface.localPosition=Vector3.down*.065f;
            RoundedBlockVisual.Build(surface,new Vector3(width-.18f,.16f,length-.18f),course.Index==2?GameCatalog.Hex("A8D4E6"):course.Index==5?GameCatalog.Hex("C9B6E8"):GameCatalog.Hex("95C880"));
            return root.transform;
        }
    }
}
