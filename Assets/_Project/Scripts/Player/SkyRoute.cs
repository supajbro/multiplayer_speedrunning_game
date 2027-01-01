using UnityEngine;

namespace Project.Player
{
    internal static class SkyRoute
    {
        public static readonly Vector3[] Pickups =
        {
            new Vector3(-4, 0, 16), new Vector3(4, 0, 16), new Vector3(3, 3.7f, 53)
        };

        // Local Z at the start of each fork, measured from the previous timing line.
        static readonly float[] Forks = { 124, 144, 166 };
        static readonly float[] Outside = { 14, -16, 15 };

        public static PlayerInputSnapshot Drive(PlayerMotor motor, MovementState state,
            Transform sector, int profile, int index)
        {
            var p = sector.InverseTransformPoint(state.position);
            float line = (profile - 2) * .7f;
            float fork = p.z - Forks[index];
            if (fork >= -10)
            {
                // Look through the bend, then cross the gap square to the landing.
                float ahead = fork + 5;
                float offset = Mathf.Min(Mathf.InverseLerp(-2, 18, ahead),
                    Mathf.InverseLerp(53, 33, ahead)) * Outside[index];
                var steer = sector.forward * 5 + sector.right * (offset + line - p.x);
                return new PlayerInputSnapshot
                {
                    move = steer.normalized, aim = steer.normalized, jumpHeld = true,
                    jumpPressed = state.grounded && fork >= 21 && fork < 24
                };
            }

            bool finalClimb = index == 2 && p.z >= 100;
            float z = finalClimb ? p.z - 84 : p.z;
            float side = index == 1 || finalClimb ? -1 : 1;
            if (profile == 2) side = -side;
            float kickAt = profile == 3 ? 34 : 36;
            float target = z < kickAt ? side * 2.65f : line;
            float error = target - p.x;
            var direction = sector.forward + sector.right * Mathf.Clamp(error * .55f, -.85f, .85f);
            if (z < 16 && Mathf.Abs(error) > 2)
                direction = sector.right * error + sector.forward * Mathf.Max(2, 15 - z);

            // Shed wall-kick overspeed on the launch deck to line up the crown.
            if (!finalClimb && state.grounded && z >= 45 && z < 59 &&
                Vector3.Dot(state.velocity, sector.forward) > motor.settings.Profile(profile).speed)
                direction = Vector3.zero;

            bool jump = false;
            if (state.grounded && z >= kickAt - 5 && z < 44)
                jump = true;
            else if (z >= kickAt && z < 44 && motor.TryWall(out var normal)
                && Mathf.Abs(Vector3.Dot(normal, sector.right)) > .95f)
            {
                jump = true;
                direction = sector.forward;
            }
            else if (!finalClimb && state.grounded && z >= 59 && z < 62)
                jump = true;

            return new PlayerInputSnapshot
            {
                move = direction.normalized, aim = direction.normalized,
                jumpHeld = true, jumpPressed = jump
            };
        }
    }
}
