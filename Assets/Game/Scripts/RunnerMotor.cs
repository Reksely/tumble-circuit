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
        public bool IsBot, Qualified, Eliminated;
        public int Checkpoint;
        public float Furthest;
        public Transform Visual;
        public Vector3 RespawnPoint;
        public Vector3 Velocity { get; private set; }
        public float DashCooldown { get; private set; }
        public float Stun { get; private set; }
        public bool Grounded => controller && controller.isGrounded;
        public bool Active => !Qualified && !Eliminated;
        public float Progress => transform.position.z;
        CharacterController controller;
        MatchDirector match;
        RunnerCommand command;
        Vector3 knockback;
        float vertical, groundedTime, jumpBuffer, diveTime, hitCooldown, botJumpTime;
        bool hasDived;
        Transform leftLeg, rightLeg, leftArm, rightArm;
        Quaternion visualRest, leftLegRest, rightLegRest, leftArmRest, rightArmRest;
        float animTime;

        public void Initialize(MatchDirector game, int id, bool bot, Color paint, Vector3 spawn)
        {
            match = game; Id = id; IsBot = bot; DisplayName = bot ? BotName(id) + " · BOT" : game.Profile.playerName;
            controller = GetComponent<CharacterController>(); controller.height = 1.75f; controller.radius = .36f;
            controller.center = new Vector3(0, .89f, 0); controller.stepOffset = .28f; controller.skinWidth = .035f; controller.slopeLimit = 48;
            transform.position = spawn; RespawnPoint = spawn;
            Visual = WorldArt.Robot(transform, paint);
            visualRest = Visual.localRotation;
            foreach (Transform t in Visual.GetComponentsInChildren<Transform>())
            {
                if (t.name == "LeftLeg") leftLeg = t; if (t.name == "RightLeg") rightLeg = t;
                if (t.name == "LeftArm") leftArm = t; if (t.name == "RightArm") rightArm = t;
            }
            if (leftLeg) leftLegRest = leftLeg.localRotation; if (rightLeg) rightLegRest = rightLeg.localRotation;
            if (leftArm) leftArmRest = leftArm.localRotation; if (rightArm) rightArmRest = rightArm.localRotation;
        }
        static string BotName(int id)
        {
            string[] names = { "Noodle", "Zippy", "Rivet", "Pixel", "Boop", "Mochi", "Sprocket", "Pebble", "Comet", "Waffle", "Orbit", "Pogo", "Toast", "Biscuit", "Copper", "Bleep" };
            return names[(id - 1 + names.Length) % names.Length];
        }
        public void SetCommand(RunnerCommand input) { command = input; }
        void Update()
        {
            if (match == null || controller == null) return;
            float dt = Mathf.Min(Time.deltaTime, .05f);
            if (match.Phase != MatchPhase.Playing || !Active) { Animate(Vector2.zero, dt); return; }
            if (IsBot) command = BotCommand();
            DashCooldown = Mathf.Max(0, DashCooldown - dt); Stun = Mathf.Max(0, Stun - dt); hitCooldown -= dt;
            if (Grounded) { groundedTime = .12f; if (vertical < 0) vertical = -3; if (diveTime <= 0) hasDived = false; }
            else groundedTime -= dt;
            jumpBuffer -= dt;
            if (command.Jump)
            {
                if (groundedTime > 0) jumpBuffer = .14f;
                else if (!hasDived && Stun <= 0)
                {
                    hasDived = true; diveTime = .52f; vertical = Mathf.Max(vertical, 2.3f);
                    knockback = transform.forward * 12;
                    if (!IsBot) match.Sound.Play(SoundCue.Dive);
                }
            }
            if (jumpBuffer > 0 && groundedTime > 0 && Stun <= 0)
            {
                vertical = 10.1f; groundedTime = 0; jumpBuffer = 0;
                if (!IsBot) { match.Profile.jumps++; match.Sound.Play(SoundCue.Jump); }
            }
            if (command.Dash && DashCooldown <= 0 && Stun <= 0)
            {
                DashCooldown = 6; knockback = transform.forward * 17; vertical = Mathf.Max(vertical, 2);
                if (!IsBot) match.Sound.Play(SoundCue.Dive);
            }
            Vector2 input = Vector2.ClampMagnitude(command.Move, 1);
            Vector3 direction = new Vector3(input.x, 0, input.y);
            if (direction.sqrMagnitude > .01f && Stun <= 0 && diveTime <= 0)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), dt * 15);
            float speed = IsBot ? 7.2f + (Id % 5) * .22f : 8.6f;
            Vector3 move = direction * speed * (Stun > 0 ? .18f : 1);
            knockback = Vector3.MoveTowards(knockback, Vector3.zero, dt * (diveTime > 0 ? 12 : 23));
            vertical -= 27 * dt;
            Velocity = move + knockback + Vector3.up * vertical;
            CollisionFlags flags = controller.Move(Velocity * dt);
            if ((flags & CollisionFlags.Above) != 0 && vertical > 0) vertical = 0;
            diveTime -= dt; Furthest = Mathf.Max(Furthest, Progress);
            Animate(input, dt);
            command.Jump = command.Dash = false;
            if (transform.position.y < -8) match.Fall(this);
        }
        RunnerCommand BotCommand()
        {
            var result = new RunnerCommand();
            var pos = transform.position;
            if (match.Course.Kind == CourseKind.Race)
            {
                float lane = Mathf.Sin(Id * 2.73f + pos.z * .032f) * match.Course.SafeWidth * .65f;
                if (match.Course.Index == 5) lane = 0;
                result.Move = new Vector2(Mathf.Clamp((lane - pos.x) * 1.2f, -1, 1), 1).normalized;
                bool gap = !Physics.Raycast(pos + Vector3.up * .7f + Vector3.forward * 2, Vector3.down, 2f, ~0, QueryTriggerInteraction.Ignore);
                bool obstacle = Physics.SphereCast(pos + Vector3.up * .55f, .25f, Vector3.forward, out var hit, 1.8f, ~0, QueryTriggerInteraction.Ignore) && hit.collider.GetComponentInParent<CourseHazard>() != null;
                if (Grounded && Time.time > botJumpTime && (gap || obstacle)) { result.Jump = true; botJumpTime = Time.time + .8f; }
                result.Dash = pos.z > 15 && DashCooldown <= 0 && !gap && Random.value < .005f;
            }
            else
            {
                float radius = Mathf.Min(match.Course.ArenaRadius - 1.8f, 3.1f + Id % 4);
                float angle = Time.time * (.22f + Id % 3 * .03f) + Id * 2.4f;
                Vector3 target = new Vector3(Mathf.Sin(angle) * radius, 0, Mathf.Cos(angle) * radius);
                var delta = target - pos; result.Move = new Vector2(delta.x, delta.z).normalized;
                if (Grounded && Time.time > botJumpTime)
                {
                    result.Jump = true; botJumpTime = Time.time + 1.2f + (Id % 5) * .13f;
                }
            }
            return result;
        }
        void Animate(Vector2 input, float dt)
        {
            if (!Visual) return;
            animTime += dt * (input.sqrMagnitude > .01f ? 14 : 2);
            float stride = input.sqrMagnitude > .01f ? Mathf.Sin(animTime) * 28 : 0;
            if (leftLeg) leftLeg.localRotation = leftLegRest * Quaternion.Euler(stride, 0, 0);
            if (rightLeg) rightLeg.localRotation = rightLegRest * Quaternion.Euler(-stride, 0, 0);
            if (leftArm) leftArm.localRotation = leftArmRest * Quaternion.Euler(-stride * .7f, 0, -8);
            if (rightArm) rightArm.localRotation = rightArmRest * Quaternion.Euler(stride * .7f, 0, 8);
            float tilt = diveTime > 0 ? 72 : Stun > 0 ? -25 : 0;
            Visual.localRotation = Quaternion.Slerp(Visual.localRotation, Quaternion.Euler(tilt, 0, Stun > 0 ? 24 : 0) * visualRest, dt * 12);
            Visual.localPosition = Vector3.up * (Grounded ? Mathf.Abs(Mathf.Sin(animTime)) * .045f : .04f);
        }
        public void Knock(Vector3 impulse)
        {
            if (hitCooldown > 0 || !Active) return;
            hitCooldown = .7f; Stun = .5f; knockback = impulse; vertical = Mathf.Max(vertical, 5.6f);
            if (!IsBot) { match.Sound.Play(SoundCue.Hit); match.Hud.Toast("BUMP! Shake it off"); }
        }
        public void Charge() { DashCooldown = 0; if (!IsBot) match.Hud.Toast("BATTERY FULL · Dash ready"); }
        public void Teleport(Vector3 point)
        {
            controller.enabled = false; transform.position = point; controller.enabled = true;
            vertical = 0; knockback = Vector3.zero; Stun = 0; diveTime = 0; hasDived = false;
        }
        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            var hazard = hit.collider.GetComponentInParent<CourseHazard>();
            if (hazard) hazard.Hit(this);
        }
    }
}
