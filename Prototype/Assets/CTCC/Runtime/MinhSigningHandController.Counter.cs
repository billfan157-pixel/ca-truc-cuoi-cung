using UnityEngine;

namespace CTCC
{
    // The tool is the constraint. The hand follows the barrel / knob, never the mouse in screen space.
    public sealed partial class MinhSigningHandController
    {
        private enum Travel { Idle, Return, Release, Reach, Grasp, Carry, Dip, Peel, LiftPrint }
        private Travel travel;
        private Transform[] props;
        private readonly Pose[] docks = new Pose[6];
        private Transform felt;
        private EnvironmentalAudio counterAudio;
        private Vector3 padPoint, handCenter, strokeStart, sealPoint, destination;
        private Quaternion palmAngle;
        private Pose from;
        private int held = -1, requested = -1, reachingFor = -1;
        private float opening;
        private Vector3 rightShoulder, leftShoulder;
        private bool atDesk, staged, stageNext;
        private float phase, grip, load, withdrawal, approach;
        internal void WithdrawHands(float t) => withdrawal = t;
        internal bool BarrelReversed => penBodyFacesBack;
        internal SigningTool? HeldTool => held < 0 ? null : (SigningTool)held;
        internal bool Inked { get; private set; }
        private System.Action finishMark;
        private ActionMode mark;
        private static readonly Vector2[] OvalPath = DiegeticInkGraphic.BuildHandDrawnOval(30);
        private static readonly Vector2[] BoxPath = DiegeticInkGraphic.BuildHandDrawnBox();
        internal bool InTransit => atDesk && (travel != Travel.Idle || finishMark != null);
        internal bool ReadyToWrite => atDesk && staged && !InTransit && held == (int)SigningTool.BluePen;
        internal bool ReadyToDip => atDesk && !InTransit && held >= 3 && !Inked;
        internal Vector3 Tip => held < 0 ? handInstance.transform.position : props[held].position;
        internal string CounterPhase => travel.ToString();
        internal float TravelProgress => phase;
        internal float Compression => load;
#if !CTCC_SHIPPING_BUILD
        internal Vector3 CounterPad(int digit) => props[held].InverseTransformPoint(handRig.Pad(digit));
        internal Vector3 CounterWrist => handRig.Hand.position;
        internal MinhHandRig CounterRig => handRig;
        internal Transform CounterTool => props[held];
        internal float DockError(int slot) => Vector3.Distance(props[slot].localPosition, docks[slot].position);
#endif
        private static readonly Quaternion PenRotation = Quaternion.LookRotation(new Vector3(.43f, .04f, -.90f), Vector3.up);
        private static readonly Quaternion StampRotation = Quaternion.AngleAxis(-4.5f, Vector3.forward) * Quaternion.Euler(-90, 0, 0);
        private static readonly Vector3 RestingPalm = new(.315f, -.282f, -.062f);
        private static readonly Quaternion FreeHand = Basis(new Vector3(-.44f,.88f,.14f), Vector3.back);
        private static Quaternion Basis(Vector3 f, Vector3 up) => Quaternion.LookRotation(f, up) * Quaternion.Euler(0, 180, 0);

        internal void BindCounterTools(Transform[] tools, Transform cushion, Vector3 ink, EnvironmentalAudio bus)
        {
            props = tools;
            felt = cushion;
            padPoint = ink;
            counterAudio = bus;
            for (int i=0; i<tools.Length; i++)
                if (tools[i]) docks[i] = new Pose(tools[i].localPosition, tools[i].localRotation);
        }

        internal void SetDeskMode(bool enabled, bool showHands)
        {
            finishMark = null;
            digitPath = null;
            atDesk = enabled;
            if (!IsMounted) return;
            handInstance.SetActive(showHands);
            if (leftHandInstance) leftHandInstance.SetActive(showHands);
            if (!enabled)
            {
                held = requested = reachingFor = -1;
                staged = stageNext = Inked = false;
                travel = Travel.Idle;
                load = grip = opening = 0;
                if (felt) SetFelt(0);
                UpdateToolVisibility();
                return;
            }
            penInstance.SetActive(false);
            stampInstance.SetActive(false);
            for (int i=0; i<props.Length; i++)
                props[i].SetLocalPositionAndRotation(docks[i].position, docks[i].rotation);
            SetFelt(0);
            phase = load = grip = withdrawal = opening = smoothedStrokePronation = 0;
            reachingFor = -1;
            rightShoulder = surfaceRoot.TransformPoint(.19f, -.49f, -.32f);
            leftShoulder = surfaceRoot.TransformPoint(-.19f, -.49f, -.32f);
            held = requested = -1;
            staged = stageNext = Inked = false;
            travel = Travel.Idle;
            mode = ActionMode.HoverPen;
            handCenter = RestingPalm;
            palmAngle = FreeHand;
            approach = showHands && !reducedMotion ? 1 : 0;
            if (showHands) PoseHands(0);
        }

        private void SetFelt(float compression)
        {
            var s = felt.localScale;
            float depth = compression * .0023f;
            felt.localScale = new Vector3(s.x, s.y, .004f - depth);
            felt.localPosition = padPoint + Vector3.forward * (.002f + depth * .5f);
        }

        internal void RequestTool(SigningTool next, bool forSignature, Rect line, float progress, Rect box)
        {
            if (!atDesk || !IsMounted) return;
            requested = (int)next;
            stageNext = forSignature;
            DiegeticInkGraphic.SampleSignatureAt(progress, out var point, out _);
            strokeStart = UvToSurfaceLocal(line.min + Vector2.Scale(point, line.size), false);
            sealPoint = UvToSurfaceLocal(box.center, false);
            if (InTransit) return;
            PlanMove();
        }

        // Resolve the same UV paths used by the ink renderer. Saving a mark is deferred
        // until contact has completed. Closing the desk discards the pending callback.
        internal void WriteMark(SigningTool pen, ActionMode action, Rect bounds, bool onCard, System.Action complete)
        {
            if (!IsMounted || !atDesk || InTransit) return;
            requested = (int)pen;
            stageNext = false;
            mark = action;
            activeOnSlip = onCard;
            activeZoneUv = bounds;
            finishMark = complete;
            actionDuration = action switch
            {
                ActionMode.CircleZero => .49f, ActionMode.BoxMark => .44f,
                ActionMode.StrikeThrough => .32f, _ => .24f
            };
            actionTimer = 0;
            PlanMove();
        }

        private Vector3 StartOfMark()
        {
            Vector2 p = mark switch
            {
                ActionMode.CircleZero => OvalPath[0],
                ActionMode.BoxMark => BoxPath[0],
                ActionMode.StrikeThrough => DiegeticInkGraphic.DoubleStrikeThrough[0].pts[0],
                _ => Vector2.Scale(DiegeticInkGraphic.HandDrawnCheckmark[0], new Vector2(.12f, 1))
            };
            return UvToSurfaceLocal(activeZoneUv.min + Vector2.Scale(p, activeZoneUv.size), activeOnSlip) + Vector3.back * .016f;
        }

        private (Vector2[] pts, float sT, float eT)[] digitPath;
        private Rect digitBounds;
        private float digitTime;

        // Typing stays responsive even if the next number arrives before this stroke ends.
        internal void WriteGraphite(int slot, int digit)
        {
            if (!atDesk || held != (int)SigningTool.GraphitePencil || InTransit) return;
            float u = slot switch { 0 => .14f, 1 => .30f, 2 => .56f, _ => .72f };
            digitBounds = new Rect(.555f + .367f*u, .0756f, .05505f, .04408f);
            digitPath = DiegeticInkGraphic.BuildHandwrittenDigit(digit);
            digitTime = 0;
            destination = props[held].localPosition;
            Sound("pencilTap", .34f);
        }

        private void PlanMove()
        {
            digitPath = null;
            if (held != requested)
            {
                staged = false;
                Inked = false;
                mode = ActionMode.HoverPen;
                if (held >= 0) Begin(Travel.Return);
                else if (requested >= 0) Begin(Travel.Reach);
                return;
            }
            if (held < 0) return;
            if (held >= 3) destination = (Inked ? sealPoint : padPoint) + Vector3.back * .048f;
            else if (finishMark != null) destination = StartOfMark();
            else if (held == (int)SigningTool.GraphitePencil) destination = UvToSurfaceLocal(new Vector2(.63f, .10f), false) + Vector3.back * .015f;
            else if (stageNext) destination = strokeStart + Vector3.back * .012f;
            else destination = new Vector3(.020f, -.035f, -.032f);
            staged = stageNext;
            Begin(Travel.Carry);
        }

        internal void ReturnToCounter()
        {
            if (!atDesk || InTransit || held < 0) return;
            requested = -1;
            stageNext = false;
            PlanMove();
        }

        internal void CancelImpression()
        {
            Inked = false;
            staged = stageNext = false;
            load = 0;
            if (atDesk && travel == Travel.Idle && held >= 3) mode = ActionMode.HoverStamp;
        }

        internal bool Dip()
        {
            if (!ReadyToDip) return false;
            Begin(Travel.Dip);
            return true;
        }

        internal void ShowPressure(float pressure)
        {
            if (!atDesk || !Inked || held < 3 || InTransit) return;
            load = Mathf.Clamp01(pressure);
            mode = load > 0 ? ActionMode.ManualStamp : ActionMode.HoverStamp;
            if (load > 0)
            {
                float down = Mathf.SmoothStep(0, 1, load / .81f);
                float squeeze = Mathf.SmoothStep(0, 1, (load - .81f) / .19f);
                // Compress only the rubber. Never push the face through the sheet.
                PoseDeskTool(sealPoint + Vector3.back * (.048f * (1-down)), StampRotation, .16f + squeeze * .72f);
            }
        }

        internal void LiftImpression()
        {
            if (atDesk && held >= 3) { load = 0; Begin(Travel.LiftPrint); }
        }

        private void Begin(Travel step)
        {
            phase = 0;
            travel = step;
            if (step == Travel.Reach) reachingFor = requested;
            from = held < 0 ? new Pose(handCenter, palmAngle) : new Pose(props[held].localPosition, props[held].localRotation);
        }

        private void TickCounter(float dt)
        {
            idlePhase += dt;
            approach = Mathf.Max(0, approach - dt / .49f);
            if (travel != Travel.Idle)
            {
                float duration = travel switch
                {
                    Travel.Reach => Mathf.Clamp(Vector3.Distance(from.position, docks[reachingFor].position) * .88f, .27f, .54f),
                    Travel.Grasp => .20f, Travel.Release => .18f,
                    Travel.Return => Mathf.Clamp(.28f + .52f * Vector3.Distance(from.position, docks[held].position), .36f, .63f),
                    Travel.Carry => Mathf.Clamp(.30f + .54f * Vector3.Distance(from.position, destination), .40f, .64f),
                    Travel.Dip => .31f, Travel.Peel => .55f, _ => .34f
                };
                phase = Mathf.Min(1, phase + Mathf.Min(dt,.05f) / (duration * (reducedMotion ? .32f : 1f)));
                MoveCounter(phase);
                return;
            }
            if (held < 0)
            {
                handCenter = Vector3.Lerp(handCenter, RestingPalm, 1 - Mathf.Exp(-11*dt));
                palmAngle = Quaternion.Slerp(palmAngle, FreeHand, 1 - Mathf.Exp(-11*dt));
                PoseHands(0);
                return;
            }
            if (digitPath != null)
            {
                digitTime = Mathf.Min(1, digitTime + dt / (reducedMotion ? .13f : .31f));
                float u = Mathf.Clamp01((digitTime - .30f)/.60f);
                int segment = 0;
                while (segment + 1 < digitPath.Length && u >= digitPath[segment + 1].sT) segment++;
                var part = digitPath[segment];
                var p = DiegeticInkGraphic.SamplePolyline(part.pts, Mathf.InverseLerp(part.sT, part.eT, u));
                float raise = .011f * HandKinematics.Reach((digitTime - .90f) / .10f);
                if (u > part.eT && segment + 1 < digitPath.Length)
                {
                    var next = digitPath[segment + 1];
                    float skip = HandKinematics.Reach(Mathf.InverseLerp(part.eT, next.sT, u));
                    p = Vector2.Lerp(p, next.pts[0], skip);
                    raise = .004f * Mathf.Sin(skip * Mathf.PI);
                }
                var nib = UvToSurfaceLocal(digitBounds.min + Vector2.Scale(p, digitBounds.size), false);
                float approach = HandKinematics.Reach(digitTime / .30f);
                Vector3 tip = Vector3.Lerp(destination, nib, approach);
                raise += .003f * Mathf.Sin(approach * Mathf.PI);
                PoseDeskTool(tip + Vector3.back * raise, PenRotation, .21f);
                if (digitTime >= 1) { digitPath = null; destination = nib + Vector3.back * .011f; }
                return;
            }
            if (mode == ActionMode.ManualSign)
            {
                DiegeticInkGraphic.SampleSignatureAt(manualSignProgress, out var p, out bool down);
                var tip = UvToSurfaceLocal(activeZoneUv.min + Vector2.Scale(p, activeZoneUv.size), false);
                // The input callback also ticks at dt=0. Do not consume the displacement
                // until the frame tick can turn it into a velocity in metres per second.
                if (dt > 0f)
                {
                    float speed = (tip.x - prevContactLocal.x) / dt;
                    float goal = down && manualSignPressing ? Mathf.Clamp(-speed * 22f, -9f, 9f) : 0f;
                    smoothedStrokePronation = reducedMotion ? 0 :
                        Mathf.Lerp(smoothedStrokePronation, goal, 1 - Mathf.Exp(-16f * dt));
                    prevContactLocal = tip;
                }
                float rise = manualSignPressing ? (down ? 0 : .0055f) : .013f;
                var rotation = Quaternion.AngleAxis(reducedMotion ? 0 : smoothedStrokePronation * .55f, Vector3.forward) * PenRotation;
                PoseDeskTool(tip + Vector3.back * rise, rotation, down && manualSignPressing ? .34f + (reducedMotion ? 0 : .14f*Mathf.Sin(idlePhase*23)) : 0);
                return;
            }
            if (mode == ActionMode.ManualStamp) { ShowPressure(load); return; }
            if (finishMark != null)
            {
                actionTimer += dt;
                float t = Mathf.Clamp01(actionTimer / (actionDuration * (reducedMotion ? .4f : 1f)));
                EvaluateActionFrame(t, true);
                if (t >= 1)
                {
                    mode = ActionMode.HoverPen;
                    destination = currentContactLocal + Vector3.back * .021f;
                    var done = finishMark;
                    finishMark = null;
                    done();
                }
                return;
            }
            float sway = reducedMotion ? 0 : .0016f * Mathf.Sin(idlePhase*2.4f);
            float tremor = reducedMotion ? 0 : SomaticTremor01 * .0018f * Mathf.Sin(32 * idlePhase);
            var breathe = new Vector3(tremor, .35f*sway, sway);
            PoseDeskTool(Vector3.Lerp(props[held].localPosition, destination + breathe, 1 - Mathf.Exp(-22*dt)),
                held >= 3 ? StampRotation : PenRotation, sway*30);
        }

        private void MoveCounter(float t)
        {
            float u = HandKinematics.Reach(t);
            float arch = 4*u*(1-u);
            bool done = t >= 1;
            switch (travel)
            {
                case Travel.Reach:
                case Travel.Grasp:
                {
                    bool reaching = travel == Travel.Reach;
                    Pose dock = docks[reachingFor];
                    var contact = GripPoint(reachingFor, dock.position, dock.rotation);
                    grip = reaching ? 0 : HandKinematics.Reach(t / .88f);
                    opening = reaching ? HandKinematics.Aperture(t * .78f) : HandKinematics.Aperture(.78f + t * .22f);
                    handCenter = reaching
                        ? Vector3.Lerp(from.position, contact + Vector3.back * .022f, u) + Vector3.back * (.10f*arch)
                        : contact + Vector3.back * (.022f*(1-grip));
                    palmAngle = Quaternion.Slerp(from.rotation, PalmFor(reachingFor, dock.rotation), u);
                    PoseHands(0, reachingFor);
                    if (!done) break;
                    if (reaching) { Begin(Travel.Grasp); break; }
                    held = reachingFor;
                    activeTool = (SigningTool)held;
                    Sound(held >= 3 ? "clipTouch" : "pencilTap", .36f);
                    PlanMove();
                    break;
                }
                case Travel.Return:
                case Travel.Carry:
                {
                    bool returning = travel == Travel.Return;
                    var end = returning ? docks[held] : new Pose(destination, held >= 3 ? StampRotation : PenRotation);
                    // Raise before swinging the barrel. Lower only once the rim and adjoining handles are clear.
                    float along = HandKinematics.Reach(Mathf.InverseLerp(.12f,.89f,t));
                    float lift = (held >= 3 ? .113f : .089f) * arch;
                    var pos = Vector3.Lerp(from.position, end.position, along) + Vector3.back * lift;
                    var rot = Quaternion.Slerp(from.rotation, end.rotation, along);
                    PoseDeskTool(pos, rot, .18f*arch);
                    if (!done) break;
                    if (returning)
                    {
                        Sound("clipTouch", .28f);
                        Begin(Travel.Release);
                    }
                    else
                    {
                        mode = held >= 3 ? ActionMode.HoverStamp : ActionMode.HoverPen;
                        travel = Travel.Idle;
                        if (finishMark != null)
                        {
                            mode = mark;
                            Sound(held == 0 ? "signaturePen" : "pencilTap", .43f);
                        }
                        else if (requested != held || staged != stageNext) PlanMove();
                    }
                    break;
                }
                case Travel.Release:
                    grip = 1-u;
                    opening = HandKinematics.Aperture(t);
                    handCenter = GripPoint(held, from.position, from.rotation) + Vector3.back * (.024f*u);
                    PoseHands(0);
                    if (done)
                    {
                        held = -1;
                        travel = Travel.Idle;
                        PlanMove();
                    }
                    break;
                case Travel.Dip:
                {
                    float sink = Mathf.SmoothStep(0, 1, (t-.62f)/.38f);
                    float approach = Mathf.SmoothStep(0, 1, t/.62f);
                    var contact = padPoint + Vector3.forward * (.0023f*sink);
                    PoseDeskTool(Vector3.Lerp(from.position, contact, approach), StampRotation, .7f*sink);
                    SetFelt(sink);
                    if (done)
                    {
                        Inked = true;
                        Sound("pencilTap", .46f);
                        Begin(Travel.Peel);
                    }
                    break;
                }
                case Travel.Peel:
                {
                    float off = Mathf.SmoothStep(0, 1, t/.25f);
                    float across = Mathf.SmoothStep(0, 1, (t-.16f)/.84f);
                    SetFelt(1-off);
                    var pos = Vector3.Lerp(from.position, sealPoint, across) + Vector3.back * (.048f*off + .038f*arch);
                    var angle = Quaternion.AngleAxis(reducedMotion ? 0 : -11*arch, Vector3.up);
                    PoseDeskTool(pos, angle * StampRotation, .45f*(1-u));
                    if (done) { destination = pos; travel = Travel.Idle; }
                    break;
                }
                case Travel.LiftPrint:
                    PoseDeskTool(from.position + new Vector3(.068f*u,.036f*u,-.057f*u-.014f*arch),
                        Quaternion.AngleAxis(-8*u,Vector3.up)*StampRotation, .56f*(1-u));
                    if (done)
                    {
                        travel = Travel.Idle;
                        requested = -1;
                        PlanMove();
                    }
                    break;
            }
        }

        private void Sound(string cue, float volume) => counterAudio?.From(cue, Tip, volume);

        private static Vector3 GripPoint(int slot, Vector3 point, Quaternion rotation) =>
            point + rotation * (slot >= 3 ? Vector3.up * .069f : Vector3.forward * .039f);

        private static Quaternion PalmFor(int slot, Quaternion rotation)
        {
            if (slot >= 3) return Quaternion.AngleAxis(11,Vector3.back) *
                Basis(new Vector3(-.48f, .80f, .38f), new Vector3(.28f, .28f, -.92f));
            float horizontal = 1-Mathf.Abs((rotation * Vector3.forward).z);
            return Quaternion.AngleAxis(Mathf.Lerp(4, 34, horizontal), Vector3.up) * Basis(new Vector3(-.64f + horizontal*.28f, .73f, .24f + horizontal*.26f),
                         new Vector3(.50f, .51f, -.70f));
        }

        private void PoseDeskTool(Vector3 tip, Quaternion rotation, float flex)
        {
            if (held < 0) return;
            props[held].SetLocalPositionAndRotation(tip, rotation);
            handCenter = GripPoint(held, tip, rotation);
            palmAngle = PalmFor(held, rotation);
            grip = 1;
            PoseHands(flex);
        }

        // Seat fingers relative to the actual shaft, including while moving back to the dock.
        private void SeatCounterGrip(int slot, Vector3 center, float flex)
        {
            bool stamp = slot >= 3;
            Vector3 up = -surfaceRoot.forward;
            var shaft = stamp ? props[slot].up : props[slot].forward;
            float flat = stamp ? 0 : 1 - Mathf.Abs(Vector3.Dot(shaft, up));
            Vector3 rail = surfaceRoot.TransformDirection(stamp ? new Vector3(-.83f, .54f, 0) :
                new Vector3(-.50f, .79f, .34f));
            rail = Vector3.ProjectOnPlane(rail, shaft);
            // While the barrel is flat the fingers must pinch from the sides of the pen
            // and stay above the stone. Roll to the writing grip during the lift.
            if (!stamp)
            {
                var lateral = Vector3.Cross(up, shaft);
                if (Vector3.Dot(lateral, rail) < 0) lateral = -lateral;
                rail = Vector3.Lerp(rail, lateral, HandKinematics.Reach((flat - .62f) / .38f));
            }
            rail.Normalize();
            float width = stamp ? .021f : .0101f;
            float clearance = stamp ? 0f : .006f * flat;
            Vector3 raise = up * clearance;
            float fit = travel == Travel.Reach ? HandKinematics.Reach(phase) :
                travel == Travel.Release ? grip : 1;
            Vector3 indexGoal = center + (rail * width + raise) * fit;
            handRig.Root.position += indexGoal - handRig.Pad(1);
            if (grip <= 0) return;
            Vector3 pole = -surfaceRoot.up + up * .30f;
            Vector3 thumb = center - rail * (width - (stamp ? .0015f : .0016f) - .0008f * flex) + raise;
            if (stamp) thumb -= shaft * .010f;
            else thumb += shaft * .006f;
            float thumbLoad = HandKinematics.Reach((grip - .11f) / .89f);
            if (stamp)
            {
                // The thumb and index oppose just below the crown. Aim the CMC
                // around the outside of the knob before closing the terminal joint.
                handRig.SeatThumb(thumb + shaft * .009f, -rail, pole - rail * .5f, thumbLoad, 4);
            }
            else handRig.Contact(0, thumb, pole, thumbLoad, 93f);
            Vector3 support = Vector3.Cross(shaft, rail).normalized;
            if (Vector3.Dot(support, handRig.Middle[0].position - center) < 0) support = -support;
            var midGoal = stamp ? center + support * .021f - shaft * .009f
                : center + Vector3.Slerp(support, rail, flat) * .0104f + raise + shaft * .017f;
            handRig.Contact(2, midGoal, rail + up * .72f, HandKinematics.Reach(grip / .94f), 54f);
            if (stamp)
            {
                var edge = (support * .65f - rail * .76f).normalized;
                handRig.SeatFinger(3, center + edge * .0146f - shaft * .022f, edge,
                    HandKinematics.Reach((grip - .16f) / .84f), 6);
            }
        }

        private void PoseHands(float flex, int aboutToGrasp = -1)
        {
            float life = reducedMotion ? 0 : idlePhase;
            int slot = aboutToGrasp >= 0 ? aboutToGrasp : held;
            bool stamp = slot >= 3;
            float roll = reducedMotion ? 0 : Mathf.Sin(idlePhase*2f)*1.3f +
                (mode == ActionMode.ManualSign ? smoothedStrokePronation + SomaticTremor01*Mathf.Sin(idlePhase*29f)*2.2f : 0);
            var hand = handInstance.transform;
            hand.localScale = Vector3.one * .80f;
            hand.SetLocalPositionAndRotation(handCenter, palmAngle);
            handRig.ApplyBlendedPose(MinhHandPose.RelaxedLower, stamp ? MinhHandPose.RubberStamp : MinhHandPose.TripodPen,
                grip, flex, roll, life * (1-grip), (1-grip)*3 + opening*(stamp ? 8 : 5));
            // Solve the grip every frame after wrist twist. The index pad and opposing thumb
            // surround the barrel, or the wider turned knob, as the other fingers close.
            if (opening > 0)
                handRig.Thumb[0].rotation = Quaternion.AngleAxis(-opening * (stamp ? 13f : 8f), surfaceRoot.forward) * handRig.Thumb[0].rotation;
            if (stamp && grip > 0)
            {
                var turn = surfaceRoot.TransformDirection(Vector3.up);
                var curl = (handRig.Index[0].position-handRig.Pinky[0].position).normalized;
                var bend = Quaternion.AngleAxis(-16*grip,curl);
                handRig.Middle[1].rotation = bend*handRig.Middle[1].rotation;
                handRig.Ring[1].rotation = bend*handRig.Ring[1].rotation;
                handRig.Pinky[1].rotation = bend*handRig.Pinky[1].rotation;
                handRig.Ring[0].rotation = Quaternion.AngleAxis(-17*grip,turn)*handRig.Ring[0].rotation;
                handRig.Pinky[0].rotation = Quaternion.AngleAxis(-38*grip,turn)*handRig.Pinky[0].rotation;
            }
            var retract = new Vector3(.07f*withdrawal, -.32f*withdrawal, -.065f*Mathf.Sin(withdrawal*Mathf.PI));
            Vector3 center = surfaceRoot.TransformPoint(handCenter + retract);
            if (slot >= 0) SeatCounterGrip(slot, center, flex);
            else hand.position += center - handRig.Pad(1);

            // With a round handle the wrist can pivot around the grip as the forearm
            // crosses the body. Keep the stamp face square to the paper throughout.
            if (stamp)
            {
                float cross = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.21f, -.05f, handCenter.x));
                hand.RotateAround(center, surfaceRoot.forward, (23f * cross + flex * 3) * grip);
            }

            HandKinematics.Forearm(handRig, rightShoulder, surfaceRoot.right - surfaceRoot.up, 23f);
            if (leftHandRig == null || !leftHandRig.IsValid) return;
            // The other hand keeps the board from sliding, with pressure through the heel and index.
            var left = leftHandInstance.transform;
            left.localScale = Vector3.one * .8f;
            left.localRotation = Basis(new Vector3(.41f, .90f, .20f), new Vector3(.11f,.09f,-1));
            leftHandRig.ApplyBlendedPose(MinhHandPose.RelaxedLower, MinhHandPose.PaperBrace,
                .98f + .02f*load, flex*.25f, -3f, life);
            left.position += surfaceRoot.TransformPoint(new Vector3(-.239f,.041f,-.008f)) - leftHandRig.Pad(1);
            leftHandRig.Contact(0, surfaceRoot.TransformPoint(-.243f,-.046f,-.010f), -surfaceRoot.up, 1, 78f);
            leftHandRig.Plant(surfaceRoot.position, -surfaceRoot.forward, 1);
            HandKinematics.Forearm(leftHandRig, leftShoulder, -surfaceRoot.right - surfaceRoot.up, 20f);
            float enter = Mathf.SmoothStep(0,1,approach);
            left.localPosition += new Vector3(-retract.x - .072f*enter, retract.y - .32f*enter,
                retract.z - .083f * Mathf.Sin(enter * Mathf.PI));
        }
    }
}
