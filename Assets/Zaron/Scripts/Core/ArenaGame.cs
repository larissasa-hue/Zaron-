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
        const float SaveEvery = 20f;

        public float timeBetweenWaves = 4f;
        public float respawnDelay = 3f;

        public Region Region { get; private set; }
        public int Wave { get { return waves[(int)Region.Id]; } private set { waves[(int)Region.Id] = value; } }
        public int Kills { get; private set; }
        public EnemyAI Boss { get; private set; }
        public QuestLog Quests { get; private set; }
        /// <summary>Comerciantes da cidade atual.</summary>
        public Shop[] Shops { get; private set; }
        public PlayerStats Stats { get { return stats; } }

        readonly int[] waves = new int[Region.All.Length];
        readonly bool[] bossDown = new bool[EnemyKind.Bosses.Length];
        readonly bool[] bossMet = new bool[EnemyKind.Bosses.Length];
        readonly List<LootDrop> herbs = new List<LootDrop>();
        readonly List<LootDrop> shards = new List<LootDrop>();

        GameInput input;
        PlayerController player;
        PlayerStats stats;
        IsoCamera view;
        Hud hud;
        Journal journal;
        TalkBox talk;
        Region lastCity;
        float fateAt = -1f;
        /// <summary>O dragão foi vencido e ainda espera a escolha do jogador.</summary>
        bool fatePending;
        float nextSave;
        float gossipAt;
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
            Sound.Create(view.transform);
            Barks.Reset();
            Places.TameDragon = false;
            Region = lastCity = Region.All[0];
            PlayPlace();
            Places.Build(Region, OpenMenu);
            new GameObject("Escolha").AddComponent<HeroSelect>().Setup(view, Begin);
        }

        void Begin(HeroClass hero, bool female, SaveData saved)
        {
            if (saved == null) SaveGame.Erase(hero.Id);
            else LoadWorld(saved);
            CreatePlayer(hero, female);
            if (saved != null)
            {
                stats.Load(saved);
                player.Teleport(Arrival, 45f);
                view.Setup(player.transform);
            }
            hud = new GameObject("HUD").AddComponent<Hud>();
            stats.Connect(hud);
            Quests = new QuestLog(stats, hud);
            if (saved != null) Quests.Load(saved);
            OpenShops();
            hud.Setup(input, stats, this, view.Lens);
            journal = new GameObject("Diário").AddComponent<Journal>();
            journal.Setup(stats, this);
            talk = new GameObject("Conversas").AddComponent<TalkBox>();
            talk.Setup();
            Barks.Screen = hud;
            hud.Announce(Region.Name.ToUpper(), Ui.Gold);
            Save();
        }

        // ---------- jogo salvo ----------

        /// <summary>Refaz o mundo como estava. O jogador sempre volta na última cidade.</summary>
        void LoadWorld(SaveData data)
        {
            SaveData.Copy(data.Waves, waves);
            SaveData.Copy(data.BossDown, bossDown);
            SaveData.Copy(data.BossMet, bossMet);
            Kills = data.Kills;
            fatePending = data.FatePending;
            Places.TameDragon = data.TameDragon;
            Region city = Region.All[Mathf.Clamp(data.City, 0, Region.All.Length - 1)];
            Region = lastCity = city.City ? city : Region.All[0];
            Places.Build(Region, OpenMenu);
            PlayPlace();
        }

        /// <summary>Salva sozinho de tempos em tempos, em cada viagem e ao sair. Devolve false se falhar.</summary>
        public bool Save()
        {
            if (player == null || Quests == null) return false;
            nextSave = Time.unscaledTime + SaveEvery;
            SaveData data = new SaveData();
            stats.Save(data);
            Quests.Save(data);
            data.City = (int)lastCity.Id;
            data.Kills = Kills;
            data.Waves = (int[])waves.Clone();
            // Horda pela metade não conta: na volta ela começa inteira.
            if (waveRunning) data.Waves[(int)Region.Id] = Mathf.Max(0, Wave - 1);
            data.BossDown = (bool[])bossDown.Clone();
            data.BossMet = (bool[])bossMet.Clone();
            data.TameDragon = Places.TameDragon;
            data.FatePending = fatePending;
            return SaveGame.Write(data);
        }

        public void SaveNow()
        {
            if (Save()) hud.Loot("Jogo salvo.", Ui.Gold);
            else stats.Warn("Não foi possível salvar. Verifique o espaço livre do aparelho.");
        }

        void OnApplicationQuit() { Save(); }

        // No celular, o sistema pode fechar o jogo sem avisar depois de ele ir para o fundo.
        void OnApplicationPause(bool paused)
        {
            if (paused) Save();
        }

        void Update()
        {
            if (player == null) return;
            if (Time.unscaledTime >= nextSave) Save();
            if (talk.IsOpen) return;
            if (input.MenuPressed)
            {
                if (journal.IsOpen) journal.Close();
                else OpenMenu("MISSÕES");
            }
            if (input.BagPressed && !journal.IsOpen) OpenMenu("MOCHILA");
            if (input.CodexPressed && !journal.IsOpen) OpenMenu("CÓDICE");
            if (input.MysticPressed && !journal.IsOpen) UseMystic();
            if (input.UsePressed && !journal.IsOpen) hud.UseNear();

            if (stats.IsDead)
            {
                if (Time.time >= respawnAt) Restart();
                return;
            }
            if (Region.City)
            {
                Gossip();
                return;
            }
            if (fateAt > 0f && Time.time >= fateAt)
            {
                fateAt = -1f;
                talk.Open(Dialogues.DragonFate(this));
                return;
            }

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
            if (stats.IsDead) return;
            if (tab.StartsWith("ESTRADA:")) Walk(Region.All[int.Parse(tab.Substring(8))]);
            else if (tab.StartsWith("FALA:")) Speak(tab.Substring(5));
            else journal.Open(tab);
        }

        void Speak(string who)
        {
            Talk line;
            if (who == "CRONISTA") line = Dialogues.Chronicler(this);
            else if (who == "BARDO") line = Dialogues.Bard(this);
            else if (who == "CARAVANA") line = Dialogues.Caravan(this);
            else if (who == "DRAGÃO") line = Dialogues.Mount(this);
            else if (who.StartsWith("CASA")) line = Dialogues.Noble(int.Parse(who.Substring(4)), this);
            else line = Dialogues.Merchant(int.Parse(who), this);
            talk.Open(line);
        }

        /// <summary>De tempos em tempos, dois passantes perto do jogador conversam.</summary>
        void Gossip()
        {
            if (Time.time < gossipAt) return;
            gossipAt = Time.time + Random.Range(9f, 15f);
            Walker first = Walker.Near(player.transform.position, null), second = first == null ? null : Walker.Near(player.transform.position, first);
            if (second != null) first.Chat(second, hud);
        }

        void PlayPlace()
        {
            Sound.Music(Region.Music);
            Sound.Ambience(Region.Ambience);
        }

        public bool IsDown(EnemyKind boss) { return bossDown[boss.Index]; }

        /// <summary>Viagem a pé: chega ao lado da placa do outro lado da estrada.</summary>
        void Walk(Region destination)
        {
            if (!IsOpen(destination))
            {
                stats.Warn("Caminho fechado. Derrote " + EnemyKind.Bosses[destination.LockedBy].Title + " para passar.");
                return;
            }
            Region origin = Region;
            Travel(destination);
            player.Teleport(Places.ArrivalFrom(destination, origin), 45f);
            view.Setup(player.transform);
        }

        public Recipe FareTo(Region destination)
        {
            return new Recipe("", 12 + 8 * destination.Danger + (destination.City ? 0 : 6), 0, 0, -1, 0);
        }

        /// <summary>Caravana: custa ouro e sempre acontece alguma coisa no caminho.</summary>
        public void RideTo(Region destination)
        {
            if (!IsOpen(destination) || !stats.TryPay(FareTo(destination))) return;
            Travel(destination);
            Sound.Play("carroca");
            talk.Open(Dialogues.Road(this));
        }

        /// <summary>Nas costas do dragão: de graça, e chega com força extra.</summary>
        public void FlyTo(Region destination)
        {
            Travel(destination);
            Sound.Play("bater_asas");
            Sound.Play("dragao", 0.6f);
            stats.Embolden(60f);
            stats.Heal(1f);
        }

        public void SpareDragon()
        {
            Places.TameDragon = true;
            fatePending = false;
            Save();
            Sound.Play("dragao");
            hud.Loot("Vhalgaroth agora espera por você nas cidades. Fale com ele para voar.", new Color(0.45f, 0.85f, 1f));
        }

        public void FinishDragon()
        {
            fatePending = false;
            Sound.Play("dragao_choro");
            stats.AddMaterial(MaterialKind.Tear, 3);
            stats.TakeItem(Item.Legend(stats.Level + 2));
            Save();
        }

        /// <summary>Usa o objeto místico do atalho. Só gasta se fizer efeito.</summary>
        public void UseMystic()
        {
            MysticKind kind = stats.Quick;
            if (stats.IsDead || stats.Mystics[(int)kind] <= 0) return;
            Vector3 center = player.transform.position;
            switch (kind)
            {
                case MysticKind.Ember:
                    EnemyAI target = EnemyAI.Nearest(center, 14f);
                    if (target == null) { stats.Warn("Nenhum inimigo por perto."); return; }
                    FallingSpell.Cast(player, target.transform.position, Element.Fire, 4.2f, 4.5f, 0.3f);
                    break;
                case MysticKind.Bell:
                    if (EnemyAI.Nearest(center, 12f) == null) { stats.Warn("Nenhum inimigo por perto."); return; }
                    Sound.Play("sino", 0.8f);
                    Sound.Play("gelo");
                    Effects.Burst(center + Vector3.up, Element.Ice, 9f);
                    foreach (EnemyAI enemy in EnemyAI.Snapshot())
                    {
                        if ((enemy.transform.position - center).magnitude <= 12f) enemy.Chill(4f);
                    }
                    break;
                case MysticKind.Lantern:
                    if (EnemyAI.Alive.Count == 0) { stats.Warn("Os mortos não acham nenhum alvo."); return; }
                    player.ReleaseGhosts(8);
                    break;
                case MysticKind.Stone:
                    if (Region.City) { stats.Warn("Você já está em uma cidade."); return; }
                    Travel(lastCity);
                    break;
                case MysticKind.Horn:
                    if (Region.City || Boss != null) { stats.Warn(Region.City ? "Aqui não há chefe para chamar." : "Ele já está aqui."); return; }
                    ClearEnemies();
                    Wave = (waveRunning ? Wave - 1 : Wave) / BossEvery * BossEvery + BossEvery - 1;
                    waveRunning = false;
                    nextWaveAt = Time.time + 1.2f;
                    Sound.Play("chefe", 0.7f);
                    break;
                default:
                    if (stats.LuckFactor > 1f) { stats.Warn("Já há uma vela acesa."); return; }
                    stats.LightCandle();
                    Effects.Pillar(center, Element.Holy, 0.8f);
                    Sound.Play("luz");
                    break;
            }
            stats.SpendMystic(kind);
        }

        public void ChooseAgain()
        {
            Save();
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
            if (destination.City) lastCity = destination;
            // Quem saiu do Ninho antes de decidir encontra o dragão esperando na volta.
            fateAt = fatePending && destination.Id == RegionId.Nest ? Time.time + 1.5f : -1f;
            Chest.Tears = destination.Id == RegionId.Nest;
            Sound.Play("portal", 0.8f);
            PlayPlace();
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
            if (destination.Id == RegionId.Azhkar) Quests.Report(Goal.Azhkar, 1);
            Save();
        }

        void OpenShops()
        {
            Shops = Shop.ForCity(Region.Id);
            foreach (Shop shop in Shops) shop.Restock(stats.Level, Region.Id == RegionId.Nevhara ? 1 : Region.Id == RegionId.Azhkar ? 2 : 0);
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
            Sound.Music(Region.Music);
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
                Sound.Music("musica_chefe");
                if (!bossMet[Region.Boss.Index])
                {
                    bossMet[Region.Boss.Index] = true;
                    talk.Open(Dialogues.Boss(Region.Boss, this));
                }
            }
            else Sound.Play("sino", 0.35f);
            if (!bossWave) hud.Announce("HORDA " + Wave, new Color(0.85f, 0.2f, 0.15f));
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
            int slain;
            stats.Slain.TryGetValue(kind.Name, out slain);
            stats.Slain[kind.Name] = slain + 1;
            stats.AddXp(Mathf.RoundToInt(kind.Xp * (1f + 0.12f * (Region.Danger + Wave - 1))));

            Vector3 position = enemy.transform.position;
            if (Random.value < 0.6f || kind.SlamRadius > 0f) LootDrop.DropGold(position + Scatter(), Random.Range(3, 8) + kind.Xp / 4 + Wave, stats);
            if (Random.value < (kind.SlamRadius > 0f ? 0.35f : 0.08f)) LootDrop.DropPotion(position + Scatter(), stats);
            int items = kind.Boss ? 4 : 1;
            for (int i = 0; i < items; i++)
            {
                if (Random.value < kind.ItemChance) LootDrop.DropItem(position + Scatter(), Item.Roll(stats.Level, kind.Luck * stats.LuckFactor), stats);
            }

            if (kind.Boss)
            {
                for (int i = 0; i < 4; i++) LootDrop.DropMaterial(position + Scatter(), (MaterialKind)i, 2, stats);
                if (kind == EnemyKind.Vhalgaroth) for (int i = 0; i < 2; i++) LootDrop.DropMaterial(position + Scatter(), MaterialKind.Tear, 1, stats);
            }
            else if (kind.SlamRadius > 0f || Random.value < 0.34f)
            {
                // Os pequenos dão osso e couro; os grandes, ferro e essência.
                bool large = kind.SlamRadius > 0f;
                bool rare = Random.value < 0.35f;
                MaterialKind drop = large ? (rare ? MaterialKind.Essence : MaterialKind.Iron) : Random.value < 0.18f ? MaterialKind.Iron : Random.value < 0.5f ? MaterialKind.Leather : MaterialKind.Bone;
                LootDrop.DropMaterial(position + Scatter(), drop, large && !rare ? 2 : 1, stats);
            }

            if (kind == EnemyKind.Brood && Random.value < 0.10f * stats.LuckFactor) LootDrop.DropMaterial(position + Scatter(), MaterialKind.Tear, 1, stats);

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
                if (first)
                {
                    string opened = "";
                    foreach (Region region in Region.All) if (region.LockedBy == kind.Index) opened += (opened == "" ? "" : ", ") + region.Name;
                    if (opened != "") hud.Loot("Caminhos abertos no mapa: " + opened, Ui.Gold);
                    if (kind == EnemyKind.Vhalgaroth)
                    {
                        fatePending = true;
                        fateAt = Time.time + 2.5f;
                    }
                }
                Goal[] goals = { Goal.Boss, Goal.Ysmera, Goal.Karduun, Goal.Bramorn, Goal.Nehrez, Goal.Vhalgaroth };
                Quests.Report(goals[kind.Index], 1);
                Sound.Music(Region.Music);
                Barks.Hero(stats, HeroMoment.Victory, 1f);
                view.Shake(0.9f);
                hud.Announce(kind.DeathText, new Color(1f, 0.8f, 0.35f));
                Save();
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
            Sound.Play(Woman ? "ferido_f" : "ferido_m", 0.6f);
            view.Shake(0.3f);
            hud.HurtFlash();
            hud.Float("-" + amount, player.transform.position + Vector3.up * 2.2f, new Color(1f, 0.2f, 0.15f), 40);
        }

        void OnPlayerDied()
        {
            respawnAt = Time.time + respawnDelay;
            Sound.Play(Woman ? "morte_f" : "morte_m");
        }

        bool Woman { get { return stats.Female || stats.Hero.Id == HeroId.Priestess; } }
    }
}
