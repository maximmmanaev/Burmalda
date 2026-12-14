Shader "Burmalda/Ember/Tomb"
{
    Properties
    {
        _BaseMap ("Tile art", 2D) = "white" {}
        _Mode ("Surface", Float) = 0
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
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float _Mode;
            CBUFFER_END
            struct Varyings
            {
                float4 clip : SV_POSITION;
                float3 world : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float3 local : TEXCOORD2;
                float tag : TEXCOORD3;
            };
            Varyings vert(float3 p: POSITION, float3 n: NORMAL, float2 uv: TEXCOORD0)
            {
                Varyings o;
                o.tag=uv.x;
                o.local=p;
                if(uv.x==3)
                {
                    float tip=saturate((p.y-1)*3);
                    p.x+=tip*.055*sin(_Time.y*9+TransformObjectToWorld(p).z);
                    p.y+=tip*.04*sin(_Time.y*14);
                }
                if(uv.x==4 && p.y>.215) p.y+=.028*sin(_Time.y*3+TransformObjectToWorld(p).z);
                o.world=TransformObjectToWorld(p);
                o.clip=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(n);
                return o;
            }
            float hash(float2 p)
            {
                float3 v=frac(p.xyx*float3(.1031,.103,.0973));
                v+=dot(v,v.yzx+33.33);
                return frac((v.x+v.y)*v.z);
            }
            float noise(float2 p)
            {
                float2 i=floor(p),f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),
                    lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
            }
            float torch(float3 offset, float3 normal, float phase)
            {
                float d=dot(offset,offset);
                float attenuation=1-smoothstep(2,4,abs(offset.z));
                float lambert=saturate(dot(normal,offset)*rsqrt(max(d,.0001)));
                float flicker=.95+.05*sin(_Time.y*9+phase);
                return attenuation*flicker*(lambert+.12)/(.53+d);
            }
            half4 frag(Varyings i):SV_Target
            {
                if (_Mode>=7)
                {
                    // Worn lug sole. The centre chevrons, side blocks and heel
                    // are independent ink islands with the sandstone showing through.
                    float y=i.local.y;
                    float x=i.local.x*(_Mode==8 ? 1.16 : -1.16);
                    x+=.036*smoothstep(.04,.31,y);
                    float u=abs(x);
                    float outer=length(float2(x*1.98,(y-.18)*3.2));
                    float arch=smoothstep(.0,.18,.12-y);
                    float fore=max(outer-1,(-y-.108)*4);
                    fore=max(fore,(-x-.485+arch*.29)*2);
                    float cap=max(.715-outer,(.297-y)*4);
                    float bars=abs(frac((y-.045*sign(x)) * 8.25)-.5)-.345;
                    float lug=max(max(.276-u,bars),y-.294);
                    float chevron=abs(frac((y+u*.36)*8.25)-.5)-.31;
                    float arrow=max(max(u-.194,.027-u),chevron);
                    float toe=max(fore,min(cap,min(lug,arrow)));
                    float2 h=float2(x-.042,y+.339);
                    float heel=max(length(h*float2(2.49,6.39))-1,h.y-.116);
                    float tread=min(abs(h.y+.03)-.017,abs(h.y-.065)-.015);
                    float slot=abs(h.x)-.123;
                    float back=max(heel,-min(tread,slot)*3);
                    back=min(back,max(abs(h.x)-.042,abs(h.y)-.072));
                    float stamp=min(toe,back);
                    float wear=hash(floor(i.local.xy*float2(32,64)));
                    float aa=max(.009,fwidth(stamp)*.19);
                    clip(aa-stamp);
                    float3 ink=float3(.024,.009,.005)*(.65+.9*wear);
                    return half4(lerp(ink,float3(.48,.246,.066),smoothstep(-aa,aa,stamp)*.49),1);
                }
                float3 p=i.world;
                float3 n=normalize(i.normal);
                float2 uv=i.local.xz+.5;
                float2 q=p.xz+p.y*float2(.7,.47);
                // Blend the sconces at both ends of this four-row interval.
                float row=floor((p.z-2.5)*.25);
                float3 offset=float3(p.x<0?-2.49:2.49,1.14,2.5+4*row)-p;
                float fire=torch(offset,n,row*3)+torch(offset+float3(0,0,4),n,(row+1)*3);
                float grain=.77+.24*noise(q*5)+.13*noise(q*22)+.065*noise(q*77);
                float3 fill=float3(.31,.185,.16)*(.36+.64*saturate(dot(n,normalize(float3(-.25,1,-.38)))));
                float3 light=fill+float3(3.15,1.35,.42)*fire;
                float3 stone=float3(.35,.176,.108)*grain;
                float3 col=light*stone;
                float edge=max(abs(i.local.x),abs(i.local.z));
                if(i.tag<.5)
                {
                    float variation=lerp(.83,1.11,hash(floor(p.xz+float2(.5,0))));
                    col*=variation*(1-.5*smoothstep(2.1,2.52,abs(p.x)));
                    col*=lerp(.13,1,saturate(1+i.local.y*17))*(.25+.75*saturate(n.y));
                    if(_Mode==1)
                    {
                        float rim=exp(-abs(edge-.454)*57);
                        col+=float3(1,.48,.065)*(rim+.065);
                    }
                    if(_Mode==2)
                    {
                        float t=_Time.y*.29;
                        float flow=noise(p.xz*4.3+float2(t,-t));
                        float2 ripples=.019*sin(uv.yx*14+t*5+flow*4);
                        float3 crust=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,saturate(uv+ripples)).rgb;
                        float seam=smoothstep(.35,.49,edge+.044*(flow-.5));
                        float heat=.68+.42*flow;
                        col=crust*float3(1.48,1.12,.77)*heat+float3(.56,.05,.002)*seam*heat;
                        col+=float3(.31,.022,.003)*smoothstep(.51,.91,flow);
                    }
                    if(_Mode==3 || _Mode==4)
                    {
                        float r=length(i.local.xz);
                        col*=(_Mode==4 ? lerp(.12,1,smoothstep(.4,.51,edge)) : smoothstep(.15,.46,r));
                        if(_Mode==3) col+=float3(.22,.025,.5)*saturate(1-2*r);
                    }
                    if(_Mode==5)
                    {
                        float3 tex=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv).rgb;
                        col=tex*(.46+light*.55);
                        float mark=abs(abs(uv.x-.5)+abs(uv.y-.5)-.24);
                        col+=float3(.47,.092,.008)*(1-smoothstep(.009,.025,mark));
                    }
                    if(_Mode==6) col*=.12;
                }
                else
                {
                    col*=float3(.6,.58,.64)*(.63+.37*noise(q*2));
                    if(i.tag>1.5) col=light*float3(.51,.227,.048)*grain*(.6+.7*saturate(n.y));
                    if(i.tag>2.5) col=lerp(float3(5,2.4,.51),float3(2,.22,.006),saturate((i.local.y-1.08)*4));
                    if(i.tag>3.5)
                    {
                        float facet=.5+.5*dot(n,normalize(float3(-.86,.6,-.41)));
                        col=lerp(float3(.138,.012,.81),float3(.82,.18,3.8),facet*facet);
                        col+=float3(.8,.45,1.2)*pow(saturate(facet),12);
                    }
                }
                float fade=1-smoothstep(7.7,12.3,p.z-_WorldSpaceCameraPos.z);
                fade*=smoothstep(-4.2,.03,p.z);
                float2 screen=i.clip.xy/_ScaledScreenParams.xy;
                float vignette=1-.56*smoothstep(.28,.65,length(screen-.5));
                return half4(lerp(float3(.003,.0016,.004),col,fade*vignette),1);
            }
            ENDHLSL
        }
    }
}
