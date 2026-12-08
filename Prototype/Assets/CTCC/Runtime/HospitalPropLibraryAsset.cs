using System;
using System.Collections.Generic;
using UnityEngine;

namespace CTCC
{
    public enum HospitalPropMountType
    {
        Floor,
        Wall,
        Ceiling,
        Tabletop,
        ExteriorGround,
        Structural
    }

    public enum HospitalPropLayerDefault
    {
        PermanentRB,
        ReportBOnly,
        RealROnly
    }

    [Serializable]
    public sealed class HospitalPropEntry
    {
        public string libId;
        public string categoryCode;
        public string categoryFolder;
        public string subFamilyCode;
        public string subFamilyFolder;
        public string subFamilyViName;
        public string viName;
        public string enName;
        public string era;
        public string sourceFbx;
        public string subPart;
        public string sourceBlend;
        public string generatorScript;
        public string prefabPath;
        public string thumbnailPath;
        public GameObject prefab;
        public HospitalPropMountType mountType;
        public HospitalPropLayerDefault defaultLayer;
        public string colliderPolicy;
        public float recommendedClearanceM;
        public Vector3 measuredSizeMeters;
        public int triangleCount;
        public string[] roomTypes;
        public string[] researchRefs;
        public string license;
        public string notes;
    }

    [Serializable]
    public sealed class HospitalRoomPresetItem
    {
        public string libId;
        public Vector3 localPosition;
        public float yawDeg;
    }

    [Serializable]
    public sealed class HospitalRoomPreset
    {
        public string presetId;
        public string subFamilyCode;
        public string subFamilyFolder;
        public string subFamilyViName;
        public string viName;
        public string enName;
        public string roomType;
        public Vector2 footprintMeters;
        public string prefabPath;
        public string thumbnailPath;
        public GameObject prefab;
        public HospitalRoomPresetItem[] items;
    }

    /// <summary>
    /// Standardized ScriptableObject catalog for the An Sinh Hospital Scientific Asset Library (DEC-WORLD-07/08).
    /// Stored at Assets/CTCC/Art/Library/00_Catalog_Index/HospitalPropLibrary.asset for drag-and-drop reuse,
    /// visual browsing (CTCC -> Library -> Hospital Asset Manager), and clean PlaceLib() spawning.
    /// </summary>
    public sealed class HospitalPropLibraryAsset : ScriptableObject
    {
        public const string AssetPath = "Assets/CTCC/Art/Library/00_Catalog_Index/HospitalPropLibrary.asset";

        public string schemaVersion = "2.0.0";
        public string decisionRef = "DEC-WORLD-08";
        public List<HospitalPropEntry> entries = new();
        public List<HospitalRoomPreset> roomPresets = new();

        [NonSerialized] private Dictionary<string, HospitalPropEntry> byId;
        [NonSerialized] private Dictionary<string, HospitalRoomPreset> presetsById;

        private void EnsureIndex()
        {
            if (byId == null || byId.Count != entries.Count)
            {
                byId = new Dictionary<string, HospitalPropEntry>(entries.Count, StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < entries.Count; i++)
                {
                    if (entries[i] != null && !string.IsNullOrEmpty(entries[i].libId))
                        byId[entries[i].libId] = entries[i];
                }
            }
            if (presetsById == null || presetsById.Count != roomPresets.Count)
            {
                presetsById = new Dictionary<string, HospitalRoomPreset>(roomPresets.Count, StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < roomPresets.Count; i++)
                {
                    if (roomPresets[i] != null && !string.IsNullOrEmpty(roomPresets[i].presetId))
                        presetsById[roomPresets[i].presetId] = roomPresets[i];
                }
            }
        }

        public HospitalPropEntry Find(string libId)
        {
            if (string.IsNullOrEmpty(libId)) return null;
            EnsureIndex();
            return byId.TryGetValue(libId, out var e) ? e : null;
        }

        public HospitalRoomPreset FindPreset(string presetId)
        {
            if (string.IsNullOrEmpty(presetId)) return null;
            EnsureIndex();
            return presetsById.TryGetValue(presetId, out var p) ? p : null;
        }

        public bool TryGetPrefab(string libId, out GameObject prefab)
        {
            var e = Find(libId);
            prefab = e != null ? e.prefab : null;
            return prefab != null;
        }

        public List<HospitalPropEntry> FindByCategory(string categoryCode)
        {
            var list = new List<HospitalPropEntry>();
            for (int i = 0; i < entries.Count; i++)
                if (string.Equals(entries[i].categoryCode, categoryCode, StringComparison.OrdinalIgnoreCase))
                    list.Add(entries[i]);
            return list;
        }

        public List<HospitalPropEntry> FindBySubFamily(string subFamilyCode)
        {
            var list = new List<HospitalPropEntry>();
            for (int i = 0; i < entries.Count; i++)
                if (string.Equals(entries[i].subFamilyCode, subFamilyCode, StringComparison.OrdinalIgnoreCase))
                    list.Add(entries[i]);
            return list;
        }

        public List<HospitalPropEntry> FindByRoom(string roomType)
        {
            var list = new List<HospitalPropEntry>();
            for (int i = 0; i < entries.Count; i++)
            {
                var rts = entries[i].roomTypes;
                if (rts == null) continue;
                for (int r = 0; r < rts.Length; r++)
                {
                    if (string.Equals(rts[r], roomType, StringComparison.OrdinalIgnoreCase))
                    {
                        list.Add(entries[i]);
                        break;
                    }
                }
            }
            return list;
        }
    }
}
