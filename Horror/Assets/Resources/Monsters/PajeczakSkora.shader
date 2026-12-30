Shader "Hotel/PajeczakSkora"
{
    Properties
    {
        _MainTex ("Skóra", 2D) = "white" {}
        [HideInInspector] _Opacity ("Obecność", Range(0,1)) = 1
        [HideInInspector] _Jaw ("Szczęka", Range(0,1)) = 0
        [HideInInspector] _HandsOnly ("Same palce", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" "DisableBatching"="True" }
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

            sampler2D _MainTex;
            float4 _Skull, _Across, _Forehead, _Face, _WristL, _WristR;
            float4 _EyeResponse;
            float _Opacity, _Jaw, _HandsOnly, _CabinDim;

            struct Varyings
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 n : TEXCOORD1;
                float3 world : TEXCOORD2;
                float4 face : TEXCOORD3;
                float3 lamps : TEXCOORD4;
            };

            Varyings vert(appdata_base input)
            {
                Varyings o;
                float3 world = mul(unity_ObjectToWorld,input.vertex).xyz;
                float3 d = world - _Skull.xyz;
                // The imported rig has no jaw joint. Rotate the chin around
                // the hinge just below the ears, retaining a soft cheek edge.
                float3 p = float3(dot(d,_Across.xyz), dot(d,_Forehead.xyz), dot(d,_Face.xyz));
                float chin = (1 - smoothstep(.042,.083,abs(p.x))) * smoothstep(.015,.083,p.z)
                           * (1 - smoothstep(.12,.165,p.z)) * smoothstep(-.138,-.10,p.y)
                           * (1 - smoothstep(-.076,-.049,p.y));
                float angle = _Jaw * chin * .365;
                float2 arm = p.yz - float2(-.042,.002);
                float2 delta = float2(-arm.y,arm.x)*angle - arm*.5*angle*angle;
                world += delta.x*_Forehead.xyz + delta.y*_Face.xyz;
                float3 baseNormal = UnityObjectToWorldNormal(input.normal);
                // Carry the normal with the rotating chin so the jaw can
                // catch the cabin light instead of leaving a painted seam.
                float2 localN = float2(dot(baseNormal,_Forehead.xyz),dot(baseNormal,_Face.xyz));
                float2 change = float2(-localN.y,localN.x)*angle - localN*.5*angle*angle;
                o.n = baseNormal + change.x*_Forehead.xyz + change.y*_Face.xyz;
                o.world = world;
                o.uv = input.texcoord.xy;
                float skinMask = smoothstep(.016,.052,p.z) * (1-smoothstep(.12,.17,p.z))
                               * (1-smoothstep(.071,.098,abs(p.x))) * (1-smoothstep(.093,.14,abs(p.y)));
                o.face = float4(p,skinMask);
                o.vertex = UnityWorldToClipPos(world);
                // One draw for both the lit corridors and the lift. The
                // material also has a subdued response without direct lights.
                o.lamps = ShadeSH9(float4(o.n,1));
                #ifdef VERTEXLIGHT_ON
                o.lamps += Shade4PointLights(unity_4LightPosX0,unity_4LightPosY0,unity_4LightPosZ0,
                    unity_LightColor[0].rgb,unity_LightColor[1].rgb,unity_LightColor[2].rgb,
                    unity_LightColor[3].rgb,unity_4LightAtten0,world,o.n);
                #endif
                return o;
            }

            float4 frag(Varyings i) : SV_Target
            {
                UNITY_BRANCH if (_Opacity < 1)
                {
                    float dither = frac(52.9829189*frac(dot(floor(i.vertex.xy),float2(.06711056,.00583715))));
                    clip(_Opacity - max(.0001,dither));
                }
                UNITY_BRANCH if (_HandsOnly > .5)
                {
                    float3 l = i.world - _WristL.xyz, r = i.world - _WristR.xyz;
                    float3 nearest = dot(l,l) < dot(r,r) ? l : r;
                    clip(.262 - length(nearest));
                    clip(dot(nearest,_Face.xyz) + .11);
                }
                float3 tex = tex2D(_MainTex,i.uv).rgb;
                float3 n = normalize(i.n);
                float3 view = normalize(_WorldSpaceCameraPos-i.world);
                float ndv = saturate(dot(n,view));
                float rim = (1-ndv)*(1-ndv);
                float3 light = normalize(UnityWorldSpaceLightDir(i.world));
                float3 lit = max(i.lamps,0) + _LightColor0.rgb * saturate(dot(n,light));
                float mask = i.face.w;
                float3 skin = tex * float3(.91,.91,.86);
                float3 rgb = skin * (.16 + lit*.78 + .20*saturate(n.y));
                float3 sheen = float3(.57,.69,.75);
                rgb += sheen*.115*rim;

                // Only the face needs wet highlights and the fine eye masks.
                // Keep the robe matte and skip this work on distant limbs.
                UNITY_BRANCH if (mask > .001)
                {
                    float2 xy = i.face.xy;
                    float2 pair = float2(abs(xy.x-.006),xy.y);
                    // The seven dark sockets in the original skin have
                    // different spacing; the highest one is off centre.
                    float2 d = pair-float2(.038,.011);
                    float2 b = pair-float2(.041,.038);
                    float2 c = pair-float2(.025,.062);
                    float2 a = xy-float2(-.041,.079);
                    float2 eye = dot(d,d)<dot(b,b) ? d : b;
                    eye = dot(eye,eye)<dot(c,c) ? eye : c;
                    eye.x *= sign(xy.x-.006);
                    eye = dot(eye,eye)<dot(a,a) ? eye : a;
                    float rr = dot(eye,eye);
                    float socket = (1-smoothstep(.000046,.000195,rr))*mask;
                    float2 iris = eye-_EyeResponse.xy*.0034;
                    float2 glint = iris-float2(.0018,.0023);
                    float spot = 1-smoothstep(.0000014,.000011,dot(glint,glint));
                    float shine = pow(saturate(dot(n,normalize(view+float3(-.2,.7,.54)))),29);
                    float alert = _EyeResponse.z;
                    float wet = socket * _EyeResponse.w;
                    float mouth = (1-smoothstep(.020,.037,abs(xy.x-.005)))
                                * (1-smoothstep(.008,.025,abs(xy.y+.059))) * mask;
                    rgb *= 1-.27*socket-.27*_Jaw*mouth;
                    rgb += sheen * shine * (.12*mask+.39*wet+.25*mouth);
                    rgb += float3(.84,.83,.68) * wet * spot * (.59+.34*alert);
                }
                return float4(rgb*(1 - .67*_CabinDim),1);
            }
            ENDCG
        }
    }
}
