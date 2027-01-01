Shader "CozyMow/FarmClouds"
{
    SubShader
    {
        Tags { "Queue"="Transparent+90" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "../../Art/Shaders/RanchSky.hlsl"
            float _DuskFactor, _NightFactor;
            struct V { float4 p:SV_POSITION; float3 world:TEXCOORD0; };
            V vert(float3 p:POSITION)
            {
                V o;
                o.world=TransformObjectToWorld(p);
                o.p=TransformWorldToHClip(o.world);
                return o;
            }
            half4 frag(V i):SV_Target
            {
                half3 cloud=RanchClouds(i.world.xz);
                float2 screen = GetNormalizedScreenSpaceUV(i.p.xy)-0.5;
                half edge=smoothstep(0.025,0.29,dot(screen,screen));
                half zoom=smoothstep(1.7,12,_WorldSpaceCameraPos.y-i.world.y);
                half alpha=cloud.r*lerp(0.016,0.205,edge)*zoom;
                return half4(CloudLight(cloud.g,_DuskFactor,_NightFactor),alpha);
            }
            ENDHLSL
        }
    }
}
