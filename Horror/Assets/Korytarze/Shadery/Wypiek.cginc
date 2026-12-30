// Light of one room, computed once in Blender by Modele/Korytarze/wypiek.py.
// BakedRoom passes the maps to every surface of the room in a property block.
#ifndef HOTEL_WYPIEK
#define HOTEL_WYPIEK
#include "UnityCG.cginc"

sampler2D _LampMap, _RestMap, _LampReflection, _RestReflection;
float4 _Range;              // peak of: lamps, rest, reflected lamps, reflected rest
float4 _Power;              // lamps, rest, z where the darkness starts, 1 / width of its edge
float4 _Probe, _BoxMin, _BoxMax, _Anchor;
float _Exposure, _InCabin;
float _CabinDim;            // set for the whole game by CabinFlicker, 0 = lamp on
float4 _FlashPlace;         // Marian's camera flash: position, 1 / range squared
float4 _FlashLight;         // its linear colour, black when it does not fire

struct RoomInput
{
    float4 vertex : POSITION;
    float3 normal : NORMAL;
    float2 uv : TEXCOORD0;
    float2 uv1 : TEXCOORD1;
    float4 color : COLOR;
};

struct RoomVaryings
{
    float4 clipPos : SV_POSITION;
    float4 uv : TEXCOORD0;
    float3 world : TEXCOORD1;
    float3 normal : TEXCOORD2;
    float3 room : TEXCOORD3;
    float3 glow : TEXCOORD4;
};

// The project works in both colour spaces, the light is always added in linear.
float3 ToLinear(float3 c)
{
#ifdef UNITY_COLORSPACE_GAMMA
    return GammaToLinearSpace(c);
#else
    return c;
#endif
}

// Soft shoulder instead of hard white. `light` already includes the exposure.
float3 ToScreen(float3 light, float2 pixel)
{
    float3 c = LinearToGammaSpace(1 - exp(-light));
    // Dark gradients would show bands in eight bits.
    c += (frac(52.9829189 * frac(dot(floor(pixel), float2(.06711056, .00583715)))) - .5) / 255;
#ifdef UNITY_COLORSPACE_GAMMA
    return c;
#else
    return GammaToLinearSpace(max(c, 0));
#endif
}

RoomVaryings RoomVertex(RoomInput v)
{
    RoomVaryings o;
    o.clipPos = UnityObjectToClipPos(v.vertex);
    o.uv = float4(v.uv, v.uv1);
    o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
    o.normal = UnityObjectToWorldNormal(v.normal);
    // The cabin moves and pictures swing. Both stay in place in their own room.
    o.room = o.world - float3(unity_ObjectToWorld._m03, unity_ObjectToWorld._m13, unity_ObjectToWorld._m23) + _Anchor.xyz;
    o.glow = v.color.rgb;
    return o;
}

// Lamps behind the edge of darkness are out.
float LampsAt(float z)
{
    return _Power.x * saturate((_Power.z - z) * _Power.w + .5) * (1 - _CabinDim * _InCabin);
}

float3 BakedLight(float2 uv, float z)
{
    float3 lamps = tex2D(_LampMap, uv).rgb;
    float3 rest = tex2D(_RestMap, uv).rgb;
    return lamps * lamps * (_Range.x * LampsAt(z)) + rest * rest * (_Range.y * _Power.y);
}

// Panorama of the room corrected for the distance of its walls.
float3 Reflected(float3 room, float3 dir, float rough)
{
    float3 d = dir + (abs(dir) < 1e-4) * 1e-4;
    float3 t = max((_BoxMax.xyz - room) / d, (_BoxMin.xyz - room) / d);
    float3 hit = room + d * max(min(min(t.x, t.y), t.z), 0);
    float3 v = hit - _Probe.xyz;
    float2 uv = float2(atan2(v.x, v.z) * .15915494 + .5, asin(clamp(v.y / max(length(v), 1e-4), -1, 1)) * .31830989 + .5);
    float lod = log2(1 + 163 * rough * rough);
    float3 lamps = tex2Dlod(_LampReflection, float4(uv, 0, lod)).rgb;
    float3 rest = tex2Dlod(_RestReflection, float4(uv, 0, lod)).rgb;
    return lamps * lamps * (_Range.z * LampsAt(hit.z)) + rest * rest * (_Range.w * _Power.y);
}

// The only moving light that reaches the walls. Fades like a point light in Unity.
float3 Flash(float3 world, float3 normal)
{
    // A uniform branch keeps both cameras off this path between photos.
    UNITY_BRANCH if (_FlashLight.r + _FlashLight.g + _FlashLight.b <= 0) return 0;
    float3 d = _FlashPlace.xyz - world;
    float r2 = max(dot(d, d), 1e-4), q = r2 * _FlashPlace.w;
    return _FlashLight.rgb * (saturate(dot(normal, d * rsqrt(r2))) * saturate(1 - q) / (1 + 25 * q));
}

// Diffuse and mirrored light of a surface. Albedo is linear.
float3 Surface(float3 albedo, float metal, float smoothness, float3 normal, float3 light, RoomVaryings i)
{
    light += Flash(i.world, normal);
    float3 view = normalize(_WorldSpaceCameraPos - i.world);
    float grazing = 1 - saturate(dot(normal, view));
    float3 base = lerp(.04, albedo, metal);
    float3 fresnel = base + (max(smoothness, base) - base) * pow(grazing, 5);
    // Corners that no lamp reaches must not shine.
    float open = saturate(.30 + 1.9 * dot(light, float3(.30, .55, .15)));
    float3 mirrored = Reflected(i.room, reflect(-view, normal), 1 - smoothness);
    return albedo * (1 - metal) * light + fresnel * mirrored * open;
}
#endif
