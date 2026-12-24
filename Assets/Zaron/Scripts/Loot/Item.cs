// Os estáticos deste arquivo se refazem sozinhos ao iniciar o jogo.
#pragma warning disable UAL0010, UAL0013
using UnityEngine;

namespace Zaron
{
    public enum ItemSlot { Weapon, Armor }
    public enum Rarity { Worn, Forged, Runic, Divine }

    public class Item
    {
        public ItemSlot Slot;
        public Rarity Rarity;
        public int Power;
        public string Name;

        static readonly string[] WeaponNames = { "Montante", "Cutelo", "Lâmina Longa", "Espada de Vigília" };
        static readonly string[] ArmorNames = { "Couraça", "Cota de Malha", "Manto Pesado", "Peitoral" };
        static readonly string[] Endings = { "", " de Ferro Negro", " das Cinzas", " do Deus Caído" };

        /// <summary>Sorteia um item. A sorte aumenta a chance das raridades altas.</summary>
        public static Item Roll(int level, float luck)
        {
            Item item = new Item();
            item.Slot = Random.value < 0.5f ? ItemSlot.Weapon : ItemSlot.Armor;
            item.Rarity = PickRarity(Random.value, luck);
            item.Power = PowerFor(item.Slot, item.Rarity, level, Random.Range(0.85f, 1.15f));
            string[] names = item.Slot == ItemSlot.Weapon ? WeaponNames : ArmorNames;
            item.Name = names[Random.Range(0, names.Length)] + Endings[(int)item.Rarity];
            return item;
        }

        /// <summary>roll de 0 a 1. Com luck 1: 2% divino, 10% rúnico, 28% forjado.</summary>
        public static Rarity PickRarity(float roll, float luck)
        {
            if (roll < 0.02f * luck) return Rarity.Divine;
            if (roll < 0.12f * luck) return Rarity.Runic;
            if (roll < 0.40f * luck) return Rarity.Forged;
            return Rarity.Worn;
        }

        public static int PowerFor(ItemSlot slot, Rarity rarity, int level, float variation)
        {
            float quality = 1f + 0.45f * (int)rarity;
            float basePower = slot == ItemSlot.Weapon ? 4f + 2f * level : 12f + 7f * level;
            return Mathf.Max(1, Mathf.RoundToInt(basePower * quality * variation));
        }

        public static Color ColorOf(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.Forged: return new Color(0.40f, 0.75f, 0.45f);
                case Rarity.Runic: return new Color(0.25f, 0.75f, 0.95f);
                case Rarity.Divine: return new Color(1.00f, 0.35f, 0.75f);
                default: return new Color(0.75f, 0.72f, 0.66f);
            }
        }
    }
}
