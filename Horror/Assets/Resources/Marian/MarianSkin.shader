Shader "Winda/MarianV2"
{
    Properties
    {
        [NoScaleOffset] _MainTex ("Ubranie", 2D) = "white" {}
        [NoScaleOffset] _Skin ("Skóra (A = gładkość)", 2D) = "white" {}
        [NoScaleOffset] _SkinDark ("Skóra Negatywu", 2D) = "white" {}
        [NoScaleOffset] [Normal] _Relief ("Zmarszczki", 2D) = "bump" {}
        [NoScaleOffset] _Inserts ("Oczy i usta (A = gładkość)", 2D) = "white" {}
        [NoScaleOffset] _Hair ("Włosy (A = krycie)", 2D) = "white" {}
        _Monster ("Negatyw", Range(0,1)) = 0
    }

    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        // Hair cards are seen from both sides. Their edges use the samples
        // of MSAA, so they need neither sorting nor a second material.
        Cull Off
        AlphaToMask On
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf Standard keepalpha
        #include "UnityCG.cginc"

        sampler2D _MainTex, _Skin, _SkinDark, _Relief, _Inserts, _Hair;
        half _Monster;
        struct Input
        {
            float2 uv_MainTex;
            float2 uv2_Skin;
            float4 color : COLOR;
            float3 worldPos;
            float3 worldNormal;
            INTERNAL_DATA
        };

        static const float2 HairSheet = float2(2048, 1024);

        half3 Tone(half3 display)
        {
            #if defined(UNITY_COLORSPACE_GAMMA)
                return display;
            #else
                return GammaToLinearSpace(display);
            #endif
        }

        // UV1.x tells the parts of the single mesh apart:
        // 0 clothes and hands, 1 skin of the head, 2 eyes and mouth, 3 hair.
        void surf(Input i, inout SurfaceOutputStandard o)
        {
            float2 uv = i.uv_MainTex;
            half kind = i.uv2_Skin.x;
            half skin = step(.5, kind) * step(kind, 1.5);
            half insert = step(1.5, kind) * step(kind, 2.5);
            half hair = step(2.5, kind);
            half cloth = 1 - skin - insert - hair;

            half4 wear = tex2D(_MainTex, uv);
            half4 face = lerp(tex2D(_Skin, uv), tex2D(_SkinDark, uv), _Monster);
            half4 inner = tex2D(_Inserts, uv);
            half4 strand = tex2D(_Hair, uv);
            half3 relief = UnpackNormal(tex2D(_Relief, uv));

            // The other self: ashen clothes, black eyes with a pinprick of light.
            half ball = step(uv.x, .5);
            half2 centre = (uv - half2(.25, .5)) * half2(2, 1);
            half glint = smoothstep(.022, .010, length(centre - half2(-.035, .035)));
            half3 black = inner.rgb * Tone(.10) + glint * Tone(.85);
            half bone = step(.5, uv.y) * step(uv.x, .75);
            half3 maw = inner.rgb * lerp(Tone(half3(.36, .27, .30)), Tone(half3(.86, .78, .66)), bone);
            inner.rgb = lerp(inner.rgb, lerp(maw, black, ball), _Monster);
            half3 ash = dot(wear.rgb, half3(.28, .61, .11)) * Tone(half3(.50, .53, .56));
            wear.rgb = lerp(wear.rgb, ash, _Monster);
            strand.rgb = lerp(strand.rgb, strand.rgb * Tone(half3(.52, .56, .62)), _Monster);

            half3 color = wear.rgb * cloth + face.rgb * skin +
                          inner.rgb * insert + strand.rgb * hair;
            half shade = i.color.r * 1.25;
            o.Albedo = color * lerp(1, shade, .35 + .65 * hair);
            o.Occlusion = lerp(shade, 1, .6 * hair);
            // Lashes stay black: only a metal has no pale film of its own.
            half lash = hair * step(.5, uv.x) * step(uv.y, .4);
            o.Metallic = .9 * lash;
            o.Smoothness = .16 * cloth + face.a * skin + inner.a * insert + (.30 - .2 * lash) * hair;

            half3 n = lerp(half3(0, 0, 1), relief, skin);
            // The jacket is open at the neck and shows its inner side there.
            // Compare the true face with the vertex normal, the same way for
            // the player and for the mirror. Hair normals suit both sides.
            // In the bend of a raised arm the two drift apart by more than a right
            // angle, so only nearly opposite ones mean the inner side.
            float3 facet = cross(ddx(i.worldPos), ddy(i.worldPos));
            facet *= sign(dot(facet, _WorldSpaceCameraPos - i.worldPos)) * rsqrt(max(dot(facet, facet), 1e-20));
            half inside = step(dot(facet, normalize(WorldNormalVector(i, half3(0, 0, 1)))), -.7);
            n.z *= 1 - 2 * cloth * inside;
            o.Normal = n;

            // Soft light from the ceiling panel and a warm return from the wood.
            half up = WorldNormalVector(i, n).y * .5 + .5;
            half3 fill = lerp(Tone(half3(.36, .26, .20)), Tone(half3(.56, .53, .48)), up);
            o.Emission = o.Albedo * fill * lerp(shade, 1, .6 * hair) * .55;

            // Up close every strand gets an edge about one pixel wide. From afar
            // strands are thinner than a pixel: there the share of hair decides,
            // because a hard edge would leave loose dots.
            float2 texel = uv * HairSheet;
            float level = max(0, .5 * log2(max(dot(ddx(texel), ddx(texel)), dot(ddy(texel), ddy(texel)))));
            half crisp = saturate((strand.a - .42) / max(fwidth(strand.a), .001) + .5);
            half soft = saturate(strand.a * 1.5 - .18);
            o.Alpha = lerp(1, lerp(crisp, soft, saturate(level * 1.4)), hair);
            clip(o.Alpha - .06);
        }
        ENDCG
    }
}
