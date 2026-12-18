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
- No front, tudo que depende do navegador (Phaser, Monaco, SignalR, timers) fica atrás de `isPlatformBrowser`.

## 2. Stack

| Parte | Tecnologia |
|---|---|
| API | ASP.NET Core Web API, C#, .NET 10 |
| Banco | MySQL 8 (`utf8mb4`), EF Core 10 com `MySql.EntityFrameworkCore` (Oracle), code-first |
| Autenticação | ASP.NET Core Identity, JWT de 8 h, verificação de e-mail por código (MailKit) |
| Tempo real | SignalR (`/hubs/matchmaking`, `/hubs/duel`, `/hubs/world`) |
| Jobs | Quartz.NET 4 com store no MySQL |
| Sandbox | Processo `node` local (Development) ou Piston auto-hospedado |
| Avaliador do Style | Playwright para .NET com Chromium headless |
| Observabilidade | Serilog, health checks em `/health` |
| Documentação da API | Swagger (Swashbuckle, `[EndpointSummary]`) e coleção do Postman |
| Testes | xUnit, WebApplicationFactory com MySQL real; Vitest no Angular |
| Front | Angular 21 (signals, standalone, SSR, zoneless), Phaser 3.90 + Tiled, Monaco Editor, GSAP, `@microsoft/signalr` |
| CI/CD | GitHub Actions, GitHub Container Registry, Docker Compose numa VPS |

## 3. Camadas e pastas

| Camada | Pasta | Responsabilidade |
|---|---|---|
| Domain | `backend/src/Domain` | Entidades e regras puras (`EloCalculator`, `KFactorPolicy`, `BitsCalculator`, `LeagueRules`, `PlacementMapper`, `DuelRules`, `FixLineRules`, `VisualSimilarity`, `PetCareRules`, `StreakRules`). Não depende de nada |
| Application | `backend/src/Application` | Casos de uso por feature (`Auth`, `Players`, `Practice`, `Duels`, `Fix`, `Style`, `Leagues`, `Shop`, `Pets`, `World`, `Social`) e as interfaces que a Infrastructure implementa |
| Infrastructure | `backend/src/Infrastructure` | EF Core, repositórios, Identity, JWT, SMTP, clientes do sandbox, harnesses, Playwright, seed |
| Api | `backend/src/Api` | Controllers, hubs, erros (ProblemDetails), rate limiting, Swagger, health checks |
| Workers | `backend/src/Workers` | Host do Quartz com os jobs |
| Testes | `backend/tests` | `Domain.Tests`, `Application.Tests` (fakes em memória), `Api.IntegrationTests` (MySQL real e sandbox falso) |

Os projetos e namespaces se chamam `DevMania.*`; as pastas não têm o prefixo.

**Front** (`frontend/src/app`):

| Pasta | Conteúdo |
|---|---|
| `core/api` | Clientes HTTP (`*-api.ts`) e DTOs (`*.models.ts`) |
| `core/realtime` | Canal SignalR e clientes dos hubs (`duel-client`, `matchmaking-client`, `world-client`) |
| `services` | Estado da tela em signals (sessão, carteira, batalha, duelo, loja, inbox e amigos) |
| `components/layout` | Barra lateral, cabeçalho, painel do inbox e a landing page |
| `components/pages` | Telas: Masmorra, batalha, Arena, duelo, colocação, Ligas, Mapa, Oficina, Veterinário, Ajustes, login e cadastro |

## 4. Regras do jogo

### 4.1 Prática

- 3 **quests diárias** (iguais para todos, por rotação dos problemas aprovados) e um **desafio semanal** por dia, de nível 1 (domingo) a 7 (sábado). Só o do dia atual pode ser jogado. O dia segue `America/Sao_Paulo`.
- Ouro na primeira conclusão: fácil 10, médio 20, difícil 40; semanal = nível × 10.
- Até 3 dicas por quest, a 25% do ouro da quest (arredondado).
- **Rodar/Debug** roda só os testes públicos, com `console.log` e retorno; **Verificar** roda todos e paga.
- Linguagens: JavaScript com o sandbox local; JavaScript, Python e C# com o Piston.
- Resolver uma diária rápido (5/10/15 min) tem 50% de chance de marcar um treino grátis.

### 4.2 Duelos

Sempre em JavaScript, melhor de 3 rodadas (MD3); a última é a mais difícil.

| Modo | Libera em | Rodada | Vence | Bits |
|---|---|---|---|---|
| Fit | Madeira | Função; fila de validação única, um envio por jogador | Primeiro envio que passa em todos os testes | ×1,0 |
| Fix | Safira | Projeto com linhas removidas (2, 3 ou 5 bugs); progresso = bugs com testes passando | Primeiro a passar em tudo | ×1,2 |
| Style | Rubi | Replicar uma tela em HTML/CSS; entrega única, depois assiste o adversário | Maior nota (0 a 100); empate, quem entregou antes | ×1,1 |

- **Liga da partida**: pela média do rating do modo (< 550 Madeira, +100 por liga, ≥ 1050 Cristal), com piso na liga que libera o modo.
- **Dificuldades** por liga: Madeira F-F-M, Pedra F-M-M, Safira F-M-D, Rubi M-M-D, Ametista M-D-D, Diamante e Cristal D-D-D.
- **Tempo**: Fit e Fix 10 min; Style 12/15/20/25 min (Rubi/Ametista/Diamante/Cristal). Ninguém terminou: o desafio troca e o tempo recomeça.
- **Pular**: até 2 por jogador, depois de 30 s; o adversário tem 15 s para aceitar.
- **Desistir**: na 1ª rodada quem sai não perde rating nem ganha ouro e a partida não conta para a semana nem para a ofensiva; depois, é derrota normal. Queda sem volta em 30 s conta igual.
- **Ouro**: vitória 30, derrota 10. Os 3 últimos desafios de cada jogador, por modo, não se repetem.
- **Style, nota**: pixel a pixel com tolerância (até 32 por canal, a até 2 px, nos dois sentidos), só nos pixels com desenho. Só um entregou: vence com nota ≥ 50.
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
- Rating visível a partir de Safira.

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
- Torneios: a partir de Safira (ainda não implementados).

### 4.6 Matchmaking

Pelo rating do modo: ±50, ±100, ±200, ±250 e depois +50 por minuto; cada faixa espera 1 minuto. Status a cada 5 s. Sem bots no ranqueado.

### 4.7 Economia

| Moeda | Ganha | Gasta |
|---|---|---|
| Ouro | 50 no cadastro, quests, duelos, ofensiva | Dicas, itens Comum a Rara, comida do pet |
| Joias | Ainda sem fonte no jogo (crédito de teste no Development) | Itens Épica, Lendária e Mítica |
| Bits | Duelos ranqueados | Só pontuação semanal |

Motivos do livro-razão: `SignupBonus`, `QuestReward`, `HintPurchase`, `DuelReward`, `ItemPurchase`, `DevGrant`, `PetFood`, `StreakReward`.

**Loja**: 27 itens (12 skins e 15 pets), slots `Weapon`, `Head`, `Torso`, `Back`, `Feet` e `Pet`, um item por slot.

### 4.8 Ofensiva

- Um dia (São Paulo) conta se o jogador resolveu pelo menos uma quest (diária ou semanal) ou terminou um duelo ranqueado que conta para a semana.
- Dia seguinte soma 1; pular um dia zera; guarda a atual e a maior (`PlayerStreaks`).
- A cada 7 dias seguidos, 20 de ouro (`StreakReward`).
- Registrada dentro da mesma transação da quest ou do fechamento do duelo (`StreakService`).

### 4.9 Inbox e amigos

| Mensagem | Quando |
|---|---|
| Boas-vindas | No cadastro, assinada pelo mestre escolhido |
| Resultado da semana | No fechamento: subiu, desceu, continua ou fora do ranking |
| Pet precisa de você | Pet triste, no máximo 1 aviso por pet por dia (`PetCareReminderJob`) |
| Convite de amizade | Ao receber um convite; aceitar ou recusar marca como lida |

O inbox mostra as 50 mais recentes. **Amigos**: convite pelo nome de usuário; um vínculo por par, em qualquer sentido (índice único em `UserLow`, `UserHigh`); não se convida a si mesmo.

### 4.10 Pets e mapa

- 15 pets. Fome e felicidade de 0 a 100, caem 2 por hora (calculado na leitura). Alimentar: +40, 5 de ouro. Brincar: +30, uma vez por hora. Abaixo de 30, fica triste (escurecido no mapa).
- Mapa isométrico em Phaser: setas ou WASD, 4,5 tiles/s, colisão pela camada `colisao`, profundidade pelo y. Perto de uma porta (1 tile) aparece "E: entrar em …".
- O personagem é a skin do jogador; o pet equipado o segue.
- Portas: Oficina e Veterinário abrem a tela; Taberna troca de cena; Academia, Biblioteca e Casa mostram "em breve".
- A **Taberna** é o único lugar multiplayer: presença em memória e posições pelo `WorldHub`.

## 5. Tempo real

Hubs fora de `/api/v1`, com o JWT em `access_token`. O jogador é identificado pelo UserId, não pela conexão.

| Hub | Cliente → servidor | Servidor → cliente |
|---|---|---|
| `/hubs/matchmaking` | `EnterQueue(mode)`, `LeaveQueue()` | `QueueStatus`, `MatchFound` |
| `/hubs/duel` | `JoinMatch`, `Submit`, `SaveDraft`, `RequestSkip`, `AnswerSkip`, `Forfeit`, `SendChat`, `Report` | `RoundStarted`, `ValidationQueued`, `ValidationStarted`, `ValidationResult`, `FixProgress`, `StyleSubmitted`, `StyleEvaluating`, `StyleScores`, `SpectateSnapshot`, `RoundWon`, `SkipRequested`, `SkipAnswered`, `SkipExpired`, `OpponentDisconnected`, `OpponentReconnected`, `ChatMessage`, `MentorMessage`, `MatchEnded` |
| `/hubs/world` | `JoinTavern(x, y)`, `Move(x, y, direção, andando)` (até 10/s), `LeaveTavern()` | `PlayerJoined`, `PlayerMoved`, `PlayerLeft` |

- O estado das partidas fica em memória (`MatchRegistry`, uma instância); cada evento importante é gravado no MySQL.
- Queda: 30 s para voltar; `JoinMatch` devolve o estado e o último rascunho.
- Regra violada volta como `HubException` com mensagem em português.

## 6. Sandbox e avaliador do Style

| `Sandbox:Provider` | Implementação | Uso |
|---|---|---|
| `Local` | `LocalNodeSandboxClient`: processo `node` com o harness, testes pelo `stdin`, mata o processo no tempo limite, limita a saída. Só JavaScript | Só Development: a API não inicia com ele em outro ambiente |
| `Piston` | `PistonSandboxClient`, HTTP em `Sandbox:BaseUrl` | Staging e Production |

- Harnesses em `Infrastructure/Sandbox/Harnesses` (JavaScript, Python, C#): leem os testes do `stdin` e imprimem uma linha JSON por teste. Igualdade profunda; laço infinito cortado pelo tempo.
- No modo projeto (Fix), os arquivos viram módulos com um `require` mínimo no mesmo `vm`.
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
```

| Grupo | Tabelas |
|---|---|
| Identidade e perfil | `Users` (+ tabelas do Identity), `PlayerProfiles`, `Masters` (7), `EmailVerificationCodes` (só o hash) |
| Competição | `PlayerModeRatings`, `PlayerLeagues`, `GameModes`, `LeagueWeeks`, `LeagueGroups`, `LeagueGroupMembers` |
| Duelos | `DuelProblems` (129, 3 de colocação), `DuelProblemTests`, `PlacementChallenges`, `Matches`, `MatchPlayers`, `MatchRounds`, `RecentChallenges`, `PlayerReports` |
| Fix e Style | `FixProjects` (9), `FixProjectFiles`, `FixProjectTests`, `FixVariants`, `StyleTemplates` (16, PNG em `mediumblob`) |
| Prática | `QuestProblems` (13), `QuestProblemTests`, `QuestProblemStarters`, `QuestProblemHints`, `Quests`, `QuestSessions`, `QuestHintUnlocks`, `QuestCompletions`, `Submissions`, `TerminalCommands` |
| Economia | `LedgerEntries`, `Items`, `Inventory`, `EquippedItems`, `PetStates` |
| Social | `PlayerStreaks`, `InboxMessages`, `Friendships` |
| Quartz | `QRTZ_*`, criadas pelo próprio Quartz (`ProvisionSchema`), fora das migrations |

**Garantias**:

- Saldo nunca negativo (regra e `CHECK`).
- Gasto e lançamento na mesma transação, com `Version` e até 3 tentativas em conflito.
- PKs compostas impedem recompensa e item duplicados.
- Um preço por item (`CHECK`); grupo de até 30 com `Version`.
- Uma semana por início; uma linha por jogador e semana.
- Exatamente um desafio por rodada (`CHECK`); uma amizade por par.

**Migrations** (em `backend/`): `dotnet ef migrations add <Nome> --project src/Infrastructure --startup-project src/Api --output-dir Data/Migrations` e `dotnet ef database update --project src/Infrastructure --startup-project src/Api`. Em deploy, o pipeline gera e roda um migration bundle.

## 8. API

Prefixo `/api/v1` (menos `/health`). 🔒 exige `Authorization: Bearer`. Erros em ProblemDetails com `code` estável e mensagem em português. Rate limiting nas rotas de autenticação.

| Área | Rotas |
|---|---|
| Cadastro | `POST /auth/email-code`, `POST /auth/email-code/verify`, `GET /auth/username-available`, `POST /auth/register`, `POST /auth/login`, `GET /masters` |
| Perfil 🔒 | `GET /players/me` (saldos, liga, ratings, ofensiva, não lidas), `PUT /players/me` |
| Prática 🔒 | `GET /quests/today`, `GET /quests/{id}`, `POST /quests/{id}/start`, `/run`, `/submit`, `/hints/{ordem}`, `POST /terminal/commands` |
| Duelos 🔒 | `GET /placement`, `POST /placement/start`, `GET /matches/history`, `GET /matches/{id}`, `POST /matches/{id}/report`, `GET /style-templates/{id}/image` |
| Admin 🔒 | `GET /duel-problems`, `POST /duel-problems`, `POST /duel-problems/{id}/approve` (e-mails em `Admin:Emails`) |
| Ligas 🔒 | `GET /leagues/me/group`, `GET /leagues/global` |
| Loja 🔒 | `GET /shop/items`, `POST /shop/items/{id}/purchase`, `GET /inventory`, `PUT` e `DELETE /inventory/equipment/{slot}` |
| Pets 🔒 | `GET /pets`, `POST /pets/{itemId}/care` (`Feed` ou `Play`) |
| Inbox 🔒 | `GET /inbox`, `POST /inbox/{id}/read`, `POST /inbox/read-all` |
| Amigos 🔒 | `GET /friends`, `POST /friends` (`{ userName }`), `POST /friends/{id}/accept`, `POST /friends/{id}/decline`, `DELETE /friends/{id}` |
| Dev 🔒 | `POST /dev/leagues/close-week`, `POST /dev/wallet/grant`, `POST /dev/players/league` (só Development e Testing) |
| Saúde | `GET /health` (API, MySQL e sandbox) |

Swagger em `/swagger`; coleção e ambientes do Postman em `docs/postman/`.

## 9. Jobs

| Job | Quando | O que faz |
|---|---|---|
| `WeeklyLeagueJob` | Domingo 0h (São Paulo) e ao iniciar | Fecha as semanas vencidas, manda o resultado ao inbox e coloca em grupos quem já tem 5 partidas |
| `FixVariantJob` | De hora em hora (:00) e ao iniciar | Mantém 3 variantes prontas por projeto do Fix |
| `StyleReferenceJob` | De hora em hora (:30) e ao iniciar | Renderiza as telas do Style sem imagem |
| `PetCareReminderJob` | De hora em hora (:15) e ao iniciar | Avisa no inbox quem tem pet triste |

Sem o Workers, a partida gera variante e imagem na hora; a virada perdida é feita na próxima execução.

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

Enquanto um arquivo não existe, o jogo desenha uma arte provisória no mesmo formato: basta salvar o arquivo no caminho indicado. Caminhos a partir de `frontend/public/` (servido na raiz do site), menos os ícones, que ficam em `frontend/src/app/assets/`.

**Regras gerais**: PNG RGBA, pixel art sem suavização, tile 64×32. Registre origem e licença nos créditos (abaixo).

### 11.1 Personagem

| Arquivo | Formato |
|---|---|
| `src/app/assets/icons/mainavatar.png` | A skin que anda no mapa e na Taberna: **500 × 500**, fundo transparente, olhando para a direita (o jogo espelha para a esquerda). O pé fica a 88% da altura; o jogo desenha o corpo com cerca de 72 px |
| `src/app/assets/icons/mainavatar_frame.png` | O retrato com moldura do HUD do mapa: **500 × 500** |

### 11.2 Mapas (Tiled)

| Campo | Valor |
|---|---|
| Orientação | Isométrica, tile **64 × 32**, Right Down |
| Exportar | **JSON** com o tileset **embutido** (o Phaser não lê `.tsx`) |
| `assets/world/maps/mundo.json` | **48 × 48** tiles |
| `assets/world/maps/taberna.json` | **20 × 15** tiles (o `WorldHub` prende a posição nesse tamanho) |

Camadas (nomes exatos):

| Camada | Tipo | Uso |
|---|---|---|
| `chao` | Tiles | Chão |
| `decoracao` | Tiles | Detalhes rentes ao chão |
| `paredes` | Tiles | Cada tile vira um sprite ordenado pela altura |
| `colisao` | Tiles | Qualquer tile bloqueia; invisível |
| `elevados` | Objetos de tile | Árvores, mesas, cercas: base no ponto do objeto |
| `objetos` | Objetos | Ponto de tipo `spawn` e retângulos de tipo `porta` com a propriedade `destino`; o nome do objeto é o rótulo |

`destino`: no mundo, `academia`, `oficina`, `veterinario`, `taberna`, `biblioteca`, `casa`; na Taberna, `mundo`.

### 11.3 Tileset

`assets/world/tilesets/mundo.png`: **512 × 192** px, 8 colunas × 3 linhas de tiles **64 × 64**, sem margem nem espaçamento; nome `mundo` no Tiled, imagem `../tilesets/mundo.png`. O losango do chão ocupa a metade de baixo; a de cima é para o que tem altura. Índices dos mapas placeholder:

| # | Tile | # | Tile | # | Tile |
|---|---|---|---|---|---|
| 0 | grama | 8 | mesa | 16 | ponte |
| 1 | caminho | 9 | balcão | 17 | cerca |
| 2 | parede | 10 | pedra | 18 | fonte |
| 3 | água | 11 | flor | 19 | arbusto |
| 4 | piso de madeira | 12 | tapete | 20 | lanterna |
| 5 | árvore | 13 | barril | 21 | placa |
| 6 | parede de casa | 14 | areia | 22 | telhado |
| 7 | porta | 15 | grama escura | 23 | calçada |

### 11.4 Pets e itens

| Arquivo | Formato |
|---|---|
| `assets/pets/{itemId}.png` | **256 × 256**, quadros **32 × 32** em 8 × 8. Linhas 0–3 parado (4 quadros), 4–7 andando (8 quadros), nas direções SE, SW, NE, NW. Pets: ids 9 a 13 e 18 a 27 |
| `assets/pets/{itemId}-icone.png` | **64 × 64** |
| `assets/avatar/corpo.png` e `assets/avatar/itens/{itemId}.png` | Prévia em camadas da Oficina: **512 × 512**, quadros **64 × 64**, mesmo layout dos pets; ordem pelo `LayerOrder` (costas 10, pés 20, tronco 30, cabeça 40, arma 50) |
| `assets/avatar/itens/{itemId}-icone.png` | **64 × 64** |
| `src/app/assets/icons/mapa_icon_sidebar.png` | **500 × 500**, ícone do Mapa na barra lateral |

## 12. Créditos

| Arquivo ou pasta | Autor | Origem | Licença |
|---|---|---|---|
| `assets/world/maps/*.json` | Equipe DevMania | Gerados por script (placeholder) | Do projeto |
| Skin, moldura e ícones (`src/app/assets/icons`) | insira aqui | insira aqui | insira aqui |
| Pacotes de arte do mapa (tileset, pets) | insira aqui | insira aqui | insira aqui |
| Fonte e logotipos | insira aqui | insira aqui | insira aqui |
