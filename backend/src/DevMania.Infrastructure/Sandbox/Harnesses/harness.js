// Harness do DevMania para JavaScript (seção 10.2).
// Lê os testes do stdin, roda a função do jogador (arquivo solucao.js) num contexto vm separado,
// com limite de tempo por teste, e imprime uma linha JSON curta por teste.
// Modo projeto (Fix, seção 10.4): com "files" no stdin, os arquivos do projeto viram módulos com
// um require mínimo, e cada teste chama a função exportada pelo seu "module".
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
// No modo projeto, o arquivo também: "(src/carrinho.js, linha 12)".
const projectFiles = input.files && typeof input.files === 'object' ? input.files : null;
function firstLine(error) {
  const message = error && error.name ? `${error.name}: ${error.message}` : String(error);
  const stack = String((error && error.stack) || '');
  if (projectFiles) {
    for (const file of Object.keys(projectFiles)) {
      const escaped = file.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
      const found = stack.match(new RegExp(escaped + ':(\\d+)'));
      if (found) return cut(`${message} (${file}, linha ${found[1]})`, 300);
    }
    return cut(message, 300);
  }
  const where = stack.match(/solucao\.js:(\d+)/);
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

if (projectFiles) {
  runProject();
  process.exit(0);
}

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

// ---------- Modo projeto (Fix) ----------

// Caminho normalizado relativo à raiz do projeto: "src/./a/../b" vira "src/b".
function normalize(file) {
  const parts = [];
  for (const piece of String(file).replace(/\\/g, '/').split('/')) {
    if (piece === '' || piece === '.') continue;
    if (piece === '..') parts.pop();
    else parts.push(piece);
  }
  return parts.join('/');
}

function resolve(from, spec) {
  const base = spec.startsWith('.') ? normalize(path.posix.join(path.posix.dirname(from), spec)) : normalize(spec);
  for (const candidate of [base, base + '.js', base + '/index.js']) {
    if (Object.prototype.hasOwnProperty.call(projectFiles, candidate)) return candidate;
  }
  return null;
}

function runProject() {
  // Compila tudo antes: um erro de sintaxe em qualquer arquivo para tudo, com o arquivo e a linha.
  const compiled = {};
  for (const file of Object.keys(projectFiles)) {
    if (!file.endsWith('.js')) continue;
    const wrapper = '(function (exports, require, module, __filename, __dirname) {\n' + projectFiles[file] + '\n})';
    try {
      compiled[file] = new vm.Script(wrapper, { filename: file, lineOffset: -1 });
    } catch (error) {
      emit({ fatal: 'syntax', msg: firstLine(error) });
      return;
    }
  }

  const cache = {};
  function load(file) {
    if (cache[file]) return cache[file].exports;
    const module = { exports: {} };
    cache[file] = module;
    const factory = compiled[file].runInContext(sandbox);
    factory.call(module.exports, module.exports, (spec) => requireFrom(file, spec), module, file, path.posix.dirname(file));
    return module.exports;
  }

  function requireFrom(from, spec) {
    const target = resolve(from, String(spec));
    if (!target || !compiled[target]) {
      throw new Error(`Cannot find module '${spec}'`);
    }
    return load(target);
  }

  sandbox.__load = (file) => {
    const target = resolve('', file);
    if (!target || !compiled[target]) throw new Error(`Cannot find module '${file}'`);
    return load(target);
  };

  for (const test of input.tests) {
    logs = [];
    logSize = 0;
    const fnName = String(test.fn || input.fn || '');
    sandbox.__args = Array.isArray(test.input) ? test.input : [test.input];
    sandbox.__module = String(test.module || '');
    sandbox.__name = fnName;
    const result = { id: test.id, pass: false, ms: 0, err: null };
    const start = process.hrtime.bigint();

    try {
      // Carregar o módulo e chamar a função acontecem dentro do mesmo limite de tempo do teste.
      const value = vm.runInContext(
        "(function () { var m = __load(__module); var f = m && m[__name]; " +
        "if (typeof f !== 'function') throw new TypeError(__name + ' não é uma função exportada por ' + __module); " +
        "return f.apply(null, __args); })()",
        sandbox, { timeout: timeoutMs });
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
}
