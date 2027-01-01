Shader "CozyMow/FarmReflection"
{
    SubShader
    {
        Tags { "Queue"="Transparent-80" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Stencil { Ref 2 ReadMask 2 WriteMask 2 Comp Equal Pass Zero }
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float _NightFactor;
            struct V { float4 p:SV_POSITION; float3 data:TEXCOORD0; };
            V vert(float3 pos:POSITION)
            {
                V o;
                float3 world=TransformObjectToWorld(pos);
                float height=max(0,world.y-0.09);
                world.y=0.09-height;
                float3 ray=GetWorldSpaceViewDir(world);
                float2 water=world.xz+ray.xz*(height/max(0.3,ray.y));
                water.x+=sin(water.y*14+_Time.y*2)*0.05*saturate(height);
                o.p=TransformWorldToHClip(float3(water.x,0.123,water.y));
                o.data=float3(water,height);
                return o;
            }
            half4 frag(V i):SV_Target
            {
                float ridge=sin(i.data.y*15+sin(i.data.x*6+_Time.y)+_Time.y*2.1);
                half fade=(1-smoothstep(0.65,4.5,i.data.z))*(1-0.28*smoothstep(0.82,1,ridge));
                return half4(half3(0.018,0.16,0.15)*(1-0.73*_NightFactor),0.60*fade);
            }
            ENDHLSL
        }
    }
}
