Shader "Winda/Lustro"
{
    Properties
    {
        _MainTex ("Odbicie", 2D) = "black" {}
        [HideInInspector] _PaneUV ("Widoczna część tafli", Vector) = (1,1,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _PaneUV;
            struct Varyings { float4 clipPos : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(appdata_base input)
            {
                Varyings o;
                o.clipPos = UnityObjectToClipPos(input.vertex);
                // The camera is on the other side. Its right points to the quad's left.
                o.uv = float2(.5 - input.vertex.x, .5 + input.vertex.y);
                return o;
            }

            float4 frag(Varyings input) : SV_Target
            {
                float2 edge = min(input.uv, 1 - input.uv);
                float bevel = smoothstep(0, .012, min(edge.x * 1.73, edge.y));
                // Only the image is cropped. The bevel stays on the physical rim.
                float3 rgb = tex2D(_MainTex, input.uv * _PaneUV.xy + _PaneUV.zw).rgb;
                rgb *= lerp(.69, 1., bevel) * float3(.91,.97,.99);
                return float4(rgb + float3(.004,.006,.008), 1.);
            }
            ENDCG
        }
    }
}
