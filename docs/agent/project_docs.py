"""Read, query, brief, compile, and audit Ca trực cuối cùng design sources (CLI v2.0)."""

from __future__ import annotations

import argparse
import hashlib
import io
import json
import posixpath
import re
import subprocess
import sys
import xml.etree.ElementTree as ET
from dataclasses import dataclass
from graphlib import CycleError, TopologicalSorter
from pathlib import Path
from typing import Optional
from zipfile import BadZipFile, ZipFile

DOCS = Path(__file__).resolve().parents[1]
REPO = DOCS.parent
CORE = DOCS / "Core"
DESIGN_LOCK_REV = "3c0b955de95bcf39853c30e2669b2bac24ad969e"
SOURCES = {
    "01": "01_Game_Design_Document.docx",
    "02": "02_Narrative_Bible.docx",
    "03": "03_World_Architecture_Bible.docx",
    "04": "04_Level_Chapter_Design.docx",
    "05": "05_Art_Audio_Bible.docx",
    "06": "06_Technical_Design_Document.docx",
    "07": "07_Production_Database.xlsx",
}
SHEET_KEYS = {
    "Chapter gates": "Chapter",
    "Events": "ID",
    "Dialogue": "ID",
    "Puzzle specs": "ID",
    "Evidence Specs": "ID",
    "Patients": "ID",
    "Timeline": "ID",
    "Reveal order": "Chương",
    "Canon checks": "ID",
    "Plot twists": "ID",
    "Foreshadowing": "FS ID",
    "Payoff": "ID",
    "Narrative QA": "ID",
    "QA": "ID",
    "Assets": "ID",
    "Decisions": "ID",
    "Research": "ID",
    "Backlog": "ID",
    "Locations": "LOC",
    "Roadmap": "Milestone",
    "Canon Matrix": "Mốc / ID",
    "Provenance Matrix": "ID",
    "PZ10 Matrix": "Vòng",
    "Ending Matrix": "END",
    "Mystery Matrix": "Câu hỏi",
}
ALLOWED_DOCS_DIRS = {"Core", "agent", "reference", "operations", "campus", "ch01r", "graphics", "prototype"}
WORD = "{http://schemas.openxmlformats.org/wordprocessingml/2006/main}"
SHEET = "{http://schemas.openxmlformats.org/spreadsheetml/2006/main}"
OFFICE_REL = "{http://schemas.openxmlformats.org/officeDocument/2006/relationships}"
COMPLETE = "hoàn thành"

# Ensure sibling modules in docs/agent/ are importable regardless of CWD
_AGENT_DIR = str(Path(__file__).resolve().parent)
if _AGENT_DIR not in sys.path:
    sys.path.insert(0, _AGENT_DIR)


class SourceError(ValueError):
    """The source is missing data or uses a structure this reader cannot resolve."""


@dataclass(frozen=True)
class WordBlock:
    text: str
    heading: Optional[int] = None


@dataclass(frozen=True)
class Task:
    row: int
    milestone: str
    description: str
    dependencies: tuple[str, ...]
    priority: str
    status: str

    @property
    def complete(self) -> bool:
        return self.status.casefold() == COMPLETE


def paragraph_text(paragraph: ET.Element) -> str:
    pieces = []
    for node in paragraph.iter():
        if node.tag == WORD + "t":
            pieces.append(node.text or "")
        elif node.tag in (WORD + "br", WORD + "tab"):
            pieces.append(" ")
        elif node.tag == WORD + "drawing":
            pieces.append(" [Hình minh họa trong bản Word] ")
    return "".join(pieces).strip()


def resolve_git_revision(rev: str) -> str:
    try:
        completed = subprocess.run(
            ["git", "-C", str(REPO), "rev-parse", "--verify", f"{rev}^{{commit}}"],
            check=True,
            capture_output=True,
            text=True,
        )
    except subprocess.CalledProcessError as error:
        raise SourceError(f"Không xác minh được git revision '{rev}'.") from error
    return completed.stdout.strip()


def source_bytes(filename: str, rev: Optional[str] = None) -> bytes:
    if rev is None:
        return (CORE / filename).read_bytes()
    resolved = resolve_git_revision(rev)
    for directory in ("docs/Core", "docs"):
        completed = subprocess.run(
            ["git", "-C", str(REPO), "cat-file", "-p", f"{resolved}:{directory}/{filename}"],
            capture_output=True,
        )
        if completed.returncode == 0:
            return completed.stdout
    raise SourceError(f"Không đọc được {filename} tại revision {resolved}.")


def workbook_provenance(rev: Optional[str] = None) -> tuple[str, str]:
    filename = SOURCES["07"]
    raw = source_bytes(filename, rev)
    sha256 = hashlib.sha256(raw).hexdigest()
    source_rev = resolve_git_revision(rev) if rev is not None else "WORKING_TREE"
    return source_rev, sha256


def word_blocks(path: Path, rev: Optional[str] = None) -> list[WordBlock]:
    stream = io.BytesIO(source_bytes(path.name, rev)) if rev is not None else path
    with ZipFile(stream) as package:
        body = ET.fromstring(package.read("word/document.xml")).find(WORD + "body")
    if body is None:
        raise SourceError(f"{path.name} thiếu phần nội dung Word.")

    blocks = []
    for node in body:
        if node.tag == WORD + "p":
            text = paragraph_text(node)
            if text:
                style = node.find(f"{WORD}pPr/{WORD}pStyle")
                style_id = style.get(WORD + "val", "") if style is not None else ""
                heading = re.fullmatch(r"Heading(\d+)", style_id)
                level = int(heading[1]) if heading else None
                blocks.append(WordBlock(text, level))
        elif node.tag == WORD + "tbl":
            for row in node.findall(WORD + "tr"):
                cells = [
                    " / ".join(filter(None, map(paragraph_text, cell.findall(WORD + "p"))))
                    for cell in row.findall(WORD + "tc")
                ]
                if any(cells):
                    blocks.append(WordBlock(" | ".join(cells)))
    return blocks


def select_section(blocks: list[WordBlock], query: str) -> list[WordBlock]:
    query = query.strip().casefold()
    if not query:
        raise SourceError("Cần nhập tên hoặc phần đầu của heading.")
    headings = [(i, block.text.casefold()) for i, block in enumerate(blocks) if block.heading is not None]
    matches = [i for i, name in headings if name == query]
    if not matches:
        matches = [i for i, name in headings if name.startswith(query)]
    if not matches:
        matches = [i for i, name in headings if query in name]
    if len(matches) != 1:
        candidates = ", ".join(blocks[i].text for i in matches[:8])
        detail = f" Các mục khớp gồm {candidates}." if candidates else ""
        raise SourceError(f"Cần một heading duy nhất. Dùng --outline để xem tên mục.{detail}")

    start = matches[0]
    level = blocks[start].heading
    end = next(
        (i for i, _ in headings if i > start and blocks[i].heading <= level),
        len(blocks),
    )
    return blocks[start:end]


def show_document(number: str, outline: bool, section: Optional[str], rev: Optional[str] = None) -> None:
    path = CORE / SOURCES[number]
    blocks = word_blocks(path, rev=rev)
    if section is not None:
        blocks = select_section(blocks, section)
    label = f"{path.name} @ {resolve_git_revision(rev)[:7]}" if rev is not None else path.name
    print(label)
    for block in blocks:
        if block.heading is not None:
            print(f"\n{'#' * block.heading} {block.text}")
        elif not outline:
            print(block.text)


def shared_text(node: ET.Element) -> str:
    runs = node.findall(SHEET + "r")
    if runs:
        return "".join(run.findtext(SHEET + "t", "") for run in runs)
    return node.findtext(SHEET + "t", "")


def sheet_rows(root: ET.Element, shared: list[str]) -> dict[int, dict[str, str]]:
    rows = {}
    for row in root.findall(f"{SHEET}sheetData/{SHEET}row"):
        cells = {}
        for cell in row.findall(SHEET + "c"):
            coordinate = cell.attrib["r"]
            column = coordinate.rstrip("0123456789")
            value = cell.findtext(SHEET + "v", "")
            cell_type = cell.get("t")
            if cell_type == "s" and value:
                value = shared[int(value)]
            elif cell_type == "inlineStr":
                inline = cell.find(SHEET + "is")
                value = shared_text(inline) if inline is not None else ""
            formula = cell.find(SHEET + "f")
            if formula is not None:
                cached = value or "trống"
                value = f"={formula.text or ''} [cache={cached}]"
            if value.strip():
                cells[column] = value
        if cells:
            rows[int(row.attrib["r"])] = cells
    return rows


def read_workbook(rev: Optional[str] = None, *, path: Optional[Path] = None) -> dict[str, dict[int, dict[str, str]]]:
    filename = SOURCES["07"]
    stream = io.BytesIO(source_bytes(filename, rev)) if rev is not None else (path or CORE / filename)
    with ZipFile(stream) as package:
        workbook = ET.fromstring(package.read("xl/workbook.xml"))
        relations = ET.fromstring(package.read("xl/_rels/workbook.xml.rels"))
        targets = {
            link.attrib["Id"]: link.attrib["Target"]
            for link in relations
            if link.get("TargetMode") != "External"
        }
        shared = []
        if "xl/sharedStrings.xml" in package.namelist():
            shared_root = ET.fromstring(package.read("xl/sharedStrings.xml"))
            shared = [shared_text(node) for node in shared_root.findall(SHEET + "si")]

        data = {}
        for sheet in workbook.findall(f"{SHEET}sheets/{SHEET}sheet"):
            name = sheet.attrib["name"]
            target = targets[sheet.attrib[OFFICE_REL + "id"]]
            member = target.lstrip("/") if target.startswith("/") else posixpath.join("xl", target)
            root = ET.fromstring(package.read(posixpath.normpath(member)))
            data[name] = sheet_rows(root, shared)
        return data


def indexed_rows(data, name: str) -> dict[str, int]:
    if name not in data:
        raise SourceError(f"Thiếu sheet {name} trong Core 07.")
    rows = data[name]
    label = SHEET_KEYS[name]
    if rows.get(1, {}).get("A") != label:
        raise SourceError(f"{name}!A1 cần tiêu đề {label}.")
    indexes = {}
    for number, cells in rows.items():
        if number == 1:
            continue
        key = cells.get("A", "").strip().upper()
        if not key:
            raise SourceError(f"{name}!A{number} thiếu {label}.")
        if key in indexes:
            raise SourceError(f"{name}!A{number} trùng {key} ở dòng {indexes[key]}.")
        indexes[key] = number
    return indexes


def print_row(name: str, number: int, cells: dict[str, str]) -> None:
    entries = []
    for column, value in cells.items():
        display = " / ".join(value.splitlines()).replace("|", r"\|")
        entries.append(f"{column}{number}={display}")
    print(f"{name}!{number} | " + " | ".join(entries))


def show_sheet(data, name: str, key: Optional[str]) -> None:
    name_by_case = {label.casefold(): label for label in data}
    actual_name = name_by_case.get(name.strip().casefold())
    if actual_name is None:
        raise SourceError(f"Sheet {name} chưa được tìm thấy. Có các sheet " + ", ".join(data) + ".")
    rows = data[actual_name]
    if key is None:
        for number, cells in rows.items():
            print_row(actual_name, number, cells)
        return
    if actual_name not in SHEET_KEYS:
        raise SourceError(f"Mở toàn sheet {actual_name} để tra dữ liệu.")
    number = indexed_rows(data, actual_name).get(key.strip().upper())
    if number is None:
        raise SourceError(f"Không tìm thấy {key} trong {actual_name}.")
    print_row(actual_name, number, rows[number])


def read_backlog(data, milestones: dict[str, int]) -> dict[str, Task]:
    indexes = indexed_rows(data, "Backlog")
    if not indexes:
        raise SourceError("Backlog chưa có task.")
    rows = data["Backlog"]
    columns = {value: column for column, value in rows[1].items()}
    required = {"Milestone", "Task", "Depends on", "Priority", "Status"}
    missing_headers = sorted(required - columns.keys())
    if missing_headers:
        raise SourceError("Backlog thiếu cột " + ", ".join(missing_headers) + ".")

    tasks = {}
    for key, number in indexes.items():
        values = {label: rows[number].get(columns[label], "").strip() for label in required}
        required_values = sorted(label for label in required if label != "Depends on" and not values[label])
        if required_values:
            raise SourceError(f"Backlog dòng {number} thiếu " + ", ".join(required_values) + ".")
        milestone = values["Milestone"].upper()
        if milestone not in milestones:
            raise SourceError(f"{key} tham chiếu milestone {milestone} chưa có trong Roadmap.")
        raw_dependencies = values["Depends on"]
        dependencies = ()
        if raw_dependencies not in {"", "-", "–", "—"}:
            dependencies = tuple(part.strip().upper() for part in raw_dependencies.split(","))
        missing = [value or "(trống)" for value in dependencies if value not in indexes]
        if missing:
            raise SourceError(f"{key} có dependency chưa có trong Backlog gồm " + ", ".join(missing) + ".")
        tasks[key] = Task(number, milestone, values["Task"], dependencies, values["Priority"], values["Status"])

    graph = TopologicalSorter({key: task.dependencies for key, task in tasks.items()})
    try:
        graph.prepare()
    except CycleError as error:
        raise SourceError("Vòng dependency trong Backlog " + " → ".join(error.args[1]) + ".") from error
    return tasks


def open_dependencies(task: Task, tasks: dict[str, Task]) -> list[str]:
    return [dep for dep in task.dependencies if not tasks[dep].complete]


def show_task(data, tasks: dict[str, Task], key: str) -> None:
    key = key.strip().upper()
    if key not in tasks:
        raise SourceError(f"Không tìm thấy {key} trong Backlog.")
    task = tasks[key]
    print_row("Backlog", task.row, data["Backlog"][task.row])
    for dep in task.dependencies:
        print(f"  <- {dep} | {tasks[dep].status} | Backlog!{tasks[dep].row}")
    dependents = [k for k, t in tasks.items() if key in t.dependencies]
    if dependents:
        print("  -> Mở khóa cho: " + ", ".join(dependents))
    waiting = open_dependencies(task, tasks)
    print("Dependency trực tiếp còn mở: " + (", ".join(waiting) or "không có"))
    print(f"Đối chiếu cổng {task.milestone} trong Roadmap trước khi nhận việc.")


def show_status(data, milestones: dict[str, int], tasks: dict[str, Task], selected: Optional[str]) -> None:
    grouped = {milestone: [] for milestone in milestones}
    for key, task in tasks.items():
        grouped[task.milestone].append((key, task))

    roadmap = data["Roadmap"]
    columns = {value: column for column, value in roadmap[1].items()}
    if "Status" not in columns:
        raise SourceError("Roadmap thiếu cột Status.")
    print("Roadmap hiện tại | trạng thái ghi trong sheet | task Backlog hoàn thành/tổng")
    for milestone, number in milestones.items():
        status = roadmap[number].get(columns["Status"], "(trống)")
        done = sum(task.complete for _, task in grouped[milestone])
        print(f"  {milestone} | {status} | {done}/{len(grouped[milestone])}")

    if selected is not None:
        selected = selected.strip().upper()
        if selected not in milestones:
            raise SourceError(f"Không tìm thấy {selected} trong Roadmap.")
    else:
        selected = next((
            milestone for milestone, items in grouped.items()
            if any(task.priority.upper() == "MUST" and not task.complete for _, task in items)
        ), None)
        if selected is None:
            print("\nBacklog đã hết task MUST đang mở. Đối chiếu các cổng Roadmap để nghiệm thu.")
            return

    print(f"\n{selected} | cổng và task chưa hoàn thành")
    number = milestones[selected]
    print_row("Roadmap", number, roadmap[number])
    for key, task in grouped[selected]:
        if not task.complete:
            waiting = ", ".join(open_dependencies(task, tasks)) or "đủ dependency trực tiếp"
            print(f"  {key} | {task.priority} | {task.status} | {waiting} | {task.description}")
    print("Đối chiếu cổng Roadmap và bằng chứng trước khi nhận việc hoặc đóng milestone.")


def show_dashboard(data) -> None:
    """Print live Python-computed Executive Dashboard (no Excel [cache=trống])."""
    from ref_builder import _progress_bar, compute_live_metrics

    runtime_json = json.loads((CORE / "dialogue_silent_exploration_runtime.json").read_text(encoding="utf-8-sig"))
    m = compute_live_metrics(data, runtime_json)
    c = m["counts"]
    print("=== CA TRỰC CUỐI CÙNG · LIVE DASHBOARD (Core v3.6.2 · Campus V2.0 Sync) ===")
    print(f"Runtime JSON: schema={m['schema_version']} | design={m['design_revision']} | policy={m['decision_ref']}")
    print(
        f"Tổng quan: {c['chapters']} chương (~{c['planned_minutes']}p) | {c['locations']} LOC | "
        f"{c['events']} Events | {c['puzzles']} Puzzles | {c['evidence']} Evidence | {c['patients']} Bệnh nhân"
    )
    print(
        f"Thoại DEC-VO-01: {c['dialogue_total']} dòng "
        f"({c['dialogue_vo']} VO, {c['dialogue_silent']} INNER_SUB_SILENT, "
        f"{c['dialogue_journal']} CUT_TO_JOURNAL, {c['dialogue_ui']} UI_NON_VO) + {c['ambient_barks']} barks"
    )
    print(
        f"Backlog ({c['backlog_total']}): {c['backlog_done']} Hoàn thành | {c['backlog_in_progress']} Đang làm | "
        f"{c['backlog_pending']} Chờ duyệt | {c['backlog_todo']} Chưa làm"
    )
    print(
        f"QA ({c['qa_total']}): {c['qa_passed_any']} Pass/Đạt | {m['qa_status'].get('Đang làm',0)} Đang làm | "
        f"{m['qa_status'].get('Chờ duyệt',0)} Chờ duyệt | {m['qa_status'].get('Chưa test',0)} Chưa test"
    )
    print(
        f"Decisions ({c['decisions']}): {m['decisions_by_class'].get('active',0)} Hiệu lực | "
        f"{m['decisions_by_class'].get('partial',0)} Kế thừa/Cập nhật | {m['decisions_by_class'].get('pending',0)} Chờ duyệt"
    )
    print("\nMilestones:")
    for ms in m["milestones"]:
        bar = _progress_bar(ms["done"], ms["total"], 10)
        print(f"  {ms['milestone']} [{bar}] {ms['done']:2d}/{ms['total']:<2d} ({ms['status']}) | MUST mở: {len(ms['must_open'])}")
    print("\nCần Chủ Dự án Duyệt / Mở Cổng:")
    for d in m["pending_decisions"]:
        print(f"  [DEC CHỜ DUYỆT] {d['ID']} ({d.get('Chapter','')}) — {d.get('Decision','')[:120]}")
    for t in m["pending_tasks"]:
        print(f"  [CHUYÊN GIA 0/3] {t['ID']} ({t.get('Milestone','')}) — {t.get('Task','')[:120]}")
    print("  [PLAYTEST 0/6]   TASK010 (M2) — docs/operations/human-gates-and-errata.md")
    print("  [RUNTIME M2]     TASK031-A/B — Loader & DialoguePresenter v3.6.2")


def show_decisions(data, status_filter: str, query: Optional[str]) -> None:
    """List 07/Decisions grouped cleanly by supersession/approval class."""
    from ref_builder import classify_decision, read_sheet_dicts, strip_accents

    _, rows = read_sheet_dicts(data, "Decisions")
    q_fold = strip_accents(query) if query else ""
    matched = []
    for r in rows:
        cls = classify_decision(r.get("Status", ""))
        if status_filter != "all" and cls != status_filter:
            continue
        if q_fold and q_fold not in strip_accents(f"{r.get('ID','')} {r.get('Chapter','')} {r.get('Decision','')} {r.get('Status','')}"):
            continue
        matched.append((cls, r))

    print(f"Decisions ({len(matched)}/{len(rows)}, filter={status_filter}):")
    for cls, r in reversed(matched):
        tag = {"pending": "CHỜ DUYỆT", "active": "HIỆU LỰC", "partial": "KẾ THỪA/CẬP NHẬT", "superseded": "ĐÃ THAY THẾ"}[cls]
        print(f"  [{tag:16s}] {r['ID']} (R{r['_row']}, {r.get('Chapter','')}) | {r.get('Status','')}")
        print(f"      {r.get('Decision','')}")


def show_search(data, query: str, scope: str, limit: int) -> None:
    """Fast Vietnamese accent-tolerant search across Core 01–07, JSON, active MD & code."""
    from ref_builder import CORE_DOCX, iter_files_pruned, read_sheet_dicts, strip_accents

    terms = [t for t in strip_accents(query).split() if t]
    if not terms:
        raise SourceError("Cần nhập ít nhất một từ khóa để tìm kiếm.")

    def matches(text: str) -> bool:
        folded = strip_accents(text)
        return all(t in folded for t in terms)

    hits: list[tuple[int, str, str]] = []  # (priority, citation, snippet)

    if scope in ("all", "xlsx"):
        for sname in data:
            headers, recs = read_sheet_dicts(data, sname)
            if recs:
                key_col = headers[0]
                for rec in recs:
                    row_id = rec.get(key_col, f"R{rec['_row']}")
                    joined = " | ".join(f"{h}={rec[h]}" for h in headers if rec.get(h))
                    if matches(joined):
                        prio = 0 if matches(row_id) else 1
                        hits.append((prio, f"07/{sname}!{rec['_row']} ({row_id})", joined[:220]))
            else:
                for rnum, cells in data[sname].items():
                    joined = " | ".join(cells.values())
                    if matches(joined):
                        hits.append((2, f"07/{sname}!{rnum}", joined[:220]))

    if scope in ("all", "json"):
        rj = json.loads((CORE / "dialogue_silent_exploration_runtime.json").read_text(encoding="utf-8-sig"))
        for l in rj.get("lines", []):
            blob = f"{l.get('id','')} {l.get('chapter','')} {l.get('speaker','')} {l.get('presentationMode','')} {l.get('runtimeCopy','')} {l.get('context','')} {l.get('pocketNoteText','')} {l.get('stageDirection','')}"
            if matches(blob):
                prio = 0 if matches(l.get("id", "")) else 1
                hits.append((prio, f"JSON/Dialogue:{l.get('id','')} ({l.get('chapter','')}/{l.get('presentationMode','')})", f"[{l.get('speaker','')}] {l.get('runtimeCopy','')[:180]}"))
        for b in rj.get("ambientBarks", []):
            blob = f"{b.get('id','')} {b.get('chapter','')} {b.get('speaker','')} {b.get('copy','')} {b.get('context','')}"
            if matches(blob):
                hits.append((1, f"JSON/Bark:{b.get('id','')}", f"[{b.get('speaker','')}] {b.get('copy','')[:180]}"))

    if scope in ("all", "core"):
        for num, (fname, _) in CORE_DOCX.items():
            blocks = word_blocks(CORE / fname)
            cur_h = "(Đầu tài liệu)"
            for blk in blocks:
                if blk.heading is not None:
                    cur_h = blk.text
                    if matches(cur_h):
                        hits.append((0, f"Core {num} § {cur_h}", f"[Heading H{blk.heading}] {cur_h}"))
                elif matches(blk.text):
                    hits.append((2, f"Core {num} § {cur_h}", blk.text[:220]))

    if scope in ("all", "md"):
        for sub in ("operations", "campus", "ch01r", "graphics", "prototype"):
            folder = DOCS / sub
            if not folder.exists():
                continue
            for md in sorted(folder.glob("*.md")):
                for idx, line in enumerate(md.read_text(encoding="utf-8", errors="replace").splitlines(), 1):
                    if line.strip() and matches(line):
                        hits.append((3, f"docs/{sub}/{md.name}:L{idx}", line.strip()[:200]))

    if scope in ("all", "code"):
        for base in (REPO / "Prototype" / "Assets" / "CTCC", REPO / "tools"):
            if not base.exists():
                continue
            for f in iter_files_pruned(base):
                if f.suffix in {".cs", ".py", ".ps1", ".shader", ".unity"} and matches(f.name):
                    hits.append((1, f"CODE:{f.relative_to(REPO).as_posix()}", f.name))

    hits.sort(key=lambda x: (x[0], x[1]))
    print(f"Search '{query}' (scope={scope}) -> {len(hits)} kết quả (hiển thị tối đa {limit}):")
    for _, cite, snip in hits[:limit]:
        print(f"  [{cite}] {snip}")
    if len(hits) > limit:
        print(f"  ... còn {len(hits) - limit} kết quả nữa (tăng --limit hoặc thu hẹp --scope).")


def show_brief(data, entity_raw: str, compact: bool) -> None:
    """1-call 360-degree AI Context Packer for any project entity ID."""
    from ref_builder import CORE_DOCX, classify_decision, iter_files_pruned, read_sheet_dicts, strip_accents

    key = entity_raw.strip()
    key_u = key.upper()
    key_re = re.compile(rf"(?<![A-Za-z0-9_]){re.escape(key_u)}(?![A-Za-z0-9_])", re.IGNORECASE)
    key_fold = strip_accents(key)

    def row_matches(rec: dict[str, str], exact_cols: tuple[str, ...] = ()) -> int:
        """Return 2 for exact ID match, 1 for whole-token mention, 0 otherwise."""
        for col in exact_cols:
            v = rec.get(col, "").strip().upper()
            if v == key_u or v.startswith(key_u + " ") or v.startswith(key_u + "-") and key_u.startswith("CH"):
                return 2
        blob = " ".join(v for k, v in rec.items() if k != "_row")
        if key_re.search(blob):
            return 1
        return 0

    print(f"=== 360° ENTITY BRIEF: {key_u} (SSoT: Core v3.6.2 · Campus V2.0 Sync) ===")

    # Recommend skill based on prefix
    skill_hint = "ctcc-production"
    if key_u.startswith(("LOC", "K-", "B1", "UT-", "CH")):
        skill_hint = "ctcc-level + ctcc-gameplay"
    elif key_u.startswith(("F101", "PZ", "G0", "OBS", "EX")):
        skill_hint = "ctcc-gameplay + ctcc-qa"
    elif key_u.startswith(("CAN", "WR", "PT", "FS", "PAY", "END", "C0", "C1", "CHAR", "EVT")):
        skill_hint = "ctcc-narrative"
    elif key_u.startswith(("E0", "E1", "PROP")):
        skill_hint = "ctcc-narrative + ctcc-gameplay"
    elif key_u.startswith(("AR", "AU", "WORLD-A")):
        skill_hint = "ctcc-art-audio"
    elif "Q" in key_u and "-" in key_u:
        skill_hint = "ctcc-qa"
    print(f"Skill đề xuất: {skill_hint}")

    # Task dependency graph if Backlog ID
    milestones = indexed_rows(data, "Roadmap")
    tasks = read_backlog(data, milestones)
    if key_u in tasks:
        t = tasks[key_u]
        print(f"\n[Backlog!{t.row}] {key_u} | Milestone={t.milestone} | Priority={t.priority} | Status={t.status}")
        print(f"  Mô tả & Pass: {t.description}")
        if t.dependencies:
            print("  Upstream dependencies:")
            for dep in t.dependencies:
                dt = tasks[dep]
                print(f"    <- {dep} ({dt.status}, {dt.milestone}) | {dt.description[:100]}")
        downstream = [k for k, v in tasks.items() if key_u in v.dependencies]
        if downstream:
            print("  Mở khóa trực tiếp cho: " + ", ".join(downstream))

    # Active/Pending/Partial Decisions mentioning this entity
    _, dec_rows = read_sheet_dicts(data, "Decisions")
    dec_hits = []
    for r in dec_rows:
        score = row_matches(r, ("ID", "Chapter"))
        if score:
            dec_hits.append((score, classify_decision(r.get("Status", "")), r))
    if dec_hits:
        print(f"\n[Decisions liên quan ({len(dec_hits)}) — kiểm kỹ nhãn kế thừa!]")
        for _, cls, r in sorted(dec_hits, key=lambda x: (-x[0], int(x[2]["_row"])), reverse=False)[: (6 if compact else 15)]:
            tag = {"pending": "CHỜ DUYỆT", "active": "HIỆU LỰC", "partial": "KẾ THỪA/CẬP NHẬT", "superseded": "ĐÃ THAY THẾ"}[cls]
            print(f"  [{tag}] {r['ID']} ({r.get('Chapter','')}) | {r.get('Status','')} :: {r.get('Decision','')[:160]}")

    # Cross-sheet structured lookup
    sheet_order = [
        ("Chapter gates", ("Chapter",)),
        ("Locations", ("LOC",)),
        ("Reveal order", ("Chương",)),
        ("Evidence Specs", ("ID",)),
        ("Provenance Matrix", ("ID",)),
        ("Puzzle specs", ("ID", "Chapter")),
        ("Events", ("ID",)),
        ("Patients", ("ID",)),
        ("Plot twists", ("ID", "Chương")),
        ("Foreshadowing", ("FS ID",)),
        ("Payoff", ("ID",)),
        ("Timeline", ("ID",)),
        ("Canon Matrix", ("Mốc / ID",)),
        ("Ending Matrix", ("END",)),
        ("PZ10 Matrix", ("Vòng",)),
        ("Canon checks", ("ID",)),
        ("Assets", ("ID", "Chapter")),
        ("Narrative QA", ("ID",)),
        ("QA", ("ID", "Chapter")),
    ]
    cap = 5 if compact else 12
    for sname, exact_cols in sheet_order:
        headers, recs = read_sheet_dicts(data, sname)
        matches = [(row_matches(r, exact_cols), r) for r in recs]
        matches = [(sc, r) for sc, r in matches if sc > 0]
        if not matches:
            continue
        matches.sort(key=lambda x: -x[0])
        print(f"\n[07/{sname} ({len(matches)} dòng khớp)]")
        for _, r in matches[:cap]:
            rid = r.get(headers[0], f"R{r['_row']}")
            summary = " | ".join(f"{h}: {r[h][:120]}" for h in headers[1:5] if r.get(h))
            print(f"  • {rid} (R{r['_row']}): {summary}")
        if len(matches) > cap:
            print(f"  ... (+{len(matches) - cap} dòng nữa; chạy `sheet \"{sname}\"` để xem đủ)")

    # Dialogue summary from runtime JSON
    rj = json.loads((CORE / "dialogue_silent_exploration_runtime.json").read_text(encoding="utf-8-sig"))
    dl_hits = [
        l for l in rj.get("lines", [])
        if l.get("id", "").upper() == key_u
        or l.get("chapter", "").upper() == key_u
        or key_re.search(f"{l.get('context','')} {l.get('runtimeCopy','')} {l.get('speaker','')}")
    ]
    if dl_hits:
        vo_cnt = sum(1 for l in dl_hits if l.get("needsVO"))
        print(f"\n[Runtime Dialogue JSON ({len(dl_hits)} dòng khớp, {vo_cnt} VO)]")
        for l in dl_hits[: (5 if compact else 10)]:
            print(f"  • {l['id']} ({l['chapter']} · {l['presentationMode']} · VO={l['needsVO']}): [{l['speaker']}] {l['runtimeCopy'][:130]}")
        if len(dl_hits) > (5 if compact else 10):
            print(f"  ... (+{len(dl_hits) - (5 if compact else 10)} dòng nữa)")

    # Coordinates if Location / Building
    if key_u.startswith(("LOC", "K-", "UT-", "B1")):
        for jname in ("layout.json", "campus-layout-concept.json"):
            jp = DOCS / "prototype" / jname
            if jp.exists() and key_u in jp.read_text(encoding="utf-8", errors="replace").upper():
                print(f"\n[Tọa độ / JSON]: Có định nghĩa trực tiếp trong docs/prototype/{jname}")

    # Core 01–06 heading pointers
    core_hits = []
    for num, (fname, _) in CORE_DOCX.items():
        for blk in word_blocks(CORE / fname):
            if blk.heading is not None and (key_re.search(blk.text) or key_fold in strip_accents(blk.text)):
                core_hits.append(f"Core {num} § {blk.text}")
    if core_hits:
        print(f"\n[Heading Core 01–06 liên quan ({len(core_hits)})]")
        for h in core_hits[:10]:
            print(f"  • {h}")

    # Matching Unity C# / tools files
    code_hits = []
    for base in (REPO / "Prototype" / "Assets" / "CTCC", REPO / "tools"):
        if not base.exists():
            continue
        for f in iter_files_pruned(base):
            if f.suffix in {".cs", ".py", ".ps1"} and key_fold in strip_accents(f.name):
                code_hits.append(f.relative_to(REPO).as_posix())
    if code_hits:
        print(f"\n[Mã nguồn / Tools khớp tên ({len(code_hits)})]")
        for c in code_hits[:10]:
            print(f"  • {c}")


def check_sources(data, tasks: dict[str, Task], rev: Optional[str] = None) -> None:
    for filename in SOURCES.values():
        if filename.endswith(".docx") and not any(
            block.heading is not None for block in word_blocks(CORE / filename, rev=rev)
        ):
            raise SourceError(f"{filename} thiếu heading để tra mục.")
    for name in ("Dashboard", "Changelog", *SHEET_KEYS):
        if not data.get(name):
            raise SourceError(f"Thiếu dữ liệu ở sheet {name}.")
        if name in SHEET_KEYS and not indexed_rows(data, name):
            raise SourceError(f"Sheet {name} chưa có ID dữ liệu.")

    decisions = data["Decisions"]
    headers = decisions[1].keys()
    extra = [
        f"{column}{number}" for number, row in decisions.items() if number != 1
        for column in row if column not in headers
    ]
    if extra:
        print("Lưu ý Core 07 | Cột chưa có tiêu đề ở Decisions: " + ", ".join(extra))
    for key, task in tasks.items():
        waiting = open_dependencies(task, tasks)
        if task.complete and waiting:
            print(f"Lưu ý Backlog | {key} đã hoàn thành trong khi dependency còn mở: " + ", ".join(waiting))
    print(f"Đã kiểm cấu trúc {len(SOURCES)} file Core, {len(data)} sheet và DAG của {len(tasks)} task.")


def audit_docs() -> None:
    """Comprehensive v2.0 governance gate: SHA256SUMS, whitelist, ALL links, INDEX, reference freshness, JSON parity."""
    from ref_builder import iter_files_pruned, read_sha256sums

    errors: list[str] = []
    warnings: list[str] = []

    # 1. Verify 11/11 SHA256SUMS.txt
    sums_path = CORE / "SHA256SUMS.txt"
    sums_map: dict[str, str] = {}
    sums_digest = ""
    if not sums_path.exists():
        errors.append("Thiếu docs/Core/SHA256SUMS.txt")
    else:
        sums_map, sums_digest = read_sha256sums()
        for name, expected in sums_map.items():
            target = CORE / name
            if not target.exists():
                errors.append(f"SHA256SUMS.txt trỏ tới tệp không tồn tại: docs/Core/{name}")
                continue
            actual = hashlib.sha256(target.read_bytes()).hexdigest()
            if actual != expected:
                errors.append(
                    f"Lệch SHA-256 ở docs/Core/{name}: kỳ vọng {expected[:12]}, thực tế {actual[:12]} "
                    "(hãy cập nhật SHA256SUMS.txt sau khi sửa Core)."
                )
        if len(sums_map) < 11:
            errors.append(f"SHA256SUMS.txt chỉ có {len(sums_map)} dòng (kỳ vọng >= 11).")

    # 2. Enforce Markdown placement whitelist (fast pruned walk!)
    allowed_root_md = {"AGENTS.md", "README.md"}
    allowed_docs_top_md = {"INDEX.md", "CANON-AUDIT.md", "CHANGELOG.md", "RELEASE-NOTES.md"}
    all_md_files = iter_files_pruned(REPO, suffix=".md")
    docs_md_files: list[Path] = []

    for md in all_md_files:
        rel = md.relative_to(REPO)
        parts = rel.parts
        if len(parts) == 1:
            if parts[0] not in allowed_root_md:
                errors.append(f"Tài liệu sai vị trí ở root: {rel.as_posix()} (chỉ cho phép {sorted(allowed_root_md)}).")
        elif parts[0] == ".agents":
            valid_skill = len(parts) == 4 and parts[1] == "skills" and parts[3] == "SKILL.md"
            valid_rule = len(parts) == 3 and parts[1] == "rules" and parts[2].endswith(".md")
            if not (valid_skill or valid_rule):
                errors.append(f"Tài liệu sai vị trí trong .agents: {rel.as_posix()}.")
        elif parts[0] == "Prototype":
            if rel.as_posix() != "Prototype/ThirdPartyNotices.md":
                errors.append(f"Tài liệu sai vị trí trong Prototype/: {rel.as_posix()} (chỉ cho phép Prototype/ThirdPartyNotices.md).")
        elif parts[0] == "docs":
            docs_md_files.append(md)
            if len(parts) == 2:
                if parts[1] not in allowed_docs_top_md:
                    errors.append(f"Tệp .md sai vị trí ở docs/: {rel.as_posix()} (chỉ cho phép {sorted(allowed_docs_top_md)}).")
            elif parts[1] == "Core" and (len(parts) != 3 or parts[2] not in allowed_docs_top_md):
                errors.append(f"Tệp .md ngoài danh mục Core: {rel.as_posix()}.")
            elif parts[1] not in ALLOWED_DOCS_DIRS:
                errors.append(f"Thư mục không nằm trong whitelist docs/: {rel.as_posix()} (chỉ cho phép {sorted(ALLOWED_DOCS_DIRS)}).")
        else:
            errors.append(f"Tài liệu .md ngoài khu vực cho phép: {rel.as_posix()}.")

    # 3. Verify ALL local Markdown links across 100% of .md files in repo
    index_resolved_targets: set[Path] = set()
    link_count = 0
    for md in all_md_files:
        # Skip scanning code-fence blocks so example markdown snippets aren't treated as links
        raw_text = md.read_text(encoding="utf-8", errors="replace")
        cleaned = re.sub(r"```.*?```", "", raw_text, flags=re.DOTALL)
        for target_raw in re.findall(r"\[[^\]]*\]\(([^)]+)\)", cleaned):
            target_raw = target_raw.strip()
            if target_raw.startswith(("http://", "https://", "#", "file://", "mailto:")):
                continue
            clean = target_raw.split("#", 1)[0].strip()
            if not clean:
                continue
            link_count += 1
            resolved = (md.parent / clean).resolve()
            if not resolved.exists():
                errors.append(f"Liên kết gãy trong {md.relative_to(REPO).as_posix()}: {target_raw}")
            elif md == CORE / "INDEX.md":
                index_resolved_targets.add(resolved)

    # 4. Verify every human-authored .md inside docs/ (except INDEX.md & auto-generated core-mirrors/*) is registered in INDEX.md
    human_docs_md = []
    for md in docs_md_files:
        rel_docs = md.relative_to(DOCS).as_posix()
        if md.name == "INDEX.md" or rel_docs.startswith("reference/core-mirrors/"):
            continue
        human_docs_md.append(md)
        if md.resolve() not in index_resolved_targets:
            errors.append(f"Tài liệu chưa đăng ký trong docs/Core/INDEX.md: {md.relative_to(REPO).as_posix()}")

    # 5. Verify Reference Hub Freshness (docs/reference/manifest.json)
    manifest_path = DOCS / "reference" / "manifest.json"
    if not manifest_path.exists():
        errors.append("Thiếu docs/reference/manifest.json — hãy chạy `python docs/agent/project_docs.py build-reference`.")
    else:
        manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
        if manifest.get("coreSha256SumsDigest") != sums_digest:
            errors.append(
                "Kho tham chiếu docs/reference/ đã cũ so với docs/Core/SHA256SUMS.txt — "
                "hãy chạy `python docs/agent/project_docs.py build-reference`."
            )
        for rel_gen, expected_sha in manifest.get("generatedFiles", {}).items():
            gen_path = REPO / rel_gen
            if not gen_path.exists():
                errors.append(f"Thiếu tệp tham chiếu sinh tự động: {rel_gen}")
            else:
                actual_sha = hashlib.sha256(gen_path.read_bytes()).hexdigest()
                if actual_sha != expected_sha:
                    errors.append(
                        f"Tệp tham chiếu read-only bị sửa tay hoặc lệch bản sinh: {rel_gen} "
                        "(hãy chạy lại `build-reference`)."
                    )

    # 6. Verify Core 07 Dialogue <-> dialogue_silent_exploration_runtime.json 143-line parity
    wb = read_workbook()
    dl_sheet = {row["A"]: row for rnum, row in wb["Dialogue"].items() if rnum != 1 and row.get("A")}
    rj = json.loads((CORE / "dialogue_silent_exploration_runtime.json").read_text(encoding="utf-8-sig"))
    rj_lines = {l["id"]: l for l in rj.get("lines", [])}
    if set(dl_sheet) != set(rj_lines) or len(rj_lines) != 143:
        errors.append(f"Lệch danh sách ID thoại giữa Core 07 ({len(dl_sheet)}) và Runtime JSON ({len(rj_lines)}).")
    else:
        for lid, line in rj_lines.items():
            row = dl_sheet[lid]
            if line.get("chapter") != row.get("B") or line.get("legacyCopy", "") != row.get("E", ""):
                errors.append(f"Lệch dữ liệu thoại {lid} giữa Core 07 và Runtime JSON.")
                break

    # Unity must load the same dialogue source as Core.
    unity_dl = REPO / "Prototype" / "Assets" / "CTCC" / "Art" / "Resources" / "CTCC" / "Dialogue.json"
    if not unity_dl.is_file():
        errors.append("Thiếu Unity Dialogue.json.")
    else:
        ud = json.loads(unity_dl.read_text(encoding="utf-8"))
        xlsx_sha = sums_map.get(SOURCES["07"], "")
        unity_lines = {entry["id"]: entry for entry in ud.get("entries", [])}
        differs = sum(
            unity_lines.get(lid, {}).get("runtimeCopy") != line.get("runtimeCopy")
            or unity_lines.get(lid, {}).get("stageDirection") != line.get("stageDirection")
            for lid, line in rj_lines.items()
        )
        bark_differs = ud.get("ambientBarks", []) != rj.get("ambientBarks", [])
        if ud.get("sourceSha256") != xlsx_sha or differs or bark_differs:
            errors.append(
                "Unity Dialogue.json lệch so với Core 07 / dialogue_silent_exploration_runtime.json "
                f"(số ID lệch chữ hoặc dàn cảnh: {differs}, bark: {'lệch' if bark_differs else 'khớp'}). "
                "Hãy chạy lại `python tools/sync_production_data.py`."
            )

    if errors:
        raise SourceError("Phát hiện lỗi quản trị tài liệu:\n  - " + "\n  - ".join(errors))
    print(
        f"AUDIT-DOCS PASS: {len(sums_map)}/11 SHA-256 khớp, {len(all_md_files)} tệp .md toàn repo đúng whitelist, "
        f"0/{link_count} liên kết gãy, {len(human_docs_md)}/{len(human_docs_md)} tài liệu đã đăng ký INDEX.md, "
        f"docs/reference/ tươi mới 100%, 143/143 thoại đồng bộ."
    )
    for w in warnings:
        print(f"  [INFO] {w}")


def make_parser() -> argparse.ArgumentParser:
    parser = argparse.ArgumentParser(description=__doc__)
    source_group = parser.add_mutually_exclusive_group()
    source_group.add_argument("--rev", help="Đọc nguồn Core tại git revision chỉ định.")
    source_group.add_argument(
        "--design-lock",
        action="store_true",
        help="Đọc bộ nguồn khóa thiết kế chính thức Core v3.6.2 trên working tree (mặc định).",
    )
    commands = parser.add_subparsers(dest="command", required=True)

    document = commands.add_parser("doc", help="Đọc nội dung Word hoặc tra heading.")
    document.add_argument("number", choices=[number for number in SOURCES if number != "07"])
    views = document.add_mutually_exclusive_group()
    views.add_argument("--outline", action="store_true")
    views.add_argument("--section", help="Tên heading hoặc phần đầu duy nhất của tên mục.")

    sheet = commands.add_parser("sheet", help="Đọc sheet Excel, tùy chọn tra theo ID cột A.")
    sheet.add_argument("name")
    sheet.add_argument("id", nargs="?")

    task = commands.add_parser("task", help="Đọc một dòng Backlog và dependency.")
    task.add_argument("id")

    status = commands.add_parser("status", help="Đọc Roadmap và nhóm việc còn mở.")
    status.add_argument("--milestone")

    commands.add_parser("dashboard", help="Tính và in bảng điều khiển KPI sống + danh mục chờ chủ duyệt.")

    dec = commands.add_parser("decisions", help="Lọc sổ Quyết định theo trạng thái hiệu lực / kế thừa / chờ duyệt.")
    dec.add_argument("--status", choices=["all", "active", "pending", "partial", "superseded"], default="all")
    dec.add_argument("--pending", action="store_true", help="Lối tắt cho --status pending.")
    dec.add_argument("--query", help="Lọc thêm theo từ khóa.")

    srch = commands.add_parser("search", help="Tìm toàn văn không phân biệt dấu khắp Core 01–07, JSON, MD và mã nguồn.")
    srch.add_argument("query")
    srch.add_argument("--scope", choices=["all", "core", "xlsx", "json", "md", "code"], default="all")
    srch.add_argument("--limit", type=int, default=25)

    br = commands.add_parser("brief", help="Đóng gói hồ sơ 360° cho bất kỳ ID thực thể nào (CH, TASK, LOC, E, PZ, DEC...).")
    br.add_argument("id")
    br.add_argument("--compact", action="store_true", help="Rút gọn tối đa số dòng hiển thị để tiết kiệm token.")

    commands.add_parser("build-reference", help="Tái biên dịch kho tham chiếu tự động docs/reference/ và portal.html.")
    commands.add_parser("check", help="Kiểm cấu trúc nguồn, sheet, ID và DAG Backlog.")
    commands.add_parser("hashes", help="In SHA-256 của bảy file nguồn.")
    commands.add_parser("audit-docs", help="Cổng kiểm toàn vẹn toàn diện: SHA256SUMS, whitelist, 100%% link, INDEX, freshness & thoại.")
    return parser


def main() -> None:
    args = make_parser().parse_args()
    rev = None if args.design_lock else args.rev
    if args.command == "doc":
        show_document(args.number, args.outline, args.section, rev=rev)
    elif args.command == "hashes":
        for filename in SOURCES.values():
            digest = hashlib.sha256(source_bytes(filename, rev=rev)).hexdigest()
            print(f"{digest}  docs/{filename}")
    elif args.command == "audit-docs":
        audit_docs()
    else:
        data = read_workbook(rev=rev)
        if args.command == "sheet":
            show_sheet(data, args.name, args.id)
        elif args.command == "dashboard":
            show_dashboard(data)
        elif args.command == "decisions":
            st = "pending" if args.pending else args.status
            show_decisions(data, st, args.query)
        elif args.command == "search":
            show_search(data, args.query, args.scope, args.limit)
        elif args.command == "brief":
            show_brief(data, args.id, args.compact)
        elif args.command == "build-reference":
            from ref_builder import build_all_references

            info = build_all_references(data)
            print(
                f"BUILD-REFERENCE OK: Đã biên dịch {info['generated_count']} tệp vào docs/reference/ "
                f"({info['search_items']} mục tìm kiếm, portal.html={info['portal_bytes']//1024} KB, "
                f"SSoT={info['sums_digest'][:12]})."
            )
        else:
            milestones = indexed_rows(data, "Roadmap")
            tasks = read_backlog(data, milestones)
            if args.command == "task":
                show_task(data, tasks, args.id)
            elif args.command == "status":
                show_status(data, milestones, tasks, args.milestone)
            else:
                check_sources(data, tasks, rev=rev)


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    sys.stderr.reconfigure(encoding="utf-8")
    try:
        main()
    except (OSError, BadZipFile, ET.ParseError, KeyError, IndexError, ValueError) as error:
        sys.exit(f"Lỗi nguồn: {error}")
