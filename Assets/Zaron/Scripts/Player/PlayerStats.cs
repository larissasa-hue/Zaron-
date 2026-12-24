// Os estáticos deste arquivo se refazem sozinhos ao iniciar o jogo.
#pragma warning disable UAL0010, UAL0013
using System;
using UnityEngine;

namespace Zaron
{
    /// <summary>Preço de uma construção na forja.</summary>
    public class Recipe
    {
        public readonly string Name;
        public readonly int Gold, Herbs, Shards, Trophy, TrophyCount;

        public Recipe(string name, int gold, int herbs, int shards, int trophy, int trophyCount)
        {
            Name = name;
            Gold = gold;
            Herbs = herbs;
            Shards = shards;
            Trophy = trophy;
            TrophyCount = trophyCount;
        }
    }

    /// <summary>Nível, equipamento, materiais, melhorias e efeitos temporários do jogador.</summary>
    [RequireComponent(typeof(Health))]
    public class PlayerStats : MonoBehaviour
    {
        public const int MaxPotions = 5;
        public const float MaxFury = 100f;
        public const float ElixirTime = 45f;
        const float PotionCooldown = 1f;

        public HeroClass Hero { get; private set; }
        public bool Female { get; private set; }
        public int Level { get; private set; }
        public int Xp { get; private set; }
        public int Gold { get; private set; }
        public int Herbs { get; private set; }
        public int Shards { get; private set; }
        public int Potions { get; private set; }
        /// <summary>Fúria, Mana, Fé ou Espírito, conforme a classe.</summary>
        public float Fury { get; private set; }
        public Item Weapon { get; private set; }
        public Item Armor { get; private set; }

        // Melhorias permanentes, compradas na forja e na alquimia.
        public int WeaponRank { get; private set; }
        public int ArmorRank { get; private set; }
        public int Strength { get; private set; }
        public int Vitality { get; private set; }

        /// <summary>Machado épico e asas construídos na forja, de 0 a 3.</summary>
        public int AxeRank { get; private set; }
        public int WingRank { get; private set; }

        // Rituais.
        public int HeartRites { get; private set; }
        public int SapRites { get; private set; }
        public bool SecondBreath { get; private set; }

        /// <summary>Troféus de cada chefe, na ordem de EnemyKind.Bosses.</summary>
        public readonly int[] Trophies = new int[3];
        public int Stage { get { return HeroClass.StageFor(Level); } }

        public int PowerElixirs { get; private set; }
        public int StoneElixirs { get; private set; }

        public bool PowerElixirActive { get { return Time.time < powerUntil; } }
        public bool StoneElixirActive { get { return Time.time < stoneUntil; } }
        public bool RiteActive { get { return Time.time < riteUntil; } }

        public int XpToNext { get { return XpFor(Level); } }
        public bool IsDead { get { return health.IsDead; } }
        public Health Health { get { return health; } }
        public string Title { get { return Hero.TitleFor(Level, Female); } }
        public float SpeedFactor { get { return (RiteActive ? 1.2f : 1f) * (1f + 0.07f * WingRank); } }

        public int Damage
        {
            get
            {
                float total = Hero.Damage + Hero.DamagePerLevel * (Level - 1) + (Weapon != null ? Weapon.Power : 0) + 4 * WeaponRank + 9 * AxeRank;
                total *= (1f + 0.06f * Strength) * (1f + 0.08f * Stage);
                if (PowerElixirActive) total *= 1.3f;
                if (RiteActive) total *= 1.35f;
                return Mathf.RoundToInt(total);
            }
        }

        /// <summary>Parte do dano que a armadura e os efeitos seguram, de 0 a 0,7.</summary>
        public float Protection
        {
            get
            {
                float open = 1f - Mathf.Min(0.4f, 0.03f * ArmorRank);
                if (StoneElixirActive) open *= 0.7f;
                if (RiteActive) open *= 0.75f;
                if (Time.time < shoutUntil) open *= 0.65f;
                return Mathf.Min(0.7f, 1f - open);
            }
        }

        /// <summary>Avisa as missões: ouro, flores, estilhaços, melhorias e receitas.</summary>
        public event Action<Goal, int> Progressed;
        /// <summary>Avisa que o machado ou as asas mudaram, para trocar o modelo.</summary>
        public event Action GearChanged;

        Health health;
        Hud hud;
        float nextPotion, powerUntil, stoneUntil, riteUntil, shoutUntil, blessUntil, breathReady, sapTimer;
        bool saved;

        void Awake()
        {
            health = GetComponent<Health>();
        }

        public void Setup(HeroClass hero, bool female)
        {
            Hero = hero;
            Female = female;
            Level = 1;
            Potions = 3;
            Fury = hero.Regen > 0f ? MaxFury : 0f;
            health.Setup(MaxHealthNow());
            health.Filter = FilterDamage;
        }

        public void Connect(Hud display)
        {
            hud = display;
        }

        void Update()
        {
            if (IsDead) return;
            if (Hero.Regen > 0f) AddFury(Hero.Regen * Time.deltaTime);
            if (saved)
            {
                saved = false;
                Heal(0.4f);
                Effects.Pillar(transform.position, Element.Fire, 1.4f);
                hud.Announce("SEGUNDO FÔLEGO", new Color(1f, 0.5f, 0.25f));
            }
            sapTimer += Time.deltaTime;
            if (SapRites > 0 && sapTimer >= 1f)
            {
                sapTimer = 0f;
                health.Heal(Mathf.CeilToInt(health.Max * 0.006f * SapRites));
            }
            if (blessUntil > 0f && Time.time >= blessUntil)
            {
                blessUntil = 0f;
                health.ChangeMax(MaxHealthNow());
            }
        }

        public static int XpFor(int level)
        {
            return 60 + 45 * (level - 1) + 10 * (level - 1) * (level - 1);
        }

        int MaxHealthNow()
        {
            float total = Hero.Health + Hero.HealthPerLevel * (Level - 1) + (Armor != null ? Armor.Power : 0) + 12 * ArmorRank + 10 * Vitality + 25 * HeartRites + 25 * WingRank;
            total *= 1f + 0.08f * Stage;
            return Mathf.RoundToInt(total * (blessUntil > 0f ? 1.25f : 1f));
        }

        int FilterDamage(int amount)
        {
            float left = amount * (1f - Protection);
            if (Hero.Id == HeroId.Mage)
            {
                // Com mana cheia, o escudo segura cerca de 1,2 vez a vida máxima.
                float pointsPerHealth = MaxFury / (health.Max * 1.2f);
                float absorbed = Mathf.Min(left * 0.6f, Fury / pointsPerHealth);
                Fury = Mathf.Max(0f, Fury - absorbed * pointsPerHealth);
                left -= absorbed;
                if (absorbed >= 1f) Effects.Burst(transform.position + Vector3.up * 1.2f, Element.Lightning, 0.8f);
            }
            int final = Mathf.Max(1, Mathf.RoundToInt(left));
            if (SecondBreath && final >= health.Current && Time.time >= breathReady)
            {
                breathReady = Time.time + 120f;
                saved = true;
                return health.Current - 1;
            }
            return final;
        }

        void Notify(Goal goal, int amount)
        {
            if (Progressed != null) Progressed(goal, amount);
        }

        void Say(string message, Color color, int size)
        {
            hud.Float(message, transform.position + Vector3.up * 2.2f, color, size);
        }

        public void AddXp(int amount)
        {
            Xp += amount;
            while (Xp >= XpToNext)
            {
                Xp -= XpToNext;
                string before = Title;
                Level++;
                health.ChangeMax(MaxHealthNow());
                health.Heal(health.Max);
                Effects.Pillar(transform.position, Element.Holy, 1f);
                if (Title != before) Effects.Burst(transform.position + Vector3.up, Element.Holy, 4f);
                hud.Announce(Title != before ? "EVOLUÇÃO: " + Title.ToUpper() : "NÍVEL " + Level, new Color(1f, 0.8f, 0.35f));
            }
        }

        public void AddGold(int amount)
        {
            Gold += amount;
            Say("+" + amount + " ouro", new Color(1f, 0.8f, 0.3f), 26);
            Notify(Goal.Gold, amount);
        }

        public void AddHerbs(int amount)
        {
            Herbs += amount;
            Say("+" + amount + " flor-de-cinza", new Color(0.8f, 0.55f, 1f), 26);
            Notify(Goal.Herbs, amount);
        }

        public void AddShards(int amount)
        {
            Shards += amount;
            Say("+" + amount + " estilhaço divino", new Color(0.5f, 0.8f, 1f), 26);
            Notify(Goal.Shards, amount);
        }

        public void AddPotion()
        {
            if (Potions >= MaxPotions) return;
            Potions++;
            Say("+1 frasco", new Color(1f, 0.35f, 0.35f), 26);
        }

        /// <summary>Equipa se for melhor. Senão, vira ouro.</summary>
        public void TakeItem(Item item)
        {
            Item current = item.Slot == ItemSlot.Weapon ? Weapon : Armor;
            if (current != null && item.Power <= current.Power)
            {
                AddGold(5 + item.Power);
                return;
            }

            if (item.Slot == ItemSlot.Weapon) Weapon = item;
            else
            {
                Armor = item;
                health.ChangeMax(MaxHealthNow());
            }
            string bonus = item.Slot == ItemSlot.Weapon ? " de dano" : " de vida";
            hud.Loot("Equipado: " + item.Name + "  +" + item.Power + bonus, Item.ColorOf(item.Rarity));
        }

        public void AddFury(float amount)
        {
            Fury = Mathf.Clamp(Fury + amount, 0f, MaxFury);
        }

        public bool SpendFury(float amount)
        {
            if (Fury < amount) return false;
            Fury -= amount;
            return true;
        }

        public void Heal(float fraction)
        {
            int amount = Mathf.Max(1, Mathf.RoundToInt(health.Max * fraction));
            if (health.IsDead || health.Fraction >= 1f) return;
            health.Heal(amount);
            Say("+" + amount, new Color(0.4f, 1f, 0.45f), fraction > 0.1f ? 40 : 24);
        }

        public void DrinkPotion()
        {
            if (Potions <= 0 || Time.time < nextPotion || health.IsDead || health.Fraction >= 1f) return;
            Potions--;
            nextPotion = Time.time + PotionCooldown;
            Heal(0.45f);
        }

        public void DrinkPowerElixir()
        {
            if (PowerElixirs <= 0 || PowerElixirActive || IsDead) return;
            PowerElixirs--;
            powerUntil = Time.time + ElixirTime;
            hud.Loot("Elixir da Força: +30% de dano por 45 segundos", new Color(1f, 0.55f, 0.25f));
        }

        public void DrinkStoneElixir()
        {
            if (StoneElixirs <= 0 || StoneElixirActive || IsDead) return;
            StoneElixirs--;
            stoneUntil = Time.time + ElixirTime;
            hud.Loot("Elixir de Pedra: 30% menos dano recebido por 45 segundos", new Color(0.75f, 0.78f, 0.85f));
        }

        public void StartRite() { riteUntil = Time.time + 12f; }
        public void StartShout() { shoutUntil = Time.time + 8f; }

        public void StartBlessing()
        {
            blessUntil = Time.time + 15f;
            health.ChangeMax(MaxHealthNow());
        }

        public void AddTrophy(int boss, int amount)
        {
            Trophies[boss] += amount;
            hud.Loot("Troféu: " + EnemyKind.Bosses[boss].Trophy + "  x" + amount + ". Use na forja.", new Color(1f, 0.6f, 0.3f));
        }

        // ---------- forja, alquimia e rituais ----------

        public static int GoldForRank(int rank) { return 35 + 35 * rank; }
        public static int ShardsForRank(int rank) { return 2 + rank; }

        bool Pay(int gold, int herbs, int shards)
        {
            if (Gold < gold || Herbs < herbs || Shards < shards) return false;
            Gold -= gold;
            Herbs -= herbs;
            Shards -= shards;
            return true;
        }

        public bool CanPay(int gold, int herbs, int shards)
        {
            return Gold >= gold && Herbs >= herbs && Shards >= shards;
        }

        public void ForgeWeapon()
        {
            if (!Pay(GoldForRank(WeaponRank), 0, ShardsForRank(WeaponRank))) return;
            WeaponRank++;
            Notify(Goal.Forge, 1);
        }

        public void ForgeArmor()
        {
            if (!Pay(GoldForRank(ArmorRank), 0, ShardsForRank(ArmorRank))) return;
            ArmorRank++;
            health.ChangeMax(MaxHealthNow());
            Notify(Goal.Forge, 1);
        }

        public void TrainStrength()
        {
            if (!Pay(GoldForRank(Strength) + 15, 0, ShardsForRank(Strength))) return;
            Strength++;
            Notify(Goal.Forge, 1);
        }

        /// <summary>Preço de cada nível do machado e das asas. O troféu é -1 quando não pede nenhum.</summary>
        public static readonly Recipe[] Axes =
        {
            new Recipe("Ceifa-Cangas", 90, 0, 5, -1, 0),
            new Recipe("Fende-Sinos", 220, 0, 9, 0, 1),
            new Recipe("Quebra-Deuses", 480, 0, 16, 2, 1)
        };
        public static readonly Recipe[] Wings =
        {
            new Recipe("Asas de Corvo", 140, 4, 7, 0, 1),
            new Recipe("Asas Espectrais", 300, 8, 12, 1, 1),
            new Recipe("Asas do Deus Caído", 600, 12, 20, 2, 1)
        };

        public bool CanBuild(Recipe recipe)
        {
            return CanPay(recipe.Gold, recipe.Herbs, recipe.Shards) && (recipe.Trophy < 0 || Trophies[recipe.Trophy] >= recipe.TrophyCount);
        }

        bool Build(Recipe recipe)
        {
            if (!CanBuild(recipe)) return false;
            Pay(recipe.Gold, recipe.Herbs, recipe.Shards);
            if (recipe.Trophy >= 0) Trophies[recipe.Trophy] -= recipe.TrophyCount;
            hud.Announce(recipe.Name.ToUpper(), new Color(1f, 0.72f, 0.3f));
            Notify(Goal.Forge, 1);
            return true;
        }

        public void ForgeAxe()
        {
            if (AxeRank >= Axes.Length || !Build(Axes[AxeRank])) return;
            AxeRank++;
            if (GearChanged != null) GearChanged();
        }

        public void ForgeWings()
        {
            if (WingRank >= Wings.Length || !Build(Wings[WingRank])) return;
            WingRank++;
            health.ChangeMax(MaxHealthNow());
            if (GearChanged != null) GearChanged();
        }

        public static int HerbsForRite(int rank) { return 3 + rank; }

        public void RiteOfHeart()
        {
            if (!Pay(20 + 20 * HeartRites, HerbsForRite(HeartRites), 1 + HeartRites / 2)) return;
            HeartRites++;
            health.ChangeMax(MaxHealthNow());
            FinishRite("RITUAL DO CORAÇÃO");
        }

        public void RiteOfSap()
        {
            if (SapRites >= 5 || !Pay(30 + 30 * SapRites, HerbsForRite(SapRites) + 1, 2)) return;
            SapRites++;
            FinishRite("RITUAL DA SEIVA");
        }

        public void RiteOfBreath()
        {
            if (SecondBreath || !Pay(150, 8, 8)) return;
            SecondBreath = true;
            FinishRite("RITUAL DO SEGUNDO FÔLEGO");
        }

        void FinishRite(string name)
        {
            Effects.Pillar(transform.position, Element.Spirit, 1.6f);
            Effects.Burst(transform.position + Vector3.up * 0.5f, Element.Spirit, 3f);
            hud.Announce(name, new Color(0.35f, 0.95f, 0.7f));
            Notify(Goal.Ritual, 1);
        }

        public void BrewPotion()
        {
            if (Potions >= MaxPotions || !Pay(10, 2, 0)) return;
            Potions++;
            Notify(Goal.Brew, 1);
        }

        public void BrewPowerElixir()
        {
            if (!Pay(15, 3, 1)) return;
            PowerElixirs++;
            Notify(Goal.Brew, 1);
        }

        public void BrewStoneElixir()
        {
            if (!Pay(15, 3, 1)) return;
            StoneElixirs++;
            Notify(Goal.Brew, 1);
        }

        public void BrewVitality()
        {
            if (!Pay(30, 5, 3)) return;
            Vitality++;
            health.ChangeMax(MaxHealthNow());
            Notify(Goal.Brew, 1);
        }

        /// <summary>Recompensa de missão, sem contar como coleta.</summary>
        public void Reward(int gold, int herbs, int shards, int xp)
        {
            Gold += gold;
            Herbs += herbs;
            Shards += shards;
            AddXp(xp);
        }

        /// <summary>Morrer custa 10% do ouro. O resto fica.</summary>
        public void OnRespawn()
        {
            Gold -= Gold / 10;
            Fury = Hero.Regen > 0f ? MaxFury : 0f;
            Potions = Mathf.Max(Potions, 2);
            powerUntil = stoneUntil = riteUntil = shoutUntil = blessUntil = 0f;
            health.ChangeMax(MaxHealthNow());
            health.Refill();
        }
    }
}
