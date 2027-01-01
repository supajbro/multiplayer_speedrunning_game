using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace Project.Player
{
    public sealed class RooftopRun : MonoBehaviour
    {
        public PlayerMotor runner;
        public Transform start;
        public Transform[] gates;
        public Text readout;
        public bool skyCourse;

        sealed class Racer
        {
            public PlayerMotor motor;
            public DartPistol pistol;
            public Transform grid;
            public RooftopBot bot;
            public PlayerView view;
            public Text label;
            public string name;
            public int next, finish;
            public float progress;
        }

        readonly Racer[] field = new Racer[4];
        readonly Racer[] order = new Racer[4];
        // Deck coordinates in each sector's frame. Leave the racing lines open
        // for runners who want to keep their current speed and jump profile.
        Vector3[] PickupSites => skyCourse ? SkyRoute.Pickups : RooftopPickups;
        static readonly Vector3[] RooftopPickups =
        {
            new Vector3(-15, 0, 52),    // Express, past the slide duct
            new Vector3(-2, 0, 35),     // Technical run-up
            new Vector3(2, 3, 89),      // Crossing
            new Vector3(15, 0, 35),     // Roof launch
            new Vector3(15, 6.2f, 65)   // Roof 2
        };
        BalloonPickup[,] pickups;
        LocalPlayerInput local;
        Text standings;
        int ticks, rate;
        Transform rivals;

        void Start()
        {
            local = runner.GetComponent<LocalPlayerInput>();
            pickups = new BalloonPickup[gates.Length, PickupSites.Length];
            for (int sector = 0; sector < gates.Length; sector++)
                for (int i = 0; i < PickupSites.Length; i++)
                    pickups[sector, i] = new BalloonPickup(local.view, transform,
                        gates[sector].parent.TransformPoint(PickupSites[i]));
            rate = Mathf.RoundToInt(runner.settings.tickRate);
            field[0] = new Racer { motor = runner, pistol = runner.GetComponent<DartPistol>(), grid = start, name = "YOU" };
            rivals = new GameObject("Rivals").transform;
            rivals.SetParent(transform, false);
            // Configure clones before any local input, camera or listener can start.
            rivals.gameObject.SetActive(false);
            AddBot(1, "Sprint", "Grid 1", "#FF7777");
            AddBot(2, "Kick", "Grid 2", "#FFD35D");
            AddBot(3, "Glide", "Grid 4", "#72CFFF");
            rivals.gameObject.SetActive(true);

            standings = Instantiate(readout, readout.transform.parent);
            standings.name = "Standings";
            standings.alignment = TextAnchor.UpperRight;
            var rect = standings.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(-24, -76);
            rect.sizeDelta = new Vector2(340, 160);
            readout.rectTransform.sizeDelta = new Vector2(1040, 48);
            if (skyCourse) runner.Respawned += FaceNextSector;
            local.AfterTick += Tick;
            Restart();
        }

        void AddBot(int slot, string title, string grid, string tint)
        {
            var m = Instantiate(runner, rivals);
            m.name = title;
            var controls = m.GetComponent<LocalPlayerInput>();
            controls.enabled = false;
            controls.orbit.gameObject.SetActive(false);
            controls.hud.enabled = false;
            controls.hud.panel.gameObject.SetActive(false);
            controls.view.lens = local.view.lens;
            var label = Instantiate(readout, readout.transform.parent);
            label.name = title;
            label.fontSize = 18;
            label.text = $"<color={tint}>{title.ToUpperInvariant()}</color>";
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = label.rectTransform.pivot = Vector2.one * .5f;
            field[slot] = new Racer
            {
                motor = m, pistol = m.GetComponent<DartPistol>(), grid = start.parent.Find(grid), view = controls.view,
                bot = new RooftopBot(m, slot, skyCourse), label = label,
                name = $"<color={tint}>{title.ToUpperInvariant()}</color>"
            };
        }

        void FaceNextSector()
        {
            int next = field[0].next;
            if (next < gates.Length) local.FaceHeading(gates[next].parent.eulerAngles.y);
        }

        void OnDestroy()
        {
            if (!local) return;
            if (skyCourse && runner) runner.Respawned -= FaceNextSector;
            local.AfterTick -= Tick;
            local.HoldMovement = false;
        }

        void Restart()
        {
            ticks = -3 * rate;
            foreach (var pickup in pickups) pickup.Reset();
            local.HoldMovement = true;
            for (int i = 0; i < field.Length; i++)
            {
                var r = order[i] = field[i];
                r.next = r.finish = 0;
                r.progress = 0;
                r.motor.spawn = r.grid;
                r.pistol.ResetRace(r.bot != null, i == 0 ? 0 : 4 + i * .7f);
                r.motor.Restore(new MovementState
                {
                    position = r.grid.position, rotation = r.grid.rotation, aim = r.grid.forward,
                    groundNormal = Vector3.up, grounded = true, balloons = BalloonState.Maximum
                });
                r.bot?.BeginSector();
            }
            local.ResetView();
        }

        // The local input loop calls this once per motor step, independent of render FPS.
        void Tick()
        {
            if (++ticks <= 0)
            {
                local.HoldMovement = ticks < 0;
                return;
            }
            // Only the local runner collects. Bots use authored jump profiles.
            int sector = field[0].next;
            if (sector < gates.Length && !runner.IsRespawning && runner.balloons.Count < BalloonState.Maximum)
                for (int i = 0; i < PickupSites.Length; i++)
                    if (pickups[sector, i].TryCollect(runner)) break;

            foreach (var r in field)
            {
                if (r.finish > 0)
                {
                    // Let the motor brake and land past the line without changing the result.
                    var state = r.motor.Capture();
                    if (!state.grounded || state.velocity.sqrMagnitude > .001f)
                        r.motor.Simulate(default, 1f / rate);
                    continue;
                }
                var gate = gates[r.next];
                r.bot?.Step(gate.parent, r.next, 1f / rate);
                if (r.motor.IsRespawning) continue;
                Vector3 p = gate.InverseTransformPoint(r.motor.transform.position);
                r.progress = p.z;
                if (Mathf.Abs(p.x) > 21 || p.y < -.1f || p.y >= 25 || p.z < 0 || p.z >= 12) continue;
                r.motor.spawn = gate;
                r.next++;
                if (r.next == gates.Length)
                {
                    r.finish = ticks;
                    r.pistol.Finish();
                    if (r.bot == null) local.HoldMovement = true;
                }
                else
                {
                    r.bot?.BeginSector();
                    r.progress = gates[r.next].InverseTransformPoint(r.motor.transform.position).z;
                }
            }
        }

        static int Compare(Racer a, Racer b)
        {
            if (a.next != b.next) return b.next.CompareTo(a.next);
            return a.finish > 0 ? a.finish.CompareTo(b.finish) : b.progress.CompareTo(a.progress);
        }

        void LateUpdate()
        {
            if (Keyboard.current?.tKey.wasPressedThisFrame == true) Restart();
            var camera = local.orbit.lens;
            foreach (var r in field)
            {
                if (r.bot == null) continue;
                var s = r.motor.Capture();
                r.pistol.PoseBot(ref s);
                r.view.Present(s.position, s.rotation, s, Time.deltaTime);
                var screen = camera.WorldToScreenPoint(s.position + Vector3.up * 3.95f);
                r.label.enabled = !r.motor.IsRespawning && screen.z > 1 && screen.z < 55 && screen.y < Screen.height * .9f;
                if (r.label.enabled) r.label.transform.position = screen;
            }
            System.Array.Sort(order, Compare);
            var player = field[0];
            string status = player.finish > 0 ? "FINISH" : $"SECTOR  {player.next+1}/{gates.Length}";
            int time = player.finish > 0 ? player.finish : ticks;
            int rank = System.Array.IndexOf(order, player) + 1;
            readout.text = ticks < 0 ? $"READY   {Mathf.CeilToInt(-ticks / (float)rate)}     |     {runner.balloons.Count} BALLOONS" :
                $"{(ticks < rate ? "GO!     " : "")}{rank}/4     |     {status}     {time / (float)rate:00.00} s     |     {runner.balloons.Count} BALLOONS     |     T  RESTART";
            string rows = "";
            for (int i = 0; i < order.Length; i++)
            {
                var r = order[i];
                string result = r.finish > 0 ? $"{r.finish / (float)rate:00.00} s" :
                    r.motor.IsRespawning ? $"OUT  {Mathf.CeilToInt(r.motor.RespawnRemaining)}s" : $"S{r.next + 1}";
                rows += $"{i + 1}   {r.name}     {result}\n";
            }
            standings.text = rows;
        }
    }
}
