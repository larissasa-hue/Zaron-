// Os estáticos deste arquivo se refazem sozinhos ao iniciar o jogo.
#pragma warning disable UAL0010, UAL0013
using UnityEngine;

namespace Zaron
{
    /// <summary>O que cada fera sabe fazer além de morder.</summary>
    public enum PetGift { Howl, Pack, Mend, Pounce, Guard, Breath, Foxfire }

    /// <summary>Ficha de uma fera: onde vive, o que pede para confiar em alguém e como luta. A ordem vai para o jogo salvo.</summary>
    public class PetKind
    {
        public const int Count = 7;
        public const int MaxBond = 6;

        public int Index;
        public string Name, Model, Text, GiftText;
        public RegionId Home;
        public PetGift Gift;
        public Element Element;
        /// <summary>O que ela pede para ser conquistada.</summary>
        public Recipe Offer;
        public Color Tint = Color.white;
        public float Scale = 1f;
        /// <summary>Vida e dano em relação aos do herói.</summary>
        public float Life, Power;
        public float Pace = 7f, Reach = 1.5f, Every = 0.9f, GiftEvery = 8f;
        /// <summary>A mesma fera, ainda selvagem.</summary>
        public EnemyKind Wild;

        /// <summary>Nome de cada uma das quatro formas.</summary>
        public string[] Forms;
        /// <summary>A transformação muda a cada dois níveis de laço.</summary>
        public static int FormOf(int bond) { return Mathf.Clamp(bond / 2, 0, 3); }
        public string TitleOf(int bond) { return Forms[FormOf(bond)]; }
        public string ModelOf(int form)
        {
            if (Gift == PetGift.Foxfire) return "FeraRaposa" + (form + 1); // uma, três, cinco e sete caudas
            return form == 0 || Gift == PetGift.Breath ? Model : Model + (form + 1);
        }

        /// <summary>O dragonete muda de cor; as outras mudam de corpo.</summary>
        public Color TintOf(int form) { return Gift == PetGift.Breath ? dragonColors[form] : Tint; }
        static readonly Color[] dragonColors = { new Color(0.62f, 0.50f, 0.85f), new Color(0.50f, 0.66f, 1.0f), new Color(0.90f, 0.45f, 1.2f), new Color(1.35f, 0.85f, 0.45f) };

        /// <summary>Como fica o corpo e o que o dom passa a fazer em cada forma.</summary>
        public string LookOf(int form) { return looks[Index][form]; }
        public string GiftOf(int form) { return gifts[Index][form]; }

        /// <summary>Vantagem que o herói recebe enquanto a fera está em campo, em %. Cresce a cada forma.</summary>
        public float BoonOf(int form) { return boons[Index][form]; }
        public string BoonText(int form) { return string.Format(boonTexts[Index], boons[Index][form].ToString("0.#").Replace('.', ',')); }

        static readonly float[][] boons =
        {
            new[] { 10f, 20f, 30f, 45f }, new[] { 6f, 10f, 15f, 22f }, new[] { 0.4f, 0.7f, 1f, 1.5f }, new[] { 5f, 8f, 12f, 18f },
            new[] { 6f, 10f, 15f, 20f }, new[] { 6f, 10f, 15f, 22f }, new[] { 8f, 12f, 18f, 25f }
        };

        static readonly string[] boonTexts =
        {
            "+{0}% de sorte: itens mais raros", "+{0}% de rapidez nos golpes", "recupera {0}% da vida por segundo", "+{0}% de chance de crítico",
            "-{0}% de dano recebido", "+{0}% de dano", "poderes de 1 a 4 voltam {0}% mais rápido"
        };

        static readonly string[][] looks =
        {
            new[] { "Ossos, trapos e um sino no pescoço.", "Nascem quatro chifres e os ossos clareiam.", "Fogo azul acende na coluna.", "O fogo toma a cabeça. Os mortos o reconhecem." },
            new[] { "Pelo cinza e juba grossa.", "Escurece e ganha presas longas.", "Luas acesas aparecem no flanco.", "Pelo cor de noite e gelo ao longo do dorso." },
            new[] { "Pele úmida com manchas acesas.", "Guelras se abrem em leque.", "Cristais de jade brotam nos ombros.", "Uma crista inteira de jade, da nuca à cauda." },
            new[] { "Pelo dourado e o colar da rainha.", "Ganha juba e braceletes de ouro.", "Recebe a coroa e os olhos viram ouro.", "A juba vira raios de sol." },
            new[] { "Pelo queimado e rachaduras de brasa.", "Chifres de rocha crescem na testa.", "Placas de basalto cobrem as costas, com lava entre elas.", "Um vulcão inteiro se ergue no dorso." },
            new[] { "Filhote roxo do tamanho de um lobo.", "Escamas azuis e asas mais largas.", "Escamas de ametista que brilham no escuro.", "Escamas de ouro velho, como as do pai." },
            new[] { "Uma cauda, com a ponta em chama azul.", "Três caudas.", "Cinco caudas abertas em leque.", "Sete caudas. Restam poucas assim no mundo." }
        };

        static readonly string[][] gifts =
        {
            new[] { "Uiva e atordoa por 1,5 s quem está em volta.", "O uivo alcança mais longe e atordoa por 2 s.", "O uivo também solta 3 espíritos que caçam.", "O uivo solta 6 espíritos e atordoa por 2,5 s." },
            new[] { "Frenesi: morde duas vezes mais rápido por 4 s.", "O frenesi dura 6 s.", "No frenesi, a mordida acerta todos em volta da presa.", "No frenesi, você também ataca 30% mais rápido." },
            new[] { "Cura 12% da sua vida quando você está ferido.", "Cura 16%.", "Cura 20% e congela quem está perto de você.", "Cura 25% e segura 30% do dano por 6 s." },
            new[] { "Salta em um inimigo distante: triplo do dano.", "Salta de mais longe e com mais frequência.", "Cai com um clarão que fere todos em volta.", "Se o salto matar, ela salta de novo na hora." },
            new[] { "Ruge, chama os inimigos para si e bate no chão.", "Segura os inimigos por 7 s.", "Anda com uma aura de brasas que queima quem chega perto.", "Enquanto ruge, você recebe 30% menos dano." },
            new[] { "Sopra fogo em leque.", "O sopro vai mais longe.", "O sopro também solta raios.", "Chama 3 meteoros junto com o sopro." },
            new[] { "Lança 1 chama azul que persegue.", "Lança 3 chamas.", "Lança 5 chamas, e elas congelam.", "Lança 7 chamas. Cada acerto devolve energia a você." }
        };

        public int Icon { get { return 24 + Index; } }
        public int IconOf(int form) { return Gift == PetGift.Foxfire && form == 3 ? 31 : Icon; }

        /// <summary>Vitórias em campo para o laço passar deste nível. O inimigo que a própria fera derruba conta duas vezes.</summary>
        public static int BondGoal(int bond) { return 8 + 6 * bond; }

        // Vem antes de All: a ordem dos estáticos importa.
        static readonly string[][] forms =
        {
            new[] { "Cão do Sino", "Guarda do Sino", "Sabujo do Além", "Arauto dos Mortos" },
            new[] { "Lobo de Brumeth", "Lobo Alfa", "Lobo da Lua", "Lobo do Eclipse" },
            new[] { "Salamandra do Lodo", "Salamandra Anciã", "Salamandra de Jade", "Mãe das Águas" },
            new[] { "Leoa das Dunas", "Leoa Caçadora", "Leoa do Sol", "Rainha das Dunas" },
            new[] { "Urso de Magma", "Urso de Brasa", "Urso Vulcânico", "Montanha Viva" },
            new[] { "Dragonete", "Dragão Jovem", "Dragão de Ametista", "Herdeiro de Vhalgaroth" },
            new[] { "Raposa das Sombras", "Raposa de Três Caudas", "Raposa de Cinco Caudas", "Raposa de Sete Caudas" }
        };

        public static readonly PetKind[] All =
        {
            Make(0, "Cão do Sino", "FeraCao", RegionId.Orvhal, PetGift.Howl, Element.Spirit, new Recipe("", 0, 0, 0, -1, 0, bone: 4), 0.7f, 0.42f,
                "Guardava a porta da catedral. Ninguém contou a ele que já morreu.", "Uiva e atordoa quem estiver em volta.",
                120, 13, 5.0f),
            Make(1, "Lobo de Brumeth", "FeraLobo", RegionId.Forest, PetGift.Pack, Element.Steel, new Recipe("", 0, 3, 0, -1, 0, leather: 4), 0.8f, 0.40f,
                "Perdeu a matilha para o bosque. Está procurando outra.", "Entra em frenesi e morde duas vezes mais rápido por 4 segundos.",
                150, 15, 5.4f),
            Make(2, "Salamandra do Lodo", "FeraSalamandra", RegionId.Swamp, PetGift.Mend, Element.Spirit, new Recipe("", 0, 5, 0, -1, 0, essence: 1), 0.9f, 0.36f,
                "Bebe a água que afoga os outros e devolve saúde.", "Quando você está ferido, cura 12% da sua vida.",
                170, 14, 4.2f),
            Make(3, "Leoa das Dunas", "FeraLeoa", RegionId.Desert, PetGift.Pounce, Element.Steel, new Recipe("", 0, 0, 0, -1, 0, leather: 6, essence: 1), 0.9f, 0.52f,
                "Usa o colar da rainha que devorou.", "Salta em um inimigo distante e causa o triplo do dano.",
                190, 20, 5.6f),
            Make(4, "Urso de Magma", "FeraUrso", RegionId.Volcano, PetGift.Guard, Element.Fire, new Recipe("", 0, 0, 0, -1, 0, iron: 6, essence: 2), 1.7f, 0.55f,
                "Hibernou perto demais da fornalha.", "Ruge, chama os inimigos para si e bate no chão em volta.",
                260, 24, 4.2f),
            Make(5, "Dragonete", "Dragao", RegionId.Nest, PetGift.Breath, Element.Fire, new Recipe("", 0, 0, 0, -1, 0, tear: 1), 1.1f, 0.60f,
                "O último ovo do ninho abriu. Ele acha que você é a mãe dele.", "Sopra fogo em leque.",
                300, 27, 4.8f),
            Make(6, "Raposa das Sombras", "FeraRaposa1", RegionId.Underworld, PetGift.Foxfire, Element.Ice, new Recipe("", 0, 0, 6, -1, 0, essence: 3), 0.75f, 0.48f,
                "Nasceu com uma cauda. Ganha outras quando confia em alguém.", "Lança uma chama azul por cauda, e elas caçam os inimigos.",
                200, 21, 5.6f)
        };

        static PetKind Make(int index, string name, string model, RegionId home, PetGift gift, Element element, Recipe offer, float life, float power, string text, string giftText, int wildLife, int wildDamage, float wildPace)
        {
            PetKind pet = new PetKind { Index = index, Name = name, Model = model, Home = home, Gift = gift, Element = element, Offer = offer, Life = life, Power = power, Text = text, GiftText = giftText };
            bool bear = gift == PetGift.Guard, dragon = gift == PetGift.Breath;
            if (dragon)
            {
                pet.Scale = 0.42f;
                pet.Tint = new Color(0.62f, 0.50f, 0.85f);
            }
            if (bear) pet.Every = 1.3f;
            pet.Forms = forms[index];
            pet.Reach = bear ? 1.8f : 1.5f;
            pet.Wild = new EnemyKind
            {
                Name = name, Model = model, Style = RigStyle.Dragon, Tint = pet.Tint, Scale = pet.Scale * 1.15f, Girth = dragon ? 1.9f : 1.3f,
                Health = wildLife, Damage = wildDamage, Xp = 40, Speed = wildPace, AttackRange = bear ? 2.3f : 1.9f, Windup = bear ? 0.75f : 0.5f, Recover = 0.8f,
                SlamRadius = bear ? 2.9f : 0f, Voice = dragon ? "dragao" : "fera", Beast = index, Text = text
            };
            return pet;
        }

        public static PetKind Of(Region region)
        {
            foreach (PetKind pet in All) if (pet.Home == region.Id) return pet;
            return null;
        }
    }
}
