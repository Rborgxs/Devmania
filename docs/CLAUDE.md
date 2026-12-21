# DevMania

RPG em pixel art para programadores estudarem, praticarem e competirem.
A fonte da verdade é `docs/arquitetura.md`: regras do jogo, stack, camadas,
banco, API, jobs, deploy e formato da arte. Em caso de dúvida, consulte o
documento antes de decidir. Não invente regra de jogo: se algo faltar,
pergunte. Mantenha o documento atualizado quando uma regra mudar.

## Estrutura do repositório

- `frontend/` — Angular com SSR: `core/api` (clientes e DTOs),
  `core/realtime` (SignalR), `services` (estado) e `components`. Nada de dados
  de exemplo: toda tela fala com a API.
- `backend/` — solução C# (`DevMania.sln`): `src/Domain`, `src/Application`,
  `src/Infrastructure`, `src/Api`, `src/Workers` e testes em `tests/`. Os
  projetos e namespaces continuam `DevMania.*`.
- `sandbox/` — configuração do Piston para a VPS.
- `deploy/` — Nginx, pilha de cada ambiente e scripts da VPS.
- `docs/` — `arquitetura.md` e a coleção do Postman. O `README.md` da raiz é
  a apresentação do projeto, sem detalhe técnico.

## Comandos geradores são do usuário

Não rode comandos que criam ou geram arquivos ou dependências. Quando
precisar de um, mostre o comando exato, pare e espere a confirmação:

- `dotnet new`, `dotnet sln add`, `dotnet add ... reference`, `dotnet add ... package`
- `dotnet ef migrations ...`, `dotnet ef database update`
- `dotnet user-secrets ...`
- `ng generate ...`, `npm install ...`

Você pode rodar: `dotnet build`, `dotnet test`, `ng build`, `ng test`.

## Ambiente

- Windows, Visual Studio, **sem Docker na máquina local**.
- MySQL 8 instalado localmente no desenvolvimento.
- **Desenvolvimento local primeiro.** O deploy (homologação e produção) já
  existe em `deploy/`, `sandbox/` e `.github/workflows/deploy.yml`;
  mudanças de infraestrutura só quando forem pedidas.
- Sandbox: duas implementações de `ISandboxClient`, escolhidas por
  `Sandbox:Provider`:
  - `Local` (agora): `LocalNodeSandboxClient` abre um processo `node` com o
    harness, envia os testes pelo `stdin`, mata o processo ao estourar o
    tempo e limita o tamanho da saída. Só JavaScript. Não é seguro para
    código de terceiros: lance erro na inicialização se o ambiente não for
    Development.
  - `Piston` (depois, no deploy): `PistonSandboxClient`, via HTTP em
    `Sandbox:BaseUrl`.
- Nos testes automatizados use um `ISandboxClient` falso.
- Ambientes: Development agora; Staging (homologação) e Production no deploy.
- Segredos nunca vão para o Git: user-secrets no desenvolvimento,
  variáveis de ambiente fora dele.

## Stack (não troque sem perguntar)

- ASP.NET Core Web API em C#, .NET 10.
- MySQL 8 com EF Core 10 e o provedor da Oracle `MySql.EntityFrameworkCore`.
- ASP.NET Core Identity com JWT.
- SignalR para tempo real; Quartz.NET para jobs, persistidos no MySQL.
- Sandbox: executor local de Node.js agora; Piston auto-hospedado no deploy.
- Playwright para .NET no avaliador do Style.
- Serilog, health checks, Swagger, xUnit, WebApplicationFactory.
- Front: Angular, Phaser 3 + Tiled (mapa top-down 16×16, assets da CraftPix e skins fixas), GSAP,
  Monaco Editor, `@microsoft/signalr`.
- Mestre **sem IA**: regras fixas, estatísticas e jobs do Quartz.NET.
- Duelos sempre em JavaScript. A Prática roda só JavaScript enquanto o
  sandbox for local; outras linguagens entram com o Piston.

## Arquitetura

- Domain não depende de nada; Application depende só do Domain;
  Infrastructure implementa as interfaces da Application;
  Api só fala com a Application.
- O **servidor é a autoridade**: cronômetros, fila de validação, resultados,
  rating, bits e recompensas são decididos só no backend.
- Ouro e joias passam sempre pelo livro-razão (`LedgerEntries`), dentro de
  transação, com o campo `Version` como token de concorrência.
- O front nunca credita ouro nem joias.
- Problemas de duelo, treino e quest ficam em tabelas separadas.
- Testes ocultos nunca chegam ao navegador: vão ao sandbox pelo `stdin`.
- No Angular, tudo que depende do navegador (Phaser, Monaco, SignalR,
  timers) fica protegido por `isPlatformBrowser`.

## Regras do domínio (sempre com teste unitário)

- `EloCalculator`: Chance = 1 / (1 + 10^((RatingOponente − SeuRating) / 400));
  Delta = K × (Resultado − Chance). Resultado é 1 ou 0 (2 a 0 ou 2 a 1).
  O perdedor perde o Delta. Cada jogador usa o próprio K.
- K, verificado nesta ordem, contando só partidas ranqueadas do modo:
  ≤ 3 → 100; ≤ 15 → 40; 14+ dias sem jogar → 32 por 5 partidas; senão 16.
- Rating começa em 500 em cada modo; o rating geral é a média dos três,
  incluindo os modos bloqueados.
- `PlacementMapper`: 3 desafios (25, 50, 100 pontos) definem só a divisão
  inicial, de Madeira 4 até Pedra 3 (≥150 Pedra 3, ≥100 Pedra 4,
  ≥75 Madeira 1, ≥50 Madeira 2, ≥25 Madeira 3, senão Madeira 4).
- `BitsCalculator`: vitória 100, +25 por 2 a 0, derrota 0, +10 por derrota
  com uma rodada vencida; multiplicador do modo (Fit 1.0, Fix 1.2,
  Style 1.1); só as 20 primeiras partidas da semana contam.
- `LeagueRules`: zonas de promoção e rebaixamento da tabela de ligas; topo
  ordenado por rating geral; Cristal com 100 vagas; menos de 5 duelos
  na semana deixa o jogador fora do ranking, na mesma divisão.
- Modos por liga: Fit desde Madeira, Fix desde Safira, Style desde Rubi.
  Torneios desde Safira e fora do rating e dos bits.

## Convenções

- Identificadores de código em inglês, como as tabelas do documento.
- Textos de interface, mensagens ao jogador, README e documentação
  em português do Brasil.
- Rotas da API com prefixo `/api/v1`.

## Como trabalhar

- Uma tarefa por vez: plano curto, implementação, testes, build e testes
  passando, relatório.
- Antes de começar, leia as seções de `docs/arquitetura.md` que a tarefa toca.
- Comentários curtos e raros, só onde a regra não é óbvia; sem `///` nem
  `/** */`. O Swagger usa `[EndpointSummary]` nas ações.

## Pronto, em cada tarefa

- `dotnet build` e `dotnet test` passando; `ng build` sem erros.
- Nenhum segredo no repositório.
- Relatório com: o que foi feito, arquivos criados ou alterados,
  comandos que o usuário ainda precisa rodar, decisões tomadas
  e perguntas em aberto.