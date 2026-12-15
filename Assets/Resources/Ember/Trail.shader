Shader "Burmalda/Ember/Trail"
{
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off
            Blend SrcAlpha One
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _Pulse;
            struct Varyings { float4 clip : SV_POSITION; float2 p : TEXCOORD0; };
            Varyings vert(float3 p : POSITION)
            {
                Varyings o;
                o.clip = TransformObjectToHClip(p);
                o.p = p.xy*2;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float2 p = abs(i.p);
                float r = max(p.x,p.y);
                float rim = abs(r-.914);
                float edge = .86*(1-smoothstep(.01,.058,rim)) + .3*exp(-rim*10);
                float wake = 1 - _Pulse.x;
                float wave = (1-_Pulse.x) * (1-smoothstep(.015,.16,abs(r-.26-.81*_Pulse.x)));
                float corner = smoothstep(.54,.91,min(p.x,p.y));
                float a = edge * (_Pulse.y + .32*wake + .28*corner) + wave;
                float3 tint = lerp(float3(1,.34+.21*_Pulse.z,.035),float3(1,.89,.45),wake);
                return half4(tint, saturate(a));
            }
            ENDHLSL
        }
    }
}
