using UnityEngine;

namespace Project.Player
{
    public sealed class PlayerView : MonoBehaviour
    {
        public PlayerControllerSettings settings;
        public Transform body, pack, weaponSocket, leftHand, rightHand, aimOrigin;
        public Transform[] targets, anchors;
        public RunnerAnimation runner;
        public Renderer[] balloons;
        public LineRenderer[] strings;
        public Transform lens;
        readonly Vector3[] rest = new Vector3[BalloonState.Maximum];
        readonly Color[] colors = new Color[BalloonState.Maximum];
        MaterialPropertyBlock block;
        static readonly int Tint = Shader.PropertyToID("_BaseColor");
        Vector3 lag, velocity;
        float phase;
        readonly int[] slots = { 0, 1, 2 };

        // Keep the motor's count-only state while removing the specific balloon hit.
        internal void HideBalloon(int index, int count)
        {
            int slot = System.Array.IndexOf(slots, index);
            slots[slot] = slots[count - 1];
            slots[count - 1] = index;
            balloons[index].enabled = strings[index].enabled = false;
        }

        // Follow the sockets after Unity has evaluated the current animation.
        void LateUpdate()
        {
            for (int i = 0; i < targets.Length; i++)
            {
                if (!strings[i].enabled) continue;
                Vector3 start = runner ? anchors[i].position : pack.position;
                Vector3 end = targets[i].position;
                if (runner) targets[i].up = end - start;
                strings[i].SetPosition(0, start);
                strings[i].SetPosition(1, end);
            }
        }

        void Awake()
        {
            block = new MaterialPropertyBlock();
            for (int i = 0; i < targets.Length; i++)
            {
                rest[i] = targets[i].localPosition;
                colors[i] = balloons[i].sharedMaterial.GetColor(Tint);
            }
        }

        public void Present(Vector3 feet, Quaternion rotation, in MovementState state, float dt)
        {
            transform.SetPositionAndRotation(feet, rotation);
            var c = settings;
            if (runner) runner.Present(state, dt);
            else body.localScale = new Vector3(1, state.low ? c.lowHeight / c.height : 1, 1);
            aimOrigin.rotation = Quaternion.LookRotation(state.aim);
            Vector3 goal = Vector3.ClampMagnitude(-state.velocity * c.trail, c.maxTrail);
            // Implicit spring remains stable during long render frames.
            velocity = (velocity + (goal - lag) * (c.spring * dt)) / (1 + dt * (c.damping + c.spring * dt));
            lag += velocity * dt;
            phase = Mathf.Repeat(phase + dt * c.bobRate, 2 * Mathf.PI);
            for (int slot = 0; slot < targets.Length; slot++)
            {
                int i = slots[slot];
                bool visible = slot < state.balloons;
                balloons[i].enabled = strings[i].enabled = visible;
                Vector3 pos = transform.TransformPoint(rest[i]) + lag + Vector3.up *
                    (Mathf.Sin(phase + i * 2 * Mathf.PI / targets.Length) * c.bob - (state.low ? c.height - c.lowHeight : 0));
                if (state.mode == MovementMode.Slide)
                    pos = Vector3.Lerp(pos, pack.position, .28f);
                else if (state.mode == MovementMode.Dive)
                    pos -= Vector3.ProjectOnPlane(state.velocity, Vector3.up).normalized * .65f;
                targets[i].position = pos;
                if (!visible) continue;

                Vector3 relative = lens.InverseTransformPoint(pos);
                float axis = new Vector2(relative.x, relative.y).magnitude;
                float alpha = Mathf.Clamp01(Mathf.Min(relative.magnitude / c.fadeDepth, axis / c.fadeRadius));
                Color color = colors[i];
                color.a *= alpha;
                block.SetColor(Tint, color);
                balloons[i].SetPropertyBlock(block);
                strings[i].SetPropertyBlock(block);
            }
        }
    }
}
