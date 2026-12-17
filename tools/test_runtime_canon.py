"""Synthetic fixtures reconstructed from CTCC's 33-case R2 re-audit log.

The two control-flow guard cases belong to the Player HF-01 test on either side
of PT06. The original fixture runner was unavailable.
"""

import copy
import json
import shutil
import tempfile
import unittest
from pathlib import Path

from validate_runtime_canon import run_audit


ROOT = Path(__file__).resolve().parents[1]
CTCC = Path("Prototype/Assets/CTCC")
RUNTIME = CTCC / "Runtime"
RESOURCE = CTCC / "Art/Resources/CTCC"
CORE = Path("docs/Core")
CANON = CORE / "dialogue_silent_exploration_runtime.json"
UNITY = RESOURCE / "Dialogue.json"
DOCS = Path("docs/agent/project_docs.py")
WATCH = RUNTIME / "WorldStorytellingSystem.cs"
AN02 = RUNTIME / "DiegeticAn02Surface.cs"
BED = RUNTIME / "ChapterEight.cs"
FINALE = RUNTIME / "HospitalGame.ChapterEight.cs"
SEED = (
    CANON, UNITY, CORE / "07_Production_Database.xlsx", DOCS, WATCH, AN02, BED, FINALE,
    RESOURCE / "Doc_Post_SuspensionNotice.png", Path("tools/bake_p3_documents.py"),
)


class CanonFixtures(unittest.TestCase):
    def setUp(self):
        folder = tempfile.TemporaryDirectory()
        self.addCleanup(folder.cleanup)
        self.root = Path(folder.name)
        for relative in SEED:
            path = self.root / relative
            path.parent.mkdir(parents=True, exist_ok=True)
            shutil.copy2(ROOT / relative, path)

    def assess(self, code=None, warning=None):
        report = run_audit(self.root)
        if code is None:
            self.assertFalse(report.errors, report.errors)
        else:
            self.assertTrue(any(code in err for err in report.errors), report.errors)
        if warning is not None:
            self.assertTrue(any(warning in warn for warn in report.warnings), report.warnings)

    def update_json(self, path, change):
        dest = self.root / path
        payload = json.loads(dest.read_text(encoding="utf-8"))
        change(payload)
        dest.write_text(json.dumps(payload, ensure_ascii=False), encoding="utf-8")

    def fixture_call(self, text):
        (self.root / RUNTIME / "HospitalGame.Fixture.cs").write_text(text, encoding="utf-8")

    def test_clean(self):
        self.assess()

    def test_calls(self):
        for text, expected, warning in (
            ('voice.Speak("CH08-D04", "Minh", "Sai");', "hardcoded copy", None),
            ('voice.Speak("POST-D01", label, "Sai");', "[CV03]", "dynamic speaker"),
            ('voice.Present("POST-D01", "Caption / UI", t, DialoguePresentationMode.VO_DIALOGUE);', "[CV03]", None),
            ('voice.Speak("BOGUS", "Minh", t);', "unknown dialogue ID", None),
            ('voice.Speak("POST-D08", "C12", t);', "[CV03]", None),
            ('// PresentLine("BOGUS");\n/* Speak("BOGUS", "Minh", t); */', None, None),
            ('voice.Speak("CH08-D04", "ABC", t);', None, "unrecognized speaker"),
            ('PresentLine("BOGUS");', "unknown dialogue ID", None),
            ('voice.Speak("CH08-D04", "Minh", Line("CH08-D05"));', "uses text from", None),
            ('voice.Speak(@"POST-D01", label, t);', "[CV03]", None),
            ('voice.Speak(text: t, speakerLabel: label, lineId: "POST-D01");', "[CV03]", None),
            ('PresentLine(variable);', None, "dynamic ID"),
            ('var sample = @"PresentLine(""BOGUS"")";', None, None),
            ('voice.Present("POST-D01", label, t, x ? DialoguePresentationMode.UI_NON_VO : DialoguePresentationMode.VO_DIALOGUE);',
             "[CV03]", None),
        ):
            with self.subTest(text=text):
                self.fixture_call(text)
                self.assess(expected, warning)

    def test_data(self):
        path = self.root / UNITY
        before = path.read_bytes()
        for label, edit in (
            ("duplicate ID", lambda d: d["entries"].append(copy.deepcopy(d["entries"][0]))),
            ("missing ID", lambda d: d["entries"].pop()),
            ("invalid ID", lambda d: d["entries"][0].update(id="C01")),
            ("pocket note", lambda d: row(d, "entries", "CH08-D04").update(pocketNoteText="Sai")),
            ("variant", lambda d: row(d, "entries", "CH01-D10")["variants"][0].update(runtimeCopy="Sai")),
            ("context", lambda d: d["entries"][0].update(context="Sai")),
            ("UI spec", lambda d: d["uiPresentationSpec"].clear()),
            ("decision", lambda d: d.update(decisionRef="Sai")),
            ("guards", lambda d: d.pop("conditions")),
            ("schema", lambda d: d.update(schemaVersion="Sai")),
            ("hash", lambda d: d.update(sourceSha256="0" * 64)),
        ):
            with self.subTest(label=label):
                path.write_bytes(before)
                self.update_json(UNITY, edit)
                self.assess("[CV02]")
        path.write_bytes(before)
        self.update_json(CANON, lambda d: row(d, "lines", "CH08-D04").update(needsVO=False, presentationMode="UI_NON_VO"))
        self.update_json(UNITY, lambda d: row(d, "entries", "CH08-D04").update(needsVO=False, presentationMode="UI_NON_VO"))
        self.assess("expected 82")

    def test_required_sources(self):
        for relative in (WATCH, AN02, DOCS, BED, UNITY):
            with self.subTest(file=relative):
                path = self.root / relative
                path.unlink()
                self.assess("Missing" if relative != UNITY else "[CV02]")
                shutil.copy2(ROOT / relative, path)
        shutil.rmtree(self.root / RUNTIME)
        self.assess("Missing Unity Runtime")

    def test_trace_and_guard_markers(self):
        path = self.root / WATCH
        path.write_text("class Fixture {}", encoding="utf-8")
        self.assess("Missing C07 watch trace")
        shutil.copy2(ROOT / WATCH, path)
        path = self.root / BED
        path.write_text("class Fixture {}", encoding="utf-8")
        self.assess("Missing ChapterEight.DisplayBedLabel")
        path.write_text('internal static string DisplayBedLabel(string id) {\n'
                        '// EvPt06Presented\nreturn "người sống bị chuyển đi 02:50";\n}', encoding="utf-8")
        self.assess("without gating")

    def test_blue_thread_with_its_owner(self):
        path = self.root / FINALE
        path.write_text('string bedOne = "Bé An (C01)";\n'
                        'string bedFive = "Mẹ Hạnh (C05) · sợi chỉ màu xanh";', encoding="utf-8")
        self.assess()


def row(data, key, identity):
    return next(item for item in data[key] if item["id"] == identity)


if __name__ == "__main__":
    unittest.main()
