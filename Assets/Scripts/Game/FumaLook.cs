using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Fuma Shuriken's stars (Core/FumaOrbit.cs, Docs/FumaRework.md). Where each is comes from Game.FumaPose and a clock: each screen runs its own copy of
    /// that clock every frame and eases it toward the host's (FumaView), so the star moves smoothly however often snapshots come.
    ///   - FumaTick (once a frame, whichever pass is first): the clock, where every star is, which way its disc is tipped, and where it has been.
    ///   - DrawFumaWorld (with the players): the stars, in the hand, on a move's path or circling; and the stolen stars.
    ///   - DrawFumaFloor (under the enemies): the grooves cut in the floor. DrawFumaBlowFx (WorldEffects.cs): the cracks where it comes down.
    ///   The wake, the wire and what its moves throw up: Views/Models/FumaMoves.cs. The body: Views/Models/NinjaMoves.cs, from FumaMotion's poses.
    public partial class ArenaApp
    {
        static readonly Rgba FumaBlade = new Rgba(0.79f, 0.8f, 0.88f), FumaEdge = new Rgba(0.96f, 0.96f, 1f), FumaHub = new Rgba(0.23f, 0.24f, 0.32f);
        const float FumaWakeLife = 0.17f, FumaPx = 1.25f, FumaLeap = 0.14f;  // s a wake lasts; the star's size against its model's; s it takes from where a cut-off move had it
        const float FumaScar = 1.1f;  // s a groove lasts

        struct FumaSpot { public Vector3 P, N; public float R, T, Hot; }
        struct FumaGroove { public V2 A, B; public float T, Z; }

        /// One star, or one half of it.
        class FumaStar
        {
            public Vector3 At, N = new Vector3(0f, 0f, 1f), Off;  // where it is, its disc's up, and how far it still is from where it should be
            public bool Seen, Out;                                // drawn last frame; out of the hand
            public readonly List<FumaSpot> Way = new List<FumaSpot>();
        }

        class FumaView
        {
            public float Clock, Seen = -1f, Age, Now = -9f;
            public bool Live, Homed;
            public byte Stance, Minis, Move;
            public float MoveAt, Spin, Turn, Size = 1f, Gold, T;  // Turn: turns a second; Gold: 0 Throw's violet, 1 the wire's gold; T: how far into its move
            public V2 Home, Seat;
            public Vector3 Hand; public float HandAt = -9f;  // from the player's feet; when the figure last had it there
            public float Leapt = -9f;                        // when what it was doing was last cut off
            public int Frame = -9, Drawn = -9, Stars;
            public readonly FumaStar[] Star = new FumaStar[Game.FumaMaxStars * 2];  // (the second of each pair: Split Stars' other half)
            public readonly List<FumaGroove> Cut = new List<FumaGroove>();
            public readonly float[] MiniBorn = new float[Game.FumaStealCap];
            public FumaView() { for (int i = 0; i < Star.Length; i++) Star[i] = new FumaStar(); }
        }

        readonly Dictionary<int, FumaView> fumaViews = new Dictionary<int, FumaView>();

        static Rgba FumaColor(FumaView v) => Game.FumaInk.Mix(Game.FumaHot, v.Gold);

        /// This screen's view of a player's stars, brought up to this frame.
        FumaView FumaTick(Player p)
        {
            FumaView v;
            if (!fumaViews.TryGetValue(p.Id, out v))
            {
                fumaViews[p.Id] = v = new FumaView();
                v.Minis = p.FumaMinis;  // (stars already circling when this screen first sees them don't fly in again)
                v.Stance = p.FumaStance; v.Gold = p.FumaStance;
                for (int i = 0; i < Game.FumaStealCap; i++)
                    v.MiniBorn[i] = -9f;
            }
            if (v.Frame == Time.frameCount)
                return v;
            v.Frame = Time.frameCount;
            float now = KtClock, dt = Mathf.Clamp(now - v.Now, 0f, 0.1f);
            bool fresh = now < v.Now || now - v.Now > 0.5f;
            v.Now = now;

            // the clock: it runs every frame and is eased toward the host's (snapping when far off, and as a move starts from rest)
            if (p.FumaClock != v.Seen)
            {
                v.Seen = p.FumaClock;
                v.Age = 0f;
            }
            else
                v.Age += dt;
            bool live = p.FumaStance != 0 || p.FumaMove != 0;  // (at rest in the Throw stance a guest is told nothing: Game.SyncFumaOrbit)
            float est = p.FumaClock + Mathf.Min(v.Age, 0.25f);  // (where the host's clock should be by now)
            if (!live)
                v.Clock += dt;
            else if (!v.Live || Mathf.Abs(est - v.Clock) > 0.25f)
                v.Clock = est;
            else
                v.Clock += dt + (est - v.Clock) * Mathf.Min(1f, 8f * dt);
            v.Live = live;

            var m = FumaMotion.Of(p.FumaMove);
            v.T = m == null ? 0f : Mathf.Clamp(Game.FumaTime(p, v.Clock), 0f, m.Len);
            bool cut = p.FumaMove != v.Move || p.FumaStance != v.Stance || m != null && p.FumaMoveAt != v.MoveAt;
            if (cut)
            {
                v.Homed = false;
                v.Leapt = now;
            }
            v.Move = p.FumaMove; v.Stance = p.FumaStance; v.MoveAt = p.FumaMoveAt;
            if (m != null && m.Leave > 0f && v.T >= m.Leave && !v.Homed)
            {
                v.Homed = true;
                v.Home = p.Disp;
            }
            V2 lag = v.Homed ? v.Home - p.Disp : V2.Zero, was = v.Seat;
            v.Seat = p.Disp;

            float soft = fresh ? 1f : 1f - Mathf.Exp(-22f * dt);
            bool rest = m == null, orbit = p.FumaStance == 1;
            bool gold = rest ? orbit : m.Stance == m.To ? m.To == 1 : m.To == 1 ? v.T > FumaMotion.HaulAt - 0.06f : v.T < m.Leave + 0.1f;
            v.Gold = fresh ? (gold ? 1f : 0f) : Mathf.MoveTowards(v.Gold, gold ? 1f : 0f, dt / 0.15f);
            v.Turn += ((rest ? orbit ? 4f : 0.5f : m.Star.At('p', 0, v.T, 4f)) - v.Turn) * soft;
            v.Size += ((rest ? 1f : m.Star.At('u', 0, v.T, 1f)) - v.Size) * soft;
            v.Spin = Mathf.Repeat(v.Spin + v.Turn * dt * MathX.Tau * (p.FumaSpin < 0f && orbit ? -1f : 1f), MathX.Tau);

            float held = rest ? orbit ? 0f : 1f : Mathf.Clamp01(m.Star.At('e', 0, v.T, 0f)), tipN = rest ? 0f : m.Star.At('n', 0, v.T, 0f), tipW = rest ? orbit ? 0f : 64f : m.Star.At('w', 0, v.T, 0f);
            if (!rest && m.Stance == 0 && p.FumaFromR > 0f)
                held *= FumaMotion.Ease(v.T, 0f, 0.16f);  // (snatched back out of the air)
            V2 front = V2.FromAngle(p.Aim);
            Vector3 hand = now - v.HandAt < 0.2f && now >= v.HandAt ? EfV(p.Disp, 0f) + v.Hand : EfV(p.Disp + front * 20f, 26f);
            float tn = tipN * Mathf.Deg2Rad, tw = tipW * Mathf.Deg2Rad, face = held > 0.5f ? p.Aim + (rest ? 0f : m.At('y', 0, v.T, 0f) * Mathf.Deg2Rad) : rest ? p.Aim : p.FumaLashAim;
            v.Stars = Mathf.Clamp(rest && !orbit ? 1 : p.FumaStars, 1, Game.FumaMaxStars);
            bool apart = m != null && m.Id == FumaMove.Split && m.Star.At('g', 0, v.T, 0f) > 0.5f;
            for (int i = 0; i < v.Star.Length; i++)
            {
                var s = v.Star[i];
                bool half = i % 2 == 1, shown = i / 2 < v.Stars && (!half || apart) && (i == 0 || held < 0.6f);
                while (s.Way.Count > 0 && (now - s.Way[0].T > FumaWakeLife || now < s.Way[0].T))
                    s.Way.RemoveAt(0);
                if (!shown)
                {
                    s.Seen = s.Out = false;
                    continue;
                }
                V2 off = Game.FumaPose(p, v.Clock, i / 2, v.Stars, lag, half, out float z);
                Vector3 to = Vector3.Lerp(EfV(p.Disp + off, z), hand, held);
                float y = Mathf.Sin(tw) * (half ? -1f : 1f), x = Mathf.Sin(tn) * Mathf.Cos(tw), ca = Mathf.Cos(face), sa = Mathf.Sin(face);
                var up = new Vector3(x * ca - y * sa, x * sa + y * ca, Mathf.Cos(tn) * Mathf.Cos(tw));
                if (!s.Seen || fresh)
                {
                    s.Off = Vector3.zero; s.N = up;
                }
                else if (cut)  // (from where it was drawn last, moving with its thrower)
                    s.Off = s.At + EfV(p.Disp - was, 0f) - to;
                s.N = Vector3.Lerp(s.N, up, soft).normalized;
                if (s.N.sqrMagnitude < 0.5f)
                    s.N = up;
                s.At = to + s.Off * (1f - FumaMotion.Ease(now - v.Leapt, 0f, FumaLeap));
                s.Seen = true; s.Out = held < 0.5f;
                if (dt <= 0f && s.Way.Count > 0)
                    continue;
                int n = s.Way.Count;
                float speed = n == 0 ? 0f : (s.At - s.Way[n - 1].P).magnitude / Mathf.Max(0.004f, now - s.Way[n - 1].T);
                if (m != null && n > 0 && (m.Id == FumaMove.Ripsaw && v.T > 0.185f && v.T < 0.4f || m.Id == FumaMove.Wheel && v.T > 0.28f && v.T < 0.4f))
                    v.Cut.Add(new FumaGroove { A = new V2(s.Way[n - 1].P.x, s.Way[n - 1].P.y), B = new V2(s.At.x, s.At.y), T = now, Z = s.At.z });
                s.Way.Add(new FumaSpot { P = s.At, N = s.N, R = 24f * FumaPx * v.Size, T = now,
                    Hot = Mathf.Clamp01((speed - 180f) / 420f) * Mathf.Lerp(1f, 0.8f * Mathf.Clamp01((v.Turn - 2f) / 1.5f), held) });
            }
            v.Cut.RemoveAll(g => now - g.T > FumaScar || now < g.T);
            for (int i = v.Minis; i < p.FumaMinis && i < Game.FumaStealCap; i++)
                v.MiniBorn[i] = v.Clock;
            v.Minis = p.FumaMinis;
            return v;
        }

        bool FumaHas(Player p) => p.Weapon != null && p.Weapon.Id == WeaponId.FumaShuriken && !p.Downed;

        /// WpFlush: the star in its hand. True: it's drawn in the world (DrawFumaWorld), so here it is only looked at.
        bool FumaInHand(Player p, WpItem w, Vector3 at)
        {
            FumaView v;
            if (w.G == null || w.G.Name != "Fuma" || PwLone || !fumaViews.TryGetValue(p.Id, out v))
                return false;
            v.Hand = M3W(at) - EfV(p.Disp, 0f);
            v.HandAt = KtClock;
            return Mathf.Abs(Time.frameCount - v.Drawn) <= 2;
        }

        // --- Once a frame -------------------------------------------------------------------------------------------------

        void DrawFumaWorld(float t)
        {
            foreach (var p in game.Players.Values)
            {
                if (!FumaHas(p))
                {
                    fumaViews.Remove(p.Id);  // (switching back starts a fresh view, not the old clock and stars)
                    continue;
                }
                var v = FumaTick(p);
                v.Drawn = v.Frame;
                float hit = FumaHitNow(p);
                PvReliefWeapon(p);  // (the 3D view: solid stars, Views/Models/Relief.cs)
                for (int i = 0; i < v.Star.Length; i++)
                {
                    var s = v.Star[i];
                    bool apart = v.Star[i ^ 1].Seen;
                    if (s.Seen && !(In3D && FumaSolid(s.At, s.N, i % 2 == 1 ? -v.Spin : v.Spin, FumaPx * v.Size, FumaColor(v), hit, apart ? i % 2 + 1 : 0)))
                        DrawFumaBlades(new V2(s.At.x, s.At.y), s.Out ? FumaPx * v.Size : 0.5f, v.Spin, hit, 1f);
                }
                for (int i = 0; i < p.FumaMinis && i < Game.FumaStealCap; i++)  // stolen shots, circling as small hot stars
                {
                    float k = Mathf.Clamp01((v.Clock - v.MiniBorn[i]) / 0.17f), e = 1f - (1f - k) * (1f - k) * (1f - k);
                    V2 from = V2.FromAngle(p.Aim) * (p.Def.BodyR + Game.ParryReachOf(p));
                    V2 at = from + (Game.FumaMiniPose(p, v.Clock, i) - from) * e;
                    DrawFumaBlades(p.Disp + at, 0.45f, t * -35f + i, 1f, 1f);
                }
                PvFloor();
            }
        }

        /// How freshly its newest move has struck somebody: 1 to 0.
        float FumaHitNow(Player p)
        {
            float hit = 0f;
            foreach (var fx in FxOf(FxKind.FumaHit))
                if (fx.Kind == FxKind.FumaHit && (int)fx.Pos2.X == p.Id)
                    hit = Mathf.Max(hit, 1f - fx.T / 0.12f);
            return hit;
        }

        /// The glow pass: a halo round each stolen star.
        void DrawFumaGlow()
        {
            foreach (var p in game.Players.Values)
            {
                FumaView v;
                if (p.FumaMinis > 0 && FumaHas(p) && fumaViews.TryGetValue(p.Id, out v))
                    for (int i = 0; i < p.FumaMinis && i < Game.FumaStealCap; i++)
                        GlowDisc(p.Disp + Game.FumaMiniPose(p, v.Clock, i), 18f, Game.FumaHot, 0.4f);
            }
        }

        // --- The floor ----------------------------------------------------------------------------------------------------

        static readonly Rgba FumaScarred = new Rgba(0.03f, 0.03f, 0.05f);

        /// The floor cut open where a star ran along it: white hot, then dark.
        void DrawFumaFloor()
        {
            if (!fxOn)
                return;
            foreach (var v in fumaViews.Values)
                foreach (var g in v.Cut)
                {
                    float a = KtClock - g.T, cool = Mathf.Clamp01(1f - (a - 0.5f) / 0.6f), hot = Mathf.Clamp01(1f - a / 0.5f);
                    if (a < 0f)
                        continue;
                    Line(g.A, g.B, 7f, FumaScarred.WithAlpha(0.85f * cool));
                    if (hot <= 0f)
                        continue;
                    Line(g.A, g.B, 11f, Game.FumaHot.WithAlpha(0.2f * hot));
                    Line(g.A, g.B, 2.6f, Game.FumaHot.Mix(Rgba.White, 0.5f * hot).WithAlpha(hot));
                }
        }

        /// FxKind.FumaBlow: the cracks where it came down.
        void DrawFumaBlowFx(Effect fx)
        {
            int kind = Mathf.RoundToInt(fx.Pos2.Y), seed = FumaSeed(fx.Pos);
            float a = fx.T;
            if (!fxOn || kind != Game.FumaSlam && kind != Game.FumaFall || a > 1.2f)
                return;
            float cool = Mathf.Clamp01(1f - (a - 0.6f) / 0.6f), grow = Mathf.Clamp01(a / 0.08f), hot = Mathf.Clamp01(1f - a / 0.6f);
            for (int i = 0; i < 9; i++)
            {
                float g = i * MathX.Tau / 9f + 0.3f * EfNoise(seed + i), len = fx.Radius * 0.7f * (0.75f + 0.3f * EfNoise(seed + i * 5)) * grow;
                V2 was = fx.Pos;
                for (int k = 1; k <= 3; k++)
                {
                    V2 n = fx.Pos + V2.FromAngle(g + 0.2f * EfNoise(seed + i * 9 + k)) * (len * k / 3f);
                    float wide = 1f - 0.7f * k / 3f;
                    Line(was, n, 4f * wide, FumaScarred.WithAlpha(0.85f * cool));
                    if (hot > 0f)
                        Line(was, n, 1.7f * wide, fx.Color.WithAlpha(hot));
                    was = n;
                }
            }
        }

        static int FumaSeed(V2 at) => (int)Mathf.Abs(at.X * 7f + at.Y * 13f) % 9973;

        // --- The star ---------------------------------------------------------------------------------------------------

        /// The Fuma: four hooked blades round a hub, scale 1 is 24 px to a tip. hot: 0 to 1, how much it glows gold.
        void DrawFumaBlades(V2 c, float scale, float rot, float hot, float alpha)
        {
            float R = 24f * scale;
            wpHot = new Rgba(0f, 0f, 0f, 0f);
            wpTint = Rgba.White.Mix(Game.FumaHot, 0.35f * hot);
            if (WpLoose("Fuma", c, 0f, 27f, alpha, scale, 0f, 0f, null, rot))
            {
                Arc(c, R * 0.82f, 2.5f, (hot > 0f ? Game.FumaHot : Game.FumaInk).WithAlpha(0.3f * alpha), 20);  // the blur ring
                return;  // (the 3D view: Views/Models/WeaponBlender.cs)
            }
            Rgba fill = FumaBlade.Mix(Game.FumaHot, 0.35f * hot).WithAlpha(alpha), edge = FumaEdge.WithAlpha(alpha);
            Arc(c, R * 0.82f, 2.5f, (hot > 0f ? Game.FumaHot : Game.FumaInk).WithAlpha(0.3f * alpha), 20);  // the blur ring
            for (int k = 0; k < 4; k++)
            {
                float a = rot + k * MathX.Pi / 2f;
                V2 b1 = c + V2.FromAngle(a - 0.55f) * (R * 0.25f), c1 = c + V2.FromAngle(a - 0.5f) * (R * 0.62f), tip = c + V2.FromAngle(a) * R;
                V2 c2 = c + V2.FromAngle(a + 0.2f) * (R * 0.5f), b2 = c + V2.FromAngle(a + 0.6f) * (R * 0.29f);
                SetColor(fill);
                V2 prev = b1;
                for (int s = 1; s <= 4; s++)  // the hooked leading edge
                {
                    V2 q = Bez(b1, c1, tip, s / 4f);
                    Tri(c, prev, q);
                    prev = q;
                }
                for (int s = 1; s <= 3; s++)  // the trailing edge back to the hub
                {
                    V2 q = Bez(tip, c2, b2, s / 3f);
                    Tri(c, prev, q);
                    prev = q;
                }
                prev = b1;
                for (int s = 1; s <= 4; s++)
                {
                    V2 q = Bez(b1, c1, tip, s / 4f);
                    Line(prev, q, 1.2f, edge);
                    prev = q;
                }
            }
            Circle(c, R * 0.22f, FumaHub.WithAlpha(alpha), 10);
            Arc(c, R * 0.22f, 1.4f, edge.WithAlpha(0.8f * alpha), 10);
        }
    }
}
