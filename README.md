<div align="center">
<img src="./frontend/src/app/assets/logo_nome_devmania.png" alt="Logo do DevMania" height="300px">
<h1>Um mundo feito por devs e para devs</h1>

![.NET](https://img.shields.io/badge/.NET-10-8a3503?style=for-the-badge&logo=dotnet&logoColor=white)
![Angular](https://img.shields.io/badge/Angular-21-8a3503?style=for-the-badge&logo=angular&logoColor=white)
![MySQL](https://img.shields.io/badge/MySQL-8-8a3503?style=for-the-badge&logo=mysql&logoColor=white)
</div>

O **DevMania** é um RPG em pixel art para quem programa. Você treina com desafios de código todos os dias, enfrenta outros jogadores em duelos ao vivo, sobe nas ligas, cuida do seu pet e explora um mundo com a sua skin.

## As 4 abas

| Aba | O que você faz |
|---|---|
| **Masmorra** | Três quests por dia e um desafio semanal que fica mais difícil de domingo a sábado. Resolva no editor, peça dicas, rode os testes e ganhe ouro. Resolver todo dia mantém a sua ofensiva acesa |
| **Arena** | Duelos ao vivo contra outro jogador, melhor de três rodadas. **Fit**: escreva a função primeiro. **Fix**: conserte o projeto quebrado. **Style**: copie a tela em HTML e CSS. Comece pela colocação e acompanhe a sua liga semanal |
| **Mapa** | Ande pela vila com a sua skin e o seu pet. Entre na Oficina (loja e inventário), no Veterinário (cuide do pet) e na Taberna, onde você encontra outros jogadores |
| **Ajustes** | Seu nome, bio, linguagem preferida e mestre |

No topo da tela ficam a **ofensiva** (dias seguidos jogando), o **ouro** e o **inbox**, com mensagens do jogo e os seus amigos.

## Tecnologias e bibliotecas

| Parte | O que usamos |
|---|---|
| Servidor | C# com ASP.NET Core (.NET 10), Entity Framework Core, ASP.NET Identity, SignalR, Quartz.NET, Playwright, Serilog, MailKit, Swagger |
| Banco de dados | MySQL 8 |
| Site | Angular 21, Phaser 3 (o mapa), Monaco Editor (o editor de código), GSAP (animações), SignalR (tempo real) |
| Execução do código | Node.js no computador; Piston no servidor |
| Testes | xUnit e Vitest |
| Publicação | Docker, GitHub Actions, Nginx |

Os detalhes técnicos estão em [docs/arquitetura.md](docs/arquitetura.md).

## Como rodar

### O que instalar

- [.NET SDK 10](https://dotnet.microsoft.com/download) e a ferramenta do banco: `dotnet tool install --global dotnet-ef`
- [MySQL 8](https://dev.mysql.com/downloads/)
- [Node.js 22](https://nodejs.org/)

### 1. Senhas do seu computador

Dentro da pasta `backend`, rode uma vez (troque o texto "insira aqui"):

```powershell
dotnet user-secrets set "Jwt:Key" "insira aqui uma frase longa e aleatória" --project src/Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "server=localhost;port=3306;database=devmania;user=root;password=insira aqui" --project src/Api
```

Para receber o código de cadastro por e-mail, configure também o envio (sem isso, o código aparece na janela do servidor):

```powershell
dotnet user-secrets set "Smtp:Host" "smtp.gmail.com" --project src/Api
dotnet user-secrets set "Smtp:Port" "587" --project src/Api
dotnet user-secrets set "Smtp:User" "insira aqui seu e-mail" --project src/Api
dotnet user-secrets set "Smtp:Password" "cole aqui a senha de app" --project src/Api
dotnet user-secrets set "Smtp:From" "DevMania <insira aqui seu e-mail>" --project src/Api
```

### 2. Banco de dados

```powershell
cd backend
dotnet ef database update --project src/Infrastructure --startup-project src/Api
```

### 3. Servidor

```powershell
dotnet run --project src/Api
```

Em outra janela, os trabalhos de fundo (ligas, lembretes do pet):

```powershell
dotnet run --project src/Workers
```

### 4. Site

```powershell
cd frontend
npm install
npx ng serve
```

Abra http://localhost:4200 e crie a sua conta.

Para duelar sozinho no mesmo computador, use duas contas em navegadores diferentes (ou numa janela normal e outra anônima).

### Testes

```powershell
cd backend
dotnet test

cd ../frontend
npx ng test --watch=false
```
