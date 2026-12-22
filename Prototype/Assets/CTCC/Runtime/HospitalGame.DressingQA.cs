#if !CTCC_SHIPPING_BUILD
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CTCC
{
    public sealed partial class HospitalGame
    {
        // Record the same eye pose twice per layer. Five seconds of observation
        // belongs to the playtester. The pictures only verify the visual inputs.
        private IEnumerator VerifyDressingViews()
        {
            Require(SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null, "Dressing requires a graphics device");
            Apply(casework.Begin(scene.Pad("AP00").position, new VisitSettings
                { volume = 0, reduceMotion = true, captions = false }), "Dressing visit");
            var eye = player.Eye;
            var target = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            target.Create();
            bool original = eye.enabled;
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = target };
            try
            {
                ui.Close();
                player.CanPlay = false;
                eye.enabled = false;
                yield return scene.LoadZoneAsync(RegionStreamer.Upper);
                foreach (bool b in new[] { true, false })
                {
                    scene.Present(b, 0, true, true, false, false, roomDoorOpenness: 1f);
                    yield return null;
                    string layer = b ? "B" : "R";
                    foreach (var (name, x, y, z, yaw, pitch) in new[] {
                        ("ward", 5.84f, 0f, 4.75f, 88f, 9f),
                        ("lobby", 4f, 0f, -7.71f, -13f, 6f),
                        ("hall", 4f, 0f, .42f, 0f, 7f),
                        ("desk", 3.43f, 0f, -3.46f, -85f, 13f),
                        ("queue", 5.08f, 0f, -3.44f, 133f, 20f),
                        ("bed1", 8.13f, 0f, 5.14f, -17f, 29f),
                        ("bed2", 9.32f, 0f, 5.05f, 23f, 20f),
                        ("bed3", 7.59f, 0f, 4.93f, 172f, 29f),
                        ("alcove", 10.26f, 0f, 5.31f, 150f, 17f),
                        ("staff", .44f, 0f, 12.16f, -22f, 23f),
                        ("upper", 5.58f, 4f, 32.55f, 38f, 18f),
                        ("p102", 12.92f, 0f, -2.3f, 164f, 15f) })
                    {
                        player.Teleport(new Vector3(x, y + .02f, z), Quaternion.Euler(0, yaw, 0));
                        eye.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
                        for (int frame = 0; frame < 6; frame++)
                        {
                            RenderPipeline.SubmitRenderRequest(eye, request);
                            yield return null;
                        }
                        SaveFrame(eye, target, name + "-" + layer);
                        if (name is "ward" or "lobby" or "hall")
                        {
                            float until = Time.realtimeSinceStartup + 5;
                            while (Time.realtimeSinceStartup < until)
                            {
                                RenderPipeline.SubmitRenderRequest(eye, request);
                                yield return null;
                            }
                            SaveFrame(eye, target, name + "-" + layer + "-5s");
                        }
                        verification.Add($"DRESSING view={name} layer={layer} eye={eye.transform.position}");
                    }
                }
            }
            finally
            {
                eye.enabled = original;
                target.Release();
                Destroy(target);
            }
        }
    }
}
#endif
