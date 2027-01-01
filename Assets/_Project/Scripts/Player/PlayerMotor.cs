using UnityEngine;

namespace Project.Player
{
    [RequireComponent(typeof(CapsuleCollider), typeof(BalloonState))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        public PlayerControllerSettings settings;
        public BalloonState balloons;
        public CapsuleCollider capsule;
        public CoursePlatform[] platforms;
        public Transform spawn;
        public event System.Action Respawned;
        MovementState s, initial;
        readonly Collider[] overlaps = new Collider[16];
        static readonly Vector3 Up = Vector3.up;
        PlayerControllerSettings C => settings;
        float Height => s.low ? C.lowHeight : C.height;
        float Walkable => Mathf.Cos(C.slopeLimit * Mathf.Deg2Rad);
        public bool IsRespawning => s.respawnElapsed > 0 || s.position.y < C.killY ||
            (balloons.Count == 0 && C.autoRespawn && !s.respawnedEmpty);
        public float RespawnRemaining => IsRespawning ? Mathf.Max(0, C.respawnDelay - (float)s.respawnElapsed) : 0;
        public MovementState Capture()
        {
            s.balloons = balloons.Count;
            return s;
        }

        void Awake()
        {
            initial = new MovementState {
                position = transform.position, rotation = transform.rotation, aim = transform.forward,
                balloons = BalloonState.Maximum, groundNormal = Up
            };
            capsule.radius = C.radius;
            Restore(initial);
        }

        internal void RewardPop()
        {
            if (s.dartCooldown > 0 || IsRespawning) return;
            s.dartBoost = .6f;
            s.dartCooldown = 2;
        }

        public void Restore(MovementState state)
        {
            s = state;
            balloons.Apply(s.balloons, false);
            Sync();
        }

        void Sync()
        {
            capsule.height = Height;
            capsule.center = Up * (Height * .5f);
            transform.SetPositionAndRotation(s.position, s.rotation);
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
        static float Tick(float value, float dt) => Mathf.Max(0, value - dt);

        public void Simulate(in PlayerInputSnapshot input, float dt, bool replay = false)
        {
            if (dt <= 0) return;
            if (input.setCount && !IsRespawning) balloons.Apply(input.count, !replay);
            s.balloons = balloons.Count;
            if (s.balloons > 0) s.respawnedEmpty = false;
            if (IsRespawning)
            {
                s.velocity = Vector3.zero;
                s.aiming = false;
                s.respawnElapsed += dt;
                if (s.respawnElapsed < C.respawnDelay) return;
            }
            if (input.reset || s.respawnElapsed > 0)
            {
                s = initial;
                if (spawn) s.position = spawn.position;
                if (C.refill) balloons.Apply(BalloonState.Maximum, !replay);
                s.balloons = balloons.Count;
                s.respawnedEmpty = s.balloons == 0;
                Sync();
                if (!replay) Respawned?.Invoke();
                return;
            }

            if (input.aim.sqrMagnitude > 1e-6f) s.aim = input.aim.normalized;
            s.aiming = input.aiming;
            s.dartCooldown = Tick(s.dartCooldown, dt);
            s.dartBoost = Tick(s.dartBoost, dt);
            s.lockTime = Tick(s.lockTime, dt);
            s.diveDelay = Tick(s.diveDelay, dt);
            s.slideDelay = Tick(s.slideDelay, dt);
            s.autoSlide = Tick(s.autoSlide, dt);
            s.buffer = input.jumpPressed ? Mathf.Max(dt, C.buffer) : Tick(s.buffer, dt);
            s.coyote = Tick(s.coyote, dt);
            Carry();
            Depenetrate();
            if (!s.grounded && s.velocity.y <= 0 && s.mode != MovementMode.Dive)
                Ground(C.skin * 2);

            var p = C.Profile(s.balloons);
            Vector3 wish = Vector3.ClampMagnitude(Flat(input.move), 1);
            Vector3 h = Flat(s.velocity);
            float y = s.velocity.y;
            bool diving = s.mode == MovementMode.Dive;
            bool sliding = s.grounded && (input.slide || s.autoSlide > 0) &&
                h.magnitude >= (s.mode == MovementMode.Slide ? C.slideExit : C.slideEntry);
            if (sliding || diving) s.low = true;
            else if (s.low && Clear(s.position, C.height)) s.low = false;

            if (s.grounded)
            {
                y = 0;
                if (sliding)
                {
                    h = Steer(h, wish, C.slideTurn * dt);
                    h += Flat(Vector3.ProjectOnPlane(-Up, s.groundNormal)) * (C.slideGravity * dt);
                    h = Vector3.MoveTowards(h, Vector3.zero, p.slideDrag * dt);
                }
                else if (wish.sqrMagnitude == 0)
                    h = Vector3.MoveTowards(h, Vector3.zero, (p.braking + h.magnitude * C.friction) * dt);
                else
                {
                    float speed = h.magnitude;
                    // Only raise the ground running target. Never add to dive or wall momentum.
                    float target = (p.speed + (s.dartBoost > 0 ? 1.5f : 0)) * wish.magnitude;
                    float change = speed > target ? C.overspeedDrag : p.acceleration;
                    h = Steer(h, wish, C.turn * dt);
                    h = (h == Vector3.zero ? wish.normalized : h.normalized) *
                        Mathf.MoveTowards(speed, target, change * dt);
                }
            }
            else if (wish.sqrMagnitude > 0)
            {
                if (s.lockTime > 0 && Vector3.Dot(wish, s.lastWall) < 0)
                    wish = Vector3.ProjectOnPlane(wish, s.lastWall);
                float control = diving ? C.diveControl : 1;
                h = Steer(h, wish, p.airControl * control * dt);
                float gain = Mathf.Min(p.airAcceleration * control * dt,
                    Mathf.Max(0, p.speed - h.magnitude));
                h += wish * gain;
            }

            bool launched = false;
            bool startedDive = false;
            if (s.balloons == 0) s.buffer = 0;
            if (s.buffer > 0 && s.CanJump)
            {
                y = Mathf.Sqrt(2 * p.jumpHeight * p.riseGravity);
                if (sliding && s.slideDelay <= 0 && Clear(s.position, C.height))
                {
                    h += h.normalized * C.slideBonus;
                    s.slideDelay = C.slideCooldown;
                }
                launched = s.cuttable = true;
            }
            else if (s.buffer > 0 && TryWall(out var normal))
            {
                h = Vector3.ProjectOnPlane(h, normal) * C.wallCarry +
                    (normal + Vector3.ProjectOnPlane(wish, normal) * C.wallInfluence) * p.wallSpeed;
                y = C.wallLift;
                s.lastWall = normal;
                s.lockTime = C.wallLock;
                launched = true;
                s.cuttable = false;
            }
            else if (input.dive && s.CanDive)
            {
                Vector3 dir = wish != Vector3.zero ? wish.normalized : Flat(s.aim).normalized;
                if (dir == Vector3.zero) dir = s.rotation * Vector3.forward;
                if (s.lockTime > 0 && Vector3.Dot(dir, s.lastWall) < 0)
                    dir = s.lastWall;
                h = dir * Mathf.Max(h.magnitude, p.diveSpeed);
                y = y * C.diveCarry + C.diveLift;
                s.spentDive = startedDive = launched = s.low = true;
                s.diveDelay = C.diveCooldown;
                s.cuttable = false;
            }
            if (launched)
            {
                s.buffer = s.coyote = s.autoSlide = 0;
                s.grounded = false;
                diving = startedDive;
            }
            if (s.cuttable && !input.jumpHeld)
            {
                if (y > 0 && s.balloons > 0) y *= C.cut;
                s.cuttable = false;
            }
            float excess = Mathf.Max(0, h.magnitude - C.softLimit);
            h = Vector3.ClampMagnitude(h, Mathf.Min(C.hardLimit,
                h.magnitude - excess * Mathf.Clamp01(C.softDrag * dt)));
            Vector3 facing = input.aiming ? Flat(input.aim) : h;
            if (facing.sqrMagnitude > 1e-6f)
                s.rotation = Quaternion.RotateTowards(s.rotation, Quaternion.LookRotation(facing), C.faceRate * dt);

            bool walking = s.grounded;
            float dy = 0;
            if (!walking)
            {
                float next = y - (y > 0 ? p.riseGravity : p.fallGravity) * dt;
                // Approach a newly lower terminal speed without a velocity discontinuity.
                next = y < -p.terminal ? Mathf.Min(-p.terminal, y + p.fallGravity * dt) : Mathf.Max(-p.terminal, next);
                dy = (y + next) * .5f * dt;
                y = next;
            }
            s.velocity = h + Up * y;
            s.mode = diving ? MovementMode.Dive : sliding ? MovementMode.Slide : MovementMode.Air;
            Vector3 motion = walking ? Along(h, s.groundNormal) * dt : h * dt + Up * dy;
            stepped = false;
            Sweep(motion, walking);
            s.grounded = false;
            s.platformId = 0;
            if (walking && (stepped || SupportsFoot(h)))
            {
                s.grounded = true;
                s.groundNormal = Up;
            }
            else if (walking || (s.velocity.y <= 0 && !launched))
                Ground(walking ? C.snap : C.skin * 2);
            if (s.grounded)
            {
                if (diving) s.autoSlide = C.landingSlide;
                s.mode = sliding || diving ? MovementMode.Slide : s.low ? MovementMode.Crouch : MovementMode.Run;
            }
            else
            {
                if (walking) s.coyote = C.coyote;
                s.mode = diving && s.spentDive ? MovementMode.Dive : MovementMode.Air;
                s.groundNormal = Up;
            }
            Sync();
        }

        static Vector3 Steer(Vector3 v, Vector3 wish, float radians)
        {
            if (wish.sqrMagnitude < 1e-6f || v.sqrMagnitude < 1e-6f) return v;
            float angle = Vector3.SignedAngle(v, wish, Up);
            float limit = radians * Mathf.Rad2Deg;
            return Quaternion.AngleAxis(Mathf.Clamp(angle, -limit, limit), Up) * v;
        }

        static Vector3 Along(Vector3 v, Vector3 n) =>
            (v - Up * (Vector3.Dot(v, n) / n.y)).normalized * v.magnitude;

        bool Cast(Vector3 pos, Vector3 dir, float distance, out RaycastHit hit) =>
            Physics.CapsuleCast(pos + Up * C.radius, pos + Up * (Height - C.radius),
                C.radius, dir, out hit, distance, C.solids, QueryTriggerInteraction.Ignore);

        bool Clear(Vector3 pos, float height) =>
            !Physics.CheckCapsule(pos + Up * C.radius, pos + Up * (height - C.radius),
                C.radius, C.solids, QueryTriggerInteraction.Ignore);

        void Depenetrate()
        {
            int count = Physics.OverlapCapsuleNonAlloc(s.position + Up * C.radius,
                s.position + Up * (Height - C.radius), C.radius, overlaps, C.solids, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; ++i)
            {
                var other = overlaps[i];
                if (Physics.ComputePenetration(capsule, s.position, s.rotation, other,
                    other.transform.position, other.transform.rotation, out var dir, out float depth))
                    s.position += dir * (depth + C.skin);
            }
        }

        bool stepped;

        void Sweep(Vector3 remaining, bool walking)
        {
            for (int i = 0; i < C.iterations && remaining.sqrMagnitude > 1e-10f; i++)
            {
                float length = remaining.magnitude;
                Vector3 dir = remaining / length;
                if (!Cast(s.position, dir, length + C.skin, out var hit))
                {
                    s.position += remaining;
                    break;
                }
                float travel = Mathf.Max(0, hit.distance - C.skin);
                s.position += dir * travel;
                remaining -= dir * travel;
                Vector3 n = hit.normal;
                if (n.y >= Walkable)
                {
                    remaining = Along(Flat(remaining), n);
                    if (s.velocity.y < 0) s.velocity.y = 0;
                    continue;
                }
                if (walking && n.y >= 0 && TryStep(Flat(remaining))) break;
                if (n.y < -Mathf.Sin(C.wallTilt * Mathf.Deg2Rad))
                {
                    if (s.velocity.y > 0) s.velocity.y = 0;
                    remaining.y = Mathf.Min(remaining.y, 0);
                }
                else
                {
                    n = Flat(n).normalized;
                    if (Vector3.Dot(s.velocity, n) < 0) s.velocity = Vector3.ProjectOnPlane(s.velocity, n);
                    remaining = Vector3.ProjectOnPlane(remaining, n);
                    if (walking) remaining.y = 0;
                    // A steep lip still blocks a vertical fall after wall clipping.
                    // Slide the descent out along the contact without turning forward speed into lift.
                    else if (hit.normal.y > 0 && remaining.y < 0)
                        remaining = Vector3.ProjectOnPlane(remaining, hit.normal);
                }
            }
        }

        // Keep the sole at tread height while the capsule centre crosses the lip.
        bool SupportsFoot(Vector3 h)
        {
            if (h.sqrMagnitude < 1e-6f) return false;
            Vector3 toe = s.position + h.normalized * C.radius + Up * C.skin;
            return Physics.Raycast(toe, -Up, out var hit, C.skin * 3, C.solids, QueryTriggerInteraction.Ignore)
                && hit.normal.y > .9999f && !hit.collider.TryGetComponent<CoursePlatform>(out _)
                && Mathf.Abs(hit.distance - C.skin * 2) < C.skin * .1f;
        }

        bool TryStep(Vector3 move)
        {
            if (move.sqrMagnitude < 1e-8f || Cast(s.position, Up, C.step, out _)) return false;
            Vector3 top = s.position + Up * C.step;
            if (Cast(top, move.normalized, move.magnitude + C.skin, out _)) return false;
            if (!Cast(top + move, -Up, C.step + C.skin, out var floor)) return false;
            if (floor.normal.y <= 0) return false;
            // Require a tread ahead to distinguish a stair lip from a steep incline.
            if (!Physics.Raycast(top + move + move.normalized * C.radius, -Up, out var tread,
                C.step + C.skin, C.solids, QueryTriggerInteraction.Ignore) || tread.normal.y < Walkable) return false;
            s.position = top + move - Up * Mathf.Max(0, Mathf.Min(tread.distance, floor.distance) - C.skin);
            stepped = true;
            return true;
        }

        void Ground(float range)
        {
            if (!Cast(s.position, -Up, range + C.skin, out var floor) || floor.normal.y < Walkable) return;
            s.position += Up * (C.skin - floor.distance);
            s.groundNormal = floor.normal;
            s.grounded = true;
            s.velocity.y = 0;
            s.lastWall = Vector3.zero;
            s.lockTime = 0;
            s.spentDive = s.cuttable = false;
            if (s.balloons > 0 && floor.normal.y > .99f &&
                floor.collider.TryGetComponent<BalloonCrown>(out var crown))
            {
                s.velocity.y = crown.LaunchSpeed(s.balloons, C.Profile(s.balloons).riseGravity);
                s.grounded = false;
                s.mode = MovementMode.Air;
                s.buffer = s.coyote = s.autoSlide = 0;
                return;
            }
            if (floor.collider.TryGetComponent<CoursePlatform>(out var platform))
            {
                s.platformId = platform.platformId;
                s.platformWorld = s.position;
                s.platformPoint = platform.transform.InverseTransformPoint(s.position);
            }
        }

        void Carry()
        {
            if (s.platformId == 0) return;
            foreach (var platform in platforms)
                if (platform && platform.platformId == s.platformId)
                {
                    Sweep(platform.transform.TransformPoint(s.platformPoint) - s.platformWorld, false);
                    break;
                }
        }

        public bool TryWall(out Vector3 normal)
        {
            normal = Vector3.zero;
            if (IsRespawning || s.grounded || s.balloons == 0) return false;
            Vector3 centre = s.position + Up * (Height * .5f);
            float nearest = C.radius + C.wallReach;
            int count = Physics.OverlapSphereNonAlloc(centre, nearest, overlaps, C.solids, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var collider = overlaps[i];
                Vector3 delta;
                if (collider is MeshCollider mesh && !mesh.convex || collider is TerrainCollider)
                {
                    // ClosestPoint only supports primitives and convex meshes.
                    delta = Vector3.zero;
                    float distance = nearest;
                    for (int j = 0; j < 8; j++)
                    {
                        var ray = new Ray(centre, Quaternion.AngleAxis(j * 45, Up) * Vector3.forward);
                        if (!collider.Raycast(ray, out var hit, distance)) continue;
                        distance = hit.distance;
                        delta = hit.normal * distance;
                    }
                }
                else delta = centre - collider.ClosestPoint(centre);
                Vector3 n = delta.normalized;
                if (delta.magnitude > nearest || n == Vector3.zero ||
                    Mathf.Abs(n.y) > Mathf.Sin(C.wallTilt * Mathf.Deg2Rad)) continue;
                n = Flat(n).normalized;
                if (s.lastWall != Vector3.zero && Vector3.Angle(n, s.lastWall) < C.wallChange) continue;
                nearest = delta.magnitude;
                normal = n;
            }
            return normal != Vector3.zero;
        }
    }
}
