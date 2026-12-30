# ZARON: Fallen Gods

**RPG de ação 3D de fantasia sombria, feito em Unity 6, em que toda a arte é gerada por código.**
Ele roda no computador (Windows), no Android e no iOS.

Os 195 modelos 3D, as 72 texturas, os 86 sons e as cinco músicas do jogo não vieram de nenhuma loja de assets nem de banco de imagens.
Eles saem de programas em Python que escrevi para esculpir, pintar e compor cada peça.

| | |
|---|---|
| **Motor** | Unity 6.7 LTS (C#), Built-in Render Pipeline, novo Input System |
| **Código do jogo** | 50 arquivos C#, cerca de 13 mil linhas |
| **Ferramentas de arte** | 12 programas em Python (numpy, scipy, scikit-image, Pillow, ffmpeg), cerca de 2 mil linhas |
| **Conteúdo** | 4 classes, 3 cidades e 6 regiões selvagens, 6 chefes, 24 poderes (6 por classe), 7 feras com 4 formas cada, 15 aulas de tutorial |
| **Plataformas** | Windows (com gerador de `.exe` no menu do editor), Android e iOS |

## Destaques técnicos

- **Modelos 3D esculpidos com matemática.** `Tools/Arte/modelos.py` descreve cada herói, monstro, arma e construção como funções de distância (SDF).
  O *marching cubes* transforma essas funções em malha, o `fast_simplification` reduz os triângulos e o resultado é gravado num formato binário próprio, que o jogo lê em `Models.cs`.
- **Texturas procedurais.** `texturas.py` gera cor, relevo e máscara de metal e brilho a partir de ruído, Voronoi e filtros.
- **Som e música por síntese.** `sons.py` cria golpes, magias, vozes, ambientes e as cinco músicas só com osciladores, filtros e reverberação. Não há nenhuma gravação.
- **Animação por código.** `Rig.cs` anima esqueletos humanos, feras e o dragão sem arquivos de animação.
- **Sistemas de RPG completos:**
  - itens com 0 a 4 atributos sorteados e lendários com poder próprio;
  - forja, alquimia e rituais;
  - talentos e chefes com padrões de ataque (`BossBrain.cs`);
  - feras que se rendem, viram aliadas e evoluem;
  - construção de casa;
  - missões e diálogos com escolhas;
  - progresso salvo por classe, com cópia de reserva.
- **Controles de computador e de celular** no mesmo jogo (`GameInput.cs`, `Desktop.cs`).

## Como a arte é produzida

```mermaid
flowchart LR
  A["Python<br/>modelos.py · texturas.py · sons.py"] --> B["Arquivos gerados<br/>.bytes · .png · .ogg"]
  B --> C["Unity<br/>Resources/Zaron"]
  C --> D["Models.cs · Rig.cs · Sound.cs"]
  D --> E["Jogo<br/>Windows · Android · iOS"]
```

> **Em desenvolvimento.** Este é o primeiro protótipo jogável. Contribuições, ideias e feedback são bem-vindos.

---

## Como abrir

1. Clone este repositório com o GitHub Desktop.
2. No Unity Hub, vá em **Projetos > Adicionar > Adicionar projeto do disco** e escolha a pasta clonada.
3. Abra o projeto. A primeira abertura demora. Se o Unity perguntar sobre ativar o novo Input System, responda **Yes**.
4. No menu do topo, clique em **ZARON > Jogar arena de teste**.
5. Para gerar o jogo de computador, clique em **ZARON > Gerar jogo para Windows**. Ele fica em `Builds/ZARON`, com o `ZARON.exe`.

## Controles

| Ação | PC | Celular |
| --- | --- | --- |
| Andar | Segurar o botão esquerdo do mouse, ou WASD | Arrastar no lado esquerdo |
| Atacar | Botão esquerdo em um inimigo, ou J | ATACAR |
| Habilidade 1 (Meteoro, Julgar, Legião, Ciclone) | Botão direito, ou E | Botão com o nome |
| Habilidade 2 (Nova, Bênção, Rito, Brado) | R | Botão com o nome |
| Poderes de nível (abrem nos níveis 2, 4, 7 e 11) | 1, 2, 3 e 4 | Barra entre os globos |
| Esquivar | Espaço | ESQUIVA |
| Beber frasco | Q | FRASCO |
| Elixires | Z e X | Botões ao lado do globo |
| Objeto místico do atalho | V | Botão com o nome |
| Falar, portal, estrada, ritual | F | Tocar no botão que aparece |
| Diário e mapa | M | DIÁRIO e MAPA |
| Mochila | B | MOCHILA |
| Códice | C | DIÁRIO > CÓDICE |
| Tela cheia ou janela | F11 | |
| Invocar ou dispensar a fera | T | Tocar no retrato dela |
| Ir para casa e voltar | H | CASA |
| Construir (no Refúgio) | G. Clique coloca, R gira, botão direito retira | CONSTRUIR |

## Como funciona

- **Personagens:** Mago, Sacerdotisa, Xamã (masculino e feminino) e Guerreiro. Evoluem de título nos níveis 5, 10 e 15.
- **Aprender a jogar:** Odra, a mestra, recebe quem começa um jogo novo e dá 15 aulas curtas: andar, atacar, magias, esquiva, cura, mochila, forja, alquimia, viagem, primeira horda, recompensas, talentos, casa, construção e feras. Cada aula só passa quando o jogador faz. Dá para recusar, pular ou voltar depois; ela fica na praça de todas as cidades e tira dúvidas (`World/Tutor.cs`).
- **Lugares:** cidades de Valdréa, Nevhara e Azhkar (o reino dos dragões); Catedral de Orvhal, Bosque de Brumeth, Brejo de Lamúria, Dunas de Sael, Garganta de Karduun e Ninho de Vhalgaroth.
- **Viagens:** portal pelo mapa, a pé pelas placas azuis, caravana com encontros na estrada, Pedra do Retorno e voo de dragão (se ele for poupado).
- **Chefes:** Vharok, Bramorn, Ysmera, Nehrez, Karduun e o dragão Vhalgaroth, a cada cinco hordas da região. Cada um abre novos caminhos no mapa.
- **Comércio (nas cidades):** onze lojas em cada cidade: ferreiro, duas de poções, materiais, artefatos, mascate, armas, armaduras, roupas, objetos místicos e raridades. Todos vendem, compram e trocam. O estoque se renova a cada chegada.
- **Atributos:** itens têm de 0 a 4 atributos sorteados, conforme a raridade, e cada lendário tem um poder próprio. A forja sorteia de novo.
- **Poderes:** duas magias de classe e mais quatro que se abrem com o nível, com custo e tempo de espera (`Ability.cs`, `Zones.cs`).
- **Talentos:** um ponto por nível, em três caminhos por classe (DIÁRIO > HERÓI).
- **Campeões:** inimigos com círculo colorido, um dom e um item garantido.
- **Contagem de Zaron:** desafio sem fim, na Praça dos Obeliscos das cidades, aberto depois de Karduun.
- **Mochila e baú:** a mochila mostra os itens em quadros com imagens e leva 16 equipamentos; o baú da cidade guarda 40.
- **Materiais:** Ferro Negro, Couro Grosso, Osso Antigo e Essência Sombria caem dos monstros e servem para construir. A Lágrima de Dragão é a mais rara e vem do Ninho.
- **Conversas:** comerciantes, cronistas, bardos, nobres e chefes têm diálogos com respostas. Em Azhkar, jura-se lealdade a uma de três casas. Heróis, monstros e passantes também falam em balões.
- **Códice:** ficha de cada equipamento, material, objeto, monstro e lugar.
- **Computador:** tela cheia, qualidade e sair ficam em DIÁRIO > HERÓI.
- **Som:** efeitos, murmúrio de vozes, ambientes e cinco músicas. O volume muda em DIÁRIO > HERÓI.
- **Missões:** história em capítulos e dois contratos que se renovam. A recompensa se recebe no Diário.
- **Forja (nas cidades):** machados épicos, asas, arma, armadura e força.
- **Alquimia:** frascos, elixires e Essência Vital, com flores-de-cinza.
- **Rituais (nas cidades):** vida máxima, regeneração, Segundo Fôlego e Ritual das Lágrimas.
- **Progresso:** salva sozinho a cada 20 segundos, em cada viagem e ao fechar. Cada classe tem o próprio jogo salvo, e a volta é sempre na última cidade.
- Ao morrer, o jogador perde 10% do ouro e refaz a horda.

## Feras

Feras raras aparecem junto com as hordas, a partir da segunda. Canse a fera até ela se render, chegue perto e entregue o que ela pede.
Ela luta ao seu lado e dá uma vantagem enquanto está em campo. Cada vitória ao lado dela aumenta o laço; nos laços 2, 4 e 6 ela se transforma.
A ficha completa fica em DIÁRIO > HERÓI > FERAS.

### Cão do Sino

Vive em: Catedral de Orvhal. Pede: 4 ossos.

| Forma | Corpo | Dom | Vantagem para você |
| --- | --- | --- | --- |
| Cão do Sino | Ossos, trapos e um sino no pescoço. | Uiva e atordoa por 1,5 s quem está em volta. | +10% de sorte: itens mais raros |
| Guarda do Sino | Nascem quatro chifres e os ossos clareiam. | O uivo alcança mais longe e atordoa por 2 s. | +20% de sorte: itens mais raros |
| Sabujo do Além | Fogo azul acende na coluna. | O uivo também solta 3 espíritos que caçam. | +30% de sorte: itens mais raros |
| Arauto dos Mortos | O fogo toma a cabeça. Os mortos o reconhecem. | O uivo solta 6 espíritos e atordoa por 2,5 s. | +45% de sorte: itens mais raros |

### Lobo de Brumeth

Vive em: Bosque de Brumeth. Pede: 3 flores e 4 couros.

| Forma | Corpo | Dom | Vantagem para você |
| --- | --- | --- | --- |
| Lobo de Brumeth | Pelo cinza e juba grossa. | Frenesi: morde duas vezes mais rápido por 4 s. | +6% de rapidez nos golpes |
| Lobo Alfa | Escurece e ganha presas longas. | O frenesi dura 6 s. | +10% de rapidez nos golpes |
| Lobo da Lua | Luas acesas aparecem no flanco. | No frenesi, a mordida acerta todos em volta da presa. | +15% de rapidez nos golpes |
| Lobo do Eclipse | Pelo cor de noite e gelo ao longo do dorso. | No frenesi, você também ataca 30% mais rápido. | +22% de rapidez nos golpes |

### Salamandra do Lodo

Vive em: Brejo de Lamúria. Pede: 5 flores e 1 essência.

| Forma | Corpo | Dom | Vantagem para você |
| --- | --- | --- | --- |
| Salamandra do Lodo | Pele úmida com manchas acesas. | Cura 12% da sua vida quando você está ferido. | recupera 0,4% da vida por segundo |
| Salamandra Anciã | Guelras se abrem em leque. | Cura 16%. | recupera 0,7% da vida por segundo |
| Salamandra de Jade | Cristais de jade brotam nos ombros. | Cura 20% e congela quem está perto de você. | recupera 1% da vida por segundo |
| Mãe das Águas | Uma crista inteira de jade, da nuca à cauda. | Cura 25% e segura 30% do dano por 6 s. | recupera 1,5% da vida por segundo |

### Leoa das Dunas

Vive em: Dunas de Sael. Pede: 6 couros e 1 essência.

| Forma | Corpo | Dom | Vantagem para você |
| --- | --- | --- | --- |
| Leoa das Dunas | Pelo dourado e o colar da rainha. | Salta em um inimigo distante: triplo do dano. | +5% de chance de crítico |
| Leoa Caçadora | Ganha juba e braceletes de ouro. | Salta de mais longe e com mais frequência. | +8% de chance de crítico |
| Leoa do Sol | Recebe a coroa e os olhos viram ouro. | Cai com um clarão que fere todos em volta. | +12% de chance de crítico |
| Rainha das Dunas | A juba vira raios de sol. | Se o salto matar, ela salta de novo na hora. | +18% de chance de crítico |

### Urso de Magma

Vive em: Garganta de Karduun. Pede: 6 ferros e 2 essências.

| Forma | Corpo | Dom | Vantagem para você |
| --- | --- | --- | --- |
| Urso de Magma | Pelo queimado e rachaduras de brasa. | Ruge, chama os inimigos para si e bate no chão. | -6% de dano recebido |
| Urso de Brasa | Chifres de rocha crescem na testa. | Segura os inimigos por 7 s. | -10% de dano recebido |
| Urso Vulcânico | Placas de basalto cobrem as costas, com lava entre elas. | Anda com uma aura de brasas que queima quem chega perto. | -15% de dano recebido |
| Montanha Viva | Um vulcão inteiro se ergue no dorso. | Enquanto ruge, você recebe 30% menos dano. | -20% de dano recebido |

### Dragonete

Vive em: Ninho de Vhalgaroth. Pede: 1 lágrima de dragão.

| Forma | Corpo | Dom | Vantagem para você |
| --- | --- | --- | --- |
| Dragonete | Filhote roxo do tamanho de um lobo. | Sopra fogo em leque. | +6% de dano |
| Dragão Jovem | Escamas azuis e asas mais largas. | O sopro vai mais longe. | +10% de dano |
| Dragão de Ametista | Escamas de ametista que brilham no escuro. | O sopro também solta raios. | +15% de dano |
| Herdeiro de Vhalgaroth | Escamas de ouro velho, como as do pai. | Chama 3 meteoros junto com o sopro. | +22% de dano |

### Raposa das Sombras

Vive em: Submundo. Pede: 6 estilhaços e 3 essências.

| Forma | Corpo | Dom | Vantagem para você |
| --- | --- | --- | --- |
| Raposa das Sombras | Uma cauda, com a ponta em chama azul. | Lança 1 chama azul que persegue. | poderes de 1 a 4 voltam 8% mais rápido |
| Raposa de Três Caudas | Três caudas. | Lança 3 chamas. | poderes de 1 a 4 voltam 12% mais rápido |
| Raposa de Cinco Caudas | Cinco caudas abertas em leque. | Lança 5 chamas, e elas congelam. | poderes de 1 a 4 voltam 18% mais rápido |
| Raposa de Sete Caudas | Sete caudas. Restam poucas assim no mundo. | Lança 7 chamas. Cada acerto devolve energia a você. | poderes de 1 a 4 voltam 25% mais rápido |

## Submundo, eventos e casa

- **Fendas**: podem se abrir depois das hordas (a partir da terceira) e sempre depois de um chefe. Cada camada tem três bandos, um guardião e um cofre. Os lendários Ceifa do Abismo e Coroa do Rei Sem Luz só saem daqui.
- **Eventos do céu**: Lua de Sangue, Chuva de Estrelas, Maré das Trevas e Eclipse. Podem começar em qualquer horda, a partir da segunda.
- **Refúgio**: clareira para construir em grade, com 18 peças. Cômodo com piso, paredes, porta, luz, mesa e cama recebe um morador, que junta presentes. O telhado se monta sozinho. Cada tipo de móvel dá 1% de vida.
- **Madeira e pedra**: vêm das árvores e rochas do Refúgio e de cada horda vencida.

## Estrutura

- `Assets/Zaron/Scripts/Core`: partida, entrada, modelos, animação e efeitos
- `Assets/Zaron/Scripts/Player`: classes (`HeroClass.cs`), talentos (`Talents.cs`), atributos, controle e câmera
- `Assets/Zaron/Scripts/Combat`: vida, dano e magias
- `Assets/Zaron/Scripts/Enemies`: inimigos e chefes (números em `EnemyKind.cs`)
- `Assets/Zaron/Scripts/World`: lugares (`Region.cs`, `Places.cs`), comércio (`Shops.cs`), conversas (`Dialogues.cs`, `Barks.cs`) e missões (`Quests.cs`)
- `Assets/Zaron/Scripts/Loot`: itens, atributos (`Affix.cs`), catálogo (`Catalog.cs`) e coleta
- `Assets/Zaron/Scripts/UI`: telas
- `Assets/Zaron/Resources/Zaron`: modelos, texturas, sons e shaders
- `Tools/Arte`: programas em Python que geram os modelos, as texturas e os sons

## Decisões técnicas

- Modelos, texturas, sons, músicas e animações são originais, gerados por código. Imagens dos itens: `python3 Tools/Arte/icones.py Assets/Zaron/Resources/Zaron/Texturas`. Para refazer: `python3 Tools/Arte/texturas.py Assets/Zaron/Resources/Zaron/Texturas`, `python3 Tools/Arte/modelos.py Assets/Zaron/Resources/Zaron/Modelos`, `python3 Tools/Arte/sons.py Assets/Zaron/Resources/Zaron/Sons` e `python3 Tools/Arte/metas.py`.
- O jogo usa espaço de cor linear. O menu ZARON ativa isso sozinho.
- O protótipo usa o Built-in Render Pipeline para abrir sem configuração. Ele está em descontinuação: ao migrar para o URP, `Superficie.shader` e `Cinema.shader` precisam ser refeitos.
- O progresso fica em um arquivo por classe (`zaron-mage.json` etc.) na pasta de dados do jogo (`Application.persistentDataPath`), com uma cópia de reserva. Regras em `SaveGame.cs`.
- A sombra de contato (`Cinema.shader`) fica desligada em celular, por desempenho.
- Ainda não há código de multiplayer.
