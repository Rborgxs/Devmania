# Mapas do jogo

Os mapas ficam em `frontend/public/game/maps/<mapa>.tmj`: JSON do Tiled, **ortogonal**, tiles de **16×16**, com os tilesets **embutidos** (o Phaser não lê `.tsx` externos). Os PNGs ficam em `frontend/public/game/`, e os caminhos dentro do mapa são relativos a ele (`../tilesets/casa/exterior.png`).

## Gerar

Com os pacotes da CraftPix extraídos em `assets/craftpix/<pacote>/` (na raiz, fora do Git), na raiz do repositório:

```powershell
node tools/game/build.mjs
node tools/game/build.mjs --preview C:\temp\previas   # também desenha cada mapa num PNG
```

O script:

- copia só os PNGs da tabela de `tools/game/copy.mjs`;
- monta os mapas pelos arquivos de `tools/game/maps/`;
- confere o alcance de cada um (`validate.mjs`);
- escreve o `manifest.json`.

Ele **sobrescreve** os `.tmj`. Depois de editar um mapa à mão no Tiled, não rode o script de novo sem levar a mudança para o arquivo de `tools/game/maps/`.

## Camadas

| Nome | Conteúdo |
|---|---|
| `Chao` | Piso base |
| `Caminhos` | Estradas e caminhos |
| `Decoracao` | Detalhes, paredes, móveis |
| `Colisao` | Tiles bloqueadores: use o tileset `colisao` (tile com a propriedade `collides = true`). A camada não é desenhada |
| `Acima` | Telhados e copas, desenhados por cima do jogador |
| `Objetos` | Camada de objetos (abaixo) |

Camadas extras podem repetir o nome com um número (`Decoracao 2`, `Acima 2`): a ordem é a da lista.

## Objetos (camada `Objetos`)

| Tipo (`type`) | Forma | Propriedades |
|---|---|---|
| `spawn` | Ponto | nome `spawn` (início no mundo), `entrada` (chegada num interior) ou `entrada-<lugar>` (em frente à fachada, no mundo) |
| `porta` | Retângulo sobre a porta | `destino` = mapa; `spawn` = spawn de chegada. O jogador entra com **E** a até 14 px |
| `interativo` | Retângulo | `abre` = tela: `skins`, `perfil`, `convidar`, `loja`, `pets`, `biblioteca`, `academia`, `taberna`, `eventos`. O nome do objeto aparece no aviso "E: …" |
| `npc` | Ponto (nos pés) | `id` = id no `manifest.json`; `anim` (opcional); `rota` = nome de uma polyline; `abre` (opcional) |
| `rota` | Polyline | Caminho em laço de um NPC |
| `rotulo` | Ponto | O nome escrito sobre a construção |

As portas do mundo levam ao interior (spawn `entrada`); a porta de cada interior volta ao mundo no spawn `entrada-<lugar>`.

## Coleção de imagens

Árvores, arbustos e pedras soltos são objetos com GID num tileset do tipo **coleção de imagens** (`objetos-soltos`):

1. No Tiled, crie o tileset como coleção de imagens e adicione cada PNG de `frontend/public/game/objects/`.
2. A propriedade inteira `base` do tile é a altura (em px) da colisão na base do objeto.
3. Ponha o objeto com a base onde ele toca o chão: o jogo o ordena pelo y, e o jogador passa atrás da copa.

## Exportar e salvar

- **Arquivo → Exportar como → JSON** (`.tmj`), em `frontend/public/game/maps/`, com os tilesets embutidos (**Mapa → Embutir tilesets** antes).
- Mantenha os nomes das camadas, dos tipos e das propriedades.
- Para um mapa novo:
  - acrescente o nome em `MAPS`, no `tools/game/build.mjs`;
  - ligue uma porta do mundo a ele;
  - os tilesets novos entram em `copy.mjs`.
