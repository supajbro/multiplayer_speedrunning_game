using UnityEngine;

namespace Project.Player
{
    internal sealed class BalloonPickup
    {
        const float Radius = .85f;
        readonly Vector3 deck;
        readonly GameObject marker;

        public BalloonPickup(PlayerView view, Transform parent, Vector3 deck)
        {
            this.deck = deck;
            // Reuse the runner's balloon and tether without adding a solid or a dart target.
            var tether = Object.Instantiate(view.strings[0], deck + Vector3.up * 1.15f,
                Quaternion.identity, parent);
            marker = tether.gameObject;
            marker.name = "Balloon Pickup";
            tether.enabled = true;
            tether.useWorldSpace = true;
            tether.SetPosition(0, deck);
            tether.SetPosition(1, tether.transform.position);
            marker.GetComponentInChildren<MeshRenderer>().enabled = true;

            var ring = new GameObject("Collection radius").AddComponent<LineRenderer>();
            ring.transform.SetParent(tether.transform, false);
            ring.sharedMaterial = tether.sharedMaterial;
            ring.widthMultiplier = .055f;
            ring.loop = true;
            ring.positionCount = 32;
            for (int i = 0; i < ring.positionCount; i++)
            {
                float angle = 2 * Mathf.PI * i / ring.positionCount;
                ring.SetPosition(i, deck + new Vector3(Radius * Mathf.Cos(angle), .04f, Radius * Mathf.Sin(angle)));
            }
        }

        public void Reset() => marker.SetActive(true);

        public bool TryCollect(PlayerMotor motor)
        {
            if (!marker.activeSelf || motor.balloons.Count >= BalloonState.Maximum) return false;
            Vector3 offset = motor.transform.position - deck;
            if (offset.y < -.1f || offset.y > 1.5f ||
                offset.x * offset.x + offset.z * offset.z > Radius * Radius) return false;
            marker.SetActive(false);
            motor.balloons.AddBalloon();
            return true;
        }
    }
}
