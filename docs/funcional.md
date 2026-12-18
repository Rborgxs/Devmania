# DevMania: documento funcional

## 1. Objetivo

O DevMania é um RPG em pixel art para programadores **estudarem, praticarem com problemas reais e competirem**. O jogador cria um personagem, escolhe um mestre que o guia e resolve desafios de programação para ganhar ouro, subir de liga e personalizar o seu mundo.

Esta versão entrega as **fases 1 a 5** do roadmap:
- a conta do jogador (cadastro com verificação de e-mail, login e perfil);
- a **Prática**: quests diárias, desafio semanal, dicas pagas, terminal e verificação do código num sandbox isolado;
- os **duelos do modo Fit** em tempo real e a **colocação** que define a liga inicial;
- as **ligas semanais** (bits, grupos de 30, promoção e rebaixamento) e a **loja** da Oficina, com inventário e equipamento;
- os **duelos do modo Fix** (corrigir projetos com linhas removidas), a partir de Safira;
- os **duelos do modo Style** (copiar uma tela em HTML e CSS), a partir de Rubi;
- o **mapa do mundo**, com a Taberna multiplayer, o avatar em camadas e os **15 pets** com cuidado no Veterinário.

Joias pagas, torneios, guildas e o mestre por regras são a fase 6. As regras deles estão no [documento de arquitetura](arquitetura.md).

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
| Colocação: 3 desafios contra o bot de treino, guiados pelo mestre | Arena → "Fazer colocação" (`/colocacao`) |
| Fila do duelo ranqueado do Fit, com a faixa de busca abrindo com o tempo | Arena → "Duelar" |
| Duelo ao vivo: editor, cronômetro do servidor, fila de validação, placar MD3 | Tela do duelo (`/duelo/{id}`) |
| Pular problema (com aceite do adversário), desistir, chat com emojis e denúncia | Tela do duelo |
| Aviso de queda e reconexão com o estado e o rascunho de volta | Tela do duelo |
| Pop-up de fim de partida: resultado, ouro, saldo e rating (quando visível) | Tela do duelo |
| Semana da liga: bits, partidas, progresso até o grupo e tempo até a virada | Ligas (`/ligas`, pela Arena → "Ranking da semana") |
| Ranking do grupo de 30 com as zonas de subida e descida | Ligas → "Meu grupo" |
| Ranking global do Cristal (100 vagas) | Ligas → "Cristal (top global)" |
| Catálogo com filtros, compra com ouro ou joias | Oficina → Loja |
| Itens comprados e equipamento por slot | Oficina → Inventário |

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
  - Nos duelos, só JavaScript.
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

- O jogo tem duas moedas: **ouro** (comum) e **joias** (premium; a compra com dinheiro chega na fase 6). Não existe XP.
- **Ganhos de ouro:** quest fácil 10, média 20, difícil 40; desafio semanal nível × 10; vitória em duelo ranqueado 30, derrota 10.
- **Gastos:** dicas da Prática (ouro) e itens da loja (ouro ou joias, seção 3.9).
- Todo movimento de ouro e joias é gravado no **livro-razão**, com usuário, moeda, valor, motivo, referência e saldo depois do lançamento.
  - O saldo nunca fica negativo.
  - O front nunca altera saldo: ele só mostra o valor devolvido pela API.
- Gastos e ganhos rodam numa **transação**. Um token de concorrência no perfil impede que duas requisições simultâneas gastem o mesmo ouro.

### 3.7 Duelos e colocação

Os duelos são em tempo real (SignalR) e **sempre em JavaScript**. O servidor é a autoridade: cronômetros, fila de validação, resultado, rating e ouro são decididos só no backend; a tela apenas mostra o que ele manda.

**Colocação (obrigatória antes da fila):**
- São **3 desafios fixos**, na ordem fácil, médio e difícil, contra a "Sombra de Treino" (o bot de treino), com o mestre do jogador comentando no painel "Mestre".
- Cada desafio tem **10 minutos**. Resolver vale **25, 50 e 100 pontos**; o tempo esgotado encerra o desafio sem pontos e passa ao próximo.
- O bot "resolve" em 3, 6 e 9 minutos, só para dar ritmo: ele **não tira pontos** do jogador.
- Os pontos definem só a **divisão inicial**, de Madeira 4 a Pedra 3 (≥150 Pedra 3, ≥100 Pedra 4, ≥75 Madeira 1, ≥50 Madeira 2, ≥25 Madeira 3, senão Madeira 4). O rating continua em 500 e não há ouro.
- Desistir encerra a colocação com os pontos conseguidos até ali. A colocação é feita **uma vez**.

**Fila (matchmaking):**
- Por enquanto só existe o **Fit ranqueado**. Fix e Style aparecem bloqueados ("em breve"), e o modo casual também.
- O pareamento compara o rating do modo. A faixa de busca começa em **±50** e abre a cada minuto de espera: ±100, ±200, ±250 e depois **+50 por minuto**.
- A tela mostra o tempo de espera, a faixa atual, o progresso até a próxima faixa e quantos jogadores estão na fila. Cancelar tira o jogador da fila.

**Partida (melhor de 3):**
- A liga da partida vem da **média do rating** dos dois e define a dificuldade de cada rodada (Madeira: fácil, fácil, médio; Pedra: fácil, médio, médio; e assim por diante, seção 4.1 da arquitetura).
- Os dois jogadores recebem o **mesmo problema**, evitando os 3 últimos problemas que cada um já recebeu. Cada rodada tem **10 minutos**.
- **Testar:** o código entra numa **fila única da partida**; um envio é validado por vez, com todos os testes (os ocultos aparecem mascarados). O primeiro que passa **vence a rodada**. Se falhar, a vez passa para o próximo da fila. Cada jogador tem no máximo um envio na fila.
- **Tempo esgotado** sem ninguém resolver: o problema é **trocado** por outro da mesma dificuldade, com o cronômetro cheio.
- **Pular:** depois de **30 segundos** de rodada, até **2 vezes por jogador**. O adversário tem **15 segundos** para aceitar; se recusar ou não responder, o problema continua. Aceito, troca o problema com o cronômetro cheio.
- Quem vencer **2 rodadas** vence a partida.
- **Copiar, colar, recortar e arrastar** ficam bloqueados no editor e no terminal do duelo. É uma barreira do front, não uma garantia de segurança.

**Desistência e queda:**
- **Desistir na 1ª rodada:** o adversário vence normalmente (30 de ouro e rating); quem saiu **não perde rating** e **não ganha ouro**.
- **Desistir da 2ª rodada em diante:** conta como derrota normal.
- **Queda de conexão:** o jogador tem **30 segundos** para voltar. Ao voltar, o estado da partida e o **rascunho** do código (salvo a cada 3 segundos) são restaurados. Sem volta, a queda conta como desistência. O adversário vê o aviso com a contagem e continua jogando.

**Recompensas e rating:**
- **Vitória: 30 de ouro. Derrota: 10 de ouro.** Tudo passa pelo livro-razão.
- O rating do Fit muda pelo Elo (seção 3.11). Nas ligas da base (Madeira e Pedra) o rating **não aparece** para o jogador.

**Chat e denúncia:**
- Chat da partida com até **200 caracteres** por mensagem e um conjunto fixo de emojis.
- Denúncia por ofensa, trapaça, abandono ou outro motivo, com comentário opcional (até 500 caracteres). Fica disponível durante e depois da partida, e não existe contra o bot.

**Fix (desde Safira):**
- Também é **melhor de 3**, com as mesmas regras de pulo, desistência, queda, ouro, rating e bits (×1,2). A liga da partida segue a média do rating do Fix, mas **nunca abaixo de Safira**.
- Cada rodada é um **projeto em JavaScript** do qual linhas foram removidas: fácil com 1 arquivo e **2 bugs**, médio com 2 arquivos e **3 bugs**, difícil com 3 ou mais arquivos em pastas e **5 bugs**. Os dois recebem o mesmo projeto.
- **Testar** roda todos os testes do projeto na hora, sem fila: cada jogador tem no máximo um envio sendo testado. Os testes não aparecem; o jogador vê quantos passaram.
- Uma **barra de progresso** mostra quantos bugs cada um já corrigiu (um bug conta quando todos os testes que ele quebra passam). O adversário vê só o número.
- Vence a rodada quem fizer **todos os testes** passarem primeiro. Vale qualquer correção, não só a linha original.
- **10 minutos** por projeto; se ninguém terminar, o projeto é trocado com o tempo cheio.

**Style (desde Rubi):**
- Também é **melhor de 3** (bits ×1,1). A liga da partida segue a média do rating do Style, mas **nunca abaixo de Rubi**.
- Cada rodada mostra uma **tela de referência** (imagem). Os dois escrevem um documento HTML com o CSS dentro de `<style>`, com uma prévia ao vivo ao lado. Script e recursos externos (imagens, fontes) não funcionam.
- Tempo pela liga: **Rubi 12, Ametista 15, Diamante 20, Cristal 25 minutos**.
- **Entregar** pede confirmação ("deseja mesmo entregar assim?") e vale uma vez por rodada. Depois de entregar, o jogador **assiste a tela do adversário** até a avaliação.
- A avaliação renderiza cada envio num navegador isolado, sem internet, no tamanho da referência, e dá uma **nota de 0 a 100** de semelhança.
- **Os dois entregaram:** vence a maior nota; empate vai para quem entregou primeiro. **Só um entregou** até o fim do tempo: vence se tirar **pelo menos 50**; abaixo disso, a tela é trocada. **Ninguém entregou:** a tela é trocada com o tempo cheio.

### 3.8 Ligas semanais

A liga é o placar da semana. A semana vai de **domingo 0h a domingo 0h** (horário de São Paulo), e cada partida ranqueada conta para ela.

**Bits:**
- Vitória **100**, +**25** na vitória por 2 a 0; derrota **0**, +**10** na derrota com uma rodada vencida.
- Multiplicador do modo: Fit ×1,0, Fix ×1,2, Style ×1,1 (o Style pode dar meio bit).
- Só as **20 primeiras** partidas da semana somam bits. As outras contam só para o mínimo de 5.
- Nas ligas do topo (Ametista, Diamante e Cristal) não há bits: o ranking é pelo **rating geral**.
- Quem desiste na 1ª rodada não tem a partida contada: nem bits, nem o mínimo.

**Grupo:**
- Na **5ª partida** da semana, o jogador entra num grupo de até **30** jogadores da mesma divisão. Antes disso, a tela mostra o progresso ("faltam 3 partidas").
- Ordem do ranking: mais bits; empate pelo maior rating geral; depois quem entrou primeiro no grupo. No topo: rating geral, depois entrada.
- **Cristal:** um ranking global único. As **100 primeiras** vagas ficam no Cristal; quem passa da 100ª volta para Diamante 1.

**Virada da semana (domingo 0h):**

| Liga | Sobem | Descem |
|---|---|---|
| Madeira | 1º ao 10º | ninguém (proteção do iniciante) |
| Pedra | 1º ao 8º | 28º ao 30º |
| Safira | 1º ao 6º | 26º ao 30º |
| Rubi | 1º ao 4º | 26º ao 30º |
| Ametista | 1º ao 3º | 26º ao 30º |
| Diamante | 1º e 2º | 26º ao 30º |

- Num grupo com menos de 30, as zonas encolhem na mesma proporção (por exemplo, 9 jogadores em Safira: sobem 2, descem 2).
- Sobe ou desce **uma divisão**. Da divisão 1 vai para a divisão mais baixa da liga seguinte (Madeira 1 → Pedra 4); da mais baixa, para a divisão 1 da anterior.
- Quem jogou **menos de 5** partidas fica **fora do ranking** e permanece na mesma divisão.
- Os bits voltam a **zero** na semana nova.

**O que cada liga libera:** Fit desde Madeira; Fix a partir de Safira; Style a partir de Rubi; torneios a partir de Safira. (Os torneios aparecem bloqueados até a fase 6.)

### 3.9 Mundo, Taberna e pets

- A barra lateral tem **Home (Masmorra), Arena, Mapa e Ajustes**. Academia, Taberna, Oficina e Veterinário abrem pelas **portas do mapa**; as Ligas, pelo link da Arena.
- No **mapa** (`/mundo`), o jogador anda com as setas ou WASD, com colisão nas paredes e o pet seguindo atrás. Entrar numa porta abre a tela da construção; Biblioteca e Casa avisam "em breve". Voltar ao mapa põe o jogador onde ele estava.
- A **Taberna** é a única área multiplayer: quem está lá vê os outros jogadores andando, com o nome, as roupas equipadas e o pet. O mural da Taberna abre o chat, as guildas e os amigos.
- **Pets:** 15 no catálogo, comprados na Oficina. Fome e felicidade vão de 0 a 100, começam em 100 e caem **2 por hora**. No Veterinário: **Alimentar** dá +40 de fome por **5 de ouro**; **Brincar** dá +30 de felicidade, grátis, **uma vez por hora**. Abaixo de 30, o pet fica triste (no mapa, aparece mais escuro). Ele nunca morre e não muda nada nos duelos.
- A aba **Avatar** da Oficina mostra o avatar com as peças equipadas e o pet.

### 3.10 Loja e inventário

- O catálogo da Oficina tem armas, elmos, armaduras, roupas, capas, botas e pets.
- **Comum, Incomum e Rara** custam **ouro**; **Épica, Lendária e Mítica** custam **joias**.
- A compra confere o saldo, debita no livro-razão e entrega o item numa só transação. Sem saldo, nada acontece. Duas compras ao mesmo tempo nunca gastam o mesmo saldo, e o mesmo item não é comprado duas vezes.
- **Equipamento:** um item por slot (arma, cabeça, tronco, costas, pés e pet). Equipar troca o que estava no slot; o slot também pode ficar vazio. Armaduras e roupas dividem o tronco.
- A arte dos itens no avatar chega na fase 5.

### 3.11 Regras de cálculo

Estas regras estão no Domain, cobertas por testes:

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
- Duelo casual e torneios.
- Baús da Arena.
- Histórico de partidas na tela (a API já tem `GET /matches/history`).
- Biblioteca, Casa, guildas e compra de joias com Mercado Pago.
- Na Arena, baús e barra de elo ainda usam dados de exemplo; Academia e Taberna também. Na Oficina, as abas Avatar e Perfil.
