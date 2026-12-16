using System;
using UnityEngine;

namespace NeonArena
{
    public class Health : MonoBehaviour
    {
        public int Max { get; private set; }
        public int Current { get; private set; }
        public bool Invulnerable;

        public event Action<int> Damaged;  // uygulanan hasar
        public event Action Blocked;       // saldırı boşa gitti (ör. dodge)
        public event Action Died;

        public bool IsDead { get { return Current <= 0; } }

        public void Init(int max) { Max = max; Current = max; Invulnerable = false; }
        public void ResetHealth() { Current = Max; Invulnerable = false; }

        public void TakeDamage(int amount)
        {
            if (IsDead) return;
            if (Invulnerable)
            {
                if (Blocked != null) Blocked();
                return;
            }
            Current = Mathf.Max(0, Current - amount);
            Sfx.Play(Sfx.Hit);
            if (Damaged != null) Damaged(amount);
            if (Current == 0 && Died != null) Died();
        }
    }
}
