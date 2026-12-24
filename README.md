# ZARON: Fallen Gods

RPG de ação 3D de fantasia sombria para Android e iOS, feito em Unity 6.7 LTS (6000.7.1f1).

## Como abrir

1. Clone este repositório com o GitHub Desktop.
2. No Unity Hub, vá em **Projetos > Adicionar > Adicionar projeto do disco** e escolha a pasta clonada.
3. Abra o projeto. A primeira abertura demora. Se o Unity perguntar sobre ativar o novo Input System, responda **Yes**.
4. No menu do topo, clique em **ZARON > Jogar arena de teste**.

## Controles

| Ação | PC | Celular |
| --- | --- | --- |
| Andar | Segurar o botão esquerdo do mouse, ou WASD | Arrastar no lado esquerdo |
| Atacar | Botão esquerdo em um inimigo, ou J | ATACAR |
| Habilidade 1 (Meteoro, Julgar, Legião, Ciclone) | Botão direito, ou E | Botão com o nome |
| Habilidade 2 (Nova, Bênção, Rito, Brado) | R | Botão com o nome |
| Esquivar | Espaço | ESQUIVA |
| Beber frasco | Q | FRASCO |
| Elixires | 1 e 2 | Botões ao lado do globo |
| Falar, portal, ritual | F | Tocar no botão que aparece |
| Diário e mapa | M | DIÁRIO e MAPA |
| Mochila | B | MOCHILA |

## Como funciona

- **Personagens:** Mago, Sacerdotisa, Xamã (masculino e feminino) e Guerreiro. Evoluem de título nos níveis 5, 10 e 15.
- **Lugares:** cidades de Valdréa e Nevhara; Catedral de Orvhal, Brejo de Lamúria e Garganta de Karduun.
- **Chefes:** Vharok, Ysmera e Karduun, a cada cinco hordas da região. Cada um abre novos caminhos no mapa.
- **Comércio (nas cidades):** ferreiro, dois mestres de poções, tenda de materiais, tenda de artefatos e mascate. Todos vendem, compram e trocam. O estoque se renova a cada chegada.
- **Mochila e baú:** a mochila leva 16 equipamentos; o baú da cidade guarda 40.
- **Materiais:** Ferro Negro, Couro Grosso, Osso Antigo e Essência Sombria caem dos monstros e servem para construir.
- **Missões:** história em capítulos e dois contratos que se renovam. A recompensa se recebe no Diário.
- **Forja (nas cidades):** machados épicos, asas, arma, armadura e força.
- **Alquimia:** frascos, elixires e Essência Vital, com flores-de-cinza.
- **Rituais (nas cidades):** vida máxima, regeneração e Segundo Fôlego.
- Ao morrer, o jogador perde 10% do ouro e refaz a horda.

## Estrutura

- `Assets/Zaron/Scripts/Core`: partida, entrada, modelos, animação e efeitos
- `Assets/Zaron/Scripts/Player`: classes (`HeroClass.cs`), atributos, controle e câmera
- `Assets/Zaron/Scripts/Combat`: vida, dano e magias
- `Assets/Zaron/Scripts/Enemies`: inimigos e chefes (números em `EnemyKind.cs`)
- `Assets/Zaron/Scripts/World`: lugares (`Region.cs`, `Places.cs`) , comércio (`Shops.cs`) e missões (`Quests.cs`)
- `Assets/Zaron/Scripts/Loot`: itens e coleta
- `Assets/Zaron/Scripts/UI`: telas
- `Assets/Zaron/Resources/Zaron`: modelos, texturas e shaders
- `Tools/Arte`: programas em Python que geram os modelos e as texturas

## Decisões técnicas

- Modelos, texturas e animações são originais, gerados por código. Para refazer: `python3 Tools/Arte/texturas.py Assets/Zaron/Resources/Zaron/Texturas`, `python3 Tools/Arte/modelos.py Assets/Zaron/Resources/Zaron/Modelos` e `python3 Tools/Arte/metas.py`.
- O jogo usa espaço de cor linear. O menu ZARON ativa isso sozinho.
- O protótipo usa o Built-in Render Pipeline para abrir sem configuração. Ele está em descontinuação: ao migrar para o URP, `Superficie.shader` e `Cinema.shader` precisam ser refeitos.
- O progresso ainda não é salvo ao fechar o jogo.
- Ainda não há código de multiplayer.
