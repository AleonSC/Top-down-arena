using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// How the Summoner's creatures carry themselves in the 3D view (Docs/SummonerMoves3D.md): each comes in its own way, leans into its turns and its
    /// speed, looks about it when nothing goes on, flinches when its guard is struck, and answers what its summoner does (MnCue, from
    /// SummonerMoves.cs). Seen in what every screen has: where it is, which way, its guard, size, stacks and state. The models take it from
    /// here (AbilityBeasts.cs, AbilityCreatures.cs, AbilityFamiliars.cs, AbilityStones.cs, AbilityWilds.cs, AbilitySpirits.cs).
    public partial class ArenaApp
    {
        sealed class MnView
        {
            public float LastT, Born;
            public bool Cued;                           // (its summoner shot since the last frame)
            public V2 Last, V, Push;                    // px/s, smoothed; how it speeds up or brakes
            public float Aim, Turn;                     // rad/s, smoothed
            public float Guard = 1f, Hit;               // 0-1: struck just now
            public float Scale = 1f, Pop;               // 0-1: just grown (wolves or imps merged)
            public int Stacks;
            public float Calls = -99f, Cue = -99f;      // when it last howled; when its summoner last shot
            public float Dive, Breath;                  // a Wyvern's two states, eased
            public float Fast;                          // 0-1: how near its full speed
            public float Face;                          // a walking Treant's: where it's turned, eased (TreantRodMoves.cs)
        }
        readonly Dictionary<int, MnView> mnViews = new Dictionary<int, MnView>();

        const float MnRef = 220f;  // px/s: full speed, for how far one leans

        static bool MnHas(MinionKind k)
        {
            switch (k)
            {
                case MinionKind.Wolf: case MinionKind.Bat: case MinionKind.Imp: case MinionKind.Sprite: case MinionKind.Wisp: case MinionKind.Treant: case MinionKind.Wyvern: case MinionKind.Bee:
                case MinionKind.Phoenix: case MinionKind.Octopus: case MinionKind.SkeletonGuard: case MinionKind.Golem: case MinionKind.Titan: case MinionKind.BasaltGolem:
                    return true;
            }
            return false;
        }

        /// How long it takes to come in (s); 0: it has a rise of its own already.
        static float MnComes(MinionKind k)
        {
            switch (k)
            {
                case MinionKind.Wolf: return 0.42f;
                case MinionKind.Bat: return 0.3f;
                case MinionKind.Imp: return 0.45f;
                case MinionKind.Sprite: case MinionKind.Wisp: return 0.5f;
                case MinionKind.Treant: return 0.75f;
                case MinionKind.Wyvern: return 0.7f;
            }
            return 0f;
        }

        MnView MnOf(Minion m, float t)
        {
            int key = unchecked(m.Id + pwSalt);
            if (!mnViews.TryGetValue(key, out var v) || t < v.LastT || t - v.LastT > 1.5f)
            {
                if (mnViews.Count > 160)
                    mnViews.Clear();  // (ones long gone; those still here begin again, already in)
                bool back = v != null;
                mnViews[key] = v = new MnView { LastT = t, Born = back || PwLone ? -99f : t, Last = m.Disp, Aim = m.Aim, Guard = m.GuardFrac, Scale = m.Scale, Stacks = m.Stacks, Face = MathX.Pi / 2f };
            }
            float dt = t - v.LastT;
            if (dt <= 0.0005f)
                return v;
            if (v.Cued)
                v.Cue = t;
            v.Cued = false;
            V2 moved = m.Disp - v.Last;
            if (m.Kind == MinionKind.Treant)
                v.Face += MathX.WrapPi((Game.TreantWalks(m) ? m.Aim : MathX.Pi / 2f) - v.Face) * (1f - Mathf.Exp(-dt * 11f));
            V2 now = dt > 0.25f || moved.Length > 120f ? V2.Zero : moved * (1f / dt);
            float k = 1f - Mathf.Exp(-dt * 10f);
            V2 was = v.V;
            v.V += (now - v.V) * k;
            v.Push += ((v.V - was) * (1f / dt) - v.Push) * k;
            v.Turn += (Mathf.Clamp(MathX.WrapPi(m.Aim - v.Aim) / dt, -9f, 9f) - v.Turn) * k;
            v.Fast = Mathf.Clamp01(v.V.Length / MnRef);
            v.Hit = Mathf.Max(0f, v.Hit - dt * 4f);
            if (m.GuardFrac < v.Guard - 0.004f)
                v.Hit = Mathf.Min(1f, v.Hit + 0.45f);
            v.Pop = Mathf.Max(0f, v.Pop - dt * 2.4f);
            if (m.Scale > v.Scale + 0.05f)
            {
                v.Pop = 1f;
                v.Calls = t;  // (a wolf merged into the alpha: it says so)
            }
            if (m.Stacks > v.Stacks && v.Stacks == 0)
                v.Calls = t + 0.12f * EfNoise(m.Id);  // (Alpha Call: the pack answers, not quite together)
            v.Dive = Mathf.MoveTowards(v.Dive, m.Wind == 2f ? 1f : 0f, dt * 6f);
            v.Breath = Mathf.MoveTowards(v.Breath, m.Wind == 1f ? 1f : 0f, dt * 7f);
            v.LastT = t; v.Last = m.Disp; v.Aim = m.Aim; v.Guard = m.GuardFrac; v.Scale = m.Scale; v.Stacks = m.Stacks;
            return v;
        }

        /// How far in it is: 0 just called, 1 there.
        static float MnIn(MnView v, Minion m, float t)
        {
            float whole = MnComes(m.Kind);
            return whole <= 0f ? 1f : Mathf.Clamp01((t - v.Born) / whole);
        }

        /// 0 to 1 and a little past it on the way.
        static float MnSpring(float k)
        {
            k = Mathf.Clamp01(k) - 1f;
            return 1f + 2.7f * k * k * k + 1.7f * k * k;
        }

        /// Up and down once over `whole` s from `from`.
        static float MnOnce(float t, float from, float whole) => t <= from || t >= from + whole ? 0f : Mathf.Sin(MathX.Pi * (t - from) / whole);

        /// In over `rise`, held, out over `fall`: a call `whole` s long.
        static float MnHeld(float t, float from, float rise, float whole, float fall) => KtSoft((t - from) / rise) * (1f - KtSoft((t - from - whole + fall) / fall));

        /// Where it looks when nothing goes on: a quick turn to somewhere new every couple of seconds (-1 to 1), not a steady swing.
        static float MnGlance(float t, int id, float every = 2.1f)
        {
            float f = t / every + id * 0.377f;
            int n = Mathf.FloorToInt(f);
            float a = EfNoise(n * 13 + id * 7) * 2f - 1f, b = EfNoise(n * 13 + 13 + id * 7) * 2f - 1f;
            return Mathf.Lerp(a, b, KtSoft((f - n) / 0.13f));
        }

        /// MsMinion: how big it's drawn and how far off the floor, as it comes in and as it grows.
        void MnCome(Minion m, float t, ref float size, ref float z)
        {
            if (!MnHas(m.Kind) || !fxOn)
                return;
            var v = MnOf(m, t);
            size *= 1f + 0.22f * Mathf.Sin(v.Pop * MathX.Pi);
            if (m.Kind == MinionKind.Treant)
                z += TnPoseOf(m, t).Z;  // (on its feet, or in the air: TreantRodMoves.cs)
            float k = MnIn(v, m, t);
            if (k >= 1f || icNow != null && icNow.Pose != IcPose.Own)  // (thrown already: ImpCallerLook.cs)
                return;
            switch (m.Kind)
            {
                case MinionKind.Wolf:  // bounds in
                    size *= Mathf.Lerp(0.55f, 1f, KtSoft(k / 0.5f)); z += 30f * Mathf.Sin(MathX.Pi * Mathf.Clamp01(k / 0.8f)) * (1f - 0.3f * k);
                    break;
                case MinionKind.Imp:  // up out of the floor, and a hop
                    size *= Mathf.Max(0.05f, MnSpring(k / 0.6f)); z += 26f * Mathf.Sin(MathX.Pi * k) - 14f * (1f - KtSoft(k / 0.3f));
                    break;
                case MinionKind.Bat: size *= Mathf.Max(0.05f, MnSpring(k)); z += 20f * (1f - KtSoft(k)); break;
                case MinionKind.Sprite: case MinionKind.Wisp: size *= Mathf.Max(0.05f, MnSpring(k)); z += 16f * Mathf.Sin(MathX.Pi * k); break;
                case MinionKind.Treant: size *= Mathf.Max(0.05f, MnSpring(k)); break;
                case MinionKind.Wyvern: size *= Mathf.Lerp(0.5f, 1f, KtSoft(k)); z += 90f * (1f - KtSoft(k)); break;
            }
        }

        /// The body a flier or a floater hangs on: tipped the way it goes, by `far` at full speed, and over into a turn by `bank`; `h` high where it tips.
        BmBone MnTip(MnView v, float h, float far, float bank)
        {
            float ahead = Mathf.Clamp(v.V.Dot(mDir) / MnRef, -1.6f, 1.6f), across = Mathf.Clamp(v.V.Dot(mSide) / MnRef, -1.6f, 1.6f);
            return BmBone.Root.Turn(V3(0f, 0f, h), far * ahead, 0f, -far * across - bank * Mathf.Clamp(v.Turn / 4f, -1f, 1f));
        }

        /// Its speed in its own frame: ahead, and to its right (-1.6 to 1.6 of full).
        Vector3 MnWay(MnView v) => V3(Mathf.Clamp(v.V.Dot(mDir) / MnRef, -1.6f, 1.6f), Mathf.Clamp(v.V.Dot(mSide) / MnRef, -1.6f, 1.6f), 0f);

        /// SeeShot: a new bullet: a Hydra's own is spat by the head that faces its way.
        void MnShot(Bullet shot)
        {
            if (shot.Kind != Defs.MinionShot || !In3D)
                return;
            foreach (var m in game.Minions.Values)
            {
                if (m.Kind != MinionKind.Hydra || m.Owner != shot.Owner || shot.Pos.DistanceTo(m.Pos) > m.Def.Radius + 60f)
                    continue;
                int heads = Mathf.Min(8, Game.HydraHeads(m)), best = 0;
                float near = 9f, way = shot.Vel.Angle;
                double late = -1.0;
                for (int i = 0; i < heads; i++)
                {
                    var e = Game.HydraTarget(game.Enemies.Values, m, i);
                    float off = e == null ? 4f : Mathf.Abs(MathX.WrapPi((e.Pos - m.Pos).Angle - way)), since = juiceClock - mnSpat[SpatAt(m, i)];
                    if (off < near - 0.05f || off < near + 0.05f && since > late)  // (two on the same enemy: the one that has waited longest)
                    {
                        near = off; late = since; best = i;
                    }
                }
                mnSpat[SpatAt(m, best)] = juiceClock;
                return;
            }
        }
        readonly float[] mnSpat = new float[64];  // when each head last spat (juiceClock), by its Hydra
        static int SpatAt(Minion m, int i) => ((m.Id & 7) << 3) + (i & 7);

        /// A Hydra's head `i`: 1 snapped out as it spits, eased back past its rest (-0.6: drawn back for the next), 0 with nothing to spit at.
        float MnSpit(Minion m, int i, Enemy at)
        {
            float s = juiceClock - mnSpat[SpatAt(m, i)];
            return at == null || s > 1.2f || s < 0f ? 0f : s < 0.07f ? KtSoft(s / 0.07f) : Mathf.Lerp(1f, -0.6f, KtSoft((s - 0.09f) / 0.4f)) * (1f - KtSoft((s - 0.8f) / 0.4f));
        }

        /// How hard its summoner is drawing (an Imp Caller's charge), 0-1.
        float MnUrge(Minion m) => !PwLone && game.Players.TryGetValue(m.Owner, out var p) && p.Weapon != null && p.Weapon.Id == WeaponId.ImpCaller ? SmDrawn(p) : 0f;

        /// SmBegin: a shot or an Alt of this player's: their companions of that kind answer it.
        void MnCue(Player p, MinionKind kind)
        {
            foreach (var m in game.Minions.Values)
                if (m.Owner == p.Id && m.Kind == kind && mnViews.TryGetValue(unchecked(m.Id + pwSalt), out var v))
                    v.Cued = true;
        }
    }
}
