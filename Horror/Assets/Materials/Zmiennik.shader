Shader "Winda/Zmiennik"
{
    Properties
    {
        _MainTex ("Mundur i twarz", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct Varyings
            {
                float4 clipPos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normalOS : TEXCOORD1;
            };
            Varyings vert(appdata_base input)
            {
                Varyings o;
                o.clipPos = UnityObjectToClipPos(input.vertex);
                o.uv = input.texcoord.xy;
                o.normalOS = input.normal;
                return o;
            }

            float4 frag(Varyings input) : SV_Target
            {
                float3 rgb = tex2D(_MainTex, input.uv).rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                rgb = LinearToGammaSpace(rgb);
                #endif
                float3 n = normalize(input.normalOS);
                float key = saturate(dot(n, normalize(float3(-.44,.68,-.68))));
                float rim = saturate(dot(n, normalize(float3(.78,.32,.5))));
                // Unnatural, constant light in the glass even when the real ceiling lamp dims.
                float3 lit = rgb * (float3(.39,.405,.43) + key * float3(.79,.71,.64));
                lit += rgb * rim * float3(.30,.39,.45);
                float2 xy = input.uv * float2(1024,1536);
                float d = length(float2(abs(xy.x - 508.) - 30.5, xy.y - 1403.5));
                float eye = (1. - smoothstep(15.,20.,d)) * smoothstep(.29,.83,rgb.r);
                lit += float3(.84,.52,.19) * eye;
                #ifndef UNITY_COLORSPACE_GAMMA
                lit = GammaToLinearSpace(lit);
                #endif
                return float4(lit,1);
            }
            ENDCG
        }
    }
}
