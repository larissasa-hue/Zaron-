// Os estáticos deste arquivo se refazem sozinhos ao iniciar o jogo.
#pragma warning disable UAL0010, UAL0013
using UnityEngine;

namespace Zaron
{
    /// <summary>Monta o cenário de cada lugar do mapa.</summary>
    public static class Places
    {
        /// <summary>Metade do lado da área onde se anda.</summary>
        public static float HalfSize { get; private set; }
        /// <summary>Pai de tudo que pertence ao lugar atual. Some inteiro ao viajar.</summary>
        public static Transform Root { get; private set; }

        /// <summary>Troca o lugar atual por outro. As ações dizem o que cada morador e o portal abrem.</summary>
        public static void Build(Region region, System.Action<string> open)
        {
            if (Root != null)
            {
                Root.gameObject.SetActive(false); // Destroy só age no fim do quadro
                Object.Destroy(Root.gameObject);
            }
            Root = new GameObject(region.Name).transform;
            HalfSize = 18f;
            switch (region.Id)
            {
                case RegionId.Valdrea: City(Root, false, open); break;
                case RegionId.Nevhara: City(Root, true, open); break;
                case RegionId.Swamp: Swamp(Root); break;
                case RegionId.Volcano: Volcano(Root); break;
                default: Cathedral(Root); break;
            }

            Light moon = new GameObject("Lua").AddComponent<Light>();
            moon.transform.SetParent(Root, false);
            moon.transform.localRotation = Quaternion.Euler(46f, 218f, 0f);
            moon.type = LightType.Directional;
            moon.color = region.Sky;
            moon.intensity = region.SkyStrength;
            moon.shadows = LightShadows.Soft;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = region.Ambient;
            RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom;
            if (reflection == null) reflection = NightReflection();
            RenderSettings.customReflectionTexture = reflection;
            QualitySettings.pixelLightCount = Mathf.Max(QualitySettings.pixelLightCount, 4);
            QualitySettings.shadowDistance = 45f;
            QualitySettings.antiAliasing = Application.isMobilePlatform ? 2 : 4;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            if (!Application.isMobilePlatform)
            {
                QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
                QualitySettings.shadowCascades = 4;
            }
            Effects.MistColor = region.Mist;
            Effects.Embers = region.Id == RegionId.Volcano;
            Effects.Snow = region.Id == RegionId.Nevhara;
        }

        static Cubemap reflection;

        static LightShadows FireShadows { get { return Application.isMobilePlatform ? LightShadows.None : LightShadows.Soft; } }

        static void Limits(Transform world, float half)
        {
            Limits(world, -half, half);
        }

        /// <summary>Paredes invisíveis de um quadrado que vai de min a max nos dois eixos.</summary>
        static void Limits(Transform world, float min, float max)
        {
            HalfSize = Mathf.Max(-min, max);
            float middle = (min + max) * 0.5f, size = max - min;
            Block(world, new Vector3(middle, -0.5f, middle), new Vector3(90f, 1f, 90f));
            Block(world, new Vector3(middle, 3f, max + 0.4f), new Vector3(size + 2f, 6f, 1f));
            Block(world, new Vector3(middle, 3f, min - 0.4f), new Vector3(size + 2f, 6f, 1f));
            Block(world, new Vector3(max + 0.4f, 3f, middle), new Vector3(1f, 6f, size + 2f));
            Block(world, new Vector3(min - 0.4f, 3f, middle), new Vector3(1f, 6f, size + 2f));
        }

        /// <summary>
        /// Cidade com praça, rua do mercado, bairro dos rituais e portal.
        /// A praça fica no alto da tela; o mercado e o círculo descem na direção da câmera.
        /// </summary>
        static void City(Transform world, bool snow, System.Action<string> open)
        {
            System.Random dice = new System.Random(snow ? 21 : 5);
            Models.Create(snow ? "ChaoNeve" : "ChaoCidade", world, new Vector3(-6.5f, 0f, -6.5f), snow ? 90f : 0f);
            Limits(world, -26f, 13.5f);
            string small = snow ? "CasaNeve1" : "Casa1", large = snow ? "CasaNeve2" : "Casa2";

            // Casas no fundo; do lado da câmera, só muros baixos.
            for (int i = 0; i < 6; i++)
            {
                float along = -26.5f + i * 7.3f;
                Models.Create(i % 2 == 0 ? large : small, world, new Vector3(along, 0f, 17.2f + i % 2 * 0.6f), dice.Next(-6, 6));
                Models.Create(i % 2 == 0 ? small : large, world, new Vector3(17.4f + i % 2 * 0.5f, 0f, along - 1.5f), 90f + dice.Next(-6, 6));
            }
            Models.Create(small, world, new Vector3(17.5f, 0f, 18.5f), 45f);
            for (int i = 0; i < 7; i++)
            {
                Models.Create("MuroBaixo", world, new Vector3(-23.5f + i * 6f, 0f, -27f), i * 180f);
                Models.Create("MuroBaixo", world, new Vector3(-27f, 0f, -23.5f + i * 6f), 90f + i * 180f);
            }

            // ----- praça: poço, forja, alquimia, cronista e portal
            Prop(world, "Poco", snow ? new Vector3(3.5f, 0f, 0.5f) : new Vector3(1.5f, 0f, 2.5f), 30f, new Vector3(2.2f, 1.2f, 2.2f));
            Vector3 forge = new Vector3(7.8f, 0f, 8.4f);
            Prop(world, "Forja", forge, 40f, new Vector3(1.6f, 2f, 1.2f));
            Fire.Create(world, forge + new Vector3(1.05f, 0.9f, -1.15f), 0.8f, 9f, 2.2f, FireShadows);
            Merchant(world, "Ferreiro", new Vector3(6f, 0f, 6.3f), Color.white, 0, snow, open);
            Stall(world, "TendaPocoes", new Vector3(-2.6f, 0f, 9.4f), 12f, "Alquimista", Color.white, 1, snow, open);
            Villager(world, "Ferreiro", new Vector3(-2.4f, 0f, -2.6f), new Color(0.62f, 0.68f, 0.85f), snow ? "Falar com Ilva, a cronista" : "Falar com Aurel, o cronista", "MISSÕES", open);

            Vector3 portal = new Vector3(-7.4f, 0f, 9.2f);
            Prop(world, "Portal", portal, -25f, new Vector3(4f, 4f, 0.8f));
            Lamp(world, portal + new Vector3(0.6f, 2f, -1.4f), new Color(0.35f, 0.6f, 1f), 8f, 1.8f);
            Interactable.Place(world, portal + new Vector3(0.8f, 0f, -1.7f), 2f, "Usar o portal", delegate { open("MAPA"); });

            Prop(world, "Bau", new Vector3(11.4f, 0f, -0.6f), 250f, new Vector3(1.1f, 1f, 1.1f)).transform.localScale = Vector3.one * 1.45f;
            Lamp(world, new Vector3(10.6f, 1.8f, -0.9f), new Color(1f, 0.74f, 0.40f), 6f, 1.4f);
            Interactable.Place(world, new Vector3(10.6f, 0f, -0.8f), 1.9f, "Abrir seu baú", delegate { open("BAÚ"); });

            // ----- rua do mercado
            Stall(world, "TendaMateriais", new Vector3(-7f, 0f, -9f), 8f, "Alquimista", new Color(0.85f, 0.80f, 0.70f), 3, snow, open);
            Stall(world, "TendaArtefatos", new Vector3(-1.6f, 0f, -10f), 0f, "Ferreiro", new Color(0.80f, 0.62f, 0.85f), 4, snow, open);
            Stall(world, "TendaPocoes", new Vector3(3.8f, 0f, -9.4f), -8f, "Ferreiro", new Color(0.62f, 0.85f, 0.66f), 2, snow, open);
            Stall(world, "Barraca", new Vector3(9f, 0f, -8f), -16f, "Ferreiro", new Color(0.95f, 0.72f, 0.55f), 5, snow, open);
            Prop(world, "Bau", new Vector3(11.6f, 0f, -9.4f), 220f, new Vector3(1f, 1f, 1f));

            // ----- bairro dos rituais
            Vector3 circle = new Vector3(-17f, 0f, 1f);
            for (int i = 0; i < 6; i++)
            {
                float angle = (i * 60f + 20f) * Mathf.Deg2Rad;
                Vector3 place = circle + new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * 3.3f;
                Prop(world, "Menir", place, angle * Mathf.Rad2Deg, new Vector3(0.8f, 2.6f, 0.6f)).transform.localScale = Vector3.one * 0.85f;
            }
            Effects.Disc("Círculo", world, 2.5f, new Color(0.05f, 0.55f, 0.36f, 0.6f)).transform.localPosition = circle + Vector3.up * 0.08f;
            Lamp(world, circle + Vector3.up * 1.4f, new Color(0.25f, 1f, 0.65f), 8f, 1.5f);
            Interactable.Place(world, circle, 2f, "Fazer um ritual", delegate { open("RITUAIS"); });
            for (int i = 0; i < 3; i++) Models.Create("Velas", world, circle + new Vector3(-1.2f + i * 1.2f, 0f, 1.6f), i * 50f);

            // ----- jardim e cemitério perto da câmera
            for (int i = 0; i < 6; i++)
            {
                Vector3 place = new Vector3(-23f + i % 3 * 2.6f, -0.05f, -13f - i / 3 * 3.4f);
                Prop(world, i % 2 == 0 ? "Lapide" : "Cruz", place, 190f + dice.Next(-20, 20), new Vector3(0.8f, 1.4f, 0.4f));
            }
            for (int i = 0; i < 4; i++) Models.Create(i % 2 == 0 ? "Arvore1" : "Arvore2", world, new Vector3(-28.5f + i * 0.4f, 0f, 14f - i * 11f), i * 70f, 0.9f);
            Models.Create("Arvore2", world, new Vector3(-12f, 0f, 12.8f), 30f, 0.8f);

            Vector3[] posts =
            {
                new Vector3(-11.4f, 0f, -11.5f), new Vector3(1.2f, 0f, -12.4f), new Vector3(11.6f, 0f, 3f), new Vector3(1.8f, 0f, 12f),
                new Vector3(-12.4f, 0f, 5.2f), new Vector3(-4.4f, 0f, -6.4f), new Vector3(6.4f, 0f, -5.2f), new Vector3(-20f, 0f, -9f)
            };
            for (int i = 0; i < posts.Length; i++)
            {
                Models.Create("Poste", world, posts[i], 160f + i * 40f);
                Lamp(world, posts[i] + Vector3.up * 2.4f, new Color(1f, 0.66f, 0.34f), 9f, 1.7f);
            }

            // Gente andando pelas ruas.
            Walker.Place(world, "Alquimista", new Color(0.85f, 0.62f, 0.55f), new Vector3(-12f, 0f, -5f), new Vector3(8.5f, 0f, -4.2f));
            Walker.Place(world, "Ferreiro", new Color(0.70f, 0.74f, 0.62f), new Vector3(8.5f, 0f, -12.8f), new Vector3(-13f, 0f, -14f));
            Walker.Place(world, "Ferreiro", new Color(0.88f, 0.70f, 0.60f), new Vector3(4.6f, 0f, 9.8f), new Vector3(4.8f, 0f, -3.6f));
            Walker.Place(world, "Alquimista", new Color(0.60f, 0.70f, 0.95f), new Vector3(-13f, 0f, 9f), new Vector3(-12.6f, 0f, -18f));
            Walker.Place(world, "Alquimista", new Color(0.90f, 0.85f, 0.70f), new Vector3(-18f, 0f, -15f), new Vector3(6f, 0f, -19f));
        }

        /// <summary>Tenda com o dono atrás do balcão.</summary>
        static void Stall(Transform world, string model, Vector3 position, float yaw, string person, Color tint, int shop, bool snow, System.Action<string> open)
        {
            Prop(world, model, position, yaw, new Vector3(2.6f, 2.2f, 1.5f));
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            Figure(world, person, position + turn * new Vector3(0.1f, 0f, 0.55f), yaw + 180f, tint);
            Lamp(world, position + turn * new Vector3(0f, 1.9f, -0.9f), new Color(1f, 0.72f, 0.42f), 5.5f, 1.5f);
            string label = "Negociar com " + Shop.ForCity(snow ? RegionId.Nevhara : RegionId.Valdrea)[shop].Name;
            Interactable.Place(world, position + turn * new Vector3(0f, 0f, -1.5f), 2f, label, delegate { open("LOJA:" + shop); });
        }

        static void Merchant(Transform world, string person, Vector3 position, Color tint, int shop, bool snow, System.Action<string> open)
        {
            Villager(world, person, position, tint, "Negociar com " + Shop.ForCity(snow ? RegionId.Nevhara : RegionId.Valdrea)[shop].Name, "LOJA:" + shop, open);
        }

        static void Figure(Transform world, string model, Vector3 position, float yaw, Color tint)
        {
            GameObject item = new GameObject("Morador");
            item.transform.SetParent(world, false);
            item.transform.localPosition = position;
            item.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Models.CreateRig(model, item.transform, RigStyle.Caster).Tint(tint);
        }

        static void Swamp(Transform world)
        {
            System.Random dice = new System.Random(33);
            Models.Create("ChaoLama", world, Vector3.zero);
            Limits(world, 17f);
            Border(world, dice, new[] { "Arvore1", "Arvore2", "Rochedo", "Arvore1" }, new[] { "Rochedo", "Cogumelos", "Rochedo" });

            Vector3[] trees = { new Vector3(-6f, 0f, 9.5f), new Vector3(9.5f, 0f, 9f), new Vector3(12f, 0f, -3f), new Vector3(3f, 0f, 13f) };
            for (int i = 0; i < trees.Length; i++) Prop(world, i % 2 == 0 ? "Arvore2" : "Arvore1", trees[i], i * 80f, new Vector3(0.7f, 4f, 0.7f));
            for (int i = 0; i < 6; i++)
            {
                float angle = i * 60f * Mathf.Deg2Rad;
                Vector3 place = new Vector3(1f, 0f, 3f) + new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * 6.2f;
                if (i == 3 || i == 4) Prop(world, "Lapide", place, dice.Next(360), new Vector3(0.8f, 1.2f, 0.4f));
                else Prop(world, "Menir", place, angle * Mathf.Rad2Deg, new Vector3(0.9f, 2.6f, 0.7f));
            }
            Lamp(world, new Vector3(1f, 2.4f, 3f), new Color(0.3f, 1f, 0.6f), 9f, 1.4f);

            Vector3[] glows = { new Vector3(-9f, 0f, 3f), new Vector3(7f, 0f, -8f), new Vector3(-4f, 0f, -11f), new Vector3(13f, 0f, 5f), new Vector3(-12f, 0f, -6f), new Vector3(-1f, 0f, 14f) };
            for (int i = 0; i < glows.Length; i++)
            {
                Models.Create("Cogumelos", world, glows[i], dice.Next(360), 1.1f + (float)dice.NextDouble());
                if (i < 4) Lamp(world, glows[i] + Vector3.up * 0.9f, new Color(0.25f, 1f, 0.75f), 6f, 1.3f);
            }
            for (int i = 0; i < 4; i++) Models.Create("Ossos", world, new Vector3(dice.Next(-13, 13), 0f, dice.Next(-13, 13)), dice.Next(360), 1.1f);
            Prop(world, "Tumulo", new Vector3(-12f, 0f, 9f), 30f, new Vector3(1.5f, 1.4f, 2.4f));
        }

        static void Volcano(Transform world)
        {
            System.Random dice = new System.Random(44);
            Models.Create("ChaoBasalto", world, Vector3.zero);
            Limits(world, 17f);
            Border(world, dice, new[] { "Colunas", "Colunas", "Colunas" }, new[] { "ColunasBaixas", "ColunasBaixas" });

            Vector3[] pools = { new Vector3(-8.5f, 0f, 8f), new Vector3(9.5f, 0f, 5f), new Vector3(6f, 0f, -9.5f), new Vector3(-10f, 0f, -7f) };
            for (int i = 0; i < pools.Length; i++)
            {
                Prop(world, "Lava", pools[i], dice.Next(4) * 90f, new Vector3(3f, 1f, 3f));
                Fire.Create(world, pools[i] + Vector3.up * 0.5f, 0.55f, 11f, 2.3f, i == 0 || i == 2 ? FireShadows : LightShadows.None);
            }
            Prop(world, "Colunas", new Vector3(2f, 0f, 12.5f), 40f, new Vector3(2.4f, 3f, 2.4f));
            Prop(world, "Colunas", new Vector3(13f, 0f, -3f), 10f, new Vector3(2.4f, 3f, 2.4f));
            Prop(world, "ColunasBaixas", new Vector3(-3.5f, 0f, -10f), 70f, new Vector3(2f, 1f, 2f));
            Prop(world, "ColunasBaixas", new Vector3(-13f, 0f, 1.5f), 0f, new Vector3(2f, 1f, 2f));
            for (int i = 0; i < 5; i++) Models.Create(i % 2 == 0 ? "Ossos" : "Escombro", world, new Vector3(dice.Next(-13, 13), 0f, dice.Next(-13, 13)), dice.Next(360));
        }

        /// <summary>Cerca o campo: peças altas no fundo, baixas do lado da câmera.</summary>
        static void Border(Transform world, System.Random dice, string[] tall, string[] low)
        {
            for (int i = 0; i < 11; i++)
            {
                float along = -18f + i * 3.6f;
                float out1 = 18.6f + dice.Next(0, 20) * 0.1f, out2 = 18.6f + dice.Next(0, 20) * 0.1f;
                Models.Create(tall[dice.Next(tall.Length)], world, new Vector3(along, 0f, out1), dice.Next(360), 1f + dice.Next(0, 6) * 0.1f);
                Models.Create(tall[dice.Next(tall.Length)], world, new Vector3(out2, 0f, along), dice.Next(360), 1f + dice.Next(0, 6) * 0.1f);
                Models.Create(low[dice.Next(low.Length)], world, new Vector3(along, 0f, -out2), dice.Next(360), 0.8f + dice.Next(0, 5) * 0.1f);
                Models.Create(low[dice.Next(low.Length)], world, new Vector3(-out1, 0f, along), dice.Next(360), 0.8f + dice.Next(0, 5) * 0.1f);
            }
        }

        static void Lamp(Transform world, Vector3 position, Color color, float range, float intensity)
        {
            Light light = new GameObject("Luz").AddComponent<Light>();
            light.transform.SetParent(world, false);
            light.transform.localPosition = position;
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
        }

        static void Villager(Transform world, string model, Vector3 position, Color tint, string label, string tab, System.Action<string> open)
        {
            GameObject item = new GameObject(label);
            item.transform.SetParent(world, false);
            item.transform.localPosition = position;
            item.transform.localRotation = Quaternion.Euler(0f, 215f, 0f);
            Models.CreateRig(model, item.transform, RigStyle.Caster).Tint(tint);
            BoxCollider body = item.AddComponent<BoxCollider>();
            body.center = Vector3.up;
            body.size = new Vector3(0.7f, 2f, 0.7f);
            Interactable.Place(world, position, 2.4f, label, delegate { open(tab); });
        }

        static void Cathedral(Transform world)
        {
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

            LightShadows shadows = FireShadows;
            Brazier(world, new Vector3(-4.9f, 0f, 12.4f), shadows);
            Brazier(world, new Vector3(5.6f, 0f, 13.2f), LightShadows.None);
            Brazier(world, new Vector3(-10.8f, 0f, -4f), LightShadows.None);
            Brazier(world, new Vector3(11f, 0f, -6.8f), shadows);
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
