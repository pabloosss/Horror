Shader "Winda/Wizjer"
{
    Properties { _Pressure ("Uderzenie", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "Queue"="AlphaTest+1" "RenderType"="Opaque" }
        Pass
        {
            // Reopen depth only inside the inset. The 3D figure draws next
            // with ordinary depth testing, preserving hands in front of skin.
            ZWrite On
            ZTest Always
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float _Pressure;

            struct Varyings
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(appdata_base input)
            {
                Varyings o;
                o.vertex = UnityObjectToClipPos(input.vertex);
                o.uv = input.texcoord.xy;
                return o;
            }

            fixed4 frag(Varyings i, out float depth : SV_Depth) : SV_Target
            {
                float2 p = (i.uv - .5) * float2(1.112, .656);
                float2 corner = abs(p) - float2(.500, .272);
                float edge = .056 - length(max(corner,0)) - min(0,max(corner.x,corner.y));
                clip(edge);
                #if defined(UNITY_REVERSED_Z)
                    depth = edge > .032 ? 0 : i.vertex.z;
                #else
                    depth = edge > .032 ? 1 : i.vertex.z;
                #endif
                float bevel = saturate(1 - abs(edge-.008) * 112);
                half3 rim = half3(.29,.16,.065) * (.24 + bevel * (1.45 + p.y));
                float glow = (1 - smoothstep(.06,.31,abs(p.y))) * (.8 + .15*_Pressure);
                half3 hall = half3(.011,.022,.026) * glow;
                return fixed4(edge > .032 ? hall : rim,1);
            }
            ENDCG
        }
    }
}
