using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Vein Tether in the 3D view: Heartline and the Lamprey (rules: Core/VeinTether.cs, Core/Lamprey.cs; what was picked: Docs/VeinTetherRework.md).
    ///   - The body's moves are HemoClips.cs's: the hold (HmHold.Tether, in time with the beats: VtSee), HeartJerk and HeartTear as it bursts, Lamprey.
    ///   - VtTick, once a frame: where each beam ends and has just been (VtLine: every screen works the beam out for itself, its beats come from FxKind.Heartline),
    ///     whoever the lamprey has hold of put at its mouth (VtHolds, for LiftOf), and how your own blows feel.
    ///   - DrawVeins: the vein (VtTube) with its claw, a lump running home along it at each beat, its coils round whoever it's in, the heart in the other hand and
    ///     the ally's own vein; the burst; the lamprey, its gulps, and what it pours.
    /// The view from above (retired) keeps its plain beam (DrawVeinBeams, HemomancerLook.cs).
    public partial class ArenaApp
    {
        static readonly Rgba VtDeep = new Rgba(0.26f, 0.008f, 0.04f), VtWet = new Rgba(0.78f, 0.04f, 0.1f), VtHot = new Rgba(1f, 0.2f, 0.26f), VtRose = new Rgba(1f, 0.66f, 0.68f),
            VtPale = new Rgba(1f, 0.88f, 0.86f), VtBone = new Rgba(0.96f, 0.9f, 0.8f), VtFlesh = new Rgba(0.62f, 0.08f, 0.13f), VtMend = new Rgba(0.45f, 1f, 0.55f);
        const float VtChest = 24f, VtLag = 0.06f, VtGone = 0.3f, VtMemory = 1.3f, VtSpotEvery = 0.05f, VtBeatOver = 0.36f;
        const float VtSqueeze = 0.48f;  // when HmHold.Tether squeezes the heart (HemoClips.cs)

        struct VtSeen { public float T; public V2 At; public float Z; }

        /// One player's beam as this screen sees it.
        sealed class VtLine
        {
            public Player P;
            public bool On, Hits;
            public float From = -9f, Off = -9f, Beat = -9f, Latched = -9f, LastSpot = -9f;  // since when it's been held, let go; the last beat; when it last found somebody new
            public int Foe, Heart, Steps;          // who is first on it; whom it beats in, and how far it has swelled
            public float Swell, Wide = 1f;
            public Vector3 Tip;
            public readonly List<VtSeen> Was = new List<VtSeen>(), Spots = new List<VtSeen>();  // where its end has been; what it has dripped
        }
        readonly Dictionary<int, VtLine> vtLines = new Dictionary<int, VtLine>();
        readonly Dictionary<int, float> vtHeld = new Dictionary<int, float>();
        readonly Dictionary<Effect, int> vtFelt = new Dictionary<Effect, int>();
        readonly List<Enemy> vtHits = new List<Enemy>();

        /// How high the lamprey has it.
        bool VtHolds(Enemy e, out float z) => vtHeld.TryGetValue(e.Id, out z);

        static int VtSeed(Effect fx) => ((int)fx.Pos.X * 3 + (int)fx.Pos.Y * 7) & 1023;
        static float VtBump(float u, float at, float wide) { float d = (u - at) / wide; return Mathf.Exp(-d * d); }

        // --- What goes on --------------------------------------------------------------------------------------------------------

        /// HmSee: a beat, a burst, or the Alt.
        void VtSee(Effect fx)
        {
            var p = BlbOwner((int)fx.Pos2.X);
            int code = (int)fx.Pos2.Y;
            if (p == null)
                return;
            if (fx.Kind == FxKind.Lamprey)
            {
                if (code == Game.LampreyFxStart || code == Game.LampreyFxCut)
                    HmPlay(p, code == Game.LampreyFxCut ? HmMove.None : HmMove.Lamprey, fx.T);
                return;
            }
            var s = VtLineOf(p);
            bool burst = code >= Game.HlFxBurst;
            s.Steps = burst ? 0 : code;
            s.Heart = burst ? 0 : Mathf.RoundToInt(fx.Radius);
            if (burst)
                HmPlay(p, game.BeamOn(p) ? HmMove.HeartJerk : HmMove.HeartTear, fx.T);
            else
            {
                s.Beat = KtClock - fx.T;
                if (HmHas(p) && HmBodyOf(p).Hold == HmHold.Tether)
                    HmBodyOf(p).Held = s.Beat - VtSqueeze;  // (its hands squeeze in time)
            }
            if (p.Id == game.MyId && fx.T < 0.2f)
                OrbBlow(burst && code == Game.HlFxBurst + Game.HlSteps ? 0.04f : 0f, burst ? 3f * (code - Game.HlFxBurst) : 0.7f * code);  // ClipFeel.cs
            if (burst && In3D)
                blasts.Add(new BlastSeen { At = fx.Pos, R = fx.Radius, T = juiceClock });  // BodyBlows.cs
        }

        VtLine VtLineOf(Player p)
        {
            if (!vtLines.TryGetValue(p.Id, out var s))
                vtLines[p.Id] = s = new VtLine();
            s.P = p;
            return s;
        }

        /// Once a frame, before the bodies.
        void VtTick()
        {
            vtHeld.Clear();
            float now = KtClock;
            foreach (var p in game.Players.Values)
            {
                bool on = game.BeamOn(p);
                if (on || vtLines.ContainsKey(p.Id))
                    VtFollow(VtLineOf(p), on, now);
            }
            foreach (var fx in FxOf(FxKind.Lamprey))
                if ((int)fx.Pos2.Y == Game.LampreyFxStart && game.Players.TryGetValue((int)fx.Pos2.X, out var p))
                    VtSwallows(fx, p);
            if (vtFelt.Count > 8)
                vtFelt.Clear();
        }

        void VtFollow(VtLine s, bool on, float now)
        {
            var p = s.P;
            if (on != s.On)
            {
                s.On = on;
                if (on)
                {
                    s.From = now;
                    s.Foe = 0;
                    s.Was.Clear();
                }
                else
                    s.Off = now;
            }
            s.Was.RemoveAll(w => w.T > now || now - w.T > VtMemory);
            s.Spots.RemoveAll(w => w.T > now || now - w.T > VtMemory);
            if (!on)
            {
                s.Steps = 0;
                s.Heart = 0;
                return;
            }
            float range = p.Weapon.Reach * (1f + p.Weapon.Grow * game.ExtraShots(p)) * p.Stats.ShotSpeedMult;
            s.Wide = Game.AreaMult(p);
            V2 from = p.Disp + V2.FromAngle(p.Aim) * p.Def.BodyR;
            V2 end = game.BeamEnd(from, p.Aim, range, p.Stats.Pierce, vtHits, true, p.Id, Game.VeinBeamHalfWidth * s.Wide);
            s.Hits = end.DistanceTo(from) < range - 1f;
            int foe = vtHits.Count > 0 ? vtHits[0].Id : 0;
            if (foe != s.Foe)
            {
                s.Foe = foe;
                if (foe != 0)
                    s.Latched = now;
            }
            if (s.Hits && vtHits.Count > 0)
            {
                var last = vtHits[vtHits.Count - 1];
                s.Tip = Orb3(V2.Lerp(end, last.Disp, 0.7f), VtChest + LiftOf(last));
            }
            else
                s.Tip = Orb3(end, VtChest);
            s.Was.Insert(0, new VtSeen { T = now, At = OrbXY(s.Tip), Z = s.Tip.z });
            s.Swell = Mathf.MoveTowards(s.Swell, s.Foe == s.Heart ? s.Steps : 0f, Time.deltaTime / 0.1f);
            if (now - s.LastSpot > VtSpotEvery && s.Hits)
            {
                s.LastSpot = now;
                int id = Mathf.RoundToInt(now / VtSpotEvery);
                s.Spots.Add(new VtSeen { T = now, At = OrbXY(s.Tip) + V2.FromAngle(OrbRnd(id) * 6.28f) * (12f * OrbRnd(id + 3)), Z = 2f + 3.4f * OrbRnd(id + 11) });
            }
        }

        /// Where the beam's end was `ago` s ago.
        static Vector3 VtBack(VtLine s, float now, float ago)
        {
            for (int i = 1; i < s.Was.Count; i++)
                if (now - s.Was[i].T >= ago)
                {
                    VtSeen a = s.Was[i - 1], b = s.Was[i];
                    float u = OrbLin(now - ago, b.T, Mathf.Max(b.T + 0.001f, a.T));
                    return Vector3.Lerp(Orb3(b.At, b.Z), Orb3(a.At, a.Z), u);
                }
            return s.Was.Count > 0 ? Orb3(s.Was[s.Was.Count - 1].At, s.Was[s.Was.Count - 1].Z) : s.Tip;
        }

        /// What a lamprey's effects have said so far.
        struct VtBeast
        {
            public Player P;
            public float T, Wide, PourR, Short;  // Short: how much sooner its run ends, latched on to somebody too heavy to swallow
            public bool Cut;
            public V2 You, Dir, Lips, End, Spot;
        }

        VtBeast VtBeastOf(Effect start, Player p)
        {
            var b = new VtBeast { P = p, T = start.T, Wide = Game.LampreyHalfW, PourR = Game.LampreyHealR, You = p.Disp, Spot = p.Disp };
            b.End = p.Disp + V2.FromAngle(p.Aim) * Game.LampreyReach;  // (until it's told)
            V2 root = p.Disp;
            Enemy heavy = null;
            bool held = false;
            b.Short = 1f;
            foreach (var fx in FxOf(FxKind.Lamprey))
            {
                if ((int)fx.Pos2.X != p.Id || fx.T > start.T + 0.03f)
                    continue;
                int code = (int)fx.Pos2.Y;
                held |= code >= Game.LampreyFxIn && code < Game.LampreyFxHeavy;
                if (code == Game.LampreyFxHeavy && heavy == null)
                    game.Enemies.TryGetValue(Mathf.RoundToInt(fx.Radius), out heavy);
                switch (code)
                {
                    case Game.LampreyFxLine: b.End = fx.Pos; b.Wide = fx.Radius; root = start.Pos; break;
                    case Game.LampreyFxPour: b.Spot = fx.Pos; b.PourR = fx.Radius; break;
                    case Game.LampreyFxCut: b.Cut = true; break;
                }
            }
            b.Lips = Game.LampreyLips(root, b.End);
            b.Dir = (b.End - root).Normalized();
            if (heavy != null && !held)  // it drinks where that one stands
            {
                V2 to = heavy.Disp - root;
                float far = b.Lips.DistanceTo(root), at = Mathf.Clamp(to.X * b.Dir.X + to.Y * b.Dir.Y - heavy.Radius * 0.6f, 40f, far);
                b.Lips = root + b.Dir * at;
                b.Short = at / far;
            }
            return b;
        }

        static readonly float[] VtLampreyAt = { Game.LampreyBurst, Game.LampreyFull, Game.LampreyGulps[0], Game.LampreyGulps[1], Game.LampreyGulps[2], Game.LampreyPour }, VtLampreyHold = { 0f, 0.05f, 0f, 0f, 0f, 0.05f },
            VtLampreyPx = { 5f, 8f, 3f, 3f, 4f, 7f };

        /// Whoever it has is drawn at its mouth, bucking with it; and its blows felt.
        void VtSwallows(Effect start, Player p)
        {
            var b = VtBeastOf(start, p);
            if (!vtFelt.TryGetValue(start, out int n))
                n = 0;
            while (n < VtLampreyAt.Length && b.T >= VtLampreyAt[n])
            {
                if (p.Id == game.MyId && !b.Cut && b.T - VtLampreyAt[n] < 0.2f)
                    OrbBlow(VtLampreyHold[n], VtLampreyPx[n]);
                n++;
            }
            vtFelt[start] = n;
            if (b.Cut || b.T < Game.LampreyBurst || b.T > Game.LampreyDrop)
                return;
            Vector3 buck = b.T > Game.LampreyFull ? VtHead(b) - Orb3(b.Lips, 30f) : Vector3.zero;
            foreach (var fx in FxOf(FxKind.Lamprey))
            {
                int k = (int)fx.Pos2.Y - Game.LampreyFxIn;
                if ((int)fx.Pos2.X != p.Id || k < 0 || k >= Game.LampreyFxHeavy - Game.LampreyFxIn || fx.T > start.T + 0.03f || !game.Enemies.TryGetValue(Mathf.RoundToInt(fx.Radius), out var e) || e.Hp <= 0f)
                    continue;
                e.Disp = V2.Lerp(fx.Pos, b.Lips + Game.LampreyHolds(k), OrbEase(fx.T, 0f, 0.16f)) + OrbXY(buck);
                vtHeld[e.Id] = Mathf.Max(0f, 15f * OrbLin(fx.T, 0f, 0.08f) + buck.z * 0.5f) * (1f - OrbLin(b.T, Game.LampreyDrop - 0.06f, Game.LampreyDrop));
            }
        }

        // --- Drawn ---------------------------------------------------------------------------------------------------------------

        /// DrawArenaOver: everything of the Vein Tethers'.
        void DrawVeins()
        {
            if (!Ef3D)
                return;
            float now = KtClock;
            foreach (var s in vtLines.Values)
                if (game.Players.ContainsKey(s.P.Id) && s.P.VanishT <= 0f && (s.On || now - s.Off < VtGone || s.Spots.Count > 0))
                    VtHeartline(s, now);
            foreach (var fx in FxOf(FxKind.Heartline))
                if ((int)fx.Pos2.Y >= Game.HlFxBurst)
                    VtBurst(fx);
            foreach (var fx in FxOf(FxKind.Lamprey))
                if ((int)fx.Pos2.Y == Game.LampreyFxStart && game.Players.TryGetValue((int)fx.Pos2.X, out var p) && p.VanishT <= 0f)
                    VtLamprey(VtBeastOf(fx, p), VtSeed(fx));
        }

        // --- Heartline -------------------------------------------------------------------------------------------------------------

        void VtHeartline(VtLine s, float now)
        {
            var p = s.P;
            float held = now - s.From, off = s.On ? -1f : now - s.Off, beat = now - s.Beat, sq = VtBump(beat, 0.01f, 0.05f), big = s.On ? s.Swell : 0f, a = s.On ? 1f : 1f - OrbLin(off, 0.1f, VtGone);
            VtSwept(s, now, s.On ? 1f : 1f - OrbLin(off, 0f, VtGone));
            if (!s.On && off >= VtGone || s.Was.Count == 0)
                return;
            Vector3 hand = LtHand(p, 1, 7f), left = LtHand(p, -1, 4f);
            bool latched = s.Hits && s.Foe != 0;
            if (fxOn)
                LtGlow(p.Disp, 60f + 24f * sq, VtHot.WithAlpha((0.16f + 0.3f * sq) * a));
            // the vein itself: straight along your aim, its far end a moment behind when you swing it
            float shot = OrbLin(held, 0f, 0.07f), keep = s.On ? shot : 1f - OrbSoft(off, 0f, 0.22f), wave = s.On ? 2f + (1f - OrbLin(held, 0.07f, 0.32f)) * 6f : 18f;
            Func<float, Vector3> way = VtWay(s, hand, now, wave);
            Vector3 end = way(keep), tip = s.Tip;
            VtTube(way, 30, u =>
            {
                float w = 7f + 2.6f * big + 2f * u, c = 1f - OrbLin(beat, 0f, 0.24f);
                if (c > 0f && c < 1f)
                    w += (10f + 3f * big) * VtBump(u, c, 0.085f);
                return (w + 1.5f * Mathf.Sin(u * 40f + now * 42f)) * (0.8f + 0.2f * s.Wide);
            }, a, now, 0f, keep, 0.15f + 0.14f * big + 0.4f * sq);
            for (int i = 0; i < 8; i++)
                EfStick(way(i / 8f * keep) + new Vector3(0f, 0f, 2f + big), way((i + 1) / 8f * keep) + new Vector3(0f, 0f, 2f + big), 1f + 1.4f * big, 1f + 1.4f * big, VtPale.WithAlpha(0.75f * a), VtPale.WithAlpha(0.75f * a));
            VtClaw(end, end - way(keep * 0.9f), !s.On || held < 0.07f ? 1f : latched ? 0.2f : 0.8f, 11f + 1.5f * big, a);
            for (int v = 1; v <= p.Stats.Fan && s.On; v++)  // Barrage: a thinner one a stack, fanned like the shots
                VtSide(p, s, hand, (v % 2 == 1 ? 1f : -1f) * 0.14f * ((v + 1) / 2), now);
            if (s.On && latched && fxOn)
            {
                float w = 0.5f + 0.5f * Mathf.Sin(now * 42f);
                EfPuff(OrbXY(tip), tip.z, 17f + 4f * big + 5f * w, VtHot.WithAlpha(0.55f));
                for (int i = 0; i < (FxCalm ? 3 : 7); i++)
                {
                    float u = MathX.Fmod(OrbRnd(i) + now * 3f, 1f);
                    Vector3 d = OrbFace(OrbRnd(i + 20) * MathX.Tau) - EfV(V2.FromAngle(p.Aim), 0f) * 0.5f;
                    VtDrop(tip + d * (8f + 30f * u) - new Vector3(0f, 0f, 26f * u * u), d * 8f, 3.2f * (1f - 0.5f * u), 1f);
                }
            }
            // wound round them: a turn for every beat it has been held through
            if (s.On && latched && game.Enemies.TryGetValue(s.Foe, out var foe))
            {
                float r = Mathf.Max(13f, foe.Radius + 3f), lift = LiftOf(foe);
                VtCoil(foe.Disp, 5f + lift, 8f + 7f * big, r - 2f * sq, 3.6f + 0.6f * big, (0.7f + 0.8f * big) * OrbLin(now - s.Latched, 0f, 0.15f), now * 2f, now, 1f);
                for (int i = 0; i < 3; i++)
                    if (big > i + 0.5f)
                        EfBall(foe.Disp + V2.FromAngle(now * 3f + i * 2.1f) * (r + 6f), 30f + lift, 4.4f + 1.6f * sq, VtHot, 12);
            }
            LtPop(tip, 20f, s.On && latched ? now - s.Latched : -1f, 3 + s.Foe);
            // the heart in the other hand, and the ally's own vein out of it
            float born = OrbSoft(held, 0.02f, 0.2f) * a;
            if (born > 0.05f)
            {
                Vector3 heart = left + new Vector3(3f, 0f, 3f);
                EfPuff(OrbXY(heart), heart.z, 16f * born, VtHot.WithAlpha((0.22f + 0.4f * sq) * a));
                MsHeartForm(7600 + p.Id, OrbXY(heart), 8.5f * born * (1f - 0.2f * sq), heart.z - 7.6f * born, VtWet.Mix(VtHot, 0.25f + 0.6f * sq), sq, now, 1f);
                var ally = game.VeinAlly(p, true);
                if (ally != null && ally.VanishT <= 0f)
                {
                    Vector3 mate = Orb3(ally.Disp, VtChest);
                    V2 to = (ally.Disp - p.Disp).Normalized(), out1 = to * 20f + to.Orthogonal() * 12f, in1 = to * -28f + to.Orthogonal() * 12f;
                    VtTube(VtBez(heart, heart + new Vector3(out1.X, out1.Y, 22f), mate + new Vector3(in1.X, in1.Y, 30f), mate), 20, u =>
                    {
                        float w = 5f + 0.5f * big, c = OrbLin(beat, 0.14f, VtBeatOver);
                        return c > 0f && c < 1f ? w + 8f * VtBump(u, c, 0.1f) : w;
                    }, a, now, 0f, OrbSoft(held, 0.2f, 0.4f), 0.25f + 0.4f * sq);
                    VtFed(mate, beat - VtBeatOver + 0.04f);
                }
            }
            if (s.On && beat >= 0f && beat < 0.35f && fxOn)
            {
                float k = beat / 0.35f;
                EfBegin(p.Disp);
                EfWave(p.Disp, 20f + 60f * OrbEase(k, 0f, 1f), 26f * (1f - k), VtHot.WithAlpha(0.75f * (1f - k)), 36);
                EfEnd();
                if (latched)
                    LtPop(tip, 16f + 3f * big, beat, 50);
            }
        }

        static Func<float, Vector3> VtWay(VtLine s, Vector3 a, float now, float wave) => u =>
        {
            Vector3 b = VtBack(s, now, VtLag * u);
            V2 n = (OrbXY(b) - OrbXY(a)).Normalized().Orthogonal();
            float w = wave * Mathf.Sin(Mathf.Min(1f, u) * MathX.Pi) * Mathf.Sin(u * 13f - now * 26f);
            return a + (b - a) * u + new Vector3(n.X * w, n.Y * w, w * 0.5f);
        };

        void VtSide(Player p, VtLine s, Vector3 hand, float off, float now)
        {
            float range = p.Weapon.Reach * (1f + p.Weapon.Grow * game.ExtraShots(p)) * p.Stats.ShotSpeedMult, aim = p.Aim + off;
            V2 end = game.BeamEnd(p.Disp + V2.FromAngle(aim) * p.Def.BodyR, aim, range, p.Stats.Pierce, null, true, p.Id, Game.VeinBeamHalfWidth * s.Wide);
            Vector3 b = Orb3(end, VtChest), n = EfV(V2.FromAngle(aim).Orthogonal(), 0.5f);
            VtTube(u => Vector3.Lerp(hand, b, u) + n * (3f * Mathf.Sin(u * MathX.Pi) * Mathf.Sin(u * 13f - now * 26f + off * 9f)), 18, u => 5f + u, 1f, now, 0f, 1f, 0.15f);
            VtClaw(b, b - hand, 0.4f, 8f, 1f);
        }

        /// What the beam has just gone over: the floor lit under it, and its drips.
        void VtSwept(VtLine s, float now, float a)
        {
            EfBegin(s.P.Disp);
            EfDown();
            if (fxOn)
                for (int i = 0; i + 1 < s.Was.Count && now - s.Was[i + 1].T < 0.2f; i++)
                {
                    float a0 = 0.5f * a * (1f - (now - s.Was[i].T) / 0.2f), a1 = 0.5f * a * (1f - (now - s.Was[i + 1].T) / 0.2f);
                    VTri(s.P.Disp, VtHot.WithAlpha(0f), s.Was[i + 1].At, VtHot.WithAlpha(a1), s.Was[i].At, VtHot.WithAlpha(a0));
                }
            foreach (var d in s.Spots)
                Circle(d.At, d.Z, VtDeep.WithAlpha(0.85f * (1f - (now - d.T) / VtMemory)), 9);
            EfUp();
            EfEnd();
        }

        /// What built up in somebody goes off, and the blood runs home to you and your ally.
        void VtBurst(Effect fx)
        {
            int steps = (int)fx.Pos2.Y - Game.HlFxBurst, seed = VtSeed(fx);
            float t = fx.T, full = steps / (float)Game.HlSteps;
            Vector3 at = Orb3(fx.Pos, 26f);
            VtSplash(fx.Pos, fx.Radius, t, seed, 24f, 1f, 0.5f + 0.5f * full);
            LtPop(at, 24f + 20f * full, t, seed);
            if (!game.Players.TryGetValue((int)fx.Pos2.X, out var p))
                return;
            var ally = game.VeinAlly(p, true);
            int n = (FxCalm ? 2 : 4) * steps;
            VtHoming(at, Orb3(p.Disp, 28f), t, 0.02f, 0.3f, n, seed, 50f);
            VtFed(Orb3(p.Disp, VtChest), t - 0.32f);
            if (ally != null)
            {
                VtHoming(at, Orb3(ally.Disp, VtChest), t, 0.04f, 0.32f, n, seed + 9, 50f);
                VtFed(Orb3(ally.Disp, VtChest), t - 0.36f);
            }
        }

        // --- The Lamprey ------------------------------------------------------------------------------------------------------------

        /// Where its head is.
        static Vector3 VtHead(VtBeast b)
        {
            float t = b.T;
            Vector3 far = Orb3(b.Lips, 30f), from = Orb3(b.You + b.Dir * 26f, 27f), along = new Vector3(b.Dir.X, b.Dir.Y, 0f), side = new Vector3(-b.Dir.Y, b.Dir.X, 0f);
            if (t < Game.LampreyFull)
            {
                float u = Mathf.Min(1f, Game.LampreyOut(t) / b.Short);
                return Vector3.Lerp(from, far, u) + side * (13f * Mathf.Sin(u * 7f) * (1f - u)) + new Vector3(0f, 0f, 9f * Mathf.Sin(u * MathX.Pi));
            }
            float buck = 0f;
            foreach (float g in Game.LampreyGulps)
                buck += Mathf.Max(0f, Mathf.Sin(MathX.Pi * OrbLin(t, g - 0.06f, g + 0.12f)));
            Vector3 held = far - along * (16f * buck) + side * (7f * Mathf.Sin(t * 15f)) + new Vector3(0f, 0f, 13f * buck + 4f * Mathf.Sin(t * 21f));
            if (t < VtRear)
                return held;
            Vector3 mate = Orb3(b.Spot, 74f), high = Orb3(b.You + b.Dir * (0.55f * b.Lips.DistanceTo(b.You)), 98f);
            if (t < Game.LampreyAim)
            {
                float u = OrbSoft(t, VtRear, Game.LampreyAim);
                return Vector3.Lerp(held, high, u) + along * (18f * Mathf.Sin(MathX.Pi * u));
            }
            if (t < VtHome)
            {
                float u = OrbSoft(t, Game.LampreyAim, Game.LampreyPour);
                return Vector3.Lerp(high, mate, u * u) + new Vector3(0f, 0f, t > Game.LampreyPour ? 3f * Mathf.Sin(t * 60f) : 0f);
            }
            return Vector3.Lerp(mate, Orb3(b.You, 30f), OrbSoft(t, VtHome, VtIn));
        }
        const float VtRear = 1.22f, VtHome = 1.86f, VtIn = 2.08f;  // it rears up; it's on its way back in; it's in

        void VtLamprey(VtBeast b, int seed)
        {
            if (b.Cut)
                return;
            var p = b.P;
            float t = b.T;
            Vector3 hand = (LtHand(p, 1, 6f) + LtHand(p, -1, 6f)) * 0.5f;
            if (t < Game.LampreyBurst)
            {
                // the blood runs to both arms and winds up them
                float k = OrbLin(t, 0.02f, Game.LampreyBurst);
                LtGlow(OrbXY(hand), 60f, VtHot.WithAlpha(0.45f * k));
                for (int i = 0; i < (FxCalm ? 6 : 16); i++)
                {
                    float u = MathX.Fmod(OrbRnd(i) + t * 3f, 1f);
                    Vector3 q = hand + OrbFace(OrbRnd(i + 8) * MathX.Tau) * (46f * (1f - u));
                    VtDrop(q, (hand - q) * 0.2f, 2f + 2f * u, k);
                }
                for (int i = -1; i <= 1; i += 2)
                {
                    Vector3 h = LtHand(p, i, 0f);
                    VtCoil(OrbXY(h), h.z - 5f, 9f, 5f + 4f * k, 4f + 4f * k, 1.6f, t * 14f * i, t, 1f);
                }
                return;
            }
            if (t < VtIn)
                VtBody(b, hand);
            else
                LtPop(Orb3(b.You, 30f), 20f, t - VtIn, seed);
            LtPop(Orb3(b.You + b.Dir * 24f, 27f), 44f, t - Game.LampreyBurst, seed + 4);
            VtSplash(b.Lips, 62f, t - Game.LampreyFull, seed + 8, 22f);
            foreach (float g in Game.LampreyGulps)
            {
                var then = b;
                then.T = g;
                LtPop(VtHead(then), 32f, t - g, seed + (int)(g * 90f));
            }
            if (t < Game.LampreyDrop)
                foreach (var fx in FxOf(FxKind.Lamprey))
                    if ((int)fx.Pos2.X == p.Id && (int)fx.Pos2.Y >= Game.LampreyFxIn && fx.T < t)
                        LtPop(Orb3(fx.Pos, 22f), 24f, fx.T, seed + (int)fx.Pos2.Y);
            VtPours(b, seed);
        }

        void VtBody(VtBeast b, Vector3 hand)
        {
            float t = b.T, over = OrbSoft(t, VtRear, 1.42f), grown = OrbSoft(t, Game.LampreyBurst, 0.4f) * (1f - 0.75f * OrbSoft(t, VtHome, VtIn)) * (b.Wide / Game.LampreyHalfW);
            bool up = t > VtRear;
            Vector3 head = VtHead(b);
            V2 to = (OrbXY(head) - OrbXY(hand)).Normalized(), across = to.Orthogonal();
            float len = (head - hand).magnitude;
            Vector3 dir = new Vector3(to.X, to.Y, 0f), side = new Vector3(across.X, across.Y, 0f);
            var spine = VtBez(hand, hand + dir * (len * 0.34f) + new Vector3(0f, 0f, 6f + 44f * over), Vector3.Lerp(head - dir * (len * 0.3f) + new Vector3(0f, 0f, 8f), head - dir * 26f + new Vector3(0f, 0f, 66f), over), head);
            Func<float, Vector3> way = u =>
            {
                float w = Mathf.Sin(MathX.Pi * Mathf.Min(1f, u * 1.04f)) * (up ? 6f : 15f) * (1f - 0.5f * over);
                return spine(u) + side * (w * Mathf.Sin(u * 9f - t * 17f)) + new Vector3(0f, 0f, 0.5f * w * Mathf.Cos(u * 7f - t * 13f));
            };
            Func<float, float> wide = u =>
            {
                float w = (10f + 25f * Mathf.Pow(u, 0.7f)) * (1f - 0.24f * VtBump(u, 0.87f, 0.06f));
                foreach (float g in Game.LampreyGulps)  // a lump on its way down for every gulp
                {
                    float q = 1f - OrbLin(t, g, g + 0.34f);
                    if (t > g && q > 0f)
                        w += 17f * VtBump(u, q * 0.95f, 0.07f);
                }
                if (t > 1.4f && t < 1.84f)  // and all of it up again
                    w += 15f * VtBump(u, OrbLin(t, 1.4f, Game.LampreyPour + 0.04f) * 1.05f, 0.11f) + (t > Game.LampreyPour ? 3f * Mathf.Sin(u * 20f - t * 50f) + 3f : 0f);
                return w * grown;
            };
            V2 mid = OrbXY(Vector3.Lerp(hand, head, 0.5f));
            if (fxOn)
                LtGlow(mid, 120f, VtHot.WithAlpha(0.22f));
            VtShade(way, wide, mid);
            VtTube(way, 54, wide, 1f, t, 0f, 0.985f, 0.05f, 0.42f);
            for (int i = 0; i < 13; i++)  // a crest down its back
            {
                float u = 0.14f + 0.058f * i, w = wide(u);
                Vector3 q = way(u), d = (way(u + 0.01f) - q).normalized;
                EfCrystal(q + new Vector3(0f, 0f, w * 0.4f), q + new Vector3(0f, 0f, w * 0.5f + 5f + 9f * u) - d * (7f + 5f * u), 2.2f + 1.6f * u, VtDeep, VtBone.Mix(VtWet, 0.25f), 0.3f);
            }
            float lit = 0f;
            foreach (float g in Game.LampreyGulps)
                lit = Mathf.Max(lit, VtBump(t, g, 0.06f));
            for (int s = -1; s <= 1; s += 2)  // gills that glow as it drinks
                for (int i = 0; i < 5; i++)
                {
                    float u = 0.9f - 0.024f * i;
                    Vector3 q = way(u) + EfV((OrbXY(way(u + 0.01f)) - OrbXY(way(u))).Normalized().Orthogonal(), 0f) * (s * wide(u) * 0.42f);
                    EfPuff(OrbXY(q), q.z + 2f, 3.4f + 2f * lit, VtRose.WithAlpha(0.7f + 0.3f * lit));
                }
            bool pours = up && t > 1.48f;
            float gape = t < Game.LampreyFull ? 1.25f : t < VtRear ? 0.95f : t < 1.5f ? 0.85f : t < 1.84f ? 1.3f + 0.08f * Mathf.Sin(t * 80f) : 0.7f;
            VtMaw(head, pours ? new Vector3(0.1f, 0.35f, -1f).normalized : ((head - way(0.93f)).normalized + new Vector3(0f, 0.75f, 0.3f)).normalized, wide(0.985f) * 0.56f * gape, lit);
        }

        /// Its shadow along the floor.
        void VtShade(Func<float, Vector3> way, Func<float, float> wide, V2 mid)
        {
            const int n = 24;
            EfBegin(mid);
            EfDown();
            Rgba no = new Rgba(0f, 0f, 0f, 0f);
            V2 a = V2.Zero, ea = V2.Zero;
            for (int i = 0; i <= n; i++)
            {
                float u = i / (float)n;
                V2 b = OrbXY(way(u)), eb = (OrbXY(way(u + 0.01f)) - OrbXY(way(u - 0.01f))).Normalized().Orthogonal() * (wide(u) * 0.6f);
                if (i > 0)
                {
                    Rgba sh = new Rgba(0f, 0f, 0f, 0.42f * Mathf.Min(1f, (n - i) / 5f));
                    VQuad(a, sh, b, sh, b + eb, no, a + ea, no);
                    VQuad(a, sh, b, sh, b - eb, no, a - ea, no);
                }
                a = b;
                ea = eb;
            }
            EfUp();
            EfEnd();
        }

        /// Its round mouth, opening along `open`: a dark throat, a lip, rings of teeth.
        void VtMaw(Vector3 head, Vector3 open, float r, float lit)
        {
            const int n = 18;
            Vector3 x = Vector3.Cross(open, Mathf.Abs(open.z) > 0.9f ? new Vector3(1f, 0f, 0f) : new Vector3(0f, 0f, 1f)).normalized, y = Vector3.Cross(open, x), lip = head + open * 6f;
            Func<int, Vector3> at = i => x * Mathf.Cos(i * MathX.Tau / n) + y * Mathf.Sin(i * MathX.Tau / n);
            EfSolidAt(OrbXY(head));
            for (int i = 0; i < n; i++)
                EfTriCam(EfCam(lip), EfCam(lip + at(i) * (r * 0.94f)), EfCam(lip + at(i + 1) * (r * 0.94f)), EfInk(new Rgba(0.05f, 0f, 0.01f)), EfInk(VtDeep), EfInk(VtDeep));
            EfSolidDone();
            Rgba gum = VtFlesh.Mix(VtHot, 0.35f + 0.4f * lit);
            for (int i = 0; i < n; i++)
            {
                Vector3 u0 = at(i), u1 = at(i + 1);
                EfStick(lip + u0 * r, lip + u1 * r, 8f, 8f, VtDeep, VtDeep);
                EfStick(lip + u0 * r, lip + u1 * r, 6f, 6f, gum, gum);
                if (i % 2 != 0)
                    continue;
                EfCrystal(lip + u0 * (r * 0.9f), lip + u0 * (r * 0.42f) + open * 5f, 2.5f, VtBone, 0.15f);
                EfCrystal(lip + u1 * (r * 0.6f) - open, lip + u1 * (r * 0.24f) + open * 2f, 1.7f, VtBone.Mix(VtWet, 0.3f), 0.15f);
                EfCrystal(lip + u1 * r, lip + u1 * (r * 1.16f) + open * 9f, 2.3f, VtBone, 0.2f);
            }
        }

        /// Brought up again over the ally: a fall of blood, a pool of it, and everyone in it mended.
        void VtPours(VtBeast b, int seed)
        {
            float t = b.T, g = t - Game.LampreyPour, pour = 1f - OrbLin(t, 1.8f, 1.9f), R = b.PourR;
            if (g <= 0f)
                return;
            LtPuddle(b.Spot, R * OrbEase(g, 0f, 0.3f), t, 1f - OrbLin(t, 2.05f, 2.4f), seed);
            if (pour > 0f)
            {
                Vector3 lip = VtHead(b) - new Vector3(0f, 0f, 6f), foot = Orb3(b.Spot, 2f);
                VtTube(u => Vector3.Lerp(lip, foot, u) + new Vector3(2f * Mathf.Sin(u * 9f - t * 50f), 0f, 0f), 10, u => (22f + 10f * u + 3f * Mathf.Sin(u * 14f - t * 60f)) * pour, 0.72f, t, 0f, OrbLin(g, 0f, 0.06f), 0.6f);
                for (int i = 0; i < (FxCalm ? 7 : 20); i++)
                {
                    float u = MathX.Fmod(OrbRnd(i) + t * 2.4f, 1f);
                    V2 d = V2.FromAngle(OrbRnd(i + 20) * MathX.Tau);
                    VtDrop(Orb3(b.Spot + d * (16f + (R - 16f) * u), 6f + 120f * u * (1f - u) * (0.5f + OrbRnd(i + 40))), new Vector3(d.X, d.Y, 1f - 2f * u) * 9f, 2.4f + 2.4f * OrbRnd(i + 50), 1f);
                }
            }
            if (g < 0.5f)
            {
                float k = g / 0.5f;
                EfBegin(b.Spot);
                EfWave(b.Spot, R * OrbEase(k, 0f, 1f), 40f * (1f - k), VtHot.WithAlpha(0.9f * (1f - k)), 44);
                EfWave(b.Spot, R * 0.78f * OrbEase(k, 0f, 1f), 34f * (1f - k), VtMend.WithAlpha(0.8f * (1f - k)), 40);
                EfEnd();
            }
        }

        // --- Of blood and flesh -----------------------------------------------------------------------------------------------------

        static Func<float, Vector3> VtBez(Vector3 a, Vector3 b, Vector3 c, Vector3 d) => u =>
        {
            float v = 1f - u;
            return a * (v * v * v) + b * (3f * v * v * u) + c * (3f * v * u * u) + d * (u * u * u);
        };

        const int VtMost = 60;
        static readonly Vector3[] vtAt = new Vector3[VtMost + 1], vtCam = new Vector3[VtMost + 1], vtSide = new Vector3[VtMost + 1];
        static readonly float[] vtR = new float[VtMost + 1], vtFar = new float[VtMost + 1];

        /// A living vessel along `way` in `n` lengths: a dark rim, wet walls lit from above, a run of light, a vein winding round it, and its glow on the dark.
        /// `hot`: how lit it is. `band`: how ringed, like a worm.
        void VtTube(Func<float, Vector3> way, int n, Func<float, float> wide, float a, float t, float from = 0f, float to = 1f, float hot = 0f, float band = 0f)
        {
            if (a <= 0.01f || to - from < 0.004f)
                return;
            n = Mathf.Min(n, VtMost);
            for (int i = 0; i <= n; i++)
            {
                float u = Mathf.Lerp(from, to, i / (float)n);
                vtAt[i] = way(u);
                vtAt[i].z = Mathf.Max(1.2f, vtAt[i].z);
                vtCam[i] = EfCam(vtAt[i]);
                vtR[i] = Mathf.Max(0.3f, wide(u) * 0.5f);
                vtFar[i] = i > 0 ? vtFar[i - 1] + (vtAt[i] - vtAt[i - 1]).magnitude : 0f;
            }
            for (int i = 0; i <= n; i++)
            {
                vtSide[i] = EfAcross(vtAt[Mathf.Min(n, i + 1)] - vtAt[Mathf.Max(0, i - 1)]);
                if (i > 0 && Vector3.Dot(vtSide[i], vtSide[i - 1]) < 0f)
                    vtSide[i] = -vtSide[i];
            }
            Rgba wall = VtWet.Mix(VtHot, hot);
            EfBegin(OrbXY(vtAt[n / 2]));
            EfUp();
            for (int e = 0; e <= n; e += n)  // (round ends)
                if (vtR[e] > 1.8f)
                {
                    EfBall(OrbXY(vtAt[e]), vtAt[e].z, vtR[e] + VtRim(vtR[e]), VtDeep.WithAlpha(a), 10);
                    EfBall(OrbXY(vtAt[e]), vtAt[e].z, vtR[e], wall.WithAlpha(a), 10);
                }
            for (int i = 0; i < n; i++)
            {
                int j = i + 1;
                EfSliceAt((OrbXY(vtAt[i]) + OrbXY(vtAt[j])) * 0.5f);
                float rp = vtR[i], rq = vtR[j], kp = EfTurned(vtSide[i]), kq = EfTurned(vtSide[j]);
                float dim0 = band > 0f ? 1f - band * (0.5f + 0.5f * Mathf.Sin(vtFar[i] * 0.62f)) : 1f, dim1 = band > 0f ? 1f - band * (0.5f + 0.5f * Mathf.Sin(vtFar[j] * 0.62f)) : 1f;
                if (fxOn)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Color g0 = EfInk(VtHot.WithAlpha((0.2f + 0.35f * hot) * a)), g1 = EfInk(VtHot.WithAlpha(0f));
                        EfQuadCam(vtCam[i], vtCam[j], vtCam[j] + vtSide[j] * (s * (rq * 2f + 4f)), vtCam[i] + vtSide[i] * (s * (rp * 2f + 4f)), g0, g0, g1, g1);
                    }
                float r0 = 1f + VtRim(rp) / rp, r1 = 1f + VtRim(rq) / rq;
                Color dark = EfInk(VtDeep.WithAlpha(a));
                VtStrip(i, r0, -r0, r1, -r1, dark, dark, dark, dark);
                float k = (kp + kq) * 0.5f;
                for (int x = 0; x < 4; x++)
                {
                    float x0 = VtFacets[x], x1 = VtFacets[x + 1];
                    Rgba c0 = VtLit(x0, k, wall), c1 = VtLit(x1, k, wall);
                    VtStrip(i, x0, x1, x0, x1, EfInk(EfShade(c0, dim0).WithAlpha(a)), EfInk(EfShade(c0, dim1).WithAlpha(a)), EfInk(EfShade(c1, dim1).WithAlpha(a)), EfInk(EfShade(c1, dim0).WithAlpha(a)));
                }
                float w0 = vtFar[i] * 0.16f - t * 5f, w1 = vtFar[j] * 0.16f - t * 5f;
                if (rp + rq > 4f && Mathf.Cos(w0) > -0.2f)  // the vein round it, where it's on this side
                {
                    float v0 = 0.72f * Mathf.Sin(w0), v1 = 0.72f * Mathf.Sin(w1), fat = 0.13f + 0.5f / rp;
                    Color c = EfInk(VtDeep.WithAlpha(0.7f * a));
                    VtStrip(i, v0 - fat, v0 + fat, v1 - fat, v1 + fat, c, c, c, c);
                }
                float h0 = 0.45f * kp, h1 = 0.45f * kq, hw = band > 0f ? 0.09f : 0.16f, gloss = (band > 0f ? 0.5f : 1f) * a;
                Color s0 = EfInk(VtPale.WithAlpha(gloss * (0.55f + 0.45f * Mathf.Sin(vtFar[i] * 0.21f + t * 9f)))), s1 = EfInk(VtPale.WithAlpha(gloss * (0.55f + 0.45f * Mathf.Sin(vtFar[j] * 0.21f + t * 9f))));
                VtStrip(i, h0 - hw, h0 + hw, h1 - hw, h1 + hw, s0, s1, s1, s0);
            }
            EfEnd();
        }
        static readonly float[] VtFacets = { 1f, 0.55f, 0f, -0.55f, -1f };
        static float VtRim(float r) => Mathf.Min(1.4f, 0.2f + 0.5f * r);

        /// How its wall looks `x` of the way across it, that side turned `k` up to the light.
        static Rgba VtLit(float x, float k, Rgba wall)
        {
            k *= x;
            return k > 0f ? wall.Mix(wall.Mix(VtHot, 0.45f), k).Mix(VtDeep, 0.45f * Mathf.Pow(Mathf.Abs(x), 6f)) : wall.Mix(wall.Mix(VtDeep, 0.72f), -k);
        }

        /// A strip of length `i` of the tube being drawn, from a to b across its near end and c to d across its far one (in its radii).
        void VtStrip(int i, float a, float b, float c, float d, Color near0, Color far0, Color far1, Color near1)
        {
            Vector3 p = vtCam[i], q = vtCam[i + 1], sp = vtSide[i] * vtR[i], sq = vtSide[i + 1] * vtR[i + 1];
            EfQuadCam(p + sp * a, q + sq * c, q + sq * d, p + sp * b, near0, far0, far1, near1);
        }

        void VtDrop(Vector3 p, Vector3 go, float s, float a)
        {
            if (a <= 0.02f || p.z < 0.7f || s < 0.2f)
                return;
            go = HmCap(go, 4f + 2.6f * s);
            float r = s * 0.55f;
            Rgba c = VtWet.Mix(VtHot, 0.35f);
            EfStick(p, p - go, 2f * r + 1.3f, 0.5f, VtDeep.WithAlpha(a), VtDeep.WithAlpha(a * 0.6f));
            EfBall(OrbXY(p), p.z, r + 0.8f, VtDeep.WithAlpha(a), 8);
            EfStick(p, p - go * 0.86f, 1.9f * r, 0.3f, c.WithAlpha(a), VtWet.WithAlpha(a));
            EfBall(OrbXY(p), p.z, r, c.WithAlpha(a), 8);
            if (s > 2f)
                EfBall(OrbXY(p) + new V2(-r * 0.3f, 0f), p.z + r * 0.4f, r * 0.3f, VtPale.WithAlpha(a), 5);
        }

        /// Blood going off: a pool, rings, gouts that arc over, drops. `power`: how much of it.
        void VtSplash(V2 at, float R, float age, int seed, float z = 18f, float life = 1f, float power = 1f)
        {
            if (age < 0f || age > life)
                return;
            float e = OrbEase(age, 0f, 0.26f), k = OrbLin(age, 0f, 0.4f);
            if (k < 1f)
            {
                EfBegin(at);
                EfWave(at, R * e, 7f * (1f - k) + 1f, VtPale.WithAlpha(0.9f * (1f - k)), 44);
                if (fxOn)
                {
                    EfWave(at, R * 0.95f * e, (0.5f * R + 12f) * power * (1f - k), VtWet.WithAlpha(0.95f * (1f - k)), 44);
                    EfWave(at, R * 0.6f * e, (0.7f * R + 14f) * power * (1f - k), VtHot.WithAlpha(0.8f * (1f - k)), 36);
                }
                EfEnd();
            }
            if (!fxOn)
                return;
            LtPuddle(at, R * 0.8f * (0.6f + 0.4f * power) * OrbEase(age, 0.02f, 0.3f), age, 1f - OrbLin(age, 0.35f * life, life), seed);
            LtGlow(at, R * 1.5f, VtHot.WithAlpha(0.55f * (1f - k)));
            if (age < 0.13f)
            {
                float q = age / 0.13f;
                EfPuff(at, z, R * (0.42f + 0.3f * q), VtHot.WithAlpha(0.5f * (1f - q)));
                EfPuff(at, z, R * (0.2f + 0.16f * q), VtPale.WithAlpha(0.8f * (1f - q)));
            }
            int n = FxCalm ? 4 : Mathf.RoundToInt(11f * power);
            for (int i = 0; i < n && age < 0.46f; i++)  // gouts: a round head, a tail that thins behind it
            {
                float q = OrbLin(age, 0f, 0.46f), fr = R * (0.55f + 0.6f * OrbRnd(i + seed + 9)), up = R * (0.16f + 0.5f * OrbRnd(i + seed + 19)) * power, late = 0.25f * OrbRnd(i + seed + 27);
                float h = OrbEase(q, late * 0.3f, 0.8f + late), tail = Mathf.Max(0f, h - 0.34f * (1f - 0.55f * h)), w = Mathf.Min(13f, 3f + R * 0.095f) * (0.6f + 0.6f * OrbRnd(i + seed + 33)) * (1f - 0.55f * q);
                if (h <= 0.02f || h >= 0.995f)
                    continue;
                V2 d = V2.FromAngle((i + 0.8f * OrbRnd(i + seed)) * MathX.Tau / n);
                Func<float, Vector3> o = u => Orb3(at + d * (fr * u), z * (1f - u) + up * 4f * u * (1f - u));
                VtTube(o, 6, u => w * (0.12f + 0.88f * Mathf.Pow(Mathf.Clamp01((u - tail) / (h - tail)), 1.4f)), 1f, age, tail, h, 0.25f);
            }
            for (int i = 0; i < (FxCalm ? 8 : Mathf.RoundToInt(30f * power)); i++)
            {
                float an = OrbRnd(i + seed + 31) * MathX.Tau, sp = R * (1f + 2.4f * OrbRnd(i + seed + 47)), vz = 60f + 190f * OrbRnd(i + seed + 61);
                V2 d = V2.FromAngle(an);
                VtDrop(new Vector3(at.X + d.X * sp * age, at.Y + d.Y * sp * age, z + vz * age - 270f * age * age), new Vector3(d.X * sp, d.Y * sp, vz - 540f * age) * 0.05f, 1.8f + 3.4f * OrbRnd(i + seed + 73), 1f);
            }
        }

        /// The bone claw at the beam's end: `open` wide (1) or shut (0).
        void VtClaw(Vector3 p, Vector3 dir, float open, float s, float a)
        {
            if (a <= 0.02f || dir.magnitude < 0.01f)
                return;
            dir = dir.normalized;
            Vector3 x = Vector3.Cross(dir, new Vector3(0f, 0f, 1f)).normalized, y = Vector3.Cross(dir, x);
            EfPuff(OrbXY(p), p.z, s * 0.7f, VtHot.WithAlpha(0.5f * a));
            EfBall(OrbXY(p), p.z, s * 0.36f, VtWet.WithAlpha(a), 10);
            for (int i = 0; i < 4; i++)
            {
                float an = i * MathX.Tau / 4f + 0.78f;
                Vector3 n = x * Mathf.Cos(an) + y * Mathf.Sin(an), k = p + dir * (s * 0.45f) + n * (s * (0.3f + 0.5f * open)), e = p + dir * (s * 1.35f) + n * (s * (0.06f + 0.5f * open));
                EfStick(p, k, s * 0.3f + 1.3f, s * 0.26f + 1.3f, VtDeep.WithAlpha(a), VtDeep.WithAlpha(a));
                EfStick(p, k, s * 0.28f, s * 0.24f, VtBone.Mix(VtWet, 0.35f).WithAlpha(a), VtBone.WithAlpha(a));
                EfCrystal(k, e, s * 0.13f, VtBone.WithAlpha(a), 0.1f);
            }
        }

        /// Wound round something: `turns` of a vessel, climbing `h` from `z`.
        void VtCoil(V2 at, float z, float h, float r, float w, float turns, float ph, float t, float a)
        {
            if (turns > 0.05f)
                VtTube(u => Orb3(at + V2.FromAngle(ph + u * turns * MathX.Tau) * r, z + h * u), Mathf.Max(6, (int)(turns * 12f)), u => w * (1f + 0.18f * Mathf.Sin(u * 20f - t * 16f)), a, t);
        }

        /// Drops on their way from `a` to `b`, in a flock.
        void VtHoming(Vector3 a, Vector3 b, float t, float t0, float over, int n, int seed, float high)
        {
            for (int i = 0; i < n && fxOn; i++)
            {
                float s = t0 + 0.12f * OrbRnd(i + seed), u = OrbLin(t, s, s + over);
                if (u <= 0f || u >= 1f)
                    continue;
                V2 w = V2.FromAngle(OrbRnd(i + seed + 11) * MathX.Tau) * (34f * OrbRnd(i + seed + 17));
                float hi = high * (0.4f + 0.9f * OrbRnd(i + seed + 23));
                Func<float, Vector3> f = q =>
                {
                    q = q * q * (1.6f - 0.6f * q);
                    float k = Mathf.Sin(MathX.Pi * q);
                    return Vector3.Lerp(a, b, q) + new Vector3(w.X * k, w.Y * k, hi * k);
                };
                Vector3 p = f(u);
                VtDrop(p, (p - f(u - 0.07f)) * 1.3f, 2.6f + 2.4f * OrbRnd(i + seed + 29), 1f);
            }
        }

        /// Blood reaching someone: they are washed by it.
        void VtFed(Vector3 p, float age)
        {
            if (age < 0f || age > 0.4f || !fxOn)
                return;
            float k = age / 0.4f;
            EfPuff(OrbXY(p), p.z, 15f * (1f - k), VtRose.WithAlpha(0.7f * (1f - k)));
            OrbHoop(p, 11f + 17f * OrbEase(k, 0f, 1f), 0f, 0.1f, 2.6f * (1f - k), VtRose.WithAlpha(1f - k), 20);
        }
    }
}
