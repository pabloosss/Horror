Shader "NightShift/Film"
{
    Properties { _MainTex ("Camera", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #include "UnityCG.cginc"
            #pragma vertex vert_img
            #pragma fragment frag
            float _Fade;
            float _Clock;
            sampler2D _MainTex;
            float4 frag(v2f_img i):SV_Target
            {
                float2 p = i.uv-.5;
                float r = dot(p,p);
                float2 uv = .5+p*(.987+.024*r);
                float3 src = tex2D(_MainTex,uv).rgb;
                #ifndef UNITY_COLORSPACE_GAMMA
                src = LinearToGammaSpace(src);
                #endif
                float2 seed = floor(i.uv*_ScreenParams.xy) + floor(_Clock*24);
                float grain = frac(52.982*frac(dot(seed,float2(.06711056,.00583715))))-.5;
                src = saturate((src-.28)*1.07+.28);
                src *= 1.0 - .78*pow(r*1.6,1.6);
                src = saturate(src+grain*.032)*(1-_Fade);
                #ifndef UNITY_COLORSPACE_GAMMA
                src = GammaToLinearSpace(src);
                #endif
                return float4(src,1);
            }
            ENDCG
        }
    }
}
