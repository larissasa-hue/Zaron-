using UnityEngine;
using UnityEngine.UI;

namespace Zaron
{
    /// <summary>Barra de vida, textos e controles de toque, criados por código.</summary>
    public class Hud : MonoBehaviour
    {
        const float ReferenceHeight = 1080f;

        GameInput input;
        Health player;
        ArenaGame game;
        Sprite circle;
        Font font;

        RectTransform healthFill;
        Text info;
        Text message;
        RectTransform stickBase, stickKnob, attackButton, dodgeButton;

        public void Setup(GameInput gameInput, Health playerHealth, ArenaGame arena)
        {
            input = gameInput;
            player = playerHealth;
            game = arena;
            circle = CreateCircle(128);
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            Canvas canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, ReferenceHeight);
            scaler.matchWidthOrHeight = 1f; // escala pela altura, igual ao GameInput

            RectTransform back = CreateImage("Vida", transform, new Color(0f, 0f, 0f, 0.7f), null);
            Place(back, new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(620f, 36f));
            healthFill = CreateImage("Preenchimento", back, new Color(0.65f, 0.05f, 0.08f), null);
            healthFill.anchorMin = Vector2.zero;
            healthFill.offsetMin = healthFill.offsetMax = Vector2.zero;

            info = CreateText("Info", 34, new Vector2(0.5f, 1f), new Vector2(0f, -100f));
            message = CreateText("Mensagem", 80, new Vector2(0.5f, 0.5f), new Vector2(0f, 120f));

            stickBase = CreateImage("Joystick", transform, new Color(1f, 1f, 1f, 0.15f), circle);
            stickKnob = CreateImage("Direcional", transform, new Color(1f, 1f, 1f, 0.45f), circle);
            attackButton = CreateImage("Atacar", transform, new Color(0.7f, 0.08f, 0.08f, 0.55f), circle);
            dodgeButton = CreateImage("Esquivar", transform, new Color(0.2f, 0.35f, 0.7f, 0.55f), circle);
            Label(attackButton, "ATACAR", 34);
            Label(dodgeButton, "ESQUIVA", 24);
        }

        void LateUpdate()
        {
            if (input == null) return;

            healthFill.anchorMax = new Vector2(player.Fraction, 1f);
            info.text = "Onda " + game.Wave + "   |   Abates " + game.Kills;
            message.text = player.IsDead ? "VOCÊ CAIU" : "";

            FollowScreen(attackButton, GameInput.AttackCenter, GameInput.AttackRadius);
            FollowScreen(dodgeButton, GameInput.DodgeCenter, GameInput.DodgeRadius);
            stickBase.gameObject.SetActive(input.StickActive);
            stickKnob.gameObject.SetActive(input.StickActive);
            if (input.StickActive)
            {
                FollowScreen(stickBase, input.StickOrigin, GameInput.StickRadius);
                FollowScreen(stickKnob, input.StickKnob, GameInput.StickRadius * 0.45f);
            }
        }

        static void FollowScreen(RectTransform rect, Vector2 pixelCenter, float pixelRadius)
        {
            float scale = ReferenceHeight / Mathf.Max(1, Screen.height);
            rect.anchorMin = rect.anchorMax = Vector2.zero;
            rect.anchoredPosition = pixelCenter * scale;
            rect.sizeDelta = Vector2.one * (pixelRadius * 2f * scale);
        }

        static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        static RectTransform CreateImage(string name, Transform parent, Color color, Sprite sprite)
        {
            GameObject item = new GameObject(name, typeof(RectTransform));
            item.transform.SetParent(parent, false);
            Image image = item.AddComponent<Image>();
            image.color = color;
            image.sprite = sprite;
            image.raycastTarget = false;
            return image.rectTransform;
        }

        Text CreateText(string name, int size, Vector2 anchor, Vector2 position)
        {
            GameObject item = new GameObject(name, typeof(RectTransform));
            item.transform.SetParent(transform, false);
            Text text = item.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.93f, 0.88f, 0.78f);
            text.raycastTarget = false;
            Place(text.rectTransform, anchor, position, new Vector2(1200f, size * 1.6f));
            return text;
        }

        void Label(RectTransform button, string label, int size)
        {
            Text text = CreateText(label, size, new Vector2(0.5f, 0.5f), Vector2.zero);
            text.transform.SetParent(button, false);
            text.text = label;
        }

        static Sprite CreateCircle(int size)
        {
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float center = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(center - distance)));
                }
            }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f));
        }
    }
}
