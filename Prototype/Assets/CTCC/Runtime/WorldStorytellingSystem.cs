using System;
using System.Collections.Generic;
using UnityEngine;

namespace CTCC
{
    public enum StorytellingTraceKind
    {
        BacktrackingShift = 0,
        EvacuationAftermath = 1,
        PatientHumanity = 2,
        MinhPsychology = 3,
        InstitutionalLore = 4,
        Foreshadowing = 5
    }

    public sealed class StorytellingTraceSpec
    {
        public readonly string Id;
        public readonly string ZoneId;
        public readonly string LocationCode;
        public readonly string MinChapter;
        public readonly string MaxChapter;
        public readonly Reality RequiredLayer;
        public readonly Vector3 Position;
        public readonly Vector3 ColliderSize;
        public readonly string PromptLabel;
        public readonly string Title;
        public readonly string RoomDeductionCopy;
        public readonly string JournalEntrySummary;
        public readonly string RelatedCharacterCode; // e.g. "C03", "C04", "MINH", "LAN", "N04"
        public readonly string AudioCue;
        public readonly StorytellingTraceKind Kind;
        public readonly bool TriggersCognitiveResonance;
        public readonly bool TriggersEmotionalStillness;

        public StorytellingTraceSpec(
            string id,
            string zoneId,
            string locationCode,
            string minChapter,
            string maxChapter,
            Reality requiredLayer,
            Vector3 position,
            Vector3 colliderSize,
            string promptLabel,
            string title,
            string roomDeductionCopy,
            string journalEntrySummary,
            string relatedCharacterCode,
            string audioCue,
            StorytellingTraceKind kind,
            bool triggersCognitiveResonance = false,
            bool triggersEmotionalStillness = false)
        {
            Id = id;
            ZoneId = zoneId;
            LocationCode = locationCode;
            MinChapter = minChapter;
            MaxChapter = maxChapter;
            RequiredLayer = requiredLayer;
            Position = position;
            ColliderSize = colliderSize;
            PromptLabel = promptLabel;
            Title = title;
            RoomDeductionCopy = roomDeductionCopy;
            JournalEntrySummary = journalEntrySummary;
            RelatedCharacterCode = relatedCharacterCode;
            AudioCue = audioCue;
            Kind = kind;
            TriggersCognitiveResonance = triggersCognitiveResonance;
            TriggersEmotionalStillness = triggersEmotionalStillness;
        }
    }

    /// <summary>
    /// DEC-V42-DESIGN-NARR-01 — Cross-Chapter Environmental Storytelling, Character Traces,
    /// Risk/Reward Spare Batteries (CH03/CH04) &amp; Tactical B1 Acoustic Pipe Lure.
    /// Dynamically mounts low-priority (-1/-2) non-blocking SceneTargets per additive ZoneRegion
    /// without mutating Save Schema v7 (uses Investigation.events[] flags) and strictly respecting
    /// canon spoiler boundaries (CAN01-09, DEC-VO-01 = 0 new VO, C12 permanently anonymous).
    /// </summary>
    public sealed class WorldStorytellingSystem : MonoBehaviour
    {
        public const string BatteryCh03Target = "BATTERY_CH03";
        public const string BatteryCh04Target = "BATTERY_CH04";
        public const string BatteryCh03Event = "CH03-BATTERY";
        public const string BatteryCh04Event = "CH04-BATTERY";
        public const string PipeLureLoc09Target = "LOC09_PIPE_LURE";

        public static readonly StorytellingTraceSpec[] Traces =
        {
            // 1. Backtracking Spatial Transformation (LOC02 Reception revisited in CH02 R)
            new(
                "ENV_LOC02_BROKEN_CHAIR_B",
                "LOC02", "LOC02", "CH02", "CH05", Reality.R,
                new Vector3(1.18f, 1.02f, -4.45f), new Vector3(0.55f, 0.72f, 0.55f),
                "Quan sát vết mực & góc ghế trực cũ",
                "Góc ghế trực sau quầy (2012)",
                "Chiếc ghế trực vẫn xoay chéo đúng hướng nhìn ra hành lang Bắc; trên tấm lót bàn phủ bụi có một vòng mực khô đúng chỗ cây bút lăn xuống. Không ai ngồi ở đây suốt bảy năm, nhưng vết mực trông như mới khô từ ca trực đêm qua.",
                "Quầy tiếp nhận R (2012): ghế xoay lệch hướng hành lang Bắc và vòng mực cũ trên tấm lót bàn — dư ảnh Lớp B đè lên dấu vết thực địa.",
                "LAN", "paper", StorytellingTraceKind.BacktrackingShift,
                triggersCognitiveResonance: true),

            // 2. Emergency Evacuation Deduction (LOC04 Emergency Wing, CH02-CH05 R)
            new(
                "ENV_LOC04_STRETCHER_SCORCH",
                "LOC04", "LOC04", "CH02", "CH05", Reality.R,
                new Vector3(3.15f, 0.42f, 18.85f), new Vector3(0.85f, 0.55f, 0.85f),
                "Xem vết lốp cáng & bột chữa cháy trên sàn",
                "Vết trượt bánh cáng cửa Cấp cứu",
                "Hai vệt cao su đen kéo xéo từ cánh cửa đôi Khu Cấp cứu ra phía sân, đè lên lớp bột bình chữa cháy vón cục đã ngả xám. Ai đó đã kéo cáng rất vội qua ngưỡng cửa này trong đêm khói mù mà không kịp dọn lại bình xịt.",
                "Khu Cấp cứu (LOC04): vệt trượt bánh cáng vội vã đè lên bột chữa cháy — dấu vết cuộc sơ tán hỗn loạn đêm 18/11/2005.",
                "WORLD", "chairScrape", StorytellingTraceKind.EvacuationAftermath),

            // 3. C03 — Ông Tư (LOC05 Wing B Nurses' Shelf, CH03-CH05 R)
            new(
                "ENV_LOC05_C03_RADIO_LABEL",
                "LOC05", "LOC05", "CH03", "CH05", Reality.R,
                new Vector3(5.35f, 4.98f, 34.15f), new Vector3(0.52f, 0.48f, 0.52f),
                "Đọc mẩu nhãn sửa đài trên kệ điều dưỡng",
                "Nhãn gửi sửa radio · Mã C03",
                "Mẩu băng keo giấy dán trên vỏ nhựa cũ ghi chữ nắn nót: «C03 — Đài cải lương 21g, vặn nhỏ vừa đủ nghe cho giường bên khỏi buồn. Sửa hộ chiết áp âm lượng». Người chủ cũ từng làm thợ điện trước khi vào diện tài trợ miễn phí.",
                "C03 (Ông Tư · ~62t, thợ sửa đồ điện): thường dò nhỏ radio cải lương mỗi tối để cả buồng hầm còn nghe thấy thế giới bên ngoài.",
                "C03", "paper", StorytellingTraceKind.PatientHumanity),

            // 4. C04 — Hùng (LOC07 Archive Shelf, CH03-CH05 R)
            new(
                "ENV_LOC07_C04_OILPAPER",
                "LOC05", "LOC07", "CH03", "CH05", Reality.R,
                new Vector3(-2.55f, 9.15f, 32.35f), new Vector3(0.46f, 0.40f, 0.46f),
                "Xem mảnh giấy dầu trong ngăn đồ C04",
                "Giấy dầu in vòng nhẫn bạc · Mã C04",
                "Mảnh giấy dầu gấp tư đã mở trống, giữa nếp gấp còn hằn rõ vòng tròn nhỏ của một chiếc nhẫn bạc. Kẹp bên dưới là tờ chuyển viện đóng dấu «Tài trợ sang chấn — Công trường sập giàn giáo» dù phần khám thể chất ghi hoàn toàn bình thường.",
                "C04 (Hùng · ~34t, giám sát công trình): nhân chứng vụ sập giàn giáo, bị chuyển diện «điều trị sang chấn miễn phí»; từng bọc kỹ chiếc nhẫn bạc định trao vợ.",
                "C04", "paper", StorytellingTraceKind.PatientHumanity),

            // 5. C05 — Mẹ Hạnh (LOC07 Archive Shelf, CH03-CH05 R — canonical blue-thread slipper foreshadowing!)
            new(
                "ENV_LOC07_C05_SLIPPER_TAG",
                "LOC05", "LOC07", "CH03", "CH05", Reality.R,
                new Vector3(1.95f, 9.15f, 34.45f), new Vector3(0.52f, 0.44f, 0.52f),
                "Kiểm tra túi vải buộc sợi chỉ xanh · C05",
                "Túi dép trẻ em buộc chỉ xanh · Mã C05",
                "Bên trong túi vải thô là đôi dép trẻ em cũ luôn được xếp quay mũi về cùng một phía; chiếc bên trái buộc một sợi chỉ xanh bạc màu ở quai. Tờ kê đính kèm chỉ ghi «C05 — người nhà chưa đến nhận».",
                "C05 (Mẹ Hạnh · ~38t): người mẹ đi tìm con thất lạc, luôn quay mũi đôi dép trẻ em buộc sợi chỉ xanh ra cửa — chi tiết mà C12 từng nhắc tới trong sổ của Lan.",
                "C05", "clothRustle", StorytellingTraceKind.PatientHumanity,
                triggersEmotionalStillness: true),

            // 6. C06 — Phúc (LOC07 Archive Table/Shelf, CH03-CH05 R)
            new(
                "ENV_LOC07_C06_NOTEBOOK_CORNER",
                "LOC05", "LOC07", "CH03", "CH05", Reality.R,
                new Vector3(1.85f, 9.15f, 31.85f), new Vector3(0.50f, 0.40f, 0.50f),
                "Xem quyển vở ôn thi gấp mép · C06",
                "Vở ôn thi đại học · Mã C06",
                "Một quyển vở học sinh gấp chéo mép ở đúng bài tích phân làm dở; bên lề trang giấy vẽ nguệch ngoạc sơ đồ sân bóng đất 7 người và dòng ghi: «Ra viện kịp thi thử tuần sau». Bìa trong mang mã lưu trữ C06.",
                "C06 (Phúc · ~19t, thí sinh ôn thi đại học): gấp mép bài toán dở và vẽ sân bóng bên lề — luôn tin mình chỉ nằm viện ít ngày rồi về thi.",
                "C06", "paperFlip", StorytellingTraceKind.PatientHumanity),

            // 7. C07 — Ông Sơn (LOC06 Duty Room Tray, CH04-CH05 R — physical proof against fake 03:17!)
            new(
                "ENV_LOC06_C07_FAST_WATCH",
                "LOC05", "LOC06", "CH04", "CH05", Reality.R,
                new Vector3(2.92f, 5.05f, 45.85f), new Vector3(0.46f, 0.42f, 0.46f),
                "Xem chiếc đồng hồ đeo tay vỡ mặt · C07",
                "Đồng hồ chạy nhanh 5 phút · Mã C07",
                "Chiếc đồng hồ cơ vỡ kính trong khay đồ thất lạc dừng kim ở 03:22, mặt sau dán mảnh giấy nhỏ ghi «Chỉnh nhanh 5 phút — giữ nhịp chậm». Vốn là kế toán kho dược từng hỏi về lô dung môi không số chứng từ; chiếc kim vật lý này lệch hẳn mốc 03:17 tròn trĩnh trong biên bản.",
                "C07 (Ông Sơn · ~55t, nguyên kế toán kho dược): vặn đồng hồ nhanh 5 phút để luôn có thời gian quan sát; kim vật lý dừng ở 03:22 đối lập với mốc 03:17 giả.",
                "C07", "clockTick", StorytellingTraceKind.Foreshadowing,
                triggersCognitiveResonance: true),

            // 8. C08 — Thảo (LOC06 Duty Shelf, CH04-CH05 R)
            new(
                "ENV_LOC06_C08_CASSETTE_NOTE",
                "LOC05", "LOC06", "CH04", "CH05", Reality.R,
                new Vector3(5.32f, 5.10f, 45.25f), new Vector3(0.48f, 0.42f, 0.48f),
                "Đọc nhãn băng cassette nhỏ · C08",
                "Băng thu giọng cá nhân · Mã C08",
                "Hộp băng mini nằm cạnh ngăn hồ sơ cũ, bìa ghi nét chữ thanh mảnh: «C08 — Thử giọng lần 3. Đọc chậm lại để nhớ giọng mình nghe ra sao trước đợt truyền». Một góc bìa còn dòng ghi chú báo chí bị gạch xóa nửa chừng.",
                "C08 (Thảo · ~24t, thực tập sinh báo chí): tự thu câu hát ngắn vào cassette và nghe lại để giữ giọng nói thật khi nhận ra ký ức đang bị bào mòn.",
                "C08", "paper", StorytellingTraceKind.PatientHumanity),

            // 9. Minh's 2005 Coat Hook & Snapped Key Clasp (LOC06 Duty Room, CH04-CH05 R — PT04 mirror!)
            new(
                "ENV_LOC06_MINH_COAT_HOOK",
                "LOC05", "LOC06", "CH04", "CH05", Reality.R,
                new Vector3(2.15f, 5.52f, 43.20f), new Vector3(0.48f, 0.56f, 0.48f),
                "Xem móc áo trực có nhãn tên cũ",
                "Móc áo trực · «BS.TT N.H.M»",
                "Trên hàng móc gỗ sát cửa phòng trực vẫn còn mẩu nhãn băng dính ngả vàng: «BS.TT N.H.M — Trực đêm». Treo lơ lửng trên đinh là nửa khoen móc chìa khóa đồng bị bẻ gãy — vết hằn trên gỗ như có người từng giật vội chùm chìa ra khỏi móc.",
                "Phòng trực Khu B (LOC06): móc áo «BS.TT N.H.M» còn nửa khoen chìa gãy — dấu tích ca trực đêm của chính Minh năm 2005.",
                "MINH", "keyJingle", StorytellingTraceKind.MinhPsychology,
                triggersCognitiveResonance: true),

            // 10. Covert AS-05 Solvent Drums (LOC09 B1 Service Wing, CH04-CH05 R)
            new(
                "ENV_LOC09_SOLVENT_DRUMS",
                "LOC09", "LOC09", "CH04", "CH05", Reality.R,
                new Vector3(6.15f, -2.55f, 38.60f), new Vector3(0.75f, 0.85f, 0.75f),
                "Kiểm tra vỏ thùng hóa chất sau kệ kỹ thuật",
                "Thùng dung môi rỗng · Ký hiệu HĐ-2003",
                "Ba vỏ thùng nhựa công nghiệp xỉn màu giấu sau dãy ống dẫn nước, nhãn gốc bị bóc dở chỉ còn dòng in chìm «HĐ-2003 · Tài trợ nội bộ · Bảo quản kín». Miệng thùng ám mùi dung môi hăng khô, nền bê tông quanh chân thùng đóng quầng hóa chất không khớp danh mục thuốc bệnh viện từ thiện.",
                "Tầng hầm B1 (LOC09): vỏ thùng dung môi «HĐ-2003 · Tài trợ nội bộ» không có trong sổ dược công khai — bằng chứng quy mô vận hành ngầm của đề án B1.",
                "WORLD", "ceilingPipeDrop", StorytellingTraceKind.InstitutionalLore),

            // 11. Morgue Cold Drawer N-04 Chalk Date "14/11" (LOC10 Morgue, CH04-CH05 R — strict PT06 foreshadowing without spoilers!)
            new(
                "ENV_LOC10_MORGUE_DRAWER_N04",
                "LOC09", "LOC10", "CH04", "CH05", Reality.R,
                new Vector3(2.45f, -2.35f, 40.35f), new Vector3(0.68f, 0.72f, 0.68f),
                "Soi kỹ dòng phấn mờ trên ngăn lạnh N-04",
                "Ngăn lạnh N-04 · Dấu phấn «14/11»",
                "Dưới lớp vôi chùi vội trên mặt thép ngăn lạnh N-04 vẫn hằn mờ hai nét phấn trắng cũ: «Nhập lưu: 14/11/05» — trước đêm hỏa hoạn 18/11 bốn ngày. Khe trượt ngăn kéo hiện đã trống sạch và đóng rỉ.",
                "Nhà xác B1 (LOC10): mặt ngăn lạnh N-04 còn hằn dấu phấn nhập lưu ngày 14/11/2005 — bốn ngày trước đêm cháy (trùng nhãn N-04 trên mục #12 của E04).",
                "N04", "doorLatch", StorytellingTraceKind.Foreshadowing,
                triggersCognitiveResonance: true),

            // 12. C09 — Bà Sáu's Seed Packets (LOC05 Wing B Window Ledge, CH05 R — human warmth during climax!)
            new(
                "ENV_LOC05_C09_SEEDS",
                "LOC05", "LOC05", "CH05", "CH05", Reality.R,
                new Vector3(5.65f, 5.02f, 31.65f), new Vector3(0.48f, 0.44f, 0.48f),
                "Xem gói giấy báo nhỏ trên bậu cửa sổ",
                "Hai gói hạt cải giấy báo · Mã C09",
                "Gói giấy báo cũ gấp kỹ nhét sau khung cửa sổ Khu B chứa hạt cải khô chia đều làm hai phần bằng nhau; nét bút chì run run viết ở góc: «C09 — Một nửa để lại cho ai ghé thăm mang về gieo». Giấy đã ẩm mưa nhưng các nếp gấp vẫn ngay ngắn.",
                "C09 (Bà Sáu · ~59t, người làm vườn): luôn chia hạt giống làm hai gói, tin rằng hễ còn gửi hạt ra ngoài thì đời mình vẫn còn chỗ mọc lên ngoài bức tường hầm.",
                "C09", "paper", StorytellingTraceKind.PatientHumanity,
                triggersEmotionalStillness: true),
        };

        private static readonly Dictionary<string, StorytellingTraceSpec> TraceMap = BuildMap();
        private readonly HashSet<string> mountedZones = new(StringComparer.OrdinalIgnoreCase);
        private float lastPipeLureAt = -30f;

        private static Dictionary<string, StorytellingTraceSpec> BuildMap()
        {
            var map = new Dictionary<string, StorytellingTraceSpec>(StringComparer.Ordinal);
            for (int i = 0; i < Traces.Length; i++)
                map[Traces[i].Id] = Traces[i];
            return map;
        }

        public static bool IsTrace(string id) => !string.IsNullOrEmpty(id) && TraceMap.ContainsKey(id);
        public static StorytellingTraceSpec GetTrace(string id) =>
            !string.IsNullOrEmpty(id) && TraceMap.TryGetValue(id, out var spec) ? spec : null;

        public static bool IsRiskRewardBattery(string id) => id is BatteryCh03Target or BatteryCh04Target;
        public static bool IsTacticalPipeLure(string id) => id == PipeLureLoc09Target;
        public bool IsPipeLureReady => Time.unscaledTime - lastPipeLureAt >= 14f;
        public float PipeLureCooldownRemaining => Mathf.Max(0f, 14f - (Time.unscaledTime - lastPipeLureAt));
        public int PipeLureActivationsCount { get; private set; }

        public void ResetSession()
        {
            lastPipeLureAt = -30f;
            PipeLureActivationsCount = 0;
        }

        public static int ChapterNumber(string chapter) => chapter switch
        {
            "CH01" => 1,
            "CH02" => 2,
            "CH03" => 3,
            "CH04" => 4,
            "CH05" => 5,
            "CH06" => 6,
            "CH07" => 7,
            "CH08" => 8,
            _ => 0
        };

        public static bool IsTraceAvailable(string id, Investigation state)
        {
            if (state == null || !TraceMap.TryGetValue(id, out var spec)) return false;
            if (state.layer != spec.RequiredLayer) return false;
            int ch = ChapterNumber(state.chapter);
            return ch >= ChapterNumber(spec.MinChapter) && ch <= ChapterNumber(spec.MaxChapter);
        }

        public static bool IsBatteryAvailable(string id, Investigation state)
        {
            if (state == null || state.layer != Reality.R) return false;
            return id switch
            {
                BatteryCh03Target => state.chapter is ("CH03" or "CH04" or "CH05") && !state.Happened(BatteryCh03Event),
                BatteryCh04Target => state.chapter is ("CH04" or "CH05") && !state.Happened(BatteryCh04Event),
                _ => false
            };
        }

        public static bool IsPipeLureAvailable(Investigation state) =>
            state != null && state.layer == Reality.R && state.chapter is ("CH04" or "CH05");

        public static int CountDiscoveredTraces(Investigation state)
        {
            if (state == null) return 0;
            int count = 0;
            for (int i = 0; i < Traces.Length; i++)
                if (state.Happened(Traces[i].Id)) count++;
            return count;
        }

        public void RegisterZone(ZoneRegion region)
        {
            if (region == null || string.IsNullOrEmpty(region.zoneId)) return;
            if (!mountedZones.Add(region.zoneId)) return;

            for (int i = 0; i < Traces.Length; i++)
            {
                var spec = Traces[i];
                if (string.Equals(spec.ZoneId, region.zoneId, StringComparison.OrdinalIgnoreCase))
                {
                    Vector3 pos = region.TryGetAnchor(spec.Id, out var authoredPos, out _) ? authoredPos : spec.Position;
                    MountTarget(region.transform, spec.Id, spec.Title, pos, spec.ColliderSize, priority: -2);
                }
            }

            // Risk/Reward optional spare flashlight batteries placed along Hunter patrol wings (off safe pads!)
            if (string.Equals(region.zoneId, "LOC05", StringComparison.OrdinalIgnoreCase))
            {
                // L3 Archive shelf near Hunter's north sweep (risky to reach when Gatekeeper patrols L3!)
                Vector3 batPos = region.TryGetAnchor(BatteryCh03Target, out var ap, out _) ? ap : new Vector3(2.48f, 9.10f, 35.15f);
                MountTarget(region.transform, BatteryCh03Target, "Đôi pin khô dự phòng (Kho tầng 3)",
                    batPos, new Vector3(0.46f, 0.36f, 0.46f), priority: -1);
            }
            else if (string.Equals(region.zoneId, "LOC09", StringComparison.OrdinalIgnoreCase))
            {
                // B1 Service wing pipe rack along Hunter's corridor sweep
                Vector3 batPos = region.TryGetAnchor(BatteryCh04Target, out var bp, out _) ? bp : new Vector3(9.45f, -2.35f, 39.25f);
                MountTarget(region.transform, BatteryCh04Target, "Đôi pin đèn dự phòng (Kho kỹ thuật B1)",
                    batPos, new Vector3(0.48f, 0.38f, 0.48f), priority: -1);

                // Tactical acoustic lure in B1: knocking a loose steam pipe draws Hunter away from LOC10/LOC11 doors!
                Vector3 lurePos = region.TryGetAnchor(PipeLureLoc09Target, out var lp, out _) ? lp : new Vector3(7.85f, -2.18f, 37.85f);
                MountTarget(region.transform, PipeLureLoc09Target, "Ống hơi sắt lỏng (Gõ đánh lạc hướng)",
                    lurePos, new Vector3(0.55f, 0.72f, 0.55f), priority: -1);
            }
        }

        public void UnregisterZone(ZoneRegion region)
        {
            if (region == null || string.IsNullOrEmpty(region.zoneId)) return;
            mountedZones.Remove(region.zoneId);
        }

        public bool TryTriggerPipeLure(
            Vector3 sourcePos,
            EnvironmentalAudio audioBus,
            HunterOrderlyAI ai,
            Action<string, float, bool> caption)
        {
            if (!IsPipeLureReady)
            {
                caption?.Invoke($"[Ống hơi còn đang rung âm vang — đợi thêm {Mathf.CeilToInt(PipeLureCooldownRemaining)} giây.]", 2.6f, false);
                return false;
            }
            lastPipeLureAt = Time.unscaledTime;
            PipeLureActivationsCount++;
            audioBus?.From("ceilingPipeDrop", sourcePos, 0.92f);
            audioBus?.From("lockedRattle", sourcePos + Vector3.up * 0.4f, 0.62f);
            ai?.TriggerDistraction(sourcePos, 18.5f);
            caption?.Invoke("[Keng… keng] Tiếng gõ vang dội dọc đường ống hơi tầng hầm B1 — kéo sự chú ý về phía nam hành lang.", 4.2f, true);
            return true;
        }

        private static SceneTarget MountTarget(Transform parent, string id, string title, Vector3 worldPos, Vector3 size, int priority)
        {
            var go = new GameObject(id) { layer = HospitalScene.InteractLayer };
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            var box = go.AddComponent<BoxCollider>();
            box.size = size;
            box.isTrigger = true;
            var st = go.AddComponent<SceneTarget>();
            st.id = id;
            st.title = title;
            st.focusPriority = priority;
            st.handhold = go.transform;
            return st;
        }
    }
}
