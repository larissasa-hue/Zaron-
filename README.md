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
| Andar | WASD ou setas | Arrastar no lado esquerdo |
| Câmera | Botão direito do mouse + arrastar | Arrastar no lado direito |
| Atacar | Botão esquerdo ou J | Botão ATACAR |
| Esquivar | Espaço | Botão ESQUIVA |

O inimigo fica laranja antes de bater. É a hora de esquivar.

## Estrutura

- `Assets/Zaron/Scripts/Core`: arena, entrada e formas provisórias
- `Assets/Zaron/Scripts/Player`: jogador e câmera
- `Assets/Zaron/Scripts/Combat`: vida e dano
- `Assets/Zaron/Scripts/Enemies`: inimigos
- `Assets/Zaron/Scripts/UI`: interface
- `Assets/Zaron/Editor`: menu ZARON

## Decisões técnicas

- Personagens e cenário são formas simples criadas por código, até existirem modelos 3D.
- O protótipo usa o Built-in Render Pipeline para abrir sem configuração. Ele está em descontinuação: migrar para o URP antes de produzir a arte.
- Ainda não há código de multiplayer.
