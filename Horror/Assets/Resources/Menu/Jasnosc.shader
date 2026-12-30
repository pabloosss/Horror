Shader "Hotel/Jasnosc"
{
    Properties
    {
        _MainTex ("Obraz", 2D) = "white" {}
        _Gamma ("Wykładnik", Range(.5,2)) = 1
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Gamma;
            float4 frag(v2f_img i) : SV_Target
            {
                float4 c = tex2D(_MainTex, i.uv);
                return float4(pow(max(c.rgb, 0), _Gamma), c.a);
            }
            ENDCG
        }
    }
}
