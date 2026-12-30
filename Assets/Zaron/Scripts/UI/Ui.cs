// Os estáticos deste arquivo se refazem sozinhos ao iniciar o jogo.
#pragma warning disable UAL0010, UAL0013
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Zaron
{
    /// <summary>Peças da interface e toque nos botões, sem depender de EventSystem.</summary>
    public static class Ui
    {
        public const float Height = 1080f;
        public static readonly Color Parchment = new Color(0.90f, 0.84f, 0.72f);
        public static readonly Color Gold = new Color(1f, 0.78f, 0.38f);
        public static readonly Color Dim = new Color(0.62f, 0.57f, 0.50f);

        class Button
        {
            public RectTransform Rect;
            public Action Action;
        }

        static readonly List<Button> buttons = new List<Button>();
        static Sprite circle, globe, ring, edges, glow, map;
        static Sprite window, button, slot;
        static Font heading, body;

        /// <summary>Janela aberta. Só os botões dentro dela respondem.</summary>
        public static Transform Modal { get; set; }

        public static Sprite Circle { get { return circle != null ? circle : circle = Draw(Shape.Circle); } }
        public static Sprite Globe { get { return globe != null ? globe : globe = Draw(Shape.Globe); } }
        public static Sprite Ring { get { return ring != null ? ring : ring = Draw(Shape.Ring); } }
        public static Sprite Edges { get { return edges != null ? edges : edges = Draw(Shape.Edges); } }

        public static Sprite Glow { get { return glow != null ? glow : glow = Draw(Shape.Glow); } }

        /// <summary>Moldura da janela, do botão e do quadro da mochila. Os cantos não esticam.</summary>
        static Sprite Window { get { return window != null ? window : window = Cut("Moldura", 72f); } }
        static Sprite Button_ { get { return button != null ? button : button = Cut("Botao", 24f); } }
        public static Sprite Slot { get { return slot != null ? slot : slot = Cut("Quadro", 24f); } }

        /// <summary>Letra dos títulos e botões.</summary>
        public static Font Heading { get { return heading != null ? heading : heading = Resources.Load<Font>("Zaron/Fontes/Titulo"); } }
        public static Font Body { get { return body != null ? body : body = Resources.Load<Font>("Zaron/Fontes/Texto"); } }

        // Dois pontos da imagem por unidade da tela: continua nítido em telas de alta resolução.
        static Sprite Cut(string name, float border)
        {
            Texture2D picture = Resources.Load<Texture2D>("Zaron/Texturas/" + name);
            return Sprite.Create(picture, new Rect(0f, 0f, picture.width, picture.height), new Vector2(0.5f, 0.5f), 200f, 0, SpriteMeshType.FullRect, Vector4.one * border);
        }

        /// <summary>Imagem com moldura que não deforma.</summary>
        public static Image Framed(string name, Transform parent, Color color, Sprite sprite)
        {
            Image image = Image(name, parent, color, sprite);
            image.type = UnityEngine.UI.Image.Type.Sliced;
            return image;
        }

        public static Sprite Map
        {
            get
            {
                if (map == null)
                {
                    Texture2D picture = Resources.Load<Texture2D>("Zaron/Texturas/Mapa");
                    map = Sprite.Create(picture, new Rect(0f, 0f, picture.width, picture.height), new Vector2(0.5f, 0.5f));
                }
                return map;
            }
        }

        /// <summary>Cria uma tela que escala pela altura, igual às medidas do GameInput.</summary>
        public static Transform CreateCanvas(GameObject root, int order)
        {
            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            CanvasScaler scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, Height);
            scaler.matchWidthOrHeight = 1f;
            return root.transform;
        }

        public static Image Image(string name, Transform parent, Color color, Sprite sprite)
        {
            GameObject item = new GameObject(name, typeof(RectTransform));
            item.transform.SetParent(parent, false);
            Image image = item.AddComponent<Image>();
            image.color = color;
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>Janela escura com moldura de bronze gasto.</summary>
        public static RectTransform Panel(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
        {
            RectTransform border = Framed(name, parent, Color.white, Window).rectTransform;
            Place(border, anchor, position, size);
            return border;
        }

        public static Text Text(string name, Transform parent, int size, Vector2 anchor, Vector2 position, Vector2 box, TextAnchor align)
        {
            GameObject item = new GameObject(name, typeof(RectTransform));
            item.transform.SetParent(parent, false);
            Text text = item.AddComponent<Text>();
            // Letra grande usa a dos títulos; o resto usa a de leitura, que é um pouco menor no mesmo tamanho.
            bool large = size >= 26;
            text.font = large ? Heading : Body;
            text.fontSize = Mathf.RoundToInt(size * (large ? 0.90f : 1.10f));
            text.alignment = align;
            text.color = Parchment;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            Place(text.rectTransform, anchor, position, box);
            Outline outline = item.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.8f);
            outline.effectDistance = new Vector2(2f, -2f);
            return text;
        }

        /// <summary>Botão retangular com texto. Devolve o texto, para poder mudar depois.</summary>
        public static Text AddButton(string label, Transform parent, Vector2 anchor, Vector2 position, Vector2 size, int fontSize, Action action)
        {
            RectTransform rect = Framed("Botão " + label, parent, Color.white, Button_).rectTransform;
            Place(rect, anchor, position, size);
            Text text = Text("Texto", rect, fontSize, new Vector2(0.5f, 0.5f), Vector2.zero, size, TextAnchor.MiddleCenter);
            text.font = Heading;
            text.fontSize = Mathf.RoundToInt(fontSize * 0.82f);
            text.text = label;
            Listen(rect, action);
            return text;
        }

        public static void Listen(RectTransform rect, Action action)
        {
            buttons.Add(new Button { Rect = rect, Action = action });
        }

        /// <summary>Aciona o botão embaixo do ponto. Devolve true se havia um.</summary>
        public static bool Tap(Vector2 position)
        {
            buttons.RemoveAll(IsGone);
            for (int i = buttons.Count - 1; i >= 0; i--)
            {
                Button button = buttons[i];
                if (!button.Rect.gameObject.activeInHierarchy) continue;
                if (Modal != null && !button.Rect.IsChildOf(Modal)) continue;
                if (!RectTransformUtility.RectangleContainsScreenPoint(button.Rect, position)) continue;
                Sound.Play("clique", 0.6f);
                button.Action();
                return true;
            }
            return Modal != null;
        }

        static bool IsGone(Button button) { return button.Rect == null; }

        public static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        enum Shape { Circle, Edges, Globe, Ring, Glow }

        /// <summary>Desenha as formas da interface: círculo, brilho suave, bordas escuras, globo de vidro e aro de metal.</summary>
        static Sprite Draw(Shape shape)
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
                    if (shape == Shape.Edges) alpha = Mathf.Clamp01((distance - 0.55f) / 0.75f);
                    else if (shape == Shape.Glow)
                    {
                        alpha = Mathf.Clamp01(1f - distance);
                        alpha *= alpha;
                    }
                    else if (shape == Shape.Globe)
                    {
                        // Escuro na beirada, líquido claro no meio e reflexo no alto à esquerda.
                        float shine = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(u * 0.8f, v), new Vector2(-0.28f, 0.52f)) / 0.42f);
                        float swirl = Mathf.PerlinNoise(u * 2.5f + 5f, v * 2.5f + 5f);
                        light = Mathf.Lerp(1.05f, 0.18f, distance * distance * distance) * (0.6f + 0.6f * swirl) + shine * shine * 0.55f;
                    }
                    else if (shape == Shape.Ring)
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
