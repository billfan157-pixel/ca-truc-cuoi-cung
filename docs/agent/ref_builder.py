"""Automated Dual-Audience Reference Compiler for Ca trực cuối cùng.

Deterministically compiles read-only Markdown reference views, Core 01–07 Markdown
mirrors (for fast grep & readable git diffs), codebase/pipeline atlas, and the
structured search index directly from Tier 1 SSoT (`docs/Core/01…07` + runtime JSON).

Standard library only (Python 3.9+). Zero manual duplication: every generated
artifact carries the Core SHA256SUMS fingerprint and is freshness-checked by
`python docs/agent/project_docs.py audit-docs`.
"""

from __future__ import annotations

import hashlib
import json
import os
import re
import unicodedata
import xml.etree.ElementTree as ET
from collections import Counter, defaultdict
from pathlib import Path
from typing import Any
from zipfile import ZipFile

DOCS = Path(__file__).resolve().parents[1]
REPO = DOCS.parent
CORE = DOCS / "Core"
REF_DIR = DOCS / "reference"
MIRROR_DIR = REF_DIR / "core-mirrors"

WORD = "{http://schemas.openxmlformats.org/wordprocessingml/2006/main}"
SHEET = "{http://schemas.openxmlformats.org/spreadsheetml/2006/main}"
OFFICE_REL = "{http://schemas.openxmlformats.org/officeDocument/2006/relationships}"

CORE_DOCX = {
    "01": ("01_Game_Design_Document.docx", "Core 01 · Game Design Document"),
    "02": ("02_Narrative_Bible.docx", "Core 02 · Narrative Bible"),
    "03": ("03_World_Architecture_Bible.docx", "Core 03 · World & Architecture Bible"),
    "04": ("04_Level_Chapter_Design.docx", "Core 04 · Level & Chapter Design"),
    "05": ("05_Art_Audio_Bible.docx", "Core 05 · Art & Audio Bible"),
    "06": ("06_Technical_Design_Document.docx", "Core 06 · Technical Design Document"),
}

SKIP_WALK_DIRS = {
    "Library",
    "Temp",
    "obj",
    ".git",
    "output",
    "Build",
    "Logs",
    "UserSettings",
    "__pycache__",
}


def strip_accents(text: str) -> str:
    """Fold Vietnamese diacritics for accent-tolerant search."""
    if not text:
        return ""
    text = text.replace("đ", "d").replace("Đ", "D")
    nfkd = unicodedata.normalize("NFKD", text)
    return "".join(ch for ch in nfkd if not unicodedata.combining(ch)).casefold()


def slugify_heading(text: str) -> str:
    """Generate GitHub-style markdown heading anchor."""
    s = text.strip().casefold()
    s = re.sub(r"[^\w\s-]", "", s, flags=re.UNICODE)
    s = re.sub(r"\s+", "-", s).strip("-")
    return s or "section"


def md_escape(text: str) -> str:
    """Escape pipe and newlines for Markdown table cells."""
    return " / ".join(line.strip() for line in str(text or "").splitlines() if line.strip()).replace("|", r"\|")


def iter_files_pruned(root: Path, suffix: str | None = None) -> list[Path]:
    """Fast directory walk with in-place pruning of Unity Library/Temp/git."""
    results: list[Path] = []
    for dirpath, dirnames, filenames in os.walk(root):
        dirnames[:] = sorted(d for d in dirnames if d not in SKIP_WALK_DIRS)
        for fname in sorted(filenames):
            if suffix is None or fname.lower().endswith(suffix.lower()):
                results.append(Path(dirpath) / fname)
    return results


def read_sha256sums() -> tuple[dict[str, str], str]:
    """Read docs/Core/SHA256SUMS.txt -> ({filename: sha256}, combined_digest)."""
    sums_path = CORE / "SHA256SUMS.txt"
    entries: dict[str, str] = {}
    raw = sums_path.read_text(encoding="utf-8")
    for line in raw.splitlines():
        if not line.strip():
            continue
        digest, name = line.split(None, 1)
        entries[name.strip()] = digest.strip()
    combined = hashlib.sha256(raw.encode("utf-8")).hexdigest()
    return entries, combined


def _para_text(paragraph: ET.Element) -> str:
    pieces: list[str] = []
    for node in paragraph.iter():
        if node.tag == WORD + "t":
            pieces.append(node.text or "")
        elif node.tag in (WORD + "br", WORD + "tab"):
            pieces.append(" ")
        elif node.tag == WORD + "drawing":
            pieces.append(" *[Hình minh họa trong bản Word gốc]* ")
    return "".join(pieces).strip()


def extract_docx_markdown(path: Path) -> dict[str, Any]:
    """Extract clean structured Markdown and searchable sections from a Core .docx."""
    with ZipFile(path) as zf:
        body = ET.fromstring(zf.read("word/document.xml")).find(WORD + "body")
        media = sorted(n for n in zf.namelist() if n.startswith("word/media/"))
    if body is None:
        raise ValueError(f"{path.name} missing Word body")

    lines: list[str] = []
    headings: list[dict[str, Any]] = []
    sections: list[dict[str, Any]] = []
    current_sec: dict[str, Any] = {"heading": "(Đầu tài liệu)", "level": 0, "chunks": [], "blocks": []}

    for node in body:
        if node.tag == WORD + "p":
            text = _para_text(node)
            if not text:
                continue
            style = node.find(f"{WORD}pPr/{WORD}pStyle")
            style_id = style.get(WORD + "val", "") if style is not None else ""
            m = re.fullmatch(r"Heading(\d+)", style_id)
            if m:
                if current_sec["chunks"] or current_sec["level"] > 0:
                    sections.append(current_sec)
                lvl = min(int(m[1]), 4)
                headings.append({"level": lvl, "text": text, "slug": slugify_heading(text)})
                current_sec = {"heading": text, "level": lvl, "chunks": [], "blocks": []}
                lines.append("")
                lines.append(f"{'#' * (lvl + 1)} {text}")
                lines.append("")
            else:
                # Detect list-like paragraphs
                num_pr = node.find(f"{WORD}pPr/{WORD}numPr")
                if num_pr is not None:
                    lines.append(f"- {text}")
                    current_sec["blocks"].append({"t": "li", "v": text})
                else:
                    lines.append(text)
                    lines.append("")
                    current_sec["blocks"].append({"t": "p", "v": text})
                current_sec["chunks"].append(text)
        elif node.tag == WORD + "tbl":
            rows_data: list[list[str]] = []
            for tr in node.findall(WORD + "tr"):
                cells = [
                    " / ".join(filter(None, (_para_text(p) for p in tc.findall(WORD + "p"))))
                    for tc in tr.findall(WORD + "tc")
                ]
                if any(cells):
                    rows_data.append(cells)
            if rows_data:
                width = max(len(r) for r in rows_data)
                norm = [r + [""] * (width - len(r)) for r in rows_data]
                header = [md_escape(c) or "—" for c in norm[0]]
                lines.append("")
                lines.append("| " + " | ".join(header) + " |")
                lines.append("| " + " | ".join(["---"] * width) + " |")
                for row in norm[1:]:
                    lines.append("| " + " | ".join(md_escape(c) for c in row) + " |")
                lines.append("")
                current_sec["blocks"].append({"t": "tbl", "rows": norm})
                for row in norm:
                    joined = " | ".join(c for c in row if c)
                    if joined:
                        current_sec["chunks"].append(joined)

    if current_sec["chunks"] or current_sec["level"] > 0:
        sections.append(current_sec)

    return {
        "filename": path.name,
        "media_count": len(media),
        "headings": headings,
        "sections": sections,
        "markdown_body": "\n".join(lines).strip() + "\n",
    }


def read_sheet_dicts(wb: dict[str, dict[int, dict[str, str]]], name: str) -> tuple[list[str], list[dict[str, str]]]:
    """Convert raw openpyxl-style sheet dict into (headers, list-of-row-dicts with _row)."""
    rows = wb.get(name, {})
    if not rows or 1 not in rows:
        return [], []
    header_map = rows[1]
    cols = list(header_map.keys())
    headers = [header_map[c].strip() for c in cols]
    records: list[dict[str, str]] = []
    for rnum in sorted(rows.keys()):
        if rnum == 1:
            continue
        cells = rows[rnum]
        rec = {"_row": str(rnum)}
        for col, hname in zip(cols, headers):
            rec[hname] = cells.get(col, "").strip()
        records.append(rec)
    return headers, records


def classify_decision(status: str) -> str:
    """Classify a 07/Decisions row status into pending | superseded | partial | active."""
    s = status.casefold()
    if "chờ duyệt" in s or "pending" in s:
        return "pending"
    if "partially superseded" in s or "clarified" in s or "updated by" in s or "enhanced by" in s or "kế thừa" in s or "thay một phần" in s or "cập nhật" in s:
        return "partial"
    if "superseded" in s or "replaced" in s or "bỏ" in s:
        return "superseded"
    return "active"


def compute_live_metrics(wb: dict[str, dict[int, dict[str, str]]], runtime_json: dict[str, Any]) -> dict[str, Any]:
    """Compute live KPIs directly from Core 07 rows (eliminates Excel [cache=trống])."""
    _, chapters = read_sheet_dicts(wb, "Chapter gates")
    _, events = read_sheet_dicts(wb, "Events")
    _, dialogue = read_sheet_dicts(wb, "Dialogue")
    _, puzzles = read_sheet_dicts(wb, "Puzzle specs")
    _, evidence = read_sheet_dicts(wb, "Evidence Specs")
    _, patients = read_sheet_dicts(wb, "Patients")
    _, timeline = read_sheet_dicts(wb, "Timeline")
    _, twists = read_sheet_dicts(wb, "Plot twists")
    _, fs = read_sheet_dicts(wb, "Foreshadowing")
    _, payoff = read_sheet_dicts(wb, "Payoff")
    _, qa = read_sheet_dicts(wb, "QA")
    _, nqa = read_sheet_dicts(wb, "Narrative QA")
    _, canon_checks = read_sheet_dicts(wb, "Canon checks")
    _, assets = read_sheet_dicts(wb, "Assets")
    _, decisions = read_sheet_dicts(wb, "Decisions")
    _, research = read_sheet_dicts(wb, "Research")
    _, backlog = read_sheet_dicts(wb, "Backlog")
    _, locations = read_sheet_dicts(wb, "Locations")
    _, roadmap = read_sheet_dicts(wb, "Roadmap")

    # Planned minutes
    total_minutes = 0
    for ch in chapters:
        m = re.search(r"\d+", ch.get("Minutes", ""))
        if m:
            total_minutes += int(m.group(0))

    # Milestones & Backlog
    ms_stats: list[dict[str, Any]] = []
    bl_status = Counter()
    bl_effort = Counter()
    bl_by_ms: dict[str, list[dict[str, str]]] = defaultdict(list)
    for row in backlog:
        ms = row.get("Milestone", "").upper()
        bl_by_ms[ms].append(row)
        bl_status[row.get("Status", "(trống)")] += 1
        bl_effort[row.get("Effort", "(trống)")] += 1

    for r in roadmap:
        ms = r.get("Milestone", "").upper()
        items = bl_by_ms.get(ms, [])
        done = sum(1 for x in items if x.get("Status", "").casefold() == "hoàn thành")
        in_prog = sum(1 for x in items if x.get("Status", "").casefold() == "đang làm")
        pending = sum(1 for x in items if x.get("Status", "").casefold() == "chờ duyệt")
        must_open = [x["ID"] for x in items if x.get("Priority", "").upper() == "MUST" and x.get("Status", "").casefold() != "hoàn thành"]
        ms_stats.append({
            "milestone": ms,
            "scope": r.get("Scope", ""),
            "gate": r.get("Điều kiện ra cổng", ""),
            "status": r.get("Status", ""),
            "done": done,
            "in_progress": in_prog,
            "pending": pending,
            "total": len(items),
            "must_open": must_open,
        })

    # Dialogue stats from canonical runtime JSON + Excel
    lines_json = runtime_json.get("lines", [])
    dl_modes = Counter(l.get("presentationMode", "") for l in lines_json)
    dl_needs_vo = sum(1 for l in lines_json if l.get("needsVO"))
    dl_by_ch = Counter(l.get("chapter", "") for l in lines_json)
    dl_pocket = sum(1 for l in lines_json if l.get("pocketNoteText"))
    barks_count = len(runtime_json.get("ambientBarks", []))

    # QA stats
    qa_status = Counter(r.get("Status", "(trống)") for r in qa)
    qa_passed = sum(v for k, v in qa_status.items() if k.casefold() in {"pass", "đạt", "đạt rà tài liệu"})

    # Decisions stats
    dec_groups = Counter()
    pending_decisions: list[dict[str, str]] = []
    for d in decisions:
        cat = classify_decision(d.get("Status", ""))
        dec_groups[cat] += 1
        if cat == "pending":
            pending_decisions.append(d)

    pending_canon = [c for c in canon_checks if "duyệt" in c.get("Trạng thái", "").casefold()]
    pending_tasks = [t for t in backlog if t.get("Status", "").casefold() == "chờ duyệt"]

    return {
        "design_revision": runtime_json.get("designRevision", "3.6.2-documentation-consolidation"),
        "schema_version": runtime_json.get("schemaVersion", "3.5.0-preprod-lock"),
        "decision_ref": runtime_json.get("decisionRef", "DEC-VO-01"),
        "counts": {
            "chapters": len(chapters),
            "planned_minutes": total_minutes,
            "locations": len(locations),
            "events": len(events),
            "puzzles": len(puzzles),
            "evidence": len(evidence),
            "patients": len(patients),
            "timeline": len(timeline),
            "plot_twists": len(twists),
            "foreshadowing": len(fs),
            "payoffs": len(payoff),
            "dialogue_total": len(dialogue),
            "dialogue_vo": dl_needs_vo,
            "dialogue_silent": dl_modes.get("INNER_SUB_SILENT", 0),
            "dialogue_journal": dl_modes.get("CUT_TO_JOURNAL", 0),
            "dialogue_ui": dl_modes.get("UI_NON_VO", 0),
            "dialogue_reaction_sfx": dl_modes.get("VO_REACTION_SFX", 0),
            "dialogue_pocket_notes": dl_pocket,
            "ambient_barks": barks_count,
            "qa_total": len(qa),
            "qa_passed_any": qa_passed,
            "narrative_qa": len(nqa),
            "canon_checks": len(canon_checks),
            "assets": len(assets),
            "decisions": len(decisions),
            "research": len(research),
            "backlog_total": len(backlog),
            "backlog_done": bl_status.get("Hoàn thành", 0),
            "backlog_in_progress": bl_status.get("Đang làm", 0),
            "backlog_pending": bl_status.get("Chờ duyệt", 0),
            "backlog_todo": bl_status.get("Chưa làm", 0),
        },
        "milestones": ms_stats,
        "backlog_status": dict(bl_status),
        "backlog_effort": dict(bl_effort),
        "dialogue_modes": dict(dl_modes),
        "dialogue_by_chapter": dict(dl_by_ch),
        "qa_status": dict(qa_status),
        "decisions_by_class": dict(dec_groups),
        "pending_decisions": pending_decisions,
        "pending_canon_checks": pending_canon,
        "pending_tasks": pending_tasks,
    }


def _progress_bar(done: int, total: int, width: int = 12) -> str:
    if total <= 0:
        return "░" * width + " 0%"
    pct = round(done * 100 / total)
    filled = round(done * width / total)
    return "█" * filled + "░" * (width - filled) + f" {pct}%"


def scan_codebase() -> dict[str, Any]:
    """Scan Unity scripts, scenes, ArtSource kits, and tools/ pipelines."""
    unity_root = REPO / "Prototype" / "Assets" / "CTCC"
    runtime_cs = sorted(f.name for f in (unity_root / "Runtime").glob("*.cs")) if (unity_root / "Runtime").exists() else []
    editor_cs = sorted(f.name for f in (unity_root / "Editor").glob("*.cs")) if (unity_root / "Editor").exists() else []
    scenes = sorted(f.name for f in (unity_root / "Scenes").glob("*.unity")) if (unity_root / "Scenes").exists() else []
    shaders = sorted(f.name for f in (unity_root / "Art").glob("*.shader")) if (unity_root / "Art").exists() else []

    # Categorize runtime scripts cleanly
    categories: dict[str, list[str]] = {
        "Core Loop, Chapters & Game State": [],
        "F101, Deduction, Journal & Evidence": [],
        "3D Physical Inspection & Diegetic Props": [],
        "Reality Layers (R/B/M), Zones & Streaming": [],
        "Characters, AI & Atmospheric Dread": [],
        "UI, HUD & Cursor": [],
        "Audio & Voice (DEC-VO-01)": [],
        "QA, Probes & Performance Harnesses": [],
    }
    for name in runtime_cs:
        low = name.lower()
        if any(k in low for k in ("qa", "benchmark", "shots")):
            categories["QA, Probes & Performance Harnesses"].append(name)
        elif any(k in low for k in ("ui", "cursor", "minimalhud")):
            categories["UI, HUD & Cursor"].append(name)
        elif any(k in low for k in ("audio", "voice")):
            categories["Audio & Voice (DEC-VO-01)"].append(name)
        elif any(k in low for k in ("deduction", "f101", "journal", "casework", "notebook", "paper", "timeline", "pages")):
            categories["F101, Deduction, Journal & Evidence"].append(name)
        elif any(k in low for k in ("inspector", "diegetic", "handitem", "backpack", "phone", "envelope", "fieldobject", "pedalbin", "interactable", "clipboard", "sharpness", "inspectionlighting")):
            categories["3D Physical Inspection & Diegetic Props"].append(name)
        elif any(k in low for k in ("reality", "zone", "region", "scene", "wr05", "b08echo", "atmosphere", "world", "firstperson")):
            categories["Reality Layers (R/B/M), Zones & Streaming"].append(name)
        elif any(k in low for k in ("lan", "anapparition", "gatekeeper", "hunter", "character", "dread", "motion")):
            categories["Characters, AI & Atmospheric Dread"].append(name)
        else:
            categories["Core Loop, Chapters & Game State"].append(name)

    # ArtSource summary
    art_kits: list[dict[str, Any]] = []
    art_root = REPO / "ArtSource"
    if art_root.exists():
        for p in sorted(art_root.rglob("*")):
            if p.is_dir():
                files = [f for f in p.iterdir() if f.is_file()]
                if files:
                    art_kits.append({
                        "path": p.relative_to(REPO).as_posix(),
                        "count": len(files),
                        "types": dict(Counter(f.suffix.lower() for f in files)),
                    })

    # Tools summary grouped
    tools_root = REPO / "tools"
    tool_groups: dict[str, list[str]] = defaultdict(list)
    if tools_root.exists():
        for f in iter_files_pruned(tools_root):
            rel = f.relative_to(tools_root).as_posix()
            if "/" in rel:
                grp = rel.split("/", 1)[0]
            elif f.suffix == ".ps1":
                grp = "build-and-verify (PowerShell)"
            elif f.name.startswith("bake_"):
                grp = "surface-doc-audio-bakers"
            elif f.name.startswith(("draw_", "compose_", "render_", "package_", "loc02_")):
                grp = "blueprints-and-evidence"
            else:
                grp = "sync-audit-and-bundle"
            tool_groups[grp].append(f"tools/{rel}")

    return {
        "scenes": scenes,
        "shaders": shaders,
        "editor_cs": editor_cs,
        "runtime_cs_count": len(runtime_cs),
        "runtime_categories": categories,
        "art_kits": art_kits,
        "tool_groups": dict(sorted(tool_groups.items())),
    }


def _gen_header(title: str, sums_digest: str, source_note: str) -> str:
    return (
        f"<!-- AUTO-GENERATED BY docs/agent/ref_builder.py | DO NOT EDIT MANUALLY -->\n"
        f"<!-- SSoT: Core v3.6.2 · Campus V2.0 Sync (DEC-WORLD-02) | SHA256SUMS: {sums_digest[:16]} -->\n\n"
        f"# {title}\n\n"
        f"> **Tệp tra cứu sinh tự động (Read-Only Mirror)** — Biên dịch trực tiếp từ {source_note} "
        f"(dấu vân tay gói Core: `{sums_digest[:12]}`). Mọi chỉnh sửa phải thực hiện trên **Tầng 1 (`docs/Core/01…07`)** "
        f"rồi chạy `python docs/agent/project_docs.py build-reference`.\n\n"
    )


def render_executive_dashboard(metrics: dict[str, Any], sums_digest: str) -> str:
    c = metrics["counts"]
    out = [_gen_header(
        "Bảng Điều Khiển Điều Hành · Ca trực cuối cùng",
        sums_digest,
        "[Core 07 Production Database](../Core/07_Production_Database.xlsx) & [Runtime JSON](../Core/dialogue_silent_exploration_runtime.json)",
    )]

    out.append("## 1. Định danh Phiên bản & Cổng Truy cập Nhanh\n")
    out.append(
        "| Hạng mục | Giá trị hiện hành |\n"
        "| --- | --- |\n"
        "| **Chuẩn thiết kế SSoT** | `Core v3.6.2 · Campus V2.0 Sync (DEC-WORLD-02)` (11/11 SHA-256 khóa) |\n"
        f"| **Runtime Dialogue Schema** | `schemaVersion={metrics['schema_version']}` · `designRevision={metrics['design_revision']}` |\n"
        "| **Bản dựng Windows gần nhất** | `Campus V2.0` (`5067c303b457`) — Unity `6000.3.28f1`, URP `17.3`, D3D12 |\n"
        "| **Kiểm thử tự động gần nhất** | `38/38` Module QA (`Medium`/`High`) PASS · Benchmark `1080p Medium` `gpu50 = 10,45 ms` (`~90,9 FPS`) |\n"
        "| **Cổng đọc tương tác (Browser)** | Mở trực tiếp [portal.html](portal.html) để tra cứu toàn văn, đọc Core 01–06, xem bản vẽ & lọc QA offline |\n"
    )

    out.append("\n## 2. Hành động Cần Chủ Dự án Duyệt / Mở Cổng (Action Required)\n")
    out.append("| Loại | ID | Phạm vi | Trạng thái | Hồ sơ xử lý |\n| --- | --- | --- | --- | --- |")
    for d in metrics["pending_decisions"]:
        out.append(f"| Quyết định thiết kế | `{d['ID']}` | {md_escape(d.get('Chapter',''))} | **Chờ duyệt** | {md_escape(d.get('Decision',''))} |")
    for t in metrics["pending_tasks"]:
        kit = "[human-gates-and-errata.md](../operations/human-gates-and-errata.md)" if t["ID"] in {"TASK026", "TASK027", "TASK028"} else "[Core 07](../Core/07_Production_Database.xlsx)"
        out.append(f"| Thẩm định chuyên gia | `{t['ID']}` | {md_escape(t.get('Milestone',''))} | **Chờ duyệt (`0/3`)** | {kit} — {md_escape(t.get('Task',''))} |")
    out.append("| Playtest người chơi mù | `TASK010` | M2 | **Chưa làm (`0/6`)** | [human-gates-and-errata.md](../operations/human-gates-and-errata.md) — cần bridge runtime CH01 v3.6 + 6 người mới |")
    out.append("| Runtime JSON v3.6.2 | `TASK031-A/B` | M2 | **Chưa làm** | Loader + `DialoguePresenter` xác minh `VAL-V3-01` & `VO-SILENT-Q01` trên Unity |")

    out.append("\n## 3. Tiến độ Milestone (`07/Roadmap` + `07/Backlog` — Tính trực tiếp)\n")
    out.append("| Mốc | Trạng thái Roadmap | Tiến độ Task | Hoàn thành / Tổng | Task MUST còn mở | Cổng ra (Gate) |\n| --- | --- | --- | ---: | --- | --- |")
    for ms in metrics["milestones"]:
        bar = _progress_bar(ms["done"], ms["total"], 10)
        must_str = ", ".join(f"`{x}`" for x in ms["must_open"][:6])
        if len(ms["must_open"]) > 6:
            must_str += f" *(+{len(ms['must_open'])-6})*"
        must_str = must_str or "—"
        out.append(f"| **{ms['milestone']}** | {ms['status']} | `{bar}` | **{ms['done']}/{ms['total']}** | {must_str} | {md_escape(ms['gate'])} |")

    out.append("\n## 4. Chỉ số Sản xuất Tổng hợp (Thay thế công thức `[cache=trống]` trong Excel)\n")
    out.append(
        "| Nhóm dữ liệu | Chỉ số tính thực tế | Ghi chú |\n"
        "| --- | --- | --- |\n"
        f"| **Cấu trúc nội dung** | `{c['chapters']}` chương · `~{c['planned_minutes']}` phút kế hoạch · `{c['locations']}` LOC | CH01–CH08 + Post-Credit END04 |\n"
        f"| **Hệ thống điều tra** | `{c['events']}` Events · `{c['puzzles']}` Puzzles · `{c['evidence']}` Evidence Specs | 12 bệnh nhân `C01–C12`, 27 mốc Timeline, 7 Plot Twists, 24 FS, 10 Payoffs |\n"
        f"| **Thoại & `DEC-VO-01`** | `{c['dialogue_total']}` core lines: **{c['dialogue_vo']} VO** · `{c['dialogue_silent']}` `INNER_SUB_SILENT` · `{c['dialogue_journal']}` `CUT_TO_JOURNAL` · `{c['dialogue_ui']}` `UI_NON_VO` | Kèm `{c['ambient_barks']}` `ambientBarks` và `{c['dialogue_pocket_notes']}` `pocketNoteText` |\n"
        f"| **Backlog (`100` task)** | `{c['backlog_done']}` Hoàn thành · `{c['backlog_in_progress']}` Đang làm · `{c['backlog_pending']}` Chờ duyệt · `{c['backlog_todo']}` Chưa làm | Effort: `S={metrics['backlog_effort'].get('S',0)}`, `M={metrics['backlog_effort'].get('M',0)}`, `L={metrics['backlog_effort'].get('L',0)}` |\n"
        f"| **QA (`{c['qa_total']}` ca)** | `{c['qa_passed_any']}` Pass/Đạt · `{metrics['qa_status'].get('Đang làm',0)}` Đang làm · `{metrics['qa_status'].get('Chờ duyệt',0)}` Chờ duyệt · `{metrics['qa_status'].get('Chưa test',0)}` Chưa test | Kèm `{c['narrative_qa']}` Narrative QA & `{c['canon_checks']}` Canon checks |\n"
        f"| **Quyết định (`{c['decisions']}` DEC)** | `{metrics['decisions_by_class'].get('active',0)}` Hiệu lực · `{metrics['decisions_by_class'].get('partial',0)}` Kế thừa/Cập nhật · `{metrics['decisions_by_class'].get('pending',0)}` Chờ duyệt | Xem bảng phân lớp tại **Phần II** bên dưới |\n"
        f"| **Tư liệu & Tài sản** | `{c['research']}` nguồn Research · `{c['assets']}` dòng Assets | Chi tiết bản quyền tại [Prototype/ThirdPartyNotices.md](../../Prototype/ThirdPartyNotices.md) |\n"
    )

    out.append("\n## 5. Phân bổ Thoại theo Chương (`DEC-VO-01`)\n")
    out.append("| Chương | Tổng dòng | Tỷ trọng |\n| --- | ---: | ---: |")
    dl_tot = max(c["dialogue_total"], 1)
    for ch_key in ["CH01", "CH02", "CH03", "CH04", "CH05", "CH06", "CH07", "CH08", "POST"]:
        n = metrics["dialogue_by_chapter"].get(ch_key, 0)
        out.append(f"| `{ch_key}` | {n} | {n * 100 / dl_tot:.1f}% |")

    return "\n".join(out) + "\n"


def render_active_decisions(wb: dict[str, dict[int, dict[str, str]]], sums_digest: str) -> str:
    _, decisions = read_sheet_dicts(wb, "Decisions")
    groups: dict[str, list[dict[str, str]]] = {"pending": [], "active": [], "partial": [], "superseded": []}
    for d in decisions:
        groups[classify_decision(d.get("Status", ""))].append(d)

    out = [_gen_header(
        "Sổ Quyết định Thiết kế Phân lớp (Decision Ledger)",
        sums_digest,
        "[Core 07 / Decisions](../Core/07_Production_Database.xlsx)",
    )]
    out.append(
        f"**Tổng số:** `{len(decisions)}` quyết định — "
        f"**{len(groups['pending'])} Chờ chủ duyệt**, "
        f"**{len(groups['active'])} Đang hiệu lực trọn vẹn**, "
        f"**{len(groups['partial'])} Kế thừa / Thay thế một phần** *(đọc kỹ ghi chú kế thừa trước khi áp dụng!)*.\n"
    )

    def emit_table(title: str, note: str, rows: list[dict[str, str]], reverse: bool = False) -> None:
        out.append(f"\n## {title}\n")
        if note:
            out.append(f"{note}\n")
        if not rows:
            out.append("*Không có mục nào trong nhóm này.*\n")
            return
        out.append("| Dòng | ID | Phạm vi | Trạng thái | Nội dung Quyết định |\n| ---: | --- | --- | --- | --- |")
        seq = list(reversed(rows)) if reverse else rows
        for r in seq:
            out.append(f"| `{r['_row']}` | **`{r.get('ID','')}`** | {md_escape(r.get('Chapter',''))} | {md_escape(r.get('Status',''))} | {md_escape(r.get('Decision',''))} |")

    emit_table(
        "1. Quyết định Đang Chờ Chủ Dự án Duyệt (Pending Approval)",
        "> [!IMPORTANT]\n> AI Agent tuyệt đối không tự chốt các mục dưới đây; chỉ áp dụng hành vi mặc định an toàn cho đến khi chủ dự án phê duyệt.",
        groups["pending"],
    )
    emit_table(
        "2. Quyết định Đang Hiệu lực Trọn vẹn (Active & Locked — Mới nhất lên đầu)",
        "Áp dụng trực tiếp khi triển khai và kiểm thử.",
        groups["active"],
        reverse=True,
    )
    emit_table(
        "3. Quyết định Kế thừa / Cập nhật Một phần (Partially Superseded / Enhanced)",
        "> [!WARNING]\n> Các quyết định dưới đây đã bị điều chỉnh hoặc làm rõ một phần bởi các DEC mới hơn (`DEC-V34-01`, `DEC-V35-01`, `DEC-V36-CH01-01`, `DEC-V361-CH01-01`). Luôn đối chiếu cột **Trạng thái** trước khi triển khai!",
        groups["partial"],
        reverse=True,
    )
    if groups["superseded"]:
        emit_table("4. Quyết định Đã Thay thế Hoàn toàn (Superseded)", "", groups["superseded"], reverse=True)

    return "\n".join(out) + "\n"


def render_canon_quickref(wb: dict[str, dict[int, dict[str, str]]], runtime_json: dict[str, Any], sums_digest: str) -> str:
    out = [_gen_header(
        "Sổ Tay Tra Nhanh Canon, Quy tắc & Voice Bible",
        sums_digest,
        "[Core 07 Production Database](../Core/07_Production_Database.xlsx) & [Runtime JSON](../Core/dialogue_silent_exploration_runtime.json)",
    )]

    def dump_sheet(title: str, sheet_name: str) -> None:
        headers, rows = read_sheet_dicts(wb, sheet_name)
        if not rows:
            return
        out.append(f"\n## {title} (`07/{sheet_name}`)\n")
        out.append("| " + " | ".join(md_escape(h) for h in headers) + " |")
        out.append("| " + " | ".join(["---"] * len(headers)) + " |")
        for r in rows:
            out.append("| " + " | ".join(md_escape(r.get(h, "")) for h in headers) + " |")

    dump_sheet("1. Ma trận Canon & Góc nhìn Nhân vật", "Canon Matrix")
    dump_sheet("2. Bảy Cú Đảo Nghĩa Lớn (PT01–PT07)", "Plot twists")
    dump_sheet("3. Ma trận Bốn Kết thúc (END01–END04)", "Ending Matrix")
    dump_sheet("4. Ma trận 5 Vòng Chất vấn PZ10", "PZ10 Matrix")
    dump_sheet("5. Hồ sơ 12 Bệnh nhân Khu C (C01–C12)", "Patients")
    dump_sheet("6. Kiểm soát Canon & Khóa Bất biến (Canon checks)", "Canon checks")

    # Voice Bible + Presentation Policy from JSON
    ui_spec = runtime_json.get("uiPresentationSpec", {})
    barks = runtime_json.get("ambientBarks", [])
    out.append("\n## 7. Chính sách Khám phá Im lặng (`DEC-VO-01`) & Voice Bible\n")
    if ui_spec:
        out.append("### Thông số UI `SilentThoughtSubtitle`\n")
        out.append("```json\n" + json.dumps(ui_spec, ensure_ascii=False, indent=2) + "\n```\n")
    if barks:
        out.append(f"### Danh mục {len(barks)} Ambient Barks (`ambientBarks`)\n")
        out.append("| ID | Chương | Người nói | Ngữ cảnh | Văn bản |\n| --- | --- | --- | --- | --- |")
        for b in barks:
            out.append(
                f"| `{b.get('id','')}` | `{b.get('chapter','')}` | {md_escape(b.get('speaker',''))} | "
                f"{md_escape(b.get('context',''))} | {md_escape(b.get('copy', b.get('runtimeCopy','')))} |"
            )

    # Voice Bible rows from sheet
    vb_rows = wb.get("Voice Bible & Barks", {})
    if vb_rows:
        out.append("\n### Bảng Quy chuẩn Xưng hô (`07/Voice Bible & Barks`)\n")
        for rnum in sorted(vb_rows.keys()):
            vals = [md_escape(v) for v in vb_rows[rnum].values()]
            if vals:
                out.append(f"- **Dòng {rnum}:** " + " | ".join(vals))

    return "\n".join(out) + "\n"


def render_chapter_atlas(wb: dict[str, dict[int, dict[str, str]]], runtime_json: dict[str, Any], sums_digest: str) -> str:
    _, gates = read_sheet_dicts(wb, "Chapter gates")
    _, reveals = read_sheet_dicts(wb, "Reveal order")
    _, events = read_sheet_dicts(wb, "Events")
    _, puzzles = read_sheet_dicts(wb, "Puzzle specs")
    _, evidence = read_sheet_dicts(wb, "Evidence Specs")
    _, qa = read_sheet_dicts(wb, "QA")
    lines_json = runtime_json.get("lines", [])

    out = [_gen_header(
        "Bản Đồ Sản Xuất 8 Chương (CH01–CH08 & POST)",
        sums_digest,
        "[Core 04](../Core/04_Level_Chapter_Design.docx), [Core 07](../Core/07_Production_Database.xlsx) & [Runtime JSON](../Core/dialogue_silent_exploration_runtime.json)",
    )]

    # Summary table
    out.append("## Tổng quan Luồng 8 Chương\n")
    out.append("| Chương | Phút | Cổng vào (Entry) | Cổng ra (Exit) | Không gian | Events | Puzzles | Thoại (VO/Tổng) | QA (Đạt/Tổng) |\n| --- | ---: | --- | --- | --- | ---: | ---: | ---: | ---: |")
    for g in gates:
        ch = g.get("Chapter", "").strip()
        ch_ev = [e for e in events if e.get("ID", "").startswith(ch)]
        ch_pz = [p for p in puzzles if p.get("Chapter", "").strip() == ch]
        ch_dl = [l for l in lines_json if l.get("chapter") == ch]
        ch_vo = sum(1 for l in ch_dl if l.get("needsVO"))
        ch_qa = [q for q in qa if ch in q.get("Chapter", "") or q.get("ID", "").startswith(ch)]
        ch_qa_ok = sum(1 for q in ch_qa if q.get("Status", "").casefold() in {"pass", "đạt", "đạt rà tài liệu"})
        out.append(
            f"| **`{ch}`** | {md_escape(g.get('Minutes',''))} | {md_escape(g.get('Entry',''))} | "
            f"{md_escape(g.get('Exit',''))} | {md_escape(g.get('Locations',''))} | "
            f"{len(ch_ev)} | {len(ch_pz)} | {ch_vo}/{len(ch_dl)} | {ch_qa_ok}/{len(ch_qa)} |"
        )

    reveal_by_ch = {r.get("Chương", "").strip(): r for r in reveals}
    for g in gates:
        ch = g.get("Chapter", "").strip()
        out.append(f"\n---\n\n## {ch}\n")
        out.append(f"- **Thời lượng dự kiến:** {g.get('Minutes', '—')} · **Locations:** `{g.get('Locations', '—')}` · **Trạng thái gate:** {g.get('Status', '—')}")
        out.append(f"- **Entry:** {g.get('Entry', '—')}")
        out.append(f"- **Exit:** {g.get('Exit', '—')}")
        rev = reveal_by_ch.get(ch)
        if rev:
            out.append(f"- **Người chơi biết (Reveal):** {rev.get('Người chơi biết', '—')}")
            out.append(f"- **Giới hạn / Chưa biết:** {rev.get('Chưa biết / giới hạn', '—')}")

        ch_ev = [e for e in events if e.get("ID", "").startswith(ch)]
        if ch_ev:
            out.append(f"\n### Events ({len(ch_ev)})\n")
            out.append("| ID | Beat | Phút | Vị trí | Hành động | Điều kiện & Hiệu ứng |\n| --- | --- | --- | --- | --- | --- |")
            for e in ch_ev:
                out.append(
                    f"| `{e.get('ID','')}` | {md_escape(e.get('Beat',''))} | {md_escape(e.get('Minutes',''))} | "
                    f"{md_escape(e.get('Location',''))} | {md_escape(e.get('Player action',''))} | {md_escape(e.get('Condition & effects',''))} |"
                )

        ch_pz = [p for p in puzzles if p.get("Chapter", "").strip() == ch]
        if ch_pz:
            out.append(f"\n### Puzzles ({len(ch_pz)})\n")
            out.append("| ID | Tên | Đầu vào | Cách giải | Kết quả |\n| --- | --- | --- | --- | --- |")
            for p in ch_pz:
                out.append(
                    f"| `{p.get('ID','')}` | {md_escape(p.get('Puzzle',''))} | {md_escape(p.get('Input',''))} | "
                    f"{md_escape(p.get('Solution',''))} | {md_escape(p.get('Output',''))} |"
                )

        ch_evi = [ev for ev in evidence if ch in ev.get("Chương / Vị trí / Lớp", "")]
        if ch_evi:
            out.append(f"\n### Vật chứng liên quan ({len(ch_evi)})\n")
            for ev in ch_evi:
                out.append(f"- **`{ev.get('ID','')}`** — {ev.get('Tên vật chứng & Phân loại','')} *({ev.get('Chương / Vị trí / Lớp','')})* · Export: `{ev.get('Export vật lý','')}`")

        ch_dl = [l for l in lines_json if l.get("chapter") == ch]
        modes = Counter(l.get("presentationMode", "") for l in ch_dl)
        out.append(
            f"\n### Thoại (`{len(ch_dl)}` dòng): "
            + ", ".join(f"`{k}={v}`" for k, v in sorted(modes.items()))
        )

    return "\n".join(out) + "\n"


def render_codebase_map(codebase: dict[str, Any], sums_digest: str) -> str:
    out = [_gen_header(
        "Bản Đồ Kiến Trúc Mã Nguồn, Asset & Pipeline",
        sums_digest,
        "cây thư mục thực tế (`Prototype/`, `ArtSource/`, `tools/`, `docs/`)",
    )]

    out.append("## 1. Hợp đồng Dữ liệu Trực tiếp giữa `docs/` và Unity/Tools (KHÔNG ĐỔI ĐƯỜNG DẪN)\n")
    out.append(
        "| Tệp trong `docs/` | Thành phần đọc/ghi trực tiếp | Vai trò |\n"
        "| --- | --- | --- |\n"
        "| [docs/Core/07_Production_Database.xlsx](../Core/07_Production_Database.xlsx) | `tools/sync_production_data.py`, `docs/agent/project_docs.py` | Master dữ liệu 28 sheet, nguồn xuất `Dialogue.json` |\n"
        "| [docs/Core/dialogue_silent_exploration_runtime.json](../Core/dialogue_silent_exploration_runtime.json) | `tools/sync_production_data.py` → `Prototype/Assets/CTCC/Art/Resources/CTCC/Dialogue.json` | Hợp đồng runtime 143 dòng thoại & `DEC-VO-01` |\n"
        "| [docs/prototype/layout.json](../prototype/layout.json) | `Prototype/Assets/CTCC/Editor/HospitalAuthoring.cs` | Tọa độ cốt lõi `LOC01–04` cho trình sinh scene Unity |\n"
        "| [docs/prototype/campus-layout-concept.json](../prototype/campus-layout-concept.json) | `tools/draw_campus_plans.py`, Campus V2 authoring | Quy hoạch tọa độ 6 khối `K-A..K-F`, `B1`, `UT-01..05` (`Campus-v2`) |\n"
        "| `docs/campus/` & `docs/campus/evidence/` | `tools/draw_campus_plans.py`, `tools/package_campus_evidence.py` | Bản vẽ 2D & ảnh/log nghiệm thu Campus V2.0 |\n"
        "| `docs/ch01r/blender/` | `tools/blender_assets/build_ch01r_props.py` | Render kiểm định đạo cụ CH01-R |\n"
        "| [docs/prototype/loc03-reference.png](../prototype/loc03-reference.png) | `tools/draw_reference.py` | Bảng đối chiếu 2D `LOC03` (`TASK023`) |\n"
    )

    out.append(f"\n## 2. Unity Scenes (`{len(codebase['scenes'])}`) & HLSL Shaders (`{len(codebase['shaders'])}`)\n")
    out.append("- **Scenes (`Prototype/Assets/CTCC/Scenes/`):** " + ", ".join(f"`{s}`" for s in codebase["scenes"]))
    out.append("- **URP 17.3 Shaders (`Prototype/Assets/CTCC/Art/`):** " + ", ".join(f"`{s}`" for s in codebase["shaders"]))
    out.append(f"- **Editor Authoring (`Prototype/Assets/CTCC/Editor/`, {len(codebase['editor_cs'])} scripts):** " + ", ".join(f"`{s}`" for s in codebase["editor_cs"]))

    out.append(f"\n## 3. Unity Runtime C# (`Prototype/Assets/CTCC/Runtime/`, `{codebase['runtime_cs_count']}` scripts)\n")
    out.append("| Phân hệ | Số script | Danh sách tệp |\n| --- | ---: | --- |")
    for cat, files in codebase["runtime_categories"].items():
        out.append(f"| **{cat}** | {len(files)} | " + ", ".join(f"`{f}`" for f in files) + " |")

    out.append(f"\n## 4. Kho Nguồn Mỹ thuật (`ArtSource/`, `{len(codebase['art_kits'])}` cụm)\n")
    out.append("| Thư mục | Số tệp | Định dạng |\n| --- | ---: | --- |")
    for k in codebase["art_kits"]:
        tstr = ", ".join(f"`{ext}`×{cnt}" for ext, cnt in sorted(k["types"].items()))
        out.append(f"| `{k['path']}` | {k['count']} | {tstr} |")

    out.append("\n## 5. Bộ Công cụ Sản xuất & Kiểm chứng (`tools/`)\n")
    for grp, files in codebase["tool_groups"].items():
        out.append(f"- **`{grp}` ({len(files)}):** " + ", ".join(f"`{Path(f).name}`" for f in files))

    return "\n".join(out) + "\n"


def render_core07_summary_mirror(wb: dict[str, dict[int, dict[str, str]]], sums_digest: str) -> str:
    """Render structured read-only Markdown mirror of all key Core 07 sheets for grep & git diff."""
    out = [_gen_header(
        "Core 07 · Production Database (Bản chiếu Markdown Read-Only)",
        sums_digest,
        "[07_Production_Database.xlsx](../../Core/07_Production_Database.xlsx)",
    )]
    out.append("Tệp này chiếu trực tiếp toàn bộ dữ liệu chính của 28 sheet trong `07_Production_Database.xlsx` sang Markdown UTF-8 để hỗ trợ tìm kiếm toàn văn (`grep`) và xem `git diff` từng dòng khi cập nhật cơ sở dữ liệu sản xuất.\n")

    order = [
        "Roadmap",
        "Chapter gates",
        "Locations",
        "Decisions",
        "Backlog",
        "Events",
        "Puzzle specs",
        "Evidence Specs",
        "Provenance Matrix",
        "Patients",
        "Timeline",
        "Reveal order",
        "Plot twists",
        "Foreshadowing",
        "Payoff",
        "Canon Matrix",
        "PZ10 Matrix",
        "Ending Matrix",
        "Mystery Matrix",
        "Canon checks",
        "Narrative QA",
        "Dialogue",
        "Voice Bible & Barks",
        "Assets",
        "QA",
        "Research",
        "Changelog",
    ]
    for sname in order:
        if sname not in wb:
            continue
        rows = wb[sname]
        if not rows:
            continue
        out.append(f"\n## Sheet: {sname} (`{max(len(rows)-1, 0)}` dòng dữ liệu)\n")
        if 1 in rows and len(rows[1]) > 1:
            headers, recs = read_sheet_dicts(wb, sname)
            out.append("| Row | " + " | ".join(md_escape(h) for h in headers) + " |")
            out.append("| ---: | " + " | ".join(["---"] * len(headers)) + " |")
            for rec in recs:
                out.append(f"| `{rec['_row']}` | " + " | ".join(md_escape(rec.get(h, "")) for h in headers) + " |")
        else:
            for rnum in sorted(rows.keys()):
                vals = " | ".join(md_escape(v) for v in rows[rnum].values())
                out.append(f"- `R{rnum}`: {vals}")

    return "\n".join(out) + "\n"


def _strip_gen_preamble(md: str) -> str:
    """Strip the individual generated title & notice when embedding inside a unified handbook."""
    lines = md.splitlines()
    out: list[str] = []
    skipped_h1 = False
    for ln in lines:
        if ln.startswith("<!-- AUTO-GENERATED") or ln.startswith("<!-- SSoT:"):
            continue
        if not skipped_h1 and ln.startswith("# "):
            skipped_h1 = True
            continue
        if ln.startswith("> **Tệp tra cứu sinh tự động"):
            continue
        out.append(ln)
    return "\n".join(out).strip()


def _demote_md(md: str, levels: int = 1) -> str:
    out: list[str] = []
    in_code = False
    for ln in md.splitlines():
        if ln.strip().startswith("```"):
            in_code = not in_code
            out.append(ln)
            continue
        if not in_code and ln.startswith("#"):
            n = len(ln) - len(ln.lstrip("#"))
            out.append("#" * min(n + levels, 6) + ln[n:])
        else:
            out.append(ln)
    return "\n".join(out).strip()


def render_project_handbook(
    metrics: dict[str, Any],
    wb: dict[str, dict[int, dict[str, str]]],
    codebase: dict[str, Any],
    sums_digest: str,
) -> str:
    """Unified Read-Only Executive, Decision & Engineering Handbook (replaces 4 fragmented files)."""
    dash = _demote_md(_strip_gen_preamble(render_executive_dashboard(metrics, sums_digest)), 1)
    decs = _demote_md(_strip_gen_preamble(render_active_decisions(wb, sums_digest)), 1)
    code = _demote_md(_strip_gen_preamble(render_codebase_map(codebase, sums_digest)), 1)

    return (
        _gen_header(
            "Sổ Tay Điều Hành, Quyết Định & Kiến Trúc Mã Nguồn (Project Handbook)",
            sums_digest,
            "bộ nguồn Tầng 1 (`docs/Core/01…07` + `dialogue_silent_exploration_runtime.json`) & cây mã nguồn thực tế",
        )
        + "## Cách sử dụng Kho Tham chiếu (`docs/reference/`)\n\n"
        + "| Đối tượng | Điểm bắt đầu nhanh nhất | Công dụng |\n"
        + "| --- | --- | --- |\n"
        + "| **Người chủ dự án / Director** | Mở **[portal.html](portal.html)** *(100% offline, `Ctrl+K` tìm toàn văn, ngăn kéo 360°, đọc Core 01–06 & toàn bộ hồ sơ)* hoặc đọc chính tệp này | Xem KPI sống, mục chờ chủ duyệt, 77 quyết định phân lớp và bản đồ kỹ thuật trên một trang duy nhất. |\n"
        + "| **AI Agent (mọi phiên)** | Chạy `python docs/agent/project_docs.py brief <ID>` / `search` / `dashboard`, hoặc `grep` trên [DESIGN-REFERENCE.md](DESIGN-REFERENCE.md) & `core-mirrors/01…07.md` | Đóng gói ngữ cảnh 360° trong 1 lệnh, chống bỏ sót DEC kế thừa và có `git diff` từng dòng cho Word/Excel. |\n\n"
        + "**Cấu trúc `docs/reference/` (Read-Only — tái sinh bằng `python docs/agent/project_docs.py build-reference`):**\n"
        + "- [portal.html](portal.html) — Cổng tra cứu tương tác offline một tệp duy nhất.\n"
        + "- `PROJECT-HANDBOOK.md` *(tệp này)* — KPI sống, M0–M5, 77 Quyết định phân lớp & Bản đồ mã nguồn Unity/Tools.\n"
        + "- [DESIGN-REFERENCE.md](DESIGN-REFERENCE.md) — Canon Matrix, Twist, Ending, PZ10, Bệnh nhân, Voice Bible & Bản đồ 8 Chương.\n"
        + "- `core-mirrors/01…07.md` — 7 bản chiếu Markdown 1:1 của `Core 01–07` (giữ tách riêng theo từng bộ sách để grep & `git diff` rõ ràng).\n"
        + "- [search-index.json](search-index.json) & [manifest.json](manifest.json) — Chỉ mục toàn văn & khóa độ tươi mới SHA-256.\n\n"
        + "---\n\n"
        + "## Phần I · Bảng Điều Khiển Điều Hành & Tiến Độ Sống\n\n"
        + dash
        + "\n\n---\n\n"
        + "## Phần II · Sổ 77 Quyết Định Thiết Kế Phân Lớp\n\n"
        + decs
        + "\n\n---\n\n"
        + "## Phần III · Bản Đồ Kiến Trúc Mã Nguồn Unity, Asset & Pipeline\n\n"
        + code
        + "\n"
    )


def render_design_reference(
    wb: dict[str, dict[int, dict[str, str]]],
    runtime_json: dict[str, Any],
    sums_digest: str,
) -> str:
    """Unified Read-Only Canon, Voice Bible & 8-Chapter Design Reference (replaces 2 separate files)."""
    canon = _demote_md(_strip_gen_preamble(render_canon_quickref(wb, runtime_json, sums_digest)), 1)
    atlas = _demote_md(_strip_gen_preamble(render_chapter_atlas(wb, runtime_json, sums_digest)), 1)

    return (
        _gen_header(
            "Sổ Tay Thiết Kế: Canon, Voice Bible & Bản Đồ 8 Chương (Design Reference)",
            sums_digest,
            "[Core 04](../Core/04_Level_Chapter_Design.docx), [Core 07](../Core/07_Production_Database.xlsx) & [Runtime JSON](../Core/dialogue_silent_exploration_runtime.json)",
        )
        + "Tài liệu hợp nhất toàn bộ quy tắc Canon, Twist, Ending, PZ10, 12 Bệnh nhân, Voice Bible (`DEC-VO-01`) và Bản đồ Sản xuất 8 Chương (`CH01–CH08`) vào một sổ tay tra cứu duy nhất. Xem thêm bảng KPI & 77 Quyết định tại [PROJECT-HANDBOOK.md](PROJECT-HANDBOOK.md) hoặc mở [portal.html](portal.html).\n\n"
        + "---\n\n"
        + "## Phần I · Canon, Twist, Ending, Bệnh Nhân & Voice Bible\n\n"
        + canon
        + "\n\n---\n\n"
        + "## Phần II · Bản Đồ Sản Xuất 8 Chương (`CH01–CH08` & `POST`)\n\n"
        + atlas
        + "\n"
    )


def build_search_index(
    docx_data: dict[str, dict[str, Any]],
    wb: dict[str, dict[int, dict[str, str]]],
    runtime_json: dict[str, Any],
) -> list[dict[str, Any]]:
    """Build compact unified search corpus across Core 01–07, JSON, and active MD reports."""
    items: list[dict[str, Any]] = []

    # 1. Core 01-06 sections
    for num, (_, label) in CORE_DOCX.items():
        d = docx_data[num]
        for sec in d["sections"]:
            body = " ".join(sec["chunks"])
            if not body.strip():
                continue
            items.append({
                "kind": "core_doc",
                "source": f"Core {num}",
                "title": f"{label} § {sec['heading']}",
                "id": f"CORE{num}",
                "body": body[:1800],
                "path": f"docs/reference/core-mirrors/{Path(d['filename']).stem}.md",
            })

    # 2. Core 07 primary tables
    indexed_sheets = [
        ("Decisions", "decision"),
        ("Backlog", "task"),
        ("QA", "qa"),
        ("Evidence Specs", "evidence"),
        ("Puzzle specs", "puzzle"),
        ("Events", "event"),
        ("Locations", "location"),
        ("Patients", "patient"),
        ("Timeline", "timeline"),
        ("Plot twists", "twist"),
        ("Foreshadowing", "foreshadowing"),
        ("Payoff", "payoff"),
        ("Canon checks", "canon"),
        ("Canon Matrix", "canon"),
        ("Provenance Matrix", "provenance"),
        ("Ending Matrix", "ending"),
        ("PZ10 Matrix", "puzzle"),
        ("Mystery Matrix", "mystery"),
        ("Assets", "asset"),
        ("Research", "research"),
        ("Chapter gates", "chapter"),
        ("Roadmap", "milestone"),
    ]
    for sname, kind in indexed_sheets:
        headers, recs = read_sheet_dicts(wb, sname)
        if not recs:
            continue
        key_col = headers[0]
        for rec in recs:
            rid = rec.get(key_col, f"R{rec['_row']}")
            body = " | ".join(f"{h}: {rec[h]}" for h in headers[1:] if rec.get(h))
            items.append({
                "kind": kind,
                "source": f"07/{sname}!{rec['_row']}",
                "title": f"{rid} ({sname})",
                "id": rid,
                "body": body[:1400],
                "path": "docs/Core/07_Production_Database.xlsx",
            })

    # 3. Runtime Dialogue (143 lines + 14 barks)
    for l in runtime_json.get("lines", []):
        items.append({
            "kind": "dialogue",
            "source": f"Dialogue · {l.get('chapter','')} · {l.get('presentationMode','')}",
            "title": f"{l.get('id','')} [{l.get('speaker','')}]",
            "id": l.get("id", ""),
            "body": f"{l.get('runtimeCopy','')} | Context: {l.get('context','')} | Pocket: {l.get('pocketNoteText','')} | Stage: {l.get('stageDirection','')}",
            "path": "docs/Core/dialogue_silent_exploration_runtime.json",
        })
    for b in runtime_json.get("ambientBarks", []):
        items.append({
            "kind": "dialogue",
            "source": f"Bark · {b.get('chapter','')}",
            "title": f"{b.get('id','')} [{b.get('speaker','')}]",
            "id": b.get("id", ""),
            "body": f"{b.get('copy', b.get('runtimeCopy',''))} | Context: {b.get('context','')}",
            "path": "docs/Core/dialogue_silent_exploration_runtime.json",
        })

    # 4. Operations & Tier 3 Markdown Reports (top-level summaries)
    for sub in ("operations", "campus", "ch01r", "graphics", "prototype"):
        folder = DOCS / sub
        if not folder.exists():
            continue
        for md in sorted(folder.glob("*.md")):
            txt = md.read_text(encoding="utf-8", errors="replace")
            title = next((ln.lstrip("# ").strip() for ln in txt.splitlines() if ln.startswith("#")), md.name)
            items.append({
                "kind": "report",
                "source": f"docs/{sub}/{md.name}",
                "title": title,
                "id": md.stem,
                "body": re.sub(r"\s+", " ", txt)[:1600],
                "path": f"docs/{sub}/{md.name}",
            })

    return items


def build_all_references(wb: dict[str, dict[int, dict[str, str]]]) -> dict[str, Any]:
    """Compile all docs/reference/ artifacts + portal.html and write manifest.json."""
    REF_DIR.mkdir(parents=True, exist_ok=True)
    MIRROR_DIR.mkdir(parents=True, exist_ok=True)

    sums_map, sums_digest = read_sha256sums()
    runtime_json = json.loads((CORE / "dialogue_silent_exploration_runtime.json").read_text(encoding="utf-8-sig"))

    # 1. Extract all 6 Core DOCX documents
    docx_data: dict[str, dict[str, Any]] = {}
    generated_files: list[Path] = []
    for num, (fname, label) in CORE_DOCX.items():
        d = extract_docx_markdown(CORE / fname)
        docx_data[num] = d
        toc_lines = [
            f"{'  ' * (h['level'] - 1)}- [{h['text']}](#{h['slug']})"
            for h in d["headings"]
            if h["level"] <= 2
        ]
        mirror_md = (
            _gen_header(label, sums_digest, f"[{fname}](../../Core/{fname})")
            + f"**Nguồn gốc:** `docs/Core/{fname}` · **SHA-256:** `{sums_map.get(fname, '')[:16]}…` · "
            + f"**Headings:** `{len(d['headings'])}` · **Ảnh nhúng trong bản Word:** `{d['media_count']}`\n\n"
            + "## Mục lục nhanh\n\n"
            + "\n".join(toc_lines)
            + "\n\n---\n\n"
            + d["markdown_body"]
        )
        out_path = MIRROR_DIR / f"{Path(fname).stem}.md"
        out_path.write_text(mirror_md, encoding="utf-8")
        generated_files.append(out_path)

    # 2. Core 07 Markdown summary mirror
    c07_path = MIRROR_DIR / "07_Production_Database_Summary.md"
    c07_path.write_text(render_core07_summary_mirror(wb, sums_digest), encoding="utf-8")
    generated_files.append(c07_path)

    # 3. Consolidated high-signal synthesis handbooks (2 cohesive files instead of 6 fragments)
    metrics = compute_live_metrics(wb, runtime_json)
    codebase = scan_codebase()

    for legacy_name in (
        "README.md",
        "executive-dashboard.md",
        "active-decisions.md",
        "canon-quickref.md",
        "chapter-atlas.md",
        "codebase-map.md",
    ):
        legacy_p = REF_DIR / legacy_name
        if legacy_p.exists():
            legacy_p.unlink()

    artifacts = {
        REF_DIR / "PROJECT-HANDBOOK.md": render_project_handbook(metrics, wb, codebase, sums_digest),
        REF_DIR / "DESIGN-REFERENCE.md": render_design_reference(wb, runtime_json, sums_digest),
    }
    for path, content in artifacts.items():
        path.write_text(content, encoding="utf-8")
        generated_files.append(path)

    # 4. Unified search index JSON
    search_items = build_search_index(docx_data, wb, runtime_json)
    search_path = REF_DIR / "search-index.json"
    search_path.write_text(
        json.dumps(
            {
                "coreSha256SumsDigest": sums_digest,
                "count": len(search_items),
                "items": search_items,
            },
            ensure_ascii=False,
            separators=(",", ":"),
        ),
        encoding="utf-8",
    )
    generated_files.append(search_path)

    # 5. Interactive Offline Executive Portal (portal.html)
    from portal_builder import build_portal_html

    portal_path = REF_DIR / "portal.html"
    portal_html = build_portal_html(
        metrics=metrics,
        wb=wb,
        runtime_json=runtime_json,
        docx_data=docx_data,
        codebase=codebase,
        search_items=search_items,
        sums_map=sums_map,
        sums_digest=sums_digest,
    )
    portal_path.write_text(portal_html, encoding="utf-8")
    generated_files.append(portal_path)

    # 6. Freshness Manifest (verified by audit-docs)
    manifest = {
        "schemaVersion": "2.0",
        "ssotLabel": "Core v3.6.2 · Campus V2.0 Sync (DEC-WORLD-02)",
        "coreSha256SumsDigest": sums_digest,
        "coreFiles": sums_map,
        "generatedFiles": {
            p.relative_to(REPO).as_posix(): hashlib.sha256(p.read_bytes()).hexdigest()
            for p in sorted(generated_files)
        },
    }
    manifest_path = REF_DIR / "manifest.json"
    manifest_path.write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")

    return {
        "generated_count": len(generated_files) + 1,
        "search_items": len(search_items),
        "sums_digest": sums_digest,
        "portal_bytes": portal_path.stat().st_size,
    }
