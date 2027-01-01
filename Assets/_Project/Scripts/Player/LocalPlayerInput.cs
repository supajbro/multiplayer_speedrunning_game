using UnityEngine;
using UnityEngine.InputSystem;

namespace Project.Player
{
    public sealed class LocalPlayerInput : MonoBehaviour
    {
        public PlayerMotor motor;
        public PlayerView view;
        public OrbitCamera orbit;
        public PlayerHud hud;
        PlayerInputSnapshot input;
        MovementState previous;
        double remainder, elapsed;
        float yaw, pitch;
        internal bool HoldMovement { get; set; }
        internal bool Fire { get; private set; }
        bool releasedCursor;
        float raiseUntil;
        internal event System.Action AfterTick;

        internal void ResetView()
        {
            input = default;
            Fire = false;
            raiseUntil = 0;
            remainder = 0;
            previous = motor.Capture();
            yaw = previous.rotation.eulerAngles.y;
            pitch = motor.settings.startPitch;
        }

        internal void FaceHeading(float degrees)
        {
            yaw = degrees;
            pitch = motor.settings.startPitch;
        }

        void Start()
        {
            ResetView();
            Cursor.lockState = CursorLockMode.Locked;
        }

        void OnDisable() => Cursor.lockState = CursorLockMode.None;

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || !motor.IsRespawning) return;
            float scale = Mathf.Max(.6f, Mathf.Min(Screen.width / 640f, Screen.height / 900f));
            var rect = new Rect(Screen.width * .5f - 155 * scale, Screen.height * .4f, 310 * scale, 58 * scale);
            var saved = GUI.color;
            GUI.color = new Color(.04f, .09f, .17f, .9f);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
            var style = new GUIStyle(GUI.skin.label) {
                alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold,
                fontSize = Mathf.RoundToInt(26 * scale), normal = { textColor = Color.white }
            };
            GUI.Label(rect, $"RESPAWN IN  {Mathf.CeilToInt(motor.RespawnRemaining)}", style);
            GUI.color = saved;
        }

        void Update()
        {
            var c = motor.settings;
            var keys = Keyboard.current;
            var mouse = Mouse.current;
            Fire = false;
            if (keys != null && keys.escapeKey.wasPressedThisFrame)
            {
                releasedCursor = true;
                Cursor.lockState = CursorLockMode.None;
            }
            if (mouse != null)
            {
                if (mouse.rightButton.wasPressedThisFrame || mouse.leftButton.wasPressedThisFrame)
                {
                    releasedCursor = false;
                    Cursor.lockState = CursorLockMode.Locked;
                }
                Fire = !HoldMovement && !releasedCursor && (mouse.leftButton.isPressed || mouse.leftButton.wasPressedThisFrame);
                if (Fire) raiseUntil = Time.time + .35f;
                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    var delta = mouse.delta.ReadValue();
                    yaw = Mathf.Repeat(yaw + delta.x * c.sensitivityX, 360);
                    pitch = Mathf.Clamp(pitch - delta.y * c.sensitivityY, c.minPitch, c.maxPitch);
                }
                input.aiming = mouse.rightButton.isPressed || Time.time < raiseUntil;
            }
            var look = Quaternion.Euler(pitch, yaw, 0);
            input.aim = look * Vector3.forward;
            if (keys != null)
            {
                Vector3 axes = new Vector3((keys.dKey.isPressed ? 1 : 0) - (keys.aKey.isPressed ? 1 : 0), 0,
                    (keys.wKey.isPressed ? 1 : 0) - (keys.sKey.isPressed ? 1 : 0));
                input.move = Quaternion.Euler(0, yaw, 0) * axes.normalized;
                input.jumpPressed |= keys.spaceKey.wasPressedThisFrame;
                input.jumpHeld = keys.spaceKey.isPressed;
                input.dive |= keys.leftShiftKey.wasPressedThisFrame;
                input.slide = keys.leftCtrlKey.isPressed;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (keys.f3Key.wasPressedThisFrame) hud.enabled = !hud.enabled;
                input.reset |= keys.rKey.wasPressedThisFrame;
                if (!input.setCount) input.count = motor.balloons.Count;
                if (keys.digit0Key.wasPressedThisFrame) SetCount(0);
                if (keys.digit1Key.wasPressedThisFrame) SetCount(1);
                if (keys.digit2Key.wasPressedThisFrame) SetCount(2);
                if (keys.digit3Key.wasPressedThisFrame) SetCount(3);
                if (keys.qKey.wasPressedThisFrame) SetCount(input.count - 1);
                if (keys.eKey.wasPressedThisFrame) SetCount(input.count + 1);
#endif
            }
            float dt = Time.deltaTime;
            remainder += dt;
            double tick = 1.0 / c.tickRate;
            while (remainder >= tick)
            {
                previous = motor.Capture();
                elapsed += tick;
                foreach (var platform in motor.platforms) platform.Evaluate(elapsed);
                if (motor.platforms.Length > 0) Physics.SyncTransforms();
                if (HoldMovement)
                {
                    if (input.setCount && input.count > 0) motor.balloons.SetBalloonCount(input.count);
                }
                else motor.Simulate(input, (float)tick);
                AfterTick?.Invoke();
                if (input.reset || (previous.respawnElapsed > 0 && !motor.IsRespawning))
                    previous = motor.Capture();
                input.jumpPressed = input.dive = input.reset = input.setCount = false;
                remainder -= tick;
            }
            var state = motor.Capture();
            float alpha = (float)(remainder / tick);
            Vector3 feet = Vector3.Lerp(previous.position, state.position, alpha);
            // Hip fire raises the arm without moving the reticle into shoulder zoom.
            var cameraState = state;
            cameraState.aiming = !motor.IsRespawning && mouse != null && mouse.rightButton.isPressed;
            orbit.Present(feet, look, cameraState, dt);
            view.Present(feet, Quaternion.Slerp(previous.rotation, state.rotation, alpha), state, dt);
        }

        void SetCount(int count)
        {
            input.setCount = true;
            input.count = Mathf.Clamp(count, 0, BalloonState.Maximum);
        }
    }
}
