using System;
using UnityEngine;
using UnityEngine.UI;

namespace Zaron
{
    /// <summary>Mochila em quadros com imagens: o que está vestido, o que está guardado e a ficha do item tocado.</summary>
    public class BagGrid
    {
        class Slot
        {
            public Image Frame, Glow, Picture;
            public Text Label;
        }

        const int Columns = 4;
        static readonly string[] wornNames = { "ARMA", "ARMADURA", "ROUPA", "ARTEFATO" };
        static readonly ItemSlot[] wornSlots = { ItemSlot.Weapon, ItemSlot.Armor, ItemSlot.Cloth, ItemSlot.Relic };
        static readonly string[] goods = { "Ouro", "Flor", "Estilhaço" };
        static readonly Color empty = new Color(0.16f, 0.14f, 0.13f, 1f);

        readonly PlayerStats player;
        readonly RectTransform root;
        readonly Slot[] worn = new Slot[4];
        readonly Slot[] bag = new Slot[PlayerStats.BagSize];
        readonly Slot[] supplies = new Slot[8];
        readonly Slot large;
        readonly Text title, text, compare;
        readonly RectTransform equip;
        Item chosen;

        public BagGrid(Transform window, PlayerStats stats)
        {
            player = stats;
            Vector2 middle = new Vector2(0.5f, 0.5f);
            root = Ui.Image("Grade", window, Color.clear, null).rectTransform;
            Ui.Place(root, middle, Vector2.zero, new Vector2(1380f, 760f));

            for (int i = 0; i < worn.Length; i++)
            {
                int index = i;
                worn[i] = Create(new Vector2(-610f, 206f - i * 128f), 108f, delegate { Choose(player.Wearing(wornSlots[index])); });
                Text name = Ui.Text(wornNames[i], root, 15, middle, new Vector2(-610f, 206f - i * 128f - 62f), new Vector2(130f, 20f), TextAnchor.MiddleCenter);
                name.text = wornNames[i];
                name.color = Ui.Dim;
            }
            for (int i = 0; i < bag.Length; i++)
            {
                int index = i;
                Vector2 place = new Vector2(-458f + i % Columns * 124f, 206f - i / Columns * 128f);
                bag[i] = Create(place, 114f, delegate { if (index < player.Bag.Count) Choose(player.Bag[index]); });
            }
            for (int i = 0; i < supplies.Length; i++) supplies[i] = Create(new Vector2(-610f + i * 100f, -318f), 86f, null);

            RectTransform sheet = Ui.Image("Ficha", root, new Color(0.12f, 0.10f, 0.095f, 0.95f), null).rectTransform;
            Ui.Place(sheet, middle, new Vector2(362f, 24f), new Vector2(640f, 520f));
            large = Create(new Vector2(152f, 174f), 200f, null);
            title = Ui.Text("Nome", root, 28, middle, new Vector2(470f, 174f), new Vector2(400f, 180f), TextAnchor.MiddleLeft);
            text = Ui.Text("Detalhes", root, 21, middle, new Vector2(362f, -28f), new Vector2(596f, 176f), TextAnchor.UpperLeft);
            compare = Ui.Text("Comparação", root, 22, middle, new Vector2(362f, -134f), new Vector2(596f, 34f), TextAnchor.MiddleLeft);
            equip = (RectTransform)Ui.AddButton("EQUIPAR", root, middle, new Vector2(362f, -191f), new Vector2(420f, 70f), 27, Equip).transform.parent;
        }

        Slot Create(Vector2 position, float size, Action action)
        {
            Vector2 middle = new Vector2(0.5f, 0.5f);
            Slot slot = new Slot();
            slot.Frame = Ui.Image("Moldura", root, empty, null);
            Ui.Place(slot.Frame.rectTransform, middle, position, Vector2.one * size);
            Ui.Place(Ui.Image("Fundo", slot.Frame.transform, new Color(0.07f, 0.06f, 0.06f, 1f), null).rectTransform, middle, Vector2.zero, Vector2.one * (size - 6f));
            // A luz atrás do item tem a cor da raridade.
            slot.Glow = Ui.Image("Brilho", slot.Frame.transform, Color.clear, Ui.Glow);
            Ui.Place(slot.Glow.rectTransform, middle, Vector2.zero, Vector2.one * (size - 6f));
            slot.Picture = Ui.Image("Imagem", slot.Frame.transform, Color.white, null);
            Ui.Place(slot.Picture.rectTransform, middle, Vector2.zero, Vector2.one * (size - 10f));
            slot.Label = Ui.Text("Valor", slot.Frame.transform, 18, new Vector2(1f, 0f), new Vector2(-size * 0.5f, 14f), new Vector2(size - 12f, 24f), TextAnchor.MiddleRight);
            if (action != null) Ui.Listen(slot.Frame.rectTransform, action);
            return slot;
        }

        public void Hide()
        {
            root.gameObject.SetActive(false);
            chosen = null;
        }

        void Choose(Item item)
        {
            if (item == null) return;
            chosen = item;
            Show();
        }

        void Equip()
        {
            if (chosen == null || !player.Bag.Contains(chosen)) return;
            player.Equip(chosen);
            Show();
        }

        public void Show()
        {
            root.gameObject.SetActive(true);
            if (chosen == null || !IsMine(chosen)) chosen = player.Bag.Count > 0 ? player.Bag[0] : player.Weapon;
            for (int i = 0; i < worn.Length; i++) Fill(worn[i], player.Wearing(wornSlots[i]));
            for (int i = 0; i < bag.Length; i++) Fill(bag[i], i < player.Bag.Count ? player.Bag[i] : null);
            for (int i = 0; i < supplies.Length; i++)
            {
                bool material = i >= goods.Length;
                int amount = i == 0 ? player.Gold : i == 1 ? player.Herbs : i == 2 ? player.Shards : player.Materials[i - goods.Length];
                Picture(supplies[i], Icons.Find(material ? Item.MaterialNames[i - goods.Length] : goods[i]));
                supplies[i].Picture.color = amount > 0 ? Color.white : new Color(1f, 1f, 1f, 0.25f);
                supplies[i].Label.text = amount.ToString();
            }

            Fill(large, chosen);
            large.Label.text = "";
            bool any = chosen != null;
            title.text = any ? chosen.Name : "Mochila vazia";
            title.color = any ? Item.ColorOf(chosen.Rarity) : Ui.Gold;
            text.text = any ? chosen.Base.Text + "\n" + chosen.Details() : "Os equipamentos que os monstros soltam aparecem aqui.";
            bool stored = any && player.Bag.Contains(chosen);
            compare.text = !any ? "" : stored ? Compare(player, chosen) + "     Vale " + chosen.Value + " ouro" : "Você está usando.";
            compare.color = stored && Better(player, chosen) ? new Color(0.45f, 1f, 0.5f) : Ui.Parchment;
            equip.gameObject.SetActive(stored);
        }

        bool IsMine(Item item)
        {
            return player.Bag.Contains(item) || player.Wearing(item.Slot) == item;
        }

        void Fill(Slot slot, Item item)
        {
            Picture(slot, item != null ? Icons.Of(item) : null);
            slot.Label.text = item != null ? "+" + item.Power : "";
            Color frame = item != null ? Item.ColorOf(item.Rarity) : empty;
            // O escolhido brilha; os outros ficam com a moldura na cor da raridade.
            slot.Frame.color = item != null && item == chosen ? Color.white : Color.Lerp(frame, Color.black, item != null ? 0.25f : 0f);
            Color light = item != null ? Item.ColorOf(item.Rarity) : Color.clear;
            if (item != null) light.a = 0.30f + 0.12f * (int)item.Rarity;
            slot.Glow.color = light;
        }

        static void Picture(Slot slot, Sprite sprite)
        {
            slot.Picture.sprite = sprite;
            slot.Picture.gameObject.SetActive(sprite != null);
        }

        static bool Better(PlayerStats player, Item item)
        {
            Item other = player.Wearing(item.Slot);
            return other == null || item.Score > other.Score;
        }

        /// <summary>Compara a nota completa, com atributos e poder, em porcentagem.</summary>
        public static string Compare(PlayerStats player, Item item)
        {
            Item other = player.Wearing(item.Slot);
            if (other == null) return "Lugar vazio: pode equipar";
            int gap = Mathf.RoundToInt((item.Score / Mathf.Max(0.01f, other.Score) - 1f) * 100f);
            return gap > 0 ? "Melhor que o seu: +" + gap + "%" : gap < 0 ? "Pior que o seu: " + gap + "%" : "Igual ao seu";
        }
    }
}
