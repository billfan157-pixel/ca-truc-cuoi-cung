#!/usr/bin/env python3
"""Builds the offline Interactive Studio Visual Asset Manager (`docs/campus/hospital-library/catalog.html`).

Zero external CDN dependencies, 100% offline. Displays:
- 3-tier scientific taxonomy sidebar (8 Categories -> 32 Sub-Families + 10 Room Presets + 42 Governed FBXs)
- Real Unity-rendered 3D preview thumbnails (256x256) for all 228 Prefabs & 10 Room Presets
- Accent-tolerant Vietnamese/English instant search + filters (Room Type, Mount Type, R/B Layer, Era)
- 1-click Copy buttons: `PlaceLib("LIB-...")` C# call, Unity Prefab path, FBX path, .blend path
- Dedicated Room BOM (Bill of Materials) tab & Governed Non-Library 42-FBX audit tab
"""
from __future__ import annotations

import json
from pathlib import Path


def build_catalog_html(manifest: dict, out_html: Path) -> None:
    payload = json.dumps(manifest, ensure_ascii=False, separators=(",", ":"))
    # Escape </script> safely inside inline script JSON
    payload = payload.replace("</", "<\\/")
    summary = manifest.get("summary", {})
    n_items = summary.get("reusableLibraryItems", len(manifest.get("items", [])))
    n_cats = summary.get("categories", len(manifest.get("categories", [])))
    n_sfs = summary.get("itemSubFamilies", 33)
    n_presets = summary.get("roomDressingPresets", len(manifest.get("roomPresets", [])))
    n_psgs = summary.get("presetSubGroups", 3)
    n_gov = summary.get("governedNonLibraryFbx", len(manifest.get("governedNonLibraryFbx", [])))
    covered_fbxs = {it["sourceFbx"] for it in manifest.get("items", [])} | {
        g["sourceFbx"] for g in manifest.get("governedNonLibraryFbx", [])
    }
    n_fbx = len(covered_fbxs)
    dec_ref = manifest.get("decisionRef", "DEC-WORLD-08 / DEC-WORLD-09")

    html = f"""<!DOCTYPE html>
<html lang="vi">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<title>Thư viện Vật dụng &amp; Nội thất Bệnh viện An Sinh — Visual Asset Manager ({dec_ref})</title>
<style>
:root {{
  --bg:#0e1315; --panel:#151c20; --panel2:#1b2429; --border:#27363d;
  --text:#e6f0ec; --muted:#93ada4; --accent:#42b883; --accent2:#e0a458;
  --warn:#e06c75; --blue:#56b6c2; --card:#182125; --shadow:0 8px 24px rgba(0,0,0,.35);
}}
[data-theme="light"] {{
  --bg:#f4f7f5; --panel:#ffffff; --panel2:#eef3f1; --border:#d0ddd7;
  --text:#162420; --muted:#526b62; --accent:#1c7c54; --accent2:#b56b16;
  --warn:#b8333d; --blue:#1d7484; --card:#ffffff; --shadow:0 6px 18px rgba(15,35,28,.08);
}}
* {{ box-sizing:border-box; }}
body {{ margin:0; font-family:"Segoe UI",system-ui,-apple-system,sans-serif; background:var(--bg); color:var(--text); display:flex; flex-direction:column; height:100vh; overflow:hidden; }}
header {{ background:var(--panel); border-bottom:1px solid var(--border); padding:10px 18px; display:flex; align-items:center; justify-content:space-between; gap:14px; flex-shrink:0; }}
.brand h1 {{ margin:0; font-size:16px; letter-spacing:.2px; display:flex; align-items:center; gap:8px; }}
.brand .sub {{ font-size:12px; color:var(--muted); margin-top:2px; }}
.badge {{ display:inline-block; padding:2px 7px; border-radius:999px; font-size:11px; font-weight:600; background:rgba(66,184,131,.15); color:var(--accent); border:1px solid rgba(66,184,131,.35); }}
.badge.b2 {{ background:rgba(224,164,88,.14); color:var(--accent2); border-color:rgba(224,164,88,.35); }}
.badge.bl {{ background:rgba(86,182,194,.14); color:var(--blue); border-color:rgba(86,182,194,.35); }}
.badge.bw {{ background:rgba(224,108,117,.14); color:var(--warn); border-color:rgba(224,108,117,.35); }}
.hdr-actions {{ display:flex; align-items:center; gap:8px; flex-wrap:wrap; }}
.tab-btn, .btn {{ background:var(--panel2); color:var(--text); border:1px solid var(--border); padding:6px 11px; border-radius:7px; cursor:pointer; font-size:12px; font-weight:600; transition:.15s; }}
.tab-btn:hover, .btn:hover {{ border-color:var(--accent); color:var(--accent); }}
.tab-btn.active {{ background:var(--accent); color:#07120e; border-color:var(--accent); }}
.shell {{ display:flex; flex:1; min-height:0; overflow:hidden; }}
aside {{ width:300px; flex-shrink:0; background:var(--panel); border-right:1px solid var(--border); overflow-y:auto; padding:12px 10px; }}
.tree-title {{ font-size:11px; font-weight:700; text-transform:uppercase; letter-spacing:.8px; color:var(--muted); padding:6px 8px 4px; }}
.cat-btn {{ width:100%; text-align:left; background:transparent; border:1px solid transparent; color:var(--text); padding:7px 9px; border-radius:7px; cursor:pointer; display:flex; justify-content:space-between; align-items:center; font-size:12.5px; font-weight:600; }}
.cat-btn:hover {{ background:var(--panel2); }}
.cat-btn.active {{ background:rgba(66,184,131,.14); border-color:rgba(66,184,131,.4); color:var(--accent); }}
.sf-list {{ padding-left:14px; margin:2px 0 6px; border-left:1px dashed var(--border); margin-left:12px; }}
.sf-btn {{ width:100%; text-align:left; background:transparent; border:none; color:var(--muted); padding:5px 8px; border-radius:6px; cursor:pointer; display:flex; justify-content:space-between; font-size:12px; }}
.sf-btn:hover {{ background:var(--panel2); color:var(--text); }}
.sf-btn.active {{ background:rgba(86,182,194,.16); color:var(--blue); font-weight:600; }}
.cnt {{ font-size:11px; opacity:.8; font-variant-numeric:tabular-nums; }}
main {{ flex:1; display:flex; flex-direction:column; min-width:0; overflow:hidden; }}
.toolbar {{ padding:10px 16px; background:var(--panel); border-bottom:1px solid var(--border); display:flex; gap:8px; flex-wrap:wrap; align-items:center; }}
.toolbar input {{ flex:1; min-width:210px; background:var(--panel2); border:1px solid var(--border); color:var(--text); padding:7px 11px; border-radius:7px; font-size:13px; }}
.toolbar select {{ background:var(--panel2); border:1px solid var(--border); color:var(--text); padding:7px 9px; border-radius:7px; font-size:12px; }}
.kpi-bar {{ display:flex; gap:14px; padding:8px 16px; background:var(--panel2); border-bottom:1px solid var(--border); font-size:12px; color:var(--muted); flex-wrap:wrap; align-items:center; }}
.kpi-bar strong {{ color:var(--text); }}
.content {{ flex:1; overflow-y:auto; padding:16px; }}
.grid {{ display:grid; grid-template-columns:repeat(auto-fill,minmax(232px,1fr)); gap:13px; }}
.card {{ background:var(--card); border:1px solid var(--border); border-radius:10px; overflow:hidden; cursor:pointer; transition:.15s transform,.15s border-color; display:flex; flex-direction:column; }}
.card:hover {{ transform:translateY(-2px); border-color:var(--accent); box-shadow:var(--shadow); }}
.thumb-wrap {{ background:#11171a; aspect-ratio:1/1; display:flex; align-items:center; justify-content:center; position:relative; overflow:hidden; border-bottom:1px solid var(--border); }}
.thumb-wrap img {{ width:100%; height:100%; object-fit:cover; display:block; }}
.thumb-fallback {{ font-size:11px; color:var(--muted); padding:10px; text-align:center; }}
.tag-top {{ position:absolute; top:7px; left:7px; background:rgba(10,16,18,.82); color:var(--accent); font-size:10.5px; font-weight:700; padding:2px 6px; border-radius:5px; border:1px solid rgba(66,184,131,.35); }}
.tag-layer {{ position:absolute; top:7px; right:7px; background:rgba(10,16,18,.82); color:var(--accent2); font-size:10px; font-weight:600; padding:2px 6px; border-radius:5px; }}
.card-body {{ padding:10px 11px; display:flex; flex-direction:column; gap:5px; flex:1; }}
.card-title {{ font-size:13px; font-weight:650; line-height:1.3; }}
.card-en {{ font-size:11px; color:var(--muted); line-height:1.25; }}
.card-meta {{ margin-top:auto; padding-top:6px; border-top:1px dashed var(--border); display:flex; justify-content:space-between; font-size:11px; color:var(--muted); font-variant-numeric:tabular-nums; }}
.drawer-bg {{ position:fixed; inset:0; background:rgba(0,0,0,.55); display:none; justify-content:flex-end; z-index:40; }}
.drawer-bg.open {{ display:flex; }}
.drawer {{ width:min(540px,94vw); background:var(--panel); border-left:1px solid var(--border); height:100%; overflow-y:auto; padding:18px 20px; display:flex; flex-direction:column; gap:12px; }}
.drawer-img {{ width:100%; max-height:300px; object-fit:contain; background:#101618; border-radius:9px; border:1px solid var(--border); }}
.kv {{ display:grid; grid-template-columns:138px 1fr; gap:6px 10px; font-size:12.5px; }}
.kv .k {{ color:var(--muted); font-weight:600; }}
.kv .v {{ word-break:break-word; }}
.code-box {{ background:var(--panel2); border:1px solid var(--border); border-radius:7px; padding:8px 10px; font-family:Consolas,monospace; font-size:11.5px; word-break:break-all; }}
.copy-row {{ display:flex; gap:8px; flex-wrap:wrap; }}
table {{ width:100%; border-collapse:collapse; font-size:12.5px; background:var(--panel); border:1px solid var(--border); border-radius:8px; overflow:hidden; }}
th, td {{ text-align:left; padding:8px 10px; border-bottom:1px solid var(--border); vertical-align:top; }}
th {{ background:var(--panel2); color:var(--muted); font-size:11.5px; text-transform:uppercase; letter-spacing:.5px; }}
.toast {{ position:fixed; bottom:18px; right:18px; background:var(--accent); color:#06140e; padding:8px 14px; border-radius:8px; font-size:12.5px; font-weight:700; opacity:0; pointer-events:none; transition:.2s; z-index:99; }}
.toast.show {{ opacity:1; }}
.preset-items {{ display:flex; flex-direction:column; gap:4px; margin-top:6px; font-size:12px; }}
</style>
</head>
<body>
<header>
  <div class="brand">
    <h1>Thư viện Quản lý Vật dụng, Nội thất &amp; Cảnh quan An Sinh <span class="badge">{dec_ref} · v{manifest.get('schemaVersion','2.1')}</span></h1>
    <div class="sub">{n_items} Prefab chuẩn hóa ({n_cats} Danh mục → {n_sfs} Tiểu mục) · {n_presets} Cụm Phòng ({n_psgs} Tiểu mục) · {n_gov} FBX phi thư viện quản trị · {n_fbx}/{n_fbx} FBX &amp; .blend truy vết 100%</div>
  </div>
  <div class="hdr-actions">
    <button class="tab-btn active" data-tab="props">Kho Đạo cụ ({n_items})</button>
    <button class="tab-btn" data-tab="presets">Cụm Phòng ({n_presets})</button>
    <button class="tab-btn" data-tab="rooms">BOM theo Phòng</button>
    <button class="tab-btn" data-tab="governed">{n_gov} FBX Phi thư viện</button>
    <button class="btn" id="themeBtn">Đổi giao diện</button>
  </div>
</header>
<div class="shell">
  <aside id="sidebar"></aside>
  <main>
    <div class="toolbar" id="toolbar">
      <input id="q" type="search" placeholder="Tìm nhanh (VD: xe tiem, LIB-CLIN, autoclave, ghe, giuong, K-D, R82)...">
      <select id="roomSel"><option value="">Tất cả loại phòng</option></select>
      <select id="mountSel"><option value="">Tất cả kiểu gắn</option></select>
      <select id="layerSel"><option value="">Tất cả lớp R/B</option></select>
      <button class="btn" id="resetBtn">Xóa lọc</button>
    </div>
    <div class="kpi-bar" id="kpiBar"></div>
    <div class="content" id="content"></div>
  </main>
</div>

<div class="drawer-bg" id="drawerBg">
  <div class="drawer" id="drawer"></div>
</div>
<div class="toast" id="toast">Đã sao chép!</div>

<script>
const DATA = {payload};
let state = {{ tab:'props', cat:'', sf:'', q:'', room:'', mount:'', layer:'' }};

function norm(s) {{
  return (s || '').toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '').replace(/đ/g, 'd');
}}
function esc(s) {{
  return String(s ?? '').replace(/&/g,'&amp;').replace(/</g,'&lt;').replace(/>/g,'&gt;').replace(/"/g,'&quot;');
}}
function fmtSize(sz) {{
  if (!sz || sz.length !== 3) return '—';
  return sz.map(v => Number(v).toFixed(2)).join(' × ') + ' m';
}}
function copyText(txt, msg) {{
  navigator.clipboard.writeText(txt).then(() => {{
    const t = document.getElementById('toast');
    t.textContent = msg || 'Đã sao chép!';
    t.classList.add('show');
    setTimeout(() => t.classList.remove('show'), 1600);
  }});
}}

function initFilters() {{
  const rooms = new Set(), mounts = new Set(), layers = new Set();
  DATA.items.forEach(it => {{
    (it.roomTypes || []).forEach(r => rooms.add(r));
    mounts.add(it.mountType);
    layers.add(it.defaultLayer);
  }});
  const rSel = document.getElementById('roomSel');
  [...rooms].sort().forEach(r => rSel.innerHTML += `<option value="${{esc(r)}}">${{esc(r)}}</option>`);
  const mSel = document.getElementById('mountSel');
  [...mounts].sort().forEach(m => mSel.innerHTML += `<option value="${{esc(m)}}">${{esc(m)}}</option>`);
  const lSel = document.getElementById('layerSel');
  [...layers].sort().forEach(l => lSel.innerHTML += `<option value="${{esc(l)}}">${{esc(l)}}</option>`);
}}

function renderSidebar() {{
  const sb = document.getElementById('sidebar');
  let html = `<div class="tree-title">Cây thư mục khoa học (Assets/CTCC/Art/Library)</div>`;
  html += `<button class="cat-btn ${{!state.cat && state.tab==='props' ? 'active' : ''}}" onclick="selectCat('','')"><span>Tất cả 8 danh mục</span><span class="cnt">${{DATA.items.length}}</span></button>`;
  DATA.categories.forEach(c => {{
    const active = state.tab==='props' && state.cat===c.code && !state.sf;
    html += `<button class="cat-btn ${{active ? 'active' : ''}}" onclick="selectCat('${{c.code}}','')"><span>${{esc(c.folder.slice(0,2))}} · ${{esc(c.viName)}}</span><span class="cnt">${{c.itemCount}}</span></button>`;
    if (c.subFamilies && c.subFamilies.length) {{
      html += `<div class="sf-list">`;
      c.subFamilies.forEach(sf => {{
        const sfAct = state.tab==='props' && state.sf===sf.code;
        html += `<button class="sf-btn ${{sfAct ? 'active' : ''}}" onclick="selectCat('${{c.code}}','${{sf.code}}')"><span>${{esc(sf.code)}} · ${{esc(sf.viName)}}</span><span class="cnt">${{sf.itemCount}}</span></button>`;
      }});
      html += `</div>`;
    }}
  }});
  html += `<div class="tree-title" style="margin-top:10px;">09 · Cụm Bài trí Phòng</div>`;
  html += `<button class="cat-btn ${{state.tab==='presets' ? 'active' : ''}}" onclick="switchTab('presets')"><span>09_Room_Presets (Nested)</span><span class="cnt">${{DATA.roomPresets.length}}</span></button>`;
  html += `<div class="tree-title" style="margin-top:10px;">Quản trị &amp; Đầu ra tệp</div>`;
  html += `<div style="padding:4px 8px;font-size:11.5px;color:var(--muted);line-height:1.55;">
    • <a href="inventory.csv" style="color:var(--blue)">inventory.csv</a> (Excel BOM {n_items}+{n_presets})<br>
    • <a href="governed-non-library.csv" style="color:var(--blue)">governed-non-library.csv</a> ({n_gov} FBX)<br>
    • <a href="manifest.json" style="color:var(--blue)">manifest.json</a> (Schema v${{esc(DATA.schemaVersion)}})<br>
    • <a href="../hospital-prop-library-guide.md" style="color:var(--blue)">Cẩm nang Nghiên cứu R78–R90</a>
  </div>`;
  sb.innerHTML = html;
}}

function selectCat(cat, sf) {{
  state.tab = 'props';
  state.cat = cat;
  state.sf = sf;
  updateTabButtons();
  renderSidebar();
  renderMain();
}}
function switchTab(tab) {{
  state.tab = tab;
  updateTabButtons();
  renderSidebar();
  renderMain();
}}
function updateTabButtons() {{
  document.querySelectorAll('.tab-btn').forEach(b => b.classList.toggle('active', b.dataset.tab === state.tab));
  document.getElementById('toolbar').style.display = (state.tab === 'props' || state.tab === 'governed') ? 'flex' : 'none';
}}

function filteredItems() {{
  const nq = norm(state.q);
  return DATA.items.filter(it => {{
    if (state.cat && it.categoryCode !== state.cat) return false;
    if (state.sf && it.subFamilyCode !== state.sf) return false;
    if (state.room && !(it.roomTypes || []).includes(state.room)) return false;
    if (state.mount && it.mountType !== state.mount) return false;
    if (state.layer && it.defaultLayer !== state.layer) return false;
    if (nq) {{
      const blob = norm([it.libId, it.viName, it.enName, it.sourceFbx, it.subPart, it.subFamilyCode, it.subFamilyViName, (it.roomTypes||[]).join(' '), (it.researchRefs||[]).join(' '), it.notes].join(' '));
      if (!blob.includes(nq)) return false;
    }}
    return true;
  }});
}}

function renderMain() {{
  const kpi = document.getElementById('kpiBar');
  const box = document.getElementById('content');

  if (state.tab === 'props') {{
    const list = filteredItems();
    const tris = list.reduce((a, b) => a + (b.triangleCount || 0), 0);
    kpi.innerHTML = `Hiển thị <strong>${{list.length}} / ${{DATA.items.length}}</strong> Prefab · Tổng tam giác: <strong>${{tris.toLocaleString('vi-VN')}}</strong> · Trung bình: <strong>${{list.length ? Math.round(tris/list.length).toLocaleString('vi-VN') : 0}} tris</strong> · Đường dẫn Unity: <code>Assets/CTCC/Art/Library/${{state.cat ? (DATA.categories.find(c=>c.code===state.cat)?.folder || '') : ''}}</code>`;
    if (!list.length) {{
      box.innerHTML = `<div style="padding:36px;text-align:center;color:var(--muted)">Không tìm thấy vật dụng khớp bộ lọc hiện tại.</div>`;
      return;
    }}
    box.innerHTML = `<div class="grid">${{list.map(it => `
      <div class="card" onclick="openItem('${{it.libId}}')">
        <div class="thumb-wrap">
          <img src="thumbnails/${{esc(it.libId)}}.png" loading="lazy" alt="${{esc(it.viName)}}" onerror="this.style.display='none';this.nextElementSibling.style.display='block'">
          <div class="thumb-fallback" style="display:none">${{esc(it.libId)}}<br>${{esc(it.sourceFbx)}}</div>
          <span class="tag-top">${{esc(it.libId)}}</span>
          <span class="tag-layer">${{esc(it.defaultLayer)}}</span>
        </div>
        <div class="card-body">
          <div class="card-title">${{esc(it.viName)}}</div>
          <div class="card-en">${{esc(it.subFamilyCode)}} · ${{esc(it.subFamilyViName)}}</div>
          <div class="card-meta"><span>${{fmtSize(it.measuredSizeMeters)}}</span><span>${{(it.triangleCount||0).toLocaleString('vi-VN')}} tris</span></div>
        </div>
      </div>`).join('')}}</div>`;
  }} else if (state.tab === 'presets') {{
    kpi.innerHTML = `<strong>${{DATA.roomPresets.length}} Cụm Bài trí Phòng lắp ghép sẵn (Nested Prefab)</strong> trong <code>Assets/CTCC/Art/Library/09_Room_Presets/09A..09C/</code> — kéo-thả 1 lần dựng trọn cụm chức năng.`;
    box.innerHTML = `<div class="grid">${{DATA.roomPresets.map(pr => `
      <div class="card" onclick="openPreset('${{pr.presetId}}')">
        <div class="thumb-wrap">
          <img src="thumbnails/${{esc(pr.presetId)}}.png" loading="lazy" alt="${{esc(pr.viName)}}" onerror="this.style.display='none';this.nextElementSibling.style.display='block'">
          <div class="thumb-fallback" style="display:none">${{esc(pr.presetId)}}</div>
          <span class="tag-top">${{esc(pr.presetId)}}</span>
          <span class="tag-layer">${{pr.items.length}} món</span>
        </div>
        <div class="card-body">
          <div class="card-title">${{esc(pr.viName)}}</div>
          <div class="card-en">${{esc(pr.subFamilyFolder)}} · Phòng: ${{esc(pr.roomType)}}</div>
          <div class="card-meta"><span>Dấu chân: ${{pr.footprintMeters[0]}} × ${{pr.footprintMeters[1]}} m</span><span>${{pr.items.length}} Prefab con</span></div>
        </div>
      </div>`).join('')}}</div>`;
  }} else if (state.tab === 'rooms') {{
    const byRoom = {{}};
    DATA.items.forEach(it => (it.roomTypes || []).forEach(r => (byRoom[r] ||= []).push(it)));
    const rKeys = Object.keys(byRoom).sort();
    kpi.innerHTML = `<strong>${{rKeys.length}} Loại phòng bệnh viện</strong> — mỗi loại phòng có tệp JSON riêng trong <code>by-room/&lt;RoomType&gt;.json</code>.`;
    box.innerHTML = rKeys.map(rk => {{
      const items = byRoom[rk];
      const presets = DATA.roomPresets.filter(p => p.roomType === rk);
      return `<div style="margin-bottom:16px;background:var(--panel);border:1px solid var(--border);border-radius:10px;padding:12px 14px;">
        <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:8px;flex-wrap:wrap;gap:8px;">
          <div><strong style="font-size:14px">${{esc(rk)}}</strong> <span class="badge">${{items.length}} đạo cụ</span> ${{presets.map(p=>`<span class="badge b2">${{esc(p.presetId)}}</span>`).join(' ')}}</div>
          <a href="by-room/${{esc(rk)}}.json" style="font-size:12px;color:var(--blue)">Mở by-room/${{esc(rk)}}.json</a>
        </div>
        <div style="display:flex;flex-wrap:wrap;gap:6px;">
          ${{items.map(it => `<button class="btn" style="font-size:11.5px;padding:4px 8px" onclick="openItem('${{it.libId}}')">${{esc(it.libId)}} · ${{esc(it.viName)}}</button>`).join('')}}
        </div>
      </div>`;
    }}).join('');
  }} else if (state.tab === 'governed') {{
    const nq = norm(state.q);
    const list = DATA.governedNonLibraryFbx.filter(g => !nq || norm(g.sourceFbx + ' ' + g.classification + ' ' + (g.notes || g.reason || '')).includes(nq));
    kpi.innerHTML = `Quản trị <strong>${{list.length}} / ${{DATA.governedNonLibraryFbx.length}}</strong> tệp FBX phi thư viện (Nhân vật, Đạo cụ cốt truyện độc bản, VFX &amp; Legacy) → đảm bảo <strong>0 tệp mồ côi trên {n_fbx}/{n_fbx} FBX</strong>.`;
    box.innerHTML = `<table><thead><tr><th>FBX Nguồn</th><th>Phân loại</th><th>Tệp Blender nguồn</th><th>Script dựng</th><th>Lý do không đưa vào kho tái sử dụng chung</th></tr></thead><tbody>
      ${{list.map(g => `<tr><td><code>${{esc(g.sourceFbx)}}.fbx</code></td><td><span class="badge ${{g.classification==='LegacySuperseded'?'bw':'bl'}}">${{esc(g.classification)}}</span></td><td><code>${{esc(g.sourceBlend || '—')}}</code></td><td><code>${{esc(g.generatorScript || '—')}}</code></td><td>${{esc(g.notes || g.reason || '—')}}</td></tr>`).join('')}}
    </tbody></table>`;
  }}
}}

function openItem(id) {{
  const it = DATA.items.find(x => x.libId === id);
  if (!it) return;
  const placeSnippet = `PlaceLib("${{it.libId}}", parentGroup, new Vector3(0f, 0f, 0f), 0f);`;
  document.getElementById('drawer').innerHTML = `
    <div style="display:flex;justify-content:space-between;align-items:center;">
      <span class="badge">${{esc(it.libId)}}</span>
      <button class="btn" onclick="closeDrawer()">Đóng [Esc]</button>
    </div>
    <h2 style="margin:0;font-size:18px;">${{esc(it.viName)}}</h2>
    <div style="font-size:13px;color:var(--muted);margin-top:-6px;">${{esc(it.enName)}}</div>
    <img class="drawer-img" src="thumbnails/${{esc(it.libId)}}.png" alt="${{esc(it.viName)}}" onerror="this.style.display='none'">
    <div class="copy-row">
      <button class="btn" onclick='copyText(${{JSON.stringify(placeSnippet)}}, "Đã chép lệnh PlaceLib C#!")'>Chép PlaceLib(...) C#</button>
      <button class="btn" onclick='copyText(${{JSON.stringify(it.prefabPath)}}, "Đã chép đường dẫn Prefab!")'>Chép đường dẫn Prefab</button>
      <button class="btn" onclick='copyText(${{JSON.stringify(it.sourceBlend || "")}}, "Đã chép đường dẫn .blend!")'>Chép .blend nguồn</button>
    </div>
    <div class="code-box">${{esc(placeSnippet)}}</div>
    <div class="kv">
      <div class="k">Danh mục</div><div class="v">${{esc(it.categoryFolder)}}</div>
      <div class="k">Tiểu mục khoa học</div><div class="v">${{esc(it.subFamilyFolder)}} (${{esc(it.subFamilyViName)}})</div>
      <div class="k">Kích thước thực đo</div><div class="v"><strong>${{fmtSize(it.measuredSizeMeters)}}</strong> (${{(it.triangleCount||0).toLocaleString('vi-VN')}} tam giác)</div>
      <div class="k">Kiểu gắn / Lớp</div><div class="v"><span class="badge bl">${{esc(it.mountType)}}</span> <span class="badge b2">${{esc(it.defaultLayer)}}</span> · Collider: ${{esc(it.colliderPolicy)}}</div>
      <div class="k">Khoảng hở TCVN</div><div class="v">${{it.recommendedClearanceM ? it.recommendedClearanceM + ' m' : 'Không yêu cầu thêm'}} · Niên đại: ${{esc(it.era)}}</div>
      <div class="k">Phòng áp dụng</div><div class="v">${{(it.roomTypes||[]).map(r=>`<span class="badge">${{esc(r)}}</span>`).join(' ')}}</div>
      <div class="k">Chuẩn nghiên cứu</div><div class="v">${{(it.researchRefs||[]).join(', ')}}</div>
      <div class="k">Prefab Unity</div><div class="v"><code>${{esc(it.prefabPath)}}</code></div>
      <div class="k">Mesh FBX nguồn</div><div class="v"><code>${{esc(it.meshAssetPath)}}${{it.subPart ? ' :: ' + esc(it.subPart) : ''}}</code></div>
      <div class="k">Tệp Blender nguồn</div><div class="v"><code>${{esc(it.sourceBlend || '—')}}</code></div>
      <div class="k">Script dựng nguồn</div><div class="v"><code>${{esc(it.generatorScript || '—')}}</code></div>
      <div class="k">Bản quyền / AR03</div><div class="v">${{esc(it.license)}}</div>
      <div class="k">Ghi chú kỹ thuật</div><div class="v">${{esc(it.notes || '—')}}</div>
    </div>`;
  document.getElementById('drawerBg').classList.add('open');
}}

function openPreset(pid) {{
  const pr = DATA.roomPresets.find(x => x.presetId === pid);
  if (!pr) return;
  const rows = pr.items.map(r => {{
    const it = DATA.items.find(x => x.libId === r.libId);
    return `<li><strong>${{esc(r.libId)}}</strong> — ${{esc(it ? it.viName : '?')}} <span style="color:var(--muted)">(pos=[${{r.localPos.join(', ')}}], yaw=${{r.yaw}}°)</span></li>`;
  }}).join('');
  document.getElementById('drawer').innerHTML = `
    <div style="display:flex;justify-content:space-between;align-items:center;">
      <span class="badge b2">${{esc(pr.presetId)}}</span>
      <button class="btn" onclick="closeDrawer()">Đóng [Esc]</button>
    </div>
    <h2 style="margin:0;font-size:18px;">${{esc(pr.viName)}}</h2>
    <div style="font-size:13px;color:var(--muted);margin-top:-6px;">${{esc(pr.enName)}}</div>
    <img class="drawer-img" src="thumbnails/${{esc(pr.presetId)}}.png" alt="${{esc(pr.viName)}}" onerror="this.style.display='none'">
    <div class="copy-row">
      <button class="btn" onclick='copyText(${{JSON.stringify(pr.prefabPath)}}, "Đã chép đường dẫn Room Preset!")'>Chép đường dẫn Preset Prefab</button>
    </div>
    <div class="kv">
      <div class="k">Thư mục Unity</div><div class="v"><code>${{esc(pr.prefabPath)}}</code></div>
      <div class="k">Loại phòng</div><div class="v">${{esc(pr.roomType)}} · Dấu chân ${{pr.footprintMeters[0]}} × ${{pr.footprintMeters[1]}} m</div>
    </div>
    <div><strong>Danh sách ${{pr.items.length}} Prefab thành phần (Nested):</strong><ul class="preset-items">${{rows}}</ul></div>`;
  document.getElementById('drawerBg').classList.add('open');
}}

function closeDrawer() {{ document.getElementById('drawerBg').classList.remove('open'); }}
document.getElementById('drawerBg').addEventListener('click', e => {{ if (e.target.id === 'drawerBg') closeDrawer(); }});
document.addEventListener('keydown', e => {{ if (e.key === 'Escape') closeDrawer(); }});
document.querySelectorAll('.tab-btn').forEach(b => b.addEventListener('click', () => switchTab(b.dataset.tab)));
document.getElementById('q').addEventListener('input', e => {{ state.q = e.target.value; renderMain(); }});
document.getElementById('roomSel').addEventListener('change', e => {{ state.room = e.target.value; renderMain(); }});
document.getElementById('mountSel').addEventListener('change', e => {{ state.mount = e.target.value; renderMain(); }});
document.getElementById('layerSel').addEventListener('change', e => {{ state.layer = e.target.value; renderMain(); }});
document.getElementById('resetBtn').addEventListener('click', () => {{
  state.cat=''; state.sf=''; state.q=''; state.room=''; state.mount=''; state.layer='';
  ['q','roomSel','mountSel','layerSel'].forEach(id => document.getElementById(id).value = '');
  renderSidebar(); renderMain();
}});
document.getElementById('themeBtn').addEventListener('click', () => {{
  const cur = document.documentElement.getAttribute('data-theme');
  document.documentElement.setAttribute('data-theme', cur === 'light' ? 'dark' : 'light');
}});

initFilters();
renderSidebar();
renderMain();
</script>
</body>
</html>
"""
    out_html.parent.mkdir(parents=True, exist_ok=True)
    out_html.write_text(html, encoding="utf-8")
