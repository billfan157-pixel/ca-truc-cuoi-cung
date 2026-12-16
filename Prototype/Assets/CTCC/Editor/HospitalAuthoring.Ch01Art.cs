using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CTCC.Editor
{
    public sealed partial class HospitalAuthoring
    {
        private void PrepareChapterOneDetailMaterials()
        {
            HospitalSurf("CH01_CementTileR", "CH01_CementTileR", bump: .36f, ao: .70f,
                macro: .19f, macroScale: .29f, risingDamp: 0f, ceilGrime: 0f, floorWear: .12f, microGrain: .015f, tileCells: 8f);
            HospitalSurf("CH01_CementTileB", "CH01_CementTileB", bump: .30f, ao: .64f,
                macro: .10f, macroScale: .28f, risingDamp: 0f, ceilGrime: 0f, floorWear: .08f, microGrain: .015f, tileCells: 8f);
            HeroAtlasMat("LOC01_ChapterDoorSill", hasR: true, bump: .56f, ao: .84f);
        }

        private void DressChapterOneSurfaces()
        {
            Transform court = zones["LOC01"].permanent;
            Transform courtR = zones["LOC01"].real;
            Transform wardR = zones["LOC03"].real;
            Transform deskR = zones["LOC02"].real;

            // Note: CTCC_LOC01_EntryCanopy now integrates a Cycles-baked galvanized gutter, collector hopper, downspout & splash block!
            staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_CH01ReplacementShutter", court,
                new Vector3(11.50f, 1.99f, -8.014f), 0, castShadows: false));
            staticArchitecture.Add(PlaceBlenderModel("CTCC_ENV_CH01ReplacementShutter", court,
                new Vector3(0.39f, 6.08f, -8.014f), 0, scale: new Vector3(0.94f, 0.96f, 1.10f), castShadows: false));

            Decal("Runoff below canopy pipe", "CH01_LimeRunoff", new Vector3(6.12f, 1.42f, -10.663f),
                Vector3.back, .30f, 2.52f, .12f, courtR, .83f);
            Decal("Uneven lime repair below the replacement sash", "CH01_LimeRunoff", new Vector3(11.4f, .59f, -8.032f),
                Vector3.back, 1.18f, 1.13f, .20f, courtR, .59f, -4f);
            Decal("Capillary rise along gate column", "CH01_Capillary", new Vector3(5.43f, .38f, -20.23f),
                Vector3.back, .87f, .75f, .13f, courtR);
            Decal("Gate plaque edge chips", "CH01_EnamelChips", new Vector3(2.57f, 1.56f, -20.245f),
                Vector3.back, .40f, .17f, .055f, courtR, .84f);
            Decal("Canopy sign edge chips", "CH01_EnamelChips", new Vector3(4f, 3.44f, -11.052f),
                Vector3.back, 2.50f, .836f, .067f, courtR, .63f);

            // Wet monsoon fallen lá bàng leaves & mossy tropical plinth dampness grounding LOC01 curbs, drains & Light Court!
            Decal("Courtyard fallen leaves W drain", "FallenLeaves", new Vector3(1.88f, 0.015f, -16.95f),
                Vector3.up, 2.15f, 1.95f, 0.14f, courtR, 0.88f, 18f);
            Decal("Courtyard fallen leaves E planter", "FallenLeaves", new Vector3(6.32f, 0.015f, -14.15f),
                Vector3.up, 2.35f, 2.05f, 0.14f, courtR, 0.90f, -34f);
            Decal("Approach fallen leaves gate W", "FallenLeaves", new Vector3(1.95f, 0.015f, -21.20f),
                Vector3.up, 1.85f, 1.65f, 0.14f, courtR, 0.84f, 62f);
            Decal("Approach fallen leaves gate E", "FallenLeaves", new Vector3(6.15f, 0.015f, -21.85f),
                Vector3.up, 1.90f, 1.75f, 0.14f, courtR, 0.82f, -115f);
            Decal("Light court fallen leaves N", "FallenLeaves", new Vector3(9.45f, -0.025f, 10.10f),
                Vector3.up, 2.65f, 2.15f, 0.14f, wardR, 0.92f, 44f);
            Decal("Gate pillar moss W", "MossDamp", new Vector3(2.55f, 0.42f, -20.24f),
                Vector3.back, 1.05f, 0.82f, 0.18f, courtR, 0.82f);
            Decal("Curb drain moss W", "MossDamp", new Vector3(1.68f, 0.018f, -13.85f),
                Vector3.up, 1.55f, 2.45f, 0.16f, courtR, 0.76f, 8f);
            Decal("Curb drain moss E", "MossDamp", new Vector3(6.32f, 0.018f, -17.10f),
                Vector3.up, 1.50f, 2.30f, 0.16f, courtR, 0.74f, -12f);
            Decal("Canopy downspout moss", "MossDamp", new Vector3(6.24f, 0.48f, -10.66f),
                Vector3.back, 0.92f, 0.98f, 0.18f, courtR, 0.84f);

            Decal("Damp behind reception bench", "CH01_Capillary", new Vector3(9.002f, .38f, -5.06f),
                Vector3.left, 2.45f, .78f, .13f, deskR, .79f);
            Decal("Sill varnish worn at the document slot", "CH01_VarnishWear", new Vector3(2.072f, 1.19f, -3.24f),
                Vector3.right, .67f, .12f, .065f, deskR, .89f);
            Decal("Counter plaque lacquer worn at corners", "CH01_EnamelChips", new Vector3(2.094f, .67f, -3.35f),
                Vector3.right, .89f, .338f, .052f, deskR, .76f);
            Decal("Entry grit fan in R", "CH01_WheelWear", new Vector3(4.11f, .013f, -6.88f),
                Vector3.up, 1.22f, 1.98f, .09f, deskR, .64f, -9f);

            // An old chip under the sill and a worn section of the route take different shapes.
            Decal("Broken capillary line from Ward 101 basin", "CH01_Capillary", new Vector3(13.64f, .44f, 6.57f),
                Vector3.left, 1.84f, .80f, .18f, wardR, .9f);
            Decal("Ward lever hand wear", "CH01_VarnishWear", new Vector3(5.486f, 1.02f, 4.085f),
                Vector3.left, .23f, .45f, .10f, wardR, .65f);
            Decal("Old wheel wear at the corridor turn", "CH01_WheelWear", new Vector3(4.14f, .013f, 6.00f),
                Vector3.up, 1.52f, 4.8f, .10f, wardR, .76f, 7f);
            Decal("B floor kept clear along the working route", "CH01_WheelWear", new Vector3(4.08f, .013f, 5.86f),
                Vector3.up, 1.33f, 4.1f, .1f, zones["LOC03"].report, .26f, 7f);
            Decal("Room 101 plaque corner wear", "CH01_EnamelChips", new Vector3(5.473f, 3.08f, 4.75f),
                Vector3.left, .653f, .245f, .049f, wardR, .75f);

            Decal("Asphalt patch beside night gate pier", "CH01_PavementRepair", new Vector3(5.01f, .018f, -21.94f),
                Vector3.up, 2.34f, 1.28f, .062f, courtR, .89f, -20f);
            Decal("Mineral seep below the basin waste arm", "CH01_BasinRunoff", new Vector3(13.699f, .24f, 6.57f),
                Vector3.left, .45f, .58f, .041f, wardR, .91f);

            // AAA Horror Micro-Weathering & Lived-In Hospital Imperfections across LOC01–LOC03 & STAFF:
            // 1. Cast-iron slotted storm-drain trench bridging the z=-20.0 asphalt-to-courtyard seam cleanly (zero collider bump!)
            var gateDrain = Box("Gate threshold storm-drain trench", new Vector3(4.00f, 0.004f, -19.95f),
                new Vector3(2.86f, 0.020f, 0.44f), Mat("CH01_GateDrainGrate"), court, solid: false, isStatic: true);
            gateDrain.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            staticArchitecture.Add(gateDrain);

            // 2. Tracked-in monsoon wet bootprints, umbrella drips & damp mud sheen inside LOC02 ENTRY doorway (R 2012!)
            Decal("LOC02 Entry wet monsoon tracks", "CH01_WetEntryTracks", new Vector3(3.92f, 0.014f, -6.45f),
                Vector3.up, 2.55f, 3.25f, 0.14f, deskR, 0.94f, 6f);
            Decal("LOC02 Entry wet footprints turn", "CH01_WetEntryTracks", new Vector3(3.15f, 0.014f, -4.45f),
                Vector3.up, 1.65f, 1.95f, 0.14f, deskR, 0.68f, -26f);
            Decal("Canopy umbrella drip puddle R", "DampFloor", new Vector3(5.55f, 0.016f, -8.70f),
                Vector3.up, 0.95f, 0.95f, 0.10f, courtR, 0.72f, 15f);

            // 3. Iron-oxide vertical rust streaks & monsoon seepage rings beneath conduits, outlets & corners (R 2012)
            Decal("Ward101 Bed4 outlet rust drip", "CH01_RustBracketDrip", new Vector3(12.22f, 1.32f, 1.985f),
                Vector3.forward, 0.56f, 0.92f, 0.12f, wardR, 0.78f);
            Decal("Ward101 Bed4 conduit leak stain", "CH01_CeilingLeakStain", new Vector3(12.15f, 2.86f, 1.985f),
                Vector3.forward, 1.65f, 1.35f, 0.14f, wardR, 0.72f, 12f);
            Decal("Ward101 mirror top rust seep", "CH01_RustBracketDrip", new Vector3(13.68f, 1.72f, 6.57f),
                Vector3.left, 0.72f, 0.96f, 0.12f, wardR, 0.76f);
            Decal("Hall conduit rust drip E", "CH01_RustBracketDrip", new Vector3(5.48f, 2.15f, 9.20f),
                Vector3.left, 0.65f, 1.15f, 0.14f, wardR, 0.74f);
            Decal("Hall north seepage stain W", "CH01_CeilingLeakStain", new Vector3(2.52f, 2.95f, 12.10f),
                Vector3.right, 1.85f, 1.35f, 0.14f, wardR, 0.68f, -8f);
            Decal("Staff desk wall damp leak", "CH01_CeilingLeakStain", new Vector3(-1.02f, 2.65f, 4.10f),
                Vector3.right, 1.45f, 1.25f, 0.14f, wardR, 0.66f, 15f);
            Decal("LOC02 waiting wall damp stain", "CH01_CeilingLeakStain", new Vector3(8.98f, 2.55f, -3.40f),
                Vector3.left, 1.95f, 1.45f, 0.14f, deskR, 0.65f, -14f);

            // 4. Targeted usage wear (hand-touch switch/jamb zones & caster/foot wear paths — strictly motivated, never uniform dirt!)
            Transform deskB = zones["LOC02"].report;
            Transform wardB = zones["LOC03"].report;
            Decal("LOC02 service-slot visitor scuff R", "Interior_CasterTurn", new Vector3(2.68f, 0.012f, -3.24f),
                Vector3.up, 1.15f, 1.45f, 0.08f, deskR, 0.50f, 12f, drawDistance: 14f);
            Decal("LOC02 service-slot visitor scuff B", "Interior_CasterTurn", new Vector3(2.68f, 0.012f, -3.24f),
                Vector3.up, 1.10f, 1.38f, 0.08f, deskB, 0.22f, 12f, drawDistance: 14f);
            Decal("STAFF switch hand polish R", "Interior_HandPolish", new Vector3(1.095f, 1.24f, 6.68f),
                Vector3.left, 0.36f, 0.42f, 0.06f, wardR, 0.70f, 0f, drawDistance: 12f);
            Decal("STAFF switch hand polish B", "Interior_HandPolish", new Vector3(1.095f, 1.24f, 6.68f),
                Vector3.left, 0.34f, 0.40f, 0.06f, wardB, 0.34f, 0f, drawDistance: 12f);
            Decal("HALL cross-door jamb hand wear R", "Interior_HandPolish", new Vector3(2.505f, 1.12f, 8.06f),
                Vector3.right, 0.28f, 0.46f, 0.06f, wardR, 0.64f, 0f, drawDistance: 12f);
            Decal("HALL cross-door jamb hand wear B", "Interior_HandPolish", new Vector3(2.505f, 1.12f, 8.06f),
                Vector3.right, 0.26f, 0.44f, 0.06f, wardB, 0.30f, 0f, drawDistance: 12f);
            Decal("STAFF chair swivel scuff R", "Interior_CasterTurn", new Vector3(0.32f, 0.012f, 3.65f),
                Vector3.up, 0.94f, 1.04f, 0.08f, wardR, 0.56f, -18f, drawDistance: 14f);
            Decal("STAFF chair swivel scuff B", "Interior_CasterTurn", new Vector3(0.32f, 0.012f, 3.65f),
                Vector3.up, 0.90f, 1.00f, 0.08f, wardB, 0.26f, -18f, drawDistance: 14f);
            Decal("Ward101 MedCab caster track R", "Interior_CasterTurn", new Vector3(13.28f, 0.012f, 4.42f),
                Vector3.up, 0.68f, 1.85f, 0.08f, wardR, 0.64f, 0f, drawDistance: 14f);
            Decal("Ward101 MedCab caster track B", "Interior_CasterTurn", new Vector3(13.28f, 0.012f, 4.42f),
                Vector3.up, 0.66f, 1.80f, 0.08f, wardB, 0.24f, 0f, drawDistance: 14f);

            DressChapterOneDoorSills();
        }

        private void DressChapterOneDoorSills()
        {
            // Seat the inlay over the raised granite sill and portico deck.
            PlaceAtOpening("ENTRY", "LOC02", .025f);
            PlaceAtOpening("GATE-101", "LOC03", 0f);
            PlaceAtOpening("GATE-STORE", "LOC03", 0f);
            PlaceAtOpening("GATE-CAPCUU", "LOC04", 0f);
            PlaceAtOpening("GATE-CAPCUU-B", "LOC04", 0f);
            // DOOR-STAFF threshold is now integrated directly into CTCC_ENV_StaffCrossDoorFrame (zero overlapping double sill!)

            void PlaceAtOpening(string id, string zone, float height)
            {
                var opening = Opening(id);
                PlaceSill(zones[zone].permanent, new Vector3(opening.x, height, opening.z),
                    opening.alongX ? 0f : -90f, opening.width);
            }

            void PlaceSill(Transform parent, Vector3 position, float angle, float width)
            {
                var sill = PlaceBlenderModel("CTCC_ENV_CH01DoorSill", parent, position, angle,
                    scale: new Vector3(width / 1.2f, 1f, 1f), castShadows: false);
                staticArchitecture.Add(sill);
            }
        }

        private void ConfigureReceptionGlazing(GameObject partition)
        {
            var finishes = multiScene ? zones["LOC02"].region.finishes : world.finishes;
            var oldGlass = ReferenceMaterial("Glass");
            var glazing = Shader.Find("CTCC/ReceptionGlazing");
            if (glazing == null) throw new InvalidOperationException("Missing reception glass shader.");
            var clearGlass = Glaze("CH01_ReceptionGlass", new Color(.24f, .36f, .32f, .042f), .14f, .22f, .72f, .22f);
            var agedGlass = Glaze("CH01_ReceptionGlassR", new Color(.20f, .27f, .26f, .092f), .56f, .18f, .48f, .62f);
            foreach (var surface in partition.GetComponentsInChildren<Renderer>(true))
            {
                Material[] original = surface.sharedMaterials;
                if (!original.Any(IsGlazing)) continue;
                var finish = finishes.Find(f => f.renderer == surface);
                if (finish == null)
                {
                    finish = new LayerFinish { renderer = surface };
                    AddFinish(finish);
                }
                finish.realMaterials = ReplaceGlass(finish.realMaterials ?? original, agedGlass);
                finish.reportMaterials = ReplaceGlass(finish.reportMaterials ?? original, clearGlass);
                surface.sharedMaterials = finish.realMaterials;
            }

            Material Glaze(string name, Color tint, float residue, float highlight, float refl, float dustRough)
            {
                var material = RebirthMaterial(name, oldGlass);
                material.shader = glazing;
                material.SetColor("_Tint", tint);
                material.SetFloat("_EdgeSoil", residue);
                material.SetFloat("_BroadGlint", highlight);
                material.SetFloat("_ReflectionStrength", refl);
                material.SetFloat("_DustRoughness", dustRough);
                material.renderQueue = (int)RenderQueue.Transparent + 2;
                EditorUtility.SetDirty(material);
                return material;
            }

            bool IsGlazing(Material material) => material == oldGlass || material == clearGlass || material == agedGlass;
            Material[] ReplaceGlass(Material[] materials, Material target) =>
                materials.Select(m => IsGlazing(m) ? target : m).ToArray();

            BrushReceptionMetal(partition, finishes);
        }

        private static void BrushReceptionMetal(GameObject partition, System.Collections.Generic.List<LayerFinish> finishes)
        {
            var steel = ReferenceMaterial("Steel");
            var brushed = RebirthMaterial("CH01_BrushedReceptionSteel", steel);
            brushed.SetFloat("_Smoothness", .48f);
            brushed.SetColor("_BaseColor", new Color(.85f, .87f, .84f));
            EditorUtility.SetDirty(brushed);
            foreach (var surface in partition.GetComponentsInChildren<Renderer>(true))
            {
                Material[] original = surface.sharedMaterials;
                if (!original.Contains(steel)) continue;
                surface.sharedMaterials = ReplaceSteel(original);
                var finish = finishes.Find(f => f.renderer == surface);
                if (finish?.realMaterials != null) finish.realMaterials = ReplaceSteel(finish.realMaterials);
                if (finish?.reportMaterials != null) finish.reportMaterials = ReplaceSteel(finish.reportMaterials);
            }

            Material[] ReplaceSteel(Material[] source) => source.Select(m => m == steel ? brushed : m).ToArray();
        }

        private void DressLanWorkstation(Transform common, Transform deskMark)
        {
            // Native-height ergonomic counter stool-chair (seat 0.60m, zero Y-stretch!) + knees fit inside recessed kneehole!
            // DEC-V48-AN01-AAA-01: Keep dynamic (excluded from staticArchitecture batching) so Act 1 can physically nudge it back when Lan departs!
            var chair = PlaceBlenderModel("CTCC_PROP_CH01DutyChair", common,
                deskMark.position - deskMark.forward * .07f, -88, castShadows: true);
            if (multiScene && zones.TryGetValue("LOC02", out var loc02Zone))
                loc02Zone.region.receptionDutyChair = chair.transform;
            var shelf = PlaceBlenderModel("CTCC_PROP_CH01FileRack", common,
                new Vector3(-.985f, 1.38f, -1.92f), -90, castShadows: true);
            staticArchitecture.Add(shelf);
            // Open active duty book belongs to 2005 operational B shift (cleared in 2012 abandoned R!)
            var bookParent = multiScene ? zones["LOC02"].report : report;
            var book = PlaceBlenderModel("CTCC_PROP_CH01DutyBook", bookParent,
                deskMark.position + deskMark.forward * .435f + Vector3.up * 1.129f, 84, pairRB: false, castShadows: false);
            staticArchitecture.Add(book);
            Decal("Shaded tile beneath duty chair", "BedContact", new Vector3(.17f, .013f, -3.30f),
                Vector3.up, .70f, .78f, .10f, common, .62f);
        }

        private Material CreateCh01Asphalt()
        {
            return WetSurfaceMat("CH01_AsphaltRain", "WetAsphalt", new Color(.94f, .96f, 1.0f),
                bump: .38f, ao: .80f, smooth: .46f, wetScale: .92f, puddles: .35f,
                puddleSmooth: .91f, wetDarken: .70f, macro: .24f, ripple: .62f,
                overrideMask: Tex("CH01_AsphaltHumidity_Mask"), wetFilmLocalization: .65f);
        }

        private Material CreateCh01CourtyardRain()
        {
            return WetSurfaceMat("CH01_CourtyardRain", "ConcretePavingR", new Color(.84f, .88f, .92f),
                bump: .52f, ao: .84f, smooth: .48f, wetScale: .96f, puddles: .46f,
                puddleSmooth: .92f, wetDarken: .58f, macro: .22f, ripple: .62f, wetFilmLocalization: .34f);
        }

        private void AddCh01Puddles()
        {
            var shader = Shader.Find("CTCC/RainRipples");
            if (shader == null) throw new System.InvalidOperationException("Missing CTCC/RainRipples.");
            var ripple = MaterialAsset("CH01_RainRipples", shader);
            ripple.SetColor("_Glint", new Color(.52f, .64f, .72f, .62f));
            EditorUtility.SetDirty(ripple);

            // Reflective organic monsoon puddles positioned along drainage lows & storm grates (leaving dry portico z > -10.95 dry!)
            var pockets = new (Vector3 position, Vector2 size, float yaw)[]
            {
                (new Vector3(5.05f, .016f, -21.55f), new Vector2(1.95f, 1.15f), 26),
                (new Vector3(2.90f, .016f, -23.10f), new Vector2(2.30f, 1.20f), -18),
                (new Vector3(2.38f, .017f, -16.95f), new Vector2(2.35f, 1.25f), 24),
                (new Vector3(5.58f, .017f, -13.75f), new Vector2(2.15f, 1.05f), -21),
                (new Vector3(6.48f, .017f, -10.88f), new Vector2(1.45f, .92f), -12),
                (new Vector3(11.15f, -.029f, 9.92f), new Vector2(1.85f, .92f), 14),
                (new Vector3(7.15f, -.029f, 10.21f), new Vector2(1.25f, .68f), -21)
            };
            foreach (var pocket in pockets)
            {
                // The inner court is owned by LOC03, regardless of the roof height above it.
                var parent = zones[pocket.position.z < 0 ? "LOC01" : "LOC03"].real;
                var surface = Flat("Rain rings on shallow water", "CH01_RainRipples", pocket.position,
                    Vector3.up, pocket.size, parent);
                surface.transform.rotation = Quaternion.Euler(0, pocket.yaw, 0) * surface.transform.rotation;
            }
        }
    }
}
