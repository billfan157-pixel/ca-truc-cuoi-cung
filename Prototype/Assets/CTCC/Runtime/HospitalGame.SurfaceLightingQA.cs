#if !CTCC_SHIPPING_BUILD
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace CTCC
{
    public sealed partial class HospitalGame
    {
        // Focused render regression. Deliberate fixture warps, no player save.
        private IEnumerator VerifySurfaceLighting()
        {
            Apply(casework.Begin(scene.Pad("AP00").position, new VisitSettings
                { volume = 0, reduceMotion = true, captions = false }), "GI begin");
            var camera = player.Eye;
            bool graphics = SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null;
            bool high = QualitySettings.names[QualitySettings.GetQualityLevel()] == "High";
            var target = graphics ? new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) : null;
            bool wasEnabled = camera.enabled;
            if (target) target.Create();
            verification.Add($"SURFACE-GI {SystemInfo.graphicsDeviceType} {SystemInfo.graphicsDeviceName} {QualitySettings.names[QualitySettings.GetQualityLevel()]}");
            void Check(string step, bool b = false, bool memory = false)
            {
                int receivers = 0, rooms = 0, zones = 0;
                var maps = LightmapSettings.lightmaps;
                foreach (var zone in FindObjectsByType<ZoneRegion>(FindObjectsSortMode.None))
                {
                    ++zones;
                    Require(zone.bakedSurfaces.Length > 0 && zone.roomCaptures.Length > 0, "No GI " + zone.zoneId);
                    foreach (var entry in zone.bakedSurfaces)
                    {
                        var r = entry.renderer;
                        Require(r && entry.realAtlas && entry.reportAtlas && entry.realAtlas != entry.reportAtlas, "GI pair " + zone.zoneId);
                        int i = r.lightmapIndex;
                        if (memory) Require(i < 0 || i >= 65534, "M used a room lightmap " + r.name);
                        else
                        {
                            Require(i >= 0 && i < maps.Length && maps[i].lightmapColor == (b ? entry.reportAtlas : entry.realAtlas),
                                $"GI {step} {zone.zoneId} {r.name} index {i}/{maps.Length}");
                            Require(!r.isPartOfStaticBatch && r.lightmapScaleOffset == (b ? entry.reportST : entry.realST),
                                "UV transform " + r.name);
                        }
                        ++receivers;
                    }
                    foreach (var room in zone.roomCaptures)
                    {
                        Require(room.probe && room.real && room.report && room.real != room.report && room.probe.boxProjection &&
                            room.probe.customBakedTexture == (b ? room.report : room.real), "Room cubemap " + zone.zoneId);
                        ++rooms;
                    }
                }
                Require(zones == scene.LoadedZoneCount && zones >= 5, "GI zone count " + step);
                var sh = b ? scene.reportLightProbes : scene.realLightProbes;
                Require(sh && LightmapSettings.lightProbes && LightmapSettings.lightProbes.count == sh.count && sh.count > 0, "SH " + step);
                verification.Add($"{step} zones={zones} surfaces={receivers} maps={maps.Length} pairedRooms={rooms} SH={sh.count} PASS");
            }

            void View(float x, float z, float yaw, float pitch, string name, bool compare = false, float y = .02f)
            {
                if (!graphics) return;
                player.Teleport(new Vector3(x, y, z), Quaternion.Euler(0, yaw, 0));
                camera.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
                if (compare && high)
                {
                    CtccAtmosphereRendererFeature.BypassGlossForQA = true;
                    SaveFrame(camera, target, name + "-probe");
                    if (name == "gi-ward-R") SaveFrame(camera, target, name + "-repeat");
                    CtccAtmosphereRendererFeature.BypassGlossForQA = false;
                }
                int before = CtccAtmosphereRendererFeature.ReflectionDrawsForQA;
                SaveFrame(camera, target, name);
                if (compare)
                {
                    int draws = CtccAtmosphereRendererFeature.ReflectionDrawsForQA - before;
                    verification.Add($"{name} SSR draws={draws}");
                    Require(high ? draws > 0 : draws == 0, "SSR tier " + name);
                }
            }

            try
            {
                camera.enabled = false;
                scene.Present(false, 0, false, false, false, false);
                yield return null;
                Check("boot-R");
                if (graphics)
                {
                    var data = camera.GetUniversalAdditionalCameraData();
                    verification.Add($"eye={camera.name} color={data.requiresColorTexture} depth={data.requiresDepthTexture} quality={Shader.GetGlobalFloat("_CtccAtmosQuality")}");
                    QualitySettings.vSyncCount = 0;
                    Application.targetFrameRate = -1;
                    player.Teleport(new Vector3(7.58f, .02f, 4.66f), Quaternion.Euler(0, 63, 0));
                    camera.transform.localRotation = Quaternion.Euler(10, 0, 0);
                    // Hidden players can skip rendering a normal frame altogether.
                    // Submit the game camera explicitly and fence a single pixel.
                    // This measures synchronous render latency, not gameplay FPS.
                    var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
                    var times = new float[120];
                    var timer = new System.Diagnostics.Stopwatch();
                    for (int i = -24; i < times.Length; ++i)
                    {
                        yield return null;
                        timer.Restart();
                        UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera, request);
                        var fence = UnityEngine.Rendering.AsyncGPUReadback.Request(target, 0, 0, 1, 0, 1, 0, 1);
                        fence.WaitForCompletion();
                        timer.Stop();
                        Require(!fence.hasError, "GI render fence");
                        if (i >= 0) times[i] = (float)timer.Elapsed.TotalMilliseconds;
                    }
                    System.Array.Sort(times);
                    verification.Add($"Ward fixed view {target.width}x{target.height} 120 synced camera renders ms p50={times[59]:F2} p95={times[113]:F2} p99={times[118]:F2}");
                }
                View(4.15f, -16.8f, 0, 12, "gi-court-R", true);
                View(3.76f, -4.67f, -65, 6, "gi-glass-R", true);
                View(10.62f, 6.16f, 76, 3, "gi-basin-R", true);
                View(7.58f, 4.66f, 63, 10, "gi-ward-R", true);
                // Isolate static irradiance from the other changes in the same frame.
                if (graphics)
                {
                    foreach (var z in FindObjectsByType<ZoneRegion>(FindObjectsSortMode.None))
                        foreach (var e in z.bakedSurfaces) e.renderer.lightmapIndex = -1;
                    SaveFrame(camera, target, "gi-ward-R-sh");
                }
                scene.Present(true, 0, true, true, false, false);
                Check("swap-B", true);
                View(7.58f, 4.66f, 63, 10, "gi-ward-B");
                scene.Present(false, 0, true, true, false, false, layerM: true);
                Check("memory", memory: true);
                scene.Present(false, 0, false, false, false, false);
                Check("return-R");
                yield return scene.LoadZoneAsync(RegionStreamer.Upper);
                yield return scene.LoadZoneAsync(RegionStreamer.Service);
                yield return scene.LoadZoneAsync(RegionStreamer.CampusWings);
                Require(scene.LoadedZoneCount == 8, "Stream all eight lighting zones");
                scene.Present(true, 0, true, true, false, false);
                Check("all-B", true);
                View(-12.85f, -6.10f, 0, 9, "gi-102-B");
                View(30.7f, 50.9f, 180, 10, "gi-KC-B", y: .34f);
                View(1.5f, 39f, -49, 8, "gi-B1-B", y: -3.38f);
                View(12.5f, 42f, 90, 4, "gi-B1-passage-B", y: -3.38f);
                scene.Present(false, 0, false, false, false, false);
                Check("all-R");
                View(-12.85f, -6.10f, 0, 9, "gi-102-R");
                View(30.7f, 50.9f, 180, 10, "gi-KC-R", y: .34f);
                View(1.5f, 39f, -49, 8, "gi-B1-R", y: -3.38f);
                View(12.5f, 42f, 90, 4, "gi-B1-passage-R", y: -3.38f);
                yield return scene.UnloadZoneAsync(RegionStreamer.CampusWings);
                Check("unload-R");
                yield return scene.LoadZoneAsync(RegionStreamer.CampusWings);
                Check("reload-R");
                for (int i = 0; i < 6; ++i)
                {
                    bool b = i % 2 == 0;
                    scene.Present(b, 0, true, true, false, false);
                    Check("cycle-" + i, b);
                }
            }
            finally
            {
                CtccAtmosphereRendererFeature.BypassGlossForQA = false;
                camera.enabled = wasEnabled;
                if (target) { target.Release(); Destroy(target); }
            }
        }
    }
}
#endif
