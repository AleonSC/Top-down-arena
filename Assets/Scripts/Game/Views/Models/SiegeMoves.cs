using UnityEngine;

namespace Arena
{
    /// The Siege Cannon's Kickback and Human Cannonball in the 3D view (rules: Core/Kickback.cs; the body and the shared pieces: CallingMoves.cs).
    ///   - Fire: the whole body spun round by the kick, the arc its barrel leaves, a hot iron ball for a shell, fire where it bursts, sparks where the barrel bats someone.
    ///   - Alt: the cannon planted, a dive into it, a fuse, out of it head first and over and over in a trail of fire, the ring closing where you land, and the cannon dropping back into
    ///     your hands.
    public partial class ArenaApp
    {
        static readonly string[] SgBody =
        {
            CwGuard,
            "h 0 5 10 20,.12 9 8 24,.48 8 9 22,.7 " + CwH0 + "|b 0 0 -4,.12 0 2,.48 0 0|g 0 1|l 0 " + CwL0 + "|y 0 0,.04 8,.46 -352,.54 -360|n 0 12,.04 -6,.2 10,.5 4,.7 6|c 0 7,.04 2,.2 8,.5 5,.7 3|w 0 24,.2 30,.7 24"
                + "|R 0 " + CwR0 + ",.12 -8 11 2,.3 -4 11 3,.48 -12 9 0,.7 " + CwR0 + "|L 0 " + CwF0 + ",.12 12 -9 4,.3 10 -10 1,.5 " + CwF0,
            "h 0 8 10 30,.22 15 3 15,.34 8 9 25,.44 14 6 44,.5 16 5 50,.8 14 5 30,1.24 14 9 30,1.32 12 12 6,1.5 12 12 6,1.66 10 13 30,1.8 8 9 26,2 " + CwH0 + "|b 0 0 30,.22 0 62,1.8 0 20,1.92 0 0|g .22 1,.32 0,1.8 0,1.94 1"
                + "|l 0 " + CwL0 + ",.22 14 -8 26,.34 8 -9 25,.44 15 -6 44,.5 17 -5 50,.8 14 -5 30,1.24 14 -9 30,1.32 10 -18 20,1.5 9 -18 20,1.66 12 -9 34,1.8 14 -6 27"
                + "|u 0 0,.34 0,.45 26,.5 30,.6 10,.75 10,.8 30,1.04 96,1.18 74,1.32 0|p .34 0,.5 105,.74 105,.8 60,1.12 410,1.28 372,1.32 360,2 360|c 0 3,.1 4,.22 12,.3 10,.4 0,.74 0,.8 12,1.16 13,1.24 2,1.32 15,1.5 14,1.7 3"
                + "|n 0 6,.22 32,.4 4,.5 0,.8 40,1.16 48,1.32 36,1.5 32,1.7 0,2 6|w 0 30,.22 10,.5 0,1.32 -20,1.7 0,2 24"
                + "|R 0 " + CwR0 + ",.34 -10 9 0,.5 -7 5 4,1.16 -2 6 9,1.28 -10 8 3,1.32 -13 9 0,1.6 -13 9 0,1.8 " + CwR0 + "|L 0 " + CwF0 + ",.34 10 -8 0,.5 -5 -5 2,1.16 0 -6 8,1.32 11 -9 0,1.8 " + CwF0,
        };
        const float SgPot = 26f, SgGrab = 1.8f;  // px ahead of you the cannon stands; s into the Alt it's back in your hands

        static bool SgInside(float t) => t >= Game.BallIn && t < Game.BallFire + 0.03f;
        static bool SgBare(float t) => t > Game.BallPlant + 0.06f && t < SgGrab;
        /// px ahead of its feet the body is drawn: it jumps to the cannon, and comes out of it.
        static float SgStepIn(float t) => SgPot * 0.9f * OaS(t, Game.BallIn - 0.16f, Game.BallIn) * (1f - OaS(t, Game.BallFire, Game.BallLand));

        /// Your own shell out along `dir`.
        void SgOut(V2 dir)
        {
            Recoil(dir, FlakPushPx * 1.5f, FlakPushTime, true);
            ClipHold(0.03f);
        }

        void SgDraw(Player p, CwState s, float now, bool glow)
        {
            if (s.Clip == 1)
                SgSwing(p, s, glow);
            if (s.Clip == 2)
                SgBall(p, s, s.T, glow);
        }

        /// The arc the barrel leaves as its kick takes it round.
        void SgSwing(Player p, CwState s, bool glow)
        {
            var clip = CwClipsOf(WeaponId.SiegeCannon)[1];
            Vector3 in0 = Vector3.zero, tip0 = Vector3.zero;
            bool was = false;
            for (int i = 0; i < 15; i++)
            {
                float t = s.T - i * 0.011f;
                if (t < 0.03f)
                    break;
                if (t > 0.52f)
                    continue;
                var v = cwPose;
                for (int k = 0; k < KtN; k++)
                    v[k] = clip.At(k, t, 0f);
                Vector3 root = CwGunAt(p, v, 12f), tip = CwGunAt(p, v, 40f);
                if (was)
                    CwSlice(in0, tip0, root, tip, CwAmber, 1f - i / 15f, glow);
                in0 = root; tip0 = tip; was = true;
            }
        }

        /// The cannon on its own, the fuse, you in the air, and the ring where you'll land.
        void SgBall(Player p, CwState s, float t, bool glow)
        {
            V2 d = p.CallTo - s.Home, dir = d.Length > 1f ? d.Normalized() : V2.FromAngle(p.Aim);
            Vector3 pot = Cw3(s.Home + dir * SgPot, 14f), down = Cw3(p.CallTo, 0f), on = new Vector3(dir.X, dir.Y, 0f);
            float back = Mathf.Clamp01((t - Game.BallFire - 0.12f) / (SgGrab - Game.BallFire - 0.12f));
            if (SgBare(t) && !glow)
            {
                float turn = t < Game.BallFire ? 1.05f - 0.08f * Mathf.Sin(t * 60f) * OaS(t, 0.55f, Game.BallFire) : 1.05f + 12.9f * Mathf.Clamp01((t - Game.BallFire) / (SgGrab - Game.BallFire));
                Vector3 way = on * Mathf.Cos(turn) + Vector3.forward * Mathf.Sin(turn), at = Vector3.Lerp(pot, down + on * 6f + Vector3.forward * 30f, back) + Vector3.forward * (62f * 4f * back * (1f - back));
                CwLoose("SiegeCannon", at - way * 12f, way, 1.12f);
            }
            if (SgInside(t) && t < Game.BallFire)
            {
                Vector3 fuse = pot - on * 6f + new Vector3(-dir.Y, dir.X, 0f) * 4f;
                CwLight(fuse, 16f, CwAmber, 0.9f, glow);
                for (int i = 0; i < 3 && !glow; i++)
                    CwSparks(fuse, 2f, 2.5f, 7, 130f, MathX.Fmod(t + i * 0.05f, 0.15f), 0.15f, CwAmber, i * 9 + (int)(t / 0.15f), 120f);
            }
            if (t < Game.BallFire)
                return;
            CwBlast(pot + on * 16f + Vector3.forward * 30f, (on * 0.6f + Vector3.forward * 0.8f).normalized, 3.2f, CwAmber, t - Game.BallFire, p.Id * 91, glow);
            const float fly = Game.BallLand - Game.BallFire;
            Vector3 from = Cw3(s.Home, 24f), to = Cw3(p.CallTo, 24f);
            CwFly me = q => { float u = Mathf.Clamp01(q / fly); return Vector3.Lerp(from, to, u) + Vector3.forward * (96f * Mathf.Sin(MathX.Pi * u)); };
            if (!glow)
                CwTrail(me, t - Game.BallFire, fly, 0.55f, 15f, CwSmoke, 0.4f);
            CwStreak(me, t - Game.BallFire, fly, 0.16f, 30f, FkFire, glow, 12);
            float mark = OaS(t, Game.BallFire, Game.BallFire + 0.1f) * (1f - OaS(t, Game.BallLand - 0.05f, Game.BallLand)), r = Game.BallRadius(p);
            if (glow || mark <= 0f)
                return;
            V2 c = p.CallTo;
            EfBegin(c, 2f); EfDown();
            Circle(c, r, FkFire.WithAlpha(0.07f * mark), 40); Arc(c, r, 1.8f, CwAmber.WithAlpha(0.7f * mark), 48);
            Arc(c, r * (1f - Mathf.Clamp01((t - Game.BallFire) / fly)) + 8f, 2.4f, CwWhite.WithAlpha(0.8f * mark), 40);
            EfUp(); EfEnd();
        }

        /// The shell in the air: a red-hot iron ball turning over, a streak of fire, smoke left hanging.
        void SgShell(Bullet b, bool glow)
        {
            float t = Mathf.Max(0f, b.Life0 - b.Life);
            V2 from = b.Pos - b.Vel * t, dir = b.Vel.Normalized();
            CwFly fly = q => Cw3(from + b.Vel * q, 24f - 13f * Mathf.Clamp01(q / b.Life0));
            if (!glow)
                CwTrail(fly, t, t, 0.4f, 9f, CwSmoke, 0.34f);
            CwStreak(fly, t, t, 0.1f, 15f, FkFire, glow);
            Vector3 at = fly(t); V2 c = b.Pos;
            EfBegin(c, at.z);
            if (glow)
                EfPuff(c, at.z, 19f, FkFire.WithAlpha(0.3f));
            else
            {
                EfBall(c, at.z, 9.5f, new Rgba(0.24f, 0.26f, 0.31f).Mix(FkFire, 0.33f), 20);
                for (int i = 0; i < 3; i++)
                {
                    float a = t * 30f + i * MathX.Tau / 3f;
                    if (Mathf.Sin(a) > -0.1f)
                        EfBall(c + dir * (Mathf.Cos(a) * 6.8f), at.z + Mathf.Sin(a) * 6.8f, 1.9f, new Rgba(0.5f, 0.54f, 0.62f).Mix(CwAmber, 0.6f), 8);
                }
            }
            EfEnd();
        }

        void SgMoment(Effect fx, bool glow)
        {
            int what = Mathf.RoundToInt(fx.Pos2.Y), seed = (int)Mathf.Abs(fx.Pos.X * 7f + fx.Pos.Y * 13f) % 9973;
            switch (what)
            {
                case Game.CallBat:
                {
                    Vector3 at = Cw3(fx.Pos, 20f);
                    oaCol = OaGold;
                    EfBegin(fx.Pos, at.z); OaHit(at, game.Players.TryGetValue((int)fx.Pos2.X, out var p) ? (fx.Pos - p.Disp).Angle : 0f, 1.4f, fx.T, seed, glow); EfEnd();
                    break;
                }
                case Game.CallShell: case Game.CallBallLand:
                    FkBoom(new Effect { Pos = fx.Pos, T = fx.T, Radius = fx.Radius, Pos2 = new V2(0f, what == Game.CallBallLand ? 99f : 0f) }, glow);
                    if (!glow)
                        CwSparks(Cw3(fx.Pos, 10f), 0f, 3.14f, 14, 260f, fx.T, 0.5f, FkFire, seed, 170f);
                    break;
            }
        }

        /// Juice, a new FxKind.Calling of the Siege Cannon's: how it feels.
        void SgFeel(Effect fx, Player me)
        {
            int what = Mathf.RoundToInt(fx.Pos2.Y);
            bool mine = me != null && Mathf.RoundToInt(fx.Pos2.X) == me.Id;
            if (what == Game.CallShell || what == Game.CallBallLand)
            {
                Scorch(fx.Pos, fx.Radius * 1.3f);
                ripples.Add(new Ripple { Pos = fx.Pos, Power = fx.Radius / (what == Game.CallShell ? 130f : 90f) });
            }
            if (mine)
                ClipBlow(what == Game.CallBat ? 0.03f : what == Game.CallShell ? 0.04f : what == Game.CallBlastOff ? 0.02f : 0.11f, what == Game.CallBat ? 3f : what == Game.CallBallLand ? 13f : 6f, 0.3f);
        }
    }
}
