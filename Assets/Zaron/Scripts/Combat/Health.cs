using System;
using UnityEngine;

namespace Zaron
{
    public class Health : MonoBehaviour
    {
        [SerializeField] int max = 100;

        public int Max { get { return max; } }
        public int Current { get; private set; }
        public bool IsDead { get { return Current <= 0; } }
        public float Fraction { get { return max > 0 ? (float)Current / max : 0f; } }
        /// <summary>Verdadeiro durante a esquiva.</summary>
        public bool Invulnerable { get; set; }

        public event Action Damaged;
        public event Action Died;

        void Awake()
        {
            Current = max;
        }

        public void Setup(int maxHealth)
        {
            max = Mathf.Max(1, maxHealth);
            Refill();
        }

        public void Refill()
        {
            Current = max;
            Invulnerable = false;
        }

        /// <summary>Devolve true se o golpe realmente causou dano.</summary>
        public bool TakeDamage(int amount)
        {
            if (IsDead || Invulnerable || amount <= 0) return false;
            Current = Mathf.Max(0, Current - amount);
            if (Damaged != null) Damaged();
            if (IsDead && Died != null) Died();
            return true;
        }
    }
}
