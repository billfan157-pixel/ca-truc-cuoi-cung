using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace CTCC.Editor
{
    public sealed partial class HospitalAuthoring
    {
        // TCVN 9213:2012 §6.1.2, §6.3 and §6.4.2, with its references to
        // TCVN 4470:2012 §6.1.2 and Table 6. The checks use Unity metres.
        private readonly List<(string id, Vector3 center, Vector3 axis, float minimum, bool inReport)> hospitalDoors = new();
        private readonly List<(string id, Vector3 center, float minimum, int bedCount)> hospitalWards = new();
        private readonly HashSet<Collider> hospitalWalls = new();

        private void RecordDoor(Transform jamb, string id, float min, bool inReport = false)
        {
            hospitalDoors.Add((id, jamb.TransformPoint(new Vector3(0, .79f, 0)), jamb.right, min, inReport));
        }

        private void RecordWardArea(Transform ward, string id, Vector3 point, float minPerBed, int bedCount = 4)
        {
            hospitalWards.Add((id, ward.TransformPoint(point), minPerBed, bedCount));
        }

        private void VerifyHospitalDimensions()
        {
            int passed = 0, failed = 0;
            void Report(string kind, string id, float value, float min, string context, bool exact = false)
            {
                bool pass = float.IsFinite(value) && (exact ? value == min : value + .005f >= min);
                if (pass) passed++;
                else failed++;
                Debug.Log("CTCC_HOSPITAL_DIMENSION " + string.Format(CultureInfo.InvariantCulture,
                    "{0}\t{1}\t{2:0.00}\t{3:0.00}\t{4}\t{5}", kind, id, value, min, pass ? "PASS" : "FAIL", context));
            }

            void Corridor(string id, float min, Vector3 across, params Vector3[] stations)
            {
                float narrowest = float.PositiveInfinity;
                foreach (var station in stations)
                {
                    float span = MeasuredSpan(station, across, 6f);
                    if (!float.IsFinite(span))
                    {
                        Report("corridor_m", id, float.NaN, min, $"Missing boundary at {station}");
                        return;
                    }
                    narrowest = Mathf.Min(narrowest, span);
                }
                Report("corridor_m", id, narrowest, min, $"{stations.Length} cross-sections, collision surfaces");
            }

            world.Present(false, 4, true, true, true, true);
            world.roomDoor.Set(true);
            world.emergencyDoorA.Set(true);
            world.emergencyDoorB.Set(true);
            Physics.SyncTransforms();
            try
            {
                Corridor("LOC03 · HALL", 3.00f, Vector3.right, new(4f, .74f, 2.1f), new(4f, .74f, 6.05f),
                    new(4f, .74f, 9.50f), new(4f, .74f, 13.60f));
                Corridor("LOC03 · STAFF", 1.80f, Vector3.right, new(.05f, .74f, 2.24f), new(.05f, .74f, 10.2f),
                    new(.05f, .74f, 14.55f));
                Corridor("KB · Hành lang có giường đẩy và chờ", 3.00f, Vector3.right,
                    new(-30f, 1.05f, 7f), new(-30f, 1.05f, 10f), new(-30f, 1.05f, 15f), new(-30f, 1.05f, 18f));
                Corridor("KA · Hành lang bên P201–203", 2.40f, Vector3.forward, new(.25f, 4.74f, -1.10f),
                    new(6.40f, 4.74f, -1.10f), new(16.25f, 4.74f, -1.10f));
                Corridor("LOC06 · Hành lang bên Khu B", 2.40f, Vector3.right, new(4f, 4.74f, 39.95f),
                    new(4f, 4.74f, 41.60f), new(4f, 4.74f, 43.40f));
                float[] wardElevation = { .30f, 4.04f, 8.04f };
                for (int floor = 0; floor < wardElevation.Length; floor++)
                {
                    float y = wardElevation[floor] + .43f;
                    Corridor($"KC-F{floor + 1} · Hành lang điều dưỡng", 3.00f, Vector3.forward,
                        new(23.4f, y, 64.2f), new(29f, y, 64.2f), new(35f, y, 64.2f), new(40.4f, y, 64.2f));
                }

                Report("door_m", "LOC03 · GATE-101", MeasuredSpan(new Vector3(5.60f, .79f, 4.75f), Vector3.forward, 3f),
                    1.20f, "existing single leaf, project stretcher threshold, measured open");
                Report("door_m", "LOC04 · GATE-CAPCUU", MeasuredSpan(new Vector3(4f, .79f, 16f), Vector3.right, 3f),
                    1.20f, "secondary stretcher passage, leaf open");
                Report("door_m", "LOC04 · GATE-CAPCUU-B", MeasuredSpan(new Vector3(.05f, .79f, 16f), Vector3.right, 3f),
                    1.20f, "secondary stretcher passage, leaf open");
                Report("door_m", "KD · Cửa X-quang", MeasuredSpan(new Vector3(35.4f, .99f, 16.8f), Vector3.forward, 3f),
                    1.40f, "collision jambs");
                Report("door_m", "KD · Cửa tiểu phẫu", MeasuredSpan(new Vector3(30f, .99f, 27.4f), Vector3.right, 3f),
                    1.60f, "collision jambs");

                foreach (var door in hospitalDoors)
                    if (!door.inReport)
                        Report("door_m", door.id, MeasuredSpan(door.center, door.axis, 3f), door.minimum, "collision jambs, open");

                MeasureWard("LOC03 · P101", new Vector3(9.02f, .36f, 5.58f), 6f, 4);
                foreach (var ward in hospitalWards)
                    MeasureWard(ward.id, ward.center, ward.minimum, ward.bedCount);
                VerifyWard102("R");

                world.Present(true, 4, true, true, true, true);
                Physics.SyncTransforms();
                VerifyWard102("B");
                foreach (var door in hospitalDoors)
                    if (door.inReport)
                        Report("door_m", door.id, MeasuredSpan(door.center, door.axis, 3f), door.minimum, "B, both leaves parked open");

                // The extra bed is physical in B. Fit a 2.4 m sweep outside its footprint.
                bool overflowClear = !Physics.CheckBox(new Vector3(4f, 4.67f, 35.27f), new Vector3(1.20f, .45f, 2.32f),
                    Quaternion.identity, HospitalScene.SolidMask, QueryTriggerInteraction.Ignore);
                Report("route_m", "LOC05 · Khu B qua giường kê hành lang", overflowClear ? 2.40f : 0f, 2.40f,
                    "B, continuous 4.64 m clearance sweep");
            }
            finally
            {
                world.Present(false, 0, false, false, false, false);
                Physics.SyncTransforms();
            }

            Debug.Log($"CTCC_HOSPITAL_DIMENSIONS passed={passed} failed={failed}");
            if (failed != 0) throw new InvalidOperationException($"Hospital dimension validation failed ({failed}). See CTCC_HOSPITAL_DIMENSION.");

            void MeasureWard(string id, Vector3 point, float minimum, int bedCount)
            {
                float width = DistanceToWall(point, Vector3.right) + DistanceToWall(point, Vector3.left);
                float depth = DistanceToWall(point, Vector3.forward) + DistanceToWall(point, Vector3.back);
                float area = width * depth;
                Report("area_m2_per_bed", id, area / bedCount, minimum, string.Format(CultureInfo.InvariantCulture,
                    "net={0:0.00} m2 ({1:0.00} x {2:0.00}); design beds={3}; WC outside rectangle", area, width, depth, bedCount));
            }

            void VerifyWard102(string layer)
            {
                int beds = 0;
                foreach (var collider in ward102.GetComponentsInChildren<BoxCollider>())
                    if (collider.enabled && collider.gameObject.name == "P102 bed collider") beds++;
                Report("bed_count", Ward102Id + " · " + layer, beds, Ward102BedCount, "enabled bed footprints", exact: true);

                Sweep("Từ sảnh tới lối giữa", new Vector3(10.87f, .73f, Ward102DoorZ), new Vector3(3.11f, .49f, .60f), 1.20f);
                Sweep("Lối giữa hai dãy", new Vector3(13.55f, .73f, -3.04f), new Vector3(1.40f, .49f, 4.45f), 2.80f);
                int supported = 0;
                for (int sample = 0; sample < 18; sample++)
                {
                    var above = new Vector3(Ward102DoorX - .20f + sample * .02f, .15f, Ward102DoorZ);
                    if (Physics.Raycast(above, Vector3.down, .18f, HospitalScene.SolidMask, QueryTriggerInteraction.Ignore))
                        supported++;
                }
                Report("floor_support_samples", Ward102Id + " · Ngưỡng · " + layer, supported, 18,
                    "floor seats sampled every 0.02 m across the jamb", exact: true);

                void Sweep(string route, Vector3 center, Vector3 halfExtents, float width)
                {
                    var obstructions = Physics.OverlapBox(center, halfExtents, Quaternion.identity,
                        HospitalScene.SolidMask, QueryTriggerInteraction.Ignore);
                    bool clear = obstructions.Length == 0;
                    string context = clear ? "continuous volume, collision surfaces" :
                        "obstructions: " + string.Join(", ", Array.ConvertAll(obstructions, collider => collider.name));
                    Report("route_m", Ward102Id + " · " + route + " · " + layer, clear ? width : 0f, width, context);
                }
            }
        }

        private float DistanceToWall(Vector3 point, Vector3 direction)
        {
            float distance = float.PositiveInfinity;
            foreach (var hit in Physics.RaycastAll(point, direction, 18f, HospitalScene.SolidMask, QueryTriggerInteraction.Ignore))
                if (hospitalWalls.Contains(hit.collider)) distance = Mathf.Min(distance, hit.distance);
            return distance;
        }

        private static float MeasuredSpan(Vector3 point, Vector3 axis, float rayLength)
        {
            int solids = HospitalScene.SolidMask;
            if (Physics.CheckSphere(point, .006f, solids, QueryTriggerInteraction.Ignore)) return 0f;
            if (!Physics.Raycast(point, axis, out var right, rayLength, solids, QueryTriggerInteraction.Ignore) ||
                !Physics.Raycast(point, -axis, out var left, rayLength, solids, QueryTriggerInteraction.Ignore))
                return float.NaN;
            return right.distance + left.distance;
        }
    }
}
