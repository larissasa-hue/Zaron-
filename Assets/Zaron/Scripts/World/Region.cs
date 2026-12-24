// Os estáticos deste arquivo se refazem sozinhos ao iniciar o jogo.
#pragma warning disable UAL0010, UAL0013
using UnityEngine;

namespace Zaron
{
    public enum RegionId { Valdrea, Orvhal, Swamp, Nevhara, Volcano }

    /// <summary>Um lugar do mapa: cidade segura ou região com hordas e chefe.</summary>
    public class Region
    {
        public RegionId Id;
        public string Name;
        public string Text;
        public bool City;
        /// <summary>Posição no mapa, de 0 a 1, a partir do canto superior esquerdo.</summary>
        public Vector2 MapPoint;
        /// <summary>Chefe que precisa cair para abrir o caminho. -1 = sempre aberto.</summary>
        public int LockedBy = -1;
        /// <summary>Quantas hordas de dificuldade a região já começa acima.</summary>
        public int Danger;
        public EnemyKind Small, Large, Boss;
        public Color Sky, Ambient, Mist;
        public float SkyStrength;

        public static readonly Region[] All =
        {
            new Region
            {
                Id = RegionId.Valdrea, Name = "Valdréa", City = true, MapPoint = new Vector2(0.488f, 0.586f),
                Text = "Cidade das lamparinas. Forja, alquimia, rituais e portal.",
                Sky = new Color(0.55f, 0.62f, 0.90f), SkyStrength = 0.72f, Ambient = new Color(0.16f, 0.16f, 0.21f), Mist = new Color(0.06f, 0.06f, 0.08f, 0.14f)
            },
            new Region
            {
                Id = RegionId.Orvhal, Name = "Catedral de Orvhal", MapPoint = new Vector2(0.322f, 0.430f),
                Text = "Ruínas onde o sino ainda toca. Chefe: Vharok, o Sino Partido.",
                Small = EnemyKind.Hollow, Large = EnemyKind.Penitent, Boss = EnemyKind.Vharok,
                Sky = new Color(0.50f, 0.62f, 0.95f), SkyStrength = 0.75f, Ambient = new Color(0.13f, 0.14f, 0.20f), Mist = new Color(0.05f, 0.065f, 0.10f, 0.20f)
            },
            new Region
            {
                Id = RegionId.Swamp, Name = "Brejo de Lamúria", MapPoint = new Vector2(0.254f, 0.771f), LockedBy = 0, Danger = 3,
                Text = "Lodo, menires e cantos na água. Chefe: Ysmera, a Mãe Afogada.",
                Small = EnemyKind.Drowned, Large = EnemyKind.Mirebound, Boss = EnemyKind.Ysmera,
                Sky = new Color(0.45f, 0.80f, 0.68f), SkyStrength = 0.68f, Ambient = new Color(0.11f, 0.16f, 0.15f), Mist = new Color(0.05f, 0.11f, 0.085f, 0.30f)
            },
            new Region
            {
                Id = RegionId.Nevhara, Name = "Nevhara", City = true, MapPoint = new Vector2(0.684f, 0.322f), LockedBy = 0,
                Text = "Cidade da neve eterna, no pé das montanhas do norte.",
                Sky = new Color(0.62f, 0.74f, 1f), SkyStrength = 0.70f, Ambient = new Color(0.17f, 0.19f, 0.26f), Mist = new Color(0.09f, 0.11f, 0.15f, 0.18f)
            },
            new Region
            {
                Id = RegionId.Volcano, Name = "Garganta de Karduun", MapPoint = new Vector2(0.752f, 0.625f), LockedBy = 1, Danger = 6,
                Text = "Rocha negra e rios de fogo. Chefe: Karduun, o Deus Forjado.",
                Small = EnemyKind.Charred, Large = EnemyKind.Smelter, Boss = EnemyKind.Karduun,
                Sky = new Color(1f, 0.52f, 0.36f), SkyStrength = 0.52f, Ambient = new Color(0.17f, 0.11f, 0.11f), Mist = new Color(0.12f, 0.045f, 0.02f, 0.22f)
            }
        };
    }
}
