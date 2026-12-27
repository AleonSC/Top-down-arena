using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Glyph Stylus's look (Core/GlyphStylus.cs; mockup Docs/Mockups/glyph-stylus-rework.html): gold Harm and mint Mend glyphs, each a
    /// dark tablet with a rune written in light inside a notched sigil ring. In the ring they bob round the Arcanist (spent ones leave a
    /// dotted socket); Alt folds one set into the stylus and unfolds the other; a sent glyph spins along its arc with a ribbon and ghost
    /// runes behind it; stuck ones creep round their target over a dashed brand, chained by flickering arcs when two or three share one,
    /// and blink before they seal. The state changes this client sees bring sparks and rings (GlyphSeen). Pips under the Arcanist show
    /// both sets' ammo and the stowed set's reload. Preview: `ARCANIST=glyphs ZOOM=1.9 shot.sh x hud 1 1 3` (Tools/Preview/ShotArcanist.cs).
    public partial class ArenaApp
    {
        static readonly Rgba GlyHarmHot = new Rgba(1f, 0.95f, 0.77f), GlyMendHot = new Rgba(0.89f, 1f, 0.95f), GlyEmber = new Rgba(1f, 0.6f, 0.24f);
        const float GlyphS = 8f;  // a glyph's size: its tablet's half-height is about this

        /// Rune shapes: strokes in a -1..1 box (x squeezed to 0.55, y to 0.75 when drawn).
        static readonly float[][] GlyphRunes =
        {
            new[] { 0f, -1f, 0f, 1f,  0f, -1f, .7f, -.4f,  0f, -.1f, .7f, -.4f },
            new[] { -.5f, -1f, -.5f, 1f,  -.5f, -.15f, .6f, -1f,  -.5f, -.15f, .6f, 1f },
            new[] { 0f, -1f, -.7f, 0f,  -.7f, 0f, 0f, 1f,  0f, 1f, .7f, 0f,  .7f, 0f, 0f, -1f,  0f, -.5f, 0f, .5f },
            new[] { -.7f, -1f, .7f, 1f,  .7f, -1f, -.7f, 1f,  -.7f, 0f, .7f, 0f },
            new[] { -.6f, 1f, -.6f, -1f,  -.6f, -1f, .6f, -.35f,  .6f, -.35f, -.6f, .3f,  -.6f, .3f, .6f, 1f },
        };

        static Rgba GlyphCol(bool mend) => mend ? Game.GlyphMendColor : Game.GlyphHarmColor;
        static Rgba GlyphHot(bool mend) => mend ? GlyMendHot : GlyHarmHot;

        /// One glyph at `at`, size `s`: halo, the notched ring (turned by `spin`, drawn as far as `ink`), the tablet (turned by `rot`)
        /// and its rune written up to `ink`, a bright nib where the writing has got to.
        void DrawGlyphShape(V2 at, float s, bool mend, int rune, float a, float rot, float ink, float spin)
        {
            Rgba c = GlyphCol(mend), hot = GlyphHot(mend);
            Circle(at, s * 2.3f, c.WithAlpha(0.1f * a * ink), 14);
            Arc(at, s * 1.5f, 1.1f, c.WithAlpha(0.7f * a), 18, spin, MathX.Tau * ink);
            for (int k = 0; k < 4; k++)
            {
                float na = spin + MathX.Tau * k / 4f;
                if (na - spin > MathX.Tau * ink)
                    break;
                Line(at + V2.FromAngle(na) * (s * 1.3f), at + V2.FromAngle(na) * (s * 1.75f), 1.1f, c.WithAlpha(0.75f * a));
            }
            Polygon(at, s * 1.15f, 4, rot + MathX.Pi / 2f, ArcInk.WithAlpha(0.88f * a));
            for (int k = 0; k < 4; k++)
                Line(at + V2.FromAngle(rot + MathX.Pi / 2f + MathX.Tau * k / 4f) * (s * 1.15f), at + V2.FromAngle(rot + MathX.Pi / 2f + MathX.Tau * (k + 1) / 4f) * (s * 1.15f), 0.9f, c.WithAlpha(0.6f * a));
            var r = GlyphRunes[((rune % GlyphRunes.Length) + GlyphRunes.Length) % GlyphRunes.Length];
            float total = 0f;
            for (int i = 0; i < r.Length; i += 4)
                total += Mathf.Sqrt(Sq((r[i + 2] - r[i]) * 0.55f) + Sq((r[i + 3] - r[i + 1]) * 0.75f));
            float left = total * ink;
            V2 nib = at;
            V2 fx = V2.FromAngle(rot), fy = V2.FromAngle(rot + MathX.Pi / 2f);
            for (int i = 0; i < r.Length && left > 0f; i += 4)
            {
                float x0 = r[i] * 0.55f, y0 = r[i + 1] * 0.75f, x1 = r[i + 2] * 0.55f, y1 = r[i + 3] * 0.75f;
                float l = Mathf.Sqrt(Sq(x1 - x0) + Sq(y1 - y0)), u = Mathf.Min(1f, left / Mathf.Max(0.001f, l));
                V2 p0 = at + (fx * x0 + fy * y0) * s, p1 = at + (fx * (x0 + (x1 - x0) * u) + fy * (y0 + (y1 - y0) * u)) * s;
                Line(p0, p1, s * 0.34f, c.WithAlpha(a));
                Line(p0, p1, s * 0.14f, hot.WithAlpha(a));
                nib = p1;
                left -= l;
            }
            if (ink < 1f)
                Circle(nib, s * 0.45f, hot.WithAlpha(0.9f * a), 8);
        }


        class GlyphSeen { public byte State; public float Dur; public List<V2> Trail = new List<V2>(); }
        readonly Dictionary<int, GlyphSeen> glyphSeen = new Dictionary<int, GlyphSeen>();

        /// The stuck glyph's target on this client: an enemy (Harm) or a player (Mend), its middle and size; false: not here.
        bool GlyphTarget(Minion m, out V2 at, out float r)
        {
            at = m.Disp;
            r = 12f;
            if (game == null || m.LinkTo == 0)
                return false;
            if (Game.GlyphIsMend(m))
            {
                Player q;
                if (!game.Players.TryGetValue(m.LinkTo, out q))
                    return false;
                at = q.Disp;
                r = q.Def.BodyR;
                return true;
            }
            Enemy e;
            if (!game.Enemies.TryGetValue(m.LinkTo, out e))
                return false;
            at = e.Disp;
            r = e.Radius;
            return true;
        }

        /// Sparks and rings for the changes this client sees: a glyph sticking, each tick it works, its seal.
        void GlyphFeel(Minion m, GlyphSeen s, byte state)
        {
            bool mend = Game.GlyphIsMend(m);
            Rgba c = GlyphCol(mend), hot = GlyphHot(mend);
            V2 at;
            float r;
            bool has = GlyphTarget(m, out at, out r);
            if (s.State == Game.GlyFly && state == Game.GlyStuck)
            {
                Sparks(m.Disp, hot, 12, 200f, 0.35f, 2.2f);
                if (has)
                    Ring(at, r + 20f, 0.32f, c);
            }
            else if (s.State == Game.GlyStuck && state == Game.GlyStuck && Mathf.Floor(s.Dur * 4f - 0.001f) != Mathf.Floor(m.Duration * 4f - 0.001f) && m.Duration > 0.02f)
            {
                if (mend && has)
                    Ring(at, r + 14f, 0.45f, c.WithAlpha(0.8f));
                Sparks(m.Disp, mend ? hot : GlyEmber, 5, 70f, 0.5f, 1.8f);
            }
            else if (s.State == Game.GlyStuck && (state == Game.GlyEmpty || state == Game.GlyStowed))
            {
                Ring(m.Disp, 34f, 0.4f, hot);
                Sparks(m.Disp, hot, 16, 260f, 0.4f, 2.6f);
                if (!mend)
                    Sparks(m.Disp, GlyEmber, 8, 120f, 0.6f, 2f);
            }
        }

        /// A glyph (DrawMinion): in the ring, a socket, folding in or out, or flying. Stuck ones are drawn over the enemies (DrawGlyphsOver).
        void DrawGlyph(Minion m, float t)
        {
            byte state = Game.GlyphState(m);
            GlyphSeen s;
            if (!glyphSeen.TryGetValue(m.Id, out s))
                glyphSeen[m.Id] = s = new GlyphSeen { State = state, Dur = m.Duration };
            if (s.State != state || state == Game.GlyStuck)
                GlyphFeel(m, s, state);
            s.State = state;
            s.Dur = m.Duration;
            bool mend = Game.GlyphIsMend(m);
            int rune = m.Id / 2;
            if (state == Game.GlyFly)
            {
                s.Trail.Add(m.Disp);
                if (s.Trail.Count > 12)
                    s.Trail.RemoveAt(0);
                Rgba c = GlyphCol(mend);
                for (int i = 1; i < s.Trail.Count; i++)
                {
                    float k = i / (float)s.Trail.Count;
                    Line(s.Trail[i - 1], s.Trail[i], 6f * k, c.WithAlpha(0.35f * k));
                }
                for (int i = 2; i < s.Trail.Count - 1; i += 4)
                    DrawGlyphShape(s.Trail[i], GlyphS * 0.7f, mend, rune, 0.22f * i / s.Trail.Count, t * 14f - i * 0.3f, 1f, 0f);
                if (!MsMinion(m, t, 1f, 1.15f))  // (a figure in the 3D view: Models/SculptedFamiliars.cs)
                    DrawGlyphShape(m.Disp, GlyphS * 1.15f, mend, rune, 1f, t * 14f + m.Id, 1f, -t * 14f);
                return;
            }
            s.Trail.Clear();
            if (state == Game.GlyStuck)
                return;
            Player owner;
            V2 c0 = game != null && game.Players.TryGetValue(m.Owner, out owner) ? owner.Disp : m.Disp;
            float out01 = Mathf.Clamp01((m.Disp - c0).Length / Game.GlyphOrbit);
            float bob = Mathf.Sin(t * 3f + m.Id) * 2f;
            V2 at = m.Disp + new V2(0f, bob * out01);
            if (state == Game.GlyEmpty)
            {
                Rgba c = GlyphCol(mend).WithAlpha(0.35f * out01);
                for (int k = 0; k < 8; k++)
                    Arc(at, GlyphS * 0.9f, 1f, c, 3, t * 0.8f + MathX.Tau * k / 8f, MathX.Tau / 16f);
                return;
            }
            if (out01 < 0.12f)
                return;  // stowed in the stylus
            float size = GlyphS * (0.5f + 0.5f * out01);
            if (!MsMinion(m, t, 0.35f + 0.65f * out01, size / GlyphS))
                DrawGlyphShape(at, size, mend, rune, 0.35f + 0.65f * out01, Mathf.Sin(t * 2f + m.Id) * 0.25f, 1f, -t * 1.5f + m.Id);
        }

        readonly Dictionary<long, int> glyphGroups = new Dictionary<long, int>();
        readonly List<Minion> glyphStuck = new List<Minion>();

        /// Over the enemies (WorldRenderer): each stuck glyph over its brand, the arcs between glyphs sharing a target.
        void DrawGlyphsOver(float t)
        {
            if (game == null)
                return;
            if (glyphSeen.Count > 64)  // forget glyphs that are gone
            {
                var gone = new List<int>();
                foreach (var id in glyphSeen.Keys)
                    if (!game.Minions.ContainsKey(id))
                        gone.Add(id);
                foreach (var id in gone)
                    glyphSeen.Remove(id);
            }
            glyphStuck.Clear();
            foreach (var m in game.Minions.Values)
                if (m.Kind == MinionKind.Glyph && Game.GlyphState(m) == Game.GlyStuck)
                    glyphStuck.Add(m);
            if (glyphStuck.Count == 0)
                return;
            glyphStuck.Sort((a, b) => a.Id.CompareTo(b.Id));
            glyphGroups.Clear();
            foreach (var m in glyphStuck)  // the brand under each target, once
            {
                long key = ((long)m.LinkTo << 1) | (Game.GlyphIsMend(m) ? 1L : 0L);
                int n;
                glyphGroups.TryGetValue(key, out n);
                glyphGroups[key] = n + 1;
                V2 at;
                float r;
                if (n > 0 || !GlyphTarget(m, out at, out r))
                    continue;
                bool mend = Game.GlyphIsMend(m);
                Rgba c = GlyphCol(mend);
                for (int k = 0; k < 12; k++)
                    Arc(at, r + 6f, 1.4f, c.WithAlpha(0.45f + 0.15f * Mathf.Sin(t * 6f)), 3, t * (mend ? -1.2f : 1.6f) + MathX.Tau * k / 12f, MathX.Tau / 24f);
                Circle(at, r + 4f, (mend ? c : GlyEmber).WithAlpha(0.08f), 18);
            }
            for (int i = 0; i < glyphStuck.Count; i++)  // the arcs: each to the next on the same target
            {
                var a = glyphStuck[i];
                for (int j = i + 1; j < glyphStuck.Count; j++)
                {
                    var b = glyphStuck[j];
                    if (b.LinkTo != a.LinkTo || Game.GlyphIsMend(b) != Game.GlyphIsMend(a))
                        continue;
                    GlyphArc(a.Disp, b.Disp, GlyphHot(Game.GlyphIsMend(a)), t, a.Id);
                    break;
                }
            }
            foreach (var m in glyphStuck)
            {
                bool mend = Game.GlyphIsMend(m);
                float blink = m.Duration < 0.18f ? 0.55f + 0.45f * Mathf.Sin(t * 28f) : 1f;
                if (!mend)
                    Circle(m.Disp, GlyphS * 1.6f, GlyEmber.WithAlpha(0.12f + 0.06f * Mathf.Sin(t * 9f + m.Id)), 12);
                if (AbThing("Glyph"))  // (the 3D view: its model, Views/Models/AbilityFamiliars.cs)
                    AbStuckGlyph(m, blink, t);
                else
                    DrawGlyphShape(m.Disp, GlyphS * 0.95f, mend, m.Id / 2, blink, Mathf.Sin(t * 2f + m.Id) * 0.2f, 1f, -t * 1.2f + m.Id);
            }
        }

        /// A flickering arc of light from a to b (it changes shape about 12 times a second).
        void GlyphArc(V2 a, V2 b, Rgba c, float t, int seed)
        {
            V2 d = b - a;
            V2 n = d.Length > 0.5f ? new V2(-d.Y, d.X) / d.Length : new V2(0f, 1f);
            int f = Mathf.FloorToInt(t * 12f) + seed * 7;
            V2 prev = a;
            for (int k = 1; k <= 5; k++)
            {
                float j = k == 5 ? 0f : (((f * 31 + k * 17) % 13) / 6f - 1f) * 4f;
                V2 p = a + d * (k / 5f) + n * j;
                Line(prev, p, 2.4f, c.WithAlpha(0.25f));
                Line(prev, p, 1f, c.WithAlpha(0.9f));
                prev = p;
            }
        }

        /// The glow pass: a halo round each glyph that shows, brighter in flight and stuck.
        void DrawGlyphGlow()
        {
            if (game == null)
                return;
            foreach (var m in game.Minions.Values)
            {
                if (m.Kind != MinionKind.Glyph)
                    continue;
                byte s = Game.GlyphState(m);
                if (s == Game.GlyEmpty || s == Game.GlyStowed)
                    continue;
                GlowDisc(m.Disp, s == Game.GlyRing ? 16f : 24f, GlyphCol(Game.GlyphIsMend(m)), s == Game.GlyRing ? 0.25f : 0.45f);
            }
        }

        /// The set in the ring of a player's glyphs (from any glyph of theirs); false when they have none.
        bool GlyphModeMend(Player p, out bool mend)
        {
            mend = false;
            if (game == null)
                return false;
            foreach (var m in game.Minions.Values)
                if (m.Owner == p.Id && m.Kind == MinionKind.Glyph)
                {
                    mend = Game.GlyphModeMend(m);
                    return true;
                }
            return false;
        }

        readonly float[] glyphInk = new float[16];

        /// Under the Arcanist, while either set is short: a row of diamonds a set, the set in the ring on top and bright, the stowed
        /// one under it, dim, the glyph being re-inscribed filling up.
        void DrawGlyphPips(Player p, float a)
        {
            bool modeMend;
            if (p.Weapon.Id != WeaponId.GlyphStylus || p.Downed || !GlyphModeMend(p, out modeMend))
                return;
            bool full = true;
            for (int row = 0; row < 2; row++)
            {
                bool mend = row == 0 ? modeMend : !modeMend;
                int n = 0;
                foreach (var m in game.Minions.Values)
                    if (m.Owner == p.Id && m.Kind == MinionKind.Glyph && Game.GlyphIsMend(m) == mend && n < glyphInk.Length)
                    {
                        byte s = Game.GlyphState(m);
                        glyphInk[n++] = s == Game.GlyRing || s == Game.GlyStowed && m.Wind >= 1f ? 1f : s == Game.GlyStowed || s == Game.GlyEmpty ? -1f - m.Wind : -1f;
                    }
                for (int i = 0; i < n; i++)
                    full &= glyphInk[i] >= 1f;
            }
            if (full)
                return;
            for (int row = 0; row < 2; row++)
            {
                bool mend = row == 0 ? modeMend : !modeMend;
                int n = 0;
                foreach (var m in game.Minions.Values)
                    if (m.Owner == p.Id && m.Kind == MinionKind.Glyph && Game.GlyphIsMend(m) == mend && n < glyphInk.Length)
                    {
                        byte s = Game.GlyphState(m);
                        glyphInk[n++] = s == Game.GlyRing || s == Game.GlyStowed && m.Wind >= 1f ? 1f : s == Game.GlyStowed ? m.Wind : 0f;
                    }
                Rgba c = GlyphCol(mend);
                float dim = row == 0 ? 1f : 0.6f, size = row == 0 ? 3.4f : 2.7f;
                float y = Game.GlyphOrbit * 0.82f + 16f + row * 8f;  // (below the ring)
                for (int i = 0; i < n; i++)
                {
                    V2 at = p.Disp + new V2((i - (n - 1) / 2f) * (row == 0 ? 9f : 7.5f), y);
                    if (Ef3D)  // (stones, growing as they're inked: Views/Models/Indicators.cs)
                    {
                        float ink = glyphInk[i];
                        IndGem(at, size * (ink >= 1f ? 1.15f : 0.8f + 0.3f * ink), ink >= 1f ? c.WithAlpha(dim * a) : ink > 0f ? GlyphHot(mend).WithAlpha((0.35f + 0.5f * ink) * a) : c.WithAlpha(0.15f * a), 9f);
                        continue;
                    }
                    Polygon(at, size + 1f, 4, MathX.Pi / 2f, new Rgba(0.03f, 0.03f, 0.08f, 0.8f * a));
                    for (int k = 0; k < 4; k++)
                        Line(at + V2.FromAngle(MathX.Tau * k / 4f) * (size + 0.6f), at + V2.FromAngle(MathX.Tau * (k + 1) / 4f) * (size + 0.6f), 0.9f, c.WithAlpha(0.7f * dim * a));
                    float f = glyphInk[i];
                    if (f >= 1f)
                        Polygon(at, size * 0.8f, 4, MathX.Pi / 2f, c.WithAlpha(dim * a));
                    else if (f > 0f)
                        Polygon(at, size * 0.8f * f, 4, MathX.Pi / 2f, GlyphHot(mend).WithAlpha(0.9f * a));
                }
            }
        }
    }
}
