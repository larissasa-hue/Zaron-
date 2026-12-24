// Os estáticos deste arquivo se refazem sozinhos ao iniciar o jogo.
#pragma warning disable UAL0010, UAL0013
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Zaron
{
    /// <summary>Diário: missões, mapa, forja, alquimia, rituais e herói. O jogo pausa enquanto está aberto.</summary>
    public class Journal : MonoBehaviour
    {
        static readonly string[] Tabs = { "MISSÕES", "MAPA", "FORJA", "ALQUIMIA", "RITUAIS", "HERÓI" };
        const int MaxRows = 6;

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
        string tab = Tabs[0];
        int used;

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
                tabLabels.Add(Ui.AddButton(name, window, top, new Vector2(-560f + i * 206f, -46f), new Vector2(198f, 60f), 24, delegate { Open(name); }));
            }
            Ui.AddButton("X", window, top, new Vector2(664f, -46f), new Vector2(64f, 60f), 28, Close);
            header = Ui.Text("Bolsa", window, 24, top, new Vector2(0f, -106f), new Vector2(1340f, 34f), TextAnchor.MiddleCenter);
            header.color = Ui.Gold;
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

        void Refresh()
        {
            for (int i = 0; i < Tabs.Length; i++) tabLabels[i].color = Tabs[i] == tab ? Ui.Gold : Ui.Dim;
            string trophies = "";
            for (int i = 0; i < EnemyKind.Bosses.Length; i++)
            {
                if (player.Trophies[i] > 0) trophies += "     " + EnemyKind.Bosses[i].Trophy + " " + player.Trophies[i];
            }
            header.text = "Ouro " + player.Gold + "     Flores " + player.Herbs + "     Estilhaços " + player.Shards + trophies;
            note.text = "";
            used = 0;
            bool map = tab == "MAPA";
            mapBox.gameObject.SetActive(map);

            switch (tab)
            {
                case "MISSÕES": ShowQuests(); break;
                case "MAPA": ShowMap(); break;
                case "FORJA": ShowForge(); break;
                case "ALQUIMIA": ShowAlchemy(); break;
                case "RITUAIS": ShowRites(); break;
                default: ShowHero(); break;
            }

            for (int i = 0; i < rows.Count; i++) rows[i].Box.gameObject.SetActive(i < used);
            float width = map ? 560f : 1340f, height = map ? 148f : used > 5 ? 126f : 146f;
            for (int i = 0; i < used; i++) Layout(rows[i], map ? 400f : 0f, 288f - i * (height + 10f), width, height, map);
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
            Row row = rows[used++];
            row.Title.text = title;
            row.Body.text = body;
            row.Action = action;
            row.ButtonBox.gameObject.SetActive(button != null);
            row.Button.text = button ?? "";
            row.Button.color = action != null ? Ui.Gold : new Color(0.40f, 0.36f, 0.33f);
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

        static string Price(int gold, int herbs, int shards)
        {
            List<string> parts = new List<string>();
            if (gold > 0) parts.Add(gold + " ouro");
            if (herbs > 0) parts.Add(herbs + " flores");
            if (shards > 0) parts.Add(shards + " estilhaços");
            return "Custa " + string.Join(", ", parts.ToArray());
        }

        void Offer(string title, string effect, int gold, int herbs, int shards, string verb, Action action)
        {
            bool can = player.CanPay(gold, herbs, shards) && InPlace;
            Add(title, effect + "\n" + Price(gold, herbs, shards), verb, can ? action : null);
        }

        void Craft(string kind, Recipe[] list, int rank, string effect, Action action)
        {
            if (rank >= list.Length)
            {
                Add(kind + ": " + list[rank - 1].Name, "Nível máximo. " + effect, null, null);
                return;
            }
            Recipe next = list[rank];
            string price = Price(next.Gold, next.Herbs, next.Shards);
            if (next.Trophy >= 0) price += ", " + next.TrophyCount + " " + EnemyKind.Bosses[next.Trophy].Trophy;
            Add(kind + " " + (rank + 1) + "/3: " + next.Name, effect + "\n" + price, "CONSTRUIR", player.CanBuild(next) && InPlace ? action : null);
        }

        /// <summary>Forja e rituais só funcionam nas cidades. Alquimia funciona em qualquer lugar.</summary>
        bool InPlace { get { return tab == "ALQUIMIA" || game.Region.City; } }

        void ShowForge()
        {
            Craft("Machado épico", PlayerStats.Axes, player.AxeRank, "+9 de dano por nível. Troca a arma que aparece na mão.", player.ForgeAxe);
            Craft("Asas", PlayerStats.Wings, player.WingRank, "+7% de velocidade, +25 de vida e esquiva mais rápida por nível.", player.ForgeWings);
            int weapon = player.WeaponRank, armor = player.ArmorRank, strength = player.Strength;
            Offer("Afiar arma, nível " + (weapon + 1), "+4 de dano. Total atual: +" + 4 * weapon, PlayerStats.GoldForRank(weapon), 0, PlayerStats.ShardsForRank(weapon), "MELHORAR", player.ForgeWeapon);
            Offer("Reforçar armadura, nível " + (armor + 1), "+12 de vida e 3% menos dano recebido. Proteção atual: " + Mathf.RoundToInt(player.Protection * 100f) + "%", PlayerStats.GoldForRank(armor), 0, PlayerStats.ShardsForRank(armor), "MELHORAR", player.ForgeArmor);
            Offer("Treinar força, nível " + (strength + 1), "+6% de dano em tudo. Total atual: +" + 6 * strength + "%", PlayerStats.GoldForRank(strength) + 15, 0, PlayerStats.ShardsForRank(strength), "TREINAR", player.TrainStrength);
            if (!InPlace) note.text = "A forja só funciona nas cidades. Viaje pelo MAPA até Valdréa ou Nevhara.";
            else note.text = "Troféus caem dos chefes. Estilhaços aparecem no chão das regiões, em baús e em inimigos grandes.";
        }

        void ShowAlchemy()
        {
            Offer("Frasco de vida", "Cura 45% da vida. No cinto: " + player.Potions + " de " + PlayerStats.MaxPotions, 10, 2, 0, "PREPARAR", player.Potions < PlayerStats.MaxPotions ? player.BrewPotion : (Action)null);
            if (player.Potions >= PlayerStats.MaxPotions) rows[used - 1].Button.color = new Color(0.40f, 0.36f, 0.33f);
            Offer("Elixir da Força", "+30% de dano por 45 segundos. Você tem " + player.PowerElixirs, 15, 3, 1, "PREPARAR", player.BrewPowerElixir);
            Offer("Elixir de Pedra", "30% menos dano recebido por 45 segundos. Você tem " + player.StoneElixirs, 15, 3, 1, "PREPARAR", player.BrewStoneElixir);
            Offer("Essência Vital", "+10 de vida máxima para sempre. Já bebeu " + player.Vitality, 30, 5, 3, "BEBER", player.BrewVitality);
            note.text = "As flores-de-cinza nascem nas regiões. Elas brilham em roxo.";
        }

        void ShowRites()
        {
            int heart = player.HeartRites, sap = player.SapRites;
            Offer("Ritual do Coração, nível " + (heart + 1), "+25 de vida máxima para sempre. Total atual: +" + 25 * heart, 20 + 20 * heart, PlayerStats.HerbsForRite(heart), 1 + heart / 2, "REALIZAR", player.RiteOfHeart);
            if (sap >= 5) Add("Ritual da Seiva", "Nível máximo: você recupera 3% da vida por segundo.", null, null);
            else Offer("Ritual da Seiva, nível " + (sap + 1) + " de 5", "Recupera mais 0,6% da vida por segundo, sempre.", 30 + 30 * sap, PlayerStats.HerbsForRite(sap) + 1, 2, "REALIZAR", player.RiteOfSap);
            if (player.SecondBreath) Add("Ritual do Segundo Fôlego", "Feito. Um golpe fatal deixa você vivo e cura 40%, a cada 2 minutos.", null, null);
            else Offer("Ritual do Segundo Fôlego", "Um golpe fatal deixa você vivo e cura 40%, a cada 2 minutos.", 150, 8, 8, "REALIZAR", player.RiteOfBreath);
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
            Add("Equipamento", "Arma: " + Describe(player.Weapon) + "\nArmadura: " + Describe(player.Armor), null, null);
            Add("Trocar de personagem", "Começa de novo com outra classe. O progresso atual se perde.", "TROCAR", game.ChooseAgain);
        }

        static string Describe(Item item)
        {
            return item == null ? "nenhuma" : item.Name + " +" + item.Power;
        }
    }
}
