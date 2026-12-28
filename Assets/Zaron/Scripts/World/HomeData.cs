// Os estáticos deste arquivo se refazem sozinhos ao iniciar o jogo.
#pragma warning disable UAL0010, UAL0013
using System.Collections.Generic;
using UnityEngine;

namespace Zaron
{
    /// <summary>Em que camada da grade a peça fica. Cada camada aceita uma peça por lugar.</summary>
    public enum HomeLayer { Floor, Rug, Edge, Thing }

    /// <summary>A ordem é a das imagens em Texturas/Casa.png, feita por Tools/Arte/casa.py.</summary>
    public enum HomeKind { Planks, Slabs, Rug, Logs, Stones, Window, Door, Lantern, Hearth, Table, Bed, Shelf, Chest, Arms, Altar, Nest, Garden, Forge }

    /// <summary>Uma peça que o jogador pode colocar no Refúgio.</summary>
    public class HomePiece
    {
        public string Name, Model, Text;
        public HomeLayer Layer;
        public int Wood, Stone, Gold;
        /// <summary>Tamanho do que barra o caminho. Zero não barra.</summary>
        public Vector3 Size;

        public string Price
        {
            get
            {
                List<string> parts = new List<string>();
                if (Wood > 0) parts.Add(Wood + " madeira");
                if (Stone > 0) parts.Add(Stone + " pedra");
                if (Gold > 0) parts.Add(Gold + " ouro");
                return string.Join(", ", parts.ToArray());
            }
        }

        static HomePiece Make(string name, string model, HomeLayer layer, int wood, int stone, int gold, Vector3 size, string text)
        {
            return new HomePiece { Name = name, Model = model, Layer = layer, Wood = wood, Stone = stone, Gold = gold, Size = size, Text = text };
        }

        public static readonly HomePiece[] All =
        {
            Make("Piso de tábuas", "CasaPiso", HomeLayer.Floor, 1, 0, 0, Vector3.zero, "Todo cômodo precisa de piso."),
            Make("Piso de pedra", "CasaLaje", HomeLayer.Floor, 0, 1, 0, Vector3.zero, "Todo cômodo precisa de piso."),
            Make("Tapete", "CasaTapete", HomeLayer.Rug, 0, 0, 25, Vector3.zero, "Vai por cima do piso. Dá conforto."),
            Make("Parede de toras", "CasaParede", HomeLayer.Edge, 1, 0, 0, Vector3.zero, "Feche o cômodo e o telhado aparece sozinho."),
            Make("Parede de pedra", "CasaPedra", HomeLayer.Edge, 0, 1, 0, Vector3.zero, "Feche o cômodo e o telhado aparece sozinho."),
            Make("Janela", "CasaJanela", HomeLayer.Edge, 1, 0, 5, Vector3.zero, "Conta como parede."),
            Make("Porta", "CasaPorta", HomeLayer.Edge, 2, 0, 0, Vector3.zero, "Conta como parede, mas dá para passar."),
            Make("Lanterna", "CasaLanterna", HomeLayer.Thing, 0, 1, 10, new Vector3(0.4f, 1.8f, 0.4f), "Todo cômodo precisa de luz."),
            Make("Lareira", "CasaLareira", HomeLayer.Thing, 1, 6, 20, new Vector3(1.8f, 2.4f, 0.9f), "Dá luz e calor ao cômodo."),
            Make("Mesa e cadeiras", "CasaMesa", HomeLayer.Thing, 3, 0, 0, new Vector3(1.7f, 1f, 0.9f), "Todo cômodo precisa de uma mesa. Também serve para alquimia."),
            Make("Cama", "CasaCama", HomeLayer.Thing, 3, 0, 15, new Vector3(1.1f, 0.8f, 1.9f), "Dormir cura tudo e dá força por 4 minutos."),
            Make("Estante", "CasaEstante", HomeLayer.Thing, 4, 0, 20, new Vector3(1.6f, 2.2f, 0.5f), "Abre o Códice."),
            Make("Baú", "CasaBau", HomeLayer.Thing, 3, 0, 10, new Vector3(1.1f, 0.9f, 0.8f), "É o mesmo baú das cidades."),
            Make("Suporte de armas", "CasaArmas", HomeLayer.Thing, 3, 0, 30, new Vector3(1.7f, 1.7f, 0.5f), "Só para admirar. Dá conforto."),
            Make("Altar de rituais", "CasaAltar", HomeLayer.Thing, 0, 8, 60, new Vector3(1.1f, 1f, 1.1f), "Faça os rituais sem sair de casa."),
            Make("Ninho da fera", "CasaNinho", HomeLayer.Thing, 2, 0, 15, Vector3.zero, "Brincar com a fera aumenta o laço."),
            Make("Horta de flores", "CasaHorta", HomeLayer.Thing, 2, 0, 20, new Vector3(1.8f, 0.5f, 0.8f), "Dá flores-de-cinza de tempos em tempos."),
            Make("Forja", "Forja", HomeLayer.Thing, 2, 10, 80, new Vector3(1.6f, 1.8f, 1.2f), "Forje equipamento, machados e asas sem sair de casa.")
        };
    }

    /// <summary>
    /// O que foi construído, guardado em uma grade de 2 x 2 m. Sabe quais cômodos estão fechados
    /// e o que falta em cada um. Não mexe na cena; quem desenha é HomeScene.
    /// </summary>
    public class HomeData
    {
        /// <summary>Células de -Half a Half nos dois sentidos.</summary>
        public const int Half = 6;
        const int Line = 40;

        /// <summary>Um lugar da grade. Side só vale para paredes: 0 é o lado +Z da célula, 1 é o lado +X.</summary>
        public struct Spot
        {
            public HomeLayer Layer;
            public int X, Z, Side;
            public Spot(HomeLayer layer, int x, int z, int side = 0) { Layer = layer; X = x; Z = z; Side = side; }
            public int Key { get { return (((int)Layer * 2 + Side) * Line + X + Line / 2) * Line + Z + Line / 2; } }

            public static Spot From(int key)
            {
                int layer = key / (Line * Line);
                return new Spot((HomeLayer)(layer / 2), key / Line % Line - Line / 2, key % Line - Line / 2, layer % 2);
            }

            public Vector3 Center { get { return new Vector3(X * 2f + (Layer == HomeLayer.Edge && Side == 1 ? 1f : 0f), 0f, Z * 2f + (Layer == HomeLayer.Edge && Side == 0 ? 1f : 0f)); } }

            public bool Inside
            {
                get
                {
                    int low = Layer == HomeLayer.Edge ? -Half - 1 : -Half;
                    return (Side == 1 || Layer != HomeLayer.Edge ? X >= low : X >= -Half) && (Side == 0 ? Z >= (Layer == HomeLayer.Edge ? low : -Half) : Z >= -Half) && X <= Half && Z <= Half;
                }
            }
        }

        public class Room
        {
            public readonly List<Vector2Int> Cells = new List<Vector2Int>();
            /// <summary>O que falta para alguém morar aqui. Vazio quando está pronto.</summary>
            public string Missing = "";
            public bool Ready { get { return Missing == ""; } }
        }

        /// <summary>Peça em cada lugar: tipo * 4 + giro.</summary>
        public readonly Dictionary<int, int> Placed = new Dictionary<int, int>();
        public readonly List<Room> Rooms = new List<Room>();
        readonly Dictionary<Vector2Int, Room> roomAt = new Dictionary<Vector2Int, Room>();

        /// <summary>Móveis diferentes dentro de cômodos prontos. Cada um dá 1% de vida.</summary>
        public int Comfort { get; private set; }
        public int Homes { get; private set; }

        /// <summary>Existe pelo menos uma peça deste tipo.</summary>
        public bool Built(HomeKind kind)
        {
            foreach (int what in Placed.Values) if (what / 4 == (int)kind) return true;
            return false;
        }

        public bool Has(Spot spot) { return Placed.ContainsKey(spot.Key); }
        public HomePiece At(Spot spot)
        {
            int what;
            return Placed.TryGetValue(spot.Key, out what) ? HomePiece.All[what / 4] : null;
        }

        public Room RoomAt(int x, int z)
        {
            Room room;
            return roomAt.TryGetValue(new Vector2Int(x, z), out room) ? room : null;
        }

        public Room RoomAt(Vector3 position) { return RoomAt(Mathf.RoundToInt(position.x * 0.5f), Mathf.RoundToInt(position.z * 0.5f)); }

        public void Put(Spot spot, HomeKind kind, int turn)
        {
            Placed[spot.Key] = (int)kind * 4 + turn % 4;
            Study();
        }

        public void Remove(Spot spot)
        {
            Placed.Remove(spot.Key);
            Study();
        }

        public void Load(List<int> spots, List<int> pieces)
        {
            Placed.Clear();
            for (int i = 0; i < spots.Count && i < pieces.Count; i++)
            {
                int kind = pieces[i] / 4;
                if (kind < 0 || kind >= HomePiece.All.Length) continue;
                Spot spot = Spot.From(spots[i]);
                if (spot.Inside && spot.Layer == HomePiece.All[kind].Layer) Placed[spots[i]] = pieces[i];
            }
            Study();
        }

        static readonly Vector2Int[] steps = { new Vector2Int(0, 1), new Vector2Int(1, 0), new Vector2Int(0, -1), new Vector2Int(-1, 0) };

        /// <summary>Parede entre uma célula e a vizinha no sentido dado por steps.</summary>
        public static Spot EdgeOf(int x, int z, int step)
        {
            return step == 0 ? new Spot(HomeLayer.Edge, x, z, 0) : step == 1 ? new Spot(HomeLayer.Edge, x, z, 1) : step == 2 ? new Spot(HomeLayer.Edge, x, z - 1, 0) : new Spot(HomeLayer.Edge, x - 1, z, 1);
        }

        /// <summary>Enche a grade a partir de fora: o que não molhou está fechado. Depois separa os cômodos.</summary>
        void Study()
        {
            Rooms.Clear();
            roomAt.Clear();
            HashSet<Vector2Int> open = Flood(new Vector2Int(-Half - 1, -Half - 1), Half + 1);
            for (int x = -Half; x <= Half; x++)
            {
                for (int z = -Half; z <= Half; z++)
                {
                    Vector2Int cell = new Vector2Int(x, z);
                    if (open.Contains(cell) || roomAt.ContainsKey(cell)) continue;
                    Room room = new Room();
                    foreach (Vector2Int part in Flood(cell, Half + 1))
                    {
                        room.Cells.Add(part);
                        roomAt[part] = room;
                    }
                    Rooms.Add(room);
                }
            }

            Homes = 0;
            HashSet<int> kinds = new HashSet<int>();
            foreach (Room room in Rooms)
            {
                bool floor = true, door = false, light = false, table = false, bed = false;
                List<int> found = new List<int>();
                foreach (Vector2Int cell in room.Cells)
                {
                    floor &= Has(new Spot(HomeLayer.Floor, cell.x, cell.y));
                    for (int i = 0; i < 4; i++) door |= KindAt(EdgeOf(cell.x, cell.y, i)) == HomeKind.Door;
                    if (Has(new Spot(HomeLayer.Rug, cell.x, cell.y))) found.Add((int)HomeKind.Rug);
                    HomeKind? thing = KindAt(new Spot(HomeLayer.Thing, cell.x, cell.y));
                    if (thing == null) continue;
                    found.Add((int)thing.Value);
                    light |= thing == HomeKind.Lantern || thing == HomeKind.Hearth;
                    table |= thing == HomeKind.Table;
                    bed |= thing == HomeKind.Bed;
                }
                List<string> missing = new List<string>();
                if (!floor) missing.Add("piso em tudo");
                if (!door) missing.Add("porta");
                if (!light) missing.Add("luz");
                if (!table) missing.Add("mesa");
                if (!bed) missing.Add("cama");
                room.Missing = string.Join(", ", missing.ToArray());
                if (!room.Ready) continue;
                Homes++;
                foreach (int kind in found) kinds.Add(kind);
            }
            Comfort = kinds.Count;
        }

        public HomeKind? KindAt(Spot spot)
        {
            int what;
            return Placed.TryGetValue(spot.Key, out what) ? (HomeKind?)(HomeKind)(what / 4) : null;
        }

        HashSet<Vector2Int> Flood(Vector2Int start, int limit)
        {
            HashSet<Vector2Int> seen = new HashSet<Vector2Int> { start };
            Queue<Vector2Int> next = new Queue<Vector2Int>();
            next.Enqueue(start);
            while (next.Count > 0)
            {
                Vector2Int cell = next.Dequeue();
                for (int i = 0; i < 4; i++)
                {
                    Vector2Int other = cell + steps[i];
                    if (Mathf.Abs(other.x) > limit || Mathf.Abs(other.y) > limit || seen.Contains(other)) continue;
                    if (Has(EdgeOf(cell.x, cell.y, i))) continue;
                    seen.Add(other);
                    next.Enqueue(other);
                }
            }
            return seen;
        }
    }
}
