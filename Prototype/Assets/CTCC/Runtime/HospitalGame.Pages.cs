using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace CTCC
{
    public sealed partial class HospitalGame
    {
        private VisitSettings startOptions = new();

        private void MainMenu()
        {
            live = false;
            voice?.StopCurrent();
            voice?.SetPaused(false);
            lanDirector?.StopEncounter(false);
            gatekeeperCameo?.StopAndHide();
            anDirector?.HideImmediately();
            scene?.atmosphere?.SetFinaleRepriseOverride(false);

            var choices = new List<ActionChoice>();
            SaveRead automatic = transaction.Inspect(SaveSlot.Auto);
            SaveRead manual = transaction.Inspect(SaveSlot.Manual);
            if (automatic == SaveRead.Valid || automatic == SaveRead.Backup)
                choices.Add(new ActionChoice("Tiếp tục từ tự lưu", () => Load(SaveSlot.Auto)));
            if (manual == SaveRead.Valid || manual == SaveRead.Backup)
                choices.Add(new ActionChoice("Mở bản lưu tay", () => Load(SaveSlot.Manual)));
            choices.Add(new ActionChoice("Ca trực mới", () =>
            {
                if (automatic == SaveRead.Empty) Begin();
                else ui.Show("Bắt đầu lại", "Ca trực mới", "Bắt đầu một lượt mới sẽ thay mốc tự lưu của lượt hiện tại.",
                    new[] { new ActionChoice("Quay lại", MainMenu), new ActionChoice("Bắt đầu", Begin) }, MainMenu);
            }));
            choices.Add(new ActionChoice("Điều khiển & Hướng dẫn", () => ControlsReference(MainMenu)));
            choices.Add(new ActionChoice("Cài đặt & Trợ năng", () => Settings(MainMenu)));
            choices.Add(new ActionChoice("Thoát", () => Application.Quit()));
            string warning = automatic == SaveRead.Unsupported ? "\n\nBản tự lưu được tạo bằng phiên bản khác."
                : automatic == SaveRead.Damaged ? "\n\nKhông đọc được bản tự lưu. Có thể mở bản lưu tay nếu còn." : "";
            ui.Show("BỆNH VIỆN AN SINH  ·  17.11.2012", "Ca trực cuối cùng",
                "Đêm trước ngày tháo dỡ bệnh viện từ thiện An Sinh, Minh quay lại cổng phụ theo lời nhắn của ông Bảy bảo vệ để nhận lại lá thư cũ từ năm 2005.\n\n" +
                "Lưu ý nội dung: Bối cảnh bệnh viện hư cấu, chủ đề mất mát, hỏa hoạn và tâm lý căng thẳng. Có chế độ Giảm chuyển động, Chế độ Cốt truyện và Chú thích âm thanh trong Cài đặt." + warning,
                choices.ToArray(), null);
        }

        private void Begin()
        {
            staffReactions.Clear();
            CancelStaffReaction();
            heardLobbySilhouette = false;
            interruptedDoor = null;
            wardVisibleSeconds = observeWardAgainAt = 0f;
            playedHe04CorridorCut = false;
            playedCh01Ex01Monologue = false;
            pocketNoteOpen = false;
            ui.ClearCaption(Ch01SmsReminderHint);
            ui.ClearCaption(Line(Ch01GateThought));
            phone3D?.Close();
            envelope3D?.Close();
            InspectionSharpnessGuard.ResetAll();
            ResetAn02ClipboardState();
            b01SignKnockAt = 0f;
            ch01StartUnscaledTime = Time.unscaledTime;
            scene.atmosphere?.SetReturnWalkRainScale(1f);
            scene.atmosphere?.SetPenWriting(false, Vector3.zero);
            scene.atmosphere?.SetFinaleRepriseOverride(false);
            if (!Report(casework.Begin(player.Feet, startOptions))) return;
            ResetRouteReminder();
            ResetNotebookSession();
            orderlyAi?.ResetForLoad();
            scene.interactables?.ResetSessionProps();
            if (scene.staffCrossDoor != null) scene.staffCrossDoor.isOpen = false;
            dreadDirector?.ResetSeed(State.dreadSeed);
            horrorDirector?.ResetSession();
            scene.Storytelling?.ResetSession();
            lastRadioDistractionAt = -30f;
            RestoreJournal(State);
            live = true;
            player.Teleport(scene.Pad("AP00"));
            player.RestoreBattery(State.torchSeconds);
            ui.ShowChapterCard("CHƯƠNG 01  ·  17.11.2012", "NGƯỜI TRỞ VỀ", 4.4f);
            CloseModal();
        }

        private void Load(SaveSlot slot) => StartCoroutine(LoadAsync(slot));

        private IEnumerator LoadAsync(SaveSlot slot)
        {
            if (busy) yield break;
            staffReactions.Clear();
            CancelStaffReaction();
            voice?.StopCurrent();
            gatekeeperCameo?.StopAndHide();
            busy = true;
            ui.ModalInputBlocked = true;
            RefreshControls();
            try
            {
                while (streaming || savingDialogue) yield return null;
                if (scene.IsAdditiveMode && saves.Read(slot, out var preview) != SaveRead.Empty && preview != null)
                {
                    switch (SafeCheckpoints.Pad(preview.checkpoint))
                    {
                        case "AP06": case "AN03": case "AP07": case "AP10": case "AP11":
                            yield return scene.LoadZoneAsync(RegionStreamer.Upper);
                            break;
                        case "AP08": case "AP09":
                            yield return scene.LoadZoneAsync(RegionStreamer.Service);
                            break;
                    }
                }
            }
            finally
            {
                busy = false;
                ui.ModalInputBlocked = false;
                RefreshControls();
            }
            SaveRead result = transaction.Restore(slot, out var safe);
            if (safe == null)
            {
                ui.Show("Bản lưu", "Không thể mở", result == SaveRead.Unsupported
                    ? "Bản lưu thuộc phiên bản khác." : "Không tìm thấy một mốc lưu có thể khôi phục.",
                    new[] { new ActionChoice("Quay lại", live ? Pause : MainMenu) }, live ? Pause : MainMenu);
                yield break;
            }
            lanDirector?.StopEncounter(false);
            anDirector?.HideImmediately();
            scene.atmosphere?.SetPenWriting(false, Vector3.zero);
            scene.atmosphere?.SetReturnWalkRainScale(1f);
            scene.atmosphere?.SetFinaleRepriseOverride(false);
            pocketNoteOpen = false;
            ui.ClearCaption(Ch01SmsReminderHint);
            ui.ClearCaption(Line(Ch01GateThought));
            phone3D?.Close();
            envelope3D?.Close();
            InspectionSharpnessGuard.ResetAll();
            ResetAn02ClipboardState();
            b01SignKnockAt = 0f;
            heardLobbySilhouette = State != null && (State.Happened("CH01-T03") || State.transcript.Exists(t => t.LineId == "CH01-D02"));
            interruptedDoor = null;
            wardVisibleSeconds = observeWardAgainAt = 0f;
            playedHe04CorridorCut = State != null && (State.Happened("CH01-T08") || State.transcript.Exists(t => t.LineId == "CH01-PA04"));
            playedCh01Ex01Monologue = State != null && State.transcript.Exists(t => t.LineId == "CH01-D19");
            ResetRouteReminder();
            ResetNotebookSession();
            RestoreJournal(State);
            live = true;
            player.Teleport(safe);
            orderlyAi?.ResetForLoad();
            orderlyAi?.SyncState(State);
            horrorDirector?.ResetSession();
            scene.Storytelling?.ResetSession();
            lastRadioDistractionAt = -30f;
            player.RestoreBattery(State.torchSeconds);
            CloseModal();
            if (result == SaveRead.Backup)
                ui.Caption("Đã mở bản lưu dự phòng.", 5, true);
        }

        private void Pause()
        {
            voice?.SetPaused(true);
            var manual = transaction.Inspect(SaveSlot.Manual);
            var automatic = transaction.Inspect(SaveSlot.Auto);
            string chapterTitle = State.chapter switch
            {
                "CH01" => "NGƯỜI TRỞ VỀ",
                "CH03" => "NHỮNG CÁI TÊN BỊ XÓA",
                "CH04" => "NGƯỜI DẪN ĐƯỜNG",
                "CH05" => "ĐÊM SƠ TÁN",
                _ => "PHÒNG BỆNH TRỐNG"
            };
            ui.Show(chapterTitle, "Tạm dừng",
                (State.chapter == "CH01" ? CurrentRouteText(player.Feet) + "\n\n" : "") +
                (transaction.AtRequiredPlace(player.Feet, RealityTransaction.ReceptionDesk)
                    ? "Có thể lưu tay tại sổ trực." : "Lưu tay khả dụng tại sổ trực ở lễ tân."),
                new[]
                {
                    new ActionChoice("Tiếp tục", CloseModal),
                    new ActionChoice("Lưu tay", () => { if (transaction.KeepManual()) { CloseModal(); ui.Caption("Đã lưu ca trực.", 4, true); } },
                        transaction.AtRequiredPlace(player.Feet, RealityTransaction.ReceptionDesk)),
                    new ActionChoice("Tải điểm lưu tự động", () => Load(SaveSlot.Auto), automatic == SaveRead.Valid || automatic == SaveRead.Backup),
                    new ActionChoice("Mở bản lưu tay", () => Load(SaveSlot.Manual), manual == SaveRead.Valid || manual == SaveRead.Backup),
                    new ActionChoice("Điều khiển & Hướng dẫn", () => ControlsReference(Pause)),
                    new ActionChoice("Cài đặt & Trợ năng", () => Settings(Pause)),
                    new ActionChoice("Về màn hình đầu", MainMenu)
                }, CloseModal);
        }

        private void Settings(Action back)
        {
            VisitSettings current = live ? Options : startOptions;
            void Change(Action<VisitSettings> edit)
            {
                var next = JsonUtility.FromJson<VisitSettings>(JsonUtility.ToJson(current));
                edit(next);
                if (live)
                {
                    if (!Report(casework.UpdateSettings(next, player.Feet))) return;
                }
                else
                {
                    startOptions = next;
                    ui.Apply(next);
                    player.Apply(next);
                    inspector?.SetReducedMotion(next.reduceMotion);
                    inspector?.SetCameraAssist(!next.disableCameraAssist);
                    scene.atmosphere?.Apply(next);
                    voice?.Apply(next);
                    ApplyVisibilityPostExposure(next.visibility);
                }
                Settings(back);
            }

            float sensVal = current.mouseSensitivity > 0.05f ? current.mouseSensitivity : 1f;
            float ambVal = Mathf.Clamp01(current.ambienceVolume);
            float voVal = current.voiceVolume > 0.001f ? Mathf.Clamp01(current.voiceVolume) : 0.92f;
            float musVal = Mathf.Clamp01(current.musicVolume);
            ui.Show("TRỢ NĂNG & HIỂN THỊ", "Cài đặt",
                "Tab hoặc mũi tên để chuyển nút. Enter để chọn. Esc để quay lại.",
                new[]
                {
                    new ActionChoice(current.reduceMotion ? "Chuyển động · Giảm (An toàn)" : "Chuyển động · Đầy đủ", () => Change(x => x.reduceMotion = !x.reduceMotion)),
                    new ActionChoice(current.disableCameraAssist ? "Hỗ trợ lấy nét · Tắt" : "Hỗ trợ lấy nét · Bật",
                        () => Change(x => x.disableCameraAssist = !x.disableCameraAssist)),
                    new ActionChoice(current.captions ? "Phụ đề lời thoại · Bật" : "Phụ đề lời thoại · Tắt", () => Change(x => x.captions = !x.captions)),
                    new ActionChoice(current.sfxCaptions ? "Chú thích hiệu ứng âm thanh (SFX) · Bật" : "Chú thích hiệu ứng âm thanh (SFX) · Tắt", () => Change(x => x.sfxCaptions = !x.sfxCaptions)),
                    new ActionChoice("Âm lượng tổng · " + Mathf.RoundToInt(current.volume * 100) + "%", () => Change(x => x.volume = x.volume <= 0.01f ? 0.50f : x.volume < 0.70f ? 0.72f : x.volume < 0.95f ? 1f : 0f)),
                    new ActionChoice("Âm nền môi trường · " + Mathf.RoundToInt(ambVal * 100) + "%", () => Change(x => x.ambienceVolume = ambVal >= 0.95f ? 0f : Mathf.Min(1f, ambVal + 0.25f))),
                    new ActionChoice("Giọng thoại · " + Mathf.RoundToInt(voVal * 100) + "%", () => Change(x => x.voiceVolume = voVal >= 0.95f ? 0.25f : Mathf.Min(1f, voVal + 0.25f))),
                    new ActionChoice("Nhạc nền · " + Mathf.RoundToInt(musVal * 100) + "%", () => Change(x => x.musicVolume = musVal >= 0.95f ? 0f : Mathf.Min(1f, musVal + 0.25f))),
                    new ActionChoice("Dải động âm thanh · " + (current.audioDynamicProfile == 1 ? "Loa ngoài cân bằng" : current.audioDynamicProfile == 2 ? "Đêm khuya" : "Tai nghe (Rộng)"),
                        () => Change(x => x.audioDynamicProfile = (x.audioDynamicProfile + 1) % 3)),
                    new ActionChoice(current.monoAudio ? "Âm thanh · Mono" : "Âm thanh · Không gian 3D", () => Change(x => x.monoAudio = !x.monoAudio)),
                    new ActionChoice("Cỡ chữ · " + Mathf.RoundToInt(current.textScale * 100) + "%", () => Change(x => x.textScale = x.textScale >= 1.30f ? 1f : 1.30f)),
                    new ActionChoice("Cỡ con trỏ & tâm ngắm · " + (current.cursorSize == 0 ? "Nhỏ" : current.cursorSize == 2 ? "Lớn" : "Vừa"),
                        () => Change(x => x.cursorSize = (x.cursorSize + 1) % 3)),
                    new ActionChoice(current.highContrastCursor ? "Tương phản con trỏ · Cao (Vàng sáng)" : "Tương phản con trỏ · Tiêu chuẩn",
                        () => Change(x => x.highContrastCursor = !x.highContrastCursor)),
                    new ActionChoice(current.highContrastThoughtBox ? "Nền chữ suy nghĩ · Tương phản cao (80%)" : "Nền chữ suy nghĩ · Tiêu chuẩn (56%)", () => Change(x => x.highContrastThoughtBox = !x.highContrastThoughtBox)),
                    new ActionChoice("Thời lượng đọc chữ suy nghĩ · " + (current.thoughtReadDurationScale > 1.5f ? "1.6x" : current.thoughtReadDurationScale > 1.2f ? "1.35x" : "1.0x"),
                        () => Change(x => x.thoughtReadDurationScale = x.thoughtReadDurationScale < 1.2f ? 1.35f : x.thoughtReadDurationScale < 1.5f ? 1.6f : 1.0f)),
                    new ActionChoice("Độ sáng / Gamma · " + (current.visibility <= 0.05f ? "Chuẩn" : current.visibility < 0.7f ? "Sáng vừa" : "Tăng sáng"), () => Change(x => x.visibility = x.visibility <= 0.05f ? 0.5f : x.visibility < 0.7f ? 1f : 0f)),
                    new ActionChoice("Độ nhạy chuột · " + sensVal.ToString("0.0") + "x", () => Change(x => x.mouseSensitivity = sensVal >= 1.7f ? 0.6f : sensVal + 0.4f)),
                    new ActionChoice(current.alternateBindings ? "Phím · Mũi tên / K / J / L" : "Phím · WASD / E / Tab / F", () => Change(x => x.alternateBindings = !x.alternateBindings)),
                    new ActionChoice(current.hintsEnabled ? "Gợi ý điều tra · Bật" : "Gợi ý điều tra · Tắt", () => Change(x => x.hintsEnabled = !x.hintsEnabled)),
                    new ActionChoice(current.storyMode ? "Chế độ Cốt truyện · Bật (An toàn)" : "Chế độ Cốt truyện · Tiêu chuẩn", () => Change(x => x.storyMode = !x.storyMode)),
                    new ActionChoice("Góc nhìn (FOV) · " + Mathf.RoundToInt(current.fov) + "°", () => Change(x => x.fov = x.fov >= 78 ? 62 : x.fov + 8)),
                    new ActionChoice("Chất lượng đồ họa · " + QualitySettings.names[QualitySettings.GetQualityLevel()], () =>
                    {
                        int preset = (QualitySettings.GetQualityLevel() + 1) % QualitySettings.names.Length;
                        QualitySettings.SetQualityLevel(preset, true);
                        ApplyGraphicsTierCameraSettings();
                        PlayerPrefs.SetString("CTCC.GraphicsQuality", QualitySettings.names[preset]);
                        PlayerPrefs.Save();
                        Settings(back);
                    }),
                    new ActionChoice("Quay lại", back)
                }, back);
        }

        internal string BuildControlsReferenceText(VisitSettings opts)
        {
            bool alt = opts != null && opts.alternateBindings;
            string move = alt ? "Phím Mũi tên" : "W A S D";
            string interact = alt ? "K hoặc Chuột trái" : "E hoặc Chuột trái";
            string torch = alt ? "L" : "F";
            string bag = alt ? "J" : "Tab";
            return
                "DI CHUYỂN & QUAN SÁT\n" +
                $"• Di chuyển: {move}   ·   Chạy nhanh: giữ Shift   ·   Cúi / Ẩn nấp: giữ Ctrl hoặc C\n" +
                $"• Tương tác / Mở cửa / Kéo ngăn kéo: {interact} (giữ Chuột trái để đẩy/kéo vật lý)\n" +
                $"• Đèn pin: {torch} (tắt đèn ở hành lang sáng giúp tiết kiệm pin và ẩn trong bóng tối)\n" +
                "• Lắng nghe & Quan sát tập trung: giữ Chuột phải hoặc phím [V] (tăng độ rõ tiếng động xa và thu hẹp góc nhìn)\n\n" +
                "VẬT DỤNG, ĐIỆN THOẠI & HỒ SƠ\n" +
                $"• Mở Ba lô & Sổ trực: {bag}   ·   Mở Điện thoại: P   ·   Đổi nhanh vật dụng: 1–4 hoặc Q   ·   Cất tay: H\n" +
                "• Chương 1 · G nhắc việc khi đang đi. R đối chiếu giấy vừa đọc ở phòng 101 hoặc nhớ lại ca tại sổ trực.\n" +
                "• Khi cầm giấy tờ / vật chứng 3D: Kéo chuột để xoay · Cuộn phóng to · Chuột phải / Space lật mặt · [L] đọc Chữ lớn · [Esc] đặt xuống\n\n" +
                "SINH TỒN TÂM LÝ & AN TOÀN\n" +
                "• Ẩn trong bóng tối & Nín thở: Tắt đèn pin và cúi thấp sát tường/kệ để giảm đáng kể tầm phát hiện của Kẻ Giữ Cửa; giữ Shift khi đang cúi hoặc bấm [B] để nín thở ngắn (tối đa 5,5 giây) tránh lộ tiếng thở khi Kẻ Giữ Cửa áp sát.\n" +
                "• Vùng an toàn: Quầy lễ tân (LOC02), bàn đọc kho hồ sơ tầng 3 (LOC07) và tủ bản vẽ B1 (LOC09) là điểm dừng chân an toàn — Kẻ Giữ Cửa chỉ dừng quan sát ngoài ngưỡng rồi rút lui.\n" +
                "• Trợ năng: Có thể bật Chế độ Cốt truyện, Giảm chuyển động, Phụ đề SFX định hướng, Độ sáng/Gamma và Cỡ chữ 130% bất cứ lúc nào trong Cài đặt.";
        }

        private void ControlsReference(Action back)
        {
            VisitSettings current = live ? Options : startOptions;
            ui.Show("HƯỚNG DẪN CA TRỰC  ·  " + (current.alternateBindings ? "PHÍM PHỤ (MŨI TÊN / K / J / L)" : "PHÍM CHUẨN (WASD / E / TAB / F)"),
                "Điều khiển & Cơ chế",
                BuildControlsReferenceText(current),
                new[]
                {
                    new ActionChoice("Mở Cài đặt & Đổi bộ phím", () => Settings(() => ControlsReference(back))),
                    new ActionChoice("Quay lại", back)
                }, back);
        }

        private void Letter() => Letter(null, false);

        private void Letter(Transform source, bool returnToBackpack = false)
        {
            // Phase 2.5 Physical Envelope 3D (Requirement E): direct 3D envelope manipulation (0 sidebar, 0 tabs, 0 phone coupling!)
            OpenPhysicalEnvelope3D(onClose: () =>
            {
                if (returnToBackpack) OpenBackpack(BackpackCompartment.Papers);
                else CloseModal();
            }, returnToBackpack: returnToBackpack);
        }

        private void InspectBoardBeforeAccept(Transform source)
        {
            if (State.Happened("CH01-T05")) return;
            var frontTex = Image("F101");
            if (an02Surface != null) frontTex = an02Surface.InspectionFront(frontTex);
            var backTex = Image("F101_Back");
            string copy = "Bảng kẹp bàn giao ca trực Phòng 101 đặt sẵn trên mặt quầy lễ tân.\n\n" +
                          "Kiểm tra phòng trước khi ký.\n\nMực tím bên lề   “" + DiegeticAn02Surface.LanMargin + "”";

            void AcceptBoard()
            {
                inspector?.Close();
                SaveCheckpoint(() => casework.BoardAsync(player.Feet), () =>
                {
                    CloseModal();
                    if (scene.ReceptionBoard != null)
                        scene.atmosphere?.From("paper", scene.ReceptionBoard.transform.position, 0.65f);
                    else
                        scene.atmosphere?.From("paper", player.Feet + Vector3.up);
                    scene.atmosphere?.From("latchClick", new Vector3(5.6f, 1.1f, 4.75f), 0.42f);
                    lanDirector?.AcknowledgeBoard();
                    voice?.Speak("CH01-D06", "Minh", Line("CH01-D06"));
                });
            }

            void ShowLargeBoard()
            {
                inspector?.Close();
                ui.Show("QUẦY TIẾP NHẬN", "Bảng kẹp phân công Phòng 101", copy,
                    new[]
                    {
                        new ActionChoice("Nhận bảng kẹp", AcceptBoard),
                        new ActionChoice("Xem bản 3D", () => InspectBoardBeforeAccept(source)),
                        new ActionChoice("Đặt lại mặt quầy", CloseModal)
                    }, CloseModal, frontTex, largePrint: true);
            }

            if (frontTex != null && inspector != null && qaFolder == null)
            {
                scene.atmosphere?.From("paper", source != null ? source.position : player.Feet + Vector3.up, 0.55f);
                inspector.Open(null, frontTex, (float)frontTex.width / Mathf.Max(1, frontTex.height), ActiveVolume(),
                    backTexture: backTex, observationId: "BOARD", source: source != null ? source.position : (Vector3?)null,
                    standaloneCenter: true);
                ui.ShowStandaloneOverlay(
                    "Kéo xoay · Chuột phải / Space lật · G nhận bảng kẹp · L chữ lớn · Esc đặt lại",
                    CloseModal,
                    onClose: () => inspector?.Close(),
                    microChips: new[]
                    {
                        new ActionChoice("Nhận bảng kẹp [G]", AcceptBoard),
                        new ActionChoice("Chữ lớn [L]", ShowLargeBoard),
                        new ActionChoice("Đặt lại [Esc]", CloseModal)
                    },
                    onLargePrintKey: ShowLargeBoard,
                    onSecondaryKey: AcceptBoard);
            }
            else
            {
                AcceptBoard();
            }
        }

        private string BuildLanTranscript(bool record)
        {
            var body = new StringBuilder();
            foreach (string id in LanDirector.EncounterLineIds())
            {
                var (speaker, copy) = LanEncounterLine(id);
                if (string.IsNullOrWhiteSpace(copy)) continue;
                if (record) voice?.RecordTranscriptOnly(id, speaker, copy);
                body.Append(speaker).Append("  —  ").Append(copy).Append("\n\n");
            }
            return body.Append("Minh vẫn nhớ lần anh đã từ chối mở cửa. Anh chưa biết chuyện gì xảy ra sau đó.").ToString();
        }

        private void DiegeticObservation(string id, string title, string copy, Action after = null) =>
            DiegeticObservation(id, title, copy, null, after);

        private void DiegeticObservation(string id, string title, string copy, string location, Action after = null) =>
            SaveCheckpoint(() => casework.ObserveAsync(id, location, ObservationStage.Examined), () =>
            {
                scene.atmosphere?.From("paper", player.Feet + player.transform.forward * 0.5f + Vector3.up);
                ui.Toast("ĐÃ GHI QUAN SÁT  ·  " + title.ToUpperInvariant(), copy, 6.2f);
                after?.Invoke();
            });

        private void InspectDocumentObservation(string id, string title, string copy, string imageId) =>
            SaveCheckpoint(() => casework.ObserveAsync(id, "LOC03", ObservationStage.Examined), () => ShowObservedDocument(title, copy, imageId));

        private void InspectRegisteredObservation(string obsId, string location, Action onReturn = null,
            Transform source = null, Action afterRead = null)
        {
            var spec = ObservationRegistry.Get(obsId);
            if (spec == null) return;
            SaveCheckpoint(() => casework.ObserveAsync(obsId, location, ObservationStage.Examined), () =>
                OpenObservationInspector(spec, onReturn, staffDiscovery: location == "STAFF",
                    origin: source != null ? source.position : null, afterRead: afterRead));
        }

        private void OpenObservationInspector(ObservationSpec spec, Action onReturn = null, bool staffDiscovery = false,
            Vector3? origin = null, Action afterRead = null, string returnLabel = null)
        {
            // Presentation-only signed F101 overprint in Layer B after signing (source scan & ObservationRecord untouched!)
            string frontKey = spec.FrontTexture;
            if (spec.Id == ObservationRegistry.F101Sheet && State.layer == Reality.B && State.f101.revision > 0)
            {
                frontKey = State.f101.current switch
                {
                    FormStatus.Affirmed => "F101_SignedA",
                    FormStatus.Unverified => "F101_SignedB",
                    FormStatus.Refuted => "F101_SignedC",
                    _ => spec.FrontTexture
                };
            }
            var frontTex = Image(frontKey) ?? Image(spec.FrontTexture);
            if (spec.Id == ObservationRegistry.F101Sheet && an02Surface != null)
                frontTex = an02Surface.InspectionFront(frontTex);
            var backTex = spec.HasBackSide ? Image(spec.BackTexture) : null;
            var details = BuildDetailTargetsFor(spec.Id);
            bool physicalView = frontTex != null && inspector != null && qaFolder == null;
            string description = ObservationDescription(spec.Id);
            string closeLabel = !string.IsNullOrEmpty(returnLabel) ? returnLabel : (onReturn != null ? "Quay lại sổ trực" : "Đặt xuống & tiếp tục");
            // The one-sided notice is read in its entirety in the ordinary viewer.
            bool examined = spec.Id == ObservationRegistry.WardOverflowNotice;
            const string signLabel = "Đặt giấy lên bảng kẹp";
            string stowDefId = BackpackCatalog.ForObservation(spec.Id)?.Id;
            bool canStowLayerB = !string.IsNullOrEmpty(stowDefId) && State.layer == Reality.B && State.chapter is ("CH01" or "CH02");

            void Finish()
            {
                inspector?.Close();
                if (onReturn != null) onReturn();
                else CloseModal();
                if (staffDiscovery && examined) QueueStaffReaction(spec.Id);
            }

            void AddBackpackChoices(List<ActionChoice> list, Action refreshAfter)
            {
                if (!canStowLayerB) return;
                var existing = InventoryService.FindByDef(State, stowDefId);
                bool inPossession = existing != null && existing.status is (BackpackItemStatus.InBag or BackpackItemStatus.Equipped or BackpackItemStatus.Placed);
                if (!inPossession)
                {
                    list.Add(new ActionChoice("Cất tạm vào ba lô (Lớp B)", () =>
                    {
                        string originLoc = spec.AllowedLocations != null && spec.AllowedLocations.Length > 0 ? spec.AllowedLocations[0] : "LOC03";
                        SaveCheckpoint(() => casework.AcquireItemAsync(stowDefId, originLoc), () =>
                        {
                            scene.atmosphere?.From("bagZip", player.Eye.transform.position + player.Eye.transform.forward * 0.3f, 0.50f);
                            handPresenter?.SyncState(State, scene, hideViewModel: true);
                            ui.Caption($"Đã cất tạm {spec.Title} vào ba lô (chỉ tồn tại trong lớp B).", 3.6f, aboveModal: true);
                            refreshAfter();
                        });
                    }));
                }
                else
                {
                    bool eq = existing.status == BackpackItemStatus.Equipped;
                    list.Add(new ActionChoice(eq ? "Cất lại vào ngăn giấy" : "Cầm tờ này ra tay", () =>
                        SaveCheckpoint(() => casework.EquipItemAsync(eq ? "" : stowDefId), () =>
                        {
                            if (!eq) EnforceHandRulesForEquipped(stowDefId);
                            handPresenter?.SyncState(State, scene, hideViewModel: false);
                            if (!eq) Finish();
                            else refreshAfter();
                        })));
                    list.Add(new ActionChoice("Đặt lại chỗ cũ", () =>
                        SaveCheckpoint(() => casework.ReturnPaperToFixtureAsync(stowDefId), () =>
                        {
                            scene.atmosphere?.From("paper", player.Feet + Vector3.up, 0.55f);
                            handPresenter?.SyncState(State, scene, hideViewModel: true);
                            ui.Caption($"Đã đặt {spec.Title} lại vị trí ban đầu.", 3.2f, aboveModal: true);
                            refreshAfter();
                        })));
                }
            }

            void ShowLargePrintPage()
            {
                inspector?.Close();
                examined = true;
                bool isCard = spec.Id == ObservationRegistry.Bed4Card;
                bool readRaking = !isCard || CorroborationService.HasCardTimestamp(State);
                var choices = new List<ActionChoice>();
                if (physicalView) choices.Add(new ActionChoice("Quay lại xem vật thể 3D", () => ShowPhysical(null)));
                if (isCard && !readRaking)
                {
                    choices.Add(new ActionChoice("Đọc vết hằn mặt sau", () =>
                        SaveCheckpoint(() => casework.MarkObservationDetailAsync(spec.Id, CorroborationService.RakingDetailId, flippedBack: true),
                            ShowLargePrintPage)));
                }
                if (CanMarkF101Document(spec.Id))
                    foreach (var field in AnnotationFields(spec.Id))
                        choices.Add(new ActionChoice(
                            Check(State.f101Annotations.MarkedHotspot(spec.Id) == field.Id) + AnnotationLabel(field.Id),
                            () => SaveCheckpoint(() => casework.ToggleF101MarkAsync(spec.Id, field.Id), ShowLargePrintPage)));
                AddBackpackChoices(choices, ShowLargePrintPage);
                if (afterRead != null) choices.Add(new ActionChoice(signLabel, afterRead));
                choices.Add(new ActionChoice(closeLabel, Finish));
                ui.Show(spec.Title, spec.Title, BuildLargePrintTranscript(spec, readRaking),
                    choices.ToArray(), Finish, frontTex, largePrint: true);
            }

            void ShowLargePrint() =>
                SaveCheckpoint(() => casework.MarkObservationDetailAsync(spec.Id, "LARGE_PRINT", flippedBack: spec.HasBackSide),
                    ShowLargePrintPage);

            void ToggleStowFromStandalone()
            {
                if (!canStowLayerB) return;
                var existing = InventoryService.FindByDef(State, stowDefId);
                bool inPossession = existing != null && existing.status is (BackpackItemStatus.InBag or BackpackItemStatus.Equipped or BackpackItemStatus.Placed);
                if (!inPossession)
                {
                    string originLoc = spec.AllowedLocations != null && spec.AllowedLocations.Length > 0 ? spec.AllowedLocations[0] : "LOC03";
                    SaveCheckpoint(() => casework.AcquireItemAsync(stowDefId, originLoc), () =>
                    {
                        scene.atmosphere?.From("bagZip", player.Eye.transform.position + player.Eye.transform.forward * 0.3f, 0.50f);
                        handPresenter?.SyncState(State, scene, hideViewModel: true);
                        ui.Caption($"Đã cất {spec.Title} vào ba lô.", 3.2f, aboveModal: true);
                        ShowStandaloneControls();
                    });
                }
                else
                {
                    bool eq = existing.status == BackpackItemStatus.Equipped;
                    SaveCheckpoint(() => casework.EquipItemAsync(eq ? "" : stowDefId), () =>
                    {
                        if (!eq) EnforceHandRulesForEquipped(stowDefId);
                        handPresenter?.SyncState(State, scene, hideViewModel: false);
                        if (!eq) Finish();
                        else ShowStandaloneControls();
                    });
                }
            }

            void ShowStandaloneControls()
            {
                bool back = inspector.ShowingBack;
                var chips = new List<ActionChoice>();
                if (canStowLayerB)
                {
                    var existing = InventoryService.FindByDef(State, stowDefId);
                    bool inPossession = existing != null && existing.status is (BackpackItemStatus.InBag or BackpackItemStatus.Equipped or BackpackItemStatus.Placed);
                    chips.Add(new ActionChoice(
                        !inPossession ? "Cất vào ba lô [G]" : (existing.status == BackpackItemStatus.Equipped ? "Cất khỏi tay [G]" : "Cầm ra tay [G]"),
                        ToggleStowFromStandalone));
                }
                if (afterRead != null) chips.Add(new ActionChoice(signLabel, afterRead));
                chips.Add(new ActionChoice("Chữ lớn [L]", ShowLargePrint));
                chips.Add(new ActionChoice("Đóng [Esc]", Finish));

                var sbHint = new StringBuilder("Kéo xoay · Cuộn thu phóng");
                if (backTex != null) sbHint.Append(" · Chuột phải / Space lật");
                if (back && inspector.HasRakingIndent) sbHint.Append(" · Nghiêng đón sáng [T]");
                if (!back && CanMarkF101Document(spec.Id)) sbHint.Append(" · Bấm điểm dấu để đánh dấu");
                sbHint.Append(" · Esc đóng");

                ui.ShowStandaloneOverlay(
                    sbHint.ToString(),
                    Finish,
                    onClose: () => inspector?.Close(),
                    microChips: chips.ToArray(),
                    onLargePrintKey: ShowLargePrint,
                    onSecondaryKey: canStowLayerB ? ToggleStowFromStandalone : null);
            }

            void ShowPhysical(Vector3? from)
            {
                Texture indentNormal = spec.Id == ObservationRegistry.Bed4Card ? Image("ObsCard_Back_Indent_Normal")
                    : spec.Id == ObservationRegistry.F101Sheet ? Image("F101_Back_Indent_Normal") : null;
                Texture indentMask = spec.Id == ObservationRegistry.Bed4Card ? Image("ObsCard_Back_Indent_Mask")
                    : spec.Id == ObservationRegistry.F101Sheet ? Image("F101_Back_Indent_Mask") : null;

                inspector.Open(
                    null,
                    frontTex,
                    (float)frontTex.width / Mathf.Max(1, frontTex.height),
                    ActiveVolume(),
                    backTexture: backTex,
                    detailTargets: details,
                    onFlip: back =>
                    {
                        ShowStandaloneControls();
                        if (back)
                            SaveCheckpoint(() => casework.MarkObservationDetailAsync(spec.Id, "BACK", flippedBack: true),
                                () => examined = true);
                    },
                    onDetail: detailId =>
                    {
                        int index = inspector.ActiveDetailIndex;
                        SaveCheckpoint(() => casework.MarkObservationDetailAsync(spec.Id, detailId), () =>
                        {
                            examined = true;
                            if (index >= 0 && index < details.Length)
                            {
                                string detailNote = ObservationDetailText(spec, details[index], index);
                                if (!string.IsNullOrEmpty(detailNote))
                                    ui.Caption(detailNote, 4.2f, aboveModal: true);
                            }
                        });
                    },
                    observationId: spec.Id,
                    backIndentNormal: indentNormal,
                    backIndentMask: indentMask,
                    onRakingReveal: () =>
                    {
                        SaveCheckpoint(() => casework.MarkObservationDetailAsync(spec.Id, CorroborationService.RakingDetailId, flippedBack: true), () =>
                        {
                            examined = true;
                            string rakingCopy = ObservationRakingText(spec.Id);
                            if (!string.IsNullOrEmpty(rakingCopy))
                                ui.Caption(rakingCopy, 5.5f, true, aboveModal: true);
                        });
                    },
                    source: from,
                    annotationFields: CanMarkF101Document(spec.Id) ? AnnotationFields(spec.Id) : null,
                    markedField: State.f101Annotations.MarkedHotspot(spec.Id),
                    onMark: field => SaveCheckpoint(() => casework.ToggleF101MarkAsync(spec.Id, field), () =>
                    {
                        string nowMarked = State.f101Annotations.MarkedHotspot(spec.Id);
                        inspector.SetMarkedField(nowMarked);
                        ui.Caption(string.IsNullOrEmpty(nowMarked) ? "Đã bỏ đánh dấu trên giấy." : "Đã đánh dấu bằng bút bi.", 2.6f, aboveModal: true);
                    }),
                    liftSheet: afterRead != null ? scene.f101WallRenderer : null,
                    standaloneCenter: true);
                ShowStandaloneControls();
            }

            if (physicalView)
            {
                scene.atmosphere?.From("paper", player.Feet + player.transform.forward * 0.5f + Vector3.up);
                ShowPhysical(origin);
            }
            else ShowLargePrint();
        }

        private static string ObservationDescription(string id) => id switch
        {
            ObservationRegistry.F101Sheet => "Một phiếu in sẵn kẹp trên bảng bàn giao.",
            ObservationRegistry.Bed4Card => "Một tấm thẻ giấy treo ở đầu giường.",
            ObservationRegistry.WardOverflowNotice => "Một tờ thông báo dán trên bảng tin nhân viên.",
            ObservationRegistry.ShiftGuide => "Một bản trích quy chế lưu ở bàn điều dưỡng.",
            Ch01FieldObjects.Calendar => "Hai lá lịch vẫn chung một ghim sắt.",
            _ => null
        };

        private static InspectDetailTarget[] BuildDetailTargetsFor(string obsId) => obsId switch
        {
            Ch01FieldObjects.Calendar => new[]
            {
                new InspectDetailTarget("CALENDAR_MARGIN", "Mép tờ 17", new Vector2(0f, -.05f), .275f, true)
            },
            ObservationRegistry.F101Sheet => new[]
            {
                new InspectDetailTarget(F101Annotations.Table, "Bảng kê", new Vector2(0.01f, 0.02f), 0.27f, false),
                new InspectDetailTarget(F101Annotations.Zero, "Ô tổng hợp", new Vector2(0.01f, -0.04f), 0.25f, false),
                new InspectDetailTarget("F101_BACK", "Ghi chú bút chì", new Vector2(0.0f, 0.02f), 0.28f, true)
            },
            ObservationRegistry.Bed4Card => new[]
            {
                new InspectDetailTarget(F101Annotations.CardStatus, "Mục tình trạng", new Vector2(0.02f, -0.02f), 0.26f, false),
                new InspectDetailTarget(F101Annotations.Receiver, "Ô chữ ký", new Vector2(0.01f, -0.08f), 0.25f, false),
                new InspectDetailTarget("OBS101B_BACK", "Ghi chú bút chì", new Vector2(0.0f, 0.02f), 0.28f, true)
            },
            ObservationRegistry.Bed2Transfer => new[]
            {
                new InspectDetailTarget("OBS101C_DEST", "Điểm đến Khoa Nội B & giờ 19g20", new Vector2(0.0f, 0.03f), 0.27f, false),
                new InspectDetailTarget("OBS101C_SIGNS", "Đủ 2 chữ ký giao–nhận & dấu đỏ", new Vector2(0.0f, -0.07f), 0.26f, false),
                new InspectDetailTarget("OBS101C_BACK", "Mặt sau xác nhận nhập buồng", new Vector2(0.0f, 0.02f), 0.28f, true)
            },
            ObservationRegistry.Bed3Meds => new[]
            {
                new InspectDetailTarget("OBS101D_LOG", "Lịch thuốc 15–17/11 đã ký phát", new Vector2(0.0f, 0.01f), 0.27f, false),
                new InspectDetailTarget("OBS101D_CLOSED", "Dấu khóa phiếu xuất viện 10g15", new Vector2(0.0f, -0.07f), 0.26f, false)
            },
            ObservationRegistry.ShiftGuide => new[]
            {
                new InspectDetailTarget("SHIFT_RULE2", "Mục 2", new Vector2(0.0f, 0.02f), 0.27f, false),
                new InspectDetailTarget("SHIFT_RULE3", "Mục 3", new Vector2(0.0f, -0.05f), 0.26f, false),
                new InspectDetailTarget("SHIFT_BACK", "Giấy ghi chú", new Vector2(0.0f, 0.02f), 0.28f, true)
            },
            _ => Array.Empty<InspectDetailTarget>()
        };

        private static string BuildFullObservationBody(ObservationSpec spec, ObservationRecord rec)
        {
            var sb = new StringBuilder();
            sb.Append(spec.FactSummary);
            if (rec != null && rec.flippedBack)
                sb.Append("\n\n✓ Đã kiểm tra mặt sau tài liệu.");
            return sb.ToString();
        }

        private static string BuildLargePrintTranscript(ObservationSpec spec, bool readRaking)
        {
            var sb = new StringBuilder();
            sb.Append("NGUỒN: ").Append(spec.ProvenanceLabel).Append("  ·  ").Append(ObservationRegistry.CategoryLabel(spec.Category)).Append("\n\n");
            string back = ObservationBackText(spec.Id);
            if (ObservationDescription(spec.Id) != null)
            {
                sb.Append("MẶT TRƯỚC\n").Append(spec.FactSummary);
                if (spec.Id == ObservationRegistry.F101Sheet)
                    sb.Append("\nMực tím bên lề   “").Append(DiegeticAn02Surface.LanMargin).Append('”');
                var targets = BuildDetailTargetsFor(spec.Id);
                for (int i = 0; i < targets.Length; i++)
                    if (!targets[i].OnBackSide) sb.Append("\n\n").Append(ObservationDetailText(spec, targets[i], i));
                if (spec.Id == ObservationRegistry.WardOverflowNotice)
                    sb.Append("\n\nGhi thêm: Tối 17/11 có kê tạm giường 4. Sáng 18/11 đã đẩy vào kho?");
                if (spec.Id == ObservationRegistry.ShiftGuide)
                    sb.Append("\n\nMục 4: Giữ chữ ký cũ và bản chụp xác nhận ban đầu. Ghi rõ mỗi lần sửa.");
                if (back != null) sb.Append("\n\nMẶT SAU\n").Append(back);
                if (readRaking && ObservationRakingText(spec.Id) is string raking)
                    sb.Append("\n\nVẾT HẰN BÚT BI (SOI NGHIÊNG ÁNH SÁNG)\n").Append(raking);
                return sb.ToString();
            }
            sb.Append("NỘI DUNG CHÍNH:\n").Append(spec.FactSummary).Append("\n\n");
            if (!string.IsNullOrEmpty(back)) sb.Append("MẶT SAU\n").Append(back).Append("\n\n");
            sb.Append("PHÂN TÍCH:\n").Append(spec.InterpretationNote);
            if (spec.DetailLabels != null && spec.DetailLabels.Length > 0)
            {
                sb.Append("\n\nCHI TIẾT ĐÁNG CHÚ Ý TRÊN TÀI LIỆU:");
                for (int i = 0; i < spec.DetailLabels.Length; i++)
                    sb.Append("\n• ").Append(spec.DetailLabels[i]);
            }
            return sb.ToString();
        }

        private static string ObservationRakingText(string id) => id switch
        {
            ObservationRegistry.Bed4Card =>
                "Vết hằn bút bi từ tờ giấy phía trên: «03g17 · CHƯA CHỐT SỔ» và «CHƯA CÓ NGƯỜI NHẬN — ĐỂ LẠI THẺ».",
            ObservationRegistry.F101Sheet =>
                "Dưới ánh sáng nghiêng hiện dòng bút bi bị ấn đè ở mặt sau: «GIƯỜNG 04 — CHƯA CHỐT SỔ / GẠCH BỎ MỤC TẠM → GHI TRÒN: 0 / 03g17 · CHƯA CHỐT BÀN GIAO».",
            _ => null
        };

        private static string ObservationDetailText(ObservationSpec spec, InspectDetailTarget target, int index)
        {
            if (target.OnBackSide) return ObservationBackText(spec.Id);
            return target.Id switch
            {
                "F101_TABLE" => "01 đã xuất viện, dọn giường ngày 16/11. 02 chuyển Nội B lúc 19g20, đủ hai chữ ký. 03 xuất viện lúc 10g15, khóa phiếu thuốc ngày 17/11.",
                F101Annotations.Zero => "Số bệnh nhân chưa bàn giao: 0 (Không còn tồn đọng).",
                "SHIFT_RULE2" => "Mục 2: Phiếu chuyển hoàn tất cần đủ chữ ký giao và nhận, cùng dấu ĐÃ BÀN GIAO. Thiếu một chữ ký thì phiếu chưa khép.",
                "SHIFT_RULE3" => "Mục 3: Nếu chưa rõ người bệnh đi đâu, ghi nhận chưa đủ căn cứ hoặc có sai lệch cần đối chiếu. Giữ lại dấu vết gốc.",
                _ => spec.DetailLabels[index]
            };
        }

        private static string ObservationBackText(string id) => id switch
        {
            ObservationRegistry.F101Sheet =>
                "Ghi chú bút chì: Đã kiểm đủ ba giường cố định. Chưa thấy phiếu chốt cho giường tạm ở quầy.",
            ObservationRegistry.Bed4Card =>
                "Ghi chú bút chì: Giường 4 kê tạm tối 17/11 cho ca khám sốt. Phần ghi nơi chuyển bị nhòe.",
            ObservationRegistry.Bed2Transfer =>
                "Đã đối chiếu sổ trực tầng 2 lúc 19g30 ngày 17/11. Giường 2 đã thay ga sạch và sẵn sàng. Thủ tục đủ chữ ký hai bên.",
            ObservationRegistry.Bed3Meds =>
                "Bệnh nhân xuất viện lúc 10g15 ngày 17/11/2005. Chăn và ga đã nộp lại tủ đồ vải tầng trệt. Tủ đầu giường trống.",
            ObservationRegistry.ShiftGuide =>
                "Giấy kẹp của Lan: «Phòng 101 cuối ca nhớ kiểm lại đủ các thẻ đầu giường trước khi chốt bản tổng hợp bàn giao.»",
            Ch01FieldObjects.Calendar =>
                "Thứ Năm, 17/11/2005. Hai dòng bút bi ở lề: Rửa cốc sau khi chốt ca. Treo lại chìa tủ ở móc cũ.",
            _ => null
        };

        private void ShowObservedDocument(string title, string copy, string imageId)
        {
            scene.atmosphere?.From("paper", player.Feet + player.transform.forward * 0.5f + Vector3.up);
            var tex = Image(imageId);
            string heading = State.layer == Reality.B ? "QUAN SÁT CA TRỰC" : "QUAN SÁT TẠI HIỆN TRƯỜNG";
            void ShowLarge()
            {
                inspector?.Close();
                ui.Show(heading, title, copy, new[]
                {
                    new ActionChoice("Quay lại bản 3D", () => ShowObservedDocument(title, copy, imageId)),
                    new ActionChoice("Đóng", CloseModal)
                }, CloseModal, tex, largePrint: true);
            }
            if (tex != null && inspector != null && qaFolder == null)
            {
                inspector.Open(null, tex, (float)tex.width / tex.height, ActiveVolume(), standaloneCenter: true);
                ui.ShowStandaloneOverlay(
                    "Kéo xoay · Cuộn thu phóng · L chữ lớn · Esc đóng",
                    CloseModal,
                    onClose: () => inspector?.Close(),
                    microChips: new[] { new ActionChoice("Chữ lớn [L]", ShowLarge), new ActionChoice("Đóng [Esc]", CloseModal) },
                    onLargePrintKey: ShowLarge);
            }
            else
            {
                ui.Show(heading, title, copy,
                    new[] { new ActionChoice("Khép và trở lại", CloseModal) }, CloseModal, tex);
            }
        }

        private void Take3D(string id, string title, string copy, string imageId, string modelId, ActionChoice? readDetail = null)
        {
            var tex = Image(imageId);
            var tmpl = string.IsNullOrEmpty(modelId) ? null : scene.InspectTemplate(modelId);
            scene.atmosphere?.From("paper", player.Feet + player.transform.forward * 0.5f + Vector3.up);

            Action confirmTake = () => SaveEvidence(id, () =>
            {
                CloseModal();
                ui.Toast("ĐÃ THU THẬP VẬT CHỨNG", title + " đã được lưu vào hồ sơ.", 4.5f);
            });

            const string heading = "KHO GIƯỜNG 101";
            var reader = new List<ActionChoice>
            {
                new(State.Has(id) ? "Đã ghi nhận" : "Ghi vật chứng", confirmTake)
            };
            if (readDetail.HasValue) reader.Add(readDetail.Value);
            reader.Add(new ActionChoice("Quay lại", CloseModal));

            void ShowLargeTake()
            {
                inspector?.Close();
                ui.Show(heading, title, copy, reader.ToArray(), CloseModal, tex, largePrint: true);
            }

            if ((tmpl != null || tex != null) && inspector != null && qaFolder == null)
            {
                float aspect = tex != null ? (float)tex.width / tex.height : 1f;
                inspector.Open(tmpl, tex, aspect, ActiveVolume(), standaloneCenter: true);
                var chips = new List<ActionChoice>
                {
                    new(State.Has(id) ? "Đã ghi nhận" : "Thu thập [G]", confirmTake)
                };
                if (readDetail.HasValue) chips.Add(readDetail.Value);
                chips.Add(new ActionChoice("Chữ lớn [L]", ShowLargeTake));
                chips.Add(new ActionChoice("Đặt lại [Esc]", CloseModal));
                ui.ShowStandaloneOverlay(
                    "Kéo xoay · Cuộn thu phóng · G thu thập · L chữ lớn · Esc đặt lại",
                    CloseModal,
                    onClose: () => inspector?.Close(),
                    microChips: chips.ToArray(),
                    onLargePrintKey: ShowLargeTake,
                    onSecondaryKey: State.Has(id) ? null : confirmTake);
                return;
            }

            ui.Show(heading, title, copy, reader.ToArray(), CloseModal, tex);
        }

        private void Ch02ReadTransferNote()
        {
            if (State.chapter != "CH02" || State.layer != Reality.R || !State.Has("E12")) return;
            inspector?.Close();
            string line = LineAtBeat("CH02-D08", 1, "B04");
            voice?.RecordTranscriptOnly("CH02-D08", "Minh", line, "B04");
            ui.Show("PHIẾU CHUYỂN 101/4", "Dòng ghi chú bị gạch xóa",
                "Sốt 39,8°C sau đợt truyền AS-05 lần 4. Bé khóc hoảng loạn vì không nhớ tên mẹ, ôm chặt bức tranh mới chịu ngủ. " +
                "Không thể để bé dưới hầm thêm một đêm nào nữa.\n\nMinh · " + line,
                new[] { new ActionChoice("Quay lại phiếu chuyển", () => Use("TRANSFER")) }, CloseModal);
        }

        private void SaveEvidence(string id, Action committed) =>
            SaveCheckpoint(() => casework.TakeAsync(id), committed, closeOnFailure: true);

        private void SaveCheckpoint(Func<System.Threading.Tasks.Task<CommitResult>> save, Action committed = null,
            bool closeOnFailure = false, Action onFailure = null)
        {
            if (!busy) StartCoroutine(WaitForCheckpoint(save, committed, closeOnFailure, onFailure));
        }

        private IEnumerator WaitForCheckpoint(Func<System.Threading.Tasks.Task<CommitResult>> save, Action committed,
            bool closeOnFailure, Action onFailure)
        {
            busy = true;
            ui.ModalInputBlocked = true;
            RefreshControls();
            while (savingDialogue) yield return null;
            System.Threading.Tasks.Task<CommitResult> pending;
            try
            {
                pending = save();
                while (!pending.IsCompleted) yield return null;
            }
            finally
            {
                ui.ModalInputBlocked = false;
                busy = false;
                RefreshControls();
            }
            if (pending.IsFaulted)
            {
                Debug.LogException(pending.Exception);
                if (closeOnFailure) CloseModal();
                Report(CommitResult.SaveUnavailable);
                onFailure?.Invoke();
            }
            else
            {
                var result = pending.GetAwaiter().GetResult();
                if (result != CommitResult.Applied && closeOnFailure) CloseModal();
                if (Report(result)) committed?.Invoke();
                else onFailure?.Invoke();
            }
        }

        private bool CanMarkF101Document(string id) => casework.CanRevise &&
            id is (ObservationRegistry.F101Sheet or ObservationRegistry.Bed4Card) &&
            HypothesisService.HasExaminedInLayerB(State, id);

        private static string AnnotationLabel(string id) => id switch
        {
            F101Annotations.Table => "Bảng kê giường 01–03",
            F101Annotations.Zero => "Tổng hợp: 0 (Không còn tồn đọng)",
            F101Annotations.CardStatus => "Tình trạng: Chưa bàn giao",
            F101Annotations.Receiver => "Người nhận bàn giao: ô ký nhận trống",
            _ => ""
        };

        private static InspectAnnotationField[] AnnotationFields(string id) =>
            id == ObservationRegistry.F101Sheet
                ? new[]
                {
                    PaperField(F101Annotations.Table, 110, 394, 844, 256),
                    PaperField(F101Annotations.Zero, 110, 684, 844, 132)
                }
                : new[]
                {
                    PaperField(F101Annotations.CardStatus, 112, 622, 840, 162),
                    PaperField(F101Annotations.Receiver, 536, 816, 416, 215)
                };

        private static InspectAnnotationField PaperField(string id, int x, int y, int width, int height) =>
            new(id, new Rect(x / 1024f, 1f - (y + height) / 1360f, width / 1024f, height / 1360f));

        private IEnumerator PlayF101Signature(FormStatus choice, int revision)
        {
            if (State.layer != Reality.B) yield break;

            f101SignatureRevision = revision;
            ui.Prompt(null);
            bool SameSignature() => live && State.layer == Reality.B &&
                State.f101.revision == revision && State.f101.current == choice;

            try
            {
                yield return new WaitForSecondsRealtime(1.45f);
                while (SameSignature() && (ui.IsModal || busy || voice?.IsSpeaking == true))
                    yield return null;
                if (!SameSignature()) yield break;

                // Keep the room response ahead of PA and corridor dialogue even when Minh walks away immediately.
                if (dreadDirector?.TryPlayF101Reaction() == true)
                    yield return new WaitForSecondsRealtime(2.1f);
                // A brief return to the bag or the save triggered by looking at the bay
                // must not swallow the announcement. A newer revision cancels this one.
                while (SameSignature() && (ui.IsModal || busy || voice?.IsSpeaking == true))
                    yield return null;
                if (!SameSignature()) yield break;

                string paId = choice == FormStatus.Affirmed ? "CH01-PA01" : choice == FormStatus.Unverified ? "CH01-PA02" : "CH01-PA03";
                string reactionId = choice == FormStatus.Affirmed ? "CH01-D10"
                    : choice == FormStatus.Unverified ? "CH01-D11" : "CH01-D12";
                Vector3 paPosition = scene.PaSpeakerAnchor != null ? scene.PaSpeakerAnchor.transform.position : new Vector3(5.5f, 2.6f, 3.35f);
                scene.atmosphere?.From("paStatic", paPosition, choice == FormStatus.Affirmed ? 0.20f : 0.46f);
                string direction = scene.atmosphere?.DirectionTo(paPosition) ?? "ngoài cửa phòng 101";
                voice?.Speak(paId, "Loa hành lang", Line(paId), scene.PaSpeakerAnchor,
                    directionalPrefix: $"[{direction}]",
                    onComplete: completed =>
                    {
                        if (completed && SameSignature()) PresentLine(reactionId);
                    });
            }
            finally
            {
                if (f101SignatureRevision == revision) f101SignatureRevision = 0;
            }
        }

        private void PhysicalContradiction()
        {
            var missing = casework.MissingPhysicalObservations();
            if (State.Has("E12"))
            {
                ui.Caption("Tủ sắt đã lăn sang bên. Kiểm tra hồ sơ trong kho.", 4, true);
                return;
            }
            ui.Show("GIƯỜNG THỨ TƯ · PHÒNG 101", "Đặt bản kê cạnh dấu vết",
                missing ?? "Bản kê có ba dòng. Bốn ổ cắm và dấu bánh có vị trí thứ tư. Chọn cách đọc và đẩy tủ kiểm tra kho.",
                new[]
                {
                    new ActionChoice("Có một chỗ kê chưa ghi trong bản kê — Đẩy tủ kho", () =>
                    {
                        CloseModal();
                        bool smooth = scene.smoothPresentation;
                        SaveCheckpoint(async () =>
                        {
                            scene.smoothPresentation = false;
                            try { return await casework.SolvePz01Async(player.Feet); }
                            finally { scene.smoothPresentation = smooth; }
                        }, () =>
                        {
                            if (scene.interactables != null && scene.cabinet != null)
                            {
                                scene.cabinet.localPosition = scene.cabinetClosed;
                                scene.interactables.MoveCabinet(scene.cabinetOpen, !smooth, scene.atmosphere);
                            }
                            ui.Toast("ĐÃ MỞ LỐI VÀO KHO 101", "Tủ sắt đang lăn khỏi cửa kho giường. Bên trong còn khung giường tháo rời và tủ khô.", 5.5f);
                        });
                    }, missing == null),
                    new ActionChoice("Bản kê 3 giường đã đủ — vết bánh chỉ là đồ cũ đẩy ra kho", () =>
                    {
                        scene.atmosphere?.From("paperFlip", player.Feet + Vector3.up, 0.45f);
                        ui.Caption("Cả bốn ổ cắm đầu giường trên tường đều được đánh số liên tiếp 1–4, và vết bánh kéo thẳng từ đúng hốc số 4 về cửa kho. Hãy xem lại đối chiếu.", 5.2f, true, aboveModal: true);
                        PhysicalContradiction();
                    }, missing == null),
                    new ActionChoice("Quay lại kiểm tra", CloseModal)
                }, CloseModal, Image("BedList"));
        }

        private void Identify()
        {
            string missing = !State.Has("E12") ? "Đối chiếu các dấu vật lý để tiếp cận kho 101."
                : !EvidenceRegistry.HaveFragments(State) ? "Tìm đủ ba mảnh tranh ở tủ khô trong kho."
                : !State.Has(EvidenceRegistry.Drawing) ? "Ghép ba mép giấy trước khi đối chiếu."
                : !State.Has(EvidenceRegistry.Wristband) ? "Còn thiếu vòng cũ có mã C01."
                : !State.Has(EvidenceRegistry.Transfer) ? "Còn thiếu phiếu chuyển từ bàn trực."
                : State.layer != Reality.R ? "Trở về hiện trường 2012 để xác thực vật chứng."
                : null;
            var choices = new List<ActionChoice>();
            if (EvidenceRegistry.HaveFragments(State) && !State.Has(EvidenceRegistry.Drawing))
                choices.Add(new ActionChoice("Ghép tranh theo đường mép", () => SaveEvidence(EvidenceRegistry.Drawing, Identify), State.layer == Reality.R));
            if (missing == null && !GateService.G02(State))
                choices.Add(new ActionChoice("Đối chiếu An · 101/4 → C01", () =>
                {
                    CloseModal();
                    SaveCheckpoint(() => casework.VerifyAnAsync(player.Feet), () =>
                    {
                        horrorDirector?.TriggerEmotionalStillness("EMPATHY_CH02_AN_VERIFIED", 9.5f, playSorrowResonance: true);
                        scene.atmosphere?.From("doorCreak", new Vector3(4f, 1.5f, 16f));
                        anDirector?.PlayPostVerifyVignette(Line("CH02-D03"), Options.reduceMotion);
                        ui.Toast("CỬA CẤP CỨU ĐÃ MỞ", "Minh · " + Line("CH02-D04") + " (Có thể đi hành lang chính hoặc hành lang nhân viên.)", 6.5f);
                        voice?.RecordTranscriptOnly("CH02-D04", "Minh", Line("CH02-D04"));
                    });
                }));
            choices.Add(new ActionChoice("Trở lại bảng kẹp", Anchor));
            ui.Show("HỒ SƠ TRONG KHO 101", "Bức tranh của An", missing ??
                "Tranh ghi lại một cánh cửa có khóa. Vòng cũ ghi C01. Phiếu chuyển ghi An, khám sốt tạm ở 101/4 ngày 17/11/2005, rồi chuyển lại Khu C.",
                choices.ToArray(), Anchor, State.Has(EvidenceRegistry.Drawing) ? Image("Drawing") : null);
        }

        private List<ObservationSpec> CollectObservedDocuments()
        {
            var docs = new List<ObservationSpec>();
            var all = ObservationRegistry.All;
            for (int i = 0; i < all.Count; i++)
                if (all[i].IsDocument && JournalNote.HasSource(State, all[i].Id))
                    docs.Add(all[i]);
            return docs;
        }

        private void TranscriptPage()
        {
            var sb = new StringBuilder();
            if (voice == null || voice.Transcript.Count == 0)
                sb.Append("Chưa có lời thoại nào được ghi nhận trong lượt này.");
            else
            {
                foreach (var entry in voice.Transcript)
                    sb.Append(entry.Speaker).Append("\n").Append(entry.Text).Append("\n\n");
            }
            bool usePocketNoteReturn = !IsJournalAllowedOnAn01;
            Action back = usePocketNoteReturn ? () => OpenPocketNote(false) : Journal;
            string backLabel = usePocketNoteReturn ? "Quay lại sổ tay nhỏ" : "Quay lại sổ trực";
            ui.Show("BẢN GHI HỘI THOẠI", "Lời thoại đã nghe", sb.ToString().TrimEnd(),
                new[] { new ActionChoice(backLabel, back), new ActionChoice("Đóng", CloseModal) }, back);
        }

        private void EndOfVisit()
        {
            var r = State.f101;
            ui.Show("SỔ GIAO CA CẤP CỨU", "Hồ sơ C01 · Phòng 101",
                "Đã xác thực Bé An từ bản lưu 101/4, vòng tay C01 và phiếu chuyển nội bộ ngày 17/11/2005. Vị trí tìm thấy An ở khu sau vẫn để ngỏ cho phần tiếp theo.\n\n" +
                $"• Quyết định F101 hiện tại: {Status(r.current)} (lần đầu: {Status(r.firstDecision)}, số lần sửa: {r.revision})\n" +
                $"• Sai lệch tại khu phòng 101: {FormService.Distortion(State, "LOC03")}\n" +
                $"• Vật chứng thực thể đã lưu: {State.evidence.Count} mục · Sự kiện Cấp cứu: {(State.Happened("CH02-T06") ? "Đã thoát khỏi Kẻ giữ cửa" : "Đã vào khu Cấp cứu")}\n\n" +
                "Phiếu 101, lịch sử sửa phiếu và toàn bộ vật chứng đã được giữ nguyên trong bản lưu.",
                new[]
                {
                    new ActionChoice("Mở lối lên khu B", () =>
                    {
                        CloseModal();
                        StartCoroutine(EnterCh03ArchiveWingAsync());
                    }),
                    new ActionChoice("Ở lại khám phá", CloseModal),
                    new ActionChoice("Về màn hình đầu", MainMenu)
                }, CloseModal);
        }

        private IEnumerator EnterCh03ArchiveWingAsync()
        {
            if (busy || State.chapter != "CH02") yield break;
            CloseModal();
            busy = true;
            RefreshControls();
            while (streaming) yield return null;
            if (scene.IsAdditiveMode) yield return scene.LoadZoneAsync(RegionStreamer.Upper);
            busy = false;
            TransitionAsync(() => casework.BeginCh03Async(player.Feet), false, () =>
                ui.ShowChapterCard("CHƯƠNG 03", "NHỮNG CÁI TÊN BỊ XÓA", 4.6f));
        }

        private const string RegisterRows =
            "C01     101/4     Đã chuyển  ·  Tranh hai cửa / vòng tay\n" +
            "····     B/2         Phiếu giữ đồ K-02  ·  Tay áo len rộng hơn một mũi\n" +
            "C03 (Radio) · C04 (Nhẫn bạc) · C05 (Dép buộc chỉ xanh)\n" +
            "C06 (Vở gấp mép) · C07 (Đồng hồ nhanh 5p) · C08 (Cassette)\n" +
            "C09 (Hạt rau) · C10 (Phong bì còn niêm) · C11 (Gương tròn)\n" +
            "C12     C/12       [thiếu niên ~15–16t, góc tên bị xé] · Dấu chìa";

        private const string RegisterNotes =
            "SỔ RIÊNG CỦA LAN · KHU C (10–11/2005)\n" +
            "Mười hai dòng mã chia ba nhóm đầu vào: nhóm tài trợ miễn phí, nhóm chuyển diện “điều trị sang chấn” và ba ca đặc biệt. " +
            "C01–C11 có đồ cá nhân để đối chiếu; C12 thiếu góc ghi tên, chỉ còn dấu chìa cạnh mã.\n\n" +
            "• C02 xin cứ để tay áo len rộng hơn một mũi cho cháu mặc qua mùa sau.\n" +
            "• C05 đêm nào cũng xoay mũi dép buộc chỉ xanh ra cửa.\n" +
            "• C10 nhờ nếu có người nhà thì trả lại phong bì thư còn niêm.\n" +
            "• Ghi chú của Lan: nhiều ca bắt đầu quên tên người quen sau các lần truyền AS-05; " +
            "các ca cưỡng chế dễ sốc hoặc rò rỉ ký ức khi cầm vật neo. Mỗi người khác nhau.\n\n" +
            RegisterRows;

        private void Ch03ReadRegister()
        {
            bool saved = State.Has(EvidenceRegistry.PatientRegister);
            var choices = new List<ActionChoice>();
            if (!saved)
            {
                choices.Add(new ActionChoice("Chép sổ vào nhật ký", () =>
                    SaveCheckpoint(() => casework.TakeCh03EvidenceAsync(EvidenceRegistry.PatientRegister, "LOC07"), () =>
                    {
                        CloseModal();
                        PresentLine("CH03-D01");
                    })));
            }
            choices.Add(new ActionChoice(saved ? "Đóng sổ (đã lưu E03)" : "Đặt sổ xuống", CloseModal));

            var tmpl = scene != null ? scene.InspectTemplate("E03_LEDGER") : null;
            if (tmpl != null && inspector != null)
            {
                scene.atmosphere?.From("paperFlip", player.Feet + Vector3.up, 0.48f);
                inspector.Open(tmpl, null, 1.32f, ActiveVolume(), observationId: "E03_LEDGER",
                    standaloneCenter: false, initialModelEuler: new Vector3(-64f, 12f, 0f));
                ui.ShowInspectSidebar("SỔ ĐĂNG KÝ E03 · SỔ RIÊNG CỦA LAN", "Mười hai mã bệnh nhân và đồ cá nhân",
                    RegisterNotes, choices.ToArray(), CloseModal, onClose: () => inspector?.Close(),
                    inspectHint: "Kéo chuột hoặc WASD xoay sổ E03 · Cuộn chuột thu phóng");
                return;
            }
            ui.Show("SỔ ĐĂNG KÝ E03 · SỔ RIÊNG CỦA LAN", "Mười hai mã bệnh nhân và đồ cá nhân", RegisterNotes,
                choices.ToArray(), CloseModal);
        }

        private void Ch03ArchiveAnchor()
        {
            bool solved = GateService.G03(State);
            bool registered = State.Has(EvidenceRegistry.PatientRegister);
            bool hasNote = State.Has(EvidenceRegistry.C02CareNote);
            bool hasBag = State.Has(EvidenceRegistry.C02YarnBag);
            var copy = new StringBuilder();
            copy.AppendLine(registered ? RegisterRows : "Sổ E03 đặt trên giá đọc trong kho tầng 3.");
            copy.AppendLine(hasNote ? "\nGhi chú · B/2. Giữ khăn len đan dở trong túi có thẻ K-02." : "\nTìm mảnh ghi chú kẹp sợi len ở bàn đọc.");
            copy.AppendLine(hasBag ? "Túi vải · Thẻ K-02 buộc vào quai. Trong túi còn khăn len đỏ." : "Kiểm tra túi vải ở kệ 2.");
            if (solved)
            {
                copy.AppendLine(State.PatientIdentityVerified("C02")
                    ? "\nTrạng thái C02: Đã xác nhận tồn tại & đã xác thực danh tính tùy chọn (Bà Lành)."
                    : "\nTrạng thái C02: Đã xác nhận sự tồn tại — Cửa G03 đã mở. (Thư tùy chọn ở kệ trên có thể đối chiếu sau.)");
            }
            if (!solved && PuzzleService.ShouldShowFieldHint(State, "CH03-PU01"))
                copy.AppendLine("\nGợi ý: Đối chiếu đồng thời ghi chú B/2 với thẻ K-02 buộc ở quai túi len đỏ, rồi đọc thứ tự mã bị cạo giữa C01 và C03.");
            var choices = new List<ActionChoice>();
            if (!solved && registered && hasNote && hasBag)
            {
                void Attempt(string code, bool paired) =>
                    SaveCheckpoint(() => casework.AttemptCh03Pu01Async(code, paired, player.Feet), () =>
                    {
                        if (GateService.G03(State))
                        {
                            PresentLine("CH03-D02");
                            ui.Toast("ĐÃ GHI NHẬN C02 · G03 MỞ", Line("CH03-D06"), 5.5f);
                        }
                        else ui.Caption("Mã/chi tiết chăm sóc chưa khớp.", 4f, true);
                        Ch03ArchiveAnchor();
                    });

                choices.Add(new ActionChoice("Ghi nhận C02 · Khớp ghi chú B/2 & túi K-02", () => Attempt("C02", true)));
                choices.Add(new ActionChoice("Chỉ chép mã C02 (chưa ghép thẻ K-02)", () => Attempt("C02", false)));
                choices.Add(new ActionChoice("Ghi nhận C03 · Khớp ghi chú B/2 & túi K-02", () => Attempt("C03", true)));
                choices.Add(new ActionChoice("Ghi nhận C12 · Khớp ghi chú B/2 & túi K-02", () => Attempt("C12", true)));
            }
            if (solved && State.chapter == "CH03")
                choices.Add(new ActionChoice("Xem ký ức trên chiếc ghế", StartKnittingMemory));
            choices.Add(new ActionChoice("Đặt sổ xuống", CloseModal));
            ui.Show("KHO HỒ SƠ · TẦNG 3", solved ? "Vị trí người bệnh C02 đã được ghi nhận" : "Đối chiếu dòng bị xóa và thẻ giữ đồ",
                copy.ToString(), choices.ToArray(), CloseModal);
        }

        private void StartKnittingMemory()
        {
            CloseModal();
            TransitionAsync(() => casework.SwitchMemoryVignetteAn03Async(player.Feet), true, () =>
            {
                bool named = State.PatientIdentityVerified("C02");
                string caption = named ? Line("CH03-D03") : "[Tiếng kim đan. Chiếc khăn len đỏ vẫn vắt trên ghế cạnh cửa sổ.]";
                ui.Show("KÝ ỨC · KHO HỒ SƠ (LỚP M)", named ? "C02 — Bà Lành" : "Chiếc ghế cạnh cửa sổ",
                    caption + "\n\n(Lớp ký ức không tạo vật chứng có thể mang ra khỏi hiện trường.)",
                    new[] { new ActionChoice("Trở về kho hồ sơ", EndKnittingMemory) }, EndKnittingMemory);
                if (named) voice?.Speak("CH03-D03", "Bà Lành", caption, directionalPrefix: "[Tiếng kim đan]");
                else
                {
                    scene.atmosphere?.From("curtainSlide", scene.Pad("AN03").position, .4f);
                    if (Options.captions) ui.Caption("[Tiếng kim đan lách cách · cạnh ghế bên cửa sổ]", 3.8f);
                }
            });
        }

        private void EndKnittingMemory()
        {
            voice?.StopCurrent();
            CloseModal();
            TransitionAsync(() => casework.SwitchMemoryVignetteAn03Async(player.Feet), true);
        }

        private void Ch03InspectKnittingBag()
        {
            bool saved = State.Has(EvidenceRegistry.C02YarnBag);
            var choices = new List<ActionChoice>();
            if (!saved)
                choices.Add(new ActionChoice("Ghi lại thẻ và vật trong túi", () =>
                    SaveCheckpoint(() => casework.TakeCh03EvidenceAsync(EvidenceRegistry.C02YarnBag, "LOC07"), CloseModal)));
            choices.Add(new ActionChoice(saved ? "Đóng (đã ghi túi K-02)" : "Đặt lại", CloseModal));
            string bagBody = "Trên quai túi có thẻ K-02. Trong túi còn đôi kim tre và một đoạn khăn len đỏ chưa đan xong — tay áo len được đan nới rộng thêm một mũi.";
            var tmpl = scene != null ? scene.InspectTemplate("C02_BAG") : null;
            if (tmpl != null && inspector != null)
            {
                scene.atmosphere?.From("clothRustle", player.Feet + Vector3.up, 0.42f);
                inspector.Open(tmpl, null, 1f, ActiveVolume(), observationId: "C02_BAG",
                    standaloneCenter: false, initialModelEuler: new Vector3(-16f, -24f, 0f));
                ui.ShowInspectSidebar("KỆ 2 · TÚI GIỮ ĐỒ K-02", "Túi vải đan dở",
                    bagBody, choices.ToArray(), CloseModal, onClose: () => inspector?.Close(),
                    inspectHint: "Kéo chuột hoặc WASD xoay túi vải K-02 · Cuộn chuột thu phóng");
                return;
            }
            ui.Show("KỆ 2", "Túi vải đan dở", bagBody, choices.ToArray(), CloseModal);
        }

        private void Ch03InspectOptionalIdentityLetter()
        {
            bool hasLetter = State.Has(EvidenceRegistry.C02DaughterLetter);
            bool c02Confirmed = State.PatientConfirmed("C02");
            bool c02Named = State.PatientIdentityVerified("C02");
            var copy = new StringBuilder();
            copy.AppendLine("Phong thư thăm bệnh kẹp ở ngăn trên, đề gửi bệnh nhân giường B/2 (người đan khăn len đỏ): “Bà Lành”.");
            copy.AppendLine("\nXác thực danh tính là nhánh đối chiếu bổ sung, tách biệt với điều kiện mở cửa khu lưu trữ và có thể quay lại kiểm tra ở chặng sau.");
            if (!c02Confirmed)
                copy.AppendLine("\nCần đối chiếu dòng bị xóa trên sổ E03 tại bàn đọc (AN03) trước khi gắn tên vào mã bệnh nhân.");
            else if (c02Named)
                copy.AppendLine("\nĐã xác thực danh tính tùy chọn: C02 — Bà Lành.");
            else if (PuzzleService.ShouldShowFieldHint(State, "CH03-PU02"))
                copy.AppendLine("\nGợi ý: Phong thư đề giường B/2 và khăn len đỏ — đối chiếu với mã có phiếu giữ đồ K-02 trên sổ E03.");

            var choices = new List<ActionChoice>();
            if (!hasLetter)
            {
                choices.Add(new ActionChoice("Thu thập phong thư thăm bệnh", () =>
                    SaveCheckpoint(() => casework.TakeCh03EvidenceAsync(EvidenceRegistry.C02DaughterLetter, "LOC07"),
                        Ch03InspectOptionalIdentityLetter)));
            }
            if (c02Confirmed && !c02Named)
            {
                void MatchOptional(string code) =>
                    SaveCheckpoint(async () =>
                    {
                        if (!State.Has(EvidenceRegistry.C02DaughterLetter))
                        {
                            var take = await casework.TakeCh03EvidenceAsync(EvidenceRegistry.C02DaughterLetter, "LOC07");
                            if (take != CommitResult.Applied) return take;
                        }
                        return await casework.AttemptCh03Pu02OptionalIdentityAsync(code);
                    }, () =>
                    {
                        if (State.PatientIdentityVerified("C02"))
                        {
                            ui.Toast("ĐÃ XÁC THỰC DANH TÍNH C02", "C02 — Bà Lành (Sự tồn tại và danh tính được lưu tách biệt).", 5f);
                            CloseModal();
                        }
                        else
                        {
                            ui.Caption("Phong thư giường B/2 không khớp mã này (C12 luôn giữ khuyết danh).", 4.5f, true);
                            Ch03InspectOptionalIdentityLetter();
                        }
                    });

                choices.Add(new ActionChoice("Đối chiếu thư & Ghi nhận danh tính C02: Bà Lành", () => MatchOptional("C02")));
                choices.Add(new ActionChoice("Gắn thư vào mã C03", () => MatchOptional("C03")));
                choices.Add(new ActionChoice("Gắn thư vào mã C12", () => MatchOptional("C12")));
            }
            choices.Add(new ActionChoice("Đóng", CloseModal));
            ui.Show("HỒ SƠ BỔ SUNG  /  THƯ THĂM BỆNH", "Phong thư thăm bệnh ở ngăn trên",
                copy.ToString(), choices.ToArray(), CloseModal);
        }

        private void Ch03InspectAnonymousBoxC12()
        {
            var choices = new List<ActionChoice>();
            if (!State.Has(EvidenceRegistry.C12UnnamedBox))
            {
                choices.Add(new ActionChoice("Ghi nhận sự tồn tại C12 (Giữ nguyên khuyết danh)", () =>
                {
                    SaveCheckpoint(() => casework.TakeCh03EvidenceAsync(EvidenceRegistry.C12UnnamedBox, "LOC07"), () =>
                    {
                        horrorDirector?.TriggerEmotionalStillness("EMPATHY_CH03_C12_BOX", 8.5f, playSorrowResonance: true);
                        PresentLine("CH03-D04");
                        CloseModal();
                        Ch03CheckG03Unlocked();
                    });
                }));
            }
            if (State.chapter is ("CH03" or "CH04" or "CH05") && GateService.G03(State))
                choices.Add(new ActionChoice("Đọc ghi chú của Lan trong E03", Ch03ReadC12Note));
            choices.Add(new ActionChoice("Đóng", CloseModal));

            string boxBody = "Hộp trống. Dưới đáy còn một vết gỉ hình chiếc chìa khóa có răng sứt. Không có thẻ tên hay giấy tờ tùy thân.\n\n" +
                "Sổ E03, dòng C/12: thiếu niên gầy khoảng 15–16 tuổi, hồ sơ thiếu góc ghi tên, chỉ còn dấu chìa và bốn chữ ‘tôi giữ chìa’.";
            var tmpl = scene != null ? scene.InspectTemplate("C12_BOX") : null;
            if (tmpl != null && inspector != null)
            {
                scene.atmosphere?.From("drawerSlide", player.Feet + Vector3.up, 0.36f);
                inspector.Open(tmpl, null, 1f, ActiveVolume(), observationId: "C12_BOX",
                    standaloneCenter: false, initialModelEuler: new Vector3(-48f, -22f, 0f));
                ui.ShowInspectSidebar("NGĂN KỆ C12  /  HỒ SƠ VÔ DANH", "Hộp đồ cá nhân không tên",
                    boxBody, choices.ToArray(), CloseModal, onClose: () => inspector?.Close(),
                    inspectHint: "Kéo chuột hoặc WASD soi đáy hộp thiếc C12 · Cuộn chuột thu phóng");
                return;
            }
            ui.Show("NGĂN KỆ C12  /  HỒ SƠ VÔ DANH", "Hộp đồ cá nhân không tên",
                boxBody, choices.ToArray(), CloseModal);
        }

        private void Ch03ReadC12Note()
        {
            if (State.chapter is not ("CH03" or "CH04" or "CH05") || State.layer != Reality.R || !GateService.G03(State)) return;
            inspector?.Close();
            string line = LineAtBeat("CH03-D07", 1, "B05");
            voice?.RecordTranscriptOnly("CH03-D07", "Minh", line, "B05");
            ui.Show("SỔ RIÊNG CỦA LAN · E03", "Ghi chú cạnh mã C12",
                "Thiếu niên gầy, khoảng mười lăm đến mười sáu tuổi. Góc ghi tên đã bị xé. " +
                "Cậu ấy nói về mũi dép có chỉ xanh trước khi tôi mở lá thư của C05. Có thể cậu đã nghe ai kể. " +
                "Đêm nào cậu cũng nghe tôi hát ru bé An năm nốt nhạc. Cậu xin tự cất chiếc chìa có vết sứt ở răng và dặn tôi ghi ‘tôi giữ chìa’.\n\nMinh · " + line,
                new[] { new ActionChoice("Quay lại hộp C12", Ch03InspectAnonymousBoxC12) }, CloseModal);
        }

        private float lastRadioDistractionAt = -30f;

        private void TriggerLoc07RadioDistraction()
        {
            if (qaFolder == null && Time.unscaledTime - lastRadioDistractionAt < 12f)
            {
                int rem = Mathf.CeilToInt(12f - (Time.unscaledTime - lastRadioDistractionAt));
                ui.Caption($"[Đài cassette đang phát nhiễu — có thể kích hoạt lại sau {rem} giây.]", 2.8f, false);
                return;
            }
            lastRadioDistractionAt = Time.unscaledTime;
            Vector3 radioPos = scene.Ch03RadioPoint != null ? scene.Ch03RadioPoint.position : new Vector3(-1.85f, 0.85f, 35.85f);
            scene.atmosphere?.From("paStatic", radioPos, 0.92f);
            orderlyAi?.TriggerDistraction(radioPos, HunterOrderlyAI.NoiseDistractionRadius);
            if (Options.captions)
                ui.Caption("[Tiếng băng cassette rè vang từ góc phòng họp tầng 3 — kéo sự chú ý dọc dãy kệ]", 4.5f);
            ui.Toast("ĐÃ BẬT ĐÀI CASSETTE · ĐÁNH LẠC HƯỚNG", "Tiếng băng rè trong phòng họp nhỏ vang sang dãy kệ tầng 3 (hồi 12 giây).", 5f);
        }

        private void Ch03CheckG03Unlocked()
        {
            if (GateService.G03(State))
            {
                scene.atmosphere?.From("doorCreak", new Vector3(4f, 1.5f, 37.2f));
                ui.Toast("CỬA KHU LƯU TRỮ ĐÃ MỞ · G03", Line("CH03-D06"), 6f);
            }
        }

        private void Ch03EndOfChapter()
        {
            bool hasReadC12 = State.Happened("FS19");
            ui.Show("PHÒNG TRỰC · TẦNG 2", "Những cái tên bị xóa",
                "Sổ E03 có đủ căn cứ để ghi nhận người bệnh C02.\n" +
                (hasReadC12 ? "C12 · Chưa xác định danh tính.\n" : "Cần đọc dòng C/12 và đối chiếu hộp chìa khóa ở kho tầng 3.\n"),
                new[]
                {
                    new ActionChoice("Vào phòng trực", () => SaveCheckpoint(casework.BeginCh04Async, () =>
                    {
                        CloseModal();
                        ui.ShowChapterCard("CHƯƠNG 04", "NGƯỜI DẪN ĐƯỜNG", 4.6f);
                    }), hasReadC12),
                    new ActionChoice("Quay lại hành lang", CloseModal)
                }, CloseModal);
        }
        private void CloseModal()
        {
            voice?.SetPaused(false);
            firstEscape = true;
            inspector?.Close();
            breakerPanel3D?.Close();
            blueprintTable3D?.Close();
            mirrorConfront3D?.Close();
            backpackStage?.Close();
            ui.Close();
        }

        private static string Status(FormStatus status) => status switch
        {
            FormStatus.Affirmed => "Đã xác nhận 0",
            FormStatus.Unverified => "Chờ kiểm tra",
            FormStatus.Refuted => "Có sai lệch",
            _ => "Chưa ghi"
        };
    }
}
