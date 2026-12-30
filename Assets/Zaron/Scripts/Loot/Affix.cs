// Os estáticos deste arquivo se refazem sozinhos ao iniciar o jogo.
#pragma warning disable UAL0010, UAL0013
using System.Collections.Generic;
using UnityEngine;

namespace Zaron
{
    /// <summary>Atributos que um equipamento pode ganhar no sorteio. A ordem vai para o jogo salvo: só acrescente no fim.</summary>
    public enum AffixKind { Damage, Life, Critical, CriticalDamage, Haste, Leech, Energy, Armor, Thorns, Hunter, Gold, Luck }

    /// <summary>Poder único de cada lendário. Muda o jeito de jogar, não só os números.</summary>
    public enum LegendPower { None, BellToll, DragonBite, SandThirst, ForgedSkin, Regrowth, DeadWind, ThreeHouses, ColdHeart, BlackSun, SoulReap, NightCrown }

    public class Affix
    {
        public AffixKind Kind;
        public int Amount;

        class Sheet
        {
            public string Text, Name;
            public int Low, High;
        }

        // Na ordem de AffixKind. Low e High são de um item Forjado.
        static readonly Sheet[] sheets =
        {
            new Sheet { Name = "Dano", Text = "+{0}% dano", Low = 3, High = 7 },
            new Sheet { Name = "Vida", Text = "+{0}% vida", Low = 3, High = 7 },
            new Sheet { Name = "Chance crítica", Text = "+{0}% crítico", Low = 1, High = 4 },
            new Sheet { Name = "Dano crítico", Text = "+{0}% dano crítico", Low = 8, High = 18 },
            new Sheet { Name = "Rapidez", Text = "+{0}% rapidez", Low = 2, High = 6 },
            new Sheet { Name = "Vida por morte", Text = "+{0}% vida por morte", Low = 1, High = 2 },
            new Sheet { Name = "Energia", Text = "+{0}% energia", Low = 5, High = 12 },
            new Sheet { Name = "Resistência", Text = "-{0}% dano sofrido", Low = 1, High = 4 },
            new Sheet { Name = "Espinhos", Text = "devolve {0}% ao apanhar", Low = 10, High = 25 },
            new Sheet { Name = "Caçador", Text = "+{0}% contra campeões e chefes", Low = 5, High = 12 },
            new Sheet { Name = "Ouro", Text = "+{0}% ouro", Low = 6, High = 16 },
            new Sheet { Name = "Sorte", Text = "+{0}% sorte", Low = 5, High = 14 }
        };

        static readonly string[] notes =
        {
            "Aumenta todo o dano que você causa.", "Aumenta a vida máxima.", "Chance de um golpe causar o dobro de dano.",
            "Soma ao dobro de dano dos golpes críticos.", "Ataques e magias mais rápidos. Limite de 50%.", "Cura parte da vida a cada inimigo derrotado.",
            "Mana, Fé e Espírito voltam mais rápido, e a Fúria sobe mais por golpe.", "Reduz o dano que você recebe.", "Quem bate em você recebe parte do seu dano de volta.",
            "Mais dano em campeões, inimigos grandes e chefes.", "Os monstros largam mais ouro.", "Aumenta a chance de caírem itens raros."
        };

        public static int Count { get { return sheets.Length; } }
        public static string NameOf(int kind) { return sheets[kind].Name; }
        public static string NoteOf(int kind) { return notes[kind]; }
        public static string RangeOf(int kind)
        {
            return Low(kind, Rarity.Forged) + " a " + High(kind, Rarity.Legendary);
        }

        static int Low(int kind, Rarity rarity) { return Mathf.Max(1, Mathf.RoundToInt(sheets[kind].Low * Quality(rarity))); }
        static int High(int kind, Rarity rarity) { return Mathf.Max(Low(kind, rarity), Mathf.RoundToInt(sheets[kind].High * Quality(rarity))); }
        static float Quality(Rarity rarity) { return 0.75f + 0.25f * (int)rarity; }

        public override string ToString() { return string.Format(sheets[(int)Kind].Text, Amount); }

        /// <summary>Quanto este atributo pesa na comparação entre itens, perto de 0,1.</summary>
        public float Weight { get { return 0.08f * Amount / sheets[(int)Kind].High + 0.02f; } }

        /// <summary>Gasto não tem nenhum; cada raridade acima ganha mais um. Sem repetir.</summary>
        public static List<Affix> Roll(Rarity rarity)
        {
            List<Affix> list = new List<Affix>();
            List<int> pool = new List<int>();
            for (int i = 0; i < sheets.Length; i++) pool.Add(i);
            for (int i = 0; i < (int)rarity; i++)
            {
                int pick = Random.Range(0, pool.Count);
                int kind = pool[pick];
                pool.RemoveAt(pick);
                list.Add(new Affix { Kind = (AffixKind)kind, Amount = Random.Range(Low(kind, rarity), High(kind, rarity) + 1) });
            }
            return list;
        }
    }
}
