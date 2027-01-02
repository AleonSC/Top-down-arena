using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Knight's other weapons, with the whole body (Docs/KnightMoves3D.md; the Katana's clips and body: KatanaMoves.cs). Each look
    /// (HalberdLook.cs, LanceLook.cs, ...) still says where its weapon is and when, so hits, reach and bearings are its own; a clip (KnightClips.cs) laid over it
    /// adds what a flat pose can't: the body, the weapon going up and down, hands off the middle of the chest.
    ///   - KmMoveOf: which move is playing and how far into it, from the look's own effect.
    ///   - KmShape (WpFlush): the look's parts turned about the hands by the clip. A clip that starts with '!' has the hands and the way the weapon points
    ///     to itself (a chop from overhead); the look keeps the lengths. Nothing goes under the floor.
    ///   - The wake (KmTrails) is the path of the weapon that was drawn.
    public partial class ArenaApp
    {
        const float KmInto = 0.05f, KmBack = 0.22f, KmLife = 0.17f;  // s: into a move, back to the guard, how long the wake lasts
        const int KmRoll = TmCut;  // E: the weapon turned about itself (these have one blade: B and l are the shield's)

        /// A weapon's clips, and the light its wake leaves.
        sealed class KmSet
        {
            public readonly KtClip[] Clips;
            public readonly bool[] Own;       // ('!')
            public float Wide = 40f;          // how much of the weapon's end the wake is
            public Rgba Light = new Rgba(0.85f, 0.93f, 1f), Deep = new Rgba(0.25f, 0.42f, 0.75f), Rare = Game.KatanaRose;
            public string Shield;             // the part in the left hand
            public bool OneHand;              // the left hand isn't on the weapon (l and B move it, g puts it there)
            public bool HandOwn;              // (OneHand, Laid) the left hand is where the clip has it, in the body's own frame, and g is how long the blade is (the Rapier)
            public float Slip = 14f;          // how far a hand may slide along it to be in reach: past that the weapon comes in with the hand
            public bool Whole;                // its clips say all of where it is (a shield: BulwarkMoves.cs), with Visual effects off too
            public int Guards = 1;            // its first clips are guards
            public bool Laid;                 // its clips have no poses at 0: each goes on from wherever the last has got to (KmLay), the weapon all its own
            public float Grip = 6f;           // the left hand on the weapon: how far behind the right one (less than 0: ahead of it)
            public bool Free;                 // its clips have the weapon to themselves, guards too, know the floor, and keep to the way a move was begun (the Lance: LanceMoves.cs)

            public KmSet(KtClip[] clips)
            {
                Clips = clips; Own = new bool[clips.Length];
                for (int i = 0; i < clips.Length; i++)
                    Own[i] = true;
            }

            public KmSet(params string[] moves)
            {
                Clips = new KtClip[moves.Length]; Own = new bool[moves.Length];
                for (int i = 0; i < moves.Length; i++)
                {
                    Own[i] = moves[i][0] == '!';
                    Clips[i] = new KtClip(Own[i] ? moves[i].Substring(1) : moves[i]);
                }
            }
        }

        /// What is playing: the clip, how far in (s), what started it, and whether its wake is the rarer light.
        struct KmMove { public int Clip, Guard; public float T, Into; public object By; public bool Rare; }  // (Into: s to get into it, 0 as usual; Guard: the clip it comes back to)

        sealed class KmBody
        {
            public readonly KtBody K = new KtBody();
            public object By;
            public float Steer;                          // degrees: how far it is turned from the aim (KmSet.Free)
            public float Own, OwnFrom;                   // how far the clip has the weapon to itself
            public readonly float[] Held = new float[6], HeldFrom = new float[6];  // the hands, the way it points, the tail behind them
            public bool Rare, Seen;
            public int Guard;
            public float Quick = KmInto;
            public Vector3 Tip, In;                            // of the last sample, in the arena
            public float Round, RoundOf;                       // (KmSet.Laid) ... and how far round the weapon pointed, turns and all, in the move begun then
            public V2 Disp;
            public float At = -9f;
            public KtClip Lay;                                 // (KmSet.Laid) what it's playing, from where it was
            public CnBall Ball;                                // the Censer's head on its chain (CenserMoves.cs)
        }
        readonly Dictionary<int, KmBody> kmBodies = new Dictionary<int, KmBody>();

        KmSet KmSetOf(Player p) => ExkOn(p) ? ExkSet : p != null && p.Weapon != null && KmSets.TryGetValue(p.Weapon.Id, out var s) ? s : null;

        bool KmHas(Player p) => KmSetOf(p) != null && (fxOn || KmSetOf(p).Whole) && !p.Downed;

        /// On a figure: the 3D view, a menu's preview too.
        bool KmOn(Player p) => In3D && WpReady && KmHas(p);

        /// Its weapon leaves the path it was really swung along, so its look leaves its own flat trail out.
        bool KmWakes(Player p) => p != null && KmOn(p);

        KmBody KmOf(Player p)
        {
            int key = ExkOn(p) ? ExkKey(p) : unchecked(p.Id + pwSalt);  // (Excalibur, in place of any weapon: ExcaliburMoves.cs)
            if (!kmBodies.TryGetValue(key, out var b) || b.K.Weapon != p.Weapon.Id)
            {
                kmBodies[key] = b = new KmBody();
                b.K.Weapon = p.Weapon.Id;
            }
            if (b.K.Clock != KtClock)
                KmTick(p, b);
            return b;
        }

        void KmTick(Player p, KmBody b)
        {
            var k = b.K;
            var set = KmSetOf(p);
            float now = KtClock;
            k.Now[KtYaw] -= b.Steer;
            if (k.Count < 0 || now - k.Clock > 0.3f || now < k.Clock)
            {
                k.Path.Clear();
                k.Count = 0; k.Step = 0; k.At = now - 9f; k.Stepped = false; k.Walks = true;
                b.By = null; b.Own = b.OwnFrom = b.Steer = 0f; b.Seen = false;
                for (int i = 0; i < KtN; i++)
                    k.From[i] = k.Now[i] = set.Clips[0].At(i, 0f, 0f);
                if (set.Laid)
                {
                    System.Array.Copy(k.Now, b.Held, 6);
                    KmLay(b, null, set.Clips[0]);
                }
            }
            var m = KmMoveOf(p);
            m.Clip = Mathf.Clamp(m.Clip, 0, set.Clips.Length - 1);
            b.Guard = m.Guard;
            bool rests = m.Clip < set.Guards;
            if (m.Clip != k.Step || !rests && !ReferenceEquals(m.By, b.By))
            {
                var c = set.Clips[m.Clip];
                System.Array.Copy(k.Now, k.From, KtN);
                System.Array.Copy(b.Held, b.HeldFrom, 6);
                b.OwnFrom = b.Own;
                k.Step = m.Clip; k.At = now; k.Stepped = !rests; k.Legs = c.End;
                b.Quick = m.Into > 0f ? m.Into : rests ? 0.2f : KmInto;
                b.By = m.By; b.Rare = m.Rare;
                if (set.Laid)
                    KmLay(b, rests ? null : c, set.Clips[m.Guard]);
                foreach (int i in GfRound)  // (the short way round)
                    k.From[i] -= 360f * Mathf.Round((k.From[i] - (c.T[i] == null ? 0f : c.V[i][0])) / 360f);
                b.HeldFrom[KtBlade] = !rests && c.T[KtBlade] != null ? b.Held[KtBlade] - 360f * Mathf.Round((b.Held[KtBlade] - c.V[KtBlade][0]) / 360f) : b.Held[KtBlade];
            }
            if (set.Laid)
                KmLaid(b, set, rests ? now - k.At : m.T, now);
            else
                KmShown(b, set, m.T, now);
            if (k.Weapon == WeaponId.Censer)
                CnPoint(p, b);  // (its haft points at the head)
            if (set.Free)
                b.Steer += LnTurnTo(b.Steer, LanceSteer(p)) * Mathf.Clamp01((now - k.Clock) * 30f);
            k.Now[KtYaw] += b.Steer;
            k.Clock = now; k.Aim = p.Aim; k.Disp = p.Disp;
            while (k.Path.Count > 0 && now - k.Path[0].T > KmLife)
                k.Path.RemoveAt(0);
        }

        /// The pose `s` into the move: out of the last one, and back into the guard once its clip is over.
        static void KmShown(KmBody b, KmSet set, float s, float now)
        {
            var k = b.K;
            var v = k.Now;
            KtClip g = set.Clips[k.Step < set.Guards ? k.Step : b.Guard], c = set.Clips[k.Step];
            bool own = set.Own[k.Step];
            float back = k.Step < set.Guards ? 1f : KtSoft((s - c.End) / KmBack), into = KtSoft((now - k.At) / b.Quick);
            for (int i = 0; i < KtN; i++)
            {
                float rest = g.At(i, 0f, i == KtGrip ? -1f : 0f), at = c.At(i, s, rest);
                if (own && i < 6)
                {
                    b.Held[i] = b.OwnFrom < 0.05f ? at : b.HeldFrom[i] + (at - b.HeldFrom[i]) * into;
                    at = rest;
                }
                if (i == KtYaw || i == KtPitch || i == KtRoll || i == KtBlade)
                    rest += 360f * Mathf.Round((at - rest) / 360f);
                v[i] = at + (rest - at) * back;
                v[i] = k.From[i] + (v[i] - k.From[i]) * into;
            }
            v[KtCrouch] += 0.4f * Mathf.Sin(now * 2.6f) * back;
            b.Own = set.Free ? 1f : b.OwnFrom + ((own ? 1f - back : 0f) - b.OwnFrom) * into;
        }

        /// (KmSet.Laid) Its next move `c` (null: the guard `g`), laid on from where everything is: what the move has nothing for eases to the guard.
        static void KmLay(KmBody b, KtClip c, KtClip g)
        {
            var lay = b.Lay = new KtClip("");
            lay.End = c == null ? KmEase : c.End;
            for (int i = 0; i < KtN; i++)
            {
                var from = c != null && c.T[i] != null ? c : g;
                if (from.T[i] == null)
                    continue;
                float now = i < 6 ? b.Held[i] : b.K.Now[i];
                if (i == KtYaw || i == KtBlade || i == TmBlade || i == KmRoll)
                    now -= 360f * Mathf.Round((now - from.V[i][0]) / 360f);
                lay.T[i] = new List<float> { 0f }; lay.V[i] = new List<float> { now };
                if (from == c)
                {
                    lay.T[i].AddRange(c.T[i]); lay.V[i].AddRange(c.V[i]);
                }
                else
                {
                    lay.T[i].Add(c == null ? KmEase : 0.14f); lay.V[i].Add(g.V[i][0]);
                }
            }
        }

        const float KmEase = 0.3f;  // s: a laid move's way back to the guard

        /// (KmSet.Laid) The pose `s` into what KmLay laid, and on into the guard once it's over.
        static void KmLaid(KmBody b, KmSet set, float s, float now)
        {
            var k = b.K;
            KtClip g = set.Clips[b.Guard];
            bool rests = k.Step < set.Guards;
            float back = rests ? 0f : KtSoft((s - b.Lay.End) / KmEase);
            for (int i = 0; i < KtN; i++)
            {
                float rest = g.At(i, 0f, 0f), at = b.Lay.At(i, s, rest);
                if (i == KtYaw || i == KtBlade || i == TmBlade || i == KmRoll)
                    rest += 360f * Mathf.Round((at - rest) / 360f);
                at += (rest - at) * back;
                if (i < 6)
                {
                    b.Held[i] = at;
                    at = i == KtGrip ? -1f : 0f;
                }
                k.Now[i] = at;
            }
            k.Now[KtCrouch] += 0.4f * Mathf.Sin(now * 2.6f) * (rests ? Mathf.Clamp01(s / KmEase) : back);
            b.Own = 1f;
        }

        // --- The weapon ----------------------------------------------------------------------------------------------------------

        static Vector3 KmSpin(Vector3 d, float deg)
        {
            float c = Mathf.Cos(deg * Mathf.Deg2Rad), s = Mathf.Sin(deg * Mathf.Deg2Rad);
            return new Vector3(d.x * c - d.y * s, d.x * s + d.y * c, d.z);
        }

        /// `d` tipped up by `deg` in the upright plane through `round`.
        static Vector3 KmTip(Vector3 d, float round, float deg)
        {
            float c = Mathf.Cos(deg * Mathf.Deg2Rad), s = Mathf.Sin(deg * Mathf.Deg2Rad), fx = Mathf.Cos(round * Mathf.Deg2Rad), fy = Mathf.Sin(round * Mathf.Deg2Rad);
            float a = d.x * fx + d.y * fy, r = d.y * fx - d.x * fy, a2 = a * c - d.z * s;
            return new Vector3(a2 * fx - r * fy, a2 * fy + r * fx, a * s + d.z * c);
        }

        static Vector3 KmAcross(Vector3 x)
        {
            Vector3 y = Vector3.Cross(Vector3.forward, x);
            return y.sqrMagnitude < 1e-5f ? Vector3.Cross(Vector3.right, x).normalized : y.normalized;  // (as BmPlace has it)
        }

        /// WpFlush, after MeleeFlow: the parts waiting, by this frame's pose.
        void KmShape(Player p)
        {
            if (!KmOn(p) || wpItems.Count == 0 || KmSetOf(p).Whole)
                return;
            var b = KmOf(p);
            KtOf(p);
            var set = KmSetOf(p);
            var v = b.K.Now;
            float u = p.Def.BodyR / 18f * MsHeroU;
            V2 dir = V2.FromAngle(p.Aim), side = new V2(-dir.Y, dir.X);  // (y to its right, as BmHero has it)
            bool solid = false;
            foreach (var w in wpItems)
                solid |= w.Arm == 0 && w.A >= 0.5f;
            int main = -1, shield = -1, r = -1, l = -1;
            for (int i = wpItems.Count - 1; i >= 0; i--)
            {
                var w = wpItems[i];
                if (solid && w.A < 0.5f)
                {
                    wpItems.RemoveAt(i);  // (a flat afterimage: the wake is these weapons')
                    main--; shield--; r--; l--;
                    continue;
                }
                w.At = new Vector3(w.At.x * dir.X + w.At.y * dir.Y, w.At.x * side.X + w.At.y * side.Y, w.At.z) / u + new Vector3(0f, 0f, MsHeldZ);
                w.X = new Vector3(w.X.x * dir.X + w.X.y * dir.Y, w.X.x * side.X + w.X.y * side.Y, w.X.z).normalized;
                wpItems[i] = w;
                if (w.Arm > 0) r = i;
                else if (w.Arm < 0) l = i;
                else if (w.G.Name == set.Shield) shield = i;
                else if (!FlowFlies(w.G.Name) && !FlowChain(w.G.Name)) main = i;
            }
            if (main >= 0)
            {
                bool apart = l >= 0 && set.OneHand && (shield >= 0 || r < 0 || (wpItems[r].At - wpItems[l].At).sqrMagnitude > 64f);  // (the left hand has its own way)
                Vector3 hold = r < 0 ? wpItems[main].At : l < 0 || apart ? wpItems[r].At : (wpItems[r].At + wpItems[l].At) * 0.5f;
                Vector3 to = KmGroup(p, b, set, main, hold, apart ? l : -1, dir, side, u, out Vector3 along);
                if (apart && set.HandOwn)
                {
                    var w = wpItems[l];
                    w.At = KtV(v, KtLeft); w.X = KtWay(v[TmBlade], v[TmBlade + 1]);
                    wpItems[l] = w;
                }
                else if (apart)
                    KmLeft(v, shield, l, Mathf.Clamp01(set.Free ? b.Held[KtGrip] : Mathf.Max(v[KtGrip], b.Held[KtGrip] * b.Own)), to - along * set.Grip, along, set.Free);
            }
            KcHand(p, shield, l);  // (KnightCasts.cs)
            for (int i = 0; i < wpItems.Count; i++)
            {
                var w = wpItems[i];
                w.At = KtArena(new Vector3(w.At.x, w.At.y, w.At.z - MsHeldZ), dir, side) * u;
                w.X = KtArena(w.X, dir, side);
                wpItems[i] = w;
            }
        }

        /// The weapon and the hands on it, turned about `hold`.
        Vector3 KmGroup(Player p, KmBody b, KmSet set, int main, Vector3 hold, int apart, V2 dir, V2 side, float u, out Vector3 along)
        {
            var v = b.K.Now;
            Vector3 x = wpItems[main].X;
            float flat = Mathf.Sqrt(x.x * x.x + x.y * x.y), round = flat < 0.15f ? 0f : Mathf.Atan2(x.y, x.x) * Mathf.Rad2Deg, up = Mathf.Atan2(x.z, flat) * Mathf.Rad2Deg, own = b.Own;
            // how far it goes ahead of the hands and behind them
            float tip = 0f, tail = 0f;
            foreach (var w in wpItems)
                if (w.Arm == 0 && w.G.Name != set.Shield)
                {
                    float at = Vector3.Dot(w.At - hold, x), far = at + WpReachOf(w.G) * w.Px / u * w.Sx * Vector3.Dot(w.X, x);
                    tip = Mathf.Max(tip, Mathf.Max(at, far));
                    if (w.G != exkBlade)  // (what is drawn of it may begin behind its guard)
                        tail = Mathf.Max(tail, -at);
                }
            // laid over the look: its bearing kept as the body turns under it
            float spin = v[KtBlade] - v[KtYaw], tilt = v[KtBlade + 1];
            Vector3 to = KmSpin(hold, spin) + KmSpin(KtV(v, KtHand), round + spin);
            float slide = 0f;
            if (own > 0f)
            {
                var h = b.Held;
                spin += (h[KtBlade] - round - spin - 360f * Mathf.Round((h[KtBlade] - round - spin) / 360f)) * own;
                tilt += (h[KtBlade + 1] - up - tilt) * own;
                to = Vector3.Lerp(to, new Vector3(h[0], h[1], h[2]), own);
                if (h[KtGrip] >= 0f && !set.OneHand)
                    slide = (tail - h[KtGrip]) * own;
            }
            bool cast = KcWeapon(p, b.K, round + spin, own, up, tip + slide, ref spin, ref tilt, ref to);  // (KnightCasts.cs)
            // off the floor: the point stops at it, the tail is drawn up through the hands
            float end = up + tilt, low = (3f - to.z) / Mathf.Max(1f, tip + slide), rise = Mathf.Sin(end * Mathf.Deg2Rad);
            bool moved = b.K.Step >= set.Guards || own > 0f || Mathf.Abs(tilt) > 0.5f;
            if (set == ExkSet && ExkPlants(p))
            {
                // (Excalibur driven in: through the floor it goes, ExcaliburMoves.cs)
            }
            else if (set.Free && !cast)
            {
            }
            else if (moved && end < 90f && rise < low && tip + slide > 20f)
                tilt = Mathf.Asin(Mathf.Clamp(low, -1f, 1f)) * Mathf.Rad2Deg - up;
            else if (moved && rise > 0.05f)
                slide = Mathf.Max(slide, tail - Mathf.Max(6f, (to.z - 2f) / rise));
            float bearing = round + spin, c = Mathf.Cos(v[KmRoll] * Mathf.Deg2Rad), s = Mathf.Sin(v[KmRoll] * Mathf.Deg2Rad);
            along = KmTip(KmSpin(x, spin), bearing, tilt);
            if (wpBodies.TryGetValue(p.Id, out var arms))
                for (int n = 0; n < 3; n++)  // (no further than its arms)
                    for (int i = 0; i < wpItems.Count; i++)
                    {
                        var w = wpItems[i];
                        if (w.Arm != 0 && i != apart)
                            to -= KmOut(w.Arm > 0 ? arms.R : arms.L, to + KmTip(KmSpin(w.At - hold, spin), bearing, tilt), along, set.Slip);
                    }
            for (int i = 0; i < wpItems.Count; i++)
            {
                var w = wpItems[i];
                if (w.Arm == 0 ? w.G.Name == set.Shield : i == apart)
                    continue;
                Vector3 y = KmAcross(w.X), z = Vector3.Cross(w.X, y), edge = y * Mathf.Cos(w.Roll) + z * Mathf.Sin(w.Roll);
                w.At = to + KmTip(KmSpin(w.At - hold, spin), bearing, tilt);
                w.X = KmTip(KmSpin(w.X, spin), bearing, tilt);
                if (w.Arm == 0)
                {
                    w.At += along * slide;
                    edge = KmTip(KmSpin(edge, spin), bearing, tilt);
                    y = KmAcross(w.X); z = Vector3.Cross(w.X, y);
                    edge = edge * c + Vector3.Cross(w.X, edge) * s;
                    w.Roll = Mathf.Atan2(Vector3.Dot(edge, z), Vector3.Dot(edge, y));
                }
                wpItems[i] = w;
            }
            Vector3 wake = to + (arms != null ? arms.GoR : Vector3.zero);  // (where HaClear puts it: HeroArms.cs)
            KmSample(p, b, set, KtAt(v, p.Disp, p.Aim, u, wake + along * (tip + slide)), KtAt(v, p.Disp, p.Aim, u, wake + along * Mathf.Max(10f, tip + slide - set.Wide)));
            return to;
        }

        /// How far out of its arm's reach a hand is, once it has slid along what it holds.
        static Vector3 KmOut(Vector3 sh, Vector3 hand, Vector3 along, float slip)
        {
            const float arm = 27f;
            hand += along * Mathf.Clamp(Vector3.Dot(WpReach(sh, hand, along) - hand, along), -slip, slip);
            Vector3 d = hand - sh;
            float far = d.magnitude;
            return far <= arm ? Vector3.zero : d * (1f - arm / far);
        }

        /// The left hand, and the shield on it: carried round, tipped and moved by B and l (ahead the way it faces, to its right, up); `on`: with the other on the weapon.
        void KmLeft(float[] v, int shield, int l, float on, Vector3 grip, Vector3 along, bool free)
        {
            int lead = shield >= 0 ? shield : l;
            Vector3 hold = wpItems[lead].At, x = wpItems[lead].X;
            float spin = v[TmBlade] - v[KtYaw], bearing = Mathf.Atan2(x.y, x.x) * Mathf.Rad2Deg + spin, tilt = v[TmBlade + 1];
            Vector3 to = KmSpin(hold, spin) + KmSpin(KtV(v, KtLeft), bearing);
            for (int n = 0; n < 2; n++)
            {
                int i = n == 0 ? shield : l;
                if (i < 0)
                    continue;
                var w = wpItems[i];
                w.At = to + KmTip(KmSpin(w.At - hold, spin), bearing, tilt);
                w.X = KmTip(KmSpin(w.X, spin), bearing, tilt);
                if (on > 0f && (shield < 0 || free && i == l))
                {
                    w.At = Vector3.Lerp(w.At, grip, on);
                    w.X = Vector3.Lerp(w.X, along, on).normalized;
                }
                wpItems[i] = w;
            }
        }

        // --- The wake -------------------------------------------------------------------------------------------------------------

        /// Where the weapon's end has got to: round the body in small steps from where it was.
        void KmSample(Player p, KmBody b, KmSet set, Vector3 tip, Vector3 mid)
        {
            if (b.Ball != null)
                CnSample(p, b, ref tip, ref mid);  // (the Censer's wake is its head's)
            float now = KtClock, e = Mathf.Clamp01(b.K.Now[KtCut]);
            var path = b.K.Path;
            if (now <= b.At && b.Seen)
                return;
            Vector3 was = new Vector3(b.Disp.X, b.Disp.Y, 24f), at = new Vector3(p.Disp.X, p.Disp.Y, 24f);
            bool on = e > 0.01f || path.Count > 0 && path[path.Count - 1].E > 0f;
            if (on)
            {
                int n = 1;
                float turn = 0f, round = set.Laid && b.RoundOf == b.K.At ? KmTurned(b) - b.Round : 0f;
                bool spun = Mathf.Abs(round) > 90f && Mathf.Abs(round) < 720f;  // (a hit-stop let go mid-spin: all the way it really went)
                if (b.Seen && now - b.At < (spun ? 0.25f : 0.06f))
                {
                    turn = Mathf.Acos(Mathf.Clamp(Vector3.Dot((b.Tip - was).normalized, (tip - at).normalized), -1f, 1f)) * Mathf.Rad2Deg;
                    n = spun ? Mathf.Clamp(Mathf.CeilToInt(Mathf.Abs(round) / 5f), 1, 90) : turn > 150f ? 1 : Mathf.Clamp(Mathf.CeilToInt(turn / 5f), 1, 30);
                }
                for (int i = 1; i <= n; i++)
                {
                    float f = (float)i / n;
                    Vector3 mid0 = Vector3.Lerp(was, at, f), t1 = mid0 + (spun ? KmRound(b.Tip - was, tip - at, round, f) : KmArc(b.Tip - was, tip - at, f)), i1 = mid0 + (spun ? KmRound(b.In - was, mid - at, round, f) : KmArc(b.In - was, mid - at, f));
                    if (n == 1)
                    {
                        t1 = tip; i1 = mid;
                    }
                    path.Add(new KtPath { In = i1, Tip = t1, Far = t1, T = Mathf.Lerp(b.At, now, n == 1 ? 1f : f), E = e, Rose = b.Rare });
                }
            }
            b.Seen = true; b.At = now; b.Tip = tip; b.In = mid; b.Disp = p.Disp; b.Round = KmTurned(b); b.RoundOf = b.K.At;
        }

        static float KmTurned(KmBody b) => b.K.Now[KtYaw] + b.Held[KtBlade];

        /// From `a` to `c` the way a turn of about `deg` takes it, flat round the body.
        static Vector3 KmRound(Vector3 a, Vector3 c, float deg, float f)
        {
            float from = Mathf.Atan2(a.y, a.x), by = Mathf.Atan2(c.y, c.x) - from;
            by += MathX.Tau * Mathf.Round((deg * Mathf.Deg2Rad - by) / MathX.Tau);
            float r = Mathf.Lerp(Mathf.Sqrt(a.x * a.x + a.y * a.y), Mathf.Sqrt(c.x * c.x + c.y * c.y), f), at = from + by * f;
            return new Vector3(Mathf.Cos(at) * r, Mathf.Sin(at) * r, Mathf.Lerp(a.z, c.z, f));
        }

        static Vector3 KmArc(Vector3 a, Vector3 c, float f)
        {
            float la = a.magnitude, lc = c.magnitude;
            Vector3 d = Vector3.Lerp(a / Mathf.Max(0.1f, la), c / Mathf.Max(0.1f, lc), f);
            return d.normalized * Mathf.Lerp(la, lc, f);
        }

        /// Every one of these weapons' wakes, once the effects have drawn them: `glow`: the additive pass.
        void KmTrails(bool glow)
        {
            if (!Ef3D)
                return;
            foreach (var p in game.Players.Values)
                if (KmOn(p) && KmOf(p).K.Path.Count > 1)
                {
                    EfBegin(p.Disp);
                    KmWake(KmOf(p).K, KmSetOf(p), glow);
                    EfEnd();
                }
        }

        void KmWake(KtBody b, KmSet set, bool glow)
        {
            var white = new Rgba(1f, 1f, 1f);
            for (int i = 1; i < b.Path.Count; i++)
            {
                KtPath p = b.Path[i - 1], q = b.Path[i];
                float a = p.E * Mathf.Clamp01(1f - (KtClock - p.T) / KmLife), c = q.E * Mathf.Clamp01(1f - (KtClock - q.T) / KmLife);
                if (a + c < 0.01f || (q.Tip - p.Tip).sqrMagnitude < 0.01f)
                    continue;
                KtSlice(p, q);
                Rgba light = q.Rose ? set.Rare : set.Light, deep = q.Rose ? set.Rare.Darkened(0.45f) : set.Deep;
                Vector3 p0 = Vector3.Lerp(p.In, p.Tip, 0.75f * (1f - a)), q0 = Vector3.Lerp(q.In, q.Tip, 0.75f * (1f - c)), p1 = Vector3.Lerp(p.In, p.Tip, 0.9f), q1 = Vector3.Lerp(q.In, q.Tip, 0.9f);
                if (glow)
                {
                    TmStrip(Vector3.Lerp(p.In, p.Tip, 0.45f), Vector3.Lerp(q.In, q.Tip, 0.45f), q.Tip, p.Tip, light.WithAlpha(0f), light.WithAlpha(0f), light.WithAlpha(0.5f * c), light.WithAlpha(0.5f * a));
                    continue;
                }
                TmStrip(p0, q0, q.Tip, p.Tip, deep.WithAlpha(0f), deep.WithAlpha(0f), deep.Mix(light, 0.55f).WithAlpha(0.5f * c), deep.Mix(light, 0.55f).WithAlpha(0.5f * a));
                TmStrip(p1, q1, q.Tip, p.Tip, light.WithAlpha(0.05f * a), light.WithAlpha(0.05f * c), white.WithAlpha(0.8f * c), white.WithAlpha(0.8f * a));
            }
        }

        /// Where its feet stand in the guard (Footsteps.cs).
        void KmStand(Player p, out V2 right, out V2 left)
        {
            var c = KmSetOf(p).Clips[KmOf(p).Guard];
            right = new V2(c.At(KtFootR, 0f, -0.4f), c.At(KtFootR + 1, 0f, 6f)); left = new V2(c.At(KtFootL, 0f, -0.4f), c.At(KtFootL + 1, 0f, -6f));
        }
    }
}
