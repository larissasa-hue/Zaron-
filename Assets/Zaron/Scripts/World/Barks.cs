// Os estáticos deste arquivo se refazem sozinhos ao iniciar o jogo.
#pragma warning disable UAL0010, UAL0013
using System.Collections.Generic;
using UnityEngine;

namespace Zaron
{
    public enum HeroMoment { Skill, Power, Hurt, Victory }

    /// <summary>Falas curtas no meio da luta e nas ruas. Aparecem em balões sobre quem fala.</summary>
    public static class Barks
    {
        static float heroReady, enemyReady;

        /// <summary>A tela de balões. O jogo liga ao começar.</summary>
        public static Hud Screen { get; set; }

        public static void Reset()
        {
            heroReady = enemyReady = 0f;
            Screen = null;
        }

        // Na ordem de HeroId: Guerreiro, Mago, Sacerdotisa, Xamã.
        static readonly string[][] skill =
        {
            new[] { "Todos de uma vez!", "Cheguem mais perto!", "Aço em roda!" },
            new[] { "O céu me obedece!", "Queimem!", "Olhem para cima." },
            new[] { "A luz já julgou você.", "Aurora, desça!", "Não há sombra aqui." },
            new[] { "Levantem, meus mortos!", "Eles têm fome.", "Cacem!" }
        };
        static readonly string[][] power =
        {
            new[] { "EU AINDA ESTOU DE PÉ!", "Venham!" },
            new[] { "Parados.", "O inverno chegou." },
            new[] { "Respire. Ainda não acabou.", "Que a luz me segure." },
            new[] { "Ancestrais, dentro de mim!", "Sangue antigo, acorde!" }
        };
        static readonly string[][] hurt =
        {
            new[] { "É só sangue.", "Já apanhei de coisa pior." },
            new[] { "Meu escudo... preciso de espaço.", "Calma. Pense." },
            new[] { "Não me abandone agora.", "Dói. Então estou viva." },
            new[] { "Os mortos estão me chamando.", "Ainda não vou com vocês." }
        };
        static readonly string[][] victory =
        {
            new[] { "Um deus a menos.", "Descanse. Eu fico acordado." },
            new[] { "Interessante. Até os deuses queimam.", "Vou anotar isso." },
            new[] { "Vá em paz. Vá para longe.", "A luz foi gentil com você." },
            new[] { "Agora você caminha comigo.", "Mais uma voz no coro." }
        };

        static readonly Dictionary<string, string[]> enemies = new Dictionary<string, string[]>
        {
            { "Oco", new[] { "Reze... comigo...", "Onde está... meu nome?", "O sino... você ouviu?" } },
            { "Penitente", new[] { "Ajoelhe!", "Carregue também!", "A culpa é sua!" } },
            { "Afogado", new[] { "Venha... é fundo...", "Mamãe... canta...", "Está tão frio..." } },
            { "Carrasco do Lodo", new[] { "Culpado!", "Sentença!", "O brejo tem lugar!" } },
            { "Calcinado", new[] { "Apague! Apague!", "Queima... ainda queima!", "Corra comigo!" } },
            { "Fundidor", new[] { "Mais carvão!", "Você vai para a forma!", "O deus precisa de metal!" } },
            { "Raizeiro", new[] { "Crescer... em você...", "A terra tem sede.", "Fique... crie raiz..." } },
            { "Lenhador Mudo", new[] { "...", "Hhhn!", "..." } },
            { "Sedento", new[] { "Água... água...", "Você está cheio dela!", "Só um gole..." } },
            { "Guarda da Tumba", new[] { "Curve-se à rainha!", "Ninguém sai!", "Ladrão!" } },
            { "Jurado de Cinza", new[] { "Pelo ninho!", "O fogo é meu lar!", "Nós juramos!" } },
            { "Cria de Escama", new[] { "RRRAAA!", "Hhhsss...", "Fome!" } },
            { EnemyKind.Vharok.Name, new[] { "ESCUTE O TOQUE!", "Eles vão acordar. ELES VÃO!", "De pé, meus fiéis!" } },
            { EnemyKind.Ysmera.Name, new[] { "Durma, meu pequeno...", "A água não machuca.", "Mais um filho para mim!" } },
            { EnemyKind.Karduun.Name, new[] { "CARNE É SÓ METAL MOLE!", "Eu me refiz. Você também vai ser refeito.", "QUEIME!" } },
            { EnemyKind.Bramorn.Name, new[] { "O bosque está com fome.", "Seus ossos dão bons galhos.", "Cresçam, filhos!" } },
            { EnemyKind.Nehrez.Name, new[] { "De joelhos, plebe!", "Eu enterrei quarenta reis.", "A areia sempre ganha." } },
            { EnemyKind.Vhalgaroth.Name, new[] { "EU VI OS DEUSES NASCEREM.", "Chore, pequeno. Faz bem.", "TUDO VIRA CINZA!" } }
        };

        static readonly string[][] streets =
        {
            new[] { "Ouviu o sino esta noite?", "Eu ouço todas as noites." },
            new[] { "O pão subiu de novo.", "A farinha vem do brejo. O que você esperava?" },
            new[] { "Dizem que um dragão chorou no leste.", "Então alguém vai ficar rico. Ou morto." },
            new[] { "Olhe ali, é gente de fora.", "Com aquela arma? É gente de coragem." },
            new[] { "Meu irmão foi às Dunas procurar ouro.", "E achou?", "Achou as Dunas." },
            new[] { "Jurei para a Casa Orveth.", "Fale baixo. O Talmir também paga por orelhas." },
            new[] { "A caravana chegou inteira hoje.", "Então o azar ficou para a próxima." }
        };

        public static void Hero(PlayerStats stats, HeroMoment moment, float chance)
        {
            if (Time.time < heroReady || Random.value > chance) return;
            string[][] book = moment == HeroMoment.Skill ? skill : moment == HeroMoment.Power ? power : moment == HeroMoment.Hurt ? hurt : victory;
            heroReady = Time.time + 6f;
            stats.Speak(Pick(book[(int)stats.Hero.Id]));
            bool woman = stats.Female || stats.Hero.Id == HeroId.Priestess;
            Sound.PlayAny(woman ? "fala_f" : "fala_m", 4, 0.6f);
        }

        public static void Enemy(EnemyAI enemy, float chance)
        {
            string[] lines;
            if (Screen == null || Time.time < enemyReady || Random.value > chance || !enemies.TryGetValue(enemy.Kind.Name, out lines)) return;
            enemyReady = Time.time + 3.5f;
            Screen.Speak(enemy.transform, 2.6f * enemy.Kind.Scale, Pick(lines), new Color(0.85f, 0.30f, 0.22f));
        }

        /// <summary>Conversa de rua: devolve as falas, uma para cada pessoa por vez.</summary>
        public static string[] Street() { return streets[Random.Range(0, streets.Length)]; }

        static string Pick(string[] list) { return list[Random.Range(0, list.Length)]; }
    }
}
