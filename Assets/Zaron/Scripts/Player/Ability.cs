// Os estáticos deste arquivo se refazem sozinhos ao iniciar o jogo.
#pragma warning disable UAL0010, UAL0013
namespace Zaron
{
    /// <summary>Os dezesseis poderes que se abrem com o nível, quatro por classe.</summary>
    public enum AbilityKind
    {
        Charge, Quake, Blades, DragonBreath,
        Storm, IceLance, VoidStep, Vortex,
        SunSpear, HolyGround, DawnShield, StarRain,
        Totem, Ravens, WolfLeap, DeadGate
    }

    /// <summary>Ficha de um poder. Gasta a energia da classe e precisa de um tempo para voltar.</summary>
    public class Ability
    {
        public const int Count = 4;
        /// <summary>Nível em que cada um dos quatro se abre.</summary>
        public static readonly int[] Levels = { 2, 4, 7, 11 };

        public AbilityKind Kind;
        public string Name, Text;
        public float Cost, Cooldown;

        /// <summary>Quadro na folha Poderes.png. Posições 0 e 1 são as duas magias da classe; de 2 a 5, os poderes de nível.</summary>
        public static int IconOf(HeroId hero, int place) { return (int)hero * 6 + place; }

        // Na ordem de HeroId: Guerreiro, Mago, Sacerdotisa, Xamã.
        static readonly Ability[][] all =
        {
            new[]
            {
                Make(AbilityKind.Charge, "INVESTIDA", 20f, 6f, "Atravessa a horda correndo e atropela quem estiver no caminho."),
                Make(AbilityKind.Quake, "TERREMOTO", 30f, 9f, "Racha o chão à frente em quatro abalos, cada um mais longe."),
                Make(AbilityKind.Blades, "LÂMINAS ERRANTES", 35f, 18f, "Três armas giram em volta de você por 8 segundos e cortam quem chega perto."),
                Make(AbilityKind.DragonBreath, "SOPRO DO DRAGÃO", 45f, 16f, "Uma rajada de fogo em leque, por 2 segundos.")
            },
            new[]
            {
                Make(AbilityKind.Storm, "TEMPESTADE", 30f, 12f, "Raios caem sobre os inimigos em volta por 5 segundos, onde quer que você ande."),
                Make(AbilityKind.IceLance, "LANÇA DE GELO", 22f, 5f, "Atravessa todos em linha reta e congela."),
                Make(AbilityKind.VoidStep, "PASSO DO VAZIO", 20f, 7f, "Some e aparece onde você aponta. Explode na saída e na chegada."),
                Make(AbilityKind.Vortex, "VÓRTICE", 45f, 18f, "Um buraco no ar puxa os inimigos por 3 segundos e depois estoura.")
            },
            new[]
            {
                Make(AbilityKind.SunSpear, "LANÇA SOLAR", 22f, 5f, "Um raio de luz atravessa todos em linha reta."),
                Make(AbilityKind.HolyGround, "SOLO SAGRADO", 32f, 14f, "Por 7 segundos, o chão queima os inimigos e cura você."),
                Make(AbilityKind.DawnShield, "ESCUDO DA AURORA", 30f, 18f, "Por 6 segundos, você recebe 60% menos dano e queima quem encostar."),
                Make(AbilityKind.StarRain, "CHUVA DE ESTRELAS", 48f, 18f, "Dez estrelas caem em volta do ponto que você mira.")
            },
            new[]
            {
                Make(AbilityKind.Totem, "TOTEM DOS MORTOS", 28f, 12f, "Um totem lança espíritos nos inimigos por 9 segundos."),
                Make(AbilityKind.Ravens, "BANDO DE CORVOS", 30f, 14f, "Corvos espectrais rodeiam você por 7 segundos e rasgam quem chega perto."),
                Make(AbilityKind.WolfLeap, "BOTE DO LOBO", 20f, 6f, "Salta para a frente, fere todos no caminho e recupera vida."),
                Make(AbilityKind.DeadGate, "PORTÃO DOS MORTOS", 46f, 18f, "Abre um portão que puxa os vivos e solta fantasmas.")
            }
        };

        static Ability Make(AbilityKind kind, string name, float cost, float cooldown, string text)
        {
            return new Ability { Kind = kind, Name = name, Cost = cost, Cooldown = cooldown, Text = text };
        }

        public static Ability Of(HeroId hero, int slot) { return all[(int)hero][slot]; }
    }
}
