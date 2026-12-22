using System;
using UnityEditor;
using UnityEngine;

namespace CTCC.Editor
{
    public sealed partial class HospitalAuthoring
    {
        // Pairs occupy consecutive catalog slots. Nothing in a kit participates in physics.
        private GameObject Kit(string category, int bId, bool aged, Transform parent, Vector3 at,
            float yaw = 0f, float scale = 1f)
        {
            string id = $"LIB-{category}-{bId + (aged ? 1 : 0):000}";
            var entry = propLibrary?.Find(id);
            if (entry == null || !entry.subPart.EndsWith(aged ? "_R" : "_B", StringComparison.Ordinal))
                throw new InvalidOperationException("Dressing library pair: " + id);
            var go = PlaceLib(id, parent, at, yaw, false, aged, Vector3.one * scale);
            ConfigureDressingProp(go);
            return go;
        }

        private static void GroundAt(GameObject go, float y, float roll = 0)
        {
            if (roll != 0) go.transform.Rotate(Vector3.forward, roll, Space.Self);
            go.transform.position += Vector3.up * (y - RenderBounds(go).min.y);
        }

        private void DressingCabinet(Transform layer, Vector3 at, float yaw, bool aged,
            float door, float slide, bool interactive = false, bool hingeFail = false, float drawerTwist = 0f)
        {
            var go = PlaceLib("LIB-WARD-005", layer, at, yaw, false, aged);
            PoseCabinet(go, door, slide, interactive, hingeFail, drawerTwist);
        }

        private void Ward101Cabinet(string number, Vector3 at, float yaw)
        {
            var zone = zones["LOC03"];
            // B (2005 operational): tidy closed cabinets (Bed 1 cracked 8 deg, Bed 3 hosts interactive OBS101D drawer)
            DressingCabinet(zone.report, at, yaw, false, number == "1" ? 8 : 0, 0, number == "3");
            // R (2012 abandoned): unmistakable physical degradation — sprung drooping doors & jerked-open twisted drawers!
            if (number == "1")
                DressingCabinet(zone.real, at, yaw, true, 28f, .14f, interactive: false, hingeFail: false, drawerTwist: 3.8f);
            else if (number == "2")
                DressingCabinet(zone.real, at, yaw, true, 46f, .13f, interactive: false, hingeFail: true, drawerTwist: -4.2f);
            else
                DressingCabinet(zone.real, at, yaw, true, 42f, .11f, interactive: false, hingeFail: true, drawerTwist: 3.2f);
        }

        private void DressBay(RoomVariation room, int slot, Transform b, Transform r,
            Vector3 bed, float yaw, Vector3 cabinet)
        {
            bool open = room.Id == "P102" ? slot is 0 or 1 or 3 : room.Story == RoomArchetype.Ransacked ||
                slot == room.SkewedBed || (room.Story == RoomArchetype.Discharged && slot == 0) ||
                (room.Story is RoomArchetype.Interrupted or RoomArchetype.Leaking && slot % 2 == 1);
            float angle = 18 + 34 * room.Sample(143 + slot);
            bool sprung = open && (room.Id == "P102" ? slot is 1 or 3 :
                room.Story is RoomArchetype.Ransacked or RoomArchetype.Interrupted or RoomArchetype.Leaking);
            float dTwist = open ? (room.Sample(161 + slot) > .5f ? 3.8f : -3.6f) : 0f;
            DressingCabinet(b, cabinet, yaw, false, room.Story == RoomArchetype.Discharged ? 10 : 0, 0);
            DressingCabinet(r, cabinet, yaw, true, open ? angle : 0, open ? .13f : 0, hingeFail: sprung, drawerTwist: dTwist);
            float turn = room.Yaw(35 + slot);
            var top = cabinet + Vector3.up * .758f;
            var axis = Quaternion.Euler(0, yaw, 0);
            var offset = axis * Vector3.right * .118f;
            var under = bed + axis * new Vector3(.18f, 0, .34f) + room.Shift(slot + 46);
            int shape = (int)(room.Sample(174 + slot) * 3) % 3;
            bool wide = room.Id is "P204" or "P205" or "P206" or "P207";
            bool busyTop = room.Id == "P102" ? slot == 4 : slot == (wide ? 3 : 2);
            if (!busyTop)
            {
                GroundAt(Kit("CLIN", shape == 1 ? 51 : 43, false, b, top - offset, yaw + turn), top.y);
                GroundAt(Kit("CLIN", shape == 2 ? 39 : 41, false, b, top + offset * .7f,
                    yaw + 90 + turn * .4f, .84f), top.y);
            }
            else
            {
                Kit("WARD", 34, false, b, bed + axis * new Vector3(.21f, 1.04f, .991f), yaw);
                GroundAt(Kit("HYGN", 31, false, b, under - axis * Vector3.forward * .83f, turn), bed.y);
            }
            GroundAt(Kit("CLIN", shape == 0 ? 53 : 55, false, b, under, yaw + turn), bed.y);
            var spill = cabinet - axis * Vector3.forward * .52f + room.Shift(slot + 60);
            GroundAt(Kit("CLIN", shape == 2 ? 51 : 39, true, r, spill, yaw - turn), bed.y);
            GroundAt(Kit("CLIN", shape == 1 ? 43 : 41, true, r, top + offset * .32f,
                yaw + turn), top.y, shape == 1 ? 90 : 0);
            if (room.Story == RoomArchetype.Crowded || room.Id == "P102" && slot == 0)
                GroundAt(Kit("WARD", 38, true, r, under, yaw - turn, .86f), bed.y);
            else if (room.Story == RoomArchetype.Leaking || room.Story == RoomArchetype.Sealed)
                GroundAt(Kit("HYGN", 29, true, r, under, yaw - turn), bed.y);
            else
            {
                float skew = slot == room.SkewedBed ? room.BedAngle : 0;
                GroundAt(Kit("WARD", 28 + 2 * (room.Story == RoomArchetype.Discharged ? 0 : shape),
                    true, r, bed - axis * Vector3.forward * .36f, yaw + skew + turn * .17f, .87f),
                    bed.y + (slot == 0 || room.Id == "P102" || wide ? .709f : .766f));
            }
            if (slot != 0) return;
            if (room.Story == RoomArchetype.Leaking)
            {
                Decal(room.Id + " · Leak", "PuddleMirror", bed + axis * new Vector3(.76f, .01f, -.7f),
                    Vector3.up, 1.48f, .96f, .10f, r, .88f, turn, 22f);
                Decal(room.Id + " · PlasterCrumb", "PlasterCrumbScatter", bed + axis * new Vector3(.45f, .009f, .62f),
                    Vector3.up, 1.18f, .76f, .09f, r, .86f, yaw, 22f);
            }
            if (room.Story == RoomArchetype.Ransacked)
            {
                PlaceReal("AdminArchive", "SpilledFoldersFloor", r, spill - axis * Vector3.forward * .35f,
                    yaw + turn, false, true, scale: Vector3.one * .65f);
                Decal(room.Id + " · DragScuff", "BedDragScuff", bed + axis * new Vector3(.15f, .01f, -.85f),
                    Vector3.up, 1.32f, 1.05f, .09f, r, .82f, turn, 22f);
            }
            if (room.Story == RoomArchetype.Interrupted)
            {
                GroundAt(PlaceBlenderModel("CTCC_LOC03_WardStool", r,
                    bed - axis * Vector3.forward * 1.35f + room.Shift(76), turn, false, true, castShadows: false), bed.y, 94);
                Decal(room.Id + " · IodineSpill", "PovidineSpill", spill + axis * new Vector3(.12f, .01f, -.18f),
                    Vector3.up, .64f, .56f, .09f, r, .86f, turn, 22f);
            }
            Debug.Log($"CTCC_DRESSING_BAYS {room.Id} {room.Story}");
        }


        private void DressClutter()
        {
            var ward = zones["LOC03"];
            var b = Group("P101 · 2005", ward.report);
            var r = Group("P101 · 2012", ward.real);
            GroundAt(Kit("WARD", 28, false, b, new Vector3(7.25f, 0, 6.36f), -3), .77f);
            GroundAt(Kit("CLIN", 37, false, b, new Vector3(7.99f, 0, 7.63f), -7), .758f);
            GroundAt(Kit("CLIN", 43, false, b, new Vector3(7.912f, 0, 7.63f), 12, .69f), .767f);
            GroundAt(PlaceBlenderModel("CTCC_PROP_WardEnamelCup", b, new Vector3(8.06f, 0, 7.64f),
                -22, false, castShadows: false), .767f);
            GroundAt(Kit("CLIN", 39, true, r, new Vector3(8.19f, 0, 7.32f), 23), .002f);
            // Continue from the end of the existing IV stand's short loop.
            var tube = new Vector3(9.59f, 0, 7.45f) + Quaternion.Euler(0, -42, 0) * new Vector3(.148f, 1.16f, .025f);
            foreach (bool aged in new[] { false, true })
            {
                Transform layer = aged ? r : b;
                Kit("WARD", 34, aged, layer, new Vector3(10.04f, 1.045f, 7.961f));
                Kit("CLIN", aged ? 49 : 45, aged, layer, tube, 31);
                GroundAt(Kit("CLIN", 53, aged, layer, new Vector3(8.05f, 0, 2.61f), aged ? 18 : -13), 0);
                var lead = Kit("MEP", 53, aged, layer, new Vector3(5.78f, 2.54f, 3.27f), -90);
                lead.transform.localScale = new Vector3(.68f, aged ? 1.09f : 1.16f, 1);
            }
            GroundAt(PlaceBlenderModel("CTCC_PROP_WardEnamelCup", r, new Vector3(11.37f, 0, 7.26f),
                -15, false, true, castShadows: false), 0, 176);
            GroundAt(Kit("CLIN", 51, true, r, new Vector3(6.25f, 0, 2.59f), 21), 0);
            GroundAt(Kit("HYGN", 29, true, r, new Vector3(6.31f, 0, 2.26f), -8, .82f), 0);
            GroundAt(PlaceBlenderModel("CTCC_LOC03_WardStool", r, new Vector3(8.96f, 0, 3.28f),
                71, false, true, castShadows: false), 0, 92);
            // Separate from the interactive B curtain. No furniture or trail in the fourth bay.
            Kit("WARD", 36, true, r, new Vector3(10.72f, 2.74f, 4.28f));
            // Slipped-ring diagonally sagging R curtain on mid-ward entrance track (replaces static intact cloth in R!)
            Kit("WARD", 36, true, r, new Vector3(6.52f, 2.75f, 5.68f));
            Decal("Outlet adhesive", "DressingTape", new Vector3(11.66f, 1.31f, 2.01f),
                Vector3.forward, .16f, .35f, .075f, r, .84f, -9);
            Decal("Headboard gouge", "DressingScratch", new Vector3(11.55f, .82f, 2.01f),
                Vector3.forward, 1.12f, .24f, .08f, r, .87f, -3);
            Decal("Bed recess dust", "DressingDust", new Vector3(11.55f, .009f, 3.04f),
                Vector3.up, 1.14f, 2.19f, .07f, r, .84f, -1);
            Kit("HYGN", 29, true, r, new Vector3(8.59f, 0, 7.83f), 8);
            // DEC-WORLD-18: 3D fallen plaster/brick rubble piles under P.101 east & south wall spalls (strictly outside Bed 4 alcove!)
            GroundAt(Kit("HYGN", 29, true, r, new Vector3(13.38f, 0, 6.20f), -72, .92f), 0);
            GroundAt(Kit("HYGN", 29, true, r, new Vector3(13.34f, 0, 7.28f), 118, .85f), 0);
            GroundAt(Kit("HYGN", 29, true, r, new Vector3(8.85f, 0, 2.22f), 26, .95f), 0);
            // P.101 layered horror decals: antiseptic spill, fallen plaster crumbs, caster drag arcs, wind-blown corner drift, door scuffs
            Decal("P101 · PovidineSpill_Bed2", "PovidineSpill", new Vector3(11.52f, .010f, 7.04f),
                Vector3.up, .72f, .64f, .09f, r, .88f, 24f, 22f);
            Decal("P101 · PovidineSpill_Bin", "PovidineSpill", new Vector3(6.48f, .010f, 2.52f),
                Vector3.up, .56f, .48f, .09f, r, .82f, -38f, 22f);
            Decal("P101 · DressingStain_Sink", "DressingStain", new Vector3(13.14f, .010f, 6.56f),
                Vector3.up, .52f, .74f, .08f, r, .84f, 14f, 22f);
            Decal("P101 · PuddleMirror_Sink", "PuddleMirror", new Vector3(13.12f, .010f, 6.62f),
                Vector3.up, 1.38f, 1.65f, .10f, r, .88f, -8f, 22f);
            Decal("P101 · PlasterCrumb_East", "PlasterCrumbScatter", new Vector3(13.34f, .009f, 6.26f),
                Vector3.up, 1.42f, .86f, .09f, r, .90f, -90f, 22f);
            Decal("P101 · PlasterCrumb_South", "PlasterCrumbScatter", new Vector3(8.82f, .009f, 2.34f),
                Vector3.up, 1.48f, .88f, .09f, r, .88f, 180f, 22f);
            Decal("P101 · BedDragScuff_Bed1", "BedDragScuff", new Vector3(8.18f, .010f, 6.55f),
                Vector3.up, 1.24f, 1.12f, .09f, r, .84f, 22f, 22f);
            Decal("P101 · BedDragScuff_Bed3", "BedDragScuff", new Vector3(8.92f, .010f, 3.45f),
                Vector3.up, 1.32f, 1.18f, .09f, r, .82f, -34f, 22f);
            Decal("P101 · WindDrift_NW", "CornerWindDrift", new Vector3(6.18f, .009f, 7.52f),
                Vector3.up, 1.18f, 1.18f, .09f, r, .88f, 0f, 22f);
            Decal("P101 · WindDrift_SW", "CornerWindDrift", new Vector3(6.22f, .009f, 2.46f),
                Vector3.up, 1.15f, 1.15f, .09f, r, .86f, 90f, 22f);
            Decal("P101 · DoorKickGrime", "DoorKickGrime", new Vector3(5.72f, .34f, 4.76f),
                Vector3.right, 1.12f, .66f, .10f, r, .82f, 0f, 22f);
            Decal("P101 · EntryWetStep", "DressingStep", new Vector3(6.32f, .011f, 4.86f),
                Vector3.up, .22f, .38f, .08f, r, .80f, 72f, 22f);
            PlaceReal("AdminArchive", "SpilledFoldersFloor", r, new Vector3(9.01f, .003f, 7.74f),
                -13, false, true, scale: Vector3.one * .46f);
            DressReception();
            DressHallEdges();
        }

        private void DressReception()
        {
            var zone = zones["LOC02"];
            var b = Group("Counter wings · 2005", zone.report);
            var r = Group("Counter wings · 2012", zone.real);
            var room = new RoomVariation("LOC02");
            foreach (bool aged in new[] { false, true })
            {
                var layer = aged ? r : b;
                Kit("MEP", 51, aged, layer, new Vector3(1.59f, 1.129f, -2.96f), 143);
                var cable = Kit("MEP", 53, aged, layer, new Vector3(1.03f, 1.127f, -4.1f), 180);
                cable.transform.localScale = new Vector3(1, aged ? 1.018f : 1.045f, 1);
                GroundAt(Kit("MEP", 55, aged, layer, new Vector3(.60f, 0, -4.11f), 15), 0);
                var file = PlaceLib("LIB-WARD-015", layer, new Vector3(1.31f, 0, -1.67f),
                    -90 + (aged ? 18 : 7), false, aged, Vector3.one * .65f);
                GroundAt(file, 1.128f, aged ? 12 : 0);
                GroundAt(Kit("HYGN", 23, aged, layer, new Vector3(.48f, 0, -1.68f), -13, .82f), 0);
                GroundAt(Kit("HYGN", 29, aged, layer, new Vector3(.50f, 0, -1.96f), 27, .57f), 0);
                GroundAt(Kit("HYGN", 31, aged, layer, new Vector3(-.24f, 0, -6.41f), -18), 0, aged ? 17 : 4);
            }
            PlaceLib("LIB-HYGN-018", zone.permanent, new Vector3(-.985f, 1.24f, -5.13f), -90, true);
            GroundAt(Kit("CLIN", 51, false, b, new Vector3(1.54f, 0, -4.91f), 11), 1.128f);
            GroundAt(Kit("CLIN", 43, false, b, new Vector3(1.36f, 0, -4.92f), -10), 1.128f);
            for (int i = 0; i < 3; i++)
            {
                var at = new Vector3(-.64f, 0, -2.55f - i * .79f) + room.Shift(i);
                GroundAt(Kit("HYGN", 25, true, r, at, -90 + room.Yaw(i)), 0);
            }
            GroundAt(Kit("WARD", 38, true, r, new Vector3(8.29f, 0, -5.21f), 76, .9f), .446f);
            GroundAt(Kit("CLIN", 43, true, r, new Vector3(8.25f, 0, -5.54f), -26), 0, 90);
            GroundAt(Kit("HYGN", 29, true, r, new Vector3(8.06f, 0, -5.33f), 85), 0);
            // DEC-WORLD-18: 3D plaster rubble piles beneath LOC02 east & north wall spalls + ransacked counter-rear clutter
            GroundAt(Kit("HYGN", 29, true, r, new Vector3(8.68f, 0, -4.64f), 112, .92f), 0);
            GroundAt(Kit("HYGN", 29, true, r, new Vector3(7.46f, 0, -0.30f), 18, .88f), 0);
            GroundAt(Kit("HYGN", 29, true, r, new Vector3(2.42f, 0, -7.58f), -34, .82f), 0);
            Decal("Filter drip", "DressingPuddle", new Vector3(-.13f, .01f, -6.2f),
                Vector3.up, .54f, .34f, .065f, r, .89f, -13);
            Decal("LOC02 · CoolerPuddleMirror", "PuddleMirror", new Vector3(-.18f, .010f, -6.08f),
                Vector3.up, 1.28f, 1.08f, .10f, r, .90f, 19f, 22f);
            Decal("LOC02 · EntryPuddleMirror", "PuddleMirror", new Vector3(4.18f, .010f, -6.78f),
                Vector3.up, 2.25f, 1.75f, .10f, r, .92f, -14f, 22f);
            Decal("LOC02 · EntryPuddleMirror2", "PuddleMirror", new Vector3(3.45f, .010f, -5.12f),
                Vector3.up, 1.68f, 1.25f, .10f, r, .86f, 28f, 22f);
            Decal("LOC02 · PlasterCrumb_East", "PlasterCrumbScatter", new Vector3(8.62f, .009f, -4.65f),
                Vector3.up, 1.52f, .92f, .09f, r, .90f, -90f, 22f);
            Decal("LOC02 · PlasterCrumb_North", "PlasterCrumbScatter", new Vector3(7.45f, .009f, -0.34f),
                Vector3.up, 1.58f, .92f, .09f, r, .88f, 0f, 22f);
            Decal("LOC02 · BenchDragScuff_Center", "BedDragScuff", new Vector3(6.08f, .010f, -5.62f),
                Vector3.up, 1.45f, 1.75f, .09f, r, .84f, 11f, 22f);
            Decal("LOC02 · BenchDragScuff_East", "BedDragScuff", new Vector3(8.18f, .010f, -5.85f),
                Vector3.up, 1.25f, 1.85f, .09f, r, .82f, -8f, 22f);
            Decal("LOC02 · BenchDragScuff_South", "BedDragScuff", new Vector3(6.74f, .010f, -7.24f),
                Vector3.up, 1.88f, 1.05f, .09f, r, .82f, 9f, 22f);
            Decal("LOC02 · WindDrift_SW", "CornerWindDrift", new Vector3(0.15f, .009f, -7.42f),
                Vector3.up, 1.32f, 1.32f, .09f, r, .88f, 90f, 22f);
            Decal("LOC02 · WindDrift_SE", "CornerWindDrift", new Vector3(8.38f, .009f, -7.42f),
                Vector3.up, 1.28f, 1.28f, .09f, r, .86f, 180f, 22f);
            Decal("LOC02 · DoorKickGrime_EntryW", "DoorKickGrime", new Vector3(2.85f, .34f, -7.95f),
                Vector3.forward, 1.10f, .66f, .10f, r, .82f, 0f, 22f);
            Decal("LOC02 · DoorKickGrime_EntryE", "DoorKickGrime", new Vector3(5.15f, .34f, -7.95f),
                Vector3.forward, 1.10f, .66f, .10f, r, .82f, 0f, 22f);
            Decal("LOC02 · EntryWetStep2", "DressingStep", new Vector3(3.72f, .011f, -5.84f),
                Vector3.up, .22f, .38f, .08f, r, .78f, 16f, 22f);
            Decal("LOC02 · CounterBaseScratch", "DressingScratch", new Vector3(2.09f, .44f, -3.48f),
                Vector3.right, 1.55f, .24f, .09f, r, .82f, -2f, 22f);
            foreach (int side in new[] { -1, 1 })
            {
                var at = new Vector3(4 + side * 1.54f, .008f, -7.69f);
                Kit("HYGN", 29, true, r, at, side * 21);
                Decal("Windfall " + side, "FallenLeaves", at, Vector3.up, .94f, .47f, .09f, r, .79f, side * 18, 22);
            }
            Decal("Wet sole", "DressingStep", new Vector3(4.42f, .013f, -6.66f),
                Vector3.up, .17f, .31f, .07f, r, .76f, -11);
        }


        private void DressHallEdges()
        {
            var ward = zones["LOC03"];
            var staff = Group("STAFF · 2012", ward.real);
            var cart = Kit("HYGN", 27, true, staff, new Vector3(-.8f, 0, 14.35f), -84);
            FitWallBand(cart, -1, 1, 0);
            foreach (var (id, x) in new[] { (37, -.105f), (51, .182f) })
            {
                var p = cart.transform.TransformPoint(new Vector3(-x, .797f - x * .085f, 0));
                var load = Kit("CLIN", id, true, staff, p, -84, .85f * cart.transform.localScale.x);
                load.transform.Rotate(Vector3.forward, 4.87f, Space.Self);
                if (RenderBounds(load).max.x > -.6f) throw new InvalidOperationException("Cart outside staff edge");
            }
            FitWallBand(Kit("HYGN", 23, true, staff, new Vector3(-.8f, 0, 15.14f), 17), -1, 1, 0);
            Decal("Dried iodine", "DressingStain", new Vector3(-.81f, .012f, 13.76f),
                Vector3.up, .23f, .46f, .08f, staff, .84f, -9);
            // DEC-WORLD-18: Dense HALL & STAFF horror decals + wall-band plaster rubble (strictly clear of walkways!)
            Decal("STAFF · PovidineSpill_Cart", "PovidineSpill", new Vector3(-.36f, .010f, 13.92f),
                Vector3.up, .84f, .72f, .09f, staff, .90f, 18f, 22f);
            Decal("STAFF · PovidineSpill_Bin", "PovidineSpill", new Vector3(.38f, .010f, 10.72f),
                Vector3.up, .66f, .58f, .09f, staff, .86f, -32f, 22f);
            Decal("STAFF · PuddleMirror_Mid", "PuddleMirror", new Vector3(.08f, .010f, 8.85f),
                Vector3.up, 1.45f, 1.95f, .10f, staff, .88f, 11f, 22f);
            Decal("STAFF · StretcherGouge_W", "StretcherWallGouge", new Vector3(-.98f, .86f, 6.20f),
                Vector3.right, 2.20f, .46f, .12f, staff, .88f, 0f, 22f);
            Decal("STAFF · StretcherGouge_W2", "StretcherWallGouge", new Vector3(-.98f, .86f, 12.60f),
                Vector3.right, 2.10f, .44f, .12f, staff, .86f, 0f, 22f);
            Decal("STAFF · WindDrift_N", "CornerWindDrift", new Vector3(-.52f, .009f, 15.25f),
                Vector3.up, 1.15f, 1.15f, .09f, staff, .86f, 0f, 22f);
            Decal("STAFF · DoorKickGrime", "DoorKickGrime", new Vector3(1.08f, .34f, 7.50f),
                Vector3.left, 1.18f, .66f, .10f, staff, .84f, 0f, 22f);
            Decal("HALL · StretcherGouge_E1", "StretcherWallGouge", new Vector3(5.49f, .86f, 2.85f),
                Vector3.left, 2.35f, .48f, .12f, ward.real, .90f, 0f, 22f);
            Decal("HALL · StretcherGouge_E2", "StretcherWallGouge", new Vector3(5.49f, .86f, 7.85f),
                Vector3.left, 2.45f, .48f, .12f, ward.real, .90f, 0f, 22f);
            Decal("HALL · StretcherGouge_W1", "StretcherWallGouge", new Vector3(2.51f, .86f, 11.40f),
                Vector3.right, 2.30f, .46f, .12f, ward.real, .88f, 0f, 22f);
            Decal("HALL · PuddleMirror_S", "PuddleMirror", new Vector3(4.35f, .010f, 5.55f),
                Vector3.up, 1.85f, 2.40f, .10f, ward.real, .90f, -6f, 22f);
            Decal("HALL · PuddleMirror_N", "PuddleMirror", new Vector3(3.52f, .010f, 11.15f),
                Vector3.up, 1.75f, 2.20f, .10f, ward.real, .88f, 14f, 22f);
            Decal("HALL · PlasterCrumb_E", "PlasterCrumbScatter", new Vector3(5.16f, .009f, 6.55f),
                Vector3.up, 1.52f, .78f, .09f, ward.real, .90f, -90f, 22f);
            Decal("HALL · WindDrift_Pilaster", "CornerWindDrift", new Vector3(2.96f, .009f, 9.85f),
                Vector3.up, 1.18f, 1.18f, .09f, ward.real, .86f, 90f, 22f);
            Decal("HALL · DoorKickGrime_101", "DoorKickGrime", new Vector3(5.49f, .34f, 4.76f),
                Vector3.left, 1.18f, .66f, .10f, ward.real, .86f, 0f, 22f);
            Decal("HALL · WetStep_Mid", "DressingStep", new Vector3(4.12f, .011f, 6.45f),
                Vector3.up, .22f, .38f, .08f, ward.real, .80f, 4f, 22f);
            FitWallBand(Kit("HYGN", 29, true, ward.real, new Vector3(5.30f, 0, 6.55f), -82), 5.5f, -1, 0);
            FitWallBand(Kit("HYGN", 29, true, ward.real, new Vector3(2.70f, 0, 4.42f), 74), 2.5f, 1, 0);
            foreach (var (zone, wall, inward, y, z) in new[] {
                (ward, 5.5f, -1, 0f, 10.77f), (ward, -1f, 1, 0f, 10.62f),
                (zones["LOC05"], 7.4f, -1, WardLevel, 34.17f) })
            {
                foreach (bool aged in new[] { false, true })
                {
                    var parent = aged ? zone.real : zone.report;
                    var duct = Kit("MEP", 57, aged, parent, new Vector3(wall, y, z), -90 * inward);
                    FitWallBand(duct, wall, inward, y + 1.61f);
                }
                FitWallBand(Kit("HYGN", 29, true, zone.real, new Vector3(wall, y, z), 86), wall, inward, y);
                Decal("Stretcher abrasion", "DressingScratch", new Vector3(wall + .014f * inward, y + .85f, z),
                    Vector3.right * inward, 1.65f, .16f, .123f, zone.real, .93f, 2);
                Decal("Conduit flake", "PaintLoss", new Vector3(wall + .01f * inward, y + 1.59f, z),
                    Vector3.right * inward, .72f, .46f, .09f, zone.real, .79f, 11, 22);
            }
            FitWallBand(Kit("HYGN", 29, true, ward.real, new Vector3(2.7f, 0, 15.55f), 81), 2.5f, 1, 0);
            foreach (bool aged in new[] { false, true })
                FitWallBand(Kit("HYGN", 21, aged, aged ? ward.real : ward.report,
                    new Vector3(13.49f, 0, 6.36f), aged ? 21 : -17), 13.7f, -1, 0);
        }

        // The final pass also works on a previously saved layout. Only non-GI,
        // non-solid props are edited, leaving the baked architecture untouched.
        public static void RefreshDressingContacts()
        {
            var library = AssetDatabase.LoadAssetAtPath<HospitalPropLibraryAsset>(HospitalPropLibraryAsset.AssetPath);
            foreach (var scene in new[] { "LOC02_Reception", "LOC03_Ward101", "Campus_Interiors" })
                UpdateRegion(scene, region =>
                {
                    foreach (bool aged in new[] { false, true })
                    {
                        var layer = (aged ? region.realProps : region.reportProps).transform;
                        const string group = "Dressing · Ward care";
                        var old = layer.Find(group);
                        if (old) UnityEngine.Object.DestroyImmediate(old.gameObject);
                        var mount = Group(group, layer);
                        var props = layer.GetComponentsInChildren<Transform>(true);
                        void Detail(string family, int id, Vector3 at, float yaw, float tilt = 0, float scale = 1)
                        {
                            var item = library.Find($"LIB-{family}-{id + (aged ? 1 : 0):000}");
                            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(item.prefabPath);
                            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, mount);
                            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                            go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, 180 + yaw, 0));
                            go.transform.localScale = Vector3.one * scale;
                            GroundAt(go, at.y, tilt);
                            ConfigureDressingProp(go);
                        }

                        foreach (var t in props)
                        {
                            var at = t.position;
                            if (t.name.StartsWith("LIB-WARD-005 ", StringComparison.Ordinal) && aged && region.zoneId != "LOC03")
                            {
                                // Only a torn foil strip survives at the dry outer lip.
                                // The cabinet centre holds the bottle or kidney dish.
                                float sign = Mathf.Sin(at.x * 11 + at.z * 23 + at.y) > 0 ? 1 : -1;
                                Detail("CLIN", 39, at + Vector3.up * .758f + t.right * (.181f * sign) +
                                    t.forward * .134f, t.eulerAngles.y + 9 * sign, 0, .83f);
                            }
                            if (region.zoneId == "LOC02" && at.x < 0 && !aged && t.name.StartsWith("LIB-HYGN-031 "))
                            {
                                // Dry cups on the cooler's lower shelf. In R they have fallen off it.
                                t.position = new Vector3(-.61f, .191f, -6.18f);
                                GroundAt(t.gameObject, .191f);
                            }
                            if (region.zoneId != "LOC03") continue;
                            if ((t.name.StartsWith("LIB-HYGN-021 ") || t.name.StartsWith("LIB-HYGN-022 ")) && at.x > 13)
                                t.position = new Vector3(at.x, at.y, 5.94f);
                            if ((t.name.StartsWith("LIB-WARD-034 ") || t.name.StartsWith("LIB-WARD-035 ")) && Mathf.Abs(at.x - 10.04f) < .01f)
                                t.position = new Vector3(10.04f, 1.113f, 7.93f);
                        }
                        if (region.zoneId != "LOC03") continue;
                        // A dressing change interrupted at the foot of the IV stand.
                        // On R the bowl and gauze have fallen beside the empty stool.
                        Vector3 bowl = aged ? new Vector3(11.87f, 0, 7.11f) : new Vector3(11.72f, .48f, 7.56f);
                        Detail("CLIN", 41, bowl, aged ? 43 : -18);
                        Detail("CLIN", 51, bowl + (aged ? new Vector3(.24f, 0, .11f) : Vector3.up * .006f), 9, 0, .78f);
                        Detail("CLIN", 55, new Vector3(10.12f, 0, 6.45f), aged ? 24 : -12);
                        // Family corner. Keep the third drawer, footboard and bin pedal clear.
                        Detail("WARD", 38, new Vector3(7.06f, 0, 3.4f), aged ? 73 : -23, 0, .87f);
                        Detail("CLIN", 43, new Vector3(6.86f, 0, 3.16f), -17, aged ? 90 : 0);
                        Detail("HYGN", 31, new Vector3(7.13f, 0, 3.10f), 19, aged ? 80 : 0);
                        Detail("CLIN", 39, new Vector3(aged ? 8.71f : 7.22f, .004f, aged ? 2.93f : 3.31f), -16);
                        Detail("CLIN", 51, new Vector3(7.19f, 0, 3.66f), 18);
                        if (aged) Detail("CLIN", 43, new Vector3(7.78f, 0, 7.28f), -23, 90);
                    }
                });
        }


        private void PrepareDressingDecals()
        {
            var shader = Shader.Find("CTCC/Dressing Decal");
            if (!shader || ShaderUtil.ShaderHasError(shader))
                throw new InvalidOperationException("Dressing decal shader unavailable");
            foreach (var (key, cell, color, gloss) in new[] {
                ("Scratch", 0, new Color(.20f, .18f, .15f), .27f),
                ("Stain", 1, new Color(.45f, .22f, .079f), .34f),
                ("Tape", 1, new Color(.93f, .83f, .56f), .37f),
                ("Step", 2, new Color(.29f, .32f, .29f), .79f),
                ("Puddle", 3, new Color(.44f, .49f, .48f), .96f),
                ("Dust", 4, new Color(.34f, .30f, .22f), .12f) })
            {
                string name = "Dressing" + key;
                string path = Root + "/Generated/Materials/Decal_" + name + ".mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(shader);
                    AssetDatabase.CreateAsset(mat, path);
                }
                mat.SetTexture("_Atlas", Tex("CAMPUS2_Dressing_R"));
                mat.SetColor("_Tint", color);
                mat.SetFloat("_Cell", cell);
                mat.SetFloat("_Smoothness", gloss);
                mat.enableInstancing = true;
                EditorUtility.SetDirty(mat);
                decalMaterials[name] = mat;
            }
        }
    }
}
