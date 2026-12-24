using UnityEngine;

namespace Zaron
{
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
            ItemChance = 1f, Luck = 2.5f
        };
    }
}
