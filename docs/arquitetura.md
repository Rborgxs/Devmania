# DevMania: Arquitetura do Sistema

> Transcrição do documento "DevMania: Arquitetura do Sistema" (Celle, 16/12/2026). Correções de digitação estão marcadas com **[corrigido]**. As decisões tomadas depois do documento ficam no [Apêndice A](#apêndice-a-decisões-de-implementação) e prevalecem sobre o texto original quando houver conflito.

## 1. Visão geral

O DevMania é um RPG em pixel art para programadores estudarem, praticarem com problemas reais (features e análise de erros) e competirem sozinhos ou em grupo. A arquitetura proposta é:

- um **front-end Angular** (o projeto atual);
- uma **API em ASP.NET Core (C#)** com banco relacional;
- um **servidor de tempo real com SignalR** para os duelos;
- um **serviço isolado de execução de código** (sandbox).

### 1.1 Alinhamento com o desafio acadêmico

O desafio pede que a API em ASP.NET com banco de dados seja implantada em produção, versionada no GitHub, testada e documentada. Cada exigência tem um lugar nesta arquitetura:

| Exigência do desafio | Onde é atendida |
|---|---|
| Ambientes de desenvolvimento, homologação e produção | Seção 15: `appsettings.{Ambiente}.json`, variáveis de ambiente e containers separados por ambiente |
| Banco em produção com consistência, integridade e disponibilidade | Seção 11: chaves estrangeiras, restrições, transações e livro-razão de moedas |
| Deploy em nuvem com serviços e variáveis de ambiente | Seção 15 |
| Git e GitHub para controle de versões | Seções 15 e 16: repositório, branches e GitHub Actions |
| Testes, validação e monitoramento | Seção 15: testes automatizados, Swagger, Postman, health checks e logs |
| Documentação técnica e funcional | Seção 15: README técnico e documento funcional (as regras de negócio vêm das seções 2 a 7) |
| POO em C#, banco relacional, APIs, Scrum | Seções 8, 11, 12 e 17 |

### 1.2 Glossário do jogo

| Termo | Significado |
|---|---|
| **Ouro** | Moeda comum, ganha jogando. Compra treinos e quase tudo no jogo |
| **Joias (token)** | Moeda premium, difícil de ganhar e comprável via Mercado Pago. Compra skins raras e os pets e decorações mais raros |
| **Bits** | Pontos semanais de liga nas ligas da base e do meio. Não são moeda e zeram toda semana |
| **Multiplicador** | Fator de bits de cada modo: Fit 1.0, Fix 1.2, Style 1.1 |
| **Rating** | Pontuação de habilidade calculada pela fórmula de Elo, separada por modo e geral |
| **Elo / liga** | A patente do jogador: Madeira, Pedra, Safira, Rubi, Ametista, Diamante e Cristal |
| **Divisão** | O degrau dentro da liga (o número mais alto é o mais baixo; 1 é o topo da liga) |
| **Modo** | Tipo de duelo: Fit, Fix ou Style |
| **Quest** | Desafio da Prática (diário ou semanal) |
| **Mestre** | O guia do jogo, que funciona por regras e estatísticas, sem IA |
| **MD3** | Melhor de 3 rodadas |

## 2. Módulos do jogo

O menu principal tem cinco opções: **Home, Arena, Mapa, Guilda e Ajustes**.

| Opção | O que abre |
|---|---|
| Home | Tela inicial, com o painel das quests diárias e do desafio semanal da Prática, que ficam marcados quando resolvidos |
| Arena | Duelos ranqueados, colocação, ligas e torneios |
| Mapa | Mundo em pixel art 2,5D, onde o personagem anda e entra nas construções |
| Guilda | Chat do clã, duelos entre membros e eventos do mundo |
| Ajustes | Configurações gerais e de conta |

### 2.1 Mapa e construções

O mapa é **individual**: cada jogador anda sozinho pelo mundo. A exceção é a **Taberna**, onde os jogadores se veem e conversam.

| Construção | O que o jogador faz |
|---|---|
| **Biblioteca** | Acessa a documentação das linguagens, aulas com links da Alura e outros vídeos gratuitos, roadmaps de stack e certificações disponíveis |
| **Casa** | Decora a casa, troca de skin, personaliza o perfil e convida amigos para visitar |
| **Veterinário** | Compra e cuida do pet |
| **Shopping** | Compra skins (roupas e acessórios) |
| **Academia** | Compra treinos por assunto, escolhe o nível de dificuldade e vê gráficos de desempenho |
| **Taberna** | Única área multiplayer do mapa: salas separadas por tema, com chat entre os jogadores |

### 2.2 Guilda

- Chat do clã.
- Desafio do clã.
- **Duelos entre os próprios membros** da guilda. Eles **não contam rating**.
- **Eventos do mundo**: o mundo do DevMania é fictício, e seus inimigos são **controlados pelo jogo** (regras e roteiros do servidor, sem IA generativa). Os membros da guilda enfrentam esses eventos juntos.

### 2.3 Ajustes

Configurações gerais e de conta: dados pessoais, segurança, aparência, notificações e privacidade. O projeto Angular atual já tem esses painéis com dados de exemplo.

## 3. Prática

Na Prática o jogador enfrenta **quests diárias** em três dificuldades (fácil, médio e difícil) e um **desafio semanal** com um nível próprio para cada dia, do domingo (nível 1) ao sábado (nível 7). A linguagem pode ser trocada entre as que o sandbox oferece (seção 10.3); nos duelos ela é fixa em JavaScript.

### 3.1 Layout da tela

| Região | Conteúdo |
|---|---|
| Esquerda | Descrição do problema e pasta de arquivos |
| Centro | Console (editor) para escrever o código |
| Abaixo do editor | Terminal com o output e o CMD |
| Botões inferiores | Rodar, Verificar e Debug |
| Barra superior | Tela cheia, cronômetro e troca de linguagem |
| Direita | Painel de apoio (mestre, comunidade); some depois que a quest é concluída |

### 3.2 Regras durante a quest

- O **mestre** dá apenas **dicas pré-definidas**, no máximo **3** por quest, e **cada dica custa ouro**.
- O **CMD** aceita só uma lista de **comandos válidos pré-definidos** no sistema; qualquer outro é recusado.
- **Rodar** executa o código com os exemplos; **Verificar** roda os testes; **Debug** mostra os **logs** (`console.log`) e o valor retornado em cada teste público.

### 3.3 Depois da entrega

1. O código é testado e entregue.
2. Aparece o **pop-up de recompensas**.
3. O jogador vê a **discussão da comunidade** sobre a quest, com filtros.
4. Um **chat com o mestre** permite perguntar sobre o próprio código (perguntas e respostas pré-definidas, seção 7.4). Cada resposta pode indicar materiais e sessões de treino.
5. Se resolveu **rápido**, há **50% de chance** de o mestre recomendar uma **sessão de treino gratuita** ("pela conta do mestre"). O limite de "rápido" cresce com a dificuldade. Proposta: fácil até 5 minutos, médio até 10 e difícil até 15.
6. O painel da direita deixa de aparecer, e a quest fica marcada como **resolvida na Home**.

### 3.4 Desafio semanal

Cada dia da semana tem **um desafio próprio, com um nível de dificuldade específico daquele dia**:

| Dia | Nível |
|---|---|
| Domingo | 1 (mais fácil) |
| Segunda | 2 |
| Terça | 3 |
| Quarta | 4 |
| Quinta | 5 |
| Sexta | 6 |
| Sábado | 7 (mais difícil) |

O banco de quests guarda os desafios semanais já classificados por dia (seção 11.3).

## 4. Duelos

Os duelos são a parte multiplayer: dois jogadores resolvem problemas ao mesmo tempo, **sempre em JavaScript**. Há três modos ranqueados (Fit, Fix e Style), cada um com seu **multiplicador de bits**, e o Torneio, que é sazonal e não conta para o rating. O cenário de fundo da batalha muda conforme a liga.

**Animações de combate**: cada rodada abre com uma **animação de embate** entre os dois personagens e fecha com a animação de **vitória ou derrota da rodada**, no estilo das batalhas de Pokémon (seção 13.6).

### 4.1 Fit (multiplicador 1.0)

Cada jogador escreve uma **função que retorna o resultado pedido**. A partida é uma **MD3**: quem vencer 2 rodadas leva o duelo.

1. A rodada abre com a animação de embate, e os dois recebem o mesmo problema, com **10 minutos**.
2. Ao clicar em testar, o jogador entra numa **fila de validação**. Enquanto um está sendo testado, o outro aguarda.
3. Se o código do primeiro da fila **passa**, ele vence a rodada. Se **falha**, a vez passa para quem estava na fila.
4. A animação de vitória e derrota fecha a rodada, e **os dois seguem para a próxima**.
5. Se ninguém passar em 10 minutos, o problema é **trocado por outro da mesma dificuldade**.
6. A **última rodada é sempre a de dificuldade mais alta**.

**Banco de problemas de duelo**: separado dos problemas de treino e de quest (seção 11.3). Cada problema é classificado por **liga e dificuldade**; quanto maior a liga do jogador, mais difíceis os problemas. O sistema permite **adicionar problemas** por dentro da plataforma.

### 4.2 Fix (multiplicador 1.2)

Os jogadores recebem um **projeto com pastas e arquivos** em que **linhas de um código pronto foram removidas** (os bugs). Quem corrigir tudo primeiro vence. Uma **barra de progresso** mostra quantos bugs cada um já resolveu. O tempo é de **10 minutos**; se ninguém terminar, o projeto é **trocado por outro**.

**Banco de projetos**: cada projeto aceita várias dificuldades. Quanto mais difícil, **mais pastas e arquivos** e **mais linhas removidas**. As linhas removidas são sorteadas.

### 4.3 Style (multiplicador 1.1)

Os dois recebem a **mesma imagem de referência** de uma interface e devem replicá-la em **HTML/CSS** dentro do tempo. **Os dois precisam terminar**; vence quem ficar **mais parecido**.

| Liga | Tempo (proposta) |
|---|---|
| Rubi | 12 minutos |
| Ametista | 15 minutos |
| Diamante | 20 minutos |
| Cristal | 25 minutos |

- Ao enviar, aparece uma **confirmação** ("deseja mesmo entregar assim?").
- Depois de enviar, o jogador pode **espectar** o adversário.
- Se ninguém terminar no tempo, a tela é **trocada por outra**.
- Quanto maior a liga, mais complexa a interface.

### 4.4 Torneio

- Modos **sazonais**, ligados ao **evento destaque**: chaveamentos especiais, melhor de 5, modificações de estilo e temas específicos.
- **Não soma rating nem bits.**
- Dá muita recompensa em **ouro e joias**.
- **Liberado a partir da liga Safira.**

### 4.5 Regras gerais de todos os duelos

| Regra | Detalhe |
|---|---|
| Desistir | Sai da partida. Na primeira rodada não perde rating; a partir da segunda, conta como derrota |
| Pular | Só depois de 30 segundos na rodada e até 2 vezes por partida. O adversário precisa aceitar, e o problema é trocado por outro da mesma dificuldade |
| Tempo | Fit e Fix: 10 minutos por problema. Style: conforme a liga. Se ninguém terminar, o problema é trocado e o cronômetro recomeça com o tempo cheio |
| Queda de conexão | O jogador tem 30 segundos para voltar, e o adversário continua jogando. Se não voltar, conta como desistência |
| Copiar e colar | Bloqueado no editor e no terminal |
| Última rodada | Sempre na dificuldade mais alta |
| Chat | Com emojis, durante o duelo |
| Denúncia | Botão para denunciar o adversário |
| Anti-repetição | São guardados os 3 últimos desafios de cada usuário; nenhum deles é sorteado de novo |
| Fim de partida | Pop-up de recompensas, para vitória ou derrota |

## 5. Sistema competitivo

O jogador tem **dois placares**: o **rating** (habilidade, pela fórmula de Elo, sempre calculado) e os **bits** (pontos semanais que definem quem sobe nas ligas da base e do meio). Do topo em diante, só o rating conta.

### 5.1 Ligas

| Liga | Divisões | Faixa | Como sobe | Modos liberados | Rating visível |
|---|---|---|---|---|---|
| Madeira | 4 a 1 | Base | Bits | Fit | Não |
| Pedra | 4 a 1 | Base | Bits | Fit | Não |
| Safira | 4 a 1 | Meio | Bits | Fit e Fix | Sim |
| Rubi | 4 a 1 | Meio | Bits | Fit, Fix e Style | Sim |
| Ametista | 3 a 1 | Topo | Rating | Fit, Fix e Style | Sim |
| Diamante | 3 a 1 | Topo | Rating | Fit, Fix e Style | Sim |
| Cristal | Top 100 global | Topo | Rating | Fit, Fix e Style | Sim |

Os torneios são liberados a partir de Safira.

### 5.2 Colocação inicial

O jogador novo começa **sem liga e com rating 500 em cada modo** e enfrenta **3 desafios** (um fácil, um médio e um difícil), com problemas pré-determinados, guiado pelo mestre, que ensina passo a passo como duelar. A colocação **define só a divisão inicial**; o rating continua em 500.

| Desafio | Pontos |
|---|---|
| Fácil | 25 |
| Médio | 50 |
| Difícil | 100 |

**Cálculo até Pedra 3.** Os três desafios somam no máximo 175 pontos, e cada combinação de acertos dá um total diferente, de 0 a 175 em passos de 25. A divisão inicial vai de Madeira 4 até **Pedra 3, o teto da colocação**:

| Desafios resolvidos | Pontos | Divisão inicial |
|---|---|---|
| Nenhum | 0 | Madeira 4 |
| Fácil | 25 | Madeira 3 |
| Médio | 50 | Madeira 2 |
| Fácil e médio | 75 | Madeira 1 |
| Difícil | 100 | Pedra 4 |
| Fácil e difícil | 125 | Pedra 4 |
| Médio e difícil | 150 | Pedra 3 |
| Os três | 175 | Pedra 3 |

Chegar a Pedra 3 exige resolver pelo menos o médio e o difícil (150 de 175 pontos, cerca de 86%). Resolver só o difícil já garante Pedra 4. A regra em faixas, como fica no código:

```csharp
public static (League Liga, int Divisao) DivisaoInicial(int pontos) => pontos switch
{
    >= 150 => (League.Pedra, 3),
    >= 100 => (League.Pedra, 4),
    >= 75  => (League.Madeira, 1),
    >= 50  => (League.Madeira, 2),
    >= 25  => (League.Madeira, 3),
    _      => (League.Madeira, 4)
};
```

### 5.3 Rating

O rating é separado **por modo** (Fit, Fix e Style), começando em **500** em cada um. O **rating geral** é a média dos três, **incluindo os modos ainda bloqueados**, que ficam em 500 até serem liberados. A cada partida, ele é calculado em três partes.

**Parte A, a chance esperada** (a balança de probabilidade de vitória):

$$\text{Chance} = \frac{1}{1 + 10^{(\text{RatingOponente} - \text{SeuRating})/400}}$$

**Parte B, o passo K** (o máximo de pontos que a partida pode mover), escolhido no servidor nesta ordem:

| Condição (verificada nesta ordem) | K | Situação | Movimento típico |
|---|---|---|---|
| `partidas_jogadas <= 3` | 100 | Colocação: o sistema ainda não sabe nada do jogador | cerca de 50 pontos |
| `partidas_jogadas <= 15` | 40 | Calibragem: ajuste fino | cerca de 20 pontos |
| `dias_sem_jogar >= 14` | 32, por 5 partidas | Retorno de inatividade (inspirado no Chess.com) | cerca de 16 pontos |
| Caso contrário | 16 | Jogador estabilizado | cerca de 8 pontos |

`partidas_jogadas` conta as **partidas ranqueadas daquele modo**. Os 3 desafios de colocação não entram nessa conta, porque não mexem no rating: as 3 primeiras partidas ranqueadas de cada modo usam K = 100.

**Parte C, a variação final**:

$$\text{Delta} = K \times (\text{Resultado} - \text{Chance})$$

O Resultado é 1 para vitória e 0 para derrota, seja o placar 2 a 0 ou 2 a 1 (a diferença entre os placares aparece só no bônus de bits), então **o vencedor ganha o Delta e o perdedor perde**: o perdedor tem Delta negativo. Quem tinha mais chance e venceu ganha pouco, e quem venceu sendo azarão ganha muito. Isso desestimula o farm de jogadores fracos e mantém a média de todos estável em torno de 500, de modo que o rating mede habilidade e não volume de partidas. Nas ligas da base o rating fica oculto e os bits nunca diminuem, então o iniciante não sente a perda.

Exemplos com K = 16 para os dois jogadores:

| Partida | Chance de A | Se A vence | Se B vence |
|---|---|---|---|
| A (500) contra B (500) | 50% | A +8, B −8 | B +8, A −8 |
| A (400) contra B (600) | cerca de 24% | A +12, B −12 | B +4, A −4 |

Cada jogador usa o próprio K. Se um estiver em calibragem (K = 40) e o outro estabilizado (K = 16), o que um ganha deixa de ser igual ao que o outro perde.

### 5.4 Bits e ranking semanal

| Regra | Valor |
|---|---|
| Vitória | 100 bits |
| Bônus de vitória por 2 a 0 | +25 bits |
| Derrota | 0 bits |
| Bônus de derrota tendo vencido uma rodada | +10 bits |
| Multiplicador do modo | Fit ×1.0, Fix ×1.2, Style ×1.1, aplicado ao total da partida |
| Partidas que contam por semana | As 20 primeiras |
| Mínimo para competir na semana | 5 duelos. Quem fizer menos fica fora do ranking da semana e permanece na divisão |
| Zeragem | Fim de cada semana |

Os bits de todos os modos se somam **num só placar**, cada partida já multiplicada pelo multiplicador do seu modo. Exemplos: uma vitória por 2 a 0 no Fit vale (100 + 25) × 1,0 = 125 bits; uma vitória no Fix vale 100 × 1,2 = 120 bits.

Os bits formam o **ranking semanal** de cada grupo de **30 jogadores** da mesma divisão. No fim da semana, a posição no ranking decide o destino de cada um, e **ninguém perde bits**: a derrota só deixa de somar.

| Faixa do ranking | O que acontece |
|---|---|
| Zona de promoção (os primeiros) | Sobe uma divisão (Madeira 3 para Madeira 2; Madeira 1 para Pedra 4) |
| Zona intermediária | Permanece na divisão |
| Zona de rebaixamento (os últimos) | Desce uma divisão |

Quanto mais alta a liga, **menor a zona de promoção**. Proposta inicial, a ajustar com dados reais:

| Liga | Ranking semanal ordenado por | Zona de promoção | Zona de rebaixamento |
|---|---|---|---|
| Madeira | Bits | 1º ao 10º | Nenhuma (proteção do iniciante) |
| Pedra | Bits | 1º ao 8º | 28º ao 30º |
| Safira | Bits | 1º ao 6º | 26º ao 30º |
| Rubi | Bits | 1º ao 4º | 26º ao 30º |
| Ametista | Rating geral | 1º ao 3º | 26º ao 30º |
| Diamante | Rating geral | 1º e 2º | 26º ao 30º |
| Cristal | Rating geral, num ranking global único | Não há: é o topo | Quem fica fora das 100 vagas volta para Diamante 1 |

No topo não há bits: o grupo de 30 é ordenado pelo **rating geral** no fim da semana, e a vaga de promoção vai encolhendo até o Cristal. Quem sobe de Rubi 1 entra em Ametista, e quem sobe de Diamante 1 entra no Cristal, um ranking global de 100 vagas.

### 5.5 Matchmaking

O pareamento usa o **rating do modo escolhido**, não a liga. A busca começa estreita e vai abrindo:

1. ±50 pontos de rating.
2. Não encontrou: ±100.
3. Não encontrou: ±200.
4. Não encontrou: ±250, e assim por diante.

Cada faixa espera **1 minuto** antes de abrir para a próxima. **Não entra bot** no ranqueado: a busca continua até achar um oponente humano.

## 6. Economia

O jogo tem **duas moedas**: o **ouro**, comum, e as **joias**, o token premium. Os **bits** são pontuação de liga e não compram nada. Toda movimentação de ouro e joias é registrada no servidor num **livro-razão**, nunca alterada direto no front.

| | Ouro | Joias (token) | Bits |
|---|---|---|---|
| Natureza | Moeda comum | Moeda premium | Pontos de liga |
| Como se ganha | Quests, duelos, torneios, conquistas | Raramente jogando (torneios, conquistas); principalmente comprando via Mercado Pago | Duelos ranqueados da base e do meio, com o multiplicador do modo |
| Para que serve | Treinos na Academia e quase tudo no jogo | Skins raras e os pets e decorações mais raros | Ranking semanal da liga |
| Zera? | Não | Não | Toda semana |
| Promoções | Não | Sim, pacotes com desconto por período | Não |

### 6.1 Onde cada moeda aparece no sistema

| Ação | Ouro | Joias |
|---|---|---|
| Recompensa de quest e duelo | Ganha | — |
| Recompensa de torneio | Ganha (muito) | Ganha |
| Comprar treino na Academia | Gasta | — |
| Dica da Prática (até 3 por quest) | Gasta | — |
| Skin comum no Shopping | Gasta | — |
| Skin rara | — | Gasta |
| Pet ou decoração comum | Gasta | — |
| Pet ou decoração mais rara | — | Gasta |
| Treino "pela conta do mestre" | Grátis | — |

**Valores de ouro (baixos de propósito para a economia não inflar):**

| Ação | Ouro |
|---|---|
| Quest fácil | 10 |
| Quest média | 20 |
| Quest difícil | 40 |
| Desafio semanal | Nível do dia × 10 (10 no domingo, 70 no sábado) |
| Vitória em duelo ranqueado | 30 |
| Derrota em duelo ranqueado | 10 |
| Treino na Academia (custo por questão) | 12 fácil, 20 médio, 35 difícil (valores que o protótipo atual já usa) |

### 6.2 Regras de integridade

- Joias **nunca compram vantagem competitiva** (rating, bits ou dica dentro de duelo ranqueado).
- Cada lançamento no livro-razão guarda usuário, moeda, valor (positivo ou negativo), motivo, referência (partida, compra, pagamento) e data. O saldo é a soma dos lançamentos.
- Gastos rodam numa **transação** do banco: confere saldo, debita e entrega o item juntos, ou nada acontece.

## 7. O Mestre

O mestre é o guia do jogo: ensina a duelar na colocação, dá dicas, recomenda treinos e comenta o desempenho. Ele funciona **sem IA**, por **regras fixas e estatísticas**, recalculadas por jobs agendados no **Quartz.NET**.

### 7.1 O que o mestre faz

| Situação | Comportamento |
|---|---|
| Colocação (3 desafios) | Tutorial passo a passo de como duelar |
| Quest da Prática | Até 3 dicas pré-definidas por quest, pagas |
| Quest resolvida rápido | 50% de chance de recomendar um treino gratuito |
| Depois da entrega | Chat com perguntas e respostas pré-definidas sobre o código (seção 7.4) |
| Fora das partidas | Indica treinos, materiais da Biblioteca e o que o jogador precisa reforçar |
| Duelo ranqueado | Não ajuda (justiça) |

### 7.2 Estatísticas que alimentam o mestre

A cada tentativa, o servidor registra:

- Assunto e dificuldade do problema.
- Resultado (passou ou não) e quais testes falharam.
- Tempo gasto e número de tentativas.
- Dicas usadas.
- Tipo de erro: sintaxe, exceção em execução, tempo esgotado ou resposta errada.

A partir disso, calcula por assunto: taxa de acerto recente, tempo médio, dias desde a última prática e o erro mais frequente.

### 7.3 Motor de regras e jobs do Quartz.NET

Um **motor de regras** no backend compara as estatísticas com condições e escolhe uma mensagem pronta, escrita na voz do mestre.

| Condição | Mensagem (modelo) |
|---|---|
| Acerto abaixo de 60% em um assunto | Sugere a aula da Biblioteca e um treino daquele assunto |
| 3 dias ou mais sem praticar um assunto | Lembra de revisar |
| Muitos erros de tempo esgotado | Fala sobre complexidade e laços |
| Resolveu rápido | Sorteio de 50% para o treino gratuito |

Os números das regras são exemplos e podem ser ajustados. O Quartz.NET agenda o trabalho pesado fora da requisição do jogador:

| Job | Quando roda | O que faz |
|---|---|---|
| `MentorStatsJob` | A cada hora | Recalcula `PlayerTopicStats` a partir das tentativas novas |
| `MentorAdviceJob` | Uma vez por dia, de madrugada | Aplica as regras e grava as recomendações do dia de cada jogador |
| `InactivityReminderJob` | Uma vez por dia | Gera os lembretes de assuntos sem prática |

A tela só lê as recomendações já prontas, então abrir o mestre é instantâneo. O sorteio do treino gratuito acontece na hora da entrega, sem job.

### 7.4 Chat com o mestre (sem IA)

O jogador escolhe entre **perguntas prontas**, como "por que meu código falhou?", "como melhorar o tempo?" e "o que estudar agora?". A resposta é montada a partir do resultado dos testes (tipo de erro, testes que falharam) e das regras da seção 7.3, e pode indicar um material da Biblioteca e uma sessão de treino. IA generativa fica fora do escopo por enquanto.

## 8. Arquitetura técnica

A recomendação é um **monólito modular** em ASP.NET Core: uma única API (mais fácil de implantar e documentar para o desafio), organizada em camadas, com **dois serviços separados** só onde há motivo de segurança ou peso: o **sandbox de código** e o **avaliador visual do Style**.

### 8.1 Stack

| Parte | Tecnologia | Por quê |
|---|---|---|
| Front-end | Angular (projeto atual) | Já existe; signals e rotas prontas |
| Mapa do mundo | Phaser 3 com mapas isométricos feitos no Tiled | Motor 2D maduro; dá o visual 2,5D |
| Animações | GSAP nas telas Angular (embate, vitória e derrota, pop-ups) e animações de sprite do Phaser | O GSAP é gratuito, inclusive para uso comercial |
| Editor de código | Monaco Editor (o editor do VS Code) | Realce e autocompletar; permite bloquear colar |
| Terminal | xterm.js, com comandos validados por lista | Visual de terminal real |
| API | ASP.NET Core Web API em C# (.NET 10) | Exigência do desafio |
| Banco | MySQL 8 | Definido pelo projeto |
| Acesso a dados | EF Core 10 com `MySql.EntityFrameworkCore`, o provedor oficial da Oracle | Suporta EF Core 8, 9 e 10, então tudo fica na versão 10 do .NET |
| Autenticação | ASP.NET Core Identity com JWT; login Google e GitHub | Padrão do ecossistema .NET |
| Tempo real | SignalR (WebSockets) | Duelos, fila, chat, Taberna (seção 9) |
| Tarefas agendadas | Quartz.NET, com os jobs salvos no MySQL | Reset semanal, mestre, promoções, geração de conteúdo |
| Sandbox | Piston auto-hospedado (seção 10.3) | Executar código sem risco |
| Avaliação do Style | Playwright para .NET (navegador headless) | Renderizar o HTML/CSS e comparar com a referência |
| Pagamento | SDK do Mercado Pago para .NET | Checkout e webhooks (seção 14) |
| Logs e monitoramento | Serilog e health checks | Exigência de monitoramento |
| Testes | xUnit e testes de integração com WebApplicationFactory | Exigência de testes |
| Documentação da API | Swagger e coleção Postman | Exigência do desafio |

### 8.2 Camadas do backend

| Camada | Responsabilidade | Exemplos |
|---|---|---|
| **Domain** | Entidades e regras puras, sem banco nem HTTP | `Player`, `Match`, `League`, `EloCalculator`, `BitsCalculator`, `LeagueRules` |
| **Application** | Casos de uso que orquestram as regras | `FinishMatch`, `PurchaseItem`, `CreatePaymentPreference`, `GetMentorAdvice` |
| **Infrastructure** | Detalhes técnicos | `DbContext`, repositórios, cliente do sandbox, Mercado Pago, Playwright |
| **Api** | Entrada HTTP e tempo real | Controllers, Hubs do SignalR, autenticação, Swagger |
| **Workers** | Processos em segundo plano | Reset semanal, matchmaking, fila de execução |

A regra é que o Domain não depende de ninguém, e a Api só fala com a Application. Isso deixa as regras do jogo (rating, bits, ligas) testáveis sem banco nem servidor.

### 8.3 Visão geral dos componentes

```mermaid
flowchart TB
    nav["Navegador<br/>Angular, Phaser e Monaco<br/>Clientes REST e SignalR"]
    subgraph api["API ASP.NET Core (C#), um único deploy"]
        rest["Controllers REST<br/>Swagger e JWT"]
        hubs["Hubs SignalR<br/>Duelos, fila, chat"]
        rules["Regras do jogo<br/>Rating, bits, ligas"]
        workers["Workers<br/>Reset e matchmaking"]
    end
    db[("MySQL 8<br/>EF Core e migrations<br/>Partidas e livro-razão")]
    sandbox["Sandbox (VM Linux)<br/>Piston para o código<br/>Playwright para o Style"]
    mp["Mercado Pago<br/>Checkout Pro e Pix<br/>Confirmação por webhook"]
    nav -- "HTTPS (REST) e WebSocket" --> api
    api -- "EF Core" --> db
    api -- "HTTP interno" --> sandbox
    api <-- "API e webhook" --> mp
```

O jogador só fala com a API; ela guarda os dados no MySQL **[corrigido: o original dizia "SQL Server"]**, manda o código ao sandbox e cria os pagamentos no Mercado Pago. A única ida direta do navegador ao Mercado Pago é o redirecionamento do checkout.

## 9. Tempo real e servidor de PvP

O servidor de PvP deve ser o **SignalR**, dentro da própria API. O **gRPC não se aplica à comunicação com o navegador**; ele só faria sentido, opcionalmente, entre a API e o sandbox.

### 9.1 SignalR ou gRPC?

| Critério | SignalR | gRPC |
|---|---|---|
| Fala direto com o navegador | Sim, via WebSockets | Não: precisa de gRPC-Web, um proxy, e o navegador não faz streaming nos dois sentidos |
| Eventos em tempo real para o front (oponente testou, rodada acabou) | Feito para isso | Limitado no navegador |
| Integração com ASP.NET Core | Nativa, com cliente oficial para Angular (`@microsoft/signalr`) | Nativa no servidor |
| Testável no Swagger e no Postman (desafio) | Os endpoints REST continuam testáveis | Não aparece no Swagger |
| Bom uso | Front ↔ servidor | Serviço ↔ serviço, como API ↔ sandbox |

**Recomendação**: SignalR para tudo que envolve o jogador. Para a API falar com o sandbox, comece com **HTTP simples** (o Piston já expõe uma API REST). Só considere gRPC se o sandbox virar um serviço próprio em C# com alto volume.

### 9.2 Como o duelo funciona no servidor

O servidor é a **autoridade**: o código é digitado no navegador, mas o cronômetro, a fila de validação, o resultado e os pontos são decididos só no servidor. Assim ninguém trapaceia alterando o front.

1. O jogador entra na fila do modo escolhido (`MatchmakingHub`).
2. O worker de matchmaking procura um oponente pela janela de rating (seção 5.5) e cria a partida.
3. Os dois entram no grupo da partida (`DuelHub`), e o servidor envia o problema e inicia o cronômetro.
4. **Fit**: cada envio entra numa fila única da partida; um envio é validado por vez, e o primeiro que passa vence a rodada.
5. **Fix**: cada envio é validado e o servidor transmite ao adversário só o número de bugs resolvidos (a barra de progresso).
6. **Style**: cada um envia quando terminar; depois do envio, recebe a tela do adversário para espectar; com os dois envios (ou o tempo esgotado), o avaliador visual dá a nota.
7. Ao fim, o servidor calcula rating e bits numa transação e envia o pop-up de recompensas.

### 9.3 Hubs e mensagens

| Hub | O cliente chama | O servidor envia |
|---|---|---|
| `MatchmakingHub` | `EnterQueue(modo)`, `LeaveQueue()` | `MatchFound(partidaId)`, `QueueStatus` |
| `DuelHub` | `JoinMatch`, `Submit(código)`, `RequestSkip`, `Forfeit`, `SendChat(texto ou emoji)`, `Report(motivo)` | `RoundStarted`, `ValidationQueued`, `ValidationResult`, `RoundWon`, `OpponentProgress`, `OpponentSubmitted`, `SpectateSnapshot`, `MatchEnded` |
| `ChatHub` | `JoinRoom`, `SendMessage` | `MessageReceived` (salas da Taberna e chat da guilda) |
| `WorldHub` (só dentro da Taberna) | `Move(x, y)` | `PlayerMoved`, `PlayerJoined`, `PlayerLeft` |

### 9.4 Cuidados

- **Bloquear colar** no editor e no terminal é feito no front e não é garantia de segurança; o servidor pode, no máximo, registrar eventos suspeitos (um bloco grande de texto inserido de uma vez).
- **Bots da colocação.** O bot é uma classe no servidor (`PlacementBot`) que implementa a mesma interface de jogador usada pelos humanos (`IDuelParticipant`), com tempo de resolução roteirizado para cada um dos 3 desafios. A partida não sabe se o adversário é humano, então o front não precisa de código especial. No ranqueado não entra bot.
- **Escalar para várias instâncias.** Agora, com uma instância, o estado das partidas fica num `MatchRegistry` em memória, e cada evento importante (rodada vencida, fim da partida) é gravado no MySQL, para recuperar o placar se a API reiniciar. Quando precisar de mais de uma instância: Redis como backplane do SignalR (pacote `Microsoft.AspNetCore.SignalR.StackExchangeRedis`), o estado das partidas no Redis e sessões fixas (sticky sessions) no balanceador.
- **Queda e reconexão em 30 segundos.** No front, o `withAutomaticReconnect()` do cliente `@microsoft/signalr` tenta reconectar sozinho. No servidor, o jogador é identificado pelo **UserId do JWT**, não pelo ConnectionId, que muda a cada conexão. Em `OnDisconnectedAsync`, o servidor marca o jogador como ausente, avisa o adversário (que continua jogando) e inicia um temporizador de 30 segundos, cancelado se ele voltar. Ao reconectar, `JoinMatch` devolve o estado atual: problema, tempo restante, placar e o último rascunho do código, que o editor envia a cada poucos segundos. Se o prazo vencer, aplica-se a regra de desistência.
- **Cronômetro.** Todo tempo (10 minutos de rodada, 30 segundos de reconexão, 1 minuto por faixa do matchmaking) é medido no servidor, nunca no navegador.

### 9.5 Opções de servidor de tempo real

| Opção | Linguagem | Encaixe no DevMania |
|---|---|---|
| **SignalR** (recomendado) | C#, dentro da própria API | Cliente oficial para Angular, grupos por partida e reconexão automática |
| WebSocket puro do ASP.NET Core | C# | Mais controle, porém reconexão, grupos e protocolo feitos à mão |
| MagicOnion | C# (sobre gRPC) | Feito para jogos, mas no navegador exige gRPC-Web e um proxy |
| Colyseus | Node.js | Framework de salas para jogos; obrigaria um segundo backend fora do C# |
| Nakama | Servidor pronto (Go) | Servidor de jogos completo; pesado para o escopo e fora do C# |

O SignalR cobre tudo que os duelos e a Taberna precisam, sem sair do C#.

## 10. Sandbox de execução de código

O código do jogador **nunca roda na API**: vai para um sandbox isolado, que executa cada teste com a entrada combinada, compara a saída com a esperada e devolve **quais testes passaram**. Os testes ocultos ficam só no banco e no servidor.

### 10.1 Contrato entre a API e o sandbox

Pedido enviado pela API:

```json
{
  "linguagem": "javascript",
  "codigo": "function soma(a, b) { return a + b; }",
  "funcao": "soma",
  "testes": [
    { "id": 1, "entrada": [2, 3], "esperado": 5, "oculto": false },
    { "id": 2, "entrada": [-1, 1], "esperado": 0, "oculto": true }
  ],
  "limites": { "tempoMs": 2000, "memoriaMb": 128 }
}
```

Resposta devolvida à API:

```json
{
  "status": "concluido",
  "testes": [
    { "id": 1, "passou": true, "tempoMs": 4, "saida": "5" },
    { "id": 2, "passou": false, "tempoMs": 3, "erro": "resposta errada" }
  ]
}
```

Para o jogador, um teste oculto que falha aparece só como "falhou no teste 2", sem a entrada nem a resposta esperada.

### 10.2 Como o teste é executado

O sandbox envolve o código do jogador num pequeno programa de apoio (o *harness*) que, para cada teste, chama a função com a entrada, transforma o retorno em JSON e compara com o esperado (igualdade profunda: listas e objetos comparados campo a campo). Um laço infinito é cortado pelo limite de tempo; um erro de execução vira o resultado "exceção".

### 10.3 Opções de sandbox

**Sandbox escolhido: Piston, auto-hospedado na VPS.** Ele usa cgroups v2, o padrão dos Linux atuais, então roda numa VPS Ubuntu comum. **Não há Docker na máquina Windows de desenvolvimento**: no desenvolvimento, a API rodando no Visual Studio usa o Piston da VPS de homologação. As linguagens da Prática serão as que forem instaladas nele.

**Por que não o Judge0:**

| Ponto | Detalhe |
|---|---|
| Onde roda | Só em Linux. O projeto recomenda Ubuntu 22.04 com um ajuste no GRUB |
| No Windows | Não roda direto. O Docker Desktop usa o kernel do WSL 2, que trabalha com cgroups v2, e o Judge0 depende dos cgroups v1. No Windows, a saída é uma máquina virtual com Ubuntu 22.04 (Hyper-V ou VirtualBox), onde o ajuste no GRUB é possível |
| Onde não roda | Em plataformas gerenciadas como o Railway, porque precisa de acesso direto aos cgroups do sistema e de privilégios que elas não dão |
| Consequência | Precisa de uma VPS Linux própria (seção 15.3) |
| Alternativa | Piston: licença MIT e roda em Docker, mas o último envio ao repositório principal é de fevereiro de 2025 |

**Outras opções avaliadas:**

| Opção | Roda no Windows | Linguagens | Observação |
|---|---|---|---|
| **Codapi** | Não documentado; o servidor é instalado em Debian 11 ou mais novo | Uma sandbox por linguagem, adicionadas por comando | Usa Docker comum, sem a exigência de cgroups v1 do Judge0 |
| **Runner próprio com Docker** | Sim, com o Docker Desktop | As imagens que você adicionar (Node.js para os duelos) | A API cria um container descartável por execução, sem rede e com limites de memória, CPU, processos e tempo. A segurança fica por sua conta |
| isolated-vm | Sim (biblioteca do Node) | Só JavaScript | Roda o código num isolate do V8 separado, mas o limite de memória é aproximado. Serve para testes rápidos, não como única barreira |
| Piston | Provável, pelo WSL 2 (não testado) | Várias | Usa cgroups v2, o padrão dos Linux atuais (o oposto do Judge0). Licença MIT |

No runner próprio, cada execução é um comando como este, disparado pela API (o tempo máximo é controlado pela própria API, que encerra o container se passar do limite):

```bash
docker run --rm --network none --memory 128m --cpus 0.5 --pids-limit 64 --read-only -v <pasta-da-execucao>:/app:ro node:22-alpine node /app/harness.js
```

Em produção, numa VPS Linux, dá para reforçar o isolamento rodando esses containers com o gVisor.

**Codapi em detalhe:**

| Ponto | Detalhe |
|---|---|
| O que é | Um servidor que gerencia sandboxes (ambientes isolados) e expõe uma API HTTP para executar código nelas |
| Licença | Apache-2.0 |
| Como executa | Cada execução roda num container Docker novo, criado a cada requisição |
| API | `POST /v1/exec`, na porta 1313 por padrão |
| Linguagens | Cada sandbox é uma imagem Docker, adicionada com `codapi-cli sandbox add <nome>` |
| Requisitos | Debian 11 ou mais novo e Docker oficial. A documentação pede uma máquina separada, sem dados sensíveis ou credenciais |
| Windows | A documentação não cita; no desenvolvimento, a opção segura é a mesma do Judge0: uma VM Linux ou a VPS de homologação |
| Manutenção | Projeto mantido essencialmente por uma pessoa |
| Testes | Ele devolve o que o código imprime. Os testes do DevMania entram no harness da seção 10.2 |

Comparado ao Judge0, o Codapi é mais simples de instalar (só Docker, sem o ajuste no GRUB), mas tem menos linguagens prontas e uma comunidade menor.

**Piston em detalhe:**

| Ponto | Detalhe |
|---|---|
| Isolamento | Isolate dentro do Docker: namespaces do Linux, chroot, um usuário sem privilégios por execução e cgroups |
| Requisitos | Docker; o container roda com `--privileged`. A instalação completa pede cgroups v2 ligados e v1 desligados |
| No Linux | Ubuntu 21.10 em diante e Debian 11 em diante já usam cgroups v2 por padrão, então não precisa do ajuste no GRUB que o Judge0 pede |
| No Windows | Não é usado no Windows: no desenvolvimento, a API local chama o Piston da VPS de homologação |
| Limites padrão | Sem rede, 256 processos, 2048 arquivos abertos, 3 segundos de CPU e de tempo real, saída limitada a 1024 caracteres, memória limitada por execução |
| Linguagens | Começa sem nenhuma; cada uma é instalada pela linha de comando (`cli/index.js ppman install node`) |
| API | `POST /api/v2/execute` com linguagem, versão, arquivos, `stdin`, argumentos, `run_timeout` e `run_memory_limit` |
| API pública | Limitada e sem novas chaves; é preciso hospedar o seu |
| Manutenção | Licença MIT; último envio ao repositório em fevereiro de 2025 |

Atenção ao limite de 1024 caracteres de saída: o harness deve imprimir um resultado curto por teste, ou o limite precisa ser aumentado na configuração.

**Como a API usa o Piston.** A API em C# monta o pedido com dois arquivos: o harness (que chama a função e compara com o esperado) e o código do jogador. Os testes, inclusive os ocultos, vão pelo `stdin`, então nunca chegam ao navegador:

```json
{
  "language": "javascript",
  "version": "<versão instalada>",
  "files": [
    { "name": "harness.js", "content": "<lê os testes do stdin, chama a função e imprime o resultado>" },
    { "name": "solucao.js", "content": "<código do jogador>" }
  ],
  "stdin": "[{\"id\":1,\"entrada\":[2,3],\"esperado\":5}]",
  "run_timeout": 3000,
  "run_memory_limit": 134217728
}
```

O harness imprime uma linha curta por teste (por exemplo `{"id":1,"passou":true}`), e a API converte isso na resposta da seção 10.1. Confira na documentação da versão instalada qual arquivo o Piston executa primeiro e a unidade do limite de memória.

**Limites obrigatórios em qualquer opção:** sem rede, tempo máximo, memória máxima, limite de processos, sistema de arquivos somente leitura e usuário sem privilégios.

### 10.4 Fix: geração automática de bugs

O banco guarda **projetos corretos**, cada um com seus testes. A geração de uma partida segue este algoritmo:

1. Rodar os testes no projeto original e confirmar que **todos passam**.
2. Listar as **linhas elegíveis**: ignorar linhas vazias, comentários, chaves soltas e imports.
3. Sortear N linhas conforme a dificuldade (mais arquivos e mais linhas quanto mais difícil).
4. Remover **uma linha por vez** e rodar os testes: guardar quais testes quebram. Se nenhum quebrar, a linha não serve como bug e é sorteada outra.
5. Gravar a variante: linhas removidas e o mapa "bug → testes que ele quebra".

Na partida, o progresso conta quantos bugs têm todos os seus testes passando. A correção é validada **pelos testes, não pelo texto da linha**, então uma solução diferente mas correta também vale. As variantes podem ser geradas de antemão por um job, para a partida começar sem espera.

### 10.5 Style: avaliação visual

1. A referência é um **HTML/CSS escrito pela equipe**; um job o renderiza com Playwright numa largura fixa e salva a imagem mostrada aos jogadores.
2. Quando o jogador envia, o avaliador renderiza o código dele **na mesma largura**, num navegador isolado e sem acesso à internet.
3. As duas imagens são comparadas por uma métrica de similaridade (comparação pixel a pixel com tolerância ou SSIM), gerando uma nota de 0 a 100.
4. Vence a nota maior; em empate, quem enviou primeiro (sugestão).

As telas devem ser criadas pela equipe, evitando prints de sistemas reais. A complexidade cresce com a liga: poucos blocos com Flexbox nas ligas baixas, telas completas com Grid nas altas.

### 10.6 CMD e Debug da Prática

- O **CMD** não é um terminal de verdade: o backend tem uma lista de comandos válidos e respostas pré-definidas, e qualquer outro comando é recusado.
- O **Debug** mostra os `console.log` e o valor retornado em cada teste público. Um depurador passo a passo fica fora do escopo.

## 11. Banco de dados

O banco é **MySQL 8**, modelado com Entity Framework Core (code-first e migrations). A integridade vem de chaves estrangeiras, restrições de unicidade e de checagem, e de **transações** nas operações que mexem em pontos e dinheiro. Os problemas de **duelo**, de **treino** e de **quest** ficam em **tabelas separadas**, cada uma com sua tabela de testes. As tabelas abaixo estão agrupadas por domínio.

### 11.1 Identidade e perfil

| Tabela | Campos principais |
|---|---|
| `Users` (ASP.NET Identity) | Id, UserName, Email, PasswordHash, provedores externos (Google, GitHub) |
| `PlayerProfiles` | UserId, DisplayName, Bio, MasterId, PreferredLanguage, GoldBalance, JewelBalance, Version (controle de concorrência) |
| `Masters` | Id, Name, Title, Description, ImageUrl, Traits |

### 11.2 Competição

| Tabela | Campos principais |
|---|---|
| `PlayerModeRatings` | UserId, Mode (Fit, Fix, Style), Rating (inicia 500), MatchesPlayed, LastPlayedAt, InactivityBoostLeft. Única por (UserId, Mode) |
| `PlayerLeagues` | UserId, League, Division (1 a 4), PlacementDone |
| `Weeks` | Id, StartsAt, EndsAt, Status |
| `LeagueGroups` | Id, WeekId, League, Division, até 30 membros |
| `LeagueGroupMembers` | GroupId, UserId, Bits, MatchesCounted (máx. 20), FinalPosition, Promoted |
| `Matches` | Id, Mode, Kind (Ranked, Placement, Tournament), Status, StartedAt, EndedAt, WinnerId, BackgroundId |
| `MatchPlayers` | MatchId, UserId, RoundsWon, SkipsUsed, Forfeited, RatingBefore, RatingDelta, BitsEarned, StyleScore |
| `MatchRounds` | MatchId, Number, DuelProblemId ou FixVariantId ou StyleTemplateId, WinnerId |
| `Submissions` | Id, UserId, MatchId ou QuestId, Code, Language, PassedTests, TotalTests, ErrorType, DurationMs, CreatedAt |
| `RecentChallenges` | UserId, ChallengeRef, SeenAt (só os 3 últimos por usuário) |
| `PlayerReports` | Id, ReporterId, ReportedId, MatchId, Reason, Status |

### 11.3 Conteúdo dos desafios

| Tabela | Campos principais |
|---|---|
| `GameModes` | Mode, BitsMultiplier (Fit 1.0, Fix 1.2, Style 1.1), RoundTimeMinutes |
| `DuelProblems` (Fit) | Id, Title, Description, FunctionName, League, Difficulty, AuthorId, ReviewStatus |
| `DuelProblemTests` | DuelProblemId, InputJson, ExpectedJson, Hidden |
| `PlacementChallenges` | Order (1 a 3), Difficulty, Points (25, 50 ou 100), DuelProblemId |
| `FixProjects` | Id, Title, Description, MinLeague |
| `FixProjectFiles` | ProjectId, Path, Content |
| `FixVariants` | ProjectId, Difficulty, RemovedLinesJson, BugTestMapJson |
| `StyleTemplates` | Id, League, Difficulty, ReferenceHtml, ReferenceImageUrl, ViewportWidth |

### 11.4 Prática, Academia, Biblioteca e Mestre

| Tabela | Campos principais |
|---|---|
| `QuestProblems` | Id, Title, Description, FunctionName, Difficulty, ReviewStatus |
| `QuestProblemTests` | QuestProblemId, InputJson, ExpectedJson, Hidden |
| `Quests` | Id, Kind (Daily, Weekly), Date, Difficulty (diária) ou DayLevel de 1 a 7 (semanal), QuestProblemId |
| `QuestHints` | QuestId, Order (1 a 3), Text, PriceGold |
| `QuestCompletions` | UserId, QuestId, CompletedAt, DurationMs, HintsUsed, FreeTrainingGranted |
| `CommunityPosts`, `PostComments` | Solução publicada, curtidas, comentários (com resposta) |
| `Subjects` | Id, Name, Level |
| `TrainingProblems` | Id, SubjectId, Title, Description, FunctionName, Difficulty |
| `TrainingProblemTests` | TrainingProblemId, InputJson, ExpectedJson, Hidden |
| `TrainingSessions` | Id, UserId, SubjectId, Difficulty, QuestionCount, PaidGold, FromMentor |
| `LibraryResources` | Id, Type (documentação, aula, roadmap, certificação), Title, Url, Language |
| `PlayerTopicStats` | UserId, Topic, Attempts, Successes, AvgDurationMs, LastPracticedAt, TopErrorType |
| `MentorRules` | Id, ConditionJson, MessageTemplate, MasterId |
| `MentorRecommendations` | UserId, Date, RuleId, Text, Link (gravadas pelo job diário) |
| `MentorChatAnswers` | QuestionKey, ErrorType, MessageTemplate (respostas do chat sem IA) |

### 11.5 Economia, itens e pagamentos

| Tabela | Campos principais |
|---|---|
| `LedgerEntries` | Id, UserId, Currency (Gold, Jewel), Amount (+/−), Reason, RefType, RefId, CreatedAt |
| `Items` | Id, Type (Skin, Pet, Furniture), Slot, Rarity, PriceGold, PriceJewel, AssetUrl, LayerOrder |
| `Inventory` | UserId, ItemId, AcquiredAt |
| `EquippedItems` | UserId, Slot, ItemId. Única por (UserId, Slot) |
| `PetStates` | UserId, ItemId, Hunger, Happiness, LastCaredAt |
| `HouseDecorations` | UserId, ItemId, X, Y |
| `JewelPackages` | Id, Name, Jewels, PriceBrl |
| `Promotions` | Id, PackageId, DiscountPercent, StartsAt, EndsAt |
| `PaymentOrders` | Id, UserId, PackageId, AmountBrl, Status, MpPreferenceId, MpPaymentId (única), CreatedAt, PaidAt |
| `PaymentWebhookEvents` | Id, MpEventId (única), Payload, ProcessedAt |

### 11.6 Social

| Tabela | Campos principais |
|---|---|
| `ChatRooms`, `ChatMessages` | Salas temáticas da Taberna e mensagens |
| `Friendships` | UserId, FriendId, Status |
| `Guilds`, `GuildMembers` | Guilda, membros e cargo |
| `GuildChallenges`, `GuildDuels`, `WorldEvents` | Desafios do clã, duelos entre membros e eventos do mundo, com inimigos controlados pelo jogo |
| `Tournaments`, `TournamentEntries`, `TournamentMatches` | Evento destaque, inscritos e chaveamento |

### 11.7 Garantias de integridade

- **Fechamento de partida** em uma transação: grava o resultado, o rating, os bits e o ouro juntos.
- **Compras** em uma transação: confere o saldo, lança no livro-razão e entrega o item juntos. O campo `Version` (token de concorrência do EF Core) evita gasto duplo em requisições simultâneas.
- **Pagamentos idempotentes**: `MpPaymentId` e `MpEventId` únicos impedem creditar a mesma compra duas vezes.
- **Restrições de checagem** (`CHECK`, aceitas pelo MySQL 8): divisão de 1 a 4, dicas de 1 a 3, nível do desafio semanal de 1 a 7, rating não negativo.
- **Índice** em (Mode, Rating) para o matchmaking achar oponentes rápido.
- **Tabelas do Quartz.NET** (prefixo `QRTZ_`) no mesmo banco, para os jobs agendados sobreviverem a um reinício da API.

### 11.8 Relações centrais

```mermaid
erDiagram
    Users ||--|| PlayerProfiles : tem
    Users ||--|{ PlayerModeRatings : "um por modo"
    Users ||--|| PlayerLeagues : esta_em
    Users ||--o{ LedgerEntries : movimenta
    Users ||--o{ MatchPlayers : joga
    Matches ||--|{ MatchPlayers : tem
    Matches ||--|{ MatchRounds : tem
    DuelProblems ||--|{ DuelProblemTests : testado_por
    Weeks ||--|{ LeagueGroups : agrupa
    LeagueGroups ||--|{ LeagueGroupMembers : contem
    Users ||--o{ Inventory : possui
    Items ||--o{ Inventory : aparece_em
    Users ||--o{ PaymentOrders : compra
    JewelPackages ||--o{ PaymentOrders : vendido_em
```

## 12. API REST

A API segue o padrão REST com prefixo `/api/v1`, autenticação por JWT e documentação no Swagger. Tudo que é consulta ou ação pontual fica aqui; o que acontece **durante** um duelo vai pelos hubs do SignalR (seção 9.3).

| Módulo | Método e rota | O que faz |
|---|---|---|
| Autenticação | `POST /auth/register` | Cria a conta |
| Autenticação | `POST /auth/login` | Devolve o JWT |
| Autenticação | `POST /auth/external/{provedor}` | Login com Google ou GitHub |
| Perfil | `GET /players/me` | Perfil, saldos, liga e ratings |
| Perfil | `PUT /players/me` | Edita nome, bio, linguagem preferida |
| Prática | `GET /quests/today` | Quests do dia e desafio da semana |
| Prática | `POST /quests/{id}/run` | Roda com os exemplos públicos |
| Prática | `POST /quests/{id}/submit` | Valida com todos os testes e entrega |
| Prática | `POST /quests/{id}/hints/{ordem}` | Abre uma das 3 dicas |
| Prática | `POST /terminal/commands` | Executa um comando da lista permitida |
| Comunidade | `GET /quests/{id}/posts?filtro=` | Discussão da quest com filtros |
| Comunidade | `POST /posts/{id}/comments` | Comenta uma solução |
| Duelos | `GET /matches/{id}` | Resumo de uma partida encerrada |
| Duelos | `GET /matches/history` | Histórico do jogador |
| Duelos | `POST /matches/{id}/report` | Denúncia (também disponível no hub) |
| Ligas | `GET /leagues/me/group` | Ranking semanal dos 30 do grupo |
| Ligas | `GET /leagues/global` | Top global (Cristal) |
| Colocação | `POST /placement/start` | Inicia os 3 desafios da colocação |
| Torneios | `GET /tournaments/active` | Evento destaque e torneios abertos |
| Torneios | `POST /tournaments/{id}/join` | Inscrição |
| Academia | `GET /subjects` | Assuntos e níveis |
| Academia | `POST /trainings` | Compra uma sessão de treino em ouro |
| Academia | `GET /stats/me` | Dados dos gráficos de desempenho |
| Biblioteca | `GET /library?tipo=&linguagem=` | Documentação, aulas, roadmaps, certificações |
| Mestre | `GET /mentor/advice`, `POST /mentor/chat` | Recomendações prontas (geradas pelos jobs) e respostas às perguntas do chat |
| Loja | `GET /items?tipo=&slot=` | Catálogo (skins, pets, móveis) |
| Loja | `POST /items/{id}/purchase` | Compra com ouro ou joias |
| Inventário | `PUT /equipment/{slot}` | Equipa um item no slot |
| Pet | `POST /pets/{id}/care` | Alimenta ou cuida do pet |
| Casa | `PUT /house/decorations` | Salva a decoração |
| Pagamentos | `GET /jewel-packages` | Pacotes e promoções ativas |
| Pagamentos | `POST /payments/checkout` | Cria o pedido e a preferência no Mercado Pago |
| Pagamentos | `POST /payments/webhook` | Recebe o aviso do Mercado Pago (sem JWT, com verificação de assinatura) |
| Social | `GET /friends`, `POST /friends/{id}` | Amigos |
| Guilda | `GET /guilds/{id}`, `POST /guilds/{id}/join` | Guildas |
| Conteúdo (admin) | `POST /duel-problems`, `/training-problems`, `/quest-problems` | Cadastra problemas de duelo, treino e quest, cada um na sua tabela, com revisão |
| Saúde | `GET /health` | Health check para o monitoramento |

## 13. Mapa, gráficos, avatar e pets

O mapa é feito com **Phaser 3** (motor de jogos 2D em JavaScript) dentro de um componente Angular, com **visual 2,5D (isométrico)** em pixel art. O avatar usa **sprites em camadas**, e os pets são 15 sprites prontos, sem camadas.

### 13.1 Mapa do mundo

- **Visão**: motor 2D com mapa isométrico, que dá a sensação de profundidade sem ser 3D.
- **Montagem**: o mapa é desenhado no editor **Tiled** em modo isométrico (camadas de chão, paredes, decoração e colisão) e carregado no Phaser.
- **Movimento**: setas ou WASD, câmera seguindo o personagem e colisão com paredes. Em isométrico, quem está mais abaixo na tela é desenhado por cima, para o personagem passar atrás e na frente dos objetos.
- **Construções**: cada porta é uma zona de gatilho. Ao entrar, o Phaser avisa o Angular, que abre a tela do módulo (Biblioteca, Casa, Veterinário, Shopping, Academia, Taberna).
- **Integração com Angular**: o jogo é criado só no navegador (o projeto usa SSR, então a criação fica protegida por `isPlatformBrowser`). Phaser e Angular conversam por um service de eventos.
- **Multiplayer só na Taberna**: no resto do mapa o jogador está sozinho. Dentro da Taberna, cada cliente envia a posição pelo `WorldHub` algumas vezes por segundo, e todos se veem andando.

### 13.2 Gráficos de desempenho

Os gráficos da Academia e do perfil continuam com **ng-apexcharts**, que o projeto já usa, alimentados pelo endpoint `/stats/me`.

### 13.3 Avatar em camadas

Cada peça (corpo, roupa, cabelo, chapéu, arma) é uma folha de sprites do **mesmo tamanho e com os mesmos quadros de animação**, desenhada uma por cima da outra na ordem `LayerOrder`. Assim, 8 corpos, 10 roupas, 10 cabelos e 10 chapéus pedem 38 imagens, em vez de 8 mil combinações.

| Ponto | Como fazer |
|---|---|
| No mapa | Um sprite do Phaser por camada, na mesma posição e tocando a mesma animação |
| No perfil e na Casa | Imagens empilhadas com CSS ou um canvas |
| Em listas (chat, amigos) | O servidor compõe uma imagem única e a guarda em cache |
| Peça que esconde outra | Campo "esconde" no item (um capacete esconde o cabelo) |

**Biblioteca de partida sugerida**: o *Universal LPC Spritesheet Character Generator*, um projeto aberto com centenas de roupas e acessórios já no formato de camadas. Atenção à licença: as artes do LPC usam licenças como CC-BY-SA e GPL, que exigem crédito aos autores e podem exigir compartilhar obras derivadas. Confira antes de usar em produto pago.

### 13.4 Pets

- **15 pets pré-definidos**, cada um com sua própria folha de sprites, **sem sobreposição de camadas**.
- Comprados e cuidados no **Veterinário (os comuns com ouro, os mais raros com joias)**; o estado (fome, felicidade, último cuidado) fica em `PetStates`.
- No mapa, o pet segue o personagem a alguns passos de distância.

### 13.5 Arte

Use a mesma resolução em tudo (por exemplo, tiles de 16×16 ou 32×32 pixels) para o estilo ficar coerente. Pacotes gratuitos de pixel art existem em sites como o itch.io, mas cada um tem sua licença: registre a origem e a licença de cada asset no repositório.

### 13.6 Animações

A recomendação é usar o **GSAP nas telas Angular** e as **animações de sprite do Phaser só no Mapa**, para não carregar dois motores na tela do duelo. O GSAP é gratuito para todos os usos, inclusive comercial.

| Animação | Onde aparece | Biblioteca |
|---|---|---|
| Embate no início da rodada (os personagens entram, se encaram e colidem) | Tela do duelo | GSAP: uma linha do tempo com entrada, tremor e flash sobre os sprites |
| Vitória e derrota da rodada (golpe, barra de vida caindo, personagem derrotado) | Tela do duelo | GSAP, com a sequência de quadros do sprite trocada pela linha do tempo |
| Andar, parado e ações do personagem e do pet | Mapa | Animações de sprite do Phaser |
| Pop-ups de recompensa, subida de liga, troca de cenário | Telas Angular | GSAP |
| Transição entre páginas | Rotas do Angular | View Transitions, que o roteador do projeto atual já usa |

Para efeitos feitos por um designer em ferramenta própria (explosões, brilhos), o **Lottie** (`lottie-web`) toca animações exportadas em JSON e convive com o GSAP.

## 14. Pagamento com Mercado Pago

A forma mais simples de começar é o **Checkout Pro**: o jogador é levado à página do Mercado Pago (Pix, cartão e outros meios), e as joias só são creditadas quando o **webhook** confirma o pagamento no servidor. Nada é creditado pelo front nem pelo retorno do navegador.

### 14.1 Fluxo da compra de joias

1. O jogador escolhe um pacote e o front chama `POST /payments/checkout`.
2. O backend calcula o preço **no servidor** (aplicando a promoção ativa), cria um `PaymentOrder` com status Pendente e cria uma **preferência** no Mercado Pago, com o id do pedido como referência externa e a URL do webhook.
3. O backend devolve o link de pagamento e o front redireciona o jogador.
4. O jogador paga. O Mercado Pago o redireciona de volta ao site, mas esse retorno **não vale como confirmação**.
5. O Mercado Pago chama `POST /payments/webhook`. O backend confere a assinatura, grava o evento (único por id) e **consulta o pagamento na API do Mercado Pago** para confirmar status aprovado, valor e referência.
6. Numa transação: marca o pedido como Pago, lança as joias no livro-razão e atualiza o saldo. Se o mesmo aviso chegar de novo, nada se repete.
7. Estorno ou contestação: um novo aviso com esse status debita as joias, e a conta fica bloqueada para compras se o saldo ficar negativo.

### 14.2 Configuração

| Item | Onde fica |
|---|---|
| Access Token (privado) | Variável de ambiente `MercadoPago__AccessToken`, nunca no repositório |
| Segredo do webhook | Variável de ambiente `MercadoPago__WebhookSecret` |
| Credenciais de teste | Ambiente de desenvolvimento e homologação, com usuários de teste do Mercado Pago |
| URL do webhook | A URL pública da API em cada ambiente |
| SDK | Pacote oficial do Mercado Pago para .NET (NuGet) |

Os nomes exatos de campos, cabeçalhos de assinatura e status devem ser conferidos na documentação oficial do Mercado Pago no momento da implementação.

### 14.3 Promoções

As promoções ficam na tabela `Promotions` (pacote, desconto e período). O front mostra o preço e a contagem regressiva, mas o valor cobrado é sempre recalculado no servidor.

### 14.4 Cuidados legais

- Compras de **menores de idade** precisam do consentimento de um responsável; a política de compras e os termos devem dizer isso.
- Joias que compram **itens definidos** (dica, skin) são uma venda comum. Se um dia joias comprarem **baús com sorteio**, isso entra na regra de caixas de recompensa, que tem legislação específica no Brasil para menores.
- Emissão de nota fiscal e impostos sobre a venda de itens digitais merecem orientação de um contador. Estes pontos são alertas, não parecer jurídico ou contábil.

## 15. Ambientes, deploy, testes e documentação

O projeto tem **três ambientes** (desenvolvimento, homologação e produção), cada um com seu banco e suas credenciais, e o deploy é automatizado pelo **GitHub Actions**. Isso cobre diretamente as ações 1 a 3 do desafio.

### 15.1 Ambientes

| Ambiente | Onde roda | Banco | Pagamentos | Sandbox |
|---|---|---|---|---|
| Desenvolvimento | Máquina Windows, no Visual Studio, sem Docker | MySQL instalado na máquina | Credenciais de teste | Piston da VPS de homologação, por túnel SSH |
| Homologação | VPS Linux, num subdomínio próprio | Banco próprio de homologação | Credenciais de teste | Piston na VPS |
| Produção | VPS Linux | Banco de produção com backup diário | Credenciais reais | Piston na VPS |

Num projeto deste tamanho, homologação e produção podem dividir a mesma VPS, em containers e bancos separados.

### 15.2 Configuração por ambiente

- `appsettings.json` (comum) e `appsettings.Development.json`, `appsettings.Staging.json`, `appsettings.Production.json`, escolhidos pela variável `ASPNETCORE_ENVIRONMENT`.
- **Segredos nunca no Git**: no desenvolvimento, *user-secrets* do .NET; na nuvem, variáveis de ambiente.
- Variáveis principais: `ConnectionStrings__DefaultConnection`, `Jwt__Key`, `Jwt__Issuer`, `MercadoPago__AccessToken`, `MercadoPago__WebhookSecret`, `Sandbox__BaseUrl`, `Cors__AllowedOrigins`.

### 15.3 Servidor

O Piston roda em Docker com `--privileged`, o que plataformas gerenciadas normalmente não permitem. Por isso o caminho mais simples é **uma VPS Linux rodando tudo com Docker Compose**:

| Container | Papel |
|---|---|
| Nginx | HTTPS, proxy reverso e repasse de WebSocket para o SignalR |
| API (.NET) | REST e hubs do SignalR |
| Workers (.NET com Quartz.NET) | Jobs agendados |
| MySQL 8 | Banco de dados |
| Piston | Sandbox, acessível só pela rede interna do Docker (e por túnel SSH no desenvolvimento) |
| Avaliador do Style | Playwright com Chromium, sem acesso à internet |

O front-end Angular pode ficar no Netlify (o projeto já tem o adaptador) ou ser servido pelo próprio Nginx. **Decisão (Apêndice A.7): servido na VPS, atrás do Nginx.**

**Opções de servidor:**

| Opção | Serve para | Observação |
|---|---|---|
| VPS Linux (Hostinger, DigitalOcean, Hetzner, Contabo, entre outras) | Tudo, inclusive o Piston | Instalação do Docker e do Piston feita pela equipe |
| Plataformas gerenciadas (Railway, Render e similares) | API, Workers e MySQL | O Piston ficaria numa VPS separada, por precisar de `--privileged` |

Preços e planos mudam com frequência: compare antes de contratar. Use Ubuntu 22.04 ou mais novo, que já vem com cgroups v2.

### 15.4 Banco em produção

- Migrations do EF Core aplicadas pelo pipeline (migration bundle), não na inicialização da API.
- Backup diário com `mysqldump`, guardado fora da VPS, e teste de restauração.
- O MySQL não fica exposto na internet: só a rede interna do Docker o alcança.
- Usuário do banco com permissões mínimas para a API.
- Charset `utf8mb4`, para os emojis do chat.

### 15.5 Git e GitHub

- Branches: `main` (produção), `develop` (homologação) e `feature/*`.
- Pull requests com revisão e o pipeline passando antes do merge.
- Tags de versão a cada entrega de sprint.
- **Pipeline**: compilar, rodar testes, publicar; push em `develop` implanta em homologação; merge em `main` implanta em produção.

### 15.6 Testes e validação

| Tipo | O que cobre | Ferramenta |
|---|---|---|
| Unitário | Regras puras: `EloCalculator`, `BitsCalculator`, escolha do K, mapa da colocação, promoção semanal | xUnit |
| Integração | Endpoints com banco de teste | WebApplicationFactory |
| Manual e de aceite | Todos os endpoints em cada ambiente | Swagger e coleção do Postman (com ambientes local, homologação e produção) |
| Pagamento | Fluxo completo com usuários de teste | Credenciais de teste do Mercado Pago |

### 15.7 Monitoramento

- `GET /health` checa a API, o MySQL e o Piston.
- Logs estruturados com Serilog, gravados em arquivo e na saída dos containers.
- Um monitor externo de disponibilidade chama o `/health` de tempos em tempos e avisa se cair.
- Alertas para erro 5xx, sandbox fora do ar e webhooks de pagamento com falha.

### 15.8 Documentação entregue

| Documento | Conteúdo exigido | Fonte neste texto |
|---|---|---|
| `README.md` (técnico) | Descrição, tecnologias, instruções de execução, endpoints | Seções 1, 8, 12 e 15 |
| `docs/funcional.md` | Objetivo, regras de negócio, funcionalidades principais | Seções 2 a 7 |
| `docs/postman/` | Coleção e ambientes do Postman | Seção 12 |
| `docs/banco.md` | Modelo de dados e diagrama | Seção 11 |

## 16. Estrutura de pastas

Um único repositório (monorepo) com o front-end, o backend, a infraestrutura do sandbox e a documentação. A solução C# abre direto no Visual Studio.

### 16.1 Raiz do repositório

```text
devmania/
├── frontend/                  # Angular (projeto atual)
├── backend/                   # Solução C# (Visual Studio)
├── sandbox/                   # Docker do Piston e do avaliador do Style
├── assets-src/                # Arquivos do Tiled, sprites originais e licenças
├── docs/
│   ├── funcional.md
│   ├── banco.md
│   ├── arquitetura.md
│   └── postman/
│       ├── DevMania.postman_collection.json
│       └── environments/      # local, homologacao, producao
├── .github/
│   └── workflows/
│       ├── backend.yml        # build, testes e deploy da API
│       └── frontend.yml
├── .gitignore
└── README.md                  # documentação técnica
```

### 16.2 Backend

```text
backend/
├── DevMania.sln
├── src/
│   ├── DevMania.Domain/
│   │   ├── Entities/          # Player, Match, Challenge, Item, PaymentOrder...
│   │   ├── Enums/             # GameMode, League, Currency, Difficulty...
│   │   ├── Rules/             # EloCalculator, KFactorPolicy, BitsCalculator,
│   │   │                      # LeagueRules, PlacementMapper
│   │   └── ValueObjects/
│   ├── DevMania.Application/
│   │   ├── Abstractions/      # interfaces: ISandboxClient, IPaymentGateway...
│   │   ├── Features/
│   │   │   ├── Auth/
│   │   │   ├── Practice/      # quests, dicas, terminal
│   │   │   ├── Duels/         # matchmaking, partida, fechamento
│   │   │   ├── Leagues/       # bits, ranking semanal, promoção
│   │   │   ├── Placement/
│   │   │   ├── Tournaments/
│   │   │   ├── Academy/
│   │   │   ├── Library/
│   │   │   ├── Mentor/        # motor de regras
│   │   │   ├── Shop/          # itens, inventário, equipamento, pets, casa
│   │   │   ├── Economy/       # livro-razão
│   │   │   ├── Payments/
│   │   │   ├── Community/
│   │   │   └── Social/        # amigos, guildas, chat
│   │   └── Dtos/
│   ├── DevMania.Infrastructure/
│   │   ├── Data/
│   │   │   ├── DevManiaDbContext.cs
│   │   │   ├── Configurations/ # mapeamento EF por entidade
│   │   │   ├── Migrations/
│   │   │   └── Seed/          # mestres, 15 pets, ligas, conteúdo inicial
│   │   ├── Sandbox/           # cliente HTTP do Piston
│   │   ├── StyleJudge/        # Playwright e comparação de imagens
│   │   ├── Payments/          # Mercado Pago
│   │   └── Identity/
│   ├── DevMania.Api/
│   │   ├── Controllers/
│   │   ├── Hubs/              # MatchmakingHub, DuelHub, ChatHub, WorldHub
│   │   ├── Middleware/
│   │   ├── Program.cs
│   │   ├── appsettings.json
│   │   ├── appsettings.Development.json
│   │   ├── appsettings.Staging.json
│   │   └── appsettings.Production.json
│   └── DevMania.Workers/      # reset semanal, matchmaking, geração de variantes do Fix
└── tests/
    ├── DevMania.Domain.Tests/
    ├── DevMania.Application.Tests/
    └── DevMania.Api.IntegrationTests/
```

### 16.3 Front-end

```text
frontend/src/app/
├── core/
│   ├── auth/                  # guard, interceptor do JWT
│   ├── api/                   # clientes HTTP por módulo
│   ├── realtime/              # conexões SignalR
│   └── state/                 # carteira, jogador (signals)
├── game/                      # Phaser: cenas, mapa, personagem, pet
│   ├── scenes/
│   └── sprites/
├── features/
│   ├── world/                 # tela do mapa
│   ├── practice/              # quests, editor, terminal, comunidade
│   ├── duels/                 # fit, fix, style, resultado
│   ├── placement/
│   ├── leagues/
│   ├── tournaments/
│   ├── library/
│   ├── house/
│   ├── vet/
│   ├── shopping/
│   ├── academy/
│   ├── tavern/
│   ├── guild/
│   ├── jewels/                # pacotes e checkout
│   └── settings/
├── shared/                    # componentes, pipes, tema de gráficos
└── models/                    # tipos espelhando os DTOs da API
```

Os componentes atuais (Masmorra, Arena, Academia, Taberna, Oficina, Configurações) podem ser movidos aos poucos para `features/`, e os services com dados de exemplo passam a chamar a API.

### 16.4 Comandos de desenvolvimento

Tudo que pode ser gerado por comando (projetos, pacotes, migrations, componentes) é rodado pela equipe, no Visual Studio. Os comandos `dotnet` rodam no terminal do Visual Studio (Exibir > Terminal), e os do Entity Framework também podem rodar no Console do Gerenciador de Pacotes. A lista segue a ordem de uso.

**1. Criar a solução e os projetos** (uma vez, dentro de `backend/`)

```powershell
dotnet new sln -n DevMania --format sln
dotnet new classlib -n DevMania.Domain -o src/DevMania.Domain
dotnet new classlib -n DevMania.Application -o src/DevMania.Application
dotnet new classlib -n DevMania.Infrastructure -o src/DevMania.Infrastructure
dotnet new webapi -n DevMania.Api -o src/DevMania.Api --use-controllers
dotnet new worker -n DevMania.Workers -o src/DevMania.Workers
dotnet new xunit -n DevMania.Domain.Tests -o tests/DevMania.Domain.Tests
dotnet new xunit -n DevMania.Application.Tests -o tests/DevMania.Application.Tests
dotnet new xunit -n DevMania.Api.IntegrationTests -o tests/DevMania.Api.IntegrationTests
dotnet sln add (Get-ChildItem -Recurse -Filter *.csproj).FullName
```

O `--format sln` mantém o formato `.sln`, já que o .NET 10 cria `.slnx` por padrão.

**2. Ligar as camadas** (quem depende de quem, como na seção 8.2)

```powershell
dotnet add src/DevMania.Application/DevMania.Application.csproj reference src/DevMania.Domain/DevMania.Domain.csproj
dotnet add src/DevMania.Infrastructure/DevMania.Infrastructure.csproj reference src/DevMania.Application/DevMania.Application.csproj
dotnet add src/DevMania.Api/DevMania.Api.csproj reference src/DevMania.Infrastructure/DevMania.Infrastructure.csproj
dotnet add src/DevMania.Workers/DevMania.Workers.csproj reference src/DevMania.Infrastructure/DevMania.Infrastructure.csproj
dotnet add tests/DevMania.Domain.Tests/DevMania.Domain.Tests.csproj reference src/DevMania.Domain/DevMania.Domain.csproj
dotnet add tests/DevMania.Application.Tests/DevMania.Application.Tests.csproj reference src/DevMania.Application/DevMania.Application.csproj
dotnet add tests/DevMania.Api.IntegrationTests/DevMania.Api.IntegrationTests.csproj reference src/DevMania.Api/DevMania.Api.csproj
```

**3. Pacotes NuGet** (no Visual Studio também dá para usar "Gerenciar Pacotes NuGet"; nos pacotes da Microsoft, use a versão do mesmo .NET da solução)

| Projeto | Pacotes |
|---|---|
| Infrastructure | `MySql.EntityFrameworkCore` (10.0.x), `Microsoft.AspNetCore.Identity.EntityFrameworkCore`, `mercadopago-sdk`, `Microsoft.Playwright` |
| Api | `Microsoft.EntityFrameworkCore.Design`, `Microsoft.AspNetCore.Authentication.JwtBearer`, `Serilog.AspNetCore`, `Swashbuckle.AspNetCore` |
| Workers | `Quartz.Extensions.Hosting` |
| Api.IntegrationTests | `Microsoft.AspNetCore.Mvc.Testing` |

**Versão do EF Core:** com o provedor da Oracle, todos os pacotes do EF Core e do Identity ficam na versão 10, a mesma do .NET. A licença do provedor é GPL-2.0 com a exceção Universal FOSS. Para guardar os jobs no MySQL, o Quartz.NET também precisa do pacote de serialização indicado na documentação dele.

```powershell
dotnet add src/DevMania.Infrastructure/DevMania.Infrastructure.csproj package MySql.EntityFrameworkCore --version 10.0.12
dotnet tool install --global dotnet-ef
```

O segundo comando instala a ferramenta `dotnet ef`, usada nas migrations. Os demais pacotes seguem o mesmo formato do primeiro.

**4. Segredos locais** (nunca vão para o Git)

```powershell
dotnet user-secrets init --project src/DevMania.Api
dotnet user-secrets set "Jwt:Key" "<uma chave longa e aleatória>" --project src/DevMania.Api
dotnet user-secrets set "MercadoPago:AccessToken" "<token de teste>" --project src/DevMania.Api
```

**5. Migrations**

No Console do Gerenciador de Pacotes, escolha `DevMania.Infrastructure` em "Projeto padrão". Dê a cada migration um nome que descreva a mudança, como `AddMatches` ou `AddLedger`.

| Ação | Console do Gerenciador de Pacotes | Terminal (dotnet CLI) |
|---|---|---|
| Criar a migration | `Add-Migration Inicial -StartupProject DevMania.Api -OutputDir Data/Migrations` | `dotnet ef migrations add Inicial --project src/DevMania.Infrastructure --startup-project src/DevMania.Api --output-dir Data/Migrations` |
| Aplicar no banco local | `Update-Database -StartupProject DevMania.Api` | `dotnet ef database update --project src/DevMania.Infrastructure --startup-project src/DevMania.Api` |
| Desfazer a última, se ainda não aplicada | `Remove-Migration -StartupProject DevMania.Api` | `dotnet ef migrations remove --project src/DevMania.Infrastructure --startup-project src/DevMania.Api` |
| Gerar o SQL para revisar | `Script-Migration -Idempotent -StartupProject DevMania.Api` | `dotnet ef migrations script --idempotent -o migracoes.sql --project src/DevMania.Infrastructure --startup-project src/DevMania.Api` |
| Empacotar para o deploy | (só pelo terminal) | `dotnet ef migrations bundle --self-contained -r linux-x64 -o efbundle --project src/DevMania.Infrastructure --startup-project src/DevMania.Api` |

O `efbundle` é o que o pipeline roda em homologação e produção, passando a connection string do ambiente (seção 15.4). Use `-r win-x64` se o pipeline rodar em Windows.

**6. Rodar e testar**

```powershell
dotnet build
dotnet run --project src/DevMania.Api
dotnet test
pwsh src/DevMania.Infrastructure/bin/Debug/net10.0/playwright.ps1 install chromium
```

O último comando baixa o navegador que o avaliador do Style usa, depois do primeiro build. O caminho muda se a solução usar outra versão do .NET.

**7. Sandbox (Piston)**: fica só na VPS; não se instala Docker no Windows. Na VPS (Ubuntu), uma vez:

```bash
git clone https://github.com/engineer-man/piston
cd piston
docker run --privileged -v $PWD:/piston -dit -p 127.0.0.1:2000:2000 --name piston_api ghcr.io/engineer-man/piston
cd cli
npm install
node index.js ppman install node
```

O `127.0.0.1:2000` deixa o Piston fechado para a internet. Na máquina de desenvolvimento, abra um túnel SSH sempre que for desenvolver e aponte a API para ele:

```powershell
ssh -N -L 2000:127.0.0.1:2000 usuario@ip-da-vps
dotnet user-secrets set "Sandbox:BaseUrl" "http://localhost:2000" --project src/DevMania.Api
```

O SSH já vem no Windows 10 e 11. Enquanto o túnel estiver aberto, a API no Visual Studio fala com o Piston da VPS como se ele estivesse na máquina local.

**8. Front-end** (dentro de `frontend/`)

```powershell
npm install @microsoft/signalr phaser @xterm/xterm monaco-editor gsap
ng generate environments
ng generate component features/duels/fit-duel
ng generate service core/realtime/duel-hub
```

## 17. Roadmap de implementação

A ordem prioriza o que o desafio avalia: as fases 1 e 2 já entregam uma API online, com banco, testes e documentação. O restante do jogo é construído por cima, sem refazer a base.

| Fase | Conteúdo |
|---|---|
| **1. Fundação** | Repositório e solução C#; Identity, JWT e banco; migrations e Swagger; pipeline no GitHub Actions |
| **2. Prática e sandbox** (marco: entrega do desafio) | Quests, dicas e CMD; Piston com testes ocultos; deploy nos 3 ambientes; README e documento funcional |
| **3. Duelo Fit e colocação** | SignalR e matchmaking; rating com K variável; colocação com 3 desafios; fila de validação |
| **4. Ligas e economia** | Bits e ranking semanal; livro-razão de ouro; loja e inventário; jobs de reset semanal |
| **5. Fix, Style e mundo** | Geração de bugs do Fix; avaliador visual do Style; mapa em Phaser e Tiled; avatar em camadas e pets |
| **6. Joias e social** | Mercado Pago e promoções; torneios e guildas; mestre por regras; Taberna e amigos |

As fases não têm datas: cada uma pode ocupar uma ou mais sprints do Scrum, com backlog, revisão e retrospectiva ao fim de cada sprint.

---

## Apêndice A: decisões de implementação

Decisões tomadas em 16/12/2026, ao começar as fases 1 e 2 (A.1 a A.5), na fase 3 (A.6 e A.7), na fase 4 (A.8) e na fase 5 (A.9). Elas completam ou ajustam o texto acima.

### A.1 Regras de jogo

| # | Ponto | Decisão |
|---|---|---|
| 1 | Desafio semanal | Vale a seção 3.4: um problema por dia, domingo nível 1 até sábado nível 7. **Só o desafio do dia atual pode ser resolvido.** A semana começa no domingo. Ouro = nível × 10. O protótipo de "caça a bugs semanal" do front foi descartado. |
| 2 | Preço das dicas da Prática | **25% da recompensa em ouro da quest**, arredondado (0,5 para cima): fácil 3, média 5, difícil 10. Semanal: arredondar(nível × 2,5), ou seja 3, 5, 8, 10, 13, 15, 18. |
| 3 | Ouro inicial | Conta nova recebe **50 de ouro**, lançado no livro-razão (motivo `SignupBonus`). |
| 4 | XP | **Não existe XP.** A recompensa da Prática é só ouro. |
| 5 | Botões da Prática | **Rodar e Debug** usam `POST /quests/{id}/run` (testes públicos, com `console.log` e o valor retornado). **Verificar** usa `POST /quests/{id}/submit`, que roda todos os testes e, se passar, entrega a quest e paga. |
| 6 | Treino grátis por resolver rápido | Só nas **quests diárias** (5/10/15 min, 50% de chance). O desafio semanal **não** sorteia treino. Na fase 2 o sorteio é gravado em `QuestCompletions.FreeTrainingGranted`; o resgate chega com a Academia. |
| 7 | Recompensa repetida | O ouro da quest é pago só na **primeira** conclusão. |
| 8 | Linguagens da Prática | **JavaScript, Python e C#**, cada uma com seu harness, quando o sandbox for o Piston. Enquanto o sandbox for local (A.5), só JavaScript. Os duelos continuam só em JavaScript. |
| 9 | Quests diárias | Iguais para todos os jogadores, criadas no primeiro acesso do dia a partir dos `QuestProblems` aprovados, por rotação. O "dia" segue o fuso `America/Sao_Paulo`. |

### A.2 Cadastro e autenticação

- O cadastro tem **verificação de e-mail por código**: `POST /auth/email-code` envia um código de 6 dígitos (validade de 15 minutos, no máximo 5 tentativas) e `POST /auth/register` só cria a conta com o código válido.
- O envio é por **SMTP genérico** (MailKit), configurado pelas variáveis `Smtp__Host`, `Smtp__Port`, `Smtp__User`, `Smtp__Password` e `Smtp__From`. O provedor ainda será escolhido. Sem SMTP configurado no Development, o código aparece no log da API.
- JWT de acesso com validade de 8 horas, sem refresh token por enquanto.

### A.3 Desvios do modelo de dados (seção 11)

| Mudança | Motivo |
|---|---|
| Dicas presas ao problema: `QuestProblemHints` (QuestProblemId, Order, Text), em vez de `QuestHints` por `Quest` | As quests do dia reaproveitam problemas; o preço vem da regra A.1.2 |
| Nova tabela `QuestProblemStarters` (QuestProblemId, Language, FunctionName, StarterCode) | Código inicial e nome da função por linguagem |
| `QuestProblems` ganha `RulesJson`, `RestrictionsJson` e `ExamplesJson` | A tela da Prática mostra regras, restrições e exemplos |
| Nova tabela `QuestSessions` (UserId, QuestId, StartedAt) e o endpoint `POST /quests/{id}/start` | Cronômetro medido no servidor, base do "resolveu rápido" |
| Nova tabela `QuestHintUnlocks` (UserId, QuestId, HintOrder) | Guardar quais dicas o jogador já comprou |
| Nova tabela `TerminalCommands` (Command, Response) | Lista de comandos válidos do CMD (seção 10.6) |
| Nova tabela `EmailVerificationCodes` (Email, CodeHash, ExpiresAt, Attempts) | Verificação de e-mail do cadastro |
| `Weeks` virou `LeagueWeeks` (StartsAt, EndsAt, Status, ClosedAt) | Nome sem ambiguidade com o desafio semanal da Prática |
| `LeagueGroups` ganha `MemberCount` e `Version` (token de concorrência) | Dois jogadores não ocupam a última vaga do grupo ao mesmo tempo |
| `LeagueGroupMembers` ganha `WeekId`, `GroupId` nulo, `League`, `Division`, `MatchesPlayed`, `Outcome` e `OverallRatingAtClose`; `Bits` é decimal | A linha nasce na 1ª partida da semana, antes de existir grupo (A.8); `MatchesPlayed` conta o mínimo de 5 e `MatchesCounted` as 20 que somam bits |
| `Items` ganha `Name`, `Description` e `IsActive`; um só preço (`PriceGold` ou `PriceJewel`, CHECK) | A moeda vem da raridade (A.8) |
| `LedgerReason.DevGrant` | Crédito de teste, só no Development (A.8) |
| Nova tabela `FixProjectTests` (ProjectId, Order, Module, FunctionName, InputJson, ExpectedJson) | O Fix testa funções exportadas pelos módulos do projeto (A.9) |
| `FixProjects` ganha `Difficulty` e `League` (no lugar de `MinLeague`) | A dificuldade vem do tamanho do projeto; a liga orienta o sorteio, como nos problemas de duelo |
| `FixVariants` guarda um só `BugsJson` ([{ path, line, text, testIds }]) no lugar de `RemovedLinesJson` e `BugTestMapJson` | Linha removida e testes que ela quebra ficam juntos |
| `MatchRounds.DuelProblemId` e `RecentChallenges.DuelProblemId` viram nulos; entram `MatchRounds.FixVariantId` e `RecentChallenges.FixProjectId` (CHECK: exatamente um preenchido) | Cada coluna mantém sua chave estrangeira; o modo vem da coluna preenchida |
| `StyleTemplates` ganha `Title`, `Description` e `ViewportHeight`; a imagem fica no próprio banco (`ReferenceImage`, `mediumblob`) no lugar de `ReferenceImageUrl` | Sem armazenamento de arquivos; a API serve o PNG em `GET /style-templates/{id}/image` |
| `MatchRounds.StyleTemplateId` e `RecentChallenges.StyleTemplateId` (no mesmo CHECK de exatamente um desafio) | A rodada e os recentes do Style |
| `PetStates` (UserId + ItemId, Hunger, Happiness, HungerAt, HappinessAt, LastCaredAt, LastPlayedAt), ligada ao inventário | Fome e felicidade são gravadas com o instante do valor, e o atual é calculado na leitura (A.9) |

### A.4 Estrutura e ferramentas

- O Angular foi movido para `frontend/`; o Netlify deve usar `frontend` como diretório base.
- Testes de integração rodam contra um MySQL real (banco `devmania_test` local e um container MySQL no GitHub Actions), nunca contra o Piston real: o `ISandboxClient` é trocado por um falso.
- O front chama a API pelo caminho relativo `/api`. No desenvolvimento, o proxy do `ng serve` (`frontend/proxy.conf.json`) encaminha para a API local; no deploy, o Nginx faz o mesmo.
- Endpoints a mais que o cadastro do front precisa: `GET /api/v1/masters` (lista de mestres) e `GET /api/v1/auth/username-available` (disponibilidade do nome de usuário).

### A.5 Sandbox local no desenvolvimento

O foco atual é rodar tudo localmente; o deploy fica para depois. O sandbox é escolhido por `Sandbox:Provider`:

| Provedor | Implementação | Uso |
|---|---|---|
| `Local` | `LocalNodeSandboxClient`: abre um processo `node` com o harness, envia os testes pelo stdin, mata o processo ao estourar o tempo total e limita o tamanho da saída. Só JavaScript | Development. **Não isola o código**: a API se recusa a iniciar com este provedor em outro ambiente |
| `Piston` | `PistonSandboxClient`: HTTP em `Sandbox:BaseUrl` | Homologação e produção (seção 10.3) |

As duas implementações usam o mesmo harness e o mesmo protocolo (seção 10.2). A Prática só oferece ao jogador as linguagens que o sandbox ativo roda.

### A.6 Duelos e colocação (fase 3)

Pontos que as seções 4.1, 4.5, 5.2 e 5.5 deixavam em aberto, como estão implementados em `DuelRules` e `DuelMatch` (Domain), com testes:

| # | Ponto | Decisão |
|---|---|---|
| 1 | Liga da partida | Vem da **média do rating do modo** dos dois jogadores: < 550 Madeira, 550–649 Pedra, 650–749 Safira, 750–849 Rubi, 850–949 Ametista, 950–1049 Diamante, ≥ 1050 Cristal. |
| 2 | Dificuldade das rodadas | Pela liga da partida: Madeira F-F-M, Pedra F-M-M, Safira F-M-D, Rubi M-M-D, Ametista M-D-D, Diamante e Cristal D-D-D. A última rodada é sempre a mais difícil (seção 4.5). |
| 3 | Desistência na 1ª rodada | O adversário **vence normalmente** (30 de ouro e ganho de rating). Quem saiu **não perde rating e não ganha ouro**. Da 2ª rodada em diante, é derrota normal (30 e 10 de ouro). Queda sem volta em 30 s conta igual. |
| 4 | Pular | **Até 2 pulos por jogador** na partida, só no ranqueado, depois de 30 s de rodada. O adversário tem **15 s** para responder; sem resposta, o pedido expira e o problema continua. Aceito, o problema troca com o cronômetro cheio. |
| 5 | Fila de validação | Uma fila única por partida; cada jogador tem no máximo **um envio na fila**. Resultado de um problema já trocado é descartado. |
| 6 | Matchmaking depois de ±250 | A faixa continua abrindo **+50 por minuto** (±300, ±350...). A situação da fila vai ao jogador a cada 5 s. |
| 7 | Colocação | Contra o **PlacementBot** ("Sombra de Treino"), 10 minutos por desafio. Tempo esgotado encerra o desafio **sem pontos**. O bot "resolve" em 3, 6 e 9 minutos só para dar ritmo: não tira pontos. Desistir encerra com os pontos já feitos. Sem ouro e sem rating. |
| 8 | Chat e denúncia | Mensagem de até 200 caracteres; denúncia com motivo (ofensa, trapaça, abandono, outro) e comentário de até 500, também depois da partida (`POST /matches/{id}/report`). Não há denúncia contra o bot. |
| 9 | Modos e filas | Nesta fase só o **Fit ranqueado**. Casual, Fix, Style e torneios ficam para as próximas fases. |

### A.7 Deploy (homologação e produção)

Decisões de 17/12/2026, ao montar o deploy da seção 15:

- **Uma VPS** com Docker Compose roda homologação e produção lado a lado, cada uma com seu projeto do Compose, seus containers, seu volume do MySQL e seu `.env` (arquivos em `deploy/`).
- **O front é servido na VPS** pelo servidor SSR do Angular, atrás do Nginx, e não no Netlify: os hubs do SignalR (`/hubs`) precisam de WebSocket na mesma origem da API, e assim `/api`, `/hubs` e as páginas ficam todas no mesmo domínio, sem CORS.
- **Um Piston só**, compartilhado pelos dois ambientes (`sandbox/`), na rede Docker `edge` e preso em `127.0.0.1:2000` no host para o túnel SSH do desenvolvimento.
- **Nginx e certbot** (`deploy/edge`) atendem os dois domínios; os certificados são do Let's Encrypt.
- **Pipeline** (`.github/workflows/deploy.yml`): `develop` → homologação, `main` → produção, usando GitHub Environments com os secrets de cada ambiente. As imagens vão para o GitHub Container Registry; as migrations rodam por migration bundle num container na rede interna, antes de subir a API.
- **Workers no deploy desde a fase 4**: o serviço `workers` do Compose roda os jobs do Quartz.NET (o primeiro é o fechamento semanal das ligas), só na rede interna, com imagem própria no GHCR (`devmania-workers`). Sobe depois das migrations.
- **Backup**: `mysqldump` diário com 14 dias de retenção na VPS. O destino fora da VPS (seção 15.4) ainda não foi escolhido.

### A.8 Ligas e economia (fase 4)

Decisões de 17/12/2026 que completam as seções 5.1, 5.4, 6 e 11.5, como estão em `LeagueRules`, `WeeklyRanking`, `LeagueEntities` e `ShopEntities` (Domain) e em `LeagueService`, `WeeklyCloseService` e `ShopService` (Application), com testes:

| # | Ponto | Decisão |
|---|---|---|
| 1 | Semana | De domingo 0h a domingo 0h no fuso de São Paulo, gravada em UTC (`LeagueWeeks`). Os bits ficam na linha da semana; a semana nova começa do zero, sem apagar nada. |
| 2 | Entrada no grupo | A linha do jogador nasce na 1ª partida ranqueada da semana, ainda sem grupo. **Na 5ª partida** ele entra num grupo aberto da sua divisão (até 30) ou abre um novo. Antes disso, a tela mostra só o progresso. Enquanto a semana anterior não fechar, ninguém entra em grupo, porque a divisão ainda pode mudar. |
| 3 | Bits | `BitsCalculator` com o multiplicador do modo, em **decimal** (o Style gera meio bit: 125 × 1,1 = 137,5). Só as **20 primeiras** partidas da semana somam; as seguintes contam só para o mínimo de 5. Nas ligas do topo a partida conta, mas sem bits. |
| 4 | Desistência na 1ª rodada | Não conta para a semana de quem desistiu: nem bits, nem o mínimo de 5 (coerente com A.6.3). |
| 5 | Grupo incompleto | As zonas são **proporcionais** ao tamanho do grupo: zona × membros ÷ 30, arredondando 0,5 para cima. Com 30, valem as da seção 5.4. Se as zonas se sobrepõem, a promoção vence. |
| 6 | Desempate | Base e meio: bits, depois rating geral, depois quem entrou primeiro no grupo. Topo: rating geral, depois entrada no grupo. |
| 7 | Cristal | Um grupo **global** por semana, sem limite de membros. Fecha pelo rating geral: quem passa da 100ª posição volta para Diamante 1. A tela mostra as 100 vagas e a linha do jogador. |
| 8 | Fechamento | `WeeklyCloseService`: cada grupo fecha na sua transação (ordena, aplica as zonas e sobe ou desce o jogador), depois o Cristal, depois quem ficou abaixo de 5 partidas é marcado `NotRanked` (permanece na divisão) e a semana é fechada. É **idempotente**: rodar de novo não muda nada, e uma virada perdida é feita na próxima execução. |
| 9 | Job | `WeeklyLeagueJob` no **Workers** (Quartz.NET), domingo à 0h em São Paulo, e uma vez ao iniciar. Quartz.NET **4**: hosting, DI e o serializador System.Text.Json vêm no próprio pacote `Quartz`. Store persistente no MySQL; as tabelas `QRTZ_` são criadas pelo **próprio Quartz** na primeira subida (`ProvisionSchema`), no schema exato da versão instalada, porque o pacote não traz o script SQL. Ele só cria o que falta: ao atualizar o Quartz para uma versão que mude o schema, a mudança vai numa migration. |
| 10 | Modos e torneios por liga | `UnlockedModes` e `CanJoinTournaments` vão em `GET /players/me`. O matchmaking recusa um modo ainda bloqueado na liga do jogador. |
| 11 | Moeda pela raridade | Comum, Incomum e Rara custam **ouro**; Épica, Lendária e Mítica custam **joias**. Cada item tem um preço só. No seed (os 17 itens do protótipo), as raridades de joia custam o valor do protótipo ÷ 10. |
| 12 | Compra | Numa transação: confere o saldo, lança no livro-razão (`ItemPurchase`) e grava o inventário. O `Version` do perfil impede gasto duplo; a chave (UserId, ItemId) do inventário impede o mesmo item duas vezes. |
| 13 | Slots | `Weapon`, `Head`, `Torso`, `Back`, `Feet` e `Pet`, um item por slot (`EquippedItems` única por UserId e Slot). Armaduras e roupas dividem o `Torso`. A arte (`AssetUrl`) chega com o avatar em camadas, na fase 5. |
| 14 | Rotas | A loja ficou em `GET /shop/items`, `POST /shop/items/{id}/purchase`, `GET /inventory` e `PUT`/`DELETE /inventory/equipment/{slot}`, no lugar de `/items` e `/equipment/{slot}` da seção 12. |
| 15 | Ferramentas de teste | Só no Development e no ambiente Testing: `POST /api/v1/dev/leagues/close-week` (a semana atual termina agora e passa pelo mesmo fechamento do job) e `POST /api/v1/dev/wallet/grant` (crédito de ouro ou joias com o motivo `DevGrant`). Em Staging e Production as rotas não existem. |

### A.9 Fix, Style e mundo (fase 5)

Decisões de 17/12/2026, ao começar a fase 5. Ela é entregue em três etapas, cada uma com build, testes e commit: **5a Fix**, **5b Style** e **5c Mundo** (mapa, Taberna, avatar e pets).

| # | Ponto | Decisão |
|---|---|---|
| 1 | Formato | Fix e Style são **MD3**, como o Fit: dificuldade de cada rodada pela liga da partida (A.6.2), placar, pulo, desistência, queda, rating e bits iguais. |
| 2 | Liga da partida | A regra do A.6.1, com **piso** na liga que libera o modo: o Fix nunca fica abaixo de Safira, nem o Style abaixo de Rubi. Todo mundo começa com 500 em cada modo; sem o piso, o primeiro Fix e o primeiro Style seriam de Madeira (e o Style não tem tempo abaixo de Rubi). |
| 3 | Tamanho do Fix | Fácil: 1 arquivo, **2 bugs**. Médio: 2 arquivos, **3 bugs**. Difícil: 3 ou mais arquivos em pastas, **5 bugs**. |
| 4 | Linhas elegíveis | Além do que a seção 10.4 exclui (vazias, comentários, chaves soltas, imports), ficam de fora as linhas que abrem ou fecham bloco e as continuações de expressão (`FixLineRules`). O gerador também descarta a linha cuja remoção quebra a sintaxe do arquivo: o bug vira "nada compila" em vez de uma linha a corrigir. |
| 5 | Linhas removidas | Saem do arquivo de vez (sem linha em branco no lugar). |
| 6 | Testes do projeto | Cada teste chama uma função exportada (`module.exports`) por um módulo do projeto. O harness de JavaScript ganhou o modo projeto: os arquivos vão pelo stdin e viram módulos com um `require` mínimo, dentro do mesmo `vm` e do mesmo limite de tempo. Os testes não saem do servidor: o jogador vê só quais passaram. |
| 7 | Rodada do Fix | Sem fila compartilhada: cada jogador tem no máximo um envio em validação, testado na hora. Cada envio roda todos os testes. O progresso é o número de bugs com todos os seus testes passando; o adversário recebe só esse número (evento `FixProgress`). Vence a rodada quem fizer **todos** os testes passarem primeiro. 10 minutos; ninguém terminou, troca o projeto com o tempo cheio. |
| 8 | Estoque de variantes | O `FixVariantJob` (Workers) mantém **3 variantes por projeto**, ao iniciar e a cada hora. Sem variante pronta, a partida gera uma na hora. Os desafios recentes do Fix guardam o **projeto**, não a variante, separados dos do Fit. |
| 9a | Style: envio | Um documento HTML só, com o CSS dentro de `<style>` (um editor). Cada jogador entrega uma vez, com confirmação. Depois de entregar, recebe o rascunho do adversário (`SpectateSnapshot`, a cada 3 s) até a avaliação. |
| 9b | Style: render | Playwright com Chromium headless, um contexto descartável por tela: sem JavaScript, offline e com toda requisição abortada (só `data:` passa), na largura e altura da tela. A prévia do front usa `iframe` com `sandbox` vazio e CSP sem rede nem script. |
| 9c | Style: nota | Comparação **pixel a pixel com tolerância** (seção 10.5): contam só os pixels com desenho (fora da cor de fundo da referência, no envio ou na referência); um pixel confere se há cor parecida (até 32 por canal) a até 2 pixels, nos dois sentidos. A nota é a fração que confere. O SSIM foi testado e descartado: tratava blocos lisos de cores diferentes como iguais, e uma página vazia passava de 50. |
| 9d | Style: avaliador fora do ar | A rodada fica sem nota e a tela é trocada com o tempo cheio. |
| 9e | Style: tempo | Pela liga da partida (Rubi 12, Ametista 15, Diamante 20, Cristal 25 minutos). As telas de Rubi e Ametista têm 480×360; as de Diamante e Cristal, 640×480. |
| 9 | Style: fim da rodada | Os dois enviaram: vence a maior nota (0 a 100); empate vai para quem enviou primeiro. Só um enviou até o fim do tempo: ele vence se a nota contra a referência for **≥ 50**; abaixo disso, a tela é trocada. Ninguém enviou: a tela é trocada com o tempo cheio. |
| 10 | Pets | 15 pets no catálogo, com cuidado. Fome e felicidade de 0 a 100, começam em 100 e caem **2 pontos por hora** (calculado na leitura, sem job). **Alimentar**: +40 de fome, 5 de ouro. **Brincar**: +30 de felicidade, grátis, uma vez por hora. O pet nunca morre; abaixo de 30 fica triste no mapa. Sem efeito no jogo. |
| 11 | Navegação | A barra lateral fica com **Home (Masmorra), Arena, Mapa e Ajustes**. Academia, Taberna, Oficina e Veterinário abrem pelas portas do mapa; as Ligas, pelo link da Arena. Biblioteca e Casa mostram "em breve". |
| 10a | Pets: queda | A queda conta por hora inteira desde o último marco; cuidar avança o marco só pelas horas já cobradas, para cuidar várias vezes não atrasar a queda. Pet comprado antes desta fase é "adotado" (fome e felicidade cheias) na primeira leitura. Alimentar lança `PetFood` no livro-razão. |
| 10b | Pets: catálogo | Os 10 pets novos (ids 18 a 27): três comuns, dois incomuns e dois raros em ouro; um épico, um lendário e um mítico em joias. |
| 11a | Mapa | Phaser 3 (3.90), carregado sob demanda só na rota `/mundo`. O movimento é calculado na grade isométrica, e a colisão consulta a camada `colisao` (a física Arcade não trata mapas isométricos). Paredes e objetos `elevados` viram sprites ordenados pela altura. Arte que falta vira provisória no mesmo formato (`docs/assets.md`). |
| 11b | Taberna | `WorldHub` (`/hubs/world`): `JoinTavern`, `Move` (no máximo 10 por segundo, posição presa ao mapa de 20×15 tiles) e `LeaveTavern`; eventos `PlayerJoined`, `PlayerMoved` e `PlayerLeft`. Presença em memória, uma instância; várias abas do mesmo jogador contam como uma entrada. |
| 12 | Ferramenta de teste | `POST /api/v1/dev/players/league` (só Development e Testing) coloca o jogador logado direto numa divisão, para testar Fix e Style sem subir de liga. |
