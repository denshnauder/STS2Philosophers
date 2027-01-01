#!/usr/bin/env python3
"""Offline archival tool for reviewed STS2Philosophers release packages.

Requires an explicit reviewed evidence JSON file and an explicit package
directory. Verifies repository identity, commit existence, clean build
evidence, exact package filenames, SHA-256 digests, mod ID, and version,
rejects symlinks/illegal paths/overwrites, and atomically writes the three
package files plus manifest.json under:
    bin/reviewed_releases/<version>/<full_commit>/

This tool never endorses unreviewed packages, never guesses the latest build
from ordinary build output directories, and never installs or writes to Steam.
"""

from __future__ import annotations

import argparse
import copy
from dataclasses import dataclass
from datetime import datetime, timezone
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import stat
import subprocess
import sys
import tempfile
from typing import Any


REPO_ROOT = Path(__file__).resolve().parents[1]
EXPECTED_MOD_ID = "STS2Philosophers"
REQUIRED_FILES = (
    "STS2Philosophers.dll",
    "STS2Philosophers.pck",
    "STS2Philosophers.json",
)
REQUIRED_FILES_SET = frozenset(REQUIRED_FILES)
REQUIRED_EVIDENCE_KEYS = (
    "source",
    "branch",
    "commit",
    "uncommitted",
    "build",
    "version",
    "sha256",
)
MANIFEST_FILENAME = "manifest.json"
MANIFEST_SCHEMA_VERSION = 1
ARCHIVE_POLICY = "reviewed_evidence_only_no_endorsement"
CHUNK_SIZE = 65536
MAX_JSON_BYTES = 10 * 1024 * 1024

COMMIT_RE = re.compile(r"^[0-9a-f]{40}$")
SHA256_RE = re.compile(r"^[0-9a-fA-F]{64}$")
VERSION_RE = re.compile(r"^[0-9]+(?:\.[0-9]+)+(?:_[0-9A-Za-z]+)?$")
INVALID_BRANCH_CHARS = set(" ~^:?*[\\\x7f")

_DARWIN_ROOT_ALIASES = {
    Path("/tmp"): "private/tmp",
    Path("/var"): "private/var",
    Path("/etc"): "private/etc",
}


class ArchiveError(ValueError):
    """Raised when reviewed release verification or atomic archival fails."""


@dataclass(frozen=True)
class ArchiveResult:
    """Result metadata returned after a successful atomic archive."""

    archive_dir: Path
    manifest_path: Path
    version: str
    commit: str
    sha256: dict[str, str]


def _validate_raw_path_text(raw: Any, label: str) -> str:
    if not isinstance(raw, str):
        raise ArchiveError(f"{label} must be a string path")
    if not raw or not raw.strip():
        raise ArchiveError(f"{label} must not be empty")
    if any(ch in raw for ch in ("\x00", "\r", "\n")):
        raise ArchiveError(f"{label} contains illegal control characters")
    if os.sep != "\\" and "\\" in raw:
        raise ArchiveError(f"{label} contains illegal path separator: {raw}")
    if ".." in raw.replace("\\", "/").split("/"):
        raise ArchiveError(f"{label} must not contain '..' traversal segments: {raw}")
    return raw


def _is_darwin_root_alias(path: Path) -> bool:
    if sys.platform != "darwin":
        return False
    expected = _DARWIN_ROOT_ALIASES.get(path)
    if expected is None:
        return False
    try:
        return os.readlink(path).lstrip("/") == expected
    except OSError:
        return False


def _ensure_no_symlinks(path_input: str | os.PathLike[str], label: str) -> Path:
    raw = _validate_raw_path_text(os.fspath(path_input), label)
    parsed = Path(raw)
    if parsed.is_absolute():
        abs_path = Path(parsed.anchor).joinpath(*(p for p in parsed.parts[1:] if p != "."))
    else:
        abs_path = Path(os.getcwd()).joinpath(*(p for p in parsed.parts if p != "."))

    current = Path(abs_path.anchor)
    for part in abs_path.parts[1:]:
        current = current / part
        if os.path.islink(current):
            is_final = current == abs_path
            if not is_final and _is_darwin_root_alias(current):
                continue
            raise ArchiveError(f"{label} must not be or traverse a symlink: {current}")
    return abs_path.resolve(strict=False)


def _open_regular_readonly(path: Path, label: str) -> int:
    flags = os.O_RDONLY | getattr(os, "O_NOFOLLOW", 0)
    try:
        fd = os.open(path, flags)
    except OSError as exc:
        raise ArchiveError(f"cannot open {label} as a regular file: {path} ({exc})") from exc
    try:
        st = os.fstat(fd)
        if not stat.S_ISREG(st.st_mode):
            raise ArchiveError(f"{label} must be a regular file: {path}")
    except BaseException:
        os.close(fd)
        raise
    return fd


def _read_regular_bytes(path: Path, label: str, max_bytes: int | None = None) -> bytes:
    fd = _open_regular_readonly(path, label)
    with os.fdopen(fd, "rb") as stream:
        if max_bytes is None:
            return stream.read()
        data = stream.read(max_bytes + 1)
        if len(data) > max_bytes:
            raise ArchiveError(f"{label} exceeds maximum allowed size ({max_bytes} bytes): {path}")
        return data


def _hash_regular_file(path: Path, label: str) -> tuple[str, int]:
    fd = _open_regular_readonly(path, label)
    hasher = hashlib.sha256()
    total_bytes = 0
    with os.fdopen(fd, "rb") as stream:
        while True:
            chunk = stream.read(CHUNK_SIZE)
            if not chunk:
                break
            hasher.update(chunk)
            total_bytes += len(chunk)
    return hasher.hexdigest(), total_bytes


def _reject_duplicate_keys(pairs: list[tuple[str, Any]]) -> dict[str, Any]:
    result: dict[str, Any] = {}
    for key, value in pairs:
        if key in result:
            raise ArchiveError(f"duplicate JSON key: {key}")
        result[key] = value
    return result


def _reject_non_standard_constant(token: str) -> Any:
    raise ArchiveError(f"non-standard JSON constant: {token}")


def _load_strict_json_bytes(raw_bytes: bytes, label: str) -> dict[str, Any]:
    try:
        text = raw_bytes.decode("utf-8")
    except UnicodeDecodeError as exc:
        raise ArchiveError(f"{label} is not valid UTF-8: {exc}") from exc
    try:
        parsed = json.loads(
            text,
            object_pairs_hook=_reject_duplicate_keys,
            parse_constant=_reject_non_standard_constant,
        )
    except ArchiveError:
        raise
    except json.JSONDecodeError as exc:
        raise ArchiveError(f"{label} is not valid JSON: {exc}") from exc
    if not isinstance(parsed, dict):
        raise ArchiveError(f"{label} must be a JSON object")
    return parsed


def _run_git(repo_root: Path, args: list[str]) -> str:
    env = dict(os.environ)
    env["GIT_TERMINAL_PROMPT"] = "0"
    try:
        completed = subprocess.run(
            ["git", "-C", str(repo_root), *args],
            stdin=subprocess.DEVNULL,
            capture_output=True,
            text=True,
            env=env,
            timeout=15,
            check=False,
        )
    except (OSError, subprocess.SubprocessError) as exc:
        raise ArchiveError(f"read-only git check failed ({' '.join(args)}): {exc}") from exc
    if completed.returncode != 0:
        detail = completed.stderr.strip() or completed.stdout.strip() or f"exit {completed.returncode}"
        raise ArchiveError(f"git command failed ({' '.join(args)}): {detail}")
    return completed.stdout.strip()


def _verify_git_repo(repo_root: Path) -> Path:
    resolved = _ensure_no_symlinks(repo_root, "repository root")
    try:
        st = os.lstat(resolved)
    except OSError as exc:
        raise ArchiveError(f"repository root does not exist: {resolved}") from exc
    if not stat.S_ISDIR(st.st_mode):
        raise ArchiveError(f"repository root must be a directory: {resolved}")

    inside = _run_git(resolved, ["rev-parse", "--is-inside-work-tree"])
    if inside != "true":
        raise ArchiveError(f"repository root is not a git work tree: {resolved}")

    toplevel_raw = _run_git(resolved, ["rev-parse", "--show-toplevel"])
    toplevel = _ensure_no_symlinks(toplevel_raw, "git toplevel")
    if toplevel != resolved:
        raise ArchiveError(
            f"repository root must match git toplevel: {resolved} != {toplevel}"
        )
    return resolved


def _verify_git_commit(repo_root: Path, commit: str) -> None:
    obj_type = _run_git(repo_root, ["cat-file", "-t", commit])
    if obj_type != "commit":
        raise ArchiveError(f"git object {commit} is {obj_type!r}, expected 'commit'")


def _validate_branch_name(branch: Any) -> str:
    if not isinstance(branch, str) or not branch or branch != branch.strip():
        raise ArchiveError("evidence branch must be a non-empty string without surrounding whitespace")
    if branch.startswith("-") or branch.startswith("/") or branch.endswith("/"):
        raise ArchiveError(f"evidence branch has illegal format: {branch}")
    if branch.startswith(".") or branch.endswith(".") or branch.endswith(".lock"):
        raise ArchiveError(f"evidence branch has illegal format: {branch}")
    if ".." in branch or "//" in branch or "@{" in branch or branch == "@":
        raise ArchiveError(f"evidence branch has illegal format: {branch}")
    if any(ord(ch) < 32 or ch in INVALID_BRANCH_CHARS for ch in branch):
        raise ArchiveError(f"evidence branch contains illegal characters: {branch}")
    return branch


def _validate_build_paths(build: Any) -> list[str]:
    if not isinstance(build, list) or len(build) != len(REQUIRED_FILES):
        raise ArchiveError(
            f"evidence build must be a list of exactly {len(REQUIRED_FILES)} artifact paths"
        )
    validated: list[str] = []
    seen_names: set[str] = set()
    for index, item in enumerate(build):
        raw_path = _validate_raw_path_text(item, f"evidence build[{index}]")
        if not os.path.isabs(raw_path):
            raise ArchiveError(f"evidence build[{index}] must be an absolute path: {raw_path}")
        _ensure_no_symlinks(raw_path, f"evidence build[{index}]")
        filename = Path(raw_path).name
        if filename not in REQUIRED_FILES_SET:
            raise ArchiveError(
                f"evidence build[{index}] filename must be one of {sorted(REQUIRED_FILES_SET)}: {filename}"
            )
        if filename in seen_names:
            raise ArchiveError(f"evidence build contains duplicate filename: {filename}")
        seen_names.add(filename)
        validated.append(raw_path)
    if seen_names != REQUIRED_FILES_SET:
        missing = sorted(REQUIRED_FILES_SET - seen_names)
        raise ArchiveError(f"evidence build is missing required artifacts: {missing}")
    return validated


def _validate_evidence(
    evidence: dict[str, Any],
    repo_root: Path,
) -> tuple[str, str, str, list[str], dict[str, str]]:
    missing_keys = [key for key in REQUIRED_EVIDENCE_KEYS if key not in evidence]
    if missing_keys:
        raise ArchiveError(f"evidence is missing required fields: {missing_keys}")

    source_raw = _validate_raw_path_text(evidence["source"], "evidence source")
    if not os.path.isabs(source_raw):
        raise ArchiveError(f"evidence source must be an absolute path: {source_raw}")
    resolved_source = _ensure_no_symlinks(source_raw, "evidence source")
    if resolved_source != repo_root:
        raise ArchiveError(
            f"evidence source does not match current repository: {resolved_source} != {repo_root}"
        )

    branch = _validate_branch_name(evidence["branch"])

    commit = evidence["commit"]
    if not isinstance(commit, str) or not COMMIT_RE.fullmatch(commit):
        raise ArchiveError(
            f"evidence commit must be a full 40-character lowercase hex SHA: {commit!r}"
        )
    _verify_git_commit(repo_root, commit)

    uncommitted = evidence["uncommitted"]
    if not isinstance(uncommitted, list) or len(uncommitted) != 0:
        raise ArchiveError(
            "evidence uncommitted must be an empty list []; mixed/uncommitted builds are rejected"
        )

    build_paths = _validate_build_paths(evidence["build"])

    version = evidence["version"]
    if not isinstance(version, str) or not VERSION_RE.fullmatch(version):
        raise ArchiveError(f"evidence version has illegal format: {version!r}")

    sha256_map = evidence["sha256"]
    if not isinstance(sha256_map, dict):
        raise ArchiveError("evidence sha256 must be a JSON object")
    if set(sha256_map.keys()) != REQUIRED_FILES_SET:
        raise ArchiveError(
            f"evidence sha256 keys must be strictly {sorted(REQUIRED_FILES_SET)}, "
            f"got {sorted(sha256_map.keys())}"
        )
    normalized_sha256: dict[str, str] = {}
    for filename in REQUIRED_FILES:
        digest = sha256_map[filename]
        if not isinstance(digest, str) or not SHA256_RE.fullmatch(digest):
            raise ArchiveError(f"evidence sha256[{filename}] must be a 64-char hex digest")
        normalized_sha256[filename] = digest.lower()

    return branch, commit, version, build_paths, normalized_sha256


def _validate_package_dir(package_dir: Path, evidence_path: Path) -> None:
    try:
        st = os.lstat(package_dir)
    except OSError as exc:
        raise ArchiveError(f"package directory does not exist: {package_dir}") from exc
    if not stat.S_ISDIR(st.st_mode):
        raise ArchiveError(f"package path must be a directory: {package_dir}")

    entry_names: set[str] = set()
    try:
        with os.scandir(package_dir) as entries:
            for entry in entries:
                if entry.is_symlink():
                    raise ArchiveError(f"package directory contains a symlink: {entry.path}")
                if not entry.is_file(follow_symlinks=False):
                    raise ArchiveError(
                        f"package directory contains a non-regular entry: {entry.path}"
                    )
                entry_names.add(entry.name)
    except OSError as exc:
        raise ArchiveError(f"failed to inspect package directory {package_dir}: {exc}") from exc

    allowed_names = set(REQUIRED_FILES_SET)
    if (
        evidence_path.parent == package_dir
        and evidence_path.name not in REQUIRED_FILES_SET
    ):
        allowed_names.add(evidence_path.name)

    missing = sorted(REQUIRED_FILES_SET - entry_names)
    if missing:
        raise ArchiveError(f"package directory is missing required files: {missing}")
    extra = sorted(entry_names - allowed_names)
    if extra:
        raise ArchiveError(
            f"package directory contains unexpected files (refusing mixed contents): {extra}"
        )


def _validate_mod_manifest(mod_manifest: dict[str, Any], expected_version: str) -> dict[str, Any]:
    mod_id = mod_manifest.get("id")
    if mod_id != EXPECTED_MOD_ID:
        raise ArchiveError(
            f"STS2Philosophers.json id mismatch: expected {EXPECTED_MOD_ID!r}, got {mod_id!r}"
        )
    mod_version = mod_manifest.get("version")
    if mod_version != expected_version:
        raise ArchiveError(
            f"STS2Philosophers.json version mismatch: expected {expected_version!r}, "
            f"got {mod_version!r}"
        )
    if "has_dll" in mod_manifest and mod_manifest["has_dll"] is not True:
        raise ArchiveError("STS2Philosophers.json must have has_dll=true")
    if "has_pck" in mod_manifest and mod_manifest["has_pck"] is not True:
        raise ArchiveError("STS2Philosophers.json must have has_pck=true")
    return mod_manifest


def _copy_file_verified(
    src_path: Path,
    dst_path: Path,
    expected_sha256: str,
    label: str,
) -> int:
    src_fd = _open_regular_readonly(src_path, label)
    dst_flags = os.O_WRONLY | os.O_CREAT | os.O_EXCL | getattr(os, "O_NOFOLLOW", 0)
    try:
        dst_fd = os.open(dst_path, dst_flags, 0o644)
    except BaseException:
        os.close(src_fd)
        raise

    hasher = hashlib.sha256()
    total_bytes = 0
    with os.fdopen(src_fd, "rb") as src_stream, os.fdopen(dst_fd, "wb") as dst_stream:
        while True:
            chunk = src_stream.read(CHUNK_SIZE)
            if not chunk:
                break
            hasher.update(chunk)
            dst_stream.write(chunk)
            total_bytes += len(chunk)
        dst_stream.flush()
        os.fsync(dst_stream.fileno())

    actual_sha256 = hasher.hexdigest()
    if actual_sha256 != expected_sha256:
        raise ArchiveError(
            f"sha256 mismatch while staging {label}: expected {expected_sha256}, got {actual_sha256}"
        )
    return total_bytes


def _write_json_exclusive(dst_path: Path, payload: dict[str, Any]) -> None:
    encoded = (json.dumps(payload, ensure_ascii=False, indent=2) + "\n").encode("utf-8")
    dst_flags = os.O_WRONLY | os.O_CREAT | os.O_EXCL | getattr(os, "O_NOFOLLOW", 0)
    dst_fd = os.open(dst_path, dst_flags, 0o644)
    with os.fdopen(dst_fd, "wb") as dst_stream:
        dst_stream.write(encoded)
        dst_stream.flush()
        os.fsync(dst_stream.fileno())


def _fsync_dir(dir_path: Path) -> None:
    flags = os.O_RDONLY | getattr(os, "O_DIRECTORY", 0) | getattr(os, "O_NOFOLLOW", 0)
    try:
        dir_fd = os.open(dir_path, flags)
    except OSError:
        return
    try:
        os.fsync(dir_fd)
    except OSError:
        pass
    finally:
        os.close(dir_fd)


def _ensure_directory_tree(target_dir: Path) -> list[Path]:
    parts_to_create: list[Path] = []
    probe = target_dir
    while not os.path.lexists(probe):
        parts_to_create.append(probe)
        parent = probe.parent
        if parent == probe:
            break
        probe = parent
    if os.path.islink(probe) or not os.path.isdir(probe):
        raise ArchiveError(f"archive parent is not a real directory: {probe}")
    created: list[Path] = []
    for directory in reversed(parts_to_create):
        if os.path.islink(directory):
            raise ArchiveError(f"archive path component must not be a symlink: {directory}")
        os.mkdir(directory, 0o755)
        created.append(directory)
    return created


def archive_reviewed_release(
    evidence_path: str | os.PathLike[str],
    package_dir: str | os.PathLike[str],
    repo_root: str | os.PathLike[str] | None = None,
    archive_root: str | os.PathLike[str] | None = None,
) -> ArchiveResult:
    """Validate reviewed release evidence and atomically archive the package."""
    resolved_repo_root = _verify_git_repo(REPO_ROOT if repo_root is None else Path(repo_root))
    resolved_evidence_path = _ensure_no_symlinks(evidence_path, "evidence file")
    resolved_package_dir = _ensure_no_symlinks(package_dir, "package directory")

    evidence_bytes = _read_regular_bytes(
        resolved_evidence_path, "evidence file", max_bytes=MAX_JSON_BYTES
    )
    evidence_sha256 = hashlib.sha256(evidence_bytes).hexdigest()
    evidence = _load_strict_json_bytes(evidence_bytes, "evidence file")

    branch, commit, version, build_paths, expected_sha256 = _validate_evidence(
        evidence, resolved_repo_root
    )
    _validate_package_dir(resolved_package_dir, resolved_evidence_path)

    # Phase 1: Verify all three package files and mod manifest before touching disk.
    mod_manifest: dict[str, Any] | None = None
    for filename in REQUIRED_FILES:
        file_path = resolved_package_dir / filename
        if filename == "STS2Philosophers.json":
            raw_json = _read_regular_bytes(file_path, filename, max_bytes=MAX_JSON_BYTES)
            actual_sha256 = hashlib.sha256(raw_json).hexdigest()
            if actual_sha256 != expected_sha256[filename]:
                raise ArchiveError(
                    f"sha256 mismatch for {filename}: expected {expected_sha256[filename]}, "
                    f"got {actual_sha256}"
                )
            parsed_manifest = _load_strict_json_bytes(raw_json, filename)
            mod_manifest = _validate_mod_manifest(parsed_manifest, version)
        else:
            actual_sha256, _ = _hash_regular_file(file_path, filename)
            if actual_sha256 != expected_sha256[filename]:
                raise ArchiveError(
                    f"sha256 mismatch for {filename}: expected {expected_sha256[filename]}, "
                    f"got {actual_sha256}"
                )

    assert mod_manifest is not None

    if archive_root is None:
        resolved_archive_root = resolved_repo_root / "bin" / "reviewed_releases"
        ancestors_to_check = (
            resolved_repo_root / "bin",
            resolved_archive_root,
        )
    else:
        resolved_archive_root = _ensure_no_symlinks(archive_root, "archive root")
        ancestors_to_check = (resolved_archive_root,)

    version_dir = resolved_archive_root / version
    target_dir = version_dir / commit
    _ensure_no_symlinks(target_dir, "archive target")

    for ancestor in (*ancestors_to_check, version_dir):
        if os.path.lexists(ancestor) and not os.path.isdir(ancestor):
            raise ArchiveError(f"archive parent exists and is not a directory: {ancestor}")
    if os.path.lexists(target_dir):
        raise ArchiveError(f"archive target already exists (refusing to overwrite): {target_dir}")

    # Phase 2: Stage in the same parent directory and publish atomically.
    created_dirs: list[Path] = []
    staging_dir: Path | None = None
    published = False
    try:
        created_dirs = _ensure_directory_tree(version_dir)
        staging_dir = Path(tempfile.mkdtemp(prefix=f".staging_{commit}_", dir=version_dir))

        file_records: dict[str, dict[str, Any]] = {}
        for filename in REQUIRED_FILES:
            src_file = resolved_package_dir / filename
            dst_file = staging_dir / filename
            byte_size = _copy_file_verified(src_file, dst_file, expected_sha256[filename], filename)
            file_records[filename] = {
                "sha256": expected_sha256[filename],
                "size": byte_size,
            }

        manifest_payload: dict[str, Any] = {
            "schema_version": MANIFEST_SCHEMA_VERSION,
            "archive_policy": ARCHIVE_POLICY,
            "archived_at": datetime.now(timezone.utc).isoformat(),
            "id": EXPECTED_MOD_ID,
            "version": version,
            "source": str(resolved_repo_root),
            "branch": branch,
            "commit": commit,
            "uncommitted": [],
            "build": list(build_paths),
            "archive_dir": str(target_dir),
            "source_inputs": {
                "evidence_file": str(resolved_evidence_path),
                "evidence_sha256": evidence_sha256,
                "package_dir": str(resolved_package_dir),
            },
            "files": file_records,
            "sha256": dict(expected_sha256),
            "mod_manifest": copy.deepcopy(mod_manifest),
            "evidence": copy.deepcopy(evidence),
        }

        _write_json_exclusive(staging_dir / MANIFEST_FILENAME, manifest_payload)
        _fsync_dir(staging_dir)

        if os.path.lexists(target_dir):
            raise ArchiveError(
                f"archive target already exists (refusing to overwrite): {target_dir}"
            )
        try:
            os.rename(staging_dir, target_dir)
        except OSError as exc:
            raise ArchiveError(
                f"failed to atomically publish archive target {target_dir}: {exc}"
            ) from exc
        published = True
        _fsync_dir(version_dir)
    finally:
        if not published:
            if staging_dir is not None and os.path.lexists(staging_dir):
                shutil.rmtree(staging_dir, ignore_errors=True)
            for directory in reversed(created_dirs):
                try:
                    directory.rmdir()
                except OSError:
                    pass

    return ArchiveResult(
        archive_dir=target_dir,
        manifest_path=target_dir / MANIFEST_FILENAME,
        version=version,
        commit=commit,
        sha256=dict(expected_sha256),
    )


def build_parser() -> argparse.ArgumentParser:
    parser = argparse.ArgumentParser(
        description=(
            "Archive an explicitly supplied, already-reviewed STS2Philosophers release "
            "package under bin/reviewed_releases/<version>/<full_commit>/."
        )
    )
    parser.add_argument(
        "--evidence",
        required=True,
        help="Path to the explicit reviewed evidence JSON file (e.g. deployment.json).",
    )
    parser.add_argument(
        "--package-dir",
        required=True,
        help="Path to the explicit directory containing STS2Philosophers.dll/.pck/.json.",
    )
    parser.add_argument(
        "--repo",
        default=None,
        help="Optional git repository root path (defaults to this repository).",
    )
    return parser


def main(argv: list[str] | None = None) -> int:
    args = build_parser().parse_args(argv)
    result = archive_reviewed_release(
        evidence_path=args.evidence,
        package_dir=args.package_dir,
        repo_root=args.repo,
    )
    print(
        json.dumps(
            {
                "archive_dir": str(result.archive_dir),
                "manifest_path": str(result.manifest_path),
                "version": result.version,
                "commit": result.commit,
                "sha256": result.sha256,
            },
            ensure_ascii=False,
            indent=2,
        )
    )
    return 0


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except (ArchiveError, OSError) as error:
        print(f"error: {error}", file=sys.stderr)
        raise SystemExit(1)
