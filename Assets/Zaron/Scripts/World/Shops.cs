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
        public enum Trade { Smith, Potions, Materials, Relics, Peddler }

        public readonly Trade Kind;
        public readonly string Name;
        public readonly List<Offer> Stock = new List<Offer>();
        public readonly List<Offer> Swaps = new List<Offer>();
        /// <summary>Outra página ligada a este morador, como FORJA ou ALQUIMIA.</summary>
        public readonly string Craft;

        public Shop(Trade kind, string name, string craft)
        {
            Kind = kind;
            Name = name;
            Craft = craft;
        }

        public static Shop[] ForCity(RegionId city)
        {
            bool north = city == RegionId.Nevhara;
            return new[]
            {
                new Shop(Trade.Smith, north ? "Harl, o ferreiro" : "Dorvo, o ferreiro", "FORJA"),
                new Shop(Trade.Potions, north ? "Sefra, a alquimista" : "Ilsene, a alquimista", "ALQUIMIA"),
                new Shop(Trade.Potions, north ? "Mestre Oskan, dos elixires" : "Mestre Bruvo, dos elixires", "ALQUIMIA"),
                new Shop(Trade.Materials, north ? "Runa, a caçadora" : "Tova, a catadora", null),
                new Shop(Trade.Relics, north ? "Velka, a colecionadora" : "Ozren, o antiquário", null),
                new Shop(Trade.Peddler, north ? "Jorik, o viajante" : "Kael, o mascate", null)
            };
        }

        /// <summary>Monta o estoque conforme o nível do jogador e a cidade.</summary>
        public void Restock(int level, bool north)
        {
            Stock.Clear();
            Swaps.Clear();
            float luck = north ? 2.4f : 1.4f;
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
            Item item = Item.Roll(level, luck, slot);
            Stock.Add(new Offer { Title = item.Name, Text = item.Describe(), Price = Coins(item.Value * 3), Item = item });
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
