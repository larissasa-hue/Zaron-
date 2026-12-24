using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Zaron
{
    /// <summary>
    /// Conduz o jogo: escolha do personagem, viagem entre lugares, hordas, chefes, coleta e recompensas.
    /// A cada cinco hordas de uma região aparece o chefe dela.
    /// </summary>
    public class ArenaGame : MonoBehaviour
    {
        const int IgnoreRaycastLayer = 2;
        const int BossEvery = 5;

        public float timeBetweenWaves = 4f;
        public float respawnDelay = 3f;

        public Region Region { get; private set; }
        public int Wave { get { return waves[(int)Region.Id]; } private set { waves[(int)Region.Id] = value; } }
        public int Kills { get; private set; }
        public EnemyAI Boss { get; private set; }
        public QuestLog Quests { get; private set; }
        /// <summary>Comerciantes da cidade atual.</summary>
        public Shop[] Shops { get; private set; }

        readonly int[] waves = new int[5];
        readonly bool[] bossDown = new bool[3];
        readonly List<LootDrop> herbs = new List<LootDrop>();
        readonly List<LootDrop> shards = new List<LootDrop>();

        GameInput input;
        PlayerController player;
        PlayerStats stats;
        IsoCamera view;
        Hud hud;
        Journal journal;
        Chest chest;
        float nextWaveAt;
        float respawnAt;
        bool waveRunning;

        void Awake()
        {
            Application.targetFrameRate = 60;
            Time.timeScale = 1f;
            Ui.Modal = null;
            input = gameObject.AddComponent<GameInput>();
            view = CreateCamera();
            Effects.Create(view.Lens);
            Region = Region.All[0];
            Places.Build(Region, OpenMenu);
            new GameObject("Escolha").AddComponent<HeroSelect>().Setup(view, Begin);
        }

        void Begin(HeroClass hero, bool female)
        {
            CreatePlayer(hero, female);
            hud = new GameObject("HUD").AddComponent<Hud>();
            stats.Connect(hud);
            Quests = new QuestLog(stats, hud);
            OpenShops();
            hud.Setup(input, stats, this, view.Lens);
            journal = new GameObject("Diário").AddComponent<Journal>();
            journal.Setup(stats, this);
            hud.Announce(Region.Name.ToUpper(), Ui.Gold);
        }

        void Update()
        {
            if (player == null) return;
            if (input.MenuPressed)
            {
                if (journal.IsOpen) journal.Close();
                else OpenMenu("MISSÕES");
            }
            if (input.BagPressed && !journal.IsOpen) OpenMenu("MOCHILA");
            if (input.UsePressed && !journal.IsOpen) hud.UseNear();

            if (stats.IsDead)
            {
                if (Time.time >= respawnAt) Restart();
                return;
            }
            if (Region.City) return;

            if (waveRunning && EnemyAI.Alive.Count == 0)
            {
                waveRunning = false;
                // Depois de um chefe há tempo para recolher tudo e viajar.
                nextWaveAt = Time.time + (Wave % BossEvery == 0 ? 14f : timeBetweenWaves);
                Quests.Report(Goal.Wave, Wave);
            }
            if (!waveRunning && Time.time >= nextWaveAt) StartWave();
        }

        public void OpenMenu(string tab)
        {
            if (!stats.IsDead) journal.Open(tab);
        }

        public void ChooseAgain()
        {
            Time.timeScale = 1f;
            Ui.Modal = null;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public bool IsOpen(Region region)
        {
            return region.LockedBy < 0 || bossDown[region.LockedBy];
        }

        /// <summary>Teletransporte: troca o cenário e leva o jogador para a entrada do lugar.</summary>
        public void Travel(Region destination)
        {
            ClearEnemies();
            // Quem sai no meio de uma horda a encontra inteira na volta.
            if (waveRunning) Wave = Mathf.Max(0, Wave - 1);
            waveRunning = false;
            herbs.Clear();
            shards.Clear();
            chest = null;
            Effects.Burst(player.transform.position + Vector3.up, Element.Ice, 2.5f);

            Region = destination;
            Places.Build(destination, OpenMenu);
            player.Teleport(Arrival, 45f);
            view.Setup(player.transform);
            Effects.Pillar(Arrival, Element.Ice, 1.4f);
            Effects.Burst(Arrival + Vector3.up, Element.Ice, 3f);
            hud.Announce(destination.Name.ToUpper(), Ui.Gold);
            nextWaveAt = Time.time + 3.5f;
            if (destination.City) OpenShops();
            else Grow();
            Quests.Report(Goal.Travel, 1);
        }

        void OpenShops()
        {
            Shops = Shop.ForCity(Region.Id);
            foreach (Shop shop in Shops) shop.Restock(stats.Level, Region.Id == RegionId.Nevhara);
        }

        Vector3 Arrival { get { return Region.City ? new Vector3(-5.2f, 0f, 5.4f) : new Vector3(0f, 0f, -3f); } }

        void ClearEnemies()
        {
            foreach (EnemyAI enemy in EnemyAI.Snapshot())
            {
                enemy.gameObject.SetActive(false);
                Destroy(enemy.gameObject);
            }
            Boss = null;
        }

        void StartWave()
        {
            Wave++;
            waveRunning = true;
            Grow();
            bool bossWave = Wave % BossEvery == 0;

            int small = bossWave ? 5 : Mathf.Min(4 + Wave, 14);
            int large = bossWave ? 0 : Mathf.Min((Wave + Region.Danger / 2) / 2, 3);
            int total = small + large;
            for (int i = 0; i < total; i++) Spawn(i < large ? Region.Large : Region.Small, 360f / total * i);
            if (bossWave)
            {
                Boss = Spawn(Region.Boss, 0f);
                view.Shake(0.6f);
                hud.Announce(Region.Boss.Name, new Color(0.65f, 0.85f, 1f));
            }
            else hud.Announce("HORDA " + Wave, new Color(0.85f, 0.2f, 0.15f));
        }

        /// <summary>Faz nascer flores, estilhaços e baús pelo cenário.</summary>
        void Grow()
        {
            herbs.RemoveAll(IsTaken);
            shards.RemoveAll(IsTaken);
            for (int i = 0; i < 2 && herbs.Count < 5; i++) herbs.Add(LootDrop.PlaceHerb(FreeSpot(), stats));
            if (shards.Count < 3) shards.Add(LootDrop.DropShard(FreeSpot(), stats, true));
            if (chest == null && Wave % 2 == 0) chest = Chest.Place(FreeSpot(), stats);
        }

        static bool IsTaken(LootDrop drop) { return drop == null; }

        static Vector3 FreeSpot()
        {
            Vector3 spot = Vector3.zero;
            float limit = Places.HalfSize - 3.5f;
            for (int i = 0; i < 12; i++)
            {
                spot = new Vector3(Random.Range(-limit, limit), 0f, Random.Range(-limit, limit));
                if (!Physics.CheckSphere(spot + Vector3.up * 1.2f, 1f)) break;
            }
            return spot;
        }

        /// <summary>O jogador volta mantendo tudo que evoluiu, e refaz a horda em que caiu.</summary>
        void Restart()
        {
            ClearEnemies();
            if (!Region.City) Wave = Mathf.Max(0, Wave - 1);
            waveRunning = false;
            nextWaveAt = Time.time + 2f;
            player.Respawn(Arrival);
        }

        IsoCamera CreateCamera()
        {
            GameObject item = new GameObject("Câmera");
            item.tag = "MainCamera";
            Camera lens = item.AddComponent<Camera>();
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = new Color(0.012f, 0.010f, 0.018f);
            lens.fieldOfView = 35f;
            lens.allowHDR = true;
            item.AddComponent<AudioListener>();
            item.AddComponent<FilmLook>();
            return item.AddComponent<IsoCamera>();
        }

        void CreatePlayer(HeroClass hero, bool female)
        {
            GameObject root = CreateBody("Jogador", new Vector3(-1.6f, 0f, -1.2f), 1f);
            root.transform.rotation = Quaternion.Euler(0f, 225f, 0f);
            Rig rig = Models.CreateRig(female ? hero.FemaleModel : hero.Model, root.transform, hero.Style);
            CreateLantern(view.transform);

            stats = root.AddComponent<PlayerStats>();
            stats.Setup(hero, female);
            stats.Health.Died += OnPlayerDied;
            stats.Health.Damaged += OnPlayerDamaged;
            player = root.AddComponent<PlayerController>();
            player.Setup(input, view, rig);
            view.Setup(root.transform);
        }

        /// <summary>
        /// Raio de visão na escuridão. Fica entre a câmera e o jogador,
        /// para iluminar o lado dos personagens que aparece na tela.
        /// </summary>
        static void CreateLantern(Transform camera)
        {
            GameObject lamp = new GameObject("Lanterna");
            lamp.transform.SetParent(camera, false);
            lamp.transform.localPosition = new Vector3(1.2f, 1.4f, 12f);
            Light light = lamp.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.80f, 0.58f);
            light.range = 13f;
            light.intensity = 2.75f;
            light.shadows = Application.isMobilePlatform ? LightShadows.None : LightShadows.Soft;
            light.renderMode = LightRenderMode.ForcePixel;
        }

        EnemyAI Spawn(EnemyKind kind, float angle)
        {
            // Sai do chão em volta do jogador, sem passar das paredes.
            Vector3 offset = Quaternion.Euler(0f, angle + Random.Range(-15f, 15f), 0f) * Vector3.forward * Random.Range(8f, 11f);
            float limit = Places.HalfSize - 3f;
            Vector3 position = player.transform.position + offset;
            position.x = Mathf.Clamp(position.x, -limit, limit);
            position.z = Mathf.Clamp(position.z, -limit, limit - 2f);
            position.y = 0f;

            float growth = Region.Danger + Mathf.Max(0, Wave - 1);
            GameObject root = CreateBody(kind.Name, position, kind.Scale);
            Rig rig = Models.CreateRig(kind.Model, root.transform, kind.Style);
            Effects.Dust(position, 0.8f * kind.Scale, 7);
            root.AddComponent<Health>().Setup(Mathf.RoundToInt(kind.Health * (1f + 0.34f * growth)));

            EnemyAI enemy = root.AddComponent<EnemyAI>();
            int power = Mathf.RoundToInt(kind.Damage * (1f + 0.22f * growth));
            enemy.Setup(kind, power, stats.Health, rig);
            if (kind.Boss) root.AddComponent<BossBrain>().Setup(enemy, stats, power, CallHelp);
            enemy.Hit += OnEnemyHit;
            enemy.Killed += OnEnemyKilled;
            enemy.Slammed += OnSlam;
            return enemy;
        }

        /// <summary>Reforço chamado por um chefe.</summary>
        void CallHelp(Vector3 around)
        {
            Spawn(Region.Small, Random.Range(0f, 360f));
        }

        static GameObject CreateBody(string name, Vector3 position, float scale)
        {
            GameObject root = new GameObject(name);
            root.layer = IgnoreRaycastLayer;
            root.transform.position = position;
            root.transform.localScale = Vector3.one * scale;
            CharacterController body = root.AddComponent<CharacterController>();
            body.height = 2f;
            body.radius = 0.4f;
            body.center = Vector3.up;
            return root;
        }

        void OnEnemyHit(EnemyAI enemy, int amount, bool critical)
        {
            Vector3 position = enemy.transform.position + Vector3.up * (2f * enemy.Kind.Scale);
            if (critical) hud.Float(amount + "!", position, new Color(1f, 0.75f, 0.2f), 58);
            else hud.Float(amount.ToString(), position, new Color(0.95f, 0.92f, 0.88f), 36);
        }

        void OnEnemyKilled(EnemyAI enemy)
        {
            Kills++;
            EnemyKind kind = enemy.Kind;
            stats.AddXp(Mathf.RoundToInt(kind.Xp * (1f + 0.12f * (Region.Danger + Wave - 1))));

            Vector3 position = enemy.transform.position;
            if (Random.value < 0.6f || kind.SlamRadius > 0f) LootDrop.DropGold(position + Scatter(), Random.Range(3, 8) + kind.Xp / 4 + Wave, stats);
            if (Random.value < (kind.SlamRadius > 0f ? 0.35f : 0.08f)) LootDrop.DropPotion(position + Scatter(), stats);
            int items = kind.Boss ? 4 : 1;
            for (int i = 0; i < items; i++)
            {
                if (Random.value < kind.ItemChance) LootDrop.DropItem(position + Scatter(), Item.Roll(stats.Level, kind.Luck), stats);
            }

            if (kind.Boss)
            {
                for (int i = 0; i < 4; i++) LootDrop.DropMaterial(position + Scatter(), (MaterialKind)i, 2, stats);
            }
            else if (kind.SlamRadius > 0f || Random.value < 0.34f)
            {
                // Os pequenos dão osso e couro; os grandes, ferro e essência.
                bool large = kind.SlamRadius > 0f;
                bool rare = Random.value < 0.35f;
                MaterialKind drop = large ? (rare ? MaterialKind.Essence : MaterialKind.Iron) : Random.value < 0.18f ? MaterialKind.Iron : Random.value < 0.5f ? MaterialKind.Leather : MaterialKind.Bone;
                LootDrop.DropMaterial(position + Scatter(), drop, large && !rare ? 2 : 1, stats);
            }

            float shardChance = kind.Boss ? 1f : kind.SlamRadius > 0f ? 0.5f : 0.05f;
            for (int i = 0; i < (kind.Boss ? 4 : 1); i++)
            {
                if (Random.value < shardChance) LootDrop.DropShard(position + Scatter(), stats, false);
            }
            Quests.Report(kind.SlamRadius > 0f ? Goal.Penitent : Goal.Hollow, kind.Boss ? 0 : 1);

            if (kind.Boss)
            {
                Boss = null;
                bool first = !bossDown[kind.Index];
                bossDown[kind.Index] = true;
                stats.AddTrophy(kind.Index, 2);
                if (first && kind.Index < 2) hud.Loot(kind.Index == 0 ? "Caminhos abertos no mapa: Brejo de Lamúria e Nevhara" : "Caminho aberto no mapa: Garganta de Karduun", Ui.Gold);
                Quests.Report(kind.Index == 0 ? Goal.Boss : kind.Index == 1 ? Goal.Ysmera : Goal.Karduun, 1);
                view.Shake(0.9f);
                hud.Announce(kind.DeathText, new Color(1f, 0.8f, 0.35f));
            }
        }

        static Vector3 Scatter()
        {
            return new Vector3(Random.Range(-1.3f, 1.3f), 0f, Random.Range(-1.3f, 1.3f));
        }

        void OnSlam()
        {
            view.Shake(0.35f);
        }

        void OnPlayerDamaged(int amount)
        {
            view.Shake(0.3f);
            hud.HurtFlash();
            hud.Float("-" + amount, player.transform.position + Vector3.up * 2.2f, new Color(1f, 0.2f, 0.15f), 40);
        }

        void OnPlayerDied()
        {
            respawnAt = Time.time + respawnDelay;
        }
    }
}
