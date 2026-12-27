// Os estáticos deste arquivo se refazem sozinhos ao iniciar o jogo.
#pragma warning disable UAL0010, UAL0013
namespace Zaron
{
    /// <summary>
    /// Nove talentos por classe, em três caminhos de três degraus. Um ponto por nível.
    /// Os números são iguais para todos; o último degrau de cada caminho muda a magia da classe.
    /// A ordem vai para o jogo salvo.
    /// </summary>
    public enum TalentKind { SkillPower, SkillCost, SkillExtra, Critical, Haste, AttackExtra, Life, Armor, PowerExtra }

    public class Talent
    {
        public const int Count = 9;
        /// <summary>Pontos que um degrau exige no degrau anterior do mesmo caminho.</summary>
        public const int Needed = 3;

        public string Name, Text;

        public static int MaxOf(int index) { return index % 3 == 0 ? 5 : index % 3 == 1 ? 3 : 1; }

        static readonly string[] shared =
        {
            "+8% de dano em {0} por ponto.", "{0} custa 8% menos por ponto.", null,
            "+2% de chance de golpe crítico por ponto.", "+6% de rapidez de ataque e magia por ponto.", null,
            "+4% de vida máxima por ponto.", "4% menos dano recebido por ponto.", null
        };

        // Na ordem de HeroId: Guerreiro, Mago, Sacerdotisa, Xamã.
        static readonly string[][] paths =
        {
            new[] { "TEMPESTADE", "LÂMINA", "MURALHA" },
            new[] { "CINZAS", "TROVÃO", "INVERNO" },
            new[] { "JULGAMENTO", "AURORA", "GRAÇA" },
            new[] { "LEGIÃO", "CAÇADA", "ANCESTRAIS" }
        };

        static readonly string[][] names =
        {
            new[] { "Vento de Aço", "Pulso Firme", "Olho do Furacão", "Fio Cruel", "Mão Leve", "Terceiro Corte", "Couro Velho", "Pés no Chão", "Brado de Guerra" },
            new[] { "Céu em Chamas", "Verbo Curto", "Estrela Gêmea", "Faísca Certeira", "Dedos Rápidos", "Tempestade em Cadeia", "Corpo de Vidro Grosso", "Pele de Geada", "Inverno Partido" },
            new[] { "Peso da Luz", "Oração Breve", "Segunda Sentença", "Olhar da Aurora", "Canto Ligeiro", "Sol Aberto", "Fôlego Santo", "Véu de Luz", "Bênção Ardente" },
            new[] { "Fome dos Mortos", "Pacto Barato", "Exército Sem Nome", "Garra Invisível", "Tambor Veloz", "Caçada em Par", "Sangue Antigo", "Osso por Fora", "Rito dos Oito" }
        };

        static readonly string[][] finals =
        {
            new[] { "O CICLONE dura mais e corta duas vezes a mais.", "Todo terceiro golpe solta uma onda que atinge quem está à frente.", "O BRADO também dá +20% de dano por 8 segundos." },
            new[] { "Um segundo METEORO cai logo depois do primeiro.", "O raio salta para quatro inimigos, em vez de dois.", "A NOVA causa o triplo do dano." },
            new[] { "JULGAR cai duas vezes no mesmo lugar.", "A luz do ataque explode em uma área bem maior.", "A BÊNÇÃO também queima quem estiver em volta." },
            new[] { "A LEGIÃO chama nove fantasmas, em vez de cinco.", "Cada ataque lança dois espíritos.", "O RITO solta oito fantasmas na hora." }
        };

        public static string PathOf(HeroId hero, int path) { return paths[(int)hero][path]; }

        public static Talent Of(HeroClass hero, int index)
        {
            string text = index % 3 == 2 ? finals[(int)hero.Id][index / 3] : string.Format(shared[index], hero.SkillName);
            return new Talent { Name = names[(int)hero.Id][index], Text = text };
        }
    }
}
