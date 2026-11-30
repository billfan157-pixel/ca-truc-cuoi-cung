"""Studio-Grade Offline Executive Knowledge Portal Builder (v2.0) for Ca trực cuối cùng.

Generates `docs/reference/portal.html` — a zero-dependency, 100% offline HTML5
executive workstation crafted for the Project Owner (người chủ đọc), featuring:
- An Sinh Clinical-Archival Dark & Warm Museum Paper Light themes (persisted)
- Floating Command Palette (Ctrl+K / '/') with accent-tolerant search & keyboard nav
- Interactive 360° Entity Dossier Slide-Over Drawer (click any ID chip anywhere)
- Book-grade Core 01–06 Reader with real HTML tables, scroll-spy TOC, font controls & copy citation
- Built-in Rendered Markdown Reader for all 23 Release, Operations & Subsystem reports
- Pure SVG executive ring charts & interactive 8-chapter story pacing timeline
- Pro Lightbox Blueprint & Before/After gallery (prev/next keyboard + zoom)
- Personal Pinboard / Bookmarks & 1-click AI Reference Citation Copy
"""

from __future__ import annotations

import json
from pathlib import Path
from typing import Any

from ref_builder import CORE_DOCX, DOCS, classify_decision, read_sheet_dicts


def _safe_json_embed(obj: Any) -> str:
    """Serialize JSON safely for embedding inside an HTML <script> block."""
    raw = json.dumps(obj, ensure_ascii=False, separators=(",", ":"))
    return raw.replace("</", "<\\/").replace("\u2028", "\\u2028").replace("\u2029", "\\u2029")


def _collect_visual_gallery() -> list[dict[str, str]]:
    """Curate relative links (from docs/reference/) to architectural plans & visual evidence."""
    candidates = [
        ("campus/campus-master-plan.png", "Mặt bằng Tổng thể Campus V2.0 (100×110 m)", "Bản vẽ 2D"),
        ("campus/campus-floors-B1-3F.png", "Mặt bằng Chi tiết 4 Tầng B1–3F (Hình 1b)", "Bản vẽ 2D"),
        ("campus/campus-sections.png", "Mặt cắt Ngang/Dọc & Cao độ Campus V2.0", "Bản vẽ 2D"),
        ("campus/evidence/before-after-ap00-exterior.jpg", "Trước / Sau — Ngoại cảnh Cổng & Khối K-A (AP00)", "Trước / Sau"),
        ("campus/evidence/before-after-ap01-courtyard.jpg", "Trước / Sau — Sân trong & Quần thể 6 Khối (AP01)", "Trước / Sau"),
        ("campus/evidence/before-after-room101-lightcourt.jpg", "Trước / Sau — Phòng 101 & Giếng trời (LOC03)", "Trước / Sau"),
        ("campus/evidence/campus-showcase-6panel.jpg", "Bảng Đối chiếu 6 Khung hình N/R/B — Campus V2.0", "Campus V2.0"),
        ("campus/evidence/campus-aerial-NE-R.jpg", "Toàn cảnh Không ảnh Đông-Bắc (Lớp R · 2012)", "Campus V2.0"),
        ("campus/evidence/campus-aerial-SW-B.jpg", "Toàn cảnh Không ảnh Tây-Nam (Lớp B · 2005)", "Campus V2.0"),
        ("campus/evidence/campus-kb-maingate-R.jpg", "Cổng Chính & Khối Khám bệnh K-B (Lớp R)", "Campus V2.0"),
        ("campus/evidence/campus-kd-ambulance-R.jpg", "Mái đón Cấp cứu & Xe cứu thương K-D (Lớp R)", "Campus V2.0"),
        ("campus/evidence/campus-b1-e05b-R.jpg", "Tầng hầm B1 — Cửa sau bịt & Dấu vữa E05b (Lớp R)", "Campus V2.0"),
        ("campus/evidence/campus-upper-s1-loc05-R.jpg", "Trục thang S1 & Tầng trên LOC05 (Lớp R)", "Campus V2.0"),
        ("prototype/loc03-reference.png", "Bảng Đối chiếu Tham khảo 2D — Phòng 101 (TASK023)", "CH01 & M0/M1"),
        ("prototype/floor-plan.png", "Mặt bằng Nháp M0 — LOC01–LOC04 (TASK022)", "CH01 & M0/M1"),
        ("prototype/section.png", "Mặt cắt Nháp M0 — Khu A & B1 (TASK022)", "CH01 & M0/M1"),
    ]
    gallery: list[dict[str, str]] = []
    for rel, title, group in candidates:
        if (DOCS / rel).exists():
            gallery.append({"src": f"../{rel}", "title": title, "group": group, "rel": f"docs/{rel}"})
    return gallery


def _collect_rendered_reports() -> list[dict[str, str]]:
    """Collect Release, Operations & Tier 3 Markdown files with full content for in-portal reading."""
    entries: list[tuple[str, str, Path, str]] = []
    # Top-level Tier 1 Markdown governance/release logs
    for fname in ("RELEASE-NOTES.md", "CHANGELOG.md", "CANON-AUDIT.md"):
        p = DOCS / fname
        if p.exists():
            entries.append(("Phát hành & Kiểm toán", f"docs/{fname}", p, ".."))

    groups = [
        ("operations", "Cổng Mở & Vận hành"),
        ("campus", "Quần thể Campus V2.0"),
        ("ch01r", "Chương 01 & CH01-R"),
        ("graphics", "Đồ họa & Đại tu Môi trường"),
        ("prototype", "Mốc nền M0 / M1"),
    ]
    for sub, grp in groups:
        folder = DOCS / sub
        if not folder.exists():
            continue
        for md in sorted(folder.glob("*.md")):
            entries.append((grp, f"docs/{sub}/{md.name}", md, f"../{sub}"))

    out: list[dict[str, str]] = []
    for idx, (grp, rel_path, p, img_base) in enumerate(entries):
        txt = p.read_text(encoding="utf-8", errors="replace")
        title = next((ln.lstrip("# ").strip() for ln in txt.splitlines() if ln.startswith("#")), p.name)
        out.append({
            "id": f"rep-{idx}",
            "group": grp,
            "title": title,
            "filename": p.name,
            "path": rel_path,
            "imgBase": img_base,
            "md": txt,
        })
    return out


def build_portal_html(
    metrics: dict[str, Any],
    wb: dict[str, dict[int, dict[str, str]]],
    runtime_json: dict[str, Any],
    docx_data: dict[str, dict[str, Any]],
    codebase: dict[str, Any],
    search_items: list[dict[str, Any]],
    sums_map: dict[str, str],
    sums_digest: str,
) -> str:
    """Build complete self-contained Studio Workstation HTML for docs/reference/portal.html."""

    def sheet_payload(name: str) -> dict[str, Any]:
        headers, rows = read_sheet_dicts(wb, name)
        return {"headers": headers, "rows": rows}

    # Decisions enriched with classification
    _, raw_dec = read_sheet_dicts(wb, "Decisions")
    decisions_payload = [
        {
            "row": r["_row"],
            "id": r.get("ID", ""),
            "chapter": r.get("Chapter", ""),
            "decision": r.get("Decision", ""),
            "status": r.get("Status", ""),
            "cls": classify_decision(r.get("Status", "")),
        }
        for r in raw_dec
    ]

    # Voice Bible rows (structured lines)
    vb_sheet = wb.get("Voice Bible & Barks", {})
    voice_bible_rows = [
        {"row": rnum, "cells": list(vb_sheet[rnum].values())}
        for rnum in sorted(vb_sheet.keys())
        if vb_sheet[rnum]
    ]

    # Core 01–06 structured blocks for book-grade reading
    short_labels = {
        "01": "GDD",
        "02": "Narrative",
        "03": "World & Arch",
        "04": "Level & CH01–08",
        "05": "Art & Audio",
        "06": "Technical",
    }
    core_reader = {}
    for num, (fname, label) in CORE_DOCX.items():
        d = docx_data[num]
        core_reader[num] = {
            "label": label,
            "short": short_labels.get(num, label.split("·", 1)[-1].strip()),
            "filename": fname,
            "sha256": sums_map.get(fname, ""),
            "mediaCount": d["media_count"],
            "sections": [
                {
                    "heading": s["heading"],
                    "level": s["level"],
                    "blocks": s.get("blocks") or [{"t": "p", "v": c} for c in s.get("chunks", [])],
                }
                for s in d["sections"]
            ],
        }

    # Dialogue lines + barks
    dialogue_lines = [
        {
            "id": l.get("id", ""),
            "chapter": l.get("chapter", ""),
            "speaker": l.get("speaker", ""),
            "mode": l.get("presentationMode", ""),
            "needsVO": bool(l.get("needsVO", False)),
            "runtimeCopy": l.get("runtimeCopy", ""),
            "context": l.get("context", ""),
            "pocketNoteText": l.get("pocketNoteText", ""),
            "stageDirection": l.get("stageDirection", ""),
            "timecodeCard": l.get("timecodeCard", ""),
            "uiAudioRule": l.get("uiAudioRule", ""),
        }
        for l in runtime_json.get("lines", [])
    ]
    barks = runtime_json.get("ambientBarks", [])

    payload = {
        "ssotLabel": "Core v3.6.2 · Campus V2.0 Sync (DEC-WORLD-02)",
        "sumsDigest": sums_digest[:16],
        "metrics": metrics,
        "decisions": decisions_payload,
        "coreReader": core_reader,
        "dialogueLines": dialogue_lines,
        "ambientBarks": barks,
        "voiceBible": voice_bible_rows,
        "uiSpec": runtime_json.get("uiPresentationSpec", {}),
        "sheets": {
            "Chapter gates": sheet_payload("Chapter gates"),
            "Reveal order": sheet_payload("Reveal order"),
            "Events": sheet_payload("Events"),
            "Puzzle specs": sheet_payload("Puzzle specs"),
            "Evidence Specs": sheet_payload("Evidence Specs"),
            "Provenance Matrix": sheet_payload("Provenance Matrix"),
            "Canon Matrix": sheet_payload("Canon Matrix"),
            "Canon checks": sheet_payload("Canon checks"),
            "Plot twists": sheet_payload("Plot twists"),
            "Foreshadowing": sheet_payload("Foreshadowing"),
            "Payoff": sheet_payload("Payoff"),
            "Ending Matrix": sheet_payload("Ending Matrix"),
            "PZ10 Matrix": sheet_payload("PZ10 Matrix"),
            "Patients": sheet_payload("Patients"),
            "Timeline": sheet_payload("Timeline"),
            "Locations": sheet_payload("Locations"),
            "Backlog": sheet_payload("Backlog"),
            "QA": sheet_payload("QA"),
            "Narrative QA": sheet_payload("Narrative QA"),
            "Assets": sheet_payload("Assets"),
        },
        "codebase": codebase,
        "gallery": _collect_visual_gallery(),
        "reports": _collect_rendered_reports(),
        "searchItems": search_items,
    }

    data_js = _safe_json_embed(payload)

    return f"""<!DOCTYPE html>
<html lang="vi">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>Ca trực cuối cùng · Cổng Tra cứu & Điều hành Dự án</title>
<style>
:root {{
  --bg: #090d11;
  --bg-elev: #0f151c;
  --surface: #131b24;
  --surface-2: #192430;
  --surface-3: #213040;
  --glass: rgba(15, 21, 28, 0.84);
  --border: rgba(215, 232, 245, 0.09);
  --border-strong: rgba(215, 232, 245, 0.17);
  --text: #ebf1f6;
  --text-2: #b9c7d6;
  --muted: #7f92a6;
  --accent: #4ec4bc;
  --accent-hi: #73dcd4;
  --accent-soft: rgba(78, 196, 188, 0.13);
  --accent-border: rgba(78, 196, 188, 0.36);
  --amber: #e8b04f;
  --amber-soft: rgba(232, 176, 79, 0.14);
  --amber-border: rgba(232, 176, 79, 0.42);
  --ok: #58c97a;
  --ok-soft: rgba(88, 201, 122, 0.14);
  --ok-border: rgba(88, 201, 122, 0.38);
  --violet: #a78bfa;
  --violet-soft: rgba(167, 139, 250, 0.14);
  --violet-border: rgba(167, 139, 250, 0.38);
  --danger: #e4717a;
  --danger-soft: rgba(228, 113, 122, 0.14);
  --shadow-sm: 0 2px 10px rgba(0, 0, 0, 0.28);
  --shadow-lg: 0 20px 56px rgba(0, 0, 0, 0.56);
  --radius: 12px;
  --radius-sm: 8px;
  --font: "Be Vietnam Pro", "Segoe UI Variable Text", "Segoe UI", system-ui, -apple-system, sans-serif;
  --serif: "Cambria", "Georgia", "Times New Roman", serif;
  --mono: "Cascadia Code", "JetBrains Mono", Consolas, ui-monospace, monospace;
  --reader-size: 15px;
}}

body.light {{
  --bg: #f3efe6;
  --bg-elev: #faf7f0;
  --surface: #fffdf8;
  --surface-2: #f4efe4;
  --surface-3: #e8e0d1;
  --glass: rgba(250, 247, 240, 0.88);
  --border: rgba(34, 42, 52, 0.10);
  --border-strong: rgba(34, 42, 52, 0.20);
  --text: #18212b;
  --text-2: #364352;
  --muted: #657485;
  --accent: #14766f;
  --accent-hi: #0f5f59;
  --accent-soft: rgba(20, 118, 111, 0.10);
  --accent-border: rgba(20, 118, 111, 0.34);
  --amber: #9e6305;
  --amber-soft: rgba(180, 118, 14, 0.12);
  --amber-border: rgba(180, 118, 14, 0.38);
  --ok: #18793a;
  --ok-soft: rgba(24, 121, 58, 0.10);
  --ok-border: rgba(24, 121, 58, 0.34);
  --violet: #5a3bc2;
  --violet-soft: rgba(90, 59, 194, 0.10);
  --violet-border: rgba(90, 59, 194, 0.32);
  --danger: #b52c38;
  --danger-soft: rgba(181, 44, 56, 0.10);
  --shadow-sm: 0 2px 10px rgba(28, 34, 42, 0.06);
  --shadow-lg: 0 22px 54px rgba(24, 30, 38, 0.18);
}}

* {{ box-sizing: border-box; }}
html, body {{
  margin: 0; padding: 0;
  background: var(--bg);
  color: var(--text);
  font-family: var(--font);
  font-size: 14px;
  line-height: 1.6;
  -webkit-font-smoothing: antialiased;
}}
body::before {{
  content: "";
  position: fixed; inset: 0; pointer-events: none; z-index: 0;
  background:
    radial-gradient(900px 420px at 82% -10%, rgba(78, 196, 188, 0.08), transparent 65%),
    radial-gradient(760px 380px at 14% -8%, rgba(232, 176, 79, 0.06), transparent 62%);
}}
body.light::before {{
  background:
    radial-gradient(900px 420px at 84% -10%, rgba(20, 118, 111, 0.06), transparent 65%),
    radial-gradient(760px 380px at 12% -8%, rgba(180, 118, 14, 0.05), transparent 62%);
}}

::-webkit-scrollbar {{ width: 8px; height: 8px; }}
::-webkit-scrollbar-track {{ background: transparent; }}
::-webkit-scrollbar-thumb {{ background: var(--border-strong); border-radius: 99px; }}
::-webkit-scrollbar-thumb:hover {{ background: var(--muted); }}

a {{ color: var(--accent); text-decoration: none; }}
a:hover {{ color: var(--accent-hi); text-decoration: underline; }}
code {{
  font-family: var(--mono); font-size: 12px;
  background: var(--surface-2); border: 1px solid var(--border);
  padding: 1px 6px; border-radius: 5px; color: var(--text);
}}
pre {{
  background: var(--bg-elev); border: 1px solid var(--border);
  padding: 14px 16px; border-radius: var(--radius-sm);
  overflow-x: auto; font-family: var(--mono); font-size: 12.2px;
  line-height: 1.65; color: var(--text-2); margin: 10px 0;
}}
pre code {{ background: none; border: none; padding: 0; font-size: inherit; }}

/* App Shell */
.shell {{ position: relative; z-index: 1; display: grid; grid-template-columns: 264px minmax(0, 1fr); min-height: 100vh; }}

/* Sidebar */
.sidebar {{
  background: var(--bg-elev);
  border-right: 1px solid var(--border);
  position: sticky; top: 0; height: 100vh;
  display: flex; flex-direction: column;
  padding: 18px 14px 14px;
  overflow-y: auto;
}}
.brand {{
  display: flex; align-items: center; gap: 11px;
  padding: 2px 6px 16px; margin-bottom: 10px;
  border-bottom: 1px solid var(--border);
}}
.brand-mark {{
  width: 38px; height: 38px; border-radius: 10px; flex-shrink: 0;
  background: linear-gradient(145deg, rgba(78,196,188,0.22), rgba(232,176,79,0.16));
  border: 1px solid var(--accent-border);
  display: grid; place-items: center; color: var(--accent);
}}
.brand-text .eyebrow {{ font-size: 10px; letter-spacing: 0.14em; text-transform: uppercase; color: var(--amber); font-weight: 700; }}
.brand-text h1 {{ font-size: 15.5px; margin: 1px 0 0; font-weight: 700; letter-spacing: -0.01em; }}
.brand-text .sub {{ font-size: 11px; color: var(--muted); }}

.nav-group {{ margin-bottom: 14px; }}
.nav-label {{
  font-size: 10.5px; font-weight: 700; letter-spacing: 0.11em;
  text-transform: uppercase; color: var(--muted);
  padding: 0 10px 6px;
}}
.nav-btn {{
  display: flex; align-items: center; gap: 9px; width: 100%;
  background: transparent; border: 1px solid transparent;
  color: var(--text-2); padding: 8.5px 10px; border-radius: 9px;
  cursor: pointer; font-size: 13px; font-weight: 500; text-align: left;
  transition: background .14s, color .14s, border-color .14s;
  margin-bottom: 2px;
}}
.nav-btn svg {{ width: 16px; height: 16px; flex-shrink: 0; opacity: 0.78; }}
.nav-btn:hover {{ background: var(--surface); color: var(--text); }}
.nav-btn.active {{
  background: var(--accent-soft);
  border-color: var(--accent-border);
  color: var(--accent-hi);
  font-weight: 600;
}}
.nav-btn.active svg {{ opacity: 1; color: var(--accent); }}
.nav-btn span:first-of-type {{ white-space: nowrap; overflow: hidden; text-overflow: ellipsis; min-width: 0; }}
.nav-btn .cnt {{
  margin-left: auto; font-size: 11px; font-family: var(--mono);
  padding: 1px 7px; border-radius: 99px; flex-shrink: 0; white-space: nowrap;
  background: var(--surface-2); color: var(--muted);
}}
.nav-btn.active .cnt {{ background: var(--accent); color: #071315; font-weight: 700; }}
.nav-btn .cnt.warn {{ background: var(--amber-soft); color: var(--amber); border: 1px solid var(--amber-border); }}

.pin-box {{
  margin-top: 6px; padding-top: 12px; border-top: 1px solid var(--border);
}}
.pin-item {{
  display: flex; align-items: center; justify-content: space-between; gap: 6px;
  padding: 5px 8px; border-radius: 7px; font-size: 12px; color: var(--text-2);
  cursor: pointer;
}}
.pin-item:hover {{ background: var(--surface); color: var(--text); }}
.pin-del {{ background: none; border: none; color: var(--muted); cursor: pointer; padding: 0 4px; font-size: 13px; }}
.pin-del:hover {{ color: var(--danger); }}

.sidebar-foot {{
  margin-top: auto; padding-top: 12px; border-top: 1px solid var(--border);
  font-size: 11px; color: var(--muted); display: flex; flex-direction: column; gap: 6px;
}}
.ssot-chip {{
  display: flex; align-items: center; gap: 7px;
  padding: 7px 9px; border-radius: 8px;
  background: var(--ok-soft); border: 1px solid var(--ok-border);
  color: var(--ok); font-size: 11.5px; font-weight: 600;
}}

/* Main Column */
.content-col {{ display: flex; flex-direction: column; min-width: 0; }}

/* Sticky Topbar */
.topbar {{
  position: sticky; top: 0; z-index: 30;
  height: 60px; padding: 0 28px;
  background: var(--glass);
  backdrop-filter: blur(14px); -webkit-backdrop-filter: blur(14px);
  border-bottom: 1px solid var(--border);
  display: flex; align-items: center; gap: 16px;
}}
.crumb {{ display: flex; align-items: center; gap: 8px; font-size: 13.5px; font-weight: 600; white-space: nowrap; }}
.crumb .sep {{ color: var(--muted); font-weight: 400; }}
.crumb .sub {{ color: var(--muted); font-weight: 400; font-size: 12.5px; }}

.cmd-trigger {{
  flex: 1; max-width: 480px; margin: 0 auto;
  display: flex; align-items: center; gap: 10px;
  background: var(--surface); border: 1px solid var(--border-strong);
  color: var(--muted); padding: 8px 12px; border-radius: 10px;
  cursor: pointer; font-size: 13px; transition: border-color .14s, box-shadow .14s;
}}
.cmd-trigger:hover {{ border-color: var(--accent); color: var(--text-2); box-shadow: 0 0 0 3px var(--accent-soft); }}
.cmd-trigger svg {{ width: 15px; height: 15px; flex-shrink: 0; color: var(--accent); }}
.cmd-trigger .k {{
  margin-left: auto; font-family: var(--mono); font-size: 11px;
  background: var(--surface-2); border: 1px solid var(--border);
  padding: 1px 6px; border-radius: 5px; color: var(--muted);
}}

.top-actions {{ display: flex; align-items: center; gap: 8px; }}
.icon-btn {{
  display: inline-flex; align-items: center; gap: 6px;
  background: var(--surface); border: 1px solid var(--border);
  color: var(--text-2); padding: 7px 11px; border-radius: 8px;
  cursor: pointer; font-size: 12.5px; font-weight: 500;
  transition: all .12s;
}}
.icon-btn:hover {{ border-color: var(--accent); color: var(--text); background: var(--surface-2); }}
.icon-btn svg {{ width: 15px; height: 15px; }}

/* Main Workspace */
.stage {{ padding: 24px 28px 56px; max-width: 1440px; width: 100%; margin: 0 auto; }}
.panel {{ display: none; animation: fadeIn .16s ease; }}
.panel.active {{ display: block; }}
@keyframes fadeIn {{ from {{ opacity: 0; transform: translateY(4px); }} to {{ opacity: 1; transform: translateY(0); }} }}

/* Hero Banner */
.hero {{
  position: relative; overflow: hidden;
  background: linear-gradient(135deg, var(--surface) 0%, var(--surface-2) 100%);
  border: 1px solid var(--border-strong);
  border-radius: 16px;
  padding: 26px 28px;
  margin-bottom: 20px;
  box-shadow: var(--shadow-sm);
}}
.hero::after {{
  content: ""; position: absolute; right: -40px; top: -40px; width: 320px; height: 320px;
  background: radial-gradient(circle, rgba(78,196,188,0.16), transparent 68%);
  pointer-events: none;
}}
.hero-top {{ display: flex; justify-content: space-between; gap: 18px; align-items: flex-start; flex-wrap: wrap; position: relative; z-index: 1; }}
.hero-kicker {{ font-size: 11px; font-weight: 700; letter-spacing: 0.14em; text-transform: uppercase; color: var(--accent); margin-bottom: 6px; }}
.hero h2 {{ margin: 0; font-size: 26px; font-weight: 750; letter-spacing: -0.02em; line-height: 1.2; }}
.hero h2 span {{ font-family: var(--serif); font-weight: 400; font-style: italic; color: var(--text-2); font-size: 20px; margin-left: 8px; }}
.hero-desc {{ margin: 8px 0 0; color: var(--text-2); max-width: 720px; font-size: 13.8px; }}
.hero-cta {{ display: flex; gap: 8px; flex-wrap: wrap; margin-top: 16px; }}
.btn-primary {{
  display: inline-flex; align-items: center; gap: 7px;
  background: var(--accent); color: #071416; border: 1px solid var(--accent);
  padding: 8.5px 15px; border-radius: 9px; font-weight: 700; font-size: 13px; cursor: pointer;
  transition: transform .1s, filter .12s;
}}
.btn-primary:hover {{ filter: brightness(1.08); transform: translateY(-1px); }}
.btn-ghost {{
  display: inline-flex; align-items: center; gap: 7px;
  background: var(--surface); color: var(--text); border: 1px solid var(--border-strong);
  padding: 8.5px 14px; border-radius: 9px; font-weight: 600; font-size: 13px; cursor: pointer;
}}
.btn-ghost:hover {{ border-color: var(--accent); color: var(--accent-hi); }}
.hero-meta {{ display: flex; flex-direction: column; gap: 6px; align-items: flex-end; }}

/* Pills & Entity Chips */
.pill {{
  display: inline-flex; align-items: center; gap: 5px;
  padding: 3px 9px; border-radius: 99px; font-size: 11.5px; font-weight: 600;
  border: 1px solid var(--border-strong); background: var(--surface-2); color: var(--text-2);
  white-space: nowrap;
}}
.pill.ok {{ background: var(--ok-soft); border-color: var(--ok-border); color: var(--ok); }}
.pill.amber {{ background: var(--amber-soft); border-color: var(--amber-border); color: var(--amber); }}
.pill.accent {{ background: var(--accent-soft); border-color: var(--accent-border); color: var(--accent-hi); }}
.pill.violet {{ background: var(--violet-soft); border-color: var(--violet-border); color: var(--violet); }}
.pill.danger {{ background: var(--danger-soft); border-color: rgba(228,113,122,0.4); color: var(--danger); }}

.echip {{
  display: inline-flex; align-items: center; gap: 3px;
  font-family: var(--mono); font-size: 11.5px; font-weight: 600;
  padding: 1px 6px; border-radius: 5px;
  background: var(--accent-soft); color: var(--accent-hi);
  border: 1px solid var(--accent-border);
  cursor: pointer; transition: all .12s; vertical-align: baseline;
}}
.echip:hover {{ background: var(--accent); color: #071416; text-decoration: none; }}

/* Grids & Cards */
.grid {{ display: grid; gap: 16px; }}
.grid-2 {{ grid-template-columns: repeat(auto-fit, minmax(400px, 1fr)); }}
.grid-3 {{ grid-template-columns: repeat(auto-fit, minmax(290px, 1fr)); }}
.grid-4 {{ grid-template-columns: repeat(auto-fit, minmax(220px, 1fr)); }}

.card {{
  background: var(--surface);
  border: 1px solid var(--border);
  border-radius: var(--radius);
  padding: 18px 20px;
  box-shadow: var(--shadow-sm);
}}
.card-head {{
  display: flex; align-items: center; justify-content: space-between; gap: 10px;
  margin-bottom: 12px; flex-wrap: wrap;
}}
.card-head h3 {{ margin: 0; font-size: 15px; font-weight: 700; display: flex; align-items: center; gap: 8px; }}
.sec-title {{ font-size: 13px; text-transform: uppercase; letter-spacing: 0.1em; color: var(--muted); font-weight: 700; margin: 22px 0 10px; display: flex; align-items: center; justify-content: space-between; }}

/* Action Required Strip */
.action-card {{
  background: linear-gradient(90deg, var(--amber-soft), var(--surface) 45%);
  border: 1px solid var(--amber-border);
  border-left: 4px solid var(--amber);
  border-radius: var(--radius);
  padding: 16px 20px;
  margin-bottom: 20px;
}}
.action-grid {{ display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 10px; margin-top: 12px; }}
@media (max-width: 780px) {{ .action-grid {{ grid-template-columns: 1fr; }} }}
.action-item {{
  background: var(--surface); border: 1px solid var(--border);
  border-radius: 9px; padding: 11px 13px;
  display: flex; flex-direction: column; gap: 6px;
  transition: border-color .14s;
}}
.action-item:hover {{ border-color: var(--amber); }}
.action-item .top {{ display: flex; align-items: center; justify-content: space-between; gap: 8px; }}
.action-item .desc {{ font-size: 12.5px; color: var(--text-2); line-height: 1.45; }}
.action-item .foot {{ display: flex; gap: 6px; margin-top: auto; padding-top: 4px; }}
.mini-btn {{
  background: var(--surface-2); border: 1px solid var(--border-strong); color: var(--text-2);
  padding: 4px 9px; border-radius: 6px; font-size: 11.5px; font-weight: 600; cursor: pointer;
}}
.mini-btn:hover {{ border-color: var(--accent); color: var(--accent-hi); }}

/* SVG Ring Charts */
.ring-card {{ display: flex; align-items: center; gap: 18px; }}
.ring-svg {{ width: 92px; height: 92px; flex-shrink: 0; }}
.ring-legend {{ flex: 1; display: flex; flex-direction: column; gap: 5px; font-size: 12.5px; }}
.ring-row {{ display: flex; align-items: center; justify-content: space-between; gap: 8px; }}
.ring-dot {{ width: 9px; height: 9px; border-radius: 3px; display: inline-block; margin-right: 6px; }}

/* 8-Chapter Timeline Strip */
.ch-strip {{ display: grid; grid-template-columns: repeat(auto-fit, minmax(140px, 1fr)); gap: 10px; }}
.ch-node {{
  background: var(--surface); border: 1px solid var(--border);
  border-radius: 10px; padding: 12px; cursor: pointer;
  transition: transform .12s, border-color .12s, background .12s;
  display: flex; flex-direction: column; gap: 5px;
}}
.ch-node:hover {{ transform: translateY(-2px); border-color: var(--accent); background: var(--surface-2); }}
.ch-node .act {{ font-size: 10px; font-weight: 700; letter-spacing: 0.08em; text-transform: uppercase; color: var(--muted); }}
.ch-node .code {{ font-family: var(--mono); font-size: 16px; font-weight: 800; color: var(--accent-hi); }}
.ch-node .mins {{ font-size: 11.5px; color: var(--text-2); }}
.ch-node .mini-bar {{ height: 4px; background: var(--surface-3); border-radius: 99px; overflow: hidden; margin-top: 4px; }}
.ch-node .mini-bar > div {{ height: 100%; background: var(--accent); }}

/* Progress Bars */
.prog-track {{ height: 8px; background: var(--surface-3); border-radius: 99px; overflow: hidden; margin: 8px 0; }}
.prog-fill {{ height: 100%; border-radius: 99px; background: linear-gradient(90deg, var(--accent), var(--accent-hi)); }}
.prog-fill.done {{ background: linear-gradient(90deg, var(--ok), #7ae097); }}

/* Tables */
.table-wrap {{
  overflow: auto; max-height: 66vh;
  border: 1px solid var(--border); border-radius: 10px;
  background: var(--surface);
}}
table {{ width: 100%; border-collapse: collapse; font-size: 13px; }}
th, td {{ padding: 10px 12px; border-bottom: 1px solid var(--border); text-align: left; vertical-align: top; }}
th {{
  background: var(--surface-2); font-size: 11px; font-weight: 700;
  text-transform: uppercase; letter-spacing: 0.06em; color: var(--muted);
  position: sticky; top: 0; z-index: 2;
}}
tbody tr:hover td {{ background: rgba(78, 196, 188, 0.045); }}

/* Sub-tabs & Filter bars */
.subtabs {{ display: flex; gap: 6px; flex-wrap: wrap; margin-bottom: 14px; }}
.stab {{
  background: var(--surface); border: 1px solid var(--border);
  color: var(--text-2); padding: 7px 13px; border-radius: 8px;
  cursor: pointer; font-size: 12.8px; font-weight: 600; transition: all .12s;
}}
.stab:hover {{ border-color: var(--accent); color: var(--text); }}
.stab.active {{ background: var(--accent); color: #071416; border-color: var(--accent); }}

.filter-bar {{
  display: flex; gap: 8px; flex-wrap: wrap; align-items: center;
  margin-bottom: 14px; padding: 10px 12px;
  background: var(--surface-2); border: 1px solid var(--border); border-radius: 10px;
}}
.filter-bar input, .filter-bar select {{
  background: var(--surface); border: 1px solid var(--border-strong);
  color: var(--text); padding: 7.5px 11px; border-radius: 7px;
  font-size: 13px; outline: none; font-family: var(--font);
}}
.filter-bar input:focus, .filter-bar select:focus {{ border-color: var(--accent); box-shadow: 0 0 0 3px var(--accent-soft); }}

/* Book-grade Core Reader & Rendered Markdown Reader */
.reader-shell {{ display: grid; grid-template-columns: 280px minmax(0, 1fr); gap: 18px; align-items: start; }}
.toc-box {{
  background: var(--surface); border: 1px solid var(--border);
  border-radius: var(--radius); padding: 14px;
  position: sticky; top: 76px; max-height: calc(100vh - 96px);
  display: flex; flex-direction: column;
}}
.toc-list {{ overflow-y: auto; margin-top: 8px; flex: 1; }}
.toc-link {{
  display: block; padding: 5px 8px; border-radius: 6px;
  font-size: 12.4px; color: var(--muted); text-decoration: none;
  border-left: 2px solid transparent; transition: all .1s;
}}
.toc-link:hover {{ background: var(--surface-2); color: var(--text); text-decoration: none; }}
.toc-link.active {{ background: var(--accent-soft); color: var(--accent-hi); border-left-color: var(--accent); font-weight: 600; }}
.toc-link.l1 {{ color: var(--text); font-weight: 600; margin-top: 5px; }}
.toc-link.l2 {{ padding-left: 16px; }}
.toc-link.l3, .toc-link.l4 {{ padding-left: 26px; font-size: 11.8px; }}

.article-box {{
  background: var(--surface); border: 1px solid var(--border);
  border-radius: var(--radius); padding: 26px 34px 40px;
  box-shadow: var(--shadow-sm);
  font-size: var(--reader-size); line-height: 1.72;
}}
.article-inner {{ max-width: 82ch; margin: 0 auto; }}
.article-sec {{ padding-bottom: 18px; margin-bottom: 22px; border-bottom: 1px solid var(--border); scroll-margin-top: 84px; }}
.article-sec:last-child {{ border-bottom: none; }}
.sec-h {{
  display: flex; align-items: center; justify-content: space-between; gap: 10px;
  margin: 0 0 10px;
}}
.sec-h h2 {{ margin: 0; font-size: 1.32em; color: var(--text); letter-spacing: -0.015em; }}
.sec-h h3 {{ margin: 0; font-size: 1.12em; color: var(--accent-hi); }}
.sec-h h4 {{ margin: 0; font-size: 1.02em; color: var(--amber); }}
.sec-tools {{ display: flex; gap: 5px; opacity: 0.45; transition: opacity .14s; }}
.article-sec:hover .sec-tools {{ opacity: 1; }}
.article-box p {{ margin: 8px 0; color: var(--text-2); }}
.article-box ul {{ margin: 8px 0 12px; padding-left: 22px; color: var(--text-2); }}
.article-box li {{ margin: 4px 0; }}
.article-box table {{ margin: 14px 0; border: 1px solid var(--border); border-radius: 8px; overflow: hidden; font-size: 0.9em; }}
.article-box th {{ position: static; }}
.article-box blockquote {{
  margin: 12px 0; padding: 11px 15px; border-radius: 8px;
  border-left: 3px solid var(--accent); background: var(--accent-soft); color: var(--text);
}}
.article-box blockquote.warn {{ border-left-color: var(--amber); background: var(--amber-soft); }}
.article-box img {{ max-width: 100%; border-radius: 8px; border: 1px solid var(--border); cursor: zoom-in; margin: 8px 0; }}

/* Dialogue Script Cards */
.dl-card {{
  background: var(--surface); border: 1px solid var(--border);
  border-radius: 10px; padding: 13px 16px; margin-bottom: 9px;
  display: grid; grid-template-columns: 165px minmax(0, 1fr); gap: 14px;
  transition: border-color .12s;
}}
.dl-card:hover {{ border-color: var(--border-strong); }}
.dl-card.silent {{ border-left: 3px solid var(--accent); background: linear-gradient(90deg, var(--accent-soft), var(--surface) 28%); }}
.dl-card.vo {{ border-left: 3px solid var(--amber); }}
.dl-card.journal {{ border-left: 3px solid var(--violet); }}
.dl-copy {{ font-size: 14.5px; color: var(--text); line-height: 1.55; }}
.dl-copy.thought {{ font-family: var(--serif); font-style: italic; font-size: 15.5px; color: #f4f1e8; }}
body.light .dl-copy.thought {{ color: #2b3440; }}
.dl-meta {{ font-size: 12px; color: var(--muted); margin-top: 6px; display: flex; flex-direction: column; gap: 3px; }}

/* Gallery Cards */
.gal-card {{
  background: var(--surface); border: 1px solid var(--border);
  border-radius: var(--radius); overflow: hidden; cursor: zoom-in;
  transition: transform .14s, border-color .14s, box-shadow .14s;
}}
.gal-card:hover {{ transform: translateY(-3px); border-color: var(--accent); box-shadow: var(--shadow-sm); }}
.gal-thumb {{ position: relative; aspect-ratio: 16 / 10; background: #050709; overflow: hidden; }}
.gal-thumb.plan {{ background: #f7f5ef; padding: 8px; }}
.gal-thumb img {{ width: 100%; height: 100%; object-fit: cover; display: block; transition: transform .25s; }}
.gal-thumb.plan img {{ object-fit: contain; }}
.gal-card:hover .gal-thumb img {{ transform: scale(1.03); }}
.gal-tag {{
  position: absolute; top: 9px; left: 9px;
  background: rgba(9, 13, 17, 0.78); backdrop-filter: blur(6px);
  color: #e8edf2; border: 1px solid rgba(255,255,255,0.14);
  font-size: 10.5px; font-weight: 700; padding: 2px 8px; border-radius: 99px;
}}
.gal-cap {{ padding: 12px 14px; }}
.gal-cap .t {{ font-weight: 650; font-size: 13.2px; line-height: 1.35; }}
.gal-cap .p {{ font-size: 11.2px; color: var(--muted); font-family: var(--mono); margin-top: 4px; }}

/* Command Palette Modal (Ctrl+K) */
.modal-backdrop {{
  position: fixed; inset: 0; z-index: 200;
  background: rgba(5, 8, 12, 0.72); backdrop-filter: blur(6px);
  display: none; align-items: flex-start; justify-content: center;
  padding: 9vh 16px 24px;
}}
.modal-backdrop.open {{ display: flex; }}
.cmd-modal {{
  width: min(760px, 100%);
  background: var(--bg-elev); border: 1px solid var(--border-strong);
  border-radius: 14px; box-shadow: var(--shadow-lg);
  overflow: hidden; display: flex; flex-direction: column; max-height: 76vh;
}}
.cmd-input-row {{
  display: flex; align-items: center; gap: 10px;
  padding: 13px 16px; border-bottom: 1px solid var(--border);
}}
.cmd-input-row input {{
  flex: 1; background: transparent; border: none; outline: none;
  color: var(--text); font-size: 15px; font-family: var(--font);
}}
.cmd-cats {{
  display: flex; gap: 5px; flex-wrap: wrap;
  padding: 8px 14px; border-bottom: 1px solid var(--border); background: var(--surface);
}}
.cmd-cat {{
  background: transparent; border: 1px solid var(--border); color: var(--muted);
  padding: 3px 9px; border-radius: 99px; font-size: 11.5px; cursor: pointer; font-weight: 600;
}}
.cmd-cat.active {{ background: var(--accent-soft); border-color: var(--accent-border); color: var(--accent-hi); }}
.cmd-list {{ overflow-y: auto; padding: 8px; flex: 1; }}
.cmd-item {{
  padding: 10px 12px; border-radius: 9px; cursor: pointer;
  border: 1px solid transparent; margin-bottom: 4px;
}}
.cmd-item:hover, .cmd-item.sel {{ background: var(--surface-2); border-color: var(--accent-border); }}
.cmd-item .top {{ display: flex; align-items: center; gap: 8px; margin-bottom: 3px; flex-wrap: nowrap; }}
.cmd-item .tit {{ font-weight: 700; font-size: 13.5px; flex: 1; min-width: 0; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }}
.cmd-item .top code {{ flex-shrink: 0; max-width: 220px; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }}
.cmd-item .snip {{ font-size: 12px; color: var(--muted); }}
.cmd-foot {{
  padding: 8px 14px; border-top: 1px solid var(--border);
  font-size: 11.5px; color: var(--muted); display: flex; justify-content: space-between;
  background: var(--surface);
}}
mark {{ background: var(--amber-soft); color: var(--amber); padding: 0 2px; border-radius: 3px; font-weight: 600; }}

/* 360° Entity Dossier Slide-Over Drawer */
.drawer-backdrop {{
  position: fixed; inset: 0; z-index: 180;
  background: rgba(5, 8, 12, 0.52); backdrop-filter: blur(3px);
  display: none; justify-content: flex-end;
}}
.drawer-backdrop.open {{ display: flex; }}
.drawer {{
  width: min(640px, 96vw); height: 100vh;
  background: var(--bg-elev); border-left: 1px solid var(--border-strong);
  box-shadow: var(--shadow-lg); display: flex; flex-direction: column;
  animation: slideIn .18s ease;
}}
@keyframes slideIn {{ from {{ transform: translateX(36px); opacity: 0.6; }} to {{ transform: translateX(0); opacity: 1; }} }}
.drawer-head {{
  padding: 16px 20px; border-bottom: 1px solid var(--border);
  display: flex; align-items: center; justify-content: space-between; gap: 10px;
  background: var(--surface);
}}
.drawer-body {{ padding: 18px 20px 36px; overflow-y: auto; flex: 1; }}
.drawer-sec {{ margin-bottom: 18px; }}
.drawer-sec h4 {{
  margin: 0 0 8px; font-size: 11.5px; text-transform: uppercase;
  letter-spacing: 0.09em; color: var(--accent); font-weight: 700;
  display: flex; align-items: center; justify-content: space-between;
}}
.drawer-row {{
  background: var(--surface); border: 1px solid var(--border);
  border-radius: 8px; padding: 9px 12px; margin-bottom: 6px; font-size: 12.8px;
  overflow-wrap: anywhere;
}}
.drawer .pill, td .pill {{ white-space: normal; line-height: 1.35; max-width: 100%; }}

/* Pro Lightbox */
.lightbox {{
  position: fixed; inset: 0; z-index: 250;
  background: rgba(5, 8, 12, 0.94); backdrop-filter: blur(8px);
  display: none; flex-direction: column; align-items: center; justify-content: center;
  padding: 20px;
}}
.lightbox.open {{ display: flex; }}
.lb-stage {{
  flex: 1; width: 100%; display: flex; align-items: center; justify-content: center;
  overflow: auto; position: relative;
}}
.lb-stage img {{
  max-width: 92vw; max-height: 80vh; border-radius: 8px;
  border: 1px solid rgba(255,255,255,0.16); transition: transform .18s;
}}
.lb-stage img.zoom1 {{ max-width: none; max-height: none; transform: scale(1); cursor: zoom-out; }}
.lb-bar {{
  width: min(1040px, 100%); margin-top: 12px;
  display: flex; align-items: center; justify-content: space-between; gap: 12px; flex-wrap: wrap;
  background: rgba(19, 27, 36, 0.9); border: 1px solid rgba(255,255,255,0.12);
  padding: 10px 16px; border-radius: 10px; color: #eef3f8; font-size: 13px;
}}
.lb-bar button {{
  background: rgba(255,255,255,0.08); color: #eef3f8;
  border: 1px solid rgba(255,255,255,0.16); padding: 6px 12px;
  border-radius: 7px; cursor: pointer; font-size: 12.5px; font-weight: 600;
}}
.lb-bar button:hover {{ background: var(--accent); color: #071416; border-color: var(--accent); }}

/* Toast */
.toast {{
  position: fixed; bottom: 22px; right: 24px; z-index: 300;
  background: var(--surface-2); color: var(--text);
  border: 1px solid var(--accent-border); box-shadow: var(--shadow-lg);
  padding: 10px 16px; border-radius: 10px; font-size: 13px; font-weight: 600;
  opacity: 0; transform: translateY(10px); pointer-events: none; transition: all .18s;
}}
.toast.show {{ opacity: 1; transform: translateY(0); }}

@media (max-width: 1020px) {{
  .shell {{ grid-template-columns: 1fr; }}
  .sidebar {{ position: static; height: auto; }}
  .reader-shell {{ grid-template-columns: 1fr; }}
  .toc-box {{ position: static; max-height: 260px; }}
  .dl-card {{ grid-template-columns: 1fr; }}
  .topbar {{ padding: 0 14px; }}
  .stage {{ padding: 16px 14px 40px; }}
  .article-box {{ padding: 18px 16px; }}
}}
</style>
</head>
<body>
<div class="shell">
  <aside class="sidebar">
    <div class="brand">
      <div class="brand-mark" aria-hidden="true">
        <svg viewBox="0 0 24 24" width="21" height="21" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round">
          <rect x="3" y="3" width="18" height="18" rx="3"/>
          <path d="M12 7v10M7 12h10"/>
        </svg>
      </div>
      <div class="brand-text">
        <div class="eyebrow">An Sinh Studio Hub</div>
        <h1>Ca trực cuối cùng</h1>
        <div class="sub">Core v3.6.2 · Campus V2.0</div>
      </div>
    </div>

    <div class="nav-group">
      <div class="nav-label">Điều hành Dự án</div>
      <button class="nav-btn active" data-tab="overview">
        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><rect x="3" y="3" width="7" height="9" rx="1.5"/><rect x="14" y="3" width="7" height="5" rx="1.5"/><rect x="14" y="12" width="7" height="9" rx="1.5"/><rect x="3" y="16" width="7" height="5" rx="1.5"/></svg>
        <span>Tổng quan & Cổng duyệt</span>
        <span class="cnt warn" id="nbPending">0</span>
      </button>
      <button class="nav-btn" data-tab="chapters">
        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M3 6h18M3 12h18M3 18h12"/><circle cx="19" cy="18" r="2"/></svg>
        <span>Bản đồ 8 Chương</span>
        <span class="cnt">CH01–08</span>
      </button>
      <button class="nav-btn" data-tab="canon">
        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z"/></svg>
        <span>Quyết định & Canon</span>
        <span class="cnt" id="nbDec">77</span>
      </button>
    </div>

    <div class="nav-group">
      <div class="nav-label">Hồ sơ Thiết kế & Nội dung</div>
      <button class="nav-btn" data-tab="reader">
        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M4 19.5A2.5 2.5 0 0 1 6.5 17H20"/><path d="M6.5 2H20v20H6.5A2.5 2.5 0 0 1 4 19.5v-15A2.5 2.5 0 0 1 6.5 2z"/></svg>
        <span>Thư viện Core 01–06</span>
        <span class="cnt">6</span>
      </button>
      <button class="nav-btn" data-tab="dialogue">
        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M21 15a2 2 0 0 1-2 2H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2z"/></svg>
        <span>Thoại & Voice Bible</span>
        <span class="cnt" id="nbDl">143</span>
      </button>
      <button class="nav-btn" data-tab="reports">
        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"/><polyline points="14 2 14 8 20 8"/><line x1="16" y1="13" x2="8" y2="13"/><line x1="16" y1="17" x2="8" y2="17"/></svg>
        <span>Cổng Mở & Báo cáo</span>
        <span class="cnt" id="nbRep">0</span>
      </button>
    </div>

    <div class="nav-group">
      <div class="nav-label">Kiểm chứng & Kỹ thuật</div>
      <button class="nav-btn" data-tab="visuals">
        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><rect x="3" y="3" width="18" height="18" rx="2"/><circle cx="8.5" cy="8.5" r="1.5"/><polyline points="21 15 16 10 5 21"/></svg>
        <span>Bản vẽ 2D & Đối chiếu</span>
        <span class="cnt" id="nbVis">0</span>
      </button>
      <button class="nav-btn" data-tab="production">
        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><polyline points="16 18 22 12 16 6"/><polyline points="8 6 2 12 8 18"/></svg>
        <span>Backlog, QA & Mã nguồn</span>
        <span class="cnt" id="nbTask">100</span>
      </button>
    </div>

    <div class="pin-box" id="pinSection" style="display:none">
      <div class="nav-label">Ghim của bạn</div>
      <div id="pinList"></div>
    </div>

    <div class="sidebar-foot">
      <div class="ssot-chip" title="11/11 tệp Tầng 1 khớp SHA256SUMS.txt">
        <svg viewBox="0 0 24 24" width="14" height="14" fill="none" stroke="currentColor" stroke-width="2.5"><polyline points="20 6 9 17 4 12"/></svg>
        <span>SSoT Khóa · <span id="footHash"></span></span>
      </div>
      <div style="white-space:nowrap;overflow:hidden;text-overflow:ellipsis">100% Offline · Read-Only SSoT Mirror</div>
    </div>
  </aside>

  <div class="content-col">
    <header class="topbar">
      <div class="crumb">
        <span id="crumbTitle">Tổng quan & Cổng duyệt</span>
        <span class="sep">/</span>
        <span class="sub" id="crumbSub">Core v3.6.2 · DEC-WORLD-02</span>
      </div>
      <button class="cmd-trigger" id="openCmdBtn" title="Tìm kiếm toàn dự án (Ctrl+K hoặc /)">
        <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="11" cy="11" r="8"/><line x1="21" y1="21" x2="16.65" y2="16.65"/></svg>
        <span>Tìm nhanh ID, thoại, canon, quyết định, báo cáo…</span>
        <span class="k">Ctrl+K</span>
      </button>
      <div class="top-actions">
        <button class="icon-btn" id="themeBtn" title="Chuyển chế độ Tối / Giấy sáng">
          <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="12" cy="12" r="5"/><line x1="12" y1="1" x2="12" y2="3"/><line x1="12" y1="21" x2="12" y2="23"/><line x1="4.22" y1="4.22" x2="5.64" y2="5.64"/><line x1="18.36" y1="18.36" x2="19.78" y2="19.78"/><line x1="1" y1="12" x2="3" y2="12"/><line x1="21" y1="12" x2="23" y2="12"/></svg>
          <span id="themeLbl">Giấy sáng</span>
        </button>
      </div>
    </header>

    <main class="stage">
      <section id="tab-overview" class="panel active"></section>
      <section id="tab-chapters" class="panel"></section>
      <section id="tab-canon" class="panel"></section>
      <section id="tab-reader" class="panel"></section>
      <section id="tab-dialogue" class="panel"></section>
      <section id="tab-reports" class="panel"></section>
      <section id="tab-visuals" class="panel"></section>
      <section id="tab-production" class="panel"></section>
    </main>
  </div>
</div>

<!-- Floating Command Palette (Ctrl+K) -->
<div class="modal-backdrop" id="cmdBackdrop" role="dialog" aria-modal="true">
  <div class="cmd-modal">
    <div class="cmd-input-row">
      <svg viewBox="0 0 24 24" width="18" height="18" fill="none" stroke="var(--accent)" stroke-width="2"><circle cx="11" cy="11" r="8"/><line x1="21" y1="21" x2="16.65" y2="16.65"/></svg>
      <input id="cmdInput" type="search" placeholder="Gõ có dấu hoặc không dấu: vd PROP-XK12, phong 101, DEC-WORLD-02, Lan, TASK010..." autocomplete="off">
      <button class="mini-btn" onclick="closeCmd()">Esc</button>
    </div>
    <div class="cmd-cats" id="cmdCats"></div>
    <div class="cmd-list" id="cmdList"></div>
    <div class="cmd-foot">
      <span id="cmdCount">0 kết quả</span>
      <span><code>↑</code><code>↓</code> chọn · <code>Enter</code> mở hồ sơ · <code>Esc</code> đóng</span>
    </div>
  </div>
</div>

<!-- 360° Entity Dossier Slide-Over Drawer -->
<div class="drawer-backdrop" id="drawerBackdrop" role="dialog" aria-modal="true">
  <div class="drawer">
    <div class="drawer-head">
      <div>
        <div style="font-size:11px;text-transform:uppercase;letter-spacing:0.1em;color:var(--accent);font-weight:700">Hồ sơ Thực thể 360°</div>
        <h3 id="drawerTitle" style="margin:2px 0 0;font-size:18px"></h3>
      </div>
      <div style="display:flex;gap:6px">
        <button class="mini-btn" id="drawerPinBtn">Ghim</button>
        <button class="mini-btn" id="drawerCopyBtn">Copy lệnh AI</button>
        <button class="mini-btn" onclick="closeDrawer()">Đóng</button>
      </div>
    </div>
    <div class="drawer-body" id="drawerBody"></div>
  </div>
</div>

<!-- Pro Lightbox -->
<div class="lightbox" id="lightbox">
  <div class="lb-stage" onclick="if(event.target===this)closeLightbox()">
    <img id="lbImg" alt="" onclick="toggleZoom()">
  </div>
  <div class="lb-bar">
    <div>
      <strong id="lbTitle"></strong>
      <span id="lbMeta" style="margin-left:10px;color:#9bb0c4;font-family:var(--mono);font-size:11.5px"></span>
    </div>
    <div style="display:flex;gap:6px;flex-wrap:wrap">
      <button onclick="stepLightbox(-1)">← Trước</button>
      <button onclick="stepLightbox(1)">Sau →</button>
      <button onclick="toggleZoom()" id="lbZoomBtn">Phóng 100%</button>
      <button onclick="closeLightbox()">Đóng (Esc)</button>
    </div>
  </div>
</div>

<div class="toast" id="toast"></div>

<script>
const DATA = {data_js};

/* ==================== CORE UTILITIES ==================== */
const esc = s => String(s == null ? "" : s).replace(/[&<>"']/g, c => ({{"&":"&amp;","<":"&lt;",">":"&gt;",'"':"&quot;","'":"&#39;"}}[c]));
const fold = s => String(s == null ? "" : s).replace(/đ/g,"d").replace(/Đ/g,"D").normalize("NFD").replace(/[\\u0300-\\u036f]/g,"").toLowerCase();

function toast(msg) {{
  const el = document.getElementById("toast");
  el.textContent = msg;
  el.classList.add("show");
  clearTimeout(window._tT);
  window._tT = setTimeout(() => el.classList.remove("show"), 2200);
}}

function copyText(txt, label) {{
  if (navigator.clipboard && navigator.clipboard.writeText) {{
    navigator.clipboard.writeText(txt).then(() => toast(label || "Đã sao chép!")).catch(() => fallbackCopy(txt, label));
  }} else fallbackCopy(txt, label);
}}
function fallbackCopy(txt, label) {{
  const ta = document.createElement("textarea");
  ta.value = txt; document.body.appendChild(ta); ta.select();
  try {{ document.execCommand("copy"); toast(label || "Đã sao chép!"); }} catch(e) {{}}
  document.body.removeChild(ta);
}}

function statusPill(st) {{
  const f = fold(st);
  if (f.includes("cho duyet") || f.includes("pending")) return `<span class="pill amber">${{esc(st)}}</span>`;
  if (f.includes("hoan thanh") || f === "pass" || f === "dat" || f.includes("dat ra")) return `<span class="pill ok">${{esc(st)}}</span>`;
  if (f.includes("partially") || f.includes("superseded") || f.includes("ke thua") || f.includes("clarified") || f.includes("updated")) return `<span class="pill violet">${{esc(st)}}</span>`;
  if (f.includes("dang lam")) return `<span class="pill accent">${{esc(st)}}</span>`;
  return `<span class="pill">${{esc(st || "—")}}</span>`;
}}

// Auto-link canonical game IDs inside escaped text into interactive 360° drawer chips
const ID_RE = /\\b(DEC-[A-Z0-9]+(?:-[A-Z0-9]+)*|LOCK-[A-Z0-9-]+|TASK\\d+(?:-[A-Z])?|PROP-[A-Z0-9]+|CHAR00[1-7]|CH0[1-8](?:-D\\d+[a-z]?|-T\\d+|-PU\\d+|-EX\\d+)?|LOC(?:0[1-9]|1[0-2])|PZ(?:0[1-9]|10)|PT0[1-7]|FS(?:0[1-9]|1\\d|2[0-4])|CAN0[1-9]|WR0[1-8]|END0[1-4]|OBS[A-Z0-9_]+|F101|AS-05B?|E0[1-9][ab]?|E1[0-2][ab]?|G0[1-8]|C0[1-9]|C1[0-2])\\b/g;
function linkifyIds(rawText) {{
  return esc(rawText).replace(ID_RE, m => `<button type="button" class="echip" onclick="openEntity('${{m}}')">${{m}}</button>`);
}}

function highlightMatch(raw, query) {{
  const str = String(raw == null ? "" : raw);
  if (!query) return esc(str);
  const terms = fold(query).trim().split(/\\s+/).filter(t => t.length >= 2);
  if (!terms.length) return esc(str);
  // Build accent-insensitive index mapping from folded string back to original chars
  const foldedChars = [];
  const origIdx = [];
  for (let i = 0; i < str.length; i++) {{
    const f = fold(str[i]);
    for (let j = 0; j < f.length; j++) {{
      foldedChars.push(f[j]);
      origIdx.push(i);
    }}
  }}
  const fStr = foldedChars.join("");
  const marks = new Uint8Array(str.length);
  for (const t of terms.slice(0, 4)) {{
    let pos = 0;
    while ((pos = fStr.indexOf(t, pos)) !== -1) {{
      const start = origIdx[pos];
      const end = origIdx[Math.min(pos + t.length - 1, origIdx.length - 1)];
      for (let k = start; k <= end; k++) marks[k] = 1;
      pos += t.length;
    }}
  }}
  let out = "", inM = false;
  for (let i = 0; i < str.length; i++) {{
    if (marks[i] && !inM) {{ out += "<mark>"; inM = true; }}
    else if (!marks[i] && inM) {{ out += "</mark>"; inM = false; }}
    out += esc(str[i]);
  }}
  if (inM) out += "</mark>";
  return out;
}}

/* ==================== PINBOARD / BOOKMARKS ==================== */
function loadPins() {{ try {{ return JSON.parse(localStorage.getItem("ctcc_pins_v2") || "[]"); }} catch {{ return []; }} }}
function savePins(pins) {{ try {{ localStorage.setItem("ctcc_pins_v2", JSON.stringify(pins)); }} catch {{}} renderPins(); }}
function togglePin(pin) {{
  const pins = loadPins();
  const idx = pins.findIndex(p => p.key === pin.key);
  if (idx >= 0) {{ pins.splice(idx, 1); toast("Đã bỏ ghim " + pin.label); }}
  else {{ pins.unshift(pin); toast("Đã ghim " + pin.label); }}
  savePins(pins.slice(0, 14));
}}
function renderPins() {{
  const pins = loadPins();
  const box = document.getElementById("pinSection");
  const list = document.getElementById("pinList");
  if (!pins.length) {{ box.style.display = "none"; return; }}
  box.style.display = "block";
  list.innerHTML = pins.map((p, i) => `
    <div class="pin-item" onclick="activatePin(${{i}})">
      <span style="overflow:hidden;text-overflow:ellipsis;white-space:nowrap">${{esc(p.label)}}</span>
      <button class="pin-del" title="Bỏ ghim" onclick="event.stopPropagation();removePin(${{i}})">×</button>
    </div>
  `).join("");
}}
function removePin(i) {{ const pins = loadPins(); pins.splice(i, 1); savePins(pins); }}
function activatePin(i) {{
  const p = loadPins()[i]; if (!p) return;
  if (p.type === "entity") openEntity(p.id);
  else if (p.type === "core") {{ activeCore = p.core; switchTab("reader"); setTimeout(() => {{ const el = document.getElementById("sec-" + p.sec); if (el) el.scrollIntoView({{behavior:"smooth"}}); }}, 60); }}
  else if (p.type === "report") {{ activeReportId = p.id; switchTab("reports"); }}
}}

/* ==================== THEME & NAVIGATION ==================== */
const TAB_TITLES = {{
  overview: ["Tổng quan & Cổng duyệt", "KPI sống · M0–M5 · Hành động chờ chủ duyệt"],
  chapters: ["Bản đồ 8 Chương", "CH01–CH08 · Gate · Reveal · Events · Puzzles · QA"],
  canon: ["Quyết định & Canon", "77 Decisions phân lớp · Canon · Twist · Ending · Vật chứng"],
  reader: ["Thư viện Core 01–06", "Đọc trọn bộ 6 tài liệu Word chuẩn bảng & mục lục"],
  dialogue: ["Thoại & Voice Bible", "DEC-VO-01 · 143 dòng thoại · 14 Ambient Barks · Xưng hô"],
  reports: ["Cổng Mở & Báo cáo", "Đọc trực tiếp 23 hồ sơ vận hành, phát hành & phân hệ"],
  visuals: ["Bản vẽ 2D & Đối chiếu", "Mặt bằng Campus V2.0 · Ảnh Trước/Sau · Lightbox Zoom"],
  production: ["Backlog, QA & Mã nguồn", "100 Task · 150 QA · 86 Unity C# · Tools & CLI v2.0"]
}};

const renderedTabs = new Set();
function switchTab(tab) {{
  document.querySelectorAll(".nav-btn[data-tab]").forEach(b => b.classList.toggle("active", b.dataset.tab === tab));
  document.querySelectorAll(".panel").forEach(p => p.classList.toggle("active", p.id === "tab-" + tab));
  const meta = TAB_TITLES[tab] || [tab, ""];
  document.getElementById("crumbTitle").textContent = meta[0];
  document.getElementById("crumbSub").textContent = meta[1];
  if (!renderedTabs.has(tab)) {{
    renderedTabs.add(tab);
    ({{
      overview: renderOverview, chapters: renderChapters, canon: renderCanon,
      reader: renderReader, dialogue: renderDialogue, reports: renderReports,
      visuals: renderVisuals, production: renderProduction
    }}[tab])();
  }}
  window.scrollTo({{ top: 0, behavior: "instant" }});
}}

document.querySelector(".sidebar").addEventListener("click", e => {{
  const btn = e.target.closest(".nav-btn[data-tab]");
  if (btn) switchTab(btn.dataset.tab);
}});

function applyTheme(light) {{
  document.body.classList.toggle("light", light);
  document.getElementById("themeLbl").textContent = light ? "Chế độ Tối" : "Giấy sáng";
  try {{ localStorage.setItem("ctcc_theme_v2", light ? "light" : "dark"); }} catch {{}}
}}
document.getElementById("themeBtn").addEventListener("click", () => applyTheme(!document.body.classList.contains("light")));
if ((() => {{ try {{ return localStorage.getItem("ctcc_theme_v2") === "light"; }} catch {{ return false; }} }})()) applyTheme(true);

/* ==================== SVG DONUT BUILDER ==================== */
function svgDonut(segments, centerTop, centerSub) {{
  const total = segments.reduce((a, s) => a + s.val, 0) || 1;
  const r = 36, circ = 2 * Math.PI * r;
  let offset = 0;
  const arcs = segments.filter(s => s.val > 0).map(s => {{
    const len = (s.val / total) * circ;
    const html = `<circle cx="46" cy="46" r="${{r}}" fill="none" stroke="${{s.color}}" stroke-width="10" stroke-dasharray="${{len.toFixed(2)}} ${{circ.toFixed(2)}}" stroke-dashoffset="${{(-offset).toFixed(2)}}" transform="rotate(-90 46 46)"/>`;
    offset += len;
    return html;
  }}).join("");
  const legend = segments.map(s => `
    <div class="ring-row">
      <span><span class="ring-dot" style="background:${{s.color}}"></span>${{esc(s.label)}}</span>
      <strong>${{s.val}}</strong>
    </div>
  `).join("");
  return `
    <div class="ring-card">
      <svg class="ring-svg" viewBox="0 0 92 92">
        <circle cx="46" cy="46" r="${{r}}" fill="none" stroke="var(--surface-3)" stroke-width="10"/>
        ${{arcs}}
        <text x="46" y="44" text-anchor="middle" fill="var(--text)" font-size="16" font-weight="800" font-family="var(--mono)">${{esc(centerTop)}}</text>
        <text x="46" y="58" text-anchor="middle" fill="var(--muted)" font-size="9.5" font-weight="600">${{esc(centerSub)}}</text>
      </svg>
      <div class="ring-legend">${{legend}}</div>
    </div>
  `;
}}

/* ==================== 1. OVERVIEW COCKPIT ==================== */
function renderOverview() {{
  const c = DATA.metrics.counts;
  const dlChart = svgDonut([
    {{ label: "Thu âm VO", val: c.dialogue_vo, color: "var(--amber)" }},
    {{ label: "Nội tâm im lặng", val: c.dialogue_silent, color: "var(--accent)" }},
    {{ label: "Cắt vào Journal", val: c.dialogue_journal, color: "var(--violet)" }},
    {{ label: "UI / Caption", val: c.dialogue_ui, color: "var(--muted)" }}
  ], String(c.dialogue_vo), "VO / " + c.dialogue_total);

  const blChart = svgDonut([
    {{ label: "Hoàn thành", val: c.backlog_done, color: "var(--ok)" }},
    {{ label: "Đang làm", val: c.backlog_in_progress, color: "var(--accent)" }},
    {{ label: "Chờ duyệt", val: c.backlog_pending, color: "var(--amber)" }},
    {{ label: "Chưa làm", val: c.backlog_todo, color: "var(--surface-3)" }}
  ], c.backlog_done + "%", "Backlog");

  const qaChart = svgDonut([
    {{ label: "Pass / Đạt", val: c.qa_passed_any, color: "var(--ok)" }},
    {{ label: "Đang làm", val: DATA.metrics.qa_status["Đang làm"] || 0, color: "var(--accent)" }},
    {{ label: "Chờ duyệt", val: DATA.metrics.qa_status["Chờ duyệt"] || 0, color: "var(--amber)" }},
    {{ label: "Chưa test", val: DATA.metrics.qa_status["Chưa test"] || 0, color: "var(--surface-3)" }}
  ], c.qa_passed_any + "/" + c.qa_total, "QA Cases");

  const gates = DATA.sheets["Chapter gates"].rows;
  const maxMin = Math.max(...gates.map(g => parseInt(g.Minutes, 10) || 25), 65);
  const acts = ["Hồi I · Bức màn", "Hồi I · Bức màn", "Hồi I · Bức màn", "Hồi II · Rạn nứt", "Hồi II · Rạn nứt", "Hồi II · Rạn nứt", "Hồi III · Sự thật", "Hồi III · Kết cục"];
  const chStrip = gates.map((g, i) => {{
    const mins = parseInt(g.Minutes, 10) || 30;
    const dlCnt = DATA.dialogueLines.filter(d => d.chapter === g.Chapter).length;
    const voCnt = DATA.dialogueLines.filter(d => d.chapter === g.Chapter && d.needsVO).length;
    return `
      <div class="ch-node" onclick="activeCh='${{g.Chapter}}';renderedTabs.delete('chapters');switchTab('chapters')">
        <div class="act">${{acts[i] || "Chương"}}</div>
        <div class="code">${{esc(g.Chapter)}}</div>
        <div class="mins">~${{mins}} phút · ${{voCnt}}/${{dlCnt}} VO</div>
        <div class="mini-bar"><div style="width:${{Math.round(mins * 100 / maxMin)}}%"></div></div>
      </div>
    `;
  }}).join("");

  const msCards = DATA.metrics.milestones.map(m => {{
    const pct = m.total ? Math.round(m.done * 100 / m.total) : 0;
    const chips = m.must_open.slice(0, 7).map(id => `<button type="button" class="echip" onclick="openEntity('${{id}}')">${{id}}</button>`).join(" ");
    const more = m.must_open.length > 7 ? ` <span style="color:var(--muted);font-size:11.5px">+${{m.must_open.length - 7}}</span>` : "";
    return `
      <div class="card">
        <div class="card-head">
          <h3><span>${{esc(m.milestone)}}</span> <span style="color:var(--muted);font-weight:500">· ${{esc(m.scope)}}</span></h3>
          ${{statusPill(m.status)}}
        </div>
        <div style="display:flex;justify-content:space-between;font-size:12px;color:var(--muted)">
          <span>Hoàn thành <strong style="color:var(--text)">${{m.done}}/${{m.total}}</strong> (${{pct}}%)</span>
          <span>Đang làm: ${{m.in_progress}} · Chờ duyệt: ${{m.pending}}</span>
        </div>
        <div class="prog-track"><div class="prog-fill ${{m.done===m.total&&m.total?'done':''}}" style="width:${{pct}}%"></div></div>
        <div style="font-size:12.5px;color:var(--text-2);margin:6px 0 8px">${{esc(m.gate)}}</div>
        ${{m.must_open.length ? `<div style="display:flex;gap:5px;flex-wrap:wrap;align-items:center"><span style="font-size:11.5px;color:var(--muted);font-weight:600">MUST mở:</span> ${{chips}}${{more}}</div>` : `<div style="font-size:12px;color:var(--ok);font-weight:600">✓ Đã đóng toàn bộ task MUST</div>`}}
      </div>
    `;
  }}).join("");

  const playtestRep = DATA.reports.find(r => r.filename === "playtest-kit-task010.md");
  const specRep = DATA.reports.find(r => r.filename === "specialist-review-dossiers.md");

  document.getElementById("tab-overview").innerHTML = `
    <div class="hero">
      <div class="hero-top">
        <div>
          <div class="hero-kicker">Bệnh viện Đa khoa An Sinh · 1987–2005–2012</div>
          <h2>Ca trực cuối cùng <span>The Last Night Shift</span></h2>
          <p class="hero-desc">
            Trung tâm điều hành & tra cứu trực tiếp từ bộ nguồn chân lý duy nhất <strong>Core v3.6.2 · Campus V2.0 Sync</strong>.
            Bấm vào bất kỳ mã ID nào (như <button type="button" class="echip" onclick="openEntity('CH01')">CH01</button>, <button type="button" class="echip" onclick="openEntity('DEC-WORLD-02')">DEC-WORLD-02</button>, <button type="button" class="echip" onclick="openEntity('PROP-XK12')">PROP-XK12</button>) để mở ngay Hồ sơ 360°.
          </p>
          <div class="hero-cta">
            <button class="btn-primary" onclick="openCmd()">Tra cứu nhanh (Ctrl+K)</button>
            <button class="btn-ghost" onclick="switchTab('reader')">Đọc Core 01–06</button>
            <button class="btn-ghost" onclick="switchTab('visuals')">Duyệt Bản vẽ Campus V2.0</button>
            <button class="btn-ghost" onclick="switchTab('reports')">Mở Hồ sơ Vận hành</button>
          </div>
        </div>
        <div class="hero-meta">
          <span class="pill ok">Campus V2.0 · 38/38 Module QA PASS</span>
          <span class="pill accent">1080p Medium · gpu50 10,45 ms (~90,9 FPS)</span>
          <span class="pill">Unity 6.3 LTS · URP 17.3 · Build 5067c303b457</span>
        </div>
      </div>
    </div>

    <div class="action-card">
      <div class="card-head" style="margin-bottom:4px">
        <h3 style="color:var(--amber)">Hành động Cần Chủ Dự án Duyệt / Mở Cổng</h3>
        <span class="pill amber">${{DATA.metrics.pending_decisions.length}} Quyết định · ${{DATA.metrics.pending_tasks.length}} Chuyên gia · Playtest 0/6</span>
      </div>
      <div class="action-grid">
        ${{DATA.metrics.pending_decisions.map(d => `
          <div class="action-item">
            <div class="top"><button type="button" class="echip" onclick="openEntity('${{d.ID}}')">${{d.ID}}</button><span class="pill amber">Chờ chủ duyệt</span></div>
            <div class="desc"><strong>${{esc(d.Chapter)}}:</strong> ${{esc(d.Decision)}}</div>
            <div class="foot"><button class="mini-btn" onclick="openEntity('${{d.ID}}')">Mở hồ sơ 360°</button><button class="mini-btn" onclick="copyText('Quyết định ${{d.ID}} (${{d.Chapter}}): ...','Đã copy mẫu duyệt ${{d.ID}}')">Copy trích dẫn</button></div>
          </div>
        `).join("")}}
        <div class="action-item">
          <div class="top"><span><button type="button" class="echip" onclick="openEntity('TASK026')">TASK026</button> <button type="button" class="echip" onclick="openEntity('TASK027')">TASK027</button> <button type="button" class="echip" onclick="openEntity('TASK028')">TASK028</button></span><span class="pill amber">0/3 Chuyên gia</span></div>
          <div class="desc">Thẩm định độc lập trước Art Lock: Kiến trúc/Y tế 1987–2012, PCCC lịch sử Khu C/B1 & Provenance hồ sơ nạn nhân.</div>
          <div class="foot">${{specRep ? `<button class="mini-btn" onclick="openReport('${{specRep.id}}')">Đọc Hồ sơ Chuyên gia</button>` : ""}}</div>
        </div>
        <div class="action-item">
          <div class="top"><button type="button" class="echip" onclick="openEntity('TASK010')">TASK010</button><span class="pill amber">0/6 Playtest mù</span></div>
          <div class="desc">Playtest 6 người chơi mới trên ứng viên M2 (cần bridge runtime CH01 v3.6; đạt ≥ 5/6 từng tiêu chí Core 01).</div>
          <div class="foot">${{playtestRep ? `<button class="mini-btn" onclick="openReport('${{playtestRep.id}}')">Đọc Bộ Kit Playtest</button>` : ""}}</div>
        </div>
        <div class="action-item">
          <div class="top"><span><button type="button" class="echip" onclick="openEntity('TASK031-A')">TASK031-A</button> <button type="button" class="echip" onclick="openEntity('TASK031-B')">TASK031-B</button></span><span class="pill accent">M2 Runtime</span></div>
          <div class="desc">Nghiệm thu Loader JSON <code>3.5.0-preprod-lock</code> & <code>DialoguePresenter</code> (<code>VAL-V3-01</code>, <code>VO-SILENT-Q01</code>) trên Unity.</div>
          <div class="foot"><button class="mini-btn" onclick="openEntity('TASK031-A')">Xem dependency</button></div>
        </div>
      </div>
    </div>

    <div class="grid grid-3">
      <div class="card"><div class="card-head"><h3>Tiến độ Backlog (100 Task)</h3><span class="pill">S=26 · M=74 · L=0</span></div>${{blChart}}</div>
      <div class="card"><div class="card-head"><h3>Chính sách Thoại DEC-VO-01</h3><span class="pill accent">+${{c.ambient_barks}} Barks</span></div>${{dlChart}}</div>
      <div class="card"><div class="card-head"><h3>Trạng thái QA (150 Ca)</h3><span class="pill">+${{c.narrative_qa}} Narrative QA</span></div>${{qaChart}}</div>
    </div>

    <div class="sec-title"><span>Hành trình 8 Chương (~${{c.planned_minutes}} phút kế hoạch · Nhấn để mở Chi tiết Chương)</span><span>${{c.events}} Events · ${{c.puzzles}} Puzzles · ${{c.evidence}} Evidence</span></div>
    <div class="ch-strip">${{chStrip}}</div>

    <div class="sec-title"><span>Lộ trình Milestone M0–M5</span><span>Nguồn: Core 07 Roadmap & Backlog</span></div>
    <div class="grid grid-2">${{msCards}}</div>
  `;
}}

/* ==================== 2. CHAPTER EXPLORER ==================== */
let activeCh = "CH01";
function renderChapters() {{
  const gates = DATA.sheets["Chapter gates"].rows;
  const gate = gates.find(g => g.Chapter === activeCh) || gates[0];
  const rev = DATA.sheets["Reveal order"].rows.find(r => r["Chương"] === activeCh);
  const events = DATA.sheets["Events"].rows.filter(e => (e.ID || "").startsWith(activeCh));
  const puzzles = DATA.sheets["Puzzle specs"].rows.filter(p => p.Chapter === activeCh);
  const evi = DATA.sheets["Evidence Specs"].rows.filter(e => (e["Chương / Vị trí / Lớp"] || "").includes(activeCh));
  const dl = DATA.dialogueLines.filter(d => d.chapter === activeCh);
  const qa = DATA.sheets["QA"].rows.filter(q => (q.Chapter || "").includes(activeCh) || (q.ID || "").startsWith(activeCh));
  const voCnt = dl.filter(d => d.needsVO).length;
  const qaPass = qa.filter(q => ["pass","đạt","đạt rà tài liệu"].includes(q.Status.toLowerCase())).length;

  document.getElementById("tab-chapters").innerHTML = `
    <div class="subtabs" id="chTabs">
      ${{gates.map(g => `<button class="stab ${{g.Chapter===activeCh?'active':''}}" data-ch="${{g.Chapter}}">${{g.Chapter}} · ${{g.Minutes}}p</button>`).join("")}}
    </div>

    <div class="card" style="margin-bottom:16px">
      <div class="card-head">
        <h3>${{esc(activeCh)}} · Hợp đồng Cổng & Không gian</h3>
        <div style="display:flex;gap:6px;flex-wrap:wrap">
          ${{statusPill(gate.Status)}}
          <button class="mini-btn" onclick="openEntity('${{activeCh}}')">Hồ sơ 360°</button>
          <button class="mini-btn" onclick="copyText('python docs/agent/project_docs.py brief ${{activeCh}}','Đã copy lệnh brief ${{activeCh}}')">Copy CLI</button>
        </div>
      </div>
      <div class="grid grid-4" style="margin-bottom:12px">
        <div style="background:var(--surface-2);padding:10px 12px;border-radius:8px"><div style="font-size:11px;color:var(--muted)">THỜI LƯỢNG</div><strong>~${{esc(gate.Minutes)}} phút</strong></div>
        <div style="background:var(--surface-2);padding:10px 12px;border-radius:8px"><div style="font-size:11px;color:var(--muted)">THOẠI (DEC-VO-01)</div><strong>${{voCnt}} VO / ${{dl.length}} dòng</strong></div>
        <div style="background:var(--surface-2);padding:10px 12px;border-radius:8px"><div style="font-size:11px;color:var(--muted)">EVENTS / PUZZLES</div><strong>${{events.length}} Events · ${{puzzles.length}} Puzzles</strong></div>
        <div style="background:var(--surface-2);padding:10px 12px;border-radius:8px"><div style="font-size:11px;color:var(--muted)">QA COVERAGE</div><strong>${{qaPass}}/${{qa.length}} Đạt</strong></div>
      </div>
      <div style="display:grid;gap:6px;font-size:13.2px">
        <div><strong>Entry:</strong> ${{linkifyIds(gate.Entry)}}</div>
        <div><strong>Exit:</strong> ${{linkifyIds(gate.Exit)}}</div>
        <div><strong>Tuyến không gian:</strong> ${{linkifyIds(gate.Locations)}}</div>
      </div>
      ${{rev ? `
        <div class="grid grid-2" style="margin-top:14px;padding-top:14px;border-top:1px solid var(--border)">
          <div style="background:var(--ok-soft);border:1px solid var(--ok-border);padding:11px 14px;border-radius:9px">
            <div style="font-size:11px;font-weight:700;color:var(--ok);text-transform:uppercase;margin-bottom:4px">Người chơi được phép biết</div>
            <div style="font-size:13px">${{linkifyIds(rev["Người chơi biết"])}}</div>
          </div>
          <div style="background:var(--amber-soft);border:1px solid var(--amber-border);padding:11px 14px;border-radius:9px">
            <div style="font-size:11px;font-weight:700;color:var(--amber);text-transform:uppercase;margin-bottom:4px">Giới hạn / Không được tiết lộ sớm</div>
            <div style="font-size:13px">${{linkifyIds(rev["Chưa biết / giới hạn"])}}</div>
          </div>
        </div>
      ` : ""}}
    </div>

    <div class="grid grid-2" style="margin-bottom:16px">
      <div class="card">
        <div class="card-head"><h3>Chuỗi Events (${{events.length}})</h3></div>
        <div class="table-wrap" style="max-height:420px"><table>
          <thead><tr><th>ID / Beat</th><th>Vị trí</th><th>Hành động & Hiệu ứng</th></tr></thead>
          <tbody>${{events.map(e => `<tr><td><button type="button" class="echip" onclick="openEntity('${{e.ID}}')">${{e.ID}}</button><div style="font-size:11.5px;color:var(--muted);margin-top:3px">${{esc(e.Beat)}}</div></td><td>${{linkifyIds(e.Location)}}</td><td><strong>${{esc(e["Player action"])}}</strong><div style="font-size:12px;color:var(--muted);margin-top:3px">${{linkifyIds(e["Condition & effects"])}}</div></td></tr>`).join("") || '<tr><td colspan="3">Không có</td></tr>'}}</tbody>
        </table></div>
      </div>

      <div class="card">
        <div class="card-head"><h3>Puzzles (${{puzzles.length}}) & Vật chứng (${{evi.length}})</h3></div>
        <div style="max-height:420px;overflow-y:auto;padding-right:4px">
          ${{puzzles.map(p => `
            <div style="background:var(--surface-2);border:1px solid var(--border);border-radius:9px;padding:11px 13px;margin-bottom:10px">
              <div style="display:flex;justify-content:space-between;gap:8px;margin-bottom:5px">
                <strong><button type="button" class="echip" onclick="openEntity('${{p.ID}}')">${{p.ID}}</button> ${{esc(p.Puzzle)}}</strong>
              </div>
              <div style="font-size:12.5px;color:var(--text-2)"><strong>Đầu vào:</strong> ${{linkifyIds(p.Input)}}</div>
              <div style="font-size:12.5px;color:var(--text-2);margin-top:3px"><strong>Cách giải:</strong> ${{linkifyIds(p.Solution)}}</div>
              <div style="font-size:12.5px;color:var(--accent-hi);margin-top:3px"><strong>Đầu ra:</strong> ${{linkifyIds(p.Output)}}</div>
            </div>
          `).join("")}}
          ${{evi.length ? `<div style="font-size:11.5px;font-weight:700;text-transform:uppercase;color:var(--muted);margin:12px 0 6px">Vật chứng trong ${{activeCh}}</div>` : ""}}
          ${{evi.map(v => `
            <div style="border-bottom:1px solid var(--border);padding:8px 0;font-size:12.6px">
              <div style="display:flex;justify-content:space-between;gap:6px">
                <strong>${{linkifyIds(v.ID)}} — ${{esc(v["Tên vật chứng & Phân loại"])}}</strong>
                <span class="pill">${{esc(v["Export vật lý"])}}</span>
              </div>
              <div style="color:var(--muted);margin-top:3px">${{esc((v["Provenance & Mốc tài liệu"]||"").slice(0,220))}}</div>
            </div>
          `).join("")}}
        </div>
      </div>
    </div>

    <div class="card">
      <div class="card-head">
        <h3>Ca kiểm thử QA của ${{activeCh}} (${{qa.length}})</h3>
        <button class="mini-btn" onclick="activeDlCh='${{activeCh}}';renderedTabs.delete('dialogue');switchTab('dialogue')">Xem ${{dl.length}} dòng thoại ${{activeCh}} →</button>
      </div>
      <div class="table-wrap" style="max-height:340px"><table>
        <thead><tr><th>ID</th><th>Trạng thái</th><th>Build</th><th>Bước thử & Kỳ vọng</th></tr></thead>
        <tbody>${{qa.map(q => `<tr><td><code>${{esc(q.ID)}}</code></td><td>${{statusPill(q.Status)}}</td><td><code>${{esc(q.Build||"—")}}</code></td><td>${{linkifyIds(q.Steps)}}<div style="color:var(--muted);font-size:12px;margin-top:2px">→ ${{linkifyIds(q.Expected)}}</div></td></tr>`).join("") || '<tr><td colspan="4">Chưa có ca QA riêng.</td></tr>'}}</tbody>
      </table></div>
    </div>
  `;

  document.getElementById("chTabs").addEventListener("click", e => {{
    const btn = e.target.closest("button[data-ch]");
    if (btn) {{ activeCh = btn.dataset.ch; renderChapters(); }}
  }});
}}

/* ==================== 3. DECISIONS & CANON VAULT ==================== */
let canonSub = "decisions";
let decFilter = "all";
function renderCanon() {{
  const subTabs = [
    ["decisions", "Sổ Quyết định (" + DATA.decisions.length + ")"],
    ["Canon Matrix", "Canon Matrix"],
    ["Plot twists", "Plot Twists (PT01–07)"],
    ["Ending Matrix", "4 Kết thúc"],
    ["PZ10 Matrix", "5 Vòng PZ10"],
    ["Evidence Specs", "Vật chứng (E01–E12)"],
    ["Provenance Matrix", "Provenance"],
    ["Patients", "12 Bệnh nhân"],
    ["Timeline", "Timeline 1987–2013"],
    ["Canon checks", "Canon Checks"],
    ["Locations", "Locations (LOC01–12)"]
  ];
  let body = "";
  if (canonSub === "decisions") {{
    const cnts = {{
      all: DATA.decisions.length,
      pending: DATA.decisions.filter(d => d.cls === "pending").length,
      active: DATA.decisions.filter(d => d.cls === "active").length,
      partial: DATA.decisions.filter(d => d.cls === "partial").length
    }};
    body = `
      <div class="filter-bar">
        <button class="stab ${{decFilter==='all'?'active':''}}" data-df="all">Tất cả (${{cnts.all}})</button>
        <button class="stab ${{decFilter==='pending'?'active':''}}" data-df="pending">Chờ duyệt (${{cnts.pending}})</button>
        <button class="stab ${{decFilter==='active'?'active':''}}" data-df="active">Hiệu lực (${{cnts.active}})</button>
        <button class="stab ${{decFilter==='partial'?'active':''}}" data-df="partial">Kế thừa / Cập nhật (${{cnts.partial}})</button>
        <input id="decSearch" type="search" style="flex:1;min-width:200px" placeholder="Lọc theo ID, chương hoặc nội dung quyết định...">
      </div>
      <div class="table-wrap"><table>
        <thead><tr><th style="width:155px">ID</th><th style="width:140px">Phạm vi</th><th style="width:210px">Trạng thái</th><th>Nội dung Quyết định</th></tr></thead>
        <tbody id="decTbody"></tbody>
      </table></div>
    `;
  }} else {{
    const sh = DATA.sheets[canonSub];
    body = `
      <div class="filter-bar">
        <input id="sheetSearch" type="search" style="flex:1" placeholder="Lọc nhanh trong sheet ${{esc(canonSub)}}...">
        <span class="pill">${{sh.rows.length}} dòng · Core 07/${{esc(canonSub)}}</span>
      </div>
      <div class="table-wrap"><table>
        <thead><tr>${{sh.headers.map(h => `<th>${{esc(h)}}</th>`).join("")}}</tr></thead>
        <tbody id="sheetTbody"></tbody>
      </table></div>
    `;
  }}

  document.getElementById("tab-canon").innerHTML = `
    <div class="subtabs" id="canonTabs">${{subTabs.map(([k,l]) => `<button class="stab ${{k===canonSub?'active':''}}" data-cs="${{esc(k)}}">${{esc(l)}}</button>`).join("")}}</div>
    <div class="card">${{body}}</div>
  `;

  document.getElementById("canonTabs").addEventListener("click", e => {{
    const b = e.target.closest("button[data-cs]");
    if (b) {{ canonSub = b.dataset.cs; renderCanon(); }}
  }});

  if (canonSub === "decisions") {{
    const drawDec = () => {{
      const q = fold((document.getElementById("decSearch")?.value || "").trim());
      const list = DATA.decisions.slice().reverse().filter(d =>
        (decFilter === "all" || d.cls === decFilter) &&
        (!q || fold(d.id + " " + d.chapter + " " + d.status + " " + d.decision).includes(q))
      );
      document.getElementById("decTbody").innerHTML = list.map(d => `
        <tr>
          <td><button type="button" class="echip" onclick="openEntity('${{d.id}}')">${{d.id}}</button><div style="font-size:11px;color:var(--muted);margin-top:2px">Dòng ${{d.row}}</div></td>
          <td>${{linkifyIds(d.chapter)}}</td>
          <td>${{statusPill(d.status)}}</td>
          <td>${{linkifyIds(d.decision)}}</td>
        </tr>
      `).join("") || '<tr><td colspan="4" style="color:var(--muted)">Không có quyết định phù hợp.</td></tr>';
    }};
    document.querySelectorAll("#tab-canon button[data-df]").forEach(b => b.addEventListener("click", () => {{ decFilter = b.dataset.df; renderCanon(); }}));
    document.getElementById("decSearch").addEventListener("input", drawDec);
    drawDec();
  }} else {{
    const sh = DATA.sheets[canonSub];
    const drawSh = () => {{
      const q = fold((document.getElementById("sheetSearch")?.value || "").trim());
      const rows = sh.rows.filter(r => !q || fold(sh.headers.map(h => r[h] || "").join(" ")).includes(q));
      document.getElementById("sheetTbody").innerHTML = rows.map(r =>
        `<tr>${{sh.headers.map((h, idx) => `<td>${{idx === 0 ? linkifyIds(r[h] || "") : linkifyIds(r[h] || "")}}</td>`).join("")}}</tr>`
      ).join("") || `<tr><td colspan="${{sh.headers.length}}" style="color:var(--muted)">Không có dòng khớp.</td></tr>`;
    }};
    document.getElementById("sheetSearch").addEventListener("input", drawSh);
    drawSh();
  }}
}}

/* ==================== 4. BOOK-GRADE CORE 01–06 READER ==================== */
let activeCore = "01";
let readerFontPx = 15;
function setReaderSize(delta) {{
  readerFontPx = Math.max(13, Math.min(20, readerFontPx + delta));
  document.documentElement.style.setProperty("--reader-size", readerFontPx + "px");
}}

function renderBlockHtml(blk, highlightQ) {{
  if (blk.t === "tbl" && blk.rows && blk.rows.length) {{
    const head = blk.rows[0];
    const body = blk.rows.slice(1);
    return `<div style="overflow-x:auto"><table>
      <thead><tr>${{head.map(c => `<th>${{esc(c || "—")}}</th>`).join("")}}</tr></thead>
      <tbody>${{body.map(r => `<tr>${{r.map(c => `<td>${{highlightQ ? highlightMatch(c, highlightQ) : linkifyIds(c)}}</td>`).join("")}}</tr>`).join("")}}</tbody>
    </table></div>`;
  }}
  const content = highlightQ ? highlightMatch(blk.v, highlightQ) : linkifyIds(blk.v);
  if (blk.t === "li") return `<ul><li>${{content}}</li></ul>`;
  return `<p>${{content}}</p>`;
}}

function renderReader() {{
  const keys = Object.keys(DATA.coreReader).sort();
  const doc = DATA.coreReader[activeCore];
  document.getElementById("tab-reader").innerHTML = `
    <div class="subtabs" id="coreTabs">
      ${{keys.map(k => `<button class="stab ${{k===activeCore?'active':''}}" data-core="${{k}}">Core ${{k}} · ${{esc(DATA.coreReader[k].short)}}</button>`).join("")}}
    </div>

    <div class="filter-bar" style="justify-content:space-between">
      <div style="display:flex;align-items:center;gap:10px;flex-wrap:wrap">
        <strong>${{esc(doc.label)}}</strong>
        <span class="pill"><code>docs/${{esc(doc.filename)}}</code></span>
        <span class="pill ok">SHA ${{esc(doc.sha256.slice(0, 12))}}</span>
        <span class="pill">${{doc.sections.length}} mục · ${{doc.mediaCount}} ảnh Word</span>
      </div>
      <div style="display:flex;align-items:center;gap:6px">
        <input id="inDocQuery" type="search" style="width:230px" placeholder="Tìm trong Core ${{activeCore}}...">
        <button class="mini-btn" onclick="setReaderSize(-1)" title="Giảm cỡ chữ">A−</button>
        <button class="mini-btn" onclick="setReaderSize(1)" title="Tăng cỡ chữ">A+</button>
      </div>
    </div>

    <div class="reader-shell">
      <aside class="toc-box">
        <input id="tocFilter" type="search" placeholder="Lọc mục lục..." style="width:100%;background:var(--surface-2);border:1px solid var(--border);color:var(--text);padding:6px 9px;border-radius:7px;font-size:12.5px">
        <div class="toc-list" id="tocList"></div>
      </aside>
      <article class="article-box"><div class="article-inner" id="docArticle"></div></article>
    </div>
  `;

  document.getElementById("coreTabs").addEventListener("click", e => {{
    const b = e.target.closest("button[data-core]");
    if (b) {{ activeCore = b.dataset.core; renderReader(); }}
  }});

  const drawDoc = () => {{
    const qRaw = (document.getElementById("inDocQuery")?.value || "").trim();
    const q = fold(qRaw);
    const tocQ = fold((document.getElementById("tocFilter")?.value || "").trim());

    const secs = doc.sections.map((s, idx) => ({{ ...s, idx }})).filter(s => {{
      if (!q) return true;
      const flat = s.heading + " " + s.blocks.map(b => b.t === "tbl" ? b.rows.flat().join(" ") : b.v).join(" ");
      return fold(flat).includes(q);
    }});

    document.getElementById("tocList").innerHTML = secs
      .filter(s => !tocQ || fold(s.heading).includes(tocQ))
      .map(s => `<a href="#sec-${{s.idx}}" class="toc-link l${{Math.min(s.level || 1, 4)}}" onclick="event.preventDefault();document.getElementById('sec-${{s.idx}}')?.scrollIntoView({{behavior:'smooth'}})">${{esc(s.heading)}}</a>`)
      .join("") || '<div style="padding:10px;color:var(--muted);font-size:12px">Không có mục khớp.</div>';

    document.getElementById("docArticle").innerHTML = secs.map(s => {{
      const tag = s.level <= 1 ? "h2" : (s.level === 2 ? "h3" : "h4");
      const cite = `Core ${{activeCore}} (${{doc.filename}}) § ${{s.heading}}`;
      return `
        <div class="article-sec" id="sec-${{s.idx}}">
          <div class="sec-h">
            <${{tag}}>${{qRaw ? highlightMatch(s.heading, qRaw) : esc(s.heading)}}</${{tag}}>
            <div class="sec-tools">
              <button class="mini-btn" onclick="copyText('${{esc(cite).replace(/'/g,"\\\\'")}}','Đã copy trích dẫn Core ${{activeCore}}')">Copy mục</button>
              <button class="mini-btn" onclick="togglePin({{key:'core-${{activeCore}}-${{s.idx}}',type:'core',core:'${{activeCore}}',sec:${{s.idx}},label:'Core ${{activeCore}} · ${{esc(s.heading).slice(0,26).replace(/'/g,"")}}'}})">Ghim</button>
            </div>
          </div>
          ${{s.blocks.map(b => renderBlockHtml(b, qRaw)).join("")}}
        </div>
      `;
    }}).join("") || '<div style="padding:24px;color:var(--muted)">Không tìm thấy nội dung khớp trong tài liệu này.</div>';
  }};

  document.getElementById("inDocQuery").addEventListener("input", drawDoc);
  document.getElementById("tocFilter").addEventListener("input", drawDoc);
  drawDoc();
}}

/* ==================== 5. DIALOGUE & VOICE BIBLE ==================== */
let activeDlCh = "";
function renderDialogue() {{
  const speakers = [...new Set(DATA.dialogueLines.map(l => l.speaker).filter(Boolean))].sort();
  document.getElementById("tab-dialogue").innerHTML = `
    <div class="filter-bar">
      <input id="dlQ" type="search" style="flex:1;min-width:220px" placeholder="Tìm lời thoại, ID, ngữ cảnh, Pocket Note...">
      <select id="dlCh"><option value="">Mọi chương</option>${{["CH01","CH02","CH03","CH04","CH05","CH06","CH07","CH08","POST"].map(c => `<option value="${{c}}" ${{c===activeDlCh?'selected':''}}>${{c}}</option>`).join("")}}</select>
      <select id="dlMode"><option value="">Mọi chế độ DEC-VO-01</option>${{["VO_DIALOGUE","VO_REACTION_SFX","INNER_SUB_SILENT","CUT_TO_JOURNAL","UI_NON_VO"].map(m => `<option>${{m}}</option>`).join("")}}</select>
      <select id="dlSpk"><option value="">Mọi nhân vật</option>${{speakers.map(s => `<option>${{esc(s)}}</option>`).join("")}}</select>
      <select id="dlVo"><option value="">VO: Tất cả</option><option value="true">Chỉ cần thu VO (82)</option><option value="false">Không VO (61)</option></select>
    </div>

    <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:10px;font-size:12.5px;color:var(--muted)">
      <span id="dlCount"></span>
      <span>Chú thích viền: <strong style="color:var(--amber)">■ Thu VO</strong> · <strong style="color:var(--accent)">■ Nội tâm im lặng (WCAG AA)</strong> · <strong style="color:var(--violet)">■ Journal</strong></span>
    </div>
    <div id="dlList"></div>

    <div class="sec-title"><span>14 Ambient Barks (PA & Thực thể)</span><span>JSON ambientBarks</span></div>
    <div class="card" style="margin-bottom:16px">
      <div class="table-wrap" style="max-height:360px"><table>
        <thead><tr><th>ID</th><th>Chương</th><th>Nguồn</th><th>Ngữ cảnh</th><th>Nội dung</th></tr></thead>
        <tbody>${{DATA.ambientBarks.map(b => `<tr><td><code>${{esc(b.id)}}</code></td><td><code>${{esc(b.chapter)}}</code></td><td><strong>${{esc(b.speaker)}}</strong></td><td style="color:var(--muted)">${{esc(b.context)}}</td><td>${{esc(b.copy || b.runtimeCopy)}}</td></tr>`).join("")}}</tbody>
      </table></div>
    </div>

    <div class="sec-title"><span>Voice Bible · Quy chuẩn Xưng hô & Diễn xuất</span><span>07/Voice Bible & Barks</span></div>
    <div class="card">
      <div class="table-wrap" style="max-height:360px"><table>
        <tbody>${{DATA.voiceBible.map(r => `<tr><td style="width:46px;color:var(--muted);font-family:var(--mono)">R${{r.row}}</td>${{r.cells.map(c => `<td>${{esc(c)}}</td>`).join("")}}</tr>`).join("")}}</tbody>
      </table></div>
    </div>
  `;

  const update = () => {{
    const q = fold(document.getElementById("dlQ").value.trim());
    const ch = document.getElementById("dlCh").value;
    const mode = document.getElementById("dlMode").value;
    const spk = document.getElementById("dlSpk").value;
    const vo = document.getElementById("dlVo").value;
    activeDlCh = ch;
    const list = DATA.dialogueLines.filter(l =>
      (!ch || l.chapter === ch) && (!mode || l.mode === mode) && (!spk || l.speaker === spk) &&
      (!vo || String(l.needsVO) === vo) &&
      (!q || fold(l.id + " " + l.speaker + " " + l.runtimeCopy + " " + l.context + " " + l.pocketNoteText + " " + l.stageDirection).includes(q))
    );
    document.getElementById("dlCount").textContent = `Hiển thị ${{list.length}} / ${{DATA.dialogueLines.length}} dòng thoại.`;
    document.getElementById("dlList").innerHTML = list.map(l => {{
      const cls = l.mode === "INNER_SUB_SILENT" ? "silent" : (l.needsVO ? "vo" : (l.mode === "CUT_TO_JOURNAL" ? "journal" : ""));
      return `
        <div class="dl-card ${{cls}}">
          <div>
            <div style="display:flex;gap:5px;flex-wrap:wrap;align-items:center">
              <button type="button" class="echip" onclick="openEntity('${{l.id}}')">${{l.id}}</button>
              <span class="pill">${{esc(l.chapter)}}</span>
            </div>
            <div style="font-weight:700;margin-top:6px;font-size:13.5px">${{esc(l.speaker)}}</div>
            <div style="display:flex;gap:4px;flex-wrap:wrap;margin-top:5px">
              <span class="pill ${{l.needsVO?'amber':'accent'}}">${{esc(l.mode)}}</span>
              ${{l.needsVO ? '<span class="pill ok">VO</span>' : ''}}
            </div>
          </div>
          <div>
            <div class="dl-copy ${{l.mode==='INNER_SUB_SILENT'?'thought':''}}">${{esc(l.runtimeCopy)}}</div>
            <div class="dl-meta">
              ${{l.context ? `<div><strong>Ngữ cảnh:</strong> ${{linkifyIds(l.context)}}</div>` : ""}}
              ${{l.pocketNoteText ? `<div style="color:var(--accent-hi)"><strong>Pocket Note:</strong> ${{esc(l.pocketNoteText)}}</div>` : ""}}
              ${{l.stageDirection ? `<div style="color:var(--violet)"><strong>Stage Direction:</strong> ${{esc(l.stageDirection)}} ${{l.timecodeCard ? ' · <code>' + esc(l.timecodeCard) + '</code>' : ''}}</div>` : ""}}
            </div>
          </div>
        </div>
      `;
    }}).join("") || '<div class="card" style="color:var(--muted)">Không tìm thấy dòng thoại nào khớp bộ lọc.</div>';
  }};
  ["dlQ","dlCh","dlMode","dlSpk","dlVo"].forEach(id => document.getElementById(id).addEventListener("input", update));
  update();
}}

/* ==================== 6. BUILT-IN RENDERED MARKDOWN REPORTS ==================== */
let activeReportId = DATA.reports[0] ? DATA.reports[0].id : "";
function openReport(id) {{
  activeReportId = id;
  renderedTabs.delete("reports");
  switchTab("reports");
}}

function renderMarkdown(md, imgBase) {{
  const lines = md.replace(/\\r\\n/g, "\\n").split("\\n");
  let html = [], i = 0;

  const inline = txt => {{
    let s = esc(txt);
    // Images: ![alt](src)
    s = s.replace(/!\\[([^\\]]*)\\]\\(([^)]+)\\)/g, (_, alt, src) => {{
      const resolved = src.startsWith("http") ? src : (imgBase + "/" + src);
      return `<img src="${{resolved}}" alt="${{alt}}" onclick="openSingleLightbox('${{resolved}}','${{alt}}')">`;
    }});
    // Inline code
    s = s.replace(/`([^`]+)`/g, "<code>$1</code>");
    // Bold & italic
    s = s.replace(/\\*\\*([^*]+)\\*\\*/g, "<strong>$1</strong>");
    s = s.replace(/\\*([^*]+)\\*/g, "<em>$1</em>");
    // Links (external open new tab, local show clean badge)
    s = s.replace(/\\[([^\\]]+)\\]\\(([^)]+)\\)/g, (_, label, href) => {{
      if (href.startsWith("http")) return `<a href="${{href}}" target="_blank" rel="noopener">${{label}}</a>`;
      return `<strong>${{label}}</strong> <code>${{href}}</code>`;
    }});
    return s;
  }};

  while (i < lines.length) {{
    const ln = lines[i];
    if (ln.trim().startsWith("```")) {{
      const code = []; i++;
      while (i < lines.length && !lines[i].trim().startsWith("```")) {{ code.push(lines[i]); i++; }}
      i++;
      html.push(`<pre><code>${{esc(code.join("\\n"))}}</code></pre>`);
      continue;
    }}
    if (/^---+$/.test(ln.trim())) {{ html.push("<hr style='border:none;border-top:1px solid var(--border);margin:16px 0'>"); i++; continue; }}
    const hm = ln.match(/^(#{{1,4}})\\s+(.+)$/);
    if (hm) {{
      const lvl = Math.min(hm[1].length + 1, 4);
      html.push(`<h${{lvl}} style="margin:16px 0 8px">${{inline(hm[2])}}</h${{lvl}}>`);
      i++; continue;
    }}
    if (ln.trim().startsWith(">")) {{
      const bq = [];
      while (i < lines.length && lines[i].trim().startsWith(">")) {{ bq.push(lines[i].replace(/^\\s*>\\s?/, "")); i++; }}
      const rawBq = bq.join("\\n");
      const warn = /\\[!IMPORTANT\\]|\\[!WARNING\\]|\\[!CAUTION\\]/.test(rawBq);
      const cleanBq = rawBq.replace(/\\[!(NOTE|TIP|IMPORTANT|WARNING|CAUTION)\\]\\s*/g, "");
      html.push(`<blockquote class="${{warn?'warn':''}}">${{cleanBq.split("\\n").map(inline).join("<br>")}}</blockquote>`);
      continue;
    }}
    // GFM Table
    if (ln.includes("|") && i + 1 < lines.length && /^\\s*\\|?[\\s:\\-|]+\\|?\\s*$/.test(lines[i + 1])) {{
      const parseRow = r => r.trim().replace(/^\\|/, "").replace(/\\|$/, "").split("|").map(c => c.trim());
      const head = parseRow(ln); i += 2;
      const rows = [];
      while (i < lines.length && lines[i].includes("|") && lines[i].trim()) {{ rows.push(parseRow(lines[i])); i++; }}
      html.push(`<div style="overflow-x:auto"><table><thead><tr>${{head.map(c => `<th>${{inline(c)}}</th>`).join("")}}</tr></thead><tbody>${{rows.map(r => `<tr>${{r.map(c => `<td>${{inline(c)}}</td>`).join("")}}</tr>`).join("")}}</tbody></table></div>`);
      continue;
    }}
    if (/^\\s*[-*]\\s+/.test(ln)) {{
      const items = [];
      while (i < lines.length && /^\\s*[-*]\\s+/.test(lines[i])) {{ items.push(lines[i].replace(/^\\s*[-*]\\s+/, "")); i++; }}
      html.push(`<ul>${{items.map(it => `<li>${{inline(it)}}</li>`).join("")}}</ul>`);
      continue;
    }}
    if (/^\\s*\\d+\\.\\s+/.test(ln)) {{
      const items = [];
      while (i < lines.length && /^\\s*\\d+\\.\\s+/.test(lines[i])) {{ items.push(lines[i].replace(/^\\s*\\d+\\.\\s+/, "")); i++; }}
      html.push(`<ol style="padding-left:22px;color:var(--text-2)">${{items.map(it => `<li style="margin:4px 0">${{inline(it)}}</li>`).join("")}}</ol>`);
      continue;
    }}
    if (ln.trim()) html.push(`<p>${{inline(ln)}}</p>`);
    i++;
  }}
  return html.join("");
}}

function renderReports() {{
  const groups = [...new Set(DATA.reports.map(r => r.group))];
  const cur = DATA.reports.find(r => r.id === activeReportId) || DATA.reports[0];

  const sideHtml = groups.map(g => `
    <div style="margin-bottom:12px">
      <div class="nav-label" style="padding-left:4px">${{esc(g)}}</div>
      ${{DATA.reports.filter(r => r.group === g).map(r => `
        <a href="#" class="toc-link ${{r.id===cur.id?'active':''}}" title="${{esc(r.path)}}" onclick="event.preventDefault();activeReportId='${{r.id}}';renderReports()">
          <div style="font-weight:${{r.id===cur.id?'650':'500'}};overflow:hidden;text-overflow:ellipsis;white-space:nowrap">${{esc(r.title.replace(/^THE LAST NIGHT SHIFT\\s*·\\s*/i, "").replace(/^Ca [Tt]rực [Cc]uối [Cc]ùng\\s*[—·-]\\s*/i, ""))}}</div>
          <div style="font-size:10.8px;font-family:var(--mono);opacity:0.65">${{esc(r.filename)}}</div>
        </a>
      `).join("")}}
    </div>
  `).join("");

  document.getElementById("tab-reports").innerHTML = `
    <div class="reader-shell">
      <aside class="toc-box">
        <div style="font-size:12px;font-weight:700;margin-bottom:8px;color:var(--text)">Danh mục Hồ sơ (${{DATA.reports.length}})</div>
        <div class="toc-list">${{sideHtml}}</div>
      </aside>
      <article class="article-box">
        <div class="article-inner">
          <div style="display:flex;justify-content:space-between;align-items:center;gap:10px;flex-wrap:wrap;padding-bottom:14px;margin-bottom:18px;border-bottom:1px solid var(--border)">
            <div>
              <span class="pill accent">${{esc(cur.group)}}</span>
              <code style="margin-left:6px">${{esc(cur.path)}}</code>
            </div>
            <div style="display:flex;gap:6px">
              <button class="mini-btn" onclick="copyText('${{esc(cur.path)}}','Đã copy đường dẫn tệp')">Copy đường dẫn</button>
              <button class="mini-btn" onclick="togglePin({{key:'rep-${{cur.id}}',type:'report',id:'${{cur.id}}',label:'Hồ sơ · ${{esc(cur.filename)}}'}})">Ghim</button>
            </div>
          </div>
          ${{renderMarkdown(cur.md, cur.imgBase)}}
        </div>
      </article>
    </div>
  `;
}}

/* ==================== 7. VISUAL GALLERY & PRO LIGHTBOX ==================== */
let galGroup = "all";
let lbList = [];
let lbIndex = 0;

function openGalleryLightbox(idx) {{
  lbList = DATA.gallery.filter(g => galGroup === "all" || g.group === galGroup);
  lbIndex = idx;
  showLightboxItem();
}}
function openSingleLightbox(src, title) {{
  lbList = [{{ src, title, rel: src }}];
  lbIndex = 0;
  showLightboxItem();
}}
function showLightboxItem() {{
  const item = lbList[lbIndex]; if (!item) return;
  const img = document.getElementById("lbImg");
  img.classList.remove("zoom1");
  img.src = item.src;
  document.getElementById("lbTitle").textContent = item.title;
  document.getElementById("lbMeta").textContent = `${{lbIndex + 1}}/${{lbList.length}} · ${{item.rel}}`;
  document.getElementById("lbZoomBtn").textContent = "Phóng 100%";
  document.getElementById("lightbox").classList.add("open");
}}
function stepLightbox(dir) {{
  if (lbList.length <= 1) return;
  lbIndex = (lbIndex + dir + lbList.length) % lbList.length;
  showLightboxItem();
}}
function toggleZoom() {{
  const img = document.getElementById("lbImg");
  const z = img.classList.toggle("zoom1");
  document.getElementById("lbZoomBtn").textContent = z ? "Thu vừa màn" : "Phóng 100%";
}}
function closeLightbox() {{ document.getElementById("lightbox").classList.remove("open"); }}

function renderVisuals() {{
  const groups = ["all", ...new Set(DATA.gallery.map(g => g.group))];
  const shown = DATA.gallery.filter(g => galGroup === "all" || g.group === galGroup);
  document.getElementById("tab-visuals").innerHTML = `
    <div class="subtabs" id="galTabs">
      ${{groups.map(g => `<button class="stab ${{g===galGroup?'active':''}}" data-g="${{esc(g)}}">${{g==='all'?'Tất cả ('+DATA.gallery.length+')':esc(g)}}</button>`).join("")}}
    </div>
    <div class="grid grid-3">
      ${{shown.map((g, idx) => `
        <div class="gal-card" onclick="openGalleryLightbox(${{idx}})">
          <div class="gal-thumb ${{g.group==='Bản vẽ 2D'||g.rel.endsWith('.png')?'plan':''}}">
            <img src="${{esc(g.src)}}" alt="${{esc(g.title)}}" loading="lazy">
            <span class="gal-tag">${{esc(g.group)}}</span>
          </div>
          <div class="gal-cap">
            <div class="t">${{esc(g.title)}}</div>
            <div class="p">${{esc(g.rel)}}</div>
          </div>
        </div>
      `).join("")}}
    </div>
  `;
  document.getElementById("galTabs").addEventListener("click", e => {{
    const b = e.target.closest("button[data-g]");
    if (b) {{ galGroup = b.dataset.g; renderVisuals(); }}
  }});
}}

/* ==================== 8. PRODUCTION: BACKLOG, QA & CODEBASE ==================== */
let prodSub = "backlog";
function renderProduction() {{
  document.getElementById("tab-production").innerHTML = `
    <div class="subtabs" id="prodTabs">
      <button class="stab ${{prodSub==='backlog'?'active':''}}" data-ps="backlog">Backlog (100 Task)</button>
      <button class="stab ${{prodSub==='qa'?'active':''}}" data-ps="qa">QA Matrix (150 Ca)</button>
      <button class="stab ${{prodSub==='codebase'?'active':''}}" data-ps="codebase">Kiến trúc Unity & Tools</button>
    </div>
    <div id="prodBody"></div>
  `;
  document.getElementById("prodTabs").addEventListener("click", e => {{
    const b = e.target.closest("button[data-ps]");
    if (b) {{ prodSub = b.dataset.ps; renderProduction(); }}
  }});

  const host = document.getElementById("prodBody");
  if (prodSub === "backlog") {{
    const rows = DATA.sheets["Backlog"].rows;
    host.innerHTML = `<div class="card">
      <div class="filter-bar">
        <input id="blQ" type="search" style="flex:1" placeholder="Lọc task theo ID, mô tả, vai trò...">
        <select id="blMs"><option value="">Mọi Milestone</option>${{["M0","M1","M2","M3","M4","M5"].map(m=>`<option>${{m}}</option>`).join("")}}</select>
        <select id="blSt"><option value="">Mọi trạng thái</option><option>Hoàn thành</option><option>Đang làm</option><option>Chờ duyệt</option><option>Chưa làm</option></select>
      </div>
      <div class="table-wrap"><table>
        <thead><tr><th>ID</th><th>Mốc</th><th>Ưu tiên</th><th>Trạng thái</th><th>Phụ thuộc</th><th>Nội dung & Điều kiện Pass</th></tr></thead>
        <tbody id="blTbody"></tbody>
      </table></div>
    </div>`;
    const upd = () => {{
      const q = fold(document.getElementById("blQ").value.trim());
      const ms = document.getElementById("blMs").value;
      const st = document.getElementById("blSt").value;
      const list = rows.filter(r => (!ms || r.Milestone===ms) && (!st || r.Status===st) && (!q || fold(r.ID+" "+r.Task+" "+r.Role).includes(q)));
      document.getElementById("blTbody").innerHTML = list.map(r => `<tr><td><button type="button" class="echip" onclick="openEntity('${{r.ID}}')">${{r.ID}}</button></td><td><strong>${{esc(r.Milestone)}}</strong></td><td><span class="pill">${{esc(r.Priority)}}/${{esc(r.Effort)}}</span></td><td>${{statusPill(r.Status)}}</td><td>${{linkifyIds(r["Depends on"]||"—")}}</td><td>${{linkifyIds(r.Task)}}</td></tr>`).join("");
    }};
    ["blQ","blMs","blSt"].forEach(id => document.getElementById(id).addEventListener("input", upd));
    upd();
  }} else if (prodSub === "qa") {{
    const rows = DATA.sheets["QA"].rows;
    host.innerHTML = `<div class="card">
      <div class="filter-bar">
        <input id="qaQ" type="search" style="flex:1" placeholder="Lọc QA theo ID, chương, bước thử, build...">
        <select id="qaSt"><option value="">Mọi trạng thái</option><option>Pass</option><option>Đạt</option><option>Đạt rà tài liệu</option><option>Đang làm</option><option>Chờ duyệt</option><option>Chưa test</option></select>
      </div>
      <div class="table-wrap"><table>
        <thead><tr><th>ID</th><th>Chương</th><th>Trạng thái</th><th>Build</th><th>Bước thử & Kỳ vọng</th><th>Kết quả Thực tế</th></tr></thead>
        <tbody id="qaTbody"></tbody>
      </table></div>
    </div>`;
    const upd = () => {{
      const q = fold(document.getElementById("qaQ").value.trim());
      const st = document.getElementById("qaSt").value;
      const list = rows.filter(r => (!st || r.Status===st) && (!q || fold(r.ID+" "+r.Chapter+" "+r.Steps+" "+r.Expected+" "+r.Build+" "+r.Actual).includes(q)));
      document.getElementById("qaTbody").innerHTML = list.map(r => `<tr><td><code>${{esc(r.ID)}}</code></td><td>${{linkifyIds(r.Chapter)}}</td><td>${{statusPill(r.Status)}}</td><td><code>${{esc(r.Build||"—")}}</code></td><td>${{linkifyIds(r.Steps)}}<div style="color:var(--muted);font-size:12px;margin-top:2px">→ ${{linkifyIds(r.Expected)}}</div></td><td style="font-size:12px">${{esc(r.Actual||"—")}}</td></tr>`).join("");
    }};
    ["qaQ","qaSt"].forEach(id => document.getElementById(id).addEventListener("input", upd));
    upd();
  }} else {{
    const cb = DATA.codebase;
    const cli = `python docs/agent/project_docs.py dashboard             # Bảng KPI sống + mục chờ duyệt
python docs/agent/project_docs.py brief CH01            # Hồ sơ 360° cho Chương / Task / LOC / Vật chứng / DEC
python docs/agent/project_docs.py search "PROP-XK12"    # Tìm toàn văn không dấu khắp Core 01–07 + JSON + MD
python docs/agent/project_docs.py decisions --pending   # Danh sách quyết định chờ duyệt
python docs/agent/project_docs.py build-reference       # Tái biên dịch docs/reference/ & portal.html
python docs/agent/project_docs.py audit-docs            # Cổng kiểm 6 lớp toàn repo`;
    host.innerHTML = `
      <div class="card" style="margin-bottom:16px">
        <div class="card-head">
          <h3>Lệnh CLI v2.0 cho Chủ Dự án & AI Agent</h3>
          <button class="mini-btn" onclick="copyText(this.dataset.cli,'Đã copy bộ lệnh CLI v2.0')" data-cli="${{esc(cli)}}">Copy lệnh</button>
        </div>
        <pre>${{esc(cli)}}</pre>
      </div>
      <div class="card" style="margin-bottom:16px">
        <div class="card-head"><h3>Unity 6.3 LTS · ${{cb.scenes.length}} Scenes · ${{cb.editor_cs.length}} Editor · ${{cb.runtime_cs_count}} Runtime C# · ${{cb.shaders.length}} Shaders</h3></div>
        <div style="margin-bottom:10px;font-size:12.5px"><strong>Scenes:</strong> ${{cb.scenes.map(s=>`<code>${{esc(s)}}</code>`).join(" ")}}</div>
        <div style="margin-bottom:12px;font-size:12.5px"><strong>Shaders:</strong> ${{cb.shaders.map(s=>`<code>${{esc(s)}}</code>`).join(" ")}}</div>
        <div class="table-wrap"><table>
          <thead><tr><th>Phân hệ Runtime C#</th><th>Danh sách Script</th></tr></thead>
          <tbody>${{Object.entries(cb.runtime_categories).map(([k,v]) => `<tr><td><strong>${{esc(k)}}</strong> (${{v.length}})</td><td>${{v.map(f=>`<code>${{esc(f)}}</code>`).join(" ")}}</td></tr>`).join("")}}</tbody>
        </table></div>
      </div>
      <div class="card">
        <div class="card-head"><h3>Bộ Công cụ Sản xuất (<code>tools/</code>)</h3></div>
        <div class="table-wrap"><table>
          <thead><tr><th>Nhóm công cụ</th><th>Tệp</th></tr></thead>
          <tbody>${{Object.entries(cb.tool_groups).map(([k,v]) => `<tr><td><strong>${{esc(k)}}</strong> (${{v.length}})</td><td>${{v.map(f=>`<code>${{esc(f.split('/').pop())}}</code>`).join(" ")}}</td></tr>`).join("")}}</tbody>
        </table></div>
      </div>
    `;
  }}
}}

/* ==================== COMMAND PALETTE (CTRL+K) ==================== */
const SEARCH_INDEX = DATA.searchItems.map(it => ({{ ...it, _f: fold(it.id + " " + it.title + " " + it.source + " " + it.body) }}));
const CMD_CATS = [
  ["all","Tất cả"], ["core_doc","Core 01–06"], ["dialogue","Thoại"], ["decision","Quyết định"],
  ["evidence","Vật chứng"], ["puzzle","Puzzle"], ["event","Event"], ["task","Backlog"],
  ["qa","QA"], ["canon","Canon"], ["location","LOC"], ["report","Báo cáo"]
];
let cmdCat = "all", cmdSel = 0, cmdShown = [];

function openCmd() {{
  document.getElementById("cmdBackdrop").classList.add("open");
  renderCmdCats();
  renderCmdList();
  const inp = document.getElementById("cmdInput");
  inp.focus(); inp.select();
}}
function closeCmd() {{ document.getElementById("cmdBackdrop").classList.remove("open"); }}

function renderCmdCats() {{
  document.getElementById("cmdCats").innerHTML = CMD_CATS.map(([k, l]) =>
    `<button class="cmd-cat ${{k===cmdCat?'active':''}}" onclick="cmdCat='${{k}}';cmdSel=0;renderCmdCats();renderCmdList()">${{l}}</button>`
  ).join("");
}}

function renderCmdList() {{
  const rawQ = document.getElementById("cmdInput").value.trim();
  const q = fold(rawQ);
  const terms = q ? q.split(/\\s+/).filter(Boolean) : [];
  let matches = SEARCH_INDEX.filter(it => cmdCat === "all" || it.kind === cmdCat);
  if (terms.length) {{
    matches = matches.filter(it => terms.every(t => it._f.includes(t)));
    matches.sort((a, b) => (fold(a.id + " " + a.title).includes(q) ? 0 : 1) - (fold(b.id + " " + b.title).includes(q) ? 0 : 1));
  }}
  cmdShown = matches.slice(0, 40);
  if (cmdSel >= cmdShown.length) cmdSel = 0;
  document.getElementById("cmdCount").textContent = terms.length ? `${{matches.length}} kết quả khớp "${{rawQ}}"` : `${{matches.length}} mục trong kho tri thức`;
  document.getElementById("cmdList").innerHTML = cmdShown.map((it, idx) => `
    <div class="cmd-item ${{idx===cmdSel?'sel':''}}" onmouseenter="cmdSel=${{idx}}" onclick="activateCmdItem(${{idx}})">
      <div class="top">
        <span class="pill accent">${{esc(it.kind)}}</span>
        <span class="tit">${{highlightMatch(it.title, rawQ)}}</span>
        <code style="margin-left:auto">${{esc(it.source)}}</code>
      </div>
      <div class="snip">${{highlightMatch(it.body.slice(0, 210), rawQ)}}${{it.body.length>210?'…':''}}</div>
    </div>
  `).join("") || '<div style="padding:20px;text-align:center;color:var(--muted)">Không tìm thấy kết quả phù hợp.</div>';
}}

function activateCmdItem(idx) {{
  const it = cmdShown[idx]; if (!it) return;
  closeCmd();
  if (it.kind === "core_doc") {{
    const num = it.id.replace("CORE", "");
    const secTitle = it.title.split("§").slice(1).join("§").trim();
    activeCore = num; renderedTabs.delete("reader"); switchTab("reader");
    const doc = DATA.coreReader[num];
    const sIdx = doc ? doc.sections.findIndex(s => s.heading === secTitle) : -1;
    if (sIdx >= 0) setTimeout(() => document.getElementById("sec-" + sIdx)?.scrollIntoView({{ behavior: "smooth" }}), 80);
  }} else if (it.kind === "report") {{
    const rep = DATA.reports.find(r => r.path === it.path);
    if (rep) openReport(rep.id);
  }} else {{
    openEntity(it.id);
  }}
}}

document.getElementById("openCmdBtn").addEventListener("click", openCmd);
document.getElementById("cmdBackdrop").addEventListener("click", e => {{ if (e.target.id === "cmdBackdrop") closeCmd(); }});
document.getElementById("cmdInput").addEventListener("input", () => {{ cmdSel = 0; renderCmdList(); }});

/* ==================== 360° ENTITY DOSSIER DRAWER ==================== */
let currentEntityId = "";
function openEntity(id) {{
  const key = String(id || "").trim().toUpperCase();
  if (!key) return;
  currentEntityId = key;
  const rx = new RegExp("(?<![A-Za-z0-9_])" + key.replace(/[.*+?^${{}}()|[\\]\\\\]/g, "\\\\$&") + "(?![A-Za-z0-9_])", "i");
  const hitRow = r => rx.test(Object.values(r).join(" "));

  document.getElementById("drawerTitle").textContent = key;
  document.getElementById("drawerCopyBtn").onclick = () => copyText(`python docs/agent/project_docs.py brief ${{key}}`, `Đã copy lệnh brief ${{key}}`);
  document.getElementById("drawerPinBtn").onclick = () => togglePin({{ key: "ent-" + key, type: "entity", id: key, label: "ID · " + key }});

  const sections = [];

  // 1. Backlog exact or mentioning
  const blExact = DATA.sheets["Backlog"].rows.find(r => r.ID.toUpperCase() === key);
  if (blExact) {{
    const unlocks = DATA.sheets["Backlog"].rows.filter(r => (r["Depends on"] || "").toUpperCase().split(",").map(x=>x.trim()).includes(key)).map(r => r.ID);
    sections.push({{
      title: "Backlog Task · " + blExact.Milestone,
      html: `<div class="drawer-row">
        <div style="display:flex;gap:6px;flex-wrap:wrap;margin-bottom:6px">${{statusPill(blExact.Status)}} <span class="pill">${{esc(blExact.Priority)}}/${{esc(blExact.Effort)}}</span> <span class="pill">${{esc(blExact.Role)}}</span></div>
        <div>${{linkifyIds(blExact.Task)}}</div>
        <div style="margin-top:6px;font-size:12px;color:var(--muted)"><strong>Phụ thuộc:</strong> ${{linkifyIds(blExact["Depends on"] || "Không có")}}</div>
        ${{unlocks.length ? `<div style="margin-top:3px;font-size:12px;color:var(--accent-hi)"><strong>Mở khóa cho:</strong> ${{unlocks.map(u=>`<button type="button" class="echip" onclick="openEntity('${{u}}')">${{u}}</button>`).join(" ")}}</div>` : ""}}
      </div>`
    }});
  }}

  // 2. Decisions
  const decs = DATA.decisions.filter(d => d.id.toUpperCase() === key || rx.test(d.chapter + " " + d.decision));
  if (decs.length) {{
    sections.push({{
      title: `Quyết định liên quan (${{decs.length}})`,
      html: decs.slice().reverse().slice(0, 8).map(d => `
        <div class="drawer-row">
          <div style="display:flex;justify-content:space-between;gap:6px;margin-bottom:4px;flex-wrap:wrap">
            <strong>${{esc(d.id)}}</strong> ${{statusPill(d.status)}}
          </div>
          <div style="font-size:12.4px;color:var(--text-2)">${{esc(d.decision)}}</div>
        </div>
      `).join("")
    }});
  }}

  // 3. Key sheets lookup
  const lookups = [
    ["Chapter gates", "Cổng Chương"],
    ["Locations", "Không gian / Tọa độ"],
    ["Evidence Specs", "Đặc tả Vật chứng"],
    ["Provenance Matrix", "Xuất xứ & Provenance"],
    ["Puzzle specs", "Puzzle"],
    ["Events", "Events"],
    ["Patients", "Bệnh nhân"],
    ["Plot twists", "Plot Twist"],
    ["Ending Matrix", "Kết thúc"],
    ["PZ10 Matrix", "Chất vấn PZ10"],
    ["Timeline", "Timeline"],
    ["Canon Matrix", "Canon Matrix"],
    ["Canon checks", "Canon Checks"],
    ["QA", "Ca kiểm thử QA"]
  ];
  for (const [sname, label] of lookups) {{
    const sh = DATA.sheets[sname];
    if (!sh) continue;
    const hits = sh.rows.filter(hitRow);
    if (!hits.length) continue;
    sections.push({{
      title: `${{label}} (${{hits.length}})`,
      html: hits.slice(0, 6).map(r => `
        <div class="drawer-row">
          <strong>${{esc(r[sh.headers[0]] || "")}}</strong>
          ${{sh.headers.slice(1, 5).filter(h => r[h]).map(h => `<div style="font-size:12.2px;color:var(--text-2);margin-top:2px"><strong>${{esc(h)}}:</strong> ${{esc(String(r[h]).slice(0, 260))}}</div>`).join("")}}
        </div>
      `).join("")
    }});
  }}

  // 4. Dialogue
  const dls = DATA.dialogueLines.filter(l => l.id.toUpperCase() === key || l.chapter.toUpperCase() === key || rx.test(l.context + " " + l.runtimeCopy));
  if (dls.length) {{
    sections.push({{
      title: `Thoại liên quan (${{dls.length}})`,
      html: dls.slice(0, 6).map(l => `
        <div class="drawer-row">
          <div style="display:flex;gap:6px;align-items:center;margin-bottom:3px"><strong>${{esc(l.id)}}</strong> <span class="pill">${{esc(l.speaker)}}</span> <span class="pill accent">${{esc(l.mode)}}</span></div>
          <div style="font-size:12.8px">${{esc(l.runtimeCopy)}}</div>
        </div>
      `).join("")
    }});
  }}

  document.getElementById("drawerBody").innerHTML = sections.length
    ? sections.map(s => `<div class="drawer-sec"><h4>${{esc(s.title)}}</h4>${{s.html}}</div>`).join("")
    : `<div style="color:var(--muted);padding:16px">Không tìm thấy bản ghi cấu trúc nào cho <code>${{esc(key)}}</code>. Thử tìm toàn văn bằng <code>Ctrl+K</code>.</div>`;

  document.getElementById("drawerBackdrop").classList.add("open");
}}
function closeDrawer() {{ document.getElementById("drawerBackdrop").classList.remove("open"); }}
document.getElementById("drawerBackdrop").addEventListener("click", e => {{ if (e.target.id === "drawerBackdrop") closeDrawer(); }});

/* ==================== KEYBOARD SHORTCUTS ==================== */
window.addEventListener("keydown", e => {{
  const cmdOpen = document.getElementById("cmdBackdrop").classList.contains("open");
  const lbOpen = document.getElementById("lightbox").classList.contains("open");
  if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === "k") {{ e.preventDefault(); openCmd(); return; }}
  if (e.key === "/" && !cmdOpen && !["INPUT","TEXTAREA","SELECT"].includes(document.activeElement?.tagName)) {{ e.preventDefault(); openCmd(); return; }}
  if (e.key === "Escape") {{ closeCmd(); closeDrawer(); closeLightbox(); return; }}
  if (cmdOpen) {{
    if (e.key === "ArrowDown") {{ e.preventDefault(); cmdSel = Math.min(cmdSel + 1, Math.max(cmdShown.length - 1, 0)); renderCmdList(); }}
    else if (e.key === "ArrowUp") {{ e.preventDefault(); cmdSel = Math.max(cmdSel - 1, 0); renderCmdList(); }}
    else if (e.key === "Enter") {{ e.preventDefault(); activateCmdItem(cmdSel); }}
  }} else if (lbOpen) {{
    if (e.key === "ArrowLeft") stepLightbox(-1);
    else if (e.key === "ArrowRight") stepLightbox(1);
  }}
}});

/* ==================== BOOT & DEEP-LINK HASH ==================== */
document.getElementById("nbPending").textContent = DATA.metrics.pending_decisions.length + DATA.metrics.pending_tasks.length + 1;
document.getElementById("nbDec").textContent = DATA.decisions.length;
document.getElementById("nbDl").textContent = DATA.dialogueLines.length;
document.getElementById("nbRep").textContent = DATA.reports.length;
document.getElementById("nbVis").textContent = DATA.gallery.length;
document.getElementById("nbTask").textContent = DATA.metrics.counts.backlog_total;
document.getElementById("footHash").textContent = DATA.sumsDigest.slice(0, 10);
renderPins();
renderedTabs.add("overview");
renderOverview();

(function applyHashRoute() {{
  const raw = (location.hash || "").replace(/^#/, "");
  if (!raw) return;
  const params = new URLSearchParams(raw);
  if (params.get("theme") === "light") applyTheme(true);
  else if (params.get("theme") === "dark") applyTheme(false);
  if (params.get("core") && DATA.coreReader[params.get("core")]) activeCore = params.get("core");
  if (params.get("ch")) activeCh = params.get("ch").toUpperCase();
  const tab = params.get("tab");
  if (tab && TAB_TITLES[tab]) switchTab(tab);
  if (params.get("entity")) openEntity(params.get("entity"));
  if (params.get("cmd") === "1") {{ openCmd(); if (params.get("q")) {{ document.getElementById("cmdInput").value = params.get("q"); renderCmdList(); }} }}
}})();
</script>
</body>
</html>
"""
