using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace CTCC.Editor
{
    public sealed partial class HospitalAuthoring
    {
        public static void UpdateRebirthTwo()
        {
            UpdateRegion("LOC01_Exterior", DressRebirthCourtyard);
            UpdateRegion("LOC02_Reception", DressRebirthReception);
            UpdateRegion("LOC03_Ward101", DressRebirthWard);
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(BootstrapSceneFile);
            Debug.Log("CTCC_CH01_WORLD Authored LOC01–LOC03 and STAFF.");
        }

        private static void UpdateRegion(string file, Action<ZoneRegion> dress)
        {
            var stage = EditorSceneManager.OpenScene(Root + "/Scenes/" + file + ".unity");
            dress(Object.FindFirstObjectByType<ZoneRegion>());
            EditorSceneManager.SaveScene(stage);
        }

        private static Transform Named(Transform root, string name) =>
            root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name)
                ?? throw new InvalidOperationException("CH01 authoring: missing " + name);

        private static SceneTarget Target(ZoneRegion region, string id) =>
            region.GetComponentsInChildren<SceneTarget>(true).Single(t => t.id == id);

        private static void Contact(SceneTarget target, Vector3 point, Vector3 facing = default)
        {
            if (target.handhold == null)
            {
                target.handhold = new GameObject("Point of contact").transform;
                target.handhold.SetParent(target.transform, false);
            }
            target.handhold.position = point;
            if (facing != Vector3.zero) target.handhold.rotation = Quaternion.LookRotation(facing);
        }

        private static Transform WorkingProp(ZoneRegion region, string oldName, string newName, bool pair, bool castShadows = false)
        {
            var holder = Named(region.transform, oldName);
            var existing = holder.Find(newName);
            if (existing != null) return existing;
            region.finishes.RemoveAll(f => f.renderer != null && f.renderer.transform.IsChildOf(holder));
            while (holder.childCount != 0) Object.DestroyImmediate(holder.GetChild(0).gameObject);
            return AddWorkingModel(region, holder, newName, pair, castShadows);
        }

        private static Transform AddWorkingModel(ZoneRegion region, Transform parent, string asset, bool pair, bool castShadows = false)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Models + asset + ".fbx");
            if (prefab == null) throw new InvalidOperationException("Missing prop asset " + asset);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (var surface in instance.GetComponentsInChildren<MeshRenderer>(true))
            {
                surface.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                Material[] reportMaterials = surface.sharedMaterials.Select(m => ReferenceMaterial(ReportKey(CleanMatName(m.name)))).ToArray();
                Material[] realMaterials = pair
                    ? surface.sharedMaterials.Select(m => ReferenceMaterial(AgedKey(ReportKey(CleanMatName(m.name))))).ToArray()
                    : reportMaterials;
                surface.sharedMaterials = realMaterials;
                if (pair && !realMaterials.SequenceEqual(reportMaterials))
                    region.finishes.Add(new LayerFinish { renderer = surface, reportMaterials = reportMaterials, realMaterials = realMaterials });
            }
            return instance.transform;
        }

        private static Material ReferenceMaterial(string key) =>
            AssetDatabase.LoadAssetAtPath<Material>(Root + "/Generated/Materials/Reference_" + key + ".mat")
            ?? throw new InvalidOperationException("Missing CH01 material " + key);

        private static Material RebirthMaterial(string name, Material original)
        {
            string path = Root + "/Generated/Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(original);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void DressRebirthCourtyard(ZoneRegion region)
        {
            LightNamed(region, "Key below entry canopy").intensity = 5.4f;
            var street = LightNamed(region, "Street wash at the gate");
            street.intensity = 2.75f;
            street.range = 13.5f;
            LightNamed(region, "Gatehouse warm porch light").intensity = 1.75f;
            var canopy = Named(region.transform, "Canopy sodium cone").GetComponent<Renderer>();
            var beam = RebirthMaterial("CH01_CanopyBeam", ReferenceMaterial("BeamWarm"));
            beam.SetColor("_Tint", new Color(.94f, .76f, .46f, .056f));
            beam.SetVector("_ConeTop", new Vector4(4f, 2.66f, -8.65f, 0f));
            beam.SetVector("_ConeBottom", new Vector4(4f, .10f, -9.20f, 0f));
            beam.SetFloat("_Cull", (float)CullMode.Back);
            beam.EnableKeyword("_CTCC_ROUND_BEAM");
            EditorUtility.SetDirty(beam);
            canopy.sharedMaterial = beam;
            var mist = Named(region.transform, "LOC01 exterior courtyard mist").GetComponent<ParticleSystem>();
            mist.transform.position = new Vector3(4f, .34f, -15.6f);
            var mistMain = mist.main;
            mistMain.startSize = new ParticleSystem.MinMaxCurve(1.85f, 2.9f);
            mistMain.startColor = new Color(.52f, .66f, .74f, .042f);
            var mistShape = mist.shape;
            mistShape.scale = new Vector3(13.2f, .28f, 12.6f);
            var rainLoop = region.roomLoops.Single(loop => loop.source.name == "Loop · Rain");
            rainLoop.source.transform.position = new Vector3(3.2f, 1.7f, -14.1f);
            rainLoop.source.minDistance = 3.0f;
            rainLoop.level = .70f;
            TuneDecal(region, "CourtyardPuddle_1", .76f, 13f);
            TuneDecal(region, "CourtyardPuddle_2", .71f, 13f);
            TuneDecal(region, "ApproachPuddle", .74f, 11f);
        }

        private static void DressRebirthReception(ZoneRegion region)
        {
            var holder = Named(region.transform, "CTCC_PROP_ReceptionProps");
            var existingProp = holder.Find("CTCC_PROP_ReceptionWorking");
            // Force refresh ReceptionWorking if DeskPen was not yet separated from DutyLedger (AAA v3.0 upgrade)!
            if (existingProp != null && existingProp.GetComponentsInChildren<Transform>(true).All(t => t.name != "DeskPen"))
            {
                region.finishes.RemoveAll(f => f.renderer != null && f.renderer.transform.IsChildOf(holder));
                Object.DestroyImmediate(existingProp.gameObject);
            }
            var prop = WorkingProp(region, "CTCC_PROP_ReceptionProps", "CTCC_PROP_ReceptionWorking", true, castShadows: true);
            region.receptionHandset = Named(prop, "Handset");
            region.receptionDeskPen = prop.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "DeskPen");
            Bounds ledger = Named(prop, "DutyLedger").GetComponent<Renderer>().bounds;
            Contact(Target(region, "AN01"), new Vector3(ledger.max.x - .035f, ledger.max.y + .02f, ledger.center.z));
            MountAn01TurningPage(region, prop, ledger);
            MountAn01GlassHand(region);
            RefreshDiegeticB08Echo(region, ledger);
            var board = region.receptionBoard.GetComponent<Renderer>().bounds;
            Contact(Target(region, "BOARD"), board.center + Vector3.up * .04f);
            region.phoneAnchor.transform.position = region.receptionHandset.GetComponent<Renderer>().bounds.center;
            PutInDrawer(region, region.drawerDesk, "DrawerPencil", new Vector3(-.144f, -.020f, .072f), 71f);
            DrawerPaper(region, region.drawerDesk, "OBS_RECEPTION_DRAWER", "ReceptionRosterSheet");

            // Keep legacy ceramic glaze fallback ONLY when hero Blender counter is absent!
            if (region.transform.GetComponentsInChildren<Transform>(true).All(t => t.name != "CTCC_LOC02_ReceptionCounter"))
            {
                var countertop = Named(region.transform, "Wide counter top").GetComponent<Renderer>();
                var glaze = RebirthMaterial("CH01_CounterCeramic", ReferenceMaterial("Ceramic"));
                glaze.SetFloat("_Smoothness", .49f);
                glaze.SetColor("_BaseColor", new Color(.94f, .92f, .87f));
                EditorUtility.SetDirty(glaze);
                countertop.sharedMaterial = glaze;
            }
            LightNamed(region, "Reception glass silhouette backlight").intensity = 1.49f;
            region.lanVoiceAnchor.minDistance = 1.35f;
            region.lanVoiceAnchor.maxDistance = 11f;
        }

        private static void DressRebirthWard(ZoneRegion region)
        {
            var clipboard = region.f101WallRenderer.bounds.center;
            var form = Target(region, "F101");
            Contact(form, clipboard + Vector3.right * .075f, Vector3.right);
            form.frontOnly = true;
            var bin = WorkingProp(region, "CTCC_PROP_PedalBin", "CTCC_PROP_PedalBinWorking", true);
            if (region.pedalBin == null)
            {
                var hinge = Named(bin, "BinHinge").GetComponent<Renderer>().bounds.center + Vector3.up * .017f;
                var lid = Named(bin, "BinLid");
                var pedal = Named(bin, "BinPedal");
                Vector3 axis = bin.parent.right;
                Vector3 pedalCenter = pedal.GetComponent<Renderer>().bounds.center;
                var rig = bin.gameObject.AddComponent<Ch01PedalBin>();
                rig.lidAngle = Vector3.Dot(Vector3.Cross(axis, lid.GetComponent<Renderer>().bounds.center - hinge), Vector3.up) > 0 ? 76f : -76f;
                rig.lid = Pivot("Enamel lid hinge", lid, hinge);
                Vector3 pedalBase = Vector3.Lerp(new Vector3(bin.position.x, pedalCenter.y, bin.position.z), pedalCenter, .68f);
                rig.pedalAngle = Vector3.Dot(Vector3.Cross(axis, pedalCenter - pedalBase), Vector3.up) > 0 ? -13f : 13f;
                rig.pedal = Pivot("Foot pedal pivot", pedal, pedalBase);
                region.pedalBin = rig;

                Transform Pivot(string name, Transform part, Vector3 point)
                {
                    var pivot = new GameObject(name).transform;
                    pivot.SetParent(bin.parent, false);
                    pivot.position = point;
                    part.SetParent(pivot, true);
                    return pivot;
                }
            }

            PutInDrawer(region, region.drawerBed3, "DrawerGauze", new Vector3(.121f, -.021f, -.071f), -10f);
            PutInDrawer(region, region.drawerNurse, "DrawerClip", new Vector3(-.124f, -.018f, -.068f), 28f);
            DrawerPaper(region, region.drawerBed3, "OBS101D", "Bed3MedsSheet");
            DrawerPaper(region, region.drawerNurse, "OBS_SHIFT_LOG", "ShiftGuideDrawerSheet");
            var trace = WorkingProp(region, "CTCC_PROP_Bed4BlanketTrace", "CTCC_PROP_Bed4TracesWorking", false);
            TraceTarget("OBS101A_BLANKET", "Chăn gấp ở hốc giường", "Bed4CottonTrace");
            TraceTarget("OBS101A_SLIPPERS", "Đôi dép cao su nhỏ", "Bed4RubberTrace");
            // Core v3.6.2 (DEC-V361-CH01-01): OBS101A in Layer B is strictly blanket + slippers (zero wheel tracks in B!).
            var bed4Trace = Target(region, "OBS101A");
            bed4Trace.title = "Dấu sử dụng tại vị trí giường 4";
            bed4Trace.focusPriority = -1;
            bed4Trace.transform.position = trace.position + Vector3.up * .16f;
            bed4Trace.GetComponent<BoxCollider>().size = new Vector3(.88f, .34f, .88f);
            Contact(bed4Trace, bed4Trace.transform.position);

            var cloth = region.curtainCloth;
            var occluder = cloth.Find("Curtain sight surface");
            if (occluder == null)
            {
                occluder = new GameObject("Curtain sight surface") { layer = HospitalScene.SightOccluderLayer }.transform;
                occluder.SetParent(cloth, false);
                var surface = occluder.gameObject.AddComponent<BoxCollider>();
                var bounds = cloth.GetComponent<MeshFilter>().sharedMesh.bounds;
                surface.center = bounds.center;
                surface.size = bounds.size;
                surface.isTrigger = true;
            }
            Target(region, "CURTAIN-101").visibilitySurface = occluder.GetComponent<Collider>();

            LightNamed(region, "Room 101 GI bounce B").intensity = .98f;
            LightNamed(region, "Room 101 floor bounce R").intensity = 1.29f;
            if (region.bed4TubeLight != null) region.bed4TubeLight.intensity = 1.31f;
            TuneDecal(region, "WindowWaterRun_1", .83f, 12f);
            TuneDecal(region, "WindowWaterRun_2", .49f, 12f);
            TuneDecal(region, "WindowFloorDamp_1", .78f, 12f);
            TuneDecal(region, "WindowFloorDamp_2", .74f, 12f);
            TuneDecal(region, "RefutedBed4DampWall", .78f, 10f);
            var drips = region.roomLoops.Single(loop => loop.source.name == "Loop · Drips");
            drips.source.transform.position = new Vector3(9.05f, .30f, 7.70f);
            drips.source.maxDistance = 6.5f;
            drips.level = .69f;
            foreach (var tube in region.roomLoops.Where(loop => loop.source.name == "Loop · Tube" && loop.source.transform.position.x > 5.5f))
            {
                tube.source.transform.position = new Vector3(9.74f, 3.25f, 5.62f);
                tube.source.maxDistance = 6.2f;
                tube.level = .35f;
            }

            void TraceTarget(string id, string title, string partName)
            {
                var model = Named(trace, partName);
                var marker = trace.Find(id);
                if (marker != null) return;
                GameObject item = new GameObject(id) { layer = HospitalScene.InteractLayer };
                item.transform.SetParent(trace, true);
                var bounds = model.GetComponent<Renderer>().bounds;
                item.transform.position = bounds.center + Vector3.up * .025f;
                item.transform.rotation = Quaternion.identity;
                var hit = item.AddComponent<BoxCollider>();
                hit.isTrigger = true;
                hit.size = new Vector3(bounds.size.x + .04f, Mathf.Max(.08f, bounds.size.y + .03f), bounds.size.z + .04f);
                var target = item.AddComponent<SceneTarget>();
                target.id = id;
                target.title = title;
                target.focusPriority = 1;
                target.handhold = item.transform;
            }
        }

        private static void PutInDrawer(ZoneRegion region, Transform drawer, string part, Vector3 point, float yaw)
        {
            if (drawer.Find(part + " mount") != null) return;
            var mount = new GameObject(part + " mount").transform;
            mount.SetParent(drawer, false);
            var model = AddWorkingModel(region, mount, "CTCC_PROP_CH01DrawerContents", false);
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>(true))
                if (renderer.name != part) Object.DestroyImmediate(renderer.gameObject);
            mount.localPosition = point;
            mount.localRotation = Quaternion.Euler(0, yaw, 0);
        }

        private static void DrawerPaper(ZoneRegion region, Transform drawer, string id, string sheet)
        {
            var target = Target(region, id);
            var bounds = Named(drawer, sheet).GetComponent<Renderer>().bounds;
            target.transform.SetPositionAndRotation(bounds.center + Vector3.up * .032f, Quaternion.identity);
            target.GetComponent<BoxCollider>().size = new Vector3(bounds.size.x, .057f, bounds.size.z);
            Contact(target, target.transform.position);
        }

        private static void MountAn01TurningPage(ZoneRegion region, Transform receptionWorking, Bounds ledger)
        {
            if (region == null || receptionWorking == null) return;
            Transform holder = receptionWorking.parent != null ? receptionWorking.parent : receptionWorking;
            Transform existing = holder.Find("AN01_TurningPagePivot");
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "CTCC_PROP_An01TurningPage.fbx");
            if (prefab == null)
            {
                Debug.LogWarning("CTCC_AN01: CTCC_PROP_An01TurningPage.fbx not found; skipping turning-page mount.");
                return;
            }

            var pivotGo = new GameObject("AN01_TurningPagePivot");
            pivotGo.transform.SetParent(holder, false);
            pivotGo.transform.position = new Vector3(ledger.center.x, ledger.min.y + 0.025f, ledger.center.z);
            // Rotate 180 deg around Y so the page starts cleanly on the near (visitor-side) right page
            // directly underneath DeskPen and curls over the spine onto the far page!
            pivotGo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);

            var pageInst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, pivotGo.transform);
            PrefabUtility.UnpackPrefabInstance(pageInst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            pageInst.transform.localPosition = Vector3.zero;
            // Preserve the FBX's native imported (-90 deg X) orientation so it aligns identically with DutyLedger!
            pageInst.transform.localScale = Vector3.one;

            foreach (var col in pageInst.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(col);

            var lit = Shader.Find("Universal Render Pipeline/Lit");
            Material matR = CreateTurnPageMat("AN01_TurnPage_R", lit, "AN01_TurnPage_R.png", smooth: 0.08f);
            Material matB = CreateTurnPageMat("AN01_TurnPage_B", lit, "AN01_TurnPage_B.png", smooth: 0.14f);

            foreach (var r in pageInst.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = true;
                r.sharedMaterials = r.sharedMaterials.Length >= 2 ? new[] { matR, matB } : new[] { matR };
                if (r is SkinnedMeshRenderer smr)
                    smr.updateWhenOffscreen = true;
            }

            // Cache the 5-bone chain (PageBone_0..4) for dynamic physical S-curve paper bending in AnchorCinematicDirector!
            var allT = pageInst.GetComponentsInChildren<Transform>(true);
            var bones = new Transform[5];
            int foundBones = 0;
            for (int i = 0; i < 5; i++)
            {
                string bn = "PageBone_" + i;
                bones[i] = allT.FirstOrDefault(t => t.name == bn);
                if (bones[i] != null) foundBones++;
            }
            region.an01TurningPageBones = foundBones == 5 ? bones : Array.Empty<Transform>();

            // Hidden outside active AN01 cutscene for zero idle draw calls and zero visual change!
            pivotGo.SetActive(false);
            region.an01TurningPage = pivotGo.transform;
        }

        private static void MountAn01GlassHand(ZoneRegion region)
        {
            if (region == null) return;
            Transform existing = region.transform.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t => t.name == "AN01_GlassHandPivot");
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "CTCC_PROP_An01GlassHand.fbx");
            if (prefab == null)
            {
                Debug.LogWarning("CTCC_AN01: CTCC_PROP_An01GlassHand.fbx not found; skipping 3D glass hand mount.");
                return;
            }

            var pivotGo = new GameObject("AN01_GlassHandPivot");
            Transform permParent = region.transform.Find("Physical continuity") ?? region.transform;
            pivotGo.transform.SetParent(permParent, false);
            // Mounted tightly against the inner side of the center reception glass pane (x=2.02, z=-3.24, y=1.74)!
            pivotGo.transform.position = new Vector3(2.010f, 1.74f, -3.24f);
            pivotGo.transform.rotation = Quaternion.identity;

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, pivotGo.transform);
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localScale = Vector3.one;

            foreach (var col in inst.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(col);

            var lit = Shader.Find("Universal Render Pipeline/Lit");
            Material skinMat = CreateSimplePropMat("AN01_GlassHand_Skin", lit, new Color(0.26f, 0.23f, 0.22f), smooth: 0.32f);
            Material silMat = CreateSimplePropMat("AN01_GlassHand_Silhouette", lit, new Color(0.038f, 0.048f, 0.056f), smooth: 0.14f);

            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = true;
                r.sharedMaterials = r.sharedMaterials.Length >= 2 ? new[] { skinMat, silMat } : new[] { skinMat };
            }

            pivotGo.SetActive(false);
            region.an01GlassHand = pivotGo.transform;
        }

        private static void RefreshDiegeticB08Echo(ZoneRegion region, Bounds ledger)
        {
            if (region == null) return;
            Transform parent = region.transform.Find("Physical continuity") ?? region.transform;
            if (region.b08Echo != null)
            {
                parent = region.b08Echo.transform.parent != null ? region.b08Echo.transform.parent : parent;
                Object.DestroyImmediate(region.b08Echo.gameObject);
                region.b08Echo = null;
            }
            var oldByName = region.transform.GetComponentsInChildren<Transform>(true)
                .FirstOrDefault(t => t.name == "B08_PerceptualEcho");
            if (oldByName != null) Object.DestroyImmediate(oldByName.gameObject);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "CTCC_VFX_B08Echo.fbx");
            if (prefab == null)
            {
                Debug.LogWarning("CTCC_AN01: CTCC_VFX_B08Echo.fbx not found; skipping diegetic B08Echo refresh.");
                return;
            }

            var echoHolder = new GameObject("B08_PerceptualEcho");
            echoHolder.transform.SetParent(parent, false);
            // Seat B08Echo_TrayImprint flush on the near right page of DutyLedger (+24mm base + curved arch)!
            echoHolder.transform.position = new Vector3(ledger.center.x + 0.116f, ledger.min.y + 0.024f, ledger.center.z);
            echoHolder.transform.rotation = Quaternion.identity;

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, echoHolder.transform);
            PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localScale = Vector3.one;

            foreach (var col in echoHolder.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(col);

            Renderer trayRend = null, glassRend = null, haloRend = null;
            foreach (var r in echoHolder.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = true;
                if (r.gameObject.name.Contains("TrayImprint")) trayRend = r;
                else if (r.gameObject.name.Contains("GlassImprint")) { glassRend = r; r.enabled = false; }
                else if (r.gameObject.name.Contains("CounterAura")) { haloRend = r; r.enabled = false; }
            }

            var echoShader = Shader.Find("CTCC/PerceptualEcho") ?? Shader.Find("Universal Render Pipeline/Lit");
            if (!AssetDatabase.IsValidFolder($"{Root}/Art/Materials"))
                AssetDatabase.CreateFolder($"{Root}/Art", "Materials");

            Material MakeInkMat(string matName, string texName, Color tint, float wetGloss)
            {
                string path = $"{Root}/Art/Materials/{matName}.mat";
                var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
                Material mat = existing != null ? existing : new Material(echoShader);
                mat.shader = echoShader;
                mat.name = matName;
                if (!string.IsNullOrEmpty(texName))
                {
                    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Art/Textures/{texName}.png");
                    if (tex != null) mat.SetTexture("_BaseMap", tex);
                }
                mat.SetColor("_BaseColor", tint);
                mat.SetFloat("_Alpha", 0.0f);
                mat.SetFloat("_InkBleed", 1.0f);
                mat.SetFloat("_WetGloss", wetGloss);
                mat.SetFloat("_ReduceMotion", 0.0f);
                if (existing == null) AssetDatabase.CreateAsset(mat, path);
                else EditorUtility.SetDirty(mat);
                return mat;
            }

            var trayA = MakeInkMat("CTCC_B08Echo_Tray_A", "EchoB08_Affirmed", new Color(0.95f, 0.96f, 0.98f, 0.96f), 0.34f);
            var trayB = MakeInkMat("CTCC_B08Echo_Tray_B", "EchoB08_Unverified", new Color(0.96f, 0.93f, 0.88f, 0.96f), 0.36f);
            var trayC = MakeInkMat("CTCC_B08Echo_Tray_C", "EchoB08_Refuted", new Color(0.98f, 0.94f, 0.92f, 0.98f), 0.42f);

            if (trayRend != null) trayRend.sharedMaterial = trayC;

            var ctrl = echoHolder.AddComponent<B08EchoController>();
            ctrl.trayRenderer = trayRend;
            ctrl.glassRenderer = glassRend;
            ctrl.haloRenderer = haloRend;
            ctrl.echoFillLight = null;
            ctrl.trayAffirmedMat = trayA;
            ctrl.trayUnverifiedMat = trayB;
            ctrl.trayRefutedMat = trayC;
            echoHolder.SetActive(false);
            region.b08Echo = ctrl;
        }

        private static Material CreateSimplePropMat(string matName, Shader shader, Color color, float smooth)
        {
            string matPath = Root + "/Generated/Materials/" + matName + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.shader = shader;
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smooth);
            mat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateTurnPageMat(string matName, Shader shader, string resourcePng, float smooth)
        {
            string matPath = Root + "/Generated/Materials/" + matName + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            string texPath = Root + "/Art/Resources/CTCC/" + resourcePng;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            string nrmPath = Root + "/Art/Resources/CTCC/AN01_TurnPage_Normal.png";
            if (AssetImporter.GetAtPath(nrmPath) is TextureImporter nrmImp && nrmImp.textureType != TextureImporterType.NormalMap)
            {
                nrmImp.textureType = TextureImporterType.NormalMap;
                nrmImp.SaveAndReimport();
            }
            var nrm = AssetDatabase.LoadAssetAtPath<Texture2D>(nrmPath);
            mat.shader = shader;
            if (tex != null) mat.SetTexture("_BaseMap", tex);
            if (nrm != null)
            {
                mat.SetTexture("_BumpMap", nrm);
                mat.SetFloat("_BumpScale", 0.42f);
                mat.EnableKeyword("_NORMALMAP");
            }
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", smooth);
            mat.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Light LightNamed(ZoneRegion region, string name) => Named(region.transform, name).GetComponent<Light>();

        private static void TuneDecal(ZoneRegion region, string name, float opacity, float distance)
        {
            var projector = Named(region.transform, name).GetComponent<DecalProjector>();
            projector.fadeFactor = opacity;
            projector.drawDistance = distance;
        }
    }
}
