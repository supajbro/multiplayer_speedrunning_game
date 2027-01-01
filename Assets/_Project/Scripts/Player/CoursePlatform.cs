using UnityEngine;

namespace Project.Player
{
    public sealed class CoursePlatform : MonoBehaviour
    {
        public int platformId;
        public Vector3 travel;
        [Min(.1f)] public float period = 4;
        Vector3 start;
        void Awake() => start = transform.position;
        public void Evaluate(double seconds)
        {
            transform.position = start + travel * (.5f - .5f * Mathf.Cos((float)(seconds % period) * (2 * Mathf.PI / period)));
        }
    }
}
