using UnityEngine;

namespace Zaron
{
    /// <summary>Ouro, frasco ou equipamento no chão. Voa para o jogador quando ele chega perto.</summary>
    public class LootDrop : MonoBehaviour
    {
        const float PickupRange = 2.6f;
        const float Delay = 0.45f; // tempo para o jogador ver o que caiu

        const float PotionLifetime = 45f;

        PlayerStats player;
        Item item;
        int gold;
        bool potion;
        float age;
        Transform icon;

        public static void DropGold(Vector3 position, int amount, PlayerStats player)
        {
            LootDrop drop = Create("Ouro", position, player);
            drop.gold = amount;
            drop.icon = Shapes.CreateGlow(PrimitiveType.Cylinder, "Moedas", drop.transform, Vector3.up * 0.2f,
                new Vector3(0.35f, 0.05f, 0.35f), new Color(1f, 0.78f, 0.2f)).transform;
        }

        public static void DropPotion(Vector3 position, PlayerStats player)
        {
            LootDrop drop = Create("Frasco", position, player);
            drop.potion = true;
            drop.icon = Shapes.CreateGlow(PrimitiveType.Sphere, "Frasco", drop.transform, Vector3.up * 0.35f,
                Vector3.one * 0.4f, new Color(0.9f, 0.1f, 0.12f)).transform;
        }

        public static void DropItem(Vector3 position, Item item, PlayerStats player)
        {
            LootDrop drop = Create("Item", position, player);
            drop.item = item;
            Color color = Item.ColorOf(item.Rarity);
            Vector3 size = item.Slot == ItemSlot.Weapon ? new Vector3(0.14f, 0.14f, 1.2f) : new Vector3(0.6f, 0.25f, 0.6f);
            drop.icon = Shapes.CreateGlow(PrimitiveType.Cube, "Item", drop.transform, Vector3.up * 0.35f, size, color).transform;

            // Feixe de luz: mais alto quanto mais raro.
            if (item.Rarity != Rarity.Worn)
            {
                float height = 1.2f + 1.3f * (int)item.Rarity;
                color.a = 0.35f;
                Shapes.CreateGlow(PrimitiveType.Cylinder, "Feixe", drop.transform, Vector3.up * height,
                    new Vector3(0.18f, height, 0.18f), color);
            }
        }

        static LootDrop Create(string name, Vector3 position, PlayerStats player)
        {
            GameObject root = new GameObject(name);
            position.y = 0f;
            root.transform.position = position;
            LootDrop drop = root.AddComponent<LootDrop>();
            drop.player = player;
            return drop;
        }

        void Update()
        {
            age += Time.deltaTime;
            icon.Rotate(0f, 90f * Time.deltaTime, 0f);
            if (potion && age > PotionLifetime)
            {
                Destroy(gameObject); // frascos que sobram não se acumulam no chão
                return;
            }
            if (age < Delay || player.IsDead) return;

            Vector3 offset = player.transform.position - transform.position;
            offset.y = 0f;
            if (offset.magnitude > PickupRange) return;
            transform.position += offset.normalized * Mathf.Min(offset.magnitude, 11f * Time.deltaTime);
            if (offset.magnitude > 0.6f) return;

            if (gold > 0) player.AddGold(gold);
            else if (potion)
            {
                if (!player.AddPotion()) return; // cinto cheio: o frasco fica no chão
            }
            else player.TakeItem(item);
            Destroy(gameObject);
        }
    }
}
