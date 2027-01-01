using UnityEngine;

namespace Project.Player
{
    internal static class SkyRoute
    {
        public static readonly Vector3[] Pickups =
        {
            new Vector3(-15, 0, 18), new Vector3(-3, 0, 18), new Vector3(15, 0, 18)
        };

        // All three sectors face world +Z. Approach the first face, kick across
        // the shaft, then steer back to the middle of the balloon on exit.
        public static PlayerInputSnapshot Drive(PlayerMotor motor, MovementState state,
            Vector3 p, int profile, int sector, ref int mark)
        {
            float lane = (profile - 2) * 12;
            bool finalClimb = sector == 2 && p.z >= 100;
            float z = finalClimb ? p.z - 84 : p.z;
            float side = sector == 1 || finalClimb ? -1 : 1;
            float target = lane + (z < 36 ? side * 1.65f : 0);
            float error = target - p.x;
            var direction = new Vector3(Mathf.Clamp(error * .55f, -.85f, .85f), 0, 1);
            if (z < 16 && Mathf.Abs(error) > 2)
                direction = new Vector3(error, 0, Mathf.Max(2, 15 - z));

            // Shed wall-kick overspeed on the launch deck to line up the crown.
            if (!finalClimb && state.grounded && z >= 45 && z < 59 &&
                state.velocity.z > motor.settings.Profile(profile).speed)
                direction = Vector3.zero;

            bool jump = false;
            if (state.grounded && z >= 31 && z < 44)
            {
                jump = true;
                mark = 1;
            }
            else if (z >= 36 && z < 44 && mark > 0 && motor.TryWall(out var normal)
                && Mathf.Abs(normal.x) > .95f)
            {
                jump = true;
                mark++;
                direction = Vector3.forward;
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

