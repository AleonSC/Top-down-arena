using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Sacrificial Ritual in the 3D view, the Crimson Reaper (Core/Abilities/Hemomancer/SacrificialRitual.cs; Docs/SacrificialRitualRework.md).
    ///   - The rite: a star is cut into the floor in blood, ten candles rise round it, blood winds up round you and thorns burst up and run you through.
    ///   - The body stays hung on them (`CrpLeft`, the player's own model). Each kill's blood runs to it and lights a candle, a tenth of your health each; the
    ///     outer ring burns down with the time left.
    ///   - The spirit (`CrpFigure`) is Blender's `RiteReaper`: each swing (FxKind.SacScythe) goes the other way from the last, and its halo's ten blades light as
    ///     the candles do.
    ///   - The return: it streaks back into the body, the thorns shatter and you land.
    /// Each player's rite (`CrpOf`) keeps its own clock from what the snapshot says (SacT, SacAge, SacBody, SacKills) and the effects sent: the scythe, and the
    /// Drain from each kill. Drawn by `CrpFloor` (under everyone), `CrpThings` (what stands) and `CrpDraw` (the blood, from KtTrails); the body's poses are
    /// HemoClips.cs's Rite, RiteBack and its hold. From above, or without the model: SacrificialRitualLook.cs.
    public partial class ArenaApp
    {
        const float CrpUnit = 1.55f, CrpStar = 46f, CrpCandles = 58f, CrpClock = 80f;  // px a unit of the reaper; the star's ring; where the candles stand; the time's ring
        const float CrpDive = 0.2f, CrpFly = 0.5f, CrpOver = 1.25f;                     // s: the spirit going home; a kill's blood; the return, from the dive on
        const float CrpPierce = 0.78f;                                                  // s into the rite: the thorns
        static readonly Rgba CrpHot = new Rgba(1f, 0.45f, 0.3f), CrpGold = new Rgba(1f, 0.78f, 0.42f), CrpDark = new Rgba(0.07f, 0f, 0.014f);

        struct CrpSwing { public float At, Ang; public V2 Pos; public int Side; }
        struct CrpKill { public float At; public V2 Pos; public int Candle, Seed; }

        sealed class CrpRite
        {
            public float Now, Last, Cast, Dead = Never, Back = Never, Age;  // on its own clock: this frame, the one before, the cast, the death, the return
            public float Aim, Face, Left = 1f, FedAt = -9f;
            public V2 Body, Pos, Home, Vel;                                  // the body; the spirit, where it turned for home, how fast it goes (px/s)
            public int Swung, Sent, Lit;                                     // swings, kills' worth sent home, candles lit
            public readonly float[] Fed = new float[10];                     // when each candle took its kill
            public readonly List<CrpSwing> Swings = new List<CrpSwing>();
            public readonly List<CrpKill> Kills = new List<CrpKill>();
            public const float Never = 1e9f;

            public float Rite => Now - Cast;
            public float Out => Now - Dead;
            public float Return => Now - Back;
            public float Since(int candle) => Now - Fed[candle];
            /// How much of his health is stored, as it shows.
            public float Full { get { float k = 0f; for (int i = 0; i < 10; i++) k += VbS(Since(i), 0f, 0.25f); return k / 10f; } }
            public float Pulse => Mathf.Exp(-5f * Mathf.Max(0f, Now - FedAt));
        }
        readonly Dictionary<int, CrpRite> crpRites = new Dictionary<int, CrpRite>();

        /// Drawn this way: the 3D view, with its model (asked too before the arena is drawn: the body poses for the whole frame then).
        bool CrpMade => (pvView || pvProject) && !pvEye && AbMade("RiteReaper");

        /// What the rite sends that it draws itself: its rings, and the blood of its kills.
        bool CrpFx(Effect fx) => CrpMade && fxOn && SameRgb(fx.Color, Game.SacRed);

        /// Its weapon's put away from the cast to the return.
        bool CrpPutAway(Player p) => CrpMade && Game.SacOn(p);

        /// A player's rite, run on to this frame; null: none.
        CrpRite CrpOf(Player p)
        {
            int key = unchecked(p.Id + pwSalt);
            float now = fxOn || PwLone ? KtClock : game.AnimT;
            bool on = Game.SacOn(p), spirit = Game.SacSpirit(p), seen = crpRites.TryGetValue(key, out var r);
            if (seen && r.Now == now)
                return r;
            if (!seen || now - r.Now > 0.5f || now < r.Now || on && (p.SacAge < r.Age - 0.1f || r.Back < CrpRite.Never))  // (new, or cast again)
            {
                if (!on)
                {
                    crpRites.Remove(key);
                    return null;
                }
                r = crpRites[key] = new CrpRite { Now = now, Cast = now - p.SacAge, Body = spirit ? p.SacBody : p.Disp, Pos = p.Disp, Aim = p.Aim, Face = p.Aim, Sent = p.SacKills };
                for (int i = 0; i < 10; i++)
                    r.Fed[i] = CrpRite.Never;
                CrpLight(p, r, now - 9f);
            }
            float dt = now - r.Now;
            r.Last = r.Now;
            r.Now = now;
            bool mine = p.Id == game.MyId && pwSalt == 0 && !FxCalm && fxOn;
            if (on)
            {
                r.Age = p.SacAge;
                if (!spirit)
                {
                    r.Body = r.Pos = p.Disp;
                    r.Face = r.Aim = p.Aim;
                    if (mine && r.Last - r.Cast < CrpPierce && r.Rite >= CrpPierce)
                        Rattle(5f);
                }
                else
                    CrpOut(p, r, now, dt, mine);
            }
            else if (r.Back == CrpRite.Never)
            {
                if (r.Dead == CrpRite.Never || p.Downed)  // (ended in the rite: nothing happened)
                {
                    crpRites.Remove(key);
                    return null;
                }
                r.Back = now;
                r.Home = r.Pos;
                var body = HmBodyOf(p);
                body.K.Now[KtYaw] -= CrpTurn(r);  // (the move starts from the pose without it: CrpHang puts it on again)
                foreach (var path in body.Trails)
                    path.Clear();  // (his hands didn't come from where the spirit was)
                HmPlay(p, HmMove.RiteBack, 0f, 1f, false);
            }
            else if (r.Return > CrpOver)
            {
                crpRites.Remove(key);
                return null;
            }
            if (mine && r.Last - r.Back < CrpDive && r.Return >= CrpDive)
                Rattle(12f, 0.25f);
            return r;
        }

        /// Out as the spirit: where it is, its swings and its kills.
        void CrpOut(Player p, CrpRite r, float now, float dt, bool mine)
        {
            if (r.Dead == CrpRite.Never)
            {
                r.Dead = now - (p.SacAge - Game.SacRite);
                if (mine && r.Out < 0.3f)
                    Rattle(8f);
            }
            r.Body = p.SacBody;
            r.Left = Mathf.Clamp01(p.SacT / Mathf.Max(0.01f, p.SacT + p.SacAge - Game.SacRite));
            if (dt > 0f)
            {
                V2 v = (p.Disp - r.Pos) / dt;
                r.Vel = v.Length > 1500f ? V2.Zero : V2.Lerp(r.Vel, v.Length > 600f ? v.Normalized() * 600f : v, 1f - Mathf.Exp(-9f * dt));
            }
            r.Pos = p.Disp;
            foreach (var fx in FxOf(FxKind.SacScythe))
                if ((int)fx.Pos2.Y == p.Id && (r.Swings.Count == 0 || now - fx.T > r.Swings[r.Swings.Count - 1].At + 0.1f))
                    r.Swings.Add(new CrpSwing { At = now - fx.T, Ang = fx.Pos2.X, Pos = fx.Pos, Side = (r.Swung++ & 1) == 0 ? 1 : -1 });
            bool swings = r.Swings.Count > 0 && now - r.Swings[r.Swings.Count - 1].At < 0.3f;
            r.Aim += MathX.WrapPi(p.Aim - r.Aim) * (1f - Mathf.Exp((swings ? -26f : -11f) * dt));
            float worth = CrpWorth(p);
            foreach (var fx in FxOf(FxKind.Drain))
            {
                if (!SameRgb(fx.Color, Game.SacRed) || fx.Pos2.DistanceTo(p.SacBody) > 2f)
                    continue;
                bool had = false;
                foreach (var k in r.Kills)
                    had |= k.Pos.DistanceTo(fx.Pos) < 0.5f && Mathf.Abs(k.At - (now - fx.T)) < 0.15f;
                if (!had)
                    r.Kills.Add(new CrpKill { At = now - fx.T, Pos = fx.Pos, Candle = (int)(r.Sent * worth), Seed = r.Sent++ });
            }
            r.Sent = Mathf.Max(r.Sent, p.SacKills);
            r.Swings.RemoveAll(s => now - s.At > 1f);
            r.Kills.RemoveAll(k => now - k.At > 1.2f);
            CrpLight(p, r, now + CrpFly);
        }

        /// Candles a kill is worth: a tenth of your health each, as the host counts it (the mastered rite is the longer one).
        static float CrpWorth(Player p) => 10f * (p.SacT + p.SacAge > Game.SacRite + (Game.SacTime + Game.SacTimeMastered) * 0.5f ? Game.SacPerKillMastered : Game.SacPerKill);

        /// The candles for the kills counted so far, the new ones taking light from `at` on.
        static void CrpLight(Player p, CrpRite r, float at)
        {
            float stored = Mathf.Min(10f, p.SacKills * CrpWorth(p));
            for (int n = 0; r.Lit < 10 && stored >= r.Lit + 0.5f; n++)
            {
                r.FedAt = at + 0.05f * n;
                r.Fed[r.Lit++] = r.FedAt;
            }
        }

        static Vector3 Crp3(V2 p, float z) => new Vector3(p.X, p.Y, z);
        static V2 CrpSpot(CrpRite r, int i, float far) => r.Body + V2.FromAngle(-MathX.Pi / 2f + i * MathX.Tau / 10f) * far;

        /// How far round the aim a swing is, `s` s into it, to `side` first: 160° in a sixth of a second, then a little more.
        static float CrpRound(float s, int side)
        {
            float u = Mathf.Clamp01(s / 0.17f);
            u = 1f - (1f - u) * (1f - u) * (1f - 0.35f * u);
            return side * (Mathf.Lerp(1.45f, -1.35f, u) - 0.28f * VbS(s, 0.14f, 0.34f));
        }

        // --- The body ------------------------------------------------------------------------------------------------------------

        /// Towards you, across the floor: the side his body is turned to and the thorns keep clear of.
        float CrpFront => new V2(-pvFwd.x, -pvFwd.y).Angle;

        /// How far round his body is turned as he's lifted, to hang facing you (degrees, as the poses turn it).
        float CrpTurn(CrpRite r) => -Mathf.Rad2Deg * MathX.WrapPi(CrpFront - r.Face) * VbS(r.Rite, 0.42f, 0.74f) * (1f - VbS(r.Return, 0.24f, 0.5f));

        /// HmTick: his body, lifted, turns to you; hung on the thorns it sways a little, and starts at each kill's blood.
        void CrpHang(Player p, float[] v)
        {
            if (!crpRites.TryGetValue(unchecked(p.Id + pwSalt), out var r))
                return;
            v[KtYaw] += CrpTurn(r);
            if (!Game.SacSpirit(p))
                return;
            float s = Mathf.Sin(r.Now * 1.7f), j = r.FedAt > r.Now ? 0f : Mathf.Exp(-7f * (r.Now - r.FedAt));
            v[KtSide] += 2.2f * s; v[KtUp] += 0.8f * Mathf.Sin(r.Now * 2.3f) + 2.5f * j; v[KtLean] -= 11f * j;
            v[KtHand] += 1.2f * s; v[KtLeft] += 1.2f * s;
        }

        /// The body where it was left: the player's own model, the blood gone out of it and coming back with each kill.
        void CrpLeft(Player p, CrpRite r)
        {
            int mode = pvMode;
            V2 was = p.Disp;
            float aim = p.Aim, full = r.Full;
            PvStand(r.Body, p.Def.BodyR);
            p.Disp = r.Body; p.Aim = r.Face; drawingStatue = true;
            mTintCol = new Rgba(0.42f, 0.34f, 0.35f).Mix(new Rgba(0.5f, 0.03f, 0.06f), full);
            mTintA = 0.5f * VbS(r.Out, 0f, 0.35f) * (1f - 0.55f * full);
            DrawPlayerModel(p, p.Def.BodyR, r.Now, p.Def.Color);
            mTintA = 0f;
            drawingStatue = false; p.Disp = was; p.Aim = aim;
            pvMode = mode;
        }

        // --- The reaper ----------------------------------------------------------------------------------------------------------

        /// In place of the player's model, while you're the spirit.
        void CrpSpirit(Player p, float alpha)
        {
            var r = CrpOf(p);
            if (r != null)
                CrpFigure(p, r, p.Disp, r.Aim, Mathf.Lerp(0.35f, 1f, VbSpring(r.Out / 0.34f)), 0f, alpha);
        }

        void CrpFigure(Player p, CrpRite r, V2 at, float aim, float size, float high, float alpha)
        {
            int mode = pvMode;
            PvFloor();
            float white = (FxCalm ? 0.3f : 0.7f) * Mathf.Clamp01(1f - r.Out / 0.16f);
            if (MsThingBegin(FormThings + p.Id * 16 + 9, at, aim, CrpUnit * size, VbHot, 84f, (int)(r.Now * 60f) & 0xfffff, alpha, white, 2f + high))
            {
                if (BmAb("RiteReaper"))
                    CrpPose(r, aim);
                MsThingEnd();
            }
            FormDone(at, mode);
        }

        void CrpPose(CrpRite r, float aim)
        {
            float t = r.Now, dive = r.Return >= 0f ? 1f : 0f, rise = 1f - VbS(r.Out, 0.05f, 0.5f), bob = Mathf.Sin(t * 2.6f);
            var w0 = r.Swings.Count > 0 ? r.Swings[r.Swings.Count - 1] : new CrpSwing { At = -9f, Side = 1 };
            float s = t - w0.At, w = (1f - VbS(s, 0.32f, 0.62f)) * (1f - dive), phi = CrpRound(s, w0.Side);  // (w: how much of it is the swing)
            V2 f = V2.FromAngle(aim);
            Vector3 vel = dive > 0f ? V3(2.2f, 0f, 0f) : V3(r.Vel.Dot(f), r.Vel.Dot(new V2(-f.Y, f.X)), 0f) / 260f;
            bmRoot = BmBone.Root.Turn(Vector3.zero, 0.10f * vel.x, 0f, -0.10f * vel.y, V3(0f, 0f, 4f + 1.6f * bob));
            var hips = bmRoot.Turn(V3(0f, 0f, 21f), 0.16f * vel.x + 0.10f * w + 0.5f * dive, 0.35f * phi * w, 0f);
            var chest = hips.Turn(V3(0f, 0f, 24f), 0.16f * vel.x + 0.16f * w - 0.35f * rise + 0.35f * dive, 0.55f * phi * w, 0f);
            var head = chest.Turn(V3(0.6f, 0f, 41f), -0.15f * vel.x - 0.10f * w - 0.25f * rise - 0.5f * dive, -0.55f * phi * w + 0.10f * Mathf.Sin(t * 1.3f), 0.05f * Mathf.Sin(t * 0.9f));

            // the scythe: over its shoulder; or out level along the swing, its edge leading, and turned over for the way back
            Vector3 rod0 = V3(-0.42f + 0.06f * bob, 0.34f, 1f).normalized, edge0 = V3(0.75f, 0.35f, 0.35f).normalized, grip0 = V3(12f, 12.5f, 27f + bob), free0 = V3(13f, -12f, 25f - bob);
            Vector3 d = V3(Mathf.Cos(phi), Mathf.Sin(phi), 0.03f), grip1 = V3(2f, 0f, 27f) + d * 15.5f;
            float over = VbS(s, 0.2f, 0.33f) * MathX.Pi, up = rise * (1f - w);
            Vector3 edge1 = V3(Mathf.Sin(phi), -Mathf.Cos(phi), 0f) * (w0.Side * Mathf.Cos(over)) + Vector3.forward * Mathf.Sin(over);
            Vector3 rod = Vector3.Lerp(Vector3.Lerp(rod0, d, w).normalized, V3(0.1f, 0.25f, 1f), up).normalized, edge = Vector3.Lerp(Vector3.Lerp(edge0, edge1, w), V3(0.5f, -1f, 0f), up);
            Vector3 grip = Vector3.Lerp(Vector3.Lerp(grip0, grip1, w), V3(5f, 19f, 46f), up), free = Vector3.Lerp(Vector3.Lerp(free0, grip1 - d * 11f, w), V3(6f, -20f, 44f), up);
            if (dive > 0f)
            {
                rod = V3(-1f, 0.2f, 0.25f).normalized; edge = V3(0f, 1f, 0.3f);
                grip = V3(10f, 13f, 24f); free = V3(24f, -6f, 30f);
            }

            BmCloth("shroud", hips, V3(0f, 0f, 29f), V3(-15f * vel.x - 5f * w, -15f * vel.y + 9f * w0.Side * w * VbS(0.3f - s, 0f, 0.3f), 2f * Mathf.Abs(vel.x)), 1.5f + 1.1f * w, t, 1f + 0.16f * w + 0.3f * rise, 0.85f);
            BmHang("chest", chest);
            BmCloth("mantle", chest, V3(0f, 0f, 35f), V3(-5f * vel.x, -5f * vel.y, 1.5f), 0.8f + 0.6f * w, t, 1f + 0.1f * w, 0.35f, 0f, 1f);
            for (int k = -1; k <= 1; k += 2)
            {
                Vector3 to = BmSleeve("sleeve", chest.At(V3(0f, k * 12f, 35.5f)), bmRoot.At(k > 0 ? grip : free), bmRoot.Way(V3(-0.6f, k * 0.8f, -0.9f)), out Vector3 end), z = bmRoot.Way(rod);
                BmFist("grip", to, end, z, k, 0.4f);
                if (k < 0)
                    continue;
                Vector3 o = bmRoot.Way(edge);
                o = (o - z * Vector3.Dot(o, z)).normalized;
                bmHot = CrpHot.WithAlpha(0.35f * w * Mathf.Clamp01(1f - s / 0.25f));
                BmHang("scythe", new BmBone { O = to + end * 3.2f, X = Vector3.Cross(z, o), Y = -o, Z = z }, 0.3f);
                bmHot = default(Rgba);
            }
            BmHang("hood", head, 0.3f);
            BmHang("skull", head, 0.5f);
            BmHang("jaw", head.Turn(V3(1.5f, 0f, 40.8f), 0.14f + 0.05f * bob + 0.34f * w + 0.5f * rise), 0.4f);
            for (int i = 0; i < 10; i++)  // its halo: a blade for each candle
            {
                float fed = r.Since(i), lit = VbS(fed, 0f, 0.15f), g = (i - 4.5f) * 0.3f, big = (0.72f + 0.38f * VbSpring(fed / 0.3f)) * VbSpring((r.Out - 0.12f - 0.03f * i) / 0.3f);
                if (big < 0.05f)
                    continue;
                var way = V3(-0.28f, Mathf.Sin(g), Mathf.Cos(g)).normalized;
                bmTint = Rgba.White.Mix(new Rgba(0.34f, 0.26f, 0.28f), 1f - lit);
                bmHot = CrpGold.WithAlpha(lit * (0.55f + 0.45f * Mathf.Exp(-4f * Mathf.Max(0f, fed))));
                BmHang("ray", BmBone.Along(head.At(V3(-6.5f, 0f, 44f) + way * (11.5f + 0.5f * Mathf.Sin(t * 3f + i))), head.Way(way), head.Way(V3(0f, Mathf.Cos(g), -Mathf.Sin(g)))), 0.2f, big);
            }
            bmTint = Rgba.White; bmHot = default(Rgba);
        }

        // --- What stands ---------------------------------------------------------------------------------------------------------

        /// Over the arena (WorldRenderer.cs): the bodies left behind, the candles, the thorns, and the spirits on their way home.
        void CrpThings()
        {
            if (!CrpMade)
                return;
            foreach (var p in game.Players.Values)
            {
                var r = CrpOf(p);
                if (r == null)
                    continue;
                if (r.Out >= 0f && r.Return < 0f)
                    CrpLeft(p, r);
                CrpStands(p, r);
                float u = r.Return / CrpDive;
                if (u < 0f || u >= 1f)
                    continue;
                u *= u;
                V2 way = r.Body - r.Home;
                CrpFigure(p, r, V2.Lerp(r.Home, r.Body, u), way.Length > 8f ? way.Angle : r.Aim, 1f - 0.55f * u, 18f * u, 1f);
            }
        }

        void CrpStands(Player p, CrpRite r)
        {
            int mode = pvMode;
            PvFloor();
            if (MsThingBegin(FormThings + p.Id * 16 + 10, r.Body, 0f, 1f, VbHot, 84f, (int)(r.Now * 60f) & 0xfffff, 1f, 0f, 0f))
            {
                if (BmAb("RiteReaper"))
                {
                    float gone = VbS(r.Return, 0.5f, 1f);
                    for (int i = 0; i < 10; i++)
                    {
                        float up = VbSpring((r.Rite - 0.14f - 0.035f * i) / 0.22f) * (1f - gone), fed = VbSpring(r.Since(i) / 0.3f);
                        if (up < 0.04f)
                            continue;
                        V2 o = CrpSpot(r, i, CrpCandles) - r.Body;
                        var b = BmBone.Root.Turn(Vector3.zero, 0f, i * 2.3f);
                        bmHot = CrpHot.WithAlpha(0.35f * VbS(r.Since(i), 0f, 0.2f));
                        AbPut("candle", V3(o.X, o.Y, 0f), b.X * 1.25f, b.Y * 1.25f, b.Z * (up * (1f + 0.75f * fed)));
                    }
                    bmHot = default(Rgba);
                    for (int i = 0; i < 14 && r.Return < CrpDive && fxOn; i++)  // one through him, five under his back, eight leaning out round them
                    {
                        float up = VbSpring((r.Rite - CrpPierce + 0.04f - 0.012f * i) / 0.13f);
                        if (up < 0.04f)
                            continue;
                        bool holds = i > 0 && i < 6;
                        float g = CrpFront + (i == 0 ? MathX.Pi : holds ? MathX.Pi + (i - 3) * 0.62f : (i - 6) * MathX.Tau / 8f + 0.1f);
                        float far = i == 0 ? 15f : holds ? 21f : 25f, tall = i == 0 ? 4.6f : holds ? 2.9f - 0.3f * Mathf.Abs(i - 3) : 0.85f + 0.25f * Mathf.Sin(i * 5f);
                        Vector3 x = V3(Mathf.Cos(g), Mathf.Sin(g), 0f), lean = i == 0 ? x * -1.5f : holds ? x * -0.9f : x * 1.5f;
                        AbPut("thorn", x * far, lean, V3(-lean.y, lean.x, 0f), Vector3.forward * (tall * up));
                    }
                }
                MsThingEnd();
            }
            FormDone(r.Body, mode);
        }

        // --- On the floor --------------------------------------------------------------------------------------------------------

        /// Under everyone (WorldRenderer.cs).
        void CrpFloor()
        {
            if (!CrpMade)
                return;
            foreach (var p in game.Players.Values)
            {
                var r = CrpOf(p);
                float a = r == null ? 0f : 1f - VbS(r.Return, 0.45f, 1.1f);
                if (a <= 0f)
                    continue;
                VbPlain();
                vbT = r.Rite;
                if (r.Out >= 0f && r.Return < 0f && fxOn)
                    CrpThread(r, r.Pos);
                CrpSigil(r, a);
            }
            VbPlain();
        }

        /// A line cut into the floor: dark, wet, and hot down its middle while it's fresh.
        void CrpCut(V2 p, V2 q, float w, float hot, float a)
        {
            Line(p, q, w * 2.1f, CrpDark.WithAlpha(0.85f * a));
            Line(p, q, w, VbMid.Mix(VbDeep, 0.25f).Mix(CrpHot, hot).WithAlpha(a));
            if (hot > 0.25f)
                Line(p, q, w * 0.35f, VbPale.WithAlpha(hot * a));
        }

        /// A ring of it, `k` of the way round, hottest where it's being cut.
        void CrpCutRing(V2 o, float far, float w, float k, float hot, float a)
        {
            const int n = 56;
            for (int i = 0; i < n * k; i++)
            {
                float g = -MathX.Pi / 2f + MathX.Tau * i / n, h = -MathX.Pi / 2f + MathX.Tau * Mathf.Min(i + 1, n * k) / n;
                CrpCut(o + V2.FromAngle(g) * far, o + V2.FromAngle(h) * far, w, Mathf.Clamp01(hot + (k < 1f ? 0.9f * Mathf.Clamp01(1f - (n * k - i) / 9f) : 0f)), a);
            }
        }

        /// The star in its two rings, cut from point to point; the letters round it; a line out to each candle that's lit; the time left.
        void CrpSigil(CrpRite r, float a)
        {
            V2 o = r.Body;
            float t = r.Rite, hot = Mathf.Max(0.9f * (1f - VbS(t, 0.6f, 1.3f)), 0.14f + 0.10f * Mathf.Sin(r.Now * 3f) + 0.5f * (r.FedAt > r.Now ? 0f : r.Pulse) + 0.3f * r.Full);
            if (r.Return >= 0f)
                hot = Mathf.Lerp(1f, 0.2f, VbS(r.Return, 0.2f, 0.8f));
            if (fxOn)
            {
                GlowDisc(o, 105f, VbGlowC, (0.20f + 0.22f * hot) * a * Mathf.Clamp01(t / 0.2f));
                VbPool(Crp3(o, 0f), 30f, 0.72f, 99f);
            }
            CrpCutRing(o, CrpStar, 2.2f, Mathf.Clamp01(t / 0.3f), hot, a);
            CrpCutRing(o, CrpStar - 6f, 1.1f, Mathf.Clamp01((t - 0.08f) / 0.3f), hot, a);
            for (int j = 0; j < 5; j++)
            {
                float k = Mathf.Clamp01((t - 0.18f) / 0.06f - j);
                if (k <= 0f)
                    break;
                V2 p = o + V2.FromAngle(-MathX.Pi / 2f + (j * 2 % 5) * MathX.Tau / 5f) * CrpStar, q = o + V2.FromAngle(-MathX.Pi / 2f + ((j + 1) * 2 % 5) * MathX.Tau / 5f) * CrpStar;
                CrpCut(p, V2.Lerp(p, q, k), 2f, hot, a);
            }
            for (int i = 0; i < 20 && fxOn; i++)
            {
                float k = Mathf.Clamp01((t - 0.25f - 0.012f * i) / 0.1f), g = (i + 0.5f) * MathX.Tau / 20f;
                if (k <= 0f)
                    break;
                V2 y = V2.FromAngle(g), x = y.Orthogonal(), c = o + y * 70f;
                int z = i * 7 % 4;
                Rgba ink = VbMid.Mix(CrpHot, hot).WithAlpha(0.8f * a * k);
                Line(c - y * 3.4f, c + y * 3.4f, 1.3f, ink);
                if (z != 1) Line(c + y * 3.4f, c + x * 2.8f + y * 0.6f, 1.2f, ink);
                if (z != 2) Line(c - y * 0.4f, c - x * 2.8f - y * 2.8f, 1.2f, ink);
                if (z == 3) Line(c - x * 2.4f + y * 1.4f, c + x * 2.4f + y * 1.4f, 1.1f, ink);
            }
            for (int i = 0; i < 10; i++)
            {
                float fed = VbS(r.Since(i), 0f, 0.25f);
                if (fed <= 0f)
                    continue;
                V2 p = CrpSpot(r, i, CrpCandles);
                CrpCut(CrpSpot(r, i, CrpStar), p, 2f * fed, 0.7f * fed, a);
                if (fxOn)
                    GlowDisc(p, 21f, CrpGold, 0.32f * fed * a);
                else
                    Circle(p, 6f, CrpGold.WithAlpha(fed * a), 12);
            }
            CrpTime(r, Mathf.Clamp01((t - 0.35f) / 0.4f), a);
        }

        /// The time left: a ring of fire that burns back from its end, gold for the last of it.
        void CrpTime(CrpRite r, float drawn, float a)
        {
            float left = drawn * (r.Out >= 0f ? r.Left : 1f);
            if (r.Return >= 0f || left <= 0f)
                return;
            const int n = 64;
            CrpCutRing(r.Body, CrpClock, 1.1f, drawn, 0f, 0.8f * a);
            Rgba c = left < 0.3f && r.Out > 0f ? CrpGold : VbHot;
            for (int i = 0; i < n * left; i++)
            {
                V2 p = r.Body + V2.FromAngle(-MathX.Pi / 2f + MathX.Tau * i / n) * CrpClock, q = r.Body + V2.FromAngle(-MathX.Pi / 2f + MathX.Tau * Mathf.Min(i + 1, n * left) / n) * CrpClock;
                Line(p, q, 3.4f, c.WithAlpha(0.95f * a));
                Line(p, q, 1.3f, VbPale.WithAlpha(0.8f * a));
            }
            V2 e = r.Body + V2.FromAngle(-MathX.Pi / 2f + MathX.Tau * left) * CrpClock;
            if (fxOn)
                GlowDisc(e, 17f, CrpGold, 0.9f * a);
            Circle(e, 3.2f, VbPale.WithAlpha(a), 12);
        }

        /// The thread of blood from the body to its spirit.
        void CrpThread(CrpRite r, V2 to)
        {
            V2 d = to - r.Body, was = r.Body;
            float l = d.Length;
            if (l < 40f)
                return;
            V2 x = d.Orthogonal() / l;
            int n = Mathf.Clamp((int)(l / 14f), 12, 40);
            for (int i = 1; i <= n; i++)
            {
                float u = i / (float)n, run = Mathf.Repeat(u * l / 90f - r.Now * 1.8f, 1f);
                V2 p = r.Body + d * u + x * (Mathf.Sin(u * 11f - r.Now * 3f) * 7f * Mathf.Sin(MathX.Pi * u));
                Line(was, p, 2.6f, CrpDark.WithAlpha(0.5f));
                Line(was, p, 1.1f + 1.6f * run * run, VbMid.Mix(VbHot, run * run).WithAlpha(0.75f));
                was = p;
            }
        }

        // --- The blood -----------------------------------------------------------------------------------------------------------

        /// KtTrails: the world's pass (what covers), then the glow's (what shines).
        void CrpDraw(bool glow)
        {
            if (!fxOn || !CrpMade)
                return;
            foreach (var p in game.Players.Values)
            {
                var r = CrpOf(p);
                if (r == null)
                    continue;
                VbPlain();
                CrpCandleFire(r, glow);
                if (r.Rite < 2f)
                    CrpRiteBlood(r, glow);
                if (r.Out >= 0f && r.Return < 0f)
                    CrpDrips(r, glow);
                foreach (var w in r.Swings)
                    CrpSlash(r, w, glow);
                foreach (var k in r.Kills)
                    CrpDrink(r, k, glow);
                if (r.Return >= 0f)
                    CrpHome(r, glow);
            }
            VbPlain();
        }

        /// The candles' flames: lit in the rite, blown out as he dies, lit again a kill at a time.
        void CrpCandleFire(CrpRite r, bool glow)
        {
            EfAir();
            for (int i = 0; i < 10; i++)
            {
                float lit = VbS(r.Rite, 0.24f + 0.035f * i, 0.34f + 0.035f * i) * (1f - VbS(r.Out, 0.02f, 0.14f)), fed = r.Since(i) >= 0f ? VbSpring(r.Since(i) / 0.25f) : 0f;
                float k = Mathf.Max(lit * 0.75f, fed * 1.15f) * (1f - VbS(r.Return, 0.35f, 0.8f));
                if (r.Return >= CrpDive)
                    k *= 1f + 1.1f * Mathf.Exp(-5f * (r.Return - CrpDive));
                V2 c = CrpSpot(r, i, CrpCandles);
                if (k < 0.04f)
                {
                    if (!glow && r.Out > 0f && r.Out < 0.9f)
                        for (int j = 0; j < 3; j++)
                            EfPuff(c + new V2(3f * Mathf.Sin(r.Out * 7f + j), 0f), 18f + 30f * r.Out + 7f * j, 2.6f + 4f * r.Out, new Rgba(0.35f, 0.25f, 0.27f, 0.3f * (1f - r.Out / 0.9f)));
                    continue;
                }
                float z = 15f + 12f * Mathf.Min(1f, fed);
                if (glow)
                    EfPuff(c, z + 8f, 24f * k, (fed > 0f ? CrpGold : CrpHot).WithAlpha(0.3f));
                else
                    EfFlame(c, z, 5.5f * k, 20f * k, fed > 0f ? VbPale.Mix(CrpGold, 0.5f) : CrpGold, VbHot, r.Now * 1.3f, i * 1.7f);
            }
            EfEnd();
        }

        /// The rite: blood drawn in from all round, winding up round him; the thorns through him; the death.
        void CrpRiteBlood(CrpRite r, bool glow)
        {
            V2 o = r.Body;
            float t = r.Rite;
            if (t < 0.5f)
            {
                EfAir();
                VbDraw(Crp3(o, 8f), 120f, Mathf.Clamp01(t / 0.5f), glow);
                EfEnd();
            }
            if (t > 0.3f && r.Out < 0f && !glow)
            {
                float h = KnUp(Mathf.Clamp01((t - 0.3f) / 0.4f));
                EfAir();
                for (int j = 0; j < 4; j++)
                {
                    int q = j;
                    VbTube(u => Crp3(o + V2.FromAngle(u * 5.2f + q * MathX.Tau / 4f - t * 7f) * (27f - 13f * u), 3f + 84f * u * h), u => 3.4f * h * (1f - 0.9f * u), 22, 6, VbDeep, VbMid);
                }
                EfEnd();
            }
            vbT = t;
            VbFlash(Crp3(o, 58f), 46f, CrpPierce, glow);
            VbCrown(Crp3(o, 0f), 34f, 42f, CrpPierce - 0.02f, glow);
            VbPlain();
            if (!glow && t > CrpPierce && t < 1.6f)
                SvSpray(Crp3(o, 62f), 0f, 6.3f, 150f, t - CrpPierce, 22, 5, 2.6f);
            if (r.Out < 0f)
                return;
            vbT = r.Out;
            VbFlash(Crp3(o, 66f), 70f, 0f, glow);
            VbRipple(Crp3(o, 0f), 120f, 0f, glow);
            VbCrown(Crp3(o, 0f), 40f, 40f, 0f, glow);
            VbPlain();
            for (int i = 0; i < 8; i++)
                BglJet(Crp3(o + V2.FromAngle(i * 0.785f) * 30f, 0f), Crp3(V2.FromAngle(i * 0.785f) * 30f, 0f), 40f + 30f * VbRand(i), 6f, 0.01f * i, 0.4f, glow);
        }

        /// What runs off him onto the star.
        void CrpDrips(CrpRite r, bool glow)
        {
            if (glow)
                return;
            EfAir();
            for (int i = 0; i < 7; i++)
            {
                float u = Mathf.Repeat(r.Now * 1.1f + i * 0.37f, 1f), z = 50f * (1f - u * u);
                V2 p = r.Body + V2.FromAngle(i * 2.4f) * (5f + 8f * VbRand(i));
                VbTube(v => Crp3(p, z + 7f * v), v => 1.5f * (1f - v) + 0.2f, 3, 5, VbDeep, VbMid);
            }
            EfEnd();
        }

        /// A swing: a torn sheet of blood behind the scythe's edge, and drops flung off it.
        void CrpSlash(CrpRite r, CrpSwing w, bool glow)
        {
            float s = r.Now - w.At;
            if (s > 0.5f || r.Return >= 0f)
                return;
            vbT = s;
            bool last = w.At == r.Swings[r.Swings.Count - 1].At;
            V2 c = last ? V2.Lerp(w.Pos, r.Pos, 0.6f * Mathf.Clamp01(1f - (s - 0.17f) / 0.2f)) : w.Pos;
            Func<float, float, float, Vector3> at = (q, far, z) => Crp3(c + V2.FromAngle(w.Ang + CrpRound(q, w.Side)) * far, z);
            VbSheet(q => at(q, 38f, 43f), q => at(q, 72f, 46f), 0.01f, 0.18f, 0.24f, glow);
            VbSheet(q => at(q - 0.012f, 52f, 38f), q => at(q - 0.012f, 70f, 52f), 0.02f, 0.18f, 0.16f, glow);
            float head = Mathf.Min(s, 0.17f), tail = Mathf.Min(head, Mathf.Max(0f, s - 0.1f));
            EfAir();
            if (s < 0.3f && head - tail > 0.01f)  // (the edge itself, bright)
            {
                if (glow)
                    for (int i = 0; i < 6; i++)
                        VbPuff(at(Mathf.Lerp(tail, head, i / 5f), 68f, 46f), 15f, VbGlowC.WithAlpha(0.4f));
                else
                    VbTube(u => at(Mathf.Lerp(tail, head, u), 71f, 46f), u => 3.6f * Mathf.Sin(MathX.Pi * Mathf.Pow(Mathf.Clamp01(u), 1.7f)) + 0.2f, 18, 7, VbHot, VbPale);
            }
            for (int i = 0; i < 12 && !glow; i++)
            {
                float born = 0.03f + 0.012f * i, age = s - born;
                if (age < 0f || age > 0.34f)
                    continue;
                V2 d = V2.FromAngle(w.Ang + CrpRound(born, w.Side)), x = d.Orthogonal() * -w.Side;
                VbBall(Crp3(c + d * (62f + 70f * age * VbRand(i)) + x * (210f * age * (0.5f + 0.5f * VbRand(i + 9))), 46f + 40f * age * VbRand(i + 3) - 210f * age * age), 1.4f + 2f * VbRand(i + 30), VbMid);
            }
            EfEnd();
        }

        /// A kill: it bursts, and its blood runs to the body and into a candle (once all ten are lit, to him).
        void CrpDrink(CrpRite r, CrpKill k, bool glow)
        {
            float s = r.Now - k.At;
            if (s > 1.1f)
                return;
            vbT = s;
            int i = k.Seed;
            Vector3 a = Crp3(k.Pos, 24f), b = k.Candle < 10 ? Crp3(CrpSpot(r, k.Candle, CrpCandles), 17f) : Crp3(r.Body, 50f);
            V2 along = VbXY(b) - k.Pos, side = along.Length < 1f ? V2.Zero : along.Orthogonal().Normalized();
            VbFlash(a, 34f, 0f, glow);
            if (!glow)
                ImHit(a, 15f, s, i * 7 + 3);
            VbPlain();
            vbT = s;
            Vector3 m = (a + b) * 0.5f + new Vector3(0f, 0f, 46f + 22f * VbRand(i + 5)) + Crp3(side * (40f * (VbRand(i + 2) - 0.5f)), 0f);
            Func<float, Vector3> way = u => Vector3.Lerp(Vector3.Lerp(a, m, u), Vector3.Lerp(m, b, u), u) + Crp3(side * (4f * Mathf.Sin(u * 14f - s * 16f) * Mathf.Sin(MathX.Pi * u)), 0f);
            float h = VbS(s, 0.02f, CrpFly), l = VbS(s, CrpFly * 0.42f, CrpFly + 0.22f);
            if (h - l > 0.01f)
            {
                EfAir();
                if (glow)
                    for (int j = 0; j < 7; j++)
                        VbPuff(way(Mathf.Lerp(l, h, j / 6f)), j == 6 ? 22f : 10f, (j == 6 ? CrpGold : VbGlowC).WithAlpha(0.3f));
                else
                {
                    VbTube(u => way(Mathf.Lerp(l, h, u)), u => 0.5f + 4.6f * Mathf.Pow(u, 1.3f) * (1f - 0.3f * Mathf.Sin(u * 20f)), 22, 8, VbDeep, VbMid);
                    VbBall(way(h), 7f, VbHot);
                    VbBall(way(h) + new Vector3(0f, 0f, 2f), 3f, VbPale);
                    for (int j = 0; j < 9; j++)
                        VbBall(way(Mathf.Lerp(l, h, VbRand(j + i))) + new Vector3(VbRand(j) - 0.5f, VbRand(j + 20) - 0.5f, VbRand(j + 40) - 0.5f) * 20f, 1.2f + 1.8f * VbRand(j + 60), VbMid);
                }
                EfEnd();
            }
            if (s > CrpFly)
                VbFlash(b, 26f, CrpFly, glow);
        }

        /// The return: the spirit streaks into the body; the thorns shatter and the blood goes up round him in a crown, higher the more he stored.
        void CrpHome(CrpRite r, bool glow)
        {
            V2 o = r.Body;
            float home = r.Return, s = home - CrpDive, full = r.Full, big = 0.75f + 0.45f * full;
            if (s < 0.14f)
            {
                float u = Mathf.Clamp01(home / CrpDive), h = u * u, c = Mathf.Max(0f, h - 0.55f);
                if (s > 0f)
                    c = Mathf.Lerp(c, 1f, s / 0.14f);
                Vector3 p = Crp3(r.Home, 46f), q = Crp3(o, 52f), m = (p + q) * 0.5f + new Vector3(0f, 0f, 16f);
                Func<float, Vector3> way = z => Vector3.Lerp(Vector3.Lerp(p, m, z), Vector3.Lerp(m, q, z), z);
                EfAir();
                for (int j = 0; j < 6 && glow; j++)
                    VbPuff(way(Mathf.Lerp(c, h, j / 5f)), 26f, VbGlowC.WithAlpha(0.35f));
                for (int j = 0; j < 3 && !glow; j++)
                {
                    int k = j;
                    VbTube(z => way(Mathf.Lerp(c, h, z)) + new Vector3(0f, Mathf.Sin(z * 9f + k * 2.1f), Mathf.Cos(z * 9f + k * 2.1f)) * (11f * (1f - z)), z => (k == 0 ? 11f : 5f) * Mathf.Pow(Mathf.Clamp01(z), 0.8f) + 0.3f, 18, 8, VbDeep, VbMid.Mix(VbHot, 0.3f));
                }
                EfEnd();
            }
            if (s < 0f || s > 1f)
                return;
            vbT = s;
            VbFlash(Crp3(o, 50f), (FxCalm ? 50f : 92f) * big, 0f, glow);
            VbRipple(Crp3(o, 0f), 150f * big, 0.01f, glow);
            VbCrown(Crp3(o, 0f), 50f * big, 44f * big, 0f, glow);
            VbPlain();
            for (int i = 0; i < 10; i++)
            {
                V2 d = V2.FromAngle(i * MathX.Tau / 10f);
                BglJet(Crp3(o + d * 42f, 0f), Crp3(d * 46f, 0f), (46f + 44f * VbRand(i)) * big, 6f, 0.008f * i, 0.45f, glow);
            }
            if (glow)
                return;
            SvSpray(Crp3(o, 50f), 0f, 6.3f, 230f, s, 30, 9, 3.2f);
            EfAir();
            for (int i = 0; i < 16; i++)  // the thorns, in pieces
            {
                Vector3 go = Crp3(V2.FromAngle(i * 2.4f) * (150f + 130f * VbRand(i)), 90f + 130f * VbRand(i + 4)), p = Crp3(o, 30f) + go * s - new Vector3(0f, 0f, 420f * s * s);
                if (p.z < 1f)
                    continue;
                Vector3 ax = new Vector3(Mathf.Sin(s * 21f + i), Mathf.Cos(s * 17f + i), Mathf.Sin(s * 13f + i * 2f)).normalized * (8f + 7f * VbRand(i + 8));
                VbTube(u => p + ax * (u - 0.5f), u => 2.8f * (1f - u) + 0.1f, 4, 5, VbDeep, VbMid.Mix(VbPale, 0.15f));
            }
            EfEnd();
        }
    }
}
