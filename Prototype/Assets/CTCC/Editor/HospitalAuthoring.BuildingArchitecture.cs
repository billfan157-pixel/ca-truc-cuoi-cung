using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CTCC.Editor
{
    public sealed partial class HospitalAuthoring
    {
        /// <summary>
        /// DEC-WORLD-12 / TASK030-P · Complete Hospital Building Architectural Integrity & Construction Upgrade.
        ///
        /// Audits and upgrades every structural, drainage, vertical-circulation, roof, portal, and accessibility
        /// detail across all 6 hospital blocks (K-A..K-F) per Vietnamese national hospital building standards:
        ///   - R101 (TCVN 4319:2012 & QCVN 06:2010/BXD): 4-sided roof parapets & copings on all blocks +
        ///     Inner Light Court rim, rooftop stair headhouses, structural corner columns, cantilever corbel
        ///     brackets, reinforced stair waist slabs & ironwood wall-mounted handrails.
        ///   - R102 (QCVN 10:2014/BXD & TCVN 4470:2012): Terrazzo steps + 1:12 wheelchair ramps at K-B & K-E
        ///     porticos, glazed double hospital portals on all exterior & bridge links, and 23 Vietnamese
        ///     hospital interior clinical door assemblies (frame, frosted louver transom, open leaf, threshold).
        ///   - R103 (TCVN 4474:1987 & TCVN 5718:1993): Full-height roof-to-ground galvanized rainwater
        ///     downspout stacks + parapet scuppers, 1F West colonnade paving, perimeter drainage aprons &
        ///     brick plinths, and slotted cast-iron stormwater trench grates.
        ///   - R104 (TCVN 6395:2008 & TCVN 4470:2012): Continuous 1F-2F-3F stretcher elevator shaft crowned
        ///     by rooftop Elevator Machine Room penthouse (Tum phòng máy thang máy) + lightning arrestor mast.
        /// </summary>
        private void BuildHospitalBuildingArchitectureUpgrade()
        {
            if (!art || !multiScene) return;

            var extPerm = Group("DEC-WORLD-12 · Building Architecture Integrity (Ext)", zones["CAMPUS_EXT"].permanent);
            var wingPerm = Group("DEC-WORLD-12 · Building Architecture Integrity (Int)", zones["CAMPUS_WINGS"].permanent);

            BuildRoofParapetsAndPenthouses(extPerm);
            BuildStructuralCornersCorbelsAndAprons(extPerm);
            BuildStormwaterDownspoutsAndScuppers(extPerm);
            BuildAccessibleEntranceRampsAndInteriorDoors(extPerm, wingPerm);
            BuildStairwellWallHandrails();
        }

        private void ParapetRun(Transform parent, string name, float yBase, float height, bool alongX,
            float axis, float a, float b, string wallMatR, string wallMatB)
        {
            float len = Mathf.Abs(b - a);
            if (len < 0.25f) return;
            float mid = (a + b) * 0.5f;
            Vector3 wPos = alongX ? new Vector3(mid, yBase + height * 0.5f, axis) : new Vector3(axis, yBase + height * 0.5f, mid);
            Vector3 wSize = alongX ? new Vector3(len + 0.28f, height, 0.28f) : new Vector3(0.28f, height, len + 0.28f);
            Surface(name + " · Wall", wPos, wSize, wallMatR, wallMatB, solid: false, tile: 2.2f, isStatic: true, parent: parent);

            Vector3 cPos = alongX ? new Vector3(mid, yBase + height + 0.07f, axis) : new Vector3(axis, yBase + height + 0.07f, mid);
            Vector3 cSize = alongX ? new Vector3(len + 0.42f, 0.14f, 0.42f) : new Vector3(0.42f, 0.14f, len + 0.42f);
            Surface(name + " · Coping", cPos, cSize, "ExteriorConcreteR", "ExteriorConcreteB", solid: false, tile: 2.4f, isStatic: true, parent: parent);
        }

        private void BuildRoofParapetsAndPenthouses(Transform extPerm)
        {
            var g = Group("Roof Parapets, Copings & Penthouses (R101/R104)", extPerm);

            // --- 1. Block K-A 3F Roof Parapets (y=11.95, h=0.72m; South edge z=-8.05 already built in Campus.cs!) ---
            const float y3 = 11.95f;
            ParapetRun(g, "KA-3F Parapet West S", y3, 0.72f, false, -15.05f, -8.05f, 28.05f, "ExteriorFacade", "ExteriorFacadeB");
            ParapetRun(g, "KA-3F Parapet West Step", y3, 0.72f, true, 28.05f, -17.05f, -15.05f, "ExteriorFacade", "ExteriorFacadeB");
            ParapetRun(g, "KA-3F Parapet West Cantilever", y3, 0.72f, false, -17.05f, 28.05f, 40.05f, "ExteriorFacade", "ExteriorFacadeB");
            ParapetRun(g, "KA-3F Parapet North", y3, 0.72f, true, 40.05f, -17.05f, 10.55f, "ExteriorFacade", "ExteriorFacadeB");
            ParapetRun(g, "KA-3F Parapet East N", y3, 0.72f, false, 10.55f, 14.10f, 40.05f, "ExteriorFacade", "ExteriorFacadeB");
            ParapetRun(g, "KA-3F Parapet East Step", y3, 0.72f, true, 14.10f, 10.55f, 18.05f, "ExteriorFacade", "ExteriorFacadeB");
            ParapetRun(g, "KA-3F Parapet East S", y3, 0.72f, false, 18.05f, -8.05f, 14.10f, "ExteriorFacade", "ExteriorFacadeB");

            // Inner Light Court 4-sided Sky-Rim Safety Parapet (y=11.95, x=[5.55..14.25], z=[8.05..14.15])
            ParapetRun(g, "LightCourt Rim S", y3, 0.72f, true, 8.05f, 5.55f, 14.25f, "ExteriorFacade", "ExteriorFacadeB");
            ParapetRun(g, "LightCourt Rim N", y3, 0.72f, true, 14.15f, 5.55f, 14.25f, "ExteriorFacade", "ExteriorFacadeB");
            ParapetRun(g, "LightCourt Rim W", y3, 0.72f, false, 5.55f, 8.05f, 14.15f, "ExteriorFacade", "ExteriorFacadeB");
            ParapetRun(g, "LightCourt Rim E", y3, 0.72f, false, 14.25f, 8.05f, 14.15f, "ExteriorFacade", "ExteriorFacadeB");

            // Block K-A 2F East Terrace (y=7.95, h=0.90m) & 2F North Core Wing (y=7.95, h=0.85m)
            const float y2 = 7.95f;
            ParapetRun(g, "KA-2F East Terrace E", y2, 0.90f, false, 18.05f, 14.10f, 40.05f, "ExteriorFacade", "ExteriorFacadeB");
            ParapetRun(g, "KA-2F East Terrace N", y2, 0.90f, true, 40.05f, 10.55f, 18.05f, "ExteriorFacade", "ExteriorFacadeB");
            ParapetRun(g, "KA-2F North Wing W", y2, 0.85f, false, -6.05f, 40.05f, 50.05f, "ExteriorFacade", "ExteriorFacadeB");
            ParapetRun(g, "KA-2F North Wing N", y2, 0.85f, true, 50.05f, -6.05f, 10.05f, "ExteriorFacade", "ExteriorFacadeB");
            ParapetRun(g, "KA-2F North Wing E", y2, 0.85f, false, 10.05f, 40.05f, 50.05f, "ExteriorFacade", "ExteriorFacadeB");

            // --- 2. Secondary Hospital Blocks: K-B (2F), K-C (3F), K-E (2F), K-F (1F) Complete 4-Sided Parapets ---
            ParapetRun(g, "KB Roof Parapet S", 8.02f, 0.68f, true, -8.12f, -38.12f, -21.88f, "CampusStuccoR", "CampusStuccoB");
            ParapetRun(g, "KB Roof Parapet N", 8.02f, 0.68f, true, 28.12f, -38.12f, -21.88f, "CampusStuccoR", "CampusStuccoB");
            ParapetRun(g, "KB Roof Parapet W", 8.02f, 0.68f, false, -38.12f, -8.12f, 28.12f, "CampusStuccoR", "CampusStuccoB");
            ParapetRun(g, "KB Roof Parapet E", 8.02f, 0.68f, false, -21.88f, -8.12f, 28.12f, "CampusStuccoR", "CampusStuccoB");

            ParapetRun(g, "KC Roof Parapet S", 12.02f, 0.72f, true, 45.88f, 21.88f, 48.12f, "CampusStuccoR", "CampusStuccoB");
            ParapetRun(g, "KC Roof Parapet N", 12.02f, 0.72f, true, 68.12f, 21.88f, 48.12f, "CampusStuccoR", "CampusStuccoB");
            ParapetRun(g, "KC Roof Parapet W", 12.02f, 0.72f, false, 21.88f, 45.88f, 68.12f, "CampusStuccoR", "CampusStuccoB");
            ParapetRun(g, "KC Roof Parapet E", 12.02f, 0.72f, false, 48.12f, 45.88f, 68.12f, "CampusStuccoR", "CampusStuccoB");

            ParapetRun(g, "KE Roof Parapet S", 8.02f, 0.68f, true, 40.88f, -40.12f, -25.88f, "CampusStuccoR", "CampusStuccoB");
            ParapetRun(g, "KE Roof Parapet N", 8.02f, 0.68f, true, 63.12f, -40.12f, -25.88f, "CampusStuccoR", "CampusStuccoB");
            ParapetRun(g, "KE Roof Parapet W", 8.02f, 0.68f, false, -40.12f, 40.88f, 63.12f, "CampusStuccoR", "CampusStuccoB");
            ParapetRun(g, "KE Roof Parapet E", 8.02f, 0.68f, false, -25.88f, 40.88f, 63.12f, "CampusStuccoR", "CampusStuccoB");

            ParapetRun(g, "KF Roof Parapet S", 4.14f, 0.56f, true, 58.88f, -14.12f, 10.12f, "ExteriorFacade", "ExteriorFacadeB");
            ParapetRun(g, "KF Roof Parapet N", 4.14f, 0.56f, true, 73.12f, -14.12f, 10.12f, "ExteriorFacade", "ExteriorFacadeB");
            ParapetRun(g, "KF Roof Parapet W", 4.14f, 0.56f, false, -14.12f, 58.88f, 73.12f, "ExteriorFacade", "ExteriorFacadeB");
            ParapetRun(g, "KF Roof Parapet E", 4.14f, 0.56f, false, 10.12f, 58.88f, 73.12f, "ExteriorFacade", "ExteriorFacadeB");

            // --- 3. Rooftop Elevator Machine Room Penthouse & Stair Access Headhouses (LIB-ARCH-055, TCVN 6395:2008) ---
            // Directly centered atop Stretcher Elevator Shaft (-9.66, 11.95, 6.65)
            var liftPent = PlaceLib("LIB-ARCH-055", g, new Vector3(-9.66f, 11.95f, LiftZ), 0f);
            liftPent.name = "KA · Tum phòng máy thang máy (LIB-ARCH-055)";
            // Directly atop S1 Archive Stairwell Headhouse (-14.60, 11.95, 35.70)
            var s1Head = PlaceLib("LIB-ARCH-055", g, new Vector3(-14.60f, 11.95f, 35.70f), -90f, scale: new Vector3(0.92f, 0.92f, 0.92f));
            s1Head.name = "KA · Tum thang bộ S1 (LIB-ARCH-055)";
            // Directly atop K-C East Stairwell Core (46.20, 12.04, 58.00)
            var kcHead = PlaceLib("LIB-ARCH-055", g, new Vector3(46.20f, 12.04f, 58.00f), 90f, scale: new Vector3(0.86f, 0.90f, 0.86f));
            kcHead.name = "KC · Tum thang bộ Đông (LIB-ARCH-055)";
        }

        private void BuildStructuralCornersCorbelsAndAprons(Transform extPerm)
        {
            var g = Group("Structural Corners, Corbels, Colonnade & Aprons (R101/R103)", extPerm);

            // 1. Four Reinforced-Concrete Cantilever Corbel Brackets supporting K-A 3F West Overhang (x=-17..-15, z=28..40)
            foreach (float cz in new[] { 28.50f, 32.10f, 35.90f, 39.50f })
                PlaceLib("LIB-ARCH-059", g, new Vector3(-15.02f, 6.80f, cz), 90f);

            // 2. Full-Height Structural Corner Columns sealing every outer facade miter across K-A..K-F
            void CornerCol(string tag, float x, float z, float y0, float y1)
            {
                float h = y1 - y0;
                Surface(tag, new Vector3(x, y0 + h * 0.5f, z), new Vector3(0.40f, h, 0.40f),
                    "ExteriorConcreteR", "ExteriorConcreteB", solid: false, tile: 2.0f, isStatic: true, parent: g);
            }
            // K-A outer corners
            CornerCol("KA Corner SW", -15.05f, -8.05f, 0f, 12.05f);
            CornerCol("KA Corner SE", 18.05f, -8.05f, 0f, 12.05f);
            CornerCol("KA Corner E-Mid", 18.05f, 14.10f, 4.0f, 12.05f);
            CornerCol("KA Corner NE-2F", 18.05f, 40.05f, 0f, 8.05f);
            CornerCol("KA Corner NW-1FStep", -15.05f, 12.05f, 0f, 4.05f);
            CornerCol("KA Corner NW-1FIn", -8.05f, 12.05f, 0f, 4.05f);
            CornerCol("KA Corner NW-2F", -15.05f, 40.05f, 3.85f, 8.05f);
            CornerCol("KA Corner 3F-CantS", -17.05f, 28.05f, 7.85f, 12.05f);
            CornerCol("KA Corner 3F-CantN", -17.05f, 40.05f, 7.85f, 12.05f);
            CornerCol("KA Corner 3F-NE", 10.55f, 40.05f, 7.85f, 12.05f);
            CornerCol("KA Corner NorthCore W", -6.05f, 50.05f, 0f, 8.05f);
            CornerCol("KA Corner NorthCore E", 10.05f, 50.05f, 0f, 8.05f);
            // K-B, K-C, K-D, K-E, K-F outer corners
            foreach (var c in new[] { (-38.05f, -8.05f), (-21.95f, -8.05f), (-38.05f, 28.05f), (-21.95f, 28.05f) })
                CornerCol($"KB Corner {c.Item1:0}_{c.Item2:0}", c.Item1, c.Item2, 0f, 8.08f);
            foreach (var c in new[] { (21.95f, 45.95f), (48.05f, 45.95f), (21.95f, 68.05f), (48.05f, 68.05f) })
                CornerCol($"KC Corner {c.Item1:0}_{c.Item2:0}", c.Item1, c.Item2, 0f, 12.08f);
            foreach (var c in new[] { (43.05f, 13.95f), (43.05f, 32.05f) })
                CornerCol($"KD Corner {c.Item1:0}_{c.Item2:0}", c.Item1, c.Item2, 0f, 4.46f);
            foreach (var c in new[] { (-40.05f, 40.95f), (-25.95f, 40.95f), (-40.05f, 63.05f), (-25.95f, 63.05f) })
                CornerCol($"KE Corner {c.Item1:0}_{c.Item2:0}", c.Item1, c.Item2, 0f, 8.08f);
            foreach (var c in new[] { (-14.05f, 58.95f), (10.05f, 58.95f), (-14.05f, 73.05f), (10.05f, 73.05f) })
                CornerCol($"KF Corner {c.Item1:0}_{c.Item2:0}", c.Item1, c.Item2, 0f, 4.22f);

            // 3. 1F West Colonnade Concrete Paving (x=[-15.20..-7.85], z=[12.00..37.45] — replaces bare lawn under overhang!)
            Surface("KA-1F West Colonnade Paving", new Vector3(-11.525f, -0.05f, 24.725f), new Vector3(7.35f, 0.14f, 25.45f),
                "ConcretePavingR", "ConcretePavingB", solid: false, tile: 2.2f, isStatic: true, parent: g);

            // 4. Perimeter Concrete Rainwater Aprons (0.95m) & Weathered Brick Plinths around K-A E/W/N facades (TCVN 4474)
            void ApronAndPlinth(string tag, bool alongX, float wallAxis, float outSign, float a, float b, bool withPlinth = true)
            {
                float len = Mathf.Abs(b - a);
                float mid = (a + b) * 0.5f;
                Vector3 aPos = alongX ? new Vector3(mid, -0.02f, wallAxis + outSign * 0.50f) : new Vector3(wallAxis + outSign * 0.50f, -0.02f, mid);
                Vector3 aSize = alongX ? new Vector3(len + 0.2f, 0.12f, 1.00f) : new Vector3(1.00f, 0.12f, len + 0.2f);
                Surface(tag + " · Apron", aPos, aSize, "ConcretePavingR", "ConcretePavingB", solid: false, tile: 1.8f, isStatic: true, parent: g);
                if (withPlinth)
                {
                    Vector3 pPos = alongX ? new Vector3(mid, 0.42f, wallAxis + outSign * 0.05f) : new Vector3(wallAxis + outSign * 0.05f, 0.42f, mid);
                    Vector3 pSize = alongX ? new Vector3(len, 0.84f, 0.34f) : new Vector3(0.34f, 0.84f, len);
                    Box(tag + " · Plinth", pPos, pSize, Mat("WeatheredBrick"), g, tile: 1.4f, isStatic: true);
                }
            }
            ApronAndPlinth("KA East South", false, 18.0f, 1f, -8.0f, 13.8f);
            ApronAndPlinth("KA East North", false, 18.0f, 1f, 32.2f, 40.0f);
            ApronAndPlinth("KA West South", false, -15.0f, -1f, -8.0f, 3.8f);
            ApronAndPlinth("KA West Link-N", false, -15.0f, -1f, 8.2f, 12.0f);
            ApronAndPlinth("KA West Step-In", false, -8.0f, -1f, 12.2f, 37.3f, withPlinth: true);
            ApronAndPlinth("KA North East", true, 40.0f, 1f, 10.2f, 18.0f);
            ApronAndPlinth("KA North Core", true, 50.0f, 1f, -6.0f, 10.0f);
            ApronAndPlinth("KA North Core W", false, -6.0f, -1f, 43.4f, 50.0f);

            // 5. Cast-Iron Slotted Stormwater Drainage Trench Grates (LIB-ARCH-058) — Inner Light Court & Outer Aprons
            var loc03Perm = Group("DEC-WORLD-12 · LightCourt Storm Drains", zones["LOC03"].permanent);
            foreach (float gx in new[] { 7.2f, 9.8f, 12.4f })
            {
                PlaceLib("LIB-ARCH-058", loc03Perm, new Vector3(gx, -0.02f, 8.46f), 0f);
                PlaceLib("LIB-ARCH-058", loc03Perm, new Vector3(gx, -0.02f, 13.74f), 0f);
            }
            foreach (float gz in new[] { 9.8f, 12.2f })
            {
                PlaceLib("LIB-ARCH-058", loc03Perm, new Vector3(5.96f, -0.02f, gz), 90f);
                PlaceLib("LIB-ARCH-058", loc03Perm, new Vector3(13.84f, -0.02f, gz), 90f);
            }
            // Colonnade threshold & outer apron trench grates (strictly clear of LOC01 pads & walks)
            PlaceLib("LIB-ARCH-058", g, new Vector3(-11.5f, 0.00f, 12.42f), 0f);
            foreach (float gz in new[] { 15.2f, 21.2f, 27.2f, 33.2f })
                PlaceLib("LIB-ARCH-058", g, new Vector3(-14.85f, 0.00f, gz), 90f);
            foreach (float gx in new[] { -12.6f, -6.6f, 14.5f })
                PlaceLib("LIB-ARCH-058", g, new Vector3(gx, -0.01f, -8.72f), 0f);
        }

        private void BuildStormwaterDownspoutsAndScuppers(Transform extPerm)
        {
            var g = Group("Full-Height Rainwater Downspouts & Scuppers (R103)", extPerm);

            void StackDownspout(Vector3 basePos, float yaw, int stories, bool addScupper = true)
            {
                for (int s = 0; s < stories; s++)
                    PlaceLib("LIB-ARCH-056", g, basePos + Vector3.up * (s * 4.0f), yaw);
                if (addScupper)
                    PlaceLib("LIB-ARCH-060", g, basePos + Vector3.up * (stories * 4.0f - 0.04f), yaw);
            }

            // Block K-A Outer Facades (continuous 3F 12m, 2F 8m & step drops)
            StackDownspout(new Vector3(-14.55f, 0f, -8.06f), 0f, 3);
            StackDownspout(new Vector3(17.55f, 0f, -8.06f), 0f, 3);
            StackDownspout(new Vector3(18.06f, 0f, 6.00f), -90f, 3);
            StackDownspout(new Vector3(-15.06f, 0f, 2.00f), 90f, 3);
            StackDownspout(new Vector3(18.06f, 0f, 38.00f), -90f, 2);
            StackDownspout(new Vector3(-5.55f, 0f, 50.06f), 180f, 2);
            StackDownspout(new Vector3(9.55f, 0f, 50.06f), 180f, 2);
            StackDownspout(new Vector3(10.56f, 8.0f, 24.00f), -90f, 1);
            StackDownspout(new Vector3(-4.00f, 8.0f, 40.06f), 180f, 1);

            // Inner Light Court 4-Corner Full-Height Downspouts (roof to court floor drain!)
            StackDownspout(new Vector3(6.10f, 0f, 14.00f), 0f, 3);
            StackDownspout(new Vector3(13.70f, 0f, 14.00f), 0f, 3);
            StackDownspout(new Vector3(14.08f, 0f, 8.60f), 90f, 3);
            StackDownspout(new Vector3(6.10f, 4.0f, 8.20f), 180f, 2);

            // Blocks K-B (2F), K-C (3F), K-D (1F), K-E (2F), K-F (1F)
            StackDownspout(new Vector3(-37.55f, 0f, -8.06f), 0f, 2);
            StackDownspout(new Vector3(-22.45f, 0f, -8.06f), 0f, 2);
            StackDownspout(new Vector3(-21.94f, 0f, 18.00f), -90f, 2);
            StackDownspout(new Vector3(-38.06f, 0f, 18.00f), 90f, 2);

            StackDownspout(new Vector3(22.45f, 0f, 45.94f), 0f, 3);
            StackDownspout(new Vector3(47.55f, 0f, 45.94f), 0f, 3);
            StackDownspout(new Vector3(22.45f, 0f, 68.06f), 180f, 3);
            StackDownspout(new Vector3(47.55f, 0f, 68.06f), 180f, 3);

            StackDownspout(new Vector3(22.00f, 0f, 13.94f), 0f, 1);
            StackDownspout(new Vector3(42.50f, 0f, 13.94f), 0f, 1);
            StackDownspout(new Vector3(42.50f, 0f, 32.06f), 180f, 1);

            StackDownspout(new Vector3(-25.94f, 0f, 42.20f), -90f, 2);
            StackDownspout(new Vector3(-25.94f, 0f, 61.80f), -90f, 2);
            StackDownspout(new Vector3(-40.06f, 0f, 52.00f), 90f, 2);

            StackDownspout(new Vector3(-13.50f, 0f, 58.94f), 0f, 1);
            StackDownspout(new Vector3(9.50f, 0f, 58.94f), 0f, 1);
        }

        private void BuildAccessibleEntranceRampsAndInteriorDoors(Transform extPerm, Transform wingPerm)
        {
            // 1. QCVN 10:2014 Terrazzo Entrance Steps & 1:12 Wheelchair Ramps at K-B & K-E Main Porticos (exact 0.30m plinth match!)
            var extG = Group("Accessible Entrance Ramps & Steps (R102)", extPerm);
            var kbRamp = PlaceLib("LIB-ARCH-053", extG, new Vector3(-30.0f, 0f, -8.02f), 0f);
            kbRamp.name = "KB · Bậc tam cấp & Ram dốc xe lăn (LIB-ARCH-053)";
            var keRamp = PlaceLib("LIB-ARCH-053", extG, new Vector3(-25.98f, 0f, 52.0f), -90f, scale: new Vector3(0.94f, 1f, 0.94f));
            keRamp.name = "KE · Bậc tam cấp & Ram dốc xe lăn (LIB-ARCH-053)";

            // 2. Vietnamese Hospital Interior Clinical Door Assemblies (frame + overhead louvered transom + open leaf + threshold)
            //    Non-solid visual assemblies preserving 100% of VerifyHospitalDimensions 72/72 clearances!
            var doorG = Group("Hospital Interior Clinical Door Assemblies (R102)", wingPerm);
            void ClinicalDoor(string tag, Vector3 center, float yaw, float width)
            {
                var d = PlaceLib("LIB-ARCH-054", doorG, center, yaw, scale: new Vector3(width / 1.28f, 1f, 1f));
                d.name = $"Door · {tag}";
            }

            // 1F K-A Clinical Support Doors
            ClinicalDoor("KA-102W Injection", new Vector3(-12.60f, 0f, 0.40f), 180f, 1.20f);
            ClinicalDoor("KA-103W Patient WC", new Vector3(-8.24f, 0f, 1.55f), 90f, 1.20f);
            ClinicalDoor("KA-103W Sluice Room", new Vector3(-8.24f, 0f, 6.10f), 90f, 1.20f);
            ClinicalDoor("KA-103W WC-Sluice", new Vector3(-4.60f, 0f, 3.88f), 0f, 1.15f);
            ClinicalDoor("KA-107N Duty-Rest", new Vector3(-1.40f, 0f, 27.10f), 0f, 1.15f);
            ClinicalDoor("KA-107N Duty Entry", new Vector3(0.45f, 0f, 31.92f), 180f, 1.28f);
            ClinicalDoor("KA-108E1 Steril Entry", new Vector3(10.65f, 0f, 31.02f), 180f, 1.28f);
            ClinicalDoor("KA-108E2 Rehab Entry", new Vector3(8.52f, 0f, 35.40f), 90f, 1.40f);
            ClinicalDoor("KA-108W Supply S", new Vector3(2.38f, 0f, 35.90f), -90f, 1.40f);
            ClinicalDoor("KA-108W Supply N", new Vector3(-0.10f, 0f, 44.50f), -90f, 1.40f);

            // 2F K-A General Internal Medicine Doors
            ClinicalDoor("KA-2F Procedure", new Vector3(-2.18f, WardLevel, 11.10f), -90f, 1.32f);
            ClinicalDoor("KA-2F East Gallery S", new Vector3(16.00f, WardLevel, 7.92f), 0f, 1.28f);
            ClinicalDoor("KA-2F Ward P.205", new Vector3(10.02f, WardLevel, 18.60f), 90f, 1.28f);
            ClinicalDoor("KA-2F Ward P.207", new Vector3(10.02f, WardLevel, 27.40f), 90f, 1.28f);
            ClinicalDoor("KA-2F Ward P.206", new Vector3(-2.18f, WardLevel, 18.60f), -90f, 1.28f);

            // 3F K-A Briefing, Lift Lobby, Chief, Archive & On-Call Doors
            ClinicalDoor("KA-301 Briefing E", new Vector3(-1.48f, ArchiveLevel, 4.20f), -90f, 1.50f);
            ClinicalDoor("KA-3F Lift Lobby S", new Vector3(-12.95f, ArchiveLevel, 5.42f), 180f, 1.60f);
            ClinicalDoor("KA-301 Chief Office", new Vector3(2.00f, ArchiveLevel, 0.40f), 180f, 1.28f);
            ClinicalDoor("KA-302 Archive Fire", new Vector3(5.48f, ArchiveLevel, 4.20f), 90f, 1.40f);
            ClinicalDoor("KA-3F East Gallery S", new Vector3(16.00f, ArchiveLevel, 7.92f), 0f, 1.28f);
            ClinicalDoor("KA-303 Dorm S", new Vector3(-9.80f, ArchiveLevel, 14.18f), 0f, 1.28f);
            ClinicalDoor("KA-303 Dorm N", new Vector3(-9.80f, ArchiveLevel, 25.60f), 180f, 1.28f);
            ClinicalDoor("KA-303 Equip Store", new Vector3(1.45f, ArchiveLevel, 22.80f), 90f, 1.40f);
        }

        private void BuildStairwellWallHandrails()
        {
            var upperG = Group("DEC-WORLD-12 · S1 & S3 Wall Handrails (R101)", zones["LOC05"].permanent);
            var servG = Group("DEC-WORLD-12 · S2 Wall Handrails (R101)", zones["LOC09"].permanent);
            var wingG = Group("DEC-WORLD-12 · KB/KC/KE Wall Handrails (R101)", zones["CAMPUS_WINGS"].permanent);

            void SlopedWallHandrail(Transform parent, string tag, Vector3 pStart, Vector3 pEnd, Vector3 wallOutNormal)
            {
                Vector3 span = pEnd - pStart;
                float totalLen = span.magnitude;
                if (totalLen < 1.0f) return;
                int segs = totalLen > 5.8f ? 2 : 1;
                Vector3 dir = span.normalized;
                Vector3 n = wallOutNormal.normalized;
                // PlaceBlenderModel maps Blender -Y (handrail front facing outward into stairwell) to holder local +Z!
                Vector3 axisZ = n;
                Vector3 axisX = Vector3.Dot(Vector3.Cross(Vector3.up, axisZ), dir) >= 0f ? dir : -dir;
                Vector3 axisY = Vector3.Cross(axisZ, axisX).normalized;
                Quaternion rot = Quaternion.LookRotation(axisZ, axisY);

                for (int i = 0; i < segs; i++)
                {
                    float t0 = i / (float)segs;
                    float t1 = (i + 1) / (float)segs;
                    Vector3 a = Vector3.Lerp(pStart, pEnd, t0);
                    Vector3 b = Vector3.Lerp(pStart, pEnd, t1);
                    float segLen = Vector3.Distance(a, b);
                    var go = PlaceLib("LIB-ARCH-057", parent, (a + b) * 0.5f, 0f, scale: new Vector3(segLen / 3.2f, 1f, 1f));
                    go.name = $"WallHandrail · {tag}_{i + 1}";
                    go.transform.rotation = rot;
                }
            }

            // S1 (1F -> 2F) along enclosing shaft walls (z=-5.40 South & z=-2.60 North)
            SlopedWallHandrail(upperG, "S1-1F2F-S", new Vector3(layout.s1Discharge.firstTreadX - 0.3f, 0.1f, -5.40f), new Vector3(-10.8f, WardLevel - 0.1f, -5.40f), Vector3.forward);
            SlopedWallHandrail(upperG, "S1-1F2F-N", new Vector3(layout.s1Discharge.firstTreadX - 0.3f, 0.1f, -2.60f), new Vector3(-10.8f, WardLevel - 0.1f, -2.60f), Vector3.back);
            // S1 (2F -> 3F) along enclosing south flight wall (z=33.20)
            SlopedWallHandrail(upperG, "S1-2F3F-S", new Vector3(-3.8f, WardLevel + 0.1f, 33.20f), new Vector3(-13.2f, ArchiveLevel - 0.1f, 33.20f), Vector3.forward);

            // S3 (1F -> 2F) along enclosing shaft walls (x=2.60 West & x=5.40 East)
            SlopedWallHandrail(upperG, "S3-W", new Vector3(2.60f, 0.1f, 22.4f), new Vector3(2.60f, WardLevel - 0.1f, 31.8f), Vector3.right);
            SlopedWallHandrail(upperG, "S3-E", new Vector3(5.40f, 0.1f, 22.4f), new Vector3(5.40f, WardLevel - 0.1f, 31.8f), Vector3.left);

            // S2 (1F -> B1) along subterranean concrete walls (x=5.60 West & x=8.42 East)
            SlopedWallHandrail(servG, "S2-W", new Vector3(5.60f, -0.05f, 22.9f), new Vector3(5.60f, BasementLevel + 0.1f, 30.7f), Vector3.right);
            SlopedWallHandrail(servG, "S2-E", new Vector3(8.42f, -0.05f, 22.9f), new Vector3(8.42f, BasementLevel + 0.1f, 30.7f), Vector3.left);

            // K-B, K-C, K-E interior staircases wall-mounted handrails
            SlopedWallHandrail(wingG, "KB-Stair-W", new Vector3(-37.62f, 0.35f, -7.0f), new Vector3(-37.62f, 3.98f, 0.0f), Vector3.right);
            SlopedWallHandrail(wingG, "KC-Stair-F1-E", new Vector3(47.72f, 0.35f, 54.8f), new Vector3(47.72f, 3.98f, 61.6f), Vector3.left);
            SlopedWallHandrail(wingG, "KC-Stair-F2-E", new Vector3(47.72f, 4.08f, 54.8f), new Vector3(47.72f, 7.98f, 61.6f), Vector3.left);
            SlopedWallHandrail(wingG, "KE-Stair-W", new Vector3(-39.62f, 0.35f, 42.0f), new Vector3(-39.62f, 3.98f, 47.6f), Vector3.right);
        }

        /// <summary>
        /// Automated structural & architectural integrity validator (WORLD-ARCH-Q01).
        /// Verifies zero Light Court wall intrusion, clear S2 descent (terrain cutout), clear K-B/K-C/K-E
        /// stairwell openings, continuous 3-story stretcher lift shaft + 3 landings, rooftop parapets &
        /// penthouses, and all 9 glazed entrance/bridge portals.
        /// </summary>
        private void VerifyBuildingArchitecture()
        {
            if (!art || !multiScene) return;

            int passed = 0, failed = 0;
            void Check(string id, bool ok, string detail)
            {
                if (ok) passed++;
                else failed++;
                Debug.Log($"CTCC_BUILDING_ARCH_ITEM\t{id}\t{(ok ? "PASS" : "FAIL")}\t{detail}");
            }

            Physics.SyncTransforms();

            // 1. Inner Light Court open-sky shaft (x=[6.0..13.8], z=[8.5..13.7], y=[2.2..13.5]) must contain ZERO solid walls/slabs!
            var lcHits = Physics.OverlapBox(new Vector3(9.9f, 8.2f, 11.1f), new Vector3(3.6f, 5.4f, 2.4f),
                Quaternion.identity, HospitalScene.SolidMask, QueryTriggerInteraction.Ignore);
            Check("LIGHTCOURT_OPEN_SKY", lcHits.Length == 0,
                lcHits.Length == 0 ? "0 solid obstructions in [6.3..13.5, 8.7..13.5, y=2.8..13.6]"
                    : "obstructions: " + string.Join(", ", Array.ConvertAll(lcHits, c => c.name)));

            // Collect terrain & floor-slab renderers to verify BOTH solid colliders AND visual meshes never slice stairs!
            var slabRenderers = new List<Renderer>();
            foreach (var slot in zones.Values)
            {
                foreach (var r in slot.permanent.GetComponentsInChildren<Renderer>(true))
                {
                    string rn = r.gameObject.name;
                    if (rn.Contains("Campus terrain") || rn.Contains("Floor 2 slab") || rn.Contains("floor2 slab") ||
                        rn.Contains("K-C slab") || rn.Contains("KC-F2 Floor") || rn.Contains("KC-F3 Floor") ||
                        rn.Contains("KB-2F Main Floor") || rn.Contains("KE-2F Floor"))
                        slabRenderers.Add(r);
                }
            }

            // 2. S2 Subterranean Staircase (1F -> B1) must have ZERO terrain/slab cutting across walking headroom!
            var s2Hits = new List<string>();
            for (int i = 1; i <= 6; i++)
            {
                float t = i / 7f;
                Vector3 p = Vector3.Lerp(new Vector3(7.0f, 0.0f, 22.8f), new Vector3(7.0f, BasementLevel, 30.8f), t);
                var box = new Bounds(p + Vector3.up * 1.15f, new Vector3(1.90f, 1.44f, 0.70f));
                var hits = Physics.OverlapBox(box.center, box.extents, Quaternion.identity, HospitalScene.SolidMask, QueryTriggerInteraction.Ignore);
                foreach (var h in hits)
                    if (!s2Hits.Contains(h.name)) s2Hits.Add(h.name);
                foreach (var sr in slabRenderers)
                    if (sr.enabled && sr.bounds.Intersects(box) && !s2Hits.Contains(sr.gameObject.name))
                        s2Hits.Add(sr.gameObject.name);
            }
            Check("S2_STAIR_UNBURIED_CLEAR", s2Hits.Count == 0,
                s2Hits.Count == 0 ? "6/6 headroom samples clear (colliders + terrain mesh)" : "obstructions: " + string.Join(", ", s2Hits));

            // 3. K-B, K-C (F1 & F2), and K-E interior stairs must have ZERO slab collision across walking headroom!
            void CheckStairClear(string id, Vector3 a, Vector3 b)
            {
                var bad = new List<string>();
                for (int i = 1; i <= 5; i++)
                {
                    Vector3 p = Vector3.Lerp(a, b, i / 6f);
                    var box = new Bounds(p + Vector3.up * 1.15f, new Vector3(1.40f, 1.40f, 0.60f));
                    var hits = Physics.OverlapBox(box.center, box.extents, Quaternion.identity, HospitalScene.SolidMask, QueryTriggerInteraction.Ignore);
                    foreach (var h in hits)
                        if (!bad.Contains(h.name)) bad.Add(h.name);
                    foreach (var sr in slabRenderers)
                        if (sr.enabled && sr.bounds.Intersects(box) && !bad.Contains(sr.gameObject.name))
                            bad.Add(sr.gameObject.name);
                }
                Check(id, bad.Count == 0, bad.Count == 0 ? "5/5 headroom samples clear (colliders + floor slabs)" : "obstructions: " + string.Join(", ", bad));
            }
            CheckStairClear("KB_STAIR_SLAB_CLEAR", new Vector3(-36.35f, 0.31f, -7.2f), new Vector3(-36.35f, 4.04f, 0.2f));
            CheckStairClear("KC_STAIR_F1_CLEAR", new Vector3(46.2f, 0.30f, 54.6f), new Vector3(46.2f, 4.04f, 61.8f));
            CheckStairClear("KC_STAIR_F2_CLEAR", new Vector3(46.2f, 4.04f, 54.6f), new Vector3(46.2f, 8.04f, 61.8f));
            CheckStairClear("KE_STAIR_SLAB_CLEAR", new Vector3(-38.35f, 0.30f, 41.8f), new Vector3(-38.35f, 4.04f, 47.8f));

            // 4. Count Stretcher Lift Landings (must be 3: 1F, 2F, 3F) & Rooftop Penthouses (must be 3)
            int liftLandings = 0, penthouses = 0, portals1987 = 0, portals2002 = 0, ramps = 0, interiorDoors = 0, parapets = 0;
            foreach (var slot in zones.Values)
            {
                foreach (var tr in slot.permanent.GetComponentsInChildren<Transform>(true))
                {
                    string n = tr.name;
                    string pn = tr.parent != null ? tr.parent.name : "";
                    if (n == "Thang cáng · Cửa tầng và sill") liftLandings++;
                    else if (n.Contains("(LIB-ARCH-055)")) penthouses++;
                    else if (n == "CTCC_ENV_MainEntrancePortal_1987" && pn != n) portals1987++;
                    else if (n == "CTCC_ENV_ClinicEntrancePortal_2002" && pn != n) portals2002++;
                    else if (n.Contains("(LIB-ARCH-053)")) ramps++;
                    else if (n.StartsWith("Door · KA-")) interiorDoors++;
                    else if ((n.Contains("Parapet") || n.Contains("LightCourt Rim") || n.Contains("East Terrace") || n.Contains("North Wing")) && n.EndsWith("· Wall")) parapets++;
                }
            }
            Check("LIFT_LANDINGS_3FLOORS", liftLandings == 3, $"found={liftLandings} (expected 3: 1F/2F/3F)");
            Check("ROOF_PENTHOUSES", penthouses == 3, $"found={penthouses} (KA Lift + KA S1 + KC East)");
            Check("PORTALS_GLAZED_ALL", portals1987 >= 4 && portals2002 >= 5, $"1987={portals1987} (min 4), 2002={portals2002} (min 5)");
            Check("WHEELCHAIR_RAMPS", ramps >= 2, $"found={ramps} (KB South + KE East)");
            Check("CLINICAL_INTERIOR_DOORS", interiorDoors >= 20, $"found={interiorDoors} (expected >=20 across KA 1F-3F)");
            Check("ROOF_PARAPETS_COMPLETE", parapets >= 32, $"found={parapets} perimeter parapet segments across KA..KF + LightCourt + 2F Terraces");

            Debug.Log($"CTCC_BUILDING_ARCH passed={passed} failed={failed} RESULT={(failed == 0 ? "PASS" : "FAIL")}");
            if (failed != 0)
                throw new InvalidOperationException($"Building architecture verification failed ({failed}). See CTCC_BUILDING_ARCH_ITEM.");
        }
    }
}
