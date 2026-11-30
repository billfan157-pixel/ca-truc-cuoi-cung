"""Offline Single-File Executive Knowledge Portal Builder for Ca trực cuối cùng.

Generates `docs/reference/portal.html` — a zero-dependency, 100% offline HTML5
reference workstation tailored for the Human Project Owner (người chủ đọc),
featuring instant Vietnamese accent-tolerant search, live KPIs, Chapter Explorer,
Core 01–06 reader, Decision & Canon Ledger, DEC-VO-01 Dialogue browser, Visual
Blueprint Lightbox gallery, and Backlog/QA/Codebase Atlas.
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
    """Collect relative links (from docs/reference/) to key architectural & visual assets."""
    candidates = [
        ("campus/campus-master-plan.png", "Mặt bằng Tổng thể Campus V2.0 (100×110 m)", "Bản vẽ Kiến trúc"),
        ("campus/campus-floors-B1-3F.png", "Mặt bằng Chi tiết 4 Tầng B1–3F (Hình 1b)", "Bản vẽ Kiến trúc"),
        ("campus/campus-sections.png", "Mặt cắt Ngang/Dọc & Cao độ Campus V2.0", "Bản vẽ Kiến trúc"),
        ("campus/evidence/campus-showcase-6panel.jpg", "Bảng Đối chiếu 6 Khung hình N/R/B — Campus V2.0", "Nghiệm thu Campus V2"),
        ("campus/evidence/before-after-ap00-exterior.jpg", "Trước / Sau — Ngoại cảnh Cổng & Khối K-A (AP00)", "Trước / Sau"),
        ("campus/evidence/before-after-ap01-courtyard.jpg", "Trước / Sau — Sân trong & Tầm nhìn Quần thể (AP01)", "Trước / Sau"),
        ("campus/evidence/before-after-room101-lightcourt.jpg", "Trước / Sau — Phòng 101 & Giếng trời (LOC03)", "Trước / Sau"),
        ("campus/evidence/campus-b1-e05b-R.jpg", "Tầng hầm B1 — Cửa sau bịt & Dấu vữa E05b (R)", "Nghiệm thu Campus V2"),
        ("campus/evidence/campus-upper-s1-loc05-R.jpg", "Trục thang S1 & Tầng trên LOC05 (R)", "Nghiệm thu Campus V2"),
        ("prototype/loc03-reference.png", "Bảng Đối chiếu Tham khảo 2D — Phòng 101 (TASK023)", "Tư liệu M0/M1"),
        ("prototype/floor-plan.png", "Mặt bằng Nháp M0 — LOC01–LOC04 (TASK022)", "Tư liệu M0/M1"),
        ("prototype/section.png", "Mặt cắt Nháp M0 — Khu A & B1 (TASK022)", "Tư liệu M0/M1"),
    ]
    gallery: list[dict[str, str]] = []
    for rel, title, group in candidates:
        if (DOCS / rel).exists():
            gallery.append({"src": f"../{rel}", "title": title, "group": group, "rel": f"docs/{rel}"})
    return gallery


def _collect_report_links() -> list[dict[str, str]]:
    """Collect active Operations & Tier 3 Markdown reports for quick launch."""
    groups = [
        ("operations", "Vận hành & Cổng duyệt đang mở"),
        ("campus", "Quần thể Campus V2.0"),
        ("ch01r", "Chương 01 & Tái cấu trúc CH01-R"),
        ("graphics", "Đồ họa & Đại tu Môi trường"),
        ("prototype", "Mốc nền M0 / M1 Prototype"),
    ]
    out: list[dict[str, str]] = []
    for sub, grp in groups:
        folder = DOCS / sub
        if not folder.exists():
            continue
        for md in sorted(folder.glob("*.md")):
            txt = md.read_text(encoding="utf-8", errors="replace")
            title = next((ln.lstrip("# ").strip() for ln in txt.splitlines() if ln.startswith("#")), md.name)
            out.append({
                "group": grp,
                "title": title,
                "path": f"docs/{sub}/{md.name}",
                "href": f"../{sub}/{md.name}",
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
    """Build complete self-contained HTML string for docs/reference/portal.html."""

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

    # Core 01–06 structured sections for in-browser reading
    core_reader = {}
    for num, (fname, label) in CORE_DOCX.items():
        d = docx_data[num]
        core_reader[num] = {
            "label": label,
            "filename": fname,
            "sha256": sums_map.get(fname, ""),
            "mediaCount": d["media_count"],
            "sections": [
                {
                    "heading": s["heading"],
                    "level": s["level"],
                    "chunks": s["chunks"],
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
            "Ending Matrix": sheet_payload("Ending Matrix"),
            "PZ10 Matrix": sheet_payload("PZ10 Matrix"),
            "Patients": sheet_payload("Patients"),
            "Timeline": sheet_payload("Timeline"),
            "Locations": sheet_payload("Locations"),
            "Backlog": sheet_payload("Backlog"),
            "QA": sheet_payload("QA"),
            "Assets": sheet_payload("Assets"),
        },
        "codebase": codebase,
        "gallery": _collect_visual_gallery(),
        "reports": _collect_report_links(),
        "searchItems": search_items,
    }

    data_js = _safe_json_embed(payload)

    return f"""<!DOCTYPE html>
<html lang="vi">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>Ca trực cuối cùng · Kho Tham chiếu & Điều hành Dự án</title>
<style>
:root {{
  --bg: #0c1014;
  --surface: #131920;
  --surface-2: #1a222b;
  --surface-3: #222c37;
  --border: #2a3644;
  --text: #e8edf2;
  --muted: #93a3b5;
  --accent: #4fb3ad;
  --accent-soft: rgba(79,179,173,0.14);
  --amber: #e2a94b;
  --amber-soft: rgba(226,169,75,0.16);
  --danger: #e06c75;
  --danger-soft: rgba(224,108,117,0.16);
  --ok: #59c173;
  --ok-soft: rgba(89,193,115,0.16);
  --violet: #a78bfa;
  --violet-soft: rgba(167,139,250,0.15);
  --radius: 10px;
  --font: system-ui, -apple-system, "Segoe UI", Roboto, "Noto Sans", Arial, sans-serif;
  --mono: ui-monospace, SFMono-Regular, Consolas, "Cascadia Code", monospace;
}}
body.light {{
  --bg: #f4f1ea;
  --surface: #fcfaf6;
  --surface-2: #f0ece2;
  --surface-3: #e5dfd2;
  --border: #d5cdc0;
  --text: #1c2228;
  --muted: #5a6672;
  --accent: #1d7a74;
  --accent-soft: rgba(29,122,116,0.12);
  --amber: #a86b08;
  --amber-soft: rgba(168,107,8,0.13);
  --danger: #b8323e;
  --danger-soft: rgba(184,50,62,0.12);
  --ok: #1d7f3e;
  --ok-soft: rgba(29,127,62,0.12);
  --violet: #5e3fc7;
  --violet-soft: rgba(94,63,199,0.12);
}}
* {{ box-sizing: border-box; }}
html, body {{ margin: 0; padding: 0; background: var(--bg); color: var(--text); font-family: var(--font); font-size: 14px; line-height: 1.55; }}
a {{ color: var(--accent); text-decoration: none; }}
a:hover {{ text-decoration: underline; }}
code {{ font-family: var(--mono); font-size: 12px; background: var(--surface-3); padding: 1px 5px; border-radius: 4px; }}
.app {{ display: grid; grid-template-columns: 248px 1fr; min-height: 100vh; }}
.sidebar {{ background: var(--surface); border-right: 1px solid var(--border); padding: 18px 14px; position: sticky; top: 0; height: 100vh; overflow-y: auto; display: flex; flex-direction: column; gap: 14px; }}
.brand {{ border-bottom: 1px solid var(--border); padding-bottom: 14px; }}
.brand .eyebrow {{ font-size: 10px; letter-spacing: 0.14em; text-transform: uppercase; color: var(--accent); font-weight: 700; }}
.brand h1 {{ font-size: 17px; margin: 4px 0 2px; line-height: 1.25; }}
.brand .sub {{ font-size: 11px; color: var(--muted); }}
.nav {{ display: flex; flex-direction: column; gap: 4px; }}
.nav button {{ display: flex; align-items: center; justify-content: space-between; width: 100%; background: transparent; border: 1px solid transparent; color: var(--text); padding: 9px 11px; border-radius: 8px; cursor: pointer; font-size: 13px; text-align: left; transition: all .12s; }}
.nav button:hover {{ background: var(--surface-2); }}
.nav button.active {{ background: var(--accent-soft); border-color: var(--accent); color: var(--accent); font-weight: 600; }}
.nav .badge {{ font-size: 11px; font-family: var(--mono); color: var(--muted); background: var(--surface-2); padding: 1px 6px; border-radius: 99px; }}
.nav button.active .badge {{ background: var(--accent); color: #091214; }}
.sidebar-foot {{ margin-top: auto; border-top: 1px solid var(--border); padding-top: 12px; font-size: 11px; color: var(--muted); display: flex; flex-direction: column; gap: 8px; }}
.theme-btn {{ background: var(--surface-2); color: var(--text); border: 1px solid var(--border); padding: 7px 10px; border-radius: 7px; cursor: pointer; font-size: 12px; }}
.theme-btn:hover {{ border-color: var(--accent); }}
.main {{ padding: 22px 28px 48px; max-width: 1440px; width: 100%; }}
.topbar {{ display: flex; gap: 12px; align-items: center; justify-content: space-between; margin-bottom: 20px; flex-wrap: wrap; }}
.quick-search {{ flex: 1; min-width: 260px; max-width: 560px; position: relative; }}
.quick-search input {{ width: 100%; background: var(--surface); border: 1px solid var(--border); color: var(--text); padding: 10px 76px 10px 14px; border-radius: 9px; font-size: 13.5px; outline: none; }}
.quick-search input:focus {{ border-color: var(--accent); box-shadow: 0 0 0 3px var(--accent-soft); }}
.quick-search kbd {{ position: absolute; right: 10px; top: 50%; transform: translateY(-50%); font-family: var(--mono); font-size: 11px; color: var(--muted); background: var(--surface-2); border: 1px solid var(--border); padding: 2px 6px; border-radius: 5px; }}
.pill-row {{ display: flex; gap: 6px; flex-wrap: wrap; align-items: center; }}
.pill {{ display: inline-flex; align-items: center; gap: 5px; padding: 3px 9px; border-radius: 99px; font-size: 11.5px; font-weight: 600; border: 1px solid var(--border); background: var(--surface-2); color: var(--text); }}
.pill.ok {{ background: var(--ok-soft); border-color: var(--ok); color: var(--ok); }}
.pill.amber {{ background: var(--amber-soft); border-color: var(--amber); color: var(--amber); }}
.pill.danger {{ background: var(--danger-soft); border-color: var(--danger); color: var(--danger); }}
.pill.accent {{ background: var(--accent-soft); border-color: var(--accent); color: var(--accent); }}
.pill.violet {{ background: var(--violet-soft); border-color: var(--violet); color: var(--violet); }}
.panel {{ display: none; }}
.panel.active {{ display: block; }}
.grid {{ display: grid; gap: 14px; }}
.grid-6 {{ grid-template-columns: repeat(auto-fit, minmax(175px, 1fr)); }}
.grid-2 {{ grid-template-columns: repeat(auto-fit, minmax(380px, 1fr)); }}
.grid-3 {{ grid-template-columns: repeat(auto-fit, minmax(290px, 1fr)); }}
.card {{ background: var(--surface); border: 1px solid var(--border); border-radius: var(--radius); padding: 16px 18px; }}
.card h2 {{ margin: 0 0 10px; font-size: 15.5px; display: flex; align-items: center; justify-content: space-between; gap: 8px; }}
.card h3 {{ margin: 14px 0 8px; font-size: 14px; color: var(--accent); }}
.kpi .label {{ font-size: 11.5px; color: var(--muted); text-transform: uppercase; letter-spacing: 0.06em; }}
.kpi .val {{ font-size: 26px; font-weight: 700; margin: 4px 0 2px; font-family: var(--mono); }}
.kpi .note {{ font-size: 12px; color: var(--muted); }}
.alert-box {{ background: var(--amber-soft); border: 1px solid var(--amber); border-radius: var(--radius); padding: 14px 16px; margin-bottom: 16px; }}
.alert-box h2 {{ margin: 0 0 8px; font-size: 14.5px; color: var(--amber); }}
.prog-bar {{ height: 8px; background: var(--surface-3); border-radius: 99px; overflow: hidden; margin: 6px 0; }}
.prog-bar > div {{ height: 100%; background: var(--accent); border-radius: 99px; }}
.prog-bar.done > div {{ background: var(--ok); }}
table {{ width: 100%; border-collapse: collapse; font-size: 13px; }}
th, td {{ padding: 8px 10px; border-bottom: 1px solid var(--border); text-align: left; vertical-align: top; }}
th {{ background: var(--surface-2); font-size: 11.5px; text-transform: uppercase; letter-spacing: 0.04em; color: var(--muted); position: sticky; top: 0; }}
tr:hover td {{ background: rgba(79,179,173,0.04); }}
.table-wrap {{ overflow-x: auto; max-height: 68vh; border: 1px solid var(--border); border-radius: 8px; }}
.tabs-bar {{ display: flex; gap: 6px; flex-wrap: wrap; margin-bottom: 14px; }}
.tab-btn {{ background: var(--surface); border: 1px solid var(--border); color: var(--text); padding: 6px 12px; border-radius: 7px; cursor: pointer; font-size: 12.5px; }}
.tab-btn:hover {{ border-color: var(--accent); }}
.tab-btn.active {{ background: var(--accent); color: #091214; border-color: var(--accent); font-weight: 700; }}
.filters {{ display: flex; gap: 8px; flex-wrap: wrap; margin-bottom: 12px; align-items: center; }}
.filters input, .filters select {{ background: var(--surface); border: 1px solid var(--border); color: var(--text); padding: 7px 10px; border-radius: 7px; font-size: 13px; }}
.reader-layout {{ display: grid; grid-template-columns: 270px 1fr; gap: 16px; align-items: start; }}
.toc {{ background: var(--surface); border: 1px solid var(--border); border-radius: var(--radius); padding: 12px; max-height: 76vh; overflow-y: auto; position: sticky; top: 14px; }}
.toc a {{ display: block; padding: 4px 6px; font-size: 12.5px; color: var(--muted); border-radius: 5px; }}
.toc a:hover {{ background: var(--surface-2); color: var(--text); text-decoration: none; }}
.toc a.lvl1 {{ color: var(--text); font-weight: 600; margin-top: 4px; }}
.toc a.lvl2 {{ padding-left: 14px; }}
.toc a.lvl3 {{ padding-left: 24px; font-size: 11.5px; }}
.doc-body {{ background: var(--surface); border: 1px solid var(--border); border-radius: var(--radius); padding: 20px 24px; max-height: 76vh; overflow-y: auto; }}
.doc-sec {{ border-bottom: 1px solid var(--border); padding-bottom: 14px; margin-bottom: 16px; }}
.doc-sec h3 {{ margin: 0 0 8px; color: var(--accent); }}
.doc-sec p {{ margin: 6px 0; white-space: pre-wrap; }}
.result-card {{ background: var(--surface); border: 1px solid var(--border); border-radius: 8px; padding: 11px 14px; margin-bottom: 8px; }}
.result-card .meta {{ font-size: 11.5px; color: var(--muted); display: flex; gap: 8px; align-items: center; margin-bottom: 4px; flex-wrap: wrap; }}
.result-card .title {{ font-weight: 700; font-size: 14px; color: var(--text); margin-bottom: 4px; }}
.result-card .snippet {{ font-size: 12.5px; color: var(--muted); }}
mark {{ background: var(--amber-soft); color: var(--amber); padding: 0 2px; border-radius: 3px; }}
.gallery-card {{ background: var(--surface); border: 1px solid var(--border); border-radius: var(--radius); overflow: hidden; cursor: pointer; transition: transform .12s, border-color .12s; }}
.gallery-card:hover {{ transform: translateY(-2px); border-color: var(--accent); }}
.gallery-card img {{ width: 100%; height: 190px; object-fit: cover; display: block; background: #000; }}
.gallery-card .cap {{ padding: 10px 12px; }}
.gallery-card .cap .t {{ font-weight: 600; font-size: 13px; }}
.gallery-card .cap .g {{ font-size: 11px; color: var(--muted); margin-top: 2px; }}
.lightbox {{ position: fixed; inset: 0; background: rgba(6,9,12,0.92); display: none; align-items: center; justify-content: center; flex-direction: column; z-index: 999; padding: 24px; }}
.lightbox.open {{ display: flex; }}
.lightbox img {{ max-width: 94vw; max-height: 82vh; border-radius: 8px; border: 1px solid var(--border); }}
.lightbox .lb-bar {{ margin-top: 12px; display: flex; gap: 16px; align-items: center; color: #fff; font-size: 13px; }}
.lightbox button {{ background: var(--surface-2); color: #fff; border: 1px solid var(--border); padding: 6px 14px; border-radius: 6px; cursor: pointer; }}
pre {{ background: var(--surface-2); border: 1px solid var(--border); padding: 12px; border-radius: 8px; overflow-x: auto; font-family: var(--mono); font-size: 12px; }}
@media (max-width: 920px) {{
  .app {{ grid-template-columns: 1fr; }}
  .sidebar {{ position: static; height: auto; }}
  .reader-layout {{ grid-template-columns: 1fr; }}
}}
</style>
</head>
<body>
<div class="app">
  <aside class="sidebar">
    <div class="brand">
      <div class="eyebrow">An Sinh Studio Hub</div>
      <h1>Ca trực cuối cùng</h1>
      <div class="sub" id="brandSub">Core v3.6.2 · Campus V2.0 Sync</div>
    </div>
    <nav class="nav" id="navMenu">
      <button data-tab="overview" class="active"><span>Tổng quan & Cổng duyệt</span><span class="badge" id="nbPending">!</span></button>
      <button data-tab="search"><span>Tra cứu Toàn văn</span><span class="badge" id="nbSearch">0</span></button>
      <button data-tab="chapters"><span>Bản đồ 8 Chương</span><span class="badge">CH01–08</span></button>
      <button data-tab="reader"><span>Đọc Core 01–06</span><span class="badge">6 DOCX</span></button>
      <button data-tab="canon"><span>Quyết định & Canon</span><span class="badge" id="nbDec">77</span></button>
      <button data-tab="dialogue"><span>Thoại & Voice Bible</span><span class="badge" id="nbDl">143</span></button>
      <button data-tab="visuals"><span>Bản vẽ & Báo cáo</span><span class="badge" id="nbVis">0</span></button>
      <button data-tab="production"><span>Backlog, QA & Mã nguồn</span><span class="badge" id="nbTask">100</span></button>
    </nav>
    <div class="sidebar-foot">
      <button class="theme-btn" id="themeToggle">Chuyển giao diện Sáng / Giấy</button>
      <div><strong>SSoT SHA256SUMS:</strong> <code id="footHash"></code></div>
      <div>Chế độ: <strong>100% Offline (Read-Only)</strong><br>Tái tạo: <code>python docs/agent/project_docs.py build-reference</code></div>
    </div>
  </aside>

  <main class="main">
    <div class="topbar">
      <div class="quick-search">
        <input id="globalSearch" type="search" placeholder="Tìm nhanh mọi ID, canon, thoại, vật chứng, quyết định, QA (gõ có dấu hoặc không dấu)..." autocomplete="off">
        <kbd>Ctrl+K</kbd>
      </div>
      <div class="pill-row">
        <span class="pill accent">Core v3.6.2 · DEC-WORLD-02</span>
        <span class="pill ok">Campus V2.0 · 38/38 QA PASS</span>
        <span class="pill amber" id="topPendingPill">Chờ chủ duyệt</span>
      </div>
    </div>

    <section id="tab-overview" class="panel active"></section>
    <section id="tab-search" class="panel"></section>
    <section id="tab-chapters" class="panel"></section>
    <section id="tab-reader" class="panel"></section>
    <section id="tab-canon" class="panel"></section>
    <section id="tab-dialogue" class="panel"></section>
    <section id="tab-visuals" class="panel"></section>
    <section id="tab-production" class="panel"></section>
  </main>
</div>

<div class="lightbox" id="lightbox">
  <img id="lbImg" alt="">
  <div class="lb-bar">
    <span id="lbTitle"></span>
    <button onclick="closeLightbox()">Đóng (Esc)</button>
  </div>
</div>

<script>
const DATA = {data_js};

function esc(s) {{
  return String(s == null ? "" : s).replace(/[&<>"']/g, c => ({{"&":"&amp;","<":"&lt;",">":"&gt;",'"':"&quot;","'":"&#39;"}}[c]));
}}
function fold(s) {{
  return String(s == null ? "" : s).replace(/đ/g,"d").replace(/Đ/g,"D").normalize("NFD").replace(/[\\u0300-\\u036f]/g,"").toLowerCase();
}}
function statusPill(st) {{
  const f = fold(st);
  if (f.includes("cho duyet") || f.includes("pending")) return `<span class="pill amber">${{esc(st)}}</span>`;
  if (f.includes("hoan thanh") || f === "pass" || f === "dat" || f.includes("dat ra")) return `<span class="pill ok">${{esc(st)}}</span>`;
  if (f.includes("partially") || f.includes("superseded") || f.includes("ke thua")) return `<span class="pill violet">${{esc(st)}}</span>`;
  if (f.includes("dang lam")) return `<span class="pill accent">${{esc(st)}}</span>`;
  return `<span class="pill">${{esc(st || "—")}}</span>`;
}}

// Pre-fold search index once
const SEARCH_INDEX = DATA.searchItems.map(it => ({{
  ...it,
  _f: fold(it.id + " " + it.title + " " + it.source + " " + it.body)
}}));

// Init badges
const pendingTotal = DATA.metrics.pending_decisions.length + DATA.metrics.pending_tasks.length + 1;
document.getElementById("nbPending").textContent = pendingTotal;
document.getElementById("nbSearch").textContent = SEARCH_INDEX.length;
document.getElementById("nbDec").textContent = DATA.decisions.length;
document.getElementById("nbDl").textContent = DATA.dialogueLines.length;
document.getElementById("nbVis").textContent = DATA.gallery.length;
document.getElementById("nbTask").textContent = DATA.metrics.counts.backlog_total;
document.getElementById("footHash").textContent = DATA.sumsDigest;
document.getElementById("topPendingPill").textContent = `${{DATA.metrics.pending_decisions.length}} DEC + ${{DATA.metrics.pending_tasks.length}} Chuyên gia + TASK010 mở`;

// Navigation
function switchTab(tab) {{
  document.querySelectorAll("#navMenu button").forEach(b => b.classList.toggle("active", b.dataset.tab === tab));
  document.querySelectorAll(".panel").forEach(p => p.classList.toggle("active", p.id === "tab-" + tab));
}}
document.getElementById("navMenu").addEventListener("click", e => {{
  const btn = e.target.closest("button[data-tab]");
  if (btn) switchTab(btn.dataset.tab);
}});
document.getElementById("themeToggle").addEventListener("click", () => {{
  document.body.classList.toggle("light");
}});
window.addEventListener("keydown", e => {{
  if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === "k") {{
    e.preventDefault();
    document.getElementById("globalSearch").focus();
  }}
  if (e.key === "Escape") closeLightbox();
}});

// Global search hook
const gSearch = document.getElementById("globalSearch");
gSearch.addEventListener("input", () => {{
  switchTab("search");
  const inp = document.getElementById("searchInput");
  if (inp) {{ inp.value = gSearch.value; renderSearchResults(); }}
}});

// 1. OVERVIEW
function renderOverview() {{
  const c = DATA.metrics.counts;
  const msHtml = DATA.metrics.milestones.map(m => {{
    const pct = m.total ? Math.round(m.done * 100 / m.total) : 0;
    const doneCls = m.done === m.total && m.total > 0 ? "done" : "";
    const openBadges = m.must_open.slice(0, 8).map(id => `<code>${{esc(id)}}</code>`).join(" ");
    const more = m.must_open.length > 8 ? ` <span style="color:var(--muted)">+${{m.must_open.length - 8}}</span>` : "";
    return `<div class="card">
      <h2><span>${{esc(m.milestone)}} · ${{esc(m.scope)}}</span>${{statusPill(m.status)}}</h2>
      <div style="display:flex;justify-content:space-between;font-size:12px;color:var(--muted)">
        <span>Hoàn thành: <strong>${{m.done}}/${{m.total}}</strong> task (${{pct}}%)</span>
        <span>Đang làm: ${{m.in_progress}} · Chờ duyệt: ${{m.pending}}</span>
      </div>
      <div class="prog-bar ${{doneCls}}"><div style="width:${{pct}}%"></div></div>
      <div style="font-size:12.5px;color:var(--muted);margin:6px 0">${{esc(m.gate)}}</div>
      ${{m.must_open.length ? `<div style="font-size:12px;margin-top:6px"><strong>MUST mở:</strong> ${{openBadges}}${{more}}</div>` : `<div style="font-size:12px;color:var(--ok)">✓ Hết task MUST mở</div>`}}
    </div>`;
  }}).join("");

  const pendDecs = DATA.metrics.pending_decisions.map(d =>
    `<tr><td><code>${{esc(d.ID)}}</code></td><td>Quyết định thiết kế</td><td>${{esc(d.Chapter)}}</td><td>${{esc(d.Decision)}}</td></tr>`
  ).join("");
  const pendTasks = DATA.metrics.pending_tasks.map(t =>
    `<tr><td><code>${{esc(t.ID)}}</code></td><td>Thẩm định chuyên gia (${{esc(t.Milestone)}})</td><td><code>0/3</code></td><td>${{esc(t.Task)}} — Xem <a href="../operations/specialist-review-dossiers.md">specialist-review-dossiers.md</a></td></tr>`
  ).join("");

  document.getElementById("tab-overview").innerHTML = `
    <div class="alert-box">
      <h2>Hành động Cần Chủ Dự án Duyệt / Mở Cổng</h2>
      <div class="table-wrap"><table>
        <thead><tr><th>ID</th><th>Hạng mục</th><th>Phạm vi</th><th>Chi tiết & Hồ sơ xử lý</th></tr></thead>
        <tbody>
          ${{pendDecs}}
          ${{pendTasks}}
          <tr><td><code>TASK010</code></td><td>Playtest mù 6 người mới (M2)</td><td><code>0/6</code></td><td>Bộ hướng dẫn tại <a href="../operations/playtest-kit-task010.md">playtest-kit-task010.md</a> (cần bridge runtime CH01 v3.6).</td></tr>
          <tr><td><code>TASK031-A/B</code></td><td>Runtime JSON v3.6.2 & DialoguePresenter</td><td>M2</td><td>Nghiệm thu loader <code>schemaVersion 3.5.0-preprod-lock</code> & <code>VO-SILENT-Q01</code> trên Unity.</td></tr>
        </tbody>
      </table></div>
    </div>

    <div class="grid grid-6" style="margin-bottom:16px">
      <div class="card kpi"><div class="label">Backlog</div><div class="val">${{c.backlog_done}}/${{c.backlog_total}}</div><div class="note">${{c.backlog_in_progress}} đang làm · ${{c.backlog_pending}} chờ duyệt</div></div>
      <div class="card kpi"><div class="label">Thoại DEC-VO-01</div><div class="val">${{c.dialogue_vo}}/${{c.dialogue_total}}</div><div class="note">${{c.dialogue_silent}} im lặng · ${{c.dialogue_journal}} Journal · ${{c.ambient_barks}} barks</div></div>
      <div class="card kpi"><div class="label">QA Cases</div><div class="val">${{c.qa_passed_any}}/${{c.qa_total}}</div><div class="note">Pass/Đạt · ${{DATA.metrics.qa_status["Chưa test"]||0}} chưa test</div></div>
      <div class="card kpi"><div class="label">Quyết định</div><div class="val">${{c.decisions}}</div><div class="note">${{DATA.metrics.decisions_by_class.pending||0}} chờ duyệt · ${{DATA.metrics.decisions_by_class.partial||0}} kế thừa</div></div>
      <div class="card kpi"><div class="label">Vật chứng & Puzzle</div><div class="val">${{c.evidence}} / ${{c.puzzles}}</div><div class="note">${{c.events}} Events · ${{c.patients}} Bệnh nhân · ${{c.locations}} LOC</div></div>
      <div class="card kpi"><div class="label">Campus V2.0 1080p</div><div class="val">~90.9 FPS</div><div class="note">Medium gpu50=10.45ms · 38/38 QA</div></div>
    </div>

    <h2 style="margin:6px 0 10px;font-size:16px">Lộ trình Milestone M0–M5</h2>
    <div class="grid grid-2">${{msHtml}}</div>
  `;
}}

// 2. SEARCH
let searchKind = "all";
function renderSearchPanel() {{
  const kinds = [
    ["all","Tất cả"], ["core_doc","Core 01–06"], ["dialogue","Thoại"], ["decision","Quyết định"],
    ["evidence","Vật chứng"], ["puzzle","Puzzle"], ["event","Event"], ["task","Backlog"],
    ["qa","QA"], ["canon","Canon"], ["location","LOC"], ["report","Báo cáo"]
  ];
  document.getElementById("tab-search").innerHTML = `
    <div class="card">
      <h2>Tra cứu Toàn văn Khắp Dự án (${{SEARCH_INDEX.length}} mục)</h2>
      <div class="filters">
        <input id="searchInput" type="search" style="flex:1;min-width:260px" placeholder="Nhập từ khóa hoặc ID: vd PROP-XK12, OBS101A, phong 101, DEC-WORLD-02, Lan, 03:17..." value="${{esc(gSearch.value)}}">
      </div>
      <div class="tabs-bar" id="searchKindBar">
        ${{kinds.map(([k,lbl]) => `<button class="tab-btn ${{k===searchKind?'active':''}}" data-kind="${{k}}">${{lbl}}</button>`).join("")}}
      </div>
      <div id="searchMeta" style="font-size:12px;color:var(--muted);margin-bottom:10px"></div>
      <div id="searchResults"></div>
    </div>
  `;
  document.getElementById("searchInput").addEventListener("input", e => {{
    gSearch.value = e.target.value;
    renderSearchResults();
  }});
  document.getElementById("searchKindBar").addEventListener("click", e => {{
    const btn = e.target.closest("button[data-kind]");
    if (!btn) return;
    searchKind = btn.dataset.kind;
    document.querySelectorAll("#searchKindBar button").forEach(b => b.classList.toggle("active", b.dataset.kind === searchKind));
    renderSearchResults();
  }});
  renderSearchResults();
}}

function renderSearchResults() {{
  const q = fold((document.getElementById("searchInput")?.value || "").trim());
  const terms = q ? q.split(/\\s+/).filter(Boolean) : [];
  let matches = SEARCH_INDEX.filter(it => searchKind === "all" || it.kind === searchKind);
  if (terms.length) {{
    matches = matches.filter(it => terms.every(t => it._f.includes(t)));
    // Prioritize ID/title exact match
    matches.sort((a,b) => {{
      const aHit = fold(a.id + " " + a.title).includes(q) ? 0 : 1;
      const bHit = fold(b.id + " " + b.title).includes(q) ? 0 : 1;
      return aHit - bHit;
    }});
  }}
  const shown = matches.slice(0, 80);
  document.getElementById("searchMeta").textContent = terms.length
    ? `Tìm thấy ${{matches.length}} kết quả khớp "${{document.getElementById("searchInput").value}}" (hiển thị ${{shown.length}}).`
    : `Đang hiển thị ${{shown.length}} / ${{matches.length}} mục. Nhập từ khóa để lọc tức thì.`;
  document.getElementById("searchResults").innerHTML = shown.map(it => `
    <div class="result-card">
      <div class="meta">
        <span class="pill accent">${{esc(it.kind)}}</span>
        <code>${{esc(it.source)}}</code>
        <span>${{esc(it.path)}}</span>
      </div>
      <div class="title">${{esc(it.title)}}</div>
      <div class="snippet">${{esc(it.body.slice(0, 320))}}${{it.body.length > 320 ? "…" : ""}}</div>
    </div>
  `).join("") || `<div style="color:var(--muted);padding:18px">Không tìm thấy kết quả phù hợp.</div>`;
}}

// 3. CHAPTER EXPLORER
let activeCh = "CH01";
function renderChapters() {{
  const gates = DATA.sheets["Chapter gates"].rows;
  const tabs = gates.map(g => `<button class="tab-btn ${{g.Chapter===activeCh?'active':''}}" data-ch="${{esc(g.Chapter)}}">${{esc(g.Chapter)}}</button>`).join("");
  const gate = gates.find(g => g.Chapter === activeCh) || gates[0];
  const rev = DATA.sheets["Reveal order"].rows.find(r => r["Chương"] === activeCh);
  const events = DATA.sheets["Events"].rows.filter(e => (e.ID || "").startsWith(activeCh));
  const puzzles = DATA.sheets["Puzzle specs"].rows.filter(p => p.Chapter === activeCh);
  const evi = DATA.sheets["Evidence Specs"].rows.filter(e => (e["Chương / Vị trí / Lớp"] || "").includes(activeCh));
  const dl = DATA.dialogueLines.filter(d => d.chapter === activeCh);
  const qa = DATA.sheets["QA"].rows.filter(q => (q.Chapter || "").includes(activeCh) || (q.ID || "").startsWith(activeCh));
  const voCnt = dl.filter(d => d.needsVO).length;

  document.getElementById("tab-chapters").innerHTML = `
    <div class="tabs-bar" id="chTabs">${{tabs}}</div>
    <div class="card" style="margin-bottom:14px">
      <h2><span>${{esc(activeCh)}} · Ngưỡng cổng & Nhịp chơi</span>${{statusPill(gate.Status)}}</h2>
      <div class="grid grid-3" style="margin-top:8px">
        <div><strong>Thời lượng:</strong> ${{esc(gate.Minutes)}} phút<br><strong>Locations:</strong> <code>${{esc(gate.Locations)}}</code></div>
        <div><strong>Entry:</strong> ${{esc(gate.Entry)}}<br><strong>Exit:</strong> ${{esc(gate.Exit)}}</div>
        <div><strong>Thoại:</strong> ${{voCnt}} VO / ${{dl.length}} dòng<br><strong>QA:</strong> ${{qa.length}} ca kiểm thử</div>
      </div>
      ${{rev ? `<div style="margin-top:10px;padding-top:10px;border-top:1px solid var(--border);font-size:13px">
        <div><strong>Người chơi biết:</strong> ${{esc(rev["Người chơi biết"])}}</div>
        <div style="color:var(--muted);margin-top:4px"><strong>Giới hạn tiết lộ:</strong> ${{esc(rev["Chưa biết / giới hạn"])}}</div>
      </div>` : ""}}
    </div>

    <div class="grid grid-2">
      <div class="card">
        <h2>Events (${{events.length}})</h2>
        <div class="table-wrap"><table>
          <thead><tr><th>ID</th><th>Beat</th><th>Vị trí</th><th>Hành động & Hiệu ứng</th></tr></thead>
          <tbody>${{events.map(e => `<tr><td><code>${{esc(e.ID)}}</code></td><td>${{esc(e.Beat)}}</td><td>${{esc(e.Location)}}</td><td><strong>${{esc(e["Player action"])}}</strong><br><span style="color:var(--muted)">${{esc(e["Condition & effects"])}}</span></td></tr>`).join("") || '<tr><td colspan="4">Không có</td></tr>'}}</tbody>
        </table></div>
      </div>
      <div class="card">
        <h2>Puzzles (${{puzzles.length}}) & Vật chứng (${{evi.length}})</h2>
        ${{puzzles.map(p => `<div style="margin-bottom:10px;padding-bottom:10px;border-bottom:1px solid var(--border)">
          <div><code>${{esc(p.ID)}}</code> <strong>${{esc(p.Puzzle)}}</strong></div>
          <div style="font-size:12.5px;color:var(--muted)">Input: ${{esc(p.Input)}} · Solution: ${{esc(p.Solution)}} · Output: ${{esc(p.Output)}}</div>
        </div>`).join("")}}
        <h3>Vật chứng</h3>
        ${{evi.map(v => `<div style="margin-bottom:8px;font-size:12.5px"><code>${{esc(v.ID)}}</code> <strong>${{esc(v["Tên vật chứng & Phân loại"])}}</strong> <span class="pill">${{esc(v["Export vật lý"])}}</span><div style="color:var(--muted)">${{esc((v["Provenance & Mốc tài liệu"]||"").slice(0,220))}}</div></div>`).join("") || '<div style="color:var(--muted)">Không có vật chứng gắn trực tiếp.</div>'}}
      </div>
    </div>
  `;
  document.getElementById("chTabs").addEventListener("click", e => {{
    const btn = e.target.closest("button[data-ch]");
    if (btn) {{ activeCh = btn.dataset.ch; renderChapters(); }}
  }});
}}

// 4. CORE 01-06 READER
let activeCore = "01";
function renderReader() {{
  const tabs = Object.keys(DATA.coreReader).sort().map(k =>
    `<button class="tab-btn ${{k===activeCore?'active':''}}" data-core="${{k}}">Core ${{k}}</button>`
  ).join("");
  const doc = DATA.coreReader[activeCore];
  const tocHtml = doc.sections.map((s, idx) =>
    `<a href="#sec-${{idx}}" class="lvl${{Math.min(s.level||1,3)}}">${{esc(s.heading)}}</a>`
  ).join("");
  const bodyHtml = doc.sections.map((s, idx) => `
    <div class="doc-sec" id="sec-${{idx}}">
      <h3>${{esc(s.heading)}}</h3>
      ${{s.chunks.map(ch => `<p>${{esc(ch)}}</p>`).join("")}}
    </div>
  `).join("");

  document.getElementById("tab-reader").innerHTML = `
    <div class="tabs-bar" id="coreTabs">${{tabs}}</div>
    <div class="card" style="margin-bottom:12px;padding:10px 16px;display:flex;justify-content:space-between;flex-wrap:wrap;gap:8px">
      <div><strong>${{esc(doc.label)}}</strong> · <code>docs/${{esc(doc.filename)}}</code></div>
      <div style="font-size:12px;color:var(--muted)">SHA-256: <code>${{esc(doc.sha256.slice(0,16))}}…</code> · ${{doc.sections.length}} mục · ${{doc.mediaCount}} ảnh nhúng Word</div>
    </div>
    <div class="reader-layout">
      <div class="toc">
        <div style="font-size:11px;text-transform:uppercase;color:var(--muted);margin-bottom:6px;font-weight:700">Mục lục (${{doc.sections.length}})</div>
        ${{tocHtml}}
      </div>
      <div class="doc-body">${{bodyHtml}}</div>
    </div>
  `;
  document.getElementById("coreTabs").addEventListener("click", e => {{
    const btn = e.target.closest("button[data-core]");
    if (btn) {{ activeCore = btn.dataset.core; renderReader(); }}
  }});
}}

// 5. DECISIONS & CANON
let canonSub = "decisions";
let decFilter = "all";
function renderCanon() {{
  const subTabs = [
    ["decisions", "Sổ Quyết định (77)"],
    ["Canon Matrix", "Canon Matrix"],
    ["Plot twists", "Plot Twists (PT01–07)"],
    ["Ending Matrix", "Ending Matrix"],
    ["PZ10 Matrix", "PZ10 Matrix"],
    ["Evidence Specs", "Vật chứng (E01–E12)"],
    ["Provenance Matrix", "Provenance"],
    ["Patients", "12 Bệnh nhân"],
    ["Timeline", "Timeline 1987–2013"],
    ["Canon checks", "Canon Checks"],
    ["Locations", "Locations (LOC01–12)"]
  ];
  let inner = "";
  if (canonSub === "decisions") {{
    const rows = DATA.decisions.slice().reverse().filter(d => decFilter === "all" || d.cls === decFilter);
    inner = `
      <div class="filters">
        <button class="tab-btn ${{decFilter==='all'?'active':''}}" data-df="all">Tất cả (${{DATA.decisions.length}})</button>
        <button class="tab-btn ${{decFilter==='pending'?'active':''}}" data-df="pending">Chờ duyệt (${{DATA.decisions.filter(d=>d.cls==='pending').length}})</button>
        <button class="tab-btn ${{decFilter==='active'?'active':''}}" data-df="active">Hiệu lực (${{DATA.decisions.filter(d=>d.cls==='active').length}})</button>
        <button class="tab-btn ${{decFilter==='partial'?'active':''}}" data-df="partial">Kế thừa / Cập nhật (${{DATA.decisions.filter(d=>d.cls==='partial').length}})</button>
      </div>
      <div class="table-wrap"><table>
        <thead><tr><th>ID</th><th>Phạm vi</th><th>Trạng thái</th><th>Nội dung Quyết định</th></tr></thead>
        <tbody>${{rows.map(d => `<tr><td><code>${{esc(d.id)}}</code></td><td>${{esc(d.chapter)}}</td><td>${{statusPill(d.status)}}</td><td>${{esc(d.decision)}}</td></tr>`).join("")}}</tbody>
      </table></div>
    `;
  }} else {{
    const sh = DATA.sheets[canonSub];
    inner = `<div class="table-wrap"><table>
      <thead><tr>${{sh.headers.map(h => `<th>${{esc(h)}}</th>`).join("")}}</tr></thead>
      <tbody>${{sh.rows.map(r => `<tr>${{sh.headers.map(h => `<td>${{esc(r[h]||"")}}</td>`).join("")}}</tr>`).join("")}}</tbody>
    </table></div>`;
  }}
  document.getElementById("tab-canon").innerHTML = `
    <div class="tabs-bar" id="canonTabs">${{subTabs.map(([k,l]) => `<button class="tab-btn ${{k===canonSub?'active':''}}" data-cs="${{esc(k)}}">${{esc(l)}}</button>`).join("")}}</div>
    <div class="card">${{inner}}</div>
  `;
  document.getElementById("canonTabs").addEventListener("click", e => {{
    const btn = e.target.closest("button[data-cs]");
    if (btn) {{ canonSub = btn.dataset.cs; renderCanon(); }}
  }});
  document.querySelectorAll("#tab-canon button[data-df]").forEach(b => b.addEventListener("click", () => {{
    decFilter = b.dataset.df; renderCanon();
  }}));
}}

// 6. DIALOGUE & VOICE BIBLE
function renderDialogue() {{
  document.getElementById("tab-dialogue").innerHTML = `
    <div class="card" style="margin-bottom:14px">
      <h2>Lời thoại Runtime (<code>DEC-VO-01</code> · ${{DATA.dialogueLines.length}} dòng + ${{DATA.ambientBarks.length}} Ambient Barks)</h2>
      <div class="filters">
        <input id="dlQuery" type="search" style="flex:1;min-width:220px" placeholder="Lọc theo ID, nhân vật, nội dung, ngữ cảnh...">
        <select id="dlCh"><option value="">Mọi chương</option>${{["CH01","CH02","CH03","CH04","CH05","CH06","CH07","CH08","POST"].map(c => `<option>${{c}}</option>`).join("")}}</select>
        <select id="dlMode"><option value="">Mọi chế độ</option>${{["VO_DIALOGUE","VO_REACTION_SFX","INNER_SUB_SILENT","CUT_TO_JOURNAL","UI_NON_VO"].map(m => `<option>${{m}}</option>`).join("")}}</select>
        <select id="dlVo"><option value="">VO: Tất cả</option><option value="true">Chỉ cần thu VO (82)</option><option value="false">Không VO (61)</option></select>
      </div>
      <div id="dlCount" style="font-size:12px;color:var(--muted);margin-bottom:8px"></div>
      <div class="table-wrap"><table>
        <thead><tr><th>ID</th><th>Chương</th><th>Nhân vật</th><th>Chế độ / VO</th><th>Nội dung hiển thị (Runtime Copy)</th><th>Ngữ cảnh & Ghi chú</th></tr></thead>
        <tbody id="dlBody"></tbody>
      </table></div>
    </div>
    <div class="card">
      <h2>14 Ambient Barks (PA / Thực thể)</h2>
      <div class="table-wrap"><table>
        <thead><tr><th>ID</th><th>Chương</th><th>Nguồn</th><th>Ngữ cảnh</th><th>Nội dung</th></tr></thead>
        <tbody>${{DATA.ambientBarks.map(b => `<tr><td><code>${{esc(b.id)}}</code></td><td>${{esc(b.chapter)}}</td><td>${{esc(b.speaker)}}</td><td>${{esc(b.context)}}</td><td>${{esc(b.copy || b.runtimeCopy)}}</td></tr>`).join("")}}</tbody>
      </table></div>
    </div>
  `;
  const update = () => {{
    const q = fold(document.getElementById("dlQuery").value.trim());
    const ch = document.getElementById("dlCh").value;
    const mode = document.getElementById("dlMode").value;
    const vo = document.getElementById("dlVo").value;
    const rows = DATA.dialogueLines.filter(l =>
      (!ch || l.chapter === ch) &&
      (!mode || l.mode === mode) &&
      (!vo || String(l.needsVO) === vo) &&
      (!q || fold(l.id + " " + l.speaker + " " + l.runtimeCopy + " " + l.context + " " + l.pocketNoteText).includes(q))
    );
    document.getElementById("dlCount").textContent = `Hiển thị ${{rows.length}} / ${{DATA.dialogueLines.length}} dòng thoại.`;
    document.getElementById("dlBody").innerHTML = rows.map(l => `
      <tr>
        <td><code>${{esc(l.id)}}</code></td>
        <td><code>${{esc(l.chapter)}}</code></td>
        <td>${{esc(l.speaker)}}</td>
        <td><span class="pill ${{l.needsVO?'ok':'accent'}}">${{esc(l.mode)}}</span> ${{l.needsVO?'<span class="pill amber">VO</span>':''}}</td>
        <td>${{l.mode==='INNER_SUB_SILENT' ? `<em>${{esc(l.runtimeCopy)}}</em>` : esc(l.runtimeCopy)}}
          ${{l.pocketNoteText ? `<div style="font-size:11.5px;color:var(--accent);margin-top:4px">Pocket Note: ${{esc(l.pocketNoteText)}}</div>` : ""}}
          ${{l.stageDirection ? `<div style="font-size:11.5px;color:var(--violet);margin-top:4px">Stage: ${{esc(l.stageDirection)}}</div>` : ""}}
        </td>
        <td style="font-size:12px;color:var(--muted)">${{esc(l.context)}}</td>
      </tr>
    `).join("");
  }};
  ["dlQuery","dlCh","dlMode","dlVo"].forEach(id => document.getElementById(id).addEventListener("input", update));
  update();
}}

// 7. VISUALS & REPORTS
function openLightbox(src, title) {{
  document.getElementById("lbImg").src = src;
  document.getElementById("lbTitle").textContent = title;
  document.getElementById("lightbox").classList.add("open");
}}
function closeLightbox() {{
  document.getElementById("lightbox").classList.remove("open");
}}
function renderVisuals() {{
  const cards = DATA.gallery.map(g => `
    <div class="gallery-card" onclick="openLightbox('${{esc(g.src)}}','${{esc(g.title)}}')">
      <img src="${{esc(g.src)}}" alt="${{esc(g.title)}}" loading="lazy">
      <div class="cap"><div class="t">${{esc(g.title)}}</div><div class="g">${{esc(g.group)}} · <code>${{esc(g.rel)}}</code></div></div>
    </div>
  `).join("");
  const repRows = DATA.reports.map(r =>
    `<tr><td><span class="pill">${{esc(r.group)}}</span></td><td><a href="${{esc(r.href)}}">${{esc(r.title)}}</a></td><td><code>${{esc(r.path)}}</code></td></tr>`
  ).join("");
  document.getElementById("tab-visuals").innerHTML = `
    <h2 style="margin:0 0 12px;font-size:16px">Bản vẽ Kiến trúc & Ảnh Đối chiếu Nghiệm thu (Nhấn ảnh để phóng to)</h2>
    <div class="grid grid-3" style="margin-bottom:20px">${{cards}}</div>
    <div class="card">
      <h2>Danh mục Báo cáo Phân hệ & Hồ sơ Vận hành (${{DATA.reports.length}} tệp)</h2>
      <div class="table-wrap"><table>
        <thead><tr><th>Phân hệ</th><th>Tiêu đề</th><th>Đường dẫn</th></tr></thead>
        <tbody>${{repRows}}</tbody>
      </table></div>
    </div>
  `;
}}

// 8. PRODUCTION: BACKLOG, QA & CODEBASE
let prodSub = "backlog";
function renderProduction() {{
  document.getElementById("tab-production").innerHTML = `
    <div class="tabs-bar" id="prodTabs">
      <button class="tab-btn ${{prodSub==='backlog'?'active':''}}" data-ps="backlog">Backlog (100 Task)</button>
      <button class="tab-btn ${{prodSub==='qa'?'active':''}}" data-ps="qa">QA Matrix (150 Ca)</button>
      <button class="tab-btn ${{prodSub==='codebase'?'active':''}}" data-ps="codebase">Kiến trúc Mã nguồn & Tools</button>
    </div>
    <div id="prodBody"></div>
  `;
  document.getElementById("prodTabs").addEventListener("click", e => {{
    const btn = e.target.closest("button[data-ps]");
    if (btn) {{ prodSub = btn.dataset.ps; renderProduction(); }}
  }});
  const host = document.getElementById("prodBody");
  if (prodSub === "backlog") {{
    const rows = DATA.sheets["Backlog"].rows;
    host.innerHTML = `<div class="card">
      <div class="filters">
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
      document.getElementById("blTbody").innerHTML = list.map(r => `<tr><td><code>${{esc(r.ID)}}</code></td><td>${{esc(r.Milestone)}}</td><td>${{esc(r.Priority)}}/${{esc(r.Effort)}}</td><td>${{statusPill(r.Status)}}</td><td><code>${{esc(r["Depends on"]||"—")}}</code></td><td>${{esc(r.Task)}}</td></tr>`).join("");
    }};
    ["blQ","blMs","blSt"].forEach(id => document.getElementById(id).addEventListener("input", upd));
    upd();
  }} else if (prodSub === "qa") {{
    const rows = DATA.sheets["QA"].rows;
    host.innerHTML = `<div class="card">
      <div class="filters">
        <input id="qaQ" type="search" style="flex:1" placeholder="Lọc QA theo ID, chương, bước thử, build...">
        <select id="qaSt"><option value="">Mọi trạng thái</option><option>Pass</option><option>Đạt</option><option>Đạt rà tài liệu</option><option>Đang làm</option><option>Chờ duyệt</option><option>Chưa test</option></select>
      </div>
      <div class="table-wrap"><table>
        <thead><tr><th>ID</th><th>Chương</th><th>Trạng thái</th><th>Build</th><th>Bước & Kỳ vọng</th><th>Thực tế</th></tr></thead>
        <tbody id="qaTbody"></tbody>
      </table></div>
    </div>`;
    const upd = () => {{
      const q = fold(document.getElementById("qaQ").value.trim());
      const st = document.getElementById("qaSt").value;
      const list = rows.filter(r => (!st || r.Status===st) && (!q || fold(r.ID+" "+r.Chapter+" "+r.Steps+" "+r.Expected+" "+r.Build+" "+r.Actual).includes(q)));
      document.getElementById("qaTbody").innerHTML = list.map(r => `<tr><td><code>${{esc(r.ID)}}</code></td><td>${{esc(r.Chapter)}}</td><td>${{statusPill(r.Status)}}</td><td><code>${{esc(r.Build||"—")}}</code></td><td>${{esc(r.Steps)}}<br><span style="color:var(--muted)">→ ${{esc(r.Expected)}}</span></td><td style="font-size:12px">${{esc(r.Actual||"—")}}</td></tr>`).join("");
    }};
    ["qaQ","qaSt"].forEach(id => document.getElementById(id).addEventListener("input", upd));
    upd();
  }} else {{
    const cb = DATA.codebase;
    const catRows = Object.entries(cb.runtime_categories).map(([k,v]) =>
      `<tr><td><strong>${{esc(k)}}</strong> (${{v.length}})</td><td>${{v.map(f => `<code>${{esc(f)}}</code>`).join(" ")}}</td></tr>`
    ).join("");
    const toolRows = Object.entries(cb.tool_groups).map(([k,v]) =>
      `<tr><td><strong>${{esc(k)}}</strong> (${{v.length}})</td><td>${{v.map(f => `<code>${{esc(f.split('/').pop())}}</code>`).join(" ")}}</td></tr>`
    ).join("");
    host.innerHTML = `
      <div class="card" style="margin-bottom:14px">
        <h2>Lệnh Tra cứu Nhanh cho AI Agent & Chủ Dự án (CLI v2.0)</h2>
        <pre>python docs/agent/project_docs.py dashboard             # Bảng KPI sống + Quyết định chờ duyệt
python docs/agent/project_docs.py brief CH01            # Hồ sơ 360° cho Chương / Task / LOC / Vật chứng / DEC
python docs/agent/project_docs.py search "PROP-XK12"    # Tìm toàn văn không phân biệt dấu khắp Core 01–07 + JSON + MD
python docs/agent/project_docs.py decisions --pending   # Xem các quyết định chờ chủ dự án duyệt
python docs/agent/project_docs.py build-reference       # Tái biên dịch docs/reference/ & portal.html
python docs/agent/project_docs.py audit-docs            # Cổng kiểm toàn vẹn toàn bộ workspace & SHA-256</pre>
      </div>
      <div class="card" style="margin-bottom:14px">
        <h2>Unity 6.3 LTS · ${{cb.scenes.length}} Scenes · ${{cb.editor_cs.length}} Editor · ${{cb.runtime_cs_count}} Runtime C# · ${{cb.shaders.length}} Shaders</h2>
        <div style="margin-bottom:10px"><strong>Scenes:</strong> ${{cb.scenes.map(s=>`<code>${{esc(s)}}</code>`).join(" ")}}</div>
        <div style="margin-bottom:12px"><strong>Shaders:</strong> ${{cb.shaders.map(s=>`<code>${{esc(s)}}</code>`).join(" ")}}</div>
        <div class="table-wrap"><table><thead><tr><th>Phân hệ Runtime C#</th><th>Scripts</th></tr></thead><tbody>${{catRows}}</tbody></table></div>
      </div>
      <div class="card">
        <h2>Pipeline & Công cụ (<code>tools/</code>)</h2>
        <div class="table-wrap"><table><thead><tr><th>Nhóm công cụ</th><th>Tệp</th></tr></thead><tbody>${{toolRows}}</tbody></table></div>
      </div>
    `;
  }}
}}

// Boot all views
renderOverview();
renderSearchPanel();
renderChapters();
renderReader();
renderCanon();
renderDialogue();
renderVisuals();
renderProduction();
</script>
</body>
</html>
"""
