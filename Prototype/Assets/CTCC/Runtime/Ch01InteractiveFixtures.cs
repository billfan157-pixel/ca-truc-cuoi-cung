using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CTCC
{
    /// <summary>
    /// Tactile optional diegetic fixtures across CH01 (LOC01–LOC03 &amp; STAFF):
    /// motorbike headlamp switch, reception glass knock, reception desk lamp &amp; wall fan switch,
    /// hallway/Ward 101 1987 Bakelite wall switches (dead relay buzz in R, working lamp toggle in B),
    /// STAFF gooseneck reading lamp, and sputtering rusty Room 101 washbasin faucet with water trickle VFX.
    /// Zero mandatory gates, zero Save Schema v7 mutation, full ReducedMotion &amp; Mute caption parity.
    /// </summary>
    public sealed class Ch01InteractiveFixtures : MonoBehaviour
    {
        public const string MotoHeadlamp = "FIX_MOTO_HEADLAMP";
        public const string ReceptionGlassKnock = "FIX_RECEP_GLASS_KNOCK";
        public const string ReceptionDeskLamp = "FIX_RECEP_LAMP";
        public const string ReceptionFanSwitch = "FIX_LOC02_FAN_SWITCH";
        public const string Ward101Switch = "FIX_WARD101_SWITCH";
        public const string Ward101Faucet = "FIX_WARD101_FAUCET";
        public const string StaffDeskLamp = "FIX_STAFF_LAMP";

        private Light motoHeadlampLight;
        private Light recepLampR, recepLampB;
        private Light staffLampB;
        private ParticleSystem faucetWaterParticles;
        private Coroutine faucetRoutine;
        private bool motoHeadlampOn = true;
        private bool recepLampOn = true;
        private bool staffLampOn = true;
        private int fanSpeedStep = 1; // 0 = slow, 1 = normal, 2 = brisk
        private int glassKnockCount;
        private float lastInteractAt = -10f;
        private AmbientDreadDirector dreadDirector;
        private readonly HashSet<string> mountedZones = new(StringComparer.OrdinalIgnoreCase);

        public void SetDreadDirector(AmbientDreadDirector dread) => dreadDirector = dread;

        public static bool IsFixture(string id) => id is
            MotoHeadlamp or ReceptionGlassKnock or ReceptionDeskLamp or ReceptionFanSwitch
            or Ward101Switch or Ward101Faucet or StaffDeskLamp;

        public void RegisterZone(ZoneRegion region)
        {
            if (region == null || string.IsNullOrEmpty(region.zoneId)) return;
            if (!mountedZones.Add(region.zoneId)) return;

            switch (region.zoneId)
            {
                case "LOC01":
                    BindLight(region, "Motorbike headlamp cone", ref motoHeadlampLight);
                    MountTarget(region.transform, MotoHeadlamp, "Công tắc đèn pha xe máy",
                        new Vector3(1.66f, 0.98f, -21.95f), new Vector3(0.42f, 0.36f, 0.42f), -1);
                    break;

                case "LOC02":
                    BindLight(region, "Reception desk lamp warm glow", ref recepLampR);
                    BindLight(region, "Reception desk lamp active B", ref recepLampB);
                    // Reception glass knock placed north of the pass-through slot so AN01/BOARD keep full priority!
                    MountTarget(region.transform, ReceptionGlassKnock, "Kính quầy tiếp nhận",
                        new Vector3(2.08f, 1.58f, -2.28f), new Vector3(0.24f, 0.62f, 0.62f), -2);
                    // Green-enamel desk lamp toggle reachable from counter front
                    MountTarget(region.transform, ReceptionDeskLamp, "Đèn bàn quầy trực",
                        new Vector3(1.56f, 1.38f, -3.96f), new Vector3(0.36f, 0.42f, 0.36f), -2);
                    // Wall fan regulator box on East waiting wall
                    MountTarget(region.transform, ReceptionFanSwitch, "Hộp số quạt trần",
                        new Vector3(8.88f, 1.36f, -3.55f), new Vector3(0.24f, 0.34f, 0.32f), -2);
                    break;

                case "LOC03":
                    BindLight(region, "Staff desk sconce B", ref staffLampB);
                    // 1987 Bakelite wall switch inside Room 101 doorway south jamb
                    MountTarget(region.transform, Ward101Switch, "Công tắc đèn Phòng 101",
                        new Vector3(5.68f, 1.32f, 3.88f), new Vector3(0.22f, 0.30f, 0.28f), -2);
                    // Rusted Room 101 washbasin tap spout on East wall (x=13.48, y=0.96, z=6.57)
                    MountTarget(region.transform, Ward101Faucet, "Vòi nước bồn rửa Phòng 101",
                        new Vector3(13.44f, 0.98f, 6.57f), new Vector3(0.36f, 0.32f, 0.38f), -1);
                    BuildFaucetWaterVfx(region.transform, new Vector3(13.42f, 0.99f, 6.57f));
                    // STAFF gooseneck reading lamp switch
                    MountTarget(region.transform, StaffDeskLamp, "Đèn bàn trực điều dưỡng",
                        new Vector3(0.72f, 1.40f, 3.30f), new Vector3(0.34f, 0.40f, 0.34f), -2);
                    break;
            }
        }

        public void UnregisterZone(ZoneRegion region)
        {
            if (region == null || string.IsNullOrEmpty(region.zoneId)) return;
            mountedZones.Remove(region.zoneId);
            if (region.zoneId == "LOC01") motoHeadlampLight = null;
            if (region.zoneId == "LOC02") { recepLampR = null; recepLampB = null; }
            if (region.zoneId == "LOC03") { staffLampB = null; faucetWaterParticles = null; }
        }

        public bool IsAvailable(string id, Investigation state)
        {
            if (state == null || state.chapter is not ("CH01" or "CH02")) return false;
            return id switch
            {
                MotoHeadlamp => state.layer == Reality.R,
                StaffDeskLamp => state.layer == Reality.B && state.Happened("CH01-T03"),
                ReceptionGlassKnock => state.Happened("CH01-T02"),
                ReceptionDeskLamp => state.Happened("CH01-T02"),
                ReceptionFanSwitch => state.Happened("CH01-T02"),
                Ward101Switch => state.Happened("CH01-T05") || state.layer == Reality.R,
                Ward101Faucet => state.Happened("CH01-T05") || state.layer == Reality.R,
                _ => false
            };
        }

        public string PromptFor(string id, string useKey, Investigation state)
        {
            bool layerB = state != null && state.layer == Reality.B;
            string action = id switch
            {
                MotoHeadlamp => motoHeadlampOn ? "Tắt đèn pha xe máy" : "Bật đèn pha xe máy",
                ReceptionGlassKnock => "Gõ nhẹ lên kính quầy tiếp nhận",
                ReceptionDeskLamp => recepLampOn ? "Tắt đèn bàn quầy trực" : "Bật đèn bàn quầy trực",
                ReceptionFanSwitch => layerB ? "Chỉnh hộp số quạt trần" : "Thử hộp số quạt trần",
                Ward101Switch => layerB ? "Bấm công tắc đèn tường" : "Thử công tắc đèn (mất điện)",
                Ward101Faucet => "Vặn thử vòi nước bồn rửa",
                StaffDeskLamp => staffLampOn ? "Tắt đèn bàn điều dưỡng" : "Bật đèn bàn điều dưỡng",
                _ => "Kiểm tra"
            };
            return "[" + useKey + "]  " + action;
        }

        /// <summary>
        /// Ensures hero practical lights are restored cleanly before AN01 authored cutscenes so cinematography stays canonical.
        /// </summary>
        public void RestoreCanonicalLightsForCutscene()
        {
            recepLampOn = true;
            if (recepLampR != null) recepLampR.enabled = true;
            if (recepLampB != null) recepLampB.enabled = true;
        }

        public void Trigger(string id, Vector3 sourcePos, Investigation state, VisitSettings options,
            EnvironmentalAudio audioBus, EnvironmentMotion motion, Action<string, float, bool> caption)
        {
            if (Time.unscaledTime - lastInteractAt < 0.22f) return;
            lastInteractAt = Time.unscaledTime;
            bool layerB = state != null && state.layer == Reality.B;
            bool reduced = options != null && options.reduceMotion;

            switch (id)
            {
                case MotoHeadlamp:
                    motoHeadlampOn = !motoHeadlampOn;
                    if (motoHeadlampLight != null) motoHeadlampLight.enabled = motoHeadlampOn;
                    audioBus?.From("motorbikeSwitch", sourcePos, 0.84f);
                    caption?.Invoke(motoHeadlampOn
                        ? "[Tách] Đèn pha xe máy bật sáng, hắt bóng song sắt cổng lên mặt đường ướt."
                        : "[Tách] Tắt đèn pha xe máy. Sân ngoài chỉ còn ánh đèn đường nhòa trong mưa.", 3.6f, true);
                    break;

                case ReceptionGlassKnock:
                    glassKnockCount++;
                    audioBus?.From("glassKnock", sourcePos, 0.88f);
                    // Pillar 2 (Paranoia): On 2nd knock when reception is empty, schedule a single eerie reply knock from inside!
                    bool emptyBooth = layerB ? state != null && state.Happened("CH01-T04")
                        : state != null && state.HasDreadEvent(DreadCatalog.B02SilhouetteVanished);
                    if (glassKnockCount >= 2 && emptyBooth)
                        dreadDirector?.ScheduleGlassKnockReply(sourcePos);
                    caption?.Invoke(layerB
                        ? "[Cốc, cốc] Mặt kính quầy mát lạnh dưới khớp tay. Phía sau quầy trực im ắng."
                        : "[Cốc, cốc] Tiếng gõ vang rỗng qua lớp kính phủ bụi. Hành lang sâu tối im lìm.", 3.6f, true);
                    break;

                case ReceptionDeskLamp:
                    recepLampOn = !recepLampOn;
                    if (recepLampR != null) recepLampR.enabled = recepLampOn;
                    if (recepLampB != null) recepLampB.enabled = recepLampOn;
                    audioBus?.From("bakeliteSwitch", sourcePos, 0.82f);
                    if (!recepLampOn)
                    {
                        dreadDirector?.ScheduleGhostLampReclick(sourcePos, () =>
                        {
                            recepLampOn = true;
                            if (recepLampR != null) recepLampR.enabled = true;
                            if (recepLampB != null) recepLampB.enabled = true;
                        });
                    }
                    else
                    {
                        dreadDirector?.CancelGhostLampReclick();
                    }
                    caption?.Invoke(recepLampOn
                        ? "[Tách] Đèn bàn chụp xanh bật lên, rọi vòng sáng ấm xuống mặt sổ trực."
                        : "[Tách] Tắt đèn bàn quầy trực.", 2.8f, true);
                    break;

                case ReceptionFanSwitch:
                    audioBus?.From("fanPullChain", sourcePos, 0.82f);
                    if (!layerB)
                    {
                        caption?.Invoke("[Tách] Hộp số quạt trần kẹt khô, không có điện lưới. Cánh quạt phía trên bất động.", 3.6f, true);
                    }
                    else
                    {
                        fanSpeedStep = (fanSpeedStep + 1) % 3;
                        if (motion != null)
                            motion.fanSpeedScale = fanSpeedStep == 0 ? 0.35f : fanSpeedStep == 1 ? 1.0f : 1.55f;
                        string speedLabel = fanSpeedStep == 0 ? "số nhỏ" : fanSpeedStep == 1 ? "số vừa" : "số mạnh";
                        caption?.Invoke($"[Tách] Gạt hộp số quạt trần sang {speedLabel}.", 2.8f, true);
                    }
                    break;

                case Ward101Switch:
                    if (!layerB)
                    {
                        audioBus?.From("switchDeadBuzz", sourcePos, 0.88f);
                        caption?.Invoke("[Tách · rè khẽ] Công tắc nhựa cứng bật xuống nhưng nguồn điện buồng bệnh đã bị cắt.", 3.6f, true);
                    }
                    else
                    {
                        audioBus?.From("bakeliteSwitch", sourcePos, 0.86f);
                        caption?.Invoke("[Tách] Công tắc đèn tường chỉ khẽ nhấp nháy — chấn lưu đèn tuýp cũ giữ nguyên mạch trực đêm.", 3.6f, true);
                    }
                    break;

                case StaffDeskLamp:
                    staffLampOn = !staffLampOn;
                    if (staffLampB != null) staffLampB.enabled = staffLampOn;
                    audioBus?.From("bakeliteSwitch", sourcePos, 0.82f);
                    caption?.Invoke(staffLampOn
                        ? "[Tách] Bật đèn bàn đọc sổ ở hốc điều dưỡng."
                        : "[Tách] Tắt đèn bàn hốc điều dưỡng.", 2.6f, true);
                    break;

                case Ward101Faucet:
                    audioBus?.From("faucetSputter", sourcePos, 0.92f);
                    if (!reduced && faucetWaterParticles != null)
                    {
                        if (faucetRoutine != null) StopCoroutine(faucetRoutine);
                        faucetRoutine = StartCoroutine(RunFaucetSputterVfx());
                    }
                    caption?.Invoke(layerB
                        ? "[Kẹt… ọc ọc] Vòi đồng rỉ nhả ra vài tia nước đục rồi rỏ từng giọt xuống lòng bồn sứ."
                        : "[Kẹt… rít ống] Đường ống rỗng rung nhẹ, chỉ nhỏ xuống vài giọt nước gỉ lạnh rồi tắt hẳn.", 4.0f, true);
                    break;
            }
        }

        private IEnumerator RunFaucetSputterVfx()
        {
            if (faucetWaterParticles == null) yield break;
            var emission = faucetWaterParticles.emission;
            faucetWaterParticles.Play();
            // Sputtering burst synchronized with CH01_FaucetSputter.wav (0.45s pipe shudder -> 0.55..2.2s coughs!)
            emission.rateOverTime = 0f;
            yield return new WaitForSeconds(0.48f);
            emission.rateOverTime = 52f;
            yield return new WaitForSeconds(0.32f);
            emission.rateOverTime = 14f;
            yield return new WaitForSeconds(0.24f);
            emission.rateOverTime = 42f;
            yield return new WaitForSeconds(0.28f);
            emission.rateOverTime = 10f;
            yield return new WaitForSeconds(0.45f);
            emission.rateOverTime = 4f;
            yield return new WaitForSeconds(0.55f);
            emission.rateOverTime = 0f;
            faucetWaterParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            faucetRoutine = null;
        }

        private void BuildFaucetWaterVfx(Transform parent, Vector3 spoutPos)
        {
            if (faucetWaterParticles != null) return;
            var go = new GameObject("Room101 Faucet Sputter Water");
            go.transform.SetParent(parent, false);
            go.transform.position = spoutPos;
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.34f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.18f, 0.45f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.024f);
            main.gravityModifier = 0.85f;
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.62f, 0.58f, 0.48f, 0.65f),
                new Color(0.76f, 0.82f, 0.84f, 0.50f));
            main.maxParticles = 48;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            shape.radius = 0.012f;
            shape.rotation = new Vector3(110f, -90f, 0f); // arcs slightly inward (-X) & downward into basin bowl

            var emission = ps.emission;
            emission.rateOverTime = 0f;

            var rend = ps.GetComponent<ParticleSystemRenderer>();
            var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader != null)
            {
                var mat = new Material(shader) { name = "CH01_FaucetWaterMat" };
                mat.SetFloat("_Surface", 1f);
                mat.SetColor("_BaseColor", new Color(0.74f, 0.78f, 0.76f, 0.65f));
                rend.sharedMaterial = mat;
            }
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            faucetWaterParticles = ps;
        }

        private static void BindLight(ZoneRegion region, string lightName, ref Light target)
        {
            if (region == null) return;
            foreach (var l in region.GetComponentsInChildren<Light>(true))
            {
                if (string.Equals(l.gameObject.name, lightName, StringComparison.Ordinal))
                {
                    target = l;
                    return;
                }
            }
        }

        private static SceneTarget MountTarget(Transform parent, string id, string title, Vector3 worldPos, Vector3 size, int priority)
        {
            var go = new GameObject(id) { layer = HospitalScene.InteractLayer };
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            var box = go.AddComponent<BoxCollider>();
            box.size = size;
            box.isTrigger = true;
            var st = go.AddComponent<SceneTarget>();
            st.id = id;
            st.title = title;
            st.focusPriority = priority;
            st.handhold = go.transform;
            return st;
        }
    }
}
