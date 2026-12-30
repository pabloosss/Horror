Shader "Winda/Lustro"
{
    Properties
    {
        _MainTex ("Odbicie", 2D) = "black" {}
        [HideInInspector] _PaneUV ("Widoczna część tafli", Vector) = (1,1,0,0)
        [HideInInspector] _Condensation ("Ślad oddechu", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _PaneUV;
            float _Condensation;
            struct Varyings { float4 clipPos : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings vert(appdata_base input)
            {
                Varyings o;
                o.clipPos = UnityObjectToClipPos(input.vertex);
                // The camera is on the other side. Its right points to the quad's left.
                o.uv = float2(.5 - input.vertex.x, .5 + input.vertex.y);
                return o;
            }

            float grain(float2 cell)
            {
                float3 p = frac(cell.xyx * float3(.1031, .1030, .0973));
                p += dot(p, p.yzx + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float mist(float2 p)
            {
                float2 cell = floor(p);
                float2 w = smoothstep(0, 1, frac(p));
                return lerp(lerp(grain(cell), grain(cell + float2(1,0)), w.x),
                            lerp(grain(cell + float2(0,1)), grain(cell + 1), w.x), w.y);
            }

            // Finger pads wipe stronger marks than the joints. As the hand
            // slips, each fingertip leaves a narrow streak above it.
            float finger(float2 p, float2 basePos, float2 tip, float width, float slip)
            {
                float2 axis = tip - basePos;
                float h = saturate(dot(p - basePos, axis) / dot(axis, axis));
                float gap = 1 - smoothstep(.01, .08, abs(h - .65));
                float d = length(p - basePos - axis * h) - width * (1 - .16 * h - .26 * gap);
                float2 trail = p - tip;
                trail.y -= clamp(trail.y, 0, slip);
                return min(d, length(trail) - .58 * width);
            }

            // Coordinates in centimetres on the physical pane, independent of
            // the reflection's changing camera, crop and texture resolution.
            float3 breath(float3 clear, float2 uv, float2 reflected, float t)
            {
                float2 p = (uv - float2(.56, .42)) * float2(214, 124);
                float radius = length(p * float2(.91, 1));
                if (radius > 39) return clear;
                float vapour = mist(p * .13) - .5;
                float drops = mist(float2(.88 * p.x + 1.7 * p.y, .88 * p.y - 1.7 * p.x)) - .5;
                float spread = smoothstep(0, .28, t);
                float fog = (1 - smoothstep(.72, 1, t)) * spread *
                    (1 - smoothstep(9 * spread, 12 + 19 * spread, radius + 12 * vapour + drops));
                float slip = 9 * smoothstep(.60, .85, t);
                p.y += slip + 3;
                p.x += .13 * p.y + .46 * drops;
                float palm = length(p * float2(1.09, .89)) - 5.85;
                float d = palm;
                d = min(d, finger(p, float2(-3, -1), float2(-10, 4), 1.66, slip));
                d = min(d, finger(p, float2(-3.3, 3), float2(-5.6, 14), 1.39, slip));
                d = min(d, finger(p, float2(-1, 4), float2(-.9, 15.8), 1.35, slip));
                d = min(d, finger(p, float2(1.6, 4), float2(3.6, 14.2), 1.29, slip));
                d = min(d, finger(p, float2(3.9, 2.8), float2(7.5, 10.4), 1.15, slip));
                d += drops * .59;
                float press = smoothstep(.28, .44, t - .003 * p.y);
                float hollow = length((p - float2(.3, -.65)) * float2(.74, 1.22));
                float crease = abs(p.y + .16 * p.x * p.x + .15);
                float depth = smoothstep(.7, 3.8, hollow + 1.3 * drops);
                float wipe = (1 - smoothstep(-.4, .45, d)) * press *
                    lerp(.24 + .43 * smoothstep(0, .35, crease), 1, depth);
                float rim = (1 - smoothstep(0, .49, abs(d - .55))) * press;
                float3 blurred = tex2Dlod(_MainTex, float4(reflected, 0, 4)).rgb;
                float3 frost = blurred * .54 + float3(.28,.34,.36) *
                    (.95 + .38 * vapour + drops * .21 + .45 * rim);
                return lerp(clear, lerp(frost, clear * .65, wipe), fog);
            }

            float4 frag(Varyings input) : SV_Target
            {
                float2 edge = min(input.uv, 1 - input.uv);
                float bevel = smoothstep(0, .012, min(edge.x * 1.73, edge.y));
                // Only the image is cropped. The bevel stays on the physical rim.
                float2 reflected = input.uv * _PaneUV.xy + _PaneUV.zw;
                float3 rgb = tex2D(_MainTex, reflected).rgb;
                UNITY_BRANCH if (_Condensation > 0 && _Condensation < 1)
                    rgb = breath(rgb, input.uv, reflected, _Condensation);
                rgb *= lerp(.69, 1., bevel) * float3(.91,.97,.99);
                return float4(rgb + float3(.004,.006,.008), 1.);
            }
            ENDCG
        }
    }
}
