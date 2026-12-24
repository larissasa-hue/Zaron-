using UnityEngine;

namespace Zaron
{
    /// <summary>
    /// Monta a cena de teste ao iniciar, controla as hordas e distribui o loot.
    /// A cada cinco ondas aparece um chefe.
    /// </summary>
    public class ArenaGame : MonoBehaviour
    {
        const int IgnoreRaycastLayer = 2;
        const int BossEvery = 5;

        public float timeBetweenWaves = 3f;
        public float respawnDelay = 3f;

        public int Wave { get; private set; }
        public int Kills { get; private set; }
        public EnemyAI Boss { get; private set; }

        PlayerController player;
        PlayerStats stats;
        IsoCamera view;
        Hud hud;
        float nextWaveAt;
        float respawnAt;
        bool waveRunning;

        void Awake()
        {
            Application.targetFrameRate = 60;
            RuinedCathedral.Build();

            GameInput input = gameObject.AddComponent<GameInput>();
            view = CreateCamera();
            Effects.Create(view.Lens);
            CreatePlayer(input);
            hud = new GameObject("HUD").AddComponent<Hud>();
            hud.Setup(input, stats, this, view.Lens);
            stats.Setup(hud);

            nextWaveAt = Time.time + 2f;
        }

        void Update()
        {
            if (stats.IsDead)
            {
                if (Time.time >= respawnAt) Restart();
                return;
            }

            if (waveRunning && EnemyAI.Alive.Count == 0)
            {
                waveRunning = false;
                nextWaveAt = Time.time + timeBetweenWaves;
            }
            if (!waveRunning && Time.time >= nextWaveAt) StartWave();
        }

        void StartWave()
        {
            Wave++;
            waveRunning = true;
            bool bossWave = Wave % BossEvery == 0;

            int hollows = bossWave ? 5 : Mathf.Min(4 + Wave, 14);
            int penitents = bossWave ? 0 : Mathf.Min(Wave / 2, 3);
            int total = hollows + penitents;
            for (int i = 0; i < total; i++)
            {
                Spawn(i < penitents ? EnemyKind.Penitent : EnemyKind.Hollow, 360f / total * i);
            }
            if (bossWave)
            {
                Boss = Spawn(EnemyKind.Vharok, 0f);
                view.Shake(0.6f);
                hud.Announce(EnemyKind.Vharok.Name, new Color(0.65f, 0.85f, 1f));
            }
            else hud.Announce("HORDA " + Wave, new Color(0.85f, 0.2f, 0.15f));
        }

        /// <summary>O jogador volta mantendo nível e itens, e refaz a horda em que caiu.</summary>
        void Restart()
        {
            for (int i = EnemyAI.Alive.Count - 1; i >= 0; i--) Destroy(EnemyAI.Alive[i].gameObject);
            Boss = null;
            Wave = Mathf.Max(0, Wave - 1);
            waveRunning = false;
            nextWaveAt = Time.time + 2f;
            player.Respawn(Vector3.zero);
        }

        IsoCamera CreateCamera()
        {
            GameObject item = new GameObject("Câmera");
            item.tag = "MainCamera";
            Camera lens = item.AddComponent<Camera>();
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = new Color(0.012f, 0.010f, 0.018f);
            lens.fieldOfView = 35f;
            item.AddComponent<AudioListener>();
            return item.AddComponent<IsoCamera>();
        }

        void CreatePlayer(GameInput input)
        {
            GameObject root = CreateBody("Jogador", Vector3.zero, 1f);
            Rig rig = Models.CreateRig("Heroi", root.transform, RigStyle.Hero);
            CreateLantern(view.transform);

            stats = root.AddComponent<PlayerStats>();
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
            float limit = RuinedCathedral.HalfSize - 3f;
            Vector3 position = player.transform.position + offset;
            position.x = Mathf.Clamp(position.x, -limit, limit);
            position.z = Mathf.Clamp(position.z, -limit, limit - 2f);
            position.y = 0f;

            float growth = Wave - 1;
            GameObject root = CreateBody(kind.Name, position, kind.Scale);
            Rig rig = Models.CreateRig(kind.Model, root.transform, kind.Style);
            Effects.Dust(position, 0.8f * kind.Scale, 7);
            root.AddComponent<Health>().Setup(Mathf.RoundToInt(kind.Health * (1f + 0.30f * growth)));

            EnemyAI enemy = root.AddComponent<EnemyAI>();
            enemy.Setup(kind, Mathf.RoundToInt(kind.Damage * (1f + 0.20f * growth)), stats.Health, rig);
            enemy.Hit += OnEnemyHit;
            enemy.Killed += OnEnemyKilled;
            enemy.Slammed += OnSlam;
            return enemy;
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
            stats.AddXp(Mathf.RoundToInt(kind.Xp * (1f + 0.12f * (Wave - 1))));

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
                Boss = null;
                view.Shake(0.9f);
                hud.Announce("O SINO SE CALOU", new Color(1f, 0.8f, 0.35f));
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
