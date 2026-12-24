// Os estáticos deste arquivo se refazem sozinhos ao iniciar o jogo.
#pragma warning disable UAL0010, UAL0013
using UnityEngine;

namespace Zaron
{
    public enum HeroId { Warrior, Mage, Priestess, Shaman }

    /// <summary>Ficha de cada classe jogável: números, textos e títulos de evolução.</summary>
    public class HeroClass
    {
        public HeroId Id;
        public string Name;
        public string Model;
        /// <summary>Preenchido só quando a classe tem versão feminina.</summary>
        public string FemaleModel;
        public RigStyle Style = RigStyle.Caster;
        public string Description;
        public string SkillName, SkillText;
        public string PowerName, PowerText;
        public string Passive;
        public float SkillCost, PowerCost;
        public string Resource;
        public Color ResourceColor;
        public float Regen;
        public string[] Titles;
        public string[] FemaleTitles;

        public int Health, HealthPerLevel, Damage, DamagePerLevel;
        public float AttackRange = 10f;
        public float AttackDuration = 0.5f;
        public float HitMoment = 0.2f;

        public bool Ranged { get { return Style == RigStyle.Caster; } }

        /// <summary>Fase de evolução: muda nos níveis 5, 10 e 15. Cada fase dá 8% de dano e de vida.</summary>
        public static int StageFor(int level) { return level >= 15 ? 3 : level >= 10 ? 2 : level >= 5 ? 1 : 0; }
        public static readonly int[] StageLevels = { 1, 5, 10, 15 };

        public string TitleFor(int level, bool female)
        {
            return TitlesFor(female)[StageFor(level)];
        }

        public string[] TitlesFor(bool female)
        {
            return female && FemaleTitles != null ? FemaleTitles : Titles;
        }

        public static readonly HeroClass[] All =
        {
            new HeroClass
            {
                Id = HeroId.Mage, Name = "MAGO", Model = "Mago",
                Description = "Senhor do fogo, do gelo e do raio. Destrói grupos inteiros à distância e aguenta a luta sozinho.",
                Passive = "Escudo de Mana: a mana absorve 60% do dano recebido.",
                SkillName = "METEORO", SkillText = "Fogo do céu em área.",
                PowerName = "NOVA", PowerText = "Congela quem estiver em volta.",
                SkillCost = 38f, PowerCost = 32f, Resource = "Mana", ResourceColor = new Color(0.10f, 0.28f, 0.95f), Regen = 6f,
                Titles = new[] { "Mago", "Feiticeiro", "Mestre Elemental", "Arquimago das Tormentas" },
                Health = 84, HealthPerLevel = 10, Damage = 17, DamagePerLevel = 4, AttackDuration = 0.52f
            },
            new HeroClass
            {
                Id = HeroId.Priestess, Name = "SACERDOTISA", Model = "Sacerdotisa",
                Description = "Feiticeira divina. Mistura luz que queima em área com cura e aumento de vida.",
                Passive = "Graça: cada inimigo atingido devolve um pouco de vida.",
                SkillName = "JULGAR", SkillText = "Coluna de luz em área.",
                PowerName = "BÊNÇÃO", PowerText = "Cura e aumenta a vida máxima por 15 segundos.",
                SkillCost = 35f, PowerCost = 42f, Resource = "Fé", ResourceColor = new Color(0.95f, 0.66f, 0.18f), Regen = 6f,
                Titles = new[] { "Sacerdotisa", "Feiticeira Divina", "Voz da Aurora", "Santa do Último Sol" },
                Health = 96, HealthPerLevel = 12, Damage = 15, DamagePerLevel = 4, AttackDuration = 0.5f
            },
            new HeroClass
            {
                Id = HeroId.Shaman, Name = "XAMÃ", Model = "XamaM", FemaleModel = "XamaF",
                Description = "Magia negra e fantasmas. Os mortos lutam ao seu lado, e os ritos fortalecem corpo e magia.",
                Passive = "Caça espectral: os fantasmas perseguem o alvo.",
                SkillName = "LEGIÃO", SkillText = "Cinco fantasmas caçam os inimigos.",
                PowerName = "RITO", PowerText = "Mais dano, velocidade e defesa por 12 segundos.",
                SkillCost = 40f, PowerCost = 35f, Resource = "Espírito", ResourceColor = new Color(0.06f, 0.70f, 0.50f), Regen = 6f,
                Titles = new[] { "Xamã", "Invocador", "Senhor dos Espíritos", "Rei dos Ancestrais" },
                FemaleTitles = new[] { "Xamã", "Invocadora", "Senhora dos Espíritos", "Rainha dos Ancestrais" },
                Health = 100, HealthPerLevel = 12, Damage = 16, DamagePerLevel = 4, AttackDuration = 0.5f
            },
            new HeroClass
            {
                Id = HeroId.Warrior, Name = "GUERREIRO", Model = "Heroi", Style = RigStyle.Hero,
                Description = "Aço e fúria no meio da horda. Bate de perto e acerta vários inimigos por golpe.",
                Passive = "Fúria: cresce a cada golpe que acerta.",
                SkillName = "CICLONE", SkillText = "Gira a espada e corta todos em volta.",
                PowerName = "BRADO", PowerText = "Atordoa, cura e reduz o dano por 8 segundos.",
                SkillCost = 40f, PowerCost = 35f, Resource = "Fúria", ResourceColor = new Color(0.85f, 0.33f, 0.05f), Regen = 0f,
                Titles = new[] { "Vigia", "Sentinela", "Algoz dos Deuses", "Lâmina do Fim" },
                Health = 115, HealthPerLevel = 15, Damage = 18, DamagePerLevel = 4,
                AttackRange = 2.3f, AttackDuration = 0.42f, HitMoment = 0.16f
            }
        };
    }
}
