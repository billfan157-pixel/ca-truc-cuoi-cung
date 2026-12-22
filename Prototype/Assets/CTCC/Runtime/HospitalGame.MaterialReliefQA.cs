#if !CTCC_SHIPPING_BUILD
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CTCC
{
    public sealed partial class HospitalGame
    {
        // WORLD-PBR-Q03. Exercise the actual streaming settings, layer bindings,
        // compiled player variants and FirstPerson torch, without forcing a mip.
        private IEnumerator VerifyMaterialRelief()
        {
            Require(SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null, "Material QA needs graphics");
            Apply(casework.Begin(scene.Pad("AP00").position, new VisitSettings
                { volume = 0, reduceMotion = true, captions = false }), "PBR start");
            var eye = player.Eye;
            var target = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            target.Create();
            bool enabled = eye.enabled;
            bool wasSuppressed = player.TorchSuppressed;
            bool torch = player.IsTorchOn;
            var normals = new Dictionary<string,Texture2D>();
            verification.Add($"PBR {SystemInfo.graphicsDeviceType} {SystemInfo.graphicsDeviceName} {QualitySettings.names[QualitySettings.GetQualityLevel()]} streaming={QualitySettings.streamingMipmapsActive} budget={QualitySettings.streamingMipmapsMemoryBudget} MiB");
            try
            {
                ui.Close();
                player.CanPlay = false;
                // Keep the eye registered with the streaming system while warming
                // each view. SingleCameraRequest is used only for the readback.
                eye.enabled = true;
                player.TorchSuppressed = false;
                yield return scene.LoadZoneAsync(RegionStreamer.Service);
                yield return scene.LoadZoneAsync(RegionStreamer.Upper);
                yield return scene.LoadZoneAsync(RegionStreamer.CampusWings);
                foreach (var (key, size, format) in new[] {
                    ("_AnSinhContacts", 4096, TextureFormat.BC5),
                    ("_AnSinhFinish", 1024, TextureFormat.BC7) })
                {
                    var map = Shader.GetGlobalTexture(key) as Texture2D;
                    Require(Shader.GetGlobalFloat("_AnSinhFinishEnabled") > .5f && map &&
                        map.width == size && map.height == (size == 4096 ? 2048 : size) &&
                        map.format == format && map.mipmapCount > 1 && !map.isDataSRGB,
                        "Invalid linear finish map " + key);
                    verification.Add($"FINISH {key} {map.width}x{map.height} {map.format} mips={map.mipmapCount}");
                }
                foreach (var m in Resources.FindObjectsOfTypeAll<Material>())
                {
                    if (!m || !m.HasProperty("_ReliefTex") || !m.HasProperty("_BumpMap")) continue;
                    var n = m.GetTexture("_BumpMap") as Texture2D;
                    if (!n || n.width < 4096) continue;
                    Require(m.shader.isSupported && m.GetTexture("_ReliefTex") && m.GetTexture("_MetallicGlossMap") &&
                        n.streamingMipmaps && n.format == TextureFormat.BC5 && n.mipmapCount == 13, "Invalid relief " + m.name);
                    if (n.name == "WardLinen_Normal")
                        Require(m.GetTexture("_BaseMap").width == 4096 && m.GetTexture("_MetallicGlossMap").width == 4096,
                            "Linen channels were downsampled");
                    normals[n.name] = n;
                }
                foreach (string key in new[] {"LOC03_WardBed", "LOC03_WardBedLived", "CAMPUS2_RealArchKit",
                                               "CAMPUS2_RealMainInfra", "CAMPUS2_RealVN2005Ward", "WardLinen",
                                               "LOC03_WardBedCaregiver", "LOC03_Ward102Bed"})
                {
                    Require(normals.TryGetValue(key + "_Normal", out var n), "Missing runtime normal " + key);
                    verification.Add($"PBR {key} {n.width}x{n.height} {n.format} mips={n.mipmapCount}");
                }
                var projectors = new Dictionary<string,int>();
                foreach (var d in FindObjectsByType<DecalProjector>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    var m = d.material;
                    if (!m || m.shader.name != "CTCC/Layered Wear") continue;
                    Require(m.shader.isSupported && m.GetTexture("Base_Map") && m.GetTexture("Normal_Map") && m.GetTexture("_Finish"),
                        "Missing DBuffer channels " + d.name);
                    string name = m.GetTexture("Base_Map").name;
                    projectors.TryGetValue(name, out int count);
                    projectors[name] = count + 1;
                }
                foreach (var pair in projectors) verification.Add($"PBR decal {pair.Key} projectors={pair.Value}");
                Require(projectors.Count == 19, "Missing damage families: " + projectors.Count);
                foreach (bool b in new[] { false, true })
                {
                    scene.Present(b, 0, true, true, false, false, roomDoorOpenness: 1f);
                    string suffix = b ? "-B" : "-R";
                    foreach (var (id, pos, look) in new[] {
                        ("bed", new Vector3(9.62f,.02f,5.18f),new Vector3(10.18f,.68f,6.43f)),
                        ("side", new Vector3(8.67f,.02f,6.18f),new Vector3(7.92f,.88f,7.56f)),
                        ("hall",new Vector3(4.05f,.02f,5.85f),new Vector3(5.49f,1.54f,6.58f)),
                        ("wheels",new Vector3(4.51f,.02f,5.94f),new Vector3(4.09f,.01f,7.66f)),
                        ("desk",new Vector3(3.19f,.02f,-3.65f),new Vector3(1.87f,.91f,-3.32f)),
                        ("morgue",new Vector3(1.1f,-3.38f,39.38f),new Vector3(2.15f,-2.27f,37.49f))
                    })
                    {
                        player.Teleport(pos, Quaternion.identity);
                        player.ApplyHandoffLook(look, 58f);
                        foreach (bool lit in new[] { false, true })
                        {
                            player.SetTorchEnabled(lit);
                            for (int frame = 0; frame < (lit ? 8 : 16); ++frame) yield return null;
                            Require(lit == (player.TorchIntensity > 0f), "Torch output " + id + suffix);
                            SaveFrame(eye, target, id + suffix + (lit ? "-torch" : "-ambient"));
                        }
                        verification.Add($"PBR {id}{suffix} eye={eye.transform.position} light={player.TorchIntensity:F2} " +
                            $"bedMip={normals["LOC03_WardBedLived_Normal"].loadedMipmapLevel} linenMip={normals["WardLinen_Normal"].loadedMipmapLevel} " +
                            $"careMip={normals["LOC03_WardBedCaregiver_Normal"].loadedMipmapLevel} standardMip={normals["LOC03_WardBed_Normal"].loadedMipmapLevel} " +
                            $"archMip={normals["CAMPUS2_RealArchKit_Normal"].loadedMipmapLevel} infraMip={normals["CAMPUS2_RealMainInfra_Normal"].loadedMipmapLevel} " +
                            $"budgetMiB={QualitySettings.streamingMipmapsMemoryBudget:F0} fixedMiB={Texture.nonStreamingTextureMemory >> 20} currentMiB={Texture.currentTextureMemory >> 20}");
                    }
                }
                scene.Present(false, 0, false, false, false, false);
            }
            finally
            {
                player.TorchSuppressed = wasSuppressed;
                player.SetTorchEnabled(torch);
                eye.enabled = enabled;
                target.Release();
                Destroy(target);
            }
        }

        // DEC-WORLD-14: Capture all Main Block K-A 1F clinical rooms + HALL + exterior parallax glass in R & B at 1920x1080 High
        private IEnumerator VerifyMainBlockAAA()
        {
            Require(SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null, "MainBlock AAA QA needs graphics");
            Apply(casework.Begin(scene.Pad("AP00").position, new VisitSettings
                { volume = 0, reduceMotion = true, captions = false }), "AAA Arch start");
            var eye = player.Eye;
            var target = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            target.Create();
            bool enabled = eye.enabled;
            bool wasSuppressed = player.TorchSuppressed;
            bool torch = player.IsTorchOn;
            try
            {
                ui.Close();
                player.CanPlay = false;
                eye.enabled = true;
                player.TorchSuppressed = false;
                yield return scene.LoadZoneAsync(RegionStreamer.Service);
                yield return scene.LoadZoneAsync(RegionStreamer.Upper);
                yield return scene.LoadZoneAsync(RegionStreamer.CampusWings);

                var shots = new (string id, Vector3 pos, Vector3 look, float fov, bool torchR)[]
                {
                    ("ka102w-inj",   new Vector3(-11.45f, 0.02f, -0.45f), new Vector3(-13.80f, 1.35f, -5.20f), 64f, true),
                    ("ka101w-lift",  new Vector3(-13.95f, 0.02f,  1.25f), new Vector3(-11.65f, 1.45f,  6.80f), 64f, true),
                    ("ka103w-sluice",new Vector3(-7.15f,  0.02f,  5.65f), new Vector3(-3.40f,  1.25f,  8.35f), 66f, true),
                    ("kakd-link",    new Vector3( 9.95f,  0.11f, 16.35f), new Vector3(15.80f,  1.50f, 19.85f), 64f, true),
                    ("ka107n-duty",  new Vector3(-6.90f,  0.02f, 22.85f), new Vector3(-1.60f,  1.40f, 26.20f), 64f, true),
                    ("ka108e1-ster", new Vector3( 9.35f,  0.02f, 29.85f), new Vector3(15.60f,  1.35f, 24.40f), 66f, true),
                    ("ka108-hall",   new Vector3( 4.10f,  0.02f, 34.20f), new Vector3( 5.80f,  1.50f, 45.80f), 64f, true),
                    ("hall-long",    new Vector3( 3.95f,  0.02f,  2.40f), new Vector3( 4.25f,  1.55f, 11.80f), 62f, true),
                    ("hall-closeup", new Vector3( 4.05f,  0.02f,  5.85f), new Vector3( 5.49f,  1.54f,  6.58f), 58f, false),
                    ("ext-window",   new Vector3( 0.80f,  0.02f, -12.60f), new Vector3(-1.40f, 2.30f, -8.10f), 54f, false),
                };

                foreach (bool b in new[] { false, true })
                {
                    scene.Present(b, 0, true, true, false, false, roomDoorOpenness: 1f);
                    string suffix = b ? "-B" : "-R";
                    foreach (var s in shots)
                    {
                        player.Teleport(s.pos, Quaternion.identity);
                        player.ApplyHandoffLook(s.look, s.fov);
                        player.SetTorchEnabled(!b && s.torchR);
                        for (int frame = 0; frame < 14; ++frame) yield return null;
                        SaveFrame(eye, target, s.id + suffix);
                        verification.Add($"AAA {s.id}{suffix} eye={eye.transform.position}");
                    }
                }
                scene.Present(false, 0, false, false, false, false);
            }
            finally
            {
                player.TorchSuppressed = wasSuppressed;
                player.SetTorchEnabled(torch);
                eye.enabled = enabled;
                target.Release();
                Destroy(target);
            }
        }
    }
}
#endif
