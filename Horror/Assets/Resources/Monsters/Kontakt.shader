Shader "Winda/Kontakt"
{
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -1, -1
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _Left, _Right;
            struct Varyings { float4 position : SV_POSITION; float2 floorXZ : TEXCOORD0; };
            Varyings vert(appdata_base input)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(input.vertex);
                o.floorXZ = input.vertex.xz;
                return o;
            }
            float lobe(float2 p, float2 scale)
            {
                float2 d = p*scale;
                float f = saturate(1.0-dot(d,d));
                return f*f*f;
            }
            float4 frag(Varyings input) : SV_Target
            {
                float2 p = input.floorXZ;
                float foot = _Left.z*lobe(p-_Left.xy, float2(4.5,2.4))
                           + _Right.z*lobe(p-_Right.xy, float2(4.5,2.4));
                float under = lobe(p, float2(1.45,1.52));
                return float4(.022,.016,.018,.43*foot + .24*under);
            }
            ENDCG
        }
    }
}
