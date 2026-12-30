using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Zaron
{
    /// <summary>Equipamento como fica no arquivo. A ficha completa volta do catálogo pelo nome.</summary>
    [Serializable]
    public class SavedItem
    {
        public string Base;
        public int Rarity;
        public int Power;
        public List<int> Affixes = new List<int>(), Amounts = new List<int>();
    }

    [Serializable]
    public class SavedCount
    {
        public string Name;
        public int Amount;
    }

    /// <summary>
    /// Tudo que precisa sobreviver ao fechar o jogo. Ao criar um campo novo, dê um valor padrão
    /// que funcione para quem já tem um jogo salvo.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        public int Hero;
        public bool Female;
        /// <summary>Momento em que foi salvo, para abrir a tela inicial na classe mais recente.</summary>
        public long SavedAt;

        // Jogador
        public int Level = 1, Xp, Gold, Herbs, Shards, Potions, PowerElixirs, StoneElixirs;
        public int WeaponRank, ArmorRank, Strength, Vitality, AxeRank, WingRank, HeartRites, SapRites, House, Quick;
        public bool SecondBreath, TearRite;
        public int[] Talents = new int[0];
        public int[] Materials = new int[0], Trophies = new int[0], Mystics = new int[0];
        public List<SavedItem> Worn = new List<SavedItem>(), Bag = new List<SavedItem>(), Chest = new List<SavedItem>();
        public List<string> Known = new List<string>();
        public List<SavedCount> Slain = new List<SavedCount>();

        // Feras: quais, o laço e quantos inimigos cada uma derrubou
        public bool[] Pets = new bool[0];
        public int[] Bonds = new int[0], PetKills = new int[0];
        public int Companion = -1;

        // Casa no Refúgio: lugares da grade, peças e quando cada coisa cresce de novo
        public int Wood = 40, Stone = 30;
        public List<int> HomeSpots = new List<int>(), HomePieces = new List<int>();
        public int[] HomeTimes = new int[0];

        // Mundo
        public int City, Kills, CountBest, Deepest;
        public int[] Waves = new int[0];
        public bool[] BossDown = new bool[0], BossMet = new bool[0];
        public bool TameDragon, FatePending;

        /// <summary>Aula atual com Odra. -1: nunca teve.</summary>
        public int Lesson = Tutor.Never;

        // Missões
        public int Chapter, StoryProgress, ContractsDone, LastContract = -1;
        public List<int> Reached = new List<int>();
        public List<Quest> Contracts = new List<Quest>();

        /// <summary>Copia o que couber. Assim um jogo salvo antigo aceita chefes e lugares novos.</summary>
        public static void Copy<T>(T[] from, T[] to)
        {
            if (from != null) Array.Copy(from, to, Math.Min(from.Length, to.Length));
        }
    }

    /// <summary>Um arquivo por classe, na pasta de dados do jogo. A versão anterior fica como reserva.</summary>
    public static class SaveGame
    {
        static string PathOf(HeroId hero)
        {
            return Path.Combine(Application.persistentDataPath, "zaron-" + hero.ToString().ToLowerInvariant() + ".json");
        }

        public static bool Write(SaveData data)
        {
            data.SavedAt = DateTime.UtcNow.Ticks;
            string path = PathOf((HeroId)data.Hero), fresh = path + ".novo", backup = path + ".reserva";
            try
            {
                // Escreve ao lado e só depois troca: se o jogo fechar no meio, o arquivo bom continua inteiro.
                File.WriteAllText(fresh, JsonUtility.ToJson(data));
                if (File.Exists(path))
                {
                    if (File.Exists(backup)) File.Delete(backup);
                    File.Move(path, backup);
                }
                File.Move(fresh, path);
                return true;
            }
            catch (Exception error)
            {
                Debug.LogWarning("ZARON: não foi possível salvar. " + error.Message);
                return false;
            }
        }

        /// <summary>Jogo salvo desta classe, ou null.</summary>
        public static SaveData Read(HeroId hero)
        {
            string path = PathOf(hero);
            SaveData data = Open(path, hero);
            return data != null ? data : Open(path + ".reserva", hero);
        }

        static SaveData Open(string path, HeroId hero)
        {
            try
            {
                if (!File.Exists(path)) return null;
                SaveData data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                return data != null && data.Hero == (int)hero && data.Level >= 1 ? data : null;
            }
            catch (Exception error)
            {
                Debug.LogWarning("ZARON: jogo salvo ilegível em " + path + ". " + error.Message);
                return null;
            }
        }

        public static void Erase(HeroId hero)
        {
            try
            {
                string path = PathOf(hero);
                File.Delete(path);
                File.Delete(path + ".reserva");
            }
            catch (Exception error)
            {
                Debug.LogWarning("ZARON: não foi possível apagar o jogo salvo. " + error.Message);
            }
        }
    }
}
