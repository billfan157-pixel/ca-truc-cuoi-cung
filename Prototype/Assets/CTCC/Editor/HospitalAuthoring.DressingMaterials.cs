using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CTCC.Editor
{
    public sealed partial class HospitalAuthoring
    {
        internal static List<Material> DressingMaterials()
        {
            var result = new List<Material>();
            foreach (string state in new[] { "B", "R" })
            {
                var map = Tex("CAMPUS2_Dressing_" + state);
                if (!map || map.width != 2048 || map.height != 2048)
                    throw new InvalidOperationException("Missing dressing atlas " + state);
                foreach (bool metal in new[] { false, true })
                {
                    string key = "CAMPUS2_Dressing" + (metal ? "Metal" : "") + state;
                    string path = Root + "/Generated/Materials/Reference_" + key + ".mat";
                    var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (!mat)
                    {
                        mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                        AssetDatabase.CreateAsset(mat, path);
                    }
                    mat.name = key;
                    mat.SetTexture("_BaseMap", map);
                    var bump = Tex("DressingRelief_Normal");
                    if (bump)
                    {
                        mat.SetTexture("_BumpMap", bump);
                        mat.SetFloat("_BumpScale", metal ? 0.42f : 0.62f);
                        mat.EnableKeyword("_NORMALMAP");
                    }
                    mat.SetFloat("_Metallic", metal ? .77f : 0f);
                    mat.SetFloat("_SmoothnessTextureChannel", 1f);
                    mat.SetFloat("_Smoothness", 1f);
                    mat.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
                    mat.SetFloat("_Cull", 0);
                    mat.enableInstancing = true;
                    EditorUtility.SetDirty(mat);
                    result.Add(mat);
                }
            }
            return result;
        }

        internal static void ConfigureDressingProp(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length == 0 || root.GetComponentInChildren<Collider>(true))
                throw new InvalidOperationException("Invalid non-solid dressing mesh " + root.name);
            foreach (var r in renderers)
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.lightProbeUsage = LightProbeUsage.BlendProbes;
                GameObjectUtility.SetStaticEditorFlags(r.gameObject,
                    GameObjectUtility.GetStaticEditorFlags(r.gameObject) & ~StaticEditorFlags.ContributeGI);
            }
            var lod = root.GetComponent<LODGroup>();
            if (!lod) lod = root.AddComponent<LODGroup>();
            lod.fadeMode = LODFadeMode.CrossFade;
            lod.animateCrossFading = true;
            var b = RenderBounds(root);
            float size = Mathf.Max(b.size.x, b.size.y, b.size.z);
            lod.SetLODs(new[] { new LOD(size < .45f ? .036f : .012f, renderers) { fadeTransitionWidth = .22f } });
            lod.RecalculateBounds();
        }
    }
}
