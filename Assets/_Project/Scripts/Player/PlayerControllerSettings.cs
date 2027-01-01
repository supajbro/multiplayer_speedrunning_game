using UnityEngine;

namespace Project.Player
{
    [System.Serializable]
    public class MovementProfile
    {
        [Tooltip("Automatic running speed in m/s"), Range(0f, 50f)] public float speed = 10f;
        [Tooltip("Forward acceleration in m/s²"), Range(0f, 200f)] public float acceleration = 50f;
        [Tooltip("Ground deceleration in m/s²"), Range(0f, 200f)] public float braking = 42f;
        [Tooltip("Full jump apex in metres"), Range(.0f, 15f)] public float jumpHeight = 3f;
        [Tooltip("Rising acceleration in m/s²"), Range(1f, 120f)] public float riseGravity = 15f;
        [Tooltip("Falling acceleration in m/s²"), Range(1f, 150f)] public float fallGravity = 22f;
        [Tooltip("Terminal descent speed in m/s"), Range(1f, 120f)] public float terminal = 14f;
        [Tooltip("Air acceleration in m/s²"), Range(0f, 100f)] public float airAcceleration = 20f;
        [Tooltip("Air steering in radians per second"), Range(0f, 15f)] public float airControl = 3f;
        [Tooltip("Slide friction in m/s²"), Range(0f, 50f)] public float slideDrag = 3f;
        [Tooltip("Minimum launch speed in m/s"), Range(0f, 60f)] public float diveSpeed = 17f;
        [Tooltip("Outward wall impulse in m/s"), Range(0f, 60f)] public float wallSpeed = 11f;
    }

    [CreateAssetMenu(menuName="Player/Controller Settings")]
    public class PlayerControllerSettings : ScriptableObject
    {
        [Header("Balloon profiles")]
        [Tooltip("Movement with 0 balloons")] public MovementProfile profile0 = new MovementProfile
        {
            speed = 8f, acceleration = 34f, braking = 38f, jumpHeight = 0f, riseGravity = 42f, fallGravity = 60f, terminal = 40f, airAcceleration = 3f, airControl = 0.4f, slideDrag = 8f, diveSpeed = 0f, wallSpeed = 0f
        };
        [Tooltip("Movement with 1 balloons")] public MovementProfile profile1 = new MovementProfile
        {
            speed = 14f, acceleration = 55f, braking = 48f, jumpHeight = 2.1f, riseGravity = 28f, fallGravity = 40f, terminal = 28f, airAcceleration = 12f, airControl = 1.8f, slideDrag = 5f, diveSpeed = 19f, wallSpeed = 13f
        };
        [Tooltip("Movement with 2 balloons")] public MovementProfile profile2 = new MovementProfile
        {
            speed = 12f, acceleration = 52f, braking = 46f, jumpHeight = 2.8f, riseGravity = 21f, fallGravity = 30f, terminal = 20f, airAcceleration = 16f, airControl = 2.6f, slideDrag = 4f, diveSpeed = 18f, wallSpeed = 12f
        };
        [Tooltip("Movement with 3 balloons")] public MovementProfile profile3 = new MovementProfile
        {
            speed = 10f, acceleration = 50f, braking = 42f, jumpHeight = 3.5f, riseGravity = 15f, fallGravity = 22f, terminal = 14f, airAcceleration = 20f, airControl = 3.4f, slideDrag = 3f, diveSpeed = 17f, wallSpeed = 11f
        };
        public MovementProfile Profile(int count) => count switch
        {
            3 => profile3, 2 => profile2, 1 => profile1, _ => profile0
        };

        [Header("Simulation and capsule")]
        [Tooltip("Simulation steps per second"), Range(30f, 240f)] public float tickRate = 120f;
        [Tooltip("Capsule radius in metres"), Range(.15f, 1f)] public float radius = .36f;
        [Tooltip("Standing height in metres"), Range(.6f, 3f)] public float height = 1.85f;
        [Tooltip("Slide and dive height in metres"), Range(.4f, 2f)] public float lowHeight = .9f;
        [Tooltip("Separation from obstacles in metres"), Range(.002f, .08f)] public float skin = .015f;
        [Tooltip("Maximum grounded drop in metres"), Range(.02f, 1f)] public float snap = .27f;
        [Tooltip("Maximum stair rise in metres"), Range(.01f, .8f)] public float step = .36f;
        [Tooltip("Walkable incline in degrees"), Range(5f, 80f)] public float slopeLimit = 48f;

        [Header("Momentum")]
        [Tooltip("Ground damping per second when coasting"), Range(0f, 15f)] public float friction = 1.2f;
        [Tooltip("Ground steering in radians per second"), Range(0f, 40f)] public float turn = 10f;
        [Tooltip("Excess run speed decay in m/s²"), Range(0f, 30f)] public float overspeedDrag = 1.6f;
        [Tooltip("Start of horizontal drag in m/s"), Range(1f, 80f)] public float softLimit = 21f;
        [Tooltip("Excess speed damping per second"), Range(0f, 20f)] public float softDrag = 2f;
        [Tooltip("Absolute horizontal limit in m/s"), Range(1f, 120f)] public float hardLimit = 36f;

        [Header("Jump")]
        [Tooltip("Grace after leaving a ledge in seconds"), Range(0f, .4f)] public float coyote = .105f;
        [Tooltip("Early jump input window in seconds"), Range(0f, .4f)] public float buffer = .13f;
        [Tooltip("Fraction of ascent velocity retained on release"), Range(0f, 1f)] public float cut = .46f;

        [Header("Slide")]
        [Tooltip("Minimum slide speed in m/s"), Range(0f, 40f)] public float slideEntry = 6f;
        [Tooltip("End slide below this speed"), Range(0f, 20f)] public float slideExit = 2f;
        [Tooltip("Slide steering in radians per second"), Range(0f, 10f)] public float slideTurn = 1.65f;
        [Tooltip("Slope acceleration in m/s²"), Range(0f, 80f)] public float slideGravity = 26f;
        [Tooltip("Speed reward for a slide jump in m/s"), Range(0f, 8f)] public float slideBonus = 1.5f;
        [Tooltip("Minimum time between slide rewards in seconds"), Range(0f, 2f)] public float slideCooldown = .38f;
        [Tooltip("Automatic dive slide duration in seconds"), Range(0f, 2f)] public float landingSlide = .38f;

        [Header("Dive")]
        [Tooltip("Vertical launch velocity in m/s"), Range(0f, 20f)] public float diveLift = 4f;
        [Tooltip("Fraction of existing vertical velocity retained"), Range(0f, 1f)] public float diveCarry = .35f;
        [Tooltip("Minimum time between dives in seconds"), Range(0f, 3f)] public float diveCooldown = .75f;
        [Tooltip("Air steering multiplier during dives"), Range(0f, 1f)] public float diveControl = .25f;

        [Header("Wall jump")]
        [Tooltip("Extra wall detection distance in metres"), Range(.01f, .6f)] public float wallReach = .16f;
        [Tooltip("Maximum deviation from vertical in degrees"), Range(0f, 45f)] public float wallTilt = 15f;
        [Tooltip("Vertical launch speed in m/s"), Range(1f, 30f)] public float wallLift = 11f;
        [Tooltip("Fraction of sideways launch from input"), Range(0f, 1f)] public float wallInfluence = .42f;
        [Tooltip("Retained tangential momentum"), Range(0f, 1f)] public float wallCarry = .88f;
        [Tooltip("Seconds before steering back"), Range(0f, 1f)] public float wallLock = .22f;
        [Tooltip("Minimum angle between successive wall normals"), Range(45f, 180f)] public float wallChange = 105f;

        [Header("Respawn")]
        [Tooltip("Respawn below this world height"), Range(-200f, 0f)] public float killY = -12f;
        [Tooltip("Seconds to wait after falling out of bounds or losing all balloons"), Range(0f, 10f)] public float respawnDelay = 3f;

        [Header("Orbit")]
        [Tooltip("Horizontal degrees per pixel"), Range(.001f, 1f)] public float sensitivityX = .115f;
        [Tooltip("Vertical degrees per pixel"), Range(.001f, 1f)] public float sensitivityY = .095f;
        [Tooltip("Lowest orbit angle in degrees"), Range(-89f, 0f)] public float minPitch = -55f;
        [Tooltip("Highest orbit angle in degrees"), Range(0f, 89f)] public float maxPitch = 78f;
        [Tooltip("Initial downward angle in degrees"), Range(-80f, 80f)] public float startPitch = 13f;
        [Tooltip("Normal orbit distance"), Range(.5f, 15f)] public float distance = 5.6f;
        [Tooltip("Camera pivot above feet"), Range(.1f, 4f)] public float pivotHeight = 1.54f;
        [Tooltip("Normal shoulder offset"), Range(-2f, 2f)] public float offset = 0f;
        [Tooltip("Aiming shoulder offset"), Range(-2f, 2f)] public float aimOffset = .87f;
        [Tooltip("Aiming pivot above feet"), Range(.1f, 4f)] public float aimHeight = 1.63f;
        [Tooltip("Aim distance"), Range(.5f, 12f)] public float aimDistance = 3.1f;
        [Tooltip("Aim blend rate per second"), Range(1f, 40f)] public float aimBlend = 11f;
        [Tooltip("Obstruction sphere radius"), Range(.05f, 1f)] public float cameraRadius = .24f;
        [Tooltip("Distance recovery rate per second"), Range(1f, 50f)] public float recovery = 13f;
        [Tooltip("Vertical field of view at rest"), Range(30f, 110f)] public float baseFov = 70f;
        [Tooltip("Maximum vertical field of view"), Range(30f, 120f)] public float maxFov = 85f;
        [Tooltip("Speed at maximum FOV"), Range(1f, 80f)] public float fovSpeed = 23f;
        [Tooltip("FOV smoothing rate"), Range(1f, 40f)] public float fovResponse = 7f;
        [Tooltip("Aiming vertical field of view"), Range(30f, 110f)] public float aimFov = 58f;

        [Header("Presentation")]
        [Tooltip("Body turning degrees per second"), Range(0f, 3000f)] public float faceRate = 900f;
        [Tooltip("Lag distance per unit speed"), Range(0f, .1f)] public float trail = .026f;
        [Tooltip("Maximum balloon lag"), Range(0f, 2f)] public float maxTrail = .55f;
        [Tooltip("Balloon spring stiffness"), Range(1f, 300f)] public float spring = 95f;
        [Tooltip("Balloon damping per second"), Range(1f, 40f)] public float damping = 16f;
        [Tooltip("Bob amplitude in metres"), Range(0f, .5f)] public float bob = .062f;
        [Tooltip("Bob frequency in radians per second"), Range(0f, 10f)] public float bobRate = 2.6f;
        [Tooltip("Fade near the viewing axis in metres"), Range(.1f, 2f)] public float fadeRadius = .55f;
        [Tooltip("Fade near camera within this distance"), Range(.1f, 4f)] public float fadeDepth = 1.25f;
        [Tooltip("Solid world layers excluding the player")] public LayerMask solids = ~(1 << 2);
        [Tooltip("Maximum contacts per move"), Range(2,12)] public int iterations = 5;
        [Tooltip("Reset after losing all balloons")] public bool autoRespawn = true;
        [Tooltip("Refill balloons on respawn")] public bool refill = true;

        void OnValidate()
        {
            lowHeight = Mathf.Max(lowHeight, radius * 2 + skin);
            height = Mathf.Max(height, lowHeight);
            hardLimit = Mathf.Max(softLimit, hardLimit);
            maxFov = Mathf.Max(baseFov, maxFov);
            slideExit = Mathf.Min(slideEntry, slideExit);
            startPitch = Mathf.Clamp(startPitch, minPitch, maxPitch);
        }
    }
}
