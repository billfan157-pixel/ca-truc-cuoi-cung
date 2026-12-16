using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace CTCC
{
    public sealed partial class DiegeticAn02Surface
    {
        // Local XY is the work plane. Negative Z is height above the sheet, in metres.
        internal static readonly Quaternion CounterRotation = Quaternion.LookRotation(Vector3.down, Vector3.left);
        private static readonly float[] TrayEdges = { 0, .26f, .52f, .68f, .84f, 1f };
        private static readonly string[] ToolIds = { "TOOL_PEN", "TOOL_RED_PENCIL", "TOOL_GRAPHITE",
            "TOOL_STAMP_A", "TOOL_STAMP_B", "TOOL_STAMP_C" };
        private static readonly string[] ToolActions = { "Lấy bút bi xanh để ký", "Cầm bút chì đỏ", "Lấy bút chì ghi giờ",
            "Lấy dấu Đã bàn giao", "Lấy dấu Chờ kiểm tra", "Lấy dấu Sai lệch" };
        private readonly BoxCollider[] objectHits = new BoxCollider[6];
        private readonly BoxCollider[] stampFeet = new BoxCollider[3];
        internal bool LooseTools => deskMode && !trayQuadRenderer.gameObject.activeSelf;
        internal bool CanSignHere => signingHand != null && signingHand.ReadyToWrite;
        private readonly List<Object> counterResources = new();
        private Transform padFelt, counterKit;
        private BoxCollider inkHit;
        private bool deskMode, deskPresented;
        private bool freshlyPrinted;
        internal bool VisibleImprint => f101CommittedSeal != null && f101CommittedSeal.activeInHierarchy;
        internal bool PadInked => signingHand != null && signingHand.Inked;
        internal float ReadingAmount => Mathf.SmoothStep(0, 1, readingBlend);
        internal Transform CounterPlane => worldRoot;
        internal bool DeskPresented => deskPresented;
        internal bool CounterBusy => deskMode && signingHand.InTransit;

        internal void PresentCounter(SceneTarget anchor, Texture scan, in An02SurfaceState state)
        {
            if (active || anchor == null) return;
            deskMode = deskPresented = true;
            baseAnchorPos = anchor.Contact;
            baseAnchorRot = CounterRotation;
            worldRoot.SetPositionAndRotation(baseAnchorPos, baseAnchorRot);
            worldRoot.gameObject.SetActive(true);
            trayQuadRenderer.gameObject.SetActive(false);
            counterKit.gameObject.SetActive(true);
            f101BaseImage.texture = scan;
            signingHand.SetDeskMode(true, false);
            Redraw(state);
        }

        internal void HideCounter()
        {
            if (active || !deskPresented) return;
            deskMode = deskPresented = false;
            worldRoot.gameObject.SetActive(false);
        }

        internal void DrawImprint(FormStatus decision)
        {
            freshlyPrinted = true;
            f101StampTargetFrame.SetActive(false);
            f101CommittedSeal.SetActive(true);
            f101CommittedSealText.text = SealFace(decision) + "\nN. H. MINH";
            Color ink = new(.66f, .073f, .054f, .92f);
            f101CommittedSealText.color = ink;
            f101CommittedSealOutline.color = ink;
            RenderOffscreenNow();
        }

        // Use the same rays for the brass tin, pencil, paper and label checks in Player QA.
        internal bool CanPointAt(string zone)
        {
            foreach (var z in activeZones)
                if (z.Id == zone)
                {
                    var screen = eye.WorldToScreenPoint(ZoneWorldPoint(z));
                    return screen.z > 0 && screen.x > 0 && screen.x < eye.pixelWidth && screen.y > 0 &&
                        screen.y < eye.pixelHeight && RaycastZone(screen, out _, out _, out _) == zone;
                }
            return false;
        }

        private void BuildRubberEdge(RectTransform parent)
        {
            // Uneven contact on the paper fibres. Keep the lettering fully legible.
            var mask = new Texture2D(192, 96, TextureFormat.RGBA32, true) { name = "Viền cao su" };
            var rng = new System.Random(2005);
            var pixels = new Color32[192 * 96];
            for (int y = 0; y < 96; ++y)
                for (int x = 0; x < 192; ++x)
                {
                    int edge = Mathf.Min(Mathf.Min(x,191-x),Mathf.Min(y,95-y));
                    float contact = edge < 4 ? .99f : edge == 7 ? .68f : .035f;
                    float ink = (float)rng.NextDouble() < .055f ? .09f : .76f + (float)rng.NextDouble() * .24f;
                    pixels[y*192+x] = new Color32(255,255,255,(byte)(255*ink*contact));
                }
            mask.SetPixels32(pixels);
            mask.Apply(true,true);
            counterResources.Add(mask);
            f101CommittedSealOutline = RectOf(parent, "RubberEdge", Vector2.zero, Vector2.one).gameObject.AddComponent<RawImage>();
            f101CommittedSealOutline.raycastTarget = false;
            f101CommittedSealOutline.texture = mask;
        }

        private void AddCounterObjects(in An02SurfaceState state)
        {
            for (int i=0; i<objectHits.Length; i++)
            {
                if (!objectHits[i] || signingHand.HeldTool == (SigningTool)i) continue;
                AddZone(ToolIds[i], ToolActions[i], new Rect(0,0,1,1), 4+i, false);
            }
            if (state.SignComplete && state.DraftDecision != FormStatus.Pending && signingHand.ReadyToDip)
                AddZone("INK_PAD", "Chấm mặt dấu vào mực đỏ", new Rect(0,0,1,1), 3, false);
        }

        private bool CounterHit(Ray ray, int surface, out RaycastHit hit)
        {
            if (surface==3) return inkHit.Raycast(ray, out hit, 3f);
            int tool = surface-4;
            return objectHits[tool].Raycast(ray, out hit, 3f) ||
                (tool>=3 && stampFeet[tool-3].Raycast(ray, out hit, 3f));
        }

        private void BuildCounterKit(GameObject pen, GameObject stamp)
        {
            counterKit = new GameObject("F101 · Dụng cụ trên mặt quầy").transform;
            counterKit.SetParent(worldRoot, false);
            var shader = boardBackMat.shader;
            Material Surface(string name, Color color, float metal, float gloss, float grain)
            {
                var mat = MakeSolidMat(shader, name, color, metal, gloss, shader.name == "CTCC/CloseUpHeroPBR", 4, grain, 128f);
                counterResources.Add(mat);
                return mat;
            }
            var tin = Surface("Sơn men đen", new Color32(41, 49, 45, 255), .38f, .42f, .18f);
            var brass = Surface("Đồng xỉn", new Color32(155, 111, 61, 255), .76f, .47f, .24f);
            var felt = Surface("Nỉ mực son", new Color32(183, 15, 19, 255), 0, .21f, .86f);
            var stain = Surface("Mực khô", new Color32(99, 21, 15, 255), 0, .25f, .63f);
            var block = new System.Random(101);
            var fibres = new Texture2D(192, 128, TextureFormat.RGBA32, true) { name = "Dấu nỉ" };
            var pixels = new Color32[192 * 128];
            for (int i = 0; i < pixels.Length; i++)
            {
                float u = i % 192 / 192f, v = i / 192 / 128f;
                float worn = Mathf.Max(Mathf.Abs(u - .53f) / .29f, Mathf.Abs(v - .46f) / .20f);
                float mix = Mathf.PerlinNoise(u * 9, v * 6) * .38f + (float)block.NextDouble() * .32f;
                byte tone = (byte)(Mathf.Clamp01(.34f + mix + (worn < 1 ? .14f : 0)) * 255);
                pixels[i] = new Color32(tone, tone, tone, 255);
            }
            fibres.SetPixels32(pixels);
            fibres.Apply(true, true);
            counterResources.Add(fibres);
            felt.SetTexture("_BaseMap", fibres);
            var center = new Vector3(.250f, -.060f, 0);
            var tinYaw = Quaternion.AngleAxis(-8f, Vector3.forward);
            void Piece(string label, float x, float y, float z, float w, float d, float h, Material m)
            {
                AddDecorCube(counterKit, label, center + tinYaw*new Vector3(x,y,z), new Vector3(w,d,h), m);
                counterKit.GetChild(counterKit.childCount - 1).localRotation = tinYaw;
            }
            Piece("Hộp mực", 0, 0, .001f, .096f, .071f, .014f, tin);
            Piece("Viền đồng", 0, 0, -.006f, .094f, .069f, .002f, brass);
            Piece("Mép loang mực", 0, 0, -.0072f, .089f, .064f, .002f, stain);
            Piece("Nỉ lún", 0, 0, -.009f, .085f, .060f, .004f, felt);
            padFelt = counterKit.GetChild(counterKit.childCount - 1);
            Piece("Nắp mở", 0, .073f, .005f, .096f, .071f, .006f, tin);
            Piece("Lòng nắp", 0, .073f, .0019f, .088f, .063f, .0006f, brass);
            Piece("Lót thấm", 0, .073f, .0014f, .084f, .059f, .0006f, stain);
            for (int i = -1; i <= 1; i += 2)
            {
                Piece("Bản lề", .03f * i, .036f, 0, .019f, .006f, .008f, brass);
                Piece("Gờ nắp", .046f * i, .073f, .0005f, .004f, .071f, .005f, tin);
                Piece("Gờ nắp", 0, .073f + i * .034f, .0005f, .092f, .003f, .005f, tin);
            }
            Piece("Cài khóa", 0, -.036f, 0, .014f, .004f, .007f, brass);
            // Shape the pick volumes around the actual mesh. No tray plane, shared strips or screen buttons.
            BoxCollider Pick(Transform parent, Vector3 pos, Vector3 size)
            {
                var box = parent.gameObject.AddComponent<BoxCollider>();
                parent.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
                box.center = pos;
                box.size = size;
                box.isTrigger = true;
                return box;
            }
            var tinTouch = new GameObject("Nỉ đỏ").transform;
            tinTouch.SetParent(counterKit,false);
            tinTouch.SetLocalPositionAndRotation(center + Vector3.back * .002f,tinYaw);
            inkHit = Pick(tinTouch,Vector3.zero,new Vector3(.095f,.069f,.020f));
            var tools = new Transform[6];
            var rawWood = Surface("Gỗ gọt", new Color32(211, 165, 103, 255), 0, .22f, .40f);
            var charcoal = Surface("Than chì", new Color32(49, 43, 39, 255), .12f, .36f, .44f);
            var crimson = Surface("Chì đỏ", new Color32(173, 33, 24, 255), 0, .39f, .24f);
            var yellow = Surface("Sơn vàng", new Color32(214, 151, 50, 255), 0, .40f, .18f);
            var indigo = Surface("Men chàm", new Color32(64,121,143,255), .15f,.36f,.28f);
            void Ring(Transform tool, float y, float diameter, float height, Material finish)
            {
                var inlay = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                inlay.name = "Khảm cán dấu";
                inlay.transform.SetParent(tool,false);
                inlay.transform.localPosition = Vector3.up*y;
                inlay.transform.localScale = new Vector3(diameter,height*.5f,diameter);
                inlay.GetComponent<Renderer>().sharedMaterial = finish;
                var col = inlay.GetComponent<Collider>();
                col.enabled = false;
                Destroy(col);
            }
            for (int i = 0; i < tools.Length; i++)
            {
                var type = (SigningTool)i;
                bool seal = MinhSigningHandController.IsStampTool(type);
                if (pen == null || stamp == null) break;
                var tool = new GameObject(type.ToString()).transform;
                tools[i] = tool;
                tool.SetParent(counterKit, false);
                if (i == 1 || i == 2)
                    MakePencil(tool, i == 1 ? crimson : yellow, rawWood, i == 1 ? crimson : charcoal);
                else
                {
                    var model = Instantiate(seal ? stamp : pen, tool, false);
                    model.SetActive(true);
                    model.transform.localPosition = Vector3.zero;
                    model.transform.localRotation = Quaternion.identity;
                    foreach (var col in model.GetComponentsInChildren<Collider>(true)) Destroy(col);
                    if (!seal && signingHand.BarrelReversed)
                        model.transform.localRotation = Quaternion.Euler(0, 180, 0);
                    foreach (var rend in model.GetComponentsInChildren<Renderer>(true))
                    {
                        rend.shadowCastingMode = ShadowCastingMode.On;
                        var mpb = new MaterialPropertyBlock();
                        mpb.SetColor("_BaseColor", seal ? (i == 3 ? new Color(.56f,.30f,.139f) : i == 4 ? new Color(.46f,.205f,.095f) : new Color(.61f,.24f,.125f)) : new Color(.078f,.28f,.77f));
                        rend.SetPropertyBlock(mpb, 0);
                    }
                }
                // The signed side of the sheet faces Minh. Pens lie flat on the stone
                // (8 mm below the paper) at their actual barrel radius. Leave a reach
                // corridor for the writing hand, and keep the stamp bases clear of the lid.
                if (seal)
                {
                    var p = i switch
                    {
                        3 => new Vector3(.239f, .171f, .008f),
                        4 => new Vector3(.248f, .079f, .008f),
                        _ => new Vector3(.294f, .130f, .008f)
                    };
                    float yaw = i == 3 ? 13 : i == 4 ? -8 : -23;
                    tool.SetLocalPositionAndRotation(p, Quaternion.AngleAxis(yaw, Vector3.forward)*Quaternion.Euler(-90,0,0));
                    // A pin in the end grain and a narrow band distinguish the three real seals.
                    var enamel = i == 3 ? yellow : i == 4 ? indigo : crimson;
                    Ring(tool,.0881f,.0098f,.0012f,brass);
                    Ring(tool,.0888f,.0079f,.0007f,enamel);
                    Ring(tool,.027f,.0164f,.0037f,enamel);
                    objectHits[i] = Pick(tool, new Vector3(0,.056f,0),new Vector3(.036f,.067f,.036f));
                    stampFeet[i-3] = Pick(tool, new Vector3(0,.010f,0), new Vector3(.050f,.021f,.028f));
                }
                else
                {
                    Vector3 nib = i switch
                    {
                        0 => new Vector3(.018f,-.124f,.003f),
                        1 => new Vector3(.047f,-.165f,.0038f),
                        _ => new Vector3(.088f,-.190f,.0038f)
                    };
                    Vector3 axis = i==0 ? new Vector3(.104f,1,0) :
                                   i==1 ? new Vector3(1,.30f,0) : new Vector3(1,-.17f,0);
                    tool.SetLocalPositionAndRotation(nib, Quaternion.LookRotation(axis,Vector3.back));
                    objectHits[i] = Pick(tool,new Vector3(0,0,.070f),new Vector3(.018f,.017f,.142f));
                }
            }
            signingHand.BindCounterTools(tools, padFelt, center + Vector3.back * .011f, audioBus);
            counterKit.gameObject.SetActive(false);
        }

        private void MakePencil(Transform parent, Material paint, Material wood, Material lead)
        {
            // Hexagonal lacquered barrel, exposed cedar taper and separate colour core. Pivot at the tip.
            var mesh = new Mesh { name = "Bút chì lục giác" };
            counterResources.Add(mesh);
            var vertices = new List<Vector3>();
            var triangles = new[] { new List<int>(), new List<int>(), new List<int>() };
            float[] z = { 0, .0035f, .018f, .141f, .142f, .142f };
            float[] rad = { .00022f, .0012f, .0044f, .0044f, .0038f, 0 };
            for (int k = 0; k < 5; k++)
            for (int i = 0; i < 6; i++)
            {
                Vector3 Point(int j, int n) => new(Mathf.Cos(n * Mathf.PI / 3) * rad[j],
                    Mathf.Sin(n * Mathf.PI / 3) * rad[j], z[j]);
                int v = vertices.Count;
                vertices.Add(Point(k,i)); vertices.Add(Point(k,i+1));
                vertices.Add(Point(k+1,i+1)); vertices.Add(Point(k+1,i));
                triangles[k == 0 ? 2 : k == 1 ? 1 : 0].AddRange(new[] {v,v+1,v+2,v,v+2,v+3});
            }
            mesh.SetVertices(vertices);
            mesh.subMeshCount = 3;
            for (int i = 0; i < 3; i++) mesh.SetTriangles(triangles[i], i);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            parent.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            parent.gameObject.AddComponent<MeshRenderer>().sharedMaterials = new[] { paint, wood, lead };
        }
    }
}
