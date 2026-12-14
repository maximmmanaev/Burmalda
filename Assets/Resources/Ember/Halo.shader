Shader "Burmalda/Ember/Halo"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off Blend One One Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct V { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 light:TEXCOORD1; };
            V vert(float3 p:POSITION)
            {
                V o;
                float3 center=TransformObjectToWorld(float3(0,0,0));
                bool lamp=center.y>.9;
                float3 view=TransformWorldToView(center);
                view.xy+=p.xy*(lamp?1.64:1.04);
                view.z+=.17;
                o.pos=mul(UNITY_MATRIX_P,float4(view,1));
                o.uv=p.xy;
                o.light=half4(lamp?half3(1,.31,.024):half3(.4,.055,1),
                    (1-smoothstep(7.7,12.3,center.z-_WorldSpaceCameraPos.z))*(.86+.12*sin(_Time.y*8+center.z)));
                return o;
            }
            half4 frag(V i):SV_Target
            {
                float r=length(i.uv);
                return half4(i.light.rgb*i.light.a*(.37*exp(-r*9)+.5*exp(-r*28)),0);
            }
            ENDHLSL
        }
    }
}
