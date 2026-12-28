using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Zaron
{
    /// <summary>Tela do jogo: globos, missões, chefe, números de dano, avisos e botões de toque.</summary>
    public class Hud : MonoBehaviour
    {
        const float FloatTime = 0.8f;
        const float AnnounceTime = 2.4f;
        const float LootTime = 4f;

        class Floater
        {
            public Text Text;
            public Vector3 World;
            public Color Color;
            public float Age = FloatTime;
        }

        /// <summary>Balão de fala que acompanha quem está falando.</summary>
        class Bubble
        {
            public RectTransform Box;
            public Text Text;
            public Transform Who;
            public float Height, Left;
        }

        readonly Bubble[] bubbles = new Bubble[5];
        GameInput input;
        PlayerStats player;
        ArenaGame game;
        Camera lens;

        Image healthGlobe, furyGlobe, hurt;
        Text healthText, furyText, info, gear, title, bag, tracker, trackerNote, announce, loot, death, trial, bossName, potionLabel, keys, powerSlot, stoneSlot, mysticSlot, use, bagButton;
        Text homeButton, petBoon;
        RectTransform xpFill, bossBar, bossFill, stickBase, stickKnob, useButton;
        readonly RectTransform[] buttons = new RectTransform[5];

        /// <summary>Quadro da barra de poderes.</summary>
        class PowerSlot
        {
            public Image Frame, Picture;
            public RectTransform Shade;
            public Text Key, Note;
        }

        readonly PowerSlot[] bar = new PowerSlot[2 + Ability.Count];
        RectTransform healthPlace, furyPlace;
        Image petFrame, petPicture;
        RectTransform petFill, petBack;
        Text petName;
        PlayerController body;
        readonly List<Floater> floaters = new List<Floater>();
        int nextFloater;
        float announceAge = AnnounceTime, lootAge = LootTime, hurtAmount;
        Interactable near;

        public void Setup(GameInput gameInput, PlayerStats stats, ArenaGame arena, Camera gameCamera)
        {
            input = gameInput;
            player = stats;
            game = arena;
            lens = gameCamera;
            Transform root = Ui.CreateCanvas(gameObject, 0);
            Vector2 middle = new Vector2(0.5f, 0.5f), bottom = new Vector2(0.5f, 0f), top = new Vector2(0.5f, 1f);
            Vector2 topLeft = new Vector2(0f, 1f), topRight = new Vector2(1f, 1f);

            // Escurece as bordas da tela e pisca em vermelho ao levar dano.
            Ui.Stretch(Ui.Image("Vinheta", root, new Color(0f, 0f, 0f, 0.85f), Ui.Edges).rectTransform);
            hurt = Ui.Image("Dano", root, Color.clear, Ui.Edges);
            Ui.Stretch(hurt.rectTransform);

            for (int i = 0; i < 24; i++)
            {
                Floater floater = new Floater();
                floater.Text = Label("Número", root, 36, Vector2.zero, Vector2.zero);
                floaters.Add(floater);
            }

            for (int i = 0; i < bubbles.Length; i++)
            {
                Bubble bubble = new Bubble();
                bubble.Box = Ui.Image("Balão", root, new Color(0.04f, 0.035f, 0.04f, 0.82f), null).rectTransform;
                bubble.Text = Ui.Text("Fala", bubble.Box, 23, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one, TextAnchor.MiddleCenter);
                bubble.Box.gameObject.SetActive(false);
                bubbles[i] = bubble;
            }

            Ui.Place(Ui.Image("Base", root, new Color(0.07f, 0.06f, 0.07f, 0.95f), null).rectTransform, bottom, new Vector2(0f, 42f), new Vector2(360f, 64f));
            RectTransform xpBack = Ui.Image("Experiência", root, new Color(0f, 0f, 0f, 0.8f), null).rectTransform;
            Ui.Place(xpBack, bottom, new Vector2(0f, 82f), new Vector2(330f, 10f));
            xpFill = BarFill(xpBack, new Color(0.85f, 0.62f, 0.2f));
            info = Label("Info", root, 25, bottom, new Vector2(0f, 54f));
            gear = Label("Equipamento", root, 20, bottom, new Vector2(0f, 26f));
            healthGlobe = CreateGlobe(root, "Vida", new Color(0.62f, 0.03f, 0.05f), out healthText, out healthPlace);
            furyGlobe = CreateGlobe(root, "Energia", stats.Hero.ResourceColor, out furyText, out furyPlace);
            body = stats.GetComponent<PlayerController>();
            CreateBar(root);
            CreatePet(root);
            keys = Label("Teclas", root, 20, bottom, new Vector2(0f, 212f));

            powerSlot = Ui.AddButton("", root, bottom, new Vector2(-420f, 44f), new Vector2(120f, 64f), 19, stats.DrinkPowerElixir);
            stoneSlot = Ui.AddButton("", root, bottom, new Vector2(-548f, 44f), new Vector2(120f, 64f), 19, stats.DrinkStoneElixir);

            mysticSlot = Ui.AddButton("", root, bottom, new Vector2(-700f, 44f), new Vector2(168f, 64f), 17, game.UseMystic);

            title = Ui.Text("Título", root, 30, topLeft, new Vector2(330f, -40f), new Vector2(600f, 40f), TextAnchor.UpperLeft);
            title.color = Ui.Gold;
            bag = Ui.Text("Bolsa", root, 22, topLeft, new Vector2(250f, -84f), new Vector2(440f, 40f), TextAnchor.UpperLeft);

            Ui.AddButton("DIÁRIO", root, topRight, new Vector2(-110f, -44f), new Vector2(180f, 56f), 24, delegate { game.OpenMenu("MISSÕES"); });
            Ui.AddButton("MAPA", root, topRight, new Vector2(-290f, -44f), new Vector2(150f, 56f), 24, delegate { game.OpenMenu("MAPA"); });
            bagButton = Ui.AddButton("MOCHILA", root, topRight, new Vector2(-476f, -44f), new Vector2(210f, 56f), 24, delegate { game.OpenMenu("MOCHILA"); });
            homeButton = Ui.AddButton("CASA", root, topRight, new Vector2(-662f, -44f), new Vector2(150f, 56f), 24, game.GoHome);
            tracker = Ui.Text("Missões", root, 22, topRight, new Vector2(-220f, -150f), new Vector2(400f, 130f), TextAnchor.UpperRight);
            trackerNote = Ui.Text("Aviso de missão", root, 22, topRight, new Vector2(-220f, -240f), new Vector2(400f, 40f), TextAnchor.UpperRight);
            trackerNote.color = Ui.Gold;

            bossBar = Ui.Image("Chefe", root, new Color(0f, 0f, 0f, 0.8f), null).rectTransform;
            Ui.Place(bossBar, top, new Vector2(0f, -84f), new Vector2(620f, 22f));
            bossFill = BarFill(bossBar, new Color(0.55f, 0.05f, 0.08f));
            bossName = Label("Nome", bossBar, 32, new Vector2(0.5f, 1f), new Vector2(0f, 28f));

            trial = Label("Contagem", root, 30, top, new Vector2(0f, -130f));
            announce = Label("Anúncio", root, 64, new Vector2(0.5f, 0.74f), Vector2.zero);
            loot = Label("Loot", root, 30, new Vector2(0.5f, 0.25f), Vector2.zero);
            loot.font = Ui.Body; // frases inteiras, com muitos números
            death = Label("Morte", root, 96, new Vector2(0.5f, 0.56f), Vector2.zero);
            death.color = new Color(0.75f, 0.08f, 0.08f);
            use = Ui.AddButton("", root, middle, new Vector2(0f, -190f), new Vector2(520f, 66f), 26, UseNear);
            useButton = (RectTransform)use.transform.parent;

            stickBase = Ui.Image("Joystick", root, new Color(1f, 1f, 1f, 0.10f), Ui.Circle).rectTransform;
            stickKnob = Ui.Image("Direcional", root, new Color(1f, 0.9f, 0.75f, 0.35f), Ui.Circle).rectTransform;
            Color magic = stats.Hero.ResourceColor * 0.55f;
            magic.a = 0.8f;
            CreateButton(root, TouchButton.Attack, "ATACAR", new Color(0.45f, 0.05f, 0.06f, 0.8f), 34);
            CreateButton(root, TouchButton.Skill, stats.Hero.SkillName, magic, 21);
            CreateButton(root, TouchButton.Power, stats.Hero.PowerName, magic, 21);
            CreateButton(root, TouchButton.Dodge, "ESQUIVA", new Color(0.15f, 0.18f, 0.28f, 0.8f), 21);
            potionLabel = CreateButton(root, TouchButton.Potion, "FRASCO", new Color(0.35f, 0.04f, 0.10f, 0.8f), 20);
        }

        /// <summary>Título grande no meio da tela.</summary>
        public void Announce(string message, Color color)
        {
            announce.text = message;
            announce.color = color;
            announceAge = 0f;
        }

        public void Loot(string message, Color color)
        {
            loot.text = message;
            loot.color = color;
            lootAge = 0f;
        }

        /// <summary>Mostra a fala em um balão. Quem já fala troca a frase; com todos ocupados, sai a mais antiga.</summary>
        public void Speak(Transform who, float height, string message, Color color)
        {
            Bubble chosen = null;
            foreach (Bubble bubble in bubbles)
            {
                if (bubble.Left > 0f && bubble.Who == who) { chosen = bubble; break; }
                if (chosen == null || bubble.Left < chosen.Left) chosen = bubble;
            }
            chosen.Who = who;
            chosen.Height = height;
            chosen.Left = 2.2f + message.Length * 0.035f;
            chosen.Text.text = message;
            chosen.Text.color = Color.Lerp(color, Color.white, 0.6f);
            float width = Mathf.Min(420f, message.Length * 12f + 44f);
            int lines = Mathf.CeilToInt(message.Length * 12f / (width - 36f));
            chosen.Box.sizeDelta = new Vector2(width, 18f + 29f * lines);
            chosen.Text.rectTransform.sizeDelta = new Vector2(width - 28f, 18f + 29f * lines);
        }

        void UpdateBubbles(float step)
        {
            foreach (Bubble bubble in bubbles)
            {
                bubble.Left -= step;
                bool visible = bubble.Left > 0f && bubble.Who != null;
                bubble.Box.gameObject.SetActive(visible);
                if (!visible) continue;
                Vector3 screen = lens.WorldToScreenPoint(bubble.Who.position + Vector3.up * bubble.Height);
                Vector2 place = new Vector2(screen.x, screen.y) * (Ui.Height / Mathf.Max(1, Screen.height)) + Vector2.up * 24f;
                Ui.Place(bubble.Box, Vector2.zero, place, bubble.Box.sizeDelta);
            }
        }

        /// <summary>Número ou texto curto que sobe a partir de um ponto do mundo.</summary>
        public void Float(string message, Vector3 world, Color color, int size)
        {
            Floater floater = floaters[nextFloater];
            nextFloater = (nextFloater + 1) % floaters.Count;
            floater.Text.text = message;
            floater.Text.fontSize = size;
            floater.Color = color;
            floater.World = world + new Vector3(Random.Range(-0.4f, 0.4f), 0f, Random.Range(-0.4f, 0.4f));
            floater.Age = 0f;
        }

        public void HurtFlash()
        {
            hurtAmount = 0.8f;
        }

        public void UseNear()
        {
            if (near != null) near.Use();
        }

        void LateUpdate()
        {
            if (input == null) return;
            float step = Time.deltaTime;

            Health health = player.Health;
            healthGlobe.fillAmount = health.Fraction;
            healthText.text = health.Current.ToString();
            furyGlobe.fillAmount = player.Fury / PlayerStats.MaxFury;
            furyText.text = Mathf.RoundToInt(player.Fury).ToString();
            xpFill.anchorMax = new Vector2(Mathf.Clamp01((float)player.Xp / player.XpToNext), 1f);
            info.text = "Nível " + player.Level + "   Ouro " + player.Gold;
            gear.text = "Dano " + player.Damage + "   Vida " + health.Max + "   Frascos " + player.Potions;
            title.text = player.Title + (player.FreePoints > 0 ? "   +" + player.FreePoints : "");
            bagButton.text = "MOCHILA " + player.Bag.Count + "/" + PlayerStats.BagSize;
            homeButton.text = game.AtHome ? "SAIR" : "CASA";
            bagButton.color = player.BagFull ? new Color(1f, 0.45f, 0.35f) : Ui.Parchment;
            bag.text = "Flores " + player.Herbs + "    Estilhaços " + player.Shards + "\n" + game.Region.Name + (game.Region.City ? ", " + Places.District(player.transform.position) : game.InTrial || game.AtHome ? "" : game.InRift ? ", camada " + game.Layer : ", horda " + game.Wave);
            trial.text = game.TrialText;
            trial.color = game.TrialHurry ? new Color(1f, 0.35f, 0.25f) : new Color(0.55f, 0.80f, 1f);
            death.text = player.IsDead ? "VOCÊ CAIU" : "";
            powerSlot.text = (player.PowerElixirActive ? "ATIVO" : "FORÇA") + "\n" + player.PowerElixirs + (input.UsingTouch ? "" : "  [Z]");
            stoneSlot.text = (player.StoneElixirActive ? "ATIVO" : "PEDRA") + "\n" + player.StoneElixirs + (input.UsingTouch ? "" : "  [X]");
            powerSlot.transform.parent.gameObject.SetActive(player.PowerElixirs > 0 || player.PowerElixirActive);
            stoneSlot.transform.parent.gameObject.SetActive(player.StoneElixirs > 0 || player.StoneElixirActive);

            int objects = player.Mystics[(int)player.Quick];
            mysticSlot.text = Catalog.Mystics[(int)player.Quick].Name + "\n" + objects + (input.UsingTouch ? "" : "  [V]");
            mysticSlot.transform.parent.gameObject.SetActive(objects > 0);

            UpdateQuests();
            near = player.IsDead ? null : Interactable.Near(player.transform.position);
            useButton.gameObject.SetActive(near != null);
            if (near != null) use.text = near.Label + (input.UsingTouch ? "" : "  [F]");

            bool boss = game.Boss != null;
            bossBar.gameObject.SetActive(boss);
            if (boss)
            {
                bossFill.anchorMax = new Vector2(game.Boss.Health.Fraction, 1f);
                bossName.text = game.Boss.Kind.Name;
            }

            hurtAmount = Mathf.MoveTowards(hurtAmount, 0f, step * 1.6f);
            hurt.color = new Color(0.6f, 0f, 0f, hurtAmount);
            Fade(announce, ref announceAge, AnnounceTime, step);
            Fade(loot, ref lootAge, LootTime, step);
            foreach (Floater floater in floaters) UpdateFloater(floater, step);
            UpdateBubbles(step);
            UpdateTouch();
            UpdateBar();
            UpdatePet();
        }

        void UpdateQuests()
        {
            string list = "";
            foreach (Quest quest in game.Quests.Active)
            {
                if (quest == null) continue;
                list += (quest.Done ? "✓ " : "") + quest.Counter + "\n";
            }
            tracker.text = list;
            trackerNote.text = game.Quests.AnyReady ? "Recompensa no Diário!" : "";
        }

        static void Fade(Text text, ref float age, float duration, float step)
        {
            age += step;
            Color color = text.color;
            color.a = Mathf.Clamp01((duration - age) * 2f);
            text.color = color;
        }

        void UpdateFloater(Floater floater, float step)
        {
            floater.Age += step;
            bool visible = floater.Age < FloatTime;
            floater.Text.gameObject.SetActive(visible);
            if (!visible) return;

            Vector3 screen = lens.WorldToScreenPoint(floater.World + Vector3.up * (floater.Age * 1.6f));
            floater.Text.rectTransform.anchoredPosition = new Vector2(screen.x, screen.y) * (Ui.Height / Mathf.Max(1, Screen.height));
            Color color = floater.Color;
            color.a = Mathf.Clamp01((FloatTime - floater.Age) * 3f);
            floater.Text.color = color;
        }

        /// <summary>Retrato da fera, embaixo do nome do lugar. Tocar nele invoca ou dispensa.</summary>
        void CreatePet(Transform root)
        {
            Vector2 corner = new Vector2(0f, 1f), middle = new Vector2(0.5f, 0.5f);
            petFrame = Ui.Framed("Fera", root, Color.white, Ui.Slot);
            Ui.Place(petFrame.rectTransform, corner, new Vector2(74f, -184f), Vector2.one * 92f);
            petPicture = Ui.Image("Retrato", petFrame.transform, Color.white, null);
            Ui.Place(petPicture.rectTransform, middle, Vector2.zero, Vector2.one * 74f);
            petBack = Ui.Image("Vida da fera", root, new Color(0f, 0f, 0f, 0.8f), null).rectTransform;
            Ui.Place(petBack, corner, new Vector2(224f, -204f), new Vector2(190f, 10f));
            petFill = BarFill(petBack, new Color(0.35f, 0.75f, 0.35f));
            petName = Ui.Text("Nome da fera", root, 20, corner, new Vector2(262f, -176f), new Vector2(268f, 30f), TextAnchor.MiddleLeft);
            petBoon = Ui.Text("Vantagem da fera", root, 17, corner, new Vector2(292f, -224f), new Vector2(328f, 26f), TextAnchor.MiddleLeft);
            petBoon.color = new Color(0.65f, 0.95f, 0.75f);
            Ui.Listen(petFrame.rectTransform, delegate { game.TogglePet(); });
        }

        void UpdatePet()
        {
            bool owned = player.Companion >= 0;
            petFrame.gameObject.SetActive(owned);
            petName.gameObject.SetActive(owned);
            Pet pet = Pet.Active;
            bool out_ = owned && pet != null && !pet.IsDown;
            petBack.gameObject.SetActive(out_);
            petBoon.text = out_ ? pet.Kind.BoonText(pet.Form) : "";
            if (!owned) return;
            PetKind kind = PetKind.All[player.Companion];
            petPicture.sprite = Icons.Beast(kind.Index, PetKind.FormOf(player.Bonds[player.Companion]));
            petPicture.color = out_ ? Color.white : new Color(0.42f, 0.42f, 0.45f);
            petFrame.color = out_ ? new Color(0.65f, 0.95f, 0.70f) : new Color(0.50f, 0.46f, 0.42f);
            petName.text = kind.TitleOf(player.Bonds[player.Companion]) + (out_ ? "" : player.PetWait > 0 ? "\nDescansa: " + player.PetWait + " s" : input.UsingTouch ? "\nToque para invocar" : "\nInvocar  [T]");
            if (out_) petFill.anchorMax = new Vector2(pet.Health.Fraction, 1f);
        }

        void CreateBar(Transform root)
        {
            Vector2 middle = new Vector2(0.5f, 0.5f);
            for (int i = 0; i < bar.Length; i++)
            {
                int index = i;
                PowerSlot slot = bar[i] = new PowerSlot();
                slot.Frame = Ui.Framed("Poder " + i, root, Color.white, Ui.Slot);
                slot.Picture = Ui.Image("Imagem", slot.Frame.transform, Color.white, Icons.Power(Ability.IconOf(player.Hero.Id, i)));
                Ui.Place(slot.Picture.rectTransform, middle, Vector2.zero, Vector2.one * 62f);
                RectTransform area = Ui.Image("Espera", slot.Frame.transform, Color.clear, null).rectTransform;
                Ui.Place(area, middle, Vector2.zero, Vector2.one * 62f);
                slot.Shade = Ui.Image("Sombra", area, new Color(0f, 0f, 0f, 0.72f), null).rectTransform;
                Ui.Stretch(slot.Shade);
                slot.Note = Label("Aviso", slot.Frame.transform, 22, middle, Vector2.zero);
                slot.Key = Ui.Text("Tecla", slot.Frame.transform, 18, new Vector2(1f, 0f), new Vector2(-32f, 20f), new Vector2(40f, 22f), TextAnchor.MiddleRight);
                slot.Key.color = Ui.Gold;
                Ui.Listen(slot.Frame.rectTransform, delegate
                {
                    if (index == 0) input.AskSkill();
                    else if (index == 1) input.AskPower();
                    else input.AskAbility(index - 2);
                });
            }
        }

        static readonly string[] desktopKeys = { "E", "R", "1", "2", "3", "4" };

        /// <summary>Computador: seis poderes entre os globos. Toque: só os quatro novos, porque as magias da classe têm botão próprio.</summary>
        void UpdateBar()
        {
            bool touch = input.UsingTouch;
            Vector2 bottom = new Vector2(0.5f, 0f);
            float side = touch ? 255f : 352f;
            Ui.Place(healthPlace, bottom, new Vector2(-side, 100f), Vector2.zero);
            Ui.Place(furyPlace, bottom, new Vector2(side, 100f), Vector2.zero);
            float shift = touch ? 0f : 100f;
            Ui.Place((RectTransform)powerSlot.transform.parent, bottom, new Vector2(-420f - shift, 44f), new Vector2(120f, 64f));
            Ui.Place((RectTransform)stoneSlot.transform.parent, bottom, new Vector2(-548f - shift, 44f), new Vector2(120f, 64f));
            Ui.Place((RectTransform)mysticSlot.transform.parent, bottom, new Vector2(-700f - shift, 44f), new Vector2(168f, 64f));

            int first = touch ? 2 : 0, count = bar.Length - first;
            for (int i = 0; i < bar.Length; i++)
            {
                PowerSlot slot = bar[i];
                slot.Frame.gameObject.SetActive(i >= first);
                if (i < first) continue;
                Ui.Place(slot.Frame.rectTransform, bottom, new Vector2((i - first - (count - 1) * 0.5f) * 82f, 134f), Vector2.one * 78f);
                Ability ability = i < 2 ? null : Ability.Of(player.Hero.Id, i - 2);
                bool open = ability == null || body.IsOpen(i - 2);
                float wait = ability == null || !open ? 0f : body.Waiting(i - 2);
                bool enough = player.Fury >= (i == 0 ? player.SkillCost : i == 1 ? player.Hero.PowerCost : ability.Cost);
                slot.Shade.anchorMax = new Vector2(1f, open ? wait : 1f);
                slot.Picture.color = !open ? new Color(0.35f, 0.35f, 0.35f) : enough ? Color.white : new Color(0.50f, 0.50f, 0.62f);
                slot.Frame.color = open && enough && wait <= 0f ? new Color(1f, 0.82f, 0.50f) : new Color(0.50f, 0.46f, 0.42f);
                slot.Note.text = !open ? "nv " + Ability.Levels[i - 2] : wait > 0f ? Mathf.CeilToInt(wait * ability.Cooldown).ToString() : "";
                slot.Key.text = touch || !open ? "" : desktopKeys[i];
            }
        }

        void UpdateTouch()
        {
            bool touch = input.UsingTouch;
            keys.text = touch || player.Level > 2 ? "" : "Mouse: andar e atacar    Botão direito: " + player.Hero.SkillName + "    R: " + player.Hero.PowerName + "    1 a 4: poderes    Espaço: esquiva    Q: frasco    M: diário    B: mochila";
            for (int i = 0; i < buttons.Length; i++)
            {
                buttons[i].gameObject.SetActive(touch);
                if (touch) FollowScreen(buttons[i], GameInput.ButtonCenter((TouchButton)i), GameInput.ButtonRadius((TouchButton)i));
            }
            if (touch) potionLabel.text = "FRASCO\n" + player.Potions;

            stickBase.gameObject.SetActive(input.StickActive);
            stickKnob.gameObject.SetActive(input.StickActive);
            if (!input.StickActive) return;
            FollowScreen(stickBase, input.StickOrigin, GameInput.StickRadius);
            FollowScreen(stickKnob, input.StickKnob, GameInput.StickRadius * 0.45f);
        }

        static void FollowScreen(RectTransform rect, Vector2 pixelCenter, float pixelRadius)
        {
            float scale = Ui.Height / Mathf.Max(1, Screen.height);
            Ui.Place(rect, Vector2.zero, pixelCenter * scale, Vector2.one * (pixelRadius * 2f * scale));
        }

        static Image CreateGlobe(Transform root, string name, Color color, out Text label, out RectTransform place)
        {
            place = Ui.Image(name + " lugar", root, Color.clear, null).rectTransform;
            root = place;
            Vector2 anchor = new Vector2(0.5f, 0.5f);
            Vector2 position = Vector2.zero;
            Ui.Place(Ui.Image(name + " fundo", root, new Color(0.05f, 0.03f, 0.04f), Ui.Circle).rectTransform, anchor, position, Vector2.one * 166f);
            Image globe = Ui.Image(name, root, color, Ui.Globe);
            Ui.Place(globe.rectTransform, anchor, position, Vector2.one * 166f);
            globe.type = Image.Type.Filled;
            globe.fillMethod = Image.FillMethod.Vertical;
            globe.fillOrigin = 0; // enche de baixo para cima
            Ui.Place(Ui.Image(name + " aro", root, new Color(0.62f, 0.50f, 0.36f), Ui.Ring).rectTransform, anchor, position, Vector2.one * 200f);
            label = Label(name + " valor", root, 34, anchor, position);
            return globe;
        }

        static RectTransform BarFill(RectTransform back, Color color)
        {
            RectTransform fill = Ui.Image("Preenchimento", back, color, null).rectTransform;
            Ui.Stretch(fill);
            return fill;
        }

        Text CreateButton(Transform root, TouchButton button, string label, Color color, int size)
        {
            RectTransform rect = Ui.Image(label, root, color, Ui.Circle).rectTransform;
            buttons[(int)button] = rect;
            Text text = Label(label, rect, size, new Vector2(0.5f, 0.5f), Vector2.zero);
            text.text = label;
            return text;
        }

        /// <summary>Texto centralizado que nunca quebra linha sozinho.</summary>
        static Text Label(string name, Transform parent, int size, Vector2 anchor, Vector2 position)
        {
            Text text = Ui.Text(name, parent, size, anchor, position, new Vector2(400f, 60f), TextAnchor.MiddleCenter);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            return text;
        }
    }
}
