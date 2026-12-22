# Sổ Tay Cổng Con Người, Playtest, Thẩm Định Chuyên Gia & Errata (TASK010 · TASK026–028)

Hồ sơ vận hành hợp nhất toàn bộ các **cổng nghiệm thu con người đang mở**, **Errata đã chủ dự án phê duyệt** và **Bảng truy vết lưu trữ Git (`345034c`)** vào một tài liệu điều hành duy nhất (hợp nhất từ `playtest-kit-task010.md`, `specialist-review-dossiers.md`, `human-review-checklist.md`, `design-lock-errata.md` và `operations/README.md`).

> [!IMPORTANT]
> Không viết lại canon, bảng thoại hay walkthrough tại đây. Nguồn chân lý nằm tại **Tầng 1 (`docs/Core/01…07`)**; kho tra cứu nhanh nằm tại [PROJECT-HANDBOOK.md](../reference/PROJECT-HANDBOOK.md) & [portal.html](../reference/portal.html). Nghiên cứu `R42–R50` & quy trình âm thanh nằm tại [production-research-and-audio-pipeline.md](production-research-and-audio-pipeline.md).

## Tổng quan Các Cổng Đang Mở

| Hạng mục | Backlog ID | Trạng thái | Vị trí trong tài liệu này |
| --- | --- | --- | --- |
| Playtest người chơi mù (≥ 6 người mới) | `TASK010` | **MỞ (`0/6`)** | Phần 1 · Bộ Công cụ Playtest Mù (`TASK010`) |
| Thẩm định 3 chuyên gia độc lập (Kiến trúc/Y tế, PCCC lịch sử, Provenance) | `TASK026`, `TASK027`, `TASK028` | **MỞ (`0/3`)** | Phần 2 · Hồ sơ Thẩm định Chuyên gia |
| Thẩm định Đạo diễn Mỹ thuật AAA & Rubric 14 phòng (`VT-01`–`VT-05`, `DEC-WORLD-20`) | `TASK030-Y-AD` *(gắn `TASK026`)* | **MỞ (`0/1`)** | Phần 3B · Phiếu Chấm Điểm Đạo diễn Mỹ thuật AAA |
| Phiếu kiểm duyệt trực tiếp cụm hiện vật CH01 trên build Windows | `TASK026–028` (CH01) | **MỞ (`0/3`)** | Phần 3 · Phiếu Kiểm duyệt Trực tiếp CH01 |
| Errata đã chủ dự án duyệt (`EVT026` mốc `~03:25 → 04:15`, `E03/C02`) | `TASK027`, `CH03` | **ĐÃ DUYỆT** | Phần 4 · Errata Áp dụng |
| Bảng truy vết đường dẫn lịch sử cũ (`docs/m2/`, `docs/m3/`, `docs/archive/`) | Tham chiếu Core 07 | **LƯU TRỮ GIT** | Phần 5 · Bảng Truy vết Lưu trữ Git (`345034c`) |

---

## Phần 1 · Bộ Công cụ Playtest Mù (`TASK010` — 0/6)

### Ca Trực Cuối Cùng — Human Playtest Kit (`TASK010`)

- **Milestone / Gate:** M2 Vertical Slice (`TASK010`)
- **Status:** **Human Review Pending — OPEN (0/6 human sessions completed)**
- **Canonical Design Standard:** `Core v3.6.2 (Documentation Consolidation)` (`DEC-VO-01`, `DEC-V36-CH01-01`, `DEC-V361-CH01-01`). **Lưu ý:** candidate `c459aba` bên dưới được đóng gói từ `Core v3.3.1 Final Clean` (trước `DEC-VO-01` & `DEC-V36-CH01-01`); theo `07/Backlog` `TASK010`, cần bridge runtime CH01 v3.6 trước khi nghiệm thu playtest chính thức trên chuẩn mới.
- **Approved Technical Candidate for Sessions (pre-v3.6 baseline):** `m2-final-cand-c459aba` (`revision=c459aba86192591b4adf5d267438e5fb4b77f704`, `development=False`, Unity `6000.3.28f1`, built against `Core v3.3.1 Final Clean`)
  - `exe_sha256`: `fbd073ca59c4918edbc6704f5393cf59021173af11714c00db4212c50117492b`
  - `assembly_sha256`: `373d7c91bfcc071a04969b664f6a2fd03c553ee66e39fb65f6fcb8b58b149cbc`
  - **Release Package (local build output `.gitignore`):** `output/m2-final/m2-final-release-c459aba/CaTrucCuoiCung-M2-FINAL-c459aba-Windows-x64.zip` + `output/m2-final/m2-final-release-c459aba/SHA256SUMS.txt` *(dựng mới nhất Campus V2.0 bằng `./tools/build_m2.ps1`)*
  - **Moderator Launcher (6 isolated sessions `PT-01`..`PT-06`):** `output/m2-final/m2-final-release-c459aba/start-task010-session.ps1`
    ```powershell
    & '.\start-task010-session.ps1' -ParticipantId PT-01
    ```
    *(Verifies binary SHA-256 against `build-identity.txt`, isolates `-ctcc-save` and `-ctcc-playtest-log` per participant, and launches `1920x1080` Medium D3D12 cleanly.)*
- **Target Sample:** ≥ 6 new players unfamiliar with the codebase or Core Design System
- **Scope:** use a named M2 candidate covering shortened CH01, PZ01/PZ02 to verified C01, and the scripted cameo. The full CH01 walkthrough has its own timing target.
- **Pass thresholds (Core 01 and Core 07/TASK010):**
  1. Score three outcomes independently. At least **5/6** verify C01 within **8 minutes of starting PZ01** without moderator guidance. At least **5/6** explain how an incorrect F101 affirmation changes the room. At least **5/6** distinguish the patient guide from the threat using their behavior. Record in-game hints separately.
  2. **Epistemic Fairness:** Leaving F101 **`Unverified` is NEVER scored as failure** — it is a canonical, responsible decision when a player withholds certification without sufficient grounds. For players who attempt `Refuted`, observe whether they distinguish Bed-4 relevant evidence (`OBS101A`, `OBS101B`) from the Bed-3 routine medication log (`OBS101D`) and avoid overclaiming patient presence or deliberate falsification.
  3. **0 critical softlocks** across all sessions (including recovery after rejected F101 refutation arguments, optional `STAFF` exploration loop, and interactive drawers/doors).
  4. **Average completion time** falls within **20–30 minutes** (for shortened CH01 through C01 and scripted cameo).
  5. Accessibility & comfort: zero unmitigated motion-sickness dropouts; directional captions, Large-Print document view, single-press click/toggle alternatives (vs optional hold-and-drag), and Reduced Motion / Story Mode verified when used.

> [!IMPORTANT]
> Per project truthfulness rules, **no synthetic, AI-simulated, or fabricated playtest sessions are recorded here.** Record the build revision, start/end markers, and exact slice before the first session.

---

#### 1. Pre-Session Protocol & Content Note

1. **Hardware Setup:** Reference target or equivalent Windows 11 PC at `1920x1080`, `Medium` preset, headphones or stereo speakers enabled, mouse + keyboard.
   - **Optional Blind-Playtest Telemetry Flag (Upgrade #4):** Launch the executable with `-ctcc-playtest-log "<session-dir>\PT-01-telemetry.json"` so that upon completing CH01 (`CH01-T10`), the build automatically writes a non-intrusive JSON summary (`durationSeconds`, `firstF101Decision`, `currentF101Decision`, `f101Revisions`, `f101FailedAttempts`, `visitedStaffAlcove`, `observedCount`, `corroborated0317`, `rakingIndentRevealed`, `dreadEventsCount`, accessibility toggles) to measure blind `Refuted` solve rate and optional discovery rates objectively.
2. **Content Notice (Read aloud / shown on Main Menu):**
   - Fictional Vietnamese hospital setting (*Bệnh viện An Sinh*, 1987–2012).
   - Themes include grief, memory of a past hospital fire, and psychological tension (no extreme gore, no lethal CH01 chase).
   - Inform participant they may enable **Giảm chuyển động (Reduced Motion)**, **Chế độ Cốt truyện (Story Mode)**, **Chú thích âm thanh (Directional Captions)**, or **Tăng cỡ chữ (130%)** at any time, or pause/stop without penalty.
3. **Neutral Briefing (Zero Spoilers):**
   - *"Bạn sẽ chơi bản Vertical Slice dài khoảng 20–30 phút của game kinh dị điều tra Ca Trực Cuối Cùng. Hãy chơi theo cách tự nhiên nhất. Nếu bí hoặc cảm thấy khó hiểu ở đâu, hãy nói thành tiếng suy nghĩ của bạn; điều phối viên sẽ quan sát. Bạn có thể dùng gợi ý trong game."*
   - **Never explain R vs B, Lan, F101 routes, or Bed 4 beforehand.**

---

#### 2. Live Observation Rubric (Moderator Checklist)

| Beat | Space | Key Signals to Observe | Pass / Friction Notes |
| --- | --- | --- | --- |
| **CH01-B01/B02** | `LOC01` Exterior | Does the player find the envelope by the motorbike, read Bảy's letter and SMS, unlock the gate and spot Lan's silhouette through the reception glass? | |
| **CH01-B03** | `LOC02` Reception | Does the player find the physical duty book and understand the in-place change to B? Note their reaction to Lan, whether they speak with her, and how easily they take the clipboard. | |
| **CH01-B04/B05** | `STAFF`, `HALL`, `LOC03` Room 101 (B) | Record which route the player takes first, whether they manipulate doors, drawers or the curtain, and which details they check. Observe paper flipping, marking and reading in 3D or large print. The optional impression reads `03g17 · CHƯA CHỐT SỔ`. Note use of the notebook to compare, write or remove a link, the initial F101 decision, and recognition of its consequence. | |
| **CH01-B06/B07/B08** | `LOC02` & `LOC01` | Does the player return the form at the duty book, notice the PA cut and Lan's absence, then find their way back from the gate seam to the CH02 handoff? | |
| **CH02-B01–B04** | `LOC03` Room 101 & Store (R) | Start the C01 clock on entry to the PZ01 investigation. Does player hear slipper cue + glimpse Bé An? Do they connect `LIST` (3 beds) vs `SOCKETS` (4 outlets) vs `WHEELS` → roll steel cabinet (`PZ01`/`E12`) → discover Dismantled Bed 4 & `E11`? | |
| **CH02-B05** | `LOC03` Wall clipboard | Does the player use the clipboard, assemble the three drawing pieces, verify `C01` (`An · 101/4 → C01`) and notice that they can revise `F101`? | |
| **CH02-B06/B07** | `LOC03` → `LOC04` ER | Reaction to Gatekeeper (`CHAR005`) 2s `SFX-KEY` warning + voice `CH02-D05`; did they escape via Door A (main) or Door B (staff corridor) without panic-softlock? Reaction to ER bay & slice ending. | |

---

#### 3. Post-Session Comprehension Interview (Scoring the 5/6 Gate)

Ask these 5 open-ended questions immediately after the participant finishes (before any debrief):

1. **Q1 (Contradiction Mechanic — Core Pass Criterion):** *"Theo bạn, sự khác nhau giữa không gian sáng đèn (lớp B năm 2005) và hiện trường hoang phế (lớp R năm 2012) có ý nghĩa gì? Lớp B có phải là sự thật lịch sử không?"*
   - **Pass criterion:** Player articulates that B reflects the *reported / paperwork version* (2005 facade) whereas physical proof lies in R (2012), and that the report hid/omitted Bed 4.
2. **Q2 (F101 Agency & Revision):** *"Khi ký phiếu F101, bạn có cảm thấy mình bị ép chọn một đáp án duy nhất không? Bạn có biết mình có thể để ngỏ hoặc sửa phiếu sau không?"*
   - Ask what would change in Room 101 after certifying zero and why. Score the explanation independently of the participant’s chosen route.
3. **Q3 (Patient and Threat):** *“Nhân vật nào dẫn đường, nhân vật nào đe dọa anh? Hành động nào khiến anh nhận ra?”* Score this outcome separately.
4. **Q4 (Emotional & Horror Tone):** *"Khoảnh khắc nào khiến bạn thấy ấn tượng hoặc bất an nhất (gặp Lan, hành lang tối, kho giường 4, hay Kẻ Giữ Cửa)? Có đoạn nào gây khó chịu thị giác hoặc quá tối không?"*
5. **Q5 (Navigation & Clarity):** *"Có lúc nào bạn không biết phải đi đâu, hoặc bỏ sót manh mối vì quá tối hay khó nhìn không? Gợi ý nhẹ (nếu xuất hiện) có hữu ích không?"*
6. **Q6 (Canon & Spoiler Check — `V22-Q03`):** *"Sau khi chơi xong, bạn nghĩ điều gì đã xảy ra với Lan và với bệnh viện?"* *(Confirm player did NOT see any premature CH04 reveal / spoiler.)*
7. **Q7 (Visual Readability & Flashlight Comfort — `DEC-WORLD-20` P2-9):** *"Khi dùng đèn pin soi hành lang, giường bệnh hay bảng giấy tờ ở khoảng cách gần, ánh sáng có bị lóa trắng hoặc khó đọc chi tiết vật chứng không?"*
8. **Q8 (Hospital Realism & Environmental Storytelling — `DEC-WORLD-20` P2-9):** *"Cảnh sân ngoài trời (cây cối, dây leo, mặt tiền) và nội thất các phòng (`LOC02`, `P.101`, `P.102`, `STAFF`, `LOC04`) có tạo cảm giác bệnh viện Việt Nam thật và có chi tiết khiến bạn tự tò mò dừng lại quan sát không?"*

---

#### 4. Session Tally Sheet (Unfilled — Awaiting Human Runs)

| Session ID | Date | Playtime (min) | Optional `STAFF` Loop? | First F101 Route (Note: `Unverified` = Valid) | Refutation Attempts / Reasoning Quality | Hints Triggered | Revised F101? | Escape Door (A/B) | Perceived Tension (1–5) | Understood Contradiction (Y/N) | Softlocks | Comfort / Accessibility Issues |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| PT-01 | *Pending* | — | — | — | — | — | — | — | — | — | — | — |
| PT-02 | *Pending* | — | — | — | — | — | — | — | — | — | — | — |
| PT-03 | *Pending* | — | — | — | — | — | — | — | — | — | — | — |
| PT-04 | *Pending* | — | — | — | — | — | — | — | — | — | — | — |
| PT-05 | *Pending* | — | — | — | — | — | — | — | — | — | — | — |
| PT-06 | *Pending* | — | — | — | — | — | — | — | — | — | — | — |

##### Core 01 outcome scores

| Session | PZ01 start | C01 verified | Elapsed | Moderator help? | C01 within 8 min unaided? | Explains F101 consequence? | Distinguishes guide from threat? |
| --- | --- | --- | --- | --- | --- | --- | --- |
| PT-01 | — | — | — | — | — | — | — |
| PT-02 | — | — | — | — | — | — | — |
| PT-03 | — | — | — | — | — | — | — |
| PT-04 | — | — | — | — | — | — | — |
| PT-05 | — | — | — | — | — | — | — |
| PT-06 | — | — | — | — | — | — | — |
| Total of 6 | | | | | … / 6 | … / 6 | … / 6 |

Count in-game hints in the session tally. Moderator help before C01 verification disqualifies that session from the unaided C01 threshold. The CH01 telemetry file ends at T10, so use the observation sheet to time C01 and the cameo.

**Current Tally:** `0 / 6` human sessions completed. **Gate `TASK010` remains OPEN.**

---

## Phần 2 · Hồ sơ Thẩm định Chuyên gia (`TASK026`, `TASK027`, `TASK028` — 0/3)

### Ca Trực Cuối Cùng — M2 Specialist Review Dossiers (`TASK026`, `TASK027`, `TASK028`)

- **Status:** **OPEN — AWAITING HUMAN SPECIALIST SIGN-OFF**
- **Canonical Design Standard:** **Core v3.6.2 (Documentation Consolidation)** (`DEC-NPR01-01–05`, `DEC-VO-01`, `DEC-V34-01–03`, `DEC-V35-01`, `DEC-V36-CH01-01`, `DEC-V361-CH01-01`).
- **Scope:** Review covers the M2 vertical slice (`LOC01–04`, candidate `c459aba`), full campus architectural layout (`Campus-v1`), Wing C basement section & neutral emergency-response sequence (`TASK027`), and medical provenance / Option A vs Option B custody review (`TASK028`).
- **Evidence Package Linked for Reviewers:**
  - Current Campus V2.0 architectural spec & 2D drawings: [an-sinh-campus-v2-acceptance-report.md](../campus/an-sinh-campus-v2-acceptance-report.md) *(gồm cả Đặc tả Kiến trúc & Nghiệm thu Campus V2.0)* *(historical M2-FINAL `c459aba` & Campus-v1 reports archived in Git `345034c`: `docs/m2/m2-final-candidate-report.md`, `docs/campus/an-sinh-full-campus-expansion-report.md`)*.
  - Historical research & art direction register (`R42–R50`): [production-research-and-audio-pipeline.md](production-research-and-audio-pipeline.md), CH01 human review checklist *(Phần 3 bên dưới)*, and `R01–R41`: [docs/prototype/research.md](../prototype/research.md) *(historical M2-A log in Git `345034c`: `docs/m2/acceptance.md`)*.

> [!IMPORTANT]
> Per `AGENTS.md` and M2 Definition of Done, **AI self-review does NOT substitute for human domain specialists.** Each dossier below packages exact architectural metrics, historical assumptions (`V/I/F/U`), and visual assets so external reviewers can inspect and sign off directly.

---

#### 1. `TASK026` — Vietnamese Hospital Architecture, Medical Equipment & Attire Review

- **Target Specialist:** Vietnamese healthcare architect / retired hospital nurse or clinician familiar with 1987–2012 provincial/district general hospitals (*bệnh viện đa khoa tuyến tỉnh/huyện*).
- **Items for Verification:**
  1. **Exterior & Reception (`LOC01`–`LOC02`):**
     - 3-story 1987 reinforced-concrete facade with horizontal *ô văng* sun-shading louvers, *gạch bông gió* breeze-block stairwell tower, rooftop concrete water tank, brick gatehouse (*nhà bảo vệ*), terrazzo courtyard benches, glazed timber-and-steel reception partition (*quầy tiếp đón có ô kính giao dịch*), and 2005 wall calendar.
     - *Open Uncertainty (`U-01`):* Confirm proportion & typography of fictional *Bệnh viện Đa khoa An Sinh · Thành lập 1987* gate plaque and *Tiếp đón · Trực đêm* sign match 1990s–2005 provincial hospital style without resembling any specific real hospital (`AR03`).
  2. **Ward 101 & Store Room (`LOC03`):**
     - `3.60 m` floor-to-ceiling height, `1.15 m` teal-green oil-painted dado wainscot with limewash upper walls, terrazzo cove skirting, 3 rolled-steel casement windows with concrete rain hoods & vertical security grilles, surface-mounted conduit & double rocker outlets numbered `1–4`, stainless IV stands, vacuum thermos flask + blue-rimmed enamel mug, rolled sedge mats (*chiếu cói*), yellow honeycomb slippers (*dép tổ ong*), glass-and-louver steel medical cabinet, and dismantled 4th bed frame in adjacent linen/bed store.
  3. **Emergency Department (`LOC04`):**
     - `1.40 m` double swing doors with frosted top panes & stainless push bars, illuminated red *CẤP CỨU* light boxes, hydraulic transport stretcher, vital-signs ECG monitor cart, green medical oxygen cylinder cart (`O₂`), stainless instrument trolley, wall gas manifold (`O₂ / VAC / AIR`).
     - *Open Uncertainty (`U-02`):* Confirm 2005-era vital-signs monitor & wall gas manifold colorway/placing fits a provincial Vietnamese hospital ER (2005 vs 2012 state).
  4. **Nurse Attire (`CHAR002` Trần Ngọc Lan):**
     - Knee-length off-white poplin *áo blouse* with standing collar & muted teal piping trim per MoH *Quy chế bệnh viện* `1895/1997/QĐ-BYT`, dark trousers, flat closed shoes, neatly pinned low bun, scratched staff ID badge.
     - *Open Uncertainty (`U-03`):* Confirm lapel/standing collar & badge placement match ~2005 Vietnamese nursing convention cleanly.
- **Reviewer Sign-Off:** `PENDING HUMAN REVIEW` | Name/Credentials: `________________` | Date: `________` | Verdict: `[ ] Pass  [ ] Pass w/ Fixes  [ ] Revise`

---

#### 2. `TASK027` — Historical Fire Safety Review

**Status:** Pending human review. Ask a PCCC specialist familiar with Vietnamese hospital incidents and practice around 2005 to review the fictional 18 November 2005 incident. Core 07 `Backlog!89` requires review of all three items before art lock. `TASK022` supplies the draft section.

| Review item | Material to review | Question for the specialist |
| --- | --- | --- |
| Wing C section | Core 03 §§3.3, 3.5, 8 and Figure 3, plus the [campus sections](../campus/campus-sections.png). B1 is at −3.40 m and the rear yard at −1.90 m. Mark `LOC04 → S2 → LOC09 → LOC11 → LOC12`, the service branch to `LOC10`, the glazed main door and the former east exit walled up in 2004. Mark the independent Wing B S1 route to the yard in the 2005 reconstruction and the blocked direct courtyard door in R 2012. | Are the levels, barriers, sightlines and separate routes consistent with the proposed section? Record the drawing revision and any unverified dimensions or sightlines. |
| Smoke behavior | Core 02 `EVT006–009` and `EVT026`, E09, Core 07 `Evidence Specs/E05b` and `DEC-V32-03`. Mark the technical area `LOC09`, Wing C interface, and the in-story observations at 02:58, 03:09 and ~03:25. Keep the 2012 traces and the 2005 observations identified by date and source. | Is the qualitative timing and change in visibility plausible given the section? Record assumptions about airflow, openings and visibility, and where the evidence leaves the behavior uncertain. |
| Emergency response | Core 02 `EVT007–010` and `EVT026`, Core 04 CH05 B02–B05 and CH07 B03, E02 and E09 (`DEC-NPR01-02`/`DEC-NPR01-05` neutral siren wording). Review the 03:05 instruction to keep Wing C locked, the 03:09–03:12 exchange at the main door, Wing B evacuation of six people via S1, and the sequence at the glazed door. Around 03:25 Minh pulls his hand back from the keys, leaves the Wing C door and returns to the yard amid fire sirens. After a time transition, he hands in the keys at the command post at 04:15, as recorded in E02. Use CH07-D15 and the **approved EVT026 erratum** *(Phần 4 · Errata Đã Duyệt bên dưới)*. | Are the evacuation, on-site coordination and handover plausible for the period? When might the fire crews have physically entered the yard, and with what confidence? Record the basis and limits of that assessment. The entry time is open. |

Record the source and revision, specialist name and credentials, dated findings and limitations for each row, requested changes, and their disposition or retest before art lock. Link any corresponding build evidence by revision and QA ID, such as `V31-Q08` and `V33-Q05`; these checks cover route behavior and leave the specialist verdict pending. Use the Core 07 Decisions process for any proposed change to locked design.

| Section | Verdict | Sources, limitations and corrective action |
| --- | --- | --- |
| Wing C section | Pending | |
| Smoke behavior | Pending | |
| Emergency response | Pending | |

**Reviewer sign-off:** Name and credentials __________________ · Date __________ · Final verdict __________

---

#### 3. `TASK028` — Medical Provenance, Paperwork Realism & Ethical Representation Review

- **Target Specialist:** Medical records / clinical ethics advisor & Vietnamese narrative/legal reviewer.
- **Items for Verification:**
  1. **Fictionality & Non-Defamation (`AR03`):**
     - *Bệnh viện Đa khoa An Sinh*, address, staff IDs, forms (`F101`, `Phiếu chuyển 101/4`, `Bản kê phòng bệnh`, `Thẻ bàn giao giường 4`), and demolition notice are 100% original fictional creations; zero real hospital logos, photographs, or patient names appear anywhere in the build or art source.
  2. **Clinical Paperwork Plausibility:**
     - `F101` handover form (*Sổ bàn giao · 18/11/2005*), `OBS101B` bed card (*Giường 4 · CHƯA BÀN GIAO*), `LIST` 3-bed inventory vs 4-bed physical room, and `TRANSFER` internal note (*17/11/2005 · An · Giường 4 phòng 101, khám sốt tạm → Trở lại C01*) reflect plausible administrative discrepancy without fabricating real MoH legal serial numbers.
  3. **Dignity of Patients & Trauma-Informed Horror (`Core 01 / Core 02`):**
     - Pediatric patient **C01 Bé An** is depicted with tenderness and restraint (translucent soft memory apparition asking *"Chú có thấy cửa nhà con không?"*, yellow honeycomb slippers, child's crayon drawing) — zero grotesque horror imagery, zero exploitation of child suffering.
     - **Trần Ngọc Lan (`CHAR002`)** retains full humanity and warmth — no demonic transformation or jumpscare vanish; she is simply absent after the 2005 facade collapses.
     - Player retains full agency (3 F101 routes including *Chưa đủ thông tin* + revision ability), upfront content warning on Main Menu, Reduced Motion, Directional Captions, and Story Mode safety toggle.
  4. **Chain-of-Custody & 3-Tier Information Separation (`DEC-NPR01-02`, `DEC-V34-01`, `CAN02`/`CAN08`):**
     - **Locked Canonical Standard (Option A + `DEC-V34-01`):** `E01-A/B` archived in `LOC08` (Director's office side-lock — hidden by Vĩnh as reverse insurance per `DEC-V34-01`), `E04`/`E07`/`PROP-XK12` linked to `LOC10` (morgue records/dry cabinet), and Bảy's external duplicate submission kept strictly separate (2005–06 copies + `E10b` only, excluding `E01-B` and `PROP-XK12` per `DEC-V34-01`).
     - **Review Question — Option B Evaluation (Advisory only, does NOT open a parallel canon):** Assess whether Option A's custody split across `LOC08` / `LOC10` / Bảy's external copy is clinically and administratively plausible for a 2005–2012 provincial hospital audit, or whether any alternative custody arrangement (Option B) should be logged via `07/Decisions` before Art Lock.
     - *Open Uncertainty (`U-05`):* Confirm Vietnamese phrasing of `F101`, `TRANSFER`, `E04`/`PROP-XK12` separation (13 recovered bodies vs living transfer `C12` kept anonymous), and content warning meets ethical and clinical-tone standards for public release.
- **Reviewer Sign-Off:** `PENDING HUMAN REVIEW` | Name/Credentials: `________________` | Date: `________` | Verdict: `[ ] Pass  [ ] Pass w/ Fixes  [ ] Revise`

---

## Phần 3 · Phiếu Kiểm duyệt Trực tiếp Cụm Hiện vật CH01

### Phiếu Kiểm duyệt Chuyên gia & Cổng Con người (`TASK026`–`TASK028`)

- **Phạm vi:** Chương 01 (`CH01 — Người trở về`, sau 8 hạng mục nâng cấp chất lượng) & Vertical Slice M2 (`LOC01–LOC04`)
- **Trạng thái tổng thể:** **MỞ (0/3 cổng chuyên gia đã ký duyệt bởi con người)**
- **Nguyên tắc trung thực (`AGENTS.md` / `ctcc-qa`):** Tuyệt đối không giả lập hay tự ký thay chuyên gia. Tài liệu này chuẩn hóa đúng các hạng mục cần duyệt thực tế trên bản build Windows x64 (`CaTrucCuoiCung.exe`) và bộ ảnh/tài liệu đi kèm.

---

#### 1. `TASK026` — Kiến trúc Bệnh viện, Không gian & Tính chân thực Thị giác (1987–2005–2012)

| Hạng mục cần thẩm định | Hiện vật kiểm tra trên build | Trạng thái | Ghi chú chuyên gia |
| --- | --- | --- | --- |
| Tỷ lệ hành lang, cửa Phòng 101 thông cáng `0,72 m`, biển chỉ dẫn men sứ, quầy lễ tân kính khung gỗ | Scene `LOC01–LOC04`, `corridor-long-B.png`, `room101-B.png` | **MỞ** | |
| Pass Weathering & Decal hữu cơ lớp R/B: vệt ố vàng quanh máng đèn tuýp T8, vết kéo cáng trên nền gạch bông, thấm nước mưa chân tường terrazzo | `corridor-long-B.png`, `corridor-long-R.png`, `room101-B.png`, `room101-R.png` | **MỞ** | |
| Ánh sáng thể tích dưới đèn hành lang/mái hiên, hạt bụi lơ lửng và sương thấp ngoài sân cổng phụ `LOC01` | `loc01-courtyard-R.png`, `loc01-exterior-R.png`, `corridor-long-B.png` | **MỞ** | |
| Staging bán diện nhân vật Lan tại `AtCounter`, ánh sáng hắt ngược ấm từ đèn bàn, khử hiệu ứng uncanny valley ở khoảng cách hội thoại | `loc02-lan-B.png`, `m2c-lan-closeup-B.png`, phiên chạy trực tiếp tại `AP02` | **MỞ** | |

- **Người duyệt (`TASK026`):** *(Chờ chuyên gia kiến trúc / mỹ thuật)* · **Kết quả:** **PENDING**

---

#### 2. `TASK027` — Lịch sử PCCC, Giữ nhịp Canon & Diễn xuất Thoại Tiếng Việt

| Hạng mục cần thẩm định | Hiện vật kiểm tra trên build | Trạng thái | Ghi chú chuyên gia |
| --- | --- | --- | --- |
| Độ thuyết phục & tôn trọng nạn nhân vụ cháy 18/11/2005 (13 nạn nhân, `CAN02`/`CAN03`, mốc `03:17` chỉ là mất liên lạc `CAN05`, không suy diễn nguyên nhân cực đoan) | `E10a` (`Doc_BayLetter.png`), `CH01-D19`, `OBS_CLOCK_0317` | **MỞ** | |
| Nhịp sáu câu mở rộng của cuộc gặp Lan, độ rõ của VO và chuyển ý sang đồng hồ đứng kim sau lời Minh về đám tang | `Dialogue.json`, phiên gặp Lan tại Quầy tiếp nhận (`AP02`) | **MỞ** | |
| Giọng điệu nội tâm tự vấn của Minh trong phản hồi `F101` (`DeductionFramework.cs` / `OpenF101Notes`) — tự nhiên, không mang giọng kiểm toán máy móc | `F101` bước đối chiếu & thử chọn kết luận sai | **MỞ** | |
| Khóa canon tiết lộ (`V22-Q03`): `CH01-D16b` và `CH04-D06` chỉ xuất hiện khi đủ điều kiện CH04. Thẻ `OBS101B` và vết hằn `03g17 · CHƯA CHỐT SỔ` giữ mã C01, tên Bé An và Khu C cho các cảnh tiết lộ sau (`DEC-CH02`, `LOCK-LOG06`). | Thẻ AS-05B trong soi 3D và bản chữ lớn, `Dialogue.json` | **MỞ** | |

- **Người duyệt (`TASK027`):** *(Chờ chuyên gia PCCC / biên kịch thoại tiếng Việt)* · **Kết quả:** **PENDING**

---

#### 3. `TASK028` — Nghiệp vụ Y tế, Hồ sơ Bệnh án & Cân bằng Mix Âm thanh Cuối

| Hạng mục cần thẩm định | Hiện vật kiểm tra trên build | Trạng thái | Ghi chú chuyên gia |
| --- | --- | --- | --- |
| Tính hợp lý nghiệp vụ của hệ thống mẫu biểu 2005: `F101` (`AS-05`), thẻ đầu giường `AS-05B` (`ObsCard`), phiếu chuyển `OBS101C`, phiếu thuốc `OBS101D`, quy chế ca đêm `OBS_SHIFT_LOG`, sổ phân ca `OBS_RECEPTION_DRAWER` | Soi 3D 2 mặt + bản chữ lớn tất cả tài liệu CH01 | **MỞ** | |
| Tương tác công bằng về nhận thức: `Unverified` (Để ngỏ) luôn hợp lệ và tôn trọng nguyên tắc cẩn trọng y tế; nhánh giải mã ẩn `03:17` (`CH01-EX01`) và vết hằn bút bi nghiêng đón sáng bổ trợ điều tra nhưng không khóa tiến trình | Chơi trực tiếp cả 3 nhánh F101 + đối chiếu `Ghi chú ngoại lệ · Mốc 03:17` | **MỞ** | |
| Cân bằng mix âm thanh không gian, độ tiết chế của `DeferredMicroShift` (rèm tự khép, đèn tuýp tắt 0,6s, ghế kéo `ChairScrape.wav`, tiếng gõ sau vách `PartitionKnock.wav` ở nhánh `Affirmed`) & mức an toàn trợ năng (`reduceMotion`, `monoAudio`, chú thích có hướng) | Chơi bằng tai nghe stereo + kiểm tra cài đặt `reduceMotion` & `monoAudio` | **MỞ** | |

- **Người duyệt (`TASK028`):** *(Chờ chuyên gia y tế / đạo diễn âm thanh)* · **Kết quả:** **PENDING**

---

### Phần 3B · Phiếu Chấm Điểm Đạo diễn Mỹ thuật AAA & Rubric 14 Phòng (`TASK030-Y-AD` — `0/1 PENDING`)

- **Phạm vi:** Nghiệm thu nâng cấp đồ họa P1/P2 (`DEC-WORLD-20` · `TASK030-Y`) đối chiếu bộ 5 Visual Target chuẩn AAA Horror (`VT-01`–`VT-05`) tại [aaa-visual-target-and-room-rubric.md](../graphics/aaa-visual-target-and-room-rubric.md).
- **Trạng thái:** **MỞ — PENDING HUMAN SIGN-OFF (`0/1` Đạo diễn Mỹ thuật độc lập)** *(Điểm máy trong `aaa-world20-rubric-scores.json` chỉ là chỉ số kỹ thuật tự động, không thay thế quyết định thẩm mỹ của Đạo diễn Mỹ thuật).*
- **Ngưỡng đạt:** Trung bình phòng `>= 4,0/5,0`, không có trục `< 3,5/5,0`, các phòng manh mối chính (`LOC01`, `LOC02`, `P.101`, `STAFF`, `LOC04`, `LOC09`) có `Readability >= 4,5/5,0`.

| Phòng / Không gian | Target | Composition (1–5) | Lighting (1–5) | Material (1–5) | Density (1–5) | Readability (1–5) | Đạt? (Y/N) | Ghi chú chỉnh sửa |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `LOC01` Sân cổng & Ngoại thất | `VT-03/04` | — | — | — | — | — | Pending | |
| `LOC02` Sảnh tiếp đón | `VT-01/03` | — | — | — | — | — | Pending | |
| `P.102` Buồng Nội 102 | `VT-02/05` | — | — | — | — | — | Pending | |
| `HALL` Hành lang chính 1F | `VT-01/02` | — | — | — | — | — | Pending | |
| `STAFF` Phòng trực nhân viên | `VT-02/05` | — | — | — | — | — | Pending | |
| `P.101` Buồng bệnh 101 | `VT-02/03` | — | — | — | — | — | Pending | |
| `Kho giường` Hốc Giường 4 | `VT-02/03` | — | — | — | — | — | Pending | |
| `LOC04` Khoa Cấp cứu | `VT-03/05` | — | — | — | — | — | Pending | |
| `LOC09` Nhà đại thể B1 | `VT-05/01` | — | — | — | — | — | Pending | |
| `KA-101W` Sảnh thang máy cáng | `VT-01/05` | — | — | — | — | — | Pending | |
| `KA-102W` Phòng tiêm / Lấy máu | `VT-02/05` | — | — | — | — | — | Pending | |
| `KA-103W` Phòng Sluice | `VT-05/02` | — | — | — | — | — | Pending | |
| `KA-107N` Phòng trực Bác sĩ | `VT-02/03` | — | — | — | — | — | Pending | |
| `KA-108E1` Tiệt khuẩn CSSD | `VT-05/01` | — | — | — | — | — | Pending | |

- **Đạo diễn Mỹ thuật (`TASK030-Y-AD`):** `________________` · **Ngày:** `________` · **Kết luận:** `[ ] Pass AAA  [ ] Pass w/ Polish  [ ] Revise`

---

## Phần 4 · Errata Đã Duyệt (`EVT026` & `E03`)

### Errata áp dụng cho M2-FINAL

#### EVT026 · Trình tự ứng cứu trong hồ sơ TASK027

**Trạng thái:** Người dùng đã duyệt cách diễn giải cho hồ sơ thẩm định TASK027. Giờ lực lượng cứu hỏa thực tế vào sân chờ chuyên gia thẩm định.

| Nguồn | Chi tiết cần đối chiếu |
| --- | --- |
| Core 02 §2, `EVT026` | Minh trở lên sân khi hiện trường đang chờ cứu hỏa. |
| Core 07 `Timeline!D27`, `EVT026` | Minh trở lên sân giữa tiếng còi, định báo điều đã thấy lúc giao chìa 04:15 rồi im lặng. |
| Core 07 `Dialogue!E104`, `CH07-D15` | Minh rụt tay, rút lên sân giữa tiếng còi. Sau chuyển thời gian, anh giao chìa lúc 04:15. |
| `E02` và Core 07 `Backlog!89`, `TASK027` | E02 xác lập mốc giao chìa. TASK027 cần thẩm định công tác ứng cứu cùng mặt cắt C và cơ chế khói. |

**Cách diễn đạt đã duyệt.** Khoảng 03:25, Minh rụt tay khỏi chùm chìa khóa, rời cửa Khu C và trở lên sân giữa tiếng còi cứu hỏa. Sau đoạn chuyển thời gian, lúc 04:15, Minh giao lại chùm chìa khóa tại bàn chỉ huy, khớp E02.

**Phạm vi bổ sung theo DEC-V48-NARRATIVE-POLISH-01.** Thẩm định bản trích tùy chọn FH01, tác động của cảnh báo lên việc tiếp cận cửa Khu C và cách dàn dựng cơ hội lên tiếng ở bàn chỉ huy. Giờ lực lượng vào sân, thời lượng và cách xử lý khoảng hoãn vẫn mở. TASK028 rà liên hồng XK12, đường lưu giữ, ngày nhập lưu và giờ xuất N-04.

Xác minh với chuyên gia khoảng thời gian lực lượng có thể vào sân và mức độ chắc chắn của kết luận. Ghi nguồn, giả định và giới hạn trong hồ sơ `TASK027` *(Phần 2 trong cùng tài liệu này)*. Phạm vi áp dụng là hồ sơ thẩm định. Bảy nguồn đóng băng, mốc 07:40, hành động và trách nhiệm của Minh, stable ID và Save Schema v7 tiếp tục theo bản Design Lock. Sau kết quả TASK027, trình phương án đồng bộ chính thức nếu cần. Errata này đã gỡ điểm chặn đối với runtime CH01–CH04.

#### E03 · Bề mặt hiển thị danh tính C02

**Trạng thái:** Người dùng đã duyệt cách hiển thị trong Phase B ngày 25/11/2026.

Core 07 `Evidence Specs!G5` có phụ lục gấp kèm ghi C02 / Bà Lành. Core 04 CH03 B03–B04, `PZ03` và Core 07 `CH03-PU02` dùng lượt đọc sổ để xác nhận tồn tại, rồi dùng thư độc lập trong nhánh tùy chọn để xác thực danh tính.

Lượt đọc E03 bắt buộc trong runtime chỉ hiển thị mã và dấu vết. Giữ danh mục đầy đủ ở nguồn sản xuất. Người chơi gặp tên Bà Lành khi đi tuyến thư tùy chọn, còn Journal và vignette dùng trạng thái đã xác thực. G03 vẫn đọc sự tồn tại C02. C12 giữ danh tính chưa xác định.

#### S1 · Trục cầu thang nội bộ trước G02

**Trạng thái:** Người dùng đã duyệt triển khai ngày 25/11/2026.

Theo Core 03 §8, `DEC-V331-01` và `V33-Q05`, trục S1 nối LOC02, LOC05 và LOC07 thông trong R. Core 07 `Chapter gates!C4` tiếp tục áp dụng cho thời điểm bắt đầu điều tra CH03. S1 cho phép di chuyển vật lý trong R trước G02. S3, B1, kích hoạt CH03, vật chứng và các sự kiện giữ điều kiện hiện hành. Cửa xả trực tiếp từ chiếu nghỉ ra sân là hạng mục riêng của `V33-Q05`.

##### Implementation Clarifications · Cửa xả sân S1

**Phê duyệt M2-FINAL ngày 25/11/2026.** Tâm cửa ở mặt nam K-A, phía tây LOC02, tại `(-2.05, 0, -7.86)` theo trục Unity X/Y/Z. `docs/prototype/layout.json` khai báo khẩu độ `1.36 × 2.24 m` và chân vế thang tại `x=-2.90`. Bậc đầu lùi về phía tây để có chiếu nghỉ phẳng nối trực tiếp cửa với chân S1. Tâm trục thang, đầu vế tầng 2, hành lang lên LOC07 và đường vòng qua lễ tân W-Q02 dùng mốc hiện có. Nền cửa nối đến mép sân LOC01 tại `z=-8`.

Khung thép, ngưỡng phẳng và vách bao thuộc tile LOC02 để NavMesh thu được hình học lối ra. Trong R, cánh cửa mở về phía sân và đồ thanh lý cùng rào lưới chặn khẩu độ bằng collider. CH05 ở lớp M mở thông cánh cửa, thu hồi vật cản và cho phép tiếp cận qua chân S1. Hợp đồng này chỉ có phần trình bày hình học và tải vùng. Cửa khép trong B và khi kiểm bằng trạng thái M của CH03. G02 tiếp tục quyết định tiến trình, S3/B1, vật chứng và sự kiện dùng điều kiện hiện hành. Các ID canon và Save Schema v7 giữ nguyên.

`V33-Q05` kiểm đường thẳng qua ngưỡng bằng capsule và NavMesh trong R/M, thử tiến bằng controller từ chiếu nghỉ trong R và đi hai chiều qua LOC05/LOC07 trước G02. `W-Q02` kiểm đường qua lễ tân độc lập B1, còn `WORLD-Q04` kiểm phân vùng theo cao độ. Module QA lưu hai góc ảnh từ chiếu nghỉ và sân khi chạy trên Player.

---

## Phần 5 · Bảng Truy vết Lưu trữ Lịch sử trên Git (`345034c`)

Trong đợt hợp nhất tài liệu về **Core v3.6.2 · Campus V2.0 Sync**, các báo cáo mốc lịch sử cũ (`docs/m2/`, `docs/m3/`, `docs/archive/`, walkthrough rời cũ và gói ảnh/video nặng của bản dựng trước) đã được dọn khỏi thư mục làm việc để giảm nhiễu, đồng thời giữ toàn vẹn lịch sử trên Git.

Khi cần đối chiếu các đường dẫn lịch sử ghi trong các ô nhật ký cũ của [Core 07](../Core/07_Production_Database.xlsx) (`QA!G*`, `Decisions!C31/C33/C35`, `Changelog!D12/D13`), trích trực tiếp bằng `git show 345034c:<đường-dẫn>`:

| Đường dẫn lịch sử trong sổ cũ | Vị trí hiện hành hoặc lệnh trích từ Git |
| --- | --- |
| `docs/m2/playtest-kit-task010.md`, `specialist-review-dossiers.md`, `design-lock-errata.md`, `docs/archive/ch01-history/human-review-checklist.md` | Đã hợp nhất vào **chính tài liệu này** (`docs/operations/human-gates-and-errata.md`) |
| `docs/m2/research-and-art-direction.md`, `docs/m2/audio-research-and-pipeline.md` | Đã hợp nhất vào [production-research-and-audio-pipeline.md](production-research-and-audio-pipeline.md) |
| `docs/m2/evidence/audio/masters.json`, `docs/m3/evidence/ch03-audio-masters.json` | Đã chuyển sang [audio-masters-m2.json](audio-masters-m2.json) và [audio-masters-ch03.json](audio-masters-ch03.json) |
| `docs/archive/ch01-history/walkthrough-gameplay-B01-B08-investigation-v1.md` | **Hợp nhất vào [Core 04](../Core/04_Level_Chapter_Design.docx)** (`CH01 / Walkthrough B01–B08`). Bản cũ: `git show 345034c:docs/archive/ch01-history/walkthrough-gameplay-B01-B08-investigation-v1.md` |
| `docs/m2/acceptance.md`, `m2c-acceptance.md`, `m2c1-acceptance.md`, `m2-final-candidate-report.md` | Lưu trữ lịch sử trên Git: `git show 345034c:docs/m2/<file>` |
| `docs/m3/m31-acceptance.md`, `m32-implementation-and-acceptance-report.md`, `m33-phase-a-audit-and-test-plan.md` | Lưu trữ lịch sử trên Git: `git show 345034c:docs/m3/<file>` |
| `docs/ch01r/puzzle-dependency-graph.md`, `docs/archive/m1-to-m2/m2-scene-handoff.md`, `docs/archive/m3-history/m31/m31-world.md` | Lưu trữ lịch sử trên Git: `git show 345034c:<path>` |
