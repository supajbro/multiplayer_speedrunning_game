using System.Collections.Generic;
using UnityEngine;

namespace Project.Player
{
    // Resolve shots after both the interpolated player and the AI have posed their balloons.
    [DefaultExecutionOrder(100)]
    public sealed class DartPistol : MonoBehaviour
    {
        public LocalPlayerInput controls;
        [Min(.05f)] public float shotInterval = .24f;
        [Range(0, 10)] public float assistDegrees = 4f;
        [Min(1)] public float range = 65;
        static readonly List<DartPistol> runners = new();
        PlayerView View => controls.view;
        BalloonState Balloons => controls.motor.balloons;
        int Solids => controls.motor.settings.solids;
        Transform muzzle;
        LineRenderer trail;
        float nextShot, protectedUntil, trailUntil, hitUntil;
        bool bot, finished, acquired;
        Vector3 botAim;
        DartPistol tracking;
        float trackingSince;

        void Awake()
        {
            foreach (var child in View.runner.pistol.GetComponentsInChildren<Transform>(true))
                if (child.name == "Muzzle") muzzle = child;
        }

        void Start()
        {
            trail = new GameObject("Dart trail").AddComponent<LineRenderer>();
            trail.transform.SetParent(transform, false);
            trail.enabled = false;
            trail.useWorldSpace = true;
            trail.positionCount = 2;
            trail.startWidth = .045f;
            trail.endWidth = .02f;
            trail.sharedMaterial = View.strings[0].sharedMaterial;
            var tint = new MaterialPropertyBlock();
            tint.SetColor("_BaseColor", new Color(1, .75f, .12f));
            trail.SetPropertyBlock(tint);
        }

        void OnEnable()
        {
            runners.Add(this);
            controls.motor.Respawned += Respawn;
        }

        void OnDisable()
        {
            runners.Remove(this);
            controls.motor.Respawned -= Respawn;
            if (trail) trail.enabled = false;
        }

        void Respawn()
        {
            protectedUntil = Time.time + 2;
            tracking = null;
            if (trail) trail.enabled = false;
        }

        internal void ResetRace(bool ai, float delay)
        {
            bot = ai;
            finished = acquired = false;
            Respawn();
            nextShot = Time.time + delay;
            hitUntil = 0;
        }

        internal void Finish() => finished = true;

        internal void PoseBot(ref MovementState state)
        {
            if (!tracking || finished) return;
            state.aiming = true;
            state.aim = botAim;
            state.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(botAim, Vector3.up));
        }

        void LateUpdate()
        {
            if (Time.time >= trailUntil) trail.enabled = false;
            if (finished || controls.motor.IsRespawning || Balloons.Count == 0 || Time.timeScale == 0) return;
            if (bot)
            {
                if (Time.time < nextShot || controls.motor.Capture().low) { tracking = null; return; }
                var ray = new Ray(transform.position + Vector3.up * 1.35f, transform.forward);
                var rival = FindTarget(ray, true, out int slot);
                if (rival != tracking)
                {
                    tracking = rival;
                    trackingSince = Time.time;
                }
                if (!tracking) return;
                Vector3 point = rival.View.targets[slot].position;
                botAim = (point - ray.origin).normalized;
                if (Time.time - trackingSince < .45f) return;
                Shoot(rival, slot, point);
                nextShot = Time.time + 3.5f;
                tracking = null;
            }
            else if (controls.isActiveAndEnabled && !controls.HoldMovement)
            {
                var ray = controls.orbit.lens.ViewportPointToRay(new Vector3(.5f, .5f));
                var rival = FindTarget(ray, false, out int slot);
                acquired = rival;
                if (!controls.Fire || Time.time < nextShot) return;
                Vector3 point = rival ? rival.View.targets[slot].position :
                    Physics.Raycast(ray, out var hit, range, Solids, QueryTriggerInteraction.Ignore)
                        ? hit.point : ray.GetPoint(range);
                Shoot(rival, slot, point);
                nextShot = Time.time + shotInterval;
            }
        }

        DartPistol FindTarget(Ray ray, bool ai, out int slot)
        {
            slot = -1;
            DartPistol best = null;
            float score = float.PositiveInfinity;
            float slope = Mathf.Tan((ai ? 45 : assistDegrees) * Mathf.Deg2Rad);
            foreach (var other in runners)
            {
                if (other == this || other.finished || other.controls.motor.IsRespawning || other.Balloons.Count == 0 ||
                    Time.time < other.protectedUntil) continue;
                for (int i = 0; i < other.View.targets.Length; i++)
                {
                    if (!other.View.balloons[i].enabled) continue;
                    Vector3 point = other.View.targets[i].position;
                    Vector3 delta = point - ray.origin;
                    float depth = Vector3.Dot(delta, ray.direction);
                    if (depth <= 0 || delta.sqrMagnitude > (ai ? 28 * 28 : range * range) ||
                        Vector3.Dot(point - muzzle.position, ray.direction) <= 0) continue;
                    float miss = (delta - ray.direction * depth).magnitude;
                    float radius = ai ? depth * slope : Mathf.Min(2.4f, .36f + depth * slope);
                    if (miss > radius) continue;
                    // Prioritize actual intersections over near misses, then angular error.
                    float cost = ai ? delta.sqrMagnitude :
                        miss <= .27f ? depth / range : 1 + miss / radius;
                    if (cost >= score || Blocked(ray.origin, point) || Blocked(muzzle.position, point)) continue;
                    best = other;
                    slot = i;
                    score = cost;
                }
            }
            return best;
        }

        bool Blocked(Vector3 from, Vector3 to) =>
            Physics.Linecast(from, to, Solids, QueryTriggerInteraction.Ignore);

        void Shoot(DartPistol rival, int slot, Vector3 point)
        {
            Vector3 start = muzzle.position;
            if (rival)
            {
                rival.View.HideBalloon(slot, rival.Balloons.Count);
                rival.Balloons.PopBalloon();
                // Prevent simultaneous pops without swallowing the player's next shot.
                rival.protectedUntil = Time.time + (bot ? 1.25f : shotInterval);
                hitUntil = Time.time + .15f;
            }
            else if (Physics.Linecast(start, point, out var hit, Solids, QueryTriggerInteraction.Ignore))
                point = hit.point;
            trail.SetPosition(0, start);
            trail.SetPosition(1, point);
            trail.enabled = true;
            trailUntil = Time.time + .075f;
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || bot || finished ||
                !controls.isActiveAndEnabled || controls.motor.IsRespawning || Balloons.Count == 0) return;
            var saved = GUI.color;
            bool hit = Time.time < hitUntil;
            float scale = Mathf.Max(1, Screen.height / 900f);
            void Bar(float x, float y, float w, float h)
            {
                GUI.DrawTexture(new Rect(Screen.width * .5f + x * scale, Screen.height * .5f + y * scale,
                    w * scale, h * scale), Texture2D.whiteTexture);
            }
            for (int pad = 1; pad >= 0; pad--)
            {
                GUI.color = pad == 1 ? Color.black : hit ? Color.yellow : acquired ? Color.cyan : Color.white;
                float gap = hit ? 8 : 5;
                float width = 2 + pad * 2;
                float length = 6 + pad * 2;
                Bar(-1-pad, -1-pad, width, width);
                Bar(gap-pad, -1-pad, length, width);
                Bar(-gap-6-pad, -1-pad, length, width);
                Bar(-1-pad, gap-pad, width, length);
                Bar(-1-pad, -gap-6-pad, width, length);
            }
            GUI.color = saved;
        }
    }
}
