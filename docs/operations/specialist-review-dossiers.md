# Ca Trực Cuối Cùng — M2 Specialist Review Dossiers (`TASK026`, `TASK027`, `TASK028`)

- **Status:** **OPEN — AWAITING HUMAN SPECIALIST SIGN-OFF**
- **Canonical Design Standard:** **Core v3.6.2 (Documentation Consolidation)** (`DEC-NPR01-01–05`, `DEC-VO-01`, `DEC-V34-01–03`, `DEC-V35-01`, `DEC-V36-CH01-01`, `DEC-V361-CH01-01`).
- **Scope:** Review covers the M2 vertical slice (`LOC01–04`, candidate `c459aba`), full campus architectural layout (`Campus-v1`), Wing C basement section & neutral emergency-response sequence (`TASK027`), and medical provenance / Option A vs Option B custody review (`TASK028`).
- **Evidence Package Linked for Reviewers:**
  - Current Campus V2.0 architectural spec & 2D drawings: [an-sinh-campus-v2-architecture-spec.md](../campus/an-sinh-campus-v2-architecture-spec.md) and [an-sinh-campus-v2-acceptance-report.md](../campus/an-sinh-campus-v2-acceptance-report.md) *(historical M2-FINAL `c459aba` & Campus-v1 reports archived in Git `345034c`: `docs/m2/m2-final-candidate-report.md`, `docs/campus/an-sinh-full-campus-expansion-report.md`)*.
  - Historical research & art direction register (`R42–R50`): [research-r42-r50-art-direction.md](research-r42-r50-art-direction.md), CH01 human review checklist: [human-review-checklist.md](human-review-checklist.md), and `R01–R41`: [docs/prototype/research.md](../prototype/research.md) *(historical M2-A log in Git `345034c`: `docs/m2/acceptance.md`)*.

> [!IMPORTANT]
> Per `AGENTS.md` and M2 Definition of Done, **AI self-review does NOT substitute for human domain specialists.** Each dossier below packages exact architectural metrics, historical assumptions (`V/I/F/U`), and visual assets so external reviewers can inspect and sign off directly.

---

## 1. `TASK026` — Vietnamese Hospital Architecture, Medical Equipment & Attire Review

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

## 2. `TASK027` — Historical Fire Safety Review

**Status:** Pending human review. Ask a PCCC specialist familiar with Vietnamese hospital incidents and practice around 2005 to review the fictional 18 November 2005 incident. Core 07 `Backlog!89` requires review of all three items before art lock. `TASK022` supplies the draft section.

| Review item | Material to review | Question for the specialist |
| --- | --- | --- |
| Wing C section | Core 03 §§3.3, 3.5, 8 and Figure 3, plus the [campus sections](../campus/campus-sections.png). B1 is at −3.40 m and the rear yard at −1.90 m. Mark `LOC04 → S2 → LOC09 → LOC11 → LOC12`, the service branch to `LOC10`, the glazed main door and the former east exit walled up in 2004. Mark the independent Wing B S1 route to the yard in the 2005 reconstruction and the blocked direct courtyard door in R 2012. | Are the levels, barriers, sightlines and separate routes consistent with the proposed section? Record the drawing revision and any unverified dimensions or sightlines. |
| Smoke behavior | Core 02 `EVT006–009` and `EVT026`, E09, Core 07 `Evidence Specs/E05b` and `DEC-V32-03`. Mark the technical area `LOC09`, Wing C interface, and the in-story observations at 02:58, 03:09 and ~03:25. Keep the 2012 traces and the 2005 observations identified by date and source. | Is the qualitative timing and change in visibility plausible given the section? Record assumptions about airflow, openings and visibility, and where the evidence leaves the behavior uncertain. |
| Emergency response | Core 02 `EVT007–010` and `EVT026`, Core 04 CH05 B02–B05 and CH07 B03, E02 and E09 (`DEC-NPR01-02`/`DEC-NPR01-05` neutral siren wording). Review the 03:05 instruction to keep Wing C locked, the 03:09–03:12 exchange at the main door, Wing B evacuation of six people via S1, and the sequence at the glazed door. Around 03:25 Minh pulls his hand back from the keys, leaves the Wing C door and returns to the yard amid fire sirens. After a time transition, he hands in the keys at the command post at 04:15, as recorded in E02. Use CH07-D15 and the [approved EVT026 erratum](design-lock-errata.md#evt026--trình-tự-ứng-cứu-trong-hồ-sơ-task027). | Are the evacuation, on-site coordination and handover plausible for the period? When might the fire crews have physically entered the yard, and with what confidence? Record the basis and limits of that assessment. The entry time is open. |

Record the source and revision, specialist name and credentials, dated findings and limitations for each row, requested changes, and their disposition or retest before art lock. Link any corresponding build evidence by revision and QA ID, such as `V31-Q08` and `V33-Q05`; these checks cover route behavior and leave the specialist verdict pending. Use the Core 07 Decisions process for any proposed change to locked design.

| Section | Verdict | Sources, limitations and corrective action |
| --- | --- | --- |
| Wing C section | Pending | |
| Smoke behavior | Pending | |
| Emergency response | Pending | |

**Reviewer sign-off:** Name and credentials __________________ · Date __________ · Final verdict __________

---

## 3. `TASK028` — Medical Provenance, Paperwork Realism & Ethical Representation Review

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
