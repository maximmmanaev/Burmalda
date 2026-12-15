Shader "Burmalda/Ember/Relief"
{
    Properties
    {
        _Lit ("Assembly", Float) = 2
        _Level ("Level", Float) = 1
        _Pity ("Glow", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Clock, _Lit, _Level, _Pity;
            CBUFFER_END
            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 n : TEXCOORD0;
                float3 p : TEXCOORD1;
                float tag : TEXCOORD2;
            };
            Varyings vert(float3 p: POSITION, float3 normal: NORMAL, float2 uv: TEXCOORD0)
            {
                Varyings o;
                if (uv.x == 4 || uv.x == 5)
                {
                    float tip = saturate((p.y-.9)*.74);
                    p.x += tip * .26 * sin(7*_Clock + 5*p.z + p.y);
                    p.z -= uv.x == 5 ? .32 : 0;
                    p.y += tip * (.21*sin(11*_Clock + p.x*5)+.14*cos(6*_Clock + p.z*4));
                }
                o.clip = TransformObjectToHClip(p);
                o.n = TransformObjectToWorldNormal(normal);
                o.p = p;
                o.tag = uv.x;
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.n);
                float3 view = normalize(UNITY_MATRIX_V[2].xyz);
                float3 light = normalize(float3(-.5,.9,-.65));
                float diffuse = saturate(dot(n, light));
                float rim = pow(1-saturate(dot(view,n)),3);
                float shine = pow(saturate(dot(n,normalize(light+view))),12);
                float3 gold = float3(1,.56,.14);
                float3 c = float3(.66,.36,.25);
                if (i.tag == 1) c = float3(.24,.15,.22);
                if (i.tag == 2) c = gold;
                if (i.tag == 6) c = float3(1,.84,.59);
                if (i.tag == 7) c = float3(.17,.064,.05);
                c *= .48 + .67*diffuse;
                c += (.15*rim + shine*(i.tag==2?.59:.16))*float3(1,.8,.55);
                if (i.tag < 3)
                {
                    float flicker = .93+.07*sin(8*_Clock);
                    c += gold * (.22*saturate(-n.y) + .1*rim)*flicker;
                    c += .024*sin(i.p.y*28 + 2*sin(8*i.p.z+i.p.x*6));
                }
                if (i.tag == 3) c = float3(.24,1,.91);
                if (i.tag == 4) c = lerp(float3(1,.82,.16),float3(1,.22,.03),saturate(i.p.y-1));
                if (i.tag == 5) c = float3(1,1,.68);
                if (_Lit <= 1)
                {
                    if (i.p.y > 2.04*_Lit)
                        c = c*.115 + float3(.044,.033,.081) + (.32+.6*_Pity)*rim*gold;
                    else c += (.12+.15*_Level)*gold*(rim+.26);
                }
                #ifndef UNITY_COLORSPACE_GAMMA
                c = SRGBToLinear(saturate(c));
                #endif
                return half4(c,1);
            }
            ENDHLSL
        }
    }
}
