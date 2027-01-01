using UnityEngine;

namespace Project.Player
{
    public enum MovementMode { Run, Air, Slide, Dive, Crouch }

    [System.Serializable]
    public struct PlayerInputSnapshot
    {
        public Vector3 move, aim;
        public bool jumpPressed, jumpHeld, slide, dive, aiming;
        public bool reset, setCount;
        public int count;
    }

    [System.Serializable]
    public struct MovementState
    {
        public Vector3 position, velocity, groundNormal, lastWall, platformPoint, platformWorld;
        public Quaternion rotation;
        public MovementMode mode;
        public int balloons, platformId;
        public bool grounded, low, spentDive, cuttable, aiming, respawnedEmpty;
        public float coyote, buffer, lockTime, diveDelay, slideDelay, autoSlide;
        public float dartBoost, dartCooldown;
        public double respawnElapsed;
        public Vector3 aim;
        public bool CanDive => respawnElapsed == 0 && balloons > 0 && !spentDive && diveDelay <= 0;
        public bool CanJump => respawnElapsed == 0 && balloons > 0 && (grounded || coyote > 0);
    }
}
