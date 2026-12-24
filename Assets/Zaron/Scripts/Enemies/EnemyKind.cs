// Os estáticos deste arquivo se refazem sozinhos ao iniciar o jogo.
#pragma warning disable UAL0010, UAL0013
using UnityEngine;

namespace Zaron
{
    public enum BossPower { None, Summon, Volley, Eruption }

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
        public Color Tint = Color.white;
        /// <summary>Golpe especial e troféu, só para chefes.</summary>
        public BossPower Power;
        public int Index;
        public string Trophy;
        public string DeathText;
        /// <summary>Chance de derrubar equipamento e sorte da raridade.</summary>
        public float ItemChance;
        public float Luck = 1f;

        public static readonly EnemyKind Hollow = new EnemyKind
        {
            Name = "Oco", Health = 40, Damage = 10, Xp = 11, Speed = 4.1f,
            Model = "Oco", Style = RigStyle.Hollow,
            ItemChance = 0.12f
        };

        public static readonly EnemyKind Penitent = new EnemyKind
        {
            Name = "Penitente", Health = 150, Damage = 28, Xp = 42, Speed = 2.6f, Scale = 1.32f,
            AttackRange = 2.4f, Windup = 0.95f, Recover = 1.3f, SlamRadius = 3f,
            Model = "Penitente", Style = RigStyle.Brute,
            ItemChance = 0.55f, Luck = 1.5f
        };

        public static readonly EnemyKind Vharok = new EnemyKind
        {
            Name = "VHAROK, O SINO PARTIDO", Health = 1100, Damage = 42, Xp = 260, Speed = 2.7f, Scale = 1.85f,
            AttackRange = 3.4f, Windup = 1.1f, Recover = 1.1f, SlamRadius = 4.6f, Boss = true,
            Model = "Vharok", Style = RigStyle.Brute,
            ItemChance = 1f, Luck = 2.5f, Power = BossPower.Summon, Index = 0, Trophy = "Bronze do Sino", DeathText = "O SINO SE CALOU"
        };

        public static readonly EnemyKind Drowned = new EnemyKind
        {
            Name = "Afogado", Health = 46, Damage = 11, Xp = 14, Speed = 3.6f,
            Model = "Oco", Style = RigStyle.Hollow, Tint = new Color(0.50f, 0.78f, 0.62f), ItemChance = 0.13f
        };

        public static readonly EnemyKind Mirebound = new EnemyKind
        {
            Name = "Carrasco do Lodo", Health = 170, Damage = 28, Xp = 50, Speed = 2.5f, Scale = 1.36f,
            Model = "Penitente", Style = RigStyle.Brute, Tint = new Color(0.45f, 0.68f, 0.50f),
            AttackRange = 2.4f, Windup = 0.95f, Recover = 1.3f, SlamRadius = 3f, ItemChance = 0.55f, Luck = 1.6f
        };

        public static readonly EnemyKind Charred = new EnemyKind
        {
            Name = "Calcinado", Health = 44, Damage = 13, Xp = 16, Speed = 4.5f,
            Model = "Oco", Style = RigStyle.Hollow, Tint = new Color(0.34f, 0.20f, 0.17f), ItemChance = 0.14f
        };

        public static readonly EnemyKind Smelter = new EnemyKind
        {
            Name = "Fundidor", Health = 190, Damage = 32, Xp = 58, Speed = 2.7f, Scale = 1.4f,
            Model = "Penitente", Style = RigStyle.Brute, Tint = new Color(0.55f, 0.27f, 0.20f),
            AttackRange = 2.4f, Windup = 0.85f, Recover = 1.2f, SlamRadius = 3.1f, ItemChance = 0.6f, Luck = 1.8f
        };

        public static readonly EnemyKind Ysmera = new EnemyKind
        {
            Name = "YSMERA, A MÃE AFOGADA", Health = 1000, Damage = 38, Xp = 330, Speed = 2.9f, Scale = 1.75f,
            Model = "Ysmera", Style = RigStyle.Caster, AttackRange = 3.2f, Windup = 1.0f, Recover = 1.0f, SlamRadius = 4.2f, Boss = true,
            ItemChance = 1f, Luck = 3f, Power = BossPower.Volley, Index = 1, Trophy = "Pérola Afogada", DeathText = "AS ÁGUAS SE FECHARAM"
        };

        public static readonly EnemyKind Karduun = new EnemyKind
        {
            Name = "KARDUUN, O DEUS FORJADO", Health = 1300, Damage = 48, Xp = 460, Speed = 2.8f, Scale = 1.9f,
            Model = "Karduun", Style = RigStyle.Brute, AttackRange = 3.6f, Windup = 1.05f, Recover = 1.0f, SlamRadius = 4.8f, Boss = true,
            ItemChance = 1f, Luck = 4f, Power = BossPower.Eruption, Index = 2, Trophy = "Coração de Magma", DeathText = "A FORNALHA ESFRIOU"
        };

        public static readonly EnemyKind[] Bosses = { Vharok, Ysmera, Karduun };
    }
}
