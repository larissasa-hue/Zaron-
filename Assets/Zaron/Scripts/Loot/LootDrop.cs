// Os estáticos deste arquivo se refazem sozinhos ao iniciar o jogo.
#pragma warning disable UAL0010, UAL0013
using UnityEngine;

namespace Zaron
{
    /// <summary>Ouro, frasco, equipamento, flor ou estilhaço no chão.</summary>
    public class LootDrop : MonoBehaviour
    {
        enum Kind { Gold, Potion, Gear, Herb, Shard, Material }

        const float PotionLifetime = 45f;
        const float Delay = 0.45f; // tempo para o jogador ver o que caiu

        PlayerStats player;
        Kind kind;
        Item item;
        int amount = 1;
        MaterialKind material;
        static readonly string[] MaterialModels = { "MatFerro", "MatCouro", "MatOsso", "MatEssencia", "MatLagrima" };
        float age;
        float range = 2.6f;
        Transform icon;
        Vector3 ground;
        bool spins = true;

        public static void DropGold(Vector3 position, int amount, PlayerStats player)
        {
            LootDrop drop = Create("Ouro", Kind.Gold, position, player);
            drop.amount = amount;
            drop.icon = Models.Create("Moedas", drop.transform, Vector3.up * 0.04f, 0f, 1.5f).transform;
            Effects.Sparks(position + Vector3.up * 0.2f, new Color(1.2f, 0.8f, 0.2f, 0.8f), 5);
        }

        public static void DropPotion(Vector3 position, PlayerStats player)
        {
            LootDrop drop = Create("Frasco", Kind.Potion, position, player);
            drop.icon = Models.Create("Frasco", drop.transform, Vector3.up * 0.24f, 0f, 1.7f).transform;
        }

        /// <summary>Flor que nasce no cenário. É preciso ir até ela.</summary>
        public static LootDrop PlaceHerb(Vector3 position, PlayerStats player)
        {
            LootDrop drop = Create("Erva", Kind.Herb, position, player);
            drop.icon = Models.Create("Erva", drop.transform, Vector3.zero, Random.Range(0f, 360f), 1.5f).transform;
            drop.range = 1.3f;
            drop.spins = false;
            return drop;
        }

        /// <summary>Estilhaço divino: placed para os do cenário, solto para os que caem de inimigos.</summary>
        public static LootDrop DropShard(Vector3 position, PlayerStats player, bool placed)
        {
            LootDrop drop = Create("Estilhaço", Kind.Shard, position, player);
            drop.icon = Models.Create("Estilhaco", drop.transform, Vector3.zero, Random.Range(0f, 360f), placed ? 1.3f : 0.8f).transform;
            if (placed) drop.range = 1.3f;
            drop.spins = !placed;
            Effects.Pool("Brilho", drop.transform, 0.6f, new Color(0.15f, 0.4f, 0.8f, 0.4f)).transform.localPosition = Vector3.up * 0.07f;
            return drop;
        }

        /// <summary>Material solto por um monstro.</summary>
        public static void DropMaterial(Vector3 position, MaterialKind kind, int amount, PlayerStats player)
        {
            LootDrop drop = Create("Material", Kind.Material, position, player);
            drop.material = kind;
            drop.amount = amount;
            if (kind == MaterialKind.Tear)
            {
                Effects.Pool("Brilho", drop.transform, 0.9f, new Color(0.15f, 0.55f, 1f, 0.5f)).transform.localPosition = Vector3.up * 0.07f;
                Effects.Beam("Feixe", drop.transform, 7f, 0.9f, new Color(0.25f, 0.7f, 1f, 0.8f));
            }
            drop.icon = Models.Create(MaterialModels[(int)kind], drop.transform, Vector3.up * 0.05f, 0f, 1.5f).transform;
        }

        public static void DropItem(Vector3 position, Item item, PlayerStats player)
        {
            LootDrop drop = Create("Item", Kind.Gear, position, player);
            drop.item = item;
            player.ShowDrop(item, position);
            // O som diz a raridade antes de o olho achar o item.
            Sound.PlayAt(item.Rarity == Rarity.Legendary ? "queda_lendaria" : item.Rarity >= Rarity.Runic ? "queda_rara" : "queda_item", position, item.Rarity == Rarity.Legendary ? 1f : 0.7f);
            if (item.Rarity == Rarity.Legendary)
            {
                HitStop.Play(0.5f, 0.3f);
                Effects.Pillar(position, Element.Fire, 0.9f);
            }
            Color color = Item.ColorOf(item.Rarity);
            // O próprio item cai no chão, igual ao da mochila. A arma gira pelo meio, não pelo punho.
            GameObject holder = new GameObject("Giro");
            holder.transform.SetParent(drop.transform, false);
            bool weapon = item.Slot == ItemSlot.Weapon;
            holder.transform.localPosition = Vector3.up * (weapon ? 0.55f : item.Slot == ItemSlot.Relic ? 0.55f : 0.75f);
            GameObject shape = Models.Create(Icons.ModelOf(item), holder.transform, weapon ? new Vector3(0f, -0.45f, 0f) : Vector3.zero, 0f, 1.25f);
            if (weapon) shape.transform.localRotation = Quaternion.Euler(-68f, 0f, 0f); // ponta para cima
            drop.icon = holder.transform;
            Effects.Pool("Brilho", drop.transform, 1.1f, new Color(color.r, color.g, color.b, 0.45f)).transform.localPosition = Vector3.up * 0.07f;

            // Feixe de luz: mais alto e mais largo quanto mais raro.
            if (item.Rarity != Rarity.Worn)
            {
                float height = 2f + 1.6f * (int)item.Rarity + (item.Rarity == Rarity.Legendary ? 4f : 0f);
                color.a = 0.45f + 0.12f * (int)item.Rarity;
                Effects.Beam("Feixe", drop.transform, height, 0.45f + 0.18f * (int)item.Rarity, color);
            }
        }

        static LootDrop Create(string name, Kind kind, Vector3 position, PlayerStats player)
        {
            GameObject root = new GameObject(name);
            position.y = 0f;
            root.transform.SetParent(Places.Root, false);
            root.transform.position = position;
            LootDrop drop = root.AddComponent<LootDrop>();
            drop.kind = kind;
            drop.player = player;
            return drop;
        }

        void Update()
        {
            if (age == 0f) ground = icon.localPosition;
            age += Time.deltaTime;
            // Salta para fora do corpo e cai no lugar.
            if (age < Delay + Time.deltaTime) icon.localPosition = ground + Vector3.up * (Mathf.Sin(Mathf.Clamp01(age / Delay) * Mathf.PI) * 1.3f);
            if (spins) icon.Rotate(0f, 90f * Time.deltaTime, 0f);
            if (kind == Kind.Potion && age > PotionLifetime)
            {
                Destroy(gameObject); // frascos que sobram não se acumulam no chão
                return;
            }
            if (age < Delay || player.IsDead) return;
            if (kind == Kind.Potion && player.Potions >= PlayerStats.MaxPotions) return; // cinto cheio: fica no chão

            Vector3 offset = player.transform.position - transform.position;
            offset.y = 0f;
            if (offset.magnitude > range) return;
            transform.position += offset.normalized * Mathf.Min(offset.magnitude, 11f * Time.deltaTime);
            if (offset.magnitude > 0.6f) return;

            switch (kind)
            {
                case Kind.Gold: player.AddGold(amount); break;
                case Kind.Potion: player.AddPotion(); break;
                case Kind.Herb: player.AddHerbs(1); break;
                case Kind.Shard: player.AddShards(1); break;
                case Kind.Material: player.AddMaterial(material, amount); break;
                default: player.TakeItem(item); break;
            }
            Destroy(gameObject);
        }
    }

    /// <summary>Baú que se abre quando o jogador encosta.</summary>
    public class Chest : MonoBehaviour
    {
        PlayerStats player;
        /// <summary>Ligado no Ninho: os baús de lá podem ter lágrimas.</summary>
        public static bool Tears { get; set; }

        public static Chest Place(Vector3 position, PlayerStats player)
        {
            GameObject item = Models.Create("Bau", Places.Root, position, Random.Range(180f, 270f), 1.15f);
            Chest chest = item.AddComponent<Chest>();
            chest.player = player;
            return chest;
        }

        void Update()
        {
            if (player.IsDead) return;
            Vector3 offset = player.transform.position - transform.position;
            offset.y = 0f;
            if (offset.magnitude > 1.5f) return;

            Vector3 place = transform.position;
            Sound.PlayAt("bau", place, 0.9f);
            Effects.Burst(place + Vector3.up * 0.6f, Element.Holy, 1.2f);
            Effects.Dust(place, 0.8f, 8);
            for (int i = 0; i < 3; i++) LootDrop.DropGold(place + Around(), Random.Range(8, 16) + player.Level * 2, player);
            LootDrop.DropShard(place + Around(), player, false);
            LootDrop.DropMaterial(place + Around(), (MaterialKind)Random.Range(0, 4), Random.Range(2, 4), player);
            if (Random.value < 0.5f) LootDrop.DropItem(place + Around(), Item.Roll(player.Level, 1.5f * player.LuckFactor), player);
            if (Random.value < 0.3f)
            {
                MysticKind found = (MysticKind)Random.Range(0, Catalog.Mystics.Length);
                player.GiveMystic(found, 1);
                player.Speak("Um achado: " + Catalog.Mystics[(int)found].Name + ".");
            }
            if (Tears && Random.value < 0.3f) LootDrop.DropMaterial(place + Around(), MaterialKind.Tear, 1, player);
            Destroy(gameObject);
        }

        static Vector3 Around()
        {
            return new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f));
        }
    }
}
