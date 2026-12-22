using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CTCC.Editor
{
    public sealed partial class HospitalAuthoring
    {
        // Dimensions are the influence boxes, independent of the clip distance.
        // Centred in occupied space, clear of walls, no overlap across storeys.
        private static void PlaceRoomProbes(ZoneRegion zone)
        {
            var probes = new List<ReflectionProbe>(zone.reflectionProbes.Where(p => p));
            void Room(string label, float x, float y, float z, float width, float length, float height = 3.5f)
            {
                string name = "Room capture · " + label;
                var probe = probes.Find(p => p.name == name);
                if (!probe)
                {
                    var host = new GameObject(name);
                    host.transform.SetParent(zone.transform.Find("Physical continuity"), false);
                    probe = host.AddComponent<ReflectionProbe>();
                    probes.Add(probe);
                }
                probe.transform.position = new Vector3(x, y, z);
                probe.size = new Vector3(width, height, length);
                probe.mode = ReflectionProbeMode.Baked;
                probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
                probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
                probe.resolution = zone.isBackgroundCampus ? 64 : 128;
                probe.hdr = true;
                probe.boxProjection = true;
                probe.intensity = 1f;
                probe.importance = 2;
                probe.blendDistance = Mathf.Min(.55f, .15f * Mathf.Min(width, length));
                probe.nearClipPlane = .12f;
                probe.farClipPlane = Mathf.Clamp(Mathf.Max(width, length) * 1.65f, 10, 32);
                probe.shadowDistance = 0;
                probe.clearFlags = ReflectionProbeClearFlags.SolidColor;
                probe.backgroundColor = new Color(.043f, .052f, .062f);
            }
            switch (zone.zoneId)
            {
                case "LOC01":
                    Room("Entrance portico", 4.1f, 1.74f, -9.55f, 8, 4.5f);
                    break;
                case "LOC02":
                    Room("Window counter", 2.61f, 1.64f, -3.31f, 4.4f, 5f);
                    Room("Waiting benches", 7.58f, 1.75f, -4.85f, 5.6f, 6f);
                    Room("Ward 102", 13.42f, 1.72f, -3.10f, 8.4f, 9.0f);
                    break;
                case "LOC03":
                    Room("101 washbasin", 12.08f, 1.63f, 6.47f, 3.3f, 3.05f);
                    Room("101 store", 15.58f, 1.65f, 3.6f, 3.7f, 3.35f);
                    Room("South passage", 4.03f, 1.7f, 3.72f, 3.15f, 7.45f);
                    Room("Nursing desk", .24f, 1.65f, 4.45f, 2.65f, 6.8f);
                    break;
                case "LOC04":
                    Room("Emergency threshold", 4f, 1.7f, 16.7f, 4.1f, 3.7f);
                    break;
                case "LOC05":
                    Room("Archive", 1.5f, 9.65f, 33.5f, 8.1f, 9f);
                    Room("Upper landing", 4f, 5.7f, 19f, 6f, 10f);
                    break;
                case "LOC09":
                    Room("Morgue", 1.5f, -1.74f, 39.1f, 6.3f, 9f, 3.15f);
                    Room("Service plant", 7.6f, -1.74f, 38f, 5.7f, 8f, 3.15f);
                    Room("Wing C", 24.5f, -1.74f, 42f, 9f, 12f, 3.15f);
                    break;
                case "CAMPUS_EXT":
                    Room("Canteen", -13.8f, 1.6f, -24.5f, 7, 6);
                    Room("Ambulance bay", 45.6f, 1.95f, 16.6f, 8, 9);
                    break;
                case "CAMPUS_WINGS":
                    Room("KA 102W", -12.85f, 1.68f, -3.6f, 7.1f, 7.6f);
                    Room("KA lift", -12.95f, 1.7f, 5.2f, 6, 8);
                    Room("KA nursing", -3.8f, 1.68f, 24.6f, 5, 5.5f);
                    Room("KA to KD", 13.6f, 1.68f, 18.1f, 9, 4.2f);
                    Room("KA upper", 4, 5.68f, -4.8f, 8, 6);
                    Room("KA top", -3, 9.68f, -4.8f, 8, 6);
                    Room("KB hall", -29.5f, 2f, -2.5f, 10, 10);
                    Room("KB lab", -30f, 2f, 23.8f, 8, 7);
                    Room("KB specialist", -30f, 5.76f, 8, 6, 12);
                    for (int floor = 0; floor < 3; floor++)
                    {
                        float y = floor == 0 ? 2f : 1.76f + 4 * floor;
                        Room("KC south " + floor, 30.67f, y, 49.1f, 5.6f, 5.4f);
                        Room("KC hall " + floor, 35, y, 54, 10, 4.4f);
                        Room("KC north " + floor, 41.9f, y, 65.5f, 5.6f, 4.8f);
                    }
                    Room("KD imaging", 39, 1.96f, 16.6f, 9, 8);
                    Room("KD darkroom", 39, 1.92f, 29.4f, 6, 6);
                    Room("KE admin", -33, 2, 50, 9, 7);
                    Room("KE briefing", -33, 5.77f, 50.5f, 12, 9);
                    Room("KF utility", -2, 1.9f, 66, 12, 9);
                    break;
            }
            zone.reflectionProbes = probes.ToArray();
            Debug.Log($"CTCC_ROOM_PROBES {zone.zoneId} count={probes.Count}");
        }

        private static void CalibrateFixtures(ZoneRegion zone)
        {
            foreach (var lamp in zone.GetComponentsInChildren<Light>(true))
            {
                // Keep switchable, story-driven lights live. Narrow the broad
                // clinical fills to their fixture bays, including upper floors.
                if (zone.zoneId == "CAMPUS_WINGS" && lamp.transform.IsChildOf(zone.reportProps.transform) &&
                    (lamp.name.Contains("Tube") || lamp.name.Contains("Ward Hall") || lamp.name.Contains("Ward Glow")))
                {
                    if (lamp.type == LightType.Point) lamp.intensity *= 1.58f;
                    lamp.type = LightType.Spot;
                    lamp.transform.rotation = Quaternion.Euler(90, 0, 0);
                    lamp.spotAngle = 134;
                    lamp.innerSpotAngle = 78;
                    lamp.range = Mathf.Min(lamp.range, 8.4f);
                    lamp.color = new Color(.97f, 1f, .915f);
                }
                else if (lamp.name == "Mains tube pool")
                {
                    if (lamp.type == LightType.Point) lamp.intensity *= 1.82f;
                    lamp.type = LightType.Spot;
                    lamp.transform.rotation = Quaternion.Euler(90, 0, 0);
                    lamp.spotAngle = 132;
                    lamp.innerSpotAngle = 76;
                    lamp.color = new Color(1f, .984f, .904f);
                    lamp.shadowRadius = .22f;
                    lamp.bounceIntensity = 1.38f;
                    if (lamp.transform.position.z > 9 && lamp.transform.position.x > 3)
                        lamp.shadows = LightShadows.Soft;
                }
                else if (lamp.name.StartsWith("Reception desk lamp", StringComparison.Ordinal))
                    lamp.bounceIntensity = 1.65f;
                else if (lamp.name == "Window key moonlight")
                {
                    lamp.color = new Color(.755f, .857f, 1f);
                    lamp.bounceIntensity = 1.25f;
                }
                else if (lamp.name == "Room 101 floor bounce R")
                {
                    lamp.intensity = .62f;
                    lamp.color = new Color(.83f, .82f, .73f);
                }
                else if (lamp.name == "Back wall warm dust bounce R")
                {
                    lamp.intensity = .73f;
                    lamp.color = new Color(.94f, .73f, .46f);
                }
                else if (lamp.name == "Corridor ambient depth R")
                    lamp.color = new Color(.67f, .745f, .82f);
                else if (lamp.name == "Reception entry monsoon spill R")
                {
                    lamp.shadows = LightShadows.Soft;
                    lamp.shadowStrength = .68f;
                    lamp.intensity = 3.1f;
                }
                if (lamp.type != LightType.Spot || lamp.shadows == LightShadows.None) continue;
                lamp.shadowBias = Mathf.Min(.022f, lamp.shadowBias);
                lamp.shadowNormalBias = Mathf.Min(.18f, lamp.shadowNormalBias);
                lamp.shadowNearPlane = .08f;
                lamp.GetUniversalAdditionalLightData().softShadowQuality = SoftShadowQuality.Medium;
            }
        }

        private static void CalibrateGrade(bool report)
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(Root + "/Generated/" + (report ? "2005" : "2012") + "-grade.asset");
            if (!profile) return;
            if (profile.TryGet<ColorAdjustments>(out var color))
            {
                color.contrast.Override(report ? 11 : 14);
                color.colorFilter.Override(report ? new Color(0.992f, 1f, 0.972f) : new Color(0.968f, 0.986f, 1f));
                color.saturation.Override(report ? -7f : -14f);
                EditorUtility.SetDirty(color);
            }
            if (profile.TryGet<WhiteBalance>(out var balance))
            {
                balance.temperature.Override(report ? 2f : -5f);
                balance.tint.Override(report ? -1f : 3f);
                EditorUtility.SetDirty(balance);
            }
            if (profile.TryGet<SplitToning>(out var split))
            {
                // Let the baked indirect colour read through the toe of the grade.
                split.shadows.Override(report ? new Color(0.456f, 0.493f, 0.471f) : new Color(0.413f, 0.449f, 0.478f));
                split.highlights.Override(report ? new Color(0.60f, 0.575f, 0.505f) : new Color(0.73f, 0.62f, 0.50f));
                split.balance.Override(report ? -16f : -20f);
                EditorUtility.SetDirty(split);
            }
            if (profile.TryGet<ShadowsMidtonesHighlights>(out var ranges))
            {
                ranges.shadows.Override(report ? new Vector4(0.978f, 1.005f, 0.985f, -0.006f) : new Vector4(0.957f, 0.985f, 1.015f, -0.004f));
                ranges.midtones.Override(report ? new Vector4(0.995f, 1.015f, 0.985f, 0f) : new Vector4(0.97f, 1.005f, 0.985f, 0f));
                ranges.highlights.Override(report ? new Vector4(1.03f, 1.01f, 0.96f, 0.012f) : new Vector4(1.08f, 1.015f, 0.92f, 0.025f));
                EditorUtility.SetDirty(ranges);
            }
            if (profile.TryGet<ChromaticAberration>(out var ca))
            {
                ca.intensity.Override(report ? 0.014f : 0.024f);
                EditorUtility.SetDirty(ca);
            }
            if (profile.TryGet<FilmGrain>(out var fg))
            {
                fg.intensity.Override(report ? 0.055f : 0.14f);
                fg.response.Override(0.78f);
                EditorUtility.SetDirty(fg);
            }
        }
    }
}
