// The camera views (3D) on the graphics card (Assets/Scripts/Game/Views/Projection/ProjectionGpu.cs): each corner goes through the camera
// here, and the rest is worked out for each pixel (View.cginc). What's laid over the picture and what adds light to it go in one draw: the
// colour comes out times its opacity, and light covers nothing. It is drawn far to near, over the solid models behind it: those are drawn first
// (Figures.shader), and hide it by the depth buffer where they are nearer. In Resources so a build keeps it.
// Tools/Preview/gpu.py draws with this same file.
Shader "Hidden/ArenaView"
{
    Properties { _PvTest ("Hidden by the models in front (4), or never (8)", Float) = 8 }
    CGINCLUDE
    #define PV_DISC
    #include "View.cginc"

    #ifdef PV_ART
    sampler2D _PvArt;  // the arena's own pictures (Views/Arena/ArenaKit.cs)
    sampler2D _PvArtBumps;  // their relief: which way each place faces (red right, green up), and how bright a hard moon leaves it (blue; a half: as it is)
    float4 _PvArtCut;  // x: how far under a cut-out how much of it there is; y, z: its contrast (ArenaKit.cs, ArTheme.Deep, Gain)

    #endif

    /// Three numbers 0..1 packed in one (ArenaKit.cs, ArPack).
    float3 PvThree(float v)
    {
        float r = floor(v / 65536), g = floor((v - r * 65536) / 256);
        return float3(r, g, v - r * 65536 - g * 256) / 255;
    }

    struct Corner
    {
        float4 place : POSITION;   // unity_ObjectToWorld takes it to the camera's space: right, up, distance
        float4 color : COLOR;
        float4 look : TEXCOORD0;   // (Dot's; w: its level in the depth buffer, 2 more if it's light, 4 more if there's a picture on it, 8 if it's a disc)
        float4 art : TEXCOORD2;    // a disc's (Round), or where in the sheet; left of 0: paint, how much of it there is; under 0: a cut-out. The lamps' light on it; where it comes from (0: no relief)
    };

    Dot Vert(Corner v)
    {
        float w = v.look.w, disc = step(7.5, w);
        w -= 8 * disc;
        #ifdef PV_ART
        float on = step(3.5, w);
        w -= 4 * on;
        #endif
        float light = step(1.5, w), level = w - 2 * light;
        Dot o = PvDot(mul(unity_ObjectToWorld, float4(v.place.xyz, 1)).xyz, v.color, float4(v.look.xyz, light));
        o.pos.z = PvDeep(level) * o.pos.w;
        o.disc = v.art * disc;
        #ifdef PV_ART
        o.art = float3(v.art.xy * on, on);
        float bumps = on * step(0.5, v.art.w);
        o.lamp = float4(PvThree(v.art.z), 1) * bumps;
        o.lamp.rgb *= o.lamp.rgb;  // (packed as their roots: finer where it's dark)
        o.way = (PvThree(max(0, v.art.w - 1)) * 2 - 1) * bumps;
        #endif
        return o;
    }

    Texture2D<float4> _GmPose;  // 512 texels a row: the frame's poses, then each wall piece's twelve numbers (Views/Arena/ArenaStill.cs)
    float4 _PvStill;  // where those start, how far the arena's lights are up, -1: the camera's space is the arena's mirror image, the time (-1: Reduced effects, pictures stand still)
    float4 _PvStillX, _PvStillY, _PvStillRight;  // across a strip along x, along y, and a standing one

    struct StillCorner
    {
        float4 place : POSITION;  // in the arena (unity_ObjectToWorld takes it to the camera's space)
        float3 flow : NORMAL;     // a picture that runs along: how far into its stretch of the sheet it starts, how long that is (0: it's still), how much a second
        float4 color : COLOR;
        float4 look : TEXCOORD0;  // its piece; 0 as it is, 1 light, 2 lit, 3 a halo, 4 a strip, 5 this frame's light; 1: there's a picture on it
        float4 turn : TEXCOORD1;  // which way it faces and how far out that is (0: seen from both sides); a strip's way across (standing, x, y) and how far; a halo's place round its middle; which of its piece's four strengths a light has, and how much of it
        float4 art : TEXCOORD2;   // (Corner's)
    };

    /// The walls kept on the card (ArenaStill.cs), as ArPutPiece, ArPutWire, ArPut and ArHalo have them, and the light on them (PvWallLight, PvLidLight).
    Dot VertStill(StillCorner v)
    {
        int at = (int)(_PvStill.x + 3 * v.look.x + 0.5);
        float4 look = _GmPose.Load(int3(at & 511, at >> 9, 0));
        float kind = v.look.y, up = _PvStill.y;
        bool halo = kind > 2.5 && kind < 3.5, shone = kind > 4.5, light = halo || shone || kind > 0.5 && kind < 1.5;
        float3 p = v.place.xyz;
        if (kind > 3.5 && !shone)
            p += (v.turn.x < 0.5 ? _PvStillRight.xyz : v.turn.x < 1.5 ? _PvStillX.xyz : _PvStillY.xyz) * v.turn.y;
        float3 c = mul(unity_ObjectToWorld, float4(p, 1)).xyz;
        if (halo)
            c.xy += v.turn.xy;
        float k = halo || shone || kind < 0.5 ? 1 : light ? up : 0.2 + 0.8 * up;
        float4 color = float4(v.color.rgb * k, v.color.a * (halo ? up : 1));
        if (shone)
        {
            int l = at + 1;
            float4 strong = _GmPose.Load(int3((l + 1) & 511, (l + 1) >> 9, 0));
            color = float4(_GmPose.Load(int3(l & 511, l >> 9, 0)).rgb, dot(strong, float4(v.turn.x == float4(0, 1, 2, 3))) * v.turn.y);
        }
        Dot o = PvDot(c, color, float4(look.xyz, light ? 1 : 0));
        o.pos.z = PvDeep(look.w) * o.pos.w;
        if (kind < 2.5 && dot(v.turn.xyz, v.turn.xyz) > 0 && (v.turn.w - dot(v.turn.xyz, float3(_PvWorldX.w, _PvWorldY.w, _PvWorldZ.w))) * _PvStill.z <= 0)
            o.pos = float4(0, 0, 0, 1);  // (its back: all its corners in one place)
        #ifdef PV_ART
        float on = v.look.z, bumps = on * step(0.5, v.art.w);
        if (v.flow.y > 0 && _PvStill.w >= 0)
        {
            float along = v.flow.x + _PvStill.w * v.flow.z;
            v.art.x += along - floor(along / v.flow.y) * v.flow.y - v.flow.x;
        }
        o.art = float3(v.art.xy * on, on);
        o.lamp = float4(PvThree(v.art.z), 1) * bumps;
        o.lamp.rgb *= o.lamp.rgb * k;
        o.way = (PvThree(max(0, v.art.w - 1)) * 2 - 1) * bumps;
        #endif
        return o;
    }

    /// A shot's ball: light at its upper left and dark at its far rim (RlOrbShade, ReliefShots.cs); p from its middle, its rim at 1.
    float3 Ball(float3 c, float2 p)
    {
        const float2 lit = float2(-0.32, -0.38);
        float2 to = p - lit;
        float a = max(1e-6, dot(to, to)), b = dot(lit, to), far1 = (sqrt(max(0, b * b - a * (dot(lit, lit) - 1))) - b) / a;  // (how many times as far the rim is)
        float2 rim = lit + to * far1;
        return lerp(lerp(c, 1, 0.35), min(1, c * (0.86 - 0.26 * dot(rim, float2(0.64, 0.77)))), saturate(1 / max(1e-3, far1)));
    }

    /// A disc (CardDiscs.cs), p from its middle with its rim at 1, `wide`: how much further out the next pixel is. how.x under 1: it fades to how.y of itself that far out, then to nothing at its
    /// rim; 1: to how.y at its rim; 2: a shot's ball, light at its upper left and dark at its far rim (RlOrbShade, ReliefShots.cs);
    /// 3: a light on the floor, as strong as LightFall has it at FloorRings (LightingLook.cs).
    float4 Round(float4 c, float2 p, float2 how, float wide)
    {
        float d = length(p), edge = saturate((1 - d) / max(1e-5, wide) + 0.5);
        if (how.x > 2.5)
            c.a *= d < 0.16 ? lerp(1, 0.7056, d / 0.16) : d < 0.42 ? lerp(0.7056, 0.3364, (d - 0.16) / 0.26) : 0.3364 * saturate((1 - d) / 0.58);
        else if (how.x > 1.5)
        {
            c.rgb = Ball(c.rgb, p);
            c.a *= edge;
        }
        else if (how.x > 0.99)
            c.a *= lerp(1, how.y, min(1, d)) * edge;
        else
            c.a *= d < how.x ? lerp(1, how.y, d / how.x) : how.y * saturate((1 - d) / (1 - how.x));
        return c;
    }

    /// `c` laid over what's there, as much of it as `much`.
    void Lay(inout float4 on, float3 c, float much)
    {
        float a = much + on.a * (1 - much);
        on.rgb = (c * much + on.rgb * on.a * (1 - much)) / max(1e-4, a);
        on.a = a;
    }

    /// How much of a pixel `d` from its middle a disc of radius r covers; wide: how much further out the next pixel is.
    float Within(float d, float r, float wide) { return saturate((r - d) / max(1e-5, wide) + 0.5); }

    /// A solid box as RlRaise has one (Relief.cs): its sides, then its lid. o + t * d: the pixel's line in the box's own axes (z up), from its middle; `half0`: its half
    /// sizes; `sun`: where the light is, along its two sides.
    void Box(inout float4 on, float3 o, float3 d, float3 half0, float2 sun, float3 side, float3 lid, float px)
    {
        float3 n0 = float3(0, d.z, -d.y), n1 = float3(-d.z, 0, d.x), n2 = float3(d.y, -d.x, 0);  // (its outline is three bands across the line)
        float3 len = max(1e-4, float3(length(n0), length(n1), length(n2)));
        float3 off = (abs(float3(dot(o, n0), dot(o, n1), dot(o, n2))) - float3(dot(half0, abs(n0)), dot(half0, abs(n1)), dot(half0, abs(n2)))) / len;
        float much = saturate(0.5 - max(off.x, max(off.y, off.z)) / px);
        float2 at = (-half0.xy * sign(d.xy) - o.xy) / (abs(d.xy) < 1e-4 ? 1e-4 : d.xy);  // (where the line meets the two sides that face you)
        float first = step(at.y, at.x), s = 0.66 - 0.24 * (first > 0.5 ? sun.x * sign(d.x) : sun.y * sign(d.y));
        float up = saturate((o.z + max(at.x, at.y) * d.z) / (2 * half0.z) + 0.5);
        Lay(on, lerp(min(1, side * s * 0.62), min(1, side * s), up), much);
        float down = min(d.z, -0.05);
        float2 top = half0.xy - abs(o.xy + d.xy * (half0.z - o.z) / down);
        Lay(on, lid, min(much, saturate(0.5 - min(top.x, top.y) * down / px)));
    }

    /// A whole shot on one square (PvShotCard, CardDiscs.cs), p from its middle, r its ball: a boss's its violet glow, the spinning spikes (a plate with a rail along each
    /// side, `turn`ed), the ball, its dark core; an enemy's (turn under 0) its glow, ball and white heart.
    float4 Shot(float3 c, float2 p, float r, float turn, float3 at, float px, float wide)
    {
        const float3 glow = float3(0.85, 0.3, 1);  // (BossShotGlow, WorldShots.cs)
        bool boss = turn >= 0;
        float d0 = length(p);
        float4 on = float4(boss ? glow : c, 0.3 * Within(d0, r + (boss ? 5 : 2.5), wide));
        if (boss)
        {
            float3 right = float3(_PvWorldX.x, _PvWorldY.x, _PvWorldZ.x), up = float3(_PvWorldX.y, _PvWorldY.y, _PvWorldZ.y), ahead = float3(_PvWorldX.z, _PvWorldY.z, _PvWorldZ.z);
            float2 v = (at.xy / at.z - _PvLens.xy) / _PvLens.z, x, y, toMe = -normalize(ahead.xy + float2(0, 1e-5));
            float3 o = right * p.x - up * p.y, d = normalize(right * v.x + up * v.y + ahead);
            float2 sun = normalize(right.xy * -0.75 + toMe * 0.45);  // (rlL)
            sincos(turn + 0.7853982, x.y, x.x);
            y = float2(-x.y, x.x);
            o = float3(dot(o.xy, x), dot(o.xy, y), o.z);
            d = float3(dot(d.xy, x), dot(d.xy, y), d.z);
            sun = float2(dot(sun, x), dot(sun, y));
            float a = (r + 4) * 0.7071068, h = (r + 4) / 6, rail = h + 0.65;
            float3 plate = glow * 0.82;
            Box(on, o, d, float3(a, a, h), sun, plate, h * 2 > 0.4 * max(3, r) ? min(1, plate * 1.12 + float3(0.05, 0.05, 0.055)) : plate, px);
            Box(on, o - float3(0, a, rail), d, float3(a, 1.25, 0.6), sun, glow, glow, px);
            Box(on, o - float3(-a, 0, rail), d, float3(1.25, a, 0.6), sun, glow, glow, px);
            Box(on, o - float3(0, -a, rail), d, float3(a, 1.25, 0.6), sun, glow, glow, px);
            Box(on, o - float3(a, 0, rail), d, float3(1.25, a, 0.6), sun, glow, glow, px);
        }
        Lay(on, Ball(c, p / r), Within(d0, r, wide));
        Lay(on, boss ? float3(0.08, 0, 0.12) : 1, boss ? Within(d0, r * 0.5, wide) : 0.9 * Within(d0, r * 0.45, wide));
        return on;
    }

    /// An orb of a boss's ring on one square (PvOrbCard), d from its middle with its ball's rim at 1: a faint glow out to `glow`, the ball, its hot rim, its dark core.
    float4 Orb(float3 c, float d, float glow, float3 rim, float wide)
    {
        float4 on = float4(c, 0.16 * Within(d, glow, wide));
        Lay(on, c, Within(d, 1, wide));
        Lay(on, rim, Within(d, 0.87, wide));
        Lay(on, c, Within(d, 0.57, wide));
        Lay(on, float3(0.12, 0.05, 0.01), 0.9 * Within(d, 0.4, wide));
        return on;
    }

    /// A flat ring (PvBand, CardDiscs.cs), d from its middle with its outer rim at 1, its inner at `inner`; how: how strong it is at the inner rim (2 and up: at the outer, less 2), the other being 1.
    float4 Band(float4 c, float d, float inner, float how, float wide)
    {
        float2 rims = how > 1.5 ? float2(1, how - 2) : float2(how, 1);
        c.a *= lerp(rims.x, rims.y, saturate((d - inner) / max(1e-4, 1 - inner))) * max(0, Within(d, 1, wide) - (inner > 0 ? Within(d, inner, wide) : 0));
        return c;
    }

    /// A body's shadow (PvBodyShadow, CastShadows.cs), p from the oval's middle with its rim at 1: dark under the feet, 0.42 of 0.62 as dark at 0.643 (0.72 / 1.12) of the way out, then to nothing.
    float4 BodyShadow(float4 c, float2 p)
    {
        const float ring = 0.642857, part = 0.677419;
        const float2 feet = float2(-0.391156, 0);  // (0.3 of its length behind the middle: 0.69 / 1.764 of a radius)
        float2 to = p - feet;
        float a = max(1e-6, dot(to, to)), b = dot(feet, to), far1 = (sqrt(max(0, b * b - a * (dot(feet, feet) - ring * ring))) - b) / a, d = length(p);
        c.a *= d < ring ? lerp(1, part, saturate(1 / max(1e-3, far1))) : part * saturate((1 - d) / (1 - ring));
        return c;
    }

    /// A hexagon (PvHex, CardDiscs.cs), its corners at 1, the first to the right: filled, a thin line along its edge, halfway to white, `much` strong.
    float4 Hex(float4 c, float2 p, float much, float wide)
    {
        const float flat0 = 0.8660254, line0 = 0.5 / 28;
        p = abs(p);
        float d = max(p.y, p.x * flat0 + p.y * 0.5);
        c.a *= Within(d, flat0, wide);
        Lay(c, lerp(c.rgb, 1, 0.5), much * (Within(d, flat0 + line0, wide) - Within(d, flat0 - line0, wide)));
        return c;
    }

    /// A puff (PvPuff), p from its middle (up: y over 0) with its edge at 1: its body, and the lit top of it over that, each thick out to 0.6 and then to nothing.
    float4 Puff(float4 c, float2 p)
    {
        float a = length(p), b = length(p - float2(-0.16, 0.3)) / 0.62;
        float4 on = float4(c.rgb * 0.82, min(1, c.a * 1.25) * (a < 0.6 ? lerp(1, 0.72, a / 0.6) : 0.72 * saturate((1 - a) / 0.4)));
        Lay(on, lerp(c.rgb, 1, 0.3), c.a * 0.6 * (b < 0.6 ? lerp(1, 0.72, b / 0.6) : 0.72 * saturate((1 - b) / 0.4)));
        return on;
    }

    /// A solid ball (PvBall), p from its middle with its rim at 1: light at its upper left, its own colour at its upper rim, dark at its lower.
    float4 Solid(float4 c, float2 p, float wide)
    {
        const float2 lit = float2(-0.28, 0.32);
        float2 to = p - lit;
        float a = max(1e-6, dot(to, to)), b = dot(lit, to), far1 = (sqrt(max(0, b * b - a * (dot(lit, lit) - 1))) - b) / a;
        c.a *= Within(length(p), 1, wide);
        c.rgb = lerp(lerp(c.rgb, 1, 0.35), c.rgb * lerp(0.6, 1, smoothstep(-0.3, 0.3, lit.y + to.y * far1)), saturate(1 / max(1e-3, far1)));
        return c;
    }

    /// An oval of a skull, `at` its middle, `r` its half sizes: from `c` there to `rim`, much there and at its rim.
    void Oval(inout float4 on, float2 p, float2 at, float2 r, float3 c, float3 rim, float2 much, float wide)
    {
        float d = length((p - at) / r);
        Lay(on, lerp(c, rim, min(1, d)), lerp(much.x, much.y, min(1, d)) * Within(d, 1, wide / min(r.x, r.y)));
    }

    /// A skull of gas (PvSkull; VnSkull, DpsSoldierFx.cs, has the same ovals), its jaw `open`.
    float4 Skull(float4 c, float2 p, float open, float wide)
    {
        const float3 green = float3(0.56, 0.94, 0.35), dark = float3(0.07, 0.2, 0.07);  // (VenomGreen, VenomDark: PoisonDartLook.cs; c: VenomLime)
        float3 bone = lerp(c.rgb, 1, 0.35);
        float a = c.a;
        float2 q = float2(abs(p.x), p.y), all = float2(a, a);
        float4 on = float4(c.rgb, 0);
        Oval(on, p, float2(0, 0.2), float2(1.16, 1.06), dark, dark, float2(0.5, 0.2) * a, wide);
        Oval(on, p, float2(0, -0.95 - 0.3 * open), float2(0.52, 0.34), green, green, all, wide);
        Oval(on, p, float2(0, -0.62), float2(0.6, 0.34), bone, green, all, wide);
        Oval(on, p, float2(0, 0.2), float2(1.02, 0.92), bone, green, all, wide);
        Oval(on, q, float2(0.41, 0.02), float2(0.29, 0.33), dark, dark, all, wide);
        Oval(on, p, float2(0, -0.38), float2(0.11, 0.16), dark, dark, all, wide);
        Oval(on, q, float2(0.41, 0), float2(0.1, 0.12), c.rgb, green, float2(a, 0), wide);
        Oval(on, p, float2(0, -0.8), float2(0.045, 0.17), dark, dark, all, wide);
        Oval(on, q, float2(0.26, -0.8), float2(0.045, 0.17), dark, dark, all, wide);
        return on;
    }

    /// A disc (PvFade) going to nothing at its rim, d from its middle, and its colour to `to`'s (three numbers 0..31 in one).
    float4 Fade(float4 c, float d, float to)
    {
        to = floor(to + 0.5);
        float r = floor(to / 1024), g = floor((to - r * 1024) / 32);
        d = min(1, d);
        return float4(lerp(c.rgb, float3(r, g, to - r * 1024 - g * 32) / 31, d), c.a * (1 - d));
    }

    float4 Frag(Dot i) : SV_Target
    {
        float2 spot = i.at.xy / i.at.z;
        float px = length(ddx(spot)) * i.at.z / _PvLens.z, wide = fwidth(length(i.disc.xy));  // (a pixel's size there; out here, as no branch may ask its neighbours)
        [branch] if (i.disc.z > 999)
            i.color = Orb(i.color.rgb, length(i.disc.xy), i.disc.z - 1000, PvThree(i.disc.w), wide);
        else if (i.disc.z > 3.9)
            i.color = Shot(i.color.rgb, i.disc.xy, i.disc.z - 4, i.disc.w, i.at, px, wide);
        else if (i.disc.z > 0)
            i.color = Round(i.color, i.disc.xy, i.disc.zw, wide);
        else if (i.disc.z < -8.5)
            i.color = Fade(i.color, length(i.disc.xy), i.disc.w);
        else if (i.disc.z < -6.9)
            i.color = Skull(i.color, i.disc.xy, (-7 - i.disc.z) / 0.9, wide);
        else if (i.disc.z < -6)
            i.color = Solid(i.color, i.disc.xy, wide);
        else if (i.disc.z < -5.2)
            i.color = Puff(i.color, i.disc.xy);
        else if (i.disc.z < -3.5)
            i.color = Hex(i.color, i.disc.xy, -4 - i.disc.z, wide);
        else if (i.disc.z < -2.5)
            i.color = BodyShadow(i.color, i.disc.xy);
        else if (i.disc.z < -0.5)
            i.color = Band(i.color, length(i.disc.xy), -1 - i.disc.z, i.disc.w, wide);
        #ifdef PV_ART
        float2 at = abs(i.art.xy);
        float4 art = tex2D(_PvArt, at), much = tex2D(_PvArt, at - float2(0, _PvArtCut.x));
        float paint = step(i.art.x, 0), cut = step(i.art.y, 0);
        float3 bumps = tex2D(_PvArtBumps, at).rgb * (255.0 / 128), face = float3(bumps.xy - 1, 0);
        face.z = sqrt(saturate(1 - dot(face, face)));
        i.color.rgb = i.color.rgb * lerp(1, bumps.z * bumps.z, i.lamp.w) + i.lamp.rgb * (0.12 + 0.88 * max(0, dot(face, i.way)));  // (the moon twice over: its shadows deep, as in the mockups; the lamps as ArLightNow has them, ArenaLay.cs)
        i.color.rgb *= lerp(1, art.rgb * 2, i.art.z * (1 - paint));  // (twice: its corners' light can be over what it was made in)
        i.color.rgb = lerp(i.color.rgb, pow(max(0.0001, i.color.rgb), _PvArtCut.y) * _PvArtCut.z, i.art.z);  // (the mockups' film look: dark places deeper, colours fuller)
        i.color.a *= lerp(1, art.g, i.art.z * paint) * lerp(1, much.g, i.art.z * cut);
        #endif
        return PvPixel(i.color, i.look, i.at);
    }
    ENDCG
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Cull Off ZWrite Off ZTest [_PvTest]
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_local _ PV_ART
            ENDCG
        }
        Pass  // the walls kept on the card
        {
            CGPROGRAM
            #pragma target 3.5
            #pragma vertex VertStill
            #pragma fragment Frag
            #pragma multi_compile_local _ PV_ART
            ENDCG
        }
    }
    Fallback Off
}
