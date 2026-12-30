// The visitor from test 29. Only a lamp, the open cabin and his own eyes show him.
Shader "Hotel/Zjawa"
{
    Properties
    {
        _MainTex ("Mundur i twarz", 2D) = "white" {}
        _Eyes ("Blask oczu", Range(0,1)) = 1
        _Lean ("Pochylenie głowy", Range(-.7,.7)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "DisableBatching"="True" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Eyes, _Lean;
            float4 _LampLight, _CabinLight;     // position and strength

            struct Varyings
            {
                float4 clipPos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 model : TEXCOORD1;
                float3 world : TEXCOORD2;
                float3 normal : TEXCOORD3;
            };

            Varyings vert(appdata_base v)
            {
                Varyings o;
                float3 p = v.vertex.xyz, n = v.normal;
                // The neck bends above the collar.
                float a = _Lean * smoothstep(1.63, 1.75, p.y);
                float s = sin(a), c = cos(a);
                p.xy = float2(p.x * c - (p.y - 1.666) * s, p.x * s + (p.y - 1.666) * c + 1.666);
                n.xy = float2(n.x * c - n.y * s, n.x * s + n.y * c);
                o.clipPos = UnityObjectToClipPos(float4(p, 1));
                o.world = mul(unity_ObjectToWorld, float4(p, 1)).xyz;
                o.normal = UnityObjectToWorldNormal(n);
                o.uv = v.texcoord.xy;
                o.model = v.vertex.xyz;
                return o;
            }

            float Lit(float4 source, float3 world, float3 normal, float reach)
            {
                float3 d = source.xyz - world;
                float r2 = dot(d, d);
                return source.w * saturate(dot(normal, d * rsqrt(max(r2, 1e-4))) * .85 + .15) / (1 + r2 * reach);
            }

            float4 frag(Varyings i) : SV_Target
            {
                float3 albedo = tex2D(_MainTex, i.uv).rgb;
                float amber = saturate((albedo.r - albedo.b) * 2.6 - .55);
            #ifdef UNITY_COLORSPACE_GAMMA
                albedo = GammaToLinearSpace(albedo);
            #endif
                float3 normal = normalize(i.normal);
                float3 light = float3(1, .74, .47) * (1.15 * Lit(_LampLight, i.world, normal, .16))
                             + float3(1, .82, .62) * (.62 * Lit(_CabinLight, i.world, normal, .55));
                float3 rgb = albedo * light;
                // Arrows of the two buttons.
                float2 e = float2(abs(i.model.x) - .053, i.model.y - 1.84);
                float eye = (1 - smoothstep(.023, .028, length(e))) * step(i.model.z, -.10);
                rgb += float3(1, .50, .13) * (2.4 * _Eyes * eye * amber);
                rgb = 1 - exp(-1.7 * rgb);
            #ifdef UNITY_COLORSPACE_GAMMA
                rgb = LinearToGammaSpace(rgb);
            #endif
                return float4(rgb, 1);
            }
            ENDCG
        }
    }
}
