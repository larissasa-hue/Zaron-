using System.Collections.Generic;
using UnityEngine;

namespace Zaron
{
    /// <summary>Todas as conversas do jogo: comerciantes, cronistas, bardos, nobres, chefes e encontros de estrada.</summary>
    public static class Dialogues
    {
        // ---------- cidade ----------

        /// <summary>Conversa com um comerciante, antes de ver as mercadorias.</summary>
        public static Talk Merchant(int index, ArenaGame game)
        {
            Shop shop = game.Shops[index];
            string[] text = ShopWords(shop.Kind);
            Talk again = null;
            Talk start = new Talk(shop.Name, shop.Voice, text[Random.Range(0, 2)]);
            Talk work = new Talk(shop.Name, shop.Voice, text[2]);
            Talk news = new Talk(shop.Name, shop.Voice, Rumor(game));
            again = work;
            start.Do("Quero ver as mercadorias.", delegate { game.OpenMenu("LOJA:" + index); }).Ask("Fale do seu trabalho.", again).Ask("Alguma notícia?", news).Do("Até logo.", null);
            foreach (Talk line in new[] { work, news }) line.Do("Quero ver as mercadorias.", delegate { game.OpenMenu("LOJA:" + index); }).Do("Até logo.", null);
            return start;
        }

        /// <summary>Duas saudações e uma fala sobre o ofício.</summary>
        static string[] ShopWords(Shop.Trade kind)
        {
            switch (kind)
            {
                case Shop.Trade.Smith: return new[] { "Cuidado com a faísca. O que vai ser hoje?", "Se quebrou, eu conserto. Se nunca quebrou, você não está usando direito.", "Ferro negro só amolece com raiva. Traga ferro, couro e estilhaços, e eu faço asas, machados e o que mais você tiver coragem de carregar." };
                case Shop.Trade.Potions: return new[] { "Não toque no vidro azul. Nem no verde. Melhor não tocar em nada.", "Você está pálido. Ótimo para os negócios.", "A flor-de-cinza nasce onde um deus sangrou. Eu só coloco água, fogo e um pouco de paciência. A cura é deles, não minha." };
                case Shop.Trade.Materials: return new[] { "Tudo aqui já foi de alguém. Ninguém voltou para reclamar.", "Osso, couro, ferro. Escolha, mas não cheire.", "Vou aos campos de manhã, quando os mortos estão cansados. Se algum dia vir uma lágrima de dragão, não me venda. Guarde. Coisa assim muda uma vida." };
                case Shop.Trade.Relics: return new[] { "Ah, mãos novas para coisas antigas.", "Cada peça tem uma história. Metade delas é verdade.", "Um artefato escolhe o dono. Eu só fico no meio e cobro pela apresentação." };
                case Shop.Trade.Weapons: return new[] { "Pegue. Sinta o peso. Agora imagine alguém correndo na sua direção.", "Lâmina boa não faz barulho. Quem faz é o outro.", "Eu não faço as armas, eu escolho. De cada dez, uma presta. As outras nove eu vendo para quem não perguntou isso." };
                case Shop.Trade.Armors: return new[] { "Tire as medidas antes da briga. Depois fica mais difícil.", "Bonita, não é? Só tem um furo, e já fechei.", "Quem compra arma quer matar. Quem compra armadura quer voltar para casa. Eu prefiro os meus clientes." };
                case Shop.Trade.Clothes: return new[] { "Com essas botas? Meu bem, sente-se. Vamos resolver isso.", "Roupa leve, pé ligeiro, vida comprida.", "Todo mundo pensa em aço. Mas quem corre melhor apanha menos, e isso ninguém escreve nas canções." };
                case Shop.Trade.Mystics: return new[] { "Não abra o frasco. Não sopre o chifre. Pode olhar.", "Você sonhou com esta tenda. Todos sonham.", "São objetos que se gastam. Um uso, um milagre, fim. Deixe o seu preferido no atalho e chame por ele quando tudo der errado." };
                case Shop.Trade.Rarities: return new[] { "Não é uma loja. É uma coleção que, com muita dor, eu divido.", "Fale baixo. As peças estão ouvindo.", "Tenho sempre uma peça lendária. Uma só, e cara. Existem nove no mundo, e eu já tive sete. Não me olhe assim, eu precisava comer." };
                default: return new[] { "Troco, compro, vendo, esqueço de onde veio.", "Você tem cara de quem carrega peso demais. Eu ajudo.", "Um dia eu tive uma loja com porta. A porta foi o que durou menos." };
            }
        }

        static string Rumor(ArenaGame game)
        {
            if (!game.IsDown(EnemyKind.Vharok)) return "O sino de Orvhal toca sem ninguém na corda. Dizem que Vharok aparece depois da quarta leva de mortos. Quando ele levantar os braços, afaste-se dos Ocos.";
            if (!game.IsDown(EnemyKind.Bramorn)) return "Os lenhadores não voltaram do Bosque de Brumeth. Há um xamã lá dentro com galhos na cabeça. Só que não é um chapéu.";
            if (!game.IsDown(EnemyKind.Ysmera)) return "No Brejo de Lamúria uma mulher canta para a água. Se ela lançar o anel de almas, procure o vão entre elas e atravesse.";
            if (!game.IsDown(EnemyKind.Nehrez)) return "A areia das Dunas de Sael anda para cima do poente. Quer dizer que Nehrez acordou, e ela nunca gostou de visitas.";
            if (!game.IsDown(EnemyKind.Karduun)) return "O ferro anda quente demais este mês. É Karduun respirando lá na Garganta. Não fique parado perto dele: o fogo nasce no chão.";
            if (!game.IsDown(EnemyKind.Vhalgaroth)) return "Azhkar abriu os portões. Três casas querem o mesmo trono, e em cima da montanha um dragão chora. As lágrimas dele valem mais que o trono.";
            return "Você matou um deus, duas rainhas e fez um dragão chorar. A notícia agora é você.";
        }

        public static Talk Chronicler(ArenaGame game)
        {
            string name = game.Region.Id == RegionId.Nevhara ? "Ilva, a cronista" : game.Region.Id == RegionId.Azhkar ? "Teodric, o cronista do trono" : "Aurel, o cronista";
            string voice = game.Region.Id == RegionId.Nevhara ? "f" : "m";
            Talk start = new Talk(name, voice, game.Quests.AnyReady ? "Você terminou alguma coisa, dá para ver no seu rosto. Venha, vamos escrever e acertar as contas." : "Escrevo o que você faz e invento só o necessário. O que quer saber?");
            Talk fall = new Talk(name, voice, "Os deuses caíram há cem anos, todos na mesma noite. Ninguém sabe quem os empurrou. Onde bateram, o chão ficou marcado, e os pedaços deles ainda brilham. Os Ocos são quem estava rezando naquela hora.");
            Talk who = new Talk(name, voice, "Zaron era o deus que contava os outros. Quando a contagem não fechou, ele riscou o próprio nome. É por isso que ninguém reza para ele. E é por isso que todos têm medo.");
            fall.Ask("Quem era Zaron?", who).Do("Obrigado.", null);
            who.Do("Obrigado.", null);
            return start.Do("Ver minhas missões.", delegate { game.OpenMenu("MISSÕES"); }).Ask("Como os deuses caíram?", fall).Do("Abrir o Códice.", delegate { game.OpenMenu("CÓDICE"); }).Do("Até logo.", null);
        }

        public static Talk Bard(ArenaGame game)
        {
            const string name = "Leofric, o bardo";
            Talk start = new Talk(name, "m", "Uma moeda por uma canção, duas para eu parar. Ou uma história, que é de graça.");
            Talk dragon = new Talk(name, "m", "Quando os deuses caíram, os dragões voaram até eles para ajudar. Chegaram tarde. Só um voltou, e desde então ele chora. Onde a lágrima cai, o ferro aprende a cortar qualquer coisa.");
            Talk queen = new Talk(name, "m", "Nehrez tinha quarenta irmãos e um trono só. Fez uma festa e serviu vinho para todos. Na manhã seguinte, reinava sozinha. Tão sozinha que mandou enterrar a guarda viva, para ter companhia.");
            foreach (Talk line in new[] { dragon, queen }) line.Do("Boa história.", null);
            return start.Ask("Conte sobre o dragão que chora.", dragon).Ask("Conte sobre a rainha das Dunas.", queen).Do("Tome uma moeda.", delegate
            {
                if (game.Stats.TryPay(new Recipe("", 5, 0, 0, -1, 0))) { game.Stats.Heal(1f); game.Stats.Embolden(60f); game.Stats.Speak("Essa canção dá coragem."); }
            }).Do("Hoje não.", null);
        }

        /// <summary>Capitão da guarda: dicas de combate e de montagem do herói.</summary>
        public static Talk Captain(ArenaGame game)
        {
            string name = game.Region.Id == RegionId.Nevhara ? "Capitã Sigrun" : game.Region.Id == RegionId.Azhkar ? "Capitã Dareen" : "Capitã Brenna";
            Talk start = new Talk(name, "f", "Da muralha para cá, quem manda sou eu. Da muralha para lá, boa sorte. Precisa de um conselho?");
            Talk champion = new Talk(name, "f", "Viu um círculo colorido no chão, embaixo de um deles? É um campeão. Vermelho-fogo explode ao morrer, roxo se parte em dois, azul aguenta pancada. Todos carregam coisa boa.");
            Talk build = new Talk(name, "f", "Escolha um caminho de talentos e vá até o fim dele. Depois procure atributos que ajudem: quem vive de golpe crítico quer dano crítico, quem apanha muito quer espinhos. E a forja sorteia de novo o que não servir.");
            Talk count = new Talk(name, "f", game.TrialOpen ? "Os obeliscos do oeste voltaram a contar. Três minutos, um guardião no fim. Minha melhor marca? Não é da sua conta." : "Aquelas pedras do oeste? Relógio de um deus. Estão paradas. Dizem que Karduun segura o ponteiro.");
            foreach (Talk line in new[] { champion, build, count }) line.Do("Entendido.", null);
            return start.Ask("O que são os campeões?", champion).Ask("Como fico mais forte?", build).Ask("E os obeliscos?", count).Do("Por hoje, não.", null);
        }

        public static Talk Sister(ArenaGame game)
        {
            const string name = "Irmã Odila";
            Talk who = new Talk(name, "f", "Os que caíram e ninguém buscou. Eu ponho uma pedra para cada um. Quando não sei o nome, invento. Eles não reclamam.");
            who.Do("Que descansem.", null);
            return new Talk(name, "f", "Fale baixo, eles dormem. Está ferido? Sente-se. Aqui a cura não custa nada, só um pouco de silêncio.")
                .Do("Preciso de cura.", delegate { game.Stats.Heal(1f); Effects.Pillar(game.Stats.transform.position, Element.Holy, 1f); Sound.Play("luz"); })
                .Do("Uma bênção, por 30 de ouro.", delegate
                {
                    if (!game.Stats.TryPay(new Recipe("", 30, 0, 0, -1, 0))) { game.Stats.Warn("Faltou ouro."); return; }
                    game.Stats.Heal(1f);
                    game.Stats.Embolden(180f);
                    Sound.Play("luz");
                    game.Stats.Speak("Três minutos com a luz do meu lado.");
                })
                .Ask("Quem são eles?", who).Do("Até logo.", null);
        }

        public static Talk Widow(ArenaGame game)
        {
            const string name = "Dona Merce";
            Talk husband = new Talk(name, "f", "Foi rezar na noite da queda e não voltou. Às vezes um Oco para na minha porta e fica olhando a aldrava. Eu deixo pão. De manhã o pão sumiu.");
            husband.Do("Sinto muito.", null);
            Talk well = new Talk(name, "f", "A fonte? Jogue uma moeda e peça sem falar em voz alta. A última pessoa que falou em voz alta ganhou um peixe.");
            well.Do("Vou tentar.", null);
            return new Talk(name, "f", "Você anda muito. Dá para ver pelas botas. Quer ouvir uma velha ou está com pressa?").Ask("E o seu marido?", husband).Ask("A fonte funciona?", well).Do("Estou com pressa.", null);
        }

        // ---------- as três casas de Azhkar ----------

        public static Talk Noble(int house, ArenaGame game)
        {
            string name = house == 1 ? "Lady Maelis Orveth" : house == 2 ? "Lorde Corvan Talmir" : "Dama Yselle Sarhen";
            string voice = house == 2 ? "m" : "f";
            int sworn = game.Stats.House;
            if (sworn == house) return new Talk(name, voice, "Você é dos nossos. Traga lágrimas do ninho, e o trono não vai demorar.").Do("Estou a caminho.", null);
            if (sworn != 0) return new Talk(name, voice, house == 1 ? "Escolheu outro estandarte. Que ele seja grosso o bastante para enxugar o seu sangue." : house == 2 ? "Não guardo rancor. Guardo nomes." : "Que pena. Eu já tinha mandado fazer a sua taça.").Do("Com licença.", null);

            string pitch = house == 1 ? "A Casa Orveth ergueu estas muralhas com as mãos e com a espada. O trono é nosso por direito, e você bate como alguém que entende de direito."
                : house == 2 ? "Os Talmir sobreviveram a quatro reis, duas pestes e um casamento com os Orveth. Fique conosco e vai viver bastante."
                : "Os outros têm espadas e muralhas. A Casa Sarhen tem a dívida de todos eles. Venha ser rico com a gente.";
            string gift = house == 1 ? "Mais 10% de dano para sempre." : house == 2 ? "Mais 12% de vida para sempre." : "Mais 25% de ouro para sempre.";
            Talk sure = new Talk(name, voice, "Só se jura uma vez, e as outras casas vão saber. A bênção da minha casa: " + gift + " Você jura?")
                .Do("Eu juro.", delegate { game.Stats.Swear(house); }).Do("Preciso pensar.", null);
            Talk throne = new Talk(name, voice, house == 1 ? "O rei morreu sem filhos e sem testamento. Encontraram três cartas, e cada uma apontava uma casa. A nossa era a única sem erro de escrita."
                : house == 2 ? "O trono é feito de escamas que o dragão largou. Quem senta nele sem merecer se corta. Os três que tentaram usam luvas até hoje."
                : "Quer saber quem matou o rei? Todo mundo quer. Eu cobro por essa resposta, e você ainda não tem ouro bastante.");
            throne.Ask("E o que eu ganho com vocês?", sure).Do("Com licença.", null);
            return new Talk(name, voice, pitch).Ask("Quero jurar lealdade.", sure).Ask("O que houve com o trono?", throne).Do("Não sirvo a ninguém.", null);
        }

        // ---------- chefes ----------

        static string HeroReply(HeroId id)
        {
            switch (id)
            {
                case HeroId.Mage: return "Li sobre você. Esperava mais.";
                case HeroId.Priestess: return "Eu rezo por você. Depois.";
                case HeroId.Shaman: return "Seus mortos já falaram comigo.";
                default: return "Fale menos e venha.";
            }
        }

        /// <summary>Encontro com o chefe, na primeira vez que ele aparece.</summary>
        public static Talk Boss(EnemyKind kind, ArenaGame game)
        {
            string first, second;
            switch (kind.Index)
            {
                case 0: first = "Mais um que veio pedir silêncio. Você sabe quantas vezes eu toquei? Todas. Eu toquei todas."; second = "Se o sino parar, ninguém mais espera por eles. Eu não vou deixar que parem de esperar."; break;
                case 1: first = "Psiu. Eles acabaram de dormir. Veja que quietinhos, aqui embaixo."; second = "Todos disseram que eu os perdi. Ninguém se perde na água, meu bem. A água guarda."; break;
                case 2: first = "EU CAÍ. EU QUEBREI. E ENTÃO PENSEI: POR QUE CONTINUAR SENDO DEUS, SE POSSO SER FERRO?"; second = "O SEU CORAÇÃO ESTÁ QUENTE. SERVE PARA ACENDER OUTRO."; break;
                case 3: first = "Você pisou em onze dos meus filhos para chegar aqui. Eles contaram para mim."; second = "Eu pedi tempo, e as árvores me deram. Elas não avisaram que tempo dá fome."; break;
                case 4: first = "Não foi anunciado. Não trouxe presente. Não se ajoelhou. Já são três sentenças."; second = "Quarenta queriam este trono. Olhe em volta. Está sentado sobre eles."; break;
                default: first = "Pequeno. Você cheira a deus morto. Quantos pedaços deles carrega no bolso?"; second = "Eu voei a noite inteira para salvá-los e cheguei de manhã. Choro desde então. Leve as minhas lágrimas, se conseguir. Elas não consertam nada."; break;
            }
            string name = kind.Name.Substring(0, kind.Name.IndexOf(','));
            Talk more = new Talk(name, "g", second).Do(HeroReply(game.Stats.Hero.Id), null);
            Talk start = new Talk(name, "g", first).Ask("Por que você faz isso?", more).Do(HeroReply(game.Stats.Hero.Id), null);
            if (kind.Index == 5) start.Do("Eu não queria lutar com você.", delegate { game.Stats.Heal(1f); game.Stats.Speak("Ele fechou os olhos por um instante."); });
            return start;
        }

        /// <summary>Depois de vencer o dragão pela primeira vez: a escolha que fica.</summary>
        public static Talk DragonFate(ArenaGame game)
        {
            const string name = "VHALGAROTH";
            return new Talk(name, "g", "Chega. Você bate como eles batiam. Termine, ou me deixe olhar o céu mais uma vez. A escolha é a única coisa que os deuses deixaram para vocês.")
                .Ask("Vá. Olhe o céu.", new Talk(name, "g", "Ninguém nunca disse isso. Quando estiver em uma cidade, chame. Eu levo você por cima das estradas. O ninho vai ter outro guardião: ele sempre tem.")
                    .Do("Voe em paz.", delegate { game.SpareDragon(); }))
                .Ask("Preciso de todas as suas lágrimas.", new Talk(name, "g", "Então fique com a última também. É a mais pesada.")
                    .Do("Sinto muito.", delegate { game.FinishDragon(); }));
        }

        // ---------- encontros na estrada ----------

        /// <summary>O que acontece no meio de uma viagem de caravana.</summary>
        public static Talk Road(ArenaGame game)
        {
            PlayerStats stats = game.Stats;
            const string driver = "Sibel, a caravaneira";
            switch (Random.Range(0, 5))
            {
                case 0:
                    return new Talk("Homem ferido", "m", "Espere! Por favor. Foram os mortos, no poço. Só preciso de um frasco e consigo chegar em casa.")
                        .Do("Dar um frasco.", delegate
                        {
                            if (stats.GiveAwayPotion()) { stats.TakeItem(Item.Roll(stats.Level + 1, 4f, ItemSlot.Relic)); stats.Speak("Ele insistiu em pagar com isto."); }
                            else stats.Speak("Não tenho nenhum. Sinto muito.");
                        })
                        .Do("Seguir viagem.", delegate { stats.Speak("Não dá para salvar todo mundo."); });
                case 1:
                    return new Talk("Saqueadora", "f", "Bela carroça. Quarenta moedas e a estrada continua sendo uma estrada.")
                        .Do("Pagar 40 de ouro.", delegate { stats.Speak(stats.TryPay(new Recipe("", 40, 0, 0, -1, 0)) ? "Foi barato." : "Riram dos meus bolsos e foram embora."); })
                        .Do("Puxar a arma.", delegate { stats.LoseHealth(0.25f); stats.AddGold(60 + 12 * stats.Level); stats.AddMaterial(MaterialKind.Leather, 2); stats.Speak("Eles é que pagaram."); });
                case 2:
                    return new Talk(driver, "f", "Tem um santuário ali, meio enterrado. Os cavalos não querem passar sem parar. Você entende dessas coisas?")
                        .Do("Rezar um pouco.", delegate { stats.Heal(1f); stats.AddXp(25 + 10 * stats.Level); stats.Speak("Alguma coisa escutou."); })
                        .Do("Levar as oferendas.", delegate { stats.AddShards(3); stats.LoseHealth(0.3f); stats.Speak("Alguma coisa não gostou."); });
                case 3:
                    return new Talk("Mercador atolado", "m", "A roda foi embora sem mim! Se tiver dois pedaços de ferro, eu conserto e lhe dou uma coisa da caixa. Nem eu sei o que é.")
                        .Do("Dar 2 Ferro Negro.", delegate
                        {
                            if (!stats.TryPay(new Recipe("", 0, 0, 0, -1, 0, 2))) { stats.Speak("Também estou sem ferro."); return; }
                            MysticKind gift = (MysticKind)Random.Range(0, Catalog.Mystics.Length);
                            stats.GiveMystic(gift, 2);
                            stats.Speak("Dois de " + Catalog.Mystics[(int)gift].Name + "!");
                        })
                        .Do("Boa sorte com a roda.", null);
                default:
                    return new Talk(driver, "f", "Estrada limpa, céu aberto. Aproveite, que isso acontece uma vez por ano. Quer dormir ou quer conversar?")
                        .Do("Dormir.", delegate { stats.Heal(1f); })
                        .Ask("Conversar.", new Talk(driver, "f", "Minha avó conduzia esta carroça na noite em que os deuses caíram. Disse que choveu luz e que os cavalos nem piscaram. Desde então só confio em cavalo.")
                            .Do("Faz sentido.", delegate { stats.AddXp(20 + 8 * stats.Level); }));
            }
        }

        public static Talk Caravan(ArenaGame game)
        {
            return new Talk("Sibel, a caravaneira", "f", "Levo você a qualquer lugar que tenha estrada. O portal é mais rápido, eu sei. Mas ninguém nunca encontrou nada bom dentro de um portal.")
                .Do("Para onde você vai?", delegate { game.OpenMenu("CARAVANA"); })
                .Ask("O que se encontra no caminho?", new Talk("Sibel, a caravaneira", "f", "Gente ferida, gente ruim, santuário, mercador atolado. O que você faz com eles é problema seu. Eu só seguro as rédeas.").Do("Entendi. Vamos.", delegate { game.OpenMenu("CARAVANA"); }).Do("Outra hora.", null))
                .Do("Outra hora.", null);
        }

        /// <summary>Quem mora na casa do jogador.</summary>
        public static Talk Lodger(int who, HomeScene scene)
        {
            Resident person = Resident.All[who];
            bool ready = scene.GiftReady(who);
            Talk hello = new Talk(person.Name, person.Voice, person.Hello + (ready ? " Juntei umas coisas para você." : ""));
            if (ready) hello.Do("Aceitar: " + person.GiftText + ".", delegate { scene.TakeGift(who); });
            return hello.Ask("De onde você veio?", new Talk(person.Name, person.Voice, person.Story).Do("Fique o quanto quiser.", null)).Do("Até logo.", null);
        }

        public static Talk Mount(ArenaGame game)
        {
            return new Talk("Vhalgaroth", "g", "O céu está limpo. Suba e segure nas escamas mais velhas.").Do("Voar.", delegate { game.OpenMenu("VOO"); }).Do("Agora não.", null);
        }
    }
}
