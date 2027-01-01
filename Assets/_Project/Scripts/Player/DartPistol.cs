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
        internal enum Style { Local, Sprint, Kick, Glide }
        Style style;
        bool bot => style != Style.Local;
        bool finished, acquired;
        float BotRange => Mathf.Min(range, style == Style.Glide ? 50 : style == Style.Sprint ? 32 : 40);
        DartFeedback feedback;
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
            feedback = new DartFeedback(controls);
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
            feedback?.Reset();
            if (trail) trail.enabled = false;
        }

        internal void ResetRace(Style racer, float countdown)
        {
            style = racer;
            finished = acquired = false;
            Respawn();
            nextShot = Time.time + countdown;
            hitUntil = 0;
        }

        internal void Finish()
        {
            finished = true;
            tracking = null;
        }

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
            if (finished || controls.motor.IsRespawning || Balloons.Count == 0 || Time.timeScale == 0)
            {
                tracking = null;
                return;
            }
            if (bot)
            {
                TrackAndFire();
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

        void TrackAndFire()
        {
            // Scan along the running direction, independently of the weapon pose.
            var state = controls.motor.Capture();
            var origin = state.position + Vector3.up * (state.low ? .7f : 1.35f);
            var scan = new Ray(origin, state.rotation * Vector3.forward);
            var rival = FindTarget(scan, true, out int slot);
            if (tracking != rival)
            {
                tracking = rival;
                trackingSince = Time.time;
                botAim = scan.direction;
                if (tracking && !tracking.bot) tracking.feedback.Warn(origin);
            }
            if (!tracking) return;
            var desired = (tracking.View.targets[slot].position - origin).normalized;
            botAim = Vector3.Slerp(botAim, desired, 1 - Mathf.Exp(-9 * Time.deltaTime));
            if (Time.time < nextShot || Time.time - trackingSince < .35f) return;

            // Keep pulling the trigger through protection. Resolve the actual
            // aim ray with the same assist and occlusion checks as local fire.
            float spread = style == Style.Sprint ? 6 : style == Style.Kick ? 5 : 4.5f;
            if (state.low) spread += 2;
            if (tracking.controls.motor.Capture().low) spread += 4;
            Vector2 error = Random.insideUnitCircle * spread;
            var ray = new Ray(origin, Quaternion.LookRotation(botAim) *
                Quaternion.Euler(error.x, error.y, 0) * Vector3.forward);
            var hit = FindTarget(ray, false, out slot);
            Shoot(hit, slot, hit ? hit.View.targets[slot].position : ray.GetPoint(BotRange));
            nextShot = Time.time + shotInterval;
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
                    (Time.time < other.protectedUntil && !(ai && other == tracking))) continue;
                for (int i = 0; i < other.View.targets.Length; i++)
                {
                    if (!other.View.balloons[i].enabled) continue;
                    Vector3 point = other.View.targets[i].position;
                    Vector3 delta = point - ray.origin;
                    float depth = Vector3.Dot(delta, ray.direction);
                    float reach = bot ? BotRange : range;
                    if (depth <= 0 || delta.sqrMagnitude > reach * reach ||
                        Vector3.Dot(point - muzzle.position, ray.direction) <= 0) continue;
                    float miss = (delta - ray.direction * depth).magnitude;
                    float radius = ai ? depth * slope : Mathf.Min(2.4f, .36f + depth * slope);
                    if (miss > radius) continue;
                    // Prioritize actual intersections over near misses, then angular error.
                    float cost = ai ? delta.sqrMagnitude :
                        miss <= .27f ? depth / range : 1 + miss / radius;
                    if (ai && other == tracking) cost *= .25f;
                    if (ai && style == Style.Kick && other.Balloons.Count == 1) cost *= .3f;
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
                rival.protectedUntil = Time.time + .8f;
                controls.motor.RewardPop();
                rival.feedback.Pop(point, start, slot, !rival.bot);
                if (!bot && rival.Balloons.Count == 0) feedback.Elimination();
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
            feedback?.Draw(scale);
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
