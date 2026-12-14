using System.Collections.Generic;
using static CTCC.ObservationRegistry;

namespace CTCC
{
    // These are interpretations of fronts already read in the ward. They never go into
    // the evidence registry, create an annotation, or satisfy a signature condition.
    internal static class HandoverReview
    {
        internal const string Signature = "F101";
        internal const string Room = "ROOM";
        internal const string RecallPrefix = "CH01.Recall.";
        internal static string Compared(string source) => "CH01.ReadAcross." + source;

        internal static bool InWard(Investigation s) => s.chapter == "CH01" && s.layer == Reality.B &&
            s.Happened("CH01-T06") && !s.Happened("CH01-T08");

        internal static bool CanRead(Investigation s, string source) =>
            (source is Bed2Transfer or Bed3Meds or Bed4Card) &&
            HypothesisService.HasExaminedInLayerB(s, source);

        internal static bool SeenChange(Investigation s) =>
            s.f101.revision > 0 && s.f101.revision <= s.f101History.Count &&
            s.f101History[s.f101.revision - 1].consequenceObserved;

        internal static bool Available(Investigation s, string topic) => topic switch
        {
            Signature => GateService.G01(s),
            Room => SeenChange(s),
            Bed4Traces => HypothesisService.HasExaminedInLayerB(s, Bed4Traces),
            _ => CanRead(s, topic) && s.Happened(Compared(topic))
        };

        internal static List<string> Topics(Investigation s)
        {
            var result = new List<string>();
            foreach (string id in new[] { Signature, Room, Bed4Traces, Bed2Transfer, Bed3Meds, Bed4Card })
                if (Available(s, id)) result.Add(id);
            return result;
        }

        // The latest *signed revision* owns the question. Revising makes an earlier
        // desk selection historical. A legacy v7 slot has no selection.
        internal static string ChoiceKey(Investigation s) => RecallPrefix + s.f101.revision + ".";
        internal static string Choice(Investigation s)
        {
            if (!GateService.G01(s)) return null;
            string prefix = ChoiceKey(s);
            foreach (string e in s.events)
                if (e != null && e.StartsWith(prefix, System.StringComparison.Ordinal))
                {
                    string id = e.Substring(prefix.Length);
                    return Available(s, id) ? id : null;
                }
            return null;
        }

        internal static string Print(FormStatus status) => status switch
        {
            FormStatus.Affirmed => "F101_SignedA",
            FormStatus.Unverified => "F101_SignedB",
            FormStatus.Refuted => "F101_SignedC",
            _ => "F101"
        };

        internal static string Decision(FormStatus status) => status switch
        {
            FormStatus.Affirmed => "Đã ký xác nhận không còn ai chờ bàn giao.",
            FormStatus.Unverified => "Đã ký để ngỏ. Ca sau còn việc phải kiểm.",
            FormStatus.Refuted => "Đã ký ghi nhận sai lệch trên phiếu.",
            _ => "Phiếu chưa ký."
        };

        internal static string RoomFact(FormStatus status) => status switch
        {
            FormStatus.Affirmed => "Vách đã khép. Từ cửa chỉ còn thấy một hàng giường thẳng.",
            FormStatus.Unverified => "Rèm vẫn còn đó. Khoảng phía sau vẫn để trống.",
            _ => "Rèm dạt sang bên. Chỗ kê giường hiện rõ."
        };

        internal static string Question(Investigation s, string topic) => topic switch
        {
            Bed2Transfer => "Giường 02 có người ký nhận. Những chỗ khác thì sao?",
            Bed3Meds => "Ai đã được cho về, ai chỉ được chuyển đi?",
            Bed4Card => "Ai đã đón người bệnh ở giường số 4?",
            Bed4Traces => s.FindObservation(Bed4Traces)?.HasDetail("BED4_SLIPPERS") == true
                ? "Đôi dép còn ở đó. Người đi đôi dép ấy đâu rồi?"
                : "Chăn còn gấp dở. Ai đã nằm ở chỗ ấy?",
            Room => s.f101.current == FormStatus.Affirmed
                ? "Sau vách vừa khép còn dấu gì trên nền?"
                : "Ở chỗ tấm rèm, nền nhà còn giữ dấu gì?",
            _ when s.f101.firstDecision != s.f101.current => "Đã sửa phiếu. Căn phòng có đổi theo nét sửa?",
            _ when s.f101.current == FormStatus.Affirmed => "Nếu phiếu đã đủ, sao chẳng có ai nhận lại?",
            _ when s.f101.current == FormStatus.Unverified => "Ai sẽ kiểm tiếp nếu ghế trực vẫn trống?",
            _ => "Trên tờ kê cũ, chỗ nằm ấy có được tính đến?"
        };

        // Top and height are fractions of the printed front, measured from the top edge.
        internal readonly struct Detail
        {
            internal readonly string Label, Reading, Reply;
            internal readonly float Top, Height;
            internal readonly bool Answers;
            internal Detail(string label, float top, float height, string reading, string reply, bool answers = false)
            {
                Label = label; Top = top; Height = height; Reading = reading; Reply = reply; Answers = answers;
            }
        }

        internal static readonly Detail[] Transfer =
        {
            new("Nơi chuyển đến", .354f, .115f, "Khoa Nội B, tầng 2, phòng B-04.",
                "Đây là nơi định đưa người bệnh đến. Xem ai đã nhận ở đầu kia."),
            new("Bên giao", .512f, .185f, "Điều dưỡng T. N. Lan ký giao lúc 19g20.",
                "Lan ký ở phòng 101. Việc của chị dừng ở phía bên này."),
            new("Bên nhận", .512f, .185f, "Bên khoa Nội B ký nhận lúc 19g25.",
                "Hai chữ ký cách nhau năm phút. Chỉ nhìn giường trống thì không biết người bệnh đã đến nơi chưa.", true)
        };
        internal static readonly Detail[] Medication =
        {
            new("Cữ thuốc", .295f, .148f, "Từng cữ đều có người ký phát.",
                "Nét ký này cho biết ai phát thuốc. Xem lần cuối có ghi một việc khác không."),
            new("Dòng cuối", .416f, .093f, "17/11, 10g15. Ký giấy xuất viện.",
                "Giường 03 trống vì người bệnh được về. Cùng một hàng giường trống mà mỗi người rời đi một cách.", true),
            new("Con dấu", .557f, .148f, "Hồ sơ đã khóa.",
                "Dấu khóa áp lên tờ giấy. Nó không nói vì sao người bệnh rời giường.")
        };
        internal static readonly Detail[] Card =
        {
            new("Tình trạng", .440f, .152f, "Dòng chưa bàn giao được khoanh mực xanh.",
                "Đó là tình trạng khi viết thẻ. Nếu có người nhận sau đó, họ ký ở đâu?"),
            new("Người giao", .587f, .168f, "Bên giao có mấy nét mực tắt.",
                "Có người ghi thẻ. Chưa thấy người bên kia ký ở dòng này."),
            new("Người nhận", .587f, .168f, "Dòng ký nhận vẫn trống.",
                "Thẻ không cho biết ai nhận. Còn phải kiểm xem thẻ thuộc chỗ nào trong phòng.", true)
        };
        internal static Detail[] Fields(string id) => id == Bed2Transfer ? Transfer : id == Bed3Meds ? Medication : Card;
        internal static string Prompt(string id) => id switch
        {
            Bed2Transfer => "Dấu nào cho biết người bệnh đã đến nơi?",
            Bed3Meds => "Vì sao giường 03 lại trống?",
            _ => "Nếu có người nhận, cần tìm nét ký ở đâu?"
        };
    }
}
