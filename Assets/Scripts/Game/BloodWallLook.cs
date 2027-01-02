using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The tank Hemomancer's Blood Wall (Core/Abilities/Hemomancer/BloodWall.cs; Docs/BloodWallRework.md, "Bloodfall"): what of it comes when.
    ///   the tear  the floor torn open from its middle out, blood welling in it
    ///   the rise  the blood rushes up out of it, drops and crowns thrown off, a kick for whoever is near
    ///   it stands the curtain of it running upward; a ring runs through it from everything that hits it; a hand comes out for whoever gets close
    ///             (FxKind.WallGrab) and throws them off, hopping (BwLift)
    ///   the fall  it crashes down: crowns, drops, and a pool along the line that dries up
    /// Each wall is laid out once as a show of the Blood Blast's (VbShow: BloodBlastFxLook.cs), all in the arena's own frame; what it's made of is drawn by
    /// Views/Models/BloodWallCurtain.cs. Top-down: DrawBloodWallFlat.
    public partial class ArenaApp
    {
        /// A ring through the curtain: where along it, how high, when (s into the show), how strong.
        struct BwRing { public float U, Z, T, Hard; }

        /// A hand on someone: where along the wall, when it has them (s into the show), whom, and where they were.
        struct BwHand { public float U, T; public int Foe; public V2 At; }

        sealed class BwVis
        {
            public Zone Z;
            public VbShow Show;
            public float End, See = 1f;       // when it comes down (s into the show); how solid it is (thinner where it hides you: BwSolid)
            public bool Up, Fell;
            public readonly bool[] Open = new bool[BwParts];  // where it can stand (WallOpenAt)
            public readonly List<BwRing> Rings = new List<BwRing>();
            public readonly List<BwHand> Hands = new List<BwHand>();
        }

        const int BwParts = 30;
        const float BwTall = 84f, BwHop = 24f, BwHopFor = 0.42f;
        readonly Dictionary<int, BwVis> bwVis = new Dictionary<int, BwVis>();
        readonly List<int> bwGone = new List<int>();

        /// A wall as this screen shows it, from when it's torn open (till then it goes with its caster).
        BwVis BwOf(Zone z)
        {
            int id = unchecked(z.Id + pwSalt);
            float age = Game.WallAge(z);
            if (bwVis.TryGetValue(id, out var v))
                return v;
            if (age < Game.WallTear)
                return null;
            var s = new VbShow { Salt = pwSalt, Seed = z.Id * 13 + 7, At = KtClock - age, Here = VbFrame.Plain };
            bwVis[id] = v = new BwVis { Z = z, Show = s, End = Game.WallEnd(z), Up = age > Game.WallUp + 0.25f };
            bool any = false;
            for (int i = 0; i < BwParts; i++)
                any |= v.Open[i] = game.WallOpenAt(z, (i + 0.5f) / BwParts);
            if (!any && !game.BlizzardOpen(z.Pos))  // (in a room off the map nothing is known to be open: then it all is)
                for (int i = 0; i < BwParts; i++)
                    v.Open[i] = true;
            BwLay(v, age);
            vbShows.Add(s);
            return v;
        }

        static bool BwOpen(BwVis v, float u) => v.Open[Mathf.Clamp((int)(u * BwParts), 0, BwParts - 1)];
        static Vector3 BwAt(Zone z, float u, float high = 0f) { V2 p = Game.WallAt(z, u); return new Vector3(p.X, p.Y, high); }
        static Vector3 BwOut(Zone z, float u) { V2 p = Game.WallOut(z, u); return new Vector3(p.X, p.Y, 0f); }

        /// How tall it stands `u` along it (px), `t` s into it: its middle first and tallest; down again all at once.
        static float BwHigh(BwVis v, float u, float t)
        {
            if (!BwOpen(v, u))
                return 0f;
            float q = Mathf.Abs(2f * u - 1f), up = Mathf.Max(0f, VbSpring((t - Game.WallUp - Game.WallSweep * q) / 0.3f)), down = Mathf.Clamp01((t - v.End - 0.12f * (1f - q)) / 0.26f);
            return BwTall * up * (1f - down * down) * (1f - 0.5f * q * q) * Mathf.Pow(Mathf.Max(0f, 1f - Mathf.Pow(q, 5f)), 0.6f);
        }

        /// What comes when, once.
        void BwLay(BwVis v, float age)
        {
            var z = v.Z;
            var s = vbNew = v.Show;
            vbPin = VbFree; vbReach = 1f;
            float up = Game.WallUp, tear = Game.WallTear, end = v.End, fell = end + 0.24f, over = end + Game.WallFall;
            VbAdd(s.Floor, tear, end + 0.5f, glow => BwWound(v, tear, tear + 0.16f, end + 0.5f));
            VbAdd(s.Floor, fell, over, glow => BwSpill(v, fell, over));
            VbAdd(s.Air, up, end + 0.42f, glow => BwCurtain(v, glow));
            VbAdd(s.Air, up, end + 0.42f, glow => BwHands(v, glow));
            if (age < up + 0.3f)
            {
                for (int i = 0; i < 22; i++)  // the floor splitting
                {
                    float u = 0.5f + 0.4f * VbN(i, 76);
                    if (BwOpen(v, u))
                        VbDropAt(tear + 0.12f * Mathf.Abs(2f * u - 1f), BwAt(z, u, 2f), BwOut(z, u) * (60f * VbN(i, 77)) + VbV(0f, 0f, 90f + 90f * VbR(i, 78)), 1.2f + 1.6f * VbR(i, 79));
                }
                for (int i = 0; i < 90; i++)
                {
                    float u = VbR(i, 80), q = Mathf.Abs(2f * u - 1f);
                    if (BwOpen(v, u))
                        VbDropAt(up + Game.WallSweep * q + 0.1f * VbR(i, 81), BwAt(z, u, 20f), BwOut(z, u) * (110f * VbN(i, 82)) + VbV(0f, 0f, 190f + 210f * VbR(i, 83)), 1.4f + 3.2f * VbR(i, 84) * VbR(i, 85));
                }
                for (int i = 0; i < 9; i++)
                {
                    float u = (i + 0.5f) / 9f;
                    if (BwOpen(v, u))
                        VbAddCrown(up + Game.WallSweep * Mathf.Abs(2f * u - 1f), BwAt(z, u), 13f, 30f);
                }
            }
            for (int i = 0; i < 11; i++)
            {
                float u = (i + 0.5f) / 11f;
                if (BwOpen(v, u))
                    VbAddCrown(fell + 0.03f * VbR(i, 86), BwAt(z, u), 18f, 34f);
            }
            for (int i = 0; i < 70; i++)
            {
                float u = VbR(i, 90);
                if (BwOpen(v, u))
                    VbDropAt(fell, BwAt(z, u, 8f), BwOut(z, u) * (170f * VbN(i, 91)) + VbV(0f, 0f, 60f + 150f * VbR(i, 92)), 1.4f + 2.8f * VbR(i, 93) * VbR(i, 94));
            }
        }

        /// A new effect of a wall's (HmSee): a shot stopping in it, a hand going for someone.
        void BwSee(Effect fx)
        {
            bool grab = fx.Kind == FxKind.WallGrab;
            BwVis v = null;
            float u = 0f, best = 40f;
            foreach (var w in bwVis.Values)
            {
                if (w.Show.Salt != pwSalt || grab && w.Z.Id != (int)fx.Pos2.X)
                    continue;
                float gap = Mathf.Abs(Game.WallGap(w.Z, fx.Pos, out float at));
                if (gap < best || grab)
                {
                    best = gap; u = at; v = w;
                }
            }
            if (v == null)
                return;
            float t = KtClock - v.Show.At - fx.T;
            vbNew = v.Show;
            vbPin = VbFree; vbReach = 1f;
            if (v.Rings.Count > 23)
                v.Rings.RemoveAt(0);
            if (!grab)
            {
                V2 back = (fx.Pos2 - fx.Pos).Normalized();
                var p = new Vector3(fx.Pos.X, fx.Pos.Y, 24f);
                v.Rings.Add(new BwRing { U = u, Z = 24f, T = t, Hard = 0.6f });
                VbSpurt(t, p, new Vector3(back.X, back.Y, 0.5f), 6, 130f);
                VbAddFlash(t, p, 13f);
                return;
            }
            u = Mathf.Clamp(u, 0.03f, 0.97f);
            float has = t + Game.WallGrab;
            V2 way = (fx.Pos - Game.WallAt(v.Z, u)).Normalized();
            v.Rings.Add(new BwRing { U = u, Z = 32f, T = has - 0.1f, Hard = 1f });
            if (v.Hands.Count > 15)
                v.Hands.RemoveAt(0);
            v.Hands.Add(new BwHand { U = u, T = has, Foe = (int)fx.Pos2.Y, At = fx.Pos });
            VbSpurt(has, new Vector3(fx.Pos.X, fx.Pos.Y, 26f), new Vector3(way.X, way.Y, 0.7f), 12, 200f);
        }

        /// How high the hand that threw it has sent an enemy (LiftOf): the ones that are only kept off stay down.
        float BwLift(Enemy e)
        {
            float high = 0f;
            if (bwVis.Count > 0 && !e.Def.IsBoss && !e.Def.Heavy && e.Def.Speed > 0f)
                foreach (var v in bwVis.Values)
                    foreach (var h in v.Hands)
                    {
                        float q = (KtClock - v.Show.At - h.T) / BwHopFor;
                        if (h.Foe == e.Id && q > 0f && q < 1f)
                            high = Mathf.Max(high, BwHop * 4f * q * (1f - q));
                    }
            return high;
        }

        /// Every frame (Juice.cs): the kicks for whoever is near; the walls that are over are forgotten.
        void UpdateBloodWallLook()
        {
            var me = game.Me;
            foreach (var z in game.Zones.Values)
            {
                if (z.Kind != ZoneKind.BloodWall)
                    continue;
                var v = BwOf(z);
                if (v == null || me == null)
                    continue;
                float t = KtClock - v.Show.At, near = (z.Owner == game.MyId ? 1f : 0.6f) * Mathf.Clamp01(1.5f - me.Pos.DistanceTo(z.Pos) / 450f);
                if (!v.Up && t > Game.WallUp + 0.03f)
                {
                    v.Up = true;
                    Rattle(12f * near, 0.24f);
                }
                if (!v.Fell && t > v.End + 0.24f)
                {
                    v.Fell = true;
                    Rattle(8f * near, 0.2f);
                }
            }
            if (bwVis.Count == 0)
                return;
            bwGone.Clear();
            foreach (var k in bwVis)
                if (k.Value.Show.Salt == pwSalt && !game.Zones.ContainsKey(k.Value.Z.Id))
                    bwGone.Add(k.Key);
            foreach (int id in bwGone)
            {
                var v = bwVis[id];
                if (KtClock - v.Show.At < v.End + Game.WallFall * 0.6f)  // (cleared away while it stood: a new room, the run's end)
                    vbShows.Remove(v.Show);
                bwVis.Remove(id);
            }
        }

        /// ZoneKind.BloodWall.
        void DrawBloodWall(Zone z, float t)
        {
            if (Ef3D)
                BwOf(z);  // (its show draws it: VbFloor, VbDraw3D)
            else
                DrawBloodWallFlat(z, t);
        }

        /// From above, drawn flat: the gash, the blood over it with its bright crest, thinning as it falls.
        void DrawBloodWallFlat(Zone z, float t)
        {
            float age = Game.WallAge(z), end = Game.WallEnd(z), fall = Mathf.Clamp01((age - end) / Game.WallFall);
            if (age < Game.WallTear)
                return;
            const int n = 30;
            for (int i = 0; i < n; i++)
            {
                float u = (i + 0.5f) / n, q = Mathf.Abs(2f * u - 1f);
                if (q > Mathf.Clamp01((age - Game.WallTear) / 0.16f) || !game.WallOpenAt(z, u))
                    continue;
                V2 a = Game.WallAt(z, i / (float)n), b = Game.WallAt(z, (i + 1f) / n), o = Game.WallOut(z, u);
                Line(a, b, 8f * (1f - fall), VbFloorC.WithAlpha(0.9f * (1f - fall)));
                float up = Mathf.Clamp01((age - Game.WallUp - Game.WallSweep * q) / 0.15f) * (1f - Mathf.Clamp01(fall * 5f));
                if (up <= 0f)
                    continue;
                float run = 2f * Mathf.Sin(u * 40f - t * 9f);
                Line(a, b, 2f * Game.WallHalf * up, VbMid.WithAlpha(0.85f * up));
                Line(a + o * (3f + run), b + o * (3f + run), 3f * up, VbHot.WithAlpha(0.9f * up));
            }
        }

        /// A shot stopping in the wall, drawn flat (the 3D view: BwSee).
        void DrawWallSplashFx(Effect fx, float f)
        {
            if (Ef3D)
                return;
            V2 dir = (fx.Pos2 - fx.Pos).Normalized();
            float e = 1f - (1f - f) * (1f - f);
            Circle(fx.Pos, (4f + fx.Radius) * (1f - f), VbPale.WithAlpha(0.8f * (1f - f)), 10);
            for (int k = 0; k < 6; k++)
            {
                float ang = dir.Angle + (SprayHash(fx.Pos.X * 0.13f + k * 1.7f) - 0.5f) * 1.8f, dist = (10f + 16f * SprayHash(fx.Pos.Y * 0.11f + k * 2.3f)) * e;
                Circle(fx.Pos + V2.FromAngle(ang) * dist, (1.2f + 1.3f * SprayHash(k + fx.Pos.X)) * (1f - f * 0.6f), BloodRed.WithAlpha(1f - f), 6);
            }
        }

        /// A hand of the wall's taking someone and throwing them off, drawn flat.
        void DrawWallGrabFx(Effect fx)
        {
            if (Ef3D || !game.Zones.TryGetValue((int)fx.Pos2.X, out var z) || z.Kind != ZoneKind.BloodWall)
                return;
            float a = fx.T - Game.WallGrab, k = Mathf.Clamp01(1f + a / Game.WallGrab) * (1f - Mathf.Clamp01((a - 0.2f) / 0.3f));
            if (k <= 0f)
                return;
            V2 from = Game.WallAt(z, fx.Radius), d = (fx.Pos - from).Normalized(), palm = from + d * ((18f + 24f * Mathf.Clamp01(a / 0.14f)) * k);
            Line(from, palm, 9f * k, VbMid);
            for (int i = -1; i <= 1; i++)
                Line(palm, palm + d.Rotated(0.5f * i) * (13f * k), 3.5f * k, VbHot);
        }
    }
}
