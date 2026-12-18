<div align="center">
<img src="./frontend/src/app/assets/logo_nome_devmania.png" alt="Logo do DevMania" height="300px">
<h1>Um mundo feito por devs e para devs</h1>

![Status](https://img.shields.io/badge/Status-Fase%204%20(Ligas%20e%20loja)-8a3503?style=for-the-badge)
![.NET](https://img.shields.io/badge/.NET-10-8a3503?style=for-the-badge&logo=dotnet&logoColor=white)
![Angular](https://img.shields.io/badge/Angular-21-8a3503?style=for-the-badge&logo=angular&logoColor=white)
![MySQL](https://img.shields.io/badge/MySQL-8-8a3503?style=for-the-badge&logo=mysql&logoColor=white)
</div>

O **DevMania** é um RPG em pixel art para programadores estudarem, praticarem com problemas reais e competirem. Esta entrega cobre as **fases 1 a 4** do roadmap: a fundação da API, a **Prática** (quests diárias, desafio semanal, dicas pagas em ouro, terminal e execução de código num sandbox isolado), os **duelos do Fit em tempo real**, com fila ranqueada e colocação, e as **ligas semanais** (bits, grupos de 30, promoção e rebaixamento pelo job de domingo) com a **loja** da Oficina (compra com ouro ou joias, inventário e equipamento).

- Arquitetura completa: [docs/arquitetura.md](docs/arquitetura.md)
- Regras de negócio: [docs/funcional.md](docs/funcional.md)
- Modelo de dados: [docs/banco.md](docs/banco.md)
- Arte do mundo (formato e tamanho de cada arquivo): [docs/assets.md](docs/assets.md)
- Coleção do Postman: [docs/postman/](docs/postman/)

---

## Tecnologias

| Parte | Tecnologia |
|---|---|
| API | ASP.NET Core Web API em C# (.NET 10), arquitetura em camadas (Domain, Application, Infrastructure, Api) |
| Banco | MySQL 8 com EF Core 10 e o provedor oficial da Oracle (`MySql.EntityFrameworkCore`), code-first com migrations |
| Autenticação | ASP.NET Core Identity com JWT (8 horas) e verificação de e-mail por código |
| E-mail | SMTP com MailKit (sem SMTP no Development, o código aparece no console) |
| Sandbox | Agora: processo `node` local, só JavaScript (apenas em Development). No deploy: [Piston](https://github.com/engineer-man/piston) auto-hospedado, com harness próprio para JavaScript, Python e C# |
| Logs e saúde | Serilog (console e arquivo) e health checks em `/health` |
| Documentação | Swagger (Swashbuckle) e coleção do Postman |
| Testes | xUnit, WebApplicationFactory (integração com MySQL real), Vitest no Angular |
| Tempo real | SignalR: hubs `/hubs/matchmaking` (fila) e `/hubs/duel` (partida), autenticados pelo JWT |
| Front-end | Angular 21 com SSR, signals e roteamento com View Transitions; Monaco Editor e GSAP na tela do duelo; `@microsoft/signalr` |
| CI e deploy | GitHub Actions: build e testes; imagens no GitHub Container Registry; deploy por SSH numa VPS com Docker Compose |

## Estrutura do repositório

```text
devmania/
├── backend/                         # Solução C# (abre no Visual Studio: DevMania.sln)
│   ├── src/
│   │   ├── DevMania.Domain/         # Entidades e regras puras (Elo, K, bits, ligas, colocação, recompensas)
│   │   ├── DevMania.Application/    # Casos de uso: Auth, Players, Practice, Duels, Leagues, Shop (sem dependência do EF)
│   │   ├── DevMania.Infrastructure/ # EF Core/MySQL, Identity, JWT, SMTP, cliente do Piston, harnesses, seed
│   │   ├── DevMania.Api/            # Controllers, hubs do SignalR, erros (ProblemDetails), Swagger, health checks, Dockerfile
│   │   └── DevMania.Workers/        # Jobs do Quartz.NET (fechamento semanal das ligas), Dockerfile
│   └── tests/                       # Domain.Tests, Application.Tests, Api.IntegrationTests
├── frontend/                        # Angular (Masmorra, Prática, Arena, duelo, colocação, Ligas e loja ligados à API), Dockerfile
├── sandbox/                         # Docker Compose do Piston e instalação das linguagens
├── deploy/                          # VPS: Nginx/certbot (edge), pilha de cada ambiente (app) e scripts
├── docs/                            # Arquitetura, documento funcional, banco e Postman
└── .github/workflows/               # backend.yml, frontend.yml e deploy.yml
```

## Como executar (Windows, sem Docker)

### Pré-requisitos

- .NET SDK 10 e a ferramenta `dotnet-ef` (`dotnet tool install --global dotnet-ef --version 10.0.16`)
- MySQL 8 instalado localmente
- Node.js 22 (para o Angular e para o sandbox local da Prática)

### 1. Segredos locais

Os segredos nunca vão para o Git. No desenvolvimento, use os user-secrets do projeto da API (dentro de `backend/`):

```powershell
dotnet user-secrets set "Jwt:Key" "<chave aleatória com 32 bytes ou mais>" --project src/DevMania.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "server=localhost;port=3306;database=devmania;user=root;password=<senha>" --project src/DevMania.Api
```

Para gerar uma chave: `node -e "console.log(require('crypto').randomBytes(48).toString('base64'))"`.

Opcionais: `Smtp:Host`, `Smtp:Port`, `Smtp:User`, `Smtp:Password` e `Smtp:From`. Sem eles, no Development, o código de verificação sai no console da API.

### 2. Banco de dados

```powershell
cd backend
dotnet ef database update --project src/DevMania.Infrastructure --startup-project src/DevMania.Api
```

A migration `Inicial` cria as tabelas e o conteúdo inicial: os 8 mestres, os modos de jogo, os comandos do terminal e 13 problemas da Prática (6 diários e 7 semanais). A migration `Fase3Duelos` acrescenta as tabelas dos duelos, os problemas de duelo (com os testes) e os 3 desafios da colocação. A `Fase4LigasEconomia` cria as tabelas das ligas e da loja e os 17 itens do catálogo.

### 3. Sandbox

O sandbox é escolhido por `Sandbox:Provider`:

| Provedor | Quando | Como funciona |
|---|---|---|
| `Local` | Development (padrão em `appsettings.Development.json`) | Abre um processo `node` com o harness numa pasta temporária, manda os testes pelo stdin, mata o processo se passar de `Sandbox:LocalRunTimeoutMs` e limita a saída. **Só JavaScript.** Precisa do Node.js no PATH (ou em `Sandbox:NodePath`) |
| `Piston` | Homologação e produção | Chama o Piston auto-hospedado em `Sandbox:BaseUrl`. Roda JavaScript, Python e C# |

O executor local **não isola o código**: ele roda com as permissões do seu usuário. Por isso a API se recusa a iniciar com `Provider = Local` fora do Development. Enquanto o sandbox for local, a Prática oferece só JavaScript; Python e C# aparecem quando o provedor for o Piston.

### 4. API

```powershell
cd backend
dotnet run --project src/DevMania.Api
```

- Swagger: http://localhost:5103/swagger
- Saúde: http://localhost:5103/health

### 5. Front-end

```powershell
cd frontend
npm install
npx ng serve
```

Abra http://localhost:4200. O `ng serve` encaminha `/api` e os hubs do SignalR em `/hubs` (WebSocket) para a API local (`frontend/proxy.conf.json`), então não é preciso configurar CORS no desenvolvimento.

### 6. Dois jogadores no mesmo computador

O duelo precisa de dois jogadores logados ao mesmo tempo. O token fica no `localStorage`, que é **o mesmo para todas as abas e janelas normais** de um navegador. Por isso, abra as duas contas em sessões separadas:

- uma **janela normal** e uma **janela anônima** (no Chrome, todas as janelas anônimas abertas dividem a mesma sessão entre si, então duas anônimas não servem); ou
- **dois navegadores** (Chrome e Edge, por exemplo); ou
- **dois perfis** do Chrome.

Passo a passo:
1. Crie duas contas. Sem SMTP configurado, o código de verificação aparece no console da API.
2. Em cada conta, faça a **colocação** (Arena → "Fazer colocação"): 3 desafios contra o bot de treino.
3. Nas duas janelas, Arena → **Duelar** → Ranqueado. Como as duas contas começam com rating 500, o pareamento é imediato.

Para testar a queda de conexão, feche uma das abas e abra de novo a partida (`/duelo/<id>`) em menos de 30 segundos: o estado e o rascunho voltam.

### 7. Workers (jobs do Quartz.NET)

O Workers usa os mesmos user-secrets da API (a connection string é configurada uma vez só):

```powershell
cd backend
dotnet run --project src/DevMania.Workers
```

Ao iniciar, ele roda o fechamento das ligas uma vez (para pegar uma virada perdida) e agenda o próximo para domingo à 0h (São Paulo); o log mostra "Virada das ligas: N semana(s) fechada(s)…". Também gera as variantes do Fix (3 por projeto) e as imagens de referência do Style, ao iniciar e a cada hora; o log mostra "Estoque do Fix conferido" e "Telas do Style conferidas". Se o Workers não estiver rodando, a partida gera a variante ou a imagem na hora. O agendamento fica nas tabelas `QRTZ_`, que o próprio Quartz cria na primeira subida.

### Chromium do avaliador do Style

O Style renderiza as telas com o Playwright. Depois do primeiro build, baixe o Chromium uma vez (uns 440 MB, precisa de internet só nessa hora):

```powershell
cd backend
powershell -ExecutionPolicy Bypass -File src/DevMania.Api/bin/Debug/net10.0/playwright.ps1 install chromium
```

Sem o Chromium, os testes do render são pulados e a avaliação do Style falha (a tela é trocada).

### 8. Rotas de teste (só no Development)

Para não esperar o domingo nem subir de liga de verdade, a API tem rotas de teste, que não existem em homologação e produção (também estão na pasta "Dev" da coleção do Postman):

| Rota 🔒 | O que faz |
|---|---|
| `POST /api/v1/dev/leagues/close-week` | A semana atual termina agora e passa pelo mesmo fechamento do job: promoção, rebaixamento, fora do ranking e semana nova com bits zerados. Devolve o relatório |
| `POST /api/v1/dev/wallet/grant` | Credita ouro ou joias no jogador logado (`{ "currency": "Gold", "amount": 500 }`), para testar a loja |
| `POST /api/v1/dev/players/league` | Coloca o jogador logado numa divisão (`{ "league": "Safira", "division": 4 }`), para liberar o Fix (Safira) e o Style (Rubi) |

Para ver alguém subir: jogue 5 duelos com cada conta (o jogador entra no grupo na 5ª partida), chame a virada e abra Arena → "Ranking da semana".

Para testar o Fix: coloque as duas contas em Safira com `/dev/players/league`, recarregue a Arena, escolha **Fix** e clique em Duelar nas duas janelas. Para o Style, o mesmo em Rubi.

### 9. Testes

```powershell
cd backend
dotnet test          # Domain, Application e integração

cd ../frontend
npx ng test --watch=false
```

Os testes de integração usam o banco **`devmania_test`**, recriado do zero a cada execução a partir das migrations, e um sandbox falso. Só os testes do próprio executor local rodam o `node` de verdade (e são pulados se a máquina não tiver Node). Os testes de integração descobrem a conexão:
1. pela variável `DEVMANIA_TEST_CONNECTION`;
2. na falta dela, pela connection string dos user-secrets, trocando só o nome do banco.

Sem nenhuma das duas, são pulados.

## Ambientes

| Ambiente | `ASPNETCORE_ENVIRONMENT` | Configuração |
|---|---|---|
| Desenvolvimento | `Development` | `appsettings.Development.json` + user-secrets; sandbox local (Node); e-mail no console se não houver SMTP |
| Homologação | `Staging` | `appsettings.Staging.json` + variáveis de ambiente; sandbox Piston |
| Produção | `Production` | `appsettings.Production.json` + variáveis de ambiente; sandbox Piston |

Variáveis de ambiente usadas fora do desenvolvimento:
- `ConnectionStrings__DefaultConnection`;
- `Jwt__Key`, `Jwt__Issuer`, `Jwt__Audience`;
- `Sandbox__BaseUrl`;
- `Smtp__Host`, `Smtp__Port`, `Smtp__User`, `Smtp__Password`, `Smtp__From`;
- `Cors__AllowedOrigins__0`.

- `Admin__Emails__0` (administrador do cadastro de problemas de duelo).

Fora do desenvolvimento, o front é servido pelo próprio servidor SSR do Angular, atrás do Nginx, na mesma origem da API: o Nginx encaminha `/api` e `/hubs` (com WebSocket) para a API e o resto para o front.

## Endpoints

Todas as rotas têm o prefixo `/api/v1`, menos o `/health`. As marcadas com 🔒 exigem `Authorization: Bearer <token>`. Os erros seguem o ProblemDetails (RFC 9457), com mensagem em português e um campo `code` estável.

| Método | Rota | O que faz |
|---|---|---|
| POST | `/auth/email-code` | Envia o código de 6 dígitos (válido por 15 minutos) para o e-mail |
| POST | `/auth/email-code/verify` | Confere o código sem consumi-lo |
| GET | `/auth/username-available?userName=` | Diz se o nome de usuário está livre |
| POST | `/auth/register` | Cria a conta com o código verificado (50 de ouro iniciais) e devolve o JWT |
| POST | `/auth/login` | Entra com e-mail ou usuário e senha; devolve o JWT |
| GET | `/masters` | Mestres disponíveis no cadastro |
| GET 🔒 | `/players/me` | Perfil, saldo, liga e ratings |
| PUT 🔒 | `/players/me` | Edita nome de exibição, bio, linguagem preferida e mestre |
| GET 🔒 | `/quests/today` | As 3 quests diárias, o desafio semanal do dia e o quadro da semana |
| GET 🔒 | `/quests/{id}` | Detalhe da quest: descrição, exemplos, testes públicos, código inicial e dicas |
| POST 🔒 | `/quests/{id}/start` | Abre o cronômetro do servidor |
| POST 🔒 | `/quests/{id}/run` | Rodar/Debug: testes públicos com valor retornado e logs |
| POST 🔒 | `/quests/{id}/submit` | Verificar: todos os testes; paga o ouro na primeira vez |
| POST 🔒 | `/quests/{id}/hints/{ordem}` | Compra uma das 3 dicas, na ordem |
| POST 🔒 | `/terminal/commands` | CMD: só aceita os comandos cadastrados |
| GET 🔒 | `/placement` | Estado da colocação: feita, divisão e partida em andamento |
| POST 🔒 | `/placement/start` | Começa (ou retoma) a colocação contra o bot; devolve a partida |
| GET 🔒 | `/matches/history` | Partidas encerradas do jogador |
| GET 🔒 | `/matches/{id}` | Resumo de uma partida (placar, vencedor, motivo do fim) |
| POST 🔒 | `/matches/{id}/report` | Denuncia o adversário depois da partida |
| GET 🔒 | `/duel-problems` | Problemas de duelo (só administradores) |
| POST 🔒 | `/duel-problems` | Cadastra um problema de duelo como rascunho (só administradores) |
| POST 🔒 | `/duel-problems/{id}/approve` | Aprova um problema de duelo (só administradores) |
| GET 🔒 | `/leagues/me/group` | Semana do jogador: bits, partidas, progresso e o ranking do grupo com as zonas |
| GET 🔒 | `/leagues/global` | Ranking global do Cristal (100 vagas) |
| GET 🔒 | `/shop/items?type=&slot=` | Catálogo da loja, marcando o que o jogador tem e equipou |
| POST 🔒 | `/shop/items/{id}/purchase` | Compra com ouro ou joias (pelo livro-razão); devolve os saldos novos |
| GET 🔒 | `/inventory` | Itens do jogador e o equipamento por slot |
| PUT 🔒 | `/inventory/equipment/{slot}` | Equipa um item do inventário (`{ "itemId": 3 }`) |
| DELETE 🔒 | `/inventory/equipment/{slot}` | Esvazia o slot |
| GET 🔒 | `/style-templates/{id}/image` | PNG da tela de referência do Style |
| GET 🔒 | `/pets` | Pets do jogador, com fome e felicidade de agora |
| POST 🔒 | `/pets/{itemId}/care` | Cuida do pet: `{ "action": "Feed" }` (5 de ouro) ou `{ "action": "Play" }` (uma vez por hora) |
| POST 🔒 | `/dev/leagues/close-week`, `/dev/wallet/grant`, `/dev/players/league` | Só no Development (seção 8 acima) |
| GET | `/health` | Estado da API, do MySQL e do sandbox |

### Hubs do SignalR

Os hubs ficam fora do prefixo `/api/v1` e recebem o JWT pela query string `access_token` (padrão do SignalR). Os nomes dos enums vão como texto e as propriedades em camelCase.

| Hub | Métodos (cliente → servidor) | Eventos (servidor → cliente) |
|---|---|---|
| `/hubs/matchmaking` | `EnterQueue(mode)`, `LeaveQueue()` | `QueueStatus` (a cada 5 s), `MatchFound` |
| `/hubs/world` | `JoinTavern(x, y)`, `Move(x, y, direção, andando)`, `LeaveTavern()` | `PlayerJoined`, `PlayerMoved`, `PlayerLeft` (só a Taberna é multiplayer) |
| `/hubs/duel` | `JoinMatch`, `Submit`, `SaveDraft`, `RequestSkip`, `AnswerSkip`, `Forfeit`, `SendChat`, `Report` | `RoundStarted`, `ValidationQueued`, `ValidationStarted`, `ValidationResult`, `FixProgress` (Fix), `StyleSubmitted`, `StyleEvaluating`, `StyleScores`, `SpectateSnapshot` (Style), `RoundWon`, `SkipRequested`, `SkipAnswered`, `SkipExpired`, `OpponentDisconnected`, `OpponentReconnected`, `ChatMessage`, `MentorMessage`, `MatchEnded`, entre outros |

No Fix, `Submit` recebe um JSON com os arquivos do projeto (caminho → conteúdo), e o `RoundStarted` traz `fix` (arquivos sem as linhas removidas e o total de bugs) no lugar de `problem`. No Style, `Submit` é a entrega final do HTML, e o `RoundStarted` traz `style` (tamanho e URL da imagem de referência).

As regras do jogo violadas voltam como `HubException` com a mensagem em português.

## Integração contínua

- **`.github/workflows/backend.yml`**: restaura, compila e roda todos os testes contra um MySQL 8 em container a cada push ou pull request que mexa em `backend/`.
- **`.github/workflows/frontend.yml`**: `npm ci`, `ng build` e `ng test` a cada mudança em `frontend/`.

- **`.github/workflows/deploy.yml`**: push em `develop` implanta em **homologação**; push em `main`, em **produção**. Roda os dois workflows acima, publica as imagens no GitHub Container Registry, gera o migration bundle e implanta na VPS por SSH.

## Deploy

Uma VPS Linux com Docker roda homologação e produção lado a lado, cada uma com seus containers e seu banco, atrás de um Nginx com HTTPS, e um Piston compartilhado. O passo a passo (VPS, DNS, certificados, secrets do GitHub e backup) está em [deploy/README.md](deploy/README.md); o Piston, em [sandbox/README.md](sandbox/README.md).

O Workers (jobs do Quartz.NET) sobe junto com a API em cada ambiente, com imagem própria (`devmania-workers`), depois das migrations.
