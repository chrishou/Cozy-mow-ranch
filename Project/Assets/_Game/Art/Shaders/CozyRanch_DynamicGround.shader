Shader "CozyRanch/URP/DynamicGround"
{
    Properties
    {
        [MainTexture] _BaseMap("Macro Albedo V2", 2D) = "white" {}
        _BaseColor("Base Color (Keep #FFFFFF)", Color) = (1, 1, 1, 1)
        _DirtTex("Pen Mud Detail Texture", 2D) = "white" {}
        _SouthStreetTex("South Street Albedo (4:1)", 2D) = "white" {}

        // 三座动物农场统一暖棕金黄泥地
        _ChickenDirtA("Pen Mud Main", Color) = (0.769, 0.561, 0.314, 1)          // #C48F50
        _ChickenDirtB("Pen Mud Mottled", Color) = (0.690, 0.475, 0.243, 1)       // #B0793E

        // 三个动物农场实时包围盒: (centerX, centerZ, halfWidth, halfHeight)
        _ChickenRect("Chicken Pen Rect (cx,cz,hw,hh)", Vector) = (-1.55, 4.8, 4, 2.5)
        _SheepRect("Sheep Pen Rect (cx,cz,hw,hh)", Vector)     = (-1.55, 12.5, 4, 2.5)
        _CowRect("Cow Pen Rect (cx,cz,hw,hh)", Vector)         = (-1.55, 20.2, 4, 2.5)

        _CornerRadius("Pen Corner Radius", Range(0.1, 2.5)) = 0.85
        _EdgeSoftness("Edge Softness", Range(0.05, 1.5)) = 0.12
        _EdgeNoiseAmp("Edge Noise Distortion", Range(0.0, 1.2)) = 0.22
        _NoiseScale("World Noise Scale", Range(0.05, 2.0)) = 0.65

        _ShadowTint("Cool Shadow Tint", Color) = (0.36, 0.48, 0.78, 1)
        _ShadowStrength("Shadow Strength", Range(0.0, 1.0)) = 0.68
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS  : SV_POSITION;
                float3 positionWS  : TEXCOORD0;
                float3 normalWS    : TEXCOORD1;
                float2 uv          : TEXCOORD2;
                float4 shadowCoord : TEXCOORD3;
                float  fogFactor   : TEXCOORD4;
            };

            TEXTURE2D(_BaseMap);        SAMPLER(sampler_BaseMap);
            TEXTURE2D(_DirtTex);        SAMPLER(sampler_DirtTex);
            TEXTURE2D(_SouthStreetTex); SAMPLER(sampler_SouthStreetTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _DirtTex_ST;
                float4 _SouthStreetTex_ST;
                half4 _BaseColor;
                half4 _ChickenDirtA;
                half4 _ChickenDirtB;
                float4 _ChickenRect;
                float4 _SheepRect;
                float4 _CowRect;
                float _CornerRadius;
                float _EdgeSoftness;
                float _EdgeNoiseAmp;
                float _NoiseScale;
                half4 _ShadowTint;
                half _ShadowStrength;
            CBUFFER_END

            // Global atmosphere uniforms updated by RanchGameManager.UpdateSunLighting (0 extra DrawCalls)
            float  _DayCloudShadowAmt;
            float  _DuskFactor;
            float  _NightFactor;
            half4  _AtmosphereShadowTint;

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float vnoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float sdRoundedBox(float2 p, float2 halfSize, float r)
            {
                float2 q = abs(p) - halfSize + r;
                return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r;
            }

            float getPenMask(float2 xz, float4 rect, float noiseVal)
            {
                if (rect.z <= 0.01 || rect.w <= 0.01) return 0.0;
                float d = sdRoundedBox(xz - rect.xy, rect.zw, _CornerRadius);
                d += (noiseVal - 0.5) * _EdgeNoiseAmp;
                return 1.0 - smoothstep(-_EdgeSoftness, _EdgeSoftness, d);
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionWS  = posInputs.positionWS;
                OUT.positionCS  = posInputs.positionCS;
                OUT.normalWS    = TransformObjectToWorldNormal(IN.normalOS);
                OUT.uv          = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.shadowCoord = GetShadowCoord(posInputs);
                OUT.fogFactor   = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 xz = IN.positionWS.xz;

                // Break the ruler-straight road edges at two scales without moving interaction zones.
                float large = vnoise(xz * 0.22);
                float fine = vnoise(xz * 1.65 + 13.7);
                float2 jitter = float2(large + fine * 0.36 - 0.68, fine - large);
                half3 col = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv + jitter * 0.0026).rgb * _BaseColor.rgb;

                float mChicken = getPenMask(xz, _ChickenRect, fine);
                float mPasture = max(getPenMask(xz, _SheepRect, fine), getPenMask(xz, _CowRect, fine));
                half grass = smoothstep(0.02h, 0.18h, col.g-col.r);
                half dirt = smoothstep(0.06h, 0.22h, col.r-col.b) * (1.0h-grass);
                half patch = smoothstep(0.23, 0.76, large * 0.76 + fine * 0.24);
                // Cooler clover shadows and pale sun patches, with shorter blades in animal pens.
                half3 lawn = lerp(half3(0.38,0.76,1.53), half3(0.86,1.05,1.08), patch);
                col *= lerp(half3(1,1,1), lawn, grass);
                col *= lerp(half3(1,1,1), half3(1.10,0.96,0.97) * (0.91 + patch * 0.15), dirt);
                half3 mud = lerp(_ChickenDirtA.rgb, _ChickenDirtB.rgb, patch);
                col = lerp(col, mud, mChicken);
                half wear = smoothstep(0.56h,0.74h,large*0.52h+fine*0.48h);
                col = lerp(col, lerp(half3(0.24,0.47,0.075), mud, wear*0.74), mPasture);
                grass = lerp(grass, 1.0h-wear, mPasture)*(1.0h-mChicken);

                // Tiny groups of grass strokes and pebbles with a sun-facing lip.
                float2 cell = xz * float2(2.4,3.15);
                float rnd = hash21(floor(cell));
                float2 p = frac(cell) - 0.5 + (frac(float2(17.3,29.8)*rnd)-0.5)*0.48;
                p *= lerp(0.84,1.48,frac(31.2*rnd));
                float side = abs(p.x + p.y * (rnd-0.5));
                float blade = max(abs(side - 0.084 - p.y*0.35) + p.y*0.14, abs(p.y)*0.39);
                half sprig = (1-smoothstep(0.042,0.074,blade))*smoothstep(0.45,0.68,rnd);
                float pebble = dot(p * float2(0.74,1.52),p);
                half grit = (1-smoothstep(0.011,0.028,pebble))*smoothstep(0.64,0.9,rnd);
                col *= 1.0h + grass * sprig * lerp(-0.24h,0.29h,step(0.82,rnd))
                            + (1-grass) * grit * lerp(0.28h,-0.24h,smoothstep(0.0,0.07,p.y));
                col *= 0.94h + fine*0.12h;

                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                    float4 shadowCoord = IN.shadowCoord;
                #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                    float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                #else
                    float4 shadowCoord = float4(0, 0, 0, 0);
                #endif
                Light mainLight = GetMainLight(shadowCoord);
                half shadowAtten = mainLight.shadowAttenuation;
                half3 nWS = normalize(IN.normalWS);
                half nightF = saturate(_NightFactor);
                half3 sky = SampleSH(nWS);
                half3 litCol = col * (mainLight.color * lerp(0.96h,0.66h,nightF) + sky * lerp(0.13h,0.70h,nightF));
                half3 tint = lerp(_ShadowTint.rgb, _AtmosphereShadowTint.rgb, step(0.01, _AtmosphereShadowTint.b));
                half shade = saturate((1.0h-shadowAtten) * _ShadowStrength * 2.55h);
                litCol = lerp(litCol, col * tint * half3(0.67,0.79,1.04), shade);
                litCol = max(litCol, (col * half3(0.10,0.20,0.45) + half3(0.005,0.012,0.042))*nightF);
                float drift = vnoise(xz * 0.084 + _Time.y * float2(0.049,0.026));
                half cloud = smoothstep(0.38,0.77,drift) * saturate(_DayCloudShadowAmt);
                litCol *= lerp(half3(1,1,1),half3(0.76,0.86,1.01),cloud);
                litCol = lerp(litCol,litCol*half3(0.62,0.64,0.94)+half3(0.006,0.010,0.040),nightF);
                litCol = MixFog(litCol, IN.fogFactor);

                return half4(litCol, 1.0);
            }
            ENDHLSL
        }
    }
}
