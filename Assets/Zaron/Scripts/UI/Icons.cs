// Os estáticos deste arquivo se refazem sozinhos ao iniciar o jogo.
#pragma warning disable UAL0010, UAL0013
using System.Collections.Generic;
using UnityEngine;

namespace Zaron
{
    /// <summary>
    /// Imagens dos itens, recortadas da folha Icones.png (8 x 8 quadros), feita por Tools/Arte/icones.py.
    /// A ordem aqui e no script precisa ser a mesma.
    /// </summary>
    public static class Icons
    {
        const int Side = 8;
        static readonly Dictionary<int, Sprite> cut = new Dictionary<int, Sprite>();
        static List<KeyValuePair<string, int>> names;
        static readonly Sprite[] powers = new Sprite[32];

        public static Sprite Of(Item item) { return Find(item.Base.Name); }

        /// <summary>Imagem de um poder ou o retrato de uma fera, da folha Poderes.png (8 x 4). Feita por Tools/Arte/poderes.py e feras.py.</summary>
        public static Sprite Power(int index)
        {
            if (powers[index] != null) return powers[index];
            Texture2D sheet = Resources.Load<Texture2D>("Zaron/Texturas/Poderes");
            float size = sheet.width / (float)Side;
            return powers[index] = Sprite.Create(sheet, new Rect(index % Side * size, sheet.height - (index / Side + 1) * size, size, size), new Vector2(0.5f, 0.5f));
        }

        static readonly Sprite[] beasts = new Sprite[PetKind.Count * 4];

        /// <summary>Uma forma de uma fera, da folha Feras.png (4 formas por linha). Feita por Tools/Arte/feras.py.</summary>
        public static Sprite Beast(int kind, int form)
        {
            int index = kind * 4 + form;
            if (beasts[index] != null) return beasts[index];
            Texture2D sheet = Resources.Load<Texture2D>("Zaron/Texturas/Feras");
            float size = sheet.width / 4f;
            return beasts[index] = Sprite.Create(sheet, new Rect(form * size, sheet.height - (kind + 1) * size, size, size), new Vector2(0.5f, 0.5f));
        }

        /// <summary>Modelo 3D do equipamento, feito por Tools/Arte/itens3d.py na mesma ordem das imagens.</summary>
        public static string ModelOf(Item item)
        {
            if (names == null) Learn();
            foreach (KeyValuePair<string, int> entry in names) if (entry.Key == item.Base.Name) return "Item" + entry.Value.ToString("00");
            return "Item00";
        }

        /// <summary>Acha a imagem pelo nome que aparece no título. Null quando não há.</summary>
        public static Sprite Find(string title)
        {
            if (names == null) Learn();
            foreach (KeyValuePair<string, int> entry in names) if (title.Contains(entry.Key)) return Cell(entry.Value);
            return null;
        }

        static void Learn()
        {
            names = new List<KeyValuePair<string, int>>();
            int cell = 0;
            foreach (ItemBase[] list in new[] { Catalog.Weapons, Catalog.Armors, Catalog.Cloths, Catalog.Relics, Catalog.Legends })
            {
                foreach (ItemBase entry in list) Add(entry.Name, cell++);
            }
            foreach (string name in Item.MaterialNames) Add(name, cell++);
            foreach (Mystic entry in Catalog.Mystics) Add(entry.Name, cell++);
            foreach (string name in new[] { "Frasco de vida", "Elixir da Força", "Elixir de Pedra", "Flor", "Estilhaço", "Ouro" }) Add(name, cell++);
            foreach (Recipe axe in PlayerStats.Axes) Add(axe.Name, cell++);
            foreach (Recipe wing in PlayerStats.Wings) Add(wing.Name, cell++);
        }

        static void Add(string name, int cell) { names.Add(new KeyValuePair<string, int>(name, cell)); }

        static Sprite Cell(int index)
        {
            Sprite sprite;
            if (cut.TryGetValue(index, out sprite) && sprite != null) return sprite;
            Texture2D sheet = Resources.Load<Texture2D>("Zaron/Texturas/Icones");
            float size = sheet.width / (float)Side;
            sprite = Sprite.Create(sheet, new Rect(index % Side * size, sheet.height - (index / Side + 1) * size, size, size), new Vector2(0.5f, 0.5f));
            cut[index] = sprite;
            return sprite;
        }
    }
}
