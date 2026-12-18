# Deploy (homologação e produção)

Uma VPS Linux com Docker roda os dois ambientes (seção 15.3 da arquitetura):

```text
                 internet (80/443)
                        │
              ┌─────────▼─────────┐
              │  edge: Nginx      │  HTTPS (Let's Encrypt), WebSocket em /hubs
              └──┬─────────────┬──┘
     devmania.dev│             │homologacao.devmania.dev
   ┌─────────────▼───┐   ┌─────▼───────────────┐
   │ devmania-       │   │ devmania-staging    │   rede "edge" (externa)
   │ production      │   │  front · api        │──────────┐
   │  front · api    │   │  workers · mysql    │          │
   │  workers · mysql│   └─────────────────────┘   ┌──────▼──────┐
   └────────┬────────┘                             │ Piston      │ sandbox/
            └──────────────────────────────────────►  (1 só)     │
                                                   └─────────────┘
```

| Pasta | O que sobe | Quando |
|---|---|---|
| `deploy/edge/` | Nginx e certbot | Uma vez, à mão |
| `sandbox/` | Piston compartilhado | Uma vez, à mão |
| `deploy/app/` | API, Workers, front e MySQL de um ambiente | A cada push, pelo pipeline (`.github/workflows/deploy.yml`) |

O Workers roda os jobs do Quartz.NET: o fechamento semanal das ligas (domingo à 0h em São Paulo) e o estoque de variantes do Fix, que roda os testes no Piston (por isso ele também entra na rede `edge`). Não tem porta exposta e guarda os agendamentos nas tabelas `QRTZ_` do MySQL do ambiente, que o próprio Quartz cria na primeira subida.

## 1. Preparar a VPS (uma vez)

Ubuntu 22.04 ou mais novo, com cgroups v2.

1. Instale o Docker Engine e o plugin Compose (guia oficial do Docker).
2. Crie um usuário para o deploy, no grupo `docker`, e libere o login só por chave SSH:
   ```bash
   sudo adduser --disabled-password deploy
   sudo usermod -aG docker deploy
   ```
   Gere um par de chaves **só para o pipeline** (sem senha) e ponha a pública em `~deploy/.ssh/authorized_keys`.
3. Libere no firewall só as portas 22, 80 e 443.
4. Aponte o DNS: registros A (e AAAA, se houver IPv6) de `devmania.dev` e `homologacao.devmania.dev` para o IP da VPS.
5. Crie a rede compartilhada:
   ```bash
   docker network create edge
   ```
6. Copie as pastas `deploy/edge` e `sandbox` do repositório para `~/devmania/edge` e `~/devmania/sandbox`.

## 2. Piston

```bash
cd ~/devmania/sandbox
docker compose up -d
./install-packages.sh
```

Detalhes e túnel SSH do desenvolvimento: [sandbox/README.md](../sandbox/README.md).

## 3. Certificados e Nginx

```bash
cd ~/devmania/edge
cp .env.example .env    # preencha os domínios e o e-mail
set -a; . ./.env; set +a

# Primeira emissão, com a porta 80 livre (o Nginx ainda não subiu):
for domain in "$PROD_DOMAIN" "$STAGING_DOMAIN"; do
  docker compose run --rm -p 80:80 --entrypoint certbot certbot certonly --standalone \
    -d "$domain" --email "$CERTBOT_EMAIL" --agree-tos --no-eff-email
done

docker compose up -d
```

Daqui em diante o certbot renova sozinho (pelo `/.well-known/acme-challenge/` do Nginx) e o Nginx recarrega a cada 6 horas. Enquanto um ambiente não tiver sido implantado, o domínio dele responde 502.

## 4. GitHub

1. Crie a branch `develop` (homologação). A `main` é produção.
2. Em **Settings → Environments**, crie `staging` e `production`. Em `production`, vale ligar "Required reviewers" para o deploy esperar aprovação.
3. Em cada Environment, cadastre os secrets:

| Secret | O que é |
|---|---|
| `VPS_HOST` | IP ou nome da VPS |
| `VPS_USER` | Usuário do deploy (ex.: `deploy`) |
| `VPS_SSH_KEY` | Chave **privada** do par criado para o pipeline |
| `VPS_KNOWN_HOSTS` | Saída de `ssh-keyscan -t ed25519 <ip-da-vps>` (confira a impressão digital) |
| `MYSQL_ROOT_PASSWORD` | Senha do root do MySQL do ambiente |
| `MYSQL_PASSWORD` | Senha do usuário `devmania` (sem `;` nem `'`) |
| `JWT_KEY` | Chave do JWT, 32 bytes ou mais, diferente por ambiente |
| `SMTP_HOST`, `SMTP_PORT`, `SMTP_USER`, `SMTP_PASSWORD`, `SMTP_FROM` | Envio do código de verificação |
| `ADMIN_EMAIL` | E-mail do administrador (cadastro de problemas de duelo) |

Para gerar senhas e a chave: `openssl rand -base64 48`.

> **Atenção:** as senhas do MySQL valem a partir da **primeira** subida do banco (o volume guarda a senha). Trocar o secret depois não muda a senha do banco: troque dentro do MySQL também.

## 5. Como o pipeline implanta

A cada push em `develop` (homologação) ou `main` (produção):

1. roda `backend.yml` e `frontend.yml` (build e testes);
2. publica `ghcr.io/<dono>/devmania-api:<sha>`, `ghcr.io/<dono>/devmania-workers:<sha>` e `ghcr.io/<dono>/devmania-front:<sha>` e gera o migration bundle (`efbundle`);
3. por SSH, envia `docker-compose.yml`, `deploy.sh`, `efbundle` e o `.env` (gerado dos secrets, `chmod 600`) para `~/devmania/<ambiente>/`;
4. roda `deploy.sh`: baixa as imagens, garante o MySQL de pé, aplica as migrations, sobe API, Workers e front e confere o `/health`.

Para voltar uma versão, rode de novo o workflow de um commit anterior (**Actions → deploy → Re-run**), ou edite `API_IMAGE`/`WORKERS_IMAGE`/`FRONT_IMAGE` no `.env` da VPS e rode `docker compose -p devmania-<ambiente> up -d`. Migrations não voltam sozinhas.

## 6. Backup

```bash
crontab -e
# todo dia às 4h:
0 4 * * * ~/devmania/scripts/backup.sh production >> ~/devmania/backups/backup.log 2>&1
```

O script guarda 14 dias de `mysqldump` na VPS. **O envio para fora da VPS ainda precisa de um destino** (ver o fim de `scripts/backup.sh`); até lá, o backup não protege contra a perda da VPS.

## 7. Comandos úteis na VPS

```bash
cd ~/devmania/production
docker compose -p devmania-production ps
docker compose -p devmania-production logs -f api
docker compose -p devmania-production logs -f workers
docker compose -p devmania-production exec mysql sh -c 'mysql -uroot -p"$MYSQL_ROOT_PASSWORD" devmania'
```
