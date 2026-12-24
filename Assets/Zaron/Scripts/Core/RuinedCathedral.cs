using UnityEngine;

namespace Zaron
{
    /// <summary>Cenário provisório: uma catedral em ruínas, à noite.</summary>
    public static class RuinedCathedral
    {
        public const float HalfSize = 18f;

        static readonly Color Wall = new Color(0.20f, 0.19f, 0.22f);
        static readonly Color Pillar = new Color(0.27f, 0.25f, 0.27f);
        static readonly Color[] Tiles =
        {
            new Color(0.21f, 0.20f, 0.22f), new Color(0.24f, 0.22f, 0.23f),
            new Color(0.18f, 0.17f, 0.20f), new Color(0.22f, 0.18f, 0.18f)
        };

        public static void Build()
        {
            Transform world = new GameObject("Catedral").transform;
            // Desenho sempre igual, sem mexer no sorteio do resto do jogo.
            System.Random dice = new System.Random(7);
            float size = HalfSize * 2f;

            Shapes.Create(PrimitiveType.Cube, "Chão", world, Vector3.down * 0.5f, new Vector3(size, 1f, size), new Color(0.08f, 0.07f, 0.09f), true);
            for (int x = 0; x < 12; x++)
            {
                for (int z = 0; z < 12; z++)
                {
                    if (dice.Next(14) == 0) continue; // laje faltando
                    Vector3 position = new Vector3(-16.5f + x * 3f, 0.005f, -16.5f + z * 3f);
                    Shapes.Create(PrimitiveType.Cube, "Laje", world, position, new Vector3(2.92f, 0.03f, 2.92f), Tiles[dice.Next(Tiles.Length)]);
                }
            }
            Shapes.Create(PrimitiveType.Cube, "Tapete", world, new Vector3(0f, 0.025f, 0f), new Vector3(2.4f, 0.02f, 33f), new Color(0.25f, 0.04f, 0.05f));

            // Paredes do lado da câmera ficam baixas para não tapar a visão.
            AddWall(world, new Vector3(0f, 0f, HalfSize), new Vector3(size, 6f, 1f));
            AddWall(world, new Vector3(HalfSize, 0f, 0f), new Vector3(1f, 6f, size));
            AddWall(world, new Vector3(0f, 0f, -HalfSize), new Vector3(size, 0.9f, 1f));
            AddWall(world, new Vector3(-HalfSize, 0f, 0f), new Vector3(1f, 0.9f, size));

            for (int i = 0; i < 4; i++)
            {
                float z = -10.5f + i * 7f;
                AddPillar(world, new Vector3(-7.5f, 0f, z), 0.8f + (float)dice.NextDouble() * 1.6f);
                AddPillar(world, new Vector3(7.5f, 0f, z), 1.2f + (float)dice.NextDouble() * 2f);
            }

            // Altar e a estátua sem cabeça do deus caído.
            Shapes.Create(PrimitiveType.Cube, "Degrau", world, new Vector3(0f, 0.15f, 15.4f), new Vector3(8f, 0.3f, 4f), Pillar, true);
            Shapes.Create(PrimitiveType.Cube, "Pedestal", world, new Vector3(0f, 0.9f, 16.2f), new Vector3(2.6f, 1.4f, 1.8f), Wall, true);
            Shapes.Create(PrimitiveType.Capsule, "Estátua", world, new Vector3(0f, 3.2f, 16.2f), new Vector3(1.5f, 1.7f, 1.1f), Pillar);
            Shapes.Create(PrimitiveType.Sphere, "Cabeça caída", world, new Vector3(3f, 0.6f, 13f), Vector3.one * 1.2f, Pillar, true);

            for (int i = 0; i < 10; i++)
            {
                Vector3 position = new Vector3(i % 2 == 0 ? -13f : 13f, 0.45f, -13f + i / 2 * 6f);
                GameObject grave = Shapes.Create(PrimitiveType.Cube, "Lápide", world, position, new Vector3(0.9f, 1f, 0.2f), Pillar, true);
                grave.transform.localRotation = Quaternion.Euler(dice.Next(-12, 12), dice.Next(-25, 25), dice.Next(-10, 10));
            }

            AddBrazier(world, new Vector3(-4.5f, 0f, 13f));
            AddBrazier(world, new Vector3(4.8f, 0f, 14.5f));
            AddBrazier(world, new Vector3(-10.5f, 0f, -4f));
            AddBrazier(world, new Vector3(10.5f, 0f, -8f));

            Light moon = new GameObject("Lua").AddComponent<Light>();
            moon.transform.rotation = Quaternion.Euler(48f, 100f, 0f);
            moon.type = LightType.Directional;
            moon.color = new Color(0.42f, 0.50f, 0.78f);
            moon.intensity = 0.4f;
            moon.shadows = LightShadows.Hard;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.10f, 0.09f, 0.14f);
            QualitySettings.pixelLightCount = Mathf.Max(QualitySettings.pixelLightCount, 4);
        }

        static void AddWall(Transform world, Vector3 position, Vector3 size)
        {
            position.y = size.y * 0.5f;
            Shapes.Create(PrimitiveType.Cube, "Parede", world, position, size, Wall, true);
        }

        static void AddPillar(Transform world, Vector3 position, float halfHeight)
        {
            Shapes.Create(PrimitiveType.Cube, "Base", world, position + Vector3.up * 0.2f, new Vector3(1.7f, 0.4f, 1.7f), Wall, true);
            Shapes.Create(PrimitiveType.Cylinder, "Pilar", world, position + Vector3.up * halfHeight, new Vector3(1.1f, halfHeight, 1.1f), Pillar, true);
        }

        static void AddBrazier(Transform world, Vector3 position)
        {
            Shapes.Create(PrimitiveType.Cylinder, "Braseiro", world, position + Vector3.up * 0.5f, new Vector3(0.7f, 0.5f, 0.7f), new Color(0.12f, 0.11f, 0.12f), true);
            GameObject flame = Shapes.CreateGlow(PrimitiveType.Sphere, "Chama", world, position + Vector3.up * 1.2f, new Vector3(0.45f, 0.7f, 0.45f), new Color(1f, 0.55f, 0.15f));
            AddFire(flame.transform.position + Vector3.up * 0.8f, null, 11f, 2.4f);
        }

        /// <summary>Luz de fogo. Também é usada na tocha do jogador.</summary>
        public static void AddFire(Vector3 position, Transform parent, float range, float intensity)
        {
            GameObject item = new GameObject("Fogo");
            item.transform.SetParent(parent, false);
            item.transform.localPosition = position;
            Light fire = item.AddComponent<Light>();
            fire.type = LightType.Point;
            fire.color = new Color(1f, 0.58f, 0.28f);
            fire.range = range;
            fire.intensity = intensity;
            if (parent != null) fire.renderMode = LightRenderMode.ForcePixel;
            item.AddComponent<Flicker>().Setup(fire);
        }
    }
}
