// Os estáticos deste arquivo se refazem sozinhos ao iniciar o jogo.
#pragma warning disable UAL0010, UAL0013
using UnityEngine;

namespace Zaron
{
    /// <summary>Ficha de um tipo de equipamento. Factor deixa uns mais fortes que outros.</summary>
    public class ItemBase
    {
        public ItemSlot Slot;
        public string Name;
        public string Text;
        public float Factor = 1f;
        /// <summary>Só nos lendários.</summary>
        public bool Legend;
        /// <summary>Só existe no Submundo.</summary>
        public bool Dark;
        public LegendPower Power;
        public string PowerText = "";
    }

    public enum MysticKind { Ember, Bell, Lantern, Stone, Horn, Candle }

    /// <summary>Objeto místico: gasta um para usar.</summary>
    public class Mystic
    {
        public string Name;
        public string Effect;
        public string Text;
        public int Price;
    }

    /// <summary>Todos os tipos de equipamento, objetos e materiais do jogo. O Códice lê daqui.</summary>
    public static class Catalog
    {
        public static readonly ItemBase[] Weapons =
        {
            Gear(ItemSlot.Weapon, "Montante", 1.08f, "Espada de duas mãos dos portões de Valdréa. Pesa como uma promessa."),
            Gear(ItemSlot.Weapon, "Cutelo", 0.92f, "Saiu de uma cozinha e nunca mais voltou para ela."),
            Gear(ItemSlot.Weapon, "Lâmina Longa", 1.00f, "O aço comum dos vigias. Simples, reta e honesta."),
            Gear(ItemSlot.Weapon, "Espada de Vigília", 1.04f, "Forjada para quem passa a noite acordado."),
            Gear(ItemSlot.Weapon, "Martelo de Sineiro", 1.12f, "Batia nos sinos de Orvhal. Agora bate em outras coisas."),
            Gear(ItemSlot.Weapon, "Foice Ritual", 1.02f, "Os xamãs do bosque cortavam ervas com ela. Entre outras coisas."),
            Gear(ItemSlot.Weapon, "Cajado de Teixo", 0.98f, "A madeira guarda o frio de quem morreu à sombra dela."),
            Gear(ItemSlot.Weapon, "Lança das Dunas", 1.06f, "Longa o bastante para manter a areia, e o resto, à distância.")
        };

        public static readonly ItemBase[] Armors =
        {
            Gear(ItemSlot.Armor, "Couraça", 1.05f, "Placa única no peito. A marca do último dono ainda está ali."),
            Gear(ItemSlot.Armor, "Cota de Malha", 0.95f, "Mil anéis, e cada um já segurou um golpe."),
            Gear(ItemSlot.Armor, "Manto Pesado", 0.90f, "Lã grossa com placas por baixo. Quente demais para as Dunas."),
            Gear(ItemSlot.Armor, "Peitoral", 1.00f, "Peça de quartel. Serve em quase todo mundo e em ninguém direito."),
            Gear(ItemSlot.Armor, "Brigantina", 1.02f, "Couro por fora, ferro por dentro."),
            Gear(ItemSlot.Armor, "Escudo de Peito", 0.97f, "Um escudo partido que alguém amarrou ao corpo. Funcionou."),
            Gear(ItemSlot.Armor, "Carapaça de Osso", 1.08f, "Feita com o que sobra depois de uma horda."),
            Gear(ItemSlot.Armor, "Placas de Nevhara", 1.10f, "O ferreiro esfria o metal na neve e reza para ele não rachar.")
        };

        public static readonly ItemBase[] Cloths =
        {
            Gear(ItemSlot.Cloth, "Botas de Estrada", 1.08f, "Já conhecem o caminho. É só acompanhar."),
            Gear(ItemSlot.Cloth, "Capa de Caçador", 1.00f, "Verde do bosque de um lado e cinza de pedra do outro."),
            Gear(ItemSlot.Cloth, "Túnica de Linho", 0.92f, "Leve, limpa e com um remendo bem escondido."),
            Gear(ItemSlot.Cloth, "Luvas de Ladrão", 1.02f, "Vieram sem o ladrão."),
            Gear(ItemSlot.Cloth, "Manto de Peregrino", 0.98f, "Tem um bolso para cada santuário visitado."),
            Gear(ItemSlot.Cloth, "Véu das Dunas", 1.06f, "Deixa passar o ar e segura a areia.")
        };

        public static readonly ItemBase[] Relics =
        {
            Gear(ItemSlot.Relic, "Amuleto", 1.00f, "Aquece quando há um deus por perto. Está sempre morno."),
            Gear(ItemSlot.Relic, "Talismã", 1.03f, "A inscrição foi raspada de propósito."),
            Gear(ItemSlot.Relic, "Anel de Osso", 1.06f, "Serve em qualquer dedo. É melhor não perguntar por quê."),
            Gear(ItemSlot.Relic, "Relicário", 0.96f, "Dentro dele há um dente, um fio de cabelo ou nada."),
            Gear(ItemSlot.Relic, "Olho de Vidro", 1.02f, "Às vezes ele olha para trás antes de você."),
            Gear(ItemSlot.Relic, "Moeda Furada", 0.98f, "O furo fica bem onde estava o rosto do rei.")
        };

        public static readonly ItemBase[] Legends =
        {
            Legend(ItemSlot.Weapon, "Última Badalada", 1.10f, "Vharok a escondeu dentro do próprio sino. Quem a ergue escuta o toque.", LegendPower.BellToll, "a cada 8 golpes, um sino invisível toca e fere todos em volta."),
            Legend(ItemSlot.Weapon, "Presa de Vhalgaroth", 1.18f, "O dente que o dragão perdeu no dia em que chorou pela primeira vez.", LegendPower.DragonBite, "golpes críticos explodem em fogo de dragão."),
            Legend(ItemSlot.Weapon, "Sede de Areia", 1.08f, "A rainha das Dunas matou quarenta irmãos com ela e a enterrou por vergonha.", LegendPower.SandThirst, "mata na hora inimigos com menos de 15% da vida, menos chefes."),
            Legend(ItemSlot.Armor, "Pele do Deus Forjado", 1.12f, "Uma placa de Karduun que nunca esfriou.", LegendPower.ForgedSkin, "quando você apanha, a armadura solta uma explosão de fogo."),
            Legend(ItemSlot.Armor, "Casca de Bramorn", 1.06f, "Cresce de novo durante a noite, um pouco mais apertada.", LegendPower.Regrowth, "recupera 1,5% da vida por segundo."),
            Legend(ItemSlot.Cloth, "Passos do Vento Morto", 1.15f, "Botas que não deixam rastro nem fazem barulho.", LegendPower.DeadWind, "a esquiva deixa para trás dois fantasmas que caçam."),
            Legend(ItemSlot.Cloth, "Manto das Três Casas", 1.05f, "Costurado para um rei que nunca foi escolhido.", LegendPower.ThreeHouses, "+15% de dano, de vida e de ouro."),
            Legend(ItemSlot.Relic, "Coração de Ysmera", 1.12f, "Ainda bate. Devagar, como a maré.", LegendPower.ColdHeart, "cada morte tem 25% de chance de congelar os inimigos em volta."),
            Legend(ItemSlot.Relic, "Olho do Sol Negro", 1.18f, "Quem olha para dentro vê a própria morte e perde o medo dela.", LegendPower.BlackSun, "com menos de 35% da vida, você causa +60% de dano."),
            FromBelow(Legend(ItemSlot.Weapon, "Ceifa do Abismo", 1.24f, "Colheu tudo que havia embaixo. Depois olhou para cima.", LegendPower.SoulReap, "cada morte cura 4% da sua vida e devolve energia.")),
            FromBelow(Legend(ItemSlot.Relic, "Coroa do Rei Sem Luz", 1.24f, "Ele apagou o próprio sol para ninguém mais usar.", LegendPower.NightCrown, "os poderes de 1 a 4 voltam 35% mais rápido."))
        };

        public static readonly Mystic[] Mystics =
        {
            new Mystic { Name = "Frasco de Brasa", Price = 45, Effect = "Explode no inimigo mais próximo e queima todos em volta.", Text = "Um pedaço da Garganta de Karduun preso no vidro. Não balance." },
            new Mystic { Name = "Sino de Geada", Price = 60, Effect = "Congela por 4 segundos todos os inimigos por perto.", Text = "Fundido com neve de Nevhara. O som chega antes do frio." },
            new Mystic { Name = "Lanterna dos Mortos", Price = 70, Effect = "Solta oito fantasmas que caçam os inimigos.", Text = "Os mortos só pedem uma coisa em troca: que alguém segure a luz." },
            new Mystic { Name = "Pedra do Retorno", Price = 40, Effect = "Leva você na hora até a última cidade visitada.", Text = "Cada cidade tem uma pedra irmã, enterrada debaixo do portal." },
            new Mystic { Name = "Chifre de Guerra", Price = 90, Effect = "Chama o chefe da região na hora, sem esperar a quinta horda.", Text = "Quem sopra diz ao chefe onde está. E que não tem medo." },
            new Mystic { Name = "Vela da Fortuna", Price = 80, Effect = "Por 90 segundos, os monstros soltam itens mais raros.", Text = "Enquanto a chama durar, a sorte olha para você." }
        };

        /// <summary>Na ordem de MaterialKind.</summary>
        public static readonly string[] MaterialTexts =
        {
            "Metal escuro das armas dos mortos. Vem dos inimigos grandes e do mercado. Usado em armas, armaduras e machados.",
            "Couro curtido na fumaça dos campos. Vem dos inimigos comuns. Usado em armaduras e asas.",
            "Osso de antes dos deuses. Vem dos inimigos comuns. Usado em rituais e asas.",
            "O que sobra quando uma alma se parte. Vem dos inimigos grandes. Usado em rituais, asas e no machado divino.",
            "O material mais raro do mundo. Um dragão só chora quando perde alguma coisa. Vem de Vhalgaroth, das Crias de Escama e dos baús do Ninho."
        };

        public static ItemBase[] Of(ItemSlot slot)
        {
            return slot == ItemSlot.Weapon ? Weapons : slot == ItemSlot.Armor ? Armors : slot == ItemSlot.Cloth ? Cloths : Relics;
        }

        public static ItemBase Find(string name)
        {
            foreach (ItemBase[] list in new[] { Weapons, Armors, Cloths, Relics, Legends })
            {
                foreach (ItemBase entry in list) if (entry.Name == name) return entry;
            }
            return null;
        }

        static ItemBase FromBelow(ItemBase entry)
        {
            entry.Dark = true;
            return entry;
        }

        static ItemBase Gear(ItemSlot slot, string name, float factor, string text)
        {
            return new ItemBase { Slot = slot, Name = name, Factor = factor, Text = text };
        }

        static ItemBase Legend(ItemSlot slot, string name, float factor, string text, LegendPower power, string powerText)
        {
            return new ItemBase { Slot = slot, Name = name, Factor = factor, Text = text, Legend = true, Power = power, PowerText = powerText };
        }
    }
}
