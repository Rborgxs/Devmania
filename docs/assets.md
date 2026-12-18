# DevMania: arte do mundo

Este documento diz o formato exato de cada arquivo de arte do mapa, do avatar e dos pets (seção 13 da arquitetura e Apêndice A.9).

Enquanto um arquivo não existe, o jogo desenha uma **arte provisória** no mesmo formato. Basta salvar o arquivo no caminho indicado: nenhum código muda.

Todos os caminhos partem de `frontend/public/`. O que está ali é servido na raiz do site (`frontend/public/assets/pets/9.png` vira `/assets/pets/9.png`).

## 1. Regras gerais

- **PNG com transparência (RGBA)**, em pixel art, sem suavização. O jogo desenha com `pixelArt` ligado.
- A mesma escala em tudo: o tile do mapa tem 64×32 pixels e o avatar tem 64×64. Não redimensione dentro do jogo.
- Registre a origem e a licença de cada arquivo em `frontend/public/assets/CREDITOS.md` (seção 13.5). Atenção às licenças que exigem crédito ou compartilhamento, como as do LPC (CC-BY-SA e GPL).

## 2. Mapas (Tiled)

### 2.1 Configuração do mapa

| Campo do Tiled | Valor |
|---|---|
| Orientação | **Isométrica** |
| Tamanho do tile | **64 × 32** (largura × altura) |
| Ordem de renderização | Right Down |
| Formato da camada de tiles | CSV ou Base64 sem compressão |
| Exportar como | **JSON** (`.json`), com o tileset **embutido** no mapa |

O Phaser não lê tilesets externos (`.tsx`). Antes de exportar, use **Mapa → Embutir tilesets**.

### 2.2 Arquivos

| Arquivo | Tamanho do mapa | O que é |
|---|---|---|
| `assets/world/maps/mundo.json` | **40 × 40** tiles | O mapa do mundo |
| `assets/world/maps/taberna.json` | **20 × 15** tiles | O interior da Taberna, a área multiplayer |

Os dois arquivos placeholder já estão no repositório, no formato certo. Dá para abri-los no Tiled e desenhar por cima.

### 2.3 Tileset

| Arquivo | Tamanho | Grade |
|---|---|---|
| `assets/world/tilesets/mundo.png` | **512 × 128** px | 8 colunas × 2 linhas de tiles **64 × 64**, sem margem e sem espaçamento |

- Cada tile ocupa 64×64. O losango do chão (64×32) fica **na metade de baixo**, e a metade de cima é para o que tem altura: paredes, árvores, mesas.
- O nome do tileset no Tiled deve ser `mundo`, e a imagem deve apontar para `../tilesets/mundo.png`.
- Os mapas placeholder usam estes índices. Mantê-los facilita a troca, mas não é obrigatório:

| Índice | Tile | Índice | Tile |
|---|---|---|---|
| 0 | grama | 8 | mesa |
| 1 | caminho | 9 | balcão |
| 2 | parede | 10 | pedra |
| 3 | água | 11 | flor |
| 4 | piso de madeira | 12 | tapete |
| 5 | árvore | 13 | barril |
| 6 | construção | 14 | mural |
| 7 | porta | 15 | livre |

Se você quiser mais de 16 tiles, aumente a imagem em linhas de 64 px e ajuste a contagem do tileset no Tiled.

### 2.4 Camadas (nomes exatos)

| Camada | Tipo | Como o jogo usa |
|---|---|---|
| `chao` | Tiles | Chão, sempre por baixo de tudo |
| `decoracao` | Tiles | Detalhes rentes ao chão (flores, tapetes, a porta desenhada) |
| `paredes` | Tiles | Paredes e construções. Cada tile vira um sprite **ordenado pela altura**: o personagem passa atrás delas |
| `colisao` | Tiles | **Qualquer tile bloqueia** a passagem. A camada não é desenhada; deixe-a invisível |
| `elevados` | Objetos de tile | Árvores, mesas, barris: ordenados com o personagem. A base do desenho fica no ponto do objeto |
| `objetos` | Objetos | O ponto de início e as portas (abaixo) |

### 2.5 Objetos da camada `objetos`

| Objeto | Forma | Campos |
|---|---|---|
| Início | **Ponto** | Tipo (Class) `spawn` |
| Porta | **Retângulo** | Tipo `porta`; propriedade de texto `destino`; o **nome** do objeto aparece como rótulo sobre a porta |

Valores de `destino`:

| Mapa | `destino` | O que acontece |
|---|---|---|
| `mundo.json` | `academia`, `oficina`, `veterinario` | Abre a tela correspondente |
| `mundo.json` | `taberna` | Entra na Taberna (o interior multiplayer) |
| `mundo.json` | `biblioteca`, `casa` | Mostra "em breve" |
| `taberna.json` | `mundo` | Volta para o mundo, na frente da porta da Taberna |
| `taberna.json` | `mural` | Abre a tela da Taberna (chat, guildas, amigos) |

## 3. Avatar em camadas

Cada camada é uma **folha de sprites de 512 × 512 px**, com quadros de **64 × 64** em 8 colunas × 8 linhas. Todas as camadas usam **exatamente os mesmos quadros**, porque são desenhadas umas por cima das outras.

| Linha | Animação | Direção | Quadros usados |
|---|---|---|---|
| 0 | parado | SE (frente, para a direita) | colunas 0 a 3 |
| 1 | parado | SW (frente, para a esquerda) | colunas 0 a 3 |
| 2 | parado | NE (costas, para a direita) | colunas 0 a 3 |
| 3 | parado | NW (costas, para a esquerda) | colunas 0 a 3 |
| 4 | andando | SE | colunas 0 a 7 |
| 5 | andando | SW | colunas 0 a 7 |
| 6 | andando | NE | colunas 0 a 7 |
| 7 | andando | NW | colunas 0 a 7 |

- Nas linhas de "parado", as colunas 4 a 7 ficam vazias.
- O **pé** do personagem fica **no centro da base** de cada quadro (x = 32, y = 64).
- O primeiro quadro (linha 0, coluna 0) é o retrato usado na Oficina.

| Arquivo | O que é |
|---|---|
| `assets/avatar/corpo.png` | O corpo base, desenhado por baixo de tudo |
| `assets/avatar/itens/{itemId}.png` | Uma peça (arma, cabeça, tronco, costas ou pés). `{itemId}` é o id do item na loja |
| `assets/avatar/itens/{itemId}-icone.png` | O ícone da peça na loja: **64 × 64** |

A ordem de desenho segue o `LayerOrder` do item: costas 10, pés 20, tronco 30, cabeça 40 e arma 50, com o corpo antes de todos.

Ids dos itens do catálogo atual: armas 1 a 4; cabeça 5; tronco 6, 14, 15, 16 e 17; costas 7; pés 8.

## 4. Pets

Mesmo layout de 8 × 8 quadros, em tamanho menor.

| Arquivo | Tamanho | Quadro |
|---|---|---|
| `assets/pets/{itemId}.png` | **256 × 256** px | **32 × 32** |
| `assets/pets/{itemId}-icone.png` | **64 × 64** px | um só |

- As linhas e colunas são as mesmas do avatar (parado nas linhas 0 a 3, andando nas 4 a 7).
- No mapa, o pet segue o personagem. Quando está triste (fome ou felicidade abaixo de 30), o jogo escurece o sprite; não precisa de folha separada.
- Ids dos 15 pets: **9 a 13 e 18 a 27**.

## 5. Ícone da barra lateral

| Arquivo | Tamanho |
|---|---|
| `frontend/src/app/assets/icons/mapa_icon_sidebar.png` | **500 × 500** px, como os outros ícones da barra lateral |

Hoje esse arquivo é uma cópia do ícone da Taberna.
