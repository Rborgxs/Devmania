using System;
using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace DevMania.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class Fase5aFix : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "DuelProblemId",
                table: "RecentChallenges",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<int>(
                name: "FixProjectId",
                table: "RecentChallenges",
                type: "int",
                nullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "DuelProblemId",
                table: "MatchRounds",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<int>(
                name: "FixVariantId",
                table: "MatchRounds",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "FixProjects",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false),
                    Description = table.Column<string>(type: "text", nullable: false),
                    Difficulty = table.Column<int>(type: "int", nullable: false),
                    League = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FixProjects", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "FixProjectFiles",
                columns: table => new
                {
                    ProjectId = table.Column<int>(type: "int", nullable: false),
                    Path = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false),
                    Content = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FixProjectFiles", x => new { x.ProjectId, x.Path });
                    table.ForeignKey(
                        name: "FK_FixProjectFiles_FixProjects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "FixProjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "FixProjectTests",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    ProjectId = table.Column<int>(type: "int", nullable: false),
                    Order = table.Column<int>(type: "int", nullable: false),
                    Module = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false),
                    FunctionName = table.Column<string>(type: "varchar(80)", maxLength: 80, nullable: false),
                    InputJson = table.Column<string>(type: "text", nullable: false),
                    ExpectedJson = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FixProjectTests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FixProjectTests_FixProjects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "FixProjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "FixVariants",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    ProjectId = table.Column<int>(type: "int", nullable: false),
                    Difficulty = table.Column<int>(type: "int", nullable: false),
                    BugsJson = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime(6)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FixVariants", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FixVariants_FixProjects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "FixProjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.InsertData(
                table: "FixProjects",
                columns: new[] { "Id", "Description", "Difficulty", "League", "Title" },
                values: new object[,]
                {
                    { 1, "O inventário guarda a quantidade de cada item. Faltam linhas em quem adiciona, remove, soma e acha o item mais comum.", 1, 3, "Inventário do aventureiro" },
                    { 2, "Cálculo do dano de um golpe com defesa, elemento, fraqueza e crítico. Alguns passos da conta sumiram.", 1, 3, "Calculadora de dano" },
                    { 3, "O placar soma os pontos de cada jogador e monta o ranking. Linhas importantes foram apagadas.", 1, 3, "Placar do torneio" },
                    { 4, "O carrinho da loja usa a tabela de preços para somar, aplicar desconto por volume e cupom.", 2, 3, "Loja do ferreiro" },
                    { 5, "As missões concluídas rendem ouro conforme a dificuldade e o nível do herói. A conta da recompensa e a lista de missões estão quebradas.", 2, 3, "Missões da guilda" },
                    { 6, "A grade da masmorra diz onde dá para andar, e a busca em largura acha o menor caminho. Partes da grade e da busca sumiram.", 2, 3, "Mapa da masmorra" },
                    { 7, "O herói enfrenta um monstro em turnos, com dados previsíveis por semente. Faltam linhas nos dados, no personagem e no combate.", 3, 3, "Sistema de batalha" },
                    { 8, "Contas, transferências e o extrato do banco. Linhas sumiram das três partes do sistema.", 3, 3, "Banco do reino" },
                    { 9, "A agenda do quartel encaixa treinos sem conflito de horário e acha o próximo horário livre. Faltam linhas nas datas, nas regras e na agenda.", 3, 3, "Agenda de treinos" }
                });

            migrationBuilder.InsertData(
                table: "FixProjectFiles",
                columns: new[] { "Path", "ProjectId", "Content" },
                values: new object[,]
                {
                    { "inventario.js", 1, "// Inventário: um objeto { nomeDoItem: quantidade }.\nfunction adicionarItem(inventario, item, quantidade) {\n  const novo = Object.assign({}, inventario);\n  const atual = novo[item] || 0;\n  novo[item] = atual + quantidade;\n  return novo;\n}\n\nfunction removerItem(inventario, item, quantidade) {\n  const novo = Object.assign({}, inventario);\n  const restante = (novo[item] || 0) - quantidade;\n  delete novo[item];\n  if (restante > 0) novo[item] = restante;\n  return novo;\n}\n\nfunction totalItens(inventario) {\n  let total = 0;\n  for (const qtd of Object.values(inventario)) total += qtd;\n  return total;\n}\n\nfunction itemMaisComum(inventario) {\n  let melhor = null;\n  let maior = 0;\n  for (const [item, qtd] of Object.entries(inventario)) {\n    if (qtd > maior) melhor = item;\n    if (qtd > maior) maior = qtd;\n  }\n  return melhor;\n}\n\nmodule.exports = { adicionarItem, removerItem, totalItens, itemMaisComum };\n" },
                    { "dano.js", 2, "// Dano de um golpe. Todos os resultados são inteiros.\nconst MULTIPLICADOR_ELEMENTO = { fogo: 1.5, gelo: 1.2, neutro: 1 };\n\nfunction danoBase(ataque, defesa) {\n  const bruto = ataque - defesa / 2;\n  return Math.max(1, Math.floor(bruto));\n}\n\nfunction multiplicador(elemento, fraqueza) {\n  const base = MULTIPLICADOR_ELEMENTO[elemento] || 1;\n  if (elemento === fraqueza) return base * 2;\n  return base;\n}\n\nfunction danoFinal(ataque, defesa, elemento, fraqueza, critico) {\n  let dano = danoBase(ataque, defesa);\n  dano = dano * multiplicador(elemento, fraqueza);\n  if (critico) dano = dano * 1.5;\n  return Math.round(dano);\n}\n\nfunction golpesParaDerrotar(vida, danoPorGolpe) {\n  if (danoPorGolpe <= 0) return -1;\n  return Math.ceil(vida / danoPorGolpe);\n}\n\nmodule.exports = { danoBase, multiplicador, danoFinal, golpesParaDerrotar };\n" },
                    { "placar.js", 3, "// Placar: lista de [jogador, pontos].\nfunction registrar(placar, jogador, pontos) {\n  const copia = placar.map((linha) => linha.slice());\n  const linha = copia.find((l) => l[0] === jogador);\n  if (!linha) copia.push([jogador, 0]);\n  const alvo = copia.find((l) => l[0] === jogador);\n  alvo[1] += pontos;\n  return copia;\n}\n\nfunction ranking(placar) {\n  const copia = placar.slice();\n  copia.sort((a, b) => b[1] - a[1] || a[0].localeCompare(b[0]));\n  return copia;\n}\n\nfunction lider(placar) {\n  if (placar.length === 0) return null;\n  const ordenado = ranking(placar);\n  return ordenado[0][0];\n}\n\nfunction pontosDe(placar, jogador) {\n  const linha = placar.find((l) => l[0] === jogador);\n  return linha ? linha[1] : 0;\n}\n\nmodule.exports = { registrar, ranking, lider, pontosDe };\n" },
                    { "carrinho.js", 4, "const { precoDe, comDesconto } = require('./precos');\n\nfunction subtotal(itens) {\n  let total = 0;\n  for (const [nome, quantidade] of itens) total += precoDe(nome) * quantidade;\n  return total;\n}\n\nfunction descontoPorVolume(quantidadeTotal) {\n  if (quantidadeTotal >= 10) return 15;\n  if (quantidadeTotal >= 5) return 10;\n  return 0;\n}\n\nfunction total(itens, cupom) {\n  const quantidade = itens.reduce((soma, item) => soma + item[1], 0);\n  let valor = comDesconto(subtotal(itens), descontoPorVolume(quantidade));\n  if (cupom === 'FORJA10') valor = valor - 10;\n  return Math.max(0, valor);\n}\n\nmodule.exports = { subtotal, descontoPorVolume, total };\n" },
                    { "precos.js", 4, "// Tabela de preços do ferreiro, em ouro.\nconst TABELA = { espada: 120, escudo: 80, elmo: 60, botas: 40 };\n\nfunction precoDe(item) {\n  const preco = TABELA[item];\n  return preco === undefined ? 0 : preco;\n}\n\nfunction comDesconto(preco, porcento) {\n  const desconto = Math.floor((preco * porcento) / 100);\n  return preco - desconto;\n}\n\nmodule.exports = { precoDe, comDesconto };\n" },
                    { "missoes.js", 5, "const { recompensa } = require('./recompensas');\n\n// Missão: [titulo, dificuldade, concluida].\nfunction concluir(missoes, titulo) {\n  const copia = missoes.map((m) => m.slice());\n  const alvo = copia.find((m) => m[0] === titulo);\n  if (alvo) alvo[2] = true;\n  return copia;\n}\n\nfunction pendentes(missoes) {\n  const abertas = missoes.filter((m) => !m[2]);\n  return abertas.map((m) => m[0]);\n}\n\nfunction ouroGanho(missoes, nivelDoHeroi) {\n  let total = 0;\n  for (const missao of missoes) if (missao[2]) total += recompensa(missao[1], nivelDoHeroi);\n  return total;\n}\n\nmodule.exports = { concluir, pendentes, ouroGanho };\n" },
                    { "recompensas.js", 5, "// Ouro de uma missão pela dificuldade e pelo nível do herói.\nconst BASE = { facil: 10, media: 25, dificil: 60 };\n\nfunction recompensa(dificuldade, nivelDoHeroi) {\n  const base = BASE[dificuldade] || 0;\n  const bonusNivel = Math.floor(nivelDoHeroi / 5) * 5;\n  const penalidade = nivelDoHeroi >= 20 && dificuldade === 'facil' ? base / 2 : 0;\n  return base + bonusNivel - penalidade;\n}\n\nfunction melhorMissao(dificuldades, nivelDoHeroi) {\n  let melhor = null;\n  let maior = -1;\n  for (const d of dificuldades) {\n    const valor = recompensa(d, nivelDoHeroi);\n    if (valor > maior) melhor = d;\n    if (valor > maior) maior = valor;\n  }\n  return melhor;\n}\n\nmodule.exports = { recompensa, melhorMissao };\n" },
                    { "caminho.js", 6, "const { livre, vizinhos } = require('./grade');\n\n// Menor número de passos de inicio até fim, ou -1 se não houver caminho.\nfunction menorCaminho(grade, inicio, fim) {\n  if (!livre(grade, inicio[0], inicio[1])) return -1;\n  const fila = [[inicio[0], inicio[1], 0]];\n  const visitados = new Set([String(inicio)]);\n  while (fila.length > 0) {\n    const [linha, coluna, distancia] = fila.shift();\n    if (linha === fim[0] && coluna === fim[1]) return distancia;\n    for (const vizinho of vizinhos(grade, linha, coluna)) {\n      const chave = String(vizinho);\n      if (visitados.has(chave)) continue;\n      visitados.add(chave);\n      fila.push([vizinho[0], vizinho[1], distancia + 1]);\n    }\n  }\n  return -1;\n}\n\nmodule.exports = { menorCaminho };\n" },
                    { "grade.js", 6, "// Grade: lista de textos; '#' é parede e '.' é chão.\nfunction dentro(grade, linha, coluna) {\n  if (linha < 0 || coluna < 0) return false;\n  if (linha >= grade.length) return false;\n  return coluna < grade[linha].length;\n}\n\nfunction livre(grade, linha, coluna) {\n  if (!dentro(grade, linha, coluna)) return false;\n  return grade[linha][coluna] !== '#';\n}\n\nfunction vizinhos(grade, linha, coluna) {\n  const passos = [[-1, 0], [1, 0], [0, -1], [0, 1]];\n  const resultado = [];\n  for (const [dl, dc] of passos) if (livre(grade, linha + dl, coluna + dc)) resultado.push([linha + dl, coluna + dc]);\n  return resultado;\n}\n\nmodule.exports = { dentro, livre, vizinhos };\n" },
                    { "src/combate.js", 7, "const { receberDano, estaVivo } = require('./personagem');\nconst { criarDado } = require('./util/dados');\n\nfunction calcularDano(atacante, defensor, rolagem) {\n  const base = atacante[3] - defensor[4];\n  const dano = Math.max(1, base + rolagem);\n  return rolagem === 6 ? dano * 2 : dano;\n}\n\nfunction turno(atacante, defensor, rolar) {\n  const rolagem = rolar(6);\n  const dano = calcularDano(atacante, defensor, rolagem);\n  return receberDano(defensor, dano);\n}\n\nfunction batalhar(heroi, monstro, semente) {\n  const rolar = criarDado(semente);\n  let a = heroi;\n  let b = monstro;\n  let rodadas = 0;\n  while (estaVivo(a) && estaVivo(b) && rodadas < 100) {\n    b = turno(a, b, rolar);\n    if (estaVivo(b)) a = turno(b, a, rolar);\n    rodadas++;\n  }\n  return [estaVivo(a) ? a[0] : b[0], rodadas];\n}\n\nmodule.exports = { calcularDano, turno, batalhar };\n" },
                    { "src/personagem.js", 7, "// Personagem: [nome, vida, vidaMaxima, ataque, defesa].\nfunction receberDano(personagem, dano) {\n  const copia = personagem.slice();\n  copia[1] = Math.max(0, copia[1] - dano);\n  return copia;\n}\n\nfunction curar(personagem, quantidade) {\n  const copia = personagem.slice();\n  copia[1] = Math.min(copia[2], copia[1] + quantidade);\n  return copia;\n}\n\nfunction estaVivo(personagem) {\n  return personagem[1] > 0;\n}\n\nmodule.exports = { receberDano, curar, estaVivo };\n" },
                    { "src/util/dados.js", 7, "// Dado previsível (gerador linear congruente): a mesma semente dá sempre os mesmos números.\nfunction criarDado(semente) {\n  let estado = semente;\n  return function rolar(lados) {\n    estado = (estado * 1103515245 + 12345) % 2147483648;\n    return (estado % lados) + 1;\n  };\n}\n\nfunction rolagens(semente, lados, vezes) {\n  const rolar = criarDado(semente);\n  const resultado = [];\n  for (let i = 0; i < vezes; i++) resultado.push(rolar(lados));\n  return resultado;\n}\n\nmodule.exports = { criarDado, rolagens };\n" },
                    { "src/conta.js", 8, "// Conta: [titular, saldo, historico], com o histórico em [tipo, valor].\nfunction depositar(conta, valor) {\n  const historico = conta[2].concat([['deposito', valor]]);\n  const saldo = conta[1] + valor;\n  return [conta[0], saldo, historico];\n}\n\nfunction sacar(conta, valor) {\n  const historico = conta[2].concat([['saque', valor]]);\n  const saldo = conta[1] - valor;\n  return [conta[0], saldo, historico];\n}\n\nfunction podeSacar(conta, valor) {\n  return valor > 0 && valor <= conta[1];\n}\n\nmodule.exports = { depositar, sacar, podeSacar };\n" },
                    { "src/relatorios/extrato.js", 8, "function totalPorTipo(conta, tipo) {\n  let total = 0;\n  for (const [t, valor] of conta[2]) if (t === tipo) total += valor;\n  return total;\n}\n\nfunction resumo(conta) {\n  const entradas = totalPorTipo(conta, 'deposito');\n  const saidas = totalPorTipo(conta, 'saque');\n  return [conta[0], entradas, saidas, conta[1]];\n}\n\nfunction juros(saldo, taxaPorMes, meses) {\n  let valor = saldo;\n  for (let i = 0; i < meses; i++) valor = Math.floor((valor * (100 + taxaPorMes)) / 100);\n  return valor;\n}\n\nmodule.exports = { totalPorTipo, resumo, juros };\n" },
                    { "src/transacoes.js", 8, "const { depositar, sacar, podeSacar } = require('./conta');\n\nfunction aplicar(conta, operacoes) {\n  let atual = conta;\n  for (const [tipo, valor] of operacoes) atual = tipo === 'deposito' ? depositar(atual, valor) : sacar(atual, valor);\n  return atual;\n}\n\nfunction transferir(origem, destino, valor) {\n  if (!podeSacar(origem, valor)) return [origem, destino];\n  const novaOrigem = sacar(origem, valor);\n  const novoDestino = depositar(destino, valor);\n  return [novaOrigem, novoDestino];\n}\n\nmodule.exports = { aplicar, transferir };\n" },
                    { "src/agenda.js", 9, "const { paraMinutos, paraHorario } = require('./datas');\nconst { conflitam } = require('./regras/conflitos');\n\nfunction podeAgendar(agenda, treino) {\n  return agenda.every((outro) => !conflitam(outro, treino));\n}\n\nfunction agendar(agenda, treino) {\n  if (!podeAgendar(agenda, treino)) return agenda;\n  const nova = agenda.concat([treino]);\n  nova.sort((a, b) => paraMinutos(a[1]) - paraMinutos(b[1]));\n  return nova;\n}\n\nfunction proximoHorarioLivre(agenda, duracao, aPartirDe) {\n  let inicio = paraMinutos(aPartirDe);\n  while (inicio + duracao <= 24 * 60) {\n    const candidato = ['?', paraHorario(inicio), duracao];\n    if (podeAgendar(agenda, candidato)) return paraHorario(inicio);\n    inicio += 15;\n  }\n  return null;\n}\n\nfunction minutosTreinados(agenda) {\n  return agenda.reduce((total, treino) => total + treino[2], 0);\n}\n\nmodule.exports = { podeAgendar, agendar, proximoHorarioLivre, minutosTreinados };\n" },
                    { "src/datas.js", 9, "// Horários no formato \"HH:MM\".\nfunction paraMinutos(horario) {\n  const partes = horario.split(':').map(Number);\n  return partes[0] * 60 + partes[1];\n}\n\nfunction paraHorario(totalMinutos) {\n  const horas = Math.floor(totalMinutos / 60);\n  const minutos = totalMinutos % 60;\n  return String(horas).padStart(2, '0') + ':' + String(minutos).padStart(2, '0');\n}\n\nmodule.exports = { paraMinutos, paraHorario };\n" },
                    { "src/regras/conflitos.js", 9, "const { paraMinutos } = require('../datas');\n\n// Treino: [nome, inicio \"HH:MM\", duracao em minutos].\nfunction intervalo(treino) {\n  const inicio = paraMinutos(treino[1]);\n  return [inicio, inicio + treino[2]];\n}\n\nfunction conflitam(a, b) {\n  const [ia, fa] = intervalo(a);\n  const [ib, fb] = intervalo(b);\n  return ia < fb && ib < fa;\n}\n\nmodule.exports = { intervalo, conflitam };\n" }
                });

            migrationBuilder.InsertData(
                table: "FixProjectTests",
                columns: new[] { "Id", "ExpectedJson", "FunctionName", "InputJson", "Module", "Order", "ProjectId" },
                values: new object[,]
                {
                    { 101, "{\n            \"poção\": 2\n          }", "adicionarItem", "[\n            {},\n            \"poção\",\n            2\n          ]", "inventario.js", 1, 1 },
                    { 102, "{\n            \"poção\": 5,\n            \"corda\": 3\n          }", "adicionarItem", "[\n            {\n              \"poção\": 1,\n              \"corda\": 3\n            },\n            \"poção\",\n            4\n          ]", "inventario.js", 2, 1 },
                    { 103, "{\n            \"flecha\": 6\n          }", "removerItem", "[\n            {\n              \"flecha\": 10\n            },\n            \"flecha\",\n            4\n          ]", "inventario.js", 3, 1 },
                    { 104, "{\n            \"arco\": 1\n          }", "removerItem", "[\n            {\n              \"flecha\": 3,\n              \"arco\": 1\n            },\n            \"flecha\",\n            3\n          ]", "inventario.js", 4, 1 },
                    { 105, "10", "totalItens", "[\n            {\n              \"flecha\": 3,\n              \"arco\": 1,\n              \"poção\": 6\n            }\n          ]", "inventario.js", 5, 1 },
                    { 106, "0", "totalItens", "[\n            {}\n          ]", "inventario.js", 6, 1 },
                    { 107, "\"poção\"", "itemMaisComum", "[\n            {\n              \"flecha\": 3,\n              \"arco\": 1,\n              \"poção\": 6\n            }\n          ]", "inventario.js", 7, 1 },
                    { 108, "null", "itemMaisComum", "[\n            {}\n          ]", "inventario.js", 8, 1 },
                    { 201, "25", "danoBase", "[\n            30,\n            10\n          ]", "dano.js", 1, 2 },
                    { 202, "1", "danoBase", "[\n            5,\n            40\n          ]", "dano.js", 2, 2 },
                    { 203, "1.5", "multiplicador", "[\n            \"fogo\",\n            \"gelo\"\n          ]", "dano.js", 3, 2 },
                    { 204, "2.4", "multiplicador", "[\n            \"gelo\",\n            \"gelo\"\n          ]", "dano.js", 4, 2 },
                    { 205, "38", "danoFinal", "[\n            30,\n            10,\n            \"fogo\",\n            \"gelo\",\n            false\n          ]", "dano.js", 5, 2 },
                    { 206, "90", "danoFinal", "[\n            30,\n            10,\n            \"gelo\",\n            \"gelo\",\n            true\n          ]", "dano.js", 6, 2 },
                    { 207, "4", "golpesParaDerrotar", "[\n            100,\n            30\n          ]", "dano.js", 7, 2 },
                    { 208, "-1", "golpesParaDerrotar", "[\n            100,\n            0\n          ]", "dano.js", 8, 2 },
                    { 301, "[\n            [\n              \"Ana\",\n              10\n            ]\n          ]", "registrar", "[\n            [],\n            \"Ana\",\n            10\n          ]", "placar.js", 1, 3 },
                    { 302, "[\n            [\n              \"Ana\",\n              10\n            ],\n            [\n              \"Bia\",\n              11\n            ]\n          ]", "registrar", "[\n            [\n              [\n                \"Ana\",\n                10\n              ],\n              [\n                \"Bia\",\n                4\n              ]\n            ],\n            \"Bia\",\n            7\n          ]", "placar.js", 2, 3 },
                    { 303, "[\n            [\n              \"Ana\",\n              10\n            ],\n            [\n              \"Bia\",\n              5\n            ],\n            [\n              \"Caio\",\n              5\n            ]\n          ]", "ranking", "[\n            [\n              [\n                \"Caio\",\n                5\n              ],\n              [\n                \"Ana\",\n                10\n              ],\n              [\n                \"Bia\",\n                5\n              ]\n            ]\n          ]", "placar.js", 3, 3 },
                    { 304, "\"Ana\"", "lider", "[\n            [\n              [\n                \"Caio\",\n                5\n              ],\n              [\n                \"Ana\",\n                10\n              ],\n              [\n                \"Bia\",\n                5\n              ]\n            ]\n          ]", "placar.js", 4, 3 },
                    { 305, "null", "lider", "[\n            []\n          ]", "placar.js", 5, 3 },
                    { 306, "10", "pontosDe", "[\n            [\n              [\n                \"Ana\",\n                10\n              ]\n            ],\n            \"Ana\"\n          ]", "placar.js", 6, 3 },
                    { 307, "0", "pontosDe", "[\n            [\n              [\n                \"Ana\",\n                10\n              ]\n            ],\n            \"Zé\"\n          ]", "placar.js", 7, 3 },
                    { 401, "120", "precoDe", "[\n            \"espada\"\n          ]", "precos.js", 1, 4 },
                    { 402, "0", "precoDe", "[\n            \"martelo\"\n          ]", "precos.js", 2, 4 },
                    { 403, "180", "comDesconto", "[\n            200,\n            10\n          ]", "precos.js", 3, 4 },
                    { 404, "200", "subtotal", "[\n            [\n              [\n                \"espada\",\n                1\n              ],\n              [\n                \"botas\",\n                2\n              ]\n            ]\n          ]", "carrinho.js", 4, 4 },
                    { 405, "15", "descontoPorVolume", "[\n            12\n          ]", "carrinho.js", 5, 4 },
                    { 406, "10", "descontoPorVolume", "[\n            6\n          ]", "carrinho.js", 6, 4 },
                    { 407, "0", "descontoPorVolume", "[\n            2\n          ]", "carrinho.js", 7, 4 },
                    { 408, "270", "total", "[\n            [\n              [\n                \"elmo\",\n                5\n              ]\n            ],\n            \"\"\n          ]", "carrinho.js", 8, 4 },
                    { 409, "110", "total", "[\n            [\n              [\n                \"espada\",\n                1\n              ]\n            ],\n            \"FORJA10\"\n          ]", "carrinho.js", 9, 4 },
                    { 410, "466", "total", "[\n            [\n              [\n                \"botas\",\n                10\n              ],\n              [\n                \"escudo\",\n                2\n              ]\n            ],\n            \"FORJA10\"\n          ]", "carrinho.js", 10, 4 },
                    { 501, "30", "recompensa", "[\n            \"media\",\n            7\n          ]", "recompensas.js", 1, 5 },
                    { 502, "25", "recompensa", "[\n            \"facil\",\n            22\n          ]", "recompensas.js", 2, 5 },
                    { 503, "0", "recompensa", "[\n            \"lendaria\",\n            3\n          ]", "recompensas.js", 3, 5 },
                    { 504, "\"dificil\"", "melhorMissao", "[\n            [\n              \"facil\",\n              \"dificil\",\n              \"media\"\n            ],\n            10\n          ]", "recompensas.js", 4, 5 },
                    { 505, "null", "melhorMissao", "[\n            [],\n            10\n          ]", "recompensas.js", 5, 5 },
                    { 506, "[\n            [\n              \"Lobos\",\n              \"facil\",\n              true\n            ],\n            [\n              \"Dragão\",\n              \"dificil\",\n              false\n            ]\n          ]", "concluir", "[\n            [\n              [\n                \"Lobos\",\n                \"facil\",\n                false\n              ],\n              [\n                \"Dragão\",\n                \"dificil\",\n                false\n              ]\n            ],\n            \"Lobos\"\n          ]", "missoes.js", 6, 5 },
                    { 507, "[\n            \"Dragão\"\n          ]", "pendentes", "[\n            [\n              [\n                \"Lobos\",\n                \"facil\",\n                true\n              ],\n              [\n                \"Dragão\",\n                \"dificil\",\n                false\n              ]\n            ]\n          ]", "missoes.js", 7, 5 },
                    { 508, "90", "ouroGanho", "[\n            [\n              [\n                \"Lobos\",\n                \"facil\",\n                true\n              ],\n              [\n                \"Dragão\",\n                \"dificil\",\n                true\n              ],\n              [\n                \"Ratos\",\n                \"facil\",\n                false\n              ]\n            ],\n            12\n          ]", "missoes.js", 8, 5 },
                    { 509, "0", "ouroGanho", "[\n            [\n              [\n                \"Ratos\",\n                \"facil\",\n                false\n              ]\n            ],\n            12\n          ]", "missoes.js", 9, 5 },
                    { 601, "true", "dentro", "[\n            [\n              \"...\",\n              \"...\"\n            ],\n            1,\n            2\n          ]", "grade.js", 1, 6 },
                    { 602, "false", "dentro", "[\n            [\n              \"...\",\n              \"...\"\n            ],\n            2,\n            0\n          ]", "grade.js", 2, 6 },
                    { 603, "false", "livre", "[\n            [\n              \".#.\",\n              \"...\"\n            ],\n            0,\n            1\n          ]", "grade.js", 3, 6 },
                    { 604, "[\n            [\n              2,\n              1\n            ],\n            [\n              1,\n              0\n            ],\n            [\n              1,\n              2\n            ]\n          ]", "vizinhos", "[\n            [\n              \".#.\",\n              \"...\",\n              \"...\"\n            ],\n            1,\n            1\n          ]", "grade.js", 4, 6 },
                    { 605, "5", "menorCaminho", "[\n            [\n              \"....\",\n              \".##.\",\n              \"....\"\n            ],\n            [\n              0,\n              0\n            ],\n            [\n              2,\n              3\n            ]\n          ]", "caminho.js", 5, 6 },
                    { 606, "-1", "menorCaminho", "[\n            [\n              \".#.\",\n              \"##.\",\n              \"...\"\n            ],\n            [\n              0,\n              0\n            ],\n            [\n              2,\n              2\n            ]\n          ]", "caminho.js", 6, 6 },
                    { 607, "-1", "menorCaminho", "[\n            [\n              \"#..\"\n            ],\n            [\n              0,\n              0\n            ],\n            [\n              0,\n              2\n            ]\n          ]", "caminho.js", 7, 6 },
                    { 608, "0", "menorCaminho", "[\n            [\n              \"..\",\n              \"..\"\n            ],\n            [\n              1,\n              1\n            ],\n            [\n              1,\n              1\n            ]\n          ]", "caminho.js", 8, 6 },
                    { 701, "[\n            4,\n            5,\n            1,\n            5,\n            3\n          ]", "rolagens", "[\n            42,\n            6,\n            5\n          ]", "src/util/dados.js", 1, 7 },
                    { 702, "[\n            17,\n            1,\n            1\n          ]", "rolagens", "[\n            7,\n            20,\n            3\n          ]", "src/util/dados.js", 2, 7 },
                    { 703, "[\n            \"Lia\",\n            18,\n            30,\n            8,\n            3\n          ]", "receberDano", "[\n            [\n              \"Lia\",\n              30,\n              30,\n              8,\n              3\n            ],\n            12\n          ]", "src/personagem.js", 3, 7 },
                    { 704, "[\n            \"Lia\",\n            0,\n            30,\n            8,\n            3\n          ]", "receberDano", "[\n            [\n              \"Lia\",\n              5,\n              30,\n              8,\n              3\n            ],\n            12\n          ]", "src/personagem.js", 4, 7 },
                    { 705, "[\n            \"Lia\",\n            30,\n            30,\n            8,\n            3\n          ]", "curar", "[\n            [\n              \"Lia\",\n              10,\n              30,\n              8,\n              3\n            ],\n            50\n          ]", "src/personagem.js", 5, 7 },
                    { 706, "false", "estaVivo", "[\n            [\n              \"Lia\",\n              0,\n              30,\n              8,\n              3\n            ]\n          ]", "src/personagem.js", 6, 7 },
                    { 707, "7", "calcularDano", "[\n            [\n              \"Lia\",\n              30,\n              30,\n              8,\n              3\n            ],\n            [\n              \"Orc\",\n              40,\n              40,\n              6,\n              5\n            ],\n            4\n          ]", "src/combate.js", 7, 7 },
                    { 708, "18", "calcularDano", "[\n            [\n              \"Lia\",\n              30,\n              30,\n              8,\n              3\n            ],\n            [\n              \"Orc\",\n              40,\n              40,\n              6,\n              5\n            ],\n            6\n          ]", "src/combate.js", 8, 7 },
                    { 709, "1", "calcularDano", "[\n            [\n              \"Lia\",\n              30,\n              30,\n              2,\n              3\n            ],\n            [\n              \"Golem\",\n              90,\n              90,\n              9,\n              9\n            ],\n            1\n          ]", "src/combate.js", 9, 7 },
                    { 710, "[\n            \"Orc\",\n            5\n          ]", "batalhar", "[\n            [\n              \"Lia\",\n              30,\n              30,\n              8,\n              3\n            ],\n            [\n              \"Orc\",\n              40,\n              40,\n              6,\n              5\n            ],\n            42\n          ]", "src/combate.js", 10, 7 },
                    { 711, "[\n            \"Golem\",\n            4\n          ]", "batalhar", "[\n            [\n              \"Lia\",\n              30,\n              30,\n              8,\n              3\n            ],\n            [\n              \"Golem\",\n              90,\n              90,\n              9,\n              9\n            ],\n            7\n          ]", "src/combate.js", 11, 7 },
                    { 801, "[\n            \"Rui\",\n            150,\n            [\n              [\n                \"deposito\",\n                50\n              ]\n            ]\n          ]", "depositar", "[\n            [\n              \"Rui\",\n              100,\n              []\n            ],\n            50\n          ]", "src/conta.js", 1, 8 },
                    { 802, "[\n            \"Rui\",\n            70,\n            [\n              [\n                \"deposito\",\n                100\n              ],\n              [\n                \"saque\",\n                30\n              ]\n            ]\n          ]", "sacar", "[\n            [\n              \"Rui\",\n              100,\n              [\n                [\n                  \"deposito\",\n                  100\n                ]\n              ]\n            ],\n            30\n          ]", "src/conta.js", 2, 8 },
                    { 803, "false", "podeSacar", "[\n            [\n              \"Rui\",\n              100,\n              []\n            ],\n            150\n          ]", "src/conta.js", 3, 8 },
                    { 804, "true", "podeSacar", "[\n            [\n              \"Rui\",\n              100,\n              []\n            ],\n            100\n          ]", "src/conta.js", 4, 8 },
                    { 805, "[\n            \"Rui\",\n            55,\n            [\n              [\n                \"deposito\",\n                80\n              ],\n              [\n                \"saque\",\n                30\n              ],\n              [\n                \"deposito\",\n                5\n              ]\n            ]\n          ]", "aplicar", "[\n            [\n              \"Rui\",\n              0,\n              []\n            ],\n            [\n              [\n                \"deposito\",\n                80\n              ],\n              [\n                \"saque\",\n                30\n              ],\n              [\n                \"deposito\",\n                5\n              ]\n            ]\n          ]", "src/transacoes.js", 5, 8 },
                    { 806, "[\n            [\n              \"Rui\",\n              40,\n              [\n                [\n                  \"saque\",\n                  60\n                ]\n              ]\n            ],\n            [\n              \"Eva\",\n              70,\n              [\n                [\n                  \"deposito\",\n                  60\n                ]\n              ]\n            ]\n          ]", "transferir", "[\n            [\n              \"Rui\",\n              100,\n              []\n            ],\n            [\n              \"Eva\",\n              10,\n              []\n            ],\n            60\n          ]", "src/transacoes.js", 6, 8 },
                    { 807, "[\n            [\n              \"Rui\",\n              100,\n              []\n            ],\n            [\n              \"Eva\",\n              10,\n              []\n            ]\n          ]", "transferir", "[\n            [\n              \"Rui\",\n              100,\n              []\n            ],\n            [\n              \"Eva\",\n              10,\n              []\n            ],\n            500\n          ]", "src/transacoes.js", 7, 8 },
                    { 808, "[\n            \"Eva\",\n            85,\n            30,\n            55\n          ]", "resumo", "[\n            [\n              \"Eva\",\n              55,\n              [\n                [\n                  \"deposito\",\n                  80\n                ],\n                [\n                  \"saque\",\n                  30\n                ],\n                [\n                  \"deposito\",\n                  5\n                ]\n              ]\n            ]\n          ]", "src/relatorios/extrato.js", 8, 8 },
                    { 809, "30", "totalPorTipo", "[\n            [\n              \"Eva\",\n              55,\n              [\n                [\n                  \"deposito\",\n                  80\n                ],\n                [\n                  \"saque\",\n                  30\n                ]\n              ]\n            ],\n            \"saque\"\n          ]", "src/relatorios/extrato.js", 9, 8 },
                    { 810, "1331", "juros", "[\n            1000,\n            10,\n            3\n          ]", "src/relatorios/extrato.js", 10, 8 },
                    { 811, "1000", "juros", "[\n            1000,\n            10,\n            0\n          ]", "src/relatorios/extrato.js", 11, 8 },
                    { 901, "465", "paraMinutos", "[\n            \"07:45\"\n          ]", "src/datas.js", 1, 9 },
                    { 902, "\"09:05\"", "paraHorario", "[\n            545\n          ]", "src/datas.js", 2, 9 },
                    { 903, "[\n            510,\n            555\n          ]", "intervalo", "[\n            [\n              \"Espada\",\n              \"08:30\",\n              45\n            ]\n          ]", "src/regras/conflitos.js", 3, 9 },
                    { 904, "true", "conflitam", "[\n            [\n              \"Espada\",\n              \"08:00\",\n              60\n            ],\n            [\n              \"Arco\",\n              \"08:30\",\n              30\n            ]\n          ]", "src/regras/conflitos.js", 4, 9 },
                    { 905, "false", "conflitam", "[\n            [\n              \"Espada\",\n              \"08:00\",\n              60\n            ],\n            [\n              \"Arco\",\n              \"09:00\",\n              30\n            ]\n          ]", "src/regras/conflitos.js", 5, 9 },
                    { 906, "[\n            [\n              \"Arco\",\n              \"07:00\",\n              60\n            ],\n            [\n              \"Espada\",\n              \"09:00\",\n              60\n            ]\n          ]", "agendar", "[\n            [\n              [\n                \"Espada\",\n                \"09:00\",\n                60\n              ]\n            ],\n            [\n              \"Arco\",\n              \"07:00\",\n              60\n            ]\n          ]", "src/agenda.js", 6, 9 },
                    { 907, "[\n            [\n              \"Espada\",\n              \"09:00\",\n              60\n            ]\n          ]", "agendar", "[\n            [\n              [\n                \"Espada\",\n                \"09:00\",\n                60\n              ]\n            ],\n            [\n              \"Arco\",\n              \"09:30\",\n              30\n            ]\n          ]", "src/agenda.js", 7, 9 },
                    { 908, "\"09:30\"", "proximoHorarioLivre", "[\n            [\n              [\n                \"Espada\",\n                \"08:00\",\n                60\n              ],\n              [\n                \"Arco\",\n                \"09:00\",\n                30\n              ]\n            ],\n            45,\n            \"08:15\"\n          ]", "src/agenda.js", 8, 9 },
                    { 909, "null", "proximoHorarioLivre", "[\n            [\n              [\n                \"Vigília\",\n                \"00:00\",\n                1440\n              ]\n            ],\n            30,\n            \"06:00\"\n          ]", "src/agenda.js", 9, 9 },
                    { 910, "90", "minutosTreinados", "[\n            [\n              [\n                \"Espada\",\n                \"08:00\",\n                60\n              ],\n              [\n                \"Arco\",\n                \"09:00\",\n                30\n              ]\n            ]\n          ]", "src/agenda.js", 10, 9 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_RecentChallenges_FixProjectId",
                table: "RecentChallenges",
                column: "FixProjectId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_RecentChallenges_Challenge",
                table: "RecentChallenges",
                sql: "(`DuelProblemId` IS NOT NULL) + (`FixProjectId` IS NOT NULL) = 1");

            migrationBuilder.CreateIndex(
                name: "IX_MatchRounds_FixVariantId",
                table: "MatchRounds",
                column: "FixVariantId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_MatchRounds_Challenge",
                table: "MatchRounds",
                sql: "(`DuelProblemId` IS NOT NULL) + (`FixVariantId` IS NOT NULL) = 1");

            migrationBuilder.CreateIndex(
                name: "IX_FixProjects_Difficulty_League",
                table: "FixProjects",
                columns: new[] { "Difficulty", "League" });

            migrationBuilder.CreateIndex(
                name: "IX_FixProjectTests_ProjectId_Order",
                table: "FixProjectTests",
                columns: new[] { "ProjectId", "Order" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FixVariants_ProjectId",
                table: "FixVariants",
                column: "ProjectId");

            migrationBuilder.AddForeignKey(
                name: "FK_MatchRounds_FixVariants_FixVariantId",
                table: "MatchRounds",
                column: "FixVariantId",
                principalTable: "FixVariants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RecentChallenges_FixProjects_FixProjectId",
                table: "RecentChallenges",
                column: "FixProjectId",
                principalTable: "FixProjects",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MatchRounds_FixVariants_FixVariantId",
                table: "MatchRounds");

            migrationBuilder.DropForeignKey(
                name: "FK_RecentChallenges_FixProjects_FixProjectId",
                table: "RecentChallenges");

            migrationBuilder.DropTable(
                name: "FixProjectFiles");

            migrationBuilder.DropTable(
                name: "FixProjectTests");

            migrationBuilder.DropTable(
                name: "FixVariants");

            migrationBuilder.DropTable(
                name: "FixProjects");

            migrationBuilder.DropIndex(
                name: "IX_RecentChallenges_FixProjectId",
                table: "RecentChallenges");

            migrationBuilder.DropCheckConstraint(
                name: "CK_RecentChallenges_Challenge",
                table: "RecentChallenges");

            migrationBuilder.DropIndex(
                name: "IX_MatchRounds_FixVariantId",
                table: "MatchRounds");

            migrationBuilder.DropCheckConstraint(
                name: "CK_MatchRounds_Challenge",
                table: "MatchRounds");

            migrationBuilder.DropColumn(
                name: "FixProjectId",
                table: "RecentChallenges");

            migrationBuilder.DropColumn(
                name: "FixVariantId",
                table: "MatchRounds");

            migrationBuilder.AlterColumn<int>(
                name: "DuelProblemId",
                table: "RecentChallenges",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.AlterColumn<int>(
                name: "DuelProblemId",
                table: "MatchRounds",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);
        }
    }
}
