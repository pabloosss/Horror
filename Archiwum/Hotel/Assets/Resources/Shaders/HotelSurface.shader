Shader "NightShift/HotelSurface"
{
    Properties
    {
        _Tint ("Pigment", Color) = (1,1,1,1)
        _Style ("Finish", Float) = 0
        _MainTex ("Texture", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            sampler2D _HotelNoise;
            float4 _Tint;
            float _Style, _CabinLamp, _HallLamp;
            float3 _LandingTone;
            float4 _Guest;
            struct pixel {
                float4 clipPos : SV_POSITION;
                float3 pos : TEXCOORD0;
                float3 normal : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };
            pixel vert(appdata_base input)
            {
                pixel o;
                o.clipPos = UnityObjectToClipPos(input.vertex);
                o.pos = mul(unity_ObjectToWorld, input.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(input.normal);
                o.uv = input.texcoord;
                return o;
            }

            float hotelNoise(float2 uv) { return tex2D(_HotelNoise,uv/256.0).r; }
            float3 finish(float3 c) {
                #ifndef UNITY_COLORSPACE_GAMMA
                c = GammaToLinearSpace(saturate(c));
                #endif
                return c;
            }
            float3 toDisplay(float3 c) {
                #ifndef UNITY_COLORSPACE_GAMMA
                c = LinearToGammaSpace(c);
                #endif
                return c;
            }
            float rectangle(float2 pt,float2 size) {
                float2 q = abs(pt)-size;
                return 1.0 - smoothstep(-.012,.025,max(q.x,q.y));
            }

            half4 frag(pixel i) : SV_Target
            {
                float3 p = i.pos;
                float3 n = normalize(i.normal);
                float3 eye = normalize(_WorldSpaceCameraPos.xyz-p);
                float2 uv = abs(n.y)>.8 ? p.xz : float2(abs(n.z)>.65 ? p.x : p.z,p.y);
                float3 color = toDisplay(_Tint.rgb);
                float glossy = .04;
                float patina = 1;
                if (_Style == 1) // quarter cut walnut
                {
                    float d = uv.x + .019*hotelNoise(uv*float2(12,2)) + .005*sin(uv.y*9.5+uv.x*23);
                    float grain = hotelNoise(float2(d*180,uv.y*3));
                    color *= .59 + .23*hotelNoise(uv*2.7)+.21*hotelNoise(float2(d*46,uv.y)) + .30*grain + .22*hotelNoise(float2(d*620,uv.y*6));
                    color *= 1-.27*pow(abs(sin(d*47+grain*1.3)),16);
                    glossy = .2;
                }
                else if (_Style == 2) // tarnished brass
                {
                    patina = .56 + .25*hotelNoise(uv*11) + .27*hotelNoise(uv*120) + .18*hotelNoise(uv*float2(800,18));
                    color *= patina * .86;
                    glossy = .68;
                }
                else if (_Style == 3) // woven runner
                {
                    float2 a = abs(frac((p.xz+float2(.39,.03))*float2(3.9,3.8))-.5);
                    float r = a.x+a.y;
                    float ornament = (1-smoothstep(.018,.04,abs(r-.142))) * .8 + (1-smoothstep(.016,.052,r))*.72;
                    ornament += 1-smoothstep(.02,.05,length(a-.49));
                    float border = abs(p.x+.39);
                    ornament += 1-smoothstep(.004,.012,abs(border-.65));
                    ornament += 1-smoothstep(.008,.015,abs(border-.61));
                    color = lerp(color,float3(.60,.379,.223),saturate(ornament));
                    color *= .77 + .34*hotelNoise(uv*600)+.11*hotelNoise(uv*23);
                }
                else if (_Style == 4) // faded wallpaper
                {
                    float flower = sin(uv.y*30)*sin(uv.x*43+sin(uv.y*30)*1.6);
                    color *= .76 + .2*hotelNoise(uv*7) + .13*hotelNoise(uv*130)+.12*abs(flower);
                    color *= 1-.27*smoothstep(.985,.999,frac(uv.x*1.9));
                }
                else if (_Style == 5) // dark bakelite
                {
                    glossy = .49;
                    color *= .86+.3*hotelNoise(uv*150);
                }
                else if (_Style == 6) // static passenger
                {
                    color *= toDisplay(tex2D(_MainTex,i.uv).rgb);
                    glossy = .045;
                }
                else if (_Style == 7) return half4(finish(color),1);
                else if (_Style == 8) // frosted ceiling lamps
                {
                    float2 cell = frac(uv*85);
                    float f = min(cell.x,cell.y);
                    color *= (.74+.26*smoothstep(.0,.13,f)) * (.96+.12*hotelNoise(uv*120));
                    return half4(finish(color*(_CabinLamp+.04)),1);
                }
                else if (_Style == 9) return half4(finish(color*(_HallLamp+.06)),1);

                float cavity = 1;
                float3 R = reflect(-eye,n);
                float3 source = float3(0,2.38,-.1);
                float3 hue = float3(1,.83,.62)*_CabinLamp;
                float3 fill = float3(.082,.104,.128)+hue*.30;
                float farFade = 0;
                float spec = 0;
                if (p.z>1.17)
                {
                    float index = round((p.z-2.95)/2.62);
                    source = float3(p.x>-.39 ? .744 : -1.524,1.90, 2.95+index*2.62);
                    hue = _LandingTone*_HallLamp;
                    fill = float3(.042,.073,.087) + hue*.12;
                    farFade = saturate((p.z-2.1)*.067);
                    cavity = .64+.36*smoothstep(.0,.33,min(1.195-abs(p.x+.39),p.y));
                    if (p.z<3.6) fill += float3(.26,.205,.152)*saturate((3.6-p.z)/2.4)*_CabinLamp;
                }
                else
                {
                    float ao = min(min(1.29-abs(p.x),p.y), min(1.21-p.z,1.365+p.z));
                    cavity = .72+.28*smoothstep(0,.15,ao);
                    // The single ceiling luminaire reflected in brushed metal, with elongated edges.
                    float t = (2.43-p.y)/max(.002,R.y);
                    float glow = rectangle(p.xz + R.xz*t + float2(0,.1),float2(.84,.72));
                    spec = glow * .32*patina;
                    spec += .24*pow(saturate(1-abs(R.y-.15)),11);
                    spec += .23*pow(saturate(1-abs(R.x+.28)),23);
                }
                float3 toLamp = source-p;
                float3 L = normalize(toLamp);
                float3 H = normalize(L+eye);
                float f = 1/(.46+.47*dot(toLamp,toLamp));
                float NoL = saturate(dot(n,L));
                float3 lit = color*(fill+hue*(.34+.97*NoL)*min(f,1.37))*cavity;
                float shine = pow(saturate(dot(H,n)),36);
                lit += hue*glossy*(spec+.55*shine*f + .08*pow(1-saturate(dot(n,eye)),4));
                // Soft contact on the carpet underneath the passenger.
                if (p.y < .03 && _Guest.w>0)
                {
                    float2 diff = (p.xz-_Guest.xy)*float2(3.2,2.3);
                    lit *= 1-.74*exp(-dot(diff,diff));
                }
                lit = lerp(lit,float3(.015,.026,.031),farFade);
                return half4(finish(lit),1);
            }
            ENDCG
        }
    }
}
