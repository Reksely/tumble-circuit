using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace TumbleCircuit
{
    public struct RouteLanding { public Vector3 Center; public float Width,Length; }
    public sealed class CourseRuntime
    {
        public GameObject Root;
        public int Index;
        public CourseKind Kind;
        public float FinishZ = 142, SafeWidth = 6.5f, ArenaRadius = 9;
        public readonly List<float> Checkpoints = new List<float>();
        public Transform Arena;
        public BlockDashArena BlockDash;
        public BloomHunt Collection;
        public BloomBattle Battle;
        public PrismPond Prism;
        public PetalPlunge Petal;
        public SeedBarrage Barrage;
        public readonly List<CourseProjectile> Projectiles=new List<CourseProjectile>();
        public readonly List<Bounds> IceZones=new List<Bounds>();
        public float GroundGrip(Vector3 point) {foreach(var zone in IceZones)if(zone.Contains(point))return .28f;return 1;}
        public BlockRushCourse Rush;
        public CourseHazard[] Hazards;
        public readonly List<RouteLanding> Landings=new List<RouteLanding>();
    }

    public sealed class CourseHazard : MonoBehaviour
    {
        public enum Motion { Static, Spin, Slide, Wall, Swing, Roll, Pivot, Turntable, Conveyor, Tip }
        public Motion Pattern;
        public float Speed = 55, Amplitude = 5, Force = 13, PhaseOffset;
        public Vector3 Axis = Vector3.right;
        Vector3 start;float previousMotionTime;
        static readonly List<RunnerMotor> riders=new List<RunnerMotor>();
        public bool WalkableMotion=>Pattern==Motion.Turntable||Pattern==Motion.Conveyor||Pattern==Motion.Tip;
        public SeedBarrage Barrage;
        public CourseProjectile Projectile;
        MatchDirector match;
        public void Configure(MatchDirector game) { match = game; start = transform.localPosition; }
        void Update()
        {
            if (match && !match.HasSimulationAuthority && match.Phase==MatchPhase.Playing) ApplyMotion(match.Elapsed);
        }
        public void ApplyMotion(float t)
        {
            if(Barrage){Barrage.Advance(t,match.HasSimulationAuthority);return;}
            if(Projectile){Projectile.Advance(t,match.HasSimulationAuthority);return;}
            if(WalkableMotion) {
                var previous=transform.rotation;
                // Who is riding must be decided against the pose they are actually standing
                // on. Asking afterwards fails both ways: an unsynced surface blocks the
                // carry sweep, and a synced one has already dropped out of the probe's reach.
                riders.Clear();
                if(match&&match.HasSimulationAuthority)foreach(var runner in match.Runners) {
                    if(!runner.Active||!runner.Grounded)continue;
                    if(!Physics.Raycast(runner.transform.position+Vector3.up*.3f,Vector3.down,out var floor,.65f,~0,QueryTriggerInteraction.Ignore)||!floor.transform.IsChildOf(transform))continue;
                    riders.Add(runner);
                }
                if(Pattern==Motion.Turntable)transform.localRotation=Quaternion.Euler(0,t*Speed,0);
                if(Pattern==Motion.Tip)transform.localRotation=Quaternion.Euler(Mathf.Sin(t*Speed*.04f+PhaseOffset)*Amplitude,0,0);
                float dt=Mathf.Clamp(t-previousMotionTime,0,.05f);previousMotionTime=t;
                if(riders.Count>0) {
                    // Transform writes only reach PhysX on the next physics step, so sync
                    // before carrying anyone or they sweep against the surface's old pose.
                    Physics.SyncTransforms();
                    foreach(var runner in riders) {
                        var position=runner.transform.position;
                        var movement=Pattern==Motion.Conveyor?Vector3.forward*(Speed*dt):
                            transform.rotation*Quaternion.Inverse(previous)*(position-transform.position)+transform.position-position;
                        runner.MoveWithObstacle(movement);
                    }
                }
                return;
            }
            if(Pattern==Motion.Pivot)transform.localRotation=Quaternion.Euler(0,Mathf.Sin(t*Speed*.04f+PhaseOffset)*Amplitude,0);
            if (Pattern == Motion.Spin) transform.localRotation = Quaternion.Euler(0, t * Speed, 0);
            if (Pattern == Motion.Slide) transform.localPosition = start + Axis * Mathf.Sin(t * Speed * .04f) * Amplitude;
            if (Pattern == Motion.Wall) transform.localPosition = start + Vector3.forward * ((t * Speed + Amplitude) % 28 - 14);
            if (Pattern == Motion.Roll) {
                float travel=Mathf.Sin(t*Speed+PhaseOffset)*Amplitude;
                transform.localPosition=start+Vector3.forward*travel;
                transform.localRotation=Quaternion.Euler(travel/.75f*Mathf.Rad2Deg,0,0);
            }
            if (Pattern == Motion.Swing) transform.localRotation = Quaternion.Euler(0,0,Mathf.Sin(t*Speed*.04f+PhaseOffset)*Amplitude);
        }
        public void Hit(RunnerMotor runner)
        {
            if(WalkableMotion)return;
            Vector3 direction = runner.transform.position - transform.position; direction.y = 0;
            if (Pattern == Motion.Spin) direction = Vector3.Cross(Vector3.up, direction) * Mathf.Sign(Speed);
            if (Pattern == Motion.Wall) direction = Vector3.forward;
            runner.Knock(direction.normalized * Force);
        }
        void OnTriggerEnter(Collider other) { var r = other.GetComponent<RunnerMotor>(); if (r) Hit(r); }
    }

    public sealed class CourseZone : MonoBehaviour
    {
        public MatchDirector Match;
        public int Checkpoint = -1;
        public bool Finish, Charge;
        readonly HashSet<int> charged = new HashSet<int>();
        void OnTriggerEnter(Collider other)
        {
            var runner = other.GetComponent<RunnerMotor>();
            if (!Match.HasSimulationAuthority || !runner || !runner.Active || Match.Phase != MatchPhase.Playing) return;
            if (Finish) Match.TryFinish(runner);
            else if (Charge) { if (charged.Add(runner.Id)) runner.Charge(); }
            else if (runner.Checkpoint == Checkpoint)
            {
                runner.Checkpoint++;
                runner.RespawnPoint = new Vector3(Mathf.Clamp(runner.transform.position.x, -4, 4), .2f, transform.position.z + 1.5f);
                if (runner.IsLocalHuman) { Match.Sound.Play(SoundCue.Checkpoint); }
            }
        }
    }

    // Lights the gate the local courier still needs. It only reads the counter
    // CourseZone advances; the trigger volumes stay the sole authority.
    public sealed class CheckpointBeacon : MonoBehaviour
    {
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        public MatchDirector Match; public int Checkpoint;
        public Material Glow { get; private set; }
        public void Configure(MatchDirector game, int checkpoint, params Renderer[] lamps)
        {
            Match = game; Checkpoint = checkpoint;
            // An owned emissive clone: the pooled colour materials stay shared, and
            // the festival material pass leaves emissive surfaces alone.
            Glow = new Material(WorldArt.Material(GameCatalog.Orange)); Glow.EnableKeyword("_EMISSION");
            foreach (var lamp in lamps) lamp.sharedMaterial = Glow;
            Refresh();
        }
        void Update() => Refresh();
        public void Refresh()
        {
            if (!Glow) return;
            var runner = Match ? Match.Player : null;
            int reached = runner ? runner.Checkpoint : -1;
            bool next = reached == Checkpoint, cleared = reached > Checkpoint;
            float pulse = Match && Match.Profile != null && Match.Profile.reducedMotion ? 1 : .6f + .4f * Mathf.Sin(Time.time * 4.5f);
            Glow.color = cleared ? GameCatalog.Mint : GameCatalog.Orange;
            Glow.SetColor(EmissionColor, next ? GameCatalog.Orange * (1.1f + pulse) : cleared ? GameCatalog.Mint * .25f : Color.black);
        }
        void OnDestroy() { if (Glow) Destroy(Glow); }
    }

    public static partial class CourseFactory
    {
        static Transform parent;
        static MatchDirector match;
        static Color floor, trim;
        static bool authoredGarden,modularRace;
        public static CourseRuntime Build(MatchDirector director, int index,int participantCount=32)
        {
            match = director;
            var info = GameCatalog.Courses[index];
            var course = new CourseRuntime { Root = new GameObject(info.Name), Index = index, Kind = info.Kind };
            try {
            parent = course.Root.transform; floor = info.Color; trim = GameCatalog.Ink;
            bool presentation=!(director.NetworkRace?.IsServer??false);
            modularRace=index==0||index==2||index==5;
            authoredGarden=presentation&&index<11&&info.Kind==CourseKind.Race&&FestivalPresentation.TryGardenSet(index==1?"PierSet":index==5?"CloudHopSetSurround":modularRace?"GardenRaceSetSurround":"GardenRaceSet",parent);
            if(index==1&&authoredGarden)director.Camera.GetUniversalAdditionalCameraData().requiresDepthTexture=true;
            if (info.Kind == CourseKind.Race) BuildRace(course); else BuildArena(course,participantCount);
            Transform pondRoot=parent;
            if(course.Petal){pondRoot=new GameObject("Petal garden surround").transform;pondRoot.SetParent(parent,false);}
            bool pond=presentation&&(course.Index==4||course.Index==7||course.Index==8||course.Index==9||course.Index==10)&&PondGarden.Build(pondRoot,director.Camera);
            if(course.Petal)pondRoot.localScale=new Vector3(1.7f,1,1.7f);
            if(pond)PondGarden.ApplyArena(course.Arena);
            if(presentation&&!authoredGarden&&!pond&&index<11)Scenery(course);
            if(presentation&&info.Kind==CourseKind.Race)RacePresentation.Build(course);
            course.Hazards=course.Root.GetComponentsInChildren<CourseHazard>();
            foreach(var hazard in course.Hazards)hazard.Speed*=.8f;
            if(presentation)FestivalPresentation.ApplyMaterials(course.Root.transform);
            return course;
            } catch { course.Root.SetActive(false);Object.Destroy(course.Root);throw; }
        }
        static void Platform(string name, Vector3 pos, Vector3 size, Color? color = null)
        {
            PresentationCollision(name, PrimitiveType.Cube, pos + Vector3.down * .55f, new Vector3(size.x + .35f, .65f, size.z + .35f), trim, parent);
            PresentationCollision(name + " surface", PrimitiveType.Cube, pos + Vector3.down * .12f, new Vector3(size.x, .3f, size.z), color ?? floor, parent);
        }
        // The authored meshes are decoration. Keep the established analytic collision
        // shapes so scene dressing cannot change the authoritative race simulation.
        static void PresentationCollision(string name,PrimitiveType type,Vector3 position,Vector3 scale,Color color,Transform owner)
        {
            var shape=WorldArt.Shape(name,type,position,scale,color,owner);
            if(authoredGarden)shape.GetComponent<Renderer>().enabled=false;
        }
        static void BuildRace(CourseRuntime course)
        {
            int index = course.Index;
            if(index==11||index==12){BuildFeatureRace(course);return;}
            if(modularRace)BuildCrossingRoute(course);
            else if (index == 5)
            {
                Platform("Departure", new Vector3(0, 0, 3), new Vector3(14, 1, 26));
                for (int i = 0; i < 7; i++) Platform("Cloud island " + i, new Vector3(0, 0, 25 + i * 16), new Vector3(12 - (i % 3), 1, 13));
                Platform("Arrivals", new Vector3(0, 0, 139), new Vector3(14, 1, 16));
                course.Checkpoints.Add(52); course.Checkpoints.Add(100);
            }
            else
            {
                Platform("Departure deck", new Vector3(0, 0, 15), new Vector3(14, 1, 50));
                Platform("Transfer deck", new Vector3(0, 0, 63), new Vector3(14, 1, 40));
                Platform("Arrivals deck", new Vector3(0, 0, 117), new Vector3(14, 1, 62));
                course.Checkpoints.Add(48); course.Checkpoints.Add(93);
            }
            ExtendRace(course);
            Arch(3, Gate.Start);
            for (int i = 0; i < course.Checkpoints.Count; i++)
            {
                float z = course.Checkpoints[i]; Arch(z, Gate.Checkpoint, i);
                Zone(new Vector3(0, 2, z), new Vector3(14, 5, 1.2f), i, false, false);
            }
            Arch(course.FinishZ, Gate.Finish, course.Checkpoints.Count);
            Zone(new Vector3(0, 2, course.FinishZ), new Vector3(14, 5, 2), -1, true, false);
            for (int i = 0; i < 14; i++)
                WorldArt.Shape("Finish stripe", PrimitiveType.Cube, new Vector3(-6.5f + i, .055f, course.FinishZ-2.5f), new Vector3(.95f, .04f, 2), i % 2 == 0 ? GameCatalog.Cream : GameCatalog.Ink, parent, false);
            if(!authoredGarden)for (int z = 12; z < course.FinishZ-4; z += 12)
            {
                foreach (int side in new[] { -1, 1 })
                {
                    WorldArt.Shape("Edge beacon", PrimitiveType.Cylinder, new Vector3(side * 7.25f, .55f, z), new Vector3(.2f, .65f, .2f), GameCatalog.Cream, parent, false);
                    WorldArt.Shape("Beacon light", PrimitiveType.Sphere, new Vector3(side * 7.25f, 1.24f, z), Vector3.one * .3f, floor, parent, false);
                }
            }
            if (index == 0)
            {
                Spinner(0,23,58,11);Spinner(-2,62,-45,7);Spinner(2,76,48,7);
                Bumper(-3.4f,34);Bumper(3.4f,34);Slider(98,35);Roller(-2,115,0);
            }
            else if (index == 1)
            {
                // Three encounters: choose a gate opening, time the swings, then
                // jump a pair of rolling cushions. Keep checkpoint landings clear.
                Slider(25,35);
                SwingCushion(57,0);SwingCushion(74,1.7f);
                Bumper(0,102);Roller(-3.2f,113,0);Roller(3.2f,124,1.6f);
            }
            else if (index == 2)
            {
                Spinner(0,26,62,10);Slider(67,32);Spinner(0,119,58,8);
                ChargePad(20);ChargePad(98);Bumper(0,108);
            }
            else if(index==6)
            {
                course.BlockDash=course.Root.AddComponent<BlockDashArena>();course.BlockDash.Initialize(match,true);
                course.Rush=course.Root.AddComponent<BlockRushCourse>();course.Rush.Initialize(match);
            }
            else
            {
                Spinner(-1.8f,27,42,7);Spinner(1.8f,75,-45,7);Spinner(-1.8f,123,48,7);
                ChargePad(104);
            }
            // Alternating padded gates require choosing a line, instead of holding
            // forward along one safe edge for the entire race. Leave generous turns
            // and checkpoint landings; obstacle speeds stay at the gentler pacing.
            if(index!=6) {
                if(index==5){LiftGate(-1.8f,38,25);LiftGate(1.8f,86,29);LiftGate(-1.8f,134,23);}
                else if(!modularRace) {RouteGate(-2.3f,16,9);RouteGate(2.3f,36,9);RouteGate(-2.3f,77,9);RouteGate(2.3f,132,9);}
            }
            for (int z = 10; z < course.FinishZ-2; z += 20)
                WorldArt.Sign("▲", new Vector3(0, .08f, z), .26f, parent, GameCatalog.Cream);
        }
        static void BuildArena(CourseRuntime course,int participantCount)
        {
            if(course.Index==13){BuildBarrageArena(course);return;}
            if(course.Index==10){
                course.Arena=new GameObject("Petal plunge tiers").transform;course.Arena.SetParent(parent,false);course.ArenaRadius=10;
                course.Petal=course.Arena.gameObject.AddComponent<PetalPlunge>();course.Petal.Initialize(match,participantCount);return;
            }
            if(course.Index==9){
                course.Arena=new GameObject("Prism garden arena").transform;course.Arena.SetParent(parent,false);course.ArenaRadius=9;
                course.Prism=course.Arena.gameObject.AddComponent<PrismPond>();course.Prism.Initialize(match);return;
            }
            if(course.Index==8){
                course.Arena=new GameObject("Twin garden courts").transform;course.Arena.SetParent(parent,false);
                course.Battle=course.Arena.gameObject.AddComponent<BloomBattle>();course.Battle.Initialize(match);return;
            }
            if(course.Index==4||course.Index==7){BuildBlockArena(course);return;}
            var root = new GameObject("Shrinking arena").transform; root.SetParent(parent);
            course.Arena = root;
            DiskPlatform("Arena foundation",new Vector3(0,-.6f,0),new Vector3(18.4f,.5f,18.4f),trim,root);
            DiskPlatform("Arena surface",new Vector3(0,-.12f,0),new Vector3(18,.2f,18),floor,root);
            for (int i = 0; i < 24; i++)
            {
                float angle = i * Mathf.PI * 2 / 24;
                var stripe = WorldArt.Shape("Safety edge", PrimitiveType.Cube, new Vector3(Mathf.Sin(angle) * 8.75f, .1f, Mathf.Cos(angle) * 8.75f), new Vector3(.6f, .12f, .35f), GameCatalog.Cream, root, false);
                stripe.transform.localRotation = Quaternion.Euler(0, i * 15, 0);
            }
            if (course.Index == 3)
            {
                Spinner(0, 0, 51, 18);
                var overhead = Hazard("Upper sweeper", new Vector3(0, 2.4f, 0), CourseHazard.Motion.Spin, -28);
                PaddedObstacle("Upper bar",Vector3.zero,new Vector3(18,.5f,.6f),GameCatalog.Mint,overhead.transform);
            }
            PondGarden.ApplyOrbital(root);
        }
        static void DiskPlatform(string name,Vector3 position,Vector3 scale,Color color,Transform root)
        {
            // Unity's cylinder primitive uses a capsule collider. A wide, flat
            // capsule has a rounded top far above this rendered floor.
            var disk=WorldArt.Shape(name,PrimitiveType.Cylinder,position,scale,color,root,false);
            var collider=disk.AddComponent<MeshCollider>();collider.sharedMesh=disk.GetComponent<MeshFilter>().sharedMesh;collider.convex=true;
        }
        static void BuildBlockArena(CourseRuntime course)
        {
            course.Arena=new GameObject("Fixed block arena").transform;course.Arena.SetParent(parent,false);
            course.ArenaRadius=8;
            WorldArt.Shape("Block arena foundation",PrimitiveType.Cube,new Vector3(0,-.58f,0),new Vector3(16.5f,1,18.5f),new Color(.25f,.22f,.47f),course.Arena);
            WorldArt.Shape("Block arena floor",PrimitiveType.Cube,new Vector3(0,-.12f,0),new Vector3(16,.3f,18),new Color(.39f,.68f,.69f),course.Arena);
            for(int col=0;col<=8;col++)WorldArt.Shape("Lane seam",PrimitiveType.Cube,new Vector3(-8+col*2,.035f,0),new Vector3(.035f,.01f,18),new Color(.69f,.92f,.85f),course.Arena,false);
            for(int row=0;row<=9;row++)WorldArt.Shape("Tile seam",PrimitiveType.Cube,new Vector3(0,.035f,-9+row*2),new Vector3(16,.01f,.035f),new Color(.69f,.92f,.85f),course.Arena,false);
            foreach(int side in new[]{-1,1}) {
                WorldArt.Shape("Arena edge ribbon",PrimitiveType.Cube,new Vector3(side*8.12f,.03f,0),new Vector3(.22f,.13f,18.4f),GameCatalog.Cream,course.Arena,false);
                WorldArt.Shape("Wave gate post",PrimitiveType.Cylinder,new Vector3(side*8.7f,2.5f,12),new Vector3(.6f,2.5f,.6f),GameCatalog.Mint,parent,false);
            }
            WorldArt.Shape("Wave gate header",PrimitiveType.Cube,new Vector3(0,5.3f,12),new Vector3(18,.65f,.7f),GameCatalog.Cream,parent,false);
            if(course.Index==7) {
                course.Collection=course.Root.AddComponent<BloomHunt>();course.Collection.Initialize(match);
                Spinner(0,0,36,7);Slider(-4,29);Slider(4,-25);
            }else {course.BlockDash=course.Root.AddComponent<BlockDashArena>();course.BlockDash.Initialize(match);}
        }
        static CourseHazard Hazard(string name, Vector3 pos, CourseHazard.Motion motion, float speed)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = pos;
            var rb = go.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            var h = go.AddComponent<CourseHazard>(); h.Pattern = motion; h.Speed = speed; h.Configure(match); return h;
        }
        static void PaddedObstacle(string name,Vector3 position,Vector3 size,Color color,Transform owner)
        {
            var body=new GameObject(name);body.transform.SetParent(owner,false);body.transform.localPosition=position;
            body.AddComponent<BoxCollider>().size=size;
            RoundedBlockVisual.Build(body.transform,size,color);
            foreach(var renderer in body.GetComponentsInChildren<Renderer>())renderer.sharedMaterial=WorldArt.SoftMaterial(color);
        }
        static void Spinner(float x, float z, float speed, float width)
        {
            var h = Hazard("Sweeper", new Vector3(x, .7f, z), CourseHazard.Motion.Spin, speed);
            PaddedObstacle("Padded sweep arm",Vector3.zero,new Vector3(width,.48f,.65f),GameCatalog.Orange,h.transform);
            WorldArt.Shape("Pivot", PrimitiveType.Cylinder, Vector3.zero, new Vector3(.9f, .9f, .9f), GameCatalog.Ink, h.transform);
            WorldArt.Shape("Pivot cap", PrimitiveType.Sphere, new Vector3(0, 1, 0), new Vector3(1.05f, .45f, 1.05f), GameCatalog.Cream, h.transform, false);
        }
        static void Slider(float z, float speed)
        {
            var h = Hazard("Sliding gate", new Vector3(0, 1.1f, z), CourseHazard.Motion.Slide, speed);
            PaddedObstacle("Padded gate",Vector3.zero,new Vector3(4,2.2f,1.1f),GameCatalog.Orange,h.transform);
            WorldArt.Shape("Gate stripe", PrimitiveType.Cube, new Vector3(0, .15f, -.57f), new Vector3(3.4f, .23f, .02f), GameCatalog.Cream, h.transform, false);
        }
        static void RouteGate(float x,float z,float width)
        {
            var h=Hazard("Route gate",new Vector3(x,1.15f,z),CourseHazard.Motion.Static,0);
            PaddedObstacle("Soft route cushion",Vector3.zero,new Vector3(width,2.3f,1),GameCatalog.Mint,h.transform);
            WorldArt.Shape("Route cushion stripe",PrimitiveType.Cube,new Vector3(0,.15f,-.51f),new Vector3(width-.6f,.23f,.025f),GameCatalog.Cream,h.transform,false);
        }
        static void LiftGate(float x,float z,float speed)
        {
            var h=Hazard("Cloud lifting gate",new Vector3(x,2.2f,z),CourseHazard.Motion.Slide,speed);
            h.Axis=Vector3.up;h.Amplitude=1.9f;
            PaddedObstacle("Cloud cushion",Vector3.zero,new Vector3(6,1.4f,1),GameCatalog.Cream,h.transform);
            foreach(int side in new[]{-1,1})
                WorldArt.Shape("Lift guide",PrimitiveType.Cylinder,new Vector3(x+side*3.25f,2.6f,z),new Vector3(.12f,2.6f,.12f),GameCatalog.Mint,parent,false);
        }
        static void SwingCushion(float z,float phase)
        {
            var h=Hazard("Pier swinging cushion",new Vector3(0,4.9f,z),CourseHazard.Motion.Swing,24);
            h.Amplitude=52;h.PhaseOffset=phase;h.Force=10;
            PaddedObstacle("Swing cushion",new Vector3(0,-3.7f,0),new Vector3(3.8f,1.35f,1.2f),GameCatalog.Hex("EFAACB"),h.transform);
            foreach(int side in new[]{-1,1}) {
                WorldArt.Shape("Cushion rope",PrimitiveType.Cylinder,new Vector3(side*1.2f,-1.85f,0),new Vector3(.07f,1.85f,.07f),GameCatalog.Cream,h.transform,false);
                WorldArt.Shape("Swing support",PrimitiveType.Cylinder,new Vector3(side*7.25f,2.55f,z),new Vector3(.25f,2.55f,.25f),GameCatalog.Mint,parent,false);
            }
            WorldArt.Shape("Swing crossbar",PrimitiveType.Cube,new Vector3(0,5.15f,z),new Vector3(14.7f,.25f,.3f),GameCatalog.Cream,parent,false);
            h.ApplyMotion(0);
        }
        static void Roller(float x,float z,float phase)
        {
            var h=Hazard("Pier rolling cushion",new Vector3(x,.77f,z),CourseHazard.Motion.Roll,1.25f);
            h.Amplitude=3.2f;h.PhaseOffset=phase;h.Force=9;
            var collider=h.gameObject.AddComponent<CapsuleCollider>();collider.direction=0;collider.radius=.75f;collider.height=5.4f;
            if(!(match.NetworkRace?.IsServer??false)) {
                var prefab=Resources.Load<GameObject>("PierRoller");
                if(prefab)Object.Instantiate(prefab,h.transform,false);
            }
            h.ApplyMotion(0);
        }
        static void Bumper(float x, float z)
        {
            var h = Hazard("Bumper", new Vector3(x, .9f, z), CourseHazard.Motion.Static, 0);
            var prefab = Resources.Load<GameObject>("InflatableBumper");
            if (prefab)
            {
                var visual = Object.Instantiate(prefab, h.transform); visual.transform.localPosition = Vector3.down * .9f;
                var collider = h.gameObject.AddComponent<CapsuleCollider>(); collider.radius = .78f; collider.height = 1.8f;
            }
            else
            {
                WorldArt.Shape("Bumper cushion", PrimitiveType.Cylinder, Vector3.zero, new Vector3(1.6f, .8f, 1.6f), GameCatalog.Orange, h.transform);
                WorldArt.Shape("Bumper band", PrimitiveType.Cylinder, Vector3.zero, new Vector3(1.7f, .15f, 1.7f), GameCatalog.Cream, h.transform, false);
            }
        }
        static void ChargePad(float z)
        {
            WorldArt.Shape("Charge lane", PrimitiveType.Cube, new Vector3(0, .07f, z), new Vector3(3, .08f, 3), GameCatalog.Cream, parent, false);
            Zone(new Vector3(0, .4f, z), new Vector3(3, 1, 3), -1, false, true);
        }
        static void Zone(Vector3 pos, Vector3 scale, int checkpoint, bool finish, bool charge)
        {
            var go = new GameObject(finish ? "Finish trigger" : "Course trigger"); go.transform.SetParent(parent, false); go.transform.localPosition = pos;
            var col = go.AddComponent<BoxCollider>(); col.size = scale; col.isTrigger = true;
            var rb = go.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            var zone = go.AddComponent<CourseZone>(); zone.Match = match; zone.Checkpoint = checkpoint; zone.Finish = finish; zone.Charge = charge;
        }
        enum Gate { Start, Checkpoint, Finish }
        // Gates speak without words: a mint band opens the route, orange chevrons
        // with ordinal pips mark each checkpoint, and cream-and-ink checkers echo
        // the finish stripes. Posts and header keep their exact collision shapes;
        // all dressing sits on the approach face and carries no collider.
        static void Arch(float z, Gate gate, int checkpoint = 0)
        {
            foreach (int side in new[] { -1, 1 })
                PresentationCollision("Gate post", PrimitiveType.Cube, new Vector3(side * 6.7f, 2.8f, z), new Vector3(.5f, 5.6f, .6f), GameCatalog.Mint, parent);
            PresentationCollision("Gate sign", PrimitiveType.Cube, new Vector3(0, 5.5f, z), new Vector3(14, 1.4f, .6f), GameCatalog.Cream, parent);
            var dressing = new GameObject("Gate dressing").transform; dressing.SetParent(parent, false); dressing.localPosition = new Vector3(0, 5.5f, z - .34f);
            if (gate == Gate.Start) { WorldArt.Shape("Gate band", PrimitiveType.Cube, Vector3.zero, new Vector3(13.2f, .34f, .08f), GameCatalog.Mint, dressing, false); return; }
            if (gate == Gate.Checkpoint)
            {
                for (int i = -1; i <= 1; i++) WorldArt.Chevron("Gate chevron", new Vector3(i * 1.5f, -.05f, 0), 1.1f, .6f, .18f, .08f, GameCatalog.Orange, dressing);
                for (int pip = 0; pip <= checkpoint; pip++) foreach (int side in new[] { -1, 1 })
                    WorldArt.Shape("Gate pip", PrimitiveType.Sphere, new Vector3(side * (3.3f + pip * .7f), 0, 0), Vector3.one * .4f, GameCatalog.Ink, dressing, false);
            }
            else for (int col = 0; col < 20; col++) for (int row = 0; row < 2; row++)
                if ((col + row) % 2 == 0) WorldArt.Shape("Gate checker", PrimitiveType.Cube, new Vector3(-6.65f + col * .7f, -.35f + row * .7f, 0), new Vector3(.68f, .68f, .08f), GameCatalog.Ink, dressing, false);
            var lamps = new Renderer[2];
            for (int i = 0; i < 2; i++)
                lamps[i] = WorldArt.Shape("Gate lamp", PrimitiveType.Sphere, new Vector3((i * 2 - 1) * 6.7f, 1.05f, .34f), Vector3.one * .62f, GameCatalog.Orange, dressing, false).GetComponent<Renderer>();
            dressing.gameObject.AddComponent<CheckpointBeacon>().Configure(match, checkpoint, lamps);
        }
        static void Scenery(CourseRuntime course)
        {
            var random = new System.Random(72 + course.Index);
            for (int i = 0; i < 25; i++)
            {
                float x = (i % 2 == 0 ? -1 : 1) * (17 + random.Next(22));
                float z = course.Kind == CourseKind.Race ? i * 7 - 10 : random.Next(-35, 40);
                WorldArt.Shape("Cloud", PrimitiveType.Sphere, new Vector3(x, -5 - random.Next(8), z), new Vector3(9 + random.Next(8), 3, 6 + random.Next(7)), new Color(.78f, .92f, .96f), parent, false);
                if (i % 4 == 0)
                {
                    FestivalPresentation.GardenIsland(parent,new Vector3(x,-2,z),3.5f,floor);
                    FestivalPresentation.Tree(parent,new Vector3(x,-1.6f,z),2f,i%8==0?new Color(1,.72f,.80f):new Color(.69f,.84f,.54f));
                    FestivalPresentation.Flower(parent,new Vector3(x-2,-1.7f,z-1),1.2f,GameCatalog.Orange);
                }
            }
        }
    }
}
