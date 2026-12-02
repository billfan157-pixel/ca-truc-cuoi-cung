using System.Collections.Generic;
using UnityEngine;

namespace CTCC
{
    // The authored quad provides the position, orientation and shoreline dimensions.
    // Register only the active R-layer water so an additive reload cannot leave a footprint behind.
    [DisallowMultipleComponent]
    internal sealed class ShallowWaterPatch : MonoBehaviour
    {
        internal const string SurfaceName = "Rain rings on shallow water";
        private static readonly List<ShallowWaterPatch> active = new();
        private static readonly int FirstWave = Shader.PropertyToID("_FootWave0");
        private static readonly int SecondWave = Shader.PropertyToID("_FootWave1");
        private MaterialPropertyBlock properties;
        private Renderer surface;
        private bool useSecond;

        private void Awake()
        {
            surface = GetComponent<MeshRenderer>();
            properties = new MaterialPropertyBlock();
        }

        private void OnEnable() => active.Add(this);

        private void OnDisable()
        {
            active.Remove(this);
            if (surface == null) return;
            surface.GetPropertyBlock(properties);
            properties.SetVector(FirstWave, Vector4.zero);
            properties.SetVector(SecondWave, Vector4.zero);
            surface.SetPropertyBlock(properties);
            useSecond = false;
        }

        internal static bool Disturb(Vector3 sole, float strength)
        {
            foreach (var patch in active)
            {
                Vector3 local = patch.transform.InverseTransformPoint(sole);
                // Flat() uses a unit XY quad. Only its central ellipse contains standing water.
                if (Mathf.Abs(sole.y - patch.transform.position.y) > .23f ||
                    local.x * local.x + local.y * local.y > .16f) continue;

                patch.surface.GetPropertyBlock(patch.properties);
                patch.properties.SetVector(patch.useSecond ? SecondWave : FirstWave,
                    new Vector4(sole.x, sole.z, Time.timeSinceLevelLoad, strength));
                patch.surface.SetPropertyBlock(patch.properties);
                patch.useSecond = !patch.useSecond;
                return true;
            }
            return false;
        }
    }
}
