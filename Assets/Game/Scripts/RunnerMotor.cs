using UnityEngine;

namespace TumbleCircuit
{
    public struct RunnerCommand
    {
        public Vector2 Move;
        public bool Jump, Dash;
    }

    [RequireComponent(typeof(CharacterController))]
    public sealed class RunnerMotor : MonoBehaviour
    {
        public int Id;
        public string DisplayName;
        public bool IsBot;
        bool qualified, eliminated, restoringReplica, arenaVisible=true;
        public bool Qualified { get=>qualified; set { qualified=value; RefreshParticipation(); } }
        public bool Eliminated {
            get=>eliminated;
            set {
                bool departing=value&&!eliminated&&Visual&&!restoringReplica&&match&&match.Phase==MatchPhase.Playing;
                eliminated=value;
                if(departing)RunnerDepartureEffect.Show(transform.position,match.Course.Root.transform);
                RefreshParticipation();
            }
        }
        public int Checkpoint;
        public float Furthest;
        public Transform Visual;
        public Transform TeamMarker;
        public Vector3 RespawnPoint;
        public Vector3 Velocity { get; private set; }
        public float DashCooldown { get; private set; }
        public float Stun { get; private set; }
        internal float EliminationTime=float.NegativeInfinity;
        public bool Grounded => replica ? replicaGrounded : controller && controller.isGrounded;
        public bool IsLocalHuman => !IsBot && match && Id==match.LocalPlayerId;
        public bool IsBreaking => Stun<=0&&(diveTime>0||dashBurst>0);
        public bool IsDiving=>replica?replicaDiving:diveTime>0;
        // Tuned together: distance carried by a dive is roughly DiveBoost^2 / (2*DiveDecay).
        public const float DiveBoost = 9.5f, DiveDecay = 14f;
        float dashBurst;
        public bool Active => !Qualified && !Eliminated;
        public float Progress => transform.position.z;
        CharacterController controller;
        MatchDirector match;
        BotBrain brain;
        internal BotBrain OpponentBrain=>brain;
        RunnerCommand command;
        Vector3 knockback;
        float vertical, groundedTime, jumpBuffer, diveTime, hitCooldown, botJumpTime, airTime;
        Vector3 glide;
        float grip = 1;
        bool hasDived;
        // Ordinary ground answers the stick immediately; ice keeps the last grip sample
        // through a jump so a slide carries over the hop instead of stopping in the air.
        public float Grip => grip;
        bool replica,replicaGrounded,replicaDiving;Vector3 replicaPosition;Quaternion replicaRotation;

        public void Initialize(MatchDirector game, int id, bool bot, Color paint, Vector3 spawn)
        {
            match = game; Id = id; IsBot = bot; DisplayName = bot ? BotName(id) : game.NameOf(id);
            controller = GetComponent<CharacterController>(); controller.height = 1.75f; controller.radius = .36f;
            controller.center = new Vector3(0, .89f, 0); controller.stepOffset = .28f; controller.skinWidth = .035f; controller.slopeLimit = 48;
            transform.position = spawn; RespawnPoint = spawn;
            Visual = WorldArt.Robot(transform, paint, game.OutfitFor(id));
            if(bot)brain=new BotBrain(game,this);
            RefreshParticipation();
        }
        void RefreshParticipation()
        {
            // Departed runners keep their replicated state, but no body can block survivors.
            if(controller)controller.enabled=!replica&&Active;
            if(Visual)Visual.gameObject.SetActive(!Eliminated&&arenaVisible);
            if(TeamMarker)TeamMarker.gameObject.SetActive(!Eliminated&&arenaVisible);
            if(!Active){command=default;Velocity=Vector3.zero;}
        }
        public void SetArenaVisible(bool visible){if(arenaVisible==visible)return;arenaVisible=visible;RefreshParticipation();}
        static readonly string[] BotStems = { "Noodle", "Zippy", "Rivet", "Pixel", "Boop", "Mochi", "Sprocket", "Pebble",
            "Comet", "Waffle", "Orbit", "Pogo", "Toast", "Biscuit", "Copper", "Bleep" };
        static readonly string[] BotTails = { "bop", "zoom", "pip", "roll", "dash", "wisp", "jam", "hop", "puff", "byte", "snap", "fizz", "dot" };
        // Derived from the slot id alone, with no randomness: the authority and every replica
        // build the same handle locally, so a name never has to travel in the snapshot. The two
        // list lengths are coprime and the tail advances seven at a time, so a full 32-courier
        // field gets 32 different names instead of the old 16-name list repeating twice.
        static string BotName(int id)
        {
            int stem = ((id - 1) % BotStems.Length + BotStems.Length) % BotStems.Length;
            int tail = ((id * 7) % BotTails.Length + BotTails.Length) % BotTails.Length;
            return BotStems[stem] + BotTails[tail];
        }
        public void SetCommand(RunnerCommand input) {
            if(float.IsNaN(input.Move.x)||float.IsNaN(input.Move.y)||float.IsInfinity(input.Move.x)||float.IsInfinity(input.Move.y)) input.Move=Vector2.zero;
            command.Move=Vector2.ClampMagnitude(input.Move,1); command.Jump|=input.Jump; command.Dash|=input.Dash;
        }
        public RunnerCommand TakeCommand() { var input=command;command.Jump=command.Dash=false;return input; }
        public void ClearCommand() { command=default; jumpBuffer=0; }
        void Update()
        {
            if(!match) return;
            if(replica) {float blend=1-Mathf.Exp(-Time.unscaledDeltaTime*22);transform.position=Vector3.Lerp(transform.position,replicaPosition,blend);transform.rotation=Quaternion.Slerp(transform.rotation,replicaRotation,blend);}
        }
        public void Simulate(float dt)
        {
            if (!match || !match.HasSimulationAuthority || controller==null || !controller.enabled || match.Phase!=MatchPhase.Playing || !Active) return;
            dt=Mathf.Clamp(dt,0,.05f);
            var inputCommand=IsBot ? (brain??(brain=new BotBrain(match,this))).Command() : TakeCommand();
            dashBurst=Mathf.Max(0,dashBurst-dt);
            DashCooldown = Mathf.Max(0, DashCooldown - dt); Stun = Mathf.Max(0, Stun - dt); hitCooldown -= dt;
            if (Grounded && vertical <= 0) {
                groundedTime = .12f; vertical = -3; airTime = 0;
                if (hasDived) { diveTime = 0; knockback *= .4f; }
                hasDived = false;
            }
            else { groundedTime -= dt; airTime += dt; }
            jumpBuffer -= dt;
            if (inputCommand.Jump)
            {
                if (groundedTime > 0) jumpBuffer = .14f;
                else if (hasDived && vertical < 0) jumpBuffer = .14f;
                else if (!hasDived && airTime >= .12f && Stun <= 0)
                {
                    // The dive, not the jump, was the excessive horizontal travel: a running
                    // jump carries ~6.4 units, and the old dive added ~5.3 more on top. The
                    // widest gap any course actually asks for is ~5.5 (course 2, z 118->131),
                    // so the plain arc is deliberately untouched and only the boost is cut,
                    // to about 3.2 units. Gap feasibility is therefore unchanged by design.
                    hasDived = true; diveTime = .52f; vertical = Mathf.Max(vertical, 2.3f);
                    knockback = transform.forward * DiveBoost;
                    if (IsLocalHuman) match.Sound.Play(SoundCue.Dive);
                }
            }
            if (jumpBuffer > 0 && groundedTime > 0 && Stun <= 0)
            {
                vertical = 10.1f; groundedTime = 0; jumpBuffer = 0; airTime = 0;
                if (IsLocalHuman) { match.Profile.jumps++; match.Sound.Play(SoundCue.Jump); }
            }
            if (match.AbilitiesEnabled && inputCommand.Dash && DashCooldown <= 0 && Stun <= 0)
            {
                dashBurst=.3f; DashCooldown = 6; knockback = transform.forward * 17; vertical = Mathf.Max(vertical, 2);
                if (IsLocalHuman) match.Sound.Play(SoundCue.Dive);
            }
            Vector2 input = Vector2.ClampMagnitude(inputCommand.Move, 1);
            Vector3 direction = new Vector3(input.x, 0, input.y);
            if (direction.sqrMagnitude > .01f && Stun <= 0 && diveTime <= 0)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), dt * 15);
            float speed = IsBot ? 8.0f + (Id % 5) * .15f : 8.6f;
            if (Grounded && match.Course != null) grip = match.Course.GroundGrip(transform.position);
            Vector3 desired = direction * speed * (Stun > 0 ? .18f : 1);
            // Full grip must stay bit-identical: every other course was tuned against an
            // instant response, so only a slippery surface takes the momentum path.
            glide = grip >= 1 ? desired : Vector3.Lerp(glide, desired, 1 - Mathf.Exp(-dt * 26 * grip));
            Vector3 move = glide;
            knockback = Vector3.MoveTowards(knockback, Vector3.zero, dt * (diveTime > 0 ? DiveDecay : 23));
            vertical -= 27 * dt;
            Velocity = move + knockback + Vector3.up * vertical;
            float previousY=transform.position.y;
            CollisionFlags flags = controller.Move(Velocity * dt);
            if ((flags & CollisionFlags.Above) != 0 && vertical > 0) vertical = 0;
            diveTime -= dt; Furthest = Mathf.Max(Furthest, Progress);
            if (transform.position.y < -8) {
                float crossing=Mathf.Clamp01((previousY+8)/Mathf.Max(.00001f,previousY-transform.position.y));
                match.Fall(this,match.Elapsed-dt+crossing*dt);
            }
        }
        public RunnerCommand RouteAssistCommand()
        {
            var result = new RunnerCommand();
            var pos = transform.position;
            if(match.Course.Petal)return match.Course.Petal.Assist(this);
            if(match.Course.Prism)return match.Course.Prism.Assist(this);
            if(match.IsBattle)return match.Course.Battle.Assist(this);
            if(match.Course.Collection)return match.Course.Collection.Assist(this);
            if(match.Course.BlockDash)return match.Course.BlockDash.Assist(this);
            if (match.Course.Kind == CourseKind.Race)
            {
                float lane = Mathf.Sin(Id * 2.73f + pos.z * .032f) * match.Course.SafeWidth * .65f;
                if (match.Course.Index == 5) lane = 0;
                result.Move = new Vector2(Mathf.Clamp((lane - pos.x) * 1.2f, -1, 1), 1).normalized;
                bool gap = !Physics.Raycast(pos + Vector3.up * .7f + Vector3.forward * 2, Vector3.down, 2f, ~0, QueryTriggerInteraction.Ignore);
                bool obstacle = Physics.SphereCast(pos + Vector3.up * .55f, .25f, Vector3.forward, out var hit, 1.8f, ~0, QueryTriggerInteraction.Ignore) && hit.collider.GetComponentInParent<CourseHazard>() != null;
                if (Grounded && match.Elapsed > botJumpTime && (gap || obstacle)) { result.Jump = true; botJumpTime = match.Elapsed + .8f; }
                result.Dash = pos.z > 15 && DashCooldown <= 0 && !gap && Random.value < .005f;
            }
            else
            {
                float radius = Mathf.Min(match.Course.ArenaRadius - 1.8f, 3.1f + Id % 4);
                float angle = match.Elapsed * (.22f + Id % 3 * .03f) + Id * 2.4f;
                Vector3 target = new Vector3(Mathf.Sin(angle) * radius, 0, Mathf.Cos(angle) * radius);
                var delta = target - pos; result.Move = new Vector2(delta.x, delta.z).normalized;
                if (Grounded && match.Elapsed > botJumpTime)
                {
                    result.Jump = true; botJumpTime = match.Elapsed + 1.2f + (Id % 5) * .13f;
                }
            }
            return result;
        }
        public void SetReplica(bool value) {replica=value;RefreshParticipation();replicaPosition=transform.position;replicaRotation=transform.rotation;}
        public void ApplyReplica(Online.RaceRunnerState state,bool snap) {
            restoringReplica=snap;
            replicaGrounded=(state.Flags&8)!=0;replicaDiving=(state.Flags&16)!=0;Qualified=(state.Flags&1)!=0;Eliminated=(state.Flags&2)!=0;Checkpoint=state.Checkpoint;Velocity=state.Velocity;
            restoringReplica=false;
            DashCooldown=state.Dash;Stun=state.Stun;replicaPosition=state.Position;replicaRotation=Quaternion.Euler(0,state.Yaw,0);
            if(snap||Vector3.Distance(transform.position,state.Position)>4) {transform.position=replicaPosition;transform.rotation=replicaRotation;Visual?.GetComponent<CourierAnimation>()?.ResetFeedback();}
        }
        public void Knock(Vector3 impulse)
        {
            if (!match.HasSimulationAuthority || hitCooldown > 0 || !Active) return;
            hitCooldown = .7f; Stun = .5f; knockback = impulse; vertical = Mathf.Max(vertical, 5.6f);
            if (IsLocalHuman) match.Sound.Play(SoundCue.Hit);
        }
        public void Charge() { if(!match.HasSimulationAuthority)return; DashCooldown = 0; }
        public void Teleport(Vector3 point)
        {
            var animation = Visual?.GetComponent<CourierAnimation>();
            animation?.ResetFeedback(); animation?.ClearEmote();
            controller.enabled = false; transform.position = point; controller.enabled = !replica&&Active;
            vertical = 0; knockback = Vector3.zero; Stun = 0; diveTime = 0; dashBurst=0; hasDived = false;
            // A respawn starts a new contact/input sequence. Coyote time and queued
            // presses from the old position must not create a midair jump or dive.
            groundedTime = jumpBuffer = airTime = 0; command = default; Velocity = Vector3.zero;
            glide = Vector3.zero; grip = 1;
        }
        public void MoveWithObstacle(Vector3 movement)
        {
            if(match.HasSimulationAuthority&&Active&&controller.enabled)controller.Move(movement);
        }
        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            var petal=hit.collider.GetComponent<PetalTileContact>();
            if(petal){petal.Touch(this,hit.normal);return;}
            var block=hit.collider.GetComponent<DashBlock>();
            if(block){block.Arena.Touch(block,this);return;}
            var hazard = hit.collider.GetComponentInParent<CourseHazard>();
            if (hazard) hazard.Hit(this);
        }
    }
}
