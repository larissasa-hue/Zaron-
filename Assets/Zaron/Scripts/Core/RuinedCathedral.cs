using UnityEngine;

namespace Zaron
{
    /// <summary>Catedral em ruínas, à noite. A lua entra pelas janelas e o fogo ilumina o resto.</summary>
    public static class RuinedCathedral
    {
        public const float HalfSize = 18f;

        public static void Build()
        {
            Transform world = new GameObject("Catedral").transform;
            // Montagem sempre igual, sem mexer no sorteio do resto do jogo.
            System.Random dice = new System.Random(7);

            Models.Create("Chao", world, Vector3.zero);
            Block(world, new Vector3(0f, -0.5f, 0f), new Vector3(60f, 1f, 60f));

            // Paredes do lado da câmera ficam baixas para não tapar a visão.
            for (int i = 0; i < 6; i++)
            {
                float along = -15f + i * 6f;
                Models.Create("Parede", world, new Vector3(along, 0f, HalfSize + 0.4f));
                Models.Create("Parede", world, new Vector3(HalfSize + 0.4f, 0f, along), 90f);
                Models.Create("MuroBaixo", world, new Vector3(along, 0f, -HalfSize), i * 180f);
                Models.Create("MuroBaixo", world, new Vector3(-HalfSize, 0f, along), 90f + i * 180f);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                Block(world, new Vector3(0f, 3f, side * HalfSize), new Vector3(38f, 6f, 1.2f));
                Block(world, new Vector3(side * HalfSize, 3f, 0f), new Vector3(1.2f, 6f, 38f));
            }

            string[] left = { "PilarToco", "PilarQuebrado", "PilarToco", "Pilar" };
            string[] right = { "PilarQuebrado", "PilarToco", "Pilar", "Pilar" };
            for (int i = 0; i < 4; i++)
            {
                float z = -10.5f + i * 7f;
                Prop(world, left[i], new Vector3(-8f, 0f, z), dice.Next(4) * 90f, new Vector3(1.4f, 4f, 1.4f));
                Prop(world, right[i], new Vector3(8f, 0f, z), dice.Next(4) * 90f, new Vector3(1.4f, 4f, 1.4f));
            }

            Prop(world, "Altar", new Vector3(0f, 0f, 15.2f), 0f, new Vector3(8f, 1.1f, 4f));
            Prop(world, "Estatua", new Vector3(0f, 0.55f, 15.6f), 180f, new Vector3(2.4f, 5f, 2.2f));
            Prop(world, "CabecaCaida", new Vector3(3.6f, 0f, 11.4f), 200f, new Vector3(1.6f, 2f, 1.4f));
            Prop(world, "Tumulo", new Vector3(-13.2f, 0f, 9f), 12f, new Vector3(1.5f, 1.8f, 2.6f));
            Prop(world, "Tumulo", new Vector3(13.4f, 0f, 3.5f), -8f, new Vector3(1.5f, 1.8f, 2.6f));
            Prop(world, "Tumulo", new Vector3(13.2f, 0f, -9.5f), 82f, new Vector3(2.6f, 1.8f, 1.5f));

            for (int i = 0; i < 9; i++)
            {
                Vector3 position = new Vector3(-13.5f + dice.Next(-10, 10) * 0.1f, -0.05f, -14f + i * 2.4f);
                if (i % 2 == 1) position.x += 2f;
                if (position.z > 5f) continue;
                GameObject grave = Prop(world, i % 3 == 1 ? "Cruz" : "Lapide", position, 180f + dice.Next(-28, 28), new Vector3(0.8f, 2f, 0.4f));
                grave.transform.localRotation = Quaternion.Euler(dice.Next(-9, 9), 200f + dice.Next(-28, 28), dice.Next(-9, 9));
            }

            Vector3[] rubble =
            {
                new Vector3(-6.2f, 0f, -3f), new Vector3(9.8f, 0f, -4.6f), new Vector3(-16f, 0f, 15.5f), new Vector3(15.6f, 0f, 14.6f),
                new Vector3(-9.8f, 0f, -11.6f), new Vector3(6f, 0f, -12.4f), new Vector3(15.8f, 0f, -15f), new Vector3(-6f, 0f, 12.6f)
            };
            foreach (Vector3 position in rubble) Models.Create("Escombro", world, position, dice.Next(360), 0.7f + (float)dice.NextDouble() * 0.6f);

            Vector3[] remains =
            {
                new Vector3(-4.6f, 0f, 3.2f), new Vector3(11f, 0f, 7.6f), new Vector3(-10.5f, 0f, 14f), new Vector3(4.4f, 0f, -7.2f), new Vector3(-15.2f, 0f, 3f)
            };
            foreach (Vector3 position in remains) Models.Create("Ossos", world, position, dice.Next(360), 1.1f);

            Candles(world, new Vector3(-2.6f, 0.55f, 14.2f));
            Candles(world, new Vector3(2.5f, 0.55f, 14.0f));
            Candles(world, new Vector3(-12.2f, 0f, 7.4f));
            Candles(world, new Vector3(12.2f, 0f, 4.8f));

            LightShadows shadows = Application.isMobilePlatform ? LightShadows.None : LightShadows.Soft;
            Brazier(world, new Vector3(-4.9f, 0f, 12.4f), shadows);
            Brazier(world, new Vector3(5.6f, 0f, 13.2f), LightShadows.None);
            Brazier(world, new Vector3(-10.8f, 0f, -4f), LightShadows.None);
            Brazier(world, new Vector3(11f, 0f, -6.8f), shadows);

            Light moon = new GameObject("Lua").AddComponent<Light>();
            moon.transform.rotation = Quaternion.Euler(46f, 218f, 0f);
            moon.type = LightType.Directional;
            moon.color = new Color(0.50f, 0.62f, 0.95f);
            moon.intensity = 0.75f;
            moon.shadows = LightShadows.Soft;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.13f, 0.14f, 0.20f);
            RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = NightReflection();
            QualitySettings.pixelLightCount = Mathf.Max(QualitySettings.pixelLightCount, 4);
            QualitySettings.shadowDistance = 45f;
        }

        static GameObject Prop(Transform world, string model, Vector3 position, float yaw, Vector3 size)
        {
            GameObject item = Models.Create(model, world, position, yaw);
            BoxCollider body = item.AddComponent<BoxCollider>();
            body.center = Vector3.up * (size.y * 0.5f);
            body.size = size;
            return item;
        }

        static void Block(Transform world, Vector3 position, Vector3 size)
        {
            GameObject item = new GameObject("Limite");
            item.transform.SetParent(world, false);
            item.transform.localPosition = position;
            item.AddComponent<BoxCollider>().size = size;
        }

        static void Brazier(Transform world, Vector3 position, LightShadows shadows)
        {
            Prop(world, "Braseiro", position, 0f, new Vector3(0.8f, 1.5f, 0.8f));
            Fire.Create(world, position + Vector3.up * 1.2f, 1f, 11f, 2.1f, shadows);
        }

        static void Candles(Transform world, Vector3 position)
        {
            Models.Create("Velas", world, position);
            Fire.Create(world, position + Vector3.up * 0.4f, 0f, 4.5f, 1.2f, LightShadows.None);
        }

        /// <summary>Reflexo simples para o metal: céu frio em cima, brilho de fogo no horizonte.</summary>
        static Cubemap NightReflection()
        {
            const int size = 32;
            Cubemap map = new Cubemap(size, TextureFormat.RGBA32, true);
            for (int face = 0; face < 6; face++)
            {
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float u = (x + 0.5f) / size * 2f - 1f;
                        float v = 1f - (y + 0.5f) / size * 2f;
                        Vector3 direction;
                        switch (face)
                        {
                            case 0: direction = new Vector3(1f, v, -u); break;
                            case 1: direction = new Vector3(-1f, v, u); break;
                            case 2: direction = new Vector3(u, 1f, -v); break;
                            case 3: direction = new Vector3(u, -1f, v); break;
                            case 4: direction = new Vector3(u, v, 1f); break;
                            default: direction = new Vector3(-u, v, -1f); break;
                        }
                        direction = direction.normalized;
                        float horizon = Mathf.Max(0f, 1f - Mathf.Abs(direction.y) * 2.2f) * (direction.x > 0f ? 1f : 0.45f);
                        float sky = Mathf.Max(0f, direction.y);
                        map.SetPixel((CubemapFace)face, x, y, new Color(0.14f + 0.36f * horizon + 0.08f * sky, 0.14f + 0.20f * horizon + 0.12f * sky, 0.17f + 0.08f * horizon + 0.20f * sky));
                    }
                }
            }
            map.Apply(true);
            return map;
        }
    }
}
