Shader "Winda/Numer"
{
    Properties
    {
        _Digit ("Cyfra", Range(0,7)) = 0
        _Glow ("Podświetlenie", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Digit, _Glow;
            struct Varyings { float4 clipPos: SV_POSITION; float2 uv: TEXCOORD0; };
            Varyings vert(appdata_base input)
            {
                Varyings o;
                o.clipPos = UnityObjectToClipPos(input.vertex);
                o.uv = input.texcoord.xy;
                return o;
            }

            // Seven segments shared by the call buttons, indicator and landing signs.
            float bar(float2 p, float2 centre, float2 size)
            {
                float2 d = abs(p-centre)-size;
                float aa = max(fwidth(p.x),fwidth(p.y));
                return 1-smoothstep(-aa*.45,aa*.45,max(d.x,d.y));
            }

            float4 frag(Varyings input):SV_Target
            {
                float2 p = input.uv - .5;
                int n = (int)floor(_Digit+.5);
                float2 horizontal = float2(.143,.034);
                float2 vertical = float2(.034,.12);
                float mask = 0;
                if (n==1) p.x+=.125;
                if (n!=1 && n!=4) mask += bar(p,float2(0, .32),horizontal);
                if (n!=1 && n!=4 && n!=7) mask += bar(p,float2(0,-.32),horizontal);
                if (n>1 && n!=7) mask += bar(p,float2(0,0),horizontal);
                if (n==0 || n==4 || n==5 || n==6) mask+=bar(p,float2(-.18, .16),vertical);
                if (n==0 || n==2 || n==6) mask+=bar(p,float2(-.18,-.16),vertical);
                if (n!=5 && n!=6) mask+=bar(p,float2(.18,.16),vertical);
                if (n!=2) mask+=bar(p,float2(.18,-.16),vertical);
                float3 glass = lerp(float3(.080,.083,.086),float3(.35,.19,.052),_Glow);
                float3 ink = lerp(float3(.88,.85,.77),float3(1,.75,.32),_Glow);
                float3 rgb = lerp(glass,ink,saturate(mask));
                #ifndef UNITY_COLORSPACE_GAMMA
                rgb = GammaToLinearSpace(rgb);
                #endif
                return float4(rgb,1);
            }
            ENDCG
        }
    }
}
