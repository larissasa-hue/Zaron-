// Os estáticos deste arquivo se refazem sozinhos ao iniciar o jogo.
#pragma warning disable UAL0010, UAL0013
using System.Collections.Generic;
using UnityEngine;

namespace Zaron
{
    public enum ItemSlot { Weapon, Armor, Relic, Cloth }
    public enum Rarity { Worn, Forged, Runic, Divine, Legendary }

    /// <summary>Materiais que os monstros soltam e os comerciantes vendem. A lágrima só vem dos dragões.</summary>
    public enum MaterialKind { Iron, Leather, Bone, Essence, Tear }

    public class Item
    {
        public ItemSlot Slot;
        public Rarity Rarity;
        public int Power;
        public string Name;
        /// <summary>Ficha do catálogo de onde ele saiu. É o que o Códice mostra.</summary>
        public ItemBase Base;
        /// <summary>Atributos sorteados. Quanto mais raro, mais atributos.</summary>
        public List<Affix> Affixes = new List<Affix>();

        public static readonly string[] MaterialNames = { "Ferro Negro", "Couro Grosso", "Osso Antigo", "Essência Sombria", "Lágrima de Dragão" };
        static readonly string[] Endings = { "", " de Ferro Negro", " das Cinzas", " do Deus Caído", "" };
        static readonly string[] RarityNames = { "Gasto", "Forjado", "Rúnico", "Divino", "LENDÁRIO" };

        /// <summary>Quanto um comerciante paga por ele.</summary>
        public int Value
        {
            get
            {
                float each = Slot == ItemSlot.Weapon ? 1.6f : Slot == ItemSlot.Armor ? 0.6f : Slot == ItemSlot.Relic ? 3f : 4f;
                return Mathf.RoundToInt((6f + Power * each) * (1f + 0.5f * (int)Rarity) * (1f + 0.1f * Affixes.Count));
            }
        }

        /// <summary>Nota que junta o número principal, os atributos e o poder. Serve para comparar.</summary>
        public float Score
        {
            get
            {
                float extra = Base.Power != LegendPower.None ? 0.25f : 0f;
                foreach (Affix affix in Affixes) extra += affix.Weight;
                return Power * (1f + extra);
            }
        }

        public string AffixText
        {
            get
            {
                List<string> parts = new List<string>();
                foreach (Affix affix in Affixes) parts.Add(affix.ToString());
                return string.Join("     ", parts.ToArray());
            }
        }

        /// <summary>Descrição completa: número, atributos e poder, uma linha para cada.</summary>
        public string Details()
        {
            return Describe() + (Affixes.Count > 0 ? "\n" + AffixText : "") + (Base.Power != LegendPower.None ? "\nPODER: " + Base.PowerText : "");
        }

        public void Reroll() { Affixes = Affix.Roll(Rarity); }

        public string Describe()
        {
            return RarityNames[(int)Rarity] + ": " + Effect(Slot, "+" + Power);
        }

        public static string Effect(ItemSlot slot, string amount)
        {
            switch (slot)
            {
                case ItemSlot.Weapon: return "arma, " + amount + " de dano";
                case ItemSlot.Armor: return "armadura, " + amount + " de vida";
                case ItemSlot.Cloth: return "roupa, " + amount + "% de velocidade";
                default: return "artefato, " + amount + "% de chance crítica e energia mais rápida";
            }
        }

        /// <summary>Sorteia um item. A sorte aumenta a chance das raridades altas.</summary>
        public static Item Roll(int level, float luck)
        {
            float roll = Random.value;
            return Roll(level, luck, roll < 0.34f ? ItemSlot.Weapon : roll < 0.66f ? ItemSlot.Armor : roll < 0.84f ? ItemSlot.Cloth : ItemSlot.Relic);
        }

        public static Item Roll(int level, float luck, ItemSlot slot)
        {
            // Com muita sorte, um lendário aparece no lugar do comum.
            if (luck >= 2f && Random.value < 0.006f * luck) return Legend(level, slot);
            ItemBase[] list = Catalog.Of(slot);
            return Make(list[Random.Range(0, list.Length)], PickRarity(Random.value, luck), level);
        }

        /// <summary>Um dos lendários daquele tipo.</summary>
        public static Item Legend(int level, ItemSlot slot)
        {
            int skip = Random.Range(0, Catalog.Legends.Length);
            for (int i = 0; i < Catalog.Legends.Length; i++)
            {
                ItemBase entry = Catalog.Legends[(i + skip) % Catalog.Legends.Length];
                if (entry.Slot == slot && !entry.Dark) return Make(entry, Rarity.Legendary, level);
            }
            return Make(Catalog.Legends[0], Rarity.Legendary, level);
        }

        public static Item Legend(int level)
        {
            ItemBase entry;
            do entry = Catalog.Legends[Random.Range(0, Catalog.Legends.Length)]; while (entry.Dark);
            return Make(entry, Rarity.Legendary, level);
        }

        /// <summary>Um dos lendários que só existem no Submundo.</summary>
        public static Item FromBelow(int level)
        {
            ItemBase entry;
            do entry = Catalog.Legends[Random.Range(0, Catalog.Legends.Length)]; while (!entry.Dark);
            return Make(entry, Rarity.Legendary, level);
        }

        static Item Make(ItemBase entry, Rarity rarity, int level)
        {
            return new Item
            {
                Base = entry, Slot = entry.Slot, Rarity = rarity,
                Name = entry.Name + Endings[(int)rarity],
                Power = Mathf.Max(1, Mathf.RoundToInt(PowerFor(entry.Slot, rarity, level, Random.Range(0.88f, 1.12f)) * entry.Factor)),
                Affixes = Affix.Roll(rarity)
            };
        }

        public SavedItem Save()
        {
            SavedItem saved = new SavedItem { Base = Base.Name, Rarity = (int)Rarity, Power = Power };
            foreach (Affix affix in Affixes)
            {
                saved.Affixes.Add((int)affix.Kind);
                saved.Amounts.Add(affix.Amount);
            }
            return saved;
        }

        /// <summary>Refaz um item salvo. Devolve null se a ficha dele não existe mais.</summary>
        public static Item Load(SavedItem saved)
        {
            ItemBase entry = Catalog.Find(saved.Base);
            if (entry == null || saved.Rarity < 0 || saved.Rarity >= Endings.Length) return null;
            Item item = new Item { Base = entry, Slot = entry.Slot, Rarity = (Rarity)saved.Rarity, Power = saved.Power, Name = entry.Name + Endings[saved.Rarity] };
            // Itens salvos antes dos atributos existirem voltam sem nenhum.
            if (saved.Affixes == null || saved.Amounts == null) return item;
            for (int i = 0; i < saved.Affixes.Count && i < saved.Amounts.Count; i++)
            {
                if (saved.Affixes[i] >= 0 && saved.Affixes[i] < Affix.Count) item.Affixes.Add(new Affix { Kind = (AffixKind)saved.Affixes[i], Amount = saved.Amounts[i] });
            }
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
            float basePower = slot == ItemSlot.Weapon ? 4f + 2f * level : slot == ItemSlot.Armor ? 12f + 7f * level : slot == ItemSlot.Relic ? 4f + 0.35f * level : 3f + 0.16f * level;
            return Mathf.Max(1, Mathf.RoundToInt(basePower * quality * variation));
        }

        public static Color ColorOf(Rarity rarity)
        {
            switch (rarity)
            {
                case Rarity.Forged: return new Color(0.40f, 0.75f, 0.45f);
                case Rarity.Runic: return new Color(0.25f, 0.75f, 0.95f);
                case Rarity.Divine: return new Color(1.00f, 0.35f, 0.75f);
                case Rarity.Legendary: return new Color(1.00f, 0.52f, 0.12f);
                default: return new Color(0.75f, 0.72f, 0.66f);
            }
        }
    }
}
