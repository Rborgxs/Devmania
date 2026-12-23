using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DevMania.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class TreinoDicasAbandono : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Os valores de HintsJson têm as barras invertidas dobradas: o provedor MySQL não escapa \\ no SQL do UpdateData,
            // e o MySQL leria \\n e \\u00E1 como quebra de linha e "u00E1", deixando o JSON inválido.
            migrationBuilder.AddColumn<DateTime>(
                name: "AbandonedAt",
                table: "TrainingSessions",
                type: "datetime(6)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HintsJson",
                table: "TrainingProblems",
                type: "longtext",
                nullable: false);

            migrationBuilder.UpdateData(
                table: "TrainingProblems",
                keyColumn: "Id",
                keyValue: 1001,
                column: "HintsJson",
                value: "[\"Use uma vari\\\\u00E1vel para guardar o maior visto at\\\\u00E9 agora; Math.max(...nums) tamb\\\\u00E9m resolve.\",\"Um la\\\\u00E7o for...of passando por cada n\\\\u00FAmero, comparando com o maior guardado.\",\"let maior = nums[0];\\\\nfor (const n of nums) { if (n \\\\u003E maior) maior = n; }\\\\nreturn maior;\"]");

            migrationBuilder.UpdateData(
                table: "TrainingProblems",
                keyColumn: "Id",
                keyValue: 1002,
                column: "HintsJson",
                value: "[\"O operador % (resto) diz se \\\\u00E9 par: n % 2 === 0.\",\"Um acumulador come\\\\u00E7ando em 0 e um la\\\\u00E7o que soma s\\\\u00F3 quando a condi\\\\u00E7\\\\u00E3o \\\\u00E9 verdadeira.\",\"let soma = 0;\\\\nfor (const n of nums) { if (n % 2 === 0) soma \\\\u002B= n; }\\\\nreturn soma;\"]");

            migrationBuilder.UpdateData(
                table: "TrainingProblems",
                keyColumn: "Id",
                keyValue: 1003,
                column: "HintsJson",
                value: "[\"Reduza k com k % nums.length e use slice para cortar a lista.\",\"Duas fatias: os \\\\u00FAltimos k elementos e o resto, juntadas com concat ou spread.\",\"if (nums.length === 0) return [];\\\\nconst r = k % nums.length;\\\\nreturn [...nums.slice(nums.length - r), ...nums.slice(0, nums.length - r)];\"]");

            migrationBuilder.UpdateData(
                table: "TrainingProblems",
                keyColumn: "Id",
                keyValue: 1004,
                column: "HintsJson",
                value: "[\"Um Set remove os repetidos: [...new Set(nums)].\",\"Guarde dois valores (maior e segundo) e atualize os dois num \\\\u00FAnico la\\\\u00E7o, ignorando iguais.\",\"let a = -Infinity, b = -Infinity;\\\\nfor (const n of nums) {\\\\n  if (n \\\\u003E a) { b = a; a = n; } else if (n \\\\u003C a \\\\u0026\\\\u0026 n \\\\u003E b) b = n;\\\\n}\\\\nreturn b === -Infinity ? null : b;\"]");

            migrationBuilder.UpdateData(
                table: "TrainingProblems",
                keyColumn: "Id",
                keyValue: 1005,
                column: "HintsJson",
                value: "[\"Algoritmo de Kadane: em cada n\\\\u00FAmero, decida entre continuar o trecho ou come\\\\u00E7ar de novo.\",\"Duas vari\\\\u00E1veis: a melhor soma terminando aqui e a melhor soma geral, com Math.max.\",\"let atual = nums[0], melhor = nums[0];\\\\nfor (let i = 1; i \\\\u003C nums.length; i\\\\u002B\\\\u002B) {\\\\n  atual = Math.max(nums[i], atual \\\\u002B nums[i]);\\\\n  melhor = Math.max(melhor, atual);\\\\n}\\\\nreturn melhor;\"]");

            migrationBuilder.UpdateData(
                table: "TrainingProblems",
                keyColumn: "Id",
                keyValue: 1006,
                column: "HintsJson",
                value: "[\"Produtos de prefixo e de sufixo: o que vem antes de i vezes o que vem depois.\",\"Dois la\\\\u00E7os: um da esquerda para a direita enchendo a resposta, outro da direita para a esquerda multiplicando.\",\"const res = new Array(nums.length).fill(1);\\\\nlet esq = 1;\\\\nfor (let i = 0; i \\\\u003C nums.length; i\\\\u002B\\\\u002B) { res[i] = esq; esq *= nums[i]; }\\\\nlet dir = 1;\\\\nfor (let i = nums.length - 1; i \\\\u003E= 0; i--) { res[i] *= dir; dir *= nums[i]; }\\\\nreturn res;\"]");

            migrationBuilder.UpdateData(
                table: "TrainingProblems",
                keyColumn: "Id",
                keyValue: 1007,
                column: "HintsJson",
                value: "[\"toLowerCase() nos dois lados para n\\\\u00E3o diferenciar mai\\\\u00FAsculas.\",\"Um contador e um la\\\\u00E7o for...of pelas letras do texto.\",\"const alvo = letra.toLowerCase();\\\\nlet total = 0;\\\\nfor (const c of texto.toLowerCase()) if (c === alvo) total\\\\u002B\\\\u002B;\\\\nreturn total;\"]");

            migrationBuilder.UpdateData(
                table: "TrainingProblems",
                keyColumn: "Id",
                keyValue: 1008,
                column: "HintsJson",
                value: "[\"split(\\\\u0027\\\\u0027), reverse() e join(\\\\u0027\\\\u0027) fazem o trabalho.\",\"Transforme o texto em lista de letras, inverta a lista e junte de volta.\",\"return texto.split(\\\\u0027\\\\u0027).reverse().join(\\\\u0027\\\\u0027);\"]");

            migrationBuilder.UpdateData(
                table: "TrainingProblems",
                keyColumn: "Id",
                keyValue: 1009,
                column: "HintsJson",
                value: "[\"replace(/\\\\\\\\s/g, \\\\u0027\\\\u0027) tira os espa\\\\u00E7os; toLowerCase() iguala as letras.\",\"Ordene as letras dos dois textos e compare, ou conte as letras num objeto.\",\"const norm = t =\\\\u003E t.replace(/\\\\\\\\s/g, \\\\u0027\\\\u0027).toLowerCase().split(\\\\u0027\\\\u0027).sort().join(\\\\u0027\\\\u0027);\\\\nreturn norm(a) === norm(b);\"]");

            migrationBuilder.UpdateData(
                table: "TrainingProblems",
                keyColumn: "Id",
                keyValue: 1010,
                column: "HintsJson",
                value: "[\"Percorra com \\\\u00EDndice e compare cada letra com a anterior.\",\"Um contador da sequ\\\\u00EAncia atual; quando a letra muda, escreva a letra e (se \\\\u003E 1) a quantidade.\",\"let res = \\\\u0027\\\\u0027;\\\\nfor (let i = 0; i \\\\u003C texto.length; ) {\\\\n  let j = i;\\\\n  while (texto[j] === texto[i]) j\\\\u002B\\\\u002B;\\\\n  res \\\\u002B= texto[i] \\\\u002B (j - i \\\\u003E 1 ? j - i : \\\\u0027\\\\u0027);\\\\n  i = j;\\\\n}\\\\nreturn res;\"]");

            migrationBuilder.UpdateData(
                table: "TrainingProblems",
                keyColumn: "Id",
                keyValue: 1011,
                column: "HintsJson",
                value: "[\"Janela deslizante com um Map da \\\\u00FAltima posi\\\\u00E7\\\\u00E3o de cada caractere.\",\"Dois \\\\u00EDndices (in\\\\u00EDcio e fim da janela); ao repetir, o in\\\\u00EDcio pula para depois da repeti\\\\u00E7\\\\u00E3o.\",\"const ultimo = new Map();\\\\nlet inicio = 0, melhor = 0;\\\\nfor (let i = 0; i \\\\u003C texto.length; i\\\\u002B\\\\u002B) {\\\\n  if (ultimo.has(texto[i]) \\\\u0026\\\\u0026 ultimo.get(texto[i]) \\\\u003E= inicio) inicio = ultimo.get(texto[i]) \\\\u002B 1;\\\\n  ultimo.set(texto[i], i);\\\\n  melhor = Math.max(melhor, i - inicio \\\\u002B 1);\\\\n}\\\\nreturn melhor;\"]");

            migrationBuilder.UpdateData(
                table: "TrainingProblems",
                keyColumn: "Id",
                keyValue: 1012,
                column: "HintsJson",
                value: "[\"Expanda a partir do centro: cada letra (e cada par de letras) pode ser o meio do pal\\\\u00EDndromo.\",\"Uma fun\\\\u00E7\\\\u00E3o auxiliar que abre para os dois lados enquanto as pontas forem iguais; guarde o maior.\",\"let melhor = \\\\u0027\\\\u0027;\\\\nconst expandir = (e, d) =\\\\u003E {\\\\n  while (e \\\\u003E= 0 \\\\u0026\\\\u0026 d \\\\u003C texto.length \\\\u0026\\\\u0026 texto[e] === texto[d]) { e--; d\\\\u002B\\\\u002B; }\\\\n  const s = texto.slice(e \\\\u002B 1, d);\\\\n  if (s.length \\\\u003E melhor.length) melhor = s;\\\\n};\\\\nfor (let i = 0; i \\\\u003C texto.length; i\\\\u002B\\\\u002B) { expandir(i, i); expandir(i, i \\\\u002B 1); }\\\\nreturn melhor;\"]");

            migrationBuilder.UpdateData(
                table: "TrainingProblems",
                keyColumn: "Id",
                keyValue: 1013,
                column: "HintsJson",
                value: "[\"Um Set guarda o que j\\\\u00E1 apareceu; set.has(n) responde na hora.\",\"Um la\\\\u00E7o que, antes de guardar, pergunta se o n\\\\u00FAmero j\\\\u00E1 est\\\\u00E1 no Set.\",\"const vistos = new Set();\\\\nfor (const n of nums) { if (vistos.has(n)) return true; vistos.add(n); }\\\\nreturn false;\"]");

            migrationBuilder.UpdateData(
                table: "TrainingProblems",
                keyColumn: "Id",
                keyValue: 1014,
                column: "HintsJson",
                value: "[\"split(\\\\u0027 \\\\u0027) separa as palavras; um objeto (ou Map) conta cada uma.\",\"Conte num la\\\\u00E7o e, em outro, escolha a de maior contagem; s\\\\u00F3 troque se for estritamente maior (empate fica com a primeira).\",\"const conta = new Map();\\\\nfor (const p of texto.toLowerCase().split(\\\\u0027 \\\\u0027).filter(Boolean)) conta.set(p, (conta.get(p) ?? 0) \\\\u002B 1);\\\\nlet melhor = \\\\u0027\\\\u0027, max = 0;\\\\nfor (const [p, c] of conta) if (c \\\\u003E max) { max = c; melhor = p; }\\\\nreturn melhor;\"]");

            migrationBuilder.UpdateData(
                table: "TrainingProblems",
                keyColumn: "Id",
                keyValue: 1015,
                column: "HintsJson",
                value: "[\"Um Map do valor para o \\\\u00EDndice: para cada n\\\\u00FAmero, procure alvo - n\\\\u00FAmero.\",\"Um \\\\u00FAnico la\\\\u00E7o em j; se o complemento j\\\\u00E1 est\\\\u00E1 no Map, ele \\\\u00E9 o i (guarde s\\\\u00F3 a primeira ocorr\\\\u00EAncia).\",\"const pos = new Map();\\\\nfor (let j = 0; j \\\\u003C nums.length; j\\\\u002B\\\\u002B) {\\\\n  const falta = alvo - nums[j];\\\\n  if (pos.has(falta)) return [pos.get(falta), j];\\\\n  if (!pos.has(nums[j])) pos.set(nums[j], j);\\\\n}\\\\nreturn [];\"]");

            migrationBuilder.UpdateData(
                table: "TrainingProblems",
                keyColumn: "Id",
                keyValue: 1016,
                column: "HintsJson",
                value: "[\"Conte cada caractere num Map antes de procurar.\",\"Dois la\\\\u00E7os: um para contar, outro para achar o primeiro \\\\u00EDndice com contagem 1.\",\"const conta = new Map();\\\\nfor (const c of texto) conta.set(c, (conta.get(c) ?? 0) \\\\u002B 1);\\\\nfor (let i = 0; i \\\\u003C texto.length; i\\\\u002B\\\\u002B) if (conta.get(texto[i]) === 1) return i;\\\\nreturn -1;\"]");

            migrationBuilder.UpdateData(
                table: "TrainingProblems",
                keyColumn: "Id",
                keyValue: 1017,
                column: "HintsJson",
                value: "[\"Coloque tudo num Set; uma sequ\\\\u00EAncia s\\\\u00F3 come\\\\u00E7a num n\\\\u00FAmero cujo anterior (n - 1) n\\\\u00E3o est\\\\u00E1 no Set.\",\"Para cada come\\\\u00E7o de sequ\\\\u00EAncia, ande n \\\\u002B 1, n \\\\u002B 2... enquanto existir, contando o tamanho.\",\"const s = new Set(nums);\\\\nlet melhor = 0;\\\\nfor (const n of s) {\\\\n  if (s.has(n - 1)) continue;\\\\n  let t = 1;\\\\n  while (s.has(n \\\\u002B t)) t\\\\u002B\\\\u002B;\\\\n  melhor = Math.max(melhor, t);\\\\n}\\\\nreturn melhor;\"]");

            migrationBuilder.UpdateData(
                table: "TrainingProblems",
                keyColumn: "Id",
                keyValue: 1018,
                column: "HintsJson",
                value: "[\"Soma de prefixos com um Map contando quantas vezes cada soma j\\\\u00E1 apareceu.\",\"Em cada posi\\\\u00E7\\\\u00E3o, some ao total quantas vezes (somaAtual - k) j\\\\u00E1 apareceu; comece o Map com {0: 1}.\",\"const visto = new Map([[0, 1]]);\\\\nlet soma = 0, total = 0;\\\\nfor (const n of nums) {\\\\n  soma \\\\u002B= n;\\\\n  total \\\\u002B= visto.get(soma - k) ?? 0;\\\\n  visto.set(soma, (visto.get(soma) ?? 0) \\\\u002B 1);\\\\n}\\\\nreturn total;\"]");

            migrationBuilder.UpdateData(
                table: "TrainingProblems",
                keyColumn: "Id",
                keyValue: 1019,
                column: "HintsJson",
                value: "[\"Um contador de abertos que sobe no \\\\u0027(\\\\u0027 e desce no \\\\u0027)\\\\u0027.\",\"Um la\\\\u00E7o pelas letras guardando o maior valor que o contador j\\\\u00E1 teve.\",\"let abertos = 0, max = 0;\\\\nfor (const c of texto) {\\\\n  if (c === \\\\u0027(\\\\u0027) max = Math.max(max, \\\\u002B\\\\u002Babertos);\\\\n  else if (c === \\\\u0027)\\\\u0027) abertos--;\\\\n}\\\\nreturn max;\"]");

            migrationBuilder.UpdateData(
                table: "TrainingProblems",
                keyColumn: "Id",
                keyValue: 1020,
                column: "HintsJson",
                value: "[\"Um contador basta: \\\\u0027(\\\\u0027 soma 1, \\\\u0027)\\\\u0027 tira 1.\",\"Se o contador ficar negativo no meio, j\\\\u00E1 n\\\\u00E3o est\\\\u00E1 balanceado; no fim ele precisa ser 0.\",\"let abertos = 0;\\\\nfor (const c of texto) {\\\\n  if (c === \\\\u0027(\\\\u0027) abertos\\\\u002B\\\\u002B;\\\\n  else if (c === \\\\u0027)\\\\u0027 \\\\u0026\\\\u0026 --abertos \\\\u003C 0) return false;\\\\n}\\\\nreturn abertos === 0;\"]");

            migrationBuilder.UpdateData(
                table: "TrainingProblems",
                keyColumn: "Id",
                keyValue: 1021,
                column: "HintsJson",
                value: "[\"Uma pilha (array com push e pop).\",\"Para cada letra: se \\\\u00E9 igual ao topo da pilha, tire o topo; sen\\\\u00E3o, empilhe.\",\"const pilha = [];\\\\nfor (const c of texto) {\\\\n  if (pilha[pilha.length - 1] === c) pilha.pop();\\\\n  else pilha.push(c);\\\\n}\\\\nreturn pilha.join(\\\\u0027\\\\u0027);\"]");

            migrationBuilder.UpdateData(
                table: "TrainingProblems",
                keyColumn: "Id",
                keyValue: 1022,
                column: "HintsJson",
                value: "[\"Uma pilha de n\\\\u00FAmeros; Math.trunc faz a divis\\\\u00E3o inteira em dire\\\\u00E7\\\\u00E3o a zero.\",\"N\\\\u00FAmero vai para a pilha; operador tira dois (b, depois a), calcula a op b e empilha o resultado.\",\"const pilha = [];\\\\nfor (const t of tokens) {\\\\n  if (!\\\\u0027\\\\u002B-*/\\\\u0027.includes(t) || t.length \\\\u003E 1) { pilha.push(Number(t)); continue; }\\\\n  const b = pilha.pop(), a = pilha.pop();\\\\n  pilha.push(t === \\\\u0027\\\\u002B\\\\u0027 ? a \\\\u002B b : t === \\\\u0027-\\\\u0027 ? a - b : t === \\\\u0027*\\\\u0027 ? a * b : Math.trunc(a / b));\\\\n}\\\\nreturn pilha.pop();\"]");

            migrationBuilder.UpdateData(
                table: "TrainingProblems",
                keyColumn: "Id",
                keyValue: 1023,
                column: "HintsJson",
                value: "[\"Pilha monot\\\\u00F4nica guardando os \\\\u00EDndices dos dias que ainda esperam um dia mais quente.\",\"Para cada dia, enquanto ele for mais quente que o dia do topo, desempilhe e anote a dist\\\\u00E2ncia.\",\"const res = new Array(temps.length).fill(0);\\\\nconst pilha = [];\\\\nfor (let i = 0; i \\\\u003C temps.length; i\\\\u002B\\\\u002B) {\\\\n  while (pilha.length \\\\u0026\\\\u0026 temps[i] \\\\u003E temps[pilha[pilha.length - 1]]) {\\\\n    const j = pilha.pop();\\\\n    res[j] = i - j;\\\\n  }\\\\n  pilha.push(i);\\\\n}\\\\nreturn res;\"]");

            migrationBuilder.UpdateData(
                table: "TrainingProblems",
                keyColumn: "Id",
                keyValue: 1024,
                column: "HintsJson",
                value: "[\"Busca em largura (BFS) com uma fila: o primeiro a chegar ao destino usou o menor caminho.\",\"Fila de [linha, coluna, passos] e um conjunto de visitados; tente as 4 dire\\\\u00E7\\\\u00F5es a cada passo.\",\"const L = grade.length, C = grade[0].length;\\\\nif (grade[0][0] === \\\\u0027#\\\\u0027 || grade[L - 1][C - 1] === \\\\u0027#\\\\u0027) return -1;\\\\nconst fila = [[0, 0, 0]], visto = new Set([\\\\u00270,0\\\\u0027]);\\\\nwhile (fila.length) {\\\\n  const [r, c, d] = fila.shift();\\\\n  if (r === L - 1 \\\\u0026\\\\u0026 c === C - 1) return d;\\\\n  for (const [dr, dc] of [[1,0],[-1,0],[0,1],[0,-1]]) {\\\\n    const nr = r \\\\u002B dr, nc = c \\\\u002B dc, k = nr \\\\u002B \\\\u0027,\\\\u0027 \\\\u002B nc;\\\\n    if (nr \\\\u003E= 0 \\\\u0026\\\\u0026 nc \\\\u003E= 0 \\\\u0026\\\\u0026 nr \\\\u003C L \\\\u0026\\\\u0026 nc \\\\u003C C \\\\u0026\\\\u0026 grade[nr][nc] === \\\\u0027.\\\\u0027 \\\\u0026\\\\u0026 !visto.has(k)) { visto.add(k); fila.push([nr, nc, d \\\\u002B 1]); }\\\\n  }\\\\n}\\\\nreturn -1;\"]");

            migrationBuilder.UpdateData(
                table: "TrainingProblems",
                keyColumn: "Id",
                keyValue: 1025,
                column: "HintsJson",
                value: "[\"A pr\\\\u00F3pria fun\\\\u00E7\\\\u00E3o chamada com n - 1.\",\"Caso base: n \\\\u003C= 1 devolve 1; sen\\\\u00E3o, n vezes o fatorial de n - 1.\",\"if (n \\\\u003C= 1) return 1;\\\\nreturn n * fatorial(n - 1);\"]");

            migrationBuilder.UpdateData(
                table: "TrainingProblems",
                keyColumn: "Id",
                keyValue: 1026,
                column: "HintsJson",
                value: "[\"n % 10 d\\\\u00E1 o \\\\u00FAltimo d\\\\u00EDgito; Math.floor(n / 10) tira esse d\\\\u00EDgito.\",\"Caso base n \\\\u003C 10; sen\\\\u00E3o, \\\\u00FAltimo d\\\\u00EDgito mais a soma dos d\\\\u00EDgitos do resto.\",\"if (n \\\\u003C 10) return n;\\\\nreturn (n % 10) \\\\u002B somaDigitos(Math.floor(n / 10));\"]");

            migrationBuilder.UpdateData(
                table: "TrainingProblems",
                keyColumn: "Id",
                keyValue: 1027,
                column: "HintsJson",
                value: "[\"Exponencia\\\\u00E7\\\\u00E3o r\\\\u00E1pida: base^exp = (base^(exp/2))\\\\u00B2.\",\"Caso base exp === 0 \\\\u2192 1; calcule a metade uma vez s\\\\u00F3 e multiplique por base de novo se exp for \\\\u00EDmpar.\",\"if (exp === 0) return 1;\\\\nconst meio = potencia(base, Math.floor(exp / 2));\\\\nreturn exp % 2 === 0 ? meio * meio : meio * meio * base;\"]");

            migrationBuilder.UpdateData(
                table: "TrainingProblems",
                keyColumn: "Id",
                keyValue: 1028,
                column: "HintsJson",
                value: "[\"Array.isArray(x) diz se o item \\\\u00E9 outra lista.\",\"Percorra a lista: n\\\\u00FAmero vai direto para a resposta; lista \\\\u00E9 achatada pela pr\\\\u00F3pria fun\\\\u00E7\\\\u00E3o e espalhada.\",\"const res = [];\\\\nfor (const x of lista) {\\\\n  if (Array.isArray(x)) res.push(...achatar(x));\\\\n  else res.push(x);\\\\n}\\\\nreturn res;\"]");

            migrationBuilder.UpdateData(
                table: "TrainingProblems",
                keyColumn: "Id",
                keyValue: 1029,
                column: "HintsJson",
                value: "[\"Ordene as letras primeiro e use backtracking com um array de usados.\",\"Para evitar repetidas, pule uma letra igual \\\\u00E0 anterior quando a anterior n\\\\u00E3o foi usada neste n\\\\u00EDvel.\",\"const letras = texto.split(\\\\u0027\\\\u0027).sort(), res = [], usado = [];\\\\nconst gerar = atual =\\\\u003E {\\\\n  if (atual.length === letras.length) { res.push(atual); return; }\\\\n  for (let i = 0; i \\\\u003C letras.length; i\\\\u002B\\\\u002B) {\\\\n    if (usado[i] || (i \\\\u003E 0 \\\\u0026\\\\u0026 letras[i] === letras[i - 1] \\\\u0026\\\\u0026 !usado[i - 1])) continue;\\\\n    usado[i] = true; gerar(atual \\\\u002B letras[i]); usado[i] = false;\\\\n  }\\\\n};\\\\ngerar(\\\\u0027\\\\u0027);\\\\nreturn res;\"]");

            migrationBuilder.UpdateData(
                table: "TrainingProblems",
                keyColumn: "Id",
                keyValue: 1030,
                column: "HintsJson",
                value: "[\"Recurs\\\\u00E3o escolhendo ou n\\\\u00E3o cada posi\\\\u00E7\\\\u00E3o (duas chamadas por n\\\\u00EDvel).\",\"Uma fun\\\\u00E7\\\\u00E3o auxiliar (i, soma): no fim da lista, conta 1 se soma === alvo; sen\\\\u00E3o, soma as duas escolhas.\",\"const contar = (i, soma) =\\\\u003E {\\\\n  if (i === nums.length) return soma === alvo ? 1 : 0;\\\\n  return contar(i \\\\u002B 1, soma \\\\u002B nums[i]) \\\\u002B contar(i \\\\u002B 1, soma);\\\\n};\\\\nreturn contar(0, 0);\"]");

            migrationBuilder.UpdateData(
                table: "TrainingProblems",
                keyColumn: "Id",
                keyValue: 1031,
                column: "HintsJson",
                value: "[\"Basta testar divisores at\\\\u00E9 Math.sqrt(n).\",\"Trate n \\\\u003C 2 antes; depois, um la\\\\u00E7o de i = 2 enquanto i * i \\\\u003C= n, saindo com false se n % i === 0.\",\"if (n \\\\u003C 2) return false;\\\\nfor (let i = 2; i * i \\\\u003C= n; i\\\\u002B\\\\u002B) if (n % i === 0) return false;\\\\nreturn true;\"]");

            migrationBuilder.UpdateData(
                table: "TrainingProblems",
                keyColumn: "Id",
                keyValue: 1032,
                column: "HintsJson",
                value: "[\"Algoritmo de Euclides: mdc(a, b) = mdc(b, a % b).\",\"Um la\\\\u00E7o enquanto b n\\\\u00E3o for 0, trocando a por b e b por a % b.\",\"while (b !== 0) [a, b] = [b, a % b];\\\\nreturn a;\"]");

            migrationBuilder.UpdateData(
                table: "TrainingProblems",
                keyColumn: "Id",
                keyValue: 1033,
                column: "HintsJson",
                value: "[\"N\\\\u00E3o use recurs\\\\u00E3o simples (fica lento): guarde s\\\\u00F3 os dois \\\\u00FAltimos valores.\",\"Um la\\\\u00E7o de 2 at\\\\u00E9 n atualizando o par [anterior, atual].\",\"if (n \\\\u003C 2) return n;\\\\nlet a = 0, b = 1;\\\\nfor (let i = 2; i \\\\u003C= n; i\\\\u002B\\\\u002B) [a, b] = [b, a \\\\u002B b];\\\\nreturn b;\"]");

            migrationBuilder.UpdateData(
                table: "TrainingProblems",
                keyColumn: "Id",
                keyValue: 1034,
                column: "HintsJson",
                value: "[\"Um Set dos n\\\\u00FAmeros j\\\\u00E1 vistos detecta o ciclo.\",\"Um la\\\\u00E7o enquanto n !== 1: se n j\\\\u00E1 est\\\\u00E1 no Set, \\\\u00E9 ciclo; sen\\\\u00E3o, troque n pela soma dos quadrados dos d\\\\u00EDgitos.\",\"const vistos = new Set();\\\\nwhile (n !== 1) {\\\\n  if (vistos.has(n)) return false;\\\\n  vistos.add(n);\\\\n  n = String(n).split(\\\\u0027\\\\u0027).reduce((s, d) =\\\\u003E s \\\\u002B Number(d) ** 2, 0);\\\\n}\\\\nreturn true;\"]");

            migrationBuilder.UpdateData(
                table: "TrainingProblems",
                keyColumn: "Id",
                keyValue: 1035,
                column: "HintsJson",
                value: "[\"Crivo de Erat\\\\u00F3stenes com um Uint8Array de tamanho n.\",\"Para cada primo i (com i * i \\\\u003C n), marque os m\\\\u00FAltiplos a partir de i * i; no fim, conte os n\\\\u00E3o marcados.\",\"if (n \\\\u003C 3) return 0;\\\\nconst composto = new Uint8Array(n);\\\\nlet total = 0;\\\\nfor (let i = 2; i \\\\u003C n; i\\\\u002B\\\\u002B) {\\\\n  if (composto[i]) continue;\\\\n  total\\\\u002B\\\\u002B;\\\\n  for (let j = i * i; j \\\\u003C n; j \\\\u002B= i) composto[j] = 1;\\\\n}\\\\nreturn total;\"]");

            migrationBuilder.UpdateData(
                table: "TrainingProblems",
                keyColumn: "Id",
                keyValue: 1036,
                column: "HintsJson",
                value: "[\"Divida por d enquanto n % d === 0, come\\\\u00E7ando em d = 2.\",\"Um la\\\\u00E7o com d * d \\\\u003C= n; o que sobrar maior que 1 no fim tamb\\\\u00E9m \\\\u00E9 fator primo.\",\"const res = [];\\\\nfor (let d = 2; d * d \\\\u003C= n; d\\\\u002B\\\\u002B) {\\\\n  while (n % d === 0) { res.push(d); n /= d; }\\\\n}\\\\nif (n \\\\u003E 1) res.push(n);\\\\nreturn res;\"]");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AbandonedAt",
                table: "TrainingSessions");

            migrationBuilder.DropColumn(
                name: "HintsJson",
                table: "TrainingProblems");
        }
    }
}
