using System.Collections.Generic;
using UnityEngine;

namespace Zaron
{
    public enum Goal { Hollow, Penitent, Boss, Gold, Herbs, Shards, Forge, Brew, Wave, Ritual, Ysmera, Karduun, Travel, Trade, Bramorn, Nehrez, Vhalgaroth, Azhkar, Oath, Tears, Count }

    [System.Serializable]
    public class Quest
    {
        public string Title;
        public string Text;
        public string Task;
        public Goal Goal;
        public int Target;
        public int Progress;
        public int Gold, Herbs, Shards, Xp;
        /// <summary>Se for maior que zero, dá um equipamento com esta sorte.</summary>
        public float ItemLuck;
        public bool Main;

        public bool Done { get { return Progress >= Target; } }
        public string Counter { get { return Task + "  " + Mathf.Min(Progress, Target) + "/" + Target; } }

        public string RewardText
        {
            get
            {
                List<string> parts = new List<string>();
                if (Gold > 0) parts.Add(Gold + " ouro");
                if (Herbs > 0) parts.Add(Herbs + " flores");
                if (Shards > 0) parts.Add(Shards + " estilhaços");
                if (ItemLuck > 0f) parts.Add("equipamento raro");
                parts.Add(Xp + " exp.");
                return "Recompensa: " + string.Join(", ", parts.ToArray());
            }
        }
    }

    /// <summary>Uma missão da história por vez, mais dois contratos que se renovam.</summary>
    public class QuestLog
    {
        /// <summary>Missão principal na posição 0, contratos nas posições 1 e 2.</summary>
        public readonly Quest[] Active = new Quest[3];

        readonly PlayerStats stats;
        readonly Hud hud;
        readonly List<Quest> story;
        /// <summary>Marcos que só acontecem uma vez. Valem mesmo se vierem antes da missão.</summary>
        static readonly Goal[] landmarks = { Goal.Boss, Goal.Ysmera, Goal.Karduun, Goal.Bramorn, Goal.Nehrez, Goal.Vhalgaroth, Goal.Azhkar, Goal.Oath, Goal.Ritual };
        readonly HashSet<Goal> reached = new HashSet<Goal>();
        int chapter;
        int contractsDone;
        int lastContract = -1;

        public QuestLog(PlayerStats player, Hud display)
        {
            stats = player;
            hud = display;
            story = Story();
            Active[0] = story[0];
            Active[1] = NewContract();
            Active[2] = NewContract();
            stats.Progressed += Report;
        }

        public void Save(SaveData data)
        {
            data.Chapter = chapter;
            data.StoryProgress = Active[0] != null ? Active[0].Progress : 0;
            data.ContractsDone = contractsDone;
            data.LastContract = lastContract;
            foreach (Goal goal in reached) data.Reached.Add((int)goal);
            data.Contracts.Add(Active[1]);
            data.Contracts.Add(Active[2]);
        }

        public void Load(SaveData data)
        {
            chapter = data.Chapter;
            contractsDone = data.ContractsDone;
            lastContract = data.LastContract;
            foreach (int goal in data.Reached) reached.Add((Goal)goal);
            Active[0] = null;
            OpenChapter();
            if (Active[0] != null) Active[0].Progress = Mathf.Max(Active[0].Progress, data.StoryProgress);
            for (int i = 0; i < 2 && i < data.Contracts.Count; i++) Active[i + 1] = data.Contracts[i];
        }

        /// <summary>Abre a missão da história atual. Se o marco dela já passou, ela já vem cumprida.</summary>
        void OpenChapter()
        {
            if (chapter >= story.Count) return;
            Active[0] = story[chapter];
            if (reached.Contains(story[chapter].Goal)) story[chapter].Progress = story[chapter].Target;
        }

        /// <summary>Recompensas já recebidas.</summary>
        public int Claimed { get { return chapter + contractsDone; } }

        public bool AnyReady
        {
            get
            {
                foreach (Quest quest in Active) if (quest != null && quest.Done) return true;
                return false;
            }
        }

        public void Report(Goal goal, int amount)
        {
            if (amount > 0 && System.Array.IndexOf(landmarks, goal) >= 0) reached.Add(goal);
            foreach (Quest quest in Active)
            {
                if (quest == null || quest.Goal != goal || quest.Done) continue;
                // Horda é um marco, não uma soma.
                quest.Progress = goal == Goal.Wave || goal == Goal.Count ? Mathf.Max(quest.Progress, amount) : quest.Progress + amount;
                if (quest.Done) hud.Loot("Missão concluída: " + quest.Title + ". Receba no Diário.", new Color(1f, 0.82f, 0.4f));
            }
        }

        public void Claim(int slot)
        {
            Quest quest = Active[slot];
            if (quest == null || !quest.Done) return;
            Active[slot] = null;
            if (quest.Main)
            {
                chapter++;
                OpenChapter();
            }
            else
            {
                contractsDone++;
                Active[slot] = NewContract();
            }
            Sound.Play("missao");
            stats.Reward(quest.Gold, quest.Herbs, quest.Shards, quest.Xp);
            if (quest.ItemLuck > 0f) stats.TakeItem(Item.Roll(stats.Level + 1, quest.ItemLuck));
        }

        static List<Quest> Story()
        {
            return new List<Quest>
            {
                new Quest { Main = true, Title = "A Porta de Valdréa", Goal = Goal.Travel, Target = 1, Task = "Viagem pelo portal", Gold = 20, Xp = 20,
                    Text = "A cidade dorme com medo do sino. Use o portal azul ou o mapa e vá até a Catedral de Orvhal." },
                new Quest { Main = true, Title = "Cinzas no Altar", Goal = Goal.Hollow, Target = 12, Task = "Ocos derrotados", Gold = 40, Shards = 2, Xp = 40,
                    Text = "Quem rezava aqui ainda anda, mas não lembra por quê. Dê descanso aos Ocos." },
                new Quest { Main = true, Title = "O que Cresce nas Ruínas", Goal = Goal.Herbs, Target = 4, Task = "Flores-de-cinza colhidas", Gold = 30, Herbs = 3, Xp = 45,
                    Text = "A flor-de-cinza só nasce onde um deus sangrou. Colha algumas: a alquimia começa por elas." },
                new Quest { Main = true, Title = "Aço Faminto", Goal = Goal.Forge, Target = 1, Task = "Melhorias na forja", Gold = 50, Shards = 3, Xp = 60,
                    Text = "Estilhaços divinos ainda guardam força. Leve ouro e estilhaços à forja e melhore seu equipamento." },
                new Quest { Main = true, Title = "Mãos que Trocam", Goal = Goal.Trade, Target = 3, Task = "Negócios feitos", Gold = 60, Herbs = 2, Xp = 65,
                    Text = "O que os mortos largam tem comprador. Venda, compre ou troque com os comerciantes de Valdréa." },
                new Quest { Main = true, Title = "O Dízimo dos Mortos", Goal = Goal.Gold, Target = 150, Task = "Ouro recolhido", Shards = 4, Xp = 80, ItemLuck = 1.6f,
                    Text = "O dízimo ficou espalhado entre os corpos. Ninguém mais vai cobrar por ele." },
                new Quest { Main = true, Title = "A Canga", Goal = Goal.Penitent, Target = 4, Task = "Penitentes derrotados", Gold = 90, Shards = 3, Xp = 110,
                    Text = "Os Penitentes escolheram a própria canga e agora querem pôr outra em você. Quebre-as." },
                new Quest { Main = true, Title = "Fôlego de Brasa", Goal = Goal.Brew, Target = 2, Task = "Receitas preparadas", Gold = 60, Herbs = 6, Xp = 120,
                    Text = "O que vem a seguir não se vence só com força. Prepare duas receitas na alquimia." },
                new Quest { Main = true, Title = "O Sino Partido", Goal = Goal.Boss, Target = 1, Task = "Vharok derrotado", Gold = 200, Shards = 6, Xp = 260, ItemLuck = 3f,
                    Text = "Na quinta horda da Catedral de Orvhal, ele aparece. Vharok tocava o sino que acordava os deuses. Eles caíram, e ele continua tocando. Faça-o parar." },
                new Quest { Main = true, Title = "Pacto de Sangue", Goal = Goal.Ritual, Target = 1, Task = "Rituais feitos", Gold = 80, Shards = 4, Xp = 180,
                    Text = "Os menires das cidades ainda escutam. Faça um ritual em Valdréa ou Nevhara e deixe que levem um pouco do seu medo." },
                new Quest { Main = true, Title = "O Galho Faminto", Goal = Goal.Bramorn, Target = 1, Task = "Bramorn derrotado", Gold = 260, Shards = 7, Xp = 320, ItemLuck = 3f,
                    Text = "Os lenhadores entraram no Bosque de Brumeth e o bosque ficou maior. Ache Bramorn antes que ele alcance Nevhara." },
                new Quest { Main = true, Title = "A Mãe Afogada", Goal = Goal.Ysmera, Target = 1, Task = "Ysmera derrotada", Gold = 320, Shards = 9, Xp = 380, ItemLuck = 3.5f,
                    Text = "No Brejo de Lamúria, Ysmera embala os filhos que o lodo levou. Ela quer mais um. Chegue à quinta horda e acabe com o canto." },
                new Quest { Main = true, Title = "Quarenta Irmãos", Goal = Goal.Nehrez, Target = 1, Task = "Nehrez derrotada", Gold = 400, Shards = 11, Xp = 480, ItemLuck = 4f,
                    Text = "Nas Dunas de Sael, uma rainha governa só areia e guardas enterrados. Ela quer súditos novos. Recuse." },
                new Quest { Main = true, Title = "O Deus Forjado", Goal = Goal.Karduun, Target = 1, Task = "Karduun derrotado", Gold = 500, Shards = 14, Xp = 600, ItemLuck = 5f,
                    Text = "Na Garganta de Karduun, um deus se refez em ferro e brasa. O coração dele serve para forjar o que matará os outros." },
                new Quest { Main = true, Title = "Os Portões de Azhkar", Goal = Goal.Azhkar, Target = 1, Task = "Chegada a Azhkar", Gold = 150, Shards = 4, Xp = 300,
                    Text = "Com Karduun morto, a estrada do leste abriu. Vá até Azhkar, o reino dos dragões, onde o trono está vazio." },
                new Quest { Main = true, Title = "Três Estandartes", Goal = Goal.Oath, Target = 1, Task = "Juramento a uma casa", Gold = 250, Shards = 6, Xp = 350,
                    Text = "Orveth, Talmir ou Sarhen. Converse com os nobres de Azhkar e jure lealdade a uma casa. Só se jura uma vez." },
                new Quest { Main = true, Title = "O Último Pranto", Goal = Goal.Vhalgaroth, Target = 1, Task = "Vhalgaroth vencido", Gold = 700, Shards = 18, Xp = 900, ItemLuck = 7f,
                    Text = "No alto da montanha, o dragão mais velho do mundo chora. Quem trouxer as lágrimas decide quem senta no trono." },
                new Quest { Main = true, Title = "O que a Lágrima Forja", Goal = Goal.Tears, Target = 3, Task = "Lágrimas de Dragão recolhidas", Gold = 400, Shards = 12, Xp = 600, ItemLuck = 6f,
                    Text = "Uma lágrima é tristeza. Três são uma arma. Volte ao Ninho e junte mais, para as asas, o machado ou o ritual." },
                new Quest { Main = true, Title = "Estilhaços do Céu", Goal = Goal.Shards, Target = 12, Task = "Estilhaços recolhidos", Gold = 150, Herbs = 6, Xp = 240,
                    Text = "Cada estilhaço é um pedaço de um deus. Junte o bastante e talvez ouça o que eles tentaram dizer." },
                new Quest { Main = true, Title = "A Décima Badalada", Goal = Goal.Wave, Target = 10, Task = "Horda vencida em um lugar", Gold = 300, Shards = 8, Xp = 400, ItemLuck = 4f,
                    Text = "O sino toca de novo, mais fundo. Fique de pé até a décima horda e veja quem responde." },
                new Quest { Main = true, Title = "O Deus que Contava", Goal = Goal.Count, Target = 1, Task = "Contagem vencida", Gold = 400, Shards = 10, Xp = 600, ItemLuck = 6f,
                    Text = "Os obeliscos do oeste da cidade acordaram. Zaron quer terminar a conta que deixou aberta. Vença uma Contagem." },
                new Quest { Main = true, Title = "Até Perder a Conta", Goal = Goal.Count, Target = 10, Task = "Maior contagem vencida", Gold = 2000, Shards = 40, Xp = 4000, ItemLuck = 10f,
                    Text = "Ninguém passou da décima Contagem. Nem ele." }
            };
        }

        Quest NewContract()
        {
            int kind = Random.Range(0, 5);
            if (kind == lastContract) kind = (kind + 1) % 5;
            lastContract = kind;
            int tier = 1 + contractsDone / 2;
            Quest quest;
            switch (kind)
            {
                case 0:
                    quest = new Quest { Title = "Contrato: Praga de Ocos", Goal = Goal.Hollow, Target = 10 + 4 * tier, Task = "Ocos derrotados", Text = "Eles chegaram perto demais das casas. Pagam por cabeça.", Shards = 1 };
                    break;
                case 1:
                    quest = new Quest { Title = "Contrato: Herbanário Aflito", Goal = Goal.Herbs, Target = 3 + tier, Task = "Flores-de-cinza colhidas", Text = "Há doentes na estrada, e a cura cresce aqui dentro.", Herbs = 2 };
                    break;
                case 2:
                    quest = new Quest { Title = "Contrato: Fome de Estilhaços", Goal = Goal.Shards, Target = 3 + tier, Task = "Estilhaços recolhidos", Text = "Um colecionador sem nome paga bem e não faz perguntas.", Gold = 40 };
                    break;
                case 3:
                    quest = new Quest { Title = "Contrato: Dívida Antiga", Goal = Goal.Gold, Target = 60 + 50 * tier, Task = "Ouro recolhido", Text = "Recupere o que os mortos levaram. Sua parte está garantida.", Shards = 2 };
                    break;
                default:
                    quest = new Quest { Title = "Contrato: Quebra-Cangas", Goal = Goal.Penitent, Target = 1 + tier, Task = "Penitentes derrotados", Text = "Um Penitente matou três caçadores. Vingue os três.", Shards = 2 };
                    break;
            }
            quest.Gold += 20 + 15 * tier;
            quest.Xp = 30 + 25 * tier;
            if (tier >= 3) quest.ItemLuck = 1.5f;
            return quest;
        }
    }
}
