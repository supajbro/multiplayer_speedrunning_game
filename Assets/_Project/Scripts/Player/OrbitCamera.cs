using UnityEngine;

namespace Project.Player
{
    public sealed class OrbitCamera : MonoBehaviour
    {
        public Camera lens;
        public PlayerControllerSettings settings;
        float blend, distance;
        float pulse;

        public void HitPulse() => pulse = 1;

        void Awake()
        {
            distance = settings.distance;
            lens.fieldOfView = settings.baseFov;
        }

        public void Present(Vector3 feet, Quaternion look, in MovementState state, float dt)
        {
            var c = settings;
            blend = Mathf.MoveTowards(blend, state.aiming ? 1 : 0, dt * c.aimBlend);
            // Start the orbit inside the capsule, even under a tunnel roof.
            float height = Mathf.Lerp(c.pivotHeight, c.aimHeight, blend);
            Vector3 origin = feet + Vector3.up * (c.cameraRadius + c.skin);
            float rise = Mathf.Max(0, height - c.cameraRadius - c.skin);
            if (Physics.SphereCast(origin, c.cameraRadius, Vector3.up, out var roof, rise,
                c.solids, QueryTriggerInteraction.Ignore))
                rise = Mathf.Max(0, roof.distance - c.skin);
            Vector3 pivot = origin + Vector3.up * rise;
            Vector3 arm = look * new Vector3(Mathf.Lerp(c.offset, c.aimOffset, blend), 0,
                -Mathf.Lerp(c.distance, c.aimDistance, blend));
            float target = arm.magnitude;
            if (Physics.SphereCast(pivot, c.cameraRadius, arm.normalized, out var hit, target,
                c.solids, QueryTriggerInteraction.Ignore))
                target = Mathf.Max(0, hit.distance - c.skin);
            distance = Mathf.Min(target, Mathf.Lerp(distance, target, 1 - Mathf.Exp(-dt * c.recovery)));
            pulse = Mathf.MoveTowards(pulse, 0, dt * 7);
            transform.SetPositionAndRotation(pivot + arm.normalized * distance,
                look * Quaternion.Euler(0, 0, pulse * Mathf.Sin(pulse * 6.28f) * 1.2f));
            var v = state.velocity;
            v.y = 0;
            float fov = Mathf.Lerp(c.baseFov, c.maxFov, v.magnitude / c.fovSpeed);
            lens.fieldOfView = Mathf.Lerp(lens.fieldOfView, Mathf.Lerp(fov, c.aimFov, blend),
                1 - Mathf.Exp(-dt * c.fovResponse));
        }
    }
}
