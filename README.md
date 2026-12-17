<div align="center">
<img src="./frontend/src/app/assets/logo_nome_devmania.png" alt="Logo do DevMania" height="300px">
<h1>Um mundo feito por devs e para devs</h1>

![Status](https://img.shields.io/badge/Status-Fase%202%20(Pr%C3%A1tica)-8a3503?style=for-the-badge)
![.NET](https://img.shields.io/badge/.NET-10-8a3503?style=for-the-badge&logo=dotnet&logoColor=white)
![Angular](https://img.shields.io/badge/Angular-21-8a3503?style=for-the-badge&logo=angular&logoColor=white)
![MySQL](https://img.shields.io/badge/MySQL-8-8a3503?style=for-the-badge&logo=mysql&logoColor=white)
</div>

O **DevMania** é um RPG em pixel art para programadores estudarem, praticarem com problemas reais e competirem. Esta entrega cobre as **fases 1 e 2** do roadmap: a fundação da API e a **Prática** (quests diárias, desafio semanal, dicas pagas em ouro, terminal e execução de código num sandbox isolado).

- Arquitetura completa: [docs/arquitetura.md](docs/arquitetura.md)
- Regras de negócio: [docs/funcional.md](docs/funcional.md)
- Modelo de dados: [docs/banco.md](docs/banco.md)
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
| Front-end | Angular 21 com SSR, signals e roteamento com View Transitions |
| CI | GitHub Actions: build e testes do back-end (com MySQL em container) e do front-end |

## Estrutura do repositório

```text
devmania/
├── backend/                         # Solução C# (abre no Visual Studio: DevMania.sln)
│   ├── src/
│   │   ├── DevMania.Domain/         # Entidades e regras puras (Elo, K, bits, ligas, colocação, recompensas)
│   │   ├── DevMania.Application/    # Casos de uso: Auth, Players, Practice (sem dependência do EF)
│   │   ├── DevMania.Infrastructure/ # EF Core/MySQL, Identity, JWT, SMTP, cliente do Piston, harnesses, seed
│   │   ├── DevMania.Api/            # Controllers, erros (ProblemDetails), Swagger, health checks
│   │   └── DevMania.Workers/        # Reservado para os jobs (Quartz.NET) das próximas fases
│   └── tests/                       # Domain.Tests, Application.Tests, Api.IntegrationTests
├── frontend/                        # Angular (Masmorra, Prática, cadastro e login ligados à API)
├── docs/                            # Arquitetura, documento funcional, banco e Postman
└── .github/workflows/               # backend.yml e frontend.yml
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

A migration `Inicial` cria as tabelas e o conteúdo inicial: os 8 mestres, os modos de jogo, os comandos do terminal e 13 problemas da Prática (6 diários e 7 semanais).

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

Abra http://localhost:4200. O `ng serve` encaminha `/api` para a API local (`frontend/proxy.conf.json`), então não é preciso configurar CORS no desenvolvimento.

### 6. Testes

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

Em produção, o front chama a API pelo caminho relativo `/api`: o Nginx (ou um redirecionamento do Netlify) encaminha esse caminho para a API.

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
| GET | `/health` | Estado da API, do MySQL e do sandbox |

## Integração contínua

- **`.github/workflows/backend.yml`**: restaura, compila e roda todos os testes contra um MySQL 8 em container a cada push ou pull request que mexa em `backend/`.
- **`.github/workflows/frontend.yml`**: `npm ci`, `ng build` e `ng test` a cada mudança em `frontend/`.

O deploy em homologação e produção entra quando a VPS estiver disponível.
