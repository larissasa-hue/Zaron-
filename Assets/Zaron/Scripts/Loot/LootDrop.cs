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
            drop.icon = Models.Create("Moedas", drop.transform, Vector3.up * 0.04f, 0f, 1.5f).transform;
            Effects.Sparks(position + Vector3.up * 0.2f, new Color(1.2f, 0.8f, 0.2f, 0.8f), 5);
        }

        public static void DropPotion(Vector3 position, PlayerStats player)
        {
            LootDrop drop = Create("Frasco", position, player);
            drop.potion = true;
            drop.icon = Models.Create("Frasco", drop.transform, Vector3.up * 0.06f, 0f, 1.7f).transform;
        }

        public static void DropItem(Vector3 position, Item item, PlayerStats player)
        {
            LootDrop drop = Create("Item", position, player);
            drop.item = item;
            Color color = Item.ColorOf(item.Rarity);
            string model = item.Slot == ItemSlot.Weapon ? "ItemEspada" : "ItemCouraca";
            drop.icon = Models.Create(model, drop.transform, Vector3.up * 0.3f, 0f, 1.25f).transform;
            Effects.Disc("Brilho", drop.transform, 0.75f, new Color(color.r, color.g, color.b, 0.3f)).transform.localPosition = Vector3.up * 0.07f;

            // Feixe de luz: mais alto quanto mais raro.
            if (item.Rarity != Rarity.Worn)
            {
                float height = 1.2f + 1.3f * (int)item.Rarity;
                color.a = 0.35f;
                Shapes.CreateGlow(PrimitiveType.Cylinder, "Feixe", drop.transform, Vector3.up * height,
                    new Vector3(0.09f, height, 0.09f), color);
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
            if (potion && player.Potions >= PlayerStats.MaxPotions) return; // cinto cheio: fica no chão

            Vector3 offset = player.transform.position - transform.position;
            offset.y = 0f;
            if (offset.magnitude > PickupRange) return;
            transform.position += offset.normalized * Mathf.Min(offset.magnitude, 11f * Time.deltaTime);
            if (offset.magnitude > 0.6f) return;

            if (gold > 0) player.AddGold(gold);
            else if (potion) player.AddPotion();
            else player.TakeItem(item);
            Destroy(gameObject);
        }
    }
}
