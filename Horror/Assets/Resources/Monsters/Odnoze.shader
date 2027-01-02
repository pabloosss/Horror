Shader "Hotel/Odnoze"
{
    Properties
    {
        [HideInInspector] _Opacity ("Obecność", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            float _Opacity, _CabinDim;

            struct Varyings
            {
                float4 vertex : SV_POSITION;
                float3 n : TEXCOORD0;
                float3 world : TEXCOORD1;
                float3 rest : TEXCOORD2;
                float3 lamps : TEXCOORD3;
                float4 skin : COLOR;
            };

            Varyings vert(appdata_full v)
            {
                Varyings o;
                o.vertex=UnityObjectToClipPos(v.vertex);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.n=UnityObjectToWorldNormal(v.normal);
                o.rest=float3(v.texcoord.xy,v.texcoord1.x);
                o.skin=v.color;
                o.lamps=max(0,ShadeSH9(float4(o.n,1)));
                #ifdef VERTEXLIGHT_ON
                o.lamps+=Shade4PointLights(unity_4LightPosX0,unity_4LightPosY0,unity_4LightPosZ0,
                    unity_LightColor[0].rgb,unity_LightColor[1].rgb,unity_LightColor[2].rgb,unity_LightColor[3].rgb,
                    unity_4LightAtten0,o.world,o.n);
                #endif
                return o;
            }

            // Continuous grain in the rest coordinates. Narrow veins break up
            // the mask; texture never swims over the face during a neck turn.
            float hash(float2 p)
            {
                float3 a=frac(float3(p.xyx)*float3(.1031,.1030,.0973));
                a+=dot(a,a.yzx+33.33);
                return frac((a.x+a.y)*a.z);
            }
            float noise2(float2 p)
            {
                float2 a=floor(p), b=frac(p);
                b=b*b*(3-2*b);
                return lerp(lerp(hash(a),hash(a+float2(1,0)),b.x),
                            lerp(hash(a+float2(0,1)),hash(a+1),b.x),b.y);
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_BRANCH if (_Opacity < 1)
                {
                    float d=frac(52.9829189*frac(dot(i.vertex.xy,float2(.06711056,.00583715))));
                    clip(_Opacity-max(.0001,d));
                }
                float3 n=normalize(i.n), v=normalize(_WorldSpaceCameraPos-i.world);
                float2 uv=i.rest.xy+i.rest.z*float2(.35,-.73);
                float age=noise2(uv*16);
                float pores=noise2(uv*142);
                float fine=saturate(1-length(fwidth(uv))*85);
                float marble=noise2(uv*23+.73*age+.22*pores);
                float fissure=1-smoothstep(.005,.039+fwidth(marble)*.5,abs(marble-.48));
                float grain=.8+.36*age+fine*(.24*(pores-.5)-.44*fissure);
                float3 baseTone=i.skin.rgb*grain;
                float3 l=normalize(UnityWorldSpaceLightDir(i.world)+float3(.0001,0,0));
                float3 lamps=i.lamps+_LightColor0.rgb*saturate(dot(n,l));
                float3 key=normalize(float3(-.65,.45,-.66));
                float diffuse=saturate(dot(n,key));
                float glint=pow(saturate(dot(normalize(v+key),n)),34);
                float rim=1-saturate(dot(n,v));
                float3 shade=baseTone*(float3(.22,.235,.25)+float3(.61,.53,.42)*diffuse+min(lamps,1.2)*.59);
                shade+=i.skin.a*(float3(.38,.31,.23)*glint+float3(.21,.255,.32)*rim*rim);
                return half4(shade*(1-.66*_CabinDim),1);
            }
            ENDCG
        }
    }
}
