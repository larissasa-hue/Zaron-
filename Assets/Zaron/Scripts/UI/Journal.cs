// Os estáticos deste arquivo se refazem sozinhos ao iniciar o jogo.
#pragma warning disable UAL0010, UAL0013
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Zaron
{
    /// <summary>Diário: missões, mapa, mochila, forja, alquimia, rituais, herói, lojas e baú. O jogo pausa enquanto está aberto.</summary>
    public class Journal : MonoBehaviour
    {
        static readonly string[] Tabs = { "MISSÕES", "MAPA", "MOCHILA", "FORJA", "ALQUIMIA", "RITUAIS", "HERÓI", "CÓDICE" };
        const int MaxRows = 5;
        static readonly string[] Pages = { "ARMAS", "ARMADURAS", "ROUPAS", "ARTEFATOS", "LENDÁRIOS", "MATERIAIS", "OBJETOS", "MONSTROS", "LUGARES", "ATRIBUTOS" };

        class Entry
        {
            public string Title, Body, Button;
            public Sprite Icon;
            public Color Color;
            public Action Action;
        }

        class Row
        {
            public RectTransform Box;
            public Text Title, Body, Button;
            public RectTransform ButtonBox;
            public Image Icon;
            public Action Action;
        }

        PlayerStats player;
        ArenaGame game;
        RectTransform window;
        Text header, note;
        RectTransform mapBox;
        readonly List<Text> tabLabels = new List<Text>();
        readonly List<Row> rows = new List<Row>();
        readonly List<Text> markers = new List<Text>();
        readonly List<Entry> entries = new List<Entry>();
        /// <summary>Botões da loja e do baú: comprar, vender, trocar ou guardar, retirar.</summary>
        readonly Text[] modes = new Text[10];
        BagGrid grid;
        Text pageLabel;
        RectTransform previous, next;
        string tab = Tabs[0];
        int mode;
        int page;
        Shop shop;

        public bool IsOpen { get { return window.gameObject.activeSelf; } }

        public void Setup(PlayerStats stats, ArenaGame arena)
        {
            player = stats;
            game = arena;
            Transform root = Ui.CreateCanvas(gameObject, 10);
            Vector2 middle = new Vector2(0.5f, 0.5f), top = new Vector2(0.5f, 1f);
            window = Ui.Panel("Diário", root, middle, Vector2.zero, new Vector2(1420f, 980f));

            for (int i = 0; i < Tabs.Length; i++)
            {
                string name = Tabs[i];
                tabLabels.Add(Ui.AddButton(name, window, top, new Vector2(-612f + i * 158f, -46f), new Vector2(152f, 60f), 20, delegate { Open(name); }));
            }
            Ui.AddButton("X", window, top, new Vector2(664f, -46f), new Vector2(64f, 60f), 28, Close);
            header = Ui.Text("Bolsa", window, 24, top, new Vector2(0f, -106f), new Vector2(1340f, 34f), TextAnchor.MiddleCenter);
            header.color = Ui.Gold;
            for (int i = 0; i < modes.Length; i++)
            {
                int index = i;
                modes[i] = Ui.AddButton("", window, top, new Vector2(-330f + i * 220f, -166f), new Vector2(212f, 54f), 23, delegate { PickMode(index); });
            }
            Vector2 bottom = new Vector2(0.5f, 0f);
            previous = (RectTransform)Ui.AddButton("<", window, bottom, new Vector2(-150f, 72f), new Vector2(90f, 50f), 28, delegate { page--; Refresh(); }).transform.parent;
            next = (RectTransform)Ui.AddButton(">", window, bottom, new Vector2(150f, 72f), new Vector2(90f, 50f), 28, delegate { page++; Refresh(); }).transform.parent;
            pageLabel = Ui.Text("Página", window, 22, bottom, new Vector2(0f, 72f), new Vector2(200f, 50f), TextAnchor.MiddleCenter);
            note = Ui.Text("Nota", window, 22, new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(1340f, 40f), TextAnchor.MiddleCenter);
            note.color = Ui.Dim;

            Image map = Ui.Image("Mapa", window, Color.white, Ui.Map);
            mapBox = map.rectTransform;
            Ui.Place(mapBox, middle, new Vector2(-305f, -45f), new Vector2(780f, 780f));
            foreach (Region region in Region.All)
            {
                Vector2 point = new Vector2(region.MapPoint.x, 1f - region.MapPoint.y);
                Ui.Place(Ui.Image("Marca", mapBox, region.City ? new Color(0.10f, 0.22f, 0.50f) : new Color(0.50f, 0.07f, 0.05f), Ui.Circle).rectTransform, point, Vector2.zero, Vector2.one * 24f);
                Text label = Ui.Text(region.Name, mapBox, 24, point, new Vector2(0f, 30f), new Vector2(320f, 34f), TextAnchor.MiddleCenter);
                label.text = region.Name;
                markers.Add(label);
                Region destination = region;
                Ui.Listen(label.rectTransform, delegate { Travel(destination); });
            }

            for (int i = 0; i < MaxRows; i++) rows.Add(CreateRow());
            grid = new BagGrid(window, player);
            window.gameObject.SetActive(false);
        }

        Row CreateRow()
        {
            Row row = new Row();
            Vector2 left = new Vector2(0f, 0.5f);
            row.Box = Ui.Image("Linha", window, new Color(0.12f, 0.10f, 0.095f, 0.95f), null).rectTransform;
            row.Title = Ui.Text("Título", row.Box, 27, left, Vector2.zero, Vector2.one, TextAnchor.UpperLeft);
            row.Title.color = Ui.Gold;
            row.Body = Ui.Text("Texto", row.Box, 21, left, Vector2.zero, Vector2.one, TextAnchor.UpperLeft);
            row.Button = Ui.AddButton("", row.Box, new Vector2(1f, 0.5f), Vector2.zero, new Vector2(210f, 62f), 23, delegate
            {
                if (row.Action == null) return;
                row.Action();
                if (IsOpen) Refresh();
            });
            row.ButtonBox = (RectTransform)row.Button.transform.parent;
            row.Icon = Ui.Image("Imagem", row.Box, Color.white, null);
            return row;
        }

        public void Open(string name)
        {
            page = 0;
            mode = 0;
            openBeast = -1;
            shop = null;
            if (name.StartsWith("LOJA:"))
            {
                shop = game.Shops[int.Parse(name.Substring(5))];
                name = "LOJA";
            }
            tab = name;
            Sound.Play("pagina", 0.8f);
            window.gameObject.SetActive(true);
            Ui.Modal = window;
            Time.timeScale = 0f;
            Refresh();
        }

        public void Close()
        {
            window.gameObject.SetActive(false);
            Ui.Modal = null;
            Time.timeScale = 1f;
        }

        void PickMode(int index)
        {
            if (tab == "LOJA" && index == 3)
            {
                Open(shop.Craft);
                return;
            }
            Sound.Play("pagina", 0.6f);
            mode = index;
            page = 0;
            openBeast = -1;
            Refresh();
        }

        void ShowModes()
        {
            string[] labels = { };
            if (tab == "LOJA") labels = new[] { "COMPRAR", "VENDER", "TROCAR", shop.Craft };
            else if (tab == "BAÚ") labels = new[] { "GUARDAR", "RETIRAR" };
            else if (tab == "MOCHILA") labels = new[] { "EQUIPAMENTO", "OBJETOS MÍSTICOS" };
            else if (tab == "CÓDICE") labels = Pages;
            else if (tab == "HERÓI") labels = new[] { "HERÓI", "PODERES", "FERAS", Talent.PathOf(player.Hero.Id, 0), Talent.PathOf(player.Hero.Id, 1), Talent.PathOf(player.Hero.Id, 2) };
            float step = Mathf.Min(240f, 1242f / Mathf.Max(1, labels.Length));
            for (int i = 0; i < modes.Length; i++)
            {
                string label = i < labels.Length ? labels[i] : null;
                RectTransform box = (RectTransform)modes[i].transform.parent;
                box.gameObject.SetActive(label != null);
                if (label == null) continue;
                Ui.Place(box, new Vector2(0.5f, 1f), new Vector2((i - (labels.Length - 1) * 0.5f) * step, -166f), new Vector2(step - 8f, 54f));
                modes[i].text = label;
                modes[i].fontSize = step < 200f ? 14 : 17;
                modes[i].color = i == mode ? Ui.Gold : Ui.Dim;
            }
        }

        void Refresh()
        {
            for (int i = 0; i < Tabs.Length; i++) tabLabels[i].color = Tabs[i] == tab ? Ui.Gold : Ui.Dim;
            string trophies = "";
            if (tab == "FORJA")
            {
                for (int i = 0; i < EnemyKind.Bosses.Length; i++)
                {
                    if (player.Trophies[i] > 0) trophies += "     " + EnemyKind.Bosses[i].Trophy + " " + player.Trophies[i];
                }
            }
            string materials = "";
            for (int i = 0; i < player.Materials.Length; i++)
            {
                if (i < 4 || player.Materials[i] > 0) materials += "     " + Item.MaterialNames[i] + " " + player.Materials[i];
            }
            header.text = "Ouro " + player.Gold + "     Flores " + player.Herbs + "     Estilhaços " + player.Shards + materials + trophies;
            header.fontSize = trophies.Length > 60 ? 15 : trophies.Length > 0 ? 17 : player.Materials[4] > 0 ? 22 : 24;
            note.text = "";
            entries.Clear();
            ShowModes();
            bool map = tab == "MAPA";
            mapBox.gameObject.SetActive(map);

            switch (tab)
            {
                case "MISSÕES": ShowQuests(); break;
                case "MAPA": ShowMap(); break;
                case "MOCHILA": ShowBag(); break;
                case "LOJA": ShowShop(); break;
                case "CÓDICE": ShowCodex(); break;
                case "CARAVANA":
                case "VOO": ShowTrip(); break;
                case "BAÚ": ShowChest(); break;
                case "CONTAGEM": ShowTrial(); break;
                case "FORJA": ShowForge(); break;
                case "ALQUIMIA": ShowAlchemy(); break;
                case "RITUAIS": ShowRites(); break;
                default: ShowHero(); break;
            }

            bool moded = tab == "LOJA" || tab == "BAÚ" || tab == "MOCHILA" || tab == "CÓDICE" || tab == "HERÓI";
            bool pictures = tab == "MOCHILA" && mode == 0;
            if (pictures) grid.Show();
            else grid.Hide();
            int perPage = moded ? 4 : MaxRows;
            int pages = Mathf.Max(1, (entries.Count + perPage - 1) / perPage);
            page = Mathf.Clamp(page, 0, pages - 1);
            previous.gameObject.SetActive(page > 0);
            next.gameObject.SetActive(page < pages - 1);
            pageLabel.text = pages > 1 ? (page + 1) + " de " + pages : "";

            // No mapa, os botões de página ficam embaixo da lista, para o desenho não cobri-los.
            float middle = map ? 400f : 0f;
            previous.anchoredPosition = new Vector2(middle - 150f, 72f);
            next.anchoredPosition = new Vector2(middle + 150f, 72f);
            pageLabel.rectTransform.anchoredPosition = new Vector2(middle, 72f);

            float width = map ? 560f : 1340f, height = map ? 140f : 136f, start = moded ? 216f : 288f;
            for (int i = 0; i < rows.Count; i++)
            {
                int index = page * perPage + i;
                bool show = i < perPage && index < entries.Count;
                rows[i].Box.gameObject.SetActive(show);
                if (!show) continue;
                Fill(rows[i], entries[index]);
                Layout(rows[i], map ? 400f : 0f, start - i * (height + 9f), width, height, map);
            }
        }

        static void Fill(Row row, Entry entry)
        {
            row.Title.text = entry.Title;
            row.Title.color = entry.Color;
            row.Body.text = entry.Body;
            row.Action = entry.Action;
            row.ButtonBox.gameObject.SetActive(entry.Button != null);
            row.Button.text = entry.Button ?? "";
            row.Icon.sprite = entry.Icon;
            row.Icon.gameObject.SetActive(entry.Icon != null);
            row.Button.color = entry.Action != null ? Ui.Gold : new Color(0.40f, 0.36f, 0.33f);
        }

        static void Layout(Row row, float x, float y, float width, float height, bool narrow)
        {
            bool button = row.ButtonBox.gameObject.activeSelf;
            Ui.Place(row.Box, new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(width, height));
            // Com imagem, o texto começa depois dela.
            float shift = row.Icon.gameObject.activeSelf ? height - 14f : 0f;
            if (shift > 0f) Ui.Place(row.Icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(height * 0.5f, 0f), Vector2.one * (height - 20f));
            float text = width - 40f - shift - (button ? (narrow ? 170f : 230f) : 0f);
            Vector2 left = new Vector2(0f, 1f);
            Ui.Place(row.Title.rectTransform, left, new Vector2(20f + shift + text * 0.5f, -26f), new Vector2(text, 34f));
            Ui.Place(row.Body.rectTransform, left, new Vector2(20f + shift + text * 0.5f, -(height * 0.5f + 22f)), new Vector2(text, height - 48f));
            Ui.Place(row.ButtonBox, new Vector2(1f, 0.5f), new Vector2(narrow ? -90f : -122f, 0f), new Vector2(narrow ? 152f : 210f, 62f));
        }

        /// <summary>Sem texto de botão, a linha é só informativa. Sem ação, o botão aparece apagado.</summary>
        void Add(string title, string body, string button, Action action)
        {
            Add(title, body, button, action, Ui.Gold);
        }

        void Add(string title, string body, string button, Action action, Color color)
        {
            entries.Add(new Entry { Icon = tab == "MISSÕES" || tab == "MAPA" ? null : Icons.Find(title), Title = title, Body = body, Button = button, Action = action, Color = color });
        }

        void ShowBag()
        {
            if (mode == 1)
            {
                ShowMystics();
                return;
            }
            note.text = "Mochila " + player.Bag.Count + "/" + PlayerStats.BagSize + ". Toque em um item para ver a ficha. Venda para os comerciantes ou guarde no baú da cidade.";
        }

        void ShowMystics()
        {
            for (int i = 0; i < Catalog.Mystics.Length; i++)
            {
                if (player.Mystics[i] == 0) continue;
                MysticKind kind = (MysticKind)i;
                bool ready = player.Quick == kind;
                Action pick = null;
                if (!ready) pick = delegate { player.Quick = kind; };
                Add(Catalog.Mystics[i].Name + " (" + player.Mystics[i] + ")", Catalog.Mystics[i].Effect, ready ? "NO ATALHO" : "PÔR NO ATALHO", pick);
            }
            if (entries.Count == 0) Add("Nenhum objeto místico", "Compre na tenda dos objetos místicos ou procure nos baús das regiões.", null, null);
            note.text = "O objeto do atalho aparece no canto de baixo da tela. No teclado, use a tecla V.";
        }

        /// <summary>Destinos da caravana ou do voo.</summary>
        void ShowTrip()
        {
            bool flight = tab == "VOO";
            foreach (Region entry in Region.All)
            {
                Region region = entry;
                if (game.Region == region || !game.IsOpen(region)) continue;
                Action go = null;
                if (flight) go = delegate { Close(); game.FlyTo(region); };
                else if (player.CanPay(game.FareTo(region))) go = delegate { Close(); game.RideTo(region); };
                Add(region.Name, region.Text + (flight ? "" : "\nPassagem: " + game.FareTo(region)), flight ? "VOAR" : "PARTIR", go);
            }
            note.text = flight ? "Quem chega voando ganha vida cheia e +30% de dano por 60 segundos." : "Na estrada sempre acontece alguma coisa. O que você escolher muda o que ganha ou perde.";
        }

        // ---------- códice ----------

        void ShowCodex()
        {
            int found = 0;
            switch (mode)
            {
                case 0: found = GearPage(Catalog.Weapons, "Monstros, baús, ferreiros e tendas de armas."); break;
                case 1: found = GearPage(Catalog.Armors, "Monstros, baús, ferreiros e tendas de armaduras."); break;
                case 2: found = GearPage(Catalog.Cloths, "Monstros, baús e costureiras."); break;
                case 3: found = GearPage(Catalog.Relics, "Monstros, baús e antiquários."); break;
                case 4: found = GearPage(Catalog.Legends, "Chefes, com muita sorte, e a loja de raridades."); break;
                case 5:
                    for (int i = 0; i < Item.MaterialNames.Length; i++) Add(Item.MaterialNames[i] + "     você tem " + player.Materials[i], Catalog.MaterialTexts[i] + " Vale " + PlayerStats.MaterialValue[i] + " ouro.", null, null);
                    Add("Flor-de-cinza     você tem " + player.Herbs, "Nasce no chão das regiões e brilha em roxo. Base de frascos, elixires e rituais.", null, null);
                    Add("Estilhaço divino     você tem " + player.Shards, "Pedaço de um deus. Vem do chão, dos baús e dos inimigos grandes. Quase tudo na forja pede.", null, null);
                    foreach (EnemyKind boss in EnemyKind.Bosses) Add(boss.Trophy + "     você tem " + player.Trophies[boss.Index], "Troféu de " + boss.Title + ". Usado na forja para machados e asas.", null, null);
                    break;
                case 6: ObjectsPage(); break;
                case 7:
                    foreach (EnemyKind kind in EnemyKind.All)
                    {
                        int slain;
                        player.Slain.TryGetValue(kind.Name, out slain);
                        if (slain > 0) found++;
                        if (slain == 0) Add("???", "Você ainda não venceu este " + (kind.Boss ? "chefe." : "monstro.") + " Procure em: " + HomeOf(kind) + ".", null, null, Ui.Dim);
                        else Add(kind.Title + (kind.Boss ? "     CHEFE" : "") + "     vencidos: " + slain, kind.Text + "\nVida " + kind.Health + "     Dano " + kind.Damage + "     Vive em: " + HomeOf(kind), null, null, kind.Boss ? new Color(1f, 0.52f, 0.35f) : Ui.Gold);
                    }
                    note.text = "Monstros vencidos: " + found + " de " + EnemyKind.All.Length + ". Os números crescem com a horda e com a região.";
                    return;
                case 9:
                    Add("Como funciona", "Cada raridade acima de Gasto dá mais um atributo sorteado: Forjado tem 1, Rúnico 2, Divino 3 e Lendário 4, mais um poder só dele. Na forja, você sorteia de novo os atributos do que está vestindo.", null, null);
                    for (int i = 0; i < Affix.Count; i++) Add(Affix.NameOf(i) + "     vestindo: " + player.Bonus((AffixKind)i) + "%", Affix.NoteOf(i) + "\nCada item dá de " + Affix.RangeOf(i) + "%.", null, null);
                    for (int i = 1; i < EnemyAI.TraitTexts.Length; i++) Add("Campeão " + EnemyAI.TraitName((EliteTrait)i), EnemyAI.TraitTexts[i] + " Campeões têm um círculo colorido no chão e sempre soltam um item.", null, null, new Color(1f, 0.52f, 0.35f));
                    break;
                default:
                    Add("A Contagem de Zaron", "O desafio sem fim. Os obeliscos ficam na parte oeste das cidades e acordam depois de Karduun. Sua maior contagem: " + game.TrialBest + ".", null, null);
                    Add("O Refúgio     conforto " + game.Home.Comfort, "Sua clareira. Tecla H ou o botão CASA levam até lá. Um cômodo precisa de piso, paredes, porta, luz, mesa e cama; então alguém vem morar e junta presentes. Cada tipo de móvel dá 1% de vida.\nMadeira e pedra vêm das árvores e rochas de lá e de cada horda vencida.", null, null);
                    Add("O Submundo", Region.Underworld.Text + "\nAs fendas se abrem depois das hordas e sempre depois de um chefe. Sua camada mais funda: " + game.DeepestLayer + ".", null, null);
                    Add("Eventos do céu", "Lua de Sangue: mais inimigos e itens melhores. Chuva de Estrelas: caem estilhaços. Maré das Trevas: o Submundo invade. Eclipse: os Carniceiros sobem e a sorte dobra.\nPodem começar em qualquer horda, a partir da segunda.", null, null);
                    foreach (Region region in Region.All)
                    {
                        List<string> roads = new List<string>();
                        foreach (Region next in Region.RoadsFrom(region.Id)) roads.Add(next.Name);
                        Add(region.Name + (region.City ? "     CIDADE" : ""), region.Text + "\nEstradas: " + string.Join(", ", roads.ToArray()) + ".", null, null);
                    }
                    break;
            }
            int total = mode == 0 ? Catalog.Weapons.Length : mode == 1 ? Catalog.Armors.Length : mode == 2 ? Catalog.Cloths.Length : mode == 3 ? Catalog.Relics.Length : Catalog.Legends.Length;
            note.text = mode < 5 ? "Encontrados: " + found + " de " + total + ". A raridade sobe assim: Gasto, Forjado, Rúnico, Divino e Lendário." : "";
        }

        int GearPage(ItemBase[] list, string source)
        {
            int found = 0;
            foreach (ItemBase entry in list)
            {
                bool known = player.Known.Contains(entry.Name);
                if (known) found++;
                int low = Mathf.RoundToInt(Item.PowerFor(entry.Slot, entry.Legend ? Rarity.Legendary : Rarity.Worn, player.Level, 0.88f) * entry.Factor);
                int high = Mathf.RoundToInt(Item.PowerFor(entry.Slot, entry.Legend ? Rarity.Legendary : Rarity.Divine, player.Level, 1.12f) * entry.Factor);
                string power = Item.Effect(entry.Slot, "+" + low + " a +" + high);
                Add(entry.Name + (known ? "     ENCONTRADO" : ""), entry.Text + (entry.Legend ? " PODER: " + entry.PowerText : "") + "\nNo seu nível: " + power + ". Onde: " + source, null, null, entry.Legend ? Item.ColorOf(Rarity.Legendary) : known ? Ui.Gold : Ui.Parchment);
            }
            return found;
        }

        void ObjectsPage()
        {
            Add("Frasco de vida     você tem " + player.Potions, "Cura 45% da vida. Cabem " + PlayerStats.MaxPotions + " no cinto.\nReceita: " + PlayerStats.PotionPrice, null, null);
            Add("Elixir da Força     você tem " + player.PowerElixirs, "+30% de dano por 45 segundos.\nReceita: " + PlayerStats.ElixirPrice, null, null);
            Add("Elixir de Pedra     você tem " + player.StoneElixirs, "30% menos dano recebido por 45 segundos.\nReceita: " + PlayerStats.ElixirPrice, null, null);
            for (int i = 0; i < Catalog.Mystics.Length; i++)
            {
                Mystic entry = Catalog.Mystics[i];
                Add(entry.Name + "     você tem " + player.Mystics[i], entry.Effect + " " + entry.Text + "\nCusta " + entry.Price + " ouro na tenda dos objetos místicos.", null, null);
            }
            for (int i = 0; i < PlayerStats.Axes.Length; i++) Add("Machado: " + PlayerStats.Axes[i].Name + (player.AxeRank > i ? "     CONSTRUÍDO" : ""), "Total de +" + 9 * (i + 1) + " de dano.\nReceita: " + PlayerStats.Axes[i], null, null);
            for (int i = 0; i < PlayerStats.Wings.Length; i++) Add("Asas: " + PlayerStats.Wings[i].Name + (player.WingRank > i ? "     CONSTRUÍDAS" : ""), "Total de +" + 7 * (i + 1) + "% de velocidade e +" + 25 * (i + 1) + " de vida.\nReceita: " + PlayerStats.Wings[i], null, null);
        }

        static string HomeOf(EnemyKind kind)
        {
            foreach (Region region in Region.All) if (region.Small == kind || region.Large == kind || region.Boss == kind) return region.Name;
            return Region.Underworld.Name;
        }

        string Compare(Item item)
        {
            return BagGrid.Compare(player, item);
        }

        void ShowShop()
        {
            if (mode == 1)
            {
                foreach (Item entry in player.Bag)
                {
                    Item item = entry;
                    Add(item.Name + "     Ele paga " + item.Value + " ouro", Compare(item) + ". " + item.Details(), "VENDER", delegate { player.Sell(item); }, Item.ColorOf(item.Rarity));
                }
                for (int i = 0; i < player.Materials.Length; i++)
                {
                    MaterialKind kind = (MaterialKind)i;
                    if (player.Materials[i] > 0) Add(Item.MaterialNames[i] + " (" + player.Materials[i] + ")", "Ele paga " + PlayerStats.MaterialValue[i] + " ouro por unidade.", "VENDER 1", delegate { player.SellMaterial(kind); });
                }
                if (entries.Count == 0) Add("Nada para vender", "Traga equipamentos e materiais que os monstros soltam.", null, null);
            }
            else
            {
                bool swap = mode == 2;
                foreach (Offer entry in swap ? shop.Swaps : shop.Stock)
                {
                    Offer offer = entry;
                    string body = (offer.Text != "" ? offer.Text + "\n" : "") + (offer.Item != null ? "" : (swap ? "Em troca de " : "Custa ") + offer.Price);
                    Action action = null;
                    if (player.CanBuy(offer)) action = delegate { player.Buy(offer); };
                    Add(offer.Title + (offer.Item != null ? "     " + offer.Price + "     " + Compare(offer.Item) : ""), body, offer.Sold ? "VENDIDO" : swap ? "TROCAR" : "COMPRAR", action, offer.Item != null ? Item.ColorOf(offer.Item.Rarity) : Ui.Gold);
                }
            }
            note.text = shop.Name + ". Mochila " + player.Bag.Count + "/" + PlayerStats.BagSize + (player.BagFull ? ", cheia." : ".");
        }

        void ShowChest()
        {
            bool store = mode == 0;
            foreach (Item entry in store ? player.Bag : player.Chest)
            {
                Item item = entry;
                Action action = null;
                if (store && player.Chest.Count < PlayerStats.ChestSize) action = delegate { player.Store(item); };
                if (!store && !player.BagFull) action = delegate { player.Withdraw(item); };
                Add(item.Name, Compare(item) + ". " + item.Details(), store ? "GUARDAR" : "RETIRAR", action, Item.ColorOf(item.Rarity));
            }
            if (entries.Count == 0) Add(store ? "Mochila vazia" : "Baú vazio", "Os equipamentos que os monstros soltam vão para a mochila.", null, null);
            note.text = "Baú " + player.Chest.Count + "/" + PlayerStats.ChestSize + ". Mochila " + player.Bag.Count + "/" + PlayerStats.BagSize + ". O mesmo baú abre em todas as cidades.";
        }

        void ShowQuests()
        {
            for (int i = 0; i < game.Quests.Active.Length; i++)
            {
                Quest quest = game.Quests.Active[i];
                if (quest == null) continue;
                int slot = i;
                Action claim = null;
                if (quest.Done) claim = delegate { game.Quests.Claim(slot); };
                Add((quest.Main ? "História: " : "") + quest.Title, quest.Text + "\n" + quest.Counter + "     " + quest.RewardText, quest.Done ? "RECEBER" : "EM CURSO", claim);
            }
            if (game.Quests.Active[0] == null) Add("História", "Você terminou os capítulos que existem até agora. Os contratos continuam.", null, null);
        }

        void ShowMap()
        {
            for (int i = 0; i < Region.All.Length; i++)
            {
                Region region = Region.All[i];
                bool here = game.Region == region, open = game.IsOpen(region);
                markers[i].color = here ? new Color(1f, 0.9f, 0.5f) : open ? Ui.Parchment : new Color(0.55f, 0.50f, 0.45f);
                string text = open ? region.Text : "Caminho fechado. Derrote " + ShortName(EnemyKind.Bosses[region.LockedBy]) + " para passar.";
                Action go = null;
                if (open && !here) go = delegate { Travel(region); };
                Add(region.Name, text, here ? "AQUI" : open ? "VIAJAR" : "FECHADO", go);
            }
            note.text = "Azul: cidades. Vermelho: regiões com hordas e chefe. Dá para ir também a pé pelas placas, de caravana ou voando.";
        }

        static string ShortName(EnemyKind boss)
        {
            string name = boss.Name.Substring(0, boss.Name.IndexOf(','));
            return name.Substring(0, 1) + name.Substring(1).ToLower();
        }

        void Travel(Region region)
        {
            if (game.Region == region || !game.IsOpen(region) || player.IsDead) return;
            Close();
            game.Travel(region);
        }

        void Offer(string title, string effect, Recipe price, string verb, Action action)
        {
            Add(title, effect + "\nCusta " + price, verb, player.CanPay(price) && InPlace ? action : null);
        }

        void Craft(string kind, Recipe[] list, int rank, string effect, Action action)
        {
            if (rank >= list.Length) Add(kind + ": " + list[rank - 1].Name, "Nível máximo. " + effect, null, null);
            else Add(kind + " " + (rank + 1) + "/" + list.Length + ": " + list[rank].Name, effect + "\nCusta " + list[rank], "CONSTRUIR", player.CanPay(list[rank]) && InPlace ? action : null);
        }

        /// <summary>Forja e rituais só funcionam nas cidades. Alquimia funciona em qualquer lugar.</summary>
        bool InPlace { get { return tab == "ALQUIMIA" || game.Region.City || game.AtHome && game.Home.Built(tab == "FORJA" ? HomeKind.Forge : HomeKind.Altar); } }

        void ShowForge()
        {
            Craft("Machado épico", PlayerStats.Axes, player.AxeRank, "+9 de dano por nível. Troca a arma que aparece na mão.", player.ForgeAxe);
            Craft("Asas", PlayerStats.Wings, player.WingRank, "+7% de velocidade, +25 de vida e esquiva mais rápida por nível.", player.ForgeWings);
            int weapon = player.WeaponRank, armor = player.ArmorRank, strength = player.Strength;
            Offer("Afiar arma, nível " + (weapon + 1), "+4 de dano. Total atual: +" + 4 * weapon, PlayerStats.WeaponPrice(weapon), "MELHORAR", player.ForgeWeapon);
            Offer("Reforçar armadura, nível " + (armor + 1), "+12 de vida e 3% menos dano recebido. Proteção atual: " + Mathf.RoundToInt(player.Protection * 100f) + "%", PlayerStats.ArmorPrice(armor), "MELHORAR", player.ForgeArmor);
            Offer("Treinar força, nível " + (strength + 1), "+6% de dano em tudo. Total atual: +" + 6 * strength + "%", PlayerStats.StrengthPrice(strength), "TREINAR", player.TrainStrength);
            foreach (ItemSlot slot in new[] { ItemSlot.Weapon, ItemSlot.Armor, ItemSlot.Cloth, ItemSlot.Relic })
            {
                Item item = player.Wearing(slot);
                if (item == null || item.Rarity == Rarity.Worn) continue;
                Recipe price = player.RerollPrice(item);
                Action again = null;
                if (player.CanPay(price) && InPlace) again = delegate { player.Reroll(item); };
                Add("Sortear atributos: " + item.Name, (item.Affixes.Count > 0 ? item.AffixText : "Ainda sem atributos.") + "\nTroca todos por outros, melhores ou piores. Custa " + price, "SORTEAR", again, Item.ColorOf(item.Rarity));
            }
            if (!InPlace) note.text = "A forja só funciona nas cidades e na sua casa. Viaje pelo MAPA até Valdréa, Nevhara ou Azhkar.";
            else note.text = "Troféus caem dos chefes. Materiais caem dos monstros e são vendidos no mercado.";
        }

        void ShowAlchemy()
        {
            Offer("Frasco de vida", "Cura 45% da vida. No cinto: " + player.Potions + " de " + PlayerStats.MaxPotions, PlayerStats.PotionPrice, "PREPARAR", player.Potions < PlayerStats.MaxPotions ? player.BrewPotion : (Action)null);
            Offer("Elixir da Força", "+30% de dano por 45 segundos. Você tem " + player.PowerElixirs, PlayerStats.ElixirPrice, "PREPARAR", player.BrewPowerElixir);
            Offer("Elixir de Pedra", "30% menos dano recebido por 45 segundos. Você tem " + player.StoneElixirs, PlayerStats.ElixirPrice, "PREPARAR", player.BrewStoneElixir);
            Offer("Essência Vital", "+10 de vida máxima para sempre. Já bebeu " + player.Vitality, PlayerStats.VitalityPrice, "BEBER", player.BrewVitality);
            note.text = "As flores-de-cinza nascem nas regiões. Elas brilham em roxo.";
        }

        void ShowRites()
        {
            int heart = player.HeartRites, sap = player.SapRites;
            Offer("Ritual do Coração, nível " + (heart + 1), "+25 de vida máxima para sempre. Total atual: +" + 25 * heart, PlayerStats.HeartPrice(heart), "REALIZAR", player.RiteOfHeart);
            if (sap >= 5) Add("Ritual da Seiva", "Nível máximo: você recupera 3% da vida por segundo.", null, null);
            else Offer("Ritual da Seiva, nível " + (sap + 1) + " de 5", "Recupera mais 0,6% da vida por segundo, sempre.", PlayerStats.SapPrice(sap), "REALIZAR", player.RiteOfSap);
            if (player.SecondBreath) Add("Ritual do Segundo Fôlego", "Feito. Um golpe fatal deixa você vivo e cura 40%, a cada 2 minutos.", null, null);
            else Offer("Ritual do Segundo Fôlego", "Um golpe fatal deixa você vivo e cura 40%, a cada 2 minutos.", PlayerStats.BreathPrice, "REALIZAR", player.RiteOfBreath);
            if (player.TearRite) Add("Ritual das Lágrimas", "Feito. +15% de vida e +10% de dano para sempre.", null, null);
            else Offer("Ritual das Lágrimas", "Beba o choro de um dragão: +15% de vida e +10% de dano para sempre.", PlayerStats.TearPrice, "REALIZAR", player.RiteOfTears);
            note.text = InPlace ? "Os menires escutam. Cada ritual cobra mais que o anterior." : "Os rituais só funcionam no círculo das cidades ou no altar da sua casa.";
        }

        /// <summary>Um caminho por página: três degraus e o botão de esquecer tudo.</summary>
        void ShowTalents(int path)
        {
            for (int i = path * 3; i < path * 3 + 3; i++)
            {
                int index = i;
                Talent talent = Talent.Of(player.Hero, index);
                int rank = player.Talents[index], max = Talent.MaxOf(index);
                bool locked = index % 3 > 0 && player.Talents[index - 1] < Talent.Needed;
                string body = talent.Text + (locked ? "\nPede " + Talent.Needed + " pontos em " + Talent.Of(player.Hero, index - 1).Name + "." : "");
                Action learn = null;
                if (player.CanLearn(index)) learn = delegate { player.LearnTalent(index); };
                Add(talent.Name + "     " + rank + "/" + max, body, rank >= max ? "COMPLETO" : locked ? "FECHADO" : "APRENDER", learn, rank > 0 ? Ui.Gold : locked ? Ui.Dim : Ui.Parchment);
            }
            bool can = player.FreePoints < player.Level - 1 && player.CanPay(player.ForgetPrice);
            Add("Esquecer tudo", "Devolve todos os pontos dos três caminhos para você montar de outro jeito.\nCusta " + player.ForgetPrice, "ESQUECER", can ? player.ForgetTalents : (Action)null);
            note.text = "Pontos livres: " + player.FreePoints + ". Você ganha um ponto por nível.";
        }

        void ShowTrial()
        {
            int next = game.TrialBest + 1;
            if (!game.TrialOpen)
            {
                Add("Os obeliscos dormem", "Derrote Karduun, na Garganta de Karduun, e Zaron voltará a contar.", null, null);
                return;
            }
            Add("Contagem " + next, "O próximo desafio. Vença para abrir o " + (next + 1) + ".", "COMEÇAR", delegate { Close(); game.StartTrial(next); });
            foreach (int step in new[] { 0, 2, 5 })
            {
                int level = game.TrialBest - step;
                if (level < 1) continue;
                Add("Contagem " + level, "Você já venceu esta. Boa para juntar itens.", "REPETIR", delegate { Close(); game.StartTrial(level); });
            }
            note.text = "Encha a barra derrotando monstros e vença o guardião em " + ArenaGame.TrialTime / 60 + " minutos. Cair custa 10 segundos. Cada contagem é mais difícil e solta itens melhores.";
        }

        void ShowHero()
        {
            if (mode > 0)
            {
                if (mode == 1) ShowPowers();
                else if (mode == 2) ShowBeasts();
                else ShowTalents(mode - 3);
                return;
            }
            if (player.FreePoints > 0) note.text = "Você tem " + player.FreePoints + (player.FreePoints == 1 ? " ponto" : " pontos") + " de talento para gastar nos caminhos acima.";
            HeroClass hero = player.Hero;
            Add(player.Title + ", nível " + player.Level, "Dano " + player.Damage + "     Vida " + player.Health.Max + "     Proteção " + Mathf.RoundToInt(player.Protection * 100f) + "%     Crítico " + Mathf.RoundToInt(12f + player.CriticalBonus * 100f) + "%     Rapidez +" + Mathf.RoundToInt(player.HasteFactor * 100f - 100f) + "%     Exp. " + player.Xp + "/" + player.XpToNext + "\n" + hero.Passive, null, null);
            Add("Salvar", "O jogo salva sozinho a cada 20 segundos, em cada viagem e ao fechar. Você volta na última cidade.", "SALVAR AGORA", game.SaveNow);

            string[] titles = hero.TitlesFor(player.Female);
            string steps = "";
            for (int i = 0; i < titles.Length; i++) steps += (i > 0 ? "   >   " : "") + (i <= player.Stage ? "[" + titles[i] + "]" : titles[i] + " (nível " + HeroClass.StageLevels[i] + ")");
            Add("Evolução " + (player.Stage + 1) + " de 4", steps + "\nCada evolução dá +8% de dano e de vida.", null, null);

            Add(hero.SkillName + " e " + hero.PowerName, hero.SkillText + " Custa " + Mathf.RoundToInt(player.SkillCost) + " de " + hero.Resource + ".\n" + hero.PowerText + " Custa " + hero.PowerCost + " de " + hero.Resource + ".", null, null);
            Add("Equipamento", "Arma: " + Describe(player.Weapon) + "     Armadura: " + Describe(player.Armor) + "\nRoupa: " + Describe(player.Cloth) + "     Artefato: " + Describe(player.Relic), null, null);
            Add("Som: " + new[] { "ligado", "sem música", "desligado" }[Sound.Mode], "Alterna entre tudo ligado, só efeitos e silêncio.", "MUDAR", Sound.NextMode);
            if (Desktop.Here)
            {
                Add("Tela: " + (Desktop.Full ? "cheia" : "janela"), "Alterna entre tela cheia e janela. Também na tecla F11.", "MUDAR", Desktop.ToggleScreen);
                Add("Qualidade: " + Desktop.QualityName, "Se o jogo engasgar, escolha a leve. Muda sombras, luzes e serrilhado.", "MUDAR", Desktop.NextQuality);
            }
            Add("Trocar de personagem", "Volta à tela inicial. O progresso fica salvo, e cada classe tem o seu.", "TROCAR", game.ChooseAgain);
            if (Desktop.Here) Add("Sair do jogo", "Salva e fecha.", "SAIR", delegate { game.SaveNow(); Desktop.Quit(); });
        }

        /// <summary>Fera aberta na ficha detalhada, ou -1 para a lista.</summary>
        int openBeast = -1;

        void ShowBeasts()
        {
            if (openBeast >= 0)
            {
                ShowForms(PetKind.All[openBeast]);
                return;
            }
            int found = 0;
            foreach (PetKind entry in PetKind.All)
            {
                PetKind kind = entry;
                int index = kind.Index, form = PetKind.FormOf(player.Bonds[index]);
                bool owned = player.Pets[index];
                string home = Region.Of(kind.Home).Name;
                if (owned) found++;
                string state = !owned ? "não conquistada" : player.Bonds[index] >= PetKind.MaxBond ? "laço máximo" : "laço " + player.Bonds[index] + " (" + player.PetKills[index] + " de " + PetKind.BondGoal(player.Bonds[index]) + " vitórias)";
                string body = owned ? "Forma " + (form + 1) + " de 4. " + kind.GiftOf(form) + "\nPara você: " + kind.BoonText(form) + "."
                    : "Vive em: " + home + ". Para confiar em você, pede: " + kind.Offer + ".\nPara você: " + kind.BoonText(0) + ". Na última forma: " + kind.BoonText(3) + ".";
                Add((owned ? kind.TitleOf(player.Bonds[index]) : kind.Name) + "     " + state, body, "VER FORMAS", delegate { openBeast = index; page = 0; }, owned ? Ui.Gold : Ui.Dim);
                entries[entries.Count - 1].Icon = Icons.Beast(index, owned ? form : 0);
            }
            note.text = "Feras conquistadas: " + found + " de " + PetKind.Count + ". A vantagem vale enquanto a fera está em campo. Tecla T invoca e dispensa.";
        }

        /// <summary>As quatro formas de uma fera, com corpo, dom, vantagem, vida e dano.</summary>
        void ShowForms(PetKind kind)
        {
            int index = kind.Index, now = PetKind.FormOf(player.Bonds[index]);
            bool owned = player.Pets[index], out_ = Pet.Active != null && Pet.Active.Kind == kind;
            for (int form = 0; form < 4; form++)
            {
                int bond = owned && form == now ? player.Bonds[index] : form * 2;
                string when = owned && form == now ? "forma atual" : owned && form < now ? "já passou" : form == 0 ? "ao conquistar" : "no laço " + form * 2;
                string button = form == 0 ? "VOLTAR" : form == 1 && owned ? out_ ? "EM CAMPO" : "INVOCAR" : null;
                Action act = null;
                if (form == 0) act = delegate { openBeast = -1; page = 0; };
                else if (form == 1 && owned && !out_) act = delegate { game.ChoosePet(index); };
                Add(kind.Forms[form] + "     " + when, kind.LookOf(form) + " " + kind.GiftOf(form) + "\nPara você: " + kind.BoonText(form) + ".     Vida " + player.PetLife(kind, bond) + "     Dano " + Mathf.RoundToInt(player.Damage * player.PetForce(kind, bond)), button, act, owned && form <= now ? Ui.Gold : Ui.Dim);
                entries[entries.Count - 1].Icon = Icons.Beast(index, form);
            }
            note.text = owned ? kind.Text + " O laço cresce com cada vitória ao lado dela." : "Vive em: " + Region.Of(kind.Home).Name + ". Canse a fera até ela se render e ofereça: " + kind.Offer + ".";
        }

        void ShowPowers()
        {
            HeroClass hero = player.Hero;
            string[] keys = { "botão direito ou E", "R", "1", "2", "3", "4" };
            for (int i = 0; i < keys.Length; i++)
            {
                Ability ability = i < 2 ? null : Ability.Of(hero.Id, i - 2);
                bool open = ability == null || player.Level >= Ability.Levels[i - 2];
                string name = i == 0 ? hero.SkillName : i == 1 ? hero.PowerName : ability.Name;
                string text = i == 0 ? hero.SkillText : i == 1 ? hero.PowerText : ability.Text;
                float cost = i == 0 ? player.SkillCost : i == 1 ? hero.PowerCost : ability.Cost;
                Add(name + (open ? "" : "     abre no nível " + Ability.Levels[i - 2]), text + "\nCusta " + Mathf.RoundToInt(cost) + " de " + hero.Resource + (ability == null ? "." : ". Volta em " + ability.Cooldown + " segundos.") + "     No teclado: " + keys[i] + ".", null, null, open ? Ui.Gold : Ui.Dim);
                entries[entries.Count - 1].Icon = Icons.Power(Ability.IconOf(hero.Id, i));
            }
            note.text = "Os poderes ficam na barra de baixo da tela. O dano deles cresce com o primeiro talento da classe.";
        }

        static string Describe(Item item)
        {
            return item == null ? "vazio" : item.Name + ", +" + item.Power;
        }
    }
}
