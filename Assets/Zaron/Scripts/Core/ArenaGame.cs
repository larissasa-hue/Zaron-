using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Zaron
{
    /// <summary>O que pode acontecer com o céu no meio das hordas.</summary>
    public enum WorldEvent { None, BloodMoon, StarFall, DarkTide, Eclipse }

    /// <summary>
    /// Conduz o jogo: escolha do personagem, viagem entre lugares, hordas, chefes, coleta e recompensas.
    /// A cada cinco hordas de uma região aparece o chefe dela.
    /// </summary>
    public class ArenaGame : MonoBehaviour
    {
        const int IgnoreRaycastLayer = 2;
        const int BossEvery = 5;
        const float SaveEvery = 20f;
        public const int TrialTime = 180;
        const float TrialGoal = 100f;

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

        readonly int[] waves = new int[Region.Count];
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
        Tutor tutor;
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

        // A Contagem de Zaron: o desafio sem fim.
        public int TrialBest { get; private set; }
        public bool TrialOpen { get { return IsDown(EnemyKind.Karduun); } }
        public bool InTrial { get; private set; }
        public bool TrialHurry { get { return InTrial && !trialWon && trialLeft < 30f; } }
        int trialLevel;
        float trialLeft, trialPoints, nextPack;
        bool trialWon;

        public string TrialText
        {
            get
            {
                if (!InTrial) return "";
                if (trialWon) return "CONTAGEM " + trialLevel + " VENCIDA";
                int seconds = Mathf.Max(0, Mathf.CeilToInt(trialLeft));
                string goal = Boss != null ? "derrote o guardião" : Mathf.Min(100, Mathf.FloorToInt(trialPoints)) + "%";
                return "CONTAGEM " + trialLevel + "     " + seconds / 60 + ":" + (seconds % 60).ToString("00") + "     " + goal;
            }
        }

        /// <summary>Quanto os inimigos cresceram: lugar e horda, ou nível da Contagem.</summary>
        float Growth { get { return InRift ? riftDanger + 1.6f * Layer : InTrial ? 7f + 1.3f * trialLevel : Region.Danger + Mathf.Max(0, Wave - 1); } }

        void Awake()
        {
            // No computador, acompanha o monitor; no celular, 60 quadros.
            Application.targetFrameRate = Desktop.Here ? -1 : 60;
            if (Desktop.Here) QualitySettings.vSyncCount = 1;
            Time.timeScale = 1f;
            Ui.Modal = null;
            input = gameObject.AddComponent<GameInput>();
            view = CreateCamera();
            Effects.Create(view.Lens);
            Sound.Create(view.transform);
            Barks.Reset();
            HitStop.Reset();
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
                Home.Load(saved.HomeSpots, saved.HomePieces);
                SaveData.Copy(saved.HomeTimes, HomeTimes);
                stats.SetComfort(Home.Comfort);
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
            tutor = new GameObject("Odra").AddComponent<Tutor>();
            tutor.Setup(this, input, player, stats, hud, journal, talk, saved != null ? saved.Lesson : Tutor.Never);
            hud.Announce(Region.Name.ToUpper(), Ui.Gold);
            Save();
            // Quem fechou o jogo antes de responder é recebido de novo.
            if (tutor.Step == Tutor.Never && stats.Level == 1 && Kills == 0) tutor.Welcome();
        }

        // ---------- jogo salvo ----------

        /// <summary>Refaz o mundo como estava. O jogador sempre volta na última cidade.</summary>
        void LoadWorld(SaveData data)
        {
            SaveData.Copy(data.Waves, waves);
            SaveData.Copy(data.BossDown, bossDown);
            SaveData.Copy(data.BossMet, bossMet);
            Kills = data.Kills;
            TrialBest = data.CountBest;
            DeepestLayer = data.Deepest;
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
            data.Lesson = tutor.Step;
            data.CountBest = TrialBest;
            data.Deepest = DeepestLayer;
            data.HomeSpots.AddRange(Home.Placed.Keys);
            data.HomePieces.AddRange(Home.Placed.Values);
            data.HomeTimes = (int[])HomeTimes.Clone();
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
            HitStop.Tick();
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
            if (input.PetPressed && !journal.IsOpen) TogglePet();
            if (input.HomePressed && !journal.IsOpen) GoHome();
            if (beast != null && beastOffer != null && Time.time >= beastLeaves) LoseBeast();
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
            if (AtHome) return;
            if (fateAt > 0f && Time.time >= fateAt)
            {
                fateAt = -1f;
                talk.Open(Dialogues.DragonFate(this));
                return;
            }

            if (InTrial)
            {
                RunTrial();
                return;
            }

            if (InRift)
            {
                RunRift();
                return;
            }
            RunEvent();

            if (waveRunning && EnemyAI.Alive.Count == 0)
            {
                waveRunning = false;
                // Depois de um chefe há tempo para recolher tudo e viajar.
                nextWaveAt = Time.time + (Wave % BossEvery == 0 ? 14f : timeBetweenWaves);
                Quests.Report(Goal.Wave, Wave);
                tutor.WaveWon();
                stats.AddBuilding(4 + Mathf.Min(Wave, 6), 3 + Mathf.Min(Wave, 6) / 2);
                MaybeRift();
                EventWaveDone();
            }
            if (!waveRunning && Time.time >= nextWaveAt) StartWave();
        }

        public void OpenMenu(string tab)
        {
            if (stats.IsDead) return;
            if (tab == "FONTE") Wish();
            else if (tab == "FENDA") EnterRift(1);
            else if (tab == "DESCER") EnterRift(Layer + 1);
            else if (tab == "SUBIR") LeaveRift();
            else if (tab == "VOLTAR") Travel(lastCity);
            else if (tab.StartsWith("CONTAGEM:")) StartTrial(int.Parse(tab.Substring(9)));
            else if (tab.StartsWith("ESTRADA:")) Walk(Region.All[int.Parse(tab.Substring(8))]);
            else if (tab.StartsWith("FALA:")) Speak(tab.Substring(5));
            else journal.Open(tab);
        }

        // ---------- casa ----------

        public readonly HomeData Home = new HomeData();
        /// <summary>Total de abates em que cada árvore, rocha, horta, brincadeira ou presente volta.</summary>
        public readonly int[] HomeTimes = new int[16];
        public bool AtHome { get { return Region.Id == RegionId.Refuge; } }
        HomeScene homeScene;

        /// <summary>Vai para o Refúgio ou volta para a última cidade.</summary>
        public void GoHome()
        {
            if (stats.IsDead) return;
            if (AtHome) { Travel(lastCity); return; }
            if (Boss != null || InTrial || InRift || !Region.City && EnemyAI.Nearest(player.transform.position, 40f) != null)
            {
                stats.Warn("Só dá para ir para casa sem inimigos por perto.");
                return;
            }
            Travel(Region.Refuge);
            if (Home.Placed.Count == 0) hud.Loot("Esta clareira é sua. Toque em CONSTRUIR para erguer a primeira parede.", Ui.Parchment);
        }

        // ---------- Submundo ----------

        public bool InRift { get; private set; }
        /// <summary>Camada atual, a partir de 1. A mais funda já vencida fica no jogo salvo.</summary>
        public int Layer { get; private set; }
        public int DeepestLayer { get; private set; }
        const int PacksPerLayer = 3;
        Region riftFrom;
        GameObject rift;
        int packs;
        float riftDanger, nextShade;
        bool layerWon;

        /// <summary>Às vezes, uma fenda se abre depois da horda. Depois do chefe, sempre.</summary>
        void MaybeRift()
        {
            if (rift != null || Wave < 3) return;
            if (Wave % BossEvery == 0 || Random.value < 0.22f) OpenRift();
        }

        void OpenRift()
        {
            Vector3 spot = FreeSpot();
            for (int i = 0; i < 20 && ((spot - player.transform.position).magnitude < 5f || (spot - player.transform.position).magnitude > 14f); i++) spot = FreeSpot();
            rift = Models.Create("PortalTrevas", Places.Root, spot, 205f, 0.85f);
            Light glow = new GameObject("Luz").AddComponent<Light>();
            glow.transform.SetParent(rift.transform, false);
            glow.transform.localPosition = new Vector3(0f, 2f, 1.6f);
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.16f, 0.42f);
            glow.range = 10f;
            glow.intensity = 2.6f;
            Effects.Pool("Fenda", rift.transform, 4f, new Color(0.9f, 0.08f, 0.35f, 0.5f)).transform.localPosition = Vector3.up * 0.1f;
            Effects.Dust(spot, 3f, 24);
            Interactable.Place(Places.Root, spot + Quaternion.Euler(0f, 205f, 0f) * Vector3.back * -1.4f, 3f, "Descer ao Submundo", delegate { OpenMenu("FENDA"); });
            view.Shake(0.5f);
            Sound.Play("chefe", 0.5f);
            hud.Announce("UMA FENDA SE ABRIU", new Color(1f, 0.25f, 0.5f));
            hud.Loot("Ela leva ao Submundo: monstros das trevas e tesouros que não existem aqui em cima.", new Color(1f, 0.5f, 0.7f));
        }

        void EnterRift(int layer)
        {
            if (!InRift)
            {
                riftFrom = Region;
                riftDanger = Region.Danger + 3f;
            }
            Region from = riftFrom;
            float danger = riftDanger;
            Travel(Region.Underworld);
            riftFrom = from;
            riftDanger = danger;
            InRift = true;
            Layer = layer;
            packs = 0;
            layerWon = false;
            nextShade = Time.time + 2f;
            hud.Announce("SUBMUNDO, CAMADA " + layer, new Color(0.85f, 0.45f, 1f));
        }

        void LeaveRift()
        {
            Region back = riftFrom ?? lastCity;
            Travel(back);
        }

        void RunRift()
        {
            if (layerWon || EnemyAI.Alive.Count > 0 || Time.time < nextShade) return;
            if (packs > PacksPerLayer) return;
            packs++;
            nextShade = Time.time + 2.5f;
            if (packs <= PacksPerLayer)
            {
                int count = Mathf.Min(6 + Layer + packs, 14);
                for (int i = 0; i < count; i++) Spawn(i % 3 == 2 ? EnemyKind.Gnawer : EnemyKind.Shade, 360f / count * i, Random.value < 0.07f ? AnyTrait() : EliteTrait.None);
                for (int i = 0; i < Mathf.Min(packs - 1 + Layer / 2, 3); i++) Spawn(EnemyKind.Demon, Random.Range(0f, 360f), Random.value < 0.15f ? AnyTrait() : EliteTrait.None);
                if (packs == 2) MaybeBeast();
                Sound.Play("sino", 0.35f);
                return;
            }
            Boss = Spawn(EnemyKind.Archon, 0f, EliteTrait.None);
            for (int i = 0; i < 4; i++) Spawn(EnemyKind.Shade, 90f * i + 45f, EliteTrait.None);
            view.Shake(0.6f);
            Sound.Music("musica_chefe");
            hud.Announce(Boss.Kind.Name, new Color(0.85f, 0.45f, 1f));
        }

        /// <summary>O guardião caiu: o cofre se abre e aparecem a escada e a saída.</summary>
        void WinLayer(Vector3 position)
        {
            layerWon = true;
            foreach (EnemyAI enemy in EnemyAI.Snapshot())
            {
                enemy.gameObject.SetActive(false);
                Destroy(enemy.gameObject);
            }
            DeepestLayer = Mathf.Max(DeepestLayer, Layer);
            Sound.Music(Region.Music);
            Sound.Play("missao");
            view.Shake(0.9f);
            hud.Announce("A CAMADA É SUA", new Color(1f, 0.8f, 0.35f));
            Vector3 vault = new Vector3(0f, 0f, 3.2f);
            Models.Create("Cofre", Places.Root, vault, 200f, 0.95f);
            Effects.Beam("Tesouro", Places.Root, 9f, 1.6f, new Color(1f, 0.5f, 0.85f, 0.8f)).transform.localPosition = vault;
            Effects.Pillar(vault, Element.Holy, 1.4f);
            Interactable opening = null;
            opening = Interactable.Place(Places.Root, vault + Vector3.back * 0.9f, 2.6f, "Abrir o cofre", delegate
            {
                Destroy(opening.gameObject);
                OpenVault(vault + Vector3.back * 1.8f);
            });
            Exit(new Vector3(-6f, 0f, -1f), "Descer à camada " + (Layer + 1), "DESCER", new Color(0.75f, 0.10f, 0.45f, 0.7f));
            Exit(new Vector3(6f, 0f, -1f), "Voltar para " + (riftFrom ?? lastCity).Name, "SUBIR", new Color(0.10f, 0.32f, 0.70f, 0.7f));
            Save();
        }

        void OpenVault(Vector3 place)
        {
            Sound.Play("bau");
            Effects.Burst(place + Vector3.up, Element.Holy, 3f);
            for (int i = 0; i < 6; i++) LootDrop.DropGold(place + Scatter(), 40 + 22 * Layer + stats.Level * 4, stats);
            for (int i = 0; i < 3; i++) LootDrop.DropItem(place + Scatter() * 1.4f, Item.Roll(stats.Level + 1 + Layer / 2, (5f + Layer) * stats.LuckFactor), stats);
            LootDrop.DropMaterial(place + Scatter(), MaterialKind.Essence, 2 + Layer, stats);
            for (int i = 0; i < 3; i++) LootDrop.DropShard(place + Scatter(), stats, false);
            if (Layer >= 2 || Random.value < 0.4f) LootDrop.DropMaterial(place + Scatter(), MaterialKind.Tear, 1, stats);
            // Os dois lendários das trevas só saem daqui.
            if (Random.value < 0.22f + 0.10f * Layer) LootDrop.DropItem(place + Scatter(), Item.FromBelow(stats.Level + 1 + Layer / 2), stats);
        }

        // ---------- eventos ----------

        public WorldEvent Event { get; private set; }
        int eventWaves;
        float eventEnds, nextStar;
        /// <summary>Sorte extra enquanto o evento dura.</summary>
        float EventLuck { get { return Event == WorldEvent.BloodMoon ? 1.6f : Event == WorldEvent.Eclipse ? 2f : 1f; } }

        /// <summary>No começo de uma horda, o céu pode mudar.</summary>
        void MaybeEvent()
        {
            if (Event != WorldEvent.None || Wave < 2 || Random.value > 0.24f) return;
            float roll = Random.value;
            StartEvent(roll < 0.42f ? WorldEvent.BloodMoon : roll < 0.68f ? WorldEvent.StarFall : roll < 0.88f || Region.Danger < 2 ? WorldEvent.DarkTide : WorldEvent.Eclipse);
        }

        public void StartEvent(WorldEvent what)
        {
            CloseEvent();
            Event = what;
            eventWaves = what == WorldEvent.BloodMoon ? 3 : what == WorldEvent.Eclipse ? 2 : 1;
            eventEnds = Time.time + (what == WorldEvent.StarFall ? 60f : 600f);
            nextStar = Time.time + 2f;
            string name = "", text = "";
            Color sky = Region.Sky;
            float power = Region.SkyStrength;
            switch (what)
            {
                case WorldEvent.BloodMoon:
                    name = "LUA DE SANGUE";
                    text = "Por 3 hordas vêm mais inimigos e mais campeões, e os itens são mais raros.";
                    sky = new Color(1f, 0.16f, 0.10f);
                    power = Mathf.Max(0.95f, power * 1.25f);
                    Sound.Play("uivo", 0.7f);
                    break;
                case WorldEvent.StarFall:
                    name = "CHUVA DE ESTRELAS";
                    text = "Por 1 minuto, estilhaços divinos caem do céu. Cuidado: as estrelas ferem quem estiver embaixo, menos você.";
                    sky = new Color(0.55f, 0.75f, 1f);
                    power *= 1.3f;
                    Sound.Play("luz", 0.8f);
                    break;
                case WorldEvent.DarkTide:
                    name = "MARÉ DAS TREVAS";
                    text = "Monstros do Submundo invadem esta horda. No fim dela, uma fenda se abre.";
                    sky = new Color(0.60f, 0.28f, 0.95f);
                    Sound.Play("chefe", 0.5f);
                    break;
                default:
                    name = "ECLIPSE";
                    text = "Por 2 hordas o sol negro cobre o céu. Os Carniceiros sobem, e a sorte dobra.";
                    sky = new Color(0.32f, 0.20f, 0.28f);
                    power *= 0.55f;
                    Sound.Play("contagem", 0.6f);
                    break;
            }
            Places.Moon.color = sky;
            Places.Moon.intensity = power;
            Color mist = Color.Lerp(Region.Mist, new Color(sky.r * 0.14f, sky.g * 0.14f, sky.b * 0.14f, 0.3f), 0.7f);
            Effects.MistColor = mist;
            FilmLook.HazeColor = mist;
            hud.Announce(name, Color.Lerp(sky, Color.white, 0.25f));
            hud.Loot(text, Color.Lerp(sky, Color.white, 0.55f));
        }

        void RunEvent()
        {
            if (Event == WorldEvent.None) return;
            if (Time.time >= eventEnds) { EndEvent(); return; }
            if (Event != WorldEvent.StarFall || Time.time < nextStar) return;
            nextStar = Time.time + Random.Range(2.2f, 3.6f);
            EnemyAI victim = EnemyAI.Alive.Count > 0 && Random.value < 0.6f ? EnemyAI.Alive[Random.Range(0, EnemyAI.Alive.Count)] : null;
            Vector3 spot = victim != null ? victim.transform.position : player.transform.position + new Vector3(Random.Range(-8f, 8f), 0f, Random.Range(-8f, 8f));
            FallingSpell.Cast(player, spot, Element.Holy, 2.2f, 1.6f, 0.9f);
            if (Random.value < 0.45f) LootDrop.DropShard(spot, stats, false);
        }

        /// <summary>Quem vem na horda. Nos eventos, o Submundo se mistura.</summary>
        EnemyKind PickKind(bool large)
        {
            if (Event == WorldEvent.DarkTide) return large ? EnemyKind.Demon : Random.value < 0.35f ? EnemyKind.Gnawer : EnemyKind.Shade;
            if (Event == WorldEvent.Eclipse && (large || Random.value < 0.25f)) return large ? EnemyKind.Demon : EnemyKind.Gnawer;
            return large ? Region.Large : Region.Small;
        }

        void EventWaveDone()
        {
            if (Event == WorldEvent.None || Event == WorldEvent.StarFall || --eventWaves > 0) return;
            if (Event == WorldEvent.DarkTide && rift == null) OpenRift();
            else
            {
                Vector3 prize = player.transform.position + Scatter();
                LootDrop.DropItem(prize, Item.Roll(stats.Level + 1, 5f * stats.LuckFactor), stats);
                LootDrop.DropMaterial(prize + Scatter(), MaterialKind.Essence, 2, stats);
            }
            EndEvent();
        }

        void EndEvent()
        {
            bool shone = Event != WorldEvent.None;
            CloseEvent();
            if (shone) hud.Loot("O céu voltou ao normal.", Ui.Parchment);
        }

        void CloseEvent()
        {
            if (Event == WorldEvent.None) return;
            Event = WorldEvent.None;
            if (Places.Moon != null)
            {
                Places.Moon.color = Region.Sky;
                Places.Moon.intensity = Region.SkyStrength;
            }
            Effects.MistColor = Region.Mist;
            FilmLook.HazeColor = Region.Mist;
        }

        // ---------- feras ----------

        EnemyAI beast;
        Interactable beastOffer;
        float beastLeaves;
        int beastMisses;

        /// <summary>Invoca a fera escolhida, ou manda descansar a que está em campo.</summary>
        public void TogglePet()
        {
            if (stats.IsDead) return;
            if (Pet.Active != null && !Pet.Active.IsDown) Pet.Dismiss();
            else if (stats.Companion < 0) stats.Warn("Você ainda não conquistou uma fera. Elas aparecem fora das cidades, a partir da segunda horda.");
            else if (Pet.Active != null || stats.PetWait > 0) stats.Warn("Ela ainda está se recuperando: " + Mathf.Max(1, stats.PetWait) + " segundos.");
            else Pet.Call(PetKind.All[stats.Companion], player, stats);
        }

        /// <summary>Escolhe outra fera. Se já havia uma em campo, troca na hora.</summary>
        public void ChoosePet(int index)
        {
            if (!stats.Pets[index]) return;
            bool swap = Pet.Active != null && !Pet.Active.IsDown;
            stats.Companion = index;
            if (swap || Pet.Active == null && stats.PetWait <= 0) Pet.Call(PetKind.All[index], player, stats);
        }

        /// <summary>A fera do lugar pode vir junto com a horda, até ser conquistada.</summary>
        void MaybeBeast()
        {
            PetKind kind = PetKind.Of(Region);
            if (kind == null || stats.Pets[kind.Index] || beast != null || !InRift && Wave % BossEvery < 2) return;
            if (Random.value > 0.45f && beastMisses++ < 1) return;
            beastMisses = 0;
            beast = Spawn(kind.Wild, Random.Range(0f, 360f), EliteTrait.None);
            beast.Yielded += OnBeastYield;
            hud.Announce("FERA RARA", new Color(0.65f, 0.95f, 0.75f));
            hud.Loot(kind.Name + " apareceu. Canse a fera até ela se render.", new Color(0.65f, 0.95f, 0.75f));
            Sound.Play("uivo", 0.6f);
        }

        void OnBeastYield(EnemyAI tired)
        {
            PetKind kind = PetKind.All[tired.Kind.Beast];
            beastLeaves = Time.time + 60f;
            beastOffer = Interactable.Place(Places.Root, tired.transform.position, 2.6f, "Conquistar " + kind.Name, OfferToBeast);
            Effects.Pool("Fera", tired.transform, 2f / tired.Kind.Scale, new Color(0.45f, 1f, 0.65f, 0.5f)).transform.localPosition = Vector3.up * 0.2f;
            hud.Announce("ELA SE RENDEU", new Color(0.65f, 0.95f, 0.75f));
            hud.Loot("Chegue perto e ofereça: " + kind.Offer + ". Ela espera por 1 minuto.", new Color(0.65f, 0.95f, 0.75f));
        }

        void OfferToBeast()
        {
            if (beast == null) return;
            PetKind kind = PetKind.All[beast.Kind.Beast];
            if (!stats.Tame(kind))
            {
                stats.Warn(kind.Name + " quer " + kind.Offer + ". Você não tem o bastante.");
                return;
            }
            Vector3 place = beast.transform.position;
            ForgetBeast();
            Effects.Pillar(place, Element.Holy, 1.2f);
            Sound.Play("missao");
            Pet.Call(kind, player, stats);
            hud.Announce("FERA CONQUISTADA", new Color(1f, 0.8f, 0.35f));
            hud.Loot(kind.Name + " agora luta ao seu lado. Enquanto ela estiver em campo: " + kind.BoonText(PetKind.FormOf(stats.Bonds[kind.Index])) + "." + (input.UsingTouch ? "" : " Tecla T invoca e dispensa."), new Color(1f, 0.8f, 0.35f));
            Save();
        }

        void LoseBeast()
        {
            Effects.Dust(beast.transform.position, 1.2f, 12);
            hud.Loot(beast.Kind.Name + " foi embora. Ela volta em outra horda.", new Color(0.8f, 0.8f, 0.7f));
            ForgetBeast();
        }

        void ForgetBeast()
        {
            if (beast != null)
            {
                beast.gameObject.SetActive(false);
                Destroy(beast.gameObject);
            }
            if (beastOffer != null) Destroy(beastOffer.gameObject);
            beast = null;
            beastOffer = null;
        }

        void Speak(string who)
        {
            Talk line;
            if (who == "CRONISTA") line = Dialogues.Chronicler(this);
            else if (who == "MESTRA") line = tutor.Conversation();
            else if (who == "BARDO") line = Dialogues.Bard(this);
            else if (who == "CARAVANA") line = Dialogues.Caravan(this);
            else if (who == "DRAGÃO") line = Dialogues.Mount(this);
            else if (who == "CAPITÃO") line = Dialogues.Captain(this);
            else if (who == "IRMÃ") line = Dialogues.Sister(this);
            else if (who == "VIÚVA") line = Dialogues.Widow(this);
            else if (who.StartsWith("CASA")) line = Dialogues.Noble(int.Parse(who.Substring(4)), this);
            else if (who.StartsWith("MORADOR")) line = Dialogues.Lodger(int.Parse(who.Substring(7)), homeScene);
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

        /// <summary>Fonte dos Desejos: 25 de ouro por um presente sorteado.</summary>
        void Wish()
        {
            if (!stats.TryPay(new Recipe("", 25, 0, 0, -1, 0)))
            {
                stats.Warn("A fonte pede 25 de ouro.");
                return;
            }
            Sound.Play("moeda");
            Effects.Pillar(player.transform.position, Element.Ice, 0.7f);
            float roll = Random.value;
            if (roll < 0.30f) { stats.Embolden(120f); stats.Speak("Força. A água sabia."); }
            else if (roll < 0.55f) { stats.LightCandle(); stats.Speak("Sinto sorte no ar."); }
            else if (roll < 0.75f) { stats.BuyHerbs(3); stats.Speak("Flores boiaram até a borda."); }
            else if (roll < 0.90f) { stats.AddGold(60); stats.Speak("Ela devolveu mais do que levou!"); }
            else if (roll < 0.97f) { stats.GiveMystic((MysticKind)Random.Range(0, Catalog.Mystics.Length), 1); stats.Speak("Tem alguma coisa brilhando no fundo."); }
            else stats.TakeItem(Item.Roll(stats.Level + 1, 6f));
        }

        // ---------- a Contagem de Zaron ----------

        public void StartTrial(int level)
        {
            if (!TrialOpen || level < 1 || level > TrialBest + 1) return;
            Region arena;
            do arena = Region.All[Random.Range(0, Region.All.Length)]; while (arena.City || !IsOpen(arena));
            Travel(arena);
            InTrial = true;
            trialWon = false;
            trialLevel = level;
            trialLeft = TrialTime;
            trialPoints = 0f;
            nextPack = Time.time + 2f;
            Sound.Play("contagem");
            hud.Announce("CONTAGEM " + level, new Color(0.55f, 0.80f, 1f));
        }

        static EnemyKind AnyKind(System.Func<Region, EnemyKind> pick, System.Predicate<Region> open)
        {
            List<Region> wild = new List<Region>();
            foreach (Region region in Region.All) if (!region.City && open(region)) wild.Add(region);
            return pick(wild[Random.Range(0, wild.Count)]);
        }

        void RunTrial()
        {
            if (trialWon) return;
            trialLeft -= Time.deltaTime;
            if (trialLeft <= 0f)
            {
                Travel(lastCity);
                Sound.Play("sino", 0.6f);
                hud.Announce("A CONTA FECHOU SEM VOCÊ", new Color(0.85f, 0.2f, 0.15f));
                return;
            }
            if (trialPoints >= TrialGoal)
            {
                if (Boss != null) return;
                Boss = Spawn(AnyKind(delegate(Region region) { return region.Boss; }, IsOpen), 0f, EliteTrait.None);
                view.Shake(0.6f);
                Sound.Music("musica_chefe");
                hud.Announce(Boss.Kind.Name, new Color(0.65f, 0.85f, 1f));
                return;
            }
            if (Time.time < nextPack || EnemyAI.Alive.Count > 14) return;
            nextPack = Time.time + 1.4f;
            // Um bando chega junto, vindo do mesmo lado.
            float side = Random.Range(0f, 360f);
            EnemyKind small = AnyKind(delegate(Region region) { return region.Small; }, IsOpen);
            for (int i = 0; i < 6; i++) Spawn(small, side + i * 9f, Random.value < 0.08f ? AnyTrait() : EliteTrait.None);
            if (Random.value < 0.5f) Spawn(AnyKind(delegate(Region region) { return region.Large; }, IsOpen), side - 12f, Random.value < 0.2f ? AnyTrait() : EliteTrait.None);
        }

        static EliteTrait AnyTrait() { return (EliteTrait)Random.Range(1, 6); }

        void WinTrial(Vector3 place)
        {
            trialWon = true;
            Boss = null;
            ClearEnemies();
            TrialBest = Mathf.Max(TrialBest, trialLevel);
            Quests.Report(Goal.Count, trialLevel);
            Sound.Play("missao");
            hud.Announce("CONTAGEM " + trialLevel + " VENCIDA", new Color(1f, 0.8f, 0.35f));
            stats.Reward(80 + 45 * trialLevel, 0, 2 + trialLevel / 3, 150 + 60 * trialLevel);
            for (int i = 0; i < 4; i++) LootDrop.DropItem(place + Scatter(), Item.Roll(stats.Level + 1, (3f + 0.4f * trialLevel) * stats.LuckFactor), stats);
            if (Random.value < 0.25f + 0.03f * trialLevel) LootDrop.DropItem(place + Scatter(), Item.Legend(stats.Level + 1 + trialLevel / 3), stats);
            if (trialLevel % 5 == 0) LootDrop.DropMaterial(place + Scatter(), MaterialKind.Tear, 1, stats);
            Vector3 center = Arrival;
            Exit(center + new Vector3(-2.6f, 0f, 2f), "Continuar: Contagem " + (trialLevel + 1), "CONTAGEM:" + (trialLevel + 1), new Color(0.6f, 0.35f, 0.1f, 0.7f));
            Exit(center + new Vector3(2.6f, 0f, 2f), "Voltar para " + lastCity.Name, "VOLTAR", new Color(0.10f, 0.32f, 0.70f, 0.7f));
            Save();
        }

        void Exit(Vector3 place, string label, string tab, Color color)
        {
            Effects.Disc("Saída", Places.Root, 1.5f, color).transform.localPosition = place + Vector3.up * 0.08f;
            Interactable.Place(Places.Root, place, 1.9f, label, delegate { OpenMenu(tab); });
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
            if (Pet.Active != null) Pet.Active.Rejoin();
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
                    if (Region.City || AtHome || Boss != null || InTrial || InRift) { stats.Warn(Region.City || AtHome ? "Aqui não há chefe para chamar." : "Ele já está aqui."); return; }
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
            InTrial = false;
            InRift = false;
            CloseEvent();
            rift = null;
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
            homeScene = AtHome ? HomeScene.Enter(this, input, view, stats, hud, Home) : null;
            player.Teleport(Arrival, 45f);
            view.Setup(player.transform);
            if (Pet.Active != null) Pet.Active.Rejoin();
            Effects.Pillar(Arrival, Element.Ice, 1.4f);
            Effects.Burst(Arrival + Vector3.up, Element.Ice, 3f);
            hud.Announce(destination.Name.ToUpper(), Ui.Gold);
            nextWaveAt = Time.time + 3.5f;
            if (destination.City) OpenShops();
            else if (!AtHome) Grow();
            if (!AtHome) Quests.Report(Goal.Travel, 1);
            if (destination.Id == RegionId.Azhkar) Quests.Report(Goal.Azhkar, 1);
            Save();
        }

        void OpenShops()
        {
            Shops = Shop.ForCity(Region.Id);
            foreach (Shop shop in Shops) shop.Restock(stats.Level, Region.Id == RegionId.Nevhara ? 1 : Region.Id == RegionId.Azhkar ? 2 : 0);
        }

        Vector3 Arrival { get { return Region.City ? new Vector3(-5.2f, 0f, 5.4f) : AtHome ? new Vector3(0f, 0f, -16.5f) : new Vector3(0f, 0f, -3f); } }

        void ClearEnemies()
        {
            foreach (EnemyAI enemy in EnemyAI.Snapshot())
            {
                enemy.gameObject.SetActive(false);
                Destroy(enemy.gameObject);
            }
            Boss = null;
            ForgetBeast();
            Sound.Music(Region.Music);
        }

        void StartWave()
        {
            Wave++;
            waveRunning = true;
            Grow();
            bool bossWave = Wave % BossEvery == 0;
            if (!bossWave) MaybeEvent();

            int small = bossWave ? 5 : Mathf.Min(4 + Wave, 14) + (Event == WorldEvent.BloodMoon ? 4 : 0);
            int large = bossWave ? 0 : Mathf.Min((Wave + Region.Danger / 2) / 2, 3);
            int total = small + large;
            // A partir da segunda horda, às vezes um deles é campeão.
            int champion = Wave >= 2 && !bossWave && Random.value < 0.35f + 0.04f * Wave ? Random.Range(0, total) : -1;
            for (int i = 0; i < total; i++) Spawn(PickKind(i < large), 360f / total * i, i == champion || Event == WorldEvent.BloodMoon && Random.value < 0.18f ? AnyTrait() : EliteTrait.None);
            MaybeBeast();
            if (bossWave)
            {
                Boss = Spawn(Region.Boss, 0f, EliteTrait.None);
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
            if (!bossWave && (beast == null || beast.Tamed)) hud.Announce("HORDA " + Wave, new Color(0.85f, 0.2f, 0.15f));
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
            if (InRift)
            {
                Travel(lastCity);
                player.Respawn(Arrival);
                hud.Announce("O SUBMUNDO DEVOLVEU VOCÊ", new Color(0.8f, 0.35f, 0.9f));
                return;
            }
            ClearEnemies();
            if (InTrial) trialLeft -= 10f;
            else if (!Region.City) Wave = Mathf.Max(0, Wave - 1);
            waveRunning = false;
            nextWaveAt = Time.time + 2f;
            player.Respawn(Arrival);
            if (Pet.Active != null) Pet.Active.Rejoin();
        }

        IsoCamera CreateCamera()
        {
            GameObject item = new GameObject("Câmera");
            item.tag = "MainCamera";
            Camera lens = item.AddComponent<Camera>();
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = new Color(0.012f, 0.010f, 0.018f);
            lens.fieldOfView = 35f;
            // Perto e longe justos dão mais precisão à profundidade, usada na sombra de contato.
            lens.nearClipPlane = 1f;
            lens.farClipPlane = 120f;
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

        EnemyAI Spawn(EnemyKind kind, float angle, EliteTrait trait)
        {
            // Sai do chão em volta do jogador, sem passar das paredes.
            Vector3 offset = Quaternion.Euler(0f, angle + Random.Range(-15f, 15f), 0f) * Vector3.forward * Random.Range(8f, 11f);
            float limit = Places.HalfSize - 3f;
            Vector3 position = player.transform.position + offset;
            position.x = Mathf.Clamp(position.x, -limit, limit);
            position.z = Mathf.Clamp(position.z, -limit, limit - 2f);
            position.y = 0f;

            return SpawnAt(kind, position, trait);
        }

        EnemyAI SpawnAt(EnemyKind kind, Vector3 position, EliteTrait trait)
        {
            bool elite = trait != EliteTrait.None;
            float growth = Growth, extra = InTrial ? Mathf.Pow(1.05f, trialLevel) : 1f;
            float scale = kind.Scale * (elite ? 1.2f : 1f);
            GameObject root = CreateBody(kind.Name, position, scale);
            Rig rig = Models.CreateRig(kind.Model, root.transform, kind.Style);
            Effects.Dust(position, 0.8f * scale, 7);
            root.AddComponent<Health>().Setup(Mathf.RoundToInt(kind.Health * (1f + 0.34f * growth) * extra * (elite ? 2.6f : 1f)));

            EnemyAI enemy = root.AddComponent<EnemyAI>();
            int power = Mathf.RoundToInt(kind.Damage * (1f + 0.22f * growth) * extra * (elite ? 1.2f : 1f));
            enemy.Setup(kind, power, stats.Health, rig);
            if (elite)
            {
                enemy.Promote(trait);
                hud.Loot("Campeão: " + enemy.Title, new Color(1f, 0.6f, 0.35f));
            }
            enemy.Struck += player.Reflect;
            if (kind.Winged) rig.SetWings("AsaDragao");
            if (kind.Boss) root.AddComponent<BossBrain>().Setup(enemy, stats, power, CallHelp);
            enemy.Hit += OnEnemyHit;
            enemy.Killed += OnEnemyKilled;
            enemy.Slammed += OnSlam;
            return enemy;
        }

        /// <summary>Boneco de treino das aulas de Odra.</summary>
        public void PlaceDummy(Vector3 position) { SpawnAt(EnemyKind.Dummy, position, EliteTrait.None); }

        /// <summary>Reforço chamado por um chefe.</summary>
        void CallHelp(Vector3 around)
        {
            Spawn(Region.Small, Random.Range(0f, 360f), EliteTrait.None);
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
            if (enemy.Kind == EnemyKind.Dummy)
            {
                tutor.DummyDown();
                return;
            }
            Kills++;
            EnemyKind kind = enemy.Kind;
            int slain;
            stats.Slain.TryGetValue(kind.Name, out slain);
            stats.Slain[kind.Name] = slain + 1;
            stats.AddXp(Mathf.RoundToInt(kind.Xp * (1f + 0.12f * Growth) * (enemy.Elite != EliteTrait.None ? 2.5f : 1f)));
            player.OnKill(enemy);
            if (Pet.Active != null && !Pet.Active.IsDown) stats.PetKill(Pet.Active.Kind);

            Vector3 position = enemy.transform.position;
            if (enemy.Elite != EliteTrait.None) OnChampionKilled(enemy, position);
            if (Random.value < 0.6f || kind.SlamRadius > 0f) LootDrop.DropGold(position + Scatter(), Random.Range(3, 8) + kind.Xp / 4 + Wave, stats);
            if (Random.value < (kind.SlamRadius > 0f ? 0.35f : 0.08f)) LootDrop.DropPotion(position + Scatter(), stats);
            int items = kind.Boss ? 4 : 1;
            // O primeiro encontro com cada chefe sempre rende um lendário.
            if (kind.Boss && !InRift && !bossDown[kind.Index]) LootDrop.DropItem(position + Scatter(), Item.Legend(stats.Level), stats);
            for (int i = 0; i < items; i++)
            {
                if (Random.value < kind.ItemChance) LootDrop.DropItem(position + Scatter(), Item.Roll(stats.Level, kind.Luck * stats.LuckFactor * EventLuck), stats);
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
            if (InTrial) trialPoints += (kind.SlamRadius > 0f ? 5f : 1.6f) * (enemy.Elite != EliteTrait.None ? 3f : 1f);
            Quests.Report(kind.SlamRadius > 0f ? Goal.Penitent : Goal.Hollow, kind.Boss ? 0 : 1);

            if (kind.Boss)
            {
                Boss = null;
                if (InRift)
                {
                    WinLayer(position);
                    return;
                }
                if (InTrial)
                {
                    stats.AddTrophy(kind.Index, 1);
                    view.Shake(0.9f);
                    WinTrial(position);
                    return;
                }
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

        /// <summary>Campeões sempre soltam um item bom, e alguns deixam uma última surpresa.</summary>
        void OnChampionKilled(EnemyAI enemy, Vector3 position)
        {
            LootDrop.DropItem(position + Scatter(), Item.Roll(stats.Level, Mathf.Max(2.2f, enemy.Kind.Luck * 1.8f) * stats.LuckFactor), stats);
            if (enemy.Elite == EliteTrait.Burning) HostileBlast.Cast(position, 2.6f, 1.1f, Mathf.RoundToInt(enemy.Kind.Damage * (1f + 0.22f * Growth)), stats);
            if (enemy.Elite != EliteTrait.Split) return;
            for (int side = -1; side <= 1; side += 2) SpawnAt(enemy.Kind, position + Vector3.right * (0.9f * side), EliteTrait.None);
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
