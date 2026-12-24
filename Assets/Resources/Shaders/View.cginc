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
float4 _PvHole;   // one over how wide its soft edge is, how much of a wall is left in it; the time; how it opens: 0 softly, 1 in blocks, 2 in rows, 3 to a hologram
float4 _PvWorldX; // from the camera's space (right, up, distance, 1) to the arena's x, y and height
float4 _PvWorldY;
float4 _PvWorldZ;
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

float PvDice(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

/// A wall glitching open round you: `near` 1 over you, 0 past the hole's edge; side: left of you -1, right 1.
void PvGlitch(inout float3 c, inout float a, float near, float side, float3 w, float light)
{
    const float3 cyan = float3(0.373, 0.941, 1), pink = float3(1, 0.22, 0.72);
    float t = _PvHole.z, top = step(71, w.z), u = lerp(w.x + w.y, w.x, top), v = lerp(w.z, w.y, top);
    if (_PvHole.w < 1.5)  // blocks of it drop out
    {
        float2 cell = floor(float2(u / 9, v / 8)) + top * 500;
        float h = PvDice(cell), beat = floor(t * 6 + h * 6), now = PvDice(cell + beat * 3.7), at = 0.1 + saturate(h + (now - 0.5) * 0.3) * 0.7;
        float gone = step(at, near), rim = step(at - 0.13, near) * (1 - gone), crumb = gone * step(0.9, now) * (1 - step(0.86, near));
        c = lerp(c, lerp(cyan, pink, step(0.6, now)), (rim * 0.55 + crumb) * (1 - light));
        a *= lerp(1, lerp(0.05, 0.6, crumb), gone) * (1 - gone * light);
    }
    else if (_PvHole.w < 2.5)  // its rows tear apart
    {
        float row = floor(v / 4.5) + top * 500, beat = floor(t * 9 + PvDice(float2(row, 3)) * 3), h = PvDice(float2(row, beat)), at = 0.16 + h * 0.62;
        float gone = step(at, near), rim = step(at - 0.16, near) * (1 - gone), stray = gone * step(0.88, PvDice(float2(row, beat + 5))) * (1 - step(0.93, near));
        c = lerp(c, lerp(cyan, pink, step(0, side)), (rim * 0.75 + stray) * (1 - light));
        a *= lerp(1, lerp(0.04, 0.45, stray), gone) * (1 - gone * light);
    }
    else  // it loses its picture: a hologram you see through
    {
        float2 cell = floor(float2(u / 18, v / 12)) + top * 500;
        float h = PvDice(cell), beat = floor(t * 5 + h * 5), now = PvDice(cell + beat * 3.7), at = 0.1 + saturate(h + (now - 0.5) * 0.25) * 0.5;
        float gone = step(at, near), rim = step(at - 0.12, near) * (1 - gone), clear = lerp(1, 0.6, step(0.98, near));
        float scan = step(frac((v - t * 9 * (1 - top)) / 6), 0.26) * (1 - top), mesh = step(frac(u / 36 + 0.02), 0.035) + top * step(frac(v / 36 + 0.02), 0.035);
        float edge = (1 - top) * (step(69.4, w.z) + step(w.z, 1.6) * 0.6), tear = (1 - top) * step(0.93, PvDice(float2(floor(v / 6), floor(t * 7))));
        float ink = saturate(scan * 0.3 + mesh * 0.25 + edge * 0.8 + tear * 0.35);
        float3 holo = lerp(float3(0.03, 0.07, 0.1), lerp(cyan, pink, tear * step(0.5, now)), saturate(ink * 1.6));
        c = lerp(lerp(c, cyan, rim * 0.5 * (1 - light)), holo, gone);
        a *= lerp(1, (0.2 + ink * 0.55) * clear, gone) * (1 - gone * light);
    }
}

/// Its colour times its opacity, and how much of what's under it that covers: light covers nothing.
float4 PvPixel(float4 color, float4 look, float3 at)
{
    float2 p = at.xy / at.z;
    float3 c = color.rgb;
    float a = color.a * (1 - look.x) * (1 - look.y * saturate((1 - p.y * _PvLow.x) / (1 - _PvLow.y)));
    float2 off = float2(p.x - _PvBody.x, max(0, max(_PvBody.y - p.y, p.y - _PvBody.z)));  // (from your middle line)
    float near = look.z * (1 - smoothstep(0, 1, saturate((length(off) - _PvBody.w) * _PvHole.x)));
    if (_PvHole.w < 0.5)
        a *= 1 - (1 - _PvHole.y) * near;
    else if (near > 0)
    {
        float4 v = float4((p - _PvLens.xy) / _PvLens.z * at.z, at.z, 1);
        PvGlitch(c, a, near, off.x, float3(dot(_PvWorldX, v), dot(_PvWorldY, v), dot(_PvWorldZ, v)), look.w);
    }
    float haze = saturate((at.z - _PvFar.x) * _PvFar.y) * _PvFar.z;
    c = lerp(c, _PvHaze.rgb, haze * (1 - look.w));
    a *= 1 - haze * look.w;
    c = lerp(c, _PvTint.rgb, _PvTint.w);
    a = saturate(a * _PvGhost.x);
    return float4(saturate(c) * a, a * (1 - look.w));
}
#endif
