using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Flamethrower's, the Water Gun's and the Gale Gun's streams, waves and balls (Core/FlameStream.cs), as in the owner's
    /// pick, the "Flamethrower Rework" mockup artifact. Drawing only.
    ///   - the stream: each screen runs its own chain (Game.StepFtChain) from the muzzle to your cursor (others': along their
    ///     aim, the host's length), so it bends as it sweeps. Fire: a wide orange haze, an orange body and a white-hot core,
    ///     flames swelling off it and smoke off the tip. Water: a cyan jet that thins and fades toward the tip, ending in a
    ///     constant splash (spray thrown back, ripples, a soft glow). Wind: a pale fan widening to the tip, a dashed white
    ///     centre line running outward and curls of wind spread across it.
    ///   - the tap's wave (the bullet kinds FlameShot, WaterJet, GaleShot): a puff of fire, a crescent of water, or three
    ///     wide crescents of wind, growing as they fly; trailing flames, droplets or curls.
    ///   - the ball: a white-hot fireball with flames trailing off its motion and embers; a wobbling water orb with a
    ///     highlight; a whirlwind of spinning arcs and a dashed ring where it pulls. A ring round it drains with its durability
    ///     (gold, red under a third). Its burst (FxKind.FtBurst): a ring rolling out and a spray of the element.
    ///   - the relight: a gold ring round you fills while the weapon relights after a ball.
    /// With Visual effects off: the bands, the ball and the waves only (no particles, glow or cone).
    public partial class ArenaApp
    {
        static readonly Rgba FtFireHaze = new Rgba(1f, 0.35f, 0.1f), FtFire = new Rgba(1f, 0.54f, 0.16f), FtFireCore = new Rgba(1f, 0.95f, 0.69f);
        static readonly Rgba FtWaterDeep = new Rgba(0.11f, 0.5f, 0.69f), FtWater = new Rgba(0.3f, 0.79f, 0.94f), FtWaterCore = new Rgba(0.9f, 0.98f, 1f), FtWaterSpray = new Rgba(0.56f, 0.89f, 1f);
        static readonly Rgba FtGale = new Rgba(0.81f, 0.91f, 0.88f), FtGaleLight = new Rgba(0.9f, 0.97f, 0.95f);
        static readonly Rgba FtSmoke = new Rgba(0.16f, 0.14f, 0.13f);

        class FtView
        {
            public readonly V2[] Chain = new V2[Game.FtSegs + 1];
            public float Len, Aim;
            public bool On, Seen;
        }
        readonly Dictionary<int, FtView> ftViews = new Dictionary<int, FtView>();
        readonly Dictionary<int, V2> ftNozzle = new Dictionary<int, V2>();  // per player: the drawn gun's nozzle, along and across the aim from Disp

        /// From the held gun's look: where its nozzle is drawn (model point x, y), kept relative to the body and aim so the stream starts there.
        void FtMarkNozzle(Player p, float x, float y)
        {
            if (mHeldOwner != p || mMir)
                return;  // (only the right hand's gun in the world model, not a mirrored second one)
            V2 d = MW(x, y) - p.Disp, f = V2.FromAngle(p.Aim);
            ftNozzle[p.Id] = new V2(d.X * f.X + d.Y * f.Y, f.X * d.Y - f.Y * d.X);
        }

        /// Where the stream leaves the gun: the drawn nozzle when the model has drawn one, else the aim line's muzzle.
        V2 FtNozzleAt(Player p, float aim)
        {
            V2 o;
            if (!ftNozzle.TryGetValue(p.Id, out o))
                return Game.FtMuzzle(p, p.Disp, aim);
            V2 f = V2.FromAngle(aim);
            return p.Disp + f * o.X + new V2(-f.Y, f.X) * o.Y;
        }
        float ftLastT = -1f;
        readonly List<int> ftDrop = new List<int>();

        // A small particle pool of its own: flames, smoke, drops, curls, embers and rings.
        const byte FtpFlame = 0, FtpSmoke = 1, FtpDrop = 2, FtpCurl = 3, FtpEmber = 4, FtpRing = 5;
        struct FtPart { public byte Kind; public V2 Pos, Vel; public float Life, Max, Size, Ang, R2; public Rgba Col; }
        FtPart[] ftParts = new FtPart[1400];
        int ftPartN;
        readonly HashSet<Effect> ftSeen = new HashSet<Effect>();
        readonly List<Effect> ftGone = new List<Effect>();
        uint ftRng = 0x9e3779b9u;

        float FtRnd(float a, float b)
        {
            ftRng ^= ftRng << 13;
            ftRng ^= ftRng >> 17;
            ftRng ^= ftRng << 5;
            return a + (b - a) * ((ftRng & 0xffffff) / 16777216f);
        }

        void FtAdd(byte kind, V2 at, V2 vel, float life, float size, float ang = 0f, Rgba col = default(Rgba), float r2 = 0f)
        {
            if (ftPartN >= ftParts.Length)
            {
                System.Array.Copy(ftParts, 200, ftParts, 0, ftPartN - 200);  // full: the oldest go
                ftPartN -= 200;
            }
            ftParts[ftPartN++] = new FtPart { Kind = kind, Pos = at, Vel = vel, Life = life, Max = life, Size = size, Ang = ang, Col = col, R2 = r2 };
        }

        static bool FtShows(Player p) => Game.IsFlameStream(p.Weapon.Id) && !p.Downed;

        /// The aim and length this screen gives a player's stream: yours from your own cursor, others' from their aim and
        /// the host's length.
        void FtAimOf(Player p, out float aim, out float len)
        {
            if (p.Id == game.MyId)
            {
                aim = (p.AimAt - p.Disp).Angle;
                len = game.FtLenTo(p, p.Disp, p.AimAt);
            }
            else
            {
                aim = p.Aim;
                len = Mathf.Max(Game.FtMinLen, p.FtLen);
            }
        }

        /// From DrawWorld, every frame: each stream's chain on this screen, and (Visual effects on) the particles.
        void StepFlameStreamLook()
        {
            float t = game.AnimT, dt = ftLastT < 0f ? 0f : Mathf.Clamp(t - ftLastT, 0f, 0.05f);
            ftLastT = t;
            foreach (var v in ftViews.Values)
                v.Seen = false;
            foreach (var p in game.Players.Values)
            {
                if (!FtShows(p))
                    continue;
                FtView v;
                if (!ftViews.TryGetValue(p.Id, out v))
                {
                    ftViews[p.Id] = v = new FtView();
                    Game.ResetFtChain(v.Chain, p.Disp);
                }
                v.Seen = true;
                float aim, len;
                FtAimOf(p, out aim, out len);
                if (p.FtOn)
                {
                    V2 mz = FtNozzleAt(p, aim);
                    if (!v.On)
                    {
                        v.Len = 0f;
                        Game.ResetFtChain(v.Chain, mz);
                    }
                    v.On = true;
                    v.Aim = aim;
                    v.Len = Game.EaseFtLen(v.Len, len, dt);
                    Game.StepFtChain(v.Chain, mz, aim, v.Len, dt);
                    if (fxOn && dt > 0f)
                        FtEmitStream(p, v, dt);
                }
                else
                {
                    v.On = false;
                    v.Len = Mathf.Max(0f, v.Len - Game.FtGrow * dt);
                    Game.RetractFtChain(v.Chain, p.FtBallOn ? p.FtBallDisp : FtNozzleAt(p, p.Aim), dt);
                }
                if (p.FtBallOn && fxOn && dt > 0f)
                    FtEmitBall(p, dt);
            }
            ftDrop.Clear();
            foreach (var kv in ftViews)
                if (!kv.Value.Seen)
                    ftDrop.Add(kv.Key);
            foreach (int id in ftDrop)
                ftViews.Remove(id);
            if (!fxOn)
            {
                ftPartN = 0;
                return;
            }
            if (dt > 0f)
            {
                foreach (var b in game.Bullets.Values)
                    if (Game.IsFtWave(b.Kind))
                        FtEmitWave(b, dt);
                FtNewBursts();
                FtStepParts(dt);
            }
        }

        void FtEmitStream(Player p, FtView v, float dt)
        {
            var w = p.Weapon.Id;
            var c = v.Chain;
            float k = dt * 60f;
            int n = Mathf.RoundToInt((w == WeaponId.WaterGun ? 10 : w == WeaponId.GaleGun ? 18 : 14) * k);
            for (int j = 0; j < n; j++)
            {
                float tt = Mathf.Pow(FtRnd(0f, 1f), 0.8f);
                int i = Mathf.Min(Game.FtSegs - 1, (int)(tt * Game.FtSegs));
                V2 a = c[i], b = c[i + 1];
                float f = tt * Game.FtSegs - i;
                V2 at = a + (b - a) * f, d = (b - a).Normalized();
                if (d.IsZero)
                    d = V2.FromAngle(v.Aim);
                V2 nrm = d.Orthogonal();
                if (w == WeaponId.Flamethrower)
                {
                    float spr = 14f * tt;
                    FtAdd(FtpFlame, at + new V2(FtRnd(-spr, spr), FtRnd(-spr, spr)), d * 60f + new V2(FtRnd(-30f, 30f), FtRnd(-40f, 10f)), FtRnd(0.18f, 0.38f), 4f + 18f * tt * FtRnd(0.6f, 1.1f));
                }
                else if (w == WeaponId.WaterGun)
                {
                    if (FtRnd(0f, 1f) < 0.25f)
                        FtAdd(FtpDrop, at, d * 80f + new V2(FtRnd(-40f, 40f), FtRnd(-40f, 40f)), FtRnd(0.2f, 0.4f), FtRnd(1f, 2.5f) * (1f - 0.6f * tt));
                }
                else
                {
                    float o = FtRnd(-1f, 1f) * Game.FtHalfW(w, tt), fan = o / Mathf.Max(1f, v.Len) * 140f;
                    FtAdd(FtpCurl, at + nrm * o, d * 150f + nrm * fan, FtRnd(0.2f, 0.4f), 5f + 14f * tt, FtRnd(0f, 7f));
                }
            }
            V2 tip = c[Game.FtSegs];
            if (w == WeaponId.Flamethrower && FtRnd(0f, 1f) < 0.5f * k)
                FtAdd(FtpSmoke, tip, new V2(FtRnd(-20f, 20f), FtRnd(-50f, -20f)), FtRnd(0.5f, 0.9f), FtRnd(8f, 14f));
            if (w == WeaponId.WaterGun && v.Len > Game.FtDetachMin)
            {
                V2 back = (tip - c[Game.FtSegs - 2]).Normalized();
                float ta = (back.IsZero ? V2.FromAngle(v.Aim) : back).Angle;
                for (int j = 0; j < Mathf.RoundToInt(6f * k); j++)
                {
                    float a = ta + Mathf.PI + FtRnd(-1.5f, 1.5f), s = FtRnd(60f, 200f);
                    FtAdd(FtpDrop, tip, V2.FromAngle(a) * s, FtRnd(0.2f, 0.4f), FtRnd(1.5f, 3f));
                }
                if (FtRnd(0f, 1f) < 0.25f * k)
                    FtAdd(FtpRing, tip + new V2(FtRnd(-4f, 4f), FtRnd(-4f, 4f)), V2.Zero, 0.3f, 4f, 0f, FtWaterSpray, FtRnd(18f, 30f));
            }
        }

        void FtEmitBall(Player p, float dt)
        {
            float r = Game.FtBallR(p), k = dt * 60f;
            V2 at = p.FtBallDisp, vel = p.Id == game.MyId ? p.FtBallDispVel : V2.Zero;
            switch (p.Weapon.Id)
            {
                case WeaponId.Flamethrower:
                    for (int i = 0; i < Mathf.RoundToInt(5f * k); i++)
                        FtAdd(FtpFlame, at + new V2(FtRnd(-r, r), FtRnd(-r, r)) * 0.6f, vel * -0.25f + new V2(FtRnd(-30f, 30f), -FtRnd(30f, 80f)), FtRnd(0.2f, 0.4f), FtRnd(8f, 16f));
                    if (FtRnd(0f, 1f) < 0.4f * k)
                        FtAdd(FtpEmber, at, new V2(FtRnd(-60f, 60f), FtRnd(-60f, 60f)), FtRnd(0.6f, 1.2f), 2f);
                    break;
                case WeaponId.WaterGun:
                    if (FtRnd(0f, 1f) < 0.6f * k)
                        FtAdd(FtpDrop, at + new V2(FtRnd(-r, r), FtRnd(-r, r)) * 0.8f, vel * -0.2f + new V2(FtRnd(-40f, 40f), FtRnd(-40f, 40f)), FtRnd(0.3f, 0.5f), FtRnd(2f, 4f));
                    break;
                default:
                    for (int i = 0; i < Mathf.RoundToInt(3f * k); i++)
                    {
                        float a = FtRnd(0f, 7f);
                        V2 d = V2.FromAngle(a);
                        FtAdd(FtpCurl, at + d * (r * 1.6f), d.Orthogonal() * 160f - d * 60f, 0.3f, FtRnd(5f, 10f), a);
                    }
                    break;
            }
        }

        void FtEmitWave(Bullet b, float dt)
        {
            float age = Game.FtWaveAge(b), r = b.Radius, k = dt * 60f;
            V2 d = b.Vel.IsZero ? new V2(1f, 0f) : b.Vel.Normalized(), n = d.Orthogonal();
            if (b.Kind == Defs.FlameShot)
                for (int i = 0; i < Mathf.RoundToInt(7f * k); i++)
                {
                    float o = FtRnd(-1f, 1f) * r;
                    FtAdd(FtpFlame, b.Pos + n * o + new V2(FtRnd(-6f, 6f), FtRnd(-6f, 6f)), d * 120f + new V2(FtRnd(-30f, 30f), -FtRnd(10f, 50f)), FtRnd(0.15f, 0.3f), FtRnd(8f, 16f) * (1f - 0.3f * age));
                }
            else if (b.Kind == Defs.WaterJet)
            {
                if (FtRnd(0f, 1f) < 0.7f * k)
                    FtAdd(FtpDrop, b.Pos + n * (FtRnd(-1f, 1f) * r), d * 120f + new V2(FtRnd(-40f, 40f), FtRnd(-40f, 40f)), 0.3f, FtRnd(1.5f, 3f));
            }
            else
                for (int i = 0; i < Mathf.RoundToInt(5f * k); i++)
                {
                    float o = FtRnd(-1f, 1f) * r;
                    FtAdd(FtpCurl, b.Pos + n * o, d * 200f + n * (o * 1.5f), 0.25f, FtRnd(6f, 12f), FtRnd(0f, 7f));
                }
        }

        /// New ball bursts: a ring and a spray of the element.
        void FtNewBursts()
        {
            foreach (var fx in FxOf(FxKind.FtBurst))
            {
                if (fx.Kind != FxKind.FtBurst || !ftSeen.Add(fx))
                    continue;
                var w = (WeaponId)Mathf.RoundToInt(fx.Pos2.X);
                byte kind = w == WeaponId.WaterGun ? FtpDrop : w == WeaponId.GaleGun ? FtpCurl : FtpFlame;
                for (int i = 0; i < 70; i++)
                {
                    float a = FtRnd(0f, 7f), s = FtRnd(80f, 420f);
                    FtAdd(kind, fx.Pos, V2.FromAngle(a) * s, FtRnd(0.3f, 0.7f), FtRnd(4f, 11f), FtRnd(0f, 7f));
                }
                if (w == WeaponId.Flamethrower)
                    for (int i = 0; i < 18; i++)
                        FtAdd(FtpSmoke, fx.Pos + new V2(FtRnd(-20f, 20f), FtRnd(-20f, 20f)), new V2(FtRnd(-30f, 30f), FtRnd(-60f, -20f)), FtRnd(0.6f, 1.2f), FtRnd(10f, 20f));
            }
            ftGone.Clear();
            foreach (var fx in ftSeen)
                if (fx.T >= fx.Dur)
                    ftGone.Add(fx);
            foreach (var fx in ftGone)
                ftSeen.Remove(fx);
        }

        void FtStepParts(float dt)
        {
            int j = 0;
            for (int i = 0; i < ftPartN; i++)
            {
                var p = ftParts[i];
                p.Life -= dt;
                if (p.Life <= 0f)
                    continue;
                p.Pos += p.Vel * dt;
                switch (p.Kind)
                {
                    case FtpFlame: p.Vel = new V2(p.Vel.X * 0.96f, (p.Vel.Y - 40f * dt) * 0.96f); break;
                    case FtpDrop: p.Vel = new V2(p.Vel.X, p.Vel.Y + 260f * dt); break;
                    case FtpCurl: p.Ang += dt * 12f; p.Vel *= 0.92f; break;
                    case FtpRing: p.Size += (p.R2 - p.Size) * Mathf.Min(1f, dt * 18f); break;
                }
                ftParts[j++] = p;
            }
            ftPartN = j;
        }

        // ---- drawing

        /// A band along the chain, `half(t)` wide either side, coloured `col(t)` (its alpha) from the muzzle to the tip.
        /// 0 before `from` along the stream, easing up to 1 at its end (smoothstep): for fading a band's tail.
        static float FtTail(float k, float from) { float x = Mathf.Clamp01((k - from) / (1f - from)); return x * x * (3f - 2f * x); }

        /// `start` at the nozzle, easing up to 1 by `to` along the stream (smoothstep): for a band growing out of the nozzle.
        static float FtHead(float k, float to, float start) { float x = Mathf.Clamp01(k / to); return start + (1f - start) * x * x * (3f - 2f * x); }

        void FtBand(V2[] c, System.Func<float, float> half, Rgba col, System.Func<float, float> alpha)
        {
            V2 pl = default(V2), pr = default(V2);
            Rgba pc = default(Rgba);
            for (int i = 0; i <= Game.FtSegs; i++)
            {
                V2 a = c[Mathf.Max(0, i - 1)], b = c[Mathf.Min(Game.FtSegs, i + 1)], d = (b - a).Normalized();
                if (d.IsZero)
                    d = new V2(1f, 0f);
                float t = i / (float)Game.FtSegs, h = half(t);
                V2 n = d.Orthogonal() * h, l = c[i] + n, r = c[i] - n;
                var cc = col.WithAlpha(alpha(t));
                if (i > 0)
                {
                    VTri(pl, pc, l, cc, r, cc);
                    VTri(pl, pc, r, cc, pr, pc);
                }
                pl = l;
                pr = r;
                pc = cc;
            }
        }

        /// From DrawArenaContents, over the enemies: the streams, the balls and the particles.
        void DrawFlameStreams(float t)
        {
            for (int i = 0; i < ftPartN; i++)
                if (ftParts[i].Kind == FtpSmoke)
                {
                    var p = ftParts[i];
                    float f = p.Life / p.Max;
                    Circle(p.Pos, p.Size * (2f - f), FtSmoke.WithAlpha(0.35f * f), 10);
                }
            foreach (var p in game.Players.Values)
            {
                FtView v;
                if (!FtShows(p) || !ftViews.TryGetValue(p.Id, out v))
                    continue;
                if (v.On || v.Chain[0].DistanceTo(v.Chain[Game.FtSegs]) > 8f)
                    FtDrawStream(p, v, t);
                if (p.FtBallOn)
                    FtDrawBall(p, t);
                if (p.FtCool > 0f && p.Id == game.MyId)
                    Arc(p.Disp, p.Def.BodyR + 6f, 3f, Rgba.Gold.WithAlpha(0.8f), 24, -Mathf.PI / 2f, (1f - p.FtCool / Game.FtRelight) * MathX.Tau);
            }
            for (int i = 0; i < ftPartN; i++)
            {
                var p = ftParts[i];
                float f = p.Life / p.Max;
                switch (p.Kind)
                {
                    case FtpFlame:
                    {
                        float r = p.Size * (1.4f - f * 0.6f);
                        GradDisc(p.Pos, r, FtFireCore.Mix(FtFire, 1f - f).WithAlpha(0.85f * f), FtFireHaze.WithAlpha(0f), 10);
                        break;
                    }
                    case FtpEmber:
                        Circle(p.Pos, 1.2f, new Rgba(1f, 0.78f, 0.35f, f), 5);
                        break;
                    case FtpDrop:
                        Line(p.Pos, p.Pos - p.Vel * 0.02f, Mathf.Max(1f, p.Size), FtWaterSpray.WithAlpha(0.9f * f));
                        break;
                    case FtpCurl:
                        Arc(p.Pos, p.Size, 1.5f, FtGaleLight.WithAlpha(0.55f * f), 8, p.Ang, 2.6f);
                        break;
                    case FtpRing:
                        Arc(p.Pos, p.Size, 1f + 3f * f, (p.Col.A > 0f ? p.Col : FtWaterSpray).WithAlpha(0.8f * f), 18);
                        break;
                }
            }
            foreach (var fx in FxOf(FxKind.FtBurst))
                if (fx.Kind == FxKind.FtBurst)
                {
                    float f = fx.Dur > 0f ? Mathf.Clamp01(fx.T / fx.Dur) : 1f, e = 1f - (1f - f) * (1f - f);
                    var w = (WeaponId)Mathf.RoundToInt(fx.Pos2.X);
                    var col = w == WeaponId.WaterGun ? FtWater : w == WeaponId.GaleGun ? FtGaleLight : FtFire;
                    Arc(fx.Pos, 6f + (fx.Radius - 6f) * Mathf.Min(1f, e * 1.6f), 1f + 6f * (1f - f), col.WithAlpha(1f - f), 40);
                }
        }

        void FtDrawStream(Player p, FtView v, float t)
        {
            var c = v.Chain;
            switch (p.Weapon.Id)
            {
                case WeaponId.Flamethrower:
                {
                    // no hard cuts: the bands grow out of the nozzle, then thin and fade over the last stretch into a soft glow
                    FtBand(c, k => 13f * FtHead(k, 0.3f, 0.15f) * (1f - 0.35f * FtTail(k, 0.55f)), FtFireHaze, k => 0.18f * FtHead(k, 0.3f, 0f) * (1f - FtTail(k, 0.55f)));
                    FtBand(c, k => 6f * FtHead(k, 0.2f, 0.3f) * (1f - 0.5f * FtTail(k, 0.65f)), FtFire, k => 0.5f * FtHead(k, 0.15f, 0.2f) * (1f - FtTail(k, 0.65f)));
                    FtBand(c, k => 2f * (1f - 0.6f * FtTail(k, 0.7f)), FtFireCore, k => 0.8f * (1f - FtTail(k, 0.7f)));
                    var tip = c[Game.FtSegs - 2];
                    GradDisc(tip, 16f, FtFire.WithAlpha(0.22f), FtFireHaze.WithAlpha(0f), 14);
                    break;
                }
                case WeaponId.WaterGun:
                    FtBand(c, k => 8f - 6.5f * k, FtWaterDeep, k => 0.3f - 0.15f * k);
                    FtBand(c, k => 3.5f - 2.75f * k, FtWater, k => 0.8f - 0.45f * k);
                    FtBand(c, k => 1.1f - 0.8f * k, FtWaterCore, k => 0.9f - 0.7f * k);
                    if (v.On && v.Len > Game.FtDetachMin)
                        GradDisc(c[Game.FtSegs], 22f, FtWaterCore.WithAlpha(0.55f), FtWater.WithAlpha(0f), 14);  // the splash's glow
                    break;
                default:
                {
                    var w = p.Weapon.Id;
                    FtBand(c, k => Game.FtHalfW(w, k), FtGale, k => 0.13f * (1f - 0.4f * k));
                    FtBand(c, k => Game.FtHalfW(w, k) * 0.55f, FtGaleLight, k => 0.12f);
                    // the dashed centre line, running outward
                    float run = Mathf.Repeat(t * 125f, 28f);
                    float total = 0f;
                    for (int i = 0; i < Game.FtSegs; i++)
                    {
                        float seg = c[i].DistanceTo(c[i + 1]);
                        float on = Mathf.Repeat(total - run, 28f);
                        if (on < 18f && seg > 0.5f)
                            Line(c[i], c[i + 1], 4f, Rgba.White.WithAlpha(0.3f));
                        total += seg;
                    }
                    break;
                }
            }
        }

        void FtDrawBall(Player p, float t)
        {
            V2 o = p.FtBallDisp;
            float r = Game.FtBallR(p), f = Mathf.Clamp01(p.FtBall / Game.FtBallDur);
            switch (p.Weapon.Id)
            {
                case WeaponId.Flamethrower:
                {
                    float fl = 1f + Mathf.Sin(t * 25f) * 0.06f;
                    GradDisc(o, r * 1.9f * fl, FtFire.WithAlpha(0.55f), FtFireHaze.WithAlpha(0f), 24);
                    GradDisc(o, r * 1.1f * fl, Rgba.White, new Rgba(1f, 0.78f, 0.31f, 0.9f), 20);
                    break;
                }
                case WeaponId.WaterGun:
                {
                    const int N = 36;
                    V2 prev = default(V2);
                    for (int i = 0; i <= N; i++)
                    {
                        float a = i * MathX.Tau / N, rr = r * (1f + 0.08f * Mathf.Sin(a * 3f + t * 8f) + 0.05f * Mathf.Sin(a * 5f - t * 11f));
                        V2 q = o + V2.FromAngle(a) * rr;
                        if (i > 0)
                        {
                            VTri(o + new V2(-r * 0.3f, -r * 0.3f), FtWaterCore.WithAlpha(0.8f), prev, FtWater.WithAlpha(0.45f), q, FtWater.WithAlpha(0.45f));
                            Line(prev, q, 1.5f, FtWaterSpray.WithAlpha(0.75f));
                        }
                        prev = q;
                    }
                    Circle(o + new V2(-r * 0.35f, -r * 0.35f), r * 0.18f, FtWaterCore.WithAlpha(0.8f), 10);
                    break;
                }
                default:
                {
                    float spin = t * 14f;
                    for (int k = 0; k < 4; k++)
                        Arc(o, r * (0.5f + k * 0.32f), 3f - k * 0.5f, FtGaleLight.WithAlpha(0.55f - k * 0.1f), 16, spin + k * 1.6f, 3.4f);
                    const int Dashes = 24;
                    for (int i = 0; i < Dashes; i += 2)
                        Arc(o, r * Game.FtBallPullR, 1f, FtGaleLight.WithAlpha(0.2f), 3, i * MathX.Tau / Dashes, MathX.Tau / Dashes * 0.6f);
                    break;
                }
            }
            Arc(o, r + 10f, 4f, new Rgba(0f, 0f, 0f, 0.5f), 32);
            Arc(o, r + 10f, 3f, (f > 0.35f ? Rgba.Gold : new Rgba(0.9f, 0.28f, 0.3f)), 32, -Mathf.PI / 2f, f * MathX.Tau);
        }

        /// A tap's wave (WorldShots.cs): a puff of fire, a crescent of water, or three crescents of wind.
        void DrawFtWave(Bullet b, float t)
        {
            float age = Game.FtWaveAge(b), r = b.Radius;
            V2 d = b.Vel.IsZero ? new V2(1f, 0f) : b.Vel.Normalized();
            float a = d.Angle;
            if (b.Kind == Defs.FlameShot)
            {
                GradDisc(b.Pos, r * 1.3f, FtFireCore.WithAlpha(0.8f - 0.4f * age), FtFireHaze.WithAlpha(0f), 18);
                GradDisc(b.Pos, r * 0.7f, FtFire.WithAlpha(0.6f - 0.3f * age), FtFire.WithAlpha(0f), 14);
                return;
            }
            V2 back = b.Pos - d * (r * 0.9f);
            if (b.Kind == Defs.WaterJet)
            {
                Arc(back, r, 8f, FtWater.WithAlpha(0.8f), 14, a - 0.9f, 1.8f);
                Arc(back, r, 2.5f, FtWaterCore.WithAlpha(0.9f), 14, a - 0.9f, 1.8f);
                return;
            }
            for (int k = 0; k < 3; k++)
                Arc(back - d * (k * 10f), r, 4f - k, Rgba.White.WithAlpha((0.5f - k * 0.13f) * (1f - 0.5f * age)), 20, a - 1.2f, 2.4f);
        }

        /// The glow pass (Visual effects on): light along the fire stream and round the balls and fire waves.
        void DrawFlameStreamGlow()
        {
            foreach (var p in game.Players.Values)
            {
                FtView v;
                if (!FtShows(p) || !ftViews.TryGetValue(p.Id, out v))
                    continue;
                if (v.On && p.Weapon.Id == WeaponId.Flamethrower)
                    for (int i = 2; i <= Game.FtSegs; i += 4)
                        GlowDisc(v.Chain[i], 30f, FtFire, 0.25f);
                if (v.On && p.Weapon.Id == WeaponId.WaterGun && v.Len > Game.FtDetachMin)
                    GlowDisc(v.Chain[Game.FtSegs], 36f, FtWater, 0.3f);
                if (p.FtBallOn)
                    GlowDisc(p.FtBallDisp, Game.FtBallR(p) * 3f, p.Weapon.Id == WeaponId.Flamethrower ? FtFire : p.Weapon.Id == WeaponId.WaterGun ? FtWater : FtGale, 0.45f);
            }
            foreach (var b in game.Bullets.Values)
                if (b.Kind == Defs.FlameShot)
                    GlowDisc(b.Pos, b.Radius * 2.4f, FtFire, 0.35f);
        }

        // ---- sounds (FlameStreamSoundBank.cs): from what this screen sees, nothing sent

        readonly HashSet<int> ftHeardWaves = new HashSet<int>();
        readonly HashSet<Effect> ftHeardBursts = new HashSet<Effect>();
        readonly Dictionary<int, int> ftHeardState = new Dictionary<int, int>();  // per player: 0 off, 1 stream, 2 ball
        readonly List<int> ftHeardGone = new List<int>();
        readonly List<Effect> ftHeardFxGone = new List<Effect>();

        static Sfx FtSfx(WeaponId w, int what) => what == 0 ? (w == WeaponId.WaterGun ? Sfx.FtWaterLoop : w == WeaponId.GaleGun ? Sfx.FtGaleLoop : Sfx.FtFireLoop)
            : what == 1 ? (w == WeaponId.WaterGun ? Sfx.FtWaterWave : w == WeaponId.GaleGun ? Sfx.FtGaleWave : Sfx.FtFireWave)
            : (w == WeaponId.WaterGun ? Sfx.FtWaterBurst : w == WeaponId.GaleGun ? Sfx.FtGaleBurst : Sfx.FtFireBurst);

        static WeaponId FtWeaponOfWave(byte kind) => kind == Defs.WaterJet ? WeaponId.WaterGun : kind == Defs.GaleShot ? WeaponId.GaleGun : WeaponId.Flamethrower;

        /// Every frame (ArenaApp): the loop for the loudest stream or ball, a whoosh for each new wave and a stream lighting,
        /// a swell for a ball forming, and each burst.
        void TickFlameStreamSounds()
        {
            if (sounds == null)
                return;
            float now = Time.unscaledTime;
            foreach (var b in game.Bullets.Values)
                if (Game.IsFtWave(b.Kind) && ftHeardWaves.Add(b.Id))
                    sounds.PlayFt(FtSfx(FtWeaponOfWave(b.Kind), 1), now, b.Owner == game.MyId, b.Owner == game.MyId ? 0f : game.QuietAt(b.Pos));
            ftHeardGone.Clear();
            foreach (int id in ftHeardWaves)
                if (!game.Bullets.ContainsKey(id))
                    ftHeardGone.Add(id);
            foreach (int id in ftHeardGone)
                ftHeardWaves.Remove(id);
            foreach (var fx in FxOf(FxKind.FtBurst))
                if (fx.Kind == FxKind.FtBurst && ftHeardBursts.Add(fx))
                {
                    bool mine = Mathf.RoundToInt(fx.Pos2.Y) == game.MyId;
                    sounds.PlayFt(FtSfx((WeaponId)Mathf.RoundToInt(fx.Pos2.X), 2), now, mine, mine ? 0f : game.QuietAt(fx.Pos));
                }
            ftHeardFxGone.Clear();
            foreach (var fx in ftHeardBursts)
                if (fx.T >= fx.Dur)
                    ftHeardFxGone.Add(fx);
            foreach (var fx in ftHeardFxGone)
                ftHeardBursts.Remove(fx);
            Sfx loop = Sfx.None;
            float level = 0f, pitch = 1f;
            foreach (var p in game.Players.Values)
            {
                int state = !FtShows(p) ? 0 : p.FtBallOn ? 2 : p.FtOn ? 1 : 0, was;
                ftHeardState.TryGetValue(p.Id, out was);
                ftHeardState[p.Id] = state;
                if (state == 0)
                    continue;
                bool mine = p.Id == game.MyId;
                V2 at = state == 2 ? p.FtBallDisp : p.Disp;
                float quiet = mine ? 0f : game.QuietAt(at);
                if (state == 1 && was == 0)
                    sounds.PlayFt(FtSfx(p.Weapon.Id, 1), now, mine, quiet, 0.5f);  // the stream lighting
                if (state == 2 && was != 2)
                    sounds.PlayFt(Sfx.FtBallForm, now, mine, quiet);
                float l = mine ? 1f : 0.35f * (1f - quiet);
                if (l > level)
                {
                    level = l;
                    loop = FtSfx(p.Weapon.Id, 0);
                    pitch = state == 2 ? 1.2f : 1f;
                }
            }
            ftHeardGone.Clear();
            foreach (int id in ftHeardState.Keys)
                if (!game.Players.ContainsKey(id))
                    ftHeardGone.Add(id);
            foreach (int id in ftHeardGone)
                ftHeardState.Remove(id);
            sounds.SetFtLoop(loop, level, pitch);
        }
    }
}
