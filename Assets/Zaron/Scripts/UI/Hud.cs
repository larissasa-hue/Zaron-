using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Zaron
{
    /// <summary>Globos de vida e Fúria, chefe, números de dano, avisos e botões de toque.</summary>
    public class Hud : MonoBehaviour
    {
        const float ReferenceHeight = 1080f;
        const float FloatTime = 0.8f;
        const float AnnounceTime = 2.2f;
        const float LootTime = 4f;

        class Floater
        {
            public Text Text;
            public Vector3 World;
            public Color Color;
            public float Age = FloatTime;
        }

        static readonly Color Parchment = new Color(0.90f, 0.84f, 0.72f);
        static readonly Color Iron = new Color(0.10f, 0.09f, 0.10f, 0.95f);

        GameInput input;
        PlayerStats player;
        ArenaGame game;
        Camera lens;
        Sprite circle, globeShape, ringShape;
        Font font;

        Image healthGlobe, furyGlobe, hurt;
        Text healthText, furyText, info, gear, announce, loot, death, bossName, potionLabel, keys;
        RectTransform xpFill, bossBar, bossFill, stickBase, stickKnob;
        readonly RectTransform[] buttons = new RectTransform[4];
        readonly List<Floater> floaters = new List<Floater>();
        int nextFloater;
        float announceAge = AnnounceTime, lootAge = LootTime, hurtAmount;

        public void Setup(GameInput gameInput, PlayerStats stats, ArenaGame arena, Camera gameCamera)
        {
            input = gameInput;
            player = stats;
            game = arena;
            lens = gameCamera;
            circle = CreateSprite(SpriteShape.Circle);
            globeShape = CreateSprite(SpriteShape.Globe);
            ringShape = CreateSprite(SpriteShape.Ring);
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, ReferenceHeight);
            scaler.matchWidthOrHeight = 1f; // escala pela altura, igual ao GameInput

            // Escurece as bordas da tela e pisca em vermelho ao levar dano.
            Sprite edges = CreateSprite(SpriteShape.Edges);
            Stretch(CreateImage("Vinheta", transform, new Color(0f, 0f, 0f, 0.85f), edges).rectTransform);
            hurt = CreateImage("Dano", transform, Color.clear, edges);
            Stretch(hurt.rectTransform);

            for (int i = 0; i < 24; i++)
            {
                Floater floater = new Floater();
                floater.Text = CreateText("Número", transform, 36, Vector2.zero, Vector2.zero);
                floaters.Add(floater);
            }

            Vector2 bottom = new Vector2(0.5f, 0f);
            Vector2 top = new Vector2(0.5f, 1f);
            Place(CreateImage("Base", transform, Iron, null).rectTransform, bottom, new Vector2(0f, 42f), new Vector2(360f, 64f));
            RectTransform xpBack = CreateImage("Experiência", transform, new Color(0f, 0f, 0f, 0.8f), null).rectTransform;
            Place(xpBack, bottom, new Vector2(0f, 82f), new Vector2(330f, 10f));
            xpFill = CreateBarFill(xpBack, new Color(0.85f, 0.62f, 0.2f));
            info = CreateText("Info", transform, 25, bottom, new Vector2(0f, 54f));
            gear = CreateText("Equipamento", transform, 20, bottom, new Vector2(0f, 26f));
            healthGlobe = CreateGlobe("Vida", -255f, new Color(0.62f, 0.03f, 0.05f), out healthText);
            furyGlobe = CreateGlobe("Fúria", 255f, new Color(0.85f, 0.33f, 0.05f), out furyText);
            keys = CreateText("Teclas", transform, 20, bottom, new Vector2(0f, 190f));

            bossBar = CreateImage("Chefe", transform, new Color(0f, 0f, 0f, 0.8f), null).rectTransform;
            Place(bossBar, top, new Vector2(0f, -84f), new Vector2(900f, 22f));
            bossFill = CreateBarFill(bossBar, new Color(0.55f, 0.05f, 0.08f));
            bossName = CreateText("Nome", bossBar, 32, new Vector2(0.5f, 1f), new Vector2(0f, 28f));

            announce = CreateText("Anúncio", transform, 72, new Vector2(0.5f, 0.74f), Vector2.zero);
            loot = CreateText("Loot", transform, 32, new Vector2(0.5f, 0.24f), Vector2.zero);
            death = CreateText("Morte", transform, 96, new Vector2(0.5f, 0.56f), Vector2.zero);
            death.color = new Color(0.75f, 0.08f, 0.08f);

            stickBase = CreateImage("Joystick", transform, new Color(1f, 1f, 1f, 0.10f), circle).rectTransform;
            stickKnob = CreateImage("Direcional", transform, new Color(1f, 0.9f, 0.75f, 0.35f), circle).rectTransform;
            CreateButton(TouchButton.Attack, "ATACAR", new Color(0.45f, 0.05f, 0.06f, 0.75f), 34);
            CreateButton(TouchButton.Skill, "CICLONE", new Color(0.55f, 0.25f, 0.05f, 0.75f), 24);
            CreateButton(TouchButton.Dodge, "ESQUIVA", new Color(0.15f, 0.18f, 0.28f, 0.75f), 24);
            potionLabel = CreateButton(TouchButton.Potion, "FRASCO", new Color(0.35f, 0.04f, 0.10f, 0.75f), 24);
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

        void LateUpdate()
        {
            if (input == null) return;
            float step = Time.deltaTime;

            Health health = player.Health;
            healthGlobe.fillAmount = health.Fraction;
            healthText.text = health.Current.ToString();
            furyGlobe.fillAmount = player.Fury / PlayerStats.MaxFury;
            furyText.text = Mathf.RoundToInt(player.Fury).ToString();
            xpFill.anchorMax = new Vector2((float)player.Xp / player.XpToNext, 1f);
            info.text = "Nível " + player.Level + "   Ouro " + player.Gold + "   Horda " + game.Wave;
            gear.text = "Dano " + player.Damage + "   Vida " + health.Max + "   Frascos " + player.Potions;
            death.text = player.IsDead ? "VOCÊ CAIU" : "";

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
            UpdateTouch();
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
            floater.Text.rectTransform.anchoredPosition = new Vector2(screen.x, screen.y) * (ReferenceHeight / Mathf.Max(1, Screen.height));
            Color color = floater.Color;
            color.a = Mathf.Clamp01((FloatTime - floater.Age) * 3f);
            floater.Text.color = color;
        }

        void UpdateTouch()
        {
            bool touch = input.UsingTouch;
            keys.text = touch || game.Wave > 1 ? "" : "Mouse esquerdo: andar e atacar    Direito: Ciclone    Espaço: esquiva    Q: frasco";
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
            float scale = ReferenceHeight / Mathf.Max(1, Screen.height);
            Place(rect, Vector2.zero, pixelCenter * scale, Vector2.one * (pixelRadius * 2f * scale));
        }

        static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        Image CreateGlobe(string name, float x, Color color, out Text label)
        {
            Vector2 anchor = new Vector2(0.5f, 0f);
            Vector2 position = new Vector2(x, 100f);
            Place(CreateImage(name + " fundo", transform, new Color(0.05f, 0.03f, 0.04f), circle).rectTransform, anchor, position, Vector2.one * 166f);
            Image globe = CreateImage(name, transform, color, globeShape);
            Place(globe.rectTransform, anchor, position, Vector2.one * 166f);
            globe.type = Image.Type.Filled;
            globe.fillMethod = Image.FillMethod.Vertical;
            globe.fillOrigin = 0; // enche de baixo para cima
            Place(CreateImage(name + " aro", transform, new Color(0.62f, 0.50f, 0.36f), ringShape).rectTransform, anchor, position, Vector2.one * 200f);
            label = CreateText(name + " valor", transform, 34, anchor, position);
            return globe;
        }

        static RectTransform CreateBarFill(RectTransform back, Color color)
        {
            RectTransform fill = CreateImage("Preenchimento", back, color, null).rectTransform;
            Stretch(fill);
            return fill;
        }

        Text CreateButton(TouchButton button, string label, Color color, int size)
        {
            RectTransform rect = CreateImage(label, transform, color, circle).rectTransform;
            buttons[(int)button] = rect;
            Text text = CreateText(label, rect, size, new Vector2(0.5f, 0.5f), Vector2.zero);
            text.text = label;
            return text;
        }

        static Image CreateImage(string name, Transform parent, Color color, Sprite sprite)
        {
            GameObject item = new GameObject(name, typeof(RectTransform));
            item.transform.SetParent(parent, false);
            Image image = item.AddComponent<Image>();
            image.color = color;
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        Text CreateText(string name, Transform parent, int size, Vector2 anchor, Vector2 position)
        {
            GameObject item = new GameObject(name, typeof(RectTransform));
            item.transform.SetParent(parent, false);
            Text text = item.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Parchment;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            Place(text.rectTransform, anchor, position, new Vector2(400f, 60f));
            Outline outline = item.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.8f);
            outline.effectDistance = new Vector2(2f, -2f);
            return text;
        }

        enum SpriteShape { Circle, Edges, Globe, Ring }

        /// <summary>Desenha as formas da interface: círculo, bordas escuras, globo de vidro e aro de metal.</summary>
        static Sprite CreateSprite(SpriteShape shape)
        {
            const int size = 256;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            float center = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x - center) / center, v = (y - center) / center;
                    float distance = Mathf.Sqrt(u * u + v * v);
                    float light = 1f;
                    float alpha = Mathf.Clamp01((1f - distance) * center);
                    if (shape == SpriteShape.Edges) alpha = Mathf.Clamp01((distance - 0.55f) / 0.75f);
                    else if (shape == SpriteShape.Globe)
                    {
                        // Escuro na beirada, líquido claro no meio e reflexo no alto à esquerda.
                        float shine = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(u * 0.8f, v), new Vector2(-0.28f, 0.52f)) / 0.42f);
                        float swirl = Mathf.PerlinNoise(u * 2.5f + 5f, v * 2.5f + 5f);
                        light = Mathf.Lerp(1.05f, 0.18f, distance * distance * distance) * (0.6f + 0.6f * swirl) + shine * shine * 0.55f;
                    }
                    else if (shape == SpriteShape.Ring)
                    {
                        float across = (distance - 0.82f) / 0.18f; // 0 por dentro, 1 por fora
                        alpha = Mathf.Clamp01(alpha) * Mathf.Clamp01((distance - 0.82f) * center);
                        float bevel = Mathf.Sin(Mathf.Clamp01(across) * 3.14f);
                        float facing = distance > 0f ? (v - u) / distance * 0.5f + 0.5f : 0f;
                        float studs = Mathf.Abs(Mathf.Sin(Mathf.Atan2(v, u) * 6f)) > 0.97f ? 0.35f : 0f;
                        light = 0.10f + bevel * (0.25f + 0.65f * facing) + studs * bevel;
                    }
                    light = Mathf.Clamp01(light);
                    texture.SetPixel(x, y, new Color(light, light, light, alpha));
                }
            }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
        }
    }
}
