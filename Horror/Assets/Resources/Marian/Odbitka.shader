Shader "Winda/Odbitka"
{
    Properties
    {
        _MainTex ("Odbitki", 2D) = "white" {}
        _Frame ("Numer", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Frame;
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; half light : TEXCOORD1; };
            Varyings vert(appdata_base input)
            {
                Varyings o;
                o.position = UnityObjectToClipPos(input.vertex);
                o.uv = input.texcoord.xy;
                o.light = .71 + .21 * saturate(dot(UnityObjectToWorldNormal(input.normal), normalize(half3(.4,.8,.42))));
                return o;
            }
            fixed4 frag(Varyings i, fixed facing : VFACE) : SV_Target
            {
                float2 uv = (i.uv - float2(.032,.05)) / float2(.936,.90);
                float2 tex = float2(uv.x, .51 + .48 * saturate(uv.y) - .5 * _Frame);
                half3 photo = tex2D(_MainTex, tex).rgb;
                half3 paper = half3(.92,.84,.69);
                half3 surface = facing < 0 ? paper * .73 : (all(uv >= 0) && all(uv <= 1)) ? photo : paper;
                return fixed4(surface * i.light, 1);
            }
            ENDCG
        }
    }
}
