# ZARON: Fallen Gods

RPG de ação 3D de fantasia sombria para computador (Windows), Android e iOS, feito em Unity 6.7 LTS (6000.7.1f1).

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

## Como funciona

- **Personagens:** Mago, Sacerdotisa, Xamã (masculino e feminino) e Guerreiro. Evoluem de título nos níveis 5, 10 e 15.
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
