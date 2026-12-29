#ifndef TURNZERO_FIELD_FOG_INCLUDED
#define TURNZERO_FIELD_FOG_INCLUDED
TEXTURE2D(_FieldFogMask);
SAMPLER(sampler_FieldFogMask);

half FieldFogNoise(float2 coordinates)
{
    float2 cell = floor(coordinates);
    float2 blend = frac(coordinates);
    blend = blend * blend * (3 - 2 * blend);
    float a = frac(sin(dot(cell, float2(127.1, 311.7))) * 43758.5453);
    float b = frac(sin(dot(cell + float2(1, 0), float2(127.1, 311.7))) * 43758.5453);
    float c = frac(sin(dot(cell + float2(0, 1), float2(127.1, 311.7))) * 43758.5453);
    float d = frac(sin(dot(cell + 1, float2(127.1, 311.7))) * 43758.5453);
    return lerp(lerp(a, b, blend.x), lerp(c, d, blend.x), blend.y);
}

half2 FieldFogVisibility(float3 positionWS, float4 originSize)
{
    float2 uv = (positionWS.xz - originSize.xy) / originSize.zw;
    half2 coverage = SAMPLE_TEXTURE2D(_FieldFogMask, sampler_FieldFogMask, uv).rg;
    half irregularity = (FieldFogNoise(positionWS.xz * 0.55) - 0.5h) * 0.08h;
    coverage += irregularity * coverage * (1 - coverage) * 4;
    half visible = smoothstep(0.30h, 0.70h, coverage.r);
    half explored = max(visible, smoothstep(0.30h, 0.70h, coverage.g));
    return half2(visible, explored);
}

half3 ApplyFieldFog(half3 lit, half3 albedo, half3 normalWS, half2 visibility)
{
    half detail = saturate(dot(albedo, half3(0.2126h, 0.7152h, 0.0722h)) * 6);
    half3 memory = half3(0.045h, 0.062h, 0.090h) *
        (0.75h + 0.25h * saturate(normalWS.y)) * lerp(0.85h, 1.05h, detail);
    return lerp(lerp(half3(0.003h, 0.005h, 0.009h), memory, visibility.g), lit, visibility.r);
}

half3 ApplyFieldGrid(half3 color, half3 normalWS, float3 positionWS, float4 grid, half2 visibility)
{
    if (grid.w < 0.5h || normalWS.y < 0.75h)
    {
        return color;
    }

    float2 coordinates = (positionWS.xz - grid.xy) / grid.z;
    float2 cell = frac(coordinates);
    float2 pixel = max(fwidth(coordinates), float2(0.001, 0.001));
    float2 distanceToEdge = min(cell, 1 - cell);
    half2 edges = 1 - smoothstep(0.004, 0.004 + pixel * 0.85, distanceToEdge);
    half gridLine = max(edges.x, edges.y);
    // Grid contrast follows the same continuous contour as the ground, never a cell's binary state.
    half3 tint = lerp(half3(0.008h, 0.013h, 0.021h), half3(0.075h, 0.095h, 0.115h), visibility.g);
    tint = lerp(tint, half3(0.150h, 0.180h, 0.190h), visibility.r);
    return lerp(color, tint, gridLine * 0.4h);
}
#endif
