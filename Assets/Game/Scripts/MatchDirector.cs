using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TumbleCircuit
{
    public sealed partial class MatchDirector : MonoBehaviour
    {
        public static MatchDirector Instance { get; private set; }
        public MatchPhase Phase { get; private set; }
        public ProfileData Profile { get; private set; }
        public GameHud Hud { get; private set; }
        public GameSound Sound { get; private set; }
        // A profile saved before the split follows its old master value.
        public float MusicVolume => Profile.musicVolume < 0 ? Profile.sound : Profile.musicVolume;
        public float EffectVolume => Profile.effectVolume < 0 ? Profile.sound : Profile.effectVolume;
        public int AppearancePaint {
            get {
                string paint=Hud?.OnlineService?.Profile?.equipment?.FirstOrDefault(e=>e.slot=="paint")?.cosmetic_id;
                int index=Array.IndexOf(GameCatalog.PaintIds,paint);return index>=0?index:Profile.selectedPaint;
            }
        }
        public CourseRuntime Course { get; private set; }
        public Camera Camera { get; private set; }
        public readonly List<RunnerMotor> Runners = new List<RunnerMotor>();
        public RoundStandings Standings { get; private set; }
        public int LocalPlayerId { get; private set; } = 0;
        public bool HasSimulationAuthority { get; private set; } = true;
        public bool AbilitiesEnabled { get; private set; } = true;
        public RunnerMotor Player => Runners.FirstOrDefault(r => r.Id == LocalPlayerId);
        public RunnerMotor CameraTarget { get; private set; }
        // Free look. Rest pose is the authored chase angle, so an untouched orbit
        // reproduces the previous camera exactly and every existing shot is unchanged.
        public CameraOrbit Orbit { get; } = new CameraOrbit(0, 24, 1, .62f, 1.35f);
        public float Elapsed { get; private set; }
        public float Countdown { get; private set; }
        public bool IsBattle => Course?.Battle;
        public bool IsEndless => Mode==PlayMode.Endless;
        public static float SurvivalArenaScale(float elapsed)=>Mathf.Lerp(1,.37f,Mathf.Clamp01((elapsed-22)/68));
        public float TimeLeft => Mathf.Max(0, RoundDuration - Elapsed);
        public int RoundNumber { get; private set; }
        public int RoundCount { get; private set; }
        public int BotCount = 15;
        public PlayMode Mode { get; private set; }
        public int Winner { get; private set; } = -1;
        public int LastBolts { get; private set; }
        public int LastXP { get; private set; }
        public float RoundDuration => IsEndless ? float.PositiveInfinity : IsBattle ? BloomBattle.RoundSeconds : Course?.Petal ? PetalPlunge.RoundSeconds : Course?.Prism ? PrismPond.RoundSeconds : Course?.Collection ? BloomHunt.RoundSeconds : Course != null && Course.Kind != CourseKind.Race ? 90 : 135;
        public readonly Dictionary<int, int> Scores = new Dictionary<int, int>();
        readonly List<int> entrants = new List<int>();
        readonly List<int> eliminatedOrder = new List<int>();
        readonly List<int> nextEntrants = new List<int>();
        readonly List<int> playlist = new List<int>();
        GameObject homeWorld;
        Transform homeRobot;
        float phaseClock, cameraSnap;
        bool settled;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (!FindFirstObjectByType<MatchDirector>()) new GameObject("Tumble Circuit").AddComponent<MatchDirector>();
        }
        void Awake()
        {
            Instance = this; Application.targetFrameRate = 60;
            Profile = ProfileStore.Load();
            foreach (var camera in FindObjectsByType<Camera>(FindObjectsSortMode.None)) camera.gameObject.SetActive(false);
            foreach (var light in FindObjectsByType<Light>(FindObjectsSortMode.None)) light.gameObject.SetActive(false);
            Camera = new GameObject("Game Camera").AddComponent<Camera>(); Camera.tag = "MainCamera";
            Camera.gameObject.AddComponent<AudioListener>(); Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.backgroundColor = GameCatalog.Hex("88BCCB"); Camera.nearClipPlane = .15f; Camera.farClipPlane = 270; Camera.fieldOfView = 53;
            RenderSettings.fog = true; RenderSettings.fogColor = Camera.backgroundColor; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 85; RenderSettings.fogEndDistance = 220;
            RenderSettings.ambientLight = new Color(.68f, .78f, .87f); RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            var sun = new GameObject("Festival sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 1.65f; sun.color=new Color(1,.94f,.84f);
            sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(40, -35, 0);
            FestivalPresentation.Lighting(Camera,transform);
            Sound = gameObject.AddComponent<GameSound>(); Sound.Initialize(MusicVolume, EffectVolume);
            gameObject.AddComponent<PerformanceProbe>();
            Hud = gameObject.AddComponent<GameHud>(); Hud.Initialize(this);
            InitializeNetworkRace();
            // Match workers never need to construct the shop/lobby or open a guest session.
            if(!Application.isBatchMode||string.IsNullOrEmpty(Environment.GetEnvironmentVariable("TC_SERVER_MATCH")))GoHome();
            NetworkRace.StartConfiguredServer();
        }
        public void GoHome()
        {
            NetworkRace?.StopClient();ResetOnline();
            ClearWorld(); Phase = MatchPhase.Home; settled = false;
            OutcomeCourier = null; outcomeUntil = 0; Sound?.PlayTheme(MusicTheme.Lobby);
            homeWorld = new GameObject("Home showcase");
            FestivalPresentation.Showcase(homeWorld.transform);
            var modelRoot = new GameObject("Courier showcase").transform; modelRoot.SetParent(homeWorld.transform); modelRoot.position = new Vector3(2.3f, 0, 0); modelRoot.localScale = Vector3.one * 1.75f;
            homeRobot = WorldArt.Robot(modelRoot, GameCatalog.Paints[AppearancePaint],OutfitFor(LocalPlayerId));
            FestivalPresentation.ApplyMaterials(homeWorld.transform);
            modelRoot.rotation = Quaternion.Euler(0, 165, 0);
            LobbyStage.Ground(homeRobot);
            Hud.Home();
        }
        // The approved framing stays the rest pose; the orbit only ever deviates from it
        // once the player drags, and every context change puts it back.
        Vector3 showcaseSeat,showcaseFocus;bool showcaseFramed;
        // Every completed level gets its own short, camera-facing celebration, not just the
        // overall winner. Staging only ever begins once the outcome is already confirmed
        // and the courier is out of play, so authoritative play is never interrupted.
        public RunnerMotor OutcomeCourier { get; private set; }
        public bool OutcomeQualified { get; private set; }
        float outcomeUntil;
        // Where the camera settles while an eliminated courier's fall plays out; see StageOutcomeCamera.
        Vector3 outcomeSeat;
        public bool StagingOutcome => OutcomeCourier && Time.unscaledTime < outcomeUntil;
        const float OutcomeSeconds = 2.8f;
        static CourierEmote CelebrationFor(int round) =>
            (round % 3) == 0 ? CourierEmote.Cheer : (round % 3) == 1 ? CourierEmote.Hop : CourierEmote.Wave;
        public void StageOutcome(RunnerMotor runner, bool qualified)
        {
            if (!runner || !runner.IsLocalHuman) return;
            OutcomeCourier = runner; OutcomeQualified = qualified;
            outcomeUntil = Time.unscaledTime + OutcomeSeconds;
            Sound.Play(qualified ? SoundCue.Qualified : SoundCue.Eliminated);
            if (qualified) {
                runner.Visual?.GetComponent<CourierAnimation>()?.PlayEmote(CelebrationFor(RoundNumber));
                WorldFeedback.Show(FeedbackBurst.Confetti, runner.transform.position + Vector3.up * 2.4f, GameCatalog.Mint, 1.2f, true);
            }
            // An eliminated courier has already dropped out of sight. The camera keeps its
            // seat, lifted a touch and pulled back, so the fall settles in view rather than
            // the camera diving through the floor after them.
            if (!qualified && Camera) outcomeSeat = Camera.transform.position + Vector3.up * .9f - Camera.transform.forward * 1.4f;
            Hud?.ShowOutcome(qualified);
        }
        // Gentle: the camera eases round to the front so the celebration reads, then hands
        // back to the ordinary follow or spectator camera when the moment is over.
        void StageOutcomeCamera()
        {
            var courier = OutcomeCourier.transform;
            Vector3 focus = courier.position + Vector3.up * .85f;
            Vector3 seat = focus + courier.forward * 4.2f + Vector3.up * 1.15f;
            float blend = Profile.reducedMotion ? 1 : 1 - Mathf.Exp(-Time.deltaTime * 3.4f);
            if (!OutcomeQualified) {
                // Look toward where they went, never straight down into the void.
                focus.y = Mathf.Max(focus.y, Camera.transform.position.y - 6f);
                seat = outcomeSeat; blend = Profile.reducedMotion ? 1 : 1 - Mathf.Exp(-Time.deltaTime * 1.6f);
            }
            Camera.transform.position = Vector3.Lerp(Camera.transform.position, seat, blend);
            Camera.transform.rotation = Quaternion.Slerp(Camera.transform.rotation,
                Quaternion.LookRotation(focus - Camera.transform.position), blend);
            if (OutcomeQualified) {
                // Turn to face the camera so the authored clip plays to the player.
                var toCamera = Camera.transform.position - courier.position; toCamera.y = 0;
                if (toCamera.sqrMagnitude > .01f)
                    courier.rotation = Quaternion.Slerp(courier.rotation, Quaternion.LookRotation(toCamera), blend);
            }
        }
        const float ShowcaseRestPitch = 6;
        public CameraOrbit Showcase { get; } = new CameraOrbit(165, ShowcaseRestPitch, 1, .86f, 1.18f);
        public void FrameShowcase(bool centered)
        {
            if(Phase!=MatchPhase.Home)return;
            if(centered)FaceShowcase(false);
            showcaseSeat=centered?new Vector3(2.3f,2.6f,-7.8f):new Vector3(-2.4f,3.8f,-10.5f);
            showcaseFocus=new Vector3(centered?2.3f:-2.4f,centered?1.5f:1.25f,0);
            Camera.fieldOfView=centered?45:48;showcaseFramed=true;
            Showcase.Reset();ApplyShowcase();
        }
        void ApplyShowcase()
        {
            if(Phase!=MatchPhase.Home||!homeRobot||!showcaseFramed)return;
            // A preview is a turntable, not an orbiting camera: the surface under the finger has
            // to travel with it. Applying Yaw straight to the subject spun it the opposite way,
            // so mirror the drag about the authored rest heading. At rest this is exactly the
            // authored framing, so an untouched preview is unchanged.
            homeRobot.parent.localRotation=Quaternion.Euler(0,Showcase.Mirrored,0);
            // Limited vertical travel and a bounded dolly: the courier is never viewed from
            // under the stage, and the authored framing is the rest pose of both.
            var arm=showcaseSeat-showcaseFocus;
            float lift=Mathf.Clamp((Showcase.Pitch-ShowcaseRestPitch)*.055f,-1.15f,1.6f);
            Camera.transform.position=showcaseFocus+(arm+Vector3.up*lift)*Showcase.Distance;
            Camera.transform.LookAt(showcaseFocus);
        }
        public void PreviewCosmetic(TumbleCircuit.Services.CosmeticItem item)
        {
            if(Phase!=MatchPhase.Home||!homeRobot)return;
            var outfit=OutfitFor(LocalPlayerId)??new TumbleCircuit.Services.EquippedSlots();
            Color paint=GameCatalog.Paints[AppearancePaint];
            if(item.slot=="paint"){int index=Array.IndexOf(GameCatalog.PaintIds,item.id);if(index>=0)paint=GameCatalog.Paints[index];}
            else if(item.slot=="body")outfit.body=item.id;else if(item.slot=="head")outfit.head=item.id;else if(item.slot=="back")outfit.back=item.id;
            var root=homeRobot.parent;Destroy(homeRobot.gameObject);homeRobot=WorldArt.Robot(root,paint,outfit);LobbyStage.Ground(homeRobot);
        }
        public void FaceShowcase(bool rear){if(homeRobot)homeRobot.parent.localRotation=Quaternion.Euler(0,rear?-15:165,0);Showcase.Recenter();}
        public void TurnShowcase(float degrees){if(homeRobot)homeRobot.parent.Rotate(0,degrees,0);}
        public void RefreshPaint()
        {
            if (Phase != MatchPhase.Home) return;
            if (homeRobot)
            {
                var root = homeRobot.parent; Destroy(homeRobot.gameObject);
                homeRobot = WorldArt.Robot(root, GameCatalog.Paints[AppearancePaint],OutfitFor(LocalPlayerId));
                LobbyStage.Ground(homeRobot);
            }
            ProfileStore.Save(Profile);
        }
        public void StartMatch(PlayMode mode, int courseIndex = 0, int bots = 15, int rounds = 3)
        {
            NetworkRace?.StopClient();ResetOnline();
            if(courseIndex==8){mode=PlayMode.Teams;bots=7;rounds=1;}
            Mode = mode; RoundNumber = 0; RoundCount = mode == PlayMode.Practice || mode == PlayMode.Endless ? 1 : Mathf.Clamp(rounds, 1, 3);
            if(IsTeamMatch)bots=Mathf.Max(3,bots);
            entrants.Clear(); Scores.Clear(); playlist.Clear(); settled = false; Winner = -1;
            if(IsTeamMatch)for(int round=0;round<RoundCount;round++)playlist.Add(SupportsTeams(courseIndex)?courseIndex:4);
            else if(IsEndless)playlist.Add(4);
            else {
                playlist.Add(Mathf.Clamp(courseIndex,0,GameCatalog.Courses.Length-1));
                if(RoundCount>1)playlist.Add(courseIndex==1?2:1);
                if(RoundCount>2)playlist.Add(courseIndex%2==0?3:4);
            }
            string rule=mode==PlayMode.Knockout?"knockout":"all_rounds";
            int count=Mathf.Clamp(bots+1,1,GameCatalog.PlaylistCapacity(rule,playlist));
            for(int id=0;id<count;id++){entrants.Add(id);Scores[id]=0;}
            if(IsTeamMatch)AssignTeams(count);
            StartRound();
        }
        public void ReplayLocalMatch()
        {
            if(IsOnline||playlist.Count==0)return;
            StartMatch(Mode,playlist[0],Mathf.Max(0,Scores.Count-1),RoundCount);
        }
        void StartRound()
        {
            ClearWorld(); eliminatedOrder.Clear(); nextEntrants.Clear();
            RoundNumber++; Elapsed = 0; Countdown = RoundIntroLength; Phase = MatchPhase.Countdown;
            // Each round is a new context, so the view starts centred on the new course.
            Orbit.Reset();
            Course = CourseFactory.Build(this, playlist[Mathf.Min(RoundNumber - 1, playlist.Count - 1)],entrants.Count);
            OutcomeCourier = null; outcomeUntil = 0;
            Sound?.PlayTheme(Course.Kind == CourseKind.Race ? MusicTheme.Race : MusicTheme.Survival);
            int cap = Mode == PlayMode.GrandPrix || Mode == PlayMode.Practice ? entrants.Count : RoundNumber == RoundCount ? 1 : GameCatalog.QualifierCapacity(entrants.Count,playlist[RoundNumber]);
            if (Course.Kind == CourseKind.Survival && Mode != PlayMode.Knockout) cap = 1;
            if(IsTeamMatch)cap=entrants.Count;
            Standings = new RoundStandings(entrants, cap);StartTeamRound();
            for (int i = 0; i < entrants.Count; i++)
            {
                Vector3 spawn;
                if(IsBattle)spawn=Course.Battle.Spawn(entrants[i]);
                else if(Course.Petal)spawn=Course.Petal.Spawn(i);
                else if (Course.Kind == CourseKind.Race) spawn = new Vector3((i % 6 - 2.5f) * 1.5f, .15f, 1 - i / 6 * 1.65f);
                else if(Course.BlockDash)spawn=new Vector3((i%8-3.5f)*1.7f,.2f,-1-i/8*1.6f);
                else
                {
                    float angle = i * Mathf.PI * 2 / entrants.Count;
                    spawn = new Vector3(Mathf.Sin(angle) * (3 + i % 3), .2f, Mathf.Cos(angle) * (3 + i % 3));
                }
                int id = entrants[i]; var go = new GameObject(id == 0 ? "Player Courier" : "Bot Courier " + id);
                var motor = go.AddComponent<RunnerMotor>(); motor.Initialize(this, id, IsBotSlot(id), SlotPaint(id), spawn); Runners.Add(motor);AddTeamMarker(motor);
                if(IsOnline){reachedRound[id]=RoundNumber;if(forfeited.Contains(id)){motor.Eliminated=true;Standings.Eliminate(id);}}
            }
            CameraTarget = Player ? Player : Runners.FirstOrDefault(); cameraSnap = 1;
            Camera.fieldOfView = 56; Hud.Race();
        }
        void Update()
        {
            if (Phase == MatchPhase.Home)
            {
                return;
            }
            if (Phase==MatchPhase.Playing) ReadLocalInput();
            if(!HasSimulationAuthority&&Phase==MatchPhase.Playing)Elapsed=lastSnapshotElapsed+Mathf.Min(.1f,Time.unscaledTime-lastSnapshotTime);
        }
        void ReadLocalInput()
        {
                if(Keyboard.current?.escapeKey.wasPressedThisFrame==true)Hud.Pause();
                if(Hud.MatchMenuOpen){if(Player)Player.ClearCommand();return;}
                if (Player && Player.Active)
                {
                    RunnerCommand cmd = Hud.ReadInput();
                    var keyboard = Keyboard.current; var pad = Gamepad.current;
                    if (keyboard != null)
                    {
                        cmd.Move += new Vector2((keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1 : 0), (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1 : 0));
                        cmd.Jump |= keyboard.spaceKey.wasPressedThisFrame; cmd.Dash |= keyboard.leftShiftKey.wasPressedThisFrame;
                        if (keyboard.eKey.wasPressedThisFrame) Hud.ToggleEmotes();
                    }
                    if (pad != null) { cmd.Move += pad.leftStick.ReadValue(); cmd.Jump |= pad.buttonSouth.wasPressedThisFrame; cmd.Dash |= pad.buttonWest.wasPressedThisFrame; }
                    ReadLookInput(pad);
                    // Steering follows the eye. The rotation is applied to the command
                    // before it is sent, so the authority still receives one plain move
                    // vector and no speed or physics rule changes.
                    if (cmd.Move.sqrMagnitude > 0) {
                        var steered = Quaternion.Euler(0, Orbit.Yaw, 0) * new Vector3(cmd.Move.x, 0, cmd.Move.y);
                        cmd.Move = new Vector2(steered.x, steered.z);
                    }
                    Player.SetCommand(cmd);
                }
        }
        // Desktop and controller share the touch surface's orbit state. The mouse takes a
        // reserved pointer id so it cannot be stolen by, or steal from, a live touch.
        const int MousePointer = -100;
        void ReadLookInput(Gamepad pad)
        {
            var mouse = Mouse.current;
            if (mouse != null) {
                if (mouse.rightButton.wasPressedThisFrame) Orbit.Claim(MousePointer);
                if (mouse.rightButton.isPressed) Orbit.Drag(MousePointer, mouse.delta.ReadValue());
                if (mouse.rightButton.wasReleasedThisFrame) Orbit.Release(MousePointer);
                float wheel = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(wheel) > .01f) Orbit.Zoom(Mathf.Sign(wheel));
            }
            if (pad != null) Orbit.Look(pad.rightStick.ReadValue(), Time.unscaledDeltaTime);
        }
        // Counted rather than LINQ so the hot path allocates nothing, but evaluated where
        // it is used: eliminations happen inside this tick's Simulate, and a count taken
        // before that is stale by a tick and can miss the round's own finish.
        int ActiveRunnerCount()
        {
            int active=0;
            for(int i=0;i<Runners.Count;i++)if(Runners[i].Active)active++;
            return active;
        }
        void FixedUpdate()
        {
            if (!HasSimulationAuthority || (IsOnline && NetworkRace.WaitingForPlayers)) return;
            float dt=Time.fixedDeltaTime;
            if (Phase==MatchPhase.Countdown)
            {
                float before=Countdown;Countdown-=dt;
                // One tick per whole second over the final three, then the GO cue.
                if(Countdown>0&&Countdown<3&&Mathf.FloorToInt(before)!=Mathf.FloorToInt(Countdown))Sound?.Play(SoundCue.Countdown);
                if(Countdown<=0) { Phase=MatchPhase.Playing;Sound.Play(SoundCue.Go); }
            }
            else if(Phase==MatchPhase.Playing)
            {
                Elapsed+=dt;
                if(IsEndless)for(int i=0;i<Runners.Count;i++)if(Runners[i].Active)Scores[Runners[i].Id]=Mathf.RoundToInt(Elapsed*100);
                foreach(var hazard in Course.Hazards)hazard.ApplyMotion(Elapsed);
                if(Course.BlockDash)Course.BlockDash.Advance(Elapsed,true);
                if(IsBattle)Course.Battle.AdvanceWaves(Elapsed,true);
                if(Course.Rush)Course.Rush.Advance(Elapsed,true);
                if(Course.Petal)Course.Petal.Advance(Elapsed);
                Physics.SyncTransforms();
                foreach(var runner in Runners) runner.Simulate(dt);
                if(Course.Collection)Course.Collection.Tick();
                if(Course.Prism)Course.Prism.Advance(Elapsed,true);
                if (Course.Kind == CourseKind.Survival)
                {
                    float size = (Course.BlockDash||IsBattle||Course.Prism||Course.Petal)?1:SurvivalArenaScale(Elapsed);
                    Course.Arena.localScale = new Vector3(size, 1, size); Course.ArenaRadius = Course.Petal?10:Course.Prism?9:(Course.BlockDash||IsBattle)?8:9 * size;
                    if(IsTeamMatch)TickTeams();
                    else if (!IsEndless && ActiveRunnerCount() <= (Mode == PlayMode.Knockout ? Standings.Capacity : 1) && Runners.Count > 1) FinishSurvival();
                }
                if (Phase == MatchPhase.Playing && TimeLeft <= 0) TimeoutRound();
                if(IsTeamRace&&Phase==MatchPhase.Playing&&TeamRaceDecided())FinishTeamRace();
                if(Phase==MatchPhase.Playing&&ActiveRunnerCount()==0){if(IsEndless)FinishEndless();else if(IsTeamRace)FinishTeamRace();else if(IsOnline)EndRound();}
                if (!CameraTarget || !CameraTarget.Active) CameraTarget = AutoSpectatorTarget();
            }
            else if (Phase == MatchPhase.RoundResults) {phaseClock += dt;if(IsOnline&&phaseClock>=4)NextRound();}
        }
        void LateUpdate()
        {
            if (Phase == MatchPhase.Home) { ApplyShowcase(); return; }
            if (StagingOutcome) { StageOutcomeCamera(); return; }
            if (!CameraTarget) return;
            if(UpdateCoursePreview())return;
            if(Course.Petal) {
                int tier=Course.Petal.UpdateView(CameraTarget.transform.position);
                var center=Vector3.up*((PetalPlunge.Layers-1-tier)*PetalPlunge.LayerGap);
                center.x=CameraTarget.transform.position.x;center.z=CameraTarget.transform.position.z;
                // Keep nearby landing choices legible at every crowd size. Follow the
                // floor plane rather than each hop, then glide down with a tier change.
                Camera.transform.position=Vector3.Lerp(Camera.transform.position,center+new Vector3(0,14,-18),cameraSnap>0||Profile.reducedMotion?1:1-Mathf.Exp(-Time.deltaTime*7));
                Camera.transform.LookAt(center+Vector3.forward*1.5f);cameraSnap=0;return;
            }
            if(IsBattle) {
                int side=TeamOf(CameraTarget.Id);var origin=BloomBattle.Origin(side);
                Camera.transform.position=Vector3.Lerp(Camera.transform.position,origin+new Vector3(0,17,-22),cameraSnap>0?1:1-Mathf.Exp(-Time.deltaTime*7));
                Camera.transform.LookAt(origin+new Vector3(0,0,1));cameraSnap=0;return;
            }
            if(Course.Kind==CourseKind.Survival||IsCollection) {
                var arena=new Vector3(0,0,1);
                // The arena was framed from far enough out that its edges only filled the middle
                // third of the screen. Pulling the whole seat in by a third reads much closer on
                // Orbital Sweep while every edge of the full-size floor stays comfortably inside
                // the frame, which is what the spectator framing test checks.
                const float ArenaPullIn=.65f;
                var seat=arena+Orbit.Offset(new Vector3(0,16,-21)*ArenaPullIn)+Vector3.up*(16*ArenaPullIn);
                Camera.transform.position=Vector3.Lerp(Camera.transform.position,seat,cameraSnap>0?1:1-Mathf.Exp(-Time.deltaTime*7));
                Camera.transform.LookAt(arena);cameraSnap=0;return;
            }
            Vector3 target = CameraTarget.transform.position + Vector3.up * .8f;
            // Races sit close behind the courier: about a third nearer than the old chase seat
            // and slightly flatter, so the courier reads large while the next obstacle and its
            // landing still clear the top of the frame. Survival never reaches here — it returns
            // above — so this is the race seat only.
            Vector3 rest = new Vector3(0, 4.45f, -7.05f);
            // An untouched orbit reproduces the authored chase offset exactly.
            Vector3 offset = Orbit.Adjusted ? Orbit.Offset(rest) : rest;
            float smoothing = cameraSnap > 0 || Profile.reducedMotion ? 1 : 1 - Mathf.Exp(-Time.deltaTime * 7);
            Vector3 desired = target + offset;
            float distance = offset.magnitude;
            foreach (var hit in Physics.SphereCastAll(target, .28f, offset.normalized, distance, ~0, QueryTriggerInteraction.Ignore))
                if (!hit.collider.GetComponentInParent<RunnerMotor>() && hit.distance > .05f)
                    distance = Mathf.Min(distance, Mathf.Max(.65f, hit.distance - .35f));
            desired = target + offset.normalized * distance;
            // Move inward immediately to avoid briefly interpolating through the occluder.
            if ((Camera.transform.position - target).sqrMagnitude > distance * distance) smoothing = 1;
            Camera.transform.position = Vector3.Lerp(Camera.transform.position, desired, smoothing);
            Camera.transform.LookAt(Orbit.Adjusted ? target : target + Vector3.forward * 3); cameraSnap = 0;
        }
        public void TryFinish(RunnerMotor runner)
        {
            if (!HasSimulationAuthority || Course.Kind!=CourseKind.Race || Phase != MatchPhase.Playing || runner.Checkpoint != Course.Checkpoints.Count || !Standings.Qualify(runner.Id)) return;
            runner.Qualified = true; nextEntrants.Add(runner.Id);
            runner.GetComponent<CharacterController>().enabled = false;
            Scores[runner.Id] += Mathf.Max(1, entrants.Count - Standings.FinishOrder.Count + 1) * 10;
            if (runner.IsLocalHuman)
            {
                StageOutcome(runner, true);
            }
            if (Standings.FinishOrder.Count >= Standings.Capacity) {if(IsTeamRace)FinishTeamRace();else EndRound();}
        }
        public void Fall(RunnerMotor runner,float eliminationTime=float.NaN)
        {
            if (!HasSimulationAuthority || !runner.Active) return;
            if ((Course.Kind == CourseKind.Race&&!IsTeamRace)||IsCollection)
            {
                if(IsCollection)Course.Collection.PenalizeFall(runner.Id);
                runner.Teleport(runner.RespawnPoint);
                if (runner.IsLocalHuman) Hud.Toast(IsCollection?"BACK IN THE GARDEN · −2 BLOOMS":"BACK ON ROUTE · Keep going");
            }
            else
            {
                if (!Standings.Eliminate(runner.Id)) return;
                runner.EliminationTime=Online.RaceInputGate.Finite(eliminationTime)?Mathf.Clamp(eliminationTime,Elapsed-Time.fixedDeltaTime,Elapsed):Elapsed;
                runner.Eliminated = true; eliminatedOrder.Add(runner.Id);Teams?.RecordElimination(runner.Id);Course.Battle?.RecordElimination(runner.Id);
                if (runner.IsLocalHuman) {
                    StageOutcome(runner, false);
                    if(IsEndless&&!IsOnline){Profile.endlessBestTicks=Mathf.Max(Profile.endlessBestTicks,SurvivalTicks(runner.Id));ProfileStore.Save(Profile);}
                }
            }
        }
        public static string SurvivalTime(int ticks) {
            int seconds=Mathf.Max(0,ticks)/100;return (seconds/60).ToString("00")+":"+(seconds%60).ToString("00")+"."+(Mathf.Max(0,ticks)%100).ToString("00");
        }
        public int SurvivalTicks(int id)=>Scores.TryGetValue(id,out int ticks)?ticks:0;
        public int[] EndlessOrder()=>Scores.Keys.OrderBy(id=>forfeited.Contains(id)).ThenByDescending(id=>Scores[id]).ThenBy(id=>id).ToArray();
        void FinishEndless() {
            nextEntrants.Clear();int winner=EndlessOrder().Where(id=>!forfeited.Contains(id)&&eliminatedOrder.Contains(id)).DefaultIfEmpty(-1).First();
            if(winner>=0)nextEntrants.Add(winner);
            EndRound();
        }
        void FinishSurvival()
        {
            if(!Runners.Any(r=>r.Active)&&Runners.Count>1) {
                // Last falls can share a physics tick. Resolve their measured crossing
                // times, rather than producing no winner or favoring simulation order.
                var last=Runners.Where(r=>r.Eliminated&&Online.RaceInputGate.Finite(r.EliminationTime)&&!forfeited.Contains(r.Id))
                    .OrderByDescending(r=>r.EliminationTime).ThenBy(r=>r.Id).FirstOrDefault();
                if(last&&Standings.Revive(last.Id)&&Standings.Qualify(last.Id)) {
                    last.Qualified=true;last.Eliminated=false;nextEntrants.Add(last.Id);Scores[last.Id]+=100;eliminatedOrder.Remove(last.Id);
                }
            }
            foreach (var runner in Runners.Where(r => r.Active).OrderBy(r=>Course.Petal?PetalPlunge.LayerAt(r.transform.position.y):0).ThenBy(r => Course.Petal?new Vector2(r.transform.position.x,r.transform.position.z).sqrMagnitude:r.transform.position.sqrMagnitude).ThenBy(r => r.Id))
            {
                if (Standings.Qualify(runner.Id)) { runner.Qualified = true; nextEntrants.Add(runner.Id); Scores[runner.Id] += 100; }
            }
            foreach (int id in eliminatedOrder) Scores[id] += eliminatedOrder.IndexOf(id) * 5;
            EndRound();
        }
        void TimeoutRound()
        {
            if(IsCollection){FinishCollection();return;}
            if(IsTeamRace){FinishTeamRace();return;}
            if(IsTeamMatch){FinishTeamRound(RoundNumber==RoundCount?1:Mathf.Max(1,Runners.Select(r=>TeamOf(r.Id)).Distinct().Count()/2));return;}
            if (Course.Kind == CourseKind.Survival) { FinishSurvival(); return; }
            // A timeout never qualifies somebody who skipped the ordered finish gates.
            EndRound();
        }
        void EndRound()
        {
            if (Phase != MatchPhase.Playing) return;
            Phase = MatchPhase.RoundResults; phaseClock = 0;
            foreach (var r in Runners)
                if (!r.Qualified) { r.Eliminated = true; Standings.Eliminate(r.Id); }
            if (RoundNumber == RoundCount || ((Mode == PlayMode.Knockout && nextEntrants.Count <= 1)||(IsTeamMatch&&nextEntrants.Select(TeamOf).Distinct().Count()<=1))) { FinishMatch(); return; }
            Hud.RoundResults();
        }
        public void NextRound()
        {
            if (!HasSimulationAuthority || Phase != MatchPhase.RoundResults) return;
            if (Mode == PlayMode.Knockout||IsTeamMatch) { entrants.Clear(); entrants.AddRange(nextEntrants); }
            if (entrants.Count == 0) { FinishMatch(); return; }
            StartRound();
        }
        void FinishMatch()
        {
            Phase = MatchPhase.Podium;
            bool saveFailed=false;
            Winner = Mode == PlayMode.GrandPrix ? Scores.Where(x=>!IsOnline||!forfeited.Contains(x.Key)).OrderByDescending(x => x.Value).ThenBy(x => x.Key).Select(x=>x.Key).DefaultIfEmpty(-1).First() : nextEntrants.Count > 0 ? nextEntrants[0] : -1;
            if (!settled)
            {
                // Local simulations never mint the online wallet. Trusted game servers settle online results through the backend.
                settled = true; LastBolts = 0; LastXP = 0;
                if(IsEndless&&!IsOnline)Profile.endlessBestTicks=Mathf.Max(Profile.endlessBestTicks,SurvivalTicks(LocalPlayerId));
                if (!IsOnline && !ProfileStore.Save(Profile)) saveFailed=true;
            }
            Sound.Play(Winner == 0 ? SoundCue.Win : SoundCue.Finish); Hud.Podium();
            if(saveFailed)Hud.Toast("Storage is full. Progress is not saved.",8);
        }
        public string NameOf(int id) => IsOnline&&id>=0&&id<onlineAllocation.players.Length ? onlineAllocation.players[id].name : id == LocalPlayerId ? (Hud?.OnlineService?.Profile?.name ?? Profile.playerName) : Runners.FirstOrDefault(r => r.Id == id)?.DisplayName ?? "Courier " + id;
        public void CycleSpectator()
        {
            var active = Runners.Where(r => r.Active).ToList(); if (active.Count == 0) return;
            int index = active.IndexOf(CameraTarget); CameraTarget = active[(index + 1) % active.Count]; cameraSnap = 1;
        }
        void ClearWorld()
        {
            foreach (var r in Runners) if (r) { r.gameObject.SetActive(false); Destroy(r.gameObject); }
            Runners.Clear();
            if (Course?.Root) { Course.Root.SetActive(false); Destroy(Course.Root); }
            if (homeWorld) { homeWorld.SetActive(false); Destroy(homeWorld); }
            Course = null; Teams=null;CameraTarget = null;
        }
        void OnApplicationPause(bool pause) {
            Hud?.ResetInput();
            if (pause && Profile != null && !(NetworkRace?.IsServer??false)) ProfileStore.Save(Profile);
            if (!pause) Hud?.ResumeServices();
        }
        void OnApplicationFocus(bool focused) { Hud?.ResetInput(); if (focused) Hud?.ResumeServices(); }
        void OnApplicationQuit() { if (Profile != null && !(NetworkRace?.IsServer??false)) ProfileStore.Save(Profile); }
    }
}
