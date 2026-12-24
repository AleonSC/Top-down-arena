// What View.shader and Figures.shader share: the camera of the 3D view, and for each pixel the haze, the fade over the HUD and the hole in
// what's in front of you, as PvOut (Projection.cs) works them out without the graphics card.
#ifndef ARENA_VIEW
#define ARENA_VIEW
#include "UnityCG.cginc"
float4 _PvLens;   // the picture's middle (x, y) and the focal length, in pixels
float4 _PvShake;  // the screen shake (x, y), in pixels
float4 _PvHaze;   // the haze's colour
float4 _PvFar;    // where the haze starts, one over how far it goes on, how thick it gets
float4 _PvLow;    // the fade toward the bottom: one over its height, how far up it is still at its least
float4 _PvBody;   // you on the screen: your middle line's x, its foot and its top, the hole's clear radius
float4 _PvHole;   // one over how wide its soft edge is, how much of a wall is left in it
float4 _PvRun;    // on top of each corner's own look
float4 _PvTint;   // a hidden enemy over the wall: toward this colour, w: how far
float4 _PvGhost;  // and at this opacity (x)

struct Dot
{
    float4 pos : SV_POSITION;
    float4 color : TEXCOORD0;
    float4 look : TEXCOORD1;  // how much is gone: of all of it, toward the bottom of the screen; how far the hole opens; 1: light
    float3 at : TEXCOORD2;    // on the screen in pixels, times the distance; the distance
    #ifdef PV_ART
    float3 art : TEXCOORD3;   // where in the arena's sheet; 1: there is a picture (View.shader)
    #endif
};

/// How deep the depth buffer is at `level`: 0 its far end, 1 its near one.
float PvDeep(float level)
{
    #if defined(UNITY_REVERSED_Z)
    return level;
    #else
    return 1 - 2 * level;
    #endif
}

/// A corner in the camera's space (right, up, distance) onto the screen.
Dot PvDot(float3 c, float4 color, float4 look)
{
    Dot o;
    o.at = float3(_PvLens.xy * c.z + c.xy * _PvLens.z, c.z);
    o.pos = mul(UNITY_MATRIX_VP, float4(o.at.xy + _PvShake.xy * c.z, 0, c.z));  // (the pixel matrix; the card divides by the distance)
    o.color = color;
    o.look = look + _PvRun;
    #ifdef PV_ART
    o.art = 0;
    #endif
    return o;
}

/// Its colour times its opacity, and how much of what's under it that covers: light covers nothing.
float4 PvPixel(float4 color, float4 look, float3 at)
{
    float2 p = at.xy / at.z;
    float3 c = color.rgb;
    float a = color.a * (1 - look.x) * (1 - look.y * saturate((1 - p.y * _PvLow.x) / (1 - _PvLow.y)));
    float2 off = float2(p.x - _PvBody.x, max(0, max(_PvBody.y - p.y, p.y - _PvBody.z)));  // (from your middle line)
    a *= 1 - look.z * (1 - _PvHole.y) * (1 - smoothstep(0, 1, saturate((length(off) - _PvBody.w) * _PvHole.x)));
    float haze = saturate((at.z - _PvFar.x) * _PvFar.y) * _PvFar.z;
    c = lerp(c, _PvHaze.rgb, haze * (1 - look.w));
    a *= 1 - haze * look.w;
    c = lerp(c, _PvTint.rgb, _PvTint.w);
    a = saturate(a * _PvGhost.x);
    return float4(saturate(c) * a, a * (1 - look.w));
}
#endif
