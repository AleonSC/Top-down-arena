using UnityEngine;

namespace Arena
{
    /// The Healer Soldier's Adrenaline Shot in the 3D view (rules: Core/Adrenaline.cs; "Booster Shots", Docs/HealerSoldierRework.md).
    ///   - JabClip: an auto-injector drawn in each hand, flung crosswise at his team, the last one into his own chest, arms thrown wide. Alone (JabSelfClip): only that.
    ///   - Each FxKind.AdrenalineDart is one of them (Pos2: whom it's for, whose it is): in the air (JabDarts), stuck in them as it empties, then the power going
    ///     in (JabPower).
    ///   - JabFlames: gold fire standing off everybody boosted, for as long as it lasts. Their fading copies as they run: MoveFeel.cs; their gold shots:
    ///     WorldShots.cs.
    public partial class ArenaApp
    {
        const string JabBody = "h 0 9 12 21,.14 9 -9 33,.3 7 -12 34,.38 6 25 36,.48 4 26 34,.6 10 14 24,.68 20 14 42,.78 9 3 32,.94 9 3 32,1.06 4 25 40,1.24 4 24 38,1.5 9 12 21"
            + "|l 0 11 -10 23,.14 9 9 31,.3 7 12 32,.38 6 -25 36,.48 4 -26 34,.62 11 -12 24,.78 12 -12 28,.94 11 -12 28,1.06 4 -25 40,1.24 4 -24 38,1.5 11 -10 23"
            + "|n 0 4,.14 14,.3 20,.38 -12,.48 -8,.64 4,.78 26,.94 30,1.06 -26,1.22 -20,1.5 4|c 0 2,.14 7,.3 9,.38 1,.6 3,.78 9,.94 10,1.06 0,1.22 1,1.5 2|u 1 0,1.1 6,1.24 0|R 0 -8 8 0|L 0 8 -7 0";
        const float JabFrom = 0.2f, JabLeave = 0.36f - JabFrom, JabIn = 0.78f - JabFrom, JabSelfFrom = 0.52f, JabSelfIn = 0.78f - JabSelfFrom, JabFly = 0.17f;
        static readonly KtClip JabClip = new KtClip(JabBody).Part(JabFrom, 1.5f), JabSelfClip = new KtClip(JabBody).Part(JabSelfFrom, 1.5f);

        static readonly Rgba JabGold = Game.AdrenalineGold;

        static bool JabOwn(Effect fx) => (int)fx.Pos2.X == (int)fx.Pos2.Y;

        /// Nobody else got one of those set off with `fx`.
        bool JabAlone(Player p, Effect fx)
        {
            foreach (var o in FxOf(FxKind.AdrenalineDart))
                if (!JabOwn(o) && (int)o.Pos2.Y == p.Id && Mathf.Abs(o.T - fx.T) < 0.1f)
                    return false;
            return true;
        }

        /// How long after the cast one is in.
        float JabLands(Effect fx)
        {
            if (!JabOwn(fx))
                return JabLeave + JabFly;
            return game.Players.TryGetValue((int)fx.Pos2.X, out var p) && !JabAlone(p, fx) ? JabIn : JabSelfIn;
        }

        /// DzSoldier: what's in his hands.
        void JabHeld(Player p, MdcState s, float t, Vector3 r, Vector3 l)
        {
            bool alone = s.Move == MdcMove.SelfBoost;
            float end = alone ? JabSelfIn : JabIn;
            if (!alone && t < JabLeave)
            {
                JabShot(r, new Vector3(0.1f, -1f, 0.3f), 1f);
                JabShot(l, new Vector3(0.1f, 1f, 0.3f), 1f);
            }
            if (t > end - 0.2f && t < end + 0.2f)
                JabShot(r, new Vector3(-1f, -0.1f, 0f), 1f - KtSoft((t - end) / 0.12f));
        }

        /// An auto-injector held at `r`, its needle along `w`, `full` how much is left in it.
        void JabShot(Vector3 r, Vector3 w, float full)
        {
            w = w.normalized;
            MsLimb(r - w * 7f, r + w * 4f, 2f, 2f, MdcWhite, 10);
            MsLimb(r - w * 6.4f, r - w * (6.4f - 6f * full), 2.25f, 2.25f, JabGold, 10);
            MsLimb(r + w * 4f, r + w * 6f, 2f, 1f, MdcCross, 9);
            MsLimb(r + w * 6f, r + w * 12f, 0.6f, 0.2f, MdcSteel, 6);
            MsLimb(r - w * 9.5f, r - w * 7f, 1.3f, 1.3f, MdcYellow, 8);
        }

        /// Those on their way to somebody, and stuck in them.
        void JabDarts()
        {
            if (!fxOn || !MsThings)
                return;
            foreach (var fx in FxOf(FxKind.AdrenalineDart))
            {
                float t = fx.T - JabLeave, u = Mathf.Clamp01(t / JabFly);
                if (JabOwn(fx) || t < 0f || t > JabFly + 0.5f || !game.Players.TryGetValue((int)fx.Pos2.X, out var q))
                    continue;
                V2 d = (q.Disp - fx.Pos).Normalized(), side = d * -8f;
                Vector3 a = Mdc3(fx.Pos + d * 18f, 36f), b = Mdc3(q.Disp + side, 31f), at = Vector3.Lerp(a, b, u) + new Vector3(0f, 0f, 46f * u * (1f - u));
                if (!MsThingBegin(KwId(), DzV(at), d.Angle, 1.25f, JabGold, 20f, Time.frameCount, 1f, 0f, at.z))
                    continue;
                float spin = (1f - u) * 12.6f;
                JabShot(new Vector3(-11f, 0f, 0f), new Vector3(Mathf.Cos(spin), 0f, Mathf.Sin(spin) - 0.12f), 1f - KtSoft((t - JabFly) / 0.22f));
                MsThingEnd();
            }
        }

        void JabDraw(bool glow)
        {
            foreach (var fx in FxOf(FxKind.AdrenalineDart))
            {
                if (!game.Players.TryGetValue((int)fx.Pos2.X, out var q))
                    continue;
                float a = fx.T - JabLands(fx);
                JabPower(q.Disp, a, MdcSeed(fx.Pos) + q.Id * 7, glow);
                if (JabOwn(fx))
                    MdcFlash(MdcHand(q, 0, 10f, 32f), a, 18f, Mdc3(V2.FromAngle(q.Aim)), JabGold, glow);
                float t = fx.T - JabLeave;
                if (glow || JabOwn(fx) || t < 0f || t > JabFly + 0.08f)
                    continue;
                V2 d = (q.Disp - fx.Pos).Normalized();  // its streak
                Vector3 from = Mdc3(fx.Pos + d * 18f, 36f), to = Mdc3(q.Disp - d * 8f, 31f);
                float u = Mathf.Clamp01(t / JabFly), v = Mathf.Clamp01((t - 0.08f) / JabFly);
                EfAir(34f);
                EfStick(Vector3.Lerp(from, to, v) + new Vector3(0f, 0f, 46f * v * (1f - v)), Vector3.Lerp(from, to, u) + new Vector3(0f, 0f, 46f * u * (1f - u)), 0.5f, 7f, JabGold.WithAlpha(0f), MdcPale.WithAlpha(0.8f));
                EfEnd();
            }
            foreach (var p in game.Players.Values)
                if (p.AdrenalineT > 0f && !p.Downed && !LaunchHides(p))
                    JabFlames(p, JabLit(p), glow);
        }

        /// How much of it is in somebody: up as their injector empties, flickering for the last 1.5 s.
        float JabLit(Player p)
        {
            float on = p.AdrenalineT < 1.5f ? (MathX.Fmod(p.AdrenalineT, 0.24f) < 0.14f ? 1f : 0.3f) : 1f;
            foreach (var fx in FxOf(FxKind.AdrenalineDart))
                if ((int)fx.Pos2.X == p.Id)
                    on = Mathf.Min(on, KtSoft((fx.T - JabLands(fx)) / 0.1f));
            return on;
        }

        /// The boost going in: a shaft of gold, waves off them, two coils of light up round them, embers.
        void JabPower(V2 at, float a, int seed, bool glow)
        {
            float u = a / 0.8f, f = 1f - u;
            if (a < 0f || u >= 1f)
                return;
            EfBegin(at, 30f);
            if (glow)
            {
                EfPuff(at, 28f, 46f, JabGold.WithAlpha(0.6f * f * f));
                EfEnd();
                return;
            }
            MdcShaft(at, 34f * (0.5f + 0.5f * f), 120f, JabGold.WithAlpha(0.5f * f * f));
            if (a < 0.36f)
            {
                float v = a / 0.36f;
                EfWave(at, 12f + 46f * KnUp(v), 22f * (1f - v) + 2f, JabGold.WithAlpha(0.9f * (1f - v)));
                EfWave(at, 8f + 34f * KnUp(v), 12f * (1f - v) + 2f, Rgba.White.WithAlpha(0.8f * (1f - v)));
            }
            EfEnd();
            MdcSwirl(at, a, 0.8f, MdcPale, JabGold);
            MdcSparks(Mdc3(at, 18f), a, 0.6f, 16, 90f, 190f, MdcPale, seed);
        }

        /// Gold fire standing off somebody, its tongues licking up past the head.
        void JabFlames(Player p, float on, bool glow)
        {
            if (on < 0.02f)
                return;
            V2 at = p.Disp;
            float t = juiceClock;
            EfBegin(at, 26f);
            if (glow)
            {
                EfPuff(at, 22f, 30f, JabGold.WithAlpha(0.42f * on));
                EfPuff(at, 46f, 20f, MdcPale.WithAlpha(0.22f * on));
                EfEnd();
                return;
            }
            int seed = p.Id * 5, n = fxReduced ? 14 : 34;
            for (int i = 0; i < n; i++)
            {
                float u = Mathf.Repeat(t * (1.9f + 0.2f * EfNoise(seed + i * 3)) + EfNoise(seed + i * 7), 1f), w = 5.2f * Mathf.Sin(MathX.Pi * Mathf.Min(1f, 0.18f + u)) * on;
                if (w < 0.3f)
                    continue;
                float g = i * 2.4f + 0.5f * t, r = 17f - 9f * u * u, sway = 3f * Mathf.Sin(t * 9f + i);
                Vector3 c = new Vector3(at.X + Mathf.Cos(g) * r + sway * u, at.Y + Mathf.Sin(g) * r, 3f + 58f * u), foot = c - new Vector3(0f, 0f, 6f * (1f - 0.5f * u)), tip = c + new Vector3(sway * 0.5f, 0f, 15f * (1f - 0.4f * u));
                Rgba col = (u < 0.35f ? Rgba.White.Mix(MdcPale, u / 0.35f) : MdcPale.Mix(JabGold, (u - 0.35f) / 0.65f)).WithAlpha(0.75f * on * (1f - u * u));
                EfStick(foot, c, 0.4f, w, MdcPale.WithAlpha(0f), col);
                EfStick(c, tip, w, 0.3f, col, JabGold.WithAlpha(0f));
            }
            float beat = Mathf.Repeat(t + seed * 0.07f, 0.5f) / 0.5f;
            EfWave(at, 14f + 16f * beat, 6f * (1f - beat) + 1f, JabGold.WithAlpha(0.6f * (1f - beat) * on), 26);
            EfEnd();
        }
    }
}
