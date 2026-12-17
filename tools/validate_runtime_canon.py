#!/usr/bin/env python3
"""Runtime Canon & Presentation Validator (HF-10 / CV01-CV05).

Enforces DESIGN LOCK v2.2 canon invariants across Unity C# runtime scripts,
texture/asset baking scripts, Unity Dialogue.json, and docs/agent/project_docs.py.

Checks:
  CV01: Forbidden/drifted proper names (Unicode NFC normalized) with fixture allowlist.
  CV02: Canonical docs/Core/dialogue_silent_exploration_runtime.json vs
        Prototype/Assets/CTCC/Art/Resources/CTCC/Dialogue.json full semantic parity
        (duplicate IDs, 14 fields including pocketNoteText/legacyCopy/uiAudioRule/variants,
        and top-level metadata).
  CV03: DEC-VO-01 routing — Speak() must NOT be called for needsVO == false, and
        Present() must pass the matching DialoguePresentationMode. Strips C# comments
        before scanning and warns on dynamic speaker expressions.
  CV04: Call-site speaker family AND literal runtimeCopy consistency against
        canonical JSON (also validates PresentLine() IDs exist in canon).
  CV05: Runtime invariants (HF-01..HF-03, REV-09, HF-10) verified on comment-stripped
        C# code, Runtime directory presence check, and asset freshness warnings.

Exit code: 0 on PASS, 1 on any blocking ERROR.
"""

from __future__ import annotations

import argparse
import hashlib
import json
import xml.etree.ElementTree as ET
import pathlib
import re
import sys
import unicodedata
from dataclasses import dataclass, field
from zipfile import BadZipFile

from sync_production_data import guarded_conditions, read_workbook, variant_rows


FORBIDDEN_NAMES: tuple[tuple[str, str], ...] = (
    ("trần thị lan", "Trần Ngọc Lan"),
    ("hoàng quang vĩnh", "Phạm Đức Vĩnh"),
)

CV01_ALLOWLIST_PREFIXES: tuple[str, ...] = (
    "tools/validate_runtime_canon.py",
    "tools/tests/fixtures/",
    "docs/Core/CANON-AUDIT.md",
)

SCAN_GLOBS: tuple[str, ...] = (
    "Prototype/Assets/CTCC/**/*.cs",
    "Prototype/Assets/CTCC/Art/Resources/CTCC/*.json",
    "docs/Core/dialogue_silent_exploration_runtime.json",
    "tools/**/*.py",
    "tools/**/*.mjs",
)

CALL_START_RE = re.compile(r"\b(Speak|Present|PresentLine|Line|LineAtBeat)\s*\(")
LITERAL_RE = re.compile(r"""@"(?:[^"]|"")*"|"(?:[^"\\\n]|\\.)*"|'(?:[^'\\\n]|\\.)*'""")
DIALOGUE_ID = re.compile(r"(?:(?:CH0[1-8]-(?:D|PA)|POST-D)\d{2}[a-z]?|CH01-OBJ(?:01–05|06))")
VO_MODES = {"VO_DIALOGUE", "VO_REACTION_SFX"}
MODES = VO_MODES | {"INNER_SUB_SILENT", "CUT_TO_JOURNAL", "UI_NON_VO"}
CALL_PARAMETERS = {
    "Speak": ("lineId", "speakerLabel", "text"),
    "Present": ("lineId", "speakerLabel", "text", "mode"),
    "PresentLine": ("id",),
    "Line": ("id",),
    "LineAtBeat": ("id",),
}

CHARACTER_FAMILIES: dict[str, tuple[str, ...]] = {
    "gatekeeper": ("gatekeeper", "người giữ cửa", "kẻ giữ cửa", "bóng gương"),
    "minh": ("minh", "bác sĩ trực"),
    "lan": ("lan",),
    "vinh": ("vĩnh", "vinh", "giám đốc"),
    "bay": ("bảy", "bay"),
    "an": ("an", "bé an"),
    "c12": ("c12", "s-12"),
}


@dataclass
class AuditReport:
    errors: list[str] = field(default_factory=list)
    warnings: list[str] = field(default_factory=list)
    stats: dict[str, int] = field(default_factory=dict)

    def error(self, code: str, message: str) -> None:
        self.errors.append(f"[{code}] {message}")

    def warn(self, code: str, message: str) -> None:
        self.warnings.append(f"[{code}] {message}")


def nfc_lower(text: str) -> str:
    return unicodedata.normalize("NFC", text).casefold()


def normalize_copy(text: str) -> str:
    norm = unicodedata.normalize("NFC", text).strip()
    norm = re.sub(r"\s+", " ", norm)
    return norm


def strip_csharp_comments(source: str) -> str:
    """Replaces C# // and /* */ comments with spaces/newlines, preserving line numbers."""
    out: list[str] = []
    i = 0
    n = len(source)
    while i < n:
        ch = source[i]
        nxt = source[i + 1] if i + 1 < n else ""
        # Verbatim string @"..."
        if ch == "@" and nxt == '"':
            out.append(ch)
            out.append(nxt)
            i += 2
            while i < n:
                out.append(source[i])
                if source[i] == '"':
                    if i + 1 < n and source[i + 1] == '"':
                        out.append(source[i + 1])
                        i += 2
                        continue
                    i += 1
                    break
                i += 1
            continue
        # Normal string "..."
        if ch == '"':
            out.append(ch)
            i += 1
            while i < n:
                c = source[i]
                out.append(c)
                if c == "\\" and i + 1 < n:
                    out.append(source[i + 1])
                    i += 2
                    continue
                if c == '"':
                    i += 1
                    break
                i += 1
            continue
        # Line comment //...
        if ch == "/" and nxt == "/":
            out.append("  ")
            i += 2
            while i < n and source[i] != "\n":
                out.append(" ")
                i += 1
            continue
        # Block comment /* ... */
        if ch == "/" and nxt == "*":
            out.append("  ")
            i += 2
            while i < n:
                if source[i] == "*" and i + 1 < n and source[i + 1] == "/":
                    out.append("  ")
                    i += 2
                    break
                out.append("\n" if source[i] == "\n" else " ")
                i += 1
            continue
        out.append(ch)
        i += 1
    return "".join(out)


def mask_literals(source: str) -> str:
    return LITERAL_RE.sub(lambda match: "".join("\n" if c == "\n" else " " for c in match[0]), source)


def extract_call_args(text: str, masked: str, open_paren_idx: int) -> list[str]:
    """Split arguments using the same offsets in the original and masked source."""
    args: list[str] = []
    start = open_paren_idx + 1
    depth = 1
    for index in range(start, len(masked)):
        char = masked[index]
        if char in "([{":
            depth += 1
        elif char in ")]}":
            depth -= 1
            if depth == 0:
                args.append(text[start:index].strip())
                return args
        elif char == "," and depth == 1:
            args.append(text[start:index].strip())
            start = index + 1
    return []


def call_parameters(method: str, args: list[str]) -> dict[str, str]:
    names = CALL_PARAMETERS[method]
    parameters = {}
    for index, arg in enumerate(args):
        named = re.match(r"(\w+)\s*:(?!:)\s*(.+)", arg, re.DOTALL)
        if named:
            parameters[named[1]] = named[2]
        elif index < len(names):
            parameters[names[index]] = arg
    return parameters


def unquote_csharp_literal(expr: str) -> str | None:
    """Returns decoded string if expr is a simple C# string literal, else None."""
    s = expr.strip()
    if s.startswith('@"') and LITERAL_RE.fullmatch(s):
        return s[2:-1].replace('""', '"')
    if len(s) >= 2 and s[0] == '"' and s[-1] == '"':
        inner = s[1:-1]
        # Reject if there are unescaped quotes inside (concatenation like "a" + "b")
        i = 0
        out: list[str] = []
        while i < len(inner):
            c = inner[i]
            if c == "\\" and i + 1 < len(inner):
                esc = inner[i + 1]
                mapping = {"n": "\n", "r": "\r", "t": "\t", '"': '"', "\\": "\\"}
                out.append(mapping.get(esc, esc))
                i += 2
            elif c == '"':
                return None
            else:
                out.append(c)
                i += 1
        return "".join(out)
    return None


def infer_character_family(speaker_text: str) -> str | None:
    norm = nfc_lower(speaker_text)
    if not norm:
        return None
    for family, tokens in CHARACTER_FAMILIES.items():
        for tok in tokens:
            if re.search(rf"(?<!\w){re.escape(tok)}(?!\w)", norm):
                return family
    return None


def iter_scan_files(root: pathlib.Path) -> list[pathlib.Path]:
    seen: set[pathlib.Path] = set()
    files: list[pathlib.Path] = []
    for pattern in SCAN_GLOBS:
        for path in sorted(root.glob(pattern)):
            if path.is_file() and path not in seen:
                seen.add(path)
                files.append(path)
    return files


def check_cv01_forbidden_names(root: pathlib.Path, report: AuditReport) -> None:
    hits = 0
    for path in iter_scan_files(root):
        rel = path.relative_to(root).as_posix()
        if any(rel == p or rel.startswith(p) for p in CV01_ALLOWLIST_PREFIXES):
            continue
        try:
            content = path.read_text(encoding="utf-8-sig")
        except UnicodeDecodeError:
            continue
        for line_no, raw_line in enumerate(content.splitlines(), start=1):
            norm_line = nfc_lower(raw_line)
            for bad_name, canonical_name in FORBIDDEN_NAMES:
                if bad_name in norm_line:
                    hits += 1
                    report.error(
                        "CV01",
                        f"{rel}:{line_no} contains drifted name '{bad_name}' "
                        f"(canonical: '{canonical_name}').",
                    )
    report.stats["cv01_hits"] = hits


def read_json_object(path: pathlib.Path, report: AuditReport) -> dict:
    try:
        payload = json.loads(path.read_text(encoding="utf-8-sig"))
        if not isinstance(payload, dict):
            raise ValueError("expected a JSON object")
        return payload
    except (OSError, ValueError) as exc:
        report.error("CV02", f"{path}: {exc}")
        return {}


def index_dialogue(entries: object, name: str, report: AuditReport) -> dict[str, dict]:
    if not isinstance(entries, list):
        report.error("CV02", f"{name}: expected a dialogue array.")
        return {}
    if len(entries) != 143:
        report.error("CV02", f"{name}: {len(entries)} dialogue rows, expected 143.")
    by_id = {}
    for row in entries:
        lid = row.get("id") if isinstance(row, dict) else None
        if not isinstance(lid, str) or not DIALOGUE_ID.fullmatch(lid):
            report.error("CV02", f"{name}: invalid dialogue ID {lid!r}.")
            continue
        if lid in by_id:
            report.error("CV02", f"{name} contains duplicate id: {lid}")
            continue
        by_id[lid] = row
        for field in REQUIRED_FIELDS:
            if field not in row or not isinstance(row[field], bool if field in FLAG_FIELDS else str):
                report.error("CV02", f"{name}: {lid} has missing/invalid {field}.")
        for field in OPTIONAL_FIELDS:
            if row.get(field) is not None and not isinstance(row[field], str):
                report.error("CV02", f"{name}: {lid} has invalid {field}.")
        if row.get("presentationMode") == "CUT_TO_JOURNAL" and not row.get("pocketNoteText"):
            report.error("CV02", f"{name}: {lid} is missing the CUT_TO_JOURNAL copy.")
        validate_mode(row, f"{name}: {lid}", report)
        variants = row.get("variants", [])
        if not isinstance(variants, list):
            report.error("CV02", f"{name}: {lid} has invalid variants.")
            row["variants"] = []
            continue
        selectors = set()
        for variant in variants:
            if not isinstance(variant, dict):
                report.error("CV02", f"{name}: {lid} has non-object variant.")
                continue
            variant_id = variant.get("variantId")
            branch, beat = variant.get("branch", ""), variant.get("beat", "")
            if not isinstance(variant_id, str) or not DIALOGUE_ID.fullmatch(variant_id):
                report.error("CV02", f"{name}: {lid} has invalid variant ID {variant_id!r}.")
            if not isinstance(branch, str) or not isinstance(beat, str) or not (branch or beat):
                report.error("CV02", f"{name}: {lid} variant has no valid branch or beat.")
            elif (branch, beat) in selectors:
                report.error("CV02", f"{name}: {lid} repeats variant selector {(branch, beat)!r}.")
            else:
                selectors.add((branch, beat))
            for field in VARIANT_FIELDS:
                if field not in variant or not isinstance(variant[field], bool if field in FLAG_FIELDS else str):
                    report.error("CV02", f"{name}: {lid}/{variant_id} has missing/invalid {field}.")
            validate_mode(variant, f"{name}: {lid}/{variant_id}", report)
        row["variants"] = [variant for variant in variants if isinstance(variant, dict)]
    count = sum(row.get("needsVO") is True for row in by_id.values())
    if count != 82:
        report.error("CV02", f"{name}: {count} VO rows, expected 82 under DEC-VO-01.")
    return by_id


FLAG_FIELDS = {"needsVO", "showSpeakerPrefix", "isItalicSilentThought"}
REQUIRED_FIELDS = (
    "chapter", "speaker", "displaySpeaker", "context", "presentationMode",
    "needsVO", "showSpeakerPrefix", "isItalicSilentThought", "runtimeCopy",
    "legacyCopy", "uiAudioRule",
)
OPTIONAL_FIELDS = ("pocketNoteText", "stageDirection", "timecodeCard")
VARIANT_FIELDS = ("variantId", "presentationMode", "needsVO", "displaySpeaker",
                  "showSpeakerPrefix", "isItalicSilentThought", "runtimeCopy")


def validate_mode(row: dict, label: str, report: AuditReport) -> None:
    mode = row.get("presentationMode")
    if not isinstance(mode, str) or mode not in MODES or row.get("needsVO") is not (mode in VO_MODES):
        report.error("CV02", f"{label}: invalid DEC-VO-01 mode/needsVO pair.")


def check_cv02_dialogue_parity(root: pathlib.Path, report: AuditReport) -> dict[str, dict]:
    canon = read_json_object(root / "docs/Core/dialogue_silent_exploration_runtime.json", report)
    unity = read_json_object(root / "Prototype/Assets/CTCC/Art/Resources/CTCC/Dialogue.json", report)
    canonical = index_dialogue(canon.get("lines"), "Canonical dialogue", report)
    runtime = index_dialogue(unity.get("entries"), "Unity Dialogue.json", report)
    for scope, missing in (("missing", canonical.keys() - runtime.keys()), ("extra", runtime.keys() - canonical.keys())):
        if missing:
            report.error("CV02", f"Unity Dialogue.json {scope} IDs: {sorted(missing)}")
    for lid in sorted(canonical.keys() & runtime.keys()):
        left, right = canonical[lid], runtime[lid]
        differences = [field for field in (*REQUIRED_FIELDS, *OPTIONAL_FIELDS)
                       if left.get(field, "") != right.get(field, "")]
        if variant_rows(left) != right["variants"]:
            differences.append("variants")
        if differences:
            report.error("CV02", f"Dialogue.json mismatch for {lid}: {', '.join(differences)}")
    for key in ("schemaVersion", "decisionRef", "designRevision", "uiPresentationSpec", "ambientBarks", "ch01WorldFirst"):
        if key not in canon or key not in unity or canon[key] != unity[key]:
            report.error("CV02", f"Unity Dialogue.json metadata {key!r} is missing or diverges from Core.")
    if not isinstance(canon.get("decisionRef"), str) or "DEC-VO-01" not in canon["decisionRef"]:
        report.error("CV02", "Canonical decisionRef must include DEC-VO-01.")
    if len(canon.get("ambientBarks") or []) != 14:
        report.error("CV02", "Expected 14 canonical ambient barks.")

    workbook = root / "docs/Core/07_Production_Database.xlsx"
    if workbook.is_file():
        try:
            source_hash = hashlib.sha256(workbook.read_bytes()).hexdigest()
            if unity.get("sourceSha256") != source_hash:
                report.error("CV02", f"Unity sourceSha256 does not match {workbook.name}.")
            sheet = read_workbook(path=workbook)["Dialogue"]
            workbook_ids = [row["A"] for index, row in sheet.items() if index != 1 and row.get("A")]
            if len(workbook_ids) != len(set(workbook_ids)) or set(workbook_ids) != set(canonical):
                report.error("CV02", "Core 07/Dialogue stable IDs differ from canonical JSON.")
            expected = {item["id"]: item for item in guarded_conditions(sheet)}
            conditions = unity.get("conditions")
            if (not isinstance(conditions, list) or len(conditions) != len(expected) or
                    any(not isinstance(item, dict) or not isinstance(item.get("id"), str) for item in conditions) or
                    {item["id"]: item for item in conditions} != expected):
                report.error("CV02", "Unity guarded conditions differ from the Core 07 export.")
        except (OSError, KeyError, ValueError, ET.ParseError, BadZipFile) as exc:
            report.error("CV02", f"Unable to verify Core 07: {exc}")
    else:
        report.error("CV02", f"Missing required Core workbook: {workbook}")
    return canonical


def check_cv03_cv04_dialogue_calls(
    root: pathlib.Path, canon_by_id: dict[str, dict], report: AuditReport
) -> None:
    runtime_dir = root / "Prototype" / "Assets" / "CTCC" / "Runtime"
    if not runtime_dir.exists():
        report.error("CV03", f"Missing Unity Runtime directory: {runtime_dir}")
        return
    cs_files = sorted(runtime_dir.rglob("*.cs"))
    if not cs_files:
        report.error("CV03", f"No C# files found in {runtime_dir}")
        return

    call_rows = dict(canon_by_id)
    for parent in canon_by_id.values():
        for variant in parent.get("variants", []):
            alias = variant.get("variantId")
            if isinstance(alias, str):
                call_rows.setdefault(alias, {**parent, **variant})

    cv03_hits = 0
    cv04_hits = 0
    for cs_path in cs_files:
        rel = cs_path.relative_to(root).as_posix()
        if cs_path.name == "HospitalGame.QA.cs":
            continue
        raw_text = cs_path.read_text(encoding="utf-8-sig")
        clean_text = strip_csharp_comments(raw_text)

        masked = mask_literals(clean_text)
        for match in CALL_START_RE.finditer(masked):
            method = match.group(1)
            if method in {"Line", "LineAtBeat"} and not cs_path.name.startswith("HospitalGame"):
                continue
            args = extract_call_args(clean_text, masked, match.end() - 1)
            if method == "Present" and len(args) < 4:
                # Scene and transaction presenters use the same verb with a different signature.
                continue
            params = call_parameters(method, args)
            id_expr = params.get(CALL_PARAMETERS[method][0], "")
            if not id_expr or re.fullmatch(r"string\s+\w+", id_expr):
                continue
            line_no = clean_text.count("\n", 0, match.start()) + 1
            lid = unquote_csharp_literal(id_expr)
            if lid is None:
                report.warn("CV04", f"{rel}:{line_no} {method}() dynamic ID {id_expr!r}; runtime review required.")
                continue

            canon = call_rows.get(lid)
            if canon is None:
                report.error("CV04", f"{rel}:{line_no} references unknown dialogue ID {lid!r} in {method}().")
                cv04_hits += 1
                continue
            if method in {"PresentLine", "Line", "LineAtBeat"}:
                continue

            speaker_expr = params.get("speakerLabel", "")
            copy_expr = params.get("text", "")
            call_speaker = unquote_csharp_literal(speaker_expr)
            call_copy = unquote_csharp_literal(copy_expr)
            lookup = re.match(r'Line(?:AtBeat)?\s*\(\s*(@?"(?:[^"\\]|\\.)*")\s*[,)]', copy_expr)
            if lookup:
                source_id = unquote_csharp_literal(lookup[1])
                if source_id != lid:
                    cv04_hits += 1
                    report.error("CV04", f"{rel}:{line_no} {method}({lid!r}, ...) uses text from {source_id!r}.")

            # CV03: routing check
            canon_mode = str(canon.get("presentationMode", ""))
            canon_needs_vo = bool(canon.get("needsVO", False))
            if method == "Speak":
                if not canon_needs_vo or canon_mode != "VO_DIALOGUE":
                    cv03_hits += 1
                    report.error(
                        "CV03",
                        f"{rel}:{line_no} calls Speak({lid!r}, ...) but canonical "
                        f"presentationMode={canon_mode!r} (needsVO={canon_needs_vo}). "
                        "Use PresentLine(...) or Present(..., DialoguePresentationMode.<mode>).",
                    )
            elif method == "Present":
                mode_expr = params.get("mode", "")
                modes = set(re.findall(r"\bDialoguePresentationMode\.(\w+)", mask_literals(mode_expr)))
                if modes - {canon_mode}:
                    cv03_hits += 1
                    report.error("CV03", f"{rel}:{line_no} Present({lid!r}) can use {sorted(modes)}; expected {canon_mode}.")
                elif not re.fullmatch(r"DialoguePresentationMode\.\w+", mode_expr):
                    report.warn("CV03", f"{rel}:{line_no} Present({lid!r}) mode {mode_expr!r} requires review.")

            # CV04: speaker consistency
            canon_speaker = str(canon.get("speaker", ""))
            canon_family = infer_character_family(canon_speaker)
            if call_speaker is not None:
                call_family = infer_character_family(call_speaker)
                if canon_family and call_family and canon_family != call_family:
                    cv04_hits += 1
                    report.error(
                        "CV04",
                        f"{rel}:{line_no} calls {method}({lid!r}, {call_speaker!r}, ...) "
                        f"with speaker family '{call_family}', expected '{canon_family}' "
                        f"(canon speaker={canon_speaker!r}).",
                    )
                elif canon_family and call_family is None and canon_mode in ("VO_DIALOGUE", "VO_REACTION_SFX"):
                    report.warn(
                        "CV04",
                        f"{rel}:{line_no} calls {method}({lid!r}, {call_speaker!r}, ...) "
                        f"with unrecognized speaker label for canon {canon_speaker!r}.",
                    )
            else:
                report.warn(
                    "CV04",
                    f"{rel}:{line_no} calls {method}({lid!r}, ...) with dynamic speaker expression {speaker_expr!r}.",
                )

            # CV04: literal copy parity against canonical runtimeCopy (or variants)
            if call_copy is not None:
                allowed_copies = {normalize_copy(str(canon.get("runtimeCopy", "")))}
                for v in canon.get("variants") or []:
                    if v.get("runtimeCopy"):
                        allowed_copies.add(normalize_copy(str(v["runtimeCopy"])))
                if normalize_copy(call_copy) not in allowed_copies:
                    cv04_hits += 1
                    report.error(
                        "CV04",
                        f"{rel}:{line_no} hardcoded copy for {lid!r} diverges from canonical runtimeCopy: "
                        f"got {call_copy[:60]!r}, expected {canon.get('runtimeCopy', '')[:60]!r}.",
                    )

    report.stats["cv03_hits"] = cv03_hits
    report.stats["cv04_hits"] = cv04_hits


def check_cv05_invariants(root: pathlib.Path, report: AuditReport, profile: str) -> None:
    runtime_dir = root / "Prototype" / "Assets" / "CTCC" / "Runtime"
    if not runtime_dir.exists():
        report.error("CV05", f"Missing Unity Runtime directory: {runtime_dir}")
        return

    # 1. HF-01: ChapterEight.DisplayBedLabel must gate C12 live-transfer wording on EvPt06Presented (outside comments)
    ch8_path = runtime_dir / "ChapterEight.cs"
    if not ch8_path.exists():
        report.error("CV05", f"Missing {ch8_path}")
    else:
        ch8_clean = strip_csharp_comments(ch8_path.read_text(encoding="utf-8-sig"))
        m = re.search(
            r"internal static string DisplayBedLabel\([^)]*\)\s*\{(?P<body>.*?)\n\s*\}",
            ch8_clean,
            re.DOTALL,
        )
        if not m:
            report.error("CV05", "Missing ChapterEight.DisplayBedLabel source (HF-01).")
        else:
            body = m.group("body")
            if "người sống bị chuyển đi 02:50" in body and "EvPt06Presented" not in body:
                report.error(
                    "CV05",
                    "Prototype/Assets/CTCC/Runtime/ChapterEight.cs DisplayBedLabel exposes "
                    "C12 02:50 live-transfer label without gating on EvPt06Presented (HF-01).",
                )

    # The Stage B provenance claim is checked in Unity at the bed, with and without PT06.
    if profile == "full" and not (runtime_dir / "HospitalGame.ChapterEight.cs").is_file():
        report.error("CV05", "Missing HospitalGame.ChapterEight.cs (HF-02).")

    # 3. HF-03: WorldStorytellingSystem.cs broken watch C07 must not use clockTick audio cue
    wss = runtime_dir / "WorldStorytellingSystem.cs"
    if not wss.is_file():
        report.error("CV05", f"Missing {wss}")
    elif profile == "full":
        wss_clean = strip_csharp_comments(wss.read_text(encoding="utf-8-sig"))
        m = re.search(r'"ENV_LOC06_C07_FAST_WATCH".*?StorytellingTraceKind\.\w+', wss_clean, re.DOTALL)
        if not m:
            report.error("CV05", "Missing C07 watch trace (HF-03).")
        elif '"clockTick"' in m.group(0):
            report.error(
                "CV05",
                "Prototype/Assets/CTCC/Runtime/WorldStorytellingSystem.cs assigns "
                "'clockTick' to stopped/broken watch ENV_LOC06_C07_FAST_WATCH (HF-03).",
            )

    # 4. REV-09: DiegeticAn02Surface.cs must not hardcode readable '07:40 · AS-05-00' string literal
    an02 = runtime_dir / "DiegeticAn02Surface.cs"
    if not an02.is_file():
        report.error("CV05", f"Missing {an02}")
    else:
        an02_clean = strip_csharp_comments(an02.read_text(encoding="utf-8-sig"))
        if re.search(r'"[^"\n]*07:40\s*·\s*AS-05-00[^"\n]*"', an02_clean):
            report.error(
                "CV05",
                "Prototype/Assets/CTCC/Runtime/DiegeticAn02Surface.cs still renders readable "
                "'07:40 · AS-05-00' watermark string literal on Branch A (REV-09).",
            )

    # 5. HF-10: docs/agent/project_docs.py must treat Unity Dialogue.json drift as blocking error
    pdocs = root / "docs/agent/project_docs.py"
    if not pdocs.is_file():
        report.error("CV05", f"Missing {pdocs}")
    else:
        pdocs_txt = pdocs.read_text(encoding="utf-8-sig")
        m = re.search(r'if ud\.get\("sourceSha256"\).*?sync_production_data\.py', pdocs_txt, re.DOTALL)
        if m and "warnings.append(" in m.group(0) and "errors.append(" not in m.group(0):
            report.error(
                "CV05",
                "docs/agent/project_docs.py still reports Unity Dialogue.json drift as "
                "non-blocking warning instead of blocking error (HF-10).",
            )

    # 6. Asset freshness advisory check (P3 documents & CH01-02 prints)
    p3_script = root / "tools/bake_p3_documents.py"
    p3_png = root / "Prototype/Assets/CTCC/Art/Resources/CTCC/Doc_Post_SuspensionNotice.png"
    if profile == "full" and (not p3_script.is_file() or not p3_png.is_file()):
        report.error("CV05", "Missing POST-D01 texture or generator (HF-11).")
    elif profile == "full":
        if p3_script.stat().st_mtime > p3_png.stat().st_mtime + 1.0:
            report.warn(
                "CV05",
                "Doc_Post_SuspensionNotice.png is older than tools/bake_p3_documents.py — re-bake textures before Unity build (HF-11).",
            )


def run_audit(root: pathlib.Path, profile: str = "full") -> AuditReport:
    report = AuditReport()
    check_cv01_forbidden_names(root, report)
    canon_by_id = check_cv02_dialogue_parity(root, report)
    if canon_by_id:
        check_cv03_cv04_dialogue_calls(root, canon_by_id, report)
    check_cv05_invariants(root, report, profile)
    return report


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "--root",
        type=pathlib.Path,
        default=pathlib.Path(__file__).resolve().parents[1],
        help="Repository root directory.",
    )
    parser.add_argument(
        "--json",
        action="store_true",
        help="Emit machine-readable JSON summary.",
    )
    parser.add_argument("--profile", choices=("full", "m2"), default="full",
                        help="m2 keeps shared checks and skips standalone Track B presentation assets.")
    args = parser.parse_args(argv)
    report = run_audit(args.root.resolve(), args.profile)

    if args.json:
        print(
            json.dumps(
                {
                    "status": "PASS" if not report.errors else "FAIL",
                    "error_count": len(report.errors),
                    "warning_count": len(report.warnings),
                    "stats": report.stats,
                    "errors": report.errors,
                    "warnings": report.warnings,
                },
                ensure_ascii=False,
                indent=2,
            )
        )
    else:
        if report.errors:
            print(f"CANON AUDIT FAIL: {len(report.errors)} blocking error(s), {len(report.warnings)} warning(s)")
            for err in report.errors:
                print(f"  ERROR {err}")
        else:
            print(f"CANON STATIC AUDIT PASS ({args.profile}): 0 errors, {len(report.warnings)} warning(s)")
        for warn in report.warnings:
            print(f"  WARN  {warn}")

    return 0 if not report.errors else 1


if __name__ == "__main__":
    sys.exit(main())
