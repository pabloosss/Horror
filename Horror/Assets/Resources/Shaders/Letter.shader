Shader "NightShift/Letter"
{
    Properties { _MainTex ("Glyphs", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #include "UnityCG.cginc"
            #pragma vertex vert
            #pragma fragment frag
            struct inputData { float4 v:POSITION; float2 uv:TEXCOORD0; float4 tint:COLOR; };
            struct outputData { float4 v:SV_POSITION; float2 uv:TEXCOORD0; float4 tint:COLOR; };
            sampler2D _MainTex;
            outputData vert(inputData inp)
            {
                outputData o;
                o.v = UnityObjectToClipPos(inp.v);
                o.uv = inp.uv;
                o.tint = inp.tint;
                return o;
            }
            half4 frag(outputData i):SV_Target
            {
                half4 c = i.tint;
                c.a *= tex2D(_MainTex,i.uv).a;
                #ifndef UNITY_COLORSPACE_GAMMA
                c.rgb = GammaToLinearSpace(c.rgb);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
