using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Implosion's Blood Moons (Core/Implosion.cs; the look the owner picked, Docs/ImplosionRework.md; `Tools/Preview/implodeclip.sh`): a stream of blood hooked out of the
    /// enemy by each of the first three presses, the moons it makes circling it with their tails, and the fourth press: they rise, come down into it, a hole
    /// opens there and it all comes back out. What it's made of: ImplosionBlood.cs. The body's moves: Views/Models/HemoMoves.cs. The Alt: DeadWeightLook.cs.
    ///   - Player.MoonFoe, Moons and MoonSince say when each was hooked (ImTick), FxKind.BloodMoons the rest; where they are is the rules' own (Game.BloodMoonAt).
    ///   - Feel: your own hooks, falls and blast hold and shake the picture (ImTick).
    /// With Visual effects off, and from above: discs and rings.
    public partial class ArenaApp
    {
        /// One player's moons as this screen has seen them come out.
        sealed class ImSeen
        {
            public int Foe, Moons, Felt;
            public float T0, Since;                                                     // when the first was pressed for, on juiceClock; MoonSince last
            public readonly float[] Born = new float[Game.BloodMoonCount];              // ...and when each comes out
            public readonly HashSet<int>[] Cut = { new HashSet<int>(), new HashSet<int>(), new HashSet<int>() };
            public Vector3 At;                                                          // the middle of who they're round, last seen
            public float R;
        }

        /// A fourth press, or a Dead Weight, going on.
        sealed class ImMove
        {
            public int Felt;
            public Vector3 At;
            public float R = 16f;
            public readonly List<int> In = new List<int>();  // Dead Weight: who was under it as it fell
            public readonly List<V2> Lay = new List<V2>();   // ...and where
        }

        struct ImPop { public Vector3 P; public float R, T; public int Seed; }

        readonly Dictionary<int, ImSeen> imSeen = new Dictionary<int, ImSeen>();
        readonly Dictionary<Effect, ImMove> imMoves = new Dictionary<Effect, ImMove>();
        readonly List<Effect> imGone = new List<Effect>();
        readonly List<ImPop> imPops = new List<ImPop>();
        static readonly float[] imTips = { 0.34f, -0.3f, 0.12f };  // how each one's round is tipped

        // --- What's going on -----------------------------------------------------------------------------------------------------

        /// UpdateJuice, each frame: the moons hooked, what they meet, and the moves' blows.
        void ImTick()
        {
            imPops.RemoveAll(q => juiceClock - q.T > 0.36f || q.T > juiceClock);
            foreach (var p in game.Players.Values)
                ImWatch(p);
            foreach (var fx in FxOf(FxKind.BloodMoons))
                if (fx.Kind == FxKind.BloodMoons)
                    ImFalls(fx, ImMoveOf(fx));
            foreach (var fx in FxOf(FxKind.DeadWeight))
                if (fx.Kind == FxKind.DeadWeight)
                    DwTick(fx, ImMoveOf(fx));  // DeadWeightLook.cs
            if (imMoves.Count == 0)
                return;
            imGone.Clear();
            foreach (var fx in imMoves.Keys)
                if (fx.T >= fx.Dur || !game.Effects.Contains(fx))
                    imGone.Add(fx);
            foreach (var fx in imGone)
                imMoves.Remove(fx);
        }

        ImMove ImMoveOf(Effect fx)
        {
            if (!imMoves.TryGetValue(fx, out var m))
                imMoves[fx] = m = new ImMove { At = Orb3(fx.Pos, 20f) };
            return m;
        }

        /// The middle of an enemy's body, where it's drawn.
        Vector3 ImMid(Enemy e) => Orb3(e.Disp, NdMid(e.Radius) + LiftOf(e));

        void ImBurst(Vector3 p, float r, int seed)
        {
            if (imPops.Count < 40)
                imPops.Add(new ImPop { P = p, R = r, T = juiceClock, Seed = seed });
        }

        void ImWatch(Player p)
        {
            imSeen.TryGetValue(p.Id, out var s);
            if (p.Moons <= 0 || p.Weapon.Id != WeaponId.Implosion)
            {
                if (s == null || s.Moons == 0)
                    return;
                bool dead = !game.Enemies.TryGetValue(s.Foe, out var was) || was.Hp <= 0f;
                if (dead || p.Downed || p.Weapon.Id != WeaponId.Implosion || s.Since > Game.BloodMoonHold - 0.2f)  // (else they've been brought down)
                    for (int i = 0; i < s.Moons; i++)
                        ImBurst(ImMoonAt(s, i, juiceClock, -1f), 14f, i * 13);
                s.Moons = 0;
                return;
            }
            if (s == null)
                imSeen[p.Id] = s = new ImSeen();
            if (s.Moons == 0 || s.Foe != p.MoonFoe || s.T0 > juiceClock)
            {
                s.Foe = p.MoonFoe;
                s.Moons = s.Felt = 0;
                s.T0 = juiceClock - p.MoonSince;
                foreach (var c in s.Cut)
                    c.Clear();
            }
            if (game.Enemies.TryGetValue(s.Foe, out var e))
            {
                s.At = ImMid(e);
                s.R = e.Radius;
            }
            for (; s.Moons < p.Moons; s.Moons++)
                s.Born[s.Moons] = juiceClock - p.MoonSince + Game.BloodMoonHook;
            for (; s.Moons > p.Moons; s.Moons--)
                ImBurst(ImMoonAt(s, s.Moons - 1, juiceClock, -1f), 14f, s.Moons * 13);
            s.Felt = Mathf.Min(s.Felt, s.Moons);
            s.Since = p.MoonSince;
            if (s.Felt < s.Moons && juiceClock >= s.Born[s.Felt])
            {
                ImBurst(s.At, 20f, s.Felt * 13);
                s.Felt++;
                if (p.Id == game.MyId)
                    OrbBlow(s.Felt == Game.BloodMoonCount ? 0.03f : 0.02f, s.Felt == Game.BloodMoonCount ? 3f : 2f);  // ClipFeel.cs
            }
            for (int i = 0; i < s.Felt; i++)  // (the host's own word on who they meet: Game.MoonCuts)
            {
                V2 at = OrbXY(s.At) + Game.BloodMoonAt(i, juiceClock - s.T0, juiceClock - s.Born[i], s.R);
                foreach (var o in game.Enemies.Values)
                    if (o.Id != s.Foe && o.Disp.DistanceTo(at) < Game.BloodMoonSize(i) + 3f + o.Radius && !Game.IsHidden(o) && s.Cut[i].Add(o.Id))
                        ImBurst(ImMid(o), 15f, o.Id);
            }
        }

        /// The fourth press: each moon home, and the blast.
        void ImFalls(Effect fx, ImMove m)
        {
            if (fx.T < Game.ImplodeFall && game.Enemies.TryGetValue(Mathf.RoundToInt(fx.Pos2.Y), out var e))
            {
                m.At = ImMid(e);
                m.R = e.Radius;
            }
            int n = fx.T >= Game.ImplodeFall ? Game.BloodMoonCount + 1 : 0;
            for (int i = 0; n <= i && i < Game.BloodMoonCount && fx.T >= Game.BloodMoonLands[i]; i++)
                n = i + 1;
            bool mine = Mathf.RoundToInt(fx.Pos2.X) == game.MyId;
            for (; m.Felt < n; m.Felt++)
            {
                if (m.Felt < Game.BloodMoonCount)
                {
                    ImBurst(m.At, 30f, m.Felt * 17 + 3);
                    if (mine && m.Felt == 0)
                        OrbBlow(0.04f, 7f);
                    continue;
                }
                if (In3D)
                    blasts.Add(new BlastSeen { At = OrbXY(m.At), R = fx.Radius, T = juiceClock });  // (bodies flinch from it: BodyBlows.cs)
                ImFelt(mine, OrbXY(m.At), 0.08f, 10f);
            }
        }

        /// A blast at `at`: yours holds and shakes the picture, somebody else's near you shakes it a little.
        void ImFelt(bool mine, V2 at, float hold, float px)
        {
            if (mine)
                OrbBlow(hold, px);
            else if (game.Me != null && trauma < 0.3f && game.Me.Pos.DistanceTo(at) < 500f)
                Shake(0.1f);
        }

        /// LiftOf: how high the moons have its enemy off the floor.
        float ImLift(Enemy e)
        {
            if (imSeen.Count == 0 && imMoves.Count == 0 || e.Def.IsBoss || e.Def.Heavy)
                return 0f;
            float up = 0f;
            foreach (var s in imSeen.Values)
                if (s.Moons > 0 && s.Foe == e.Id)
                    up = Mathf.Max(up, 7f * OrbSoft(juiceClock, s.Born[0], s.Born[0] + 0.24f) + 1.5f * Mathf.Sin(juiceClock * 8f) * OrbLin(juiceClock, s.Born[0] + 0.14f, s.Born[0] + 0.34f));
            foreach (var kv in imMoves)
                if (kv.Key.Kind == FxKind.BloodMoons && Mathf.RoundToInt(kv.Key.Pos2.Y) == e.Id && kv.Key.T < Game.ImplodeFall)
                    up = Mathf.Max(up, 7f + 9f * OrbSoft(kv.Key.T, 0f, 0.2f));
            return up;
        }

        // --- Drawn ---------------------------------------------------------------------------------------------------------------

        /// DrawArenaOver: every Implosion's moons, blasts and weights.
        void DrawBloodMoons(float t)
        {
            bool flat = !Ef3D;
            EfAir();
            foreach (var p in game.Players.Values)
            {
                if (p.Moons <= 0 || !imSeen.TryGetValue(p.Id, out var s) || s.Moons <= 0)
                    continue;
                if (flat)
                    for (int i = 0; i < s.Moons; i++)
                        Circle(OrbXY(ImMoonAt(s, i, juiceClock, -1f)), Game.BloodMoonSize(i), ImWet, 16);
                else
                    ImMoons(p, s, t);
                float left = 1f - p.MoonSince / Game.BloodMoonHold;
                if (p.Id == game.MyId && left < 0.66f)  // (yours: how long they'll still be there)
                {
                    EfBegin(OrbXY(s.At));
                    EfDown();
                    IndClock(OrbXY(s.At), s.R + 9f, 1.8f, ImHot.WithAlpha(0.8f), Mathf.Clamp01(left), 36);
                    EfUp();
                    EfEnd();
                }
            }
            foreach (var fx in FxOf(FxKind.BloodMoons))
                if (fx.Kind == FxKind.BloodMoons && imMoves.TryGetValue(fx, out var m))
                {
                    if (flat)
                        ImFlatBlast(OrbXY(m.At), fx.Radius, fx.T, Game.ImplodeFall);
                    else
                        ImFall(fx, m, t);
                }
            foreach (var fx in FxOf(FxKind.DeadWeight))
                if (fx.Kind == FxKind.DeadWeight && imMoves.TryGetValue(fx, out var w))
                {
                    if (flat)
                        ImFlatBlast(fx.Pos, fx.Radius, fx.T, Game.DeadWeightFall);
                    else
                        DwDraw(fx, w, t);
                }
            foreach (var q in imPops)
                if (flat)
                    Arc(OrbXY(q.P), q.R * (0.5f + 2f * (juiceClock - q.T)), 2f, ImHot.WithAlpha(1f - (juiceClock - q.T) / 0.36f), 18);
                else
                    ImHit(q.P, q.R, juiceClock - q.T, q.Seed);
            EfEnd();
        }

        /// A circle closing until it goes off at `boom`, then a ring going out.
        void ImFlatBlast(V2 c, float R, float age, float boom)
        {
            if (age < boom)
            {
                SoftDot(c, R, ImVoid, 0.5f);
                Arc(c, R, 2.5f, ImHot.WithAlpha(0.8f), 48);
                Arc(c, R * (1f - age / boom), 1.6f, ImPale.WithAlpha(0.8f), 40);
                return;
            }
            float k = (age - boom) / 0.35f;
            if (k < 1f)
            {
                SoftDot(c, R, ImWet, 0.7f * (1f - k));
                Arc(c, R * OrbEase(k, 0f, 1f), 5f * (1f - k) + 1f, ImPale.WithAlpha(1f - k), 48);
            }
        }

        /// Where moon `i` is at `clock`, `fall` s into the fourth press (under 0: it hasn't come).
        Vector3 ImMoonAt(ImSeen s, int i, float clock, float fall)
        {
            V2 o = Game.BloodMoonAt(i, clock - s.T0, clock - s.Born[i], s.R);
            float high = 0f;
            if (fall > 0f)
            {
                float down = OrbLin(fall, Game.BloodMoonLands[i] - 0.17f, Game.BloodMoonLands[i]), up = OrbSoft(fall, 0.1f, 0.24f);
                down = 1f - down * down;
                high = 62f * up * down;
                o = o.Rotated(14f * fall * fall) * ((1f - 0.35f * up) * down);
            }
            return s.At + new Vector3(o.X, o.Y, o.Y * Mathf.Tan(imTips[i]) * 0.6f + high);
        }

        Vector3 ImHandOf(Player p, int side)
        {
            V2 at = HmFrom(p, side, p.Disp + V2.FromAngle(p.Aim) * (p.Def.BodyR + 8f), out float z);  // HemoMoves.cs
            return Orb3(at, z);
        }

        /// What `p`'s have hooked: the streams into the hand that tears them out, and the moons.
        void ImMoons(Player p, ImSeen s, float t)
        {
            V2 c = OrbXY(s.At);
            float most = OrbSoft(juiceClock, s.Born[0] + 0.3f, s.Born[0] + 0.7f);
            ImSink(c, s.R + 68f, t, 0.45f * most);
            ImInfall(s.At, s.R + 80f, t, 0.5f * most, 16, 9);
            for (int i = 0; i < s.Moons; i++)
            {
                float age = juiceClock - s.Born[i];
                if (age < 0.16f)
                {
                    Vector3 hand = ImHandOf(p, i == 1 ? -1 : 1);
                    if (age < 0f)
                        ImStream(hand, s.At, t, i * 5, 2.2f, OrbEase(age, -Game.BloodMoonHook, -0.03f), 0.85f, 18f);  // (the hook going out)
                    else
                        ImStream(s.At, hand, t, i * 5, 4.4f, 1f, 1f - OrbLin(age, 0.08f, 0.16f));
                }
                if (age > 0f)
                    ImMoon(s, i, juiceClock, -1f, t);
            }
        }

        /// One moon: a ball of blood with its edge like a saw's, and three tails along the way it has come.
        void ImMoon(ImSeen s, int i, float clock, float fall, float t)
        {
            const int n = 14;
            float r = Game.BloodMoonSize(i), far = Mathf.Min(0.15f, clock - s.Born[i]);
            Vector3 m = ImMoonAt(s, i, clock, fall);
            for (int j = 0; j < 3; j++)
            {
                float o = (j - 1) * r * 0.62f, span = far * (j == 1 ? 1f : 0.7f);
                for (int k = 0; k <= n; k++)
                {
                    float u = k / (float)n;
                    imWay[k] = ImMoonAt(s, i, clock - span * u, fall < 0f ? -1f : fall - span * u) + new Vector3(0f, 0f, o * (1f - 0.6f * u));
                }
                ImRun(n, j == 1 ? r * 0.7f : r * 0.34f, 0.4f, 0.95f);
            }
            EfPuff(OrbXY(m), m.z, r * 1.8f, ImHot.WithAlpha(0.35f));
            for (int j = 0; j < 9; j++)
            {
                float an = j * MathX.Tau / 9f - t * 26f;
                EfStick(m + OrbFace(an - 0.5f) * (r * 0.95f), m + OrbFace(an) * (r * 1.5f), r * 0.42f, 0.3f, ImWet, ImPale);
            }
            EfBall(OrbXY(m), m.z, r + 1.2f, ImDeep, 18);
            EfBall(OrbXY(m), m.z + 0.3f, r, ImWet, 18);
            for (int j = 0; j < 4; j++)
            {
                Vector3 q = m + OrbFace(j * 1.9f + t * 5f) * (r * 0.55f);
                EfBall(OrbXY(q), q.z, r * 0.2f, ImDeep, 8);
            }
            EfBall(OrbXY(m) + new V2(-r * 0.3f, 0f), m.z + r * 0.45f, r * 0.26f, ImPale, 8);
            V2 under = OrbXY(m);
            EfBegin(under);
            EfDown();
            Circle(under, r * 1.1f, ImVoid.WithAlpha(0.4f), 14);
            EfUp();
            EfEnd();
        }

        /// The fourth press: the moons up, down and into it, the hole they open, and what comes back out.
        void ImFall(Effect fx, ImMove m, float t)
        {
            const float boom = Game.ImplodeFall;
            V2 c = OrbXY(m.At);
            float f = fx.T, pull = (0.45f + 0.55f * OrbSoft(f, 0f, 0.15f)) * (1f - OrbLin(f, boom, boom + 0.06f));
            ImSink(c, m.R + 68f, t, 0.8f * pull);
            ImInfall(m.At, m.R + 80f, t, 0.7f * pull, 24, 9);
            if (imSeen.TryGetValue(Mathf.RoundToInt(fx.Pos2.X), out var s) && s.Moons == 0 && s.Foe == Mathf.RoundToInt(fx.Pos2.Y) && f < boom)
            {
                s.At = m.At;
                s.R = m.R;
                for (int i = 0; i < Game.BloodMoonCount; i++)
                    if (f < Game.BloodMoonLands[i])
                        ImMoon(s, i, juiceClock, f, t);
            }
            if (f > 0.31f && f < boom + 0.03f)
                ImHole(m.At, Mathf.Max(15f, m.R * 0.9f) * Mathf.Sin(MathX.Pi * OrbLin(f, 0.31f, boom + 0.03f)), t, 1f);
            ImBlast(c, fx.Radius * 0.8f, f - boom, 23, 66f, fx.Dur - boom - 0.4f);
        }
    }
}
