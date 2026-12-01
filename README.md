# Splat!

Jogo casual 2D feito em Unity para navegador (WebGL) e celular, com ranking global online.

**Jogar agora:** https://joaosplat.itch.io/splat

Você é uma gosma: **puxe para trás e solte** para se lançar. A gosma gruda onde bate e só pode ser lançada de novo quando está grudada. Atravesse as 10 fases até o portal dourado gastando poucas vidas, pouco tempo e poucos lançamentos.

## Como jogar

- **Toque ou clique**, arraste para trás e solte. Quanto mais longe puxar, mais forte o lançamento; os pontinhos mostram o caminho.
- Você tem **6 vidas para a campanha inteira**. Cair no buraco ou encostar em espinhos custa uma vida.
- Corações escondidos nas fases 3, 6 e 9 dão vidas extras.

| Cor | Superfície | Comportamento |
| --- | --- | --- |
| Verde | Normal | Gruda |
| Vermelho | Espinho | Mata |
| Cinza | Metal | Não gruda (dá para se apoiar parado em cima) |
| Azul | Gelo | Não gruda e escorrega |
| Amarelo | Elástica | Devolve a gosma (trampolim) |
| Roxo | Móvel | Gruda e leva a gosma junto |
| Laranja | Desmorona | Gruda, mas cai 2 s depois |

Áreas com riscos azuis são **vento** e empurram a gosma no ar.

## Pontuação e ranking

Cada fase vale `1000 + 10 por segundo abaixo do tempo de referência + 100 por lançamento abaixo da referência`. Ao vencer, cada vida restante vale mais 500 pontos.

A partida termina em **Vitória** (fase 10 concluída) ou **Game Over** (vidas esgotadas). Nos dois casos a pontuação é enviada ao ranking global (Unity Gaming Services · Leaderboards) e a tela final mostra o Top 10 e a sua posição. O nome do jogador é pedido só na primeira partida.

## Tecnologia

- Unity **6000.3.8f1**, URP 2D, build WebGL
- Unity Gaming Services: Authentication (login anônimo) e Leaderboards
- Interface e sprites gerados por código (visual flat, uma cor por comportamento)
- Câmera e interface que se ajustam a qualquer formato de tela (monitor, celular, tablet)

## Estrutura

| Pasta | Conteúdo |
| --- | --- |
| `Assets/Scripts/Gosma` | Física da gosma, lançamento, mira e superfícies |
| `Assets/Scripts/Fase` | Plataformas móveis, que desmoronam e vento |
| `Assets/Scripts/Partida` | Vidas, tempo, pontuação, HUD, chegada e corações |
| `Assets/Scripts/Ranking` | Ranking online e menu principal |
| `Assets/Scripts/UI`, `Assets/Scripts/Visual` | Interface, sprites, fundo, câmera e efeitos |
| `Assets/Editor/Fases/fases.json` | Descrição das 10 fases |
| `Assets/Servicos/ranking.lb` | Configuração do placar online |
| `Ferramentas/simular_fases.py` | Simulador que confere se todos os saltos das fases são possíveis |

## Rodar o projeto

1. Abra a pasta no Unity Hub com a versão **6000.3.8f1** (com o módulo WebGL Build Support).
2. Abra a cena `Assets/Scenes/MenuPrincipal` e aperte Play.

Menus úteis no editor:

- **Splat > Criar fases**: recria as cenas das fases a partir de `fases.json`.
- **Splat > Criar menu principal**: recria a cena do menu.
- **Splat > Gerar build WebGL**: gera a build em `Builds/WebGL` e o arquivo `Builds/Splat-WebGL.zip` para publicar.

Para conferir as fases depois de editar o `fases.json`:

```
python Ferramentas/simular_fases.py
```

## Ranking online

O placar fica no projeto do Unity Cloud ligado ao jogo (Edit > Project Settings > Services), com o ID `ranking`, ordem decrescente e mantendo a melhor pontuação de cada jogador. Ele pode ser publicado a partir do arquivo `Assets/Servicos/ranking.lb` pela janela **Services > Deployment** do editor.
