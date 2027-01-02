using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Arena
{
    /// The Healer Soldier's four abilities in the 3D view (Docs/HealerSoldierRework.md): what their moves share.
    ///   - MdcOf: the caster's body, in a pose clip (KatanaMoves.cs) set off by what every screen gets: its Mend Pulse, Pill Mortar or Decoy Dummy zone, or its own
    ///     FxKind.AdrenalineDart. Taken from and handed back to the gun's moves the way Bulldoze's are (DzTake, DzGive; the figure: DzSoldier, the gun slung on
    ///     its back and MdcHeld in its hands), sooner if it shoots or walks off.
    ///   - MdcDraw, in both passes: HeartMoves.cs, MortarMoves.cs, BoosterMoves.cs, WobblerMoves.cs. MdcThings: what flies (pills, injectors).
    ///   - MdcFeel: the hit-stops and shakes of your own.
    ///   - the pieces of light the four are made of.
    public partial class ArenaApp
    {
        enum MdcMove { Fist, Clap, Mortar, Boost, SelfBoost, Decoy }

        sealed class MdcState
        {
            public readonly KtBody K = new KtBody { Legs = 9f };
            public MdcMove Move;
            public long Key;            // which cast it is in, or was last
            public bool Over = true;    // its body is its gun's own again
            public KtClip Clip;
            public float Clock = -9f, Began, Aim;
            public int Pills;
            public float Age(float now) => now - Began;
        }
        static readonly Vector3 MdcSling = new Vector3(-11f, 7f, 23f), MdcSlingL = new Vector3(-11f, -7f, 23f);  // where the gun hangs while his hands are busy,
        const float MdcSlingYaw = -1.75f, MdcSlingPitch = 0.85f;                                                 // across his back, and which way it points
        readonly Dictionary<int, MdcState> mdcStates = new Dictionary<int, MdcState>();
        readonly HashSet<long> mdcFelt = new HashSet<long>();

        static readonly Rgba MdcGreen = new Rgba(0.35f, 1f, 0.55f), MdcMint = new Rgba(0.8f, 1f, 0.88f), MdcRed = new Rgba(1f, 0.3f, 0.3f), MdcWhite = new Rgba(0.95f, 0.96f, 0.95f), MdcCross = new Rgba(0.86f, 0.13f, 0.15f),
            MdcSteel = new Rgba(0.6f, 0.66f, 0.7f), MdcIron = new Rgba(0.2f, 0.22f, 0.25f), MdcYellow = new Rgba(1f, 0.82f, 0.2f), MdcDust = new Rgba(0.6f, 0.6f, 0.62f), MdcPale = new Rgba(1f, 0.9f, 0.5f);
        static readonly Rgba[] MdcScraps = { new Rgba(0.96f, 0.94f, 0.87f), new Rgba(0.96f, 0.94f, 0.87f), new Rgba(0.45f, 1f, 0.6f), new Rgba(0.9f, 0.2f, 0.22f) };

        void ClearHealerSoldierLooks()
        {
            mdcStates.Clear(); mdcFelt.Clear(); mdcHeard.Clear();
            ecgLines.Clear(); ecgGone.Clear();
            pilTurn.Clear();
            wobToys.Clear();
        }

        // --- The body ----------------------------------------------------------------------------------------------------------

        /// In one of the moves, its whole body this file's.
        bool MdcOn(Player p) => WpReady && fxOn && !PwLone && game != null && p != null && p.Kit == Kit.Soldier && p.Weapon != null && DzGun(p.Weapon.Id) && !p.Downed && !IsChicken(p)
            && !Game.FoamOn(p) && !Game.RocketOn(p) && !Game.TankOn(p) && !MdcOf(p).Over;

        /// Another move takes the body over from it: where it was goes into `v`. False: it wasn't in one.
        bool MdcCut(Player p, float[] v)
        {
            if (!mdcStates.TryGetValue(unchecked(p.Id + pwSalt), out var s) || s.Over)
                return false;
            System.Array.Copy(s.K.Now, v, KtN);
            s.Over = true;
            return true;
        }

        /// How far into it shooting or walking off ends it: its work is done.
        static float MdcHold(MdcMove m) => m == MdcMove.Fist ? Game.PulseFist + 0.04f : m == MdcMove.Clap ? 0f : m == MdcMove.Decoy ? Game.DecoyFly + 0.02f : 0.22f;

        /// The newest cast of `p`'s that has a move, or a key of 0.
        long MdcNewest(Player p, out MdcMove move, out float age, out float aim, out int pills)
        {
            long key = 0;
            move = MdcMove.Fist; age = 99f; aim = p.Aim; pills = 0;
            foreach (var z in game.Zones.Values)
            {
                if (z.Owner != p.Id || z.Kind != ZoneKind.MendPulse && z.Kind != ZoneKind.PillMortar && z.Kind != ZoneKind.DecoyDummy)
                    continue;
                float a = z.Duration - z.T;
                var m = z.Kind == ZoneKind.PillMortar ? MdcMove.Mortar : z.Kind == ZoneKind.DecoyDummy ? MdcMove.Decoy : MdcMove.Fist;
                if (z.Kind == ZoneKind.MendPulse && a > EcgClapAt)
                {
                    a -= EcgClapAt;
                    m = MdcMove.Clap;
                }
                if (a >= age)
                    continue;
                age = a; move = m; aim = z.Aim;
                key = z.Id * 8L + (int)m + 1;
                if (m == MdcMove.Mortar)
                    pills = Game.PillMortarPillsOf(z);
            }
            foreach (var fx in FxOf(FxKind.AdrenalineDart))
            {
                if ((int)fx.Pos2.X != p.Id || (int)fx.Pos2.Y != p.Id || fx.T >= age)
                    continue;
                age = fx.T; move = JabAlone(p, fx) ? MdcMove.SelfBoost : MdcMove.Boost; aim = p.Aim;
                key = -1 - System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(fx);
            }
            return key;
        }

        static KtClip MdcClip(MdcMove m, int pills)
        {
            switch (m)
            {
                case MdcMove.Fist: return EcgFistClip;
                case MdcMove.Clap: return EcgClapClip;
                case MdcMove.Mortar: return PilClip(pills);
                case MdcMove.Boost: return JabClip;
                case MdcMove.SelfBoost: return JabSelfClip;
                default: return WobClip;
            }
        }

        MdcState MdcOf(Player p)
        {
            int key = unchecked(p.Id + pwSalt);
            if (!mdcStates.TryGetValue(key, out var s))
                mdcStates[key] = s = new MdcState();
            float now = KtClock;
            if (now == s.Clock)
                return s;
            s.Clock = now;
            var b = s.K;
            var walk = WalkOf(p);
            float going = walk != null ? Mathf.Clamp01(walk.Going) : 0f;
            bool busy = p.Firing || going > 0.5f;
            long cast = MdcNewest(p, out var move, out float age, out float aim, out int pills);
            if (cast != 0 && cast != s.Key && age < 0.2f)
            {
                s.Key = cast;
                if (move != MdcMove.Clap || !busy)  // (the clap is for one who stood and watched it go round)
                {
                    if (s.Over)
                        DzTake(p, b.Now);
                    System.Array.Copy(b.Now, b.From, KtN);
                    s.Move = move; s.Aim = aim; s.Pills = pills; s.Clip = MdcClip(move, pills);
                    s.Began = now - age; s.Over = false;
                }
            }
            if (s.Over)
                return s;
            float t = s.Age(now), end = s.Clip.End;
            if (t >= end || t < 0f || t > MdcHold(s.Move) && busy)
            {
                DzGive(p, b.Now);
                s.Over = true;
                return s;
            }
            float into = KtSoft(t / 0.05f), back = KtSoft((t - end + 0.2f) / 0.2f), face = MathX.WrapPi(s.Aim - p.Aim) * Mathf.Rad2Deg;
            for (int k = 0; k < KtN; k++)
            {
                float to = k == KtYaw ? face * (1f - back) : s.Clip.At(k, t, 0f), from = b.From[k];
                if (k == KtYaw || k == KtPitch || k == KtRoll || k == KtBlade)
                    from -= 360f * Mathf.Round((from - to) / 360f);
                b.Now[k] = Mathf.Lerp(from, to, into);
            }
            b.Weapon = p.Weapon.Id;
            b.Stepped = true; b.Walks = false; b.Loose = 0f;
            b.LegsOn = Mathf.Min(into, 1f - back) * (1f - going);  // (on the move its feet go on walking under it)
            b.At = now - 1f; b.Clock = now; b.Disp = p.Disp; b.Aim = p.Aim;
            b.Path.Clear();
            return s;
        }

        /// What's in its hands, `r` and `l` (the figure's units); DzSoldier.
        void MdcHeld(Player p, MdcState s, Vector3 r, Vector3 l)
        {
            float t = s.Age(KtClock);
            switch (s.Move)
            {
                case MdcMove.Mortar: PilHeld(s, t, r, l); break;
                case MdcMove.Boost: case MdcMove.SelfBoost: JabHeld(p, s, t, r, l); break;
                case MdcMove.Decoy: WobHeld(t, r); break;
            }
        }

        /// A pose clip's keys ("time values,...") moved: each time t becomes `to` + (t - `from`) * `k`.
        static string MdcKeys(string keys, float from, float to, float k = 1f)
        {
            var parts = keys.Split(',');
            for (int i = 0; i < parts.Length; i++)
            {
                int at = parts[i].IndexOf(' ');
                parts[i] = MdcN(to + (float.Parse(parts[i].Substring(0, at), CultureInfo.InvariantCulture) - from) * k) + parts[i].Substring(at);
            }
            return string.Join(",", parts);
        }
        static string MdcN(float t) => t.ToString("0.###", CultureInfo.InvariantCulture);

        /// Where a hand of `p` is, or about there if its figure isn't drawn (s 1 the right, -1 the left).
        static Vector3 MdcHand(Player p, int s, float ahead = 16f, float z = 34f)
        {
            V2 f = V2.FromAngle(p.Aim), at = p.Disp + f * ahead + f.Orthogonal() * (9f * s);
            return new Vector3(at.X, at.Y, z);
        }

        // --- Drawing ------------------------------------------------------------------------------------------------------------

        /// KtTrails; `glow`: the additive pass.
        void MdcDraw(bool glow)
        {
            if (!fxOn)
                return;
            EcgDraw(glow);
            PilDraw(glow);
            JabDraw(glow);
            WobDraw(glow);
        }

        /// WorldRenderer, over the arena's contents: what's in the air.
        void MdcThings()
        {
            PilPills();
            JabDarts();
        }

        readonly HashSet<long> mdcHeard = new HashSet<long>();

        /// Each frame: the sounds played by each game itself, in time with the moves (HealerSoldierSoundBank.cs).
        void UpdateHealerSoldierSounds()
        {
            if (mdcHeard.Count > 400)
                mdcHeard.Clear();
            foreach (var z in game.Zones.Values)
                if (z.Kind == ZoneKind.MendPulse || z.Kind == ZoneKind.PillMortar)
                    MdcSound(z.Id, 0, z.Duration - z.T, z.Kind == ZoneKind.PillMortar ? Sfx.PillMortarToss : Sfx.MendPulseThump, z.Owner, z.Pos);
            foreach (var fx in FxOf(FxKind.AdrenalineDart))
            {
                int key = System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(fx);
                V2 at = game.Players.TryGetValue((int)fx.Pos2.X, out var q) ? q.Pos : fx.Pos;
                if (!JabOwn(fx))
                    MdcSound(key, 1, fx.T - JabLeave, Sfx.AdrenalineThrow, (int)fx.Pos2.Y, fx.Pos);
                MdcSound(key, 2, fx.T - JabLands(fx), Sfx.AdrenalineShot, (int)fx.Pos2.X, at);
            }
        }

        void MdcSound(int id, int part, float since, Sfx sfx, int whose, V2 at)
        {
            if (since < 0f || since > 0.3f || !mdcHeard.Add(id * 4L + part))
                return;
            bool mine = whose == game.MyId;
            sounds?.Play(new SoundCue { Sfx = sfx, Ally = !mine, Quiet = mine ? 0f : game.QuietAt(at) }, Time.unscaledTime);
        }

        /// UpdateTankLooks, each frame: your own, felt as they land.
        void MdcFeel()
        {
            var me = game.Me;
            if (me == null)
                return;
            if (mdcFelt.Count > 300)
                mdcFelt.Clear();
            foreach (var z in game.Zones.Values)
            {
                if (z.Owner != me.Id)
                    continue;
                float a = z.Duration - z.T;
                if (z.Kind == ZoneKind.MendPulse)
                {
                    MdcBlow(z.Id, 0, a - Game.PulseFist, 0.05f, 6f);
                    MdcBlow(z.Id, 1, a - Game.PulseFist - Game.PulseSweep - Game.PulseShut, 0.08f, 9f);
                }
                else if (z.Kind == ZoneKind.PillMortar)
                {
                    int n = Game.PillMortarPillsOf(z);
                    MdcBlow(z.Id, 0, a - Game.PillMortarSlam, 0.04f, 4f);
                    for (int i = 0; i < n; i++)
                        MdcBlow(z.Id, 1 + i, a - Game.PillMortarFireAt(i, n), 0f, 2.5f);
                    MdcBlow(z.Id, 60, a - Game.PillMortarFireAt(n, n), 0.04f, 7f);
                    MdcBlow(z.Id, 61, a - Game.PillMortarFireAt(n, n) - Game.PillMortarBigFly, 0.09f, 11f);
                }
                else if (z.Kind == ZoneKind.DecoyDummy)
                    MdcBlow(z.Id, 0, a - Game.DecoyFly, 0.02f, 2.5f);
            }
            foreach (var fx in FxOf(FxKind.AdrenalineDart))
                if ((int)fx.Pos2.X == me.Id)
                    MdcBlow(System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(fx), 63, fx.T - JabLands(fx), 0.03f, 4f);
        }

        /// One of them (`part` of cast `id`), `since` s ago: once.
        void MdcBlow(int id, int part, float since, float stop, float shake)
        {
            if (since >= 0f && since < 0.2f && mdcFelt.Add(id * 64L + part))
                ClipBlow(stop, shake);
        }

        // --- Pieces of light: arena px, z off the floor ---------------------------------------------------------------------------

        static Vector3 Mdc3(V2 at, float z = 0f) => new Vector3(at.X, at.Y, z);

        /// A direction on a disc that faces the camera.
        static Vector3 MdcFace(float a) => new Vector3(Mathf.Cos(a), -0.6f * Mathf.Sin(a), 0.8f * Mathf.Sin(a));

        /// A plus sign of light facing the camera.
        void MdcPlus(Vector3 c, float s, Rgba col)
        {
            Vector3 r = MdcFace(0f) * s, u = MdcFace(MathX.Pi / 2f) * s;
            EfStick(c - r, c + r, s * 0.62f, s * 0.62f, col, col);
            EfStick(c - u, c + u, s * 0.62f, s * 0.62f, col, col);
        }

        /// A heart facing the camera.
        void MdcHeart(Vector3 c, float s, Rgba col)
        {
            EfSolidAt(DzV(c));
            Vector3 m = EfCam(c), was = Vector3.zero;
            Color mid = EfInk(col.Mix(Rgba.White, 0.35f)), rim = EfInk(col);
            const int n = 26;
            for (int i = 0; i <= n; i++)
            {
                float a = MathX.Tau * i / n, x = Mathf.Pow(Mathf.Sin(a), 3f), y = (13f * Mathf.Cos(a) - 5f * Mathf.Cos(2f * a) - 2f * Mathf.Cos(3f * a) - Mathf.Cos(4f * a)) / 16f;
                Vector3 q = m + new Vector3(x * s * 1.1f, y * s * 1.1f, 0f);
                if (i > 0)
                    EfTriCam(m, was, q, mid, rim, rim);
                was = q;
            }
            EfSolidDone();
        }

        readonly List<Vector3> mdcBand = new List<Vector3>();
        readonly List<Rgba> mdcBandCol = new List<Rgba>();

        /// A band of light through the points of mdcBand in mdcBandCol's colours, facing the camera: `wa` px wide at its start, `wb` at its end. (EfStick by
        /// EfStick, a tight turn shows its joints.)
        void MdcBand(float wa, float wb, bool closed = false)
        {
            int n = mdcBand.Count;
            Vector3 pl = Vector3.zero, pm = Vector3.zero, pr = Vector3.zero;
            Color pc = new Color(0f, 0f, 0f, 0f);
            for (int i = 0; i < n; i++)
            {
                Vector3 from = i > 0 ? mdcBand[i - 1] : closed ? mdcBand[n - 2] : mdcBand[i], to = i < n - 1 ? mdcBand[i + 1] : closed ? mdcBand[1] : mdcBand[i], m = EfCam(mdcBand[i]);
                Vector3 across = EfAcross(to - from) * (Mathf.Lerp(wa, wb, i / (n - 1f)) * 0.5f), l = m + across, r = m - across;
                Color c = EfInk(mdcBandCol[i]);
                if (i > 0)
                {
                    EfSolidAt(DzV((mdcBand[i] + mdcBand[i - 1]) * 0.5f));
                    Color was = pc, edge = c;
                    was.a *= 0.35f; edge.a *= 0.35f;
                    EfQuadCam(pl, l, m, pm, was, edge, c, pc);
                    EfQuadCam(pm, m, r, pr, pc, c, edge, was);
                    EfSolidDone();
                }
                pl = l; pm = m; pr = r; pc = c;
            }
            mdcBand.Clear(); mdcBandCol.Clear();
        }

        /// A ring standing in the air across `way`, turned some to the camera (edge on, it would be a bar).
        void MdcHoop(Vector3 c, Vector3 way, float r, float w, Rgba col, int n = 32)
        {
            way = (way.normalized + new Vector3(0f, 0.55f, 0.62f)).normalized;
            Vector3 s = Vector3.Cross(way, Mathf.Abs(way.z) > 0.9f ? Vector3.right : Vector3.forward).normalized, u = Vector3.Cross(s, way);
            for (int i = 0; i <= n; i++)
            {
                float a = MathX.Tau * i / n;
                Vector3 q = c + s * (Mathf.Cos(a) * r) + u * (Mathf.Sin(a) * r);
                q.z = Mathf.Max(0.5f, q.z);
                mdcBand.Add(q); mdcBandCol.Add(col);
            }
            MdcBand(w * 1.3f, w * 1.3f, true);
        }

        /// A blow landing: a white heart, a ring standing across `way`, a star of rays.
        void MdcFlash(Vector3 c, float a, float r, Vector3 way, Rgba col, bool glow)
        {
            if (a < 0f || a > 0.3f)
                return;
            V2 at = DzV(c);
            float u = a / 0.3f, f = 1f - u;
            EfBegin(at, c.z);
            if (glow)
            {
                EfPuff(at, c.z, r * 1.2f, col.WithAlpha(0.7f * f * f));
                EfEnd();
                return;
            }
            if (a < 0.1f)
                EfPuff(at, c.z, r * 0.6f * (1f - a / 0.14f), Rgba.White);
            MdcHoop(c, way, r * (0.35f + 0.75f * KnUp(u)), 4.5f * f + 0.6f, col.WithAlpha(f));
            for (int i = 0; i < 8; i++)
            {
                Vector3 d = MdcFace(i * MathX.Tau / 8f + 0.4f + c.x);
                float b = r * (0.3f + 0.9f * KnUp(u));
                EfStick(c + d * (b * 0.7f), c + d * (b + r * 0.45f * f), 4f * f, 0.4f, Rgba.White.Mix(col, u).WithAlpha(f), col.WithAlpha(0f));
            }
            EfEnd();
        }

        /// Sparks thrown out of `c`, falling.
        void MdcSparks(Vector3 c, float a, float life, int n, float speed, float up, Rgba col, int seed, float w = 2.4f)
        {
            if (a < 0f || a >= life)
                return;
            if (fxReduced)
                n /= 2;
            EfBegin(DzV(c), Mathf.Max(4f, c.z));
            float u = a / life, b = Mathf.Max(0f, a - 0.045f);
            for (int i = 0; i < n; i++)
            {
                float g = MathX.Pi * EfNoise(seed + i * 3), sp = speed * (0.55f + 0.45f * EfNoise(seed + i * 5)), vz = up * (0.7f + 0.5f * EfNoise(seed + i * 7));
                Vector3 d = new Vector3(Mathf.Cos(g) * sp, Mathf.Sin(g) * sp, vz), p = c + d * a, q = c + d * b;
                p.z -= 380f * a * a;
                q.z = Mathf.Max(0.6f, q.z - 380f * b * b);
                if (p.z < 0.6f)
                    continue;
                EfStick(p, q, w * (1f - u * 0.7f), 0.3f, Rgba.White.Mix(col, Mathf.Clamp01(u * 3f)).WithAlpha(1f - u * u), col.WithAlpha(0f));
            }
            EfEnd();
        }

        /// Scraps of paper: flung out, then fluttering down.
        void MdcPaper(Vector3 c, float a, float reach, float high, int n, int seed, float life, Rgba[] cols)
        {
            if (a < 0f || a >= life)
                return;
            if (fxReduced)
                n /= 2;
            EfAir(30f);
            float o = 1f - Mathf.Exp(-5.5f * a), al = 1f - Mathf.Clamp01((a - life * 0.65f) / (life * 0.35f));
            for (int i = 0; i < n; i++)
            {
                float g = EfNoise(seed + i * 3) * MathX.Pi, r = reach * (0.55f + 0.5f * EfNoise(seed + i * 5)) * o, z = c.z + high * (0.6f + 0.5f * EfNoise(seed + i * 7)) * o - 62f * a * a * (0.8f + 0.3f * EfNoise(seed + i * 9));
                V2 p = DzV(c) + V2.FromAngle(g) * r + new V2(Mathf.Sin(a * 8f + i) * 5f, Mathf.Cos(a * 7f + i * 2f) * 4f);
                float s = 3.4f + 1.2f * EfNoise(seed + i * 11), h = a * (9f + 4f * EfNoise(seed + i * 13)) + i;
                Vector3 m = new Vector3(p.X, p.Y, Mathf.Max(1.2f, z)), d = z < 2f ? new Vector3(Mathf.Cos(i), Mathf.Sin(i), 0f) : new Vector3(Mathf.Cos(h), Mathf.Sin(h * 0.8f), Mathf.Sin(h * 1.3f)).normalized;
                Rgba k = cols[i % cols.Length].WithAlpha(al);
                EfStick(m - d * s, m + d * s, 3.4f, 3.4f, k, EfShade(k, 0.75f));
            }
            EfEnd();
        }

        /// Waves standing on the floor, rolling out to `r` from `at`, and the light under them.
        void MdcWave(V2 at, float r, float a, Rgba col, bool glow)
        {
            float u = a / 0.42f, grow = KnUp(u), fade = 1f - u;
            if (a < 0f || u >= 1f)
                return;
            EfBegin(at, 6f);
            if (glow)
            {
                EfPuff(at, 8f, Mathf.Min(r, 130f) * (0.3f + 0.3f * grow), col.WithAlpha(0.6f * fade * fade));
                EfWave(at, r * grow, 26f * fade + 4f, col.WithAlpha(0.45f * fade));
            }
            else
            {
                EfWave(at, r * grow, 30f * fade + 5f, col.WithAlpha(0.85f * fade));
                EfWave(at, r * grow * 0.96f, 13f * fade + 3f, Rgba.White.Mix(col, 0.25f).WithAlpha(fade));
                EfWave(at, r * 0.62f * grow, 17f * fade + 2f, col.WithAlpha(0.5f * fade));
            }
            EfEnd();
        }

        /// A shaft of light standing on the floor: soft sides, fading as it goes up.
        void MdcShaft(V2 at, float w, float h, Rgba col)
        {
            if (col.A <= 0.01f)
                return;
            EfSolidAt(at);
            const int n = 12;
            Color none = EfInk(col.WithAlpha(0f));
            Vector3 up = EfCam(Mdc3(at, h)) - EfCam(Mdc3(at));
            for (int i = 0; i < n; i++)
            {
                float a = -1f + 2f * i / n, b = a + 2f / n, sa = Mathf.Sqrt(Mathf.Max(0f, 1f - a * a)), sb = Mathf.Sqrt(Mathf.Max(0f, 1f - b * b));
                Color ca = EfInk(col.WithAlpha(col.A * sa * sa * sa)), cb = EfInk(col.WithAlpha(col.A * sb * sb * sb));
                Vector3 la = EfCam(Mdc3(at + new V2(a * w * 0.5f, 0f), 1f)), lb = EfCam(Mdc3(at + new V2(b * w * 0.5f, 0f), 1f));
                EfQuadCam(la, la + up, lb + up, lb, ca, none, none, cb);
                EfQuadCam(la, EfCam(Mdc3(at + new V2(a, sa) * (w * 0.5f), 1f)), EfCam(Mdc3(at + new V2(b, sb) * (w * 0.5f), 1f)), lb, ca, none, none, cb);
            }
            EfSolidDone();
        }

        /// Somebody healed: a shaft of light, rings climbing them, crosses rising.
        void MdcHealed(V2 at, float a, int seed, bool glow, float k = 1f)
        {
            if (a < 0f || a > 0.9f)
                return;
            float u = a / 0.9f, f = 1f - u;
            EfBegin(at, 24f);
            if (glow)
            {
                EfPuff(at, 26f, 32f * k, MdcGreen.WithAlpha(0.4f * f * f));
                EfEnd();
                return;
            }
            EfDown();
            Circle(at, 26f, MdcGreen.WithAlpha(0.25f * f), 24);
            Arc(at, 26f, 2.4f, MdcGreen.WithAlpha(0.8f * f), 32);
            EfUp();
            MdcShaft(at, 40f * k * (0.6f + 0.4f * f), 100f * k, MdcGreen.WithAlpha(0.42f * f * f));
            EfWave(at, 23f, 26f * f, MdcGreen.WithAlpha(0.45f * f), 26, 0f, MathX.Tau, 0f);
            if (a < 0.3f)
            {
                float v = a / 0.3f;
                EfWave(at, 16f + 34f * k * KnUp(v), 16f * (1f - v) + 2f, MdcMint.WithAlpha(0.8f * (1f - v)));
            }
            for (int i = 0; i < 6; i++)
            {
                V2 q = at + V2.FromAngle(EfNoise(seed + i) * MathX.Pi) * (16f + 7f * EfNoise(seed + i + 5));
                MdcPlus(Mdc3(q, 8f + (52f + 14f * EfNoise(seed + i + 11)) * u), 4.2f, MdcGreen.Mix(Rgba.White, 0.25f).WithAlpha(Mathf.Min(1f, f * 2f)));
            }
            EfEnd();
        }

        /// Two threads of light winding up round somebody, `col` at their tails.
        void MdcSwirl(V2 at, float a, float life, Rgba head, Rgba col, float turn = 1f)
        {
            if (a < 0f || a > life)
                return;
            float u = a / life, f = 1f - u * u;
            EfBegin(at, 30f);
            for (int k = 0; k < 2; k++)
            {
                for (int i = 0; i <= 26; i++)
                {
                    float q = i / 26f, z = Mathf.Min(64f, 80f * Mathf.Max(0f, u * 1.5f - 0.5f * q)), g = turn * (a * 14f - q * 3.5f) + k * MathX.Pi, r = 20f + 3f * u;
                    mdcBand.Add(new Vector3(at.X + Mathf.Cos(g) * r, at.Y + Mathf.Sin(g) * r, 3f + z));
                    mdcBandCol.Add(head.Mix(col, q).WithAlpha((1f - q) * f));
                }
                MdcBand(6f, 0.5f);
            }
            EfEnd();
        }

        /// A puff of smoke rolling out.
        void MdcPuff(Vector3 c, float a, float r, int seed, bool glow)
        {
            if (glow || a < 0f || a > 0.6f)
                return;
            float u = a / 0.6f;
            V2 at = DzV(c);
            EfBegin(at, Mathf.Max(5f, c.z));
            for (int i = 0; i < 10; i++)
            {
                float g = i * MathX.Tau / 10f + 0.4f * EfNoise(seed + i);
                EfPuff(at + V2.FromAngle(g) * (r * (0.25f + 0.75f * KnUp(u))), c.z + 4f + 12f * u * (1f + 0.5f * EfNoise(seed + i * 3)), r * (0.16f + 0.2f * u), MdcDust.Mix(Rgba.White, 0.25f).WithAlpha(0.42f * (1f - u)));
            }
            EfEnd();
        }

        static int MdcSeed(V2 at) => Mathf.RoundToInt(at.X * 7f + at.Y * 3f) & 1023;
    }
}
