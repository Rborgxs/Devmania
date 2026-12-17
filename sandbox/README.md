# Sandbox (Piston)

O [Piston](https://github.com/engineer-man/piston) roda o código dos jogadores em homologação e produção (`Sandbox:Provider = Piston`). No desenvolvimento, o padrão continua sendo o executor local de Node (só JavaScript); para testar Python e C# na máquina, use o Piston da VPS por túnel SSH.

Há **um Piston só na VPS**, compartilhado pelos dois ambientes. Ele não guarda dados de jogador: cada execução é isolada e apagada no fim.

## Subir na VPS

Pré-requisito: Docker com o plugin Compose, e a rede `edge` já criada (`docker network create edge`, ver [deploy/README.md](../deploy/README.md)).

```bash
cd ~/devmania/sandbox
docker compose up -d
chmod +x install-packages.sh
./install-packages.sh
```

O script instala Node (runtime `javascript`), Python (`python`) e .NET (`csharp.net`), que são os nomes configurados em `Sandbox:Languages`. Com a versão `*` (padrão da API), o Piston usa a mais nova instalada.

## Como a API chega nele

| Quem | Endereço |
|---|---|
| API de homologação e de produção (containers) | `http://piston:2000`, pela rede `edge` (já está no `appsettings.Staging.json` e no `appsettings.Production.json`) |
| Desenvolvimento (máquina Windows) | `http://localhost:2000`, pelo túnel SSH abaixo |

A porta 2000 fica presa em `127.0.0.1` da VPS: o Piston nunca fica exposto na internet.

## Túnel SSH no desenvolvimento

```powershell
ssh -N -L 2000:127.0.0.1:2000 usuario@ip-da-vps
```

Com o túnel aberto, troque o provedor no user-secrets da API (dentro de `backend/`):

```powershell
dotnet user-secrets set "Sandbox:Provider" "Piston" --project src/DevMania.Api
```

Para voltar ao executor local, remova a chave: `dotnet user-secrets remove "Sandbox:Provider" --project src/DevMania.Api`.

## Conferir

```bash
curl -s http://127.0.0.1:2000/api/v2/runtimes
```

O `/health` da API também checa o sandbox.
