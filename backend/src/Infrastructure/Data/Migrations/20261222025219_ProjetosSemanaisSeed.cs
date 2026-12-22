using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace DevMania.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class ProjetosSemanaisSeed : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "QuestProblemStarters",
                keyColumns: new[] { "Language", "QuestProblemId" },
                keyValues: new object[] { 2, 101 });

            migrationBuilder.DeleteData(
                table: "QuestProblemStarters",
                keyColumns: new[] { "Language", "QuestProblemId" },
                keyValues: new object[] { 3, 101 });

            migrationBuilder.DeleteData(
                table: "QuestProblemStarters",
                keyColumns: new[] { "Language", "QuestProblemId" },
                keyValues: new object[] { 2, 102 });

            migrationBuilder.DeleteData(
                table: "QuestProblemStarters",
                keyColumns: new[] { "Language", "QuestProblemId" },
                keyValues: new object[] { 3, 102 });

            migrationBuilder.DeleteData(
                table: "QuestProblemStarters",
                keyColumns: new[] { "Language", "QuestProblemId" },
                keyValues: new object[] { 2, 103 });

            migrationBuilder.DeleteData(
                table: "QuestProblemStarters",
                keyColumns: new[] { "Language", "QuestProblemId" },
                keyValues: new object[] { 3, 103 });

            migrationBuilder.DeleteData(
                table: "QuestProblemStarters",
                keyColumns: new[] { "Language", "QuestProblemId" },
                keyValues: new object[] { 2, 104 });

            migrationBuilder.DeleteData(
                table: "QuestProblemStarters",
                keyColumns: new[] { "Language", "QuestProblemId" },
                keyValues: new object[] { 3, 104 });

            migrationBuilder.DeleteData(
                table: "QuestProblemStarters",
                keyColumns: new[] { "Language", "QuestProblemId" },
                keyValues: new object[] { 2, 105 });

            migrationBuilder.DeleteData(
                table: "QuestProblemStarters",
                keyColumns: new[] { "Language", "QuestProblemId" },
                keyValues: new object[] { 3, 105 });

            migrationBuilder.DeleteData(
                table: "QuestProblemStarters",
                keyColumns: new[] { "Language", "QuestProblemId" },
                keyValues: new object[] { 2, 106 });

            migrationBuilder.DeleteData(
                table: "QuestProblemStarters",
                keyColumns: new[] { "Language", "QuestProblemId" },
                keyValues: new object[] { 3, 106 });

            migrationBuilder.DeleteData(
                table: "QuestProblemStarters",
                keyColumns: new[] { "Language", "QuestProblemId" },
                keyValues: new object[] { 2, 107 });

            migrationBuilder.DeleteData(
                table: "QuestProblemStarters",
                keyColumns: new[] { "Language", "QuestProblemId" },
                keyValues: new object[] { 3, 107 });

            migrationBuilder.InsertData(
                table: "QuestProblemFiles",
                columns: new[] { "Path", "QuestProblemId", "Content", "Editable" },
                values: new object[,]
                {
                    { "src/texto.js", 101, "// Ferramentas de texto do escriba (só leitura).\nconst VOGAIS = 'aeiou';\n\nfunction normalizar(texto) {\n  return String(texto).toLowerCase();\n}\n\nmodule.exports = { VOGAIS, normalizar };\n", false },
                    { "src/vogais.js", 101, "const { VOGAIS, normalizar } = require('./texto');\n\n// Conte as vogais do texto. Use normalizar() e VOGAIS, de src/texto.js.\nfunction countVowels(text) {\n  return 0;\n}\n\nmodule.exports = { countVowels };\n", true },
                    { "src/palavras.js", 102, "// Separa a frase em palavras, descartando os espaços extras (só leitura).\nfunction separarPalavras(frase) {\n  return frase.split(' ').filter(parte => parte.length > 0);\n}\n\nmodule.exports = { separarPalavras };\n", false },
                    { "src/pergaminho.js", 102, "const { separarPalavras } = require('./palavras');\n\n// Inverta a ordem das palavras, separadas por um único espaço.\nfunction reverseWords(sentence) {\n  return '';\n}\n\nmodule.exports = { reverseWords };\n", true },
                    { "src/digitos.js", 103, "// Soma os dígitos de um número inteiro não negativo (só leitura).\nfunction somaDigitos(n) {\n  let soma = 0;\n  while (n > 0) {\n    soma += n % 10;\n    n = Math.floor(n / 10);\n  }\n  return soma;\n}\n\nmodule.exports = { somaDigitos };\n", false },
                    { "src/raiz.js", 103, "const { somaDigitos } = require('./digitos');\n\n// Some os dígitos até sobrar um só. Use somaDigitos(), de src/digitos.js.\nfunction digitalRoot(n) {\n  return 0;\n}\n\nmodule.exports = { digitalRoot };\n", true },
                    { "src/pares.js", 104, "// Cada fechamento e a sua abertura (só leitura).\nconst ABERTURA_DE = { ')': '(', ']': '[', '}': '{' };\nconst ABERTURAS = '([{';\n\nmodule.exports = { ABERTURA_DE, ABERTURAS };\n", false },
                    { "src/pilha.js", 104, "// Uma pilha simples (só leitura).\nclass Pilha {\n  constructor() {\n    this.itens = [];\n  }\n\n  empilhar(item) {\n    this.itens.push(item);\n  }\n\n  desempilhar() {\n    return this.itens.pop();\n  }\n\n  topo() {\n    return this.itens[this.itens.length - 1];\n  }\n\n  vazia() {\n    return this.itens.length === 0;\n  }\n}\n\nmodule.exports = { Pilha };\n", false },
                    { "src/selos.js", 104, "const { Pilha } = require('./pilha');\nconst { ABERTURA_DE, ABERTURAS } = require('./pares');\n\n// Verifique se (), [] e {} estão equilibrados e bem aninhados.\nfunction isBalanced(text) {\n  return false;\n}\n\nmodule.exports = { isBalanced };\n", true },
                    { "src/bardo.js", 105, "const { palavras } = require('./tokens');\n\n// Retorne as k palavras mais frequentes; no empate, em ordem alfabética.\nfunction topWords(text, k) {\n  return [];\n}\n\nmodule.exports = { topWords };\n", true },
                    { "src/tokens.js", 105, "// As palavras do texto, em minúsculas: tudo que não é letra de a a z separa palavras (só leitura).\nfunction palavras(texto) {\n  return texto.toLowerCase().split(/[^a-z]+/).filter(p => p.length > 0);\n}\n\nmodule.exports = { palavras };\n", false },
                    { "src/tabela.js", 106, "// Uma tabela de 0 até o valor, toda preenchida com Infinity: o ponto de partida da programação dinâmica (só leitura).\nfunction tabelaInfinita(valor) {\n  return new Array(valor + 1).fill(Infinity);\n}\n\nmodule.exports = { tabelaInfinita };\n", false },
                    { "src/troco.js", 106, "const { tabelaInfinita } = require('./tabela');\n\n// Menor número de moedas para o troco, ou -1 se não der.\nfunction minCoins(coins, amount) {\n  return -1;\n}\n\nmodule.exports = { minCoins };\n", true },
                    { "src/maximos.js", 107, "// Para cada posição, a torre mais alta até ali vindo da esquerda e vindo da direita (só leitura).\nfunction maximosEsquerda(alturas) {\n  const resultado = [];\n  let maior = 0;\n  for (const altura of alturas) {\n    maior = Math.max(maior, altura);\n    resultado.push(maior);\n  }\n  return resultado;\n}\n\nfunction maximosDireita(alturas) {\n  return maximosEsquerda([...alturas].reverse()).reverse();\n}\n\nmodule.exports = { maximosEsquerda, maximosDireita };\n", false },
                    { "src/muralha.js", 107, "const { maximosEsquerda, maximosDireita } = require('./maximos');\n\n// Calcule a água acumulada entre as torres.\nfunction trapWater(heights) {\n  return 0;\n}\n\nmodule.exports = { trapWater };\n", true }
                });

            migrationBuilder.UpdateData(
                table: "QuestProblemStarters",
                keyColumns: new[] { "Language", "QuestProblemId" },
                keyValues: new object[] { 1, 101 },
                column: "StarterCode",
                value: "const { VOGAIS, normalizar } = require('./texto');\n\n// Conte as vogais do texto. Use normalizar() e VOGAIS, de src/texto.js.\nfunction countVowels(text) {\n  return 0;\n}\n\nmodule.exports = { countVowels };\n");

            migrationBuilder.UpdateData(
                table: "QuestProblemStarters",
                keyColumns: new[] { "Language", "QuestProblemId" },
                keyValues: new object[] { 1, 102 },
                column: "StarterCode",
                value: "const { separarPalavras } = require('./palavras');\n\n// Inverta a ordem das palavras, separadas por um único espaço.\nfunction reverseWords(sentence) {\n  return '';\n}\n\nmodule.exports = { reverseWords };\n");

            migrationBuilder.UpdateData(
                table: "QuestProblemStarters",
                keyColumns: new[] { "Language", "QuestProblemId" },
                keyValues: new object[] { 1, 103 },
                column: "StarterCode",
                value: "const { somaDigitos } = require('./digitos');\n\n// Some os dígitos até sobrar um só. Use somaDigitos(), de src/digitos.js.\nfunction digitalRoot(n) {\n  return 0;\n}\n\nmodule.exports = { digitalRoot };\n");

            migrationBuilder.UpdateData(
                table: "QuestProblemStarters",
                keyColumns: new[] { "Language", "QuestProblemId" },
                keyValues: new object[] { 1, 104 },
                column: "StarterCode",
                value: "const { Pilha } = require('./pilha');\nconst { ABERTURA_DE, ABERTURAS } = require('./pares');\n\n// Verifique se (), [] e {} estão equilibrados e bem aninhados.\nfunction isBalanced(text) {\n  return false;\n}\n\nmodule.exports = { isBalanced };\n");

            migrationBuilder.UpdateData(
                table: "QuestProblemStarters",
                keyColumns: new[] { "Language", "QuestProblemId" },
                keyValues: new object[] { 1, 105 },
                column: "StarterCode",
                value: "const { palavras } = require('./tokens');\n\n// Retorne as k palavras mais frequentes; no empate, em ordem alfabética.\nfunction topWords(text, k) {\n  return [];\n}\n\nmodule.exports = { topWords };\n");

            migrationBuilder.UpdateData(
                table: "QuestProblemStarters",
                keyColumns: new[] { "Language", "QuestProblemId" },
                keyValues: new object[] { 1, 106 },
                column: "StarterCode",
                value: "const { tabelaInfinita } = require('./tabela');\n\n// Menor número de moedas para o troco, ou -1 se não der.\nfunction minCoins(coins, amount) {\n  return -1;\n}\n\nmodule.exports = { minCoins };\n");

            migrationBuilder.UpdateData(
                table: "QuestProblemStarters",
                keyColumns: new[] { "Language", "QuestProblemId" },
                keyValues: new object[] { 1, 107 },
                column: "StarterCode",
                value: "const { maximosEsquerda, maximosDireita } = require('./maximos');\n\n// Calcule a água acumulada entre as torres.\nfunction trapWater(heights) {\n  return 0;\n}\n\nmodule.exports = { trapWater };\n");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10101,
                column: "Module",
                value: "src/vogais.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10102,
                column: "Module",
                value: "src/vogais.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10103,
                column: "Module",
                value: "src/vogais.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10104,
                column: "Module",
                value: "src/vogais.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10105,
                column: "Module",
                value: "src/vogais.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10106,
                column: "Module",
                value: "src/vogais.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10201,
                column: "Module",
                value: "src/pergaminho.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10202,
                column: "Module",
                value: "src/pergaminho.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10203,
                column: "Module",
                value: "src/pergaminho.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10204,
                column: "Module",
                value: "src/pergaminho.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10205,
                column: "Module",
                value: "src/pergaminho.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10206,
                column: "Module",
                value: "src/pergaminho.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10301,
                column: "Module",
                value: "src/raiz.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10302,
                column: "Module",
                value: "src/raiz.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10303,
                column: "Module",
                value: "src/raiz.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10304,
                column: "Module",
                value: "src/raiz.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10305,
                column: "Module",
                value: "src/raiz.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10306,
                column: "Module",
                value: "src/raiz.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10401,
                column: "Module",
                value: "src/selos.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10402,
                column: "Module",
                value: "src/selos.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10403,
                column: "Module",
                value: "src/selos.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10404,
                column: "Module",
                value: "src/selos.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10405,
                column: "Module",
                value: "src/selos.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10406,
                column: "Module",
                value: "src/selos.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10501,
                column: "Module",
                value: "src/bardo.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10502,
                column: "Module",
                value: "src/bardo.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10503,
                column: "Module",
                value: "src/bardo.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10504,
                column: "Module",
                value: "src/bardo.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10505,
                column: "Module",
                value: "src/bardo.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10506,
                column: "Module",
                value: "src/bardo.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10601,
                column: "Module",
                value: "src/troco.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10602,
                column: "Module",
                value: "src/troco.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10603,
                column: "Module",
                value: "src/troco.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10604,
                column: "Module",
                value: "src/troco.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10605,
                column: "Module",
                value: "src/troco.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10606,
                column: "Module",
                value: "src/troco.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10701,
                column: "Module",
                value: "src/muralha.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10702,
                column: "Module",
                value: "src/muralha.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10703,
                column: "Module",
                value: "src/muralha.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10704,
                column: "Module",
                value: "src/muralha.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10705,
                column: "Module",
                value: "src/muralha.js");

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10706,
                column: "Module",
                value: "src/muralha.js");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "QuestProblemFiles",
                keyColumns: new[] { "Path", "QuestProblemId" },
                keyValues: new object[] { "src/texto.js", 101 });

            migrationBuilder.DeleteData(
                table: "QuestProblemFiles",
                keyColumns: new[] { "Path", "QuestProblemId" },
                keyValues: new object[] { "src/vogais.js", 101 });

            migrationBuilder.DeleteData(
                table: "QuestProblemFiles",
                keyColumns: new[] { "Path", "QuestProblemId" },
                keyValues: new object[] { "src/palavras.js", 102 });

            migrationBuilder.DeleteData(
                table: "QuestProblemFiles",
                keyColumns: new[] { "Path", "QuestProblemId" },
                keyValues: new object[] { "src/pergaminho.js", 102 });

            migrationBuilder.DeleteData(
                table: "QuestProblemFiles",
                keyColumns: new[] { "Path", "QuestProblemId" },
                keyValues: new object[] { "src/digitos.js", 103 });

            migrationBuilder.DeleteData(
                table: "QuestProblemFiles",
                keyColumns: new[] { "Path", "QuestProblemId" },
                keyValues: new object[] { "src/raiz.js", 103 });

            migrationBuilder.DeleteData(
                table: "QuestProblemFiles",
                keyColumns: new[] { "Path", "QuestProblemId" },
                keyValues: new object[] { "src/pares.js", 104 });

            migrationBuilder.DeleteData(
                table: "QuestProblemFiles",
                keyColumns: new[] { "Path", "QuestProblemId" },
                keyValues: new object[] { "src/pilha.js", 104 });

            migrationBuilder.DeleteData(
                table: "QuestProblemFiles",
                keyColumns: new[] { "Path", "QuestProblemId" },
                keyValues: new object[] { "src/selos.js", 104 });

            migrationBuilder.DeleteData(
                table: "QuestProblemFiles",
                keyColumns: new[] { "Path", "QuestProblemId" },
                keyValues: new object[] { "src/bardo.js", 105 });

            migrationBuilder.DeleteData(
                table: "QuestProblemFiles",
                keyColumns: new[] { "Path", "QuestProblemId" },
                keyValues: new object[] { "src/tokens.js", 105 });

            migrationBuilder.DeleteData(
                table: "QuestProblemFiles",
                keyColumns: new[] { "Path", "QuestProblemId" },
                keyValues: new object[] { "src/tabela.js", 106 });

            migrationBuilder.DeleteData(
                table: "QuestProblemFiles",
                keyColumns: new[] { "Path", "QuestProblemId" },
                keyValues: new object[] { "src/troco.js", 106 });

            migrationBuilder.DeleteData(
                table: "QuestProblemFiles",
                keyColumns: new[] { "Path", "QuestProblemId" },
                keyValues: new object[] { "src/maximos.js", 107 });

            migrationBuilder.DeleteData(
                table: "QuestProblemFiles",
                keyColumns: new[] { "Path", "QuestProblemId" },
                keyValues: new object[] { "src/muralha.js", 107 });

            migrationBuilder.UpdateData(
                table: "QuestProblemStarters",
                keyColumns: new[] { "Language", "QuestProblemId" },
                keyValues: new object[] { 1, 101 },
                column: "StarterCode",
                value: "function countVowels(text) {\n  // Conte a, e, i, o, u sem diferenciar maiúsculas.\n  return 0;\n}\n");

            migrationBuilder.UpdateData(
                table: "QuestProblemStarters",
                keyColumns: new[] { "Language", "QuestProblemId" },
                keyValues: new object[] { 1, 102 },
                column: "StarterCode",
                value: "function reverseWords(sentence) {\n  // Inverta a ordem das palavras.\n  return '';\n}\n");

            migrationBuilder.UpdateData(
                table: "QuestProblemStarters",
                keyColumns: new[] { "Language", "QuestProblemId" },
                keyValues: new object[] { 1, 103 },
                column: "StarterCode",
                value: "function digitalRoot(n) {\n  // Some os dígitos até sobrar um só.\n  return 0;\n}\n");

            migrationBuilder.UpdateData(
                table: "QuestProblemStarters",
                keyColumns: new[] { "Language", "QuestProblemId" },
                keyValues: new object[] { 1, 104 },
                column: "StarterCode",
                value: "function isBalanced(text) {\n  // Verifique (), [] e {}.\n  return false;\n}\n");

            migrationBuilder.UpdateData(
                table: "QuestProblemStarters",
                keyColumns: new[] { "Language", "QuestProblemId" },
                keyValues: new object[] { 1, 105 },
                column: "StarterCode",
                value: "function topWords(text, k) {\n  // Retorne as k palavras mais frequentes.\n  return [];\n}\n");

            migrationBuilder.UpdateData(
                table: "QuestProblemStarters",
                keyColumns: new[] { "Language", "QuestProblemId" },
                keyValues: new object[] { 1, 106 },
                column: "StarterCode",
                value: "function minCoins(coins, amount) {\n  // Menor número de moedas para o troco, ou -1.\n  return -1;\n}\n");

            migrationBuilder.UpdateData(
                table: "QuestProblemStarters",
                keyColumns: new[] { "Language", "QuestProblemId" },
                keyValues: new object[] { 1, 107 },
                column: "StarterCode",
                value: "function trapWater(heights) {\n  // Calcule a água acumulada entre as torres.\n  return 0;\n}\n");

            migrationBuilder.InsertData(
                table: "QuestProblemStarters",
                columns: new[] { "Language", "QuestProblemId", "FunctionName", "StarterCode" },
                values: new object[,]
                {
                    { 2, 101, "count_vowels", "def count_vowels(text):\n    # Conte a, e, i, o, u sem diferenciar maiúsculas.\n    return 0\n" },
                    { 3, 101, "CountVowels", "using System;\n\npublic class Solution\n{\n    public static int CountVowels(string text)\n    {\n        // Conte a, e, i, o, u sem diferenciar maiúsculas.\n        return 0;\n    }\n}\n" },
                    { 2, 102, "reverse_words", "def reverse_words(sentence):\n    # Inverta a ordem das palavras.\n    return \"\"\n" },
                    { 3, 102, "ReverseWords", "using System;\nusing System.Linq;\n\npublic class Solution\n{\n    public static string ReverseWords(string sentence)\n    {\n        // Inverta a ordem das palavras.\n        return \"\";\n    }\n}\n" },
                    { 2, 103, "digital_root", "def digital_root(n):\n    # Some os dígitos até sobrar um só.\n    return 0\n" },
                    { 3, 103, "DigitalRoot", "using System;\n\npublic class Solution\n{\n    public static int DigitalRoot(int n)\n    {\n        // Some os dígitos até sobrar um só.\n        return 0;\n    }\n}\n" },
                    { 2, 104, "is_balanced", "def is_balanced(text):\n    # Verifique (), [] e {}.\n    return False\n" },
                    { 3, 104, "IsBalanced", "using System;\nusing System.Collections.Generic;\n\npublic class Solution\n{\n    public static bool IsBalanced(string text)\n    {\n        // Verifique (), [] e {}.\n        return false;\n    }\n}\n" },
                    { 2, 105, "top_words", "def top_words(text, k):\n    # Retorne as k palavras mais frequentes.\n    return []\n" },
                    { 3, 105, "TopWords", "using System;\nusing System.Collections.Generic;\nusing System.Linq;\n\npublic class Solution\n{\n    public static string[] TopWords(string text, int k)\n    {\n        // Retorne as k palavras mais frequentes.\n        return new string[0];\n    }\n}\n" },
                    { 2, 106, "min_coins", "def min_coins(coins, amount):\n    # Menor número de moedas para o troco, ou -1.\n    return -1\n" },
                    { 3, 106, "MinCoins", "using System;\n\npublic class Solution\n{\n    public static int MinCoins(int[] coins, int amount)\n    {\n        // Menor número de moedas para o troco, ou -1.\n        return -1;\n    }\n}\n" },
                    { 2, 107, "trap_water", "def trap_water(heights):\n    # Calcule a água acumulada entre as torres.\n    return 0\n" },
                    { 3, 107, "TrapWater", "using System;\n\npublic class Solution\n{\n    public static int TrapWater(int[] heights)\n    {\n        // Calcule a água acumulada entre as torres.\n        return 0;\n    }\n}\n" }
                });

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10101,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10102,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10103,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10104,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10105,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10106,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10201,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10202,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10203,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10204,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10205,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10206,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10301,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10302,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10303,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10304,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10305,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10306,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10401,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10402,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10403,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10404,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10405,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10406,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10501,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10502,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10503,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10504,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10505,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10506,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10601,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10602,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10603,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10604,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10605,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10606,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10701,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10702,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10703,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10704,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10705,
                column: "Module",
                value: null);

            migrationBuilder.UpdateData(
                table: "QuestProblemTests",
                keyColumn: "Id",
                keyValue: 10706,
                column: "Module",
                value: null);
        }
    }
}
