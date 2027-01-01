using UnityEngine;

namespace Project.Player
{
    // Presentation only. The motor owns position, heading, collision and jump timing.
    public sealed class RunnerAnimation : MonoBehaviour
    {
        public Animator animator;
        public PlayerMotor motor;
        public GameObject pistol;

        MovementState previous;
        bool initialized, respawning;
        string current;
        float hold, idle, stride, aimWeight;
        static readonly int Pitch = Animator.StringToHash("Pitch");

        void OnEnable() => motor.Respawned += OnRespawn;
        void OnDisable()
        {
            motor.Respawned -= OnRespawn;
            initialized = false;
            current = null;
            hold = idle = stride = aimWeight = 0;
        }

        void OnRespawn() => respawning = true;

        void Play(string clip, float duration = 0, float fade = .07f, bool cycle = false)
        {
            if (clip == current && duration == 0) return;
            current = clip;
            hold = duration;
            animator.CrossFade(Animator.StringToHash("Base Layer." + clip),
                initialized ? fade / Mathf.Max(.1f, animator.GetCurrentAnimatorStateInfo(0).length) : 0,
                0, cycle ? stride : 0);
        }

        public void Present(in MovementState state, float dt)
        {
            Vector3 v = Quaternion.Inverse(state.rotation) * state.velocity;
            float speed = new Vector2(v.x, v.z).magnitude;
            bool aiming = state.aiming && !state.low;
            aimWeight = Mathf.MoveTowards(aimWeight, aiming ? 1 : 0, dt * 10);
            animator.SetLayerWeight(1, aimWeight);
            animator.SetFloat(Pitch, Mathf.Asin(Mathf.Clamp(state.aim.y, -1, 1)) * Mathf.Rad2Deg);
            if (pistol.activeSelf != (aimWeight > .35f)) pistol.SetActive(aimWeight > .35f);

            if (!initialized) previous = state;
            hold -= dt;
            bool moving = speed > .25f;
            bool wasMoving = previous.velocity.x * previous.velocity.x + previous.velocity.z * previous.velocity.z > .0625f;
            bool slide = state.mode == MovementMode.Slide || state.mode == MovementMode.Crouch;
            bool wasSlide = previous.mode == MovementMode.Slide || previous.mode == MovementMode.Crouch;
            bool wasDive = previous.mode == MovementMode.Dive;
            bool landed = !previous.grounded && state.grounded;
            bool jumped = !state.grounded && state.velocity.y > 0 && (previous.grounded || state.velocity.y > previous.velocity.y + 2);
            idle = state.grounded && !moving && !aiming && !slide ? idle + dt : 0;

            if (respawning)
            {
                Play("Respawn", .55f, .03f);
                respawning = false;
            }
            else if (state.mode == MovementMode.Dive)
            {
                if (!wasDive) Play("Dive_Start", .24f, .04f);
                else if (hold <= 0 || current != "Dive_Start") Play("Dive_Loop");
            }
            else if (slide)
            {
                if (wasDive) Play("Dive_ToSlide", .31f, .035f);
                else if (!wasSlide) Play("Slide_Enter", .22f, .04f);
                else if (hold <= 0 || (current != "Slide_Enter" && current != "Dive_ToSlide"))
                    Play(Vector3.Dot(state.groundNormal, state.velocity) > .45f ? "Slide_Downhill" : "Slide_Loop");
            }
            else if (!state.grounded)
            {
                if (state.lockTime > previous.lockTime)
                    Play(Vector3.Dot(previous.rotation * Vector3.right, state.lastWall) > 0
                        ? "WallJump_Left" : "WallJump_Right", .31f, .035f);
                else if (jumped) Play(wasSlide ? "Slide_Jump" : "Jump_Start", wasSlide ? .22f : .13f, .035f);
                else if (hold <= 0 || (current != "Jump_Start" && current != "Slide_Jump" &&
                         current != "WallJump_Left" && current != "WallJump_Right" && current != "Respawn"))
                {
                    if (state.balloons == 0) Play("Fall_NoBalloons");
                    else if (motor.TryWall(out Vector3 normal))
                        Play(Vector3.Dot(state.rotation * Vector3.right, normal) > 0 ? "WallContact_Left" : "WallContact_Right");
                    else if (v.y > 2) Play("Jump_Rise");
                    else if (v.y > -2) Play("Jump_Apex");
                    else if (state.balloons == 3) Play("Fall_Float");
                    else Play(v.y < -13 ? "Fall_Fast" : "Fall");
                }
            }
            else if (landed && current != "Respawn")
            {
                if (wasDive) Play("Dive_Land", .27f);
                else if (previous.velocity.y < -12) Play("Land_Heavy", .28f, .035f);
                else Play(moving ? "Land_Running" : "Land_Light", .14f, .035f);
            }
            else if (wasSlide) Play("Slide_Exit", .2f);
            else if (state.balloons < previous.balloons && !moving) Play("BalloonPop_Reaction", .47f);
            else if (moving && !wasMoving && !aiming) Play("Run_Start", .15f, .045f);
            else if (!moving && wasMoving && !aiming) Play("Run_Stop", .28f);
            else if (hold <= 0)
            {
                if (!moving)
                {
                    stride = 0;
                    if (idle >= 16) idle = 0;
                    Play(idle >= 12.9f ? "Idle_Stretch" : idle >= 5 && idle < 8.8f ? "Idle_LookAround" : "Idle");
                }
                else
                {
                    float turn = Vector3.SignedAngle(previous.rotation * Vector3.forward,
                        state.rotation * Vector3.forward, Vector3.up);
                    string gait = Gait(v, speed, aiming, turn, dt);
                    Play(gait, 0, .09f, true);
                    var info = animator.IsInTransition(0) ? animator.GetNextAnimatorStateInfo(0) : animator.GetCurrentAnimatorStateInfo(0);
                    stride = Mathf.Repeat(info.normalizedTime + dt / Mathf.Max(.2f, info.length), 1);
                }
            }
            initialized = true;
            previous = state;
        }

        static string Gait(Vector3 v, float speed, bool aiming, float turn, float dt)
        {
            if (aiming && v.z < -.92f * speed) return "Run_Backwards";
            if (aiming && Mathf.Abs(v.x) > .38f * speed)
            {
                if (v.z > .38f * speed) return v.x < 0 ? "Strafe_ForwardLeft" : "Strafe_ForwardRight";
                if (v.z < -.38f * speed) return v.x < 0 ? "Strafe_BackwardLeft" : "Strafe_BackwardRight";
                return v.x < 0 ? "Strafe_Left" : "Strafe_Right";
            }
            if (!aiming && speed > 5 && Mathf.Abs(turn) > 145 * dt)
                return turn < 0 ? "Run_TurnLeft" : "Run_TurnRight";
            return speed < 3 ? "Walk" : speed < 6 ? "Jog" : speed < 9 ? "Run" : speed < 13 ? "Sprint" : "Sprint_Fast";
        }
    }
}
