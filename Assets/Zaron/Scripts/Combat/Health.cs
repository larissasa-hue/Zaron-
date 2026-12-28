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

        /// <summary>Muda o dano antes de ele valer: armadura, escudo de mana, elixires.</summary>
        public Func<int, int> Filter { get; set; }

        public event Action<int> Damaged;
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

        /// <summary>Muda a vida máxima e ganha junto a diferença, sem curar o resto.</summary>
        public void ChangeMax(int maxHealth)
        {
            int gain = maxHealth - max;
            max = Mathf.Max(1, maxHealth);
            if (!IsDead) Current = Mathf.Clamp(Current + Mathf.Max(0, gain), 1, max);
        }

        public void Refill()
        {
            Current = max;
            Invulnerable = false;
        }

        public void Heal(int amount)
        {
            if (!IsDead) Current = Mathf.Min(max, Current + Mathf.Max(0, amount));
        }

        /// <summary>Tira vida sem ser golpe: não conta armadura e nunca mata.</summary>
        public void Lose(int amount) { if (!IsDead) Current = Mathf.Max(1, Current - amount); }

        /// <summary>Devolve true se o golpe realmente causou dano.</summary>
        public bool TakeDamage(int amount)
        {
            if (IsDead || Invulnerable || amount <= 0) return false;
            if (Filter != null) amount = Filter(amount);
            Current = Mathf.Max(0, Current - amount);
            if (Damaged != null) Damaged(amount);
            if (IsDead && Died != null) Died();
            return true;
        }
    }
}
