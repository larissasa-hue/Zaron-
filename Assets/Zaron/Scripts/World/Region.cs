// Os estáticos deste arquivo se refazem sozinhos ao iniciar o jogo.
#pragma warning disable UAL0010, UAL0013
using System.Collections.Generic;
using UnityEngine;

namespace Zaron
{
    public enum RegionId { Valdrea, Orvhal, Swamp, Nevhara, Volcano, Forest, Desert, Azhkar, Nest, Underworld, Refuge }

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
        /// <summary>Chão molhado, de 0 a 1: poças, umidade e reflexo das luzes.</summary>
        public float Wet;
        public string Music = "musica_campo", Ambience = "amb_vento";

        /// <summary>Quantos lugares existem, contando os que não estão no mapa.</summary>
        public const int Count = 11;

        /// <summary>Embaixo de tudo. Só se chega por uma fenda, e só se sai vencendo ou caindo.</summary>
        public static readonly Region Underworld = new Region
        {
            Id = RegionId.Underworld, Wet = 0.55f, Name = "Submundo", Danger = 5,
            Text = "O que os deuses jogaram fora. Fendas levam até aqui, e cada camada é pior e mais rica.",
            Small = EnemyKind.Shade, Large = EnemyKind.Demon, Boss = EnemyKind.Archon,
            Sky = new Color(0.72f, 0.42f, 0.95f), SkyStrength = 0.62f, Ambient = new Color(0.15f, 0.10f, 0.18f), Mist = new Color(0.10f, 0.035f, 0.11f, 0.30f), Music = "musica_trevas", Ambience = "amb_fogo"
        };

        /// <summary>A clareira do jogador, onde ele constrói a casa. Sem inimigos.</summary>
        public static readonly Region Refuge = new Region
        {
            Id = RegionId.Refuge, Wet = 0.12f, Name = "Refúgio",
            Text = "Uma clareira que ninguém reclamou. Construa sua casa aqui.",
            Sky = new Color(0.66f, 0.74f, 0.96f), SkyStrength = 1.0f, Ambient = new Color(0.20f, 0.21f, 0.24f), Mist = new Color(0.07f, 0.08f, 0.09f, 0.14f), Music = "musica_neve"
        };

        public static Region Of(RegionId id) { return id == RegionId.Underworld ? Underworld : id == RegionId.Refuge ? Refuge : All[(int)id]; }

        /// <summary>Estradas do mapa. Dá para ir a pé de uma ponta à outra.</summary>
        static readonly RegionId[,] roads =
        {
            { RegionId.Valdrea, RegionId.Orvhal }, { RegionId.Valdrea, RegionId.Swamp }, { RegionId.Valdrea, RegionId.Volcano },
            { RegionId.Valdrea, RegionId.Nevhara }, { RegionId.Valdrea, RegionId.Desert }, { RegionId.Orvhal, RegionId.Nevhara },
            { RegionId.Orvhal, RegionId.Forest }, { RegionId.Forest, RegionId.Nevhara }, { RegionId.Swamp, RegionId.Desert },
            { RegionId.Volcano, RegionId.Azhkar }, { RegionId.Nevhara, RegionId.Azhkar }, { RegionId.Azhkar, RegionId.Nest }
        };

        public static List<Region> RoadsFrom(RegionId place)
        {
            List<Region> list = new List<Region>();
            for (int i = 0; i < roads.GetLength(0); i++)
            {
                if (roads[i, 0] == place) list.Add(All[(int)roads[i, 1]]);
                else if (roads[i, 1] == place) list.Add(All[(int)roads[i, 0]]);
            }
            return list;
        }

        public static readonly Region[] All =
        {
            new Region
            {
                Id = RegionId.Valdrea, Wet = 0.85f, Name = "Valdréa", City = true, MapPoint = new Vector2(0.488f, 0.586f),
                Text = "Cidade das lamparinas. Forja, alquimia, rituais e portal.",
                Sky = new Color(0.55f, 0.62f, 0.90f), SkyStrength = 0.72f, Ambient = new Color(0.16f, 0.16f, 0.21f), Mist = new Color(0.06f, 0.06f, 0.08f, 0.14f), Music = "musica_cidade"
            },
            new Region
            {
                Id = RegionId.Orvhal, Wet = 0.4f, Name = "Catedral de Orvhal", MapPoint = new Vector2(0.322f, 0.430f),
                Text = "Ruínas onde o sino ainda toca. Chefe: Vharok, o Sino Partido.",
                Small = EnemyKind.Hollow, Large = EnemyKind.Penitent, Boss = EnemyKind.Vharok,
                Sky = new Color(0.50f, 0.62f, 0.95f), SkyStrength = 0.75f, Ambient = new Color(0.13f, 0.14f, 0.20f), Mist = new Color(0.05f, 0.065f, 0.10f, 0.20f)
            },
            new Region
            {
                Id = RegionId.Swamp, Wet = 1f, Name = "Brejo de Lamúria", MapPoint = new Vector2(0.254f, 0.771f), LockedBy = 0, Danger = 3,
                Text = "Lodo, menires e cantos na água. Chefe: Ysmera, a Mãe Afogada.",
                Small = EnemyKind.Drowned, Large = EnemyKind.Mirebound, Boss = EnemyKind.Ysmera,
                Sky = new Color(0.45f, 0.80f, 0.68f), SkyStrength = 0.68f, Ambient = new Color(0.11f, 0.16f, 0.15f), Mist = new Color(0.05f, 0.11f, 0.085f, 0.30f), Ambience = "amb_brejo"
            },
            new Region
            {
                Id = RegionId.Nevhara, Wet = 0.35f, Name = "Nevhara", City = true, MapPoint = new Vector2(0.684f, 0.322f), LockedBy = 0,
                Text = "Cidade da neve eterna, no pé das montanhas do norte.",
                Sky = new Color(0.62f, 0.74f, 1f), SkyStrength = 0.70f, Ambient = new Color(0.17f, 0.19f, 0.26f), Mist = new Color(0.09f, 0.11f, 0.15f, 0.18f), Music = "musica_neve"
            },
            new Region
            {
                Id = RegionId.Volcano, Name = "Garganta de Karduun", MapPoint = new Vector2(0.752f, 0.625f), LockedBy = 1, Danger = 6,
                Text = "Rocha negra e rios de fogo. Chefe: Karduun, o Deus Forjado.",
                Small = EnemyKind.Charred, Large = EnemyKind.Smelter, Boss = EnemyKind.Karduun,
                Sky = new Color(1f, 0.52f, 0.36f), SkyStrength = 0.52f, Ambient = new Color(0.17f, 0.11f, 0.11f), Mist = new Color(0.12f, 0.045f, 0.02f, 0.22f), Ambience = "amb_fogo"
            },
            new Region
            {
                Id = RegionId.Forest, Wet = 0.15f, Name = "Bosque de Brumeth", MapPoint = new Vector2(0.439f, 0.229f), LockedBy = 0, Danger = 2,
                Text = "Pinheiros velhos e raízes que andam. Chefe: Bramorn, o Galho Faminto.",
                Small = EnemyKind.Rootling, Large = EnemyKind.Barkhide, Boss = EnemyKind.Bramorn,
                Sky = new Color(0.62f, 0.78f, 0.88f), SkyStrength = 0.95f, Ambient = new Color(0.18f, 0.22f, 0.20f), Mist = new Color(0.07f, 0.10f, 0.08f, 0.28f)
            },
            new Region
            {
                Id = RegionId.Desert, Name = "Dunas de Sael", MapPoint = new Vector2(0.547f, 0.806f), LockedBy = 1, Danger = 5,
                Text = "Areia sobre um reino inteiro. Chefe: Nehrez, a Rainha de Areia.",
                Small = EnemyKind.Sandworn, Large = EnemyKind.Tombguard, Boss = EnemyKind.Nehrez,
                Sky = new Color(1f, 0.80f, 0.56f), SkyStrength = 0.85f, Ambient = new Color(0.20f, 0.16f, 0.15f), Mist = new Color(0.16f, 0.11f, 0.06f, 0.20f)
            },
            new Region
            {
                Id = RegionId.Azhkar, Wet = 0.55f, Name = "Azhkar", City = true, MapPoint = new Vector2(0.864f, 0.459f), LockedBy = 2,
                Text = "O reino dos dragões. Três casas brigam pelo Trono de Escamas.",
                Sky = new Color(1f, 0.74f, 0.56f), SkyStrength = 0.72f, Ambient = new Color(0.20f, 0.15f, 0.17f), Mist = new Color(0.11f, 0.07f, 0.06f, 0.16f), Music = "musica_reino"
            },
            new Region
            {
                Id = RegionId.Nest, Wet = 0.1f, Name = "Ninho de Vhalgaroth", MapPoint = new Vector2(0.859f, 0.229f), LockedBy = 2, Danger = 8,
                Text = "Onde nascem as Lágrimas de Dragão. Chefe: Vhalgaroth, o Último Pranto.",
                Small = EnemyKind.Ashsworn, Large = EnemyKind.Brood, Boss = EnemyKind.Vhalgaroth,
                Sky = new Color(1f, 0.60f, 0.48f), SkyStrength = 0.70f, Ambient = new Color(0.19f, 0.13f, 0.14f), Mist = new Color(0.13f, 0.06f, 0.05f, 0.22f), Music = "musica_reino", Ambience = "amb_fogo"
            }
        };
    }
}
