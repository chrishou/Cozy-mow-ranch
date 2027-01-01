Shader "CozyRanch/URP/CreekWater"
{
    Properties
    {
        _ShallowColor ("Shallow Turquoise", Color) = (0.36, 0.82, 0.92, 1.0)
        _DeepColor    ("Deep Cerulean", Color)     = (0.18, 0.56, 0.82, 1.0)
        _FoamColor    ("Bank & Current Foam", Color)= (0.94, 0.99, 1.00, 1.0)
        _GlintColor   ("Water Caustic Glint", Color)= (0.64, 0.92, 0.99, 1.0)
        _FlowSpeed    ("Flow Speed", Range(0.05, 3.0)) = 0.72
        _RippleScale  ("Current Scale", Range(0.5, 16.0)) = 1.65
        _BankFoam     ("Bank Foam Width", Range(0.02, 0.30)) = 0.11
        _WaveAmp      ("Vertex Wave Amplitude", Range(0.0, 0.08)) = 0.018
        _WheelPos     ("Waterwheel Splash (x,y,z,radius)", Vector) = (3.6, 0.0, -1.55, 1.95)
        _ShadowTint   ("Cool Shadow Tint", Color) = (0.44, 0.58, 0.82, 1.0)
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry+2"
        }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4  _ShallowColor;
            half4  _DeepColor;
            half4  _FoamColor;
            half4  _GlintColor;
            half   _FlowSpeed;
            half   _RippleScale;
            half   _BankFoam;
            half   _WaveAmp;
            float4 _WheelPos;
            half4  _ShadowTint;
        CBUFFER_END
        float _NightFactor;
        float _DuskFactor;
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite On
            Stencil { Ref 2 ReadMask 2 WriteMask 2 Comp Always Pass Replace }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            #include "RanchSky.hlsl"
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
                float2 uv          : TEXCOORD1;
                float4 shadowCoord : TEXCOORD2;
            };

            float hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.5);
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

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                // Gentle animated surface wave in center of creek (pinned at banks v=0 / v=1)
                float v = saturate(IN.uv.y);
                float centerMask = sin(v * 3.14159265);
                float posPhase = IN.uv.x < 0 ? IN.positionOS.x : IN.uv.x;
                float wave = sin(posPhase * 3.2 - _Time.y * (_FlowSpeed * 4.5) + v * 4.0) * _WaveAmp * centerMask;

                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                float3 posWS = posInputs.positionWS;
                posWS.y += wave;
                OUT.positionWS  = posWS;
                OUT.positionCS  = TransformWorldToHClip(posWS);
                OUT.uv          = IN.uv;
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                    OUT.shadowCoord = TransformWorldToShadowCoord(posWS);
                #else
                    OUT.shadowCoord = float4(0, 0, 0, 0);
                #endif
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 xz = IN.positionWS.xz;
                // Negative longitudinal coordinate identifies a pond. UV.y measures distance to shore.
                half still = step(IN.uv.x,-0.01);
                float t = _Time.y*_FlowSpeed;
                float2 flow = xz*float2(0.74,2.47)*(_RippleScale/1.65) - t*lerp(float2(0.84,0),float2(0.055,0.09),still);
                float n = vnoise(flow);
                float m = vnoise(flow*1.9 + float2(-t*0.29,n));
                float ed = min(IN.uv.y,1-IN.uv.y);
                float edge = ed + (n-0.5)*min(ed,0.052);
                half depth = smoothstep(0.0,0.38,edge);
                half3 shoal = lerp(_ShallowColor.rgb*half3(1.31,1.05,0.66),half3(0.20,0.63,0.40),still);
                half3 pool = lerp(_DeepColor.rgb*half3(0.66,0.95,0.63),half3(0.021,0.235,0.26),still);
                half3 waterCol = lerp(shoal,pool,depth)*(0.88h+0.21h*n);
                // Reflect the view ray into the same low cloud sheet drawn above the farm.
                float3 eye = GetWorldSpaceViewDir(IN.positionWS);
                float2 ray = -eye.xz/max(abs(eye.y),0.25);
                float2 ripple = float2(m-0.5,n-0.5);
                float2 reflected = xz + ray*8.4 + ripple*float2(0.34,0.82);
                half3 cloud = RanchClouds(reflected);
                half fresnel = saturate(dot(ray,ray)*0.23);
                half3 sky = lerp(half3(0.14,0.54,0.80),half3(0.96,0.43,0.18),_DuskFactor);
                half3 reflectedSky = lerp(sky,CloudLight(cloud.g,_DuskFactor,_NightFactor),cloud.r);
                waterCol = lerp(waterCol,reflectedSky,(0.13+0.27*cloud.r+0.18*fresnel)*smoothstep(0.0,0.16,edge));
                half crest = 1-smoothstep(0.008,0.034,abs(frac(flow.y*0.81+n*0.79+t*0.14)-0.5));
                half streak = crest*smoothstep(0.53,0.76,m);
                // Two expanding rings on quiet pools, independent of creek current.
                float2 delta = xz - (xz.x<0 ? float2(-25.8,-35.6) : xz.x<15 ? float2(5.2,-27.6) : float2(35,26.5));
                float cycle = frac(_Time.y*0.31 + 0.57);
                float radius = length(delta-float2(0.53,-0.26)+0.025*ripple);
                float front = radius-cycle*1.50;
                half rings = still*(1-smoothstep(0.007,0.032,min(abs(front),abs(front+0.19))))*
                    smoothstep(0.02,0.20,cycle)*(1-smoothstep(0.42,1,cycle));
                streak=lerp(streak,streak*0.32+rings*0.95,still);
                half rim = (1-smoothstep(0.002,_BankFoam*0.155,edge))*smoothstep(0.21,0.66,n);
                half wake = (1-smoothstep(0.003,0.011,abs(edge-0.046)))*smoothstep(0.48,0.78,m);
                half3 col = lerp(waterCol,_FoamColor.rgb,saturate(rim*0.54+wake*0.42+streak*0.47));
                float2 tile = (xz-float2(t*0.12,0))*float2(0.65,0.88);
                float seed = hash21(floor(tile));
                float2 d = abs(frac(tile)-0.5+(frac(seed*float2(31.7,45.3))-0.5)*0.44);
                float pulse = smoothstep(0.53,1.0,sin(t*3.8+seed*41.0));
                float star = min(d.x,d.y)*4.0 + max(d.x,d.y);
                half glint = (1-smoothstep(0.074*pulse,0.074*pulse+0.032,star))*pulse;
                // 6. Crisp sunlit shading & soft bridge/waterwheel shadows
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                    float4 shadowCoord = IN.shadowCoord;
                #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                    float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                #else
                    float4 shadowCoord = float4(0, 0, 0, 0);
                #endif
                Light mainLight = GetMainLight(shadowCoord);
                half3 env = min(mainLight.color * 0.84h + SampleSH(half3(0, 1, 0)) * 0.42h, half3(1.02h, 1.02h, 1.02h));
                half3 lit = col * env * lerp(half3(1,1,1),half3(0.36,0.48,0.53),_NightFactor);
                half sunset = smoothstep(0.48,0.84,n) * _DuskFactor;
                lit = lerp(lit,half3(1,0.53,0.23),sunset * 0.48h);
                lit += _GlintColor.rgb * (glint + 0.12h * streak) * mainLight.color;
                lit = lerp(lit * _ShadowTint.rgb, lit, mainLight.shadowAttenuation);
                return half4(lit, 1.0h);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
