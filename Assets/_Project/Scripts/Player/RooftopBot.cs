using UnityEngine;

namespace Project.Player
{
    // Distances are measured along the current sector's local Z axis.
    // Each mark is a takeoff, except the second wall mark which is an airborne kick.
    internal sealed class RooftopBot
    {
        static readonly float[] Street = { 66, 79, 93, 108 };
        static readonly float[] Steps = { 40, 52, 64, 75, 93, 108, 123, 138 };
        static readonly float[] Wall = { 52, 57, 72, 94, 119 };
        static readonly float[] Roofs = { 40, 53, 68.5f, 91, 118 };
        static readonly float[] Crane = { 40, 53, 68, 85, 116 };

        readonly int balloons;
        readonly PlayerMotor motor;
        int mark;
        float stalled;
        Vector3 lastPosition;

        readonly bool skyCourse;

        public RooftopBot(PlayerMotor motor, int balloons, bool skyCourse = false)
        {
            this.skyCourse = skyCourse;
            this.motor = motor;
            this.balloons = balloons;
        }

        public void BeginSector()
        {
            mark = 0;
            stalled = 0;
            lastPosition = motor.transform.position;
            motor.balloons.SetBalloonCount(balloons);
        }

        public void Step(Transform sector, int index, float dt)
        {
            if (motor.IsRespawning)
            {
                motor.Simulate(default, dt);
                if (!motor.IsRespawning) BeginSector();
                return;
            }
            var state = motor.Capture();
            // A bot can keep jumping against a tall riser after a dart hit.
            var delta = state.position - lastPosition;
            if (skyCourse ? Vector3.Dot(delta, sector.forward) > .5f : delta.sqrMagnitude > .25f)
            {
                lastPosition = state.position;
                stalled = 0;
            }
            else stalled += dt;
            if (stalled > 2f)
            {
                motor.Simulate(new PlayerInputSnapshot { reset = true }, dt);
                BeginSector();
                return;
            }

            var p = sector.InverseTransformPoint(state.position);
            if (skyCourse)
            {
                var input = SkyRoute.Drive(motor, state, sector, balloons, index);
                motor.Simulate(input, dt);
                return;
            }
            bool odd = index % 2 == 1;
            float z = p.z;
            float lane;
            float[] jumps;
            bool slide = false;
            if (balloons == 1)
            {
                jumps = odd ? System.Array.Empty<float>() : Street;
                lane = -13;
                if (!odd) lane = z >= 79 && z < 93 ? -15 : -12;
                else if (z > 49 && z < 106)
                    lane += 3 * (index == 1 ? -1 : 1) * (z > 70 && z < 89 ? -1 : 1);
                slide = (z > 38 && z < 46) || (index == 3 && z > 110 && z < 117)
                    || (index == 2 && z > 126 && z < 133);
            }
            else if (balloons == 2)
            {
                // Approach the right wall, then aim down the seam of the narrow landing pads.
                lane = odd && mark < 2 ? 1.6f : 0;
                jumps = odd ? Wall : Steps;
            }
            else
            {
                lane = index == 1 ? 14 : 13;
                jumps = index == 2 ? Crane : Roofs;
            }

            // Cross the turn plaza before committing to the next straight.
            float error = lane - p.x;
            Vector3 direction = sector.forward + sector.right * Mathf.Clamp(error * .5f, -.8f, .8f);
            if (z < 21 && Mathf.Abs(error) > 3)
                direction = sector.right * error + sector.forward * Mathf.Max(2, 16 - z);
            bool kick = balloons == 2 && odd && mark == 1;
            bool jump = mark < jumps.Length && z >= jumps[mark] && (state.grounded || kick);
            if (jump) mark++;
            motor.Simulate(new PlayerInputSnapshot
            {
                move = direction.normalized, aim = direction.normalized,
                jumpHeld = true, jumpPressed = jump, slide = slide,
                dive = balloons == 3 && index == 3 && z > 97 && z < 98 && state.CanDive
            }, dt);
        }
    }
}
