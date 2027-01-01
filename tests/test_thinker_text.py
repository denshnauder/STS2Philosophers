import json
from pathlib import Path
import sys
import tempfile
import unittest
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "tools"))
import ThinkerText as text


class TextTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        root = Path(temp.name).resolve()
        (root / "src/Thinkers/East/HanFei").mkdir(parents=True)
        context = patch.multiple(text, ROOT=root, LOC_DIR=root / "loc", OUT_BASE=root / "out")
        context.start()
        self.addCleanup(context.stop)
        self.source = text.LOC_DIR / "zhs/events.json"
        self.draft = text.OUT_BASE / "HanFei/zhs.json"
        for lang in text.LANGS:
            (text.LOC_DIR / lang).mkdir(parents=True)
            for kind in text.KINDS:
                text.atomic_write(text.LOC_DIR / lang / (kind + ".json"),
                                  {"HAN_FEI_A.name": "旧", "OTHER.name": "original"})
        text.do_export("HanFei")

    def test_roundtrip(self):
        original = self.source.read_bytes()
        text.do_import("HanFei")
        self.assertEqual(self.source.read_bytes(), original)
        self.source.write_text(self.source.read_text().replace("original", "parallel"))
        self.draft.write_text(self.draft.read_text().replace("旧", "新"))
        text.do_import("HanFei")
        text.do_import("HanFei")
        self.assertEqual(json.loads(self.source.read_text()), {"HAN_FEI_A.name": "新", "OTHER.name": "parallel"})

    def test_conflict_before_any_write(self):
        other = self.draft.with_name("eng.json")
        other.write_text(other.read_text().replace("旧", "新"))
        self.source.write_text(self.source.read_text().replace("旧", "变化"))
        with self.assertRaises(SystemExit):
            text.do_import("HanFei")
        self.assertIn("旧", (text.LOC_DIR / "eng/events.json").read_text())

    def test_invalid_keys(self):
        for data in ['{"events":{},"relics":{}}', '{"events":{},"events":{}}',
                     '{"events":{"OTHER.name":"甲"},"relics":{}}']:
            self.draft.write_text(data)
            with self.assertRaises(SystemExit):
                text.do_import("HanFei")

    def test_no_overwrite_or_traversal(self):
        for name in ["HanFei", "../HanFei"]:
            with self.assertRaises(SystemExit):
                text.do_export(name)


if __name__ == "__main__":
    unittest.main()
