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
| Ciclone de Cinzas (gasta 40 de Fúria) | Botão direito, ou E | CICLONE |
| Esquivar | Espaço | ESQUIVA |
| Beber frasco | Q | FRASCO |

Atacar gera Fúria. Círculo vermelho no chão é golpe em área: saia de cima.

## Como funciona

- Hordas cada vez maiores. A cada cinco, aparece o chefe Vharok, o Sino Partido.
- Inimigos dão experiência e derrubam ouro, frascos e equipamentos.
- Raridades: gasto, forjado (verde), rúnico (azul) e divino (rosa).
- O equipamento melhor é vestido sozinho. O pior vira ouro.
- Ao morrer, o jogador perde 10% do ouro e refaz a horda. Nível e itens ficam.

## Estrutura

- `Assets/Zaron/Scripts/Core`: partida, cenário, entrada, modelos, animação e efeitos
- `Assets/Zaron/Scripts/Player`: jogador, atributos e câmera
- `Assets/Zaron/Scripts/Combat`: vida e dano
- `Assets/Zaron/Scripts/Enemies`: inimigos (os números ficam em `EnemyKind.cs`)
- `Assets/Zaron/Scripts/Loot`: itens e raridades
- `Assets/Zaron/Scripts/UI`: interface
- `Assets/Zaron/Editor`: menu ZARON
- `Assets/Zaron/Resources/Zaron`: modelos, texturas e shaders
- `Tools/Arte`: programas em Python que geram os modelos e as texturas

## Decisões técnicas

- Modelos, texturas e animações são originais, gerados por código. Para refazer: `python3 Tools/Arte/texturas.py Assets/Zaron/Resources/Zaron/Texturas`, `python3 Tools/Arte/modelos.py Assets/Zaron/Resources/Zaron/Modelos` e `python3 Tools/Arte/metas.py`.
- O jogo usa espaço de cor linear. O menu ZARON ativa isso sozinho.
- O protótipo usa o Built-in Render Pipeline para abrir sem configuração. Ele está em descontinuação: ao migrar para o URP, só `Superficie.shader` precisa ser refeito.
- O progresso ainda não é salvo ao fechar o jogo.
- Ainda não há código de multiplayer.
