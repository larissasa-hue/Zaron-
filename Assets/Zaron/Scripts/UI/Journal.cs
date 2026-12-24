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
        static readonly string[] Tabs = { "MISSÕES", "MAPA", "MOCHILA", "FORJA", "ALQUIMIA", "RITUAIS", "HERÓI" };
        const int MaxRows = 5;

        class Entry
        {
            public string Title, Body, Button;
            public Color Color;
            public Action Action;
        }

        class Row
        {
            public RectTransform Box;
            public Text Title, Body, Button;
            public RectTransform ButtonBox;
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
        readonly Text[] modes = new Text[4];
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
                tabLabels.Add(Ui.AddButton(name, window, top, new Vector2(-590f + i * 176f, -46f), new Vector2(170f, 60f), 22, delegate { Open(name); }));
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
            return row;
        }

        public void Open(string name)
        {
            page = 0;
            mode = 0;
            shop = null;
            if (name.StartsWith("LOJA:"))
            {
                shop = game.Shops[int.Parse(name.Substring(5))];
                name = "LOJA";
            }
            tab = name;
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
            mode = index;
            page = 0;
            Refresh();
        }

        void ShowModes()
        {
            string[] labels = { null, null, null, null };
            if (tab == "LOJA") labels = new[] { "COMPRAR", "VENDER", "TROCAR", shop.Craft };
            else if (tab == "BAÚ") labels = new[] { "GUARDAR", "RETIRAR", null, null };
            for (int i = 0; i < modes.Length; i++)
            {
                modes[i].transform.parent.gameObject.SetActive(labels[i] != null);
                modes[i].text = labels[i] ?? "";
                modes[i].color = i == mode ? Ui.Gold : Ui.Dim;
            }
        }

        void Refresh()
        {
            for (int i = 0; i < Tabs.Length; i++) tabLabels[i].color = Tabs[i] == tab ? Ui.Gold : Ui.Dim;
            string trophies = "";
            for (int i = 0; i < EnemyKind.Bosses.Length; i++)
            {
                if (player.Trophies[i] > 0) trophies += "     " + EnemyKind.Bosses[i].Trophy + " " + player.Trophies[i];
            }
            string materials = "";
            for (int i = 0; i < player.Materials.Length; i++) materials += "     " + Item.MaterialNames[i] + " " + player.Materials[i];
            header.text = "Ouro " + player.Gold + "     Flores " + player.Herbs + "     Estilhaços " + player.Shards + materials + trophies;
            header.fontSize = trophies.Length > 0 ? 18 : 22;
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
                case "BAÚ": ShowChest(); break;
                case "FORJA": ShowForge(); break;
                case "ALQUIMIA": ShowAlchemy(); break;
                case "RITUAIS": ShowRites(); break;
                default: ShowHero(); break;
            }

            bool moded = tab == "LOJA" || tab == "BAÚ";
            int perPage = moded ? 4 : MaxRows;
            int pages = Mathf.Max(1, (entries.Count + perPage - 1) / perPage);
            page = Mathf.Clamp(page, 0, pages - 1);
            previous.gameObject.SetActive(page > 0);
            next.gameObject.SetActive(page < pages - 1);
            pageLabel.text = pages > 1 ? (page + 1) + " de " + pages : "";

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
            row.Button.color = entry.Action != null ? Ui.Gold : new Color(0.40f, 0.36f, 0.33f);
        }

        static void Layout(Row row, float x, float y, float width, float height, bool narrow)
        {
            bool button = row.ButtonBox.gameObject.activeSelf;
            Ui.Place(row.Box, new Vector2(0.5f, 0.5f), new Vector2(x, y), new Vector2(width, height));
            float text = width - 40f - (button ? (narrow ? 170f : 230f) : 0f);
            Vector2 left = new Vector2(0f, 1f);
            Ui.Place(row.Title.rectTransform, left, new Vector2(20f + text * 0.5f, -26f), new Vector2(text, 34f));
            Ui.Place(row.Body.rectTransform, left, new Vector2(20f + text * 0.5f, -(height * 0.5f + 22f)), new Vector2(text, height - 48f));
            Ui.Place(row.ButtonBox, new Vector2(1f, 0.5f), new Vector2(narrow ? -90f : -122f, 0f), new Vector2(narrow ? 152f : 210f, 62f));
        }

        /// <summary>Sem texto de botão, a linha é só informativa. Sem ação, o botão aparece apagado.</summary>
        void Add(string title, string body, string button, Action action)
        {
            Add(title, body, button, action, Ui.Gold);
        }

        void Add(string title, string body, string button, Action action, Color color)
        {
            entries.Add(new Entry { Title = title, Body = body, Button = button, Action = action, Color = color });
        }

        void ShowBag()
        {
            string[] slots = { "Arma", "Armadura", "Artefato" };
            Item[] worn = { player.Weapon, player.Armor, player.Relic };
            string text = "";
            for (int i = 0; i < 3; i++) text += (i > 0 ? "\n" : "") + slots[i] + ": " + Describe(worn[i]);
            Add("Equipado", text, null, null);
            foreach (Item entry in player.Bag)
            {
                Item item = entry;
                Add(item.Name, item.Describe() + "\n" + Compare(item) + "     Vale " + item.Value + " ouro", "EQUIPAR", delegate { player.Equip(item); }, Item.ColorOf(item.Rarity));
            }
            note.text = "Mochila " + player.Bag.Count + "/" + PlayerStats.BagSize + ". Venda para os comerciantes ou guarde no baú da cidade.";
        }

        string Compare(Item item)
        {
            Item worn = item.Slot == ItemSlot.Weapon ? player.Weapon : item.Slot == ItemSlot.Armor ? player.Armor : player.Relic;
            int gap = item.Power - (worn == null ? 0 : worn.Power);
            return gap > 0 ? "Melhor que o seu: +" + gap : gap < 0 ? "Pior que o seu: " + gap : "Igual ao seu";
        }

        void ShowShop()
        {
            if (mode == 1)
            {
                foreach (Item entry in player.Bag)
                {
                    Item item = entry;
                    Add(item.Name, item.Describe() + "\n" + Compare(item) + "     Ele paga " + item.Value + " ouro", "VENDER", delegate { player.Sell(item); }, Item.ColorOf(item.Rarity));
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
                    string body = (offer.Text != "" ? offer.Text + (offer.Item != null ? "     " + Compare(offer.Item) : "") + "\n" : "") + (swap ? "Em troca de " : "Custa ") + offer.Price;
                    Action action = null;
                    if (player.CanBuy(offer)) action = delegate { player.Buy(offer); };
                    Add(offer.Title, body, offer.Sold ? "VENDIDO" : swap ? "TROCAR" : "COMPRAR", action, offer.Item != null ? Item.ColorOf(offer.Item.Rarity) : Ui.Gold);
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
                Add(item.Name, item.Describe() + "\n" + Compare(item), store ? "GUARDAR" : "RETIRAR", action, Item.ColorOf(item.Rarity));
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
            note.text = "Azul: cidades. Vermelho: regiões com hordas e chefe.";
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
            else Add(kind + " " + (rank + 1) + "/3: " + list[rank].Name, effect + "\nCusta " + list[rank], "CONSTRUIR", player.CanPay(list[rank]) && InPlace ? action : null);
        }

        /// <summary>Forja e rituais só funcionam nas cidades. Alquimia funciona em qualquer lugar.</summary>
        bool InPlace { get { return tab == "ALQUIMIA" || game.Region.City; } }

        void ShowForge()
        {
            Craft("Machado épico", PlayerStats.Axes, player.AxeRank, "+9 de dano por nível. Troca a arma que aparece na mão.", player.ForgeAxe);
            Craft("Asas", PlayerStats.Wings, player.WingRank, "+7% de velocidade, +25 de vida e esquiva mais rápida por nível.", player.ForgeWings);
            int weapon = player.WeaponRank, armor = player.ArmorRank, strength = player.Strength;
            Offer("Afiar arma, nível " + (weapon + 1), "+4 de dano. Total atual: +" + 4 * weapon, PlayerStats.WeaponPrice(weapon), "MELHORAR", player.ForgeWeapon);
            Offer("Reforçar armadura, nível " + (armor + 1), "+12 de vida e 3% menos dano recebido. Proteção atual: " + Mathf.RoundToInt(player.Protection * 100f) + "%", PlayerStats.ArmorPrice(armor), "MELHORAR", player.ForgeArmor);
            Offer("Treinar força, nível " + (strength + 1), "+6% de dano em tudo. Total atual: +" + 6 * strength + "%", PlayerStats.StrengthPrice(strength), "TREINAR", player.TrainStrength);
            if (!InPlace) note.text = "A forja só funciona nas cidades. Viaje pelo MAPA até Valdréa ou Nevhara.";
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
            note.text = InPlace ? "Os menires escutam. Cada ritual cobra mais que o anterior." : "Os rituais só funcionam no círculo de pedras das cidades.";
        }

        void ShowHero()
        {
            HeroClass hero = player.Hero;
            Add(player.Title + ", nível " + player.Level, "Dano " + player.Damage + "     Vida " + player.Health.Max + "     Proteção " + Mathf.RoundToInt(player.Protection * 100f) + "%     Experiência " + player.Xp + "/" + player.XpToNext + "\n" + hero.Passive, null, null);

            string[] titles = hero.TitlesFor(player.Female);
            string steps = "";
            for (int i = 0; i < titles.Length; i++) steps += (i > 0 ? "   >   " : "") + (i <= player.Stage ? "[" + titles[i] + "]" : titles[i] + " (nível " + HeroClass.StageLevels[i] + ")");
            Add("Evolução " + (player.Stage + 1) + " de 4", steps + "\nCada evolução dá +8% de dano e de vida.", null, null);

            Add(hero.SkillName + " e " + hero.PowerName, hero.SkillText + " Custa " + hero.SkillCost + " de " + hero.Resource + ".\n" + hero.PowerText + " Custa " + hero.PowerCost + " de " + hero.Resource + ".", null, null);
            Add("Equipamento", "Arma: " + Describe(player.Weapon) + "\nArmadura: " + Describe(player.Armor) + "\nArtefato: " + Describe(player.Relic), null, null);
            Add("Trocar de personagem", "Começa de novo com outra classe. O progresso atual se perde.", "TROCAR", game.ChooseAgain);
        }

        static string Describe(Item item)
        {
            return item == null ? "vazio" : item.Name + ", +" + item.Power;
        }
    }
}
