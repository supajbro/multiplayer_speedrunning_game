using System;
using UnityEngine;

namespace Project.Player
{
    public sealed class BalloonState : MonoBehaviour
    {
        public const int Maximum = 3;
        public int Count { get; private set; } = Maximum;
        public event Action<int> CountChanged;
        public event Action AllBalloonsLost;
        public void AddBalloon() => SetBalloonCount(Count + 1);
        public void PopBalloon() => SetBalloonCount(Count - 1);
        public void RestoreBalloons() => SetBalloonCount(Maximum);
        public void SetBalloonCount(int value) => Apply(value, true);

        internal void Apply(int value, bool publish)
        {
            value = Mathf.Clamp(value, 0, Maximum);
            if (Count == value) return;
            Count = value;
            if (!publish) return;
            CountChanged?.Invoke(value);
            if (value == 0) AllBalloonsLost?.Invoke();
        }
    }
}
