#ifndef MASACHAN_STUDIO_MARK_INCLUDED
#define MASACHAN_STUDIO_MARK_INCLUDED
#include "Opening.hlsl"

float4 _MarkState; // stage 1..24, turns of the pen, (see the shaders)
float4 _MarkView;  // yaw, width in metres, metres between stages, height of the middle

// From the plane of the drawing (1 wide) and a depth in metres to the room.
float3 MarkPlace(float2 p, float depth)
{
    float3 q = float3(p * _MarkView.y, depth);
    q.z -= 0.18; // turns around the middle of its depth
    q.xz = OpeningRotate(q.xz, -_MarkView.x);
    q.z += 0.18;
    return TransformObjectToWorld(q + float3(0, _MarkView.w, 0));
}

float3 MarkRibbon(float3 a, float3 b, float side, float width, out float2 profile)
{
    // one pixel of feather on each side
    float px = OpeningPixelSize(a), core = max(width, px), total = core + 2.0 * px;
    float3 toCam = normalize(GetCameraPositionWS() - a), n = cross(b - a, toCam);
    n *= rsqrt(max(dot(n, n), 1e-14));
    profile = float2(side * total * 0.5 / px, core * 0.5 / px);
    return a + n * (side * total * 0.5);
}

float MarkInk(float2 profile) { return saturate(profile.y + 0.5 - abs(profile.x)); }
#endif
