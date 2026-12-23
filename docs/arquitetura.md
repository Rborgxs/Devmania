# DevMania: arquitetura

Documento técnico do DevMania: como o sistema é montado, as regras que o código implementa e o formato da arte. Para a visão geral do jogo e como rodar, veja o [README](../README.md).

## 1. Visão técnica

Monólito modular em ASP.NET Core com dois processos .NET (Api e Workers), um front Angular com SSR, MySQL e um sandbox isolado para o código dos jogadores.

```mermaid
flowchart LR
    nav["Navegador<br/>Angular, Phaser, Monaco"]
    api["Api<br/>REST + hubs SignalR"]
    workers["Workers<br/>jobs Quartz"]
    db[("MySQL 8")]
    sandbox["Sandbox<br/>Node local ou Piston"]
    style["Chromium<br/>(Playwright)"]
    nav -- "HTTPS /api e WebSocket /hubs" --> api
    api --> db
    workers --> db
    api --> sandbox
    workers --> sandbox
    api --> style
    workers --> style
```

- O **servidor é a autoridade**: cronômetros, filas de validação, resultados, rating, bits, ouro e recompensas são decididos só no backend.
- Ouro e joias passam sempre pelo **livro-razão** (`LedgerEntries`), numa transação, com o `Version` do perfil como token de concorrência.
- Os testes ocultos nunca chegam ao navegador: vão ao sandbox pelo `stdin`.
- No front, tudo que depende do navegador (Phaser, Monaco, SignalR, GSAP, Howler, timers) fica atrás de `isPlatformBrowser`.

## 2. Stack

| Parte | Tecnologia |
|---|---|
| API | ASP.NET Core Web API, C#, .NET 10 |
| Banco | MySQL 8 (`utf8mb4`), EF Core 10 com `MySql.EntityFrameworkCore` (Oracle), code-first |
| Autenticação | ASP.NET Core Identity, JWT de 8 h com o `SecurityStamp` (claim `sst`, conferido a cada requisição com cache de 15 s), verificação de e-mail por código (MailKit) |
| Tempo real | SignalR (`/hubs/matchmaking`, `/hubs/duel`, `/hubs/world`, `/hubs/guild`) |
| Jobs | Quartz.NET 4 com store no MySQL |
| Sandbox | Processo `node` local (Development) ou Piston auto-hospedado |
| Avaliador do Style | Playwright para .NET com Chromium headless |
| Observabilidade | Serilog, health checks em `/health` |
| Documentação da API | Swagger (Swashbuckle, `[EndpointSummary]`) e coleção do Postman |
| Testes | xUnit, WebApplicationFactory com MySQL real; Vitest no Angular |
| Front | Angular 21 (signals, standalone, SSR, zoneless), Phaser 3.90 + Tiled, Monaco Editor, GSAP (animações), Howler (sons), `@microsoft/signalr` |
| CI/CD | GitHub Actions, GitHub Container Registry, Docker Compose numa VPS |

## 3. Camadas e pastas

| Camada | Pasta | Responsabilidade |
|---|---|---|
| Domain | `backend/src/Domain` | Entidades e regras puras (`EloCalculator`, `KFactorPolicy`, `BitsCalculator`, `LeagueRules`, `PlacementMapper`, `DuelRules`, `FixLineRules`, `VisualSimilarity`, `PetCareRules`, `StreakRules`, `MentorRules`, `TrainingRules`, `GuildRules`, `SeasonRules`, `TournamentRules`). Não depende de nada |
| Application | `backend/src/Application` | Casos de uso por feature (`Auth`, `Players`, `Practice`, `Duels`, `Fix`, `Style`, `Leagues`, `Shop`, `Pets`, `World`, `Social`, `Mentor`, `Academy`, `Guilds`, `Tournaments`) e as interfaces que a Infrastructure implementa |
| Infrastructure | `backend/src/Infrastructure` | EF Core, repositórios, Identity, JWT, SMTP, clientes do sandbox, harnesses, Playwright, seed |
| Api | `backend/src/Api` | Controllers, hubs, erros (ProblemDetails), rate limiting, Swagger, health checks |
| Workers | `backend/src/Workers` | Host do Quartz com os jobs |
| Testes | `backend/tests` | `Domain.Tests`, `Application.Tests` (fakes em memória), `Api.IntegrationTests` (MySQL real e sandbox falso) |

Os projetos e namespaces se chamam `DevMania.*`; as pastas não têm o prefixo.

**Front** (`frontend/src/app`):

| Pasta | Conteúdo |
|---|---|
| `core/api` | Clientes HTTP (`*-api.ts`) e DTOs (`*.models.ts`) |
| `core/realtime` | Canal SignalR e clientes dos hubs (`duel-client`, `matchmaking-client`, `world-client`, `guild-client`) |
| `services` | Estado da tela em signals (sessão, carteira, batalha, duelo, loja, inbox e amigos) |
| `components/layout` | Layout das telas principais (topo, HUD), pop-ups do perfil e do Tesouro, painel do inbox e a landing page |
| `components/pages` | Telas: Masmorra, Prática e treino (`battle`), Soluções, Arena (com o card do torneio), duelo, colocação, Ligas, Mapa, Academia, Guilda, Oficina, Veterinário, Ajustes, login e cadastro |

**Tema pixel art** (variáveis globais em `frontend/src/styles.css`, reaproveitadas pelo Duelo e pela Arena): fundo `--px-bg` com grade de 32px; madeira (`.px-wood`: `#3a2a1d`, borda 4px, contorno interno e sombra dura sem desfoque), pergaminho (`.px-parchment`: `#e9d8a6`), editor `#1e1e1e` e terminal `#0f0d0b`; destaques dourado, verde e vermelho; fontes MedievalSharp (interface), VT323 (números, cronômetro e terminal), JetBrains Mono (código e enunciado) e Jacquard 12 (títulos). Ícones em SVG de traço (`shared/px-icon`), sem emoji. Monaco e o destaque de sintaxe (`shared/code-highlight`, `monaco.editor.colorize`) só no navegador.

**Telas da Prática** (base 1440×900, cabem em 1280×720):

- **Quest** (`/batalha/:id`, `/desafio-semanal/:id`): header fino, numa linha só (44 a 56 px), com Voltar, a dificuldade entre setas (◀ desativada no Fácil e ▶ no Difícil; no semanal, "SEMANAL · NÍVEL n" sem setas; no treino, as setas trocam de questão), o cronômetro com o olho, a linguagem e os saldos. Abaixo, três colunas: pergaminho com as abas Problema (com Curtir), Pasta, Testes e Chat; o editor com abas de arquivo, Modo foco (Esc sai) e barra de status (rascunho salvo por quest, linguagem e arquivo); e o Output com Testar e Rodar / Enviar.
- **Pop-up de recompensa**: baú em pixel art, "+X ouro" e a plaquinha do tempo.
- **Soluções** (`/quests/:id/solucoes`): Mestre, filtros e linguagem à esquerda; cartões com o código e a conversa no centro; Próxima quest e a lista à direita. As colunas laterais recolhem pela alcinha (escolha salva no navegador).

**Telas principais** (Masmorra, Arena, Mapa, Guilda e Configurações, e também Ligas, Academia, Oficina e Veterinário): o `MainLayout` tem o topo, a página e a HUD; as telas de jogo (quest, duelo, colocação) ficam fora dele.

- **HUD** (`components/layout/hud`): barra de madeira de 68 px presa ao rodapé, centralizada e só da largura dos 5 itens (pontas fechadas com borda e cantos; o fundo da tela aparece dos lados), com Masmorra · Arena · Mapa · Guilda · Configurações (links com `aria-current="page"`). Itens com `clamp(112px, 9vw, 150px)`; o ativo é um botão de pergaminho que sobe ~16 px por cima da barra; os inativos ficam em `#cdbb95`; nas telas fora da lista nenhum fica ativo. A página reserva o espaço da HUD. "Sair" fica em Configurações.
- **Topo** (`components/layout/top-bar`, até 96 px): avatar redondo com a skin de frente, centrada no círculo; nome e liga ("Safira III"), que abre o perfil; inbox com o contador de não lidas; um botão único com ouro e joias, que abre o Tesouro.
- **Área fixa, sem rolagem** (de 1280×720 a 1920×1080): o `main` mede `100dvh` menos o topo (`clamp(76px, 11dvh, 96px)`) e a HUD (68 px), com um respiro acima do item levantado. Até 1100 px de largura, as telas de duas ou três colunas passam para uma, e só o bloco da tela rola por dentro. Cada tela principal cabe nele (grid/flex com `min-height: 0`); o que for comprido rola só por dentro do próprio bloco (cards da Guilda, card do torneio na Arena, acordeão de Configurações).
- **`data` da rota**: `backdrop` (fundo próprio: a Masmorra usa a parede de pedra), `fullBleed` (sem margem: Masmorra e Mapa), `scroll` (telas secundárias compridas, Ligas, Academia, Oficina e Veterinário, rolam num contêiner interno) `hud: false` (sem HUD) e `top: false` (sem o topo: o Mapa, que ocupa a tela inteira com a HUD por cima). As telas de prédio do mapa escondem a HUD com `LayoutService.hideHud()` e a devolvem com `showHud()`.
- **Mapa**: sem o topo e sem texto de ajuda; o canvas do Phaser ocupa o contêiner real e acompanha o tamanho dele (`ResizeObserver`, a janela, a troca para três colunas e o fechamento de prédios e painéis → `WorldScene.fit`: `setSize`, bounds de `cameraBounds` e `centerOn` + `startFollow` no jogador). Num eixo em que o mapa é menor que a tela, os bounds daquele eixo têm o tamanho da tela e ficam centrados no mapa: interiores pequenos ficam no meio.
  - **F5**: o `Mundo` espera o jogador (`AuthService.whenPlayer()`, um único `/players/me` compartilhado) antes de criar o jogo; o mapa atual e as posições ficam no `sessionStorage` (`devmania:mundo:<userId>`, `WorldEvents`), e a tela de prédio aberta fica na URL (`?predio=…&aba=…`, com `replaceUrl`). O jogo é criado uma vez por montagem: se o `/mundo` for destruído antes de o Phaser terminar, o jogo novo é destruído na hora. Os hubs voltam pelo `create` da cena.
  - **Esc** fecha a camada de cima (pop-up Amigos → painel → tela de prédio) e devolve o controle ao jogo; pop-ups `px-dialog` abertos fecham primeiro por conta própria.
- **Rotas só no cliente** (`app.routes.server.ts`, `RenderMode.Client`): as autenticadas que dependem do `localStorage`, inclusive `academia`, `guilda`, `quests/**` e `treino/**` (no servidor não há sessão, e o guard mandaria o F5 para o login).
- **Masmorra (Home)**, base 1440×900, sem rolagem, cabe em 1280×720:
  - à esquerda, o carrossel das quests do dia, no cartão de antes da nova Home, em grid fixo (cabeçalho | título em 1 linha e descrição com clamp | entrada → saída | rodapé), todos com a altura do contêiner e container queries que encolhem a descrição e escondem a entrada → saída em cards baixos (arte de fundo por dificuldade com véu escuro, selo da dificuldade, ouro ou "Resolvida", título, descrição, exemplo entrada → saída, setas ‹ › e o botão "Lutar"; "Rever" quando resolvida). O trilho passa em degraus pelas setas, pelas bolinhas, pelas setas do teclado (fora de campos e de pop-ups visíveis) e arrastando (40 px); sem transição com reduzir animações. Depois, o desafio semanal (imagem com degradê, "NÍVEL N DE 7", 7 barrinhas, "Enfrentar" e o ouro; a imagem é a constante `WEEKLY_IMAGE`);
  - à direita, o conselho do mestre (primeiro conselho do dia e etiquetas: os 2 assuntos mais fortes, ≥ 70%, em verde e os 2 mais fracos, < 50%, em vermelho) e a ofensiva discreta: a semana de hoje, de domingo a sábado (dias feitos, hoje em destaque, a estrela nas recompensas e a bolsa no dia da próxima), e "Próxima recompensa: dd/mm". Quando a semana cruza dois meses, o front busca os dois calendários.
  - A imagem do mestre não leva moldura de CSS em nenhuma tela: o PNG já tem a dele.
  - Cada painel carrega sozinho.
- **Pop-ups** (`shared/px-dialog`): fundo escurecido, ×, Esc e clique fora; foco preso dentro e devolvido a quem abriu.
  - **Perfil** (`GET /players/me/profile`): skin grande, liga, tag da guilda, bio, "Editar perfil" (Configurações) e "Trocar skin" (`/mundo?casa=1`, a própria casa); barras de rating (Geral, Feat, Fix e Style até 1100, cadeado no modo bloqueado; o próprio jogador vê o número em qualquer liga, e abaixo de Safira ele fica oculto só para os outros: ranking da liga e perfil de amigo), vitórias/derrotas ranqueadas, quests resolvidas, ofensiva atual e melhor, mestre e pet equipado, data de entrada.
  - **Tesouro** (`GET /players/me/ledger`): saldos, histórico com as abas Histórico / Só ouro / Só joias (7 por página), mercado de joias desativado ("Em breve") e como ganhar ouro e joias.

**Configurações** (`/configuracoes?secao=…`, tela principal): menu de seções à esquerda (Conta, Jogo, Som e tela, Notificações, Acessibilidade, Sessão; a seção fica na URL) e linhas com o controle à direita. Tudo salva sozinho (texto com espera de 500 ms), com "Salvo" ou o erro da API na própria linha.

- **No servidor** (`PUT /players/me`): nome de exibição, bio, linguagem preferida e mestre; e os avisos do inbox (`/players/me/settings`).
- **No navegador** (`PreferencesService`, `localStorage` em `devmania:prefs:<userId>`): volume de música e efeitos, tela cheia, tema do editor (Masmorra escuro, Pergaminho claro, Alto contraste, aplicado no Monaco) e acessibilidade. Reduzir animações (padrão: `prefers-reduced-motion` do sistema) e alto contraste viram classes na raiz (`prefs-reduce-motion`, `prefs-high-contrast`); texto maior muda `--font-scale`.
- **Sessão**: sair da conta; sair de todos os dispositivos (troca o `SecurityStamp`: todo token emitido antes cai, inclusive o atual); trocar senha (mesma política do cadastro, devolve um token novo e derruba as outras sessões); excluir conta (confirmação digitando o nome de usuário).

**Arena** (`/arena`, tela principal, sem rolagem):

- Em cima, três colunas: **Rating** (Geral grande, Fit, Fix e Style nas cores dos modos; modo bloqueado com "Libera na …"), a **insígnia da liga** atual (brasão em CSS na cor da liga) com "Safira iii" e as abas **Ranking | Amigos**.
  - Ranking: o grupo da semana com as zonas que o servidor manda (`promotionCount`, `relegationCount`), a sua linha em azul e "⋮" onde pula; fora do grupo, "Jogue 5 partidas…"; no Cristal, o top 100 global.
  - Ligas: o botão "Ligas", ao lado do nome da liga, abre `arena/components/leagues-dialog` com as 7 ligas (divisões, o que cada uma libera, ranking por bits ou rating e quantos sobem e caem por semana), espelhando `LeagueRules` em `LEAGUE_INFO` (`arena.logic.ts`), com a liga atual destacada.
  - Amigos: o painel compacto (`shared/social/friends-panel`), reaproveitável na Casa: busca por @nome (abre o perfil do jogador em `shared/social/player-lookup-dialog`, e só o botão "Adicionar amigo" envia o convite), convites recebidos e enviados, busca e a lista com status (verde online, amarelo em duelo, cinza offline) e os botões Ver perfil, Desafiar e Convidar pra casa. Os pop-ups PerfilAmigo (sem bio) e Desafiar também ficam em `shared/social`. A lista de amigos traz a skin equipada de cada um.
- Embaixo, 4 cards, cada um com o seu banner (Fit: a forja `bg_quest_1`; Fix: o portão `bg_quest_2`; Style: o castelo `bg_quest_3`; Torneio: a praça `landscape_bg`), com um foco (`background-position`) por modo e um degradê escuro sob o nome. Fit, Fix e Style (fundo, nome na cor do modo, descrição e bits; "Jogar" no hover/foco e sempre visível em telas de toque; bloqueado com "Desbloqueia na …") e o **Torneio**, com o estado da semana (inscrições abertas, inscrito, "Sua partida: 20h", Pronto com polling de 5 s, bloqueado ou "Próximo torneio no domingo"). O card abre o pop-up do evento: regras, prêmios em joias, contagem até o fechamento das inscrições, inscritos, inscrever/cancelar e a chave.

**Tela do duelo** (`/duelo/:id`, mesmo tema; você em azul `#4a7fd0`, o oponente em vermelho `#c9503f`):

- **Header**: retrato da skin (o bot e quem não tem skin aparecem como silhueta), "VOCÊ", nome, selo da liga, rating (só a partir de Safira) e os quadradinhos das rodadas ganhas; no centro, "RODADA N" e o cronômetro, que fica vermelho e pisca no último minuto; do lado do oponente, um balão com a última mensagem dele no chat por 5 s.
- **Três colunas** (300 | 1fr | 380): pergaminho do problema (no Style, só a imagem de referência, sem texto, ocupando o painel e com botão de tela cheia) com Chat (gaveta) e Denunciar (uma por partida); o editor com uma aba (no Fix, uma por arquivo) e a barra de status com o progresso do oponente ("Oponente: 1/3 testes", "1/3 bugs", "entregou" ou "editando"); o Output do último Testar ou Enviar (no Style, a prévia), Pular e Desistir com confirmação, Testar e Enviar.
- **Enviar** (Fit e Fix) só liga depois de o Testar passar nos testes públicos com o código atual; mudar o código desliga de novo. O botão diz o motivo: "Rode Testar e passe nos testes públicos", "O código mudou desde o último teste" ou "Aguardando a validação".
- **Pedido de pular do adversário**: faixa discreta no topo do editor ("X pediu para pular · Aceitar / Recusar", com os 15 s), sem pop-up e sem travar o editor. A confirmação de quem pede continua num pop-up.
- **Faixas entre rodadas** (`duel-banner`, ~2 s, com as estrelas e o X de `ui/rpg/win-loose.png`): "Rodada vencida!" ou "Rodada perdida" com o placar da série, "Rodada pulada" quando os dois aceitam o pulo e, na desistência, "X desistiu" ou "Você desistiu" com o resultado. Com reduzir animações, só o texto e o placar.
- **Animações do duelo** (GSAP, por `shared/motion`: `injectMotion()` roda cada animação num `gsap.context` do componente, desfeito quando ele sai; o GSAP só carrega no navegador e nunca com reduzir animações):
  - entrada da tela (placar desce, painéis sobem em sequência) e avisos deslizando da direita;
  - placar: quem venceu a rodada salta, quem perdeu treme e pisca, a bolinha nova da série gira e acende; "RODADA N" vira ao começar; o cronômetro pulsa a cada segundo nos últimos 10 s;
  - Output: linhas do teste entram em sequência, as que falharam tremem, o resumo brilha; a borda do editor brilha verde ou vermelha no Testar;
  - faixa entre rodadas em timeline (entra varrendo, estrelas acendem uma a uma, o X carimba, sai antes do fim);
  - resultado: painel e prêmios saltam, bits e ouro contam até o valor, vitória solta faíscas em pixel e derrota treme;
  - a faixa de pedido de pular desce do topo do editor.
- **Hover do duelo** (CSS em `styles.css`, sob `#duel`): botões sobem 2 px e clareiam, afundam ao clicar; emojis do chat crescem; abas e avisos clareiam. Sem movimento com reduzir animações.
- **Sons do duelo** (Howler, por `services/sfx.ts`): `DuelSfx` (`duel/duel-sfx.ts`) liga a sessão aos sons, e a diretiva `appSfx` (`shared/sfx`) toca hover e clique nos botões (desabilitado fica mudo). O volume segue "Efeitos" em Configurações (0 = mudo); cada som tem um intervalo mínimo de 80 ms. Arquivo faltando vira silêncio. Quando toca: oponente encontrado, início de rodada, Testar passou ou falhou, envio (fila, validação ou entrega do Style), envio reprovado, rodada vencida ou perdida, pedido de pular e rodada pulada, cada segundo dos últimos 10 s, mensagem nova do oponente, vitória e derrota.
- **Cenas de embate** (`shared/battle-scene`), sem texto: duas faixas inclinadas a −9° (oponente em cima, você embaixo), personagens grandes cortados na cintura, plaquinha de pergaminho no meio e botões só com ícone. Com `prefers-reduced-motion`, nada se move.
  - **Procurando** (na Arena, no lugar do diálogo da fila): faixa de cima escura com silhuetas e "?", plaquinha com o tempo de espera e × para sair da fila.
  - **Encontrado**: na primeira entrada da partida (rodada 1, sem reconexão, fora da colocação), 3 s com as duas skins antes de mostrar a tela.
  - **Resultado**: o vencedor com a faixa brilhando; o perdedor cinza e caído; selos ▲N/▼N do rating (só quando ele é visível); a plaquinha com troféu, placar, bits e ouro. Na derrota os lados se invertem. No duelo de guilda e no torneio, sem selos nem bits. ▶ volta para a Arena (ou para a guilda).
  - **Desistência ou queda**: a faixa de quem saiu desbota, com a bandeira branca e poeira; o selo só aparece se a saída contou (a partir da 2ª rodada).
  - Colocação e partida anulada continuam com o cartão de resultado.

## 4. Regras do jogo

### 4.1 Prática

- 3 **quests diárias** (iguais para todos, por rotação dos problemas aprovados) e um **desafio semanal** por dia, de nível 1 (domingo) a 7 (sábado). Só o do dia atual pode ser jogado. O dia segue `America/Sao_Paulo`.
- Ouro na primeira conclusão: fácil 10, médio 20, difícil 40; semanal = nível × 10.
- Até 3 dicas por quest, a 25% do ouro da quest (arredondado). O chat confirma o preço antes de cobrar.
- **Testar** roda só os testes públicos, com `console.log` e retorno; **Rodar / Enviar** roda todos no servidor e paga.
- Linguagens: JavaScript com o sandbox local; JavaScript, Python e C# com o Piston. **Os desafios semanais são projetos em JavaScript**: vários arquivos em pastas, com `require` entre eles. Só os arquivos editáveis vêm do jogador; os de apoio (cadeado na Pasta) são sempre os do servidor, e cada teste chama a função do seu módulo (`QuestProblemTests.Module`).
- Resolver uma diária rápido (5/10/15 min) tem 50% de chance de marcar um treino grátis.
- **Cronômetro** (o servidor é a autoridade): um por quest (`QuestSessions.AccumulatedMs` e `ActiveSince`). Abrir uma quest congela as outras do jogador; sair da tela ou fechar a aba congela a atual (`POST /quests/{id}/pause`, com `keepalive`); voltar continua de onde parou. Resolvida, o tempo final fica em `QuestCompletions.DurationMs`. Ocultar o cronômetro (o olho do header) não pausa nada.
- **Curtir a quest**: uma curtida por jogador e problema (`QuestProblemLikes`); o mesmo problema volta em outros dias com as curtidas.
- **Terminal**: só os comandos da lista branca (`TerminalCommands`, inclusive git), nunca um shell real. Fora dela, "comando não permitido nesta prática". `ls` e `cat <arquivo>` mostram os arquivos da quest aberta (os originais).
- **Pop-up de recompensa**: ao resolver, mostra o ouro (só na primeira vez) e o tempo final; o envio devolve `firstCompletion` e `finalDurationSeconds`. Fechar (×, Continuar ou Esc) leva às soluções.
- **Soluções** (só para quem já resolveu o problema, em qualquer dia; os outros recebem 403 `solutions_locked`):
  - cada envio que passa grava a solução do jogador (`QuestSolutions`, uma por jogador, problema e linguagem: a mais recente; no projeto, os arquivos editáveis);
  - **"usuários fizeram semelhante"**: o código é normalizado (`SolutionNormalizer`: sem comentários nem espaços, nomes trocados por `v1`, `v2`… na ordem em que aparecem; ficam as palavras reservadas, o nome da função pedida e o que vem depois de um ponto; no Python, a indentação conta) e as soluções com o mesmo SHA-256 formam um grupo;
  - filtros: mais curtidas, mais usadas (maior grupo) e minhas; por linguagem; paginado;
  - curtir solução (uma por jogador) e comentar (até 500 caracteres, um a cada 10 s);
  - **comentário do Mestre** sobre a solução do jogador (`SolutionMentorRules`, sem IA, até 3 observações): laço dentro de laço, tamanho comparado à média, uso de `map`/`filter`/`reduce`, caminho mais comum ou original, tentativas até passar e tempo rápido;
  - **próximas quests**: as diárias de hoje ainda não resolvidas e o desafio semanal do dia.

### 4.2 Duelos

Sempre em JavaScript, melhor de 3 rodadas (MD3); a última é a mais difícil. O Style é a exceção: uma rodada decide, e um empate de nota leva a outra rodada (até a 3ª, onde desempata quem entregou antes).

| Modo | Libera em | Rodada | Vence | Bits |
|---|---|---|---|---|
| Fit | Madeira | Função; fila de validação única, um envio por jogador | Primeiro envio que passa em todos os testes | ×1,0 |
| Fix | Safira | Projeto com linhas removidas (2, 3 ou 5 bugs); progresso = bugs com testes passando | Primeiro a passar em tudo | ×1,2 |
| Style | Rubi | Replicar uma tela em HTML/CSS; entrega única, depois assiste o adversário | Uma rodada: maior nota (0 a 100) vence; empate vai para a próxima rodada (na 3ª, quem entregou antes) | ×1,1 |

- **Liga da partida**: pela média do rating do modo (< 550 Madeira, +100 por liga, ≥ 1050 Cristal), com piso na liga que libera o modo.
- **Dificuldades** por liga: Madeira F-F-M, Pedra F-M-M, Safira F-M-D, Rubi M-M-D, Ametista M-D-D, Diamante e Cristal D-D-D.
- **Tempo**: Fit e Fix 10 min; Style 12/15/20/25 min (Rubi/Ametista/Diamante/Cristal). Ninguém terminou: o desafio troca e o tempo recomeça.
- **Pular**: até 2 por jogador, depois de 30 s; o adversário tem 15 s para aceitar.
- **Testar** (Fit e Fix): roda só os testes públicos (no Fix, os do projeto), fora da fila de validação, sem contar para a rodada nem para o progresso; um a cada 3 s por jogador. O resultado vai só para quem testou; no Fit, o oponente recebe só a contagem (`OpponentProgress`), também a cada envio. No Style não existe: a prévia já é local.
- **Desistir**: na 1ª rodada quem sai não perde rating nem ganha ouro e a partida não conta para a semana nem para a ofensiva; depois, é derrota normal. Queda sem volta em 30 s conta igual.
- **Ouro**: vitória 30, derrota 10. Os 3 últimos desafios de cada jogador, por modo, não se repetem.
- **Style, nota**: pixel a pixel com tolerância (até 32 por canal, a até 2 px, nos dois sentidos), só nos pixels com desenho. Só um entregou: vence com nota ≥ 50.
- **Partidas sem rating**: o desafio entre membros da guilda (`Friendly`) e a partida de torneio (`Tournament`) usam as mesmas rodadas, mas não mexem em rating, bits, ouro, semana nem ofensiva.
- **Fix, bugs**: o gerador remove linhas elegíveis (sem vazias, comentários, chaves, imports, aberturas de bloco e continuações) e guarda os testes que cada uma quebra; descarta linhas cuja remoção quebra a sintaxe.

### 4.3 Colocação

3 desafios (25, 50 e 100 pontos) contra o `PlacementBot`, 10 minutos cada, sem ouro e sem rating. Definem só a divisão inicial:

| Pontos | ≥ 150 | ≥ 100 | ≥ 75 | ≥ 50 | ≥ 25 | < 25 |
|---|---|---|---|---|---|---|
| Divisão | Pedra 3 | Pedra 4 | Madeira 1 | Madeira 2 | Madeira 3 | Madeira 4 |

### 4.4 Rating

- 500 por modo; o geral é a média dos três (incluindo os bloqueados).
- Chance = 1 / (1 + 10^((RatingOponente − SeuRating) / 400)); Delta = K × (Resultado − Chance), Resultado 1 ou 0. Cada jogador usa o próprio K.
- K, nesta ordem, contando as ranqueadas do modo: ≤ 3 partidas → 100; ≤ 15 → 40; 14+ dias parado → 32 por 5 partidas; senão 16.
- Rating visível para os outros (ranking da liga e perfil de amigo) a partir de Safira; o próprio jogador vê o seu sempre (`/players/me` e o próprio perfil).

### 4.5 Ligas e bits

| Liga | Divisões | Sobe por | Promoção | Rebaixamento |
|---|---|---|---|---|
| Madeira | 4 a 1 | Bits | 1º–10º | — |
| Pedra | 4 a 1 | Bits | 1º–8º | 28º–30º |
| Safira | 4 a 1 | Bits | 1º–6º | 26º–30º |
| Rubi | 4 a 1 | Bits | 1º–4º | 26º–30º |
| Ametista | 3 a 1 | Rating geral | 1º–3º | 26º–30º |
| Diamante | 3 a 1 | Rating geral | 1º–2º | 26º–30º |
| Cristal | Top 100 global | Rating geral | — | Fora do top 100 volta a Diamante 1 |

- **Bits** (decimal): vitória 100, +25 por 2 a 0, derrota 0, +10 com uma rodada vencida, × multiplicador do modo. Só as 20 primeiras partidas da semana somam.
- **Semana**: domingo 0h a domingo 0h (São Paulo), gravada em UTC. O jogador entra num grupo de até 30 da sua divisão na **5ª partida**; com menos de 5 fica fora do ranking, na mesma divisão.
- Zonas proporcionais em grupos incompletos (zona × membros ÷ 30, 0,5 para cima); sobreposição favorece a promoção. Desempate: bits, rating geral, entrada no grupo.
- O fechamento (`WeeklyCloseService`) é idempotente: cada grupo numa transação, depois o Cristal, os fora do ranking e a semana.
- Torneios: a partir de Safira, fora do rating e dos bits (veja 4.15).

### 4.6 Matchmaking

Pelo rating do modo: ±50, ±100, ±200, ±250 e depois +50 a cada 30 s; cada faixa espera 30 s (`DuelRules.MatchmakingStep`). Status a cada 5 s. Sem bots no ranqueado.

### 4.7 Economia

| Moeda | Ganha | Gasta |
|---|---|---|
| Ouro | 50 no cadastro, quests, duelos, ofensiva, recompensas da guilda | Dicas, itens Comum a Rara, comida do pet, treinos da Academia, criar guilda |
| Joias | Só prêmios do torneio semanal (crédito de teste no Development) | Itens Épica, Lendária e Mítica |
| Bits | Duelos ranqueados | Só pontuação semanal |

Motivos do livro-razão: `SignupBonus`, `QuestReward`, `HintPurchase`, `DuelReward`, `ItemPurchase`, `DevGrant`, `PetFood`, `StreakReward`, `TrainingPurchase`, `GuildCreation`, `GuildReward`, `TournamentPrize`.

**Pagamento adiado**: não há compra de joias com dinheiro (sem Mercado Pago por enquanto). Na Oficina, o botão "Comprar joias" aparece desativado, com o selo "Em breve". Até lá, as joias vêm só dos prêmios do torneio.

**Skins e pets** (o id do manifest do jogo fica em `Items.AssetUrl`):

- **Skins fixas**, uma equipada por vez no slot `Skin` (nunca vazio). Cavaleiro, Vampiro e Orc de nível 1 são **brinde** (`IsStarter`, sem preço e fora da loja), dados no cadastro com o Cavaleiro equipado. Nível 2 custa ouro e nível 3, joias.
- **Pets**: os 9 animais (touro, bezerro, pintinho, cordeiro, porquinho, galo, ovelha, peru, gato), em ouro.
- Os itens do antigo avatar em camadas e os pets sem arte estão inativos (`IsActive = false`): saíram da loja, mas continuam no inventário de quem já tinha.

### 4.8 Ofensiva

- Um dia (São Paulo) conta se o jogador resolveu pelo menos uma quest (diária ou semanal) ou terminou um duelo ranqueado que conta para a semana.
- Dia seguinte soma 1; pular um dia zera; guarda a atual e a maior (`PlayerStreaks`).
- A cada 7 dias seguidos, 20 de ouro (`StreakReward`).
- Registrada dentro da mesma transação da quest ou do fechamento do duelo (`StreakService`).
- **Próxima recompensa** (`StreakRules.NextRewardDate`), supondo que o jogador jogue todo dia a partir de hoje: jogou hoje → o próximo múltiplo de 7 (quem acabou de fechar 7 recebe a próxima em 7 dias); jogou ontem → hoje conta como o dia seguinte; sequência quebrada → hoje é o dia 1, recompensa em 6 dias.
- **Calendário** (`GET /players/me/streak`): marca os dias da sequência visível (os N dias que terminam no último dia ativo; uma sequência quebrada não aparece) e os dias com `StreakReward` no livro-razão. Não há registro diário à parte.

### 4.9 Inbox e amigos

| Mensagem | Quando |
|---|---|
| Boas-vindas | No cadastro, assinada pelo mestre escolhido |
| Resultado da semana | No fechamento: subiu, desceu, continua ou fora do ranking |
| Pet precisa de você | Pet triste, no máximo 1 aviso por pet por dia (`PetCareReminderJob`) |
| Convite de amizade | Ao receber um convite; aceitar ou recusar marca como lida |
| Convite de visita | Um amigo chama você para a casa dele; **Visitar** abre o mapa lá dentro |
| Lembrete do mestre | 3 dias sem praticar, no máximo um a cada 3 dias (`InactivityReminderJob`) |
| Convite de guilda | Ao ser convidado; aceitar ou recusar marca como lida |
| Recompensa da guilda | Chefe derrotado ou desafio do clã batido, no fechamento da semana |
| Torneio cancelado | Menos de 4 inscritos no fechamento das inscrições |
| Prêmio do torneio | Joias pagas ao fim do torneio |

O inbox mostra as 50 mais recentes, agrupadas em hoje, esta semana e antes, com filtros Convites (amizade, visita, guilda), Recompensas (guilda e torneio, com o valor em `Amount` e `Currency`) e Avisos. O resultado da semana guarda o `WeekOutcome`, e o aviso do pet guarda o `ItemId`, para o painel mostrar o desenho dele. **Amigos**: convite pelo nome de usuário; um vínculo por par, em qualquer sentido (índice único em `UserLow`, `UserHigh`); não se convida a si mesmo.

- **Preferências de aviso** (`PlayerSettings`, tudo ligado por padrão): conselhos do mestre, convites (amizade, visita, guilda), eventos e torneios, pet com fome. Desligado, o aviso não é criado (`NotificationGate`), mas a pendência continua (o convite segue em Amigos e na Guilda). Boas-vindas, resultado da semana e recompensa da guilda sempre chegam.
- **Excluir conta**: anonimiza em uma transação (nome de exibição "Jogador excluído", sem bio; login, e-mail e senha trocados; entrada travada), desfaz as amizades, tira da guilda e encerra as sessões. Partidas e livro-razão ficam para não quebrar o histórico dos outros. Recusa durante uma partida e para o líder de uma guilda com outros membros.
- **Presença** (só para amizades aceitas): `InDuel` se o amigo tem partida ativa, `Online` se tem alguma conexão em tempo real aberta (o front mantém uma conexão leve com `/hubs/guild` enquanto há sessão), senão `Offline` com o "visto por último" (`PlayerProfiles.LastSeenAt`, gravado quando a última conexão cai; contagem em `OnlinePresence`). A lista de amigos traz `Presence`, `LastSeenAt`, liga e divisão; o `Where` ("Na Taberna · sala") continua.
- **Perfil de amigo** (`GET /players/{id}/profile`, 403 `not_friends` para quem não é amigo): o mesmo do pop-up do perfil, mais guilda, presença, "amigos desde", aproveitamento e o placar dos amistosos entre os dois.
- **Duelo amistoso entre amigos**: as mesmas regras do duelo de guilda (`FriendlyDuelService`: modo liberado para os dois, os dois livres, convite de 2 minutos em memória, partida `Friendly` sem rating, bits nem ouro). `DuelChallenged` (com `kind = "Friend"`) chega a quem foi desafiado; `DuelStarted` ou `DuelDeclined` a quem desafiou, por qualquer conexão do jogador. O aviso de desafio recebido aparece em qualquer tela.

### 4.10 Pets e mapa

- **Apelido** (`PetStates.Nickname`, opcional, 1 a 20 caracteres depois do trim): dado na compra ou trocado no Veterinário; as telas mostram o apelido e, embaixo, a espécie.
- Fome e felicidade de 0 a 100, caem 2 por hora (calculado na leitura). Alimentar: +40, 5 de ouro. Brincar: +30, uma vez por hora. Abaixo de 30, o pet fica triste (escurecido no mapa).
- **Mapa top-down** (ortogonal, tiles 16×16, assets da CraftPix) em Phaser com Arcade Physics: setas ou WASD a 6 tiles/s, Shift corre (×1,6), caixa de colisão nos pés, profundidade pelo y, câmera com zoom 3.
- O personagem é a skin equipada; o pet segue o jogador, e os pets dos outros jogadores da sala também os seguem. Na casa, o pet do dono passeia sozinho pelo cômodo (para todos, mesmo com o dono fora); por isso o dono não tem pet seguidor dentro da própria casa. O idle tem uma pausa entre os ciclos.
- **Construções** (com o nome sobre o telhado): Casa, Shopping, Biblioteca, Academia, Veterinário e Taberna. O Templo saiu do mapa (a Guilda fica na HUD). Entra-se com **E**, perto da porta (até 14 px); a saída dos interiores também é com E.
- **Pontos de interação** (E, até 20 px) pausam o movimento e abrem:

  | Onde | Abre |
  |---|---|
  | Casa: guarda-roupa / quadro | Modal: skins do jogador (troca na hora) / pop-up Amigos (só o dono; o visitante vê "Só o dono convida para esta casa.") |
  | Biblioteca, Academia, Veterinário e Shopping: balcão | **Tela de prédio** (abaixo) |

- **Telas de prédio**: fundos com as texturas de `assets/backgrounds` e vinheta escura nas bordas (Academia: parede de pedra; Biblioteca: `wall_bg` com estantes; Veterinário: `wall_bg` em cima e madeira no chão; Shopping: madeira). A coluna do mestre encolhe o balão (texto com clamp) antes do retrato e do balcão, que ficam sempre visíveis. Camada em tela cheia dentro do `/mundo` (o Phaser fica pausado por trás e não recarrega), sem topo nem HUD. Moldura comum (`shared/building-shell`): "‹ Voltar ao mapa" e o saldo no topo, o mestre do jogador atrás de um balcão com um balão de fala que muda conforme a tela, e o painel principal. "Voltar ao mapa" e Esc fecham e devolvem o jogador em frente ao balcão. `/academia` e `/veterinario` usam os mesmos componentes como rota, com "‹ Voltar".
  - **Biblioteca** (sem backend): trilhas de estudo em `biblioteca.data.ts` (Front-end com JavaScript, Algoritmos para duelos, Back-end com C# e .NET, Git e carreira, Python e dados, Banco de dados), cada uma com módulos e itens de documentação oficial, vídeos reais do YouTube (id, título e canal conferidos pelo oEmbed), Alura e práticas. Livro aberto com as trilhas; ao escolher uma, a página esquerda mostra o **roadmap** em SVG (viewBox 100×100, caminho pontilhado em curvas S ligando os marcos em zigue-zague, `roadmapPoints(n)`): concluído aceso com ✓, atual maior, pulsando (sem pulso com reduzir animações) e com a skin do jogador em cima, próximos apagados; o trecho até o atual fica dourado; clicar num marco abre o módulo. A página direita lista os itens como cards (vídeo: miniatura `img.youtube.com/vi/<id>/hqdefault.jpg`, título e canal; página: favicon do domínio com ícone de reserva, título, domínio e uma linha de descrição), cada um com a caixinha do checklist: abrir o link marca, a caixinha desmarca, e "N de M vistos". O módulo conclui sozinho quando todos os itens estão vistos. Progresso no navegador (`localStorage`, `devmania:biblioteca:<userId>`): `{ trilha: ["<módulo>|<url>", …] }`; o formato antigo (índices de módulos) vira todos os itens desses módulos.
  - **Academia**: ver 4.12.
  - **Veterinário**: lista dos pets com humor (o menor entre fome e felicidade: Feliz ≥ 60, Bem, Triste < 30) e o pet escolhido com o apelido em destaque (a espécie embaixo), o lápis para trocar o nome, a barra de humor, Alimentar, Brincar (com o tempo que falta) e Levar comigo (equipa no slot Pet). Sem pets, some o painel da direita: fica só a coluna com "Você ainda não tem um pet" e o atalho para o Shopping na aba Animais.
  - **Shopping**: abas Skins e Animais e a vitrine do item escolhido (comprar, "Faltam X", equipar). As skins aparecem por personagem e nível (nível 1 é o brinde do inventário, 2 em ouro, 3 em joias); os animais numa grade com a borda na cor da raridade e "Já é seu". Comprar um animal abre "Dê um nome ao seu …" (`shared/pet-name-dialog`: 1 a 20 caracteres, sugestão aleatória e 🎲), e a compra leva o apelido.
- **Taberna**: ao entrar no mapa da Taberna a tela vira duas colunas (jogo | chat), sem HUD e sem a coluna de salas; o canvas fica só na coluna do jogo (`overflow: hidden`, `contain: strict`); o mapa não tem mesas interativas. Em cima do jogo, "Taberna · N na sala" e "‹ Sair da taberna" (sai pela porta e volta ao mapa). À direita, um chat só, o "Chat da Taberna" (a mesa `taberna:papo`, onde todos ficam; 50 últimas, avisos de entrada e saída, 200 caracteres, uma mensagem por segundo, erro do hub embaixo do campo). A última mensagem de cada jogador aparece num balão sobre a cabeça por 5 s, cortada em 40 caracteres (`BUBBLE_MAX_CHARS`) para o balão não ficar grande; a mensagem inteira fica no chat.

- **Casa**: dentro de `casa:<dono>` a tela vira três colunas como na Taberna, sem HUD. À esquerda, "‹ Sair de casa", "Sua casa" ou "Casa de X", a lista "Na casa · N" (o dono primeiro, com o selo Dono; os outros com "chegou às HH:MM", do `JoinedAt` da presença) e "+ Convidar amigos" só para o dono; no meio, o jogo com "N na casa"; à direita, a "Conversa da casa" (o mesmo chat da Taberna). Em casa alheia, o nome e o pet do dono vêm de `GET /players/{dono}/profile`.
- **Pop-up Amigos** (`shared/social/friends-dialog`): o painel de amigos na variante larga, com duas colunas (adicionar amigo e convites recebidos e enviados | "Seus amigos N", busca e a lista com avatar da skin, Ver perfil, Desafiar e Convidar pra casa). Quem já está na casa fica sem o botão de convite, também no perfil. Esc fecha e devolve o foco; com o perfil ou o desafio aberto por cima, Esc fecha só ele.
- **Salas multiplayer**: as salas da Taberna (`taberna:<tema>`) e cada casa (`casa:<anfitrião>`), pelo `WorldHub`. Na casa entram só o dono e os amigos dele. A presença traz `JoinedAt` (a primeira entrada na sala; reconectar não muda). O chat da casa segue as regras da Taberna (200 caracteres, uma mensagem por segundo, 50 últimas), mas fica só em memória (`HouseChatStore`) e some quando a casa esvazia; só quem está na sala envia e recebe.

### 4.11 Mestre

O mestre escolhido no cadastro acompanha o jogador **sem IA**: regras fixas sobre as estatísticas, gravadas pelos jobs.

- **Estatísticas por assunto** (`PlayerTopicStats`; arrays, textos, objetos e mapas, pilhas e filas, recursão, matemática): envios (Verificar) da Prática e da Academia nos últimos 30 dias, com taxa de acerto, tempo médio, data da última prática e contagem por tipo de erro (resposta errada, tempo, execução, sintaxe). Recalculadas de hora em hora (`MentorStatsJob`).
- **Conselhos do dia** (`MentorRecommendations`), até 3, nesta ordem:
  1. assunto com 5 ou mais envios e menos de 60% de acerto (treinar);
  2. assunto parado há 3 dias ou mais (revisar);
  3. o erro mais comum, se tempo ou sintaxe superam os outros (complexidade ou "use o Rodar");
  4. acima de 80% em tudo que pratica (subir a dificuldade).

  Quem nunca praticou recebe o conselho de começar. São gravados às 4h (`MentorAdviceJob`) ou na primeira leitura do dia, e cada um tem um link para a Academia ou a Masmorra.
- **Chat do mestre** na batalha, com três perguntas fixas: por que falhei (pelo último envio), como melhorar o tempo (pelo assunto) e o que fazer agora (o primeiro conselho do dia).
- **Lembrete de inatividade**: 3 dias sem atividade manda uma mensagem ao inbox, repetida no máximo a cada 3 dias.

### 4.12 Academia

- **Treino pago em ouro**: o jogador escolhe assunto, dificuldade e 1, 3 ou 5 questões. Preço por questão: fácil 12, médio 20, difícil 35 (`TrainingPurchase`).
- **Treino grátis**: o crédito que a quest diária rápida marca (4.1) paga uma sessão de 1 questão na dificuldade da quest; cada crédito é usado uma vez.
- Problemas próprios (`TrainingProblems`), separados dos de quest e de duelo, sempre em JavaScript. O sorteio não repete questões na sessão; as resolvidas nos últimos 7 dias só entram se faltar problema novo.
- Rodar e Verificar como na Prática. Treino não paga ouro, mas cada questão resolvida conta para a guilda (4.14).
- **Tela**: à esquerda, "Treinos" com busca, ordenação (complexidade ↑/↓, menor acerto, nome) e filtros (recomendados pelo mestre, mais fracos, nunca treinados); um card por assunto com o número de problemas, o acerto e a complexidade (fixa no front: Arrays e Strings 1, Objetos e Matemática 2, Pilhas e filas e Recursão 3). O assunto de menor acerto ganha o selo "Dica do mestre". Ao escolher, "Configurar treino": dificuldade com o preço, quantidade, o treino grátis (switch que trava 1 questão na dificuldade do crédito) e o total. À direita, "Seu desempenho" dos últimos 30 dias: acerto, treinos feitos, tempo médio, barras por dia, acerto por assunto e os últimos treinos.

### 4.13 Taberna

- Quatro salas por tema: `taberna:javascript`, `taberna:html-css`, `taberna:carreira` e `taberna:papo`. O jogador escolhe a mesa e entra na sala pelo `WorldHub`.
- **Chat** por sala (`ChatMessages`, canal = nome da sala), até 200 caracteres, uma mensagem por segundo por jogador (em todos os canais), histórico das 50 últimas.
- **Canal Geral** (`taberna:geral`): chega a todos que estão em qualquer sala da Taberna; as mesmas regras e o mesmo banco. Não é sala de presença (fica fora de `TavernThemes` e da lista de salas). Entrar numa sala põe a conexão no grupo do Geral; sair da Taberna tira. Envio pelo hub `SendGeneralChat(texto)`, só para quem está na Taberna; histórico em `GET /tavern/rooms/geral/chat`.
- A tela da Taberna (salas, jogo e chat) está em 4.10.

### 4.14 Guildas e evento da semana

- Criar custa 100 de ouro (`GuildCreation`); nome e tag únicos (`GET /guilds/availability` diz qual já é usado); até 20 membros; um jogador só pode estar numa guilda.
- **Emblema**: escolhido na criação, um ícone (`shield`, `swords`, `flame`, `trophy`, `key`, `code`, `terminal`, `gem`, `heart`, `flag`, `chest`, `map`) sobre uma cor (azul, vermelho, verde, ouro, roxo, ciano, laranja, cinza); `Guilds.EmblemIcon` e `EmblemColor`, com `shield` + `azul` como padrão.
- **Cargos**: líder, oficial e membro. Líder e oficiais convidam; o líder expulsa qualquer um e o oficial só membros; só o líder troca cargos. O líder passa a liderança antes de sair.
- **Chat do clã** em `/hubs/guild`, com as mesmas regras da Taberna, visível só aos membros.
- **Desafio de duelo entre membros**: o convite vale 2 minutos, o modo precisa estar liberado para os dois e a partida é `Friendly` (4.2). `DuelChallenged` vem com `kind = "Guild"` e aparece no mesmo aviso de canto dos amigos, em qualquer tela; recusar avisa quem desafiou com `DuelDeclined`.
- **Semana da guilda** = semana da liga. Cada quest ou questão de treino resolvida por um membro vira uma atividade (`GuildActivities`, uma por jogador e origem):
  - **Desafio do clã**: meta de 5 atividades por membro. Batida, cada participante ganha 30 de ouro.
  - **Chefe da semana** (`WorldEvents`, 5 chefes em rodízio): 300 de vida por membro. O dano é 10, 20 ou 40 por fácil, médio ou difícil, e o nível × 10 no desafio semanal. Derrotado, cada participante ganha 50 de ouro.
  - O pagamento sai no fechamento da semana (`WorldEventJob`, `GuildReward`), com aviso no inbox. A tabela `GuildRewards` (jogador, tipo, período) impede pagar duas vezes.
  - O detalhe traz o top 5 de dano da semana. Depois do commit de uma quest ou treino, `GuildProgress` avisa a guilda e as barras descem ao vivo.
- **Membros no detalhe**: skin, liga, presença (a mesma dos amigos) e se é amigo de quem pede. Entrar ou sair do `/hubs/guild` manda `GuildPresence` aos outros membros. A busca traz o emblema e a liga média (a média das ligas dos membros, arredondada).
- **Tela da Guilda**: com guilda, duas áreas numa moldura de madeira. À esquerda, o salão com "Online N/M" e os membros online desenhados de frente; clicar abre o perfil de amigo ou, se não for amigo, um cartão com nome, cargo e liga. À direita, emblema, nome e `[TAG]`, e as abas Chat (o chat da Taberna, com a cor e o selo do cargo), Evento (chefe, regras de dano, desafio do clã, top 5 e "Recompensa garantida") e Membros (cargo, liga, status, Duelar pelo pop-up Desafiar, menu ⋮ por cargo com confirmação para expulsar e passar a liderança, convite e "Sair da guilda"). Sem guilda: pergaminho centralizado com os convites recebidos em cima, só quando há (`GET /guilds/invites`), e "Procurar guildas" (cada guilda com "Entrar", ou "Cheia" sem vaga) | "Criar guilda" em duas colunas iguais (empilham abaixo de 900 px); as listas rolam por dentro; o botão mostra "Faltam X de ouro" sem saldo.

### 4.15 Temporada e torneios

- **Temporada mensal** (`SeasonRules`, sem tabela): um tema por mês, só ambientação, e o modo dos torneios do mês, em rodízio Fit, Fix, Fit, Style. A Arena mostra a temporada atual.
- **Torneio semanal**, identificado pela sexta-feira (`Tournaments.FridayDate`, único):
  - **Inscrição**: liga Safira ou acima, com o modo do mês liberado (num mês de Style, só Rubi ou acima). Limite de 8, por ordem de chegada. Abre no domingo, e dá para entrar e sair até sexta às 18h (São Paulo).
  - **Chave**: eliminação simples com 8 vagas, ordenadas pelo rating do modo (desempate pela inscrição): 1×8, 4×5, 3×6, 2×7. Com 4 a 7 inscritos, as vagas que faltam viram bye para os mais bem colocados. Com menos de 4, o torneio é cancelado e os inscritos recebem aviso.
  - **Janelas**: quartas na sexta, semifinal no sábado e final no domingo, das 20h às 23h. Cada confronto é um duelo `Tournament` (MD3, sem rating, bits nem ouro).
  - **Pronto**: os dois clicam entre 20h e 21h, e a partida começa quando o segundo clica. Às 21h, quem clicou vence por W.O. Se nenhum dos dois clicou, os dois saem e o adversário seguinte passa por W.O. Partida já começada nunca leva W.O.
  - **Partida anulada** (sem vencedor): o par volta para o Pronto, com prazo até as 23h. Sem vencedor às 23h, os dois saem.
  - **Prêmios em joias**: 1º 50, 2º 25, e 10 para cada semifinalista que perdeu. Se a final não tem vencedor, os finalistas recebem o prêmio de semifinalista. Pagos pelo livro-razão (`TournamentPrize`), com aviso no inbox. A PK (torneio, jogador) em `TournamentPrizes` impede pagar duas vezes.
  - O `TournamentJob` roda a cada 5 minutos e é idempotente: cria o torneio da semana, fecha as inscrições, aplica W.O., avança a chave e paga. Sem hub próprio: o card da Arena consulta o `GET` a cada 5 s enquanto há Pronto pendente e entra no duelo quando o `matchId` chega.

## 5. Tempo real

Hubs fora de `/api/v1`, com o JWT em `access_token`. O jogador é identificado pelo UserId, não pela conexão.

| Hub | Cliente → servidor | Servidor → cliente |
|---|---|---|
| `/hubs/matchmaking` | `EnterQueue(mode)`, `LeaveQueue()` | `QueueStatus`, `MatchFound` |
| `/hubs/duel` | `JoinMatch`, `Submit`, `Test` (devolve o resultado), `SaveDraft`, `RequestSkip`, `AnswerSkip`, `Forfeit`, `SendChat`, `Report` | `RoundStarted`, `ValidationQueued`, `ValidationStarted`, `ValidationResult`, `OpponentProgress`, `FixProgress`, `StyleSubmitted`, `StyleEvaluating`, `StyleScores`, `SpectateSnapshot`, `RoundWon`, `SkipRequested`, `SkipAnswered`, `SkipExpired`, `OpponentDisconnected`, `OpponentReconnected`, `ChatMessage`, `MentorMessage`, `MatchEnded` |
| `/hubs/world` | `JoinRoom(sala, x, y)` (`taberna:<tema>` ou `casa:<anfitrião>`), `Move(x, y, direção, andando)` (até 10/s), `SendChat(texto)` (salas da Taberna e casas, só para quem está na sala), `SendGeneralChat(texto)` (canal Geral, para toda a Taberna), `RoomChat()` (histórico da casa em que o jogador está), `LeaveRoom()` | `PlayerJoined`, `PlayerMoved`, `PlayerLeft`, `ChatMessage` (para a sala; no Geral, para toda a Taberna) |
| `/hubs/guild` | `Rejoin()` (depois de entrar numa guilda), `SendChat(texto)` | `ChatMessage` (para o clã), `GuildChanged`, `GuildPresence` (um membro entrou ou saiu), `GuildProgress` (dano no chefe), `DuelChallenged`, `DuelStarted`, `DuelDeclined` (amistosos de guilda e de amigos) |

- O estado das partidas fica em memória (`MatchRegistry`, uma instância); cada evento importante é gravado no MySQL.
- Queda: 30 s para voltar; `JoinMatch` devolve o estado e o último rascunho.
- Cada jogador do estado (`DuelPlayerDto`) traz `skin`, `league`, `division` e `rating` (nulo abaixo de Safira; o bot usa a skin `silhueta`). O `MatchEnded` (`MatchRewardDto`) traz `opponentId` e `opponentRatingDelta`, este só quando o rating é visível.
- Regra violada volta como `HubException` com mensagem em português.

## 6. Sandbox e avaliador do Style

| `Sandbox:Provider` | Implementação | Uso |
|---|---|---|
| `Local` | `LocalNodeSandboxClient`: processo `node` com o harness, testes pelo `stdin`, mata o processo no tempo limite, limita a saída. Só JavaScript | Só Development: a API não inicia com ele em outro ambiente |
| `Piston` | `PistonSandboxClient`, HTTP em `Sandbox:BaseUrl` | Staging e Production |

- Harnesses em `Infrastructure/Sandbox/Harnesses` (JavaScript, Python, C#): leem os testes do `stdin` e imprimem uma linha JSON por teste. Igualdade profunda; laço infinito cortado pelo tempo.
- No modo projeto (Fix e desafios semanais), os arquivos viram módulos com um `require` mínimo no mesmo `vm`.
- Teste oculto que falha aparece só como "falhou no teste N".
- **Style**: Playwright com Chromium, um contexto descartável por tela, sem JavaScript, offline (só `data:` passa), na largura e altura da tela (480×360 em Rubi e Ametista, 640×480 em Diamante e Cristal). A referência é renderizada pelo `StyleReferenceJob` e guardada no banco. Instale o Chromium uma vez com o `playwright.ps1` do build da API.

## 7. Banco

```mermaid
erDiagram
    Users ||--|| PlayerProfiles : tem
    Users ||--|{ PlayerModeRatings : "um por modo"
    Users ||--|| PlayerLeagues : esta_em
    Users ||--o{ LedgerEntries : movimenta
    Users ||--o| PlayerStreaks : ofensiva
    Users ||--o{ InboxMessages : recebe
    Users ||--o{ Friendships : convida
    QuestProblems ||--o{ Quests : "vira quest"
    Users ||--o{ QuestCompletions : resolve
    Matches ||--|{ MatchPlayers : "2 jogadores"
    Matches ||--|{ MatchRounds : rodadas
    LeagueWeeks ||--o{ LeagueGroups : agrupa
    LeagueGroups |o--o{ LeagueGroupMembers : "até 30"
    Items ||--o{ Inventory : ""
    Inventory ||--o| EquippedItems : slot
    Inventory ||--o| PetStates : cuidado
    Users ||--o{ PlayerTopicStats : "um por assunto"
    TrainingSessions ||--|{ TrainingSessionItems : questoes
    Guilds ||--|{ GuildMembers : "até 20"
    Guilds ||--o{ GuildActivities : semana
    WorldEvents ||--o{ GuildActivities : "dano no chefe"
    Tournaments ||--o{ TournamentEntries : "até 8"
    Tournaments ||--|{ TournamentMatches : chave
    Tournaments ||--o{ TournamentPrizes : premios
```

| Grupo | Tabelas |
|---|---|
| Identidade e perfil | `Users` (+ tabelas do Identity), `PlayerProfiles` (com `LastSeenAt`), `PlayerSettings` (avisos do inbox), `Masters` (7), `EmailVerificationCodes` (só o hash) |
| Competição | `PlayerModeRatings`, `PlayerLeagues`, `GameModes`, `LeagueWeeks`, `LeagueGroups`, `LeagueGroupMembers` |
| Duelos | `DuelProblems` (129, 3 de colocação), `DuelProblemTests`, `PlacementChallenges`, `Matches`, `MatchPlayers`, `MatchRounds`, `RecentChallenges`, `PlayerReports` |
| Fix e Style | `FixProjects` (9), `FixProjectFiles`, `FixProjectTests`, `FixVariants`, `StyleTemplates` (16, PNG em `mediumblob`) |
| Prática | `QuestProblems` (13), `QuestProblemTests`, `QuestProblemStarters`, `QuestProblemHints`, `QuestProblemFiles` (projetos semanais), `QuestProblemLikes`, `Quests`, `QuestSessions`, `QuestHintUnlocks`, `QuestCompletions`, `Submissions`, `TerminalCommands` |
| Soluções | `QuestSolutions`, `SolutionLikes`, `SolutionComments` |
| Economia | `LedgerEntries`, `Items`, `Inventory`, `EquippedItems`, `PetStates` |
| Social | `PlayerStreaks`, `InboxMessages`, `Friendships`, `ChatMessages` |
| Mestre e Academia | `PlayerTopicStats`, `MentorRecommendations`, `MentorStates`, `FreeTrainingCredits`, `TrainingProblems`, `TrainingProblemTests`, `TrainingSessions`, `TrainingSessionItems` |
| Guildas | `Guilds`, `GuildMembers`, `GuildInvites`, `GuildActivities`, `GuildRewards`, `WorldEvents` |
| Torneios | `Tournaments`, `TournamentEntries`, `TournamentMatches`, `TournamentPrizes` |
| Quartz | `QRTZ_*`, criadas pelo próprio Quartz (`ProvisionSchema`), fora das migrations |

**Garantias**:

- Saldo nunca negativo (regra e `CHECK`).
- Gasto e lançamento na mesma transação, com `Version` e até 3 tentativas em conflito.
- PKs compostas impedem recompensa e item duplicados.
- Um preço por item (`CHECK`); grupo de até 30 com `Version`.
- Uma semana por início; uma linha por jogador e semana.
- Exatamente um desafio por rodada (`CHECK`); uma amizade por par.
- Uma atividade de guilda por jogador e origem; uma recompensa por jogador, tipo e período; um evento por semana.
- Um torneio por sexta; uma vaga por (torneio, fase, posição); um prêmio por jogador e torneio; `Version` no torneio e em cada confronto da chave.
- Uma solução por jogador, problema e linguagem; uma curtida por jogador na quest e em cada solução.

**Migrations** (em `backend/`): `dotnet ef migrations add <Nome> --project src/Infrastructure --startup-project src/Api --output-dir Data/Migrations` e `dotnet ef database update --project src/Infrastructure --startup-project src/Api`. Em deploy, o pipeline gera e roda um migration bundle.

## 8. API

Prefixo `/api/v1` (menos `/health`). 🔒 exige `Authorization: Bearer`. Erros em ProblemDetails com `code` estável e mensagem em português. Rate limiting nas rotas de autenticação.

| Área | Rotas |
|---|---|
| Cadastro | `POST /auth/email-code`, `POST /auth/email-code/verify`, `GET /auth/username-available`, `POST /auth/register`, `POST /auth/login`, `GET /masters`, `POST /auth/password` 🔒 (`{ currentPassword, newPassword }`; devolve token novo), `POST /auth/logout-all` 🔒 |
| Perfil 🔒 | `GET /players/me` (saldos, liga, ratings, ofensiva, não lidas), `PUT /players/me`, `GET /players/me/profile` (pop-up do perfil), `GET /players/me/streak` (`year`, `month`; calendário da ofensiva), `GET /players/me/ledger` (`currency` = `Gold` ou `Jewel`, `page`, `pageSize` até 50; motivo em texto), `GET /players/{id}/profile` (só amigos), `GET /players/lookup?userName=` (busca por @nome: perfil público e a relação `None`, `Friend`, `Outgoing`, `Incoming` ou `Self`; não convida), `GET` e `PUT /players/me/settings` (avisos do inbox), `DELETE /players/me` (`{ userName }`) |
| Prática 🔒 | `GET /quests/today`, `GET /quests/{id}`, `POST /quests/{id}/start`, `/pause`, `/like`, `/run`, `/submit` (no projeto, `files`), `/hints/{ordem}`, `POST /terminal/commands` (`{ command, questId? }`) |
| Soluções 🔒 | `GET /quests/{id}/solutions` (`filter` = `Likes`, `Used` ou `Mine`; `language`, `page`, `pageSize`), `POST /solutions/{id}/like`, `GET` e `POST /solutions/{id}/comments` |
| Duelos 🔒 | `GET /placement`, `POST /placement/start`, `GET /matches/history`, `GET /matches/{id}`, `POST /matches/{id}/report`, `GET /style-templates/{id}/image` |
| Admin 🔒 | `GET /duel-problems`, `POST /duel-problems`, `POST /duel-problems/{id}/approve` (e-mails em `Admin:Emails`) |
| Ligas 🔒 | `GET /leagues/me/group`, `GET /leagues/global` |
| Loja 🔒 | `GET /shop/items`, `POST /shop/items/{id}/purchase` (corpo opcional `{ nickname }` para pet, 1 a 20 caracteres), `GET /inventory`, `PUT` e `DELETE /inventory/equipment/{slot}` |
| Pets 🔒 | `GET /pets` (com `Nickname`), `PUT /pets/{itemId}/name` (`{ name }`, 1 a 20 caracteres; `invalid_pet_name`), `POST /pets/{itemId}/care` (`Feed` ou `Play`) |
| Inbox 🔒 | `GET /inbox`, `POST /inbox/{id}/read`, `POST /inbox/read-all` |
| Casa 🔒 | `POST /house/invites` (`{ friendId }`, só amigos aceitos) |
| Mestre 🔒 | `GET /mentor/today` (conselhos do dia), `POST /mentor/chat` (`{ question }`) |
| Academia 🔒 | `GET /academy/topics`, `POST /academy/sessions` (assunto, dificuldade e quantidade, ou `freeCreditId`), `GET /academy/sessions/{id}`, `POST /academy/sessions/{id}/items/{ordem}/run` e `/submit`, `POST /academy/sessions/{id}/abandon` (sai no meio: some do histórico e do desempenho, as submissões dela são apagadas e as estatísticas por assunto refeitas; o ouro não volta; 422 se já terminou), `GET /stats/me` |
| Taberna 🔒 | `GET /tavern/rooms`, `GET /tavern/rooms/{tema}/chat` |
| Guildas 🔒 | `GET /guilds/mine`, `GET /guilds` (com emblema e liga média), `GET /guilds/availability` (`name`, `tag`), `POST /guilds` (com `emblemIcon` e `emblemColor`), `GET /guilds/invites` (convites abertos para mim), `POST /guilds/invites`, `POST /guilds/invites/{id}/accept` e `/decline`, `POST /guilds/{id}/join` (entra direto numa guilda com vaga, sem convite), `POST /guilds/leave`, `DELETE /guilds/members/{userId}`, `PUT /guilds/members/{userId}/role`, `GET /guilds/chat`, `POST /guilds/duels`, `POST /guilds/duels/{id}/accept` e `/decline` |
| Torneios 🔒 | `GET /tournaments` (temporada, torneio em andamento e próximo), `POST` e `DELETE /tournaments/{id}/entry`, `POST /tournaments/matches/{id}/ready` |
| Amigos 🔒 | `GET /friends` (com presença e liga), `POST /friends` (`{ userName }`), `POST /friends/{id}/accept`, `POST /friends/{id}/decline`, `DELETE /friends/{id}`, `POST /friends/{userId}/duels` (`{ mode }`), `POST /friends/duels/{id}/accept`, `POST /friends/duels/{id}/decline` |
| Dev 🔒 | `POST /dev/leagues/close-week`, `POST /dev/wallet/grant`, `POST /dev/players/league`, `POST /dev/tournaments/advance` (adianta o relógio do torneio até o próximo marco e roda o job), `POST /dev/players/seed` (sem login; `{ count, prefix, password, league, division, gold, jewels, friends, ratingMin, ratingMax, rankedWeek, trainings }`: cria até 20 contas `teste1`, `teste2`… com senha `teste1234`, amigas entre si e de quem chamou, se estiver logado; por padrão já prontas para testar tudo: Rubi 2, 50.000 de ouro e 1.000 joias, 8 ranqueadas na semana e 6 treinos terminados; `ratingMin`/`ratingMax` espalham o rating dos modos entre as contas; `rankedWeek` registra partidas ranqueadas na semana pelo mesmo `LeagueService` das partidas de verdade, e 5 ou mais colocam a conta no grupo da liga; `trainings` cria treinos terminados nos últimos 10 dias, com submissões e estatísticas por assunto) (só Development e Testing) |
| Saúde | `GET /health` (API, MySQL e sandbox) |

Swagger em `/swagger`; coleção e ambientes do Postman em `docs/postman/`.

## 9. Jobs

| Job | Quando | O que faz |
|---|---|---|
| `WeeklyLeagueJob` | Domingo 0h (São Paulo) e ao iniciar | Fecha as semanas vencidas, manda o resultado ao inbox e coloca em grupos quem já tem 5 partidas |
| `FixVariantJob` | De hora em hora (:00) e ao iniciar | Mantém 3 variantes prontas por projeto do Fix |
| `StyleReferenceJob` | De hora em hora (:30) e ao iniciar | Renderiza as telas do Style sem imagem |
| `PetCareReminderJob` | De hora em hora (:15) e ao iniciar | Avisa no inbox quem tem pet triste |
| `MentorStatsJob` | De hora em hora (:45) e ao iniciar | Recalcula as estatísticas por assunto |
| `MentorAdviceJob` | Todo dia às 4h | Grava os conselhos do dia |
| `InactivityReminderJob` | Todo dia às 18h | Lembrete do mestre para quem sumiu há 3 dias |
| `WorldEventJob` | Domingo 0h05 e ao iniciar | Paga as recompensas da guilda da semana encerrada e cria o chefe da nova |
| `TournamentJob` | A cada 5 min e ao iniciar | Cria o torneio da semana, fecha inscrições, aplica W.O., avança a chave e paga os prêmios |

Sem o Workers, a partida gera variante e imagem na hora, e o mestre grava os conselhos na primeira leitura do dia; a virada perdida é feita na próxima execução.

## 10. Ambientes e deploy

| Ambiente | `ASPNETCORE_ENVIRONMENT` | Configuração | Sandbox |
|---|---|---|---|
| Desenvolvimento | `Development` | `appsettings.Development.json` + user-secrets | Node local (ou Piston por túnel SSH) |
| Homologação | `Staging` | `appsettings.Staging.json` + variáveis de ambiente | Piston |
| Produção | `Production` | `appsettings.Production.json` + variáveis de ambiente | Piston |

Variáveis: `ConnectionStrings__DefaultConnection`, `Jwt__Key`, `Jwt__Issuer`, `Jwt__Audience`, `Sandbox__Provider`, `Sandbox__BaseUrl`, `Smtp__Host`, `Smtp__Port`, `Smtp__User`, `Smtp__Password`, `Smtp__From`, `Cors__AllowedOrigins__0`, `Admin__Emails__0`. Segredos nunca vão para o Git. Sem SMTP no Development, o código de verificação sai no log da API.

**VPS** (Ubuntu 22.04+, Docker Compose), tudo na rede externa `edge`:

| Pasta | Sobe | Quando |
|---|---|---|
| `deploy/edge` | Nginx (HTTPS, proxy, WebSocket em `/hubs`) e certbot | Uma vez |
| `sandbox` | Piston compartilhado, porta só em `127.0.0.1:2000`; depois `./install-packages.sh` | Uma vez |
| `deploy/app` | API, Workers, front SSR e MySQL de um ambiente (`docker compose -p devmania-<ambiente>`) | A cada deploy |

1. Instale o Docker, crie o usuário `deploy` (grupo `docker`, só chave SSH), libere 22/80/443 e aponte o DNS dos dois domínios.
2. `docker network create edge`; copie `deploy/edge` e `sandbox` para `~/devmania/`.
3. Piston: `docker compose up -d && ./install-packages.sh`.
4. Edge: preencha o `.env`, emita os certificados com `certbot certonly --standalone` e `docker compose up -d`.
5. GitHub: branch `develop` (homologação) e `main` (produção); Environments `staging` e `production` com os secrets `VPS_HOST`, `VPS_USER`, `VPS_SSH_KEY`, `VPS_KNOWN_HOSTS`, `MYSQL_ROOT_PASSWORD`, `MYSQL_PASSWORD`, `JWT_KEY`, `SMTP_*` e `ADMIN_EMAIL`.

**Pipeline** (`.github/workflows/deploy.yml`): roda `backend.yml` e `frontend.yml`, publica `devmania-api`, `devmania-workers` e `devmania-front` no GHCR com a tag do commit, gera o `efbundle`, envia tudo por SSH e roda `deploy/scripts/deploy.sh` (imagens, MySQL, migrations, serviços, `/health`).

**Backup**: `deploy/scripts/backup.sh <ambiente>` no crontab, 14 dias de `mysqldump` na VPS; a cópia para fora da VPS precisa de um destino.

**Desenvolvimento com o Piston da VPS**: `ssh -N -L 2000:127.0.0.1:2000 usuario@ip-da-vps` e `dotnet user-secrets set "Sandbox:Provider" "Piston" --project src/Api`.

## 11. Arte do mapa

Os pacotes da CraftPix ficam extraídos em `assets/craftpix/<pacote>/`, na raiz e **fora do Git** (regra `/assets/` no `.gitignore`). A licença não permite redistribuir os arquivos originais: só os PNGs listados em `tools/game/copy.mjs` entram no repositório, em `frontend/public/game/` (servido em `/game/...`).

`node tools/game/build.mjs [--preview <pasta>]`, na raiz:

1. copia os PNGs (as versões com sombra, nomes em minúsculas; quando um `.tmx` do pacote depende da cópia em `Tiled_files`, usa essa);
2. gera os mapas `.tmj` (`tools/game/maps/*.mjs`), partindo dos `.tmx` dos pacotes quando existem;
3. confere cada mapa (`validate.mjs`): portas, interações e NPCs que abrem telas ao alcance do spawn;
4. gera o `manifest.json`: grade de cada folha, quadros desenhados por direção (`framesByRow`), pés (`feet`) e o recorte do personagem (`bounds`).

| Pasta em `frontend/public/game/` | Conteúdo |
|---|---|
| `characters/skins/<id>/` | `idle.png`, `walk.png`, `run.png`: quadros 64×64, 4 linhas (baixo, esquerda, direita, cima; nas de orc e monstro, baixo, cima, esquerda, direita) |
| `characters/npcs/`, `characters/inimigos/` | NPCs e inimigos (arte do pacote do templo; grades no `tools/game/sheets.mjs`) |
| `pets/<id>.png` | Animais: 6 colunas × 8 linhas (idle nas linhas 0–3, andando nas 4–7; baixo, cima, esquerda, direita) |
| `tilesets/` | Tilesets 16×16 por pacote, mais `colisao.png` (o tile da camada `Colisao`) |
| `objects/` | Árvores, arbustos e pedras soltos (coleção de imagens no Tiled) |
| `sfx/` | Efeitos sonoros, carregados pelo Howler sob demanda. Um arquivo por som, com a extensão em `SFX_FILES` (`services/sfx.ts`): o Howler escolhe pelo formato, não pela existência. Sem o arquivo, o som fica mudo. Origem: pacotes CC0 do Kenney (`LICENSE-kenney.txt`) — Interface Sounds (`click` ← click_003, `round-start` ← bong_001, `test-pass` ← confirmation_001, `test-fail` ← error_004, `skip` ← question_002, `tick` ← tick_002, `chat` ← pluck_001), UI Audio (`hover` ← rollover2) e Digital Audio (`match-found` ← three_tone_1, `submit` ← high_up, `round-won` ← zap_three_tone_up, `round-lost` ← zap_three_tone_down, `victory` ← power_up_3, `defeat` ← low_down). Para trocar, substitua o arquivo e, se mudar a extensão, `SFX_FILES` |
| `ui/` | Interface de RPG e ícones: `ui/icones` (nomes em `shared/game-icon/game-icons.ts`, desenhados por `app-game-icon`) e `ui/rpg` (recortes em `styles.css`, classes `rpg-*`). Antes de desenhar ícone, moldura ou botão em CSS/SVG, use estes |
| `maps/*.tmj` | mundo (80×60), casa, loja, biblioteca, academia, veterinario, taberna |

As convenções de camadas e objetos e como editar no Tiled estão em [mapas.md](mapas.md). Para acrescentar skin, NPC, pet ou mapa: os PNGs, uma entrada em `tools/game/sheets.mjs` (e em `copy.mjs`) e, se for comprável, um item no seed.

## 12. Créditos

| Arquivo ou pasta | Autor | Origem | Licença |
|---|---|---|---|
| `frontend/public/game/` (personagens, pets, tilesets, objetos, UI e ícones) | CraftPix | craftpix.net (pacotes listados em `tools/game/copy.mjs`) | Licença da CraftPix: uso em jogos permitido, sem redistribuir os arquivos originais |
| Mapas `.tmj` | Equipe DevMania | Gerados por `tools/game` a partir dos mapas dos pacotes | Do projeto |
| Mestres, logotipos e ícones de `src/app/assets` | insira aqui | insira aqui | insira aqui |
