using UnityEngine;

namespace Arena
{
    /// Pits (Core/Pits.cs) on the floor, all boxes (round pits retired, Dec 3), drawn as real holes (owner, Dec 3: "pits need to feel pitty"): a stone ledge and a thin dim
    /// gold lip bending with the floor (`FloorWarp`), shaded shaft walls falling away to a dark floor far below, and parallax: the
    /// bottom sits `PitSink` of the floor's size and slides `PitParallax` of the pit's offset from the screen's middle, so the walls on
    /// the far side show as the camera moves (`PitBottom`). Dust motes sink down the shaft; anything over the void (a dashing player,
    /// a hovering boss, a shot) throws its shadow on the bottom. Drawn over the floor and under the fog veil and the walls; a pit in a
    /// room you haven't seen stays hidden. FxKind.PitFall: the body falling away into the shaft, then (a player) dropping back in
    /// from above on safe ground. In the 3D view a pit is a real shaft and the bodies fall themselves (Views/ThreeD/ThreeDPits.cs, ThreeDFalls.cs).
    /// `TickPitWindSound`: the wind up out of a pit near you (PitSoundBank.cs).
    public partial class ArenaApp
    {
        static readonly Rgba PitGold = Rgba.Gold, PitVoid = new Rgba(0.005f, 0.005f, 0.012f);
        static readonly Rgba PitStone = new Rgba(0.25f, 0.28f, 0.36f), PitStoneHi = new Rgba(0.55f, 0.6f, 0.72f);
        static readonly Rgba PitWallLit = new Rgba(0.3f, 0.34f, 0.46f), PitWallDark = new Rgba(0.05f, 0.055f, 0.085f);
        static readonly Rgba PitFloor = new Rgba(0.018f, 0.021f, 0.036f), PitGridInk = new Rgba(0.4f, 0.55f, 0.85f);
        const float PitSink = 0.6f;       // the bottom's size, of the lip's
        const float PitParallax = 0.12f;  // the bottom's slide, of the pit's offset from the screen's middle
        const int PitBands = 6;           // shading steps down each wall
        static readonly V2 PitLight = new V2(-0.37f, -0.93f);  // toward the light (world: up and a little left)

        /// A pit's bottom: where a point over the void at the lip's level shows down on the floor far below (`at` the bottom's middle).
        struct PitDepth
        {
            public V2 C, At;
            public V2 Of(V2 lip) => At + (lip - C) * PitSink;
        }

        PitDepth PitBottom(Solid s)
        {
            V2 shift = (s.Pos - camFocus) * PitParallax;  // (pits are boxes: round ones are retired, CellLayouts.SquarePit)
            float mx = Mathf.Max(0f, s.HW * (1f - PitSink) - 1f), my = Mathf.Max(0f, s.HH * (1f - PitSink) - 1f);
            shift = new V2(Mathf.Clamp(shift.X, -mx, mx), Mathf.Clamp(shift.Y, -my, my));
            return new PitDepth { C = s.Pos, At = s.Pos + shift };
        }

        /// A point on the lip `d` of the way down the shaft (0 the lip, bent with the floor; 1 the bottom).
        V2 PitDown(PitDepth pd, V2 lip, float d) => TW(lip) + (pd.Of(lip) - TW(lip)) * d;

        void DrawPits(float t)
        {
            var pits = game.ActivePits;
            WallView();  // (this frame's view box)
            SyncPitGroups(pits);
            foreach (var g in pitGroups)
            {
                bool seen = false;
                foreach (int m in g.Pits)
                    seen |= !game.FogHidesStill(pits[m].Pos);
                if (!seen)
                    continue;
                var b = g.Box;
                if (!WallSeen(b.Pos.X - b.HW - 200f, b.Pos.Y - b.HH - 200f, b.Pos.X + b.HW + 200f, b.Pos.Y + b.HH + 200f))
                    continue;  // (off screen, with room for the bottom's parallax: WallView's box, DrawRoomsFloor)
                if (Pv3D)
                {
                    TdPit(g, t);  // (a real one: Views/ThreeD/ThreeDPits.cs)
                    continue;
                }
                var pd = PitBottom(b);
                if (g.Pits.Length == 1)
                {
                    DrawBoxPit(b, pd);
                    DrawPitDepths(b, pd, t, null);
                    DrawBoxLip(b);
                    continue;
                }
                DrawGroupPit(g, pd);
                foreach (int m in g.Pits)
                    DrawPitDepths(pits[m], pd, t, g);
                DrawGroupLip(g);
            }
        }

        /// A wall's shade from its inward face: lit facing the light, dark away from it; darker band by band down the shaft.
        static Rgba PitWallShade(V2 face, int band)
        {
            float lit = 0.5f + 0.5f * (face.X * PitLight.X + face.Y * PitLight.Y);
            float down = (band + 0.5f) / PitBands;
            return PitWallDark.Mix(PitWallLit, lit).Mix(PitVoid, Mathf.Pow(down, 0.9f) * 0.9f);
        }

        void DrawBoxPit(Solid s, PitDepth pd)
        {
            float x0 = s.Pos.X - s.HW, y0 = s.Pos.Y - s.HH, x1 = s.Pos.X + s.HW, y1 = s.Pos.Y + s.HH;
            // the bottom, far below, with the floor's grid on it
            V2 b0 = pd.Of(new V2(x0, y0)), b1 = pd.Of(new V2(x1, y1));
            Quad(b0, new V2(b1.X, b0.Y), b1, new V2(b0.X, b1.Y), PitFloor);
            float sq = game.FloorGridAt(s.Pos, out V2 go);
            for (float x = go.X + Mathf.Ceil((x0 - go.X) / sq - 0.001f) * sq; x <= x1 + 0.5f; x += sq)
                Line(pd.Of(new V2(x, y0)), pd.Of(new V2(x, y1)), 1f, PitGridInk.WithAlpha(0.09f));
            for (float y = go.Y + Mathf.Ceil((y0 - go.Y) / sq - 0.001f) * sq; y <= y1 + 0.5f; y += sq)
                Line(pd.Of(new V2(x0, y)), pd.Of(new V2(x1, y)), 1f, PitGridInk.WithAlpha(0.09f));
            // the four walls, cut along the lip so they bend with the floor, shaded band by band
            var corners = new[] { new V2(x0, y0), new V2(x1, y0), new V2(x1, y1), new V2(x0, y1) };
            var faces = new[] { new V2(0f, 1f), new V2(-1f, 0f), new V2(0f, -1f), new V2(1f, 0f) };  // (inward: north wall faces south...)
            for (int side = 0; side < 4; side++)
            {
                V2 a = corners[side], b = corners[(side + 1) % 4];
                int n = Mathf.Max(1, Mathf.CeilToInt((b - a).Length / 25f));
                for (int k = 0; k < PitBands; k++)
                {
                    float d0 = (float)k / PitBands, d1 = (float)(k + 1) / PitBands;
                    var col = PitWallShade(faces[side], k);
                    for (int i = 0; i < n; i++)
                    {
                        V2 p = a + (b - a) * ((float)i / n), q = a + (b - a) * ((float)(i + 1) / n);
                        Quad(PitDown(pd, p, d0), PitDown(pd, q, d0), PitDown(pd, q, d1), PitDown(pd, p, d1), col);
                    }
                }
                // the floor's lines carry on down the wall
                bool alongX = side % 2 == 0;
                float from = alongX ? Mathf.Min(a.X, b.X) : Mathf.Min(a.Y, b.Y), to = alongX ? Mathf.Max(a.X, b.X) : Mathf.Max(a.Y, b.Y);
                float o = alongX ? go.X : go.Y;
                for (float u = o + Mathf.Ceil((from - o) / sq - 0.001f) * sq; u <= to + 0.5f; u += sq)
                {
                    V2 lip = alongX ? new V2(u, a.Y) : new V2(a.X, u);
                    Line(TW(lip), pd.Of(lip), 1f, PitGridInk.WithAlpha(0.1f));
                }
            }
        }

        /// Down the shaft: dust motes sinking, and the shadows of whatever is over the void, cast on the bottom.
        void DrawPitDepths(Solid s, PitDepth pd, float t, PitGroup g)
        {
            uint seed = (uint)(s.Pos.X * 7f + s.Pos.Y * 13f);
            int motes = Mathf.Clamp((int)((s.HW + s.HH) / 30f), 5, 14);
            for (int i = 0; i < motes; i++)
            {
                float h1 = Hash01(seed + (uint)i * 3u), h2 = Hash01(seed + (uint)i * 3u + 1u), h3 = Hash01(seed + (uint)i * 3u + 2u);
                V2 lip = s.Pos + new V2((h1 * 2f - 1f) * s.HW * 0.95f, (h2 * 2f - 1f) * s.HH * 0.95f);
                float d = (t * 0.12f + h3) % 1f;
                if (g != null && !g.Rect && !InHole(g, pd.Of(lip), 0f))
                    continue;  // (its fall would show past the hole's edge)
                Circle(PitDown(pd, lip, d), 1.5f * (1f - d * 0.6f), PitStoneHi.WithAlpha(0.35f * Mathf.Sin(d * Mathf.PI)), 6);
            }
            var shade = new Rgba(0f, 0f, 0f, 0.6f);
            foreach (var p in game.Players.Values)
                if (!p.Downed && Over(s, p.Disp, 0f) && !PitHides(p))
                    PitShadow(s, pd, p.Disp, p.Def.HitR, shade);
            foreach (var e in game.Enemies.Values)
                if (e.Hp > 0f && Game.HoversOverPits(e) && !e.Dormant && Over(s, e.Disp, 0f))
                    PitShadow(s, pd, e.Disp, e.Radius, shade);
            foreach (var b in game.Bullets.Values)
                if (Over(s, b.Pos, 0f))
                    PitShadow(s, pd, b.Pos, Mathf.Max(2f, b.Radius), shade.WithAlpha(0.45f));
        }

        static bool Over(Solid s, V2 p, float pad) => Layouts.Inside(s, p, pad);

        /// A shadow on the bottom, under a body r wide at p (kept inside the bottom).
        void PitShadow(Solid s, PitDepth pd, V2 p, float r, Rgba col)
        {
            float rr = r * PitSink * 0.9f;
            V2 at = pd.Of(p);
            V2 bc = pd.Of(s.Pos);
            float hx = Mathf.Max(0f, s.HW * PitSink - rr), hy = Mathf.Max(0f, s.HH * PitSink - rr);
            at = new V2(Mathf.Clamp(at.X, bc.X - hx, bc.X + hx), Mathf.Clamp(at.Y, bc.Y - hy, bc.Y + hy));
            Circle(at, rr, col, 16);
        }

        /// The ledge round the hole: a stone band on the floor, a light edge where the light catches it, and a thin dim gold line.
        void DrawBoxLip(Solid s)
        {
            float x0 = s.Pos.X - s.HW, y0 = s.Pos.Y - s.HH, x1 = s.Pos.X + s.HW, y1 = s.Pos.Y + s.HH;
            // (all inside the pit's edge, so the ledge's outer edge sits on the floor grid's line, as the pit does)
            WRect(x0 + 2f, y0 + 2f, x1 - 2f, y1 - 2f, 4f, PitStone, false);
            WRect(x0 + 4.5f, y0 + 4.5f, x1 - 4.5f, y1 - 4.5f, 1f, new Rgba(0f, 0f, 0f, 0.45f), false);  // (the ledge's shadow on the wall)
            WLine(new V2(x0 + 4f, y1 - 4.5f), new V2(x1 - 4f, y1 - 4.5f), 1.2f, PitStoneHi.WithAlpha(0.8f), false);  // (the lit inner edge, far side)
            WLine(new V2(x1 - 4.5f, y0 + 4f), new V2(x1 - 4.5f, y1 - 4f), 1f, PitStoneHi.WithAlpha(0.45f), false);
            WRect(x0 + 0.5f, y0 + 0.5f, x1 - 0.5f, y1 - 0.5f, 1f, PitGold.WithAlpha(0.45f), false);  // (the gold line, on the edge)
        }

        /// A floor line carried down a shaft toward its middle (`deep` of the way): the trapdoor's (TrapdoorLook.cs).
        void PitShaftLine(V2 c, V2 lip, float deep)
        {
            V2 a = TW(lip), b = TW(c) + (lip - c) * deep;
            Line(a, b, 1.1f, PitGold.WithAlpha(0.13f));
        }

        static float Hash01(uint x)
        {
            x ^= x >> 16; x *= 0x7feb352du; x ^= x >> 15; x *= 0x846ca68bu; x ^= x >> 16;
            return (x & 0xffffff) / 16777216f;
        }

        /// A player down in a pit isn't drawn (the fall's look stands in): your own while `PitFallT` runs; a teammate while a player's
        /// fall (Color.A over 0.75) at their spot is still running.
        bool PitHides(Player p)
        {
            if (!ReferenceEquals(game, session.Game))
                return false;
            if (p.Id == game.MyId)
                return game.PitFallT > 0f || game.TrapdoorFallT > 0f;  // (or dropping through a trapdoor: TrapdoorLook.cs)
            foreach (var fx in FxOf(FxKind.PitFall))
                if (fx.Kind == FxKind.PitFall && fx.Color.A > 0.75f && fx.T < Game.PitDrop && p.Disp.CloserThan(fx.Pos, 30f))
                    return true;
            return false;
        }

        const float PitFallTime = 0.6f;   // the body falling away out of sight
        const float PitDropTime = 0.25f;  // dropping back in from above, ending as the player lands (Game.PitDrop)

        /// FxKind.PitFall (seconds `s` in): the body falls away down the shaft (toward the bottom's spot under it, shrinking and
        /// darkening, faster and faster); a player (Color.A 1) then drops back in from above at Pos2, its shadow growing under it,
        /// and lands with a puff of dust; an enemy (0.5) leaves a red puff far below. A trapdoor's fall (0.9) rises where it lands.
        void DrawPitFall(Effect fx, float f)
        {
            if (IsTrapdoorFall(fx))
            {
                DrawTrapdoorFall(fx, f);
                return;
            }
            bool player = fx.Color.A > 0.95f;
            var col = new Rgba(fx.Color.R, fx.Color.G, fx.Color.B, 1f);
            float r = Mathf.Max(8f, fx.Radius), s = f * fx.Dur;
            int pit = game.PitAt(fx.Pos, 6f);
            V2 deep = fx.Pos;
            if (pit >= 0)
                deep = PitBottomAt(pit).Of(fx.Pos);
            bool body = player ? FallBodies : FallShown(fx);  // (the 3D view: its own body falls, Views/ThreeD/ThreeDFalls.cs)
            if (body && s < 0.25f)
                DrawLipDust(fx.Pos, r, s / 0.25f);
            if (Pv3D && !player && pit >= 0)
            {
                if (!body && s < PitFallTime)
                    EfBall(fx.Pos, r - FallDrop(s), r, col.Mix(PitSunk(FallDrop(s)), 1f - PitLit(FallDrop(s))), 14);
                DrawFallPuff(fx.Pos, pit, r, s);
                return;
            }
            if (s < PitFallTime && !body)  // falling away
            {
                float u = s / PitFallTime, e = u * u;
                V2 at = fx.Pos + (deep - fx.Pos) * e;
                float k = 1f - 0.85f * e, fade = u > 0.7f ? 1f - (u - 0.7f) / 0.3f : 1f;
                Circle(at, r * k, col.Mix(PitVoid, e * 0.85f).WithAlpha(0.9f * fade), 20);
                for (int i = 0; i < 3; i++)
                    Arc(at, r * k * 1.15f, 2f, col.WithAlpha(0.8f * (1f - u)), 6, u * 5f + MathX.Tau * i / 3f, 1.3f);
                if (s < 0.25f)
                    DrawLipDust(fx.Pos, r, s / 0.25f);
            }
            if (!player)
            {
                if (s > 0.45f && s < 0.95f)  // the kill: a red puff and sparks up from far below
                {
                    float g = (s - 0.45f) / 0.5f;
                    for (int i = 0; i < 8; i++)
                    {
                        V2 d = V2.FromAngle(MathX.Tau * i / 8f + 0.3f);
                        Circle(deep + d * (r * 0.3f + g * r * 1.1f), 2f * (1f - g) + 0.5f, new Rgba(1f, 0.3f, 0.34f, 1f - g), 6);
                    }
                }
                return;
            }
            float land = Game.PitDrop;
            if (s > land - PitDropTime && s < land)  // dropping back in from above: big and faint, its shadow growing under it
            {
                float v = (s - (land - PitDropTime)) / PitDropTime, e = v * v;
                Circle(fx.Pos2, r * (0.5f + 0.5f * e), new Rgba(0f, 0f, 0f, 0.45f * e), 16);
                if (body)
                { }
                else if (Ef3D)
                    EfBall(fx.Pos2, r + 200f * (1f - e), r, col.WithAlpha(0.45f + 0.5f * e), 14);
                else
                    Circle(fx.Pos2, r * (1.9f - 0.9f * e), col.WithAlpha(0.25f + 0.6f * e), 20);
            }
            if (s >= land)  // landed: a ring and a puff of dust
            {
                float g = Mathf.Clamp01((s - land) / (fx.Dur - land));
                Arc(fx.Pos2, r + 3f + g * 22f, 2.5f * (1f - g) + 0.4f, PitStoneHi.WithAlpha(0.8f * (1f - g)), 32);
                for (int i = 0; i < 8; i++)
                {
                    V2 d = V2.FromAngle(MathX.Tau * i / 8f + 0.2f);
                    Circle(fx.Pos2 + d * (r + 2f + g * 16f), 2.4f * (1f - g) + 0.4f, PitStoneHi.WithAlpha(0.6f * (1f - g)), 6);
                }
            }
        }

        /// Dust off the lip, `g` of the way through it.
        void DrawLipDust(V2 at, float r, float g)
        {
            for (int i = 0; i < 6; i++)
            {
                V2 d = V2.FromAngle(MathX.Tau * i / 6f + 0.4f);
                Circle(at + d * (r + g * 14f), 2f * (1f - g) + 0.6f, PitStoneHi.WithAlpha(0.7f * (1f - g)), 6);
            }
        }

        /// The 3D view, an enemy's fall `s` in: a red glow and sparks from the dark far below, up the shaft.
        void DrawFallPuff(V2 at, int pit, float r, float s)
        {
            if (s < 0.45f || s > 1.05f || pit >= pitGroupOf.Length)
                return;
            float g = (s - 0.45f) / 0.6f, a = 1f - g;
            var hole = pitGroups[pitGroupOf[pit]];
            float from = PitShaftOf(hole).To;  // (as deep as shows, in a hole this wide)
            PvHoleBegin(hole, -from);
            GlowDisc(at, r * (2f + 2.5f * g), new Rgba(1f, 0.25f, 0.28f), 0.55f * a * a);
            for (int i = 0; i < 10; i++)
            {
                V2 d = V2.FromAngle(MathX.Tau * i / 10f + 0.3f);
                pvFloorZ = -from + from * 0.8f * g * (0.5f + 0.5f * Hash01((uint)(i * 7 + pit))) * (2f - g);
                Circle(at + d * (r * 0.3f + g * r * 1.5f), 2.2f * a + 0.5f, new Rgba(1f, 0.36f, 0.34f, a), 6);
            }
            PvHoleEnd();
        }

        /// A trapdoor's fall (Core/Trapdoors.cs): the body shrinks into the dark, then rises where it lands in a gold ring with chevrons.
        void DrawTrapdoorFall(Effect fx, float f)
        {
            var col = new Rgba(fx.Color.R, fx.Color.G, fx.Color.B, 1f);
            float r = Mathf.Max(8f, fx.Radius);
            if (FallBodies)  // (the 3D view: your own body falls, ThreeD/ThreeDFalls.cs; dust and a ring as it lands)
            {
                float g3 = (f * fx.Dur - Trapdoors.Drop - TrapdoorIn) / (fx.Dur - Trapdoors.Drop - TrapdoorIn);
                if (g3 < 0f)
                    return;
                Arc(fx.Pos2, r + 3f + g3 * 24f, 2.5f * (1f - g3) + 0.4f, PitGold.WithAlpha(0.9f * (1f - g3)), 32);
                DrawLipDust(fx.Pos2, r, g3);
                return;
            }
            float fall = Mathf.Clamp01(f / 0.55f);
            if (fall < 1f)
            {
                float k = 1f - fall * fall, spin = fall * 4f;
                Circle(fx.Pos, r * k, col.Mix(PitVoid, fall).WithAlpha(0.85f), 20);
                for (int i = 0; i < 3; i++)
                    Arc(fx.Pos, r * k * 1.15f, 2f, col.WithAlpha(0.9f * (1f - fall)), 6, spin + MathX.Tau * i / 3f, 1.3f);
                if (f < 0.25f)
                    Arc(fx.Pos, r * (1.2f + f * 3f), 2f, PitGold.WithAlpha(0.8f * (1f - f / 0.25f)), 28);
            }
            if (f > 0.35f)
            {
                float g = (f - 0.35f) / 0.65f;
                Arc(fx.Pos2, r + 4f + g * 26f, 2.5f * (1f - g) + 0.5f, PitGold.WithAlpha(0.9f * (1f - g)), 32);
                for (int i = 0; i < 3; i++)
                {
                    float y = fx.Pos2.Y - r - 6f - i * 8f - g * 16f;
                    var cc = PitGold.WithAlpha((1f - g) * (1f - i * 0.25f));
                    Line(new V2(fx.Pos2.X - 7f, y + 5f), new V2(fx.Pos2.X, y), 2f, cc);
                    Line(new V2(fx.Pos2.X, y), new V2(fx.Pos2.X + 7f, y + 5f), 2f, cc);
                }
            }
        }

        /// Every frame: the wind up out of a pit (PitSoundBank.cs), louder as you near the lip (none past `PitWindReach` px).
        const float PitWindReach = 220f;
        void TickPitWindSound(bool heard)
        {
            float level = 0f;
            if (heard && game.Players.TryGetValue(game.MyId, out var me) && !me.Downed)
                foreach (var s in game.ActivePits)
                {
                    float dx = Mathf.Max(0f, Mathf.Abs(me.Disp.X - s.Pos.X) - s.HW), dy = Mathf.Max(0f, Mathf.Abs(me.Disp.Y - s.Pos.Y) - s.HH);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float l = 1f - d / PitWindReach;
                    if (l > level)
                        level = l;
                }
            sounds?.SetPitWind(level * level * 0.9f);
        }
    }
}
