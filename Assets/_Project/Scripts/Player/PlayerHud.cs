using UnityEngine;
using UnityEngine.UI;

namespace Project.Player
{
    public sealed class PlayerHud : MonoBehaviour
    {
        public PlayerMotor motor;
        public Camera lens;
        public Canvas panel;
        public Text[] values;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        static readonly string[] Modes = { "Run", "Air", "Slide", "Dive", "Crouch" };
        static readonly string[] Profiles = { "P0", "P1", "P2", "P3" };
        static readonly string[] Numbers = new string[3001];
        void Awake()
        {
            if (Numbers[0] == null)
                for (int i = 0; i < Numbers.Length; i++) Numbers[i] = ((i-1500) * .1f).ToString("0.0");
        }
        static string Number(float value) => Numbers[Mathf.Clamp(Mathf.RoundToInt(value * 10) + 1500, 0, 3000)];
        void OnEnable() => panel.enabled = true;
        void OnDisable() => panel.enabled = false;
        void LateUpdate()
        {
            var s = motor.Capture();
            values[0].text = Number(new Vector2(s.velocity.x, s.velocity.z).magnitude);
            values[1].text = Number(s.velocity.y);
            values[2].text = Modes[(int)s.mode];
            values[3].text = s.grounded ? "Yes" : "No";
            values[4].text = Number(Vector3.Angle(Vector3.up, s.groundNormal));
            values[5].text = s.balloons switch { 0 => "0", 1 => "1", 2 => "2", _ => "3" };
            values[6].text = Profiles[s.balloons];
            values[7].text = s.CanJump || motor.TryWall(out _) ? "Ready" : "-";
            values[8].text = s.CanDive ? "Ready" : "-";
            values[9].text = Number(lens.fieldOfView);
        }
#endif
    }
}
