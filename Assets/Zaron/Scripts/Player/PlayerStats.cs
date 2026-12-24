using UnityEngine;

namespace Zaron
{
    /// <summary>Nível, equipamento, ouro, frascos e Fúria do jogador.</summary>
    [RequireComponent(typeof(Health))]
    public class PlayerStats : MonoBehaviour
    {
        public const int MaxPotions = 5;
        public const float MaxFury = 100f;
        const float PotionCooldown = 1f;

        public int Level { get; private set; }
        public int Xp { get; private set; }
        public int Gold { get; private set; }
        public int Potions { get; private set; }
        public float Fury { get; private set; }
        public Item Weapon { get; private set; }
        public Item Armor { get; private set; }

        public int XpToNext { get { return XpFor(Level); } }
        public int Damage { get { return 18 + 4 * (Level - 1) + (Weapon != null ? Weapon.Power : 0); } }
        public bool IsDead { get { return health.IsDead; } }
        public Health Health { get { return health; } }

        Health health;
        Hud hud;
        float nextPotion;

        void Awake()
        {
            health = GetComponent<Health>();
            Level = 1;
            Potions = 3;
            health.Setup(MaxHealthNow());
        }

        public void Setup(Hud display)
        {
            hud = display;
        }

        public static int XpFor(int level)
        {
            return 60 + 45 * (level - 1) + 10 * (level - 1) * (level - 1);
        }

        int MaxHealthNow()
        {
            return 110 + 14 * (Level - 1) + (Armor != null ? Armor.Power : 0);
        }

        public void AddXp(int amount)
        {
            Xp += amount;
            while (Xp >= XpToNext)
            {
                Xp -= XpToNext;
                Level++;
                health.ChangeMax(MaxHealthNow());
                health.Heal(health.Max);
                hud.Announce("NÍVEL " + Level, new Color(1f, 0.8f, 0.35f));
            }
        }

        public void AddGold(int amount)
        {
            Gold += amount;
            hud.Float("+" + amount + " ouro", transform.position + Vector3.up * 2.2f, new Color(1f, 0.8f, 0.3f), 26);
        }

        public bool AddPotion()
        {
            if (Potions >= MaxPotions) return false;
            Potions++;
            hud.Float("+1 frasco", transform.position + Vector3.up * 2.2f, new Color(1f, 0.35f, 0.35f), 26);
            return true;
        }

        /// <summary>Equipa se for melhor. Senão, vira ouro. O inventário virá depois.</summary>
        public void TakeItem(Item item)
        {
            Item current = item.Slot == ItemSlot.Weapon ? Weapon : Armor;
            if (current != null && item.Power <= current.Power)
            {
                AddGold(5 + item.Power);
                return;
            }

            if (item.Slot == ItemSlot.Weapon) Weapon = item;
            else
            {
                Armor = item;
                health.ChangeMax(MaxHealthNow());
            }
            string bonus = item.Slot == ItemSlot.Weapon ? " de dano" : " de vida";
            hud.Loot("Equipado: " + item.Name + "  +" + item.Power + bonus, Item.ColorOf(item.Rarity));
        }

        public void AddFury(float amount)
        {
            Fury = Mathf.Clamp(Fury + amount, 0f, MaxFury);
        }

        public bool SpendFury(float amount)
        {
            if (Fury < amount) return false;
            Fury -= amount;
            return true;
        }

        public void DrinkPotion()
        {
            if (Potions <= 0 || Time.time < nextPotion || health.IsDead || health.Fraction >= 1f) return;
            Potions--;
            nextPotion = Time.time + PotionCooldown;
            int amount = Mathf.RoundToInt(health.Max * 0.45f);
            health.Heal(amount);
            hud.Float("+" + amount, transform.position + Vector3.up * 2.2f, new Color(0.4f, 1f, 0.45f), 40);
        }

        /// <summary>Morrer custa 10% do ouro. Nível e equipamento ficam.</summary>
        public void OnRespawn()
        {
            Gold -= Gold / 10;
            Fury = 0f;
            Potions = Mathf.Max(Potions, 2);
            health.Refill();
        }
    }
}
