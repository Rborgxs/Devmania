# DevMania: modelo de dados

Banco **MySQL 8** (charset `utf8mb4`), modelado com **EF Core 10** (code-first) e o provedor oficial da Oracle. As tabelas abaixo são as das fases 1, 2, 4 e do Fix (fase 5a), criadas pelas migrations `Inicial`, `Fase4LigasEconomia`, `Fase5aFix`, `Fase5bStyle` e `Fase5cMundo` (`backend/src/DevMania.Infrastructure/Data/Migrations`). As tabelas de duelo da fase 3 (migration `Fase3Duelos`) seguem a seção 11.2 do [documento de arquitetura](arquitetura.md), que também tem o modelo completo das próximas fases.

## 1. Diagrama

```mermaid
erDiagram
    Users ||--|| PlayerProfiles : tem
    Users ||--|{ PlayerModeRatings : "um por modo"
    Users ||--|| PlayerLeagues : esta_em
    Users ||--o{ LedgerEntries : movimenta
    Masters |o--o{ PlayerProfiles : guia

    QuestProblems ||--|{ QuestProblemTests : testado_por
    QuestProblems ||--|{ QuestProblemStarters : "código inicial por linguagem"
    QuestProblems ||--|{ QuestProblemHints : "3 dicas"
    QuestProblems ||--o{ Quests : "vira quest em um dia"

    Users ||--o{ QuestSessions : abre
    Users ||--o{ QuestHintUnlocks : compra
    Users ||--o{ QuestCompletions : resolve
    Users ||--o{ Submissions : tenta
    Quests ||--o{ QuestSessions : ""
    Quests ||--o{ QuestHintUnlocks : ""
    Quests ||--o{ QuestCompletions : ""
    Quests ||--o{ Submissions : ""

    LeagueWeeks ||--o{ LeagueGroups : agrupa
    LeagueWeeks ||--o{ LeagueGroupMembers : "uma linha por jogador"
    LeagueGroups |o--o{ LeagueGroupMembers : "até 30"
    Users ||--o{ LeagueGroupMembers : joga
    Items ||--o{ Inventory : aparece_em
    Users ||--o{ Inventory : possui
    Inventory ||--o| EquippedItems : "equipado no slot"
```

## 2. Tabelas

### 2.1 Identidade e perfil

| Tabela | Campos principais | Observações |
|---|---|---|
| `Users` | Id (GUID), UserName, Email, PasswordHash, LockoutEnd, AccessFailedCount, CreatedAt | ASP.NET Identity; e-mail e nome de usuário únicos. As outras tabelas do Identity (`Roles`, `UserRoles`, `UserClaims`, `UserLogins`, `UserTokens`, `RoleClaims`) seguem o padrão |
| `PlayerProfiles` | UserId (PK, FK), DisplayName, Bio, MasterId (FK), PreferredLanguage, GoldBalance, JewelBalance, **Version**, CreatedAt | `Version` é o token de concorrência: toda alteração de saldo incrementa o valor, e uma gravação com valor antigo é recusada |
| `Masters` | Id, Name, Title, Description, ImageUrl, Traits (JSON) | Seed com os 7 mestres (o Tchan saiu na fase 3) |
| `EmailVerificationCodes` | Id, Email, CodeHash, CreatedAt, ExpiresAt, Attempts, ConsumedAt | Só o hash SHA-256 do código, salgado com o Id |

### 2.2 Competição

| Tabela | Campos principais | Observações |
|---|---|---|
| `PlayerModeRatings` | UserId + Mode (PK), Rating, MatchesPlayed, LastPlayedAt, InactivityBoostLeft | 3 linhas por jogador, todas começando em 500. Índice (Mode, Rating) para o matchmaking |
| `PlayerLeagues` | UserId (PK), League, Division, PlacementDone | Liga nula até a colocação |
| `GameModes` | Mode (PK), BitsMultiplier, RoundTimeMinutes | Seed: Fit 1.0/10 min, Fix 1.2/10 min, Style 1.1 (tempo por liga) |
| `LeagueWeeks` | Id, StartsAt (único), EndsAt, Status, ClosedAt | Semana de domingo 0h a domingo 0h (São Paulo), em UTC. Índice (Status, EndsAt) para o job achar as semanas vencidas |
| `LeagueGroups` | Id, WeekId (FK), League, Division, MemberCount, CreatedAt, ClosedAt, **Version** | Até 30 membros (o Cristal é um grupo global sem limite). `Version` impede duas entradas na última vaga |
| `LeagueGroupMembers` | Id, WeekId (FK), UserId (FK), GroupId (FK, nulo), League, Division, Bits (decimal 7,1), MatchesCounted, MatchesPlayed, CreatedAt, JoinedAt, FinalPosition, Outcome, OverallRatingAtClose | Uma linha por jogador e semana (índice único). Nasce na 1ª partida; ganha grupo na 5ª |
| `FixProjects` | Id, Title, Description, Difficulty, League | Projeto correto do Fix. Índice (Difficulty, League) para o sorteio |
| `FixProjectFiles` | ProjectId + Path (PK), Content | Arquivos do projeto, com o caminho relativo (`src/combate.js`) |
| `FixProjectTests` | Id, ProjectId, Order, Module, FunctionName, InputJson, ExpectedJson | Cada teste chama uma função exportada pelo módulo. Nunca saem do servidor |
| `FixVariants` | Id, ProjectId, Difficulty, BugsJson, CreatedAt | Linhas removidas e os testes que cada uma quebra. Gerado pelo `FixVariantJob` (3 por projeto) |
| `StyleTemplates` | Id, Title, Description, League, Difficulty, ReferenceHtml, ViewportWidth, ViewportHeight, ReferenceImage (`mediumblob`, nulo), RenderedAt | Telas do Style. O PNG é renderizado pelo `StyleReferenceJob` |
| `MatchRounds` | MatchId + Number (PK), DuelProblemId, FixVariantId ou StyleTemplateId, Difficulty, ProblemChanges, StartedAt, EndedAt, WinnerId | `CHECK`: exatamente um desafio por rodada (problema no Fit, variante no Fix, tela no Style) |
| `RecentChallenges` | Id, UserId, DuelProblemId, FixProjectId ou StyleTemplateId, SeenAt | Os 3 últimos desafios de cada jogador, **por modo**. `CHECK`: exatamente um preenchido |

### 2.3 Economia

| Tabela | Campos principais | Observações |
|---|---|---|
| `LedgerEntries` | Id, UserId, Currency, Amount, Reason, RefType, RefId, BalanceAfter, CreatedAt | Livro-razão imutável. Motivos: `SignupBonus`, `QuestReward`, `HintPurchase`, `DuelReward`, `ItemPurchase` e `DevGrant` (só no Development) |
| `Items` | Id, Name, Description, Type (Skin, Pet), Slot, Rarity, PriceGold, PriceJewel, AssetUrl, LayerOrder, IsActive | Um preço só: ouro até Rara, joias de Épica para cima |
| `Inventory` | UserId + ItemId (PK), AcquiredAt | A chave impede o mesmo item duas vezes |
| `PetStates` | UserId + ItemId (PK, FK para `Inventory`), Hunger, Happiness, HungerAt, HappinessAt, LastCaredAt, LastPlayedAt | Fome e felicidade gravadas com o instante; o valor atual cai 2 por hora, calculado na leitura. `CHECK` de 0 a 100 |
| `EquippedItems` | UserId + Slot (PK), ItemId | Um item por slot; FK (UserId, ItemId) para `Inventory`: só se equipa o que se tem |

### 2.4 Prática

| Tabela | Campos principais | Observações |
|---|---|---|
| `QuestProblems` | Id, Title, Description, Kind, Difficulty, WeeklyLevel, ReviewStatus, RulesJson, RestrictionsJson, ExamplesJson | Banco de problemas da Prática, separado do de duelo e do de treino. Diária tem dificuldade; semanal tem o nível do dia |
| `QuestProblemTests` | Id, QuestProblemId, Order, InputJson, ExpectedJson, Hidden | Entrada é a lista JSON de argumentos. Os ocultos nunca saem do servidor |
| `QuestProblemStarters` | QuestProblemId + Language (PK), FunctionName, StarterCode | Código inicial em JavaScript, Python e C# |
| `QuestProblemHints` | QuestProblemId + Order (PK), Text | 3 dicas por problema; o preço vem da regra (25% do ouro) |
| `Quests` | Id, Kind, Date, Difficulty, DayLevel, Slot, QuestProblemId | Uma linha por vaga e dia: Slot 0 = semanal, 1 a 3 = diárias |
| `QuestSessions` | UserId + QuestId (PK), StartedAt | Cronômetro do servidor |
| `QuestHintUnlocks` | UserId + QuestId + HintOrder (PK), PricePaid, UnlockedAt | Dicas compradas |
| `QuestCompletions` | UserId + QuestId (PK), CompletedAt, DurationMs, HintsUsed, GoldEarned, FreeTrainingGranted | A chave composta garante uma recompensa por jogador e quest |
| `Submissions` | Id, UserId, QuestId, Kind (Run/Submit), Code, Language, PassedTests, TotalTests, ErrorType, DurationMs, CreatedAt | Cada tentativa; alimenta as estatísticas do mestre |
| `TerminalCommands` | Id, Command (único), Response, MatchPrefix | Lista de comandos aceitos pelo CMD |

## 3. Garantias de integridade

| Garantia | Como é feita |
|---|---|
| Saldo nunca negativo | Regra no `PlayerProfile.Post` e `CHECK (GoldBalance >= 0)`, `CHECK (JewelBalance >= 0)`, `CHECK (BalanceAfter >= 0)` |
| Sem gasto duplo | Gasto e lançamento numa transação; `Version` como token de concorrência; até 3 novas tentativas em conflito |
| Uma recompensa por quest | PK (UserId, QuestId) em `QuestCompletions` |
| Uma quest por vaga e dia | Índice único (Date, Slot) em `Quests` |
| Dicas de 1 a 3 | `CHECK` em `QuestProblemHints.Order` e `QuestHintUnlocks.HintOrder` |
| Nível semanal de 1 a 7 | `CHECK` em `QuestProblems.WeeklyLevel` e `Quests.DayLevel` |
| Forma do problema | `CHECK`: diária tem dificuldade e não tem nível; semanal tem nível e não tem dificuldade |
| Divisão de 1 a 4 | `CHECK` em `PlayerLeagues.Division` |
| Rating não negativo | `CHECK (Rating >= 0)` |
| Testes coerentes | `CHECK (PassedTests <= TotalTests)` em `Submissions` |
| Lançamento sem valor zero | `CHECK (Amount <> 0)` em `LedgerEntries` |
| Compra sem gasto duplo | Débito, lançamento e inventário na mesma transação; `Version` do perfil e PK (UserId, ItemId) em `Inventory` |
| Um preço por item | `CHECK`: exatamente um entre `PriceGold` e `PriceJewel`, positivo |
| Grupo de no máximo 30 | `CHECK (MemberCount <= 30)` fora do Cristal; `Version` em `LeagueGroups` |
| Bits e partidas coerentes | `CHECK (Bits >= 0)`, `MatchesCounted` de 0 a 20 e `MatchesPlayed >= MatchesCounted` |
| Uma semana por início | Índice único em `LeagueWeeks.StartsAt` |

## 4. Conteúdo inicial (seed)

| Dado | Quantidade | Origem |
|---|---|---|
| Mestres | 8 | `Data/Seed/BaseSeed.cs` |
| Modos de jogo | 3 | `Data/Seed/BaseSeed.cs` |
| Comandos do terminal | 10 | `Data/Seed/BaseSeed.cs` |
| Problemas da Prática | 13 (6 diários, 7 semanais) | `Data/Seed/practice-problems.json` |
| Testes | 78 (3 públicos e 3 ocultos por problema) | idem |
| Código inicial | 39 (3 linguagens por problema) | idem |
| Dicas | 39 (3 por problema) | idem |
| Itens da loja | 27 (12 skins e 15 pets) | `Data/Seed/ShopSeed.cs` |
| Projetos do Fix | 9 (3 por dificuldade), com 7 a 11 testes cada | `Data/Seed/fix-projects.json` |
| Telas do Style | 16 (Rubi e Ametista: 3 médias e 3 difíceis cada; Diamante e Cristal: 2 difíceis cada) | `Data/Seed/style-templates.json` |

Os valores esperados dos testes foram conferidos rodando soluções de referência pelo próprio harness do sandbox. Nos projetos do Fix, o teste de integração `FixSeedTests` roda cada projeto original pelo harness real e gera uma variante com o gerador de verdade.

## 5. Tabelas do Quartz.NET

Os jobs do Workers (seção 7.3 da arquitetura) guardam agendamentos e gatilhos no mesmo banco, nas tabelas `QRTZ_` (`QRTZ_JOB_DETAILS`, `QRTZ_TRIGGERS`, `QRTZ_CRON_TRIGGERS`, `QRTZ_LOCKS` e as demais). Elas não são mapeadas pelo EF Core nem criadas por migration: o próprio Quartz 4 cria o que falta na primeira subida do Workers (`ProvisionSchema`, Apêndice A.8), no schema exato da versão instalada. Por isso o usuário do banco precisa poder criar tabelas, como já precisa para as migrations.

## 6. Migrations

| Ação | Comando (dentro de `backend/`) |
|---|---|
| Criar | `dotnet ef migrations add <Nome> --project src/DevMania.Infrastructure --startup-project src/DevMania.Api --output-dir Data/Migrations` |
| Aplicar | `dotnet ef database update --project src/DevMania.Infrastructure --startup-project src/DevMania.Api` |
| Gerar SQL | `dotnet ef migrations script --idempotent -o migracoes.sql --project src/DevMania.Infrastructure --startup-project src/DevMania.Api` |
| Pacote para deploy | `dotnet ef migrations bundle --self-contained -r linux-x64 -o efbundle --project src/DevMania.Infrastructure --startup-project src/DevMania.Api` |
