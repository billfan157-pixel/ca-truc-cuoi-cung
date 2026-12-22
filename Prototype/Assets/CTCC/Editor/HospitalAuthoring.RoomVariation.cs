using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CTCC.Editor
{
    public sealed partial class HospitalAuthoring
    {
        private enum RoomArchetype { Discharged, Interrupted, Crowded, Ransacked, Leaking, Sealed }

        // Independent streams per slot. Editing another ward never changes this layout.
        private readonly struct RoomVariation
        {
            public readonly string Id;
            public readonly RoomArchetype Story;
            private readonly uint seed;

            public RoomVariation(string id)
            {
                Id = id;
                uint hash = 2166136261u;
                foreach (char c in id) hash = unchecked((hash ^ c) * 16777619u);
                seed = hash;
                Story = id switch
                {
                    "P201" or "101-1" => RoomArchetype.Discharged,
                    "P102" or "101-2" or "P207" => RoomArchetype.Interrupted,
                    "P202" or "101-3" => RoomArchetype.Crowded,
                    "P204" or "LOC02" => RoomArchetype.Ransacked,
                    "P206" or "P203" => RoomArchetype.Leaking,
                    "P205" or "101-4" => RoomArchetype.Sealed,
                    _ when id.StartsWith("KC-F", StringComparison.Ordinal) =>
                        (RoomArchetype)((id[4] - '1' + id[7] - '1' + 2) % 6),
                    _ => (RoomArchetype)(hash % 6)
                };
            }

            public float Sample(int slot)
            {
                uint n = unchecked(seed + (uint)slot * 0x9e3779b9u);
                n = unchecked((n ^ (n >> 16)) * 0x7feb352du);
                n = unchecked((n ^ (n >> 15)) * 0x846ca68bu);
                return ((n ^ (n >> 16)) & 0xffff) / 65535f;
            }

            private float Signed(int key, float low, float high) =>
                Mathf.Lerp(low, high, Sample(key)) * (Sample(key + 101) < .5f ? -1 : 1);
            public float Yaw(int slot) => Signed(5 * slot, 6f, 28f);
            public Vector3 Shift(int slot) => Quaternion.Euler(0, Sample(5 * slot + 1) * 360f, 0)
                * Vector3.right * Mathf.Lerp(.04f, .12f, Sample(5 * slot + 2));
            public int SkewedBed => Id == "P102" ? 3 : Mathf.Min(3, (int)(Sample(71) * 4));
            public float BedAngle => Signed(72, 1.5f, 3.5f);
            public float Curtain(int side) => Mathf.Lerp(.23f, Story == RoomArchetype.Sealed ? .72f : .49f, Sample(73 + side));
            public bool Tucked(int slot) => Story == RoomArchetype.Discharged || (Story != RoomArchetype.Interrupted && Sample(82 + slot) > .48f);
        }

        // Only the visual changes layer. Fixed footprint, headwall and interaction roots stay in place.
        private void VariedBed(RoomVariation room, int slot, Transform fixedRoot, Transform working,
            Transform vacant, Vector3 at, float yaw, bool modular, bool cleared = false)
        {
            void Bed(Transform parent, float angle, bool paired, bool aged)
            {
                if (!modular)
                {
                    PlaceBlenderModel("CTCC_PROP_WardBed", parent, at, angle, paired, aged, castShadows: false);
                    return;
                }
                PlaceBlenderPart("CTCC_PROP_Ward102Bed", "Frame", parent, at, angle, paired, aged);
                if (!aged || !cleared)
                    PlaceBlenderPart("CTCC_PROP_Ward102Bed", "Mattress", parent, at, angle, paired, aged);
            }
            if (slot == room.SkewedBed || cleared)
            {
                Bed(working, yaw, false, false);
                Bed(vacant, yaw + (slot == room.SkewedBed ? room.BedAngle : 0), false, true);
            }
            else Bed(fixedRoot, yaw, true, false);
        }

        private void DressFamilyBay(string id, Transform b, Transform fixedRoot, float y, float x0, float x1,
            float near, float far, bool wideWard)
        {
            var room = new RoomVariation(id);
            var life = Group(id + " · " + room.Story, b);
            float mid = (x0 + x1) * .5f;
            float left = x0 + 1.21f, right = x1 - 1.21f;
            for (int side = 0; side < 2; side++)
            for (int row = 0; row < 2; row++)
            {
                int index = 2 * side + row;
                var bed = new Vector3(side == 0 ? left : right, y, row == 0 ? near : far);
                float yaw = side == 0 ? -90f : 90f;
                if (wideWard || index != 1)
                    PlaceLib("LIB-WARD-022", life, bed, yaw, false);
                if (index == 1 || index == 2 || (index == 3 && room.Story == RoomArchetype.Crowded))
                    PlaceLib("LIB-WARD-023", life, bed + Vector3.up * .722f, yaw, false);
            }
            float z = wideWard ? far - .78f : near + .78f;
            PlaceLib("LIB-WARD-024", life, new Vector3(x1 - (wideWard ? .44f : .39f), y + .758f, z),
                90f + room.Yaw(2) * .26f, false, scale: Vector3.one * .91f);
            var stool = new Vector3(x1 - (wideWard ? 2.18f : 1.25f), y, (near + far) * .5f);
            PlaceLib("LIB-WARD-025", life, stool + room.Shift(3), room.Yaw(3), false);
            float wallZ = wideWard ? far + .94f : near - .80f;
            if (room.Story != RoomArchetype.Discharged)
                PlaceLib("LIB-WARD-026", life, new Vector3(mid, y, wallZ) + room.Shift(4),
                    (wideWard ? 0 : 180) + room.Yaw(4), false, scale: new Vector3(.86f, 1f, .78f));
            if (room.Story == RoomArchetype.Leaking)
                PlaceReal("WardLife", "WetFloorAndMopSet", life, new Vector3(left + .33f, y, near - .84f),
                    180f + room.Yaw(6), false, scale: Vector3.one * .73f);
            if (wideWard)
                PlaceLib("LIB-MEP-044", fixedRoot, new Vector3(mid - .42f, y + 1.38f, near - 1.44f), 180f);
        }

        private static Bounds RenderBounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.enabled).ToArray();
            if (renderers.Length == 0) throw new InvalidOperationException("Empty prop: " + go.name);
            var result = renderers[0].bounds;
            foreach (var r in renderers) result.Encapsulate(r.bounds);
            return result;
        }

        // Blender's -Y fronts import facing the holder's +Z. The left stile is +X
        // after handedness conversion. Never rotate the solid proxy or the OBS101D root.
        private static void PoseCabinet(GameObject cabinet, float angle, float extension, bool interactive = false,
            bool hingeFail = false, float drawerTwist = 0f)
        {
            Transform t = cabinet.transform;
            var door = Named(t, "CabinetDoor");
            var drawer = Named(t, "CabinetDrawer");
            var body = Named(t, "CabinetCase");
            var relative = t.InverseTransformPoint(door.GetComponent<MeshRenderer>().bounds.center)
                         - t.InverseTransformPoint(body.GetComponent<MeshRenderer>().bounds.center);
            float sign = Mathf.Sign(relative.z);
            if (Mathf.Abs(relative.z) < .025f)
                throw new InvalidOperationException("Cabinet front orientation: " + relative);
            var axis = t.TransformDirection(Vector3.forward * sign);
            if (interactive) drawer.gameObject.SetActive(false);
            else
            {
                float ext = Mathf.Clamp(extension, 0f, .18f);
                drawer.position += axis * ext;
                if (ext > .02f && Mathf.Abs(drawerTwist) > .1f)
                {
                    // Jerked off its runners: twisted horizontally + slight front-lip droop
                    drawer.Rotate(t.up, Mathf.Clamp(drawerTwist, -6f, 6f), Space.World);
                    drawer.Rotate(t.right * sign, 2.4f, Space.World);
                }
            }
            float clampedAngle = Mathf.Clamp(angle, 0f, 62f);
            var pin = t.TransformPoint(new Vector3(sign * .227f, .315f, sign * .220f));
            door.RotateAround(pin, t.up, clampedAngle);
            if (hingeFail && clampedAngle > 8f)
            {
                // Sprung upper hinge pin in R: door sags ~10.5 deg diagonally around the lower hinge!
                var lowerPin = t.TransformPoint(new Vector3(sign * .227f, .105f, sign * .220f));
                var sagAxis = Vector3.Cross(t.up, door.TransformDirection(Vector3.right * sign)).normalized;
                if (sagAxis.sqrMagnitude < .01f) sagAxis = axis;
                door.RotateAround(lowerPin, sagAxis, -10.5f);
            }
            foreach (var part in new[] { door, drawer })
                if (PrefabUtility.IsPartOfPrefabInstance(part))
                {
                    PrefabUtility.RecordPrefabInstancePropertyModifications(part);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(part.gameObject);
                }
            var group = cabinet.GetComponent<LODGroup>();
            if (group) group.RecalculateBounds();
        }

        // Fit the rendered envelope, including handles, not just the imported origin.
        private static void FitWallBand(GameObject go, float wallX, int inward, float floor)
        {
            var bounds = RenderBounds(go);
            if (bounds.size.x > .38f)
                go.transform.localScale *= .38f / bounds.size.x;
            bounds = RenderBounds(go);
            go.transform.position += new Vector3(wallX + inward * (.01f + bounds.extents.x) - bounds.center.x,
                floor - bounds.min.y, 0);
            bounds = RenderBounds(go);
            if (go.GetComponentsInChildren<Transform>(true).Any(t => t.name.StartsWith("CTCC_REAL_Dressing", StringComparison.Ordinal)))
                ConfigureDressingProp(go);
            if (Mathf.Max(Mathf.Abs(bounds.min.x - wallX), Mathf.Abs(bounds.max.x - wallX)) > .4f ||
                go.GetComponentInChildren<Collider>(true))
                throw new InvalidOperationException("Wall clearance: " + go.name);
        }

        private void DressExistingProps()
        {
            var z = zones["LOC03"];
            var p = Group("P101 · Fixtures", z.permanent);
            var b = Group("P101 · Family", z.report);
            var r = Group("P101 · Abandoned", z.real);
            var room = new RoomVariation("101-3");
            PlaceLib("LIB-MEP-043", p, new Vector3(5.72f, 2.58f, 3.29f), -90f, true);
            PlaceLib("LIB-MEP-044", p, new Vector3(5.72f, 1.38f, 3.54f), -90f, true);
            MountWallControl("LOC03", "P101 · Công tắc", new Vector3(5.715f, 1.31f, 3.88f), 90f);
            PlaceBlenderModel("CTCC_ENV_WallOutlet", p, new Vector3(5.72f, .45f, 3.54f), -90f, castShadows: false);
            PlaceLib("LIB-WARD-023", b, new Vector3(7.9f, .012f, 3.04f), 180f, false, scale: Vector3.one * .90f);
            PlaceLib("LIB-WARD-024", b, new Vector3(8.64f, .758f, 2.40f), 180f, false, scale: Vector3.one * .9f);
            PlaceLib("LIB-WARD-025", b, new Vector3(8.94f, 0, 3.36f) + room.Shift(1), -90f + room.Yaw(1), false);
            PlaceReal("WardLife", "FamilyCareCluster", b, new Vector3(6.89f, 0, 2.55f), 180 + room.Yaw(2), false);
            PlaceReal("WardLife", "PatientBedsideClutter", r, new Vector3(8.64f, .758f, 2.40f), -157f, false, true);
            PlaceLib("LIB-WARD-026", b, new Vector3(12.39f, 0, 7.56f), 8f, false, scale: Vector3.one * .82f);
            var hall = Group("HALL · Fixtures", z.permanent);
            FitWallBand(PlaceLib("LIB-HYGN-004", hall, new Vector3(2.7f, 0, 13.52f), -90f, true), 2.50f, 1, 0);
            FitWallBand(PlaceLib("LIB-HYGN-017", z.report, new Vector3(.9f, 0, 12.58f), 90f, false), 1.1f, -1, 0);
            FitWallBand(PlaceLib("LIB-CLIN-013", z.report, new Vector3(-.8f, 0, 14.36f), -84f, false), -1f, 1, 0);
            FitWallBand(PlaceReal("WardLife", "CrutchesAndStools", hall, new Vector3(5.30f, 0, 11.78f), 90f), 5.5f, -1, 0);
            var reception = zones["LOC02"];
            PlaceReal("AdminArchive", "SpilledFoldersFloor", reception.real, new Vector3(.37f, 0f, -4.57f),
                -12f, false, true, scale: Vector3.one * .73f);
            PlaceLib("LIB-WARD-024", reception.report, new Vector3(7.51f, 0, -7.06f), -19f, false);
        }

        private int CountAlcoveIntrusions()
        {
            var z = zones["LOC03"];
            var alcove = new Bounds(new Vector3(12.04f, 1.8f, 3.28f), new Vector3(3.32f, 3.6f, 2.60f));
            int violations = 0;
            foreach (Transform root in new[] { z.permanent, z.report, z.real })
            foreach (var node in root.GetComponentsInChildren<Transform>(true))
            {
                if (!node.name.StartsWith("LIB-", StringComparison.Ordinal)) continue;
                // The distressed replacement cloth belongs to the original track.
                if (node.name.StartsWith("LIB-WARD-037 ", StringComparison.Ordinal) && node.IsChildOf(z.real)) continue;
                var bounds = RenderBounds(node.gameObject);
                if (bounds.Intersects(alcove) || node.GetComponentInChildren<Collider>(true))
                {
                    Debug.LogError("DEC-WORLD-15 clearance: " + node.name + " " + bounds);
                    violations++;
                }
            }
            return violations;
        }

        // Rebuild and verify the authored geometry before the expensive final lighting pass.
        public static void RebuildDressingLayout()
        {
            AssetDatabase.Refresh();
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-ctcc-rebuild-library") >= 0)
                HospitalPropLibraryBuilder.RebuildAndVerifyLibrary();
            new HospitalAuthoring(true, true).Generate(true);
            UpgradeMaterialRelief();
            UpdateRebirthTwo();
            UpdateWeathering();
            FinalizeDressing();
            VerifyDressing();
            Debug.Log("CTCC_DRESSING_LAYOUT saved");
        }
    }
}
