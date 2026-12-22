using System;
using System.Collections.Generic;
using UnityEngine;

namespace CTCC
{
    [Serializable]
    public struct RoomCapture
    {
        public ReflectionProbe probe;
        public Cubemap real, report;
    }

    // Indices are global to the loaded scene set. Only textures and UV transforms
    // are stable across additive unloads and independently packed R/B bakes.
    [Serializable]
    public struct BakedSurface
    {
        public MeshRenderer renderer;
        public Texture2D realAtlas, reportAtlas;
        public Vector4 realST, reportST;
    }

    public sealed partial class HospitalScene
    {
        private readonly Dictionary<Texture2D, int> atlasIndices = new();
        private readonly List<LightmapData> surfaceMaps = new();
        private bool mappedSurfaces;
        private Texture2D floorContacts, finish;

        private void BindFinishes(bool memory)
        {
            if (!floorContacts) floorContacts = Resources.Load<Texture2D>("AnSinhFloorContacts");
            if (!finish) finish = Resources.Load<Texture2D>("AnSinhFinish");
            bool ready = !memory && floorContacts && finish;
            Shader.SetGlobalFloat("_AnSinhFinishEnabled", ready ? 1f : 0f);
            if (!ready) return;
            Shader.SetGlobalTexture("_AnSinhContacts", floorContacts);
            Shader.SetGlobalTexture("_AnSinhFinish", finish);
        }

        private void BindSurfaceLighting(bool report, bool memory)
        {
            if (!Application.isPlaying) return;
            BindFinishes(memory);
            // The memory vignette has its own lighting. Keep its surfaces on SH.
            bool useMaps = !memory && giMode == "dual-probes";
            atlasIndices.Clear();
            surfaceMaps.Clear();
            foreach (var zone in registeredZones)
            {
                if (!zone || zone.bakedSurfaces == null) continue;
                if (zone.roomCaptures != null)
                    foreach (var room in zone.roomCaptures)
                    {
                        if (!room.probe) continue;
                        room.probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Custom;
                        room.probe.customBakedTexture = report ? room.report : room.real;
                    }
                foreach (var surface in zone.bakedSurfaces)
                {
                    if (!surface.renderer) continue;
                    Texture2D atlas = report ? surface.reportAtlas : surface.realAtlas;
                    if (!useMaps || !atlas) continue;
                    if (!atlasIndices.ContainsKey(atlas))
                    {
                        atlasIndices.Add(atlas, surfaceMaps.Count);
                        surfaceMaps.Add(new LightmapData { lightmapColor = atlas });
                    }
                }
            }
            if (surfaceMaps.Count != 0 || mappedSurfaces)
            {
                LightmapSettings.lightmapsMode = LightmapsMode.NonDirectional;
                LightmapSettings.lightmaps = surfaceMaps.ToArray();
                mappedSurfaces = surfaceMaps.Count != 0;
            }
            foreach (var zone in registeredZones)
            {
                if (!zone || zone.bakedSurfaces == null) continue;
                foreach (var surface in zone.bakedSurfaces)
                {
                    var r = surface.renderer;
                    if (!r) continue;
                    Texture2D atlas = report ? surface.reportAtlas : surface.realAtlas;
                    if (!useMaps || !atlas || !atlasIndices.TryGetValue(atlas, out int index))
                    {
                        r.lightmapIndex = -1;
                        continue;
                    }
                    r.lightmapScaleOffset = report ? surface.reportST : surface.realST;
                    r.lightmapIndex = index;
                }
            }
        }
    }
}
