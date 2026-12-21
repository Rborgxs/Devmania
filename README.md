<div align="center">
<img src="./frontend/src/app/assets/logo_simbolo_devmania.png" alt="Logo do DevMania" height="260px">

<h3>Um mundo feito por devs e para devs</h3>

![.NET](https://img.shields.io/badge/.NET-10-8a3503?style=for-the-badge&logo=dotnet&logoColor=white)
![Angular](https://img.shields.io/badge/Angular-21-8a3503?style=for-the-badge&logo=angular&logoColor=white)
![MySQL](https://img.shields.io/badge/MySQL-8-8a3503?style=for-the-badge&logo=mysql&logoColor=white)

</div>

<br>

## 1. Descrição do Projeto

O **DevMania** é um RPG em pixel art para quem programa. O jogador treina com desafios de código todos os dias na Masmorra, enfrenta outros jogadores em duelos ao vivo na Arena, sobe nas ligas semanais, cuida do seu pet e explora uma vila com a sua skin, onde encontra amigos, guildas, a Academia e a Taberna.

O back-end é uma API em ASP.NET Core que é a autoridade de tudo o que acontece no jogo: cronômetros, correção do código, resultado das partidas, rating, ligas e moedas são decididos no servidor e gravados no MySQL. O código enviado pelos jogadores roda num executor isolado, e os testes ocultos nunca chegam ao navegador. A comunicação em tempo real (fila de duelos, partidas, mapa e chat) acontece por SignalR, e a segurança dos dados é garantida por autenticação com token JWT.

O front-end, em Angular, reúne o editor de código, o mapa da vila e as telas do jogo. A documentação técnica completa, com regras de negócio e arquitetura, está em [docs/arquitetura.pdf](docs/arquitetura.pdf).

## 2. Tecnologias Utilizadas

| | |
|---|---|
| **Linguagem** | C# no servidor e TypeScript no site |
| **Framework** | ASP.NET Core (.NET 10) e Angular 21 |
| **Banco de Dados** | MySQL 8 com Entity Framework Core 10 (code-first, migrations) |
| **Segurança** | ASP.NET Core Identity, autenticação via token JWT e verificação de e-mail por código |
| **Tempo real** | SignalR (fila de duelos, partidas, mapa e guildas) |
| **Tarefas agendadas** | Quartz.NET (ligas, mestre, lembretes e eventos do mundo) |
| **Execução de código** | Node.js isolado no computador e Piston no servidor |
| **Interface do jogo** | Phaser 3 (mapa), Monaco Editor (editor de código) e GSAP (animações) |
| **Documentação de API** | Swagger e coleção do Postman em `docs/postman` |
| **Testes** | xUnit no servidor e Vitest no site |
| **Publicação** | Docker, GitHub Actions e Nginx |

## 3. Instruções de Execução

Para rodar o projeto localmente, você precisa do [.NET SDK 10](https://dotnet.microsoft.com/download), do [MySQL 8](https://dev.mysql.com/downloads/) e do [Node.js 22](https://nodejs.org/). Instale também a ferramenta de migrations do Entity Framework com `dotnet tool install --global dotnet-ef`.

Comece clonando o repositório e entrando na pasta do projeto:

```powershell
git clone https://github.com/Rborgxs/Devmania.git
cd Devmania
```

Em seguida, configure a chave do JWT e a Connection String do seu MySQL local. Elas ficam nos user-secrets da sua máquina e nunca vão para o Git, por isso substitua os textos entre aspas pelos seus valores:

```powershell
cd backend
dotnet user-secrets set "Jwt:Key" "uma frase longa e aleatória com pelo menos 32 caracteres" --project src/Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "server=localhost;port=3306;database=devmania;user=devmania_app;password=sua-senha" --project src/Api
```

Com a conexão pronta, execute as migrations para criar as tabelas no banco de dados:

```powershell
dotnet ef database update --project src/Infrastructure --startup-project src/Api
```

Agora inicie a API. Em uma segunda janela do terminal, inicie também os Workers, que cuidam das tarefas agendadas como o fechamento semanal das ligas e os conselhos do mestre:

```powershell
dotnet run --project src/Api
dotnet run --project src/Workers
```

Por fim, em outra janela, instale as dependências e suba o site:

```powershell
cd frontend
npm install
npx ng serve
```

O jogo abre em **http://localhost:4200** e a interface do Swagger, para testar a API pelo navegador, fica em **http://localhost:5103/swagger**. Como o envio de e-mail não é configurado no ambiente de desenvolvimento, o código de verificação do cadastro aparece na janela da API. Para duelar sozinho no mesmo computador, use duas contas em navegadores diferentes, ou uma janela normal e outra anônima.

Os testes automatizados rodam com `dotnet test` na pasta `backend` e com `npx ng test --watch=false` na pasta `frontend`.

## 4. Endpoints da API

Todas as rotas ficam sob o prefixo `/api/v1`. As marcadas com 🔒 exigem o token JWT no cabeçalho `Authorization: Bearer`, e os erros voltam no formato ProblemDetails com mensagem em português. Abaixo estão os principais endpoints disponíveis no sistema.

| Método | Rota | Descrição |
|---|---|---|
| `POST` | `/auth/email-code` | Envia um código de verificação para o e-mail informado |
| `POST` | `/auth/email-code/verify` | Confirma o código recebido por e-mail |
| `POST` | `/auth/register` | Cria a conta do jogador e entrega as moedas e skins iniciais |
| `POST` | `/auth/login` | Recebe as credenciais, autentica o usuário e retorna o token JWT |
| `GET` | `/players/me` 🔒 | Retorna o perfil com saldos, liga, ratings e ofensiva |
| `PUT` | `/players/me` 🔒 | Atualiza nome, bio, linguagem preferida e mestre |
| `GET` | `/quests/today` 🔒 | Lista as quests diárias e o desafio semanal do dia |
| `POST` | `/quests/{id}/run` 🔒 | Roda o código contra os testes públicos da quest |
| `POST` | `/quests/{id}/submit` 🔒 | Envia a solução, roda todos os testes e paga a recompensa |
| `POST` | `/quests/{id}/hints/{ordem}` 🔒 | Compra uma dica da quest com ouro |
| `POST` | `/placement/start` 🔒 | Inicia os desafios de colocação que definem a liga inicial |
| `GET` | `/matches/history` 🔒 | Retorna o histórico de duelos do jogador |
| `GET` | `/leagues/me/group` 🔒 | Mostra o grupo semanal da liga, com zonas de promoção e rebaixamento |
| `GET` | `/leagues/global` 🔒 | Mostra o ranking global |
| `GET` | `/shop/items` 🔒 | Lista os itens da loja (skins e pets) |
| `POST` | `/shop/items/{id}/purchase` 🔒 | Compra um item com ouro ou joias |
| `PUT` | `/inventory/equipment/{slot}` 🔒 | Equipa uma skin ou um pet do inventário |
| `POST` | `/pets/{itemId}/care` 🔒 | Alimenta o pet ou brinca com ele |
| `GET` | `/mentor/today` 🔒 | Traz os conselhos do dia e as estatísticas por assunto |
| `POST` | `/academy/sessions` 🔒 | Compra uma sessão de treino na Academia |
| `GET` | `/stats/me` 🔒 | Retorna os gráficos de desempenho do jogador |
| `GET` | `/friends` 🔒 | Lista os amigos e os convites pendentes |
| `POST` | `/friends` 🔒 | Envia um convite de amizade pelo nome de usuário |
| `POST` | `/guilds` 🔒 | Cria uma guilda |
| `POST` | `/guilds/duels` 🔒 | Desafia um membro da guilda para um duelo sem rating |
| `GET` | `/tavern/rooms` 🔒 | Lista as salas de conversa da Taberna |
| `GET` | `/inbox` 🔒 | Lista as mensagens do jogo e os convites recebidos |
| `GET` | `/duel-problems` 🔒 | Lista os problemas de duelo para revisão (somente administradores) |
| `POST` | `/duel-problems/{id}/approve` 🔒 | Aprova um problema para entrar no sorteio (somente administradores) |
| `GET` | `/health` | Informa se a API, o banco e o executor de código estão no ar |

Os duelos ao vivo, a fila de matchmaking, o mapa e o chat das guildas usam os hubs SignalR `/hubs/matchmaking`, `/hubs/duel`, `/hubs/world` e `/hubs/guild`, que recebem o mesmo token JWT. A lista completa de rotas, com exemplos de requisição e resposta, está no Swagger e na coleção do Postman.