using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Zaron
{
    /// <summary>
    /// Odra, a mestra dos iniciantes. Recebe quem começa um jogo novo, ensina uma coisa por vez e só segue
    /// quando o jogador faz. Uma luz mostra o caminho. Quem já sabe jogar pode recusar, pular ou voltar depois.
    /// Para criar uma aula, acrescente outra em Lessons: a ordem da lista é a ordem do ensino.
    /// </summary>
    public class Tutor : MonoBehaviour
    {
        /// <summary>Nunca teve aula. De 0 em diante é a aula atual; igual ao total, terminou.</summary>
        public const int Never = -1;
        const string Name = "Odra, a mestra", Voice = "f";
        static readonly Vector3 Yard = new Vector3(-9.6f, 0f, -1.6f);
        static readonly Vector3[] dummySpots = { new Vector3(-10.8f, 0f, 0.4f), new Vector3(-12f, 0f, -2.2f), new Vector3(-8.6f, 0f, -3.4f) };

        class Lesson
        {
            public string Title;
            /// <summary>O que fazer, já com as teclas certas para o aparelho.</summary>
            public Func<string> Text;
            /// <summary>Linha no topo da tela enquanto o Diário está aberto.</summary>
            public string Menu;
            /// <summary>O que ela diz quando dá certo.</summary>
            public string Praise;
            public Action Begin;
            public Func<bool> Done;
            /// <summary>Para onde a luz leva, ou null.</summary>
            public Func<Vector3?> Target;
            /// <summary>Só dá para fazer na cidade.</summary>
            public bool City;
        }

        ArenaGame game;
        GameInput input;
        PlayerController player;
        PlayerStats stats;
        Hud hud;
        Journal journal;
        TalkBox talk;
        List<Lesson> lessons;

        public int Step { get; private set; }
        public bool Active { get { return Step >= 0 && Step < lessons.Count; } }
        public int Total { get { return lessons.Count; } }

        // O que mudou desde o começo da aula.
        int kills, skills, powers, dodges, potions, forged, brewed, waves, pieces;
        Item gift;
        float wisp;

        RectTransform panel, strip;
        Text title, body, count, stripText;
        GameObject ring, beam;

        public void Setup(ArenaGame arena, GameInput gameInput, PlayerController hero, PlayerStats heroStats, Hud display, Journal book, TalkBox box, int step)
        {
            game = arena;
            input = gameInput;
            player = hero;
            stats = heroStats;
            hud = display;
            journal = book;
            talk = box;
            lessons = Lessons();
            Step = Mathf.Clamp(step, Never, lessons.Count);
            stats.Progressed += OnProgress;

            Transform root = Ui.CreateCanvas(new GameObject("Painel da aula"), 1);
            root.SetParent(transform, false);
            panel = Ui.Panel("Aula", root, Vector2.one, new Vector2(-256f, -404f), new Vector2(472f, 264f));
            Vector2 top = new Vector2(0.5f, 1f);
            title = Ui.Text("Título da aula", panel, 24, top, new Vector2(0f, -36f), new Vector2(424f, 34f), TextAnchor.UpperLeft);
            title.color = Ui.Gold;
            body = Ui.Text("Texto da aula", panel, 21, top, new Vector2(0f, -134f), new Vector2(424f, 158f), TextAnchor.UpperLeft);
            count = Ui.Text("Número da aula", panel, 18, new Vector2(0f, 0f), new Vector2(110f, 36f), new Vector2(170f, 30f), TextAnchor.MiddleLeft);
            count.color = Ui.Dim;
            Ui.AddButton("PULAR", panel, new Vector2(1f, 0f), new Vector2(-84f, 38f), new Vector2(120f, 42f), 18, delegate { Finish(false); });

            Transform over = Ui.CreateCanvas(new GameObject("Dica da aula"), 11);
            over.SetParent(transform, false);
            strip = Ui.Image("Faixa", over, new Color(0.05f, 0.04f, 0.035f, 0.96f), null).rectTransform;
            Ui.Place(strip, top, new Vector2(0f, -24f), new Vector2(1420f, 46f));
            stripText = Ui.Text("Dica", strip, 23, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1390f, 42f), TextAnchor.MiddleCenter);
            stripText.color = Ui.Gold;

            ring = Effects.Pool("Lugar da aula", transform, 1.7f, new Color(1f, 0.62f, 0.24f, 0.55f));
            beam = Effects.Beam("Luz da aula", transform, 4.5f, 0.7f, new Color(1f, 0.70f, 0.34f, 0.32f));
            Refresh();
            if (Active) Begin();
        }

        // ---------- as aulas ----------

        string Say(string desktop, string touch) { return input.UsingTouch ? touch : desktop; }
        string Hall(string text) { return Say(text + " [M abre o Diário]", text); }

        List<Lesson> Lessons()
        {
            Func<Vector3?> yard = delegate { return Yard; }, none = delegate { return null; };
            Func<Vector3?> gate = delegate { return new Vector3(-6.6f, 0f, 7.3f); };
            return new List<Lesson>
            {
                new Lesson { Title = "Andar", City = true, Target = yard, Praise = "Pé na frente do outro. Muitos param por aí.",
                    Text = delegate { return Say("Segure o botão esquerdo do mouse no chão, ou use W A S D. Siga a luz até os bonecos de palha.", "Arraste o dedo no lado esquerdo da tela. Siga a luz até os bonecos de palha."); },
                    Begin = delegate { SpawnDummies(1); }, Done = delegate { return Flat(Yard) < 2.4f; } },
                new Lesson { Title = "Atacar", City = true, Target = NearestDummy, Praise = "Ele mereceu. Me olhou torto a semana inteira.",
                    Text = delegate { return Say("Segure o botão esquerdo em cima do boneco até ele cair.", "Chegue perto do boneco e segure ATACAR até ele cair."); },
                    Begin = delegate { SpawnDummies(1); }, Done = delegate { return kills >= 1; } },
                new Lesson { Title = "Magias da sua classe", City = true, Target = NearestDummy, Praise = "Bonito. Só não faça isso perto da minha lenha.",
                    Text = delegate { return Say("Botão direito usa " + stats.Hero.SkillName + ". A tecla R usa " + stats.Hero.PowerName + ".", "Toque nos botões " + stats.Hero.SkillName + " e " + stats.Hero.PowerName + ".") + " Elas gastam o globo da direita. Use as duas: " + (Mathf.Min(1, skills) + Mathf.Min(1, powers)) + " de 2."; },
                    Begin = delegate { SpawnDummies(3); }, Done = delegate { return skills > 0 && powers > 0; } },
                new Lesson { Title = "Esquivar", City = true, Target = none, Praise = "Quem esquiva envelhece. Olhe para mim.",
                    Text = delegate { return Say("Aperte Espaço enquanto anda.", "Toque em ESQUIVA enquanto anda.") + " Durante a esquiva, nada acerta você. Círculo vermelho no chão quer dizer: saia daí. " + Mathf.Min(2, dodges) + " de 2."; },
                    Done = delegate { return dodges >= 2; } },
                new Lesson { Title = "Curar", City = true, Target = none, Praise = "Tem gosto de meia, mas funciona.",
                    Text = delegate { return "Dei um tapa em você. É pedagógico. " + Say("Aperte Q", "Toque em FRASCO") + " para beber um frasco e recuperar a vida, o globo vermelho."; },
                    Begin = delegate { ClearDummies(); if (stats.Potions == 0) stats.AddPotion(); potions = stats.Potions; Slap(); }, Done = delegate { return stats.Potions < potions; } },
                new Lesson { Title = "Mochila", Target = none, Praise = "Ficou bem em você. Ficava melhor em mim.",
                    Text = delegate { return "Pus um presente na sua mochila. " + Say("Aperte B", "Toque em MOCHILA") + ", escolha o item e toque em EQUIPAR."; },
                    Menu = "Aula: toque no item novo e depois em EQUIPAR. A cor da borda mostra a raridade.",
                    Begin = Gift, Done = delegate { return gift == null || !stats.Bag.Contains(gift); } },
                new Lesson { Title = "Forja", City = true, Target = delegate { return new Vector3(5.2f, 0f, 5.2f); }, Praise = "Aço bom perdoa erro de gente nova.",
                    Text = delegate { return "Siga a luz até o ferreiro e " + Say("aperte F", "toque no botão") + ". Veja as mercadorias, abra FORJA e afie sua arma. Já paguei."; },
                    Menu = "Aula: abra FORJA e toque em MELHORAR na linha Afiar arma.",
                    Begin = delegate { stats.Provide(PlayerStats.WeaponPrice(stats.WeaponRank)); }, Done = delegate { return forged > 0; } },
                new Lesson { Title = "Alquimia", City = true, Target = delegate { return new Vector3(-2.6f, 0f, 7.6f); }, Praise = "Guarde. Você vai precisar antes do que pensa.",
                    Text = delegate { return "Flores-de-cinza viram remédio. Fale com a alquimista e abra ALQUIMIA, ou abra essa aba no Diário. Prepare uma receita."; },
                    Menu = "Aula: abra ALQUIMIA e toque em PREPARAR.",
                    Begin = delegate { stats.Provide(stats.Potions < PlayerStats.MaxPotions ? PlayerStats.PotionPrice : PlayerStats.ElixirPrice); }, Done = delegate { return brewed > 0; } },
                new Lesson { Title = "Viajar", Target = delegate { return game.Region.City ? gate() : null; }, Praise = "",
                    Text = delegate { return "Agora é de verdade. Vá até o portal azul, " + Say("aperte F", "toque em Usar o portal") + " e escolha a Catedral de Orvhal."; },
                    Menu = "Aula: escolha a Catedral de Orvhal na lista e toque em VIAJAR.",
                    Done = delegate { return Wild; } },
                new Lesson { Title = "A primeira horda", Target = delegate { return game.Region.City ? gate() : null; }, Praise = "Todos de pé? Só você? Serve.",
                    Text = delegate { return Wild ? "Derrote todos. Eles brilham antes de bater: é a hora de esquivar. Passe por cima do que cair para pegar. A cada cinco hordas vem um chefe." : "Volte pelo portal à Catedral de Orvhal e vença uma horda."; },
                    Menu = "Aula: escolha a Catedral de Orvhal na lista e toque em VIAJAR.",
                    Done = delegate { return waves > 0; } },
                new Lesson { Title = "Recompensas", Target = none, Praise = "Trabalho feito é trabalho pago. Cobre sempre.",
                    Text = delegate { return Hall("Você cumpriu uma missão. Abra o DIÁRIO em MISSÕES e toque em RECEBER."); },
                    Menu = "Aula: na aba MISSÕES, toque em RECEBER na missão cumprida.",
                    Done = delegate { return game.Quests.Claimed > 0; } },
                new Lesson { Title = "Talentos", Target = none, Praise = "Escolheu bem. Eu diria isso de qualquer um.",
                    Text = delegate { return Hall("Cada nível dá um ponto. No DIÁRIO, abra HERÓI, escolha um dos três caminhos da direita e toque em APRENDER."); },
                    Menu = "Aula: abra HERÓI, toque em " + Talent.PathOf(stats.Hero.Id, 0) + ", " + Talent.PathOf(stats.Hero.Id, 1) + " ou " + Talent.PathOf(stats.Hero.Id, 2) + " e depois em APRENDER.",
                    Begin = delegate { if (stats.FreePoints == 0 && !Learned) stats.AddXp(stats.XpToNext - stats.Xp); }, Done = delegate { return Learned; } },
                new Lesson { Title = "Sua casa", Target = none, Praise = "",
                    Text = delegate { return "Você tem um lugar só seu, o Refúgio. " + Say("Aperte H", "Toque em CASA") + " sem inimigos por perto. Se eles não derem sossego, volte antes à cidade pelo MAPA."; },
                    Menu = "Aula: escolha Valdréa e toque em VIAJAR. Depois, use CASA.",
                    Done = delegate { return game.AtHome; } },
                new Lesson { Title = "Construir", Target = delegate { return game.AtHome && Flat(Vector3.zero) > 9f ? new Vector3(0f, 0f, -6f) : (Vector3?)null; }, Praise = "Uma parede! Faltam três e um teto.",
                    Text = delegate { return !game.AtHome ? "Volte para casa: " + Say("tecla H.", "botão CASA.") : Flat(Vector3.zero) > 9f ? "Siga a luz até o meio da clareira. É lá que a casa fica." : Say("Aperte G, escolha uma peça e clique no chão para colocar. R gira e o botão direito retira.", "Toque em CONSTRUIR, escolha uma peça e use ATACAR para colocar.") + " Cômodo fechado com porta, luz, mesa e cama atrai moradores."; },
                    Begin = delegate { pieces = game.Home.Placed.Count; }, Done = delegate { return game.Home.Placed.Count > pieces; } },
                new Lesson { Title = "A última conversa", Target = delegate { return game.Region.City ? Places.MentorSpot : (Vector3?)null; }, Praise = "",
                    Text = delegate { return game.Region.City ? "Venha falar comigo. Falta contar das feras e do Submundo." : "Volte à cidade e fale comigo. " + (game.AtHome ? "O botão SAIR leva até lá." : "Use o MAPA."); },
                    Menu = "Aula: escolha Valdréa e toque em VIAJAR.",
                    Done = delegate { return false; } }
            };
        }

        bool Wild { get { return !game.Region.City && !game.AtHome; } }
        bool Learned { get { return stats.FreePoints < stats.Level - 1; } }

        void Begin()
        {
            kills = skills = powers = dodges = forged = brewed = waves = 0;
            player.Skills = player.Powers = player.Dodges = 0;
            gift = null;
            if (lessons[Step].Begin != null) lessons[Step].Begin();
        }

        /// <summary>Passa à próxima aula. Quem pulou não ganha experiência nem elogio.</summary>
        void Finish(bool learned)
        {
            if (!Active) return;
            Lesson lesson = lessons[Step];
            Step++;
            if (learned)
            {
                Sound.Play("missao", 0.7f);
                stats.AddXp(6);
                hud.Float("Aula cumprida", stats.transform.position + Vector3.up * 2.3f, Ui.Gold, 32);
                if (lesson.Praise != "") hud.Loot("Odra: " + lesson.Praise, Ui.Parchment);
            }
            if (Active) Begin();
            else ClearDummies();
            Refresh();
            game.Save();
        }

        void OnProgress(Goal goal, int amount)
        {
            if (amount <= 0) return;
            if (goal == Goal.Forge) forged++;
            else if (goal == Goal.Brew) brewed++;
        }

        public void WaveWon() { waves++; }
        public void DummyDown() { kills++; }

        // ---------- bonecos, tapa e presente ----------

        void SpawnDummies(int wanted)
        {
            if (!game.Region.City) return;
            int standing = 0;
            foreach (EnemyAI enemy in EnemyAI.Alive) if (enemy.Kind == EnemyKind.Dummy) standing++;
            for (int i = 0; i < dummySpots.Length && standing < wanted; i++)
            {
                if (EnemyAI.Nearest(dummySpots[i], 0.8f) != null) continue;
                game.PlaceDummy(dummySpots[i]);
                standing++;
            }
        }

        void ClearDummies()
        {
            foreach (EnemyAI enemy in EnemyAI.Snapshot())
            {
                if (enemy.Kind != EnemyKind.Dummy) continue;
                Effects.Dust(enemy.transform.position, 0.9f, 10);
                enemy.gameObject.SetActive(false);
                Destroy(enemy.gameObject);
            }
        }

        Vector3? NearestDummy()
        {
            EnemyAI dummy = EnemyAI.Nearest(stats.transform.position, 60f);
            return dummy != null && dummy.Kind == EnemyKind.Dummy ? dummy.transform.position : (Vector3?)null;
        }

        void Slap()
        {
            stats.Health.Lose(Mathf.RoundToInt(stats.Health.Max * 0.45f));
            hud.HurtFlash();
            Sound.Play("impacto", 0.5f);
        }

        /// <summary>Um equipamento melhor que o atual, direto na mochila para ele mesmo vestir.</summary>
        void Gift()
        {
            if (stats.BagFull) return; // já tem o que vestir: a aula passa sozinha
            for (int i = 0; i < 60; i++)
            {
                gift = Item.Roll(stats.Level + 1, 3f);
                Item worn = stats.Wearing(gift.Slot);
                if (worn == null || gift.Score > worn.Score) break;
            }
            stats.Bag.Add(gift);
            Sound.Play("item", 0.8f);
        }

        // ---------- a cada quadro ----------

        void Update()
        {
            if (lessons == null) return;
            bool playing = Active && !stats.IsDead && !talk.IsOpen;
            panel.gameObject.SetActive(playing && !journal.IsOpen);
            string hint = Active ? lessons[Step].Menu : null;
            strip.gameObject.SetActive(playing && journal.IsOpen && hint != null);
            if (!playing)
            {
                Mark(null);
                return;
            }
            stripText.text = hint;
            skills = player.Skills;
            powers = player.Powers;
            dodges = player.Dodges;

            Lesson lesson = lessons[Step];
            bool away = lesson.City && !game.Region.City;
            if (!away) Assist();
            body.text = away ? "Esta aula é na cidade. " + (game.AtHome ? "Use SAIR para voltar." : "Volte pelo MAPA.") : lesson.Text();
            Mark(away || journal.IsOpen ? null : lesson.Target());
            if (!away && lesson.Done()) Finish(true);
        }

        /// <summary>Mantém a aula possível: bonecos em pé, energia cheia e o tapa em dia.</summary>
        void Assist()
        {
            if (Time.timeScale == 0f) return;
            string now = lessons[Step].Title;
            if (now == "Atacar" && kills == 0) SpawnDummies(1);
            else if (now == "Magias da sua classe")
            {
                SpawnDummies(1);
                stats.AddFury(60f * Time.deltaTime);
            }
            else if (now == "Curar" && stats.Health.Fraction >= 1f) Slap();
        }

        /// <summary>Marca o destino e solta uma chama que anda na frente do jogador.</summary>
        void Mark(Vector3? target)
        {
            bool shown = target != null;
            ring.SetActive(shown);
            beam.SetActive(shown);
            if (!shown || Time.timeScale == 0f) return;
            Vector3 place = target.Value;
            place.y = 0f;
            ring.transform.position = place + Vector3.up * 0.1f;
            beam.transform.position = place;
            Vector3 way = place - stats.transform.position;
            way.y = 0f;
            float distance = way.magnitude;
            if (distance < 2.2f) return;
            wisp += Time.deltaTime * 24f;
            while (wisp > 1f)
            {
                wisp -= 1f;
                float ahead = Mathf.Min(distance, 2.2f + 0.7f * Mathf.Sin(Time.time * 2.4f));
                Vector3 spot = stats.transform.position + way / distance * ahead + Vector3.up * (1.05f + 0.16f * Mathf.Sin(Time.time * 5f));
                Effects.Trail(spot, Element.Holy, 0.42f);
            }
        }

        float Flat(Vector3 point)
        {
            Vector3 offset = point - stats.transform.position;
            offset.y = 0f;
            return offset.magnitude;
        }

        void Refresh()
        {
            if (!Active) return;
            title.text = lessons[Step].Title;
            count.text = "Aula " + (Step + 1) + " de " + lessons.Count;
        }

        // ---------- conversas ----------

        /// <summary>Boas-vindas de um jogo novo.</summary>
        public void Welcome() { talk.Open(Hello()); }

        Talk Hello()
        {
            Talk story = Choice(new Talk(Name, Voice, "Os deuses caíram, todos na mesma noite. Quem rezava virou Oco: anda, morde e não lembra o próprio nome. Alguém precisa ir lá fora dar descanso a eles. Hoje, esse alguém é você."));
            Talk hello = new Talk(Name, Voice, "Calma, calma. Abaixe isso antes que fure alguém. Sou Odra. Ensinei metade dos heróis desta praça a lutar. A outra metade não quis aula, e agora eu cuido das flores deles.");
            return Choice(hello).Ask("O que aconteceu aqui?", story);
        }

        Talk Choice(Talk line)
        {
            return line.Do("Quero aprender a jogar.", delegate { Start(0); }).Do("Já sei me virar.", Decline);
        }

        void Start(int step)
        {
            Step = step;
            Begin();
            Refresh();
            game.Save();
        }

        void Decline()
        {
            Step = lessons.Count;
            ClearDummies();
            hud.Loot("Odra: Se mudar de ideia, fico aqui na praça. Eu sempre fico.", Ui.Parchment);
            game.Save();
        }

        /// <summary>Quando o jogador fala com ela na praça.</summary>
        public Talk Conversation()
        {
            if (Active && Step == lessons.Count - 1) return Farewell();
            if (Active)
            {
                return new Talk(Name, Voice, "Estamos na aula \"" + lessons[Step].Title + "\". " + lessons[Step].Text())
                    .Do("Vou fazer isso.", null).Ask("Tenho uma dúvida.", Doubts()).Do("Quero começar de novo.", delegate { Start(0); }).Do("Chega de aulas por hoje.", Decline);
            }
            return new Talk(Name, Voice, Step == Never ? "Já vi você passar correndo umas dez vezes. Quer que eu mostre como se faz, ou vai continuar aprendendo a apanhar?" : "De volta? Ótimo. Quem pergunta vive mais do que quem adivinha.")
                .Ask("Tenho uma dúvida.", Doubts()).Do("Quero ter as aulas desde o começo.", delegate { Start(0); }).Do("Até logo.", null);
        }

        Talk Doubts()
        {
            Talk first = new Talk(Name, Voice, "Pergunte. Só não pergunte a minha idade."), second = new Talk(Name, Voice, "O que mais quer saber?");
            Answer(first, first, "Como luto melhor?", "Eles brilham antes de bater: esquive nessa hora. Grandalhões marcam o chão de vermelho. Use as magias quando houver vários juntos, e guarde um frasco para o fim, não para o começo.");
            Answer(first, first, "Como fico mais forte?", "Quatro jeitos. Vista os itens que caem, gaste os pontos de talento na aba HERÓI, melhore arma e armadura na FORJA e faça rituais no círculo de pedras para ganhar vida. Faça um pouco de cada.");
            Answer(first, first, "Para que serve cada loja?", "Ferreiro: forja, machados e asas. Alquimista: frascos e elixires. As tendas vendem armas, armaduras, roupas, artefatos e objetos místicos. Todos compram o que você não quer. E o baú guarda 40 peças.");
            first.Ask("Outras dúvidas.", second);
            Answer(second, second, "Como consigo uma fera?", BeastText);
            Answer(second, second, "Como faço minha casa?", "Vá ao Refúgio pelo botão CASA e toque em CONSTRUIR. Ponha piso, cerque com paredes e uma porta, e o telhado aparece. Com luz, mesa e cama, alguém vem morar e junta presentes. Madeira vem das árvores de lá e das hordas.");
            Answer(second, second, "O que é o Submundo?", RiftText);
            second.Do("Era só isso.", null);
            return first;
        }

        static void Answer(Talk from, Talk back, string question, string answer)
        {
            from.Ask(question, new Talk(Name, Voice, answer).Ask("Tenho outra dúvida.", back).Do("Obrigado, mestra.", null));
        }

        const string BeastText = "Às vezes uma fera rara aparece no meio da horda. Bata até ela cansar e deitar, chegue perto e dê o que ela pede. Ela luta ao seu lado, cresce com as vitórias e muda de forma três vezes. A lista fica em HERÓI, na aba FERAS.";
        const string RiftText = "Um buraco que os deuses deixaram. Fendas se abrem depois das hordas, e sempre depois de um chefe. Lá embaixo há um guardião e um cofre em cada camada. Vá com frascos cheios. Se cair, você volta para a cidade.";

        /// <summary>Última aula: feras, Submundo e o presente de formatura.</summary>
        Talk Farewell()
        {
            Talk end = new Talk(Name, Voice, "Acabou. Não tenho mais nada para ensinar, só para resmungar. Tome, é seu. E volte inteiro: detesto plantar flor.").Do("Obrigado, mestra Odra.", Graduate);
            Talk rift = new Talk(Name, Voice, RiftText).Ask("Entendi. E agora?", end);
            Talk beasts = new Talk(Name, Voice, BeastText).Ask("E o Submundo?", rift);
            return new Talk(Name, Voice, "Olhe só, voltou com todos os dedos. Faltam duas coisas que ninguém descobre sozinho sem se machucar.").Ask("Estou ouvindo.", beasts).Do("Preciso de um minuto.", null);
        }

        void Graduate()
        {
            Step = lessons.Count;
            Sound.Play("missao");
            Effects.Pillar(stats.transform.position, Element.Holy, 1.4f);
            hud.Announce("APRENDIZADO COMPLETO", Ui.Gold);
            stats.Reward(120, 4, 3, 40);
            stats.AddPotion();
            stats.AddPotion();
            stats.TakeItem(Item.Roll(stats.Level + 1, 6f));
            game.Save();
        }
    }
}
