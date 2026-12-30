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
            place = region.Id;
            switch (region.Id)
            {
                case RegionId.Valdrea:
                case RegionId.Nevhara:
                case RegionId.Azhkar: City(Root, open); break;
                case RegionId.Forest: Forest(Root); break;
                case RegionId.Desert: Desert(Root); break;
                case RegionId.Nest: Nest(Root); break;
                case RegionId.Swamp: Swamp(Root); break;
                case RegionId.Volcano: Volcano(Root); break;
                case RegionId.Underworld: Underworld(Root); break;
                case RegionId.Refuge: Refuge(Root, open); break;
                default: Cathedral(Root); break;
            }
            Roads(Root, region, open);

            Light moon = new GameObject("Lua").AddComponent<Light>();
            moon.transform.SetParent(Root, false);
            moon.transform.localRotation = Quaternion.Euler(46f, 218f, 0f);
            moon.type = LightType.Directional;
            moon.color = region.Sky;
            moon.intensity = region.SkyStrength;
            moon.shadows = LightShadows.Soft;
            Moon = moon;

            // Luz do ambiente em três alturas: céu frio, horizonte neutro e chão devolvendo cor quente.
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = region.Ambient * 1.35f;
            RenderSettings.ambientEquatorColor = region.Ambient * 0.85f;
            RenderSettings.ambientGroundColor = Color.Lerp(region.Ambient, new Color(0.20f, 0.13f, 0.08f), 0.5f) * 0.6f;
            Shader.SetGlobalFloat("_ZaronWet", region.Wet);
            FilmLook.Haze = 0.006f + 0.05f * region.Mist.a;
            FilmLook.HazeColor = region.Mist;
            RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Custom;
            if (reflection == null) reflection = NightReflection();
            RenderSettings.customReflectionTexture = reflection;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            QualitySettings.pixelLightCount = 4;
            QualitySettings.shadowDistance = 45f;
            QualitySettings.antiAliasing = 2;
            Desktop.Apply(); // no computador, vale a qualidade escolhida
            Effects.MistColor = region.Mist;
            Effects.Embers = region.Id == RegionId.Volcano || region.Id == RegionId.Nest || region.Id == RegionId.Underworld;
            Effects.Snow = region.Id == RegionId.Nevhara;
        }

        static RegionId place;
        /// <summary>A lua do lugar. Os eventos mudam a cor dela.</summary>
        public static Light Moon { get; private set; }
        static bool Snow { get { return place == RegionId.Nevhara; } }

        /// <summary>O dragão poupado espera nas cidades. O jogo liga quando a escolha é feita.</summary>
        public static bool TameDragon { get; set; }

        /// <summary>Lugar da placa de cada estrada, na borda do cenário.</summary>
        public static Vector3 RoadSpot(Region region, int index)
        {
            if (region.City)
            {
                Vector3[] gates = { new Vector3(-67.5f, 0f, -6f), new Vector3(-67.5f, 0f, -24f), new Vector3(-34f, 0f, -45.6f), new Vector3(-10f, 0f, -45.6f), new Vector3(11f, 0f, -45.6f) };
                return gates[index % gates.Length];
            }
            float edge = region.Id == RegionId.Orvhal ? 15.6f : 23f;
            Vector3[] corners = { new Vector3(-edge, 0f, -edge), new Vector3(edge, 0f, -edge), new Vector3(-edge, 0f, edge) };
            return corners[index % corners.Length];
        }

        /// <summary>Onde se chega a pé: ao lado da placa que aponta para o lugar de onde se veio.</summary>
        public static Vector3 ArrivalFrom(Region here, Region origin)
        {
            Vector3 spot = RoadSpot(here, Mathf.Max(0, Region.RoadsFrom(here.Id).IndexOf(origin)));
            Vector3 middle = here.City ? new Vector3(-6.5f, 0f, -6.5f) : Vector3.zero;
            return spot + (middle - spot).normalized * 2.4f;
        }

        static void Roads(Transform world, Region region, System.Action<string> open)
        {
            int index = 0;
            foreach (Region next in Region.RoadsFrom(region.Id))
            {
                Vector3 spot = RoadSpot(region, index++);
                Models.Create("Poste", world, spot, 200f);
                Lamp(world, spot + Vector3.up * 2.4f, new Color(0.55f, 0.75f, 1f), 8f, 1.9f);
                Effects.Disc("Estrada", world, 1.6f, new Color(0.10f, 0.32f, 0.70f, 0.45f)).transform.localPosition = spot + Vector3.up * 0.08f;
                string road = "ESTRADA:" + (int)next.Id;
                Interactable.Place(world, spot, 2.2f, "Ir a pé até " + next.Name, delegate { open(road); });
            }
        }

        static Cubemap reflection;

        static LightShadows FireShadows { get { return Application.isMobilePlatform ? LightShadows.None : LightShadows.Soft; } }

        static void Limits(Transform world, float half)
        {
            Limits(world, -half, half);
        }

        static void Limits(Transform world, float min, float max)
        {
            Limits(world, min, max, min, max);
        }

        /// <summary>Paredes invisíveis de um retângulo.</summary>
        static void Limits(Transform world, float left, float right, float near, float far)
        {
            HalfSize = Mathf.Max(Mathf.Max(-left, right), Mathf.Max(-near, far));
            float x = (left + right) * 0.5f, z = (near + far) * 0.5f, width = right - left, depth = far - near;
            Block(world, new Vector3(x, -0.5f, z), new Vector3(width + 50f, 1f, depth + 50f));
            Block(world, new Vector3(x, 3f, far + 0.4f), new Vector3(width + 2f, 6f, 1f));
            Block(world, new Vector3(x, 3f, near - 0.4f), new Vector3(width + 2f, 6f, 1f));
            Block(world, new Vector3(right + 0.4f, 3f, z), new Vector3(1f, 6f, depth + 2f));
            Block(world, new Vector3(left - 0.4f, 3f, z), new Vector3(1f, 6f, depth + 2f));
        }
        /// <summary>
        /// Cidade com praça, rua do mercado, bairro dos rituais e portal.
        /// A praça fica no alto da tela; o mercado e o círculo descem na direção da câmera.
        /// </summary>
        static void City(Transform world, System.Action<string> open)
        {
            bool snow = Snow, realm = place == RegionId.Azhkar;
            System.Random dice = new System.Random(snow ? 21 : realm ? 9 : 5);
            Models.Create(snow ? "ChaoNeve" : "ChaoCidade", world, new Vector3(-6.5f, 0f, -6.5f));
            Limits(world, -70f, 13.5f, -48f, 13.5f);
            string small = snow ? "CasaNeve1" : "Casa1", large = snow ? "CasaNeve2" : "Casa2";

            // Casas no fundo; do lado da câmera, só muros baixos.
            for (int i = 0; i < (realm ? 5 : 6); i++)
            {
                float along = -26.5f + i * 7.3f;
                Models.Create(i % 2 == 0 ? large : small, world, new Vector3(along, 0f, 17.2f + i % 2 * 0.6f), dice.Next(-6, 6));
                Models.Create(i % 2 == 0 ? small : large, world, new Vector3(17.4f + i % 2 * 0.5f, 0f, along - 1.5f), 90f + dice.Next(-6, 6));
            }
            if (realm) Realm(world, open);
            else Models.Create(small, world, new Vector3(17.5f, 0f, 18.5f), 45f);
            // Muro da Praça Alta, com uma passagem para cada bairro.
            for (int i = 0; i < 7; i++)
            {
                if (i != 2 && i != 5) Prop(world, "MuroBaixo", new Vector3(-23.5f + i * 6f, 0f, -27f), i * 180f, new Vector3(6f, 1.4f, 0.7f));
                if (i != 1 && i != 3) Prop(world, "MuroBaixo", new Vector3(-27f, 0f, -23.5f + i * 6f), 90f + i * 180f, new Vector3(6f, 1.4f, 0.7f));
            }
            Outskirts(world, dice, small, large, snow, open);

            // ----- praça: poço, forja, alquimia, cronista e portal
            Prop(world, "Poco", snow ? new Vector3(3.5f, 0f, 0.5f) : new Vector3(1.5f, 0f, 2.5f), 30f, new Vector3(2.2f, 1.2f, 2.2f));
            Vector3 forge = new Vector3(7.8f, 0f, 8.4f);
            Prop(world, "Forja", forge, 40f, new Vector3(1.6f, 2f, 1.2f));
            Fire.Create(world, forge + new Vector3(1.05f, 0.9f, -1.15f), 0.8f, 9f, 2.2f, FireShadows);
            Merchant(world, "Ferreiro", new Vector3(6f, 0f, 6.3f), Color.white, 0, open);
            Stall(world, "TendaPocoes", new Vector3(-2.6f, 0f, 9.4f), 12f, "Alquimista", Color.white, 1, open);
            Villager(world, "Ferreiro", new Vector3(5f, 0f, -2f), new Color(0.62f, 0.68f, 0.85f), snow ? "Falar com Ilva, a cronista" : realm ? "Falar com Teodric, o cronista" : "Falar com Aurel, o cronista", "FALA:CRONISTA", open);

            Villager(world, "Mestra", MentorSpot, Color.white, "Falar com Odra, a mestra", "FALA:MESTRA", open);
            // Pátio de treino: suporte de armas, barris e o banco dela.
            Prop(world, "CasaArmas", new Vector3(-10.4f, 0f, 2.9f), 195f, new Vector3(1.7f, 1.6f, 0.6f));
            Prop(world, "CasaLanterna", new Vector3(-7.6f, 0f, 0.9f), 30f, new Vector3(0.4f, 1.8f, 0.4f));
            Lamp(world, new Vector3(-7.4f, 1.7f, 0.7f), new Color(1f, 0.70f, 0.38f), 8f, 1.6f);
            Lamp(world, MentorSpot + new Vector3(-0.5f, 1.7f, -0.6f), new Color(1f, 0.70f, 0.36f), 5.5f, 1.3f);

            Vector3 portal = new Vector3(-7.4f, 0f, 9.2f);
            Prop(world, "Portal", portal, -25f, new Vector3(4f, 4f, 0.8f));
            Lamp(world, portal + new Vector3(0.6f, 2f, -1.4f), new Color(0.35f, 0.6f, 1f), 8f, 1.8f);
            Interactable.Place(world, portal + new Vector3(0.8f, 0f, -1.7f), 2f, "Usar o portal", delegate { open("MAPA"); });

            Prop(world, "Bau", new Vector3(11.4f, 0f, -0.6f), 250f, new Vector3(1.1f, 1f, 1.1f)).transform.localScale = Vector3.one * 1.45f;
            Lamp(world, new Vector3(10.6f, 1.8f, -0.9f), new Color(1f, 0.74f, 0.40f), 6f, 1.4f);
            Interactable.Place(world, new Vector3(10.6f, 0f, -0.8f), 1.9f, "Abrir seu baú", delegate { open("BAÚ"); });

            // ----- rua do mercado
            Stall(world, "TendaMateriais", new Vector3(-7f, 0f, -9f), 8f, "Alquimista", new Color(0.85f, 0.80f, 0.70f), 3, open);
            Stall(world, "TendaArtefatos", new Vector3(-1.6f, 0f, -10f), 0f, "Ferreiro", new Color(0.80f, 0.62f, 0.85f), 4, open);
            Stall(world, "TendaPocoes", new Vector3(3.8f, 0f, -9.4f), -8f, "Ferreiro", new Color(0.62f, 0.85f, 0.66f), 2, open);
            Stall(world, "Barraca", new Vector3(9f, 0f, -8f), -16f, "Ferreiro", new Color(0.95f, 0.72f, 0.55f), 5, open);
            Prop(world, "Bau", new Vector3(11.6f, 0f, -9.4f), 220f, new Vector3(1f, 1f, 1f));

            // ----- segunda rua: armas, armaduras, roupas, objetos místicos e raridades
            Stall(world, "TendaArmas", new Vector3(-12.4f, 0f, -16.6f), 6f, "Ferreiro", new Color(0.80f, 0.60f, 0.52f), 6, open);
            Stall(world, "TendaArmaduras", new Vector3(-6.4f, 0f, -17.2f), 2f, "Ferreiro", new Color(0.66f, 0.74f, 0.88f), 7, open);
            Stall(world, "TendaRoupas", new Vector3(-0.4f, 0f, -17.2f), -2f, "Alquimista", new Color(0.92f, 0.60f, 0.78f), 8, open);
            Stall(world, "TendaMistica", new Vector3(5.6f, 0f, -16.8f), -6f, "Ferreiro", new Color(0.58f, 0.62f, 0.95f), 9, open);
            Stall(world, "TendaArtefatos", new Vector3(11f, 0f, -15.8f), -12f, "Alquimista", new Color(0.72f, 0.52f, 0.80f), 10, open);

            // ----- viagens: caravana e, se foi poupado, o dragão
            Prop(world, "Carroca", new Vector3(-20.5f, 0f, -20f), 60f, new Vector3(2.2f, 2.6f, 3.4f));
            Villager(world, "Alquimista", new Vector3(-17.6f, 0f, -20.4f), new Color(0.85f, 0.72f, 0.50f), "Falar com Sibel, a caravaneira", "FALA:CARAVANA", open);
            if (TameDragon)
            {
                Vector3 perch = new Vector3(7.5f, 0f, -22.4f);
                GameObject beast = new GameObject("Vhalgaroth");
                beast.transform.SetParent(world, false);
                beast.transform.localPosition = perch;
                beast.transform.localRotation = Quaternion.Euler(0f, 300f, 0f);
                beast.transform.localScale = Vector3.one * 1.35f;
                Models.CreateRig("Dragao", beast.transform, RigStyle.Dragon);
                Interactable.Place(world, perch, 3.6f, "Falar com Vhalgaroth", delegate { open("FALA:DRAGÃO"); });
            }
            if (!realm) Villager(world, "Ferreiro", new Vector3(-16.5f, 0f, 9.5f), new Color(0.95f, 0.70f, 0.45f), "Falar com Leofric, o bardo", "FALA:BARDO", open);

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
            Models.Create("Arvore2", world, new Vector3(-12f, 0f, 12.8f), 30f, 0.8f);

            Vector3[] posts =
            {
                new Vector3(-11.4f, 0f, -11.5f), new Vector3(1.2f, 0f, -12.4f), new Vector3(11.6f, 0f, 3f), new Vector3(1.8f, 0f, 12f), new Vector3(2.6f, 0f, -20.4f), new Vector3(-9.6f, 0f, -20.6f),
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
            Walker.Place(world, "Alquimista", new Color(0.60f, 0.70f, 0.95f), new Vector3(-13f, 0f, 7f), new Vector3(-15f, 0f, -18f));
            Walker.Place(world, "Alquimista", new Color(0.90f, 0.85f, 0.70f), new Vector3(-15f, 0f, -22.6f), new Vector3(3.6f, 0f, -22.2f));
        }

        /// <summary>Nome do bairro onde o jogador está.</summary>
        public static string District(Vector3 position)
        {
            if (position.z < -27f) return position.x < -27f ? "Praça dos Obeliscos" : "Jardim dos Caídos";
            return position.x < -27f ? "Cidade Baixa" : position.z < -11.5f ? "Rua das Tendas" : "Praça Alta";
        }

        /// <summary>
        /// Os três bairros de fora: Cidade Baixa a oeste, Praça dos Obeliscos a sudoeste e Jardim dos Caídos ao sul.
        /// Casas altas ficam só no fundo, para não tampar a câmera.
        /// </summary>
        static void Outskirts(Transform world, System.Random dice, string small, string large, bool snow, System.Action<string> open)
        {
            string tree = snow ? "Pinheiro" : "Arvore1", other = snow ? "Pinheiro" : "Arvore2";
            Vector3 trunk = new Vector3(0.7f, 4f, 0.7f);
            for (int i = 0; i < 6; i++) Models.Create(i % 2 == 0 ? small : large, world, new Vector3(-33.8f - i * 7.3f, 0f, 17.2f + i % 2 * 0.6f), dice.Next(-6, 6));
            for (int i = 0; i < 3; i++) Models.Create(i % 2 == 0 ? large : small, world, new Vector3(17.6f, 0f, -34f - i * 7.3f), 90f + dice.Next(-6, 6));
            for (int i = 0; i < 14; i++) Models.Create("MuroBaixo", world, new Vector3(-67f + i * 6f, 0f, -49f), i * 180f);
            for (int i = 0; i < 11; i++) Models.Create("MuroBaixo", world, new Vector3(-71f, 0f, -45.5f + i * 6f), 90f + i * 180f);
            // Muro entre os dois bairros do sul, com passagem no meio.
            for (int i = 0; i < 3; i++) if (i != 1) Prop(world, "MuroBaixo", new Vector3(-27f, 0f, -31f - i * 7f), 90f, new Vector3(6f, 1.4f, 0.7f));

            // ----- Cidade Baixa: fonte dos desejos, casario, guarda e feira
            Vector3 fountain = new Vector3(-46f, 0f, -5f);
            Prop(world, "Fonte", fountain, 20f, new Vector3(3.4f, 1.4f, 3.4f)).transform.localScale = Vector3.one * 1.2f;
            for (int i = 0; i < 4; i++)
            {
                // Bancos virados para a água, com canteiros entre eles.
                float turn = 45f + i * 90f;
                Quaternion around = Quaternion.Euler(0f, turn, 0f);
                Prop(world, "Banco", fountain + around * new Vector3(0f, 0f, 5.2f), turn, new Vector3(2f, 1f, 0.7f));
                Prop(world, "Canteiro", fountain + Quaternion.Euler(0f, turn + 45f, 0f) * new Vector3(0f, 0f, 6.4f), turn + 45f, new Vector3(2.3f, 1f, 1.2f));
            }
            Lamp(world, fountain + new Vector3(-1f, 2f, -1.4f), new Color(0.45f, 0.70f, 1f), 9f, 1.8f);
            Interactable.Place(world, fountain, 3.2f, "Jogar 25 de ouro na fonte", delegate { open("FONTE"); });
            Prop(world, large, new Vector3(-37f, 0f, 11.6f), 4f, new Vector3(7f, 6f, 7f));
            Prop(world, small, new Vector3(-61f, 0f, 11.2f), -5f, new Vector3(6.5f, 6f, 7f));
            Villager(world, "Alquimista", new Vector3(-33.5f, 0f, -2f), new Color(0.55f, 0.66f, 0.92f), "Falar com a capitã da guarda", "FALA:CAPITÃO", open);
            Prop(world, "Estandarte", new Vector3(-32f, 0f, -0.4f), 35f, new Vector3(0.3f, 4f, 0.3f));
            Villager(world, "Alquimista", new Vector3(-54f, 0f, 5.5f), new Color(0.55f, 0.48f, 0.52f), "Falar com Dona Merce", "FALA:VIÚVA", open);
            Prop(world, "Carroca", new Vector3(-61f, 0f, -14f), 100f, new Vector3(2.2f, 2.6f, 3.4f));
            Prop(world, "Bau", new Vector3(-58.4f, 0f, -12f), 210f, new Vector3(1f, 1f, 1f));
            Vector3[] trees = { new Vector3(-40f, 0f, -15f), new Vector3(-53f, 0f, -13f), new Vector3(-66f, 0f, 3f), new Vector3(-47f, 0f, 8.5f), new Vector3(-33f, 0f, -20f), new Vector3(-57f, 0f, -22f) };
            for (int i = 0; i < trees.Length; i++) Prop(world, i % 2 == 0 ? tree : other, trees[i], dice.Next(360), trunk);

            // Coisas de rua encostadas nos cantos, onde não atrapalham quem passa.
            string[] clutter = { "Barris", "Canteiro", "Barris", "Banco", "Barris", "Canteiro" };
            Vector3[] corners =
            {
                new Vector3(-30f, 0f, 8f), new Vector3(-44f, 0f, 12f), new Vector3(-52.5f, 0f, 12f), new Vector3(-67f, 0f, 9f), new Vector3(-30f, 0f, -24.5f), new Vector3(-50f, 0f, -24.5f),
                new Vector3(-64f, 0f, -24.5f), new Vector3(-67.5f, 0f, -16f), new Vector3(-37f, 0f, -24.5f), new Vector3(-24f, 0f, -29.5f), new Vector3(11f, 0f, -38f), new Vector3(-24f, 0f, -45f),
                new Vector3(-23.6f, 0f, 12f), new Vector3(12f, 0f, 6f), new Vector3(-24f, 0f, -11f), new Vector3(12f, 0f, -20f), new Vector3(-66f, 0f, -45f), new Vector3(-32f, 0f, -31f)
            };
            for (int i = 0; i < corners.Length; i++) Prop(world, clutter[i % clutter.Length], corners[i], dice.Next(360), new Vector3(2.2f, 1f, 1.3f));

            // ----- Praça dos Obeliscos: a Contagem de Zaron
            Vector3 clock = new Vector3(-50f, 0f, -36.5f);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * 45f * Mathf.Deg2Rad;
                Vector3 mark = clock + new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * 7f;
                Prop(world, "Obelisco", mark, i * 45f, new Vector3(1.3f, 4f, 1.3f)).transform.localScale = Vector3.one * (i % 2 == 0 ? 1f : 0.7f);
            }
            Effects.Disc("Contagem", world, 4.4f, new Color(0.08f, 0.22f, 0.55f, 0.30f)).transform.localPosition = clock + Vector3.up * 0.08f;
            Effects.Disc("Contagem", world, 2.2f, new Color(0.55f, 0.30f, 0.08f, 0.32f)).transform.localPosition = clock + Vector3.up * 0.09f;
            Lamp(world, clock + Vector3.up * 2.2f, new Color(0.45f, 0.62f, 1f), 13f, 2.1f);
            Interactable.Place(world, clock, 2.8f, "Ouvir a Contagem de Zaron", delegate { open("CONTAGEM"); });
            for (int side = -1; side <= 1; side += 2)
            {
                Brazier(world, clock + new Vector3(side * 10.5f, 0f, 4f), LightShadows.None);
                Prop(world, "PilarQuebrado", clock + new Vector3(side * 13f, 0f, -5f), dice.Next(360), new Vector3(1.2f, 2f, 1.2f));
            }

            // ----- Jardim dos Caídos: capela aberta, estátuas e túmulos
            Vector3 chapel = new Vector3(-7f, 0f, -35f);
            Prop(world, "Altar", chapel, 0f, new Vector3(8f, 1.1f, 4f)).transform.localScale = Vector3.one * 0.8f;
            Candles(world, chapel + new Vector3(-1.8f, 0.8f, 0f));
            Candles(world, chapel + new Vector3(1.8f, 0.8f, 0f));
            Prop(world, "Estatua", chapel + new Vector3(-6f, 0f, 2.4f), 200f, new Vector3(1.8f, 4f, 1.8f)).transform.localScale = Vector3.one * 0.8f;
            Prop(world, "Estatua", chapel + new Vector3(6f, 0f, 2.4f), 235f, new Vector3(1.8f, 4f, 1.8f)).transform.localScale = Vector3.one * 0.8f;
            Villager(world, "Alquimista", chapel + new Vector3(0.6f, 0f, -3.4f), new Color(0.95f, 0.92f, 0.86f), "Falar com a Irmã Odila", "FALA:IRMÃ", open);
            for (int i = 0; i < 10; i++)
            {
                Vector3 grave = new Vector3(3f + i % 5 * 2.1f, -0.05f, -35f - i / 5 * 3.4f);
                Prop(world, i % 3 == 0 ? "Cruz" : "Lapide", grave, 180f + dice.Next(-14, 14), new Vector3(0.8f, 1.4f, 0.4f));
            }
            Vector3[] grove = { new Vector3(-21f, 0f, -33f), new Vector3(-17f, 0f, -42f), new Vector3(-4f, 0f, -43f), new Vector3(12f, 0f, -31f), new Vector3(5f, 0f, -43f) };
            for (int i = 0; i < grove.Length; i++) Prop(world, i % 2 == 0 ? other : tree, grove[i], dice.Next(360), trunk);

            Vector3[] posts =
            {
                new Vector3(-30f, 0f, -8f), new Vector3(-40f, 0f, 3f), new Vector3(-54f, 0f, -3f), new Vector3(-64f, 0f, -9f), new Vector3(-46f, 0f, -19f), new Vector3(-60f, 0f, -28.4f),
                new Vector3(-38f, 0f, -28.4f), new Vector3(-31f, 0f, -42f), new Vector3(-22f, 0f, -29f), new Vector3(-13f, 0f, -39f), new Vector3(9f, 0f, -29f), new Vector3(9f, 0f, -42f)
            };
            for (int i = 0; i < posts.Length; i++)
            {
                Models.Create("Poste", world, posts[i], 160f + i * 40f);
                Lamp(world, posts[i] + Vector3.up * 2.4f, new Color(1f, 0.66f, 0.34f), 10f, 1.7f);
            }
            Walker.Place(world, "Ferreiro", new Color(0.78f, 0.66f, 0.58f), new Vector3(-30f, 0f, -11f), new Vector3(-65f, 0f, -11f));
            Walker.Place(world, "Alquimista", new Color(0.70f, 0.82f, 0.72f), new Vector3(-31f, 0f, -13f), new Vector3(-56f, 0f, -8.5f));
            Walker.Place(world, "Ferreiro", new Color(0.62f, 0.66f, 0.80f), new Vector3(-41f, 0f, 5f), new Vector3(-41f, 0f, -26f));
            Walker.Place(world, "Alquimista", new Color(0.92f, 0.78f, 0.62f), new Vector3(-11.5f, 0f, -24f), new Vector3(-13f, 0f, -44f));
            Walker.Place(world, "Alquimista", new Color(0.66f, 0.60f, 0.70f), new Vector3(-24f, 0f, -38f), new Vector3(1f, 0f, -40.5f));
        }

        /// <summary>Tenda com o dono atrás do balcão.</summary>
        static void Stall(Transform world, string model, Vector3 position, float yaw, string person, Color tint, int shop, System.Action<string> open)
        {
            Prop(world, model, position, yaw, new Vector3(2.6f, 2.2f, 1.5f));
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            Figure(world, person, position + turn * new Vector3(0.1f, 0f, 0.55f), yaw + 180f, tint);
            Lamp(world, position + turn * new Vector3(0f, 1.9f, -0.9f), new Color(1f, 0.72f, 0.42f), 5.5f, 1.5f);
            string label = "Negociar com " + Shop.ForCity(place)[shop].Name;
            Interactable.Place(world, position + turn * new Vector3(0f, 0f, -1.5f), 2f, label, delegate { open("FALA:" + shop); });
        }

        static void Merchant(Transform world, string person, Vector3 position, Color tint, int shop, System.Action<string> open)
        {
            Villager(world, person, position, tint, "Negociar com " + Shop.ForCity(place)[shop].Name, "FALA:" + shop, open);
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
            Limits(world, FieldSize);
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
            Scatter(world, dice, new[] { "Arvore2", "Menir", "Arvore1", "Rochedo", "Lapide" }, 14, new Vector3(0.9f, 3f, 0.9f));
            for (int i = 0; i < 3; i++)
            {
                Vector3 far = new Vector3(-18f + i * 18f, 0f, i == 1 ? -19f : 18f);
                Models.Create("Cogumelos", world, far, dice.Next(360), 2f);
                Lamp(world, far + Vector3.up * 0.9f, new Color(0.25f, 1f, 0.75f), 8f, 1.5f);
            }
        }

        static void Volcano(Transform world)
        {
            System.Random dice = new System.Random(44);
            Models.Create("ChaoBasalto", world, Vector3.zero);
            Limits(world, FieldSize);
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
            Scatter(world, dice, new[] { "Colunas", "ColunasBaixas", "ColunasBaixas" }, 9, new Vector3(2f, 3f, 2f));
            LavaPools(world, dice, new[] { new Vector3(-19f, 0f, 17f), new Vector3(19f, 0f, -16f), new Vector3(18f, 0f, 18f) });
        }

        static void LavaPools(Transform world, System.Random dice, Vector3[] pools)
        {
            foreach (Vector3 pool in pools)
            {
                Prop(world, "Lava", pool, dice.Next(4) * 90f, new Vector3(3f, 1f, 3f));
                Fire.Create(world, pool + Vector3.up * 0.5f, 0.55f, 11f, 2.3f, LightShadows.None);
            }
        }

        static void Forest(Transform world)
        {
            System.Random dice = new System.Random(61);
            Models.Create("ChaoBosque", world, Vector3.zero);
            Limits(world, FieldSize);
            Border(world, dice, new[] { "Pinheiro", "Pinheiro", "Rochedo" }, new[] { "Rochedo", "Cogumelos", "Rochedo" });
            Scatter(world, dice, new[] { "Pinheiro", "Pinheiro", "Pinheiro", "Rochedo", "Pinheiro", "Arvore1" }, 30, new Vector3(0.7f, 5f, 0.7f));

            // Clareira do altar: estandartes caídos e uma roda de cogumelos.
            Vector3 clearing = new Vector3(3f, 0f, 9f);
            for (int i = 0; i < 8; i++)
            {
                float angle = i * 45f * Mathf.Deg2Rad;
                Models.Create("Cogumelos", world, clearing + new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * 4.2f, dice.Next(360), 1.2f);
            }
            Lamp(world, clearing + Vector3.up * 1.6f, new Color(0.65f, 0.95f, 0.45f), 10f, 1.7f);
            Prop(world, "Estatua", clearing, 215f, new Vector3(1.8f, 4f, 1.8f)).transform.localScale = Vector3.one * 0.8f;
            Vector3[] glows = { new Vector3(-12f, 0f, -4f), new Vector3(11f, 0f, -11f), new Vector3(-6f, 0f, 17f), new Vector3(17f, 0f, 4f) };
            foreach (Vector3 glow in glows)
            {
                Models.Create("Cogumelos", world, glow, dice.Next(360), 1.8f);
                Lamp(world, glow + Vector3.up, new Color(0.55f, 0.85f, 0.55f), 9f, 1.4f);
            }
        }

        static void Desert(Transform world)
        {
            System.Random dice = new System.Random(72);
            Models.Create("ChaoAreia", world, Vector3.zero);
            Limits(world, FieldSize);
            Border(world, dice, new[] { "Rochedo", "Obelisco", "PilarQuebrado", "Rochedo" }, new[] { "Rochedo", "Escombro", "PilarToco" });

            // Avenida de obeliscos até o túmulo da rainha.
            for (int i = 0; i < 4; i++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 spot = new Vector3(side * 5.5f, 0f, -9f + i * 7f);
                    Prop(world, i == 2 && side == 1 ? "PilarQuebrado" : "Obelisco", spot, dice.Next(4) * 90f, new Vector3(1.6f, 4f, 1.6f));
                    if (i % 2 == 0) Lamp(world, spot + new Vector3(0f, 1.8f, -1.2f), new Color(1f, 0.55f, 0.18f), 8f, 1.6f);
                }
            }
            Prop(world, "Altar", new Vector3(0f, 0f, 18.5f), 0f, new Vector3(8f, 1.1f, 4f));
            Prop(world, "Tumulo", new Vector3(0f, 0.55f, 18.6f), 90f, new Vector3(2.6f, 1.8f, 1.5f));
            Models.Create("Costelas", world, new Vector3(-15f, 0f, 5f), 40f, 1.7f);
            Models.Create("Costelas", world, new Vector3(15f, 0f, -8f), 115f, 1.3f);
            Scatter(world, dice, new[] { "Rochedo", "Escombro", "PilarToco", "PilarQuebrado" }, 10, new Vector3(1.3f, 2f, 1.3f));
            for (int i = 0; i < 7; i++) Models.Create("Ossos", world, new Vector3(dice.Next(-20, 20), 0f, dice.Next(-20, 20)), dice.Next(360), 1.2f);
            Brazier(world, new Vector3(-4.6f, 0f, 15.2f), FireShadows);
            Brazier(world, new Vector3(4.6f, 0f, 15.2f), LightShadows.None);
        }

        static void Nest(Transform world)
        {
            System.Random dice = new System.Random(83);
            Models.Create("ChaoBasalto", world, Vector3.zero);
            Limits(world, FieldSize);
            Border(world, dice, new[] { "Colunas", "Rochedo", "Colunas" }, new[] { "ColunasBaixas", "Rochedo" });
            Vector3[] eggs = { new Vector3(-8f, 0f, 12f), new Vector3(-10.5f, 0f, 9f), new Vector3(9f, 0f, 13f), new Vector3(12f, 0f, 10f), new Vector3(13f, 0f, -7f), new Vector3(-14f, 0f, -9f), new Vector3(2f, 0f, 17f) };
            for (int i = 0; i < eggs.Length; i++)
            {
                Prop(world, "Ovo", eggs[i], dice.Next(360), new Vector3(1f, 1.2f, 1f)).transform.localScale = Vector3.one * (1f + dice.Next(0, 6) * 0.1f);
                if (i % 2 == 0) Lamp(world, eggs[i] + new Vector3(0.4f, 1.6f, -0.8f), new Color(0.30f, 0.72f, 1f), 7f, 1.7f);
            }
            // Ossadas do que o dragão trouxe para comer.
            Models.Create("Costelas", world, new Vector3(-17f, 0f, 2f), 25f, 1.5f);
            Models.Create("Costelas", world, new Vector3(6f, 0f, -14f), 80f, 1.2f);
            Models.Create("Costelas", world, new Vector3(17f, 0f, 4f), 150f, 1.8f);
            for (int i = 0; i < 9; i++) Models.Create("Ossos", world, new Vector3(dice.Next(-20, 20), 0f, dice.Next(-20, 20)), dice.Next(360), 1.2f);
            Scatter(world, dice, new[] { "ColunasBaixas", "Rochedo", "Colunas" }, 8, new Vector3(1.8f, 2.5f, 1.8f));
            LavaPools(world, dice, new[] { new Vector3(-18f, 0f, -17f), new Vector3(19f, 0f, 18f), new Vector3(-18f, 0f, 18f) });
        }

        /// <summary>Refúgio: clareira no bosque, com o portal na entrada. A casa e as árvores de corte são de HomeScene.</summary>
        static void Refuge(Transform world, System.Action<string> open)
        {
            System.Random dice = new System.Random(77);
            Models.Create("ChaoBosque", world, Vector3.zero);
            Limits(world, FieldSize);
            Border(world, dice, new[] { "Pinheiro", "Pinheiro", "Arvore1", "Pinheiro" }, new[] { "Rochedo", "Cogumelos", "Rochedo" });
            Vector3 portal = new Vector3(-3.5f, 0f, -20.5f);
            Prop(world, "Portal", portal, 160f, new Vector3(4f, 4f, 0.8f)).transform.localScale = Vector3.one * 0.8f;
            Lamp(world, portal + new Vector3(0.6f, 2f, 1.4f), new Color(0.35f, 0.6f, 1f), 8f, 1.7f);
            Interactable.Place(world, portal + new Vector3(0.6f, 0f, 1.6f), 2.2f, "Usar o portal", delegate { open("MAPA"); });
            Vector3[] posts = { new Vector3(2.4f, 0f, -17.5f), new Vector3(-16.5f, 0f, -16f), new Vector3(-16f, 0f, 14.5f), new Vector3(16f, 0f, 15f), new Vector3(16.5f, 0f, -14.5f) };
            for (int i = 0; i < posts.Length; i++)
            {
                Models.Create("Poste", world, posts[i], 160f + i * 40f);
                Lamp(world, posts[i] + Vector3.up * 2.4f, new Color(1f, 0.68f, 0.36f), 10f, 1.7f);
            }
            Prop(world, "Poco", new Vector3(17.5f, 0f, -18.5f), 20f, new Vector3(2.2f, 1.2f, 2.2f));
            for (int i = 0; i < 7; i++) Models.Create("Cogumelos", world, new Vector3(dice.Next(-22, 22), 0f, i % 2 == 0 ? 21f : -22f), dice.Next(360), 0.8f);
        }

        /// <summary>Submundo: rocha negra, cristais acesos, espinhos e ossadas. Muda a cada descida.</summary>
        static void Underworld(Transform world)
        {
            System.Random dice = new System.Random(Random.Range(0, 9999));
            Models.Create("ChaoBasalto", world, Vector3.zero);
            Limits(world, FieldSize);
            Border(world, dice, new[] { "Espinhos", "Colunas", "Espinhos" }, new[] { "ColunasBaixas", "Rochedo" });
            Vector3[] crystals = { new Vector3(-11f, 0f, 9f), new Vector3(10f, 0f, 11f), new Vector3(13f, 0f, -8f), new Vector3(-13f, 0f, -11f), new Vector3(1f, 0f, 18f), new Vector3(-19f, 0f, 2f) };
            for (int i = 0; i < crystals.Length; i++)
            {
                Prop(world, "Cristais", crystals[i], dice.Next(360), new Vector3(1.6f, 1.8f, 1.6f)).transform.localScale = Vector3.one * (0.8f + dice.Next(0, 6) * 0.1f);
                Lamp(world, crystals[i] + new Vector3(0.3f, 1.6f, -0.9f), i % 2 == 0 ? new Color(0.62f, 0.25f, 1f) : new Color(1f, 0.22f, 0.45f), 9f, 2.2f);
            }
            Models.Create("Costelas", world, new Vector3(-6f, 0f, -14f), 60f, 1.7f);
            Models.Create("Costelas", world, new Vector3(16f, 0f, 3f), 140f, 1.4f);
            for (int i = 0; i < 12; i++) Models.Create("Ossos", world, new Vector3(dice.Next(-20, 20), 0f, dice.Next(-20, 20)), dice.Next(360), 1.3f);
            Scatter(world, dice, new[] { "Espinhos", "ColunasBaixas", "Espinhos", "Cristais" }, 7, new Vector3(1.8f, 2.5f, 1.8f));
            LavaPools(world, dice, new[] { new Vector3(18f, 0f, 18f), new Vector3(-18f, 0f, 17f) });
        }

        /// <summary>Castelo, estandartes e os nobres das três casas de Azhkar.</summary>
        static void Realm(Transform world, System.Action<string> open)
        {
            Prop(world, "Castelo", new Vector3(14.6f, 0f, 14.6f), 45f, new Vector3(12.4f, 8f, 3.2f));
            Vector3[] banners = { new Vector3(9.6f, 0f, 12.8f), new Vector3(12.8f, 0f, 9.6f), new Vector3(-9.8f, 0f, -12.6f), new Vector3(8.4f, 0f, -12.6f), new Vector3(-10.6f, 0f, 3.4f) };
            foreach (Vector3 banner in banners) Prop(world, "Estandarte", banner, 45f, new Vector3(0.3f, 4f, 0.3f));
            Lamp(world, new Vector3(10.6f, 4f, 10.6f), new Color(1f, 0.62f, 0.32f), 13f, 2.4f);

            string[] people = { "Alquimista", "Ferreiro", "Alquimista" };
            string[] names = { "Falar com Lady Maelis Orveth", "Falar com Lorde Corvan Talmir", "Falar com Dama Yselle Sarhen" };
            Color[] colors = { new Color(0.95f, 0.42f, 0.38f), new Color(0.45f, 0.62f, 1f), new Color(1f, 0.82f, 0.38f) };
            for (int i = 0; i < 3; i++)
            {
                Vector3 spot = new Vector3(-21.5f + i * 3.2f, 0f, 7.4f + i * 1.1f);
                Prop(world, "Estandarte", spot + new Vector3(0.4f, 0f, 1.5f), 35f, new Vector3(0.3f, 4f, 0.3f));
                Villager(world, people[i], spot, colors[i], names[i], "FALA:CASA" + (i + 1), open);
            }
            Lamp(world, new Vector3(-18.5f, 3f, 6.6f), new Color(1f, 0.70f, 0.40f), 11f, 1.9f);
            Models.Create("Ovo", world, new Vector3(-10.4f, 0f, 1.2f), 0f, 0.9f);
        }

        /// <summary>Metade do lado das regiões selvagens.</summary>
        const float FieldSize = 25f;

        /// <summary>Espalha peças pelo campo sem fechar o centro, as estradas nem umas às outras.</summary>
        static void Scatter(Transform world, System.Random dice, string[] models, int count, Vector3 size)
        {
            for (int i = 0; i < count; i++)
            {
                for (int attempt = 0; attempt < 12; attempt++)
                {
                    Vector3 spot = new Vector3(dice.Next(-215, 216) * 0.1f, 0f, dice.Next(-215, 216) * 0.1f);
                    if (spot.magnitude < 7.5f || Mathf.Abs(spot.x) > 18f && Mathf.Abs(spot.z) > 18f) continue;
                    if (Physics.CheckSphere(spot + Vector3.up * 1.2f, 2f)) continue;
                    Prop(world, models[i % models.Length], spot, dice.Next(360), size);
                    Physics.SyncTransforms(); // para a próxima checagem já enxergar esta peça
                    break;
                }
            }
        }

        /// <summary>Cerca o campo: peças altas no fundo, baixas do lado da câmera.</summary>
        static void Border(Transform world, System.Random dice, string[] tall, string[] low)
        {
            float half = HalfSize + 1.6f;
            int pieces = Mathf.CeilToInt(half * 2f / 3.7f) + 1;
            for (int i = 0; i < pieces; i++)
            {
                float along = -half + i * 3.7f;
                float out1 = half + dice.Next(0, 20) * 0.1f, out2 = half + dice.Next(0, 20) * 0.1f;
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

        /// <summary>Onde fica Odra, a mestra, em todas as cidades.</summary>
        public static readonly Vector3 MentorSpot = new Vector3(-3.4f, 0f, 1.4f);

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
