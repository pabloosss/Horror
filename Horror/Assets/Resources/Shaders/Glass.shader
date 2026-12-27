Shader "NightShift/Glass"
{
    Properties
    {
        _MainTex ("Image", 2D) = "black" {}
        _Spirit ("Intrusion", 2D) = "black" {}
        _Power ("Level", Float) = 0
        _Silver ("Glass", Float) = 1
        _BL ("Left bottom", Vector) = (0,0,0,0)
        _BR ("Right bottom", Vector) = (1,0,0,0)
        _TL ("Left top", Vector) = (0,1,0,0)
        _TR ("Right top", Vector) = (1,1,0,0)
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
            sampler2D _MainTex, _Spirit, _HotelNoise;
            float2 _BL, _BR, _TL, _TR;
            float _Power, _Silver, _HallLamp;
            struct pixel { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; };
            pixel vert(appdata_base input)
            {
                pixel o;
                o.vertex = UnityObjectToClipPos(input.vertex);
                o.uv = input.texcoord;
                return o;
            }
            float4 frag(pixel i) : SV_Target
            {
                float2 p = i.uv;
                float2 st = lerp(lerp(_BL,_BR,p.x),lerp(_TL,_TR,p.x),p.y);
                float3 ghost = tex2D(_Spirit,st).rgb;
                if (_Silver<.5) return float4(ghost*max(.075,_HallLamp),1);
                float2 edge = min(p,1-p);
                float d = smoothstep(0,.15,min(edge.x,edge.y));
                float a = tex2D(_HotelNoise,p*.9).r;
                float b = tex2D(_HotelNoise,p*.046).r;
                float grime = saturate((1-d)*(a*a*b+.095));
                float3 shine = tex2D(_MainTex,p).rgb;
                float3 c = lerp(shine,ghost,_Power);
                c = c*float3(.88,.96,.91)+.025*float3(.7,.86,1);
                c = lerp(c,float3(.12,.098,.076),grime);
                return float4(c,1);
            }
            ENDCG
        }
    }
}
