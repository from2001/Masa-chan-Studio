#ifndef MASACHAN_STUDIO_OPENING_INCLUDED
#define MASACHAN_STUDIO_OPENING_INCLUDED
// Shared by all shaders of the opening. Output is premultiplied, so it also works in front of a passthrough picture.
// Objects are placed by their transform: x right, y up, z away from the viewer.
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

#define OPENING_TAU 6.28318530718
#define OPENING_VERMILION float3(1.0, 0.070, 0.012)
#define OPENING_WHITE float3(0.92, 0.96, 1.0)

float4 _OpeningTime; // seconds, beats and bars since the opening began
float _OpeningLight; // brightness of everything, 1 as designed

// Quads: positionOS = (corner x, corner y, index), corners at -1/+1. Ribbons: positionOS = (0..1 along, side -1/+1, index).
struct OpeningAttributes
{
    float4 positionOS : POSITION;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

float4 OpeningNowhere() { return float4(0, 0, -2, 1); }

// Light adds to what is behind it, matter hides it by a.
float4 OpeningGlow(float3 rgb) { return float4(max(0, rgb), 0); }
float4 OpeningMatter(float3 rgb, float a) { a = saturate(a); return float4(max(0, rgb) * a, a); }

float2 OpeningRotate(float2 v, float a)
{
    float s, c; sincos(a, s, c);
    return float2(c * v.x - s * v.y, s * v.x + c * v.y);
}

// Size in metres of one pixel at this place (per eye).
float OpeningPixelSize(float3 ws)
{
    float depth = max(0.05, -TransformWorldToView(ws).z);
    return 2.0 * depth / (abs(UNITY_MATRIX_P._m11) * _ScreenParams.y);
}

// Character of the 5 x 7 dot matrix, packed by DotFont.cs into 14 + 14 + 7 bits.
float TitleDot(float3 bits, float2 dot)
{
    if (dot.x < 0.0 || dot.x > 4.0 || dot.y < 0.0 || dot.y > 6.0) return 0.0;
    uint column = (uint)dot.x;
    uint pair = (uint)((column < 2 ? bits.x : column < 4 ? bits.y : bits.z) + 0.5);
    return (float)((pair >> ((column & 1) * 7 + (uint)dot.y)) & 1);
}

// q: position in dots, 0..5 to the right and 0..7 down. Sharp when large, bilinear when small.
float TitleCharacter(float3 bits, float2 q)
{
    float2 w = max(fwidth(q), 1e-3);
    q -= 0.5;
    float2 i = floor(q), f = saturate((q - i - 0.5) / min(w, 1.0) + 0.5);
    return lerp(lerp(TitleDot(bits, i), TitleDot(bits, i + float2(1, 0)), f.x),
                lerp(TitleDot(bits, i + float2(0, 1)), TitleDot(bits, i + 1.0), f.x), f.y);
}
#endif
