using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace CTCC
{
    /// <summary>
    /// DEC-V45-P2-DIEGETIC-REFACTOR-01 (P2-2B): Diegetic 3D Architectural Blueprint Light-Table for CH05 PZ07.
    /// Stages the illuminated 2004 As-Built Blueprint (Doc_Ch05_AsBuilt2004_E05) beneath a physically gliding
    /// semi-transparent 2005 Tracing Paper Overlay (Doc_Ch05_PostedMap2005) on the unobstructed left 62% viewport,
    /// paired with HospitalUI.ShowInspectSidebar so players can click 3D registration pins directly OR use
    /// keyboard/sidebar controls with 100% Large Print &amp; InputQA parity.
    /// </summary>
    public sealed class DiegeticBlueprintTable3D : MonoBehaviour
    {
        private Camera eye;
        private EnvironmentalAudio audioBus;
        private Transform stageRoot;
        private Transform tracingSheet;
        private Transform eastDoorHighlight;
        private Light deskLamp;
        private Light revealGlow;

        private Renderer baseSheetRenderer;
        private Renderer tracingSheetRenderer;
        private Renderer markerS2Renderer;
        private Renderer markerColRenderer;
        private Renderer eastHighlightRenderer;
        private Collider markerS2Hit;
        private Collider markerColHit;

        private Material baseSheetMat;
        private Material tracingSheetMat;
        private Material markerAmberMat, markerAlignedMat, markerHoverMat, crimsonAlertMat;

        private readonly List<UnityEngine.Object> ownedAssets = new();
        private readonly List<RaycastResult> uiHitsBuf = new(8);

        private bool active;
        private bool reducedMotion;
        private bool sharpnessAcquired;
        private int s2Offset = -1;
        private int colOffset = 1;
        private bool committedAligned;
        private int hoveredMarker; // 0=none, 1=S2, 2=Col
        private Vector3 currentTracingLocalPos;
        private Vector3 targetTracingLocalPos;
        private Action onStepS2;
        private Action onStepCol;

        public bool IsOpen => active;
        public int MarkerS2Offset => s2Offset;
        public int MarkerColumnOffset => colOffset;
        public bool IsVisuallyAligned => committedAligned || (s2Offset == 0 && colOffset == 0);
        public int HoveredMarker => hoveredMarker;
        public Vector3 TracingSheetLocalPosition => tracingSheet != null ? tracingSheet.localPosition : Vector3.zero;
        public bool InputBlocked { get; set; }

        public void Initialize(Camera camera, EnvironmentalAudio audio)
        {
            eye = camera;
            audioBus = audio;
            BuildRig();
            stageRoot.gameObject.SetActive(false);
            if (deskLamp != null) deskLamp.enabled = false;
            if (revealGlow != null) revealGlow.enabled = false;
        }

        public void SetReducedMotion(bool reduced) => reducedMotion = reduced;

        public void Open(
            Texture asBuilt2004Tex,
            Texture posted2005Tex,
            int markerS2,
            int markerCol,
            bool alignedCommitted,
            Volume activeGrade,
            Action onAdjustS2,
            Action onAdjustCol)
        {
            if (stageRoot == null) return;
            onStepS2 = onAdjustS2;
            onStepCol = onAdjustCol;

            if (baseSheetMat != null && asBuilt2004Tex != null)
            {
                baseSheetMat.SetTexture("_BaseMap", asBuilt2004Tex);
                baseSheetMat.SetTexture("_MainTex", asBuilt2004Tex);
                if (baseSheetMat.HasProperty("_EmissionMap")) baseSheetMat.SetTexture("_EmissionMap", asBuilt2004Tex);
            }
            if (tracingSheetMat != null && posted2005Tex != null)
            {
                tracingSheetMat.SetTexture("_BaseMap", posted2005Tex);
                tracingSheetMat.SetTexture("_MainTex", posted2005Tex);
                if (tracingSheetMat.HasProperty("_EmissionMap")) tracingSheetMat.SetTexture("_EmissionMap", posted2005Tex);
            }

            if (!active)
            {
                active = true;
                stageRoot.gameObject.SetActive(true);
                if (deskLamp != null) deskLamp.enabled = true;
                InspectionSharpnessGuard.Acquire(activeGrade, allowBackgroundSoften: !reducedMotion);
                sharpnessAcquired = true;
                SyncAlignment(markerS2, markerCol, alignedCommitted, instant: true);
            }
            else
            {
                SyncAlignment(markerS2, markerCol, alignedCommitted, instant: false);
            }
        }

        public void SyncAlignment(int markerS2, int markerCol, bool alignedCommitted, bool instant = false)
        {
            s2Offset = markerS2;
            colOffset = markerCol;
            committedAligned = alignedCommitted;

            // Physical gliding offsets of the 2005 translucent tracing overlay over the 2004 As-Built base
            float offX = colOffset * 0.038f;
            float offY = -s2Offset * 0.032f;
            targetTracingLocalPos = new Vector3(offX, offY, -0.0155f);
            if (instant || reducedMotion)
            {
                currentTracingLocalPos = targetTracingLocalPos;
                if (tracingSheet != null) tracingSheet.localPosition = currentTracingLocalPos;
            }

            UpdateMarkerVisuals();
        }

        public void Close()
        {
            if (!active) return;
            active = false;
            hoveredMarker = 0;
            if (stageRoot != null) stageRoot.gameObject.SetActive(false);
            if (deskLamp != null) deskLamp.enabled = false;
            if (revealGlow != null) revealGlow.enabled = false;
            if (sharpnessAcquired)
            {
                InspectionSharpnessGuard.Release();
                sharpnessAcquired = false;
            }
        }

        private void OnDestroy()
        {
            Close();
            for (int i = 0; i < ownedAssets.Count; i++)
                if (ownedAssets[i] != null) Destroy(ownedAssets[i]);
            ownedAssets.Clear();
        }

        private void Update()
        {
            if (!active) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

            if (tracingSheet != null)
            {
                currentTracingLocalPos = Vector3.Lerp(currentTracingLocalPos, targetTracingLocalPos,
                    reducedMotion ? 1f : Mathf.Clamp01(dt * 11f));
                tracingSheet.localPosition = currentTracingLocalPos;
            }

            bool showReveal = IsVisuallyAligned;
            if (eastDoorHighlight != null)
            {
                eastDoorHighlight.gameObject.SetActive(showReveal);
                if (showReveal && eastHighlightRenderer != null)
                {
                    float pulse = reducedMotion ? 0.85f : 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 3.8f);
                    crimsonAlertMat.SetColor("_EmissionColor", new Color(1.45f, 0.16f, 0.12f) * pulse);
                }
            }
            if (revealGlow != null)
            {
                revealGlow.enabled = showReveal;
                if (showReveal)
                    revealGlow.intensity = reducedMotion ? 0.32f : 0.24f + 0.14f * Mathf.Sin(Time.unscaledTime * 3.8f);
            }

            if (InputBlocked || eye == null) return;
            TickMouseInteraction();
        }

        private void UpdateMarkerVisuals()
        {
            if (markerS2Renderer != null)
                markerS2Renderer.sharedMaterial = hoveredMarker == 1
                    ? markerHoverMat
                    : (s2Offset == 0 ? markerAlignedMat : markerAmberMat);
            if (markerColRenderer != null)
                markerColRenderer.sharedMaterial = hoveredMarker == 2
                    ? markerHoverMat
                    : (colOffset == 0 ? markerAlignedMat : markerAmberMat);
        }

        private void TickMouseInteraction()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 pos = mouse.position.ReadValue();

            int nextHover = 0;
            if (!IsPointerOverUi(pos))
            {
                Ray ray = eye.ScreenPointToRay(pos);
                float best = 4f;
                if (markerS2Hit != null && markerS2Hit.Raycast(ray, out var h1, best))
                {
                    best = h1.distance;
                    nextHover = 1;
                }
                if (markerColHit != null && markerColHit.Raycast(ray, out var h2, best))
                {
                    nextHover = 2;
                }
            }

            if (nextHover != hoveredMarker)
            {
                hoveredMarker = nextHover;
                UpdateMarkerVisuals();
            }

            if (hoveredMarker != 0 && mouse.leftButton.wasPressedThisFrame)
            {
                audioBus?.From("paperFlip", stageRoot.position, 0.48f);
                if (hoveredMarker == 1) onStepS2?.Invoke();
                else if (hoveredMarker == 2) onStepCol?.Invoke();
            }
        }

        private bool IsPointerOverUi(Vector2 screenPos)
        {
            var es = EventSystem.current;
            if (es == null) return false;
            var ped = new PointerEventData(es) { position = screenPos };
            uiHitsBuf.Clear();
            es.RaycastAll(ped, uiHitsBuf);
            for (int i = 0; i < uiHitsBuf.Count; i++)
                if (uiHitsBuf[i].gameObject != null && uiHitsBuf[i].gameObject.activeInHierarchy)
                    return true;
            return false;
        }

        private void BuildRig()
        {
            stageRoot = new GameObject("CTCC_DiegeticBlueprintTable3D").transform;
            stageRoot.SetParent(eye.transform, false);
            stageRoot.localPosition = new Vector3(-0.118f, -0.012f, 0.56f);
            stageRoot.localRotation = Quaternion.Euler(-12f, 7f, 0f);

            var lampGo = new GameObject("BlueprintDraftingLamp");
            lampGo.transform.SetParent(eye.transform, false);
            lampGo.transform.localPosition = new Vector3(-0.14f, 0.26f, 0.24f);
            deskLamp = lampGo.AddComponent<Light>();
            deskLamp.type = LightType.Point;
            deskLamp.range = 1.9f;
            deskLamp.intensity = 0.82f;
            deskLamp.color = new Color(1.0f, 0.94f, 0.80f);
            deskLamp.shadows = LightShadows.None;

            var glowGo = new GameObject("EastDoorContradictionGlow");
            glowGo.transform.SetParent(stageRoot, false);
            glowGo.transform.localPosition = new Vector3(0.115f, 0.012f, -0.06f);
            revealGlow = glowGo.AddComponent<Light>();
            revealGlow.type = LightType.Point;
            revealGlow.range = 0.45f;
            revealGlow.intensity = 0.28f;
            revealGlow.color = new Color(1.0f, 0.22f, 0.16f);
            revealGlow.shadows = LightShadows.None;

            Material woodBoardMat = MakeLitMat("PZ07_DraftingBoard", new Color(0.19f, 0.14f, 0.10f), 0.08f, 0.32f);
            Material steelRuleMat = MakeLitMat("PZ07_SteelRuler", new Color(0.54f, 0.57f, 0.56f), 0.78f, 0.62f);
            Material brassWeightMat = MakeLitMat("PZ07_BrassWeight", new Color(0.62f, 0.50f, 0.24f), 0.75f, 0.58f);
            markerAmberMat = MakeLitMat("PZ07_MarkerAmber", new Color(0.92f, 0.62f, 0.14f), 0.2f, 0.6f, new Color(0.85f, 0.48f, 0.08f));
            markerAlignedMat = MakeLitMat("PZ07_MarkerGreen", new Color(0.20f, 0.88f, 0.44f), 0.2f, 0.7f, new Color(0.24f, 1.15f, 0.48f));
            markerHoverMat = MakeLitMat("PZ07_MarkerHover", new Color(1.0f, 0.92f, 0.45f), 0.2f, 0.8f, new Color(1.25f, 1.05f, 0.35f));
            crimsonAlertMat = MakeLitMat("PZ07_CrimsonReveal", new Color(0.92f, 0.14f, 0.10f), 0.1f, 0.5f, new Color(1.35f, 0.16f, 0.12f));

            // Drafting table hardwood deck + steel T-square ruler + brass paperweights
            AddCube("DraftingBoard", stageRoot, new Vector3(0f, 0f, 0.014f), new Vector3(0.52f, 0.37f, 0.024f), woodBoardMat);
            AddCube("SteelRulerBottom", stageRoot, new Vector3(0f, -0.166f, -0.004f), new Vector3(0.49f, 0.018f, 0.008f), steelRuleMat);
            AddCube("PaperWeightTL", stageRoot, new Vector3(-0.228f, 0.146f, -0.010f), new Vector3(0.028f, 0.028f, 0.012f), brassWeightMat);
            AddCube("PaperWeightBL", stageRoot, new Vector3(-0.228f, -0.132f, -0.010f), new Vector3(0.028f, 0.028f, 0.012f), brassWeightMat);

            // Base Layer: 2004 As-Built Architectural Blueprint (Doc_Ch05_AsBuilt2004_E05) on lit drafting glass
            var sheetShader = Shader.Find("Universal Render Pipeline/Lit")
                              ?? Shader.Find("Universal Render Pipeline/Unlit")
                              ?? Shader.Find("Sprites/Default");
            baseSheetMat = new Material(sheetShader) { name = "PZ07_AsBuilt2004Mat" };
            baseSheetMat.SetColor("_BaseColor", new Color(0.95f, 0.94f, 0.90f, 1f));
            baseSheetMat.SetColor("_Color", new Color(0.95f, 0.94f, 0.90f, 1f));
            if (baseSheetMat.HasProperty("_Smoothness")) baseSheetMat.SetFloat("_Smoothness", 0.14f);
            if (baseSheetMat.HasProperty("_EmissionColor"))
            {
                baseSheetMat.EnableKeyword("_EMISSION");
                baseSheetMat.SetColor("_EmissionColor", new Color(0.55f, 0.54f, 0.48f, 1f));
            }
            ownedAssets.Add(baseSheetMat);

            var baseQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            baseQuad.name = "AsBuilt2004BaseSheet";
            Destroy(baseQuad.GetComponent<Collider>());
            baseQuad.transform.SetParent(stageRoot, false);
            baseQuad.transform.localPosition = new Vector3(0f, 0.004f, -0.002f);
            baseQuad.transform.localScale = new Vector3(0.42f, 0.295f, 1f);
            baseSheetRenderer = baseQuad.GetComponent<Renderer>();
            baseSheetRenderer.sharedMaterial = baseSheetMat;
            baseSheetRenderer.shadowCastingMode = ShadowCastingMode.Off;

            // Translucent Vellum Overlay: 2005 Posted Evacuation Map (Doc_Ch05_PostedMap2005)
            tracingSheetMat = new Material(sheetShader) { name = "PZ07_Posted2005TracingMat" };
            tracingSheetMat.SetColor("_BaseColor", new Color(0.98f, 0.96f, 0.88f, 0.56f));
            tracingSheetMat.SetColor("_Color", new Color(0.98f, 0.96f, 0.88f, 0.56f));
            if (tracingSheetMat.HasProperty("_Smoothness")) tracingSheetMat.SetFloat("_Smoothness", 0.22f);
            if (tracingSheetMat.HasProperty("_EmissionColor"))
            {
                tracingSheetMat.EnableKeyword("_EMISSION");
                tracingSheetMat.SetColor("_EmissionColor", new Color(0.42f, 0.40f, 0.34f, 1f));
            }
            tracingSheetMat.SetFloat("_Surface", 1f);
            tracingSheetMat.SetFloat("_Blend", 0f);
            tracingSheetMat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            tracingSheetMat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            tracingSheetMat.SetInt("_ZWrite", 0);
            tracingSheetMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            tracingSheetMat.renderQueue = (int)RenderQueue.Transparent;
            ownedAssets.Add(tracingSheetMat);

            var traceQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            traceQuad.name = "Posted2005TracingSheet";
            Destroy(traceQuad.GetComponent<Collider>());
            tracingSheet = traceQuad.transform;
            tracingSheet.SetParent(stageRoot, false);
            tracingSheet.localPosition = new Vector3(0.038f, 0.032f, -0.0155f);
            tracingSheet.localScale = new Vector3(0.415f, 0.292f, 1f);
            tracingSheetRenderer = traceQuad.GetComponent<Renderer>();
            tracingSheetRenderer.sharedMaterial = tracingSheetMat;
            tracingSheetRenderer.shadowCastingMode = ShadowCastingMode.Off;

            // Two clickable 3D Registration Pin / Crosshair Controls mounted at S2 Stair Axis (left) & East Column Axis (right)
            BuildMarkerPin("Marker1_S2Axis", new Vector3(-0.155f, 0.052f, -0.022f), out markerS2Renderer, out markerS2Hit);
            BuildMarkerPin("Marker2_EastColumn", new Vector3(0.148f, -0.068f, -0.022f), out markerColRenderer, out markerColHit);

            // Bricked-in East Exit Door Contradiction Frame (lights up crimson through tracing paper upon alignment!)
            eastDoorHighlight = new GameObject("EastDoorContradictionFrame").transform;
            eastDoorHighlight.SetParent(stageRoot, false);
            eastDoorHighlight.localPosition = new Vector3(0.118f, 0.026f, -0.022f);
            AddCube("HlTop", eastDoorHighlight, new Vector3(0f, 0.034f, 0f), new Vector3(0.072f, 0.005f, 0.004f), crimsonAlertMat);
            AddCube("HlBot", eastDoorHighlight, new Vector3(0f, -0.034f, 0f), new Vector3(0.072f, 0.005f, 0.004f), crimsonAlertMat);
            AddCube("HlLeft", eastDoorHighlight, new Vector3(-0.034f, 0f, 0f), new Vector3(0.005f, 0.072f, 0.004f), crimsonAlertMat);
            var rightBar = AddCube("HlRight", eastDoorHighlight, new Vector3(0.034f, 0f, 0f), new Vector3(0.005f, 0.072f, 0.004f), crimsonAlertMat);
            eastHighlightRenderer = rightBar.GetComponent<Renderer>();
            eastDoorHighlight.gameObject.SetActive(false);
        }

        private void BuildMarkerPin(string name, Vector3 localPos, out Renderer pinRenderer, out Collider hitCollider)
        {
            var root = new GameObject(name).transform;
            root.SetParent(stageRoot, false);
            root.localPosition = localPos;

            var pin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pin.name = name + "_Pin";
            Destroy(pin.GetComponent<Collider>());
            pin.transform.SetParent(root, false);
            pin.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            pin.transform.localScale = new Vector3(0.026f, 0.008f, 0.026f);
            pinRenderer = pin.GetComponent<Renderer>();
            pinRenderer.sharedMaterial = markerAmberMat;
            pinRenderer.shadowCastingMode = ShadowCastingMode.Off;

            // Crosshair ticks around the pin
            AddCube("CrossH", root, new Vector3(0f, 0f, -0.004f), new Vector3(0.048f, 0.003f, 0.003f), markerAmberMat);
            AddCube("CrossV", root, new Vector3(0f, 0f, -0.004f), new Vector3(0.003f, 0.048f, 0.003f), markerAmberMat);

            var hitGo = new GameObject(name + "_Hit");
            hitGo.transform.SetParent(root, false);
            var col = hitGo.AddComponent<BoxCollider>();
            col.size = new Vector3(0.085f, 0.085f, 0.045f);
            hitCollider = col;
        }

        private GameObject AddCube(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        private Material MakeLitMat(string name, Color baseColor, float metallic, float smoothness, Color? emission = null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit")
                         ?? Shader.Find("Standard")
                         ?? Shader.Find("Sprites/Default");
            var m = new Material(shader) { name = name };
            m.SetColor("_BaseColor", baseColor);
            m.SetFloat("_Metallic", metallic);
            m.SetFloat("_Smoothness", smoothness);
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
            }
            ownedAssets.Add(m);
            return m;
        }
    }
}
