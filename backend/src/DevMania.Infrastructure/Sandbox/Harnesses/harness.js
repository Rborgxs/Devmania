// Harness do DevMania para JavaScript (seção 10.2).
// Lê os testes do stdin, roda a função do jogador (arquivo solucao.js) num contexto vm separado,
// com limite de tempo por teste, e imprime uma linha JSON curta por teste.
'use strict';

const fs = require('fs');
const path = require('path');
const vm = require('vm');

const input = JSON.parse(fs.readFileSync(0, 'utf8'));
const code = fs.readFileSync(path.join(__dirname, 'solucao.js'), 'utf8');
const timeoutMs = input.timeoutMs || 1000;
const maxValue = input.maxValue || 300;
const maxLogs = input.maxLogs || 400;

function emit(obj) {
  process.stdout.write(JSON.stringify(obj) + '\n');
}

function cut(text, max) {
  text = String(text);
  return text.length > max ? text.slice(0, max) + '…' : text;
}

// "TypeError: x is not a function (linha 3)", com a linha do arquivo do jogador quando houver.
function firstLine(error) {
  const message = error && error.name ? `${error.name}: ${error.message}` : String(error);
  const where = String((error && error.stack) || '').match(/solucao\.js:(\d+)/);
  return cut(where ? `${message} (linha ${where[1]})` : message, 300);
}

function format(value) {
  if (typeof value === 'string') return value;
  try {
    return JSON.stringify(value);
  } catch (e) {
    return String(value);
  }
}

// Igualdade profunda entre valores JSON, com tolerância para números de ponto flutuante.
function deepEqual(a, b) {
  if (typeof a === 'number' && typeof b === 'number') {
    return a === b || Math.abs(a - b) <= 1e-9 * Math.max(1, Math.abs(a), Math.abs(b));
  }
  if (a === null || b === null || typeof a !== 'object' || typeof b !== 'object') return a === b;
  if (Array.isArray(a) !== Array.isArray(b)) return false;
  if (Array.isArray(a)) {
    if (a.length !== b.length) return false;
    for (let i = 0; i < a.length; i++) if (!deepEqual(a[i], b[i])) return false;
    return true;
  }
  const keysA = Object.keys(a);
  const keysB = Object.keys(b);
  if (keysA.length !== keysB.length) return false;
  return keysA.every((k) => Object.prototype.hasOwnProperty.call(b, k) && deepEqual(a[k], b[k]));
}

let logs = [];
let logSize = 0;
function capture(...args) {
  const line = args.map(format).join(' ');
  if (logSize < maxLogs) {
    const piece = cut(line, maxLogs - logSize);
    logs.push(piece);
    logSize += piece.length;
  }
}

const sandbox = { console: { log: capture, info: capture, warn: capture, error: capture, debug: capture } };
vm.createContext(sandbox);

try {
  new vm.Script(code, { filename: 'solucao.js' }).runInContext(sandbox, { timeout: timeoutMs });
} catch (error) {
  emit({ fatal: error && error.name === 'SyntaxError' ? 'syntax' : 'runtime', msg: firstLine(error) });
  process.exit(0);
}

const name = String(input.fn);
if (!/^[A-Za-z_$][\w$]*$/.test(name)) {
  emit({ fatal: 'missing_function', msg: 'Nome de função inválido.' });
  process.exit(0);
}

let fn;
try {
  fn = vm.runInContext(`typeof ${name} === 'function' ? ${name} : undefined`, sandbox);
} catch (error) {
  fn = undefined;
}
if (typeof fn !== 'function') {
  emit({ fatal: 'missing_function', msg: `A função ${name} não foi encontrada.` });
  process.exit(0);
}
sandbox.__fn = fn;

for (const test of input.tests) {
  logs = [];
  logSize = 0;
  sandbox.__args = Array.isArray(test.input) ? test.input : [test.input];
  const result = { id: test.id, pass: false, ms: 0, err: null };
  const start = process.hrtime.bigint();

  try {
    const value = vm.runInContext('__fn(...__args)', sandbox, { timeout: timeoutMs });
    result.ms = Number((process.hrtime.bigint() - start) / 1000000n);

    if (value && typeof value.then === 'function') {
      result.err = 'runtime';
      result.msg = 'A função não pode ser assíncrona: retorne o valor direto.';
    } else {
      const json = JSON.stringify(value === undefined ? null : value);
      const actual = json === undefined ? null : JSON.parse(json);
      result.pass = deepEqual(actual, test.expected);
      if (!result.pass) result.err = 'wrong';
      if (test.debug) result.out = cut(json === undefined ? 'null' : json, maxValue);
    }
  } catch (error) {
    result.ms = Number((process.hrtime.bigint() - start) / 1000000n);
    if (error && error.code === 'ERR_SCRIPT_EXECUTION_TIMEOUT') {
      result.err = 'timeout';
    } else {
      result.err = 'runtime';
      result.msg = firstLine(error);
    }
  }

  if (test.debug) result.logs = logs;
  emit(result);
}
