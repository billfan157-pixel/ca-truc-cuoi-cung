using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using static CTCC.ObservationRegistry;

namespace CTCC
{
    public sealed partial class HospitalGame
    {
        private enum Route { None, Mail, Take, Unlock, Lobby, Board, Door, Ward, Report, Gate, Return, Revisit, CompareYears }
        private Route route;
        private int routeProgress, routeRevision, routeRecalls;
        private bool reminderPending, approachedLedger, approachedGate, guideEnabled;
        private string carriedQuestion;
        private static readonly string[] WardPapers = { Bed2Transfer, Bed3Meds, Bed4Card };

        private Route RouteNow()
        {
            if (State.chapter == "CH02" && State.layer == Reality.R && !GateService.G02(State) &&
                HandoverReview.Choice(State) != null)
            {
                if (State.Has("E12")) return Route.CompareYears;
                if (!State.Happened("CH02-T02")) return Route.Revisit;
            }
            if (State.chapter != "CH01") return Route.None;
            if (State.Happened("CH01-T09")) return Route.Return;
            if (State.Happened("CH01-T08")) return Route.Gate;
            if (GateService.G01(State)) return Route.Report;
            if (State.Happened("CH01-T06")) return Route.Ward;
            if (State.Happened("CH01-T05")) return Route.Door;
            if (State.Happened("CH01-T03")) return Route.Board;
            if (State.Happened("CH01-T02")) return Route.Lobby;
            if (State.Happened(E10aParts.MailboxPickedUp)) return Route.Unlock;
            return State.Happened(E10aParts.MailboxOpened) ? Route.Take : Route.Mail;
        }

        private void ResetRouteReminder()
        {
            route = Route.None;
            routeRecalls = 0;
            objectiveStagnantSeconds = 0;
            hintTierShown = 0;
            QueueRouteReminder();
        }

        private void QueueRouteReminder()
        {
            var next = RouteNow();
            if (next == Route.None)
            {
                if (route != Route.None) ui.EndRouteReminder();
                route = next;
                reminderPending = false;
                return;
            }
            int discoveries = next == Route.Ward ? Ch01Progress() : next == Route.CompareYears
                ? (State.Has(EvidenceRegistry.Transfer) ? 1 : 0) + (State.Has(EvidenceRegistry.Drawing) ? 2 : 0) : 0;
            string memory = HandoverReview.Choice(State);
            if (next == route && routeProgress == discoveries && routeRevision == State.f101.revision &&
                carriedQuestion == memory && guideEnabled == Options.hintsEnabled) return;
            if (route != next) approachedLedger = approachedGate = false;
            route = next;
            routeProgress = discoveries;
            routeRevision = State.f101.revision;
            carriedQuestion = memory;
            guideEnabled = Options.hintsEnabled;
            reminderPending = true;
            ui.PrepareRouteReminder();
        }

        private static bool AtCounter(Vector3 feet) =>
            feet.x > .8f && feet.x < 5.3f && feet.z > -5.6f && feet.z < -1.15f;

        private void TickRouteReminder(Keyboard keys, Vector3 feet)
        {
            if (route == Route.None || !Application.isFocused || player.ExternalCameraControl ||
                scene.interactables?.IsDragging == true || F101SignaturePlaying) return;
            bool recall = keys.gKey.wasPressedThisFrame;
            bool byLedger = route is Route.Lobby or Route.Ward or Route.Report or Route.Return && AtCounter(feet);
            if (byLedger && !approachedLedger)
            {
                approachedLedger = true;
                reminderPending = true;
            }
            if (route == Route.Gate && !approachedGate && feet.z < -17f)
            {
                approachedGate = true;
                reminderPending = true;
            }
            if (byLedger && route != Route.Ward && ui.CanPointToLedger) ui.PointToLedger(player.Eye, scene.ReceptionLedger);
            if (!recall && !reminderPending) return;
            if (!recall && (ui.RouteObscured || voice?.IsSpeaking == true || ui.IsReadingThought)) return;
            if (recall) routeRecalls++;
            reminderPending = false;
            ui.ShowRouteReminder(guideEnabled || recall ? CurrentRouteText(feet) : "", recall);
        }

        private string CurrentRouteText(Vector3 feet)
        {
            bool counter = AtCounter(feet);
            switch (RouteNow())
            {
                case Route.Mail:
                    return State.Happened(E10aParts.PostponementSms)
                        ? "Chú Bảy vừa báo hoãn. Tìm gói đồ trong hộp thư bên phải cổng phụ."
                        : "Chú Bảy hẹn trả thư của Lan. Xem hộp thư bên phải cổng phụ hoặc mở điện thoại [P].";
                case Route.Take:
                    return $"[{UseKey}] Lấy chìa và phong bì. Có thể đọc giấy nhắn trước bằng [Q].";
                case Route.Unlock:
                    return InventoryService.GetEquipped(State)?.itemDefId == BackpackCatalog.GateKey
                        ? $"[{UseKey}] Dùng chìa vừa nhận ở ổ khóa cổng phụ. Qua sân tìm chú Bảy."
                        : $"Cầm chìa cổng phụ trong ba lô [{(Options.alternateBindings ? "J" : "Tab")}], rồi dùng ở ổ khóa.";
                case Route.Lobby:
                    return counter ? $"[{UseKey}] Giở sổ trực dưới đèn bàn để tìm người trực đêm."
                        : "Qua sân tới ô kính sáng đèn. Tìm sổ trực trên quầy tiếp nhận.";
                case Route.Board:
                    return $"Lan nhờ kiểm phòng 101. [{UseKey}] Xem bảng kẹp cạnh sổ rồi [G] nhận việc.";
                case Route.Door:
                    return "Theo hành lang tới cửa 101 bên phải. Lan muốn biết có ai còn chờ bàn giao.";
                case Route.Ward:
                    return counter ? $"[{UseKey}] Ký phiếu ở đầu quầy bên phải ô kính, cạnh hộp mực đỏ." : WardLead();
                case Route.Report:
                    if (counter)
                        return HandoverReview.Choice(State) == null
                            ? $"Ghế Lan trống. Nhìn xuống sổ trực. [{UseKey}] Gấp sổ   ·   [R] Xem lại ca vừa ký."
                            : $"Đã giữ lại một câu hỏi. [{UseKey}] Gấp cuốn sổ dưới ô kính để kết ca.";
                    return (State.f101.firstDecision != State.f101.current ? "Phiếu đã sửa. " : "")
                        + HandoverReview.Decision(State.f101.current) + " Đến chỗ Lan ngồi, cạnh sổ trực dưới đồng hồ.";
                case Route.Gate:
                    return feet.z < -17f ? $"[{UseKey}] Thử kéo cánh cổng cạnh hộp thư."
                        : $"Phiếu đã biến mất. Qua sân thử cổng phụ cạnh hộp thư. [{(Options.alternateBindings ? "L" : "F")}] Đèn pin.";
                case Route.Return:
                    return counter
                        ? $"[{UseKey}] Giở lại sổ trực dưới ô kính. [R] Nhìn kỹ dấu mực còn vương."
                        : "Cổng lại dẫn vào sân. Vào sảnh, rẽ trái tới quầy rồi giở lại cuốn sổ vừa gấp.";
                case Route.Revisit:
                    return HandoverReview.Question(State, HandoverReview.Choice(State)) + " Trở lại phòng 101.";
                case Route.CompareYears:
                    return routeProgress == 3
                        ? "Tranh đã liền nét. Đem về bảng kẹp 101. [R] So với ca trực bảy năm trước."
                        : "Trong kho còn gì của người nằm ở đây? [R] So với ca trực cũ tại bảng kẹp phòng 101.";
                default: return "";
            }
        }

        private string WardLead()
        {
            bool traces = Examined101(Bed4Traces), card = Examined101(Bed4Card);
            if (State.f101Annotations.HasLink)
                return "Đã đối chứng tại chỗ. Về quầy trực để xem lại dòng tổng và quyết định ký.";
            if (card && traces && CanSpatialLinkBed4())
                return "Hai dấu vết có cùng một chỗ? Nhìn chăn hoặc dép rồi dùng [Q] để đối chứng. Ký ở quầy.";
            if (card && traces)
                return "Xem kỹ ô ký nhận trên thẻ. Có thể đánh dấu trên giấy hoặc về quầy trực ký phiếu.";
            if (card) return "Tấm thẻ rời thuộc chỗ nào? Kiểm sau rèm, dùng [R] so thẻ hoặc về quầy ký.";
            if (traces) return "Có dấu người từng nằm. Tìm thẻ trên giá gần rèm hoặc về quầy ký.";
            if (State.Happened(HandoverReview.Compared(Bed2Transfer)) && !Examined101(Bed3Meds))
                return "Một người đã chuyển đi. Còn giường bên cạnh? Xem ngăn tủ hoặc về quầy ký.";
            if (Examined101(Bed2Transfer) || Examined101(Bed3Meds))
                return "[R] So tờ vừa đọc với bảng kê. Còn chỗ nào khuất sau rèm? Có thể ký tại quầy.";
            if (Examined101(WardOverflowNotice))
                return "Nếu có kê thêm giường, thẻ sẽ để ở đâu? Có thể kiểm cuối phòng hoặc ký tại quầy.";
            return "Giường trống đã đủ để ký? Xem một phiếu ở chân giường hoặc về quầy trực ký ngay.";
        }

        private bool IsReviewDesk(SceneTarget t) => t != null && (t.id == "AN01" || t.id == "LAN_EMPTY_DESK") &&
            (route == Route.Report || route == Route.Return) && !F101SignaturePlaying;
        private bool IsReviewPaper(SceneTarget t) => t != null && (route == Route.Ward || route == Route.Report) &&
            !F101SignaturePlaying && (t.id == "F101" ? Examined101(Bed2Transfer) || Examined101(Bed3Meds) || Examined101(Bed4Card)
                : HandoverReview.CanRead(State, t.id));

        private string HandoverPrompt(SceneTarget target)
        {
            if (route == Route.CompareYears && target.id == "F101")
                return $"[{UseKey}] Hồ sơ   ·   [Q] Đổi năm   ·   [R] Câu hỏi ở quầy";
            if (State.chapter != "CH01") return null;
            if (IsReviewDesk(target))
                return target.id != "AN01" ? $"[{UseKey}] Nhìn ghế trống   ·   [R] Xem lại ca"
                    : route == Route.Report ? $"[{UseKey}] Gấp sổ bàn giao   ·   [R] Xem lại ca"
                    : $"[{UseKey}] Giở lại sổ trực   ·   [R] Lần theo vết mực";
            if (IsReviewPaper(target))
                return target.id == "F101" ? $"[{UseKey}] Xem bảng kê   ·   [R] So hồ sơ đã đọc"
                    : $"[{UseKey}] Đọc lại   ·   [R] So với bảng kê";
            return target.id switch
            {
                Bed2Transfer => $"[{UseKey}] Đọc phiếu chuyển giường",
                Bed3Meds => $"[{UseKey}] Xem phiếu thuốc trong ngăn",
                Bed4Card => $"[{UseKey}] Xem thẻ rời",
                "DOOR-101" when !State.Happened("CH01-T06") && !scene.roomDoor.isOpen => $"[{UseKey}] Mở cửa phòng 101",
                _ => null
            };
        }

        private bool TryOpenHandover(SceneTarget target)
        {
            if (route == Route.CompareYears && target?.id == "F101" &&
                transaction.AtRequiredPlace(player.Feet, RealityTransaction.WardClipboard))
            {
                OpenYearsApart(carriedQuestion);
                return true;
            }
            if (State.chapter != "CH01" || target == null) return false;
            if (IsReviewDesk(target))
            {
                if (!transaction.AtRequiredPlace(player.Feet, RealityTransaction.ReceptionDesk))
                    ui.Caption("Lại gần cuốn sổ dưới ô kính.", 2.8f, true);
                else OpenHandoverDesk(route == Route.Return);
                return true;
            }
            if (!IsReviewPaper(target)) return false;
            var papers = new List<string>();
            foreach (var id in WardPapers)
                if (HandoverReview.CanRead(State, id)) papers.Add(id);
            if (papers.Count == 0) return false;
            OpenPaperComparison(papers, Mathf.Max(0, papers.IndexOf(target.id)));
            return true;
        }
    }
}
