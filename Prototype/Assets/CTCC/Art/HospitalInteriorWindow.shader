Shader "CTCC/HospitalInteriorWindow"
{
    Properties
    {
        _GlassTint("Outer Glass Tint", Color) = (0.14, 0.21, 0.22, 1.0)
        _RoomWallColor("Interior Wall Plaster", Color) = (0.58, 0.59, 0.50, 1.0)
        _RoomDadoColor("Interior Wall Dado", Color) = (0.18, 0.30, 0.26, 1.0)
        _RoomFloorColor("Interior Floor Tile", Color) = (0.40, 0.43, 0.40, 1.0)
        _LitEmission("Operational B Room Glow", Color) = (0.76, 0.90, 0.74, 1.0)
        _DarkAmbient("Abandoned R Moonlit Interior", Color) = (0.045, 0.075, 0.095, 1.0)
        _RoomDepth("Virtual Room Depth", Range(0.5, 3.5)) = 1.65
        _CellWidth("Window Bay Width (m)", Float) = 2.40
        _CellHeight("Window Bay Height (m)", Float) = 1.70
        _LitIntensity("Operational B Intensity", Range(0.0, 2.5)) = 1.25
        _OccupancyB("Lit Room Ratio (B)", Range(0.0, 1.0)) = 0.78
        _Grime("Glass Corner Grime & Condensation", Range(0.0, 1.0)) = 0.48
        _ForceOperational("Force Operational B Mode", Range(0.0, 1.0)) = 0.0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _GlassTint;
                half4 _RoomWallColor;
                half4 _RoomDadoColor;
                half4 _RoomFloorColor;
                half4 _LitEmission;
                half4 _DarkAmbient;
                float _RoomDepth;
                float _CellWidth;
                float _CellHeight;
                half _LitIntensity;
                half _OccupancyB;
                half _Grime;
                half _ForceOperational;
            CBUFFER_END

            float _CTCCLayerB;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 tangentOS : TANGENT;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 tangentWS : TEXCOORD2;
                float2 uv : TEXCOORD3;
                float fogFactor : TEXCOORD4;
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.5);
                return frac(p.x * p.y);
            }

            float Noise2(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                return lerp(
                    lerp(Hash21(i), Hash21(i + float2(1.0, 0.0)), f.x),
                    lerp(Hash21(i + float2(0.0, 1.0)), Hash21(i + float2(1.0, 1.0)), f.x),
                    f.y);
            }

            Varyings Vert(Attributes input)
            {
                Varyings o;
                VertexPositionInputs pos = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs norm = GetVertexNormalInputs(input.normalOS, input.tangentOS);
                o.positionCS = pos.positionCS;
                o.positionWS = pos.positionWS;
                o.normalWS = norm.normalWS;
                o.tangentWS = float4(norm.tangentWS, input.tangentOS.w * GetOddNegativeScale());
                o.uv = input.uv;
                o.fogFactor = ComputeFogFactor(pos.positionCS.z);
                return o;
            }

            // True 3D Ray-Box Interior Mapping behind hospital glass windows/doors
            // Replaces flat solid-color/emissive cards with real view-dependent 3D hospital rooms!
            half4 Frag(Varyings input) : SV_Target
            {
                float3 posWS = input.positionWS;
                float3 N = normalize(input.normalWS);
                float3 viewDirWS = GetWorldSpaceNormalizeViewDir(posWS);

                // Build stable horizontal-aligned tangent frame from world normal (works even if mesh UVs vary!)
                float3 upRef = abs(N.y) > 0.9 ? float3(0, 0, 1) : float3(0, 1, 0);
                float3 T = normalize(cross(upRef, N));
                float3 B = normalize(cross(N, T));

                // Project world position into window-bay room cell coordinates (u in [0..1], v in [0..1])
                float horizCoord = dot(posWS, T);
                float vertCoord = posWS.y;
                float cellU = horizCoord / max(0.5, _CellWidth);
                float cellV = (vertCoord - 0.15) / max(0.5, _CellHeight);
                float2 cellId = floor(float2(cellU, floor(max(-4.0, vertCoord + 0.1) / 4.0) * 3.0 + dot(floor(posWS * 0.25), float3(1.7, 0.0, 2.9))));
                float2 uv = frac(float2(cellU, cellV));

                // Deterministic per-room variation (occupancy, warmth, curtain draw, furniture layout)
                float seedA = Hash21(cellId + float2(3.1, 7.9));
                float seedB = Hash21(cellId + float2(17.4, 2.3));
                float seedC = Hash21(cellId + float2(9.2, 23.7));

                float layerB = max(saturate(_CTCCLayerB), (float)_ForceOperational);
                // In B (2005): ~78% rooms brightly/warmly lit; in R (2012): dark abandoned moonlit with rare faint emergency spill
                float roomLit = layerB > 0.5
                    ? lerp(0.18, 1.0, step(1.0 - (float)_OccupancyB, seedA))
                    : lerp(0.0, 0.14, step(0.88, seedA));

                // Ray in local room box: x,y in [-0.5..0.5], z in [0.._RoomDepth] going inward (-N)
                float3 rayIn = -viewDirWS;
                float3 rayLocal = float3(dot(rayIn, T), dot(rayIn, B), dot(rayIn, -N));
                rayLocal.z = max(0.08, rayLocal.z);

                float3 ro = float3(uv.x - 0.5, uv.y - 0.5, 0.0);
                float depth = max(0.45, _RoomDepth);

                // Ray-box intersection against interior walls (x=±0.5), ceiling/floor (y=±0.5), back wall (z=depth)
                float tx = ((rayLocal.x >= 0.0 ? 0.5 : -0.5) - ro.x) / (abs(rayLocal.x) < 1e-4 ? 1e-4 : rayLocal.x);
                float ty = ((rayLocal.y >= 0.0 ? 0.5 : -0.5) - ro.y) / (abs(rayLocal.y) < 1e-4 ? 1e-4 : rayLocal.y);
                float tz = (depth - ro.z) / rayLocal.z;
                float tHit = min(min(tx, ty), tz);
                float3 hitP = ro + rayLocal * tHit;

                // Determine surface color inside the 3D virtual hospital room
                half3 roomCol = _RoomWallColor.rgb;
                half roomEmissive = 0.0h;

                if (tHit == tz)
                {
                    // Back wall: dado wainscot below y=-0.08, cream plaster above, plus hospital door/cabinet silhouette!
                    float isDado = 1.0 - smoothstep(-0.10, -0.06, hitP.y);
                    roomCol = lerp(_RoomWallColor.rgb, _RoomDadoColor.rgb, (half)isDado);
                    // Back-wall ward doorway or medicine cabinet silhouette
                    float doorX = (seedB - 0.5) * 0.42;
                    float inDoor = step(abs(hitP.x - doorX), 0.16) * step(hitP.y, 0.24);
                    roomCol = lerp(roomCol, roomCol * 0.42h, (half)inDoor);
                    // Subtle vertical moisture stain on back wall
                    float st = Noise2(hitP.xy * float2(6.0, 2.0) + seedA * 11.0);
                    roomCol *= (half)(0.78 + 0.28 * st);
                    // Wall-corner AO
                    float edgeAO = smoothstep(0.50, 0.34, max(abs(hitP.x), abs(hitP.y)));
                    roomCol *= (half)(0.52 + 0.48 * edgeAO);
                }
                else if (tHit == ty && rayLocal.y > 0.0)
                {
                    // Ceiling with recessed fluorescent T8 batten fixture & acoustic grid lines!
                    float2 cGrid = abs(frac(float2(hitP.x * 3.0, hitP.z * 2.0)) - 0.5);
                    float tbar = 1.0 - smoothstep(0.45, 0.49, max(cGrid.x, cGrid.y));
                    roomCol = _RoomWallColor.rgb * (0.68h + 0.14h * (half)tbar);
                    float inTube = smoothstep(0.11, 0.04, abs(hitP.x)) * smoothstep(0.46, 0.32, abs(hitP.z - depth * 0.50));
                    roomEmissive = (half)(inTube * roomLit * 2.2);
                }
                else if (tHit == ty && rayLocal.y <= 0.0)
                {
                    // Tiled hospital floor
                    float2 fGrid = abs(frac(float2(hitP.x * 5.0, hitP.z * 3.5)) - 0.5);
                    float grout = smoothstep(0.42, 0.49, max(fGrid.x, fGrid.y));
                    roomCol = _RoomFloorColor.rgb * (1.0h - (half)grout * 0.26h);
                    roomCol *= (half)(0.55 + 0.45 * smoothstep(depth, 0.1, hitP.z));
                }
                else
                {
                    // Left/Right side walls: green dado + cream plaster + baseboard + subtle poster/window frame shadow
                    float isDado = 1.0 - smoothstep(-0.10, -0.06, hitP.y);
                    roomCol = lerp(_RoomWallColor.rgb, _RoomDadoColor.rgb, (half)isDado);
                    float depthAO = smoothstep(depth * 1.15, 0.05, hitP.z);
                    roomCol *= (half)(0.45 + 0.55 * depthAO);
                }

                // Mid-depth 3D parallax layer (z = depth * 0.42): hospital privacy curtain & distant bed/IV silhouette!
                float tMid = (depth * 0.42) / rayLocal.z;
                if (tMid < tHit)
                {
                    float2 midXY = ro.xy + rayLocal.xy * tMid;
                    // Side privacy curtain hanging from ceiling rail (varies per room; slightly askew in R!)
                    float curtainSpan = 0.14 + seedC * 0.24;
                    float curEdge = (seedB > 0.5 ? -0.5 + curtainSpan : 0.5 - curtainSpan);
                    float curWave = sin(midXY.x * 38.0 + midXY.y * (layerB > 0.5 ? 2.0 : 7.0)) * 0.08;
                    float inCurtain = seedB > 0.5
                        ? smoothstep(curEdge + 0.03, curEdge - 0.03, midXY.x)
                        : smoothstep(curEdge - 0.03, curEdge + 0.03, midXY.x);
                    inCurtain *= step(-0.34, midXY.y);
                    half3 curCol = half3(0.46h, 0.58h, 0.52h) * (0.85h + (half)curWave);
                    roomCol = lerp(roomCol, curCol, (half)(inCurtain * 0.82));

                    // Lower ward bed / table silhouette across middle depth
                    float inFurn = smoothstep(-0.18, -0.24, midXY.y) * step(abs(midXY.x - (seedA - 0.5) * 0.35), 0.26);
                    roomCol = lerp(roomCol, roomCol * 0.36h, (half)(inFurn * 0.72));
                }

                // Shade interior room by layer B fluorescent warmth vs layer R cold abandoned darkness
                half3 lightTint = lerp(half3(0.76h, 0.92h, 0.82h), half3(0.96h, 0.86h, 0.64h), (half)seedC);
                half3 litInterior = roomCol * (lightTint * _LitEmission.rgb * _LitIntensity * (half)roomLit)
                                  + lightTint * roomEmissive;
                half3 darkInterior = roomCol * _DarkAmbient.rgb * (0.85h + 0.30h * (half)seedB);
                half3 interiorRadiance = lerp(darkInterior, litInterior, (half)saturate(roomLit));

                // Outer glass grime, edge condensation & crisp Fresnel environment reflection!
                float ndv = saturate(dot(N, viewDirWS));
                float fresnel = pow(1.0 - ndv, 3.2);
                float2 edge = abs(uv - 0.5) * 2.0;
                float cornerDust = saturate(pow(max(edge.x, edge.y), 2.4)) * (float)_Grime * lerp(1.0, 0.45, layerB);
                float grimeNoise = Noise2(posWS.xy * 4.5 + posWS.z * 3.1);
                float dustFilm = saturate(cornerDust * (0.65 + 0.55 * grimeNoise));

                float3 reflDir = reflect(-viewDirWS, N);
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);
                #if USE_CLUSTER_LIGHT_LOOP
                    half3 envRefl = GlossyEnvironmentReflection(reflDir, posWS, (half)lerp(0.10, 0.42, dustFilm), 1.0h, screenUV);
                #else
                    half3 envRefl = GlossyEnvironmentReflection(reflDir, posWS, (half)lerp(0.10, 0.42, dustFilm), 1.0h);
                #endif

                half3 glassCol = interiorRadiance * (1.0h - (half)dustFilm * 0.52h)
                               + _GlassTint.rgb * (0.28h + (half)dustFilm * 0.45h)
                               + envRefl * (0.16h + (half)fresnel * 0.68h);

                half4 col = half4(glassCol, 1.0h);
                col.rgb = MixFog(col.rgb, InitializeInputDataFog(float4(posWS, 1.0), input.fogFactor));
                return col;
            }
            ENDHLSL
        }
    }
}
