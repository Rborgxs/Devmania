# DevMania: modelo de dados

Banco **MySQL 8** (charset `utf8mb4`), modelado com **EF Core 10** (code-first) e o provedor oficial da Oracle. As tabelas abaixo são as das fases 1 e 2, criadas pela migration `Inicial` (`backend/src/DevMania.Infrastructure/Data/Migrations`). O modelo completo das próximas fases está na seção 11 do [documento de arquitetura](arquitetura.md).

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

### 2.3 Economia

| Tabela | Campos principais | Observações |
|---|---|---|
| `LedgerEntries` | Id, UserId, Currency, Amount, Reason, RefType, RefId, BalanceAfter, CreatedAt | Livro-razão imutável. Motivos: `SignupBonus`, `QuestReward`, `HintPurchase` |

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

Os valores esperados dos testes foram conferidos rodando soluções de referência pelo próprio harness do sandbox.

## 5. Migrations

| Ação | Comando (dentro de `backend/`) |
|---|---|
| Criar | `dotnet ef migrations add <Nome> --project src/DevMania.Infrastructure --startup-project src/DevMania.Api --output-dir Data/Migrations` |
| Aplicar | `dotnet ef database update --project src/DevMania.Infrastructure --startup-project src/DevMania.Api` |
| Gerar SQL | `dotnet ef migrations script --idempotent -o migracoes.sql --project src/DevMania.Infrastructure --startup-project src/DevMania.Api` |
| Pacote para deploy | `dotnet ef migrations bundle --self-contained -r linux-x64 -o efbundle --project src/DevMania.Infrastructure --startup-project src/DevMania.Api` |
