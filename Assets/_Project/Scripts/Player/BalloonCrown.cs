using UnityEngine;

namespace Project.Player
{
    // Attach only to the level cap of a hot air balloon.
    public sealed class BalloonCrown : MonoBehaviour
    {
        public float LaunchSpeed(int count, float gravity)
        {
            float height = count switch { 1 => 5, 2 => 8, 3 => 11, _ => 0 };
            return Mathf.Sqrt(2 * gravity * height);
        }
    }
}
