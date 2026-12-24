// Os estáticos deste arquivo se refazem sozinhos ao iniciar o jogo.
#pragma warning disable UAL0010, UAL0013
using UnityEngine;

namespace Zaron
{
    public enum ItemSlot { Weapon, Armor, Relic }
    public enum Rarity { Worn, Forged, Runic, Divine }

    /// <summary>Materiais que os monstros soltam e os comerciantes vendem.</summary>
    public enum MaterialKind { Iron, Leather, Bone, Essence }

    public class Item
    {
        public ItemSlot Slot;
        public Rarity Rarity;
        public int Power;
        public string Name;

        static readonly string[] WeaponNames = { "Montante", "Cutelo", "Lâmina Longa", "Espada de Vigília" };
        static readonly string[] ArmorNames = { "Couraça", "Cota de Malha", "Manto Pesado", "Peitoral" };
        static readonly string[] RelicNames = { "Amuleto", "Talismã", "Anel de Osso", "Relicário" };
        public static readonly string[] MaterialNames = { "Ferro Negro", "Couro Grosso", "Osso Antigo", "Essência Sombria" };
        static readonly string[] Endings = { "", " de Ferro Negro", " das Cinzas", " do Deus Caído" };

        /// <summary>Quanto um comerciante paga por ele.</summary>
        public int Value
        {
            get { return Mathf.RoundToInt((6f + Power * (Slot == ItemSlot.Weapon ? 1.6f : Slot == ItemSlot.Armor ? 0.6f : 3f)) * (1f + 0.5f * (int)Rarity)); }
        }

        public string Describe()
        {
            string[] rarity = { "Gasto", "Forjado", "Rúnico", "Divino" };
            string effect = Slot == ItemSlot.Weapon ? "arma, +" + Power + " de dano"
                : Slot == ItemSlot.Armor ? "armadura, +" + Power + " de vida"
                : "artefato, +" + Power + "% de chance crítica e energia mais rápida";
            return rarity[(int)Rarity] + ": " + effect;
        }

        /// <summary>Sorteia um item. A sorte aumenta a chance das raridades altas.</summary>
        public static Item Roll(int level, float luck)
        {
            float roll = Random.value;
            return Roll(level, luck, roll < 0.42f ? ItemSlot.Weapon : roll < 0.84f ? ItemSlot.Armor : ItemSlot.Relic);
        }

        public static Item Roll(int level, float luck, ItemSlot slot)
        {
            Item item = new Item();
            item.Slot = slot;
            item.Rarity = PickRarity(Random.value, luck);
            item.Power = PowerFor(item.Slot, item.Rarity, level, Random.Range(0.85f, 1.15f));
            string[] names = item.Slot == ItemSlot.Weapon ? WeaponNames : item.Slot == ItemSlot.Armor ? ArmorNames : RelicNames;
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
            float basePower = slot == ItemSlot.Weapon ? 4f + 2f * level : slot == ItemSlot.Armor ? 12f + 7f * level : 4f + 0.35f * level;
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
