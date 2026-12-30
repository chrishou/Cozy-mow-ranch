Shader "CozyMow/MeadowDetails"
{
    Properties
    {
        [HideInInspector] _WriteDepth ("Write Depth", Float) = 1
        [HideInInspector] _SrcBlend ("Src Blend", Float) = 1
        [HideInInspector] _DstBlend ("Dst Blend", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Cull Off
            ZWrite [_WriteDepth]
            Blend [_SrcBlend] [_DstBlend]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_local _ _CONTACT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            float _DuskFactor;
            float _NightFactor;

            struct Attributes
            {
                float4 p : POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
            };
            struct Varyings
            {
                float4 p : SV_POSITION;
                half4 color : COLOR;
                float2 uv : TEXCOORD0;
                float3 ws : TEXCOORD1;
            };
            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 w = TransformObjectToWorld(v.p.xyz);
                #ifndef _CONTACT
                w.x += v.uv.x * sin(dot(w.xz,float2(1.13,0.62)) - _Time.y * 2.1);
                #else
                if (v.color.r > 0.5h && w.z > -12.0)
                    w.y += 0.09 * sin(_Time.y * 2 + w.x*0.7);
                #endif
                o.p = TransformWorldToHClip(w);
                o.ws = w;
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                #ifdef _CONTACT
                    half mask = saturate(1.0h-dot(i.uv,i.uv));
                    if (i.color.r > 0.5h)
                    {
                        half halo = mask * mask * mask;
                        half core = smoothstep(0.93h,0.99h,mask);
                        half amount = saturate(_NightFactor + 0.8h*_DuskFactor);
                        return half4(i.color.rgb + half3(0,0.37,0.41)*core,amount*saturate(0.54h*halo+core));
                    }
                    return half4(0.022h,0.023h,0.046h,mask*mask*i.color.a);
                #else
                    Light sun = GetMainLight(TransformWorldToShadowCoord(i.ws));
                    half3 light = sun.color * lerp(half3(0.47,0.61,0.84),half3(1,1,1),sun.shadowAttenuation);
                    return half4(i.color.rgb * light,1.0h);
                #endif
            }
            ENDHLSL
        }
    }
}
