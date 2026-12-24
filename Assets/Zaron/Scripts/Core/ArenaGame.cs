using UnityEngine;

namespace Zaron
{
    /// <summary>
    /// Monta a arena de teste ao iniciar e controla as ondas de inimigos.
    /// A primeira onda tem um único inimigo.
    /// </summary>
    public class ArenaGame : MonoBehaviour
    {
        const int IgnoreRaycastLayer = 2;
        const float ArenaHalfSize = 18f;

        public int maxEnemies = 5;
        public float timeBetweenWaves = 2f;
        public float respawnDelay = 2.5f;

        public int Wave { get; private set; }
        public int Kills { get; private set; }

        PlayerController player;
        Health playerHealth;
        float nextWaveAt;
        float respawnAt;
        bool waveRunning;

        void Awake()
        {
            Application.targetFrameRate = 60;
            BuildWorld();

            GameInput input = gameObject.AddComponent<GameInput>();
            ThirdPersonCamera view = CreateCamera();
            CreatePlayer(input, view);

            GameObject hud = new GameObject("HUD");
            hud.AddComponent<Hud>().Setup(input, playerHealth, this);

            nextWaveAt = Time.time + 1.5f;
        }

        void Update()
        {
            if (playerHealth.IsDead)
            {
                if (Time.time >= respawnAt) Restart();
                return;
            }

            if (waveRunning && EnemyAI.Alive.Count == 0)
            {
                waveRunning = false;
                nextWaveAt = Time.time + timeBetweenWaves;
            }
            if (!waveRunning && Time.time >= nextWaveAt)
            {
                Wave++;
                waveRunning = true;
                int count = Mathf.Min(Wave, maxEnemies);
                for (int i = 0; i < count; i++) CreateEnemy(i, count);
            }
        }

        void Restart()
        {
            for (int i = EnemyAI.Alive.Count - 1; i >= 0; i--) Destroy(EnemyAI.Alive[i].gameObject);
            Wave = 0;
            Kills = 0;
            waveRunning = false;
            nextWaveAt = Time.time + 1.5f;
            player.Respawn(Vector3.zero);
        }

        void BuildWorld()
        {
            Transform world = new GameObject("Arena").transform;
            Color stone = new Color(0.16f, 0.15f, 0.18f);
            Color wall = new Color(0.10f, 0.09f, 0.12f);
            float size = ArenaHalfSize * 2f;

            Shapes.Create(PrimitiveType.Cube, "Chão", world, new Vector3(0f, -0.5f, 0f), new Vector3(size, 1f, size), stone, true);
            for (int i = 0; i < 4; i++)
            {
                Quaternion turn = Quaternion.Euler(0f, i * 90f, 0f);
                GameObject side = Shapes.Create(PrimitiveType.Cube, "Muro", world,
                    turn * new Vector3(0f, 2f, ArenaHalfSize), new Vector3(size, 4f, 1f), wall, true);
                side.transform.localRotation = turn;

                Vector3 corner = turn * new Vector3(9f, 0f, 9f);
                Shapes.Create(PrimitiveType.Cylinder, "Pilar", world, corner + Vector3.up * 2f, new Vector3(1.6f, 2f, 1.6f), wall, true);

                GameObject torch = new GameObject("Tocha");
                torch.transform.SetParent(world, false);
                torch.transform.localPosition = turn * new Vector3(0f, 3f, ArenaHalfSize - 2f);
                Light fire = torch.AddComponent<Light>();
                fire.type = LightType.Point;
                fire.color = new Color(1f, 0.45f, 0.15f);
                fire.range = 14f;
                fire.intensity = 2.5f;
            }

            GameObject moon = new GameObject("Lua");
            moon.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            Light moonLight = moon.AddComponent<Light>();
            moonLight.type = LightType.Directional;
            moonLight.color = new Color(0.60f, 0.68f, 0.90f);
            moonLight.intensity = 0.9f;
            moonLight.shadows = LightShadows.Hard;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.22f, 0.20f, 0.28f);
        }

        ThirdPersonCamera CreateCamera()
        {
            GameObject item = new GameObject("Câmera");
            item.tag = "MainCamera";
            Camera lens = item.AddComponent<Camera>();
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = new Color(0.03f, 0.02f, 0.05f);
            lens.fieldOfView = 55f;
            item.AddComponent<AudioListener>();
            return item.AddComponent<ThirdPersonCamera>();
        }

        void CreatePlayer(GameInput input, ThirdPersonCamera view)
        {
            GameObject root = CreateCharacter("Jogador", Vector3.zero, 100);
            Shapes.Create(PrimitiveType.Capsule, "Corpo", root.transform, Vector3.up, new Vector3(0.8f, 1f, 0.8f), new Color(0.35f, 0.42f, 0.55f), false);
            Shapes.Create(PrimitiveType.Cube, "Rosto", root.transform, new Vector3(0f, 1.55f, 0.32f), new Vector3(0.4f, 0.15f, 0.2f), new Color(0.9f, 0.75f, 0.35f), false);

            Transform weapon = new GameObject("Arma").transform;
            weapon.SetParent(root.transform, false);
            weapon.localPosition = Vector3.up;
            Shapes.Create(PrimitiveType.Cube, "Lâmina", weapon, new Vector3(0.5f, 0f, 0.9f), new Vector3(0.1f, 0.18f, 1.4f), new Color(0.75f, 0.78f, 0.85f), false);

            playerHealth = root.GetComponent<Health>();
            playerHealth.Died += OnPlayerDied;
            player = root.AddComponent<PlayerController>();
            player.Setup(input, view, weapon);
            view.Setup(root.transform, input);
        }

        void CreateEnemy(int index, int count)
        {
            float angle = (360f / count * index + Random.Range(-20f, 20f)) * Mathf.Deg2Rad;
            Vector3 position = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * 13.5f;

            GameObject root = CreateCharacter("Caído", position, 75);
            GameObject skin = Shapes.Create(PrimitiveType.Capsule, "Corpo", root.transform, Vector3.up, new Vector3(0.9f, 1f, 0.9f), Color.red, false);
            Shapes.Create(PrimitiveType.Cube, "Olhos", root.transform, new Vector3(0f, 1.55f, 0.38f), new Vector3(0.45f, 0.1f, 0.15f), new Color(1f, 0.8f, 0.1f), false);

            Transform bar = new GameObject("Barra de vida").transform;
            bar.SetParent(root.transform, false);
            bar.localPosition = Vector3.up * 2.5f;
            bar.localScale = new Vector3(1.2f, 0.14f, 0.05f);
            Shapes.Create(PrimitiveType.Cube, "Fundo", bar, Vector3.zero, Vector3.one, Color.black, false);
            GameObject fill = Shapes.Create(PrimitiveType.Cube, "Vida", bar, new Vector3(0f, 0f, -0.1f), Vector3.one, new Color(0.8f, 0.1f, 0.1f), false);

            root.GetComponent<Health>().Died += OnEnemyDied;
            root.AddComponent<EnemyAI>().Setup(playerHealth, skin.GetComponent<Renderer>(), bar, fill.transform);
        }

        static GameObject CreateCharacter(string name, Vector3 position, int maxHealth)
        {
            GameObject root = new GameObject(name);
            root.layer = IgnoreRaycastLayer;
            root.transform.position = position;
            CharacterController body = root.AddComponent<CharacterController>();
            body.height = 2f;
            body.radius = 0.4f;
            body.center = Vector3.up;
            root.AddComponent<Health>().Setup(maxHealth);
            return root;
        }

        void OnEnemyDied()
        {
            Kills++;
        }

        void OnPlayerDied()
        {
            respawnAt = Time.time + respawnDelay;
        }
    }
}
