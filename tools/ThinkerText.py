#!/usr/bin/env python3
"""Edit one thinker's existing, explicitly prefixed localization keys in isolation."""
import hashlib
import json
import os
import re
import sys
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
LOC_DIR = ROOT / "content" / "STS2Philosophers" / "localization"
OUT_BASE = ROOT / "bin" / "ThinkerText"
LANGS, KINDS, META = ("eng", "zhs"), ("events", "relics"), "meta.json"
NAME_RE = re.compile(r"^[A-Za-z][A-Za-z0-9]*(?:_[A-Za-z0-9]+)*$")
SPLIT_RE = re.compile(r"(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])")
HEX64_RE = re.compile(r"^[0-9a-f]{64}$")

def fail(msg): sys.exit(f"Error: {msg}")
def sha256(s): return hashlib.sha256(s.encode("utf-8")).hexdigest()

def no_dup(pairs):
    d = {}
    for k, v in pairs:
        if k in d: raise ValueError(f"duplicate key {k!r}")
        d[k] = v
    return d

def load_json(path):
    try: data = json.loads(path.read_text("utf-8"), object_pairs_hook=no_dup)
    except Exception as e: fail(f"{path}: {e}")
    if not isinstance(data, dict): fail(f"{path}: root must be object")
    return data

def check_map(obj, ctx, prefix=None):
    if not isinstance(obj, dict): fail(f"{ctx}: expected object")
    for k, v in obj.items():
        if not isinstance(v, str): fail(f"{ctx}: non-string value for {k!r}")
        if prefix and not k.startswith(prefix): fail(f"{ctx}: key {k!r} not for {prefix!r}")
    return obj

def atomic_write(path, data):
    text = json.dumps(data, ensure_ascii=False, indent=2) + "\n"
    fd, tmp = tempfile.mkstemp(dir=path.parent, prefix=f".{path.name}.", suffix=".tmp")
    try:
        with os.fdopen(fd, "w", encoding="utf-8", newline="\n") as f:
            f.write(text)
            f.flush()
            os.fsync(f.fileno())
        if path.exists():
            os.chmod(tmp, path.stat().st_mode & 0o777)
        os.replace(tmp, path)
    except BaseException:
        Path(tmp).unlink(missing_ok=True)
        raise

def resolve_thinker(name):
    if not NAME_RE.fullmatch(name): fail(f"invalid thinker name: {name!r}")
    parents = [ROOT / "src" / "Thinkers" / side for side in ("East", "West")]
    hits = [p for d in parents if d.is_dir() for p in d.iterdir()
            if p.name == name and p.is_dir() and not p.is_symlink()]
    # During migration a relic-only character can still be in the old location.
    legacy = ROOT / "src" / "Relics" / name
    if not hits and legacy.is_dir() and not legacy.is_symlink() and name != "Western":
        hits.append(legacy)
    if len(hits) != 1: fail(f"{'duplicate' if hits else 'missing'} thinker dir: {name}")
    out_dir = OUT_BASE / name
    if OUT_BASE.resolve() != OUT_BASE or out_dir.resolve() != out_dir: fail(f"invalid path: {out_dir}")
    return SPLIT_RE.sub("_", name).upper() + "_", out_dir

def do_export(name):
    prefix, out_dir = resolve_thinker(name)
    if out_dir.exists() or out_dir.is_symlink(): fail(f"export exists: {out_dir}")
    bundle, hashes, total = {}, {}, 0
    for lang in LANGS:
        bundle[lang], hashes[lang] = {}, {}
        for kind in KINDS:
            orig = check_map(load_json(LOC_DIR / lang / f"{kind}.json"), f"{lang}/{kind}")
            part = {k: v for k, v in orig.items() if k.startswith(prefix)}
            bundle[lang][kind], hashes[lang][kind] = part, {k: sha256(v) for k, v in part.items()}
            total += len(part)
    if not total: fail(f"no keys matching {prefix!r}")
    out_dir.mkdir(parents=True, exist_ok=False)
    for lang in LANGS: atomic_write(out_dir / f"{lang}.json", bundle[lang])
    atomic_write(out_dir / META, {"name": name, "prefix": prefix, "sha256": hashes})
    print(f"Exported {total} keys to {out_dir}")

def do_import(name):
    prefix, out_dir = resolve_thinker(name)
    if not out_dir.is_dir() or out_dir.is_symlink(): fail(f"export dir not found: {out_dir}")
    for fn in (META, *(f"{l}.json" for l in LANGS)):
        if not (p := out_dir / fn).is_file() or p.is_symlink(): fail(f"invalid file: {p}")
    meta = load_json(out_dir / META)
    if set(meta) != {"name", "prefix", "sha256"} or meta["name"] != name or meta["prefix"] != prefix:
        fail("invalid meta.json")
    hashes = meta["sha256"]
    if not isinstance(hashes, dict) or set(hashes) != set(LANGS): fail("invalid meta.json sha256")
    writes, total = [], 0
    for lang in LANGS:
        doc = load_json(out_dir / f"{lang}.json")
        if set(doc) != set(KINDS) or not isinstance(hashes[lang], dict) or set(hashes[lang]) != set(KINDS):
            fail(f"invalid structure for {lang}")
        for kind in KINDS:
            exp = check_map(hashes[lang][kind], f"meta[{lang}][{kind}]", prefix)
            if any(not HEX64_RE.fullmatch(h) for h in exp.values()): fail(f"bad sha256 in {lang}/{kind}")
            edited = check_map(doc[kind], f"{lang}.json[{kind}]", prefix)
            if set(edited) != set(exp): fail(f"{lang}/{kind}: keys added or deleted")
            loc_path = LOC_DIR / lang / f"{kind}.json"
            if loc_path.resolve() != loc_path: fail(f"refusing symlink: {loc_path}")
            raw = loc_path.read_bytes()
            try:
                orig = check_map(json.loads(raw, object_pairs_hook=no_dup), str(loc_path))
            except ValueError as exc:
                fail(f"{loc_path}: {exc}")
            cur = {k: v for k, v in orig.items() if k.startswith(prefix)}
            if set(cur) != set(exp) or any(sha256(cur[k]) != exp[k] for k in exp):
                fail(f"{lang}/{kind}: conflict, source changed after export")
            total += len(exp)
            if any(edited[k] != orig[k] for k in edited):
                orig.update(edited)
                writes.append((loc_path, raw, orig))
                hashes[lang][kind] = {k: sha256(v) for k, v in edited.items()}
    if not total: fail(f"no keys matching {prefix!r}")
    for path, raw, _ in writes:
        if path.read_bytes() != raw: fail(f"concurrent edit: {path}")
    for path, _, data in writes:
        atomic_write(path, data)
    if writes:
        atomic_write(out_dir / META, meta)
    print(f"Updated {len(writes)} file(s)." if writes else "No changes.")

if __name__ == "__main__":
    if len(sys.argv) != 3 or sys.argv[1] not in ("export", "import"):
        fail("usage: python3 tools/ThinkerText.py <export|import> <Name>")
    (do_export if sys.argv[1] == "export" else do_import)(sys.argv[2])
