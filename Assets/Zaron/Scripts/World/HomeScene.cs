// Os estáticos deste arquivo se refazem sozinhos ao iniciar o jogo.
#pragma warning disable UAL0010, UAL0013
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Spot = Zaron.HomeData.Spot;

namespace Zaron
{
    /// <summary>
    /// O Refúgio na tela: desenha as peças, o telhado e os moradores, e cuida do modo de construção.
    /// Dentro de casa, o telhado some e as paredes do lado da câmera afundam, para dar para ver.
    /// </summary>
    public class HomeScene : MonoBehaviour
    {
        const float WallHeight = 2.6f, RoofStep = 0.6f, Sink = 1.75f;
        /// <summary>Peças que crescem de novo depois de tantos inimigos vencidos.</summary>
        const int Regrow = 20;
        const int Trees = 7, GardenSlot = 10, NestSlot = 11, GiftSlot = 12;

        class Wall
        {
            public Transform Body;
            /// <summary>Tampa a vista de quem está dentro.</summary>
            public bool Near;
        }

        ArenaGame game;
        GameInput input;
        IsoCamera view;
        PlayerStats stats;
        Hud hud;
        HomeData data;
        Transform built, roof, ghost;
        GameObject good, bad;
        readonly List<Wall> walls = new List<Wall>();
        readonly List<GameObject> cuttings = new List<GameObject>();

        RectTransform panel, start;
        Text caption, stock;
        readonly List<Image> slots = new List<Image>();
        static Sprite[] pictures;
        int chosen = (int)HomeKind.Planks, turn, lastKey = -1, shownKey = -1, shownKind = -1, shownTurn;

        public bool Building { get { return input.Building; } }

        public static HomeScene Enter(ArenaGame game, GameInput input, IsoCamera view, PlayerStats stats, Hud hud, HomeData data)
        {
            GameObject item = new GameObject("Casa");
            item.transform.SetParent(Places.Root, false);
            HomeScene scene = item.AddComponent<HomeScene>();
            scene.game = game;
            scene.input = input;
            scene.view = view;
            scene.stats = stats;
            scene.hud = hud;
            scene.data = data;
            scene.CreatePanel();
            scene.good = Effects.Disc("Pode", item.transform, 1.1f, new Color(0.10f, 0.75f, 0.25f, 0.6f));
            scene.bad = Effects.Disc("Não pode", item.transform, 1.1f, new Color(0.85f, 0.08f, 0.05f, 0.6f));
            scene.good.SetActive(false);
            scene.bad.SetActive(false);
            scene.PlantCuttings();
            scene.Rebuild();
            return scene;
        }

        void OnDisable() { if (input != null) input.Building = false; }

        // ---------- madeira e pedra ----------

        static readonly Vector3[] cutSpots =
        {
            new Vector3(-18f, 0f, 6f), new Vector3(-19.5f, 0f, -3f), new Vector3(-17.5f, 0f, -11f), new Vector3(-13f, 0f, 18.5f), new Vector3(6f, 0f, 19f), new Vector3(19f, 0f, 9f), new Vector3(18.5f, 0f, -7f),
            new Vector3(-8f, 0f, -18.5f), new Vector3(12f, 0f, -18f), new Vector3(19.5f, 0f, 1f)
        };

        bool Grown(int slot) { return game.Kills >= game.HomeTimes[slot]; }
        void Spend(int slot) { game.HomeTimes[slot] = game.Kills + Regrow; }

        void PlantCuttings()
        {
            foreach (GameObject item in cuttings)
            {
                item.SetActive(false);
                Destroy(item);
            }
            cuttings.Clear();
            for (int i = 0; i < cutSpots.Length; i++)
            {
                int index = i;
                bool tree = i < Trees, grown = Grown(i);
                GameObject item = grown || tree ? Models.Create(!grown ? "CasaToco" : tree ? "Pinheiro" : "CasaRocha", transform, cutSpots[i], i * 77f, tree && grown ? 0.8f : 1.1f) : null;
                if (item == null) continue;
                cuttings.Add(item);
                if (!grown) continue;
                BoxCollider body = item.AddComponent<BoxCollider>();
                body.size = tree ? new Vector3(0.8f, 4f, 0.8f) : new Vector3(1.6f, 1.6f, 1.2f);
                body.center = Vector3.up * body.size.y * 0.5f;
                Interactable use = Interactable.Place(transform, cutSpots[i], 2.4f, tree ? "Cortar a árvore" : "Quebrar a rocha", delegate { Cut(index); });
                cuttings.Add(use.gameObject);
            }
        }

        void Cut(int index)
        {
            bool tree = index < Trees;
            Spend(index);
            Effects.Dust(cutSpots[index], 1.6f, 20);
            Effects.Sparks(cutSpots[index] + Vector3.up, tree ? new Color(0.7f, 0.5f, 0.3f) : new Color(0.7f, 0.7f, 0.75f), 14);
            Sound.Play(tree ? "impacto" : "forja", 0.7f);
            view.Shake(0.3f);
            stats.AddBuilding(tree ? 9 : 2, tree ? 0 : 9);
            PlantCuttings();
        }

        // ---------- desenho ----------

        void Rebuild()
        {
            if (built != null)
            {
                built.gameObject.SetActive(false); // Destroy só age no fim do quadro
                Destroy(built.gameObject);
            }
            built = new GameObject("Construído").transform;
            built.SetParent(transform, false);
            roof = new GameObject("Telhado").transform;
            roof.SetParent(built, false);
            walls.Clear();
            Dictionary<Vector2Int, bool> posts = new Dictionary<Vector2Int, bool>();

            foreach (KeyValuePair<int, int> entry in data.Placed)
            {
                Spot spot = Spot.From(entry.Key);
                HomeKind kind = (HomeKind)(entry.Value / 4);
                HomePiece piece = HomePiece.All[(int)kind];
                float yaw = spot.Layer == HomeLayer.Edge ? spot.Side * 90f : entry.Value % 4 * 90f;
                GameObject item = Models.Create(piece.Model, built, spot.Center, yaw);
                if (spot.Layer == HomeLayer.Edge) AddWall(item, spot, kind, posts);
                else if (spot.Layer == HomeLayer.Thing) AddThing(item, spot, kind, piece, yaw);
            }
            foreach (KeyValuePair<Vector2Int, bool> post in posts)
            {
                GameObject item = Models.Create("CasaPilar", built, new Vector3(post.Key.x * 2f + 1f, 0f, post.Key.y * 2f + 1f));
                Solid(item, new Vector3(0.36f, WallHeight, 0.36f), Vector3.zero);
                walls.Add(new Wall { Body = item.transform, Near = post.Value });
            }
            BuildRoof();
            AddResidents();
            stats.SetComfort(data.Comfort);
            Physics.SyncTransforms();
            shownKey = -1;
        }

        void AddWall(GameObject item, Spot spot, HomeKind kind, Dictionary<Vector2Int, bool> posts)
        {
            // A câmera olha para +X e +Z: a parede tampa a célula que está depois dela.
            bool near = spot.Side == 0 ? data.RoomAt(spot.X, spot.Z + 1) != null : data.RoomAt(spot.X + 1, spot.Z) != null;
            walls.Add(new Wall { Body = item.transform, Near = near });
            if (kind == HomeKind.Door)
            {
                Solid(item, new Vector3(0.44f, WallHeight, 0.30f), Vector3.right * 0.78f);
                Solid(item, new Vector3(0.44f, WallHeight, 0.30f), Vector3.left * 0.78f);
            }
            else Solid(item, new Vector3(2f, WallHeight, 0.30f), Vector3.zero);

            // Um pilar em cada ponta. Se servir a uma parede que afunda, afunda junto.
            Vector2Int one = new Vector2Int(spot.X, spot.Z), two = spot.Side == 0 ? new Vector2Int(spot.X - 1, spot.Z) : new Vector2Int(spot.X, spot.Z - 1);
            foreach (Vector2Int end in new[] { one, two })
            {
                bool low;
                posts.TryGetValue(end, out low);
                posts[end] = low || near;
            }
        }

        /// <summary>O corpo que barra fica em outro objeto, para não descer junto com a parede.</summary>
        void Solid(GameObject item, Vector3 size, Vector3 offset)
        {
            GameObject block = new GameObject("Barreira");
            block.transform.SetParent(built, false);
            block.transform.localPosition = item.transform.localPosition;
            block.transform.localRotation = item.transform.localRotation;
            BoxCollider body = block.AddComponent<BoxCollider>();
            body.size = size;
            body.center = offset + Vector3.up * size.y * 0.5f;
        }

        void AddThing(GameObject item, Spot spot, HomeKind kind, HomePiece piece, float yaw)
        {
            if (piece.Size.x > 0f) Solid(item, piece.Size, Vector3.zero);
            Quaternion way = Quaternion.Euler(0f, yaw, 0f);
            Vector3 center = spot.Center;
            switch (kind)
            {
                case HomeKind.Lantern: Lamp(center + way * new Vector3(0.27f, 1.7f, 0f), 7f, 1.5f); break;
                case HomeKind.Hearth: Fire.Create(built, center + way * new Vector3(0f, 0.22f, 0.12f), 0.55f, 8.5f, 2.2f, Application.isMobilePlatform ? LightShadows.None : LightShadows.Soft); break;
                case HomeKind.Forge:
                    Fire.Create(built, center + way * new Vector3(0.05f, 0.9f, -0.3f), 0.6f, 7f, 1.8f, LightShadows.None);
                    Use(center, "Usar a forja", delegate { game.OpenMenu("FORJA"); });
                    break;
                case HomeKind.Table: Use(center, "Preparar poções", delegate { game.OpenMenu("ALQUIMIA"); }); break;
                case HomeKind.Shelf: Use(center, "Ler o Códice", delegate { game.OpenMenu("CÓDICE"); }); break;
                case HomeKind.Chest: Use(center, "Abrir seu baú", delegate { game.OpenMenu("BAÚ"); }); break;
                case HomeKind.Altar:
                    Lamp(center + Vector3.up * 1.6f, 5f, 1.1f, new Color(0.35f, 1f, 0.65f));
                    Use(center, "Fazer um ritual", delegate { game.OpenMenu("RITUAIS"); });
                    break;
                case HomeKind.Bed: Use(center, "Dormir", delegate { Sleep(spot); }); break;
                case HomeKind.Garden: Use(center, "Colher flores", Harvest); break;
                case HomeKind.Nest: Use(center, "Brincar com a fera", Play); break;
            }
        }

        void Use(Vector3 center, string label, System.Action action) { Interactable.Place(built, center, 1.75f, label, action); }

        void Lamp(Vector3 position, float range, float power, Color? color = null)
        {
            Light light = new GameObject("Luz").AddComponent<Light>();
            light.transform.SetParent(built, false);
            light.transform.localPosition = position;
            light.type = LightType.Point;
            light.color = color ?? new Color(1f, 0.70f, 0.38f);
            light.range = range;
            light.intensity = power;
        }

        /// <summary>
        /// Telhado de quatro águas sobre qualquer planta. Cada módulo de 1 m olha a distância dos seus
        /// quatro cantos até a borda da casa: a altura cresce com ela.
        /// </summary>
        void BuildRoof()
        {
            const int cells = HomeData.Half * 2 + 3, side = cells * 2;
            bool[,] covered = new bool[side, side];
            bool any = false;
            for (int i = 0; i < side; i++)
            {
                for (int j = 0; j < side; j++) any |= covered[i, j] = data.RoomAt(i / 2 - HomeData.Half - 1, j / 2 - HomeData.Half - 1) != null;
            }
            if (!any) return;

            int[,] height = new int[side + 1, side + 1];
            for (int level = 1; level <= side; level++)
            {
                bool grew = false;
                int[,] next = (int[,])height.Clone();
                for (int i = 1; i < side; i++)
                {
                    for (int j = 1; j < side; j++)
                    {
                        if (height[i, j] != level - 1) continue;
                        bool inner = covered[i - 1, j - 1] && covered[i, j - 1] && covered[i - 1, j] && covered[i, j];
                        for (int a = -1; a <= 1 && inner; a++) for (int b = -1; b <= 1; b++) inner &= height[i + a, j + b] >= level - 1;
                        if (!inner) continue;
                        next[i, j] = level;
                        grew = true;
                    }
                }
                height = next;
                if (!grew) break;
            }

            float corner = -(HomeData.Half + 1) * 2f - 1f;
            for (int i = 0; i < side; i++)
            {
                for (int j = 0; j < side; j++)
                {
                    if (!covered[i, j]) continue;
                    int a = height[i, j], b = height[i + 1, j], c = height[i, j + 1], d = height[i + 1, j + 1];
                    int low = Mathf.Min(Mathf.Min(a, b), Mathf.Min(c, d));
                    bool ha = a > low, hb = b > low, hc = c > low, hd = d > low;
                    int high = (ha ? 1 : 0) + (hb ? 1 : 0) + (hc ? 1 : 0) + (hd ? 1 : 0);
                    Vector3 place = new Vector3(corner + i + 0.5f, WallHeight + low * RoofStep, corner + j + 0.5f);
                    if (high == 1) Tile("CasaTelhaCanto", place, hd ? 0f : hb ? 90f : ha ? 180f : 270f);
                    else if (high == 3) Tile("CasaTelhaVale", place, !ha ? 0f : !hc ? 90f : !hd ? 180f : 270f);
                    else if (high == 2 && ha == hd)
                    {
                        Tile("CasaTelhaCanto", place, ha ? 0f : 90f);
                        Tile("CasaTelhaCanto", place, ha ? 180f : 270f);
                    }
                    else if (high == 2) Tile("CasaTelha", place, hc && hd ? 0f : hb && hd ? 90f : ha && hb ? 180f : 270f);
                    else Tile("CasaTelha", place, 0f).localScale = new Vector3(1f, 0.12f, 1f);

                    // Beirais para fora de cada borda, com um canto onde duas se encontram.
                    bool west = i == 0 || !covered[i - 1, j], east = i == side - 1 || !covered[i + 1, j], south = j == 0 || !covered[i, j - 1], north = j == side - 1 || !covered[i, j + 1];
                    Vector3 middle = new Vector3(corner + i + 0.5f, WallHeight, corner + j + 0.5f);
                    if (south) Tile("CasaBeiral", middle + Vector3.back * 0.5f, 0f);
                    if (west) Tile("CasaBeiral", middle + Vector3.left * 0.5f, 90f);
                    if (north) Tile("CasaBeiral", middle + Vector3.forward * 0.5f, 180f);
                    if (east) Tile("CasaBeiral", middle + Vector3.right * 0.5f, 270f);
                    if (south && west) Tile("CasaBeiralCanto", middle + new Vector3(-0.5f, 0f, -0.5f), 0f);
                    if (north && west) Tile("CasaBeiralCanto", middle + new Vector3(-0.5f, 0f, 0.5f), 90f);
                    if (north && east) Tile("CasaBeiralCanto", middle + new Vector3(0.5f, 0f, 0.5f), 180f);
                    if (south && east) Tile("CasaBeiralCanto", middle + new Vector3(0.5f, 0f, -0.5f), 270f);
                }
            }
        }

        Transform Tile(string model, Vector3 place, float yaw) { return Models.Create(model, roof, place, yaw).transform; }

        // ---------- moradores ----------

        void AddResidents()
        {
            int index = 0;
            foreach (HomeData.Room room in data.Rooms)
            {
                if (!room.Ready || index >= Resident.All.Length) continue;
                Vector2Int cell = room.Cells[0];
                foreach (Vector2Int option in room.Cells) if (!data.Has(new Spot(HomeLayer.Thing, option.x, option.y))) cell = option;
                if (data.Has(new Spot(HomeLayer.Thing, cell.x, cell.y))) continue; // cômodo cheio: ninguém cabe
                int who = index++;
                Resident person = Resident.All[who];
                Vector3 place = new Vector3(cell.x * 2f, 0f, cell.y * 2f);
                GameObject item = new GameObject(person.Name);
                item.transform.SetParent(built, false);
                item.transform.localPosition = place;
                item.transform.localRotation = Quaternion.Euler(0f, 215f, 0f);
                Models.CreateRig(person.Model, item.transform, RigStyle.Caster).Tint(person.Tint);
                Interactable.Place(built, place, 1.6f, "Falar com " + person.Name, delegate { game.OpenMenu("FALA:MORADOR" + who); });
            }
        }

        public bool GiftReady(int who) { return Grown(GiftSlot + who); }

        public void TakeGift(int who)
        {
            if (!GiftReady(who)) return;
            Spend(GiftSlot + who);
            Resident.All[who].Give(stats);
        }

        void Sleep(Spot bed)
        {
            HomeData.Room room = data.RoomAt(bed.X, bed.Z);
            if (room == null || !room.Ready)
            {
                stats.Warn(room == null ? "Feche o cômodo com paredes antes de dormir." : "Ainda não dá para dormir aqui. Falta: " + room.Missing + ".");
                return;
            }
            stats.Heal(1f);
            stats.Embolden(240f);
            Sound.Play("luz", 0.6f);
            Effects.Pillar(stats.transform.position, Element.Holy, 0.8f);
            hud.Announce("VOCÊ DESCANSOU", new Color(1f, 0.85f, 0.55f));
            hud.Loot("Vida cheia e mais dano por 4 minutos.", new Color(1f, 0.85f, 0.55f));
            game.Save();
        }

        void Harvest()
        {
            if (!Grown(GardenSlot)) { stats.Warn("As flores ainda são brotos. Volte depois de algumas lutas."); return; }
            Spend(GardenSlot);
            stats.AddHerbs(5);
        }

        void Play()
        {
            if (Pet.Active == null) { stats.Warn("O ninho está vazio. Invoque uma fera para brincar."); return; }
            Sound.Play("fera_feliz");
            Pet.Active.Health.Heal(Pet.Active.Health.Max);
            if (!Grown(NestSlot)) { stats.Warn("Ela já brincou bastante. Volte depois de algumas lutas."); return; }
            Spend(NestSlot);
            PetKind kind = Pet.Active.Kind;
            for (int i = 0; i < 5; i++) stats.PetKill(kind);
            hud.Float("Laço +5", stats.transform.position + Vector3.up * 2f, new Color(1f, 0.65f, 0.75f), 32);
        }

        // ---------- painel ----------

        void CreatePanel()
        {
            Transform root = Ui.CreateCanvas(new GameObject("Painel da casa"), 1);
            root.SetParent(transform, false);
            Vector2 left = new Vector2(0f, 1f), top = new Vector2(0.5f, 1f), middle = new Vector2(0.5f, 0.5f);
            start = (RectTransform)Ui.AddButton(input.UsingTouch ? "CONSTRUIR" : "CONSTRUIR  [G]", root, left, new Vector2(160f, -286f), new Vector2(270f, 64f), 26, delegate { SetBuilding(true); }).transform.parent;
            panel = Ui.Panel("Peças", root, left, new Vector2(176f, -560f), new Vector2(330f, 640f));
            for (int i = 0; i < HomePiece.All.Length; i++)
            {
                int index = i;
                Image slot = Ui.Framed("Peça " + i, panel, Color.white, Ui.Slot);
                Ui.Place(slot.rectTransform, top, new Vector2((i % 4 - 1.5f) * 68f, -62f - i / 4 * 68f), Vector2.one * 66f);
                Ui.Place(Ui.Image("Imagem", slot.transform, Color.white, Picture(i)).rectTransform, middle, Vector2.zero, Vector2.one * 52f);
                Ui.Listen(slot.rectTransform, delegate { Choose(index); });
                slots.Add(slot);
            }
            caption = Ui.Text("Peça", panel, 19, top, new Vector2(0f, -455f), new Vector2(278f, 130f), TextAnchor.MiddleCenter);
            stock = Ui.Text("Estoque", panel, 20, top, new Vector2(0f, -548f), new Vector2(278f, 30f), TextAnchor.MiddleCenter);
            stock.color = Ui.Gold;
            Ui.AddButton("PRONTO", panel, new Vector2(0.5f, 0f), new Vector2(0f, 48f), new Vector2(200f, 50f), 22, delegate { SetBuilding(false); });
            panel.gameObject.SetActive(false);
        }

        static Sprite Picture(int index)
        {
            if (pictures == null) pictures = new Sprite[HomePiece.All.Length];
            if (pictures[index] != null) return pictures[index];
            Texture2D sheet = Resources.Load<Texture2D>("Zaron/Texturas/Casa");
            float size = sheet.width / 6f;
            return pictures[index] = Sprite.Create(sheet, new Rect(index % 6 * size, sheet.height - (index / 6 + 1) * size, size, size), new Vector2(0.5f, 0.5f));
        }

        void Choose(int index)
        {
            chosen = index;
            lastKey = -1;
        }

        public void SetBuilding(bool on)
        {
            input.Building = on;
            lastKey = -1;
            if (on) hud.Loot(input.UsingTouch ? "Escolha a peça. ATACAR coloca, o segundo poder gira e o primeiro retira." : "Escolha a peça. Clique coloca, R gira, botão direito retira. Ande com W A S D.", Ui.Parchment);
            else
            {
                if (ghost != null) Destroy(ghost.gameObject);
                ghost = null;
                good.SetActive(false);
                bad.SetActive(false);
                Report();
                game.Save();
            }
        }

        /// <summary>Ao terminar, diz se alguém já pode morar ou o que falta.</summary>
        void Report()
        {
            if (data.Placed.Count == 0) return;
            string missing = null;
            foreach (HomeData.Room room in data.Rooms) if (!room.Ready) missing = room.Missing;
            if (data.Rooms.Count == 0) hud.Loot("Nenhum cômodo fechado ainda. Cerque um espaço com paredes e uma porta.", Ui.Parchment);
            else if (missing != null) hud.Loot("Falta em um cômodo: " + missing + ".", new Color(1f, 0.75f, 0.45f));
            else hud.Loot("Casa pronta! Moradores: " + Mathf.Min(data.Homes, Resident.All.Length) + ". Conforto " + data.Comfort + ": +" + data.Comfort + "% de vida.", new Color(0.65f, 0.95f, 0.75f));
        }

        // ---------- construir ----------

        void Update()
        {
            if (stats == null || input == null) return;
            if (input.BuildPressed && Ui.Modal == null) SetBuilding(!Building);
            panel.gameObject.SetActive(Building);
            start.gameObject.SetActive(!Building);

            bool inside = data.RoomAt(stats.transform.position) != null;
            bool cutaway = inside || Building;
            if (roof != null) roof.gameObject.SetActive(!cutaway);
            foreach (Wall wall in walls)
            {
                Vector3 place = wall.Body.localPosition;
                place.y = Mathf.MoveTowards(place.y, cutaway && wall.Near ? -Sink : 0f, 9f * Time.deltaTime);
                wall.Body.localPosition = place;
            }
            if (Building) Build();
        }

        /// <summary>Célula ou parede mais perto do ponto apontado, para a peça escolhida.</summary>
        static Spot SpotFor(Vector3 point, HomeLayer layer)
        {
            int x = Mathf.RoundToInt(point.x * 0.5f), z = Mathf.RoundToInt(point.z * 0.5f);
            if (layer != HomeLayer.Edge) return new Spot(layer, x, z);
            float dx = point.x - x * 2f, dz = point.z - z * 2f;
            if (Mathf.Abs(dx) > Mathf.Abs(dz)) return HomeData.EdgeOf(x, z, dx > 0f ? 1 : 3);
            return HomeData.EdgeOf(x, z, dz > 0f ? 0 : 2);
        }

        Vector3 Aim()
        {
            Vector3 point;
            if (!input.UsingTouch && view.GroundPoint(input.PointerPosition, out point)) return point;
            return stats.transform.position + stats.transform.forward * 1.7f;
        }

        void Build()
        {
            HomePiece piece = HomePiece.All[chosen];
            for (int i = 0; i < slots.Count; i++) slots[i].color = i == chosen ? new Color(1f, 0.82f, 0.50f) : new Color(0.50f, 0.46f, 0.42f);
            caption.text = piece.Name + "\n" + piece.Price + "\n" + piece.Text;
            stock.text = "Madeira " + stats.Wood + "    Pedra " + stats.Stone;

            if (input.BuildTurn) turn = (turn + 1) % 4;
            Vector3 aim = Aim();
            Spot spot = SpotFor(aim, piece.Layer);
            string problem = Problem(spot, piece);
            Show(spot, piece, problem == null);

            if (input.BuildRemove)
            {
                TakeAway(aim);
                return;
            }
            if (!input.BuildHeld) { lastKey = -1; return; }
            if (lastKey == spot.Key) return;
            // Segurando e arrastando, só reclama na primeira.
            if (problem != null)
            {
                if (lastKey == -1) stats.Warn(problem);
                lastKey = spot.Key;
                return;
            }
            lastKey = spot.Key;
            stats.PayBuilding(piece);
            data.Put(spot, (HomeKind)chosen, turn);
            Sound.Play(piece.Stone > piece.Wood ? "forja" : "impacto", 0.45f);
            Effects.Dust(spot.Center, 0.9f, 8);
            Rebuild();
        }

        /// <summary>Por que a peça não pode ficar aqui, ou null.</summary>
        string Problem(Spot spot, HomePiece piece)
        {
            if (!spot.Inside) return "Longe demais. A casa fica na clareira do meio.";
            if (data.Has(spot)) return "Já tem uma peça aqui.";
            if (!stats.CanBuild(piece)) return piece.Name + " custa " + piece.Price + ". Corte árvores, quebre rochas ou vença hordas.";
            if (spot.Layer == HomeLayer.Rug && !data.Has(new Spot(HomeLayer.Floor, spot.X, spot.Z))) return "O tapete precisa de piso embaixo.";
            Vector3 away = stats.transform.position - spot.Center;
            if (spot.Layer == HomeLayer.Thing && piece.Size.x > 0f)
            {
                Vector3 local = Quaternion.Euler(0f, -90f * turn, 0f) * away;
                if (Mathf.Abs(local.x) < piece.Size.x * 0.5f + 0.45f && Mathf.Abs(local.z) < piece.Size.z * 0.5f + 0.45f) return "Você está no caminho.";
            }
            if (spot.Layer == HomeLayer.Edge)
            {
                float along = Mathf.Abs(spot.Side == 0 ? away.x : away.z), across = Mathf.Abs(spot.Side == 0 ? away.z : away.x);
                if (along < 1.5f && across < 0.65f) return "Você está no caminho.";
            }
            return null;
        }

        void Show(Spot spot, HomePiece piece, bool can)
        {
            if (spot.Key != shownKey || chosen != shownKind || turn != shownTurn)
            {
                if (ghost != null) Destroy(ghost.gameObject);
                float yaw = spot.Layer == HomeLayer.Edge ? spot.Side * 90f : turn * 90f;
                ghost = Models.Create(piece.Model, transform, spot.Center + Vector3.up * 0.04f, yaw).transform;
                shownKey = spot.Key;
                shownKind = chosen;
                shownTurn = turn;
            }
            ghost.gameObject.SetActive(can);
            good.SetActive(can);
            bad.SetActive(!can);
            good.transform.localPosition = bad.transform.localPosition = spot.Center + Vector3.up * 0.12f;
        }

        /// <summary>Retira o que estiver embaixo do cursor, de cima para baixo. A madeira e a pedra voltam.</summary>
        void TakeAway(Vector3 aim)
        {
            Spot edge = SpotFor(aim, HomeLayer.Edge);
            Vector3 gap = aim - edge.Center;
            bool close = Mathf.Abs(edge.Side == 0 ? gap.z : gap.x) < 0.5f;
            Spot thing = SpotFor(aim, HomeLayer.Thing), rug = SpotFor(aim, HomeLayer.Rug), floor = SpotFor(aim, HomeLayer.Floor);
            foreach (Spot spot in close ? new[] { edge, thing, rug, floor } : new[] { thing, rug, floor })
            {
                HomePiece piece = data.At(spot);
                if (piece == null) continue;
                data.Remove(spot);
                stats.ReturnBuilding(piece);
                Sound.Play("material", 0.6f);
                Effects.Dust(spot.Center, 0.9f, 10);
                Rebuild();
                return;
            }
        }
    }

    /// <summary>Quem vem morar em cada cômodo pronto, e o presente que junta para o dono da casa.</summary>
    public class Resident
    {
        public string Name, Model, Voice, Hello, Story, GiftText;
        public Color Tint;
        public System.Action<PlayerStats> Give;

        public static readonly Resident[] All =
        {
            new Resident
            {
                Name = "Tomaz, o carpinteiro", Model = "Ferreiro", Voice = "m", Tint = new Color(0.86f, 0.66f, 0.46f),
                Hello = "Parede reta, porta que fecha. Já morei em lugar pior. Já morei em lugar que mordia.",
                Story = "Eu fazia barcos em Lamúria. A água começou a cantar o meu nome, então parei de fazer barcos. Casa não flutua. Acho isso uma qualidade.",
                GiftText = "12 madeiras e 8 pedras", Give = delegate(PlayerStats stats) { stats.AddBuilding(12, 8); }
            },
            new Resident
            {
                Name = "Yara, a herbalista", Model = "Alquimista", Voice = "f", Tint = new Color(0.62f, 0.88f, 0.62f),
                Hello = "Pendurei ervas na janela. Se alguma piscar para você, não pisque de volta.",
                Story = "A flor-de-cinza só nasce onde um deus sangrou. Tem muita por aqui. Eu tento não pensar no motivo.",
                GiftText = "6 flores e 1 frasco", Give = delegate(PlayerStats stats) { stats.AddHerbs(6); stats.AddPotion(); }
            },
            new Resident
            {
                Name = "Dagna, a ferreira", Model = "Alquimista", Voice = "f", Tint = new Color(0.92f, 0.62f, 0.50f),
                Hello = "Seu machado estava cego. Afiei. De nada. E limpe os pés.",
                Story = "Fui aprendiz em Karduun, antes de o mestre resolver que era melhor ser fornalha do que gente. Trouxe as ferramentas e nenhuma saudade.",
                GiftText = "4 ferros e 3 couros", Give = delegate(PlayerStats stats) { stats.AddMaterial(MaterialKind.Iron, 4); stats.AddMaterial(MaterialKind.Leather, 3); }
            },
            new Resident
            {
                Name = "Corvin, o andarilho", Model = "Ferreiro", Voice = "m", Tint = new Color(0.62f, 0.60f, 0.86f),
                Hello = "Você viu a lua hoje? Eu vi. Ela também me viu.",
                Story = "Desci ao Submundo uma vez. Subi com um olho a menos e uma história a mais. A história é que não se desce ao Submundo.",
                GiftText = "3 essências e 3 estilhaços", Give = delegate(PlayerStats stats) { stats.AddMaterial(MaterialKind.Essence, 3); stats.AddShards(3); }
            }
        };
    }
}
