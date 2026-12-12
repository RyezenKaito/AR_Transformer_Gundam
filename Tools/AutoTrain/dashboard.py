"""Local, read-only AutoTrain dashboard. Uses only Python's standard library."""
from __future__ import annotations

import argparse
from collections import deque
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import json
import math
from pathlib import Path
import time
from urllib.parse import parse_qs, urlsplit
import webbrowser

HERE = Path(__file__).resolve().parent
RUNS = HERE / "runs"
WEB = HERE / "dashboard"


def read_json(path):
    try:
        return json.loads(path.read_text(encoding="utf-8"))
    except (OSError, ValueError):
        return {}


def clean_numbers(value):
    if isinstance(value, float) and not math.isfinite(value):
        return None
    if isinstance(value, dict):
        return {key: clean_numbers(item) for key, item in value.items()}
    if isinstance(value, list):
        return [clean_numbers(item) for item in value]
    return value


def read_records(path):
    records = []
    try:
        with path.open(encoding="utf-8", errors="replace") as stream:
            for line in stream:
                try:
                    record = json.loads(line)
                    if isinstance(record, dict):
                        records.append(record)
                except ValueError:
                    # A writer may currently be appending the final line.
                    continue
    except OSError:
        pass
    return records


def tail(path, size=48000):
    try:
        with path.open("rb") as stream:
            prefix = stream.read(2)
            encoding = "utf-16-le" if prefix == b"\xff\xfe" else "utf-8"
            stream.seek(0, 2)
            length = stream.tell()
            offset = max(0, length - size)
            if encoding == "utf-16-le":
                offset -= offset % 2
            stream.seek(offset)
            lines = stream.read().decode(encoding, errors="replace").lstrip("\ufeff").splitlines()
            if offset:
                lines = lines[1:]
            return "\n".join(deque(lines, maxlen=180))
    except OSError:
        return ""


def file_info(path):
    try:
        stat = path.stat()
        return {"name": path.name, "bytes": stat.st_size, "modified": stat.st_mtime}
    except OSError:
        return None


def available_runs():
    if not RUNS.exists():
        return []
    return sorted((p.name for p in RUNS.iterdir() if p.is_dir() and (p / "run_meta.json").exists()), reverse=True)


def get_run(name):
    runs = available_runs()
    if name == "latest" and runs:
        name = runs[0]
    if name not in runs:
        raise FileNotFoundError("Run không tồn tại")
    return RUNS / name


def snapshot(run):
    models = {}
    meta = read_json(run / "run_meta.json")
    for name in meta.get("models", ["ppo", "advisor"]):
        if name not in ("ppo", "advisor", "alphazero"):
            continue
        folder = run / name
        train = read_records(folder / "train_log.jsonl")
        # Bound chart payload while retaining the first and latest samples.
        stride = max(1, math.ceil(len(train) / 2000))
        sampled = train[::stride]
        if train and (not sampled or sampled[-1] is not train[-1]):
            sampled.append(train[-1])
        models[name] = {
            "train": sampled, "eval": read_records(folder / "eval_log.jsonl"),
            "records": len(train), "log": tail(folder / "stdout.log"),
            "train_file": file_info(folder / "train_log.jsonl"),
            "eval_file": file_info(folder / "eval_log.jsonl"),
            "checkpoints": [info for p in ("best.pt", "last.pt") if (info := file_info(folder / p))],
            "status": read_json(folder / "training_status.json"),
        }
    console = RUNS / ("console_" + run.name[:13] + ".log")
    figures = run / "figures"
    return {"run": run.name, "path": str(run), "now": time.time(), "meta": meta,
            "pipeline": read_json(run / "pipeline_status.json"),
            "config": read_json(run / "config_effective.json"),
            "models": models, "summary": read_json(run / "summary.json"),
            "report_ready": (run / "REPORT.md").exists(), "console": tail(console),
            "figures": sorted(p.name for p in figures.glob("*.png")) if figures.exists() else []}


class Handler(BaseHTTPRequestHandler):
    def do_GET(self):
        url = urlsplit(self.path)
        query = parse_qs(url.query)
        try:
            if url.path == "/api/runs":
                self.send_json({"runs": available_runs()})
                return
            if url.path == "/api/snapshot":
                self.send_json(snapshot(get_run(query.get("run", ["latest"])[0])))
                return
            if url.path == "/file":
                run = get_run(query.get("run", ["latest"])[0])
                relative = query.get("path", [""])[0]
                path = (run / relative).resolve()
                allowed = {"REPORT.md", "summary.json", "run_meta.json", "config_effective.json"}
                for model in ("ppo", "advisor", "alphazero"):
                    allowed.update(f"{model}/{f}" for f in ("train_log.jsonl", "eval_log.jsonl", "stdout.log"))
                figure = relative.startswith("figures/") and path.suffix == ".png"
                if not path.is_relative_to(run.resolve()) or (relative not in allowed and not figure):
                    self.send_error(403)
                    return
                mime = "image/png" if figure else "text/plain; charset=utf-8"
                self.send_data(path.read_bytes(), mime)
                return
            assets = {"/": ("index.html", "text/html; charset=utf-8"),
                      "/style.css": ("style.css", "text/css; charset=utf-8"),
                      "/app.js": ("app.js", "text/javascript; charset=utf-8")}
            if url.path not in assets:
                self.send_error(404)
                return
            filename, mime = assets[url.path]
            self.send_data((WEB / filename).read_bytes(), mime)
        except FileNotFoundError:
            self.send_error(404, "Run or file not found")
        except OSError:
            self.send_error(503, "File temporarily unavailable")

    def send_json(self, data):
        self.send_data(json.dumps(clean_numbers(data), ensure_ascii=False, allow_nan=False).encode("utf-8"),
                       "application/json; charset=utf-8")

    def send_data(self, data, mime):
        self.send_response(200)
        self.send_header("Content-Type", mime)
        self.send_header("Content-Length", str(len(data)))
        self.send_header("Cache-Control", "no-store")
        self.send_header("X-Content-Type-Options", "nosniff")
        self.end_headers()
        self.wfile.write(data)

    def log_message(self, *args):
        pass


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--port", type=int, default=8765)
    parser.add_argument("--open", action="store_true")
    args = parser.parse_args()
    server = ThreadingHTTPServer(("127.0.0.1", args.port), Handler)
    url = f"http://127.0.0.1:{args.port}"
    print(f"AutoTrain dashboard: {url}", flush=True)
    if args.open:
        webbrowser.open(url)
    try:
        server.serve_forever()
    except KeyboardInterrupt:
        pass
    finally:
        server.server_close()


if __name__ == "__main__":
    main()
