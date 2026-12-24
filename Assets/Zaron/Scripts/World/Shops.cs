// Os estáticos deste arquivo se refazem sozinhos ao iniciar o jogo.
#pragma warning disable UAL0010, UAL0013
using System;
using System.Collections.Generic;

namespace Zaron
{
    /// <summary>Uma linha da loja: o que se recebe e o que se paga.</summary>
    public class Offer
    {
        public string Title;
        public string Text;
        public Recipe Price;
        public Action<PlayerStats> Give;
        /// <summary>Se não for nulo, precisa de lugar na mochila e só pode ser comprado uma vez.</summary>
        public Item Item;
        public bool Sold;
    }

    /// <summary>Comerciante: vende, compra e troca. O estoque se renova a cada chegada à cidade.</summary>
    public class Shop
    {
        public enum Trade { Smith, Potions, Materials, Relics, Peddler, Weapons, Armors, Clothes, Mystics, Rarities }

        public readonly Trade Kind;
        public readonly string Name;
        public readonly List<Offer> Stock = new List<Offer>();
        public readonly List<Offer> Swaps = new List<Offer>();
        /// <summary>Outra página ligada a este morador, como FORJA ou ALQUIMIA.</summary>
        public readonly string Craft;

        /// <summary>m ou f, para o murmúrio da conversa.</summary>
        public readonly string Voice;

        Shop(Trade kind, string name, string voice, string craft = null)
        {
            Kind = kind;
            Name = name;
            Voice = voice;
            Craft = craft;
        }

        /// <summary>As onze lojas de cada cidade, sempre na mesma ordem.</summary>
        public static Shop[] ForCity(RegionId city)
        {
            // Nome em Valdréa, Nevhara e Azhkar.
            int at = city == RegionId.Nevhara ? 1 : city == RegionId.Azhkar ? 2 : 0;
            return new[]
            {
                new Shop(Trade.Smith, new[] { "Dorvo, o ferreiro", "Harl, o ferreiro", "Karsa, a ferreira" }[at], at == 2 ? "f" : "m", "FORJA"),
                new Shop(Trade.Potions, new[] { "Ilsene, a alquimista", "Sefra, a alquimista", "Nahla, a alquimista" }[at], "f", "ALQUIMIA"),
                new Shop(Trade.Potions, new[] { "Mestre Bruvo, dos elixires", "Mestre Oskan, dos elixires", "Mestre Zubair, dos elixires" }[at], "m", "ALQUIMIA"),
                new Shop(Trade.Materials, new[] { "Tova, a catadora", "Runa, a caçadora", "Hadia, a mineira" }[at], "f"),
                new Shop(Trade.Relics, new[] { "Ozren, o antiquário", "Velka, a colecionadora", "Orrin, o guardião" }[at], at == 1 ? "f" : "m"),
                new Shop(Trade.Peddler, new[] { "Kael, o mascate", "Jorik, o viajante", "Faruq, o mascate" }[at], "m"),
                new Shop(Trade.Weapons, new[] { "Bastien, das armas", "Torvald, das armas", "Rodric, das armas" }[at], "m"),
                new Shop(Trade.Armors, new[] { "Gorrim, das armaduras", "Ulfe, das armaduras", "Garrick, das armaduras" }[at], "m"),
                new Shop(Trade.Clothes, new[] { "Lisbela, a costureira", "Inga, a tecelã", "Soraya, a costureira" }[at], "f"),
                new Shop(Trade.Mystics, new[] { "Nuro, dos objetos místicos", "Ymir, dos objetos místicos", "Elzar, dos objetos místicos" }[at], "m"),
                new Shop(Trade.Rarities, new[] { "Madame Vésper, das raridades", "Isgrid, das raridades", "Dama Quill, das raridades" }[at], "f")
            };
        }

        /// <summary>Monta o estoque conforme o nível do jogador. tier: 0 Valdréa, 1 Nevhara, 2 Azhkar.</summary>
        public void Restock(int level, int tier)
        {
            Stock.Clear();
            Swaps.Clear();
            float luck = 1.4f + tier;
            switch (Kind)
            {
                case Trade.Smith:
                    AddGear(ItemSlot.Weapon, level, luck);
                    AddGear(ItemSlot.Armor, level, luck);
                    AddGear(UnityEngine.Random.value < 0.5f ? ItemSlot.Weapon : ItemSlot.Armor, level + 1, luck * 1.5f);
                    Sell("Ferro Negro x2", "Para machados, armas e armaduras.", 34, delegate(PlayerStats p) { p.AddMaterial(MaterialKind.Iron, 2); });
                    Swap("2 Ferro Negro", "Ele derrete o que você trouxer.", new Recipe("", 0, 0, 0, -1, 0, 0, 3, 1, 0), delegate(PlayerStats p) { p.AddMaterial(MaterialKind.Iron, 2); });
                    break;

                case Trade.Potions:
                    Sell("Frasco de vida", "Cura 45% da vida.", 22, delegate(PlayerStats p) { p.AddPotion(); });
                    Sell("Elixir da Força", "+30% de dano por 45 segundos.", 55, delegate(PlayerStats p) { p.GiveElixir(true); });
                    Sell("Elixir de Pedra", "30% menos dano recebido por 45 segundos.", 55, delegate(PlayerStats p) { p.GiveElixir(false); });
                    Sell("Flor-de-cinza x2", "Base de todas as receitas.", 26, delegate(PlayerStats p) { p.BuyHerbs(2); });
                    Swap("Elixir da Força", "Ossos moídos valem mais do que ouro aqui.", new Recipe("", 0, 1, 0, -1, 0, 0, 0, 4, 1), delegate(PlayerStats p) { p.GiveElixir(true); });
                    Swap("3 flores-de-cinza", "", new Recipe("", 0, 0, 0, -1, 0, 0, 0, 0, 2), delegate(PlayerStats p) { p.BuyHerbs(3); });
                    break;

                case Trade.Materials:
                    Sell("Ferro Negro", "Para machados, armas e armaduras.", 19, delegate(PlayerStats p) { p.AddMaterial(MaterialKind.Iron, 1); });
                    Sell("Couro Grosso", "Para armaduras e asas.", 16, delegate(PlayerStats p) { p.AddMaterial(MaterialKind.Leather, 1); });
                    Sell("Osso Antigo", "Para rituais e asas.", 12, delegate(PlayerStats p) { p.AddMaterial(MaterialKind.Bone, 1); });
                    Sell("Essência Sombria", "Para rituais, asas e o melhor machado.", 32, delegate(PlayerStats p) { p.AddMaterial(MaterialKind.Essence, 1); });
                    Sell("Estilhaço divino", "Pedaço de um deus. Quase tudo na forja pede.", 48, delegate(PlayerStats p) { p.BuyShards(1); });
                    Swap("1 Essência Sombria", "", new Recipe("", 0, 0, 0, -1, 0, 1, 1, 2, 0), delegate(PlayerStats p) { p.AddMaterial(MaterialKind.Essence, 1); });
                    Swap("3 Couro Grosso", "", new Recipe("", 0, 0, 0, -1, 0, 1, 0, 2, 0), delegate(PlayerStats p) { p.AddMaterial(MaterialKind.Leather, 3); });
                    break;

                case Trade.Relics:
                    for (int i = 0; i < 4; i++) AddGear(ItemSlot.Relic, level + i / 2, luck + i * 0.6f);
                    Swap("Artefato misterioso", "Rúnico ou melhor. Você só descobre depois.", new Recipe("", 0, 0, 5, -1, 0, 0, 0, 0, 4), delegate(PlayerStats p) { p.TakeItem(Item.Roll(p.Level + 1, 9f, ItemSlot.Relic)); });
                    break;

                case Trade.Weapons:
                case Trade.Armors:
                case Trade.Clothes:
                    ItemSlot slot = Kind == Trade.Weapons ? ItemSlot.Weapon : Kind == Trade.Armors ? ItemSlot.Armor : ItemSlot.Cloth;
                    // Dos comuns e baratos aos raros e caros.
                    for (int i = 0; i < 6; i++) AddGear(slot, level + i / 3, i < 2 ? 0.3f : luck * (0.6f + 0.35f * i));
                    int cloth = Kind == Trade.Clothes ? 3 : 0, metal = Kind == Trade.Clothes ? 0 : 3;
                    Swap("Peça rúnica ou divina", "Feita com o que você trouxer.", new Recipe("", 0, 0, 2, -1, 0, metal, 2 + cloth, 0, 1), delegate(PlayerStats p) { p.TakeItem(Item.Roll(p.Level + 1, 8f, slot)); });
                    break;

                case Trade.Mystics:
                    for (int i = 0; i < Catalog.Mystics.Length; i++)
                    {
                        MysticKind kind = (MysticKind)i;
                        Mystic entry = Catalog.Mystics[i];
                        Sell(entry.Name, entry.Effect, entry.Price, delegate(PlayerStats p) { p.GiveMystic(kind, 1); });
                    }
                    Swap("2 Frasco de Brasa", "", new Recipe("", 0, 1, 0, -1, 0, 1, 0, 2, 0), delegate(PlayerStats p) { p.GiveMystic(MysticKind.Ember, 2); });
                    Swap("2 Lanterna dos Mortos", "", new Recipe("", 0, 0, 0, -1, 0, 0, 0, 3, 2), delegate(PlayerStats p) { p.GiveMystic(MysticKind.Lantern, 2); });
                    break;

                case Trade.Rarities:
                    AddItem(Item.Legend(level + 1), 5);
                    for (int i = 0; i < 4; i++) AddItem(Item.Roll(level + 1, 7f), 4);
                    Swap("Lendário à sua sorte", "Ela fecha os olhos e escolhe por você.", new Recipe("", 0, 0, 10, -1, 0, 4, 4, 4, 8), delegate(PlayerStats p) { p.TakeItem(Item.Legend(p.Level + 1)); });
                    Swap("Lendário escolhido pelo dragão", "Uma lágrima abre a última caixa.", new Recipe("", 0, 0, 0, -1, 0, 0, 0, 0, 0, 1), delegate(PlayerStats p) { p.TakeItem(Item.Legend(p.Level + 3)); });
                    if (tier == 2) Sell("Lágrima de Dragão", "Ela não diz como conseguiu.", 1200, delegate(PlayerStats p) { p.AddMaterial(MaterialKind.Tear, 1); });
                    break;

                default:
                    AddGear(ItemSlot.Weapon, level + 1, luck * 2f);
                    Swap("1 estilhaço divino", "", new Recipe("", 0, 0, 0, -1, 0, 1, 1, 2, 0), delegate(PlayerStats p) { p.BuyShards(1); });
                    Swap("2 frascos de vida", "", new Recipe("", 0, 0, 0, -1, 0, 0, 2, 2, 0), delegate(PlayerStats p) { p.AddPotion(); p.AddPotion(); });
                    Swap("120 de ouro", "", new Recipe("", 0, 0, 2, -1, 0, 0, 0, 0, 1), delegate(PlayerStats p) { p.EarnGold(120); });
                    Swap("Equipamento rúnico ou divino", "Ele jura que não roubou de ninguém.", new Recipe("", 0, 0, 4, -1, 0, 4, 3, 0, 1), delegate(PlayerStats p) { p.TakeItem(Item.Roll(p.Level + 1, 9f)); });
                    break;
            }
        }

        void AddGear(ItemSlot slot, int level, float luck)
        {
            AddItem(Item.Roll(level, luck, slot), 3);
        }

        void AddItem(Item item, int markup)
        {
            Stock.Add(new Offer { Title = item.Name, Text = item.Describe(), Price = Coins(item.Value * markup), Item = item });
        }

        void Sell(string title, string text, int gold, Action<PlayerStats> give)
        {
            Stock.Add(new Offer { Title = title, Text = text, Price = Coins(gold), Give = give });
        }

        void Swap(string title, string text, Recipe price, Action<PlayerStats> give)
        {
            Swaps.Add(new Offer { Title = title, Text = text, Price = price, Give = give });
        }

        static Recipe Coins(int gold) { return new Recipe("", gold, 0, 0, -1, 0); }
    }
}
