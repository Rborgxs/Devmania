# Harness do DevMania para Python (seção 10.2).
# Lê os testes do stdin, roda a função do jogador (arquivo solucao.py) e imprime uma linha JSON
# curta por teste. O limite de tempo por teste usa SIGALRM, disponível no Linux do Piston.
import contextlib
import io
import json
import math
import os
import signal
import sys
import time
import traceback

# Lido como bytes UTF-8 e impresso com ensure_ascii: independe da codificação do sistema.
data = json.loads(sys.stdin.buffer.read().decode("utf-8"))
timeout_s = (data.get("timeoutMs") or 1000) / 1000.0
max_value = data.get("maxValue") or 300
max_logs = data.get("maxLogs") or 400
real_stdout = sys.stdout


def emit(obj):
    real_stdout.write(json.dumps(obj, ensure_ascii=True) + "\n")
    real_stdout.flush()


def cut(text, limit):
    text = str(text)
    return text[:limit] + "…" if len(text) > limit else text


def describe(error):
    """'ZeroDivisionError: division by zero (linha 3)', com a linha do arquivo do jogador."""
    message = f"{type(error).__name__}: {error}"
    line = None
    for frame in traceback.extract_tb(error.__traceback__):
        if frame.filename == "solucao.py":
            line = frame.lineno
    return cut(f"{message} (linha {line})" if line else message, 300)


def deep_equal(a, b):
    """Igualdade de valores JSON: bool não é número e floats têm tolerância."""
    if isinstance(a, bool) or isinstance(b, bool):
        return isinstance(a, bool) and isinstance(b, bool) and a == b
    if isinstance(a, (int, float)) and isinstance(b, (int, float)):
        return a == b or math.isclose(a, b, rel_tol=1e-9, abs_tol=1e-9)
    if isinstance(a, list) and isinstance(b, list):
        return len(a) == len(b) and all(deep_equal(x, y) for x, y in zip(a, b))
    if isinstance(a, dict) and isinstance(b, dict):
        return a.keys() == b.keys() and all(deep_equal(a[k], b[k]) for k in a)
    return a == b


class TestTimeout(Exception):
    pass


def on_alarm(signum, frame):
    raise TestTimeout()


has_timer = hasattr(signal, "setitimer") and hasattr(signal, "SIGALRM")
if has_timer:
    signal.signal(signal.SIGALRM, on_alarm)

solution_path = os.path.join(os.path.dirname(os.path.abspath(__file__)), "solucao.py")
with open(solution_path, encoding="utf-8") as source_file:
    source = source_file.read()

try:
    compiled = compile(source, "solucao.py", "exec")
except SyntaxError as error:
    emit({"fatal": "syntax", "msg": cut(f"SyntaxError: {error.msg} (linha {error.lineno})", 300)})
    sys.exit(0)

namespace = {"__name__": "solucao"}
try:
    with contextlib.redirect_stdout(io.StringIO()):
        exec(compiled, namespace)
except Exception as error:  # noqa: BLE001 - qualquer erro ao carregar o código do jogador
    emit({"fatal": "runtime", "msg": describe(error)})
    sys.exit(0)

name = str(data.get("fn"))
fn = namespace.get(name)
if not callable(fn):
    emit({"fatal": "missing_function", "msg": f"A função {name} não foi encontrada."})
    sys.exit(0)

for test in data["tests"]:
    args = test["input"] if isinstance(test["input"], list) else [test["input"]]
    buffer = io.StringIO()
    result = {"id": test["id"], "pass": False, "ms": 0, "err": None}
    start = time.perf_counter()

    try:
        if has_timer:
            signal.setitimer(signal.ITIMER_REAL, timeout_s)
        with contextlib.redirect_stdout(buffer):
            value = fn(*args)
        if has_timer:
            signal.setitimer(signal.ITIMER_REAL, 0)
        result["ms"] = int((time.perf_counter() - start) * 1000)

        try:
            encoded = json.dumps(value, ensure_ascii=False)
            actual = json.loads(encoded)
        except (TypeError, ValueError):
            encoded = None
            result["err"] = "runtime"
            result["msg"] = f"O retorno ({type(value).__name__}) não pode ser convertido em JSON."

        if encoded is not None:
            result["pass"] = deep_equal(actual, test["expected"])
            if not result["pass"]:
                result["err"] = "wrong"
            if test.get("debug"):
                result["out"] = cut(encoded, max_value)
    except TestTimeout:
        result["ms"] = int((time.perf_counter() - start) * 1000)
        result["err"] = "timeout"
    except Exception as error:  # noqa: BLE001 - erro no código do jogador vira resultado do teste
        result["ms"] = int((time.perf_counter() - start) * 1000)
        result["err"] = "runtime"
        result["msg"] = describe(error)
    finally:
        if has_timer:
            signal.setitimer(signal.ITIMER_REAL, 0)

    if test.get("debug"):
        lines = [line for line in buffer.getvalue().splitlines()]
        logs, size = [], 0
        for line in lines:
            if size >= max_logs:
                break
            piece = cut(line, max_logs - size)
            logs.append(piece)
            size += len(piece)
        result["logs"] = logs

    emit(result)
