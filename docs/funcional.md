# DevMania: documento funcional

## 1. Objetivo

O DevMania é um RPG em pixel art para programadores **estudarem, praticarem com problemas reais e competirem**. O jogador cria um personagem, escolhe um mestre que o guia e resolve desafios de programação para ganhar ouro, subir de liga e personalizar o seu mundo.

Esta versão entrega as **fases 1 e 2** do roadmap:
- a conta do jogador (cadastro com verificação de e-mail, login e perfil);
- a **Prática**: quests diárias, desafio semanal, dicas pagas, terminal e verificação do código num sandbox isolado.

Duelos, ligas, loja e mundo são as fases seguintes. As regras deles já estão no [documento de arquitetura](arquitetura.md), e as que são puras (rating, bits, ligas, colocação) já estão implementadas e testadas no Domain.

## 2. Funcionalidades desta versão

| Funcionalidade | Onde fica no jogo |
|---|---|
| Cadastro com código enviado por e-mail, escolha de mestre, nome e usuário | Tela de cadastro |
| Login com e-mail ou nome de usuário | Tela de login |
| Perfil com saldo de ouro, liga e ratings | Cabeçalho e `/players/me` |
| 3 quests diárias (fácil, média e difícil) | Masmorra (Home) |
| Desafio semanal, com um nível por dia | Masmorra (Home) |
| Tela da quest: descrição, exemplos, editor, troca de linguagem, cronômetro | Batalha |
| Rodar, Debug e Verificar | Batalha |
| Até 3 dicas pagas em ouro | Aba "Mestre" da batalha |
| Terminal com comandos pré-definidos | Batalha |
| Pop-up de recompensas | Batalha, depois de Verificar |

## 3. Regras de negócio

### 3.1 Conta

- **Cadastro em etapas:** e-mail → código de verificação → senha → mestre → nome e usuário.
- **Código de verificação:** 6 dígitos, vale **15 minutos** e aceita até **5 tentativas erradas**. Só o hash do código é guardado.
  - Um novo pedido para o mesmo e-mail precisa esperar **60 segundos**.
  - O código pedido por último substitui o anterior.
- O código é conferido na etapa de verificação, mas só é **consumido no registro**. Por isso, o mesmo código não cria duas contas.
- **E-mail e nome de usuário são únicos.**
  - Nome de usuário: de 3 a 20 caracteres, só letras sem acento, números, ponto, hífen e sublinhado.
  - Senha: no mínimo 8 caracteres, com pelo menos um número e uma letra minúscula. A tela de cadastro pede regras mais fortes.
- **Toda conta nova começa** com:
  - **50 de ouro** (lançados no livro-razão);
  - **rating 500** em cada modo (Fit, Fix e Style);
  - **sem liga** até fazer a colocação.
- **Login:** por e-mail ou nome de usuário. Depois de **5 senhas erradas**, a conta fica bloqueada por **5 minutos**. A sessão dura **8 horas**.

### 3.2 Quests diárias

- Todo dia há **3 quests diárias**: fácil, média e difícil. Elas são **iguais para todos os jogadores**.
- O "dia" segue o horário de **São Paulo**.
- As quests de cada dia são criadas no primeiro acesso do dia. Entre os problemas aprovados de cada dificuldade, o escolhido é o que está há mais tempo sem ser usado.
- **Só a quest do dia atual pode ser jogada.** Quests de dias passados podem ser vistas, mas não resolvidas.

| Dificuldade | Ouro | Preço de cada dica | "Rápido" (treino grátis) |
|---|---|---|---|
| Fácil | 10 | 3 | até 5 minutos |
| Média | 20 | 5 | até 10 minutos |
| Difícil | 40 | 10 | até 15 minutos |

### 3.3 Desafio semanal

- A semana vai de **domingo a sábado**, e cada dia tem um desafio próprio, com nível crescente.
- Só o **desafio do dia atual** pode ser resolvido. Os dias passados ficam como "perdidos", e os futuros não revelam o problema.

| Dia | Nível | Ouro | Preço de cada dica |
|---|---|---|---|
| Domingo | 1 | 10 | 3 |
| Segunda | 2 | 20 | 5 |
| Terça | 3 | 30 | 8 |
| Quarta | 4 | 40 | 10 |
| Quinta | 5 | 50 | 13 |
| Sexta | 6 | 60 | 15 |
| Sábado | 7 | 70 | 18 |

### 3.4 Durante a quest

- **Linguagens:** os problemas têm código inicial em JavaScript, Python e C#, mas a tela só oferece as linguagens que o sandbox roda.
  - Enquanto o sandbox for o executor local (desenvolvimento), só **JavaScript**.
  - Python e C# entram com o Piston.
  - Cada linguagem guarda o próprio rascunho, então trocar de linguagem não apaga o código.
  - Nos duelos, futuramente, só JavaScript.
- **Cronômetro:** o tempo conta a partir de quando o jogador abre a quest e é medido no **servidor**. Reabrir a quest não reinicia o tempo.
- **Rodar:** roda o código só com os **testes públicos** e mostra o valor retornado por cada um.
- **Debug:** o mesmo que Rodar, mostrando também o que o código imprimiu (`console.log`, `print`, `Console.WriteLine`).
- **Verificar:** roda **todos os testes**, inclusive os **ocultos**.
  - Dos testes ocultos, o jogador vê só se passaram e o tipo de erro ("Falhou no teste 5: resposta errada"), nunca a entrada nem a saída esperada.
- **Tipos de erro:** erro de sintaxe, erro durante a execução, tempo esgotado (1 segundo por teste) e resposta errada.
- **Dicas:**
  - até **3 por quest**, abertas **na ordem**;
  - cada uma custa **25% do ouro da quest** (ver as tabelas acima);
  - pedir de novo uma dica já comprada não cobra outra vez;
  - sem ouro suficiente, a compra é recusada;
  - depois que a quest é resolvida, as dicas fecham.
- **Terminal (CMD):** não é um terminal de verdade. Aceita só os comandos cadastrados (`ajuda`, `git status`, `git add .`, `git commit -m "..."`, `git log`, `git push`, `git pull`, `git branch`, `ls`, `pwd`) e recusa qualquer outro.

### 3.5 Entrega e recompensa

1. Quando **todos os testes passam**, a quest é entregue.
2. O **ouro é pago só na primeira conclusão** de cada quest. Verificar de novo mostra o resultado, sem nova recompensa.
3. O pop-up mostra o ouro ganho, o saldo, o tempo total, as dicas usadas e o ouro gasto com elas.
4. **Treino grátis "pela conta do mestre":** se uma **quest diária** for resolvida dentro do limite de "rápido", há **50% de chance** de o mestre oferecer uma sessão de treino gratuita.
   - Esse sorteio **não vale para o desafio semanal**.
   - Só conta se o jogador abriu a quest pela tela (cronômetro iniciado).
   - O resgate chega com a Academia.
5. A quest fica marcada como **resolvida** na Masmorra.

### 3.6 Economia

- O jogo tem duas moedas: **ouro** (comum) e **joias** (premium; a compra chega numa fase posterior). Não existe XP.
- Todo movimento de ouro e joias é gravado no **livro-razão**, com usuário, moeda, valor, motivo, referência e saldo depois do lançamento.
  - O saldo nunca fica negativo.
  - O front nunca altera saldo: ele só mostra o valor devolvido pela API.
- Gastos e ganhos rodam numa **transação**. Um token de concorrência no perfil impede que duas requisições simultâneas gastem o mesmo ouro.

### 3.7 Regras já implementadas para as próximas fases

Estas regras estão no Domain, cobertas por testes, e serão usadas pelos duelos e pelas ligas:

| Regra | Resumo |
|---|---|
| Rating (Elo) | Chance = 1 / (1 + 10^((oponente − você)/400)); Delta = K × (resultado − chance); o perdedor perde o Delta |
| Passo K | 100 nas 3 primeiras partidas ranqueadas do modo, 40 até a 15ª, 32 por 5 partidas ao voltar depois de 14 dias parado, 16 nos demais casos |
| Colocação | Fácil 25, médio 50, difícil 100 pontos; de Madeira 4 (0 pontos) até Pedra 3 (150 ou mais) |
| Bits | Vitória 100, +25 no 2 a 0, derrota com uma rodada vencida 10; × 1,0 (Fit), 1,2 (Fix) ou 1,1 (Style); só as 20 primeiras partidas da semana; não existem nas ligas do topo |
| Ligas | Zonas de promoção e rebaixamento por liga, mínimo de 5 duelos na semana, Cristal com 100 vagas |
| Rating geral | Média dos três modos, contando 500 nos modos ainda bloqueados |

## 4. Fora do escopo desta versão

- Login com Google e GitHub (os botões avisam que chega em breve).
- Chat livre com o mestre e discussão da comunidade (a aba do mestre mostra só as dicas).
- Duelos, ligas, loja, mapa, guildas e pagamentos com Mercado Pago.
- Os módulos Arena, Academia, Taberna e Oficina do front ainda usam dados de exemplo.
