// Os estáticos deste arquivo se refazem sozinhos ao iniciar o jogo.
#pragma warning disable UAL0010, UAL0013
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Zaron
{
    /// <summary>Preço de qualquer coisa: construção, melhoria, ritual, compra ou troca.</summary>
    public class Recipe
    {
        public readonly string Name;
        public readonly int Gold, Herbs, Shards, Trophy, TrophyCount;

        /// <summary>Ferro, couro, osso, essência e lágrima, na ordem de MaterialKind.</summary>
        public readonly int[] Materials;

        public Recipe(string name, int gold, int herbs, int shards, int trophy, int trophyCount, int iron = 0, int leather = 0, int bone = 0, int essence = 0, int tear = 0)
        {
            Materials = new[] { iron, leather, bone, essence, tear };
            Name = name;
            Gold = gold;
            Herbs = herbs;
            Shards = shards;
            Trophy = trophy;
            TrophyCount = trophyCount;
        }

        public override string ToString()
        {
            List<string> parts = new List<string>();
            if (Gold > 0) parts.Add(Gold + " ouro");
            if (Herbs > 0) parts.Add(Herbs + (Herbs == 1 ? " flor" : " flores"));
            if (Shards > 0) parts.Add(Shards + (Shards == 1 ? " estilhaço" : " estilhaços"));
            for (int i = 0; i < Materials.Length; i++) if (Materials[i] > 0) parts.Add(Materials[i] + " " + Item.MaterialNames[i]);
            if (Trophy >= 0) parts.Add(TrophyCount + " " + EnemyKind.Bosses[Trophy].Trophy);
            return string.Join(", ", parts.ToArray());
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
        public Item Relic { get; private set; }
        public Item Cloth { get; private set; }

        /// <summary>Objetos místicos, na ordem de MysticKind, e o que está no atalho.</summary>
        public readonly int[] Mystics = new int[Catalog.Mystics.Length];
        public MysticKind Quick { get; set; }
        public float LuckFactor { get { return (Time.time < luckUntil ? 2.2f : 1f) * (1f + 0.01f * (Bonus(AffixKind.Luck) + Boon(PetGift.Howl))); } }

        /// <summary>O que o jogador já teve na mão e quantos de cada monstro já venceu. Alimenta o Códice.</summary>
        public readonly HashSet<string> Known = new HashSet<string>();
        public readonly Dictionary<string, int> Slain = new Dictionary<string, int>();

        /// <summary>Casa de Azhkar a quem jurou: 0 nenhuma, 1 Orveth, 2 Talmir, 3 Sarhen.</summary>
        public int House { get; private set; }
        public bool TearRite { get; private set; }

        /// <summary>Pontos em cada talento, na ordem de TalentKind.</summary>
        public readonly int[] Talents = new int[Talent.Count];
        /// <summary>Soma de cada atributo dos quatro equipamentos vestidos.</summary>
        readonly int[] bonus = new int[Affix.Count];

        public int Bonus(AffixKind kind) { return bonus[(int)kind]; }
        public int Rank(TalentKind kind) { return Talents[(int)kind]; }

        public int FreePoints
        {
            get
            {
                int spent = 0;
                foreach (int rank in Talents) spent += rank;
                return Level - 1 - spent;
            }
        }

        public bool Has(LegendPower power)
        {
            return Weapon != null && Weapon.Base.Power == power || Armor != null && Armor.Base.Power == power || Cloth != null && Cloth.Base.Power == power || Relic != null && Relic.Base.Power == power;
        }

        /// <summary>Quanto um golpe crítico multiplica.</summary>
        public float CriticalPower { get { return 2f + 0.01f * Bonus(AffixKind.CriticalDamage); } }
        public float HasteFactor { get { return 1f + 0.01f * Mathf.Min(50, Bonus(AffixKind.Haste) + 6 * Rank(TalentKind.Haste)) + 0.01f * Boon(PetGift.Pack) + (Pet.Active != null && Pet.Active.Kind.Gift == PetGift.Pack && Pet.Active.Form == 3 && Pet.Active.Frenzied ? 0.3f : 0f); } }
        public float EnergyFactor { get { return 1f + 0.01f * Bonus(AffixKind.Energy); } }
        public float SkillFactor { get { return 1f + 0.08f * Rank(TalentKind.SkillPower); } }
        public float SkillCost { get { return Hero.SkillCost * (1f - 0.08f * Rank(TalentKind.SkillCost)); } }

        /// <summary>Mochila: equipamentos soltos pelos monstros. Baú: guardados na cidade.</summary>
        public const int BagSize = 16;
        public const int ChestSize = 40;
        public readonly List<Item> Bag = new List<Item>();
        public readonly List<Item> Chest = new List<Item>();
        public readonly int[] Materials = new int[5];
        public bool BagFull { get { return Bag.Count >= BagSize; } }

        /// <summary>Chance de golpe crítico dada pelo artefato, de 0 a 1.</summary>
        public float CriticalBonus { get { return 0.01f * ((Relic != null ? Relic.Power : 0) + Bonus(AffixKind.Critical) + 2 * Rank(TalentKind.Critical) + Boon(PetGift.Pounce)); } }

        // Melhorias permanentes, compradas na forja e na alquimia.
        public int WeaponRank { get; private set; }
        public int ArmorRank { get; private set; }
        public int Strength { get; private set; }
        public int Vitality { get; private set; }

        /// <summary>Machado épico e asas construídos na forja, de 0 a 4.</summary>
        public int AxeRank { get; private set; }
        public int WingRank { get; private set; }

        // Rituais.
        public int HeartRites { get; private set; }
        public int SapRites { get; private set; }
        public bool SecondBreath { get; private set; }

        /// <summary>Troféus de cada chefe, na ordem de EnemyKind.Bosses.</summary>
        public readonly int[] Trophies = new int[EnemyKind.Bosses.Length];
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
        public float SpeedFactor { get { return (RiteActive ? 1.2f : 1f) * (1f + 0.07f * WingRank) * (1f + 0.01f * Mathf.Min(30, Cloth != null ? Cloth.Power : 0)); } }

        public int Damage
        {
            get
            {
                float total = Hero.Damage + Hero.DamagePerLevel * (Level - 1) + (Weapon != null ? Weapon.Power : 0) + 4 * WeaponRank + 9 * AxeRank;
                total *= (1f + 0.06f * Strength) * (1f + 0.08f * Stage) * (House == 1 ? 1.1f : 1f) * (TearRite ? 1.1f : 1f);
                total *= (1f + 0.01f * Bonus(AffixKind.Damage)) * (Has(LegendPower.ThreeHouses) ? 1.15f : 1f);
                if (Has(LegendPower.BlackSun) && health.Fraction < 0.35f) total *= 1.6f;
                total *= 1f + 0.01f * Boon(PetGift.Breath);
                if (Time.time < warUntil) total *= 1.2f;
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
                open *= (1f - 0.01f * Mathf.Min(40, Bonus(AffixKind.Armor))) * (1f - 0.04f * Rank(TalentKind.Armor));
                if (StoneElixirActive) open *= 0.7f;
                open *= 1f - 0.01f * Boon(PetGift.Guard);
                if (Time.time < shieldUntil) open *= 0.7f;
                if (RiteActive) open *= 0.75f;
                if (Time.time < shoutUntil) open *= 0.65f;
                if (Time.time < dawnUntil) return Mathf.Min(0.85f, 1f - open * 0.4f);
                return Mathf.Min(0.7f, 1f - open);
            }
        }

        /// <summary>Avisa as missões: ouro, flores, estilhaços, melhorias e receitas.</summary>
        public event Action<Goal, int> Progressed;
        /// <summary>Avisa que o machado ou as asas mudaram, para trocar o modelo.</summary>
        public event Action GearChanged;

        Health health;
        Hud hud;
        float nextPotion, powerUntil, stoneUntil, riteUntil, shoutUntil, blessUntil, breathReady, sapTimer, luckUntil, warUntil, dawnUntil, shieldUntil;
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
            Companion = -1;
            Wood = 40;
            Stone = 30;
            health.Setup(MaxHealthNow());
            health.Filter = FilterDamage;
        }

        // ---------- feras ----------

        public readonly bool[] Pets = new bool[PetKind.Count];
        public readonly int[] Bonds = new int[PetKind.Count], PetKills = new int[PetKind.Count];
        /// <summary>A escolhida para ser invocada, ou -1.</summary>
        public int Companion { get; set; }
        const float PetRest = 25f;
        float petReady;

        /// <summary>Segundos que faltam para a fera se levantar.</summary>
        public int PetWait { get { return Mathf.CeilToInt(Mathf.Max(0f, petReady - Time.time)); } }
        public int PetLife(PetKind kind) { return PetLife(kind, Bonds[kind.Index]); }
        public float PetForce(PetKind kind) { return PetForce(kind, Bonds[kind.Index]); }
        public int PetLife(PetKind kind, int bond) { return Mathf.RoundToInt(health.Max * kind.Life * (1f + 0.15f * bond) * (1f + 0.15f * PetKind.FormOf(bond))); }
        public float PetForce(PetKind kind, int bond) { return kind.Power * (1f + 0.10f * bond) * (1f + 0.12f * PetKind.FormOf(bond)); }

        /// <summary>Vantagem da fera em campo, em %. Zero se ela não estiver de pé ou for de outro tipo.</summary>
        public float Boon(PetGift gift)
        {
            Pet pet = Pet.Active;
            return pet != null && !pet.IsDown && pet.Kind.Gift == gift ? pet.Kind.BoonOf(pet.Form) : 0f;
        }

        /// <summary>Segura 30% do dano por alguns segundos.</summary>
        public void Shield(float seconds) { shieldUntil = Mathf.Max(shieldUntil, Time.time + seconds); }

        /// <summary>Entrega a oferta. Devolve false se faltar alguma coisa.</summary>
        public bool Tame(PetKind kind)
        {
            if (Pets[kind.Index] || !Pay(kind.Offer)) return false;
            Pets[kind.Index] = true;
            Companion = kind.Index;
            petReady = 0f;
            return true;
        }

        public void PetFell()
        {
            petReady = Time.time + PetRest;
            Warn("Sua fera caiu. Ela volta em " + (int)PetRest + " segundos.");
        }

        /// <summary>O laço cresce com cada inimigo que cai enquanto a fera está em campo.</summary>
        public void PetKill(PetKind kind)
        {
            int index = kind.Index;
            if (Bonds[index] >= PetKind.MaxBond || ++PetKills[index] < PetKind.BondGoal(Bonds[index])) return;
            PetKills[index] = 0;
            Bonds[index]++;
            Sound.Play("fera_feliz");
            if (PetKind.FormOf(Bonds[index]) != PetKind.FormOf(Bonds[index] - 1))
            {
                if (Pet.Active != null) Pet.Active.Evolve();
                hud.Announce(kind.TitleOf(Bonds[index]).ToUpper(), new Color(0.65f, 0.95f, 1f));
                hud.Loot(kind.Name + " se transformou! " + kind.GiftOf(PetKind.FormOf(Bonds[index])) + " Para você: " + kind.BoonText(PetKind.FormOf(Bonds[index])) + ".", new Color(0.65f, 0.95f, 1f));
                return;
            }
            if (Pet.Active != null)
            {
                Pet.Active.Health.ChangeMax(PetLife(kind));
                Effects.Pillar(Pet.Active.transform.position, Element.Holy, 0.7f);
            }
            hud.Loot("Laço " + Bonds[index] + " com " + kind.TitleOf(Bonds[index]) + ": mais vida e mais dano.", new Color(1f, 0.8f, 0.4f));
        }

        // ---------- casa ----------

        public int Wood { get; private set; }
        public int Stone { get; private set; }
        /// <summary>Conforto da casa: 1% de vida máxima por ponto.</summary>
        public int Comfort { get; private set; }

        public void SetComfort(int amount)
        {
            if (Comfort == amount) return;
            Comfort = amount;
            health.ChangeMax(MaxHealthNow());
        }

        public void AddBuilding(int wood, int stone)
        {
            Wood += wood;
            Stone += stone;
            string text = (wood > 0 ? "+" + wood + " madeira" : "") + (wood > 0 && stone > 0 ? "   " : "") + (stone > 0 ? "+" + stone + " pedra" : "");
            Say(text, new Color(0.90f, 0.72f, 0.48f), 28);
        }

        public bool CanBuild(HomePiece piece) { return Wood >= piece.Wood && Stone >= piece.Stone && Gold >= piece.Gold; }

        public void PayBuilding(HomePiece piece)
        {
            Wood -= piece.Wood;
            Stone -= piece.Stone;
            Gold -= piece.Gold;
        }

        public void ReturnBuilding(HomePiece piece)
        {
            Wood += piece.Wood;
            Stone += piece.Stone;
            Gold += piece.Gold;
        }

        // ---------- jogo salvo ----------

        public void Save(SaveData data)
        {
            data.Hero = (int)Hero.Id;
            data.Female = Female;
            data.Level = Level;
            data.Xp = Xp;
            data.Gold = Gold;
            data.Herbs = Herbs;
            data.Shards = Shards;
            data.Potions = Potions;
            data.PowerElixirs = PowerElixirs;
            data.StoneElixirs = StoneElixirs;
            data.WeaponRank = WeaponRank;
            data.ArmorRank = ArmorRank;
            data.Strength = Strength;
            data.Vitality = Vitality;
            data.AxeRank = AxeRank;
            data.WingRank = WingRank;
            data.HeartRites = HeartRites;
            data.SapRites = SapRites;
            data.SecondBreath = SecondBreath;
            data.TearRite = TearRite;
            data.House = House;
            data.Talents = (int[])Talents.Clone();
            data.Quick = (int)Quick;
            data.Materials = (int[])Materials.Clone();
            data.Trophies = (int[])Trophies.Clone();
            data.Mystics = (int[])Mystics.Clone();
            data.Pets = (bool[])Pets.Clone();
            data.Bonds = (int[])Bonds.Clone();
            data.PetKills = (int[])PetKills.Clone();
            data.Companion = Companion;
            data.Wood = Wood;
            data.Stone = Stone;
            foreach (Item item in new[] { Weapon, Armor, Cloth, Relic }) if (item != null) data.Worn.Add(item.Save());
            foreach (Item item in Bag) data.Bag.Add(item.Save());
            foreach (Item item in Chest) data.Chest.Add(item.Save());
            data.Known.AddRange(Known);
            foreach (KeyValuePair<string, int> entry in Slain) data.Slain.Add(new SavedCount { Name = entry.Key, Amount = entry.Value });
        }

        /// <summary>Recoloca tudo, sem avisos nem missões, e volta com a vida cheia.</summary>
        public void Load(SaveData data)
        {
            Level = data.Level;
            Xp = data.Xp;
            Gold = data.Gold;
            Herbs = data.Herbs;
            Shards = data.Shards;
            Potions = data.Potions;
            PowerElixirs = data.PowerElixirs;
            Wood = data.Wood;
            Stone = data.Stone;
            StoneElixirs = data.StoneElixirs;
            WeaponRank = data.WeaponRank;
            ArmorRank = data.ArmorRank;
            Strength = data.Strength;
            Vitality = data.Vitality;
            AxeRank = Mathf.Clamp(data.AxeRank, 0, Axes.Length);
            WingRank = Mathf.Clamp(data.WingRank, 0, Wings.Length);
            HeartRites = data.HeartRites;
            SapRites = data.SapRites;
            SecondBreath = data.SecondBreath;
            TearRite = data.TearRite;
            House = data.House;
            SaveData.Copy(data.Talents, Talents);
            Quick = (MysticKind)Mathf.Clamp(data.Quick, 0, Mystics.Length - 1);
            SaveData.Copy(data.Materials, Materials);
            SaveData.Copy(data.Trophies, Trophies);
            SaveData.Copy(data.Mystics, Mystics);
            SaveData.Copy(data.Pets, Pets);
            SaveData.Copy(data.Bonds, Bonds);
            SaveData.Copy(data.PetKills, PetKills);
            Companion = data.Companion >= 0 && data.Companion < Pets.Length && Pets[data.Companion] ? data.Companion : -1;
            foreach (SavedItem saved in data.Worn)
            {
                Item item = Item.Load(saved);
                if (item != null) Wear(item);
            }
            LoadItems(data.Bag, Bag);
            LoadItems(data.Chest, Chest);
            foreach (string name in data.Known) Known.Add(name);
            foreach (SavedCount entry in data.Slain) Slain[entry.Name] = entry.Amount;
            health.Setup(MaxHealthNow());
            if (GearChanged != null) GearChanged();
        }

        static void LoadItems(List<SavedItem> from, List<Item> to)
        {
            foreach (SavedItem saved in from)
            {
                Item item = Item.Load(saved);
                if (item != null) to.Add(item);
            }
        }

        public void Connect(Hud display)
        {
            hud = display;
        }

        void Update()
        {
            if (IsDead) return;
            if (Hero.Regen > 0f) AddFury(Hero.Regen * EnergyFactor * (Relic != null ? 1f + Relic.Power * 0.02f : 1f) * Time.deltaTime);
            if (saved)
            {
                saved = false;
                Heal(0.4f);
                Effects.Pillar(transform.position, Element.Fire, 1.4f);
                hud.Announce("SEGUNDO FÔLEGO", new Color(1f, 0.5f, 0.25f));
            }
            sapTimer += Time.deltaTime;
            float sap = 0.006f * SapRites + (Has(LegendPower.Regrowth) ? 0.015f : 0f);
            sap += 0.01f * Boon(PetGift.Mend);
            if (sap > 0f && sapTimer >= 1f)
            {
                sapTimer = 0f;
                health.Heal(Mathf.CeilToInt(health.Max * sap));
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
            total *= (1f + 0.08f * Stage) * (House == 2 ? 1.12f : 1f) * (TearRite ? 1.15f : 1f);
            total *= (1f + 0.01f * Bonus(AffixKind.Life) + 0.04f * Rank(TalentKind.Life)) * (Has(LegendPower.ThreeHouses) ? 1.15f : 1f);
            total *= 1f + 0.01f * Comfort;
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

        /// <summary>Fala do herói em um balão.</summary>
        public void Speak(string text)
        {
            if (hud != null) hud.Speak(transform, 2.5f, text, Hero.ResourceColor);
        }

        public void Warn(string text)
        {
            hud.Loot(text, new Color(1f, 0.55f, 0.4f));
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
                Sound.Play("nivel", 0.9f);
                Effects.Pillar(transform.position, Element.Holy, 1f);
                hud.Loot("+1 ponto de talento. Gaste no Diário, na aba HERÓI.", new Color(0.55f, 0.85f, 1f));
                if (Title != before) Effects.Burst(transform.position + Vector3.up, Element.Holy, 4f);
                for (int slot = 0; slot < Ability.Count; slot++)
                {
                    if (Ability.Levels[slot] == Level) hud.Loot("Novo poder: " + Ability.Of(Hero.Id, slot).Name + ". " + Ability.Of(Hero.Id, slot).Text, new Color(1f, 0.78f, 0.38f));
                }
                hud.Announce(Title != before ? "EVOLUÇÃO: " + Title.ToUpper() : "NÍVEL " + Level, new Color(1f, 0.8f, 0.35f));
            }
        }

        public void AddGold(int amount)
        {
            if (House == 3) amount += amount / 4;
            amount = Mathf.RoundToInt(amount * (1f + 0.01f * Bonus(AffixKind.Gold) + (Has(LegendPower.ThreeHouses) ? 0.15f : 0f)));
            Gold += amount;
            Sound.Play("moeda", 0.5f);
            Say("+" + amount + " ouro", new Color(1f, 0.8f, 0.3f), 26);
            Notify(Goal.Gold, amount);
        }

        public void AddHerbs(int amount)
        {
            Herbs += amount;
            Sound.Play("flor", 0.7f);
            Say("+" + amount + " flor-de-cinza", new Color(0.8f, 0.55f, 1f), 26);
            Notify(Goal.Herbs, amount);
        }

        public void AddShards(int amount)
        {
            Shards += amount;
            Sound.Play("estilhaco", 0.7f);
            Say("+" + amount + " estilhaço divino", new Color(0.5f, 0.8f, 1f), 26);
            Notify(Goal.Shards, amount);
        }

        public void AddPotion()
        {
            if (Potions >= MaxPotions) return;
            Potions++;
            Say("+1 frasco", new Color(1f, 0.35f, 0.35f), 26);
        }

        public void AddMaterial(MaterialKind kind, int amount)
        {
            Materials[(int)kind] += amount;
            bool tear = kind == MaterialKind.Tear;
            Sound.Play(tear ? "lagrima" : "material", tear ? 1f : 0.5f);
            Say("+" + amount + " " + Item.MaterialNames[(int)kind], tear ? new Color(0.45f, 0.85f, 1f) : new Color(0.82f, 0.76f, 0.66f), tear ? 40 : 26);
            if (tear)
            {
                hud.Loot("Lágrima de Dragão: o material mais raro. Use na forja e nos rituais.", new Color(0.45f, 0.85f, 1f));
                Notify(Goal.Tears, amount);
            }
        }

        Item Worn(ItemSlot slot)
        {
            return slot == ItemSlot.Weapon ? Weapon : slot == ItemSlot.Armor ? Armor : slot == ItemSlot.Cloth ? Cloth : Relic;
        }

        void Wear(Item item)
        {
            if (item.Slot == ItemSlot.Weapon) Weapon = item;
            else if (item.Slot == ItemSlot.Relic) Relic = item;
            else if (item.Slot == ItemSlot.Cloth) Cloth = item;
            else Armor = item;
            Recount();
            if (item.Slot == ItemSlot.Weapon && GearChanged != null) GearChanged();
        }

        /// <summary>Refaz as somas depois de trocar equipamento, talento ou atributo.</summary>
        void Recount()
        {
            Array.Clear(bonus, 0, bonus.Length);
            foreach (Item item in new[] { Weapon, Armor, Cloth, Relic })
            {
                if (item == null) continue;
                foreach (Affix affix in item.Affixes) bonus[(int)affix.Kind] += affix.Amount;
            }
            health.ChangeMax(MaxHealthNow());
        }

        // ---------- talentos ----------

        /// <summary>O degrau de cima pede três pontos no de baixo.</summary>
        public bool CanLearn(int index)
        {
            return FreePoints > 0 && Talents[index] < Talent.MaxOf(index) && (index % 3 == 0 || Talents[index - 1] >= Talent.Needed);
        }

        public void LearnTalent(int index)
        {
            if (!CanLearn(index)) return;
            Talents[index]++;
            Sound.Play("nivel", 0.5f);
            Recount();
        }

        public Recipe ForgetPrice { get { return new Recipe("", 30 * Level, 0, 0, -1, 0); } }

        public void ForgetTalents()
        {
            if (FreePoints == Level - 1 || !Pay(ForgetPrice)) return;
            Array.Clear(Talents, 0, Talents.Length);
            Sound.Play("ritual", 0.6f);
            Recount();
        }

        // ---------- atributos dos equipamentos ----------

        public Recipe RerollPrice(Item item) { return new Recipe("", 25 + 6 * Level + 30 * (int)item.Rarity, 0, (int)item.Rarity, -1, 0, 0, 0, 0, 1); }

        /// <summary>Sorteia de novo os atributos de uma peça vestida.</summary>
        public void Reroll(Item item)
        {
            if (item.Affixes.Count == 0 && item.Rarity == Rarity.Worn || !Pay(RerollPrice(item))) return;
            item.Reroll();
            Sound.Play("forja");
            Recount();
            Notify(Goal.Forge, 1);
        }

        /// <summary>Vida que volta a cada inimigo derrotado.</summary>
        public void OnKill()
        {
            if (Bonus(AffixKind.Leech) > 0) health.Heal(Mathf.CeilToInt(health.Max * 0.01f * Bonus(AffixKind.Leech)));
        }

        public void StartWar() { warUntil = Time.time + 8f; }

        /// <summary>Nome do item no chão, para o jogador saber na hora o que caiu.</summary>
        public void ShowDrop(Item item, Vector3 position)
        {
            hud.Float(item.Name, position + Vector3.up * 1.4f, Item.ColorOf(item.Rarity), item.Rarity >= Rarity.Divine ? 40 : 28);
            if (item.Rarity == Rarity.Legendary) hud.Announce("LENDÁRIO", Item.ColorOf(item.Rarity));
        }

        /// <summary>
        /// Guarda na mochila. Se for melhor que o atual, já equipa e guarda o antigo.
        /// Com a mochila cheia, o excedente vira ouro.
        /// </summary>
        public void TakeItem(Item item)
        {
            Learn(item);
            Sound.Play("item", 0.8f);
            Item current = Worn(item.Slot);
            Item spare = item;
            if (current == null || item.Score > current.Score)
            {
                Wear(item);
                spare = current;
                hud.Loot("Equipado: " + item.Name + "  (" + item.Describe() + (item.Affixes.Count > 0 ? ", " + item.AffixText.Replace("     ", ", ") : "") + ")", Item.ColorOf(item.Rarity));
            }
            else hud.Loot("Na mochila: " + item.Name, Item.ColorOf(item.Rarity));
            if (spare == null) return;
            if (BagFull) EarnGold(spare.Value);
            else Bag.Add(spare);
        }

        void Learn(Item item)
        {
            if (item.Base != null) Known.Add(item.Base.Name);
        }

        /// <summary>Peça vestida em cada parte do corpo.</summary>
        public Item Wearing(ItemSlot slot) { return Worn(slot); }

        public void Equip(Item item)
        {
            if (!Bag.Remove(item)) return;
            Sound.Play("equipar");
            Item current = Worn(item.Slot);
            Wear(item);
            if (current != null) Bag.Add(current);
        }

        /// <summary>Move entre a mochila e o baú da cidade.</summary>
        public void Store(Item item)
        {
            if (Chest.Count < ChestSize && Bag.Remove(item)) Chest.Add(item);
        }

        public void Withdraw(Item item)
        {
            if (!BagFull && Chest.Remove(item)) Bag.Add(item);
        }

        // ---------- comércio ----------

        public static readonly int[] MaterialValue = { 8, 7, 5, 14, 220 };

        public void Sell(Item item)
        {
            if (!Bag.Remove(item)) return;
            Sound.Play("troca");
            EarnGold(item.Value);
            Notify(Goal.Trade, 1);
        }

        public void SellMaterial(MaterialKind kind)
        {
            if (Materials[(int)kind] <= 0) return;
            Materials[(int)kind]--;
            Sound.Play("troca");
            EarnGold(MaterialValue[(int)kind]);
            Notify(Goal.Trade, 1);
        }

        public bool CanBuy(Offer offer)
        {
            return !offer.Sold && CanPay(offer.Price) && (offer.Item == null || !BagFull);
        }

        public void Buy(Offer offer)
        {
            if (!CanBuy(offer)) return;
            Pay(offer.Price);
            Sound.Play("troca");
            if (offer.Item != null)
            {
                Learn(offer.Item);
                Bag.Add(offer.Item);
                offer.Sold = true;
            }
            else offer.Give(this);
            Notify(Goal.Trade, 1);
        }

        // Compras não contam como coleta nas missões.
        public void EarnGold(int amount) { Gold += amount; }
        public void BuyHerbs(int amount) { Herbs += amount; }
        public void BuyShards(int amount) { Shards += amount; }

        public void GiveElixir(bool power)
        {
            if (power) PowerElixirs++;
            else StoneElixirs++;
        }

        /// <summary>Completa o que falta para pagar uma receita.</summary>
        public void Provide(Recipe price)
        {
            Gold = Mathf.Max(Gold, price.Gold);
            Herbs = Mathf.Max(Herbs, price.Herbs);
            Shards = Mathf.Max(Shards, price.Shards);
            for (int i = 0; i < Materials.Length; i++) Materials[i] = Mathf.Max(Materials[i], price.Materials[i]);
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

        /// <summary>Dá um frasco a alguém. Devolve false se não houver nenhum.</summary>
        public bool GiveAwayPotion()
        {
            if (Potions <= 0) return false;
            Potions--;
            return true;
        }

        public void DrinkPotion()
        {
            if (Potions <= 0 || Time.time < nextPotion || health.IsDead || health.Fraction >= 1f) return;
            Potions--;
            Sound.Play("frasco");
            nextPotion = Time.time + PotionCooldown;
            Heal(0.45f);
        }

        public void DrinkPowerElixir()
        {
            if (PowerElixirs <= 0 || PowerElixirActive || IsDead) return;
            PowerElixirs--;
            Sound.Play("frasco");
            powerUntil = Time.time + ElixirTime;
            hud.Loot("Elixir da Força: +30% de dano por 45 segundos", new Color(1f, 0.55f, 0.25f));
        }

        public void DrinkStoneElixir()
        {
            if (StoneElixirs <= 0 || StoneElixirActive || IsDead) return;
            StoneElixirs--;
            Sound.Play("frasco");
            stoneUntil = Time.time + ElixirTime;
            hud.Loot("Elixir de Pedra: 30% menos dano recebido por 45 segundos", new Color(0.75f, 0.78f, 0.85f));
        }

        public void StartRite() { riteUntil = Time.time + 12f; }
        public void StartDawn() { dawnUntil = Time.time + 6f; }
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

        public static Recipe WeaponPrice(int rank) { return new Recipe("", 35 + 35 * rank, 0, 1 + rank, -1, 0, 1 + rank); }
        public static Recipe ArmorPrice(int rank) { return new Recipe("", 35 + 35 * rank, 0, 1 + rank / 2, -1, 0, 1 + rank / 2, 1 + rank); }
        public static Recipe StrengthPrice(int rank) { return new Recipe("", 50 + 40 * rank, 0, 2 + rank, -1, 0, 0, 0, 1 + rank); }
        public static Recipe HeartPrice(int rank) { return new Recipe("", 20 + 20 * rank, 2 + rank, 1 + rank / 2, -1, 0, 0, 0, 1 + rank); }
        public static Recipe SapPrice(int rank) { return new Recipe("", 30 + 30 * rank, 4 + rank, 2, -1, 0, 0, 0, 0, 1 + rank / 2); }
        public static readonly Recipe BreathPrice = new Recipe("", 150, 8, 8, -1, 0, 0, 0, 5, 4);
        public static readonly Recipe PotionPrice = new Recipe("", 10, 2, 0, -1, 0);
        public static readonly Recipe ElixirPrice = new Recipe("", 15, 3, 1, -1, 0);
        public static readonly Recipe VitalityPrice = new Recipe("", 30, 5, 2, -1, 0, 0, 0, 0, 2);

        public bool CanPay(Recipe price)
        {
            if (Gold < price.Gold || Herbs < price.Herbs || Shards < price.Shards) return false;
            if (price.Trophy >= 0 && Trophies[price.Trophy] < price.TrophyCount) return false;
            for (int i = 0; i < Materials.Length; i++) if (Materials[i] < price.Materials[i]) return false;
            return true;
        }

        bool Pay(Recipe price)
        {
            if (!CanPay(price)) return false;
            Gold -= price.Gold;
            Herbs -= price.Herbs;
            Shards -= price.Shards;
            if (price.Trophy >= 0) Trophies[price.Trophy] -= price.TrophyCount;
            for (int i = 0; i < Materials.Length; i++) Materials[i] -= price.Materials[i];
            return true;
        }

        public void ForgeWeapon()
        {
            if (!Pay(WeaponPrice(WeaponRank))) return;
            WeaponRank++;
            Sound.Play("forja");
            Notify(Goal.Forge, 1);
        }

        public void ForgeArmor()
        {
            if (!Pay(ArmorPrice(ArmorRank))) return;
            ArmorRank++;
            Sound.Play("forja");
            health.ChangeMax(MaxHealthNow());
            Notify(Goal.Forge, 1);
        }

        public void TrainStrength()
        {
            if (!Pay(StrengthPrice(Strength))) return;
            Strength++;
            Sound.PlayAny(Female ? "fala_f" : "fala_m", 4);
            Notify(Goal.Forge, 1);
        }

        /// <summary>Preço de cada nível do machado e das asas. O troféu é -1 quando não pede nenhum.</summary>
        public static readonly Recipe[] Axes =
        {
            new Recipe("Ceifa-Cangas", 90, 0, 4, -1, 0, 4, 2),
            new Recipe("Fende-Sinos", 220, 0, 8, 0, 1, 8, 4),
            new Recipe("Quebra-Deuses", 480, 0, 14, 2, 1, 12, 5, 0, 5),
            new Recipe("Pranto de Dragão", 950, 0, 20, 5, 1, 16, 6, 0, 8, 3)
        };
        public static readonly Recipe[] Wings =
        {
            new Recipe("Asas de Corvo", 140, 3, 6, 0, 1, 0, 5, 5),
            new Recipe("Asas Espectrais", 300, 6, 10, 1, 1, 0, 6, 8, 5),
            new Recipe("Asas do Deus Caído", 600, 10, 16, 2, 1, 6, 8, 8, 8),
            new Recipe("Asas de Vhalgaroth", 1100, 12, 22, 5, 1, 6, 14, 10, 10, 4)
        };

        bool Build(Recipe recipe)
        {
            if (!Pay(recipe)) return false;
            Sound.Play("forja");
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

        public void RiteOfHeart()
        {
            if (!Pay(HeartPrice(HeartRites))) return;
            HeartRites++;
            health.ChangeMax(MaxHealthNow());
            FinishRite("RITUAL DO CORAÇÃO");
        }

        public void RiteOfSap()
        {
            if (SapRites >= 5 || !Pay(SapPrice(SapRites))) return;
            SapRites++;
            FinishRite("RITUAL DA SEIVA");
        }

        public void RiteOfBreath()
        {
            if (SecondBreath || !Pay(BreathPrice)) return;
            SecondBreath = true;
            FinishRite("RITUAL DO SEGUNDO FÔLEGO");
        }

        public static readonly Recipe TearPrice = new Recipe("", 400, 10, 12, -1, 0, 0, 0, 8, 6, 3);

        public void RiteOfTears()
        {
            if (TearRite || !Pay(TearPrice)) return;
            TearRite = true;
            health.ChangeMax(MaxHealthNow());
            FinishRite("RITUAL DAS LÁGRIMAS");
        }

        /// <summary>Juramento a uma das casas de Azhkar. Só acontece uma vez.</summary>
        public void Swear(int house)
        {
            if (House != 0) return;
            House = house;
            health.ChangeMax(MaxHealthNow());
            Sound.Play("missao");
            hud.Announce("JURAMENTO FEITO", new Color(1f, 0.6f, 0.3f));
            Notify(Goal.Oath, 1);
        }

        // ---------- objetos místicos ----------

        public void GiveMystic(MysticKind kind, int amount)
        {
            if (Mystics[(int)Quick] == 0) Quick = kind;
            Mystics[(int)kind] += amount;
            Known.Add(Catalog.Mystics[(int)kind].Name);
        }

        public void SpendMystic(MysticKind kind)
        {
            Mystics[(int)kind]--;
            if (Mystics[(int)kind] > 0) return;
            for (int i = 0; i < Mystics.Length; i++) if (Mystics[i] > 0) { Quick = (MysticKind)i; return; }
        }

        public void LightCandle() { luckUntil = Time.time + 90f; }

        /// <summary>Bênção de estrada ou voo: um pouco de força por um tempo.</summary>
        public void Embolden(float seconds) { powerUntil = Mathf.Max(powerUntil, Time.time + seconds); }

        /// <summary>Preço ou perigo da estrada. Nunca mata.</summary>
        public void LoseHealth(float fraction)
        {
            int amount = Mathf.Min(health.Current - 1, Mathf.RoundToInt(health.Max * fraction));
            if (amount > 0) health.TakeDamage(amount);
        }

        public bool TryPay(Recipe price)
        {
            return Pay(price);
        }

        void FinishRite(string name)
        {
            Sound.Play("ritual");
            Effects.Pillar(transform.position, Element.Spirit, 1.6f);
            Effects.Burst(transform.position + Vector3.up * 0.5f, Element.Spirit, 3f);
            hud.Announce(name, new Color(0.35f, 0.95f, 0.7f));
            Notify(Goal.Ritual, 1);
        }

        public void BrewPotion()
        {
            if (Potions >= MaxPotions || !Pay(PotionPrice)) return;
            Potions++;
            Sound.Play("frasco");
            Notify(Goal.Brew, 1);
        }

        public void BrewPowerElixir()
        {
            if (!Pay(ElixirPrice)) return;
            PowerElixirs++;
            Sound.Play("frasco");
            Notify(Goal.Brew, 1);
        }

        public void BrewStoneElixir()
        {
            if (!Pay(ElixirPrice)) return;
            StoneElixirs++;
            Sound.Play("frasco");
            Notify(Goal.Brew, 1);
        }

        public void BrewVitality()
        {
            if (!Pay(VitalityPrice)) return;
            Vitality++;
            Sound.Play("frasco");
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
            powerUntil = stoneUntil = riteUntil = shoutUntil = blessUntil = warUntil = 0f;
            health.ChangeMax(MaxHealthNow());
            health.Refill();
        }
    }
}
