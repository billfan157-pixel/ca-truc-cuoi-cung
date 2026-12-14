using System.Collections.Generic;
using UnityEngine;
using static CTCC.ObservationRegistry;
using Strip = CTCC.HospitalUI.Strip;

namespace CTCC
{
    public sealed partial class HospitalGame
    {
        private Strip SourceStrip(string source, int index)
        {
            var spec = ObservationRegistry.Get(source);
            var field = HandoverReview.Fields(source)[index];
            bool transfer = source == Bed2Transfer;
            string sheet = transfer ? "Giường 02" : source == Bed3Meds ? "Giường 03" : "Thẻ rời";
            // Two neighbouring signatures occupy the same horizontal strip.
            bool half = index > 0 && source != Bed3Meds;
            return new Strip(Image(spec.FrontTexture), sheet + "   /   " + field.Label,
                field.Reading, field.Top, field.Height,
                half ? (index == 1 ? .102f : .504f) : .072f, half ? .432f : .875f);
        }

        private Strip ReferenceStrip(string id)
        {
            if (id == Bed4Card && State.Happened(HandoverReview.Compared(Bed2Transfer)) &&
                HandoverReview.CanRead(State, Bed2Transfer))
                return SourceStrip(Bed2Transfer, 2);
            return new Strip(Image("F101"), "Phòng 101   /   Bảng kê", id switch
            {
                Bed2Transfer => "Dòng 02 ghi đã chuyển Nội B.",
                Bed3Meds => "Dòng 03 ghi đã xuất viện lúc 10g15.",
                _ => "Bảng kê in sẵn có ba dòng. Tấm thẻ rời mang số 4."
            }, .284f, .204f);
        }

        private Strip SignedStrip(FormStatus decision, string heading) =>
            new(Image(HandoverReview.Print(decision)), heading, HandoverReview.Decision(decision), .604f, .24f);

        private void OpenPaperComparison(List<string> papers, int paper)
        {
            int index = 0;
            void Draw(string feedback = "")
            {
                string id = papers[paper];
                var fields = HandoverReview.Fields(id);
                if (feedback == "") feedback = State.Happened(HandoverReview.Compared(id))
                    ? "Đã đối chiếu tờ này. Có thể xem lại ở quầy sau khi ký."
                    : "Dò từng dòng trên tờ bên phải. Chọn chi tiết trả lời được câu hỏi.";
                ui.DrawReview("PHÒNG 101     /     SO HỒ SƠ", HandoverReview.Prompt(id), index, fields.Length,
                    ReferenceStrip(id), SourceStrip(id, index), feedback);
            }
            void Shift(int direction)
            {
                int count = HandoverReview.Fields(papers[paper]).Length;
                index = (index + direction + count) % count;
                Draw();
            }
            void Next()
            {
                paper = (paper + 1) % papers.Count;
                index = 0;
                Draw();
            }
            void Check()
            {
                string id = papers[paper];
                var field = HandoverReview.Fields(id)[index];
                if (!field.Answers) { Draw(field.Reply); return; }
                string reply = id == Bed4Card && State.f101Annotations.HasLink
                    ? "Thẻ khớp chỗ nằm vừa kiểm. Ô nhận vẫn trống. Thẻ không cho biết người ấy đã đi đâu."
                    : field.Reply;
                SaveCheckpoint(() => casework.CompareHandoverAsync(id, index), () => Draw(reply),
                    onFailure: () => Draw("Chưa lưu được đối chiếu. Có thể thử lại ở dòng này."));
            }
            ui.OpenReview(Shift, Check, papers.Count > 1 ? Next : null, CloseModal, "Đối chiếu", false);
            Draw();
        }

        private Strip DeskStrip(string topic)
        {
            if (topic is Bed2Transfer or Bed3Meds or Bed4Card)
                return SourceStrip(topic, System.Array.FindIndex(HandoverReview.Fields(topic), f => f.Answers));
            if (topic == HandoverReview.Room)
                return new Strip(Image("F101"), "Từ cửa phòng   /   Sau khi ký",
                    HandoverReview.RoomFact(State.f101.current), .284f, .204f);
            if (topic == Bed4Traces)
                return new Strip(Image("F101"), "Chỗ nằm   /   Ngoài bảng kê",
                    State.FindObservation(Bed4Traces)?.HasDetail(SlipperTrace) == true
                        ? "Đôi dép nhỏ vẫn nằm lệch ở mép sàn. Không có dòng kê chỗ ấy."
                        : "Ở góc khuất có chăn gấp vội. Chỗ ấy nằm ngoài ba dòng in sẵn.", .284f, .204f);
            return State.f101.firstDecision != State.f101.current
                ? SignedStrip(State.f101.firstDecision, "Lần ký đầu   /   N. H. Minh")
                : new Strip(Image("F101"), "Bản kê   /   Trước khi ký", "Ba dòng đã khớp. Ô tổng hợp ghi số 0.",
                    .494f, .118f);
        }

        // No new evidence. Only pair the question with fronts earned in the real ward.
        // The crossed-out note belongs to its own interaction, outside this crop.
        private void OpenYearsApart(string topic)
        {
            var views = new List<(Strip front, string reply)>();
            views.Add((new Strip(Image("BedList"), "Sổ kiểm kê   /   Phòng 101",
                "Ba vị trí ghi trong sổ. Trên nền còn vết bánh của chiếc giường thứ tư.", .258f, .21f, .025f, .94f),
                topic switch
                {
                    HandoverReview.Room => "Dù vách và rèm đã đổi, vết bánh vẫn kéo từ hốc ấy đến kho. Không có dòng nào trong bản kê dành cho chỗ đó.",
                    Bed4Traces => "Vết bánh nằm đúng chỗ để chăn. Đã có một chiếc giường ở đó. Muốn tìm người từng nằm, phải tìm vật của họ.",
                    Bed4Card => "Tờ thẻ có số 4. Bản kê dừng ở 3. Nếu chỉ bàn giao theo ba dòng ấy, ai sẽ hỏi đến người thứ tư?",
                    Bed2Transfer => "Có thể lần theo người ở giường 02 nhờ hai chữ ký. Với chỗ kê thêm, ngay cả dòng để ký cũng thiếu.",
                    Bed3Meds => "Giường 03 còn ghi cả giờ xuất viện. Chỗ kê thêm không có lấy một dòng để biết ai đi, ai ở.",
                    _ when State.f101.current == FormStatus.Affirmed => "Minh đã ký xác nhận số 0. Ba dòng kê đều khớp. Chỗ nằm thứ tư ở ngoài cả ba dòng ấy.",
                    _ when State.f101.current == FormStatus.Unverified => "Dấu bánh đủ để kiểm lại bản kê. Vẫn chưa biết người nằm ở đây đã được bàn giao cho ai.",
                    _ => "Hốc thứ tư còn dấu bánh. Có thể chỉ ra chỗ thiếu trên bản kê, nhưng chưa đọc được tên người nằm ở đó."
                }));
            if (State.Has(EvidenceRegistry.Transfer))
                views.Add((new Strip(Image("Transfer"), "Phiếu chuyển   /   Nét chữ của Lan",
                    "An, giường 4 phòng 101. Chuyển lại Khu C trong ngày.", .26f, .22f, .025f, .94f),
                    topic == Bed3Meds
                        ? "Giường 03 có giấy cho về. Phiếu của An chỉ ghi chuyển lại Khu C. Cùng rời một căn phòng, chỉ một người có giấy về nhà."
                        : "Lan có ghi tên An. Phiếu này cho biết nơi phải đưa em đến. Ai ở đó đã đón em thì vẫn chưa có chữ ký nào trả lời."));
            if (State.Has(EvidenceRegistry.Drawing))
                views.Add((new Strip(Image("Drawing"), "Ba mảnh giấy   /   Sau khi ghép",
                    "Mái nhà màu đỏ. Ngay giữa cánh cửa xanh có một ổ khóa.", .40f, .36f, .21f, .53f),
                    "Nét sáp đứt ở mép giấy. Ghép đủ ba mảnh mới thấy cái khóa ở giữa cửa. Người vẽ đứng phía nào của cánh cửa ấy?"));
            int index = views.Count - 1;
            var remembered = topic == HandoverReview.Signature
                ? SignedStrip(State.f101.current, "Bảy năm trước   /   Người ký") : DeskStrip(topic);
            void Draw(bool together) => ui.DrawReview("PHÒNG 101     /     CÂU HỎI Ở QUẦY", HandoverReview.Question(State, topic),
                index, views.Count, remembered, views[index].front, together ? views[index].reply :
                    "Nhớ lại điều định hỏi Lan. Đọc cạnh thứ vừa tìm được ở phòng 101.");
            void Shift(int step)
            {
                index = (index + step + views.Count) % views.Count;
                Draw(false);
            }
            ui.OpenReview(views.Count > 1 ? Shift : null, () => Draw(true), null, CloseModal, "Đọc cùng nhau", false);
            Draw(false);
        }

        private void OpenHandoverDesk(bool memory)
        {
            int revision = State.f101.revision;
            var topics = HandoverReview.Topics(State);
            int index = Mathf.Max(0, topics.IndexOf(HandoverReview.Choice(State)));
            void Draw(string response = "")
            {
                var topic = topics[index];
                bool selected = topic == HandoverReview.Choice(State);
                if (response.Length == 0)
                {
                    if (memory) response = selected
                        ? "Vẫn còn nhớ điều định hỏi Lan. Đặt xuống rồi giở lại sổ trực dưới ô kính."
                        : topic == HandoverReview.Signature && State.f101.firstDecision != State.f101.current
                            ? "Tờ phiếu đã biến mất. Vẫn nhớ cả hai lần đặt bút. Thử giở lại sổ xem còn dấu mực nào không."
                            : "Trên quầy chỉ còn cuốn sổ. Tờ phiếu vừa ký giờ chỉ còn trong trí nhớ.";
                    else if (selected) response = "Đang ghi nhớ điều này. Có thể chọn việc khác trước khi gấp sổ.";
                    else if (topics.Count == 1) response = "Chưa có người nhận ca. Có thể quay lại phòng kiểm thêm hoặc đặt phiếu xuống rồi gấp sổ.";
                    else response = "Lan hẹn nói chuyện sau. Ghế vẫn trống. Chọn điều muốn kiểm tiếp hoặc đặt xuống để gấp sổ.";
                }
                ui.DrawReview(memory ? "QUẦY TRỰC     /     KÝ ỨC" : "QUẦY TRỰC     /     NGƯỜI NHẬN CA",
                    HandoverReview.Question(State, topic), index, topics.Count,
                    DeskStrip(topic), SignedStrip(State.f101.current, revision > 1 ? "Sau khi sửa   /   N. H. Minh" : "Người ký   /   N. H. Minh"),
                    response);
            }
            void Shift(int step)
            {
                index = (index + step + topics.Count) % topics.Count;
                Draw();
            }
            void Keep()
            {
                if (memory) { CloseModal(); reminderPending = true; return; }
                SaveCheckpoint(() => casework.KeepHandoverQuestionAsync(topics[index], revision, player.Feet),
                    () => { CloseModal(); reminderPending = true; },
                    onFailure: () => Draw("Chưa lưu được. Lại gần sổ trực và thử lại."));
            }
            ui.OpenReview(topics.Count > 1 ? Shift : null, Keep, null, CloseModal, memory ? "Trở lại quầy" : "Nhớ để kiểm lại", memory);
            Draw();
        }
    }
}
