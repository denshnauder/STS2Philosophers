"""Unit tests for tools/ArchiveReviewedRelease.py.

All tests run exclusively inside isolated temporary directories and temporary
git repositories. They never touch the real game/Steam paths, existing release
directories, or the main repository git state.
"""

from __future__ import annotations

import hashlib
import io
import json
import os
from pathlib import Path
import subprocess
import sys
import tempfile
import unittest
from unittest import mock

TOOLS_DIR = Path(__file__).resolve().parents[1] / "tools"
if str(TOOLS_DIR) not in sys.path:
    sys.path.insert(0, str(TOOLS_DIR))

import ArchiveReviewedRelease as archive_tool  # noqa: E402


def _sha256_bytes(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


class ArchiveReviewedReleaseTests(unittest.TestCase):
    def setUp(self) -> None:
        self._tempdir = tempfile.TemporaryDirectory(prefix="sts2_archive_test_")
        self.root = Path(self._tempdir.name).resolve()
        self.repo_dir = self.root / "repo"
        self.repo_dir.mkdir()
        self.commit = self._init_git_repo(self.repo_dir, "initial commit")
        self.package_dir = self.root / "package"
        self.package_dir.mkdir()
        self.fake_steam_target = self.root / "fake_steam_never_touched" / "STS2Philosophers"
        self.evidence_path = self.root / "deployment.json"

    def tearDown(self) -> None:
        self._tempdir.cleanup()

    def _run_git(self, repo_dir: Path, *args: str) -> str:
        env = dict(os.environ)
        env.update(
            {
                "GIT_TERMINAL_PROMPT": "0",
                "GIT_AUTHOR_NAME": "Test User",
                "GIT_AUTHOR_EMAIL": "test@example.invalid",
                "GIT_COMMITTER_NAME": "Test User",
                "GIT_COMMITTER_EMAIL": "test@example.invalid",
            }
        )
        completed = subprocess.run(
            [
                "git",
                "-C",
                str(repo_dir),
                "-c",
                "commit.gpgsign=false",
                "-c",
                "core.hooksPath=/dev/null",
                *args,
            ],
            stdin=subprocess.DEVNULL,
            capture_output=True,
            text=True,
            env=env,
            check=True,
        )
        return completed.stdout.strip()

    def _init_git_repo(self, repo_dir: Path, message: str) -> str:
        self._run_git(repo_dir, "init")
        (repo_dir / "README.txt").write_text("fixture\n", encoding="utf-8")
        self._run_git(repo_dir, "add", "README.txt")
        self._run_git(repo_dir, "commit", "-m", message)
        return self._run_git(repo_dir, "rev-parse", "HEAD")

    def _add_commit(self, repo_dir: Path, filename: str, content: str, message: str) -> str:
        (repo_dir / filename).write_text(content, encoding="utf-8")
        self._run_git(repo_dir, "add", filename)
        self._run_git(repo_dir, "commit", "-m", message)
        return self._run_git(repo_dir, "rev-parse", "HEAD")

    def _write_valid_package(
        self,
        package_dir: Path | None = None,
        version: str = "0.5.39",
        mod_id: str = "STS2Philosophers",
        dll_bytes: bytes = b"fake-reviewed-dll-payload",
        pck_bytes: bytes = b"fake-reviewed-pck-payload",
        extra_manifest_fields: dict | None = None,
    ) -> dict[str, str]:
        target_dir = self.package_dir if package_dir is None else package_dir
        manifest_obj = {
            "id": mod_id,
            "name": "STS2 Philosophers",
            "version": version,
            "min_game_version": "0.111.0",
            "has_pck": True,
            "has_dll": True,
            "affects_gameplay": True,
        }
        if extra_manifest_fields:
            manifest_obj.update(extra_manifest_fields)
        json_bytes = (json.dumps(manifest_obj, indent=2) + "\n").encode("utf-8")

        (target_dir / "STS2Philosophers.dll").write_bytes(dll_bytes)
        (target_dir / "STS2Philosophers.pck").write_bytes(pck_bytes)
        (target_dir / "STS2Philosophers.json").write_bytes(json_bytes)
        return {
            "STS2Philosophers.dll": _sha256_bytes(dll_bytes),
            "STS2Philosophers.pck": _sha256_bytes(pck_bytes),
            "STS2Philosophers.json": _sha256_bytes(json_bytes),
        }

    def _build_evidence(
        self,
        sha256_map: dict[str, str],
        version: str = "0.5.39",
        commit: str | None = None,
        source: str | None = None,
        branch: str = "release_0539_reviewed",
        uncommitted: object = None,
        build: object = None,
    ) -> dict:
        return {
            "source": str(self.repo_dir) if source is None else source,
            "branch": branch,
            "commit": self.commit if commit is None else commit,
            "uncommitted": [] if uncommitted is None else uncommitted,
            "build": (
                [
                    "/private/tmp/sts2_0539/artifacts/STS2Philosophers.dll",
                    "/private/tmp/sts2_0539/STS2Philosophers.pck",
                    f"{self.repo_dir}/STS2Philosophers.json",
                ]
                if build is None
                else build
            ),
            "version": version,
            "sha256": sha256_map,
            "output": str(self.repo_dir / "bin" / "reviewed_releases" / version),
            "target": str(self.fake_steam_target),
            "rollback": str(self.repo_dir / "bin" / "deploy_backups" / "backup_0539" / "rollback.json"),
            "time": "2026-12-20T10:00:00+08:00",
            "issues": [217, 218],
        }

    def _write_evidence(self, payload: dict, path: Path | None = None) -> Path:
        target = self.evidence_path if path is None else path
        target.write_text(json.dumps(payload, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        return target

    def test_archive_success_writes_three_files_and_manifest(self) -> None:
        digests = self._write_valid_package()
        evidence = self._build_evidence(digests)
        evidence_file = self._write_evidence(evidence)
        expected_evidence_sha = _sha256_bytes(evidence_file.read_bytes())

        result = archive_tool.archive_reviewed_release(
            evidence_path=evidence_file,
            package_dir=self.package_dir,
            repo_root=self.repo_dir,
        )

        expected_dir = self.repo_dir / "bin" / "reviewed_releases" / "0.5.39" / self.commit
        self.assertEqual(result.archive_dir, expected_dir)
        self.assertEqual(result.manifest_path, expected_dir / "manifest.json")
        self.assertEqual(result.version, "0.5.39")
        self.assertEqual(result.commit, self.commit)

        entries = sorted(p.name for p in expected_dir.iterdir())
        self.assertEqual(
            entries,
            [
                "STS2Philosophers.dll",
                "STS2Philosophers.json",
                "STS2Philosophers.pck",
                "manifest.json",
            ],
        )
        # No leftover staging directories in version directory.
        version_entries = [p.name for p in expected_dir.parent.iterdir()]
        self.assertEqual(version_entries, [self.commit])

        for filename, digest in digests.items():
            archived_bytes = (expected_dir / filename).read_bytes()
            self.assertEqual(_sha256_bytes(archived_bytes), digest)
            self.assertEqual(archived_bytes, (self.package_dir / filename).read_bytes())

        manifest = json.loads((expected_dir / "manifest.json").read_text(encoding="utf-8"))
        self.assertEqual(manifest["schema_version"], 1)
        self.assertEqual(manifest["archive_policy"], "reviewed_evidence_only_no_endorsement")
        self.assertEqual(manifest["id"], "STS2Philosophers")
        self.assertEqual(manifest["version"], "0.5.39")
        self.assertEqual(manifest["source"], str(self.repo_dir))
        self.assertEqual(manifest["branch"], "release_0539_reviewed")
        self.assertEqual(manifest["commit"], self.commit)
        self.assertEqual(manifest["uncommitted"], [])
        self.assertEqual(manifest["build"], evidence["build"])
        self.assertEqual(manifest["sha256"], digests)
        self.assertEqual(manifest["source_inputs"]["evidence_file"], str(evidence_file))
        self.assertEqual(manifest["source_inputs"]["evidence_sha256"], expected_evidence_sha)
        self.assertEqual(manifest["source_inputs"]["package_dir"], str(self.package_dir))
        self.assertEqual(manifest["evidence"], evidence)
        self.assertEqual(manifest["mod_manifest"]["id"], "STS2Philosophers")
        self.assertEqual(manifest["mod_manifest"]["version"], "0.5.39")
        for filename, digest in digests.items():
            self.assertEqual(manifest["files"][filename]["sha256"], digest)
            self.assertEqual(
                manifest["files"][filename]["size"],
                (self.package_dir / filename).stat().st_size,
            )

        # Tool must never touch Steam/install targets.
        self.assertFalse(self.fake_steam_target.exists())
        self.assertFalse(self.fake_steam_target.parent.exists())

    def test_archive_success_when_evidence_resides_inside_package_dir(self) -> None:
        digests = self._write_valid_package()
        evidence = self._build_evidence(digests)
        inline_evidence = self._write_evidence(evidence, path=self.package_dir / "deployment.json")

        result = archive_tool.archive_reviewed_release(
            evidence_path=inline_evidence,
            package_dir=self.package_dir,
            repo_root=self.repo_dir,
        )

        self.assertEqual(
            sorted(p.name for p in result.archive_dir.iterdir()),
            [
                "STS2Philosophers.dll",
                "STS2Philosophers.json",
                "STS2Philosophers.pck",
                "manifest.json",
            ],
        )
        self.assertTrue(inline_evidence.is_file())

    def test_cli_normalizes_uppercase_sha256_and_tolerates_unrelated_worktree_edits(self) -> None:
        digests = self._write_valid_package()
        upper_digests = {name: digest.upper() for name, digest in digests.items()}
        evidence = self._build_evidence(upper_digests)
        evidence_file = self._write_evidence(evidence)

        # Unrelated dirty file in the current repo working tree must not block offline archival
        # of an already-reviewed package whose evidence has uncommitted=[].
        (self.repo_dir / "UNRELATED_DRAFT.txt").write_text("wip\n", encoding="utf-8")

        stdout = io.StringIO()
        with mock.patch("sys.stdout", stdout):
            exit_code = archive_tool.main(
                [
                    "--evidence",
                    str(evidence_file),
                    "--package-dir",
                    str(self.package_dir),
                    "--repo",
                    str(self.repo_dir),
                ]
            )

        self.assertEqual(exit_code, 0)
        summary = json.loads(stdout.getvalue())
        self.assertEqual(summary["version"], "0.5.39")
        self.assertEqual(summary["commit"], self.commit)
        self.assertEqual(summary["sha256"], digests)

    def test_archive_allows_second_commit_under_same_version(self) -> None:
        digests1 = self._write_valid_package(dll_bytes=b"dll-commit-1")
        ev1 = self._write_evidence(self._build_evidence(digests1, commit=self.commit))
        res1 = archive_tool.archive_reviewed_release(ev1, self.package_dir, repo_root=self.repo_dir)

        commit2 = self._add_commit(self.repo_dir, "second.txt", "v2\n", "second commit")
        pkg2 = self.root / "package2"
        pkg2.mkdir()
        digests2 = self._write_valid_package(package_dir=pkg2, dll_bytes=b"dll-commit-2")
        ev2 = self._write_evidence(
            self._build_evidence(digests2, commit=commit2), path=self.root / "deployment2.json"
        )
        res2 = archive_tool.archive_reviewed_release(ev2, pkg2, repo_root=self.repo_dir)

        self.assertEqual(res1.archive_dir.parent, res2.archive_dir.parent)
        self.assertNotEqual(res1.archive_dir, res2.archive_dir)
        self.assertEqual((res1.archive_dir / "STS2Philosophers.dll").read_bytes(), b"dll-commit-1")
        self.assertEqual((res2.archive_dir / "STS2Philosophers.dll").read_bytes(), b"dll-commit-2")

    def test_reject_wrong_source_repo(self) -> None:
        other_repo = self.root / "other_repo"
        other_repo.mkdir()
        self._init_git_repo(other_repo, "other")

        digests = self._write_valid_package()
        evidence = self._build_evidence(digests, source=str(other_repo))
        evidence_file = self._write_evidence(evidence)

        with self.assertRaisesRegex(archive_tool.ArchiveError, "source does not match"):
            archive_tool.archive_reviewed_release(evidence_file, self.package_dir, repo_root=self.repo_dir)
        self.assertFalse((self.repo_dir / "bin").exists())

    def test_reject_short_or_malformed_commit(self) -> None:
        digests = self._write_valid_package()
        for bad_commit in (self.commit[:7], self.commit.upper(), "z" * 40, ""):
            evidence = self._build_evidence(digests, commit=bad_commit)
            evidence_file = self._write_evidence(evidence)
            with self.assertRaisesRegex(archive_tool.ArchiveError, "40-character"):
                archive_tool.archive_reviewed_release(
                    evidence_file, self.package_dir, repo_root=self.repo_dir
                )

    def test_reject_nonexistent_commit_and_non_commit_object(self) -> None:
        digests = self._write_valid_package()

        missing_commit = "0" * 40
        evidence_missing = self._write_evidence(self._build_evidence(digests, commit=missing_commit))
        with self.assertRaises(archive_tool.ArchiveError):
            archive_tool.archive_reviewed_release(
                evidence_missing, self.package_dir, repo_root=self.repo_dir
            )

        blob_sha = self._run_git(self.repo_dir, "rev-parse", "HEAD:README.txt")
        evidence_blob = self._write_evidence(self._build_evidence(digests, commit=blob_sha))
        with self.assertRaisesRegex(archive_tool.ArchiveError, "expected 'commit'"):
            archive_tool.archive_reviewed_release(
                evidence_blob, self.package_dir, repo_root=self.repo_dir
            )

    def test_reject_uncommitted_or_mixed_modifications(self) -> None:
        digests = self._write_valid_package()
        for bad_uncommitted in (["src/Dirty.cs"], "none", {}, False):
            evidence = self._build_evidence(digests, uncommitted=bad_uncommitted)
            evidence_file = self._write_evidence(evidence)
            with self.assertRaisesRegex(archive_tool.ArchiveError, "uncommitted"):
                archive_tool.archive_reviewed_release(
                    evidence_file, self.package_dir, repo_root=self.repo_dir
                )

    def test_reject_sha256_mismatch(self) -> None:
        digests = self._write_valid_package()
        evidence_file = self._write_evidence(self._build_evidence(digests))
        # Tamper with DLL after evidence creation.
        (self.package_dir / "STS2Philosophers.dll").write_bytes(b"tampered-dll")

        with self.assertRaisesRegex(archive_tool.ArchiveError, "sha256 mismatch"):
            archive_tool.archive_reviewed_release(evidence_file, self.package_dir, repo_root=self.repo_dir)
        self.assertFalse((self.repo_dir / "bin").exists())

    def test_reject_version_mismatch_and_wrong_mod_id(self) -> None:
        digests = self._write_valid_package(version="0.5.38")
        evidence_file = self._write_evidence(self._build_evidence(digests, version="0.5.39"))
        with self.assertRaisesRegex(archive_tool.ArchiveError, "version mismatch"):
            archive_tool.archive_reviewed_release(evidence_file, self.package_dir, repo_root=self.repo_dir)

        digests_bad_id = self._write_valid_package(version="0.5.39", mod_id="WrongModId")
        evidence_bad_id = self._write_evidence(self._build_evidence(digests_bad_id, version="0.5.39"))
        with self.assertRaisesRegex(archive_tool.ArchiveError, "id mismatch"):
            archive_tool.archive_reviewed_release(
                evidence_bad_id, self.package_dir, repo_root=self.repo_dir
            )

    def test_reject_missing_extra_and_unexpected_package_entries(self) -> None:
        digests = self._write_valid_package()
        evidence_file = self._write_evidence(self._build_evidence(digests))

        # Extra ordinary build artifact (.pdb) must be rejected.
        pdb = self.package_dir / "STS2Philosophers.pdb"
        pdb.write_bytes(b"debug-symbols")
        with self.assertRaisesRegex(archive_tool.ArchiveError, "unexpected files"):
            archive_tool.archive_reviewed_release(evidence_file, self.package_dir, repo_root=self.repo_dir)
        pdb.unlink()

        # Subdirectory inside package_dir must be rejected.
        nested = self.package_dir / "nested"
        nested.mkdir()
        with self.assertRaisesRegex(archive_tool.ArchiveError, "non-regular entry"):
            archive_tool.archive_reviewed_release(evidence_file, self.package_dir, repo_root=self.repo_dir)
        nested.rmdir()

        # Missing required file must be rejected.
        (self.package_dir / "STS2Philosophers.pck").unlink()
        with self.assertRaisesRegex(archive_tool.ArchiveError, "missing required files"):
            archive_tool.archive_reviewed_release(evidence_file, self.package_dir, repo_root=self.repo_dir)

    def test_reject_illegal_paths_and_build_entries(self) -> None:
        digests = self._write_valid_package()

        # Illegal version with traversal.
        ev_bad_ver = self._write_evidence(self._build_evidence(digests, version="../0.5.39"))
        with self.assertRaisesRegex(archive_tool.ArchiveError, "version"):
            archive_tool.archive_reviewed_release(ev_bad_ver, self.package_dir, repo_root=self.repo_dir)

        # Relative build path.
        ev_rel_build = self._write_evidence(
            self._build_evidence(
                digests,
                build=[
                    "relative/STS2Philosophers.dll",
                    "/private/tmp/STS2Philosophers.pck",
                    "/private/tmp/STS2Philosophers.json",
                ],
            )
        )
        with self.assertRaisesRegex(archive_tool.ArchiveError, "absolute path"):
            archive_tool.archive_reviewed_release(ev_rel_build, self.package_dir, repo_root=self.repo_dir)

        # Traversal in build path.
        ev_trav_build = self._write_evidence(
            self._build_evidence(
                digests,
                build=[
                    "/private/tmp/../escape/STS2Philosophers.dll",
                    "/private/tmp/STS2Philosophers.pck",
                    "/private/tmp/STS2Philosophers.json",
                ],
            )
        )
        with self.assertRaisesRegex(archive_tool.ArchiveError, "traversal"):
            archive_tool.archive_reviewed_release(ev_trav_build, self.package_dir, repo_root=self.repo_dir)

        # Duplicate / wrong build filenames.
        ev_dup_build = self._write_evidence(
            self._build_evidence(
                digests,
                build=[
                    "/private/tmp/a/STS2Philosophers.dll",
                    "/private/tmp/b/STS2Philosophers.dll",
                    "/private/tmp/c/STS2Philosophers.json",
                ],
            )
        )
        with self.assertRaisesRegex(archive_tool.ArchiveError, "duplicate filename"):
            archive_tool.archive_reviewed_release(ev_dup_build, self.package_dir, repo_root=self.repo_dir)

        # Traversal in package_dir argument.
        ev_valid = self._write_evidence(self._build_evidence(digests))
        with self.assertRaisesRegex(archive_tool.ArchiveError, "traversal"):
            archive_tool.archive_reviewed_release(
                ev_valid,
                f"{self.package_dir}/../package",
                repo_root=self.repo_dir,
            )

    def test_reject_symlinks_across_inputs_and_archive_tree(self) -> None:
        digests = self._write_valid_package()
        evidence_file = self._write_evidence(self._build_evidence(digests))

        # 1. Symlink evidence file.
        ev_link = self.root / "evidence_link.json"
        ev_link.symlink_to(evidence_file)
        with self.assertRaisesRegex(archive_tool.ArchiveError, "symlink"):
            archive_tool.archive_reviewed_release(ev_link, self.package_dir, repo_root=self.repo_dir)

        # 2. Symlink package directory.
        pkg_link = self.root / "pkg_link"
        pkg_link.symlink_to(self.package_dir)
        with self.assertRaisesRegex(archive_tool.ArchiveError, "symlink"):
            archive_tool.archive_reviewed_release(evidence_file, pkg_link, repo_root=self.repo_dir)

        # 3. Symlink repo source in evidence.
        repo_link = self.root / "repo_link"
        repo_link.symlink_to(self.repo_dir)
        ev_repo_link = self._write_evidence(
            self._build_evidence(digests, source=str(repo_link)),
            path=self.root / "ev_repo_link.json",
        )
        with self.assertRaisesRegex(archive_tool.ArchiveError, "symlink"):
            archive_tool.archive_reviewed_release(ev_repo_link, self.package_dir, repo_root=self.repo_dir)

        # 4. Symlink inside package directory.
        real_dll = self.root / "real.dll"
        real_dll.write_bytes((self.package_dir / "STS2Philosophers.dll").read_bytes())
        (self.package_dir / "STS2Philosophers.dll").unlink()
        (self.package_dir / "STS2Philosophers.dll").symlink_to(real_dll)
        with self.assertRaisesRegex(archive_tool.ArchiveError, "symlink"):
            archive_tool.archive_reviewed_release(evidence_file, self.package_dir, repo_root=self.repo_dir)
        # Restore real file for next check.
        (self.package_dir / "STS2Philosophers.dll").unlink()
        (self.package_dir / "STS2Philosophers.dll").write_bytes(real_dll.read_bytes())

        # 5. Symlinked bin/reviewed_releases directory.
        outside_archive = self.root / "outside_archive"
        outside_archive.mkdir()
        (self.repo_dir / "bin").mkdir()
        (self.repo_dir / "bin" / "reviewed_releases").symlink_to(outside_archive)
        with self.assertRaisesRegex(archive_tool.ArchiveError, "symlink"):
            archive_tool.archive_reviewed_release(evidence_file, self.package_dir, repo_root=self.repo_dir)
        (self.repo_dir / "bin" / "reviewed_releases").unlink()

        # 6. Broken symlink at exact target path.
        version_dir = self.repo_dir / "bin" / "reviewed_releases" / "0.5.39"
        version_dir.mkdir(parents=True, exist_ok=True)
        (version_dir / self.commit).symlink_to(self.root / "does_not_exist")
        with self.assertRaisesRegex(archive_tool.ArchiveError, "symlink"):
            archive_tool.archive_reviewed_release(evidence_file, self.package_dir, repo_root=self.repo_dir)

    def test_reject_overwrite_existing_archive_and_empty_target_dir(self) -> None:
        digests = self._write_valid_package(dll_bytes=b"original-dll")
        evidence_file = self._write_evidence(self._build_evidence(digests))

        first = archive_tool.archive_reviewed_release(
            evidence_file, self.package_dir, repo_root=self.repo_dir
        )
        # Second archive to the same version + commit must be rejected without touching first.
        with self.assertRaisesRegex(archive_tool.ArchiveError, "refusing to overwrite"):
            archive_tool.archive_reviewed_release(
                evidence_file, self.package_dir, repo_root=self.repo_dir
            )
        self.assertEqual((first.archive_dir / "STS2Philosophers.dll").read_bytes(), b"original-dll")

        # Pre-existing empty directory at target must also be rejected.
        commit2 = self._add_commit(self.repo_dir, "c2.txt", "c2\n", "commit 2")
        empty_target = self.repo_dir / "bin" / "reviewed_releases" / "0.5.39" / commit2
        empty_target.mkdir(parents=True)
        ev2 = self._write_evidence(
            self._build_evidence(digests, commit=commit2), path=self.root / "ev2.json"
        )
        with self.assertRaisesRegex(archive_tool.ArchiveError, "refusing to overwrite"):
            archive_tool.archive_reviewed_release(ev2, self.package_dir, repo_root=self.repo_dir)
        self.assertEqual(list(empty_target.iterdir()), [])

    def test_reject_duplicate_json_keys_and_missing_evidence_fields(self) -> None:
        digests = self._write_valid_package()
        evidence = self._build_evidence(digests)

        # Missing required field.
        incomplete = dict(evidence)
        del incomplete["branch"]
        ev_missing = self._write_evidence(incomplete, path=self.root / "ev_missing.json")
        with self.assertRaisesRegex(archive_tool.ArchiveError, "missing required fields"):
            archive_tool.archive_reviewed_release(ev_missing, self.package_dir, repo_root=self.repo_dir)

        # Duplicate key attempt to hide uncommitted changes.
        dup_path = self.root / "ev_dup.json"
        raw_dup = (
            '{"uncommitted": ["src/Dirty.cs"], '
            + json.dumps(evidence)[1:]
        )
        dup_path.write_text(raw_dup, encoding="utf-8")
        with self.assertRaisesRegex(archive_tool.ArchiveError, "duplicate JSON key"):
            archive_tool.archive_reviewed_release(dup_path, self.package_dir, repo_root=self.repo_dir)

    def test_atomic_cleanup_leaves_no_partial_artifacts_on_rename_failure(self) -> None:
        digests = self._write_valid_package()
        evidence_file = self._write_evidence(self._build_evidence(digests))

        with mock.patch("os.rename", side_effect=OSError("simulated atomic rename failure")):
            with self.assertRaisesRegex(archive_tool.ArchiveError, "atomically publish"):
                archive_tool.archive_reviewed_release(
                    evidence_file, self.package_dir, repo_root=self.repo_dir
                )

        # Newly created archive directories and staging dir must all be cleaned up.
        self.assertFalse((self.repo_dir / "bin" / "reviewed_releases" / "0.5.39" / self.commit).exists())
        self.assertFalse((self.repo_dir / "bin").exists())


if __name__ == "__main__":
    unittest.main()
