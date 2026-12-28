// Os estáticos deste arquivo se refazem sozinhos ao iniciar o jogo.
#pragma warning disable UAL0010, UAL0013
using UnityEngine;

namespace Zaron
{
    public enum BossPower { None, Summon, Volley, Eruption, Breath }

    /// <summary>Ficha de cada tipo de inimigo. Para criar outro, copie um destes.</summary>
    public class EnemyKind
    {
        public string Name;
        /// <summary>Arquivo em Resources/Zaron/Modelos.</summary>
        public string Model;
        public RigStyle Style;
        public int Health;
        public int Damage;
        public int Xp;
        public float Speed;
        public float Scale = 1f;
        public float AttackRange = 1.7f;
        public float Windup = 0.42f;
        public float Recover = 0.75f;
        /// <summary>Golpe em área, com círculo vermelho no chão. Zero = golpe comum.</summary>
        public float SlamRadius;
        public bool Boss;
        public bool Winged;
        /// <summary>Boneco de treino: apanha, cai e mais nada.</summary>
        public bool Straw;
        public Color Tint = Color.white;
        /// <summary>Golpe especial e troféu, só para chefes.</summary>
        public BossPower Power;
        public int Index;
        public string Trophy;
        public string DeathText;
        /// <summary>Chance de derrubar equipamento e sorte da raridade.</summary>
        public float ItemChance;
        public float Luck = 1f;
        /// <summary>Família de sons: oco, bruto, chefe ou dragao.</summary>
        public string Voice = "oco";
        /// <summary>Número da fera em PetKind, ou -1. Feras não morrem: rendem-se.</summary>
        public int Beast = -1;
        /// <summary>Corpo mais largo que o normal, para criaturas de quatro patas.</summary>
        public float Girth = 1f;
        /// <summary>Texto do Códice.</summary>
        public string Text = "";
        /// <summary>Como aparece no Códice e nos avisos.</summary>
        public string Title { get { return Boss ? Name.Substring(0, 1) + Name.Substring(1).ToLower() : Name; } }

        public static readonly EnemyKind Hollow = new EnemyKind
        {
            Name = "Oco", Health = 40, Damage = 10, Xp = 11, Speed = 4.1f,
            Model = "Oco", Style = RigStyle.Hollow,
            ItemChance = 0.12f, Text = "Gente que rezou até esquecer o próprio nome. Fraco sozinho e perigoso em bando."
        };

        public static readonly EnemyKind Penitent = new EnemyKind
        {
            Name = "Penitente", Health = 150, Damage = 28, Xp = 42, Speed = 2.6f, Scale = 1.32f,
            AttackRange = 2.4f, Windup = 0.95f, Recover = 1.3f, SlamRadius = 3f,
            Model = "Penitente", Style = RigStyle.Brute,
            ItemChance = 0.55f, Luck = 1.5f, Voice = "bruto", Text = "Carrega a canga que escolheu. O golpe marca o chão de vermelho: saia do círculo."
        };

        public static readonly EnemyKind Vharok = new EnemyKind
        {
            Name = "VHAROK, O SINO PARTIDO", Health = 1100, Damage = 42, Xp = 260, Speed = 2.7f, Scale = 1.85f,
            AttackRange = 3.4f, Windup = 1.1f, Recover = 1.1f, SlamRadius = 4.6f, Boss = true,
            Model = "Vharok", Style = RigStyle.Brute,
            ItemChance = 1f, Luck = 2.5f, Power = BossPower.Summon, Index = 0, Trophy = "Bronze do Sino", DeathText = "O SINO SE CALOU", Voice = "chefe",
            Text = "Tocava o sino que acordava os deuses. Eles caíram, e ele continua tocando. Chama Ocos para ajudar."
        };

        public static readonly EnemyKind Drowned = new EnemyKind
        {
            Name = "Afogado", Health = 46, Damage = 11, Xp = 14, Speed = 3.6f,
            Model = "Oco", Style = RigStyle.Hollow, Tint = new Color(0.50f, 0.78f, 0.62f), ItemChance = 0.13f,
            Text = "Os filhos que o lodo levou. Voltam sempre que ouvem Ysmera cantar."
        };

        public static readonly EnemyKind Mirebound = new EnemyKind
        {
            Name = "Carrasco do Lodo", Health = 170, Damage = 28, Xp = 50, Speed = 2.5f, Scale = 1.36f,
            Model = "Penitente", Style = RigStyle.Brute, Tint = new Color(0.45f, 0.68f, 0.50f),
            AttackRange = 2.4f, Windup = 0.95f, Recover = 1.3f, SlamRadius = 3f, ItemChance = 0.55f, Luck = 1.6f, Voice = "bruto",
            Text = "Enforcava ladrões no brejo. Agora não separa mais os culpados dos outros."
        };

        public static readonly EnemyKind Charred = new EnemyKind
        {
            Name = "Calcinado", Health = 44, Damage = 13, Xp = 16, Speed = 4.5f,
            Model = "Oco", Style = RigStyle.Hollow, Tint = new Color(0.34f, 0.20f, 0.17f), ItemChance = 0.14f,
            Text = "Trabalhava na fornalha de Karduun. Corre porque ainda acha que está pegando fogo."
        };

        public static readonly EnemyKind Smelter = new EnemyKind
        {
            Name = "Fundidor", Health = 190, Damage = 32, Xp = 58, Speed = 2.7f, Scale = 1.4f,
            Model = "Penitente", Style = RigStyle.Brute, Tint = new Color(0.55f, 0.27f, 0.20f),
            AttackRange = 2.4f, Windup = 0.85f, Recover = 1.2f, SlamRadius = 3.1f, ItemChance = 0.6f, Luck = 1.8f, Voice = "bruto",
            Text = "Derrama metal quente em quem reclama do calor. Bate mais rápido que um Penitente."
        };

        public static readonly EnemyKind Ysmera = new EnemyKind
        {
            Name = "YSMERA, A MÃE AFOGADA", Health = 1000, Damage = 38, Xp = 330, Speed = 2.9f, Scale = 1.75f,
            Model = "Ysmera", Style = RigStyle.Caster, AttackRange = 3.2f, Windup = 1.0f, Recover = 1.0f, SlamRadius = 4.2f, Boss = true,
            ItemChance = 1f, Luck = 3f, Power = BossPower.Volley, Index = 1, Trophy = "Pérola Afogada", DeathText = "AS ÁGUAS SE FECHARAM", Voice = "chefe",
            Text = "Embala os filhos perdidos. Lança um anel de almas: passe pelos espaços entre elas."
        };

        public static readonly EnemyKind Karduun = new EnemyKind
        {
            Name = "KARDUUN, O DEUS FORJADO", Health = 1300, Damage = 48, Xp = 460, Speed = 2.8f, Scale = 1.9f,
            Model = "Karduun", Style = RigStyle.Brute, AttackRange = 3.6f, Windup = 1.05f, Recover = 1.0f, SlamRadius = 4.8f, Boss = true,
            ItemChance = 1f, Luck = 4f, Power = BossPower.Eruption, Index = 2, Trophy = "Coração de Magma", DeathText = "A FORNALHA ESFRIOU", Voice = "chefe",
            Text = "Um deus que se refez em ferro. O fogo dele nasce embaixo dos seus pés: não fique parado."
        };

        // ----- Bosque de Brumeth
        public static readonly EnemyKind Rootling = new EnemyKind
        {
            Name = "Raizeiro", Health = 44, Damage = 11, Xp = 13, Speed = 4.0f,
            Model = "Oco", Style = RigStyle.Hollow, Tint = new Color(0.52f, 0.60f, 0.32f), ItemChance = 0.13f,
            Text = "Dormiu debaixo da árvore errada. As raízes andam por ele."
        };

        public static readonly EnemyKind Barkhide = new EnemyKind
        {
            Name = "Lenhador Mudo", Health = 165, Damage = 28, Xp = 48, Speed = 2.6f, Scale = 1.36f,
            Model = "Penitente", Style = RigStyle.Brute, Tint = new Color(0.55f, 0.52f, 0.34f),
            AttackRange = 2.4f, Windup = 0.95f, Recover = 1.3f, SlamRadius = 3f, ItemChance = 0.55f, Luck = 1.6f, Voice = "bruto",
            Text = "Cortou uma árvore que falava. Ela parou de falar, e ele também."
        };

        public static readonly EnemyKind Bramorn = new EnemyKind
        {
            Name = "BRAMORN, O GALHO FAMINTO", Health = 1050, Damage = 40, Xp = 300, Speed = 2.9f, Scale = 1.8f,
            Model = "XamaM", Style = RigStyle.Caster, Tint = new Color(0.62f, 0.74f, 0.42f), AttackRange = 3.3f, Windup = 1.0f, Recover = 1.0f, SlamRadius = 4.3f, Boss = true,
            ItemChance = 1f, Luck = 3f, Power = BossPower.Summon, Index = 3, Trophy = "Semente Negra", DeathText = "O BOSQUE RESPIRA", Voice = "chefe",
            Text = "O primeiro xamã do bosque. Pediu para viver tanto quanto as árvores, e elas aceitaram. Chama Raizeiros."
        };

        // ----- Dunas de Sael
        public static readonly EnemyKind Sandworn = new EnemyKind
        {
            Name = "Sedento", Health = 45, Damage = 12, Xp = 16, Speed = 4.4f,
            Model = "Oco", Style = RigStyle.Hollow, Tint = new Color(0.95f, 0.76f, 0.48f), ItemChance = 0.14f,
            Text = "Morreu procurando água e continua procurando. Você tem bastante dela aí dentro."
        };

        public static readonly EnemyKind Tombguard = new EnemyKind
        {
            Name = "Guarda da Tumba", Health = 185, Damage = 31, Xp = 56, Speed = 2.7f, Scale = 1.4f,
            Model = "Penitente", Style = RigStyle.Brute, Tint = new Color(1.0f, 0.80f, 0.45f),
            AttackRange = 2.4f, Windup = 0.88f, Recover = 1.2f, SlamRadius = 3.1f, ItemChance = 0.6f, Luck = 1.8f, Voice = "bruto",
            Text = "Foi enterrado vivo com a rainha, e agradeceu."
        };

        public static readonly EnemyKind Nehrez = new EnemyKind
        {
            Name = "NEHREZ, A RAINHA DE AREIA", Health = 1150, Damage = 43, Xp = 390, Speed = 3.0f, Scale = 1.75f,
            Model = "Sacerdotisa", Style = RigStyle.Caster, Tint = new Color(1.0f, 0.78f, 0.45f), AttackRange = 3.3f, Windup = 0.95f, Recover = 1.0f, SlamRadius = 4.3f, Boss = true,
            ItemChance = 1f, Luck = 3.5f, Power = BossPower.Volley, Index = 4, Trophy = "Coroa de Vidro", DeathText = "A AREIA COBRIU O TRONO", Voice = "chefe",
            Text = "Mandou matar os quarenta irmãos e reinou sobre ninguém. Lança um anel de almas em volta de si."
        };

        // ----- Ninho de Vhalgaroth
        public static readonly EnemyKind Ashsworn = new EnemyKind
        {
            Name = "Jurado de Cinza", Health = 48, Damage = 14, Xp = 20, Speed = 4.6f,
            Model = "Oco", Style = RigStyle.Hollow, Tint = new Color(0.60f, 0.42f, 0.42f), ItemChance = 0.15f,
            Text = "Jurou proteger o ninho em troca de um lugar perto do fogo. Conseguiu."
        };

        public static readonly EnemyKind Brood = new EnemyKind
        {
            Name = "Cria de Escama", Health = 230, Damage = 36, Xp = 80, Speed = 3.6f, Scale = 0.85f, Girth = 1.9f,
            Model = "Dragao", Style = RigStyle.Dragon, Tint = new Color(0.72f, 0.80f, 0.62f),
            AttackRange = 2.5f, Windup = 0.8f, Recover = 1.1f, SlamRadius = 3f, ItemChance = 0.65f, Luck = 2.4f, Voice = "dragao",
            Text = "Dragão novo, com fome de tudo. De vez em quando deixa cair uma lágrima."
        };

        public static readonly EnemyKind Vhalgaroth = new EnemyKind
        {
            Name = "VHALGAROTH, O ÚLTIMO PRANTO", Health = 1550, Damage = 52, Xp = 700, Speed = 3.1f, Scale = 1.9f, Girth = 2f,
            Model = "Dragao", Style = RigStyle.Dragon, AttackRange = 4.6f, Windup = 1.05f, Recover = 1.05f, SlamRadius = 5.4f, Boss = true,
            ItemChance = 1f, Luck = 5f, Power = BossPower.Breath, Index = 5, Trophy = "Escama Chorada", DeathText = "O CÉU FICOU EM SILÊNCIO", Voice = "dragao",
            Text = "O mais velho dos dragões. Viu os deuses caírem e chora por eles. O fogo dele corre em linha reta: saia para o lado."
        };

        public static readonly EnemyKind Dummy = new EnemyKind
        {
            Name = "Boneco de treino", Health = 46, Damage = 0, Xp = 0, Speed = 0f, Model = "Boneco", Style = RigStyle.Hollow, Straw = true
        };

        // ----- Submundo
        public static readonly EnemyKind Shade = new EnemyKind
        {
            Name = "Sombra", Health = 52, Damage = 15, Xp = 22, Speed = 4.3f, Scale = 1.05f,
            Model = "Sombra", Style = RigStyle.Hollow, ItemChance = 0.22f, Luck = 2f, Voice = "sombra",
            Text = "O que sobra de quem foi esquecido duas vezes. Não pisa no chão."
        };

        public static readonly EnemyKind Gnawer = new EnemyKind
        {
            Name = "Roedor de Almas", Health = 60, Damage = 17, Xp = 26, Speed = 5.8f, Scale = 1.15f, Girth = 1.3f,
            Model = "FeraCao", Style = RigStyle.Dragon, Tint = new Color(0.42f, 0.28f, 0.34f), AttackRange = 1.9f, Windup = 0.4f, ItemChance = 0.22f, Luck = 2f, Voice = "fera",
            Text = "Um cão que ninguém enterrou. Caça em bando e chega antes dos outros."
        };

        public static readonly EnemyKind Demon = new EnemyKind
        {
            Name = "Carniceiro Chifrudo", Health = 240, Damage = 36, Xp = 85, Speed = 3.0f, Scale = 1.42f,
            Model = "Demonio", Style = RigStyle.Brute, AttackRange = 2.5f, Windup = 0.85f, Recover = 1.1f, SlamRadius = 3.2f, ItemChance = 0.75f, Luck = 2.8f, Voice = "bruto",
            Text = "Usa na cintura quem veio antes de você. Há espaço para mais um."
        };

        /// <summary>Guardião de cada camada. Usa a barra de chefe, mas não dá troféu nem abre caminho.</summary>
        public static readonly EnemyKind Archon = new EnemyKind
        {
            Name = "MORGAAL, ARCONTE DA NOITE", Health = 1050, Damage = 44, Xp = 260, Speed = 3.0f, Scale = 1.95f, Winged = true,
            Model = "Demonio", Style = RigStyle.Brute, Tint = new Color(0.62f, 0.48f, 0.85f), AttackRange = 3.6f, Windup = 1.0f, Recover = 1.0f, SlamRadius = 4.8f, Boss = true,
            ItemChance = 1f, Luck = 5f, Power = BossPower.Eruption, Index = 0, Trophy = "", DeathText = "A CAMADA É SUA", Voice = "chefe",
            Text = "Guarda a escada. Cada vez que cai, sobe outro igual da camada de baixo."
        };

        public static readonly EnemyKind[] Bosses = { Vharok, Ysmera, Karduun, Bramorn, Nehrez, Vhalgaroth };

        /// <summary>Todos, na ordem em que aparecem no Códice.</summary>
        public static readonly EnemyKind[] All =
        {
            Hollow, Penitent, Vharok, Rootling, Barkhide, Bramorn, Drowned, Mirebound, Ysmera,
            Sandworn, Tombguard, Nehrez, Charred, Smelter, Karduun, Ashsworn, Brood, Vhalgaroth, Shade, Gnawer, Demon, Archon
        };
    }
}
