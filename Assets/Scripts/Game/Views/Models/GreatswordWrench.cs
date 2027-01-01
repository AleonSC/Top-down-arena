using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Greatsword stuck fast in somebody too heavy to lift (Core/GreatswordSkewer.cs, GreatMove.Wrench), in the 3D view; its pose is GfMoves' last.
    ///   - GfStuckIn (GfCarry): who it's in, and the three heaves on it: each rocks them your way, and the wound glows wider.
    ///   - GfWrenches (DrawWorld): the wound's light and its sparks, then the blade coming out: a burst of gold, a rent in the air up the way it
    ///     went, and the arcs your heels leave as you flip off.
    public partial class ArenaApp
    {
        static readonly float[] GfHeaves = { 0.14f, 0.32f, 0.46f };  // s from the stab: each pull on it

        sealed class GfStuck
        {
            public int Foe, Heave = -1;
            public float At, HeaveAt = -9f, OutAt = -9f;  // the stab, the last heave, the blade coming out
            public V2 Way;       // from you to them
            public Vector3 Hole; // where it went in
        }
        readonly Dictionary<int, GfStuck> gfStuck = new Dictionary<int, GfStuck>();

        /// Is it stuck in this one, and not this one on the blade?
        static bool GfStuckFast(Player p, Enemy e) => p.GreatStep == (byte)Game.GreatMove.Wrench && Game.Anchors(e);

        /// At it, or leaping off it: drawn solid, though nothing hits it.
        bool GfWrenching(Player p) => p.Weapon != null && p.Weapon.Id == WeaponId.Greatsword && p.GreatStep == (byte)Game.GreatMove.Wrench;

        /// Every frame it's in them.
        void GfStuckIn(Player p, KtBody b, Enemy e)
        {
            if (!gfStuck.TryGetValue(p.Id, out var s) || s.Foe != e.Id || s.At != b.At && s.OutAt > s.At)
                gfStuck[p.Id] = s = new GfStuck { Foe = e.Id };
            s.At = b.At;
            s.Way = (e.Disp - p.Disp).Normalized();
            float u = HeroUnit(p), g = KtClock - b.At;
            s.Hole = Orb3(e.Disp - s.Way * (e.Radius * 0.62f), 27f * u);
            int n = -1;
            while (n + 1 < GfHeaves.Length && g >= GfHeaves[n + 1])
                n++;
            if (n <= s.Heave)
                return;
            s.Heave = n;
            s.HeaveAt = juiceClock;
            if (seenEnemies.TryGetValue(e.Id, out var foe))
                foe.RockV += s.Way * (-0.55f - 0.25f * n);  // (RockBackLook.cs)
            if (p.Id == game.MyId)
                Shake(0.05f + 0.03f * n);
        }

        /// How much of the blade there is to see (1: all): what's in them isn't.
        float GfShown(Player p, Vector3 from, float u) =>
            p.Skewered.Count == 1 && gfStuck.TryGetValue(p.Id, out var s) && s.Foe == p.Skewered[0] && s.OutAt < s.At && GfWrenching(p)
                ? Mathf.Clamp((s.Hole - from).magnitude / (u * (GfLong + 13f - 19f * GfSize)), 0.2f, 1f) : 1f;

        void GfWrenches()
        {
            if (gfStuck.Count == 0 || !Ef3D || !fxOn)
                return;
            foreach (var p in game.Players.Values)
            {
                if (!gfStuck.TryGetValue(p.Id, out var s))
                    continue;
                if (!GfHas(p))
                {
                    gfStuck.Remove(p.Id);
                    return;
                }
                if (s.OutAt < s.At && p.Skewered.Count == 0)
                {
                    var b = GfOf(p);
                    if (b.Step != (int)Game.GreatMove.Wrench || KtClock - b.At < Game.WrenchRip - 0.08f)
                    {
                        gfStuck.Remove(p.Id);  // (let go of: nothing comes of it)
                        return;
                    }
                    s.OutAt = juiceClock;
                }
                if (s.OutAt < s.At)
                    GfWound(s);
                else if (juiceClock - s.OutAt < 0.6f)
                    GfRip(p, s, juiceClock - s.OutAt);
                else
                {
                    gfStuck.Remove(p.Id);
                    return;
                }
            }
        }

        /// Round the blade while it's in: light, wider with each heave, and sparks back along the steel.
        void GfWound(GfStuck s)
        {
            float a = juiceClock - s.HeaveAt, hit = s.Heave < 0 ? 0f : 1f - Mathf.Clamp01(a / 0.16f), open = 0.35f + 0.22f * (s.Heave + 1);
            Vector3 c = s.Hole, back = Sg3(s.Way * -1f, 0.25f).normalized;
            V2 side = s.Way.Orthogonal();
            EfPuff(OrbXY(c), c.z, (16f + 16f * hit) * open, GreatGold.WithAlpha(0.35f + 0.45f * hit));
            OrbDisc(c, (5f + 5f * hit) * open, Rgba.White.WithAlpha(0.9f), GreatGold.Mix(Rgba.White, 0.4f).WithAlpha(0.9f), GreatGold);
            for (int i = 0; i < 7; i++)  // cracks of light out of it
            {
                float q = (i + 0.35f * OrbRnd(i + 5)) * MathX.Tau / 7f, far = (12f + 15f * OrbRnd(i + 20)) * open * (1f + 0.5f * hit);
                Vector3 d = Sg3(side * Mathf.Cos(q), Mathf.Sin(q));
                Vector3 mid = c + back * 3f + d * (far * 0.55f) + Sg3(side, 0f) * (3f * (OrbRnd(i + 40) - 0.5f));
                EfStick(c + back * 2f, mid, 3.4f * open, 2.2f * open, Rgba.White, GreatGold);
                EfStick(mid, c + back * 3f + Sg3(side * Mathf.Cos(q + 0.3f), Mathf.Sin(q + 0.3f)) * far, 2.2f * open, 0.3f, GreatGold, GreatGold.WithAlpha(0f));
            }
            if (s.Heave < 0 || a > 0.3f)
                return;
            int n = 8 + 5 * s.Heave, seed = s.Heave * 61 + s.Foe;
            for (int i = 0; i < n; i++)
            {
                Vector3 v = (back * (0.7f + 0.8f * OrbRnd(seed + i)) + Sg3(side * (1.6f * OrbRnd(seed + i + 50) - 0.8f), 1.1f * OrbRnd(seed + i + 90) - 0.1f)) * 190f;
                GfSpark(c, v, a, 0.3f, 2.2f);
            }
        }

        /// A bead of hot metal `a` s out of `c`, falling.
        void GfSpark(Vector3 c, Vector3 v, float a, float life, float wide)
        {
            float f = 1f - a / life, was = Mathf.Max(0f, a - 0.03f);
            if (f <= 0f)
                return;
            Vector3 down = new Vector3(0f, 0f, -330f), to = c + v * a + down * (a * a), from = c + v * was + down * (was * was);
            if (to.z > 1f)
                EfStick(from, to, 0.3f, wide * f + 0.3f, new Rgba(1f, 0.5f, 0.15f, 0f), new Rgba(1f, 0.9f, 0.6f, f));
        }

        /// It's out, `a` s ago.
        void GfRip(Player p, GfStuck s, float a)
        {
            float f = 1f - Mathf.Clamp01(a / 0.34f), o = OrbEase(a, 0f, 0.3f);
            V2 side = s.Way.Orthogonal();
            Vector3 c = s.Hole, back = Sg3(s.Way * -1f, 0f);
            if (f > 0f)
            {
                EfPuff(OrbXY(c), c.z, 40f * f, GreatGold.WithAlpha(0.45f * f));
                OrbDisc(c, 10f * f * f, Rgba.White.WithAlpha(f), GreatGold.Mix(Rgba.White, 0.5f).WithAlpha(f), GreatGold.WithAlpha(f));
                // two rings off their front, the way it came
                for (int j = 0; j < 2; j++)
                {
                    float r = (14f + 46f * o) * (1f - 0.38f * j);
                    Vector3 at = c + back * (16f * j * o), was = default(Vector3);
                    for (int i = 0; i <= 28; i++)
                    {
                        float q = i * MathX.Tau / 28f;
                        Vector3 to = at + Sg3(side * (Mathf.Cos(q) * r), Mathf.Sin(q) * r);
                        if (i > 0 && to.z > 1f && was.z > 1f)
                            EfStick(was, to, 5f * f + 0.3f, 5f * f + 0.3f, (j == 0 ? Rgba.White : GreatGold).WithAlpha(f), (j == 0 ? Rgba.White : GreatGold).WithAlpha(f));
                        was = to;
                    }
                }
                // the rent: straight up out of them, and jagged
                Vector3 last = c;
                for (int i = 1; i <= 7; i++)
                {
                    float k = i / 7f, w = 9f * (1f - k) * f + 0.4f;
                    Vector3 to = c + new Vector3(0f, 0f, 78f * k * o) + back * (34f * k * k * o) + Sg3(side, 0f) * (i == 7 ? 0f : 9f * (OrbRnd(s.Foe + i) - 0.5f));
                    EfStick(last, to, w * 2.4f, w * 2f, GreatGold.WithAlpha(0.35f * f), GreatGold.WithAlpha(0.35f * f));
                    EfStick(last, to, w, w * 0.8f, Rgba.White.WithAlpha(f), GreatGold.Mix(Rgba.White, 0.5f).WithAlpha(f));
                    last = to;
                }
            }
            for (int i = 0; i < 30; i++)
            {
                int seed = s.Foe * 7 + i;
                Vector3 v = (back * (0.5f + 1.1f * OrbRnd(seed)) + Sg3(side * (2f * OrbRnd(seed + 40) - 1f), 1.5f * OrbRnd(seed + 80))) * 230f;
                GfSpark(c, v, a, 0.32f + 0.25f * OrbRnd(seed + 120), 2.8f);
            }
        }
    }
}
