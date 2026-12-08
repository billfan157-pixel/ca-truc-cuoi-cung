using UnityEngine;

namespace CTCC
{
    /// <summary>
    /// Lightweight studio metadata attached to every standardized Prefab root inside Assets/CTCC/Art/Library/.
    /// Provides instant Inspector visibility of Library ID, Vietnamese name, measured bounds, triangle budget & layer rules.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HospitalPropMeta : MonoBehaviour
    {
        public string libId;
        public string viName;
        public string categoryCode;
        public string subFamilyCode;
        public string subFamilyFolder;
        public HospitalPropMountType mountType;
        public HospitalPropLayerDefault defaultLayer;
        public Vector3 measuredSizeMeters;
        public int triangleCount;
        public string sourceFbx;
        public string subPart;
        public string sourceBlend;
        public string generatorScript;
    }
}
