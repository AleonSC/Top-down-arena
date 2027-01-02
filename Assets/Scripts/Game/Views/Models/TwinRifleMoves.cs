using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Twin Rifle with the whole body, in the 3D view (rules: Core/TwinRifle.cs, Core/TwinBlowback.cs; what was picked: Docs/TwinRifleRework.md). The rifles ride two
    /// mechanical arms off its shoulders, a fist on each one's grip.
    ///   - The moves are KatanaMoves.cs's pose clips, two to a move: TgBody the body, TgGuns the rifles (h where the right arm's mount is, b the way its rifle points,
    ///     l B the left one's). One-Two is a punch from each side (a burst apiece, the other rifle coming up for its turn meanwhile), then both at once and the reload;
    ///     Blowback a crouch, a backward flip and a slide.
    ///   - While they fire the rifles point where their rounds meet (TgAim); each round kicks its own (TgShot, from DpsGunLooks.cs TwinRifleShot).
    ///   - TgDraw, in both passes: the flashes at the muzzles, the magazines dropped, tossed and caught, the dust, Blowback going off (FxKind.TwinBlast).
    /// The view from above (retired) keeps DpsGunLooks.cs and TwinTubeLook.cs.
    public partial class ArenaApp
    {
        // The guard: fists on the arms' grips, the rifles out at its sides
        const string TgH0 = "15 10 24", TgL0 = "15 -10 24", TgR0 = "-7 9 0", TgF0 = "8 -8 0", TgGr = "9 21 27", TgGl = "9 -21 27";
        const float TgLastAt = 0.06f, TgLoadAt = 0.28f, TgDrop = 0.38f, TgToss = 0.56f, TgCatch = 0.92f, TgEnd = 1.19f;  // s into the last burst's clip: it fires, the reload begins, the magazines fall, go up, go in; the guard again
        const float TgBlowFrom = 0.15f, TgLand = 0.98f, TgBlowEnd = 1.7f;                              // s into Blowback's: a press, the blast, the boots down; the guard again
        const float TgFlash = 0.05f;

        /// 0 the guard, 1 the right rifle's punch, 2 the left's (and after the eighth, both brought up), 3 both at once and the reload, 4 Blowback.
        static readonly string[] TgBody =
        {
            "h 0 " + TgH0 + "|b 0 0 0|l 0 " + TgL0 + "|w 0 0|c 0 5|n 0 12|R 0 " + TgR0 + "|L 0 " + TgF0,
            "h 0 25 7 29,.2 7 12 24|b 0 0 0|l 0 7 -12 24,.2 25 -7 29|w 0 -26,.1 -12,.2 26|c 0 8,.1 5,.2 8|n 0 18|R 0 -5 9 0,.14 0 9 5,.2 9 9 0|L 0 13 -9 0,.19 3 -9 0",
            "h 0 7 12 24,.2 25 7 29,.3 27 7 29|b 0 0 0|l 0 25 -7 29,.2 7 -12 24,.3 27 -7 29|w 0 26,.1 12,.2 -26,.3 0|c 0 8,.1 5,.2 8,.3 11|n 0 18,.2 18,.3 30|R 0 9 9 0,.19 -5 9 0,.3 -13 11 0|L 0 3 -9 0,.14 5 -9 5,.2 13 -9 0,.3 15 -10 0",
            "h 0 27 7 29,.28 25 8 28,.38 4 13 17,.47 0 13 15,.56 15 14 42,.69 15 14 40,.92 12 12 25,1 18 10 25,1.19 " + TgH0 + "|b 0 0 0|l 0 27 -7 29,.28 25 -8 28,.38 4 -13 17,.47 0 -13 15,.56 15 -14 42,.69 15 -14 40,.92 12 -12 25,1 18 -10 25,1.19 " + TgL0
                + "|w 0 0|c 0 11,.28 10,.46 10,.56 2,.84 7,.94 4,1.19 5|n 0 24,.06 32,.26 30,.36 -6,.47 10,.56 -10,.84 6,.96 18,1.19 12|R 0 -13 11 0,.54 -13 11 0,1.19 " + TgR0 + "|L 0 15 -10 0,.54 15 -10 0,1.19 " + TgF0,
            "h 0 " + TgH0 + ",.18 13 13 16,.3 14 14 14,.42 10 17 34,.7 18 10 26,1 16 13 20,1.2 18 11 26,1.7 " + TgH0 + "|b 0 0 0|l 0 " + TgL0 + ",.18 13 -13 16,.3 14 -14 14,.42 10 -17 34,.7 18 -10 26,1 4 -20 12,1.2 16 -11 24,1.7 " + TgL0
                + "|c 0 5,.18 12,.3 14,.38 0,.55 9,.8 8,.98 14,1.2 12,1.7 5|n 0 12,.18 30,.3 34,.4 -10,.55 26,.8 22,.98 34,1.2 24,1.7 12|w 0 0|u 0 0,.3 0,.38 22,.5 48,.64 60,.78 50,.9 24,.98 0,1.9 0|p 0 0,.33 0,.44 -50,.86 -330,.98 -360,3 -360"
                + "|R 0 " + TgR0 + ",.3 -10 11 0,.4 -3 8 2,.55 9 7 13,.8 8 7 11,.98 -16 11 0,1.3 -16 11 0,1.7 " + TgR0 + "|L 0 " + TgF0 + ",.3 10 -11 0,.4 2 -8 3,.55 10 -7 13,.8 9 -7 11,.98 14 -11 0,1.3 14 -11 0,1.7 " + TgF0,
        };
        static readonly string[] TgGuns =
        {
            "h 0 " + TgGr + "|b 0 0 0|l 0 " + TgGl + "|B 0 0 0",
            "h 0 27 15 29,.13 17 17 29,.2 -3 22 27|b 0 0 0|l 0 -3 -22 27,.185 27 -15 29|B 0 0 0",
            "h 0 -3 22 27,.185 27 15 29,.3 30 9 29|b 0 0 0|l 0 27 -15 29,.13 17 -17 29,.2 -3 -22 27,.3 30 -9 29|B 0 0 0",
            "h 0 30 9 29,.27 25 10 30,.39 4 25 32,.56 0 32 27,.74 2 33 20,.92 8 27 33,1 20 19 29,1.19 " + TgGr + "|b 0 0 0,.27 0 0,.39 10 62,.74 22 74,.86 16 60,.98 0 -4,1.19 0 0"
                + "|l 0 30 -9 29,.27 25 -10 30,.39 4 -25 32,.56 0 -32 27,.74 2 -33 20,.92 8 -27 33,1 20 -19 29,1.19 " + TgGl + "|B 0 0 0,.27 0 0,.39 -10 62,.74 -22 74,.86 -16 60,.98 0 -4,1.19 0 0",
            "h 0 " + TgGr + ",.18 15 17 28,.3 16 16 25,.4 12 20 32,.98 14 20 30,1.7 " + TgGr + "|b 0 0 0,.18 0 -76,.33 0 -80,.42 0 -30,.5 0 0|l 0 " + TgGl + ",.18 15 -17 28,.3 16 -16 25,.4 12 -20 32,.98 14 -20 30,1.7 " + TgGl + "|B 0 0 0,.18 0 -76,.33 0 -80,.42 0 -30,.5 0 0",
        };
        static readonly KtClip[] tgBodyClips = new KtClip[TgBody.Length], tgGunClips = new KtClip[TgGuns.Length];
        static KtClip TgBodyClip(int i) => tgBodyClips[i] ?? (tgBodyClips[i] = new KtClip(TgBody[i]));
        static KtClip TgGunClip(int i) => tgGunClips[i] ?? (tgGunClips[i] = new KtClip(TgGuns[i]));

        static readonly Rgba TgHot = new Rgba(1f, 0.86f, 0.5f), TgFire = new Rgba(1f, 0.5f, 0.12f), TgPale = new Rgba(1f, 0.98f, 0.92f), TgBrass = new Rgba(1f, 0.78f, 0.32f), TgInk = new Rgba(0.03f, 0.03f, 0.05f), TgDust = new Rgba(0.55f, 0.57f, 0.64f);

        // --- A player's pose now -----------------------------------------------------------------------------------------------

        sealed class TgState
        {
            public readonly KtBody K = new KtBody { Loose = 1f, Walks = true, Legs = 99f };
            public readonly float[] Guns = new float[KtN], GunsFrom = new float[KtN];
            public int Clip, Shots;
            public float At, Start, Rate = 1f;      // the clip's clock
            public bool Loading;
            public float Meet = 220f, Clock = -9f;  // px ahead: where the rounds meet
            public readonly List<float>[] Fired = { new List<float>(), new List<float>() };  // when each rifle's last rounds left (0 the left)
            public float CaughtT = -9f;                                                      // when they were last caught out of the air
            public V2 DropFrom, DropWay; public float DropT = -9f;                           // the magazines on the floor
            public V2 Dust; public float DustT = -9f, DustR;                                 // boots coming down hard
        }
        readonly Dictionary<int, TgState> tgStates = new Dictionary<int, TgState>();

        bool TgOn(Player p) => WpReady && TgHas(p);

        /// Its body is this file's: also asked while the effects catch up (TgShot), before the 3D pass begins and WpReady is true.
        bool TgHas(Player p) => In3D && msOn && HeroBlender && p != null && p.Weapon != null && p.Weapon.Id == WeaponId.TwinRifle && !p.Downed && !IsChicken(p) && !Game.FoamOn(p) && !Game.RocketOn(p) && !Game.TankOn(p);

        static float TgTime(TgState s, float now) => s.Start + (now - s.At) * s.Rate;

        /// Move `clip` from `start` s into it, out of the pose it's in.
        static void TgGo(TgState s, int clip, float start, float rate, float now)
        {
            System.Array.Copy(s.K.Now, s.K.From, KtN); System.Array.Copy(s.Guns, s.GunsFrom, KtN);
            foreach (int k in KtRound)
                s.K.From[k] -= 360f * Mathf.Round(s.K.From[k] / 360f);
            s.Clip = clip; s.Start = start; s.Rate = rate; s.At = now; s.K.At = now; s.K.Stepped = clip > 0;
        }

        /// How far into Blowback `p` is, s; under 0: not in it. (Your own starts as you press, before the host has heard.)
        float TgBlowing(Player p) => PwLone ? -1f : p.Id == game.MyId ? game.TwinBlowNow : p.TwinBlow > 0f ? Game.TwinBlowTime - p.TwinBlow : -1f;

        TgState TgOf(Player p)
        {
            int key = unchecked(p.Id + pwSalt);
            if (!tgStates.TryGetValue(key, out var s))
                tgStates[key] = s = new TgState();
            float now = KtClock;
            if (now == s.Clock)
                return s;
            var b = s.K;
            b.Weapon = p.Weapon.Id;
            float blow = TgBlowing(p);
            if (now - s.Clock > 0.3f || now < s.Clock)  // (out of sight till now)
            {
                s.Shots = p.TwinShots; s.Loading = false; s.DropT = s.DustT = -9f; b.LegsOn = 0f;
                s.Fired[0].Clear(); s.Fired[1].Clear();
                TgGo(s, 0, 0f, 1f, now - 9f);
                TgShown(s, now);
            }
            float dt = Mathf.Clamp(now - s.Clock, 0f, 0.05f), at = TgTime(s, now), rate = PwLone ? 1f : game.FireRate(p);
            int last = Game.TwinBurstsOf(p) + 1;
            bool mine = !PwLone && p == game.Me, loading = p.TwinReload > 0f, held = p.Firing || p.FiringSeen;
            if (blow >= 0f && s.Clip != 4)
                TgGo(s, 4, TgBlowFrom + blow, 1f, now);
            else if (s.Clip == 4 && (blow >= 0f || at > TgLand && at < TgBlowEnd && p.TwinShots == s.Shots)) { }  // (on through it)
            else if (loading && (s.Clip != 3 || !s.Loading))
            {
                float rl = Game.TwinReloadAt(p), speed = (TgEnd - TgLoadAt) / (Game.TwinReloadTime * p.Stats.TwinReloadMult) * p.Stats.FireRateMult, on = TgLoadAt + (TgEnd - TgLoadAt) * rl;
                if (s.Clip == 3 && Mathf.Abs(at - on) < 0.12f)
                {
                    s.Start = at; s.At = now; s.Rate = speed * Mathf.Clamp(1f + (on - at) * 4f, 0.7f, 1.4f);  // (it's there already: on through the clip)
                    s.K.At = now - 9f;
                }
                else
                    TgGo(s, 3, on, speed, now);
            }
            else if (p.TwinShots != s.Shots && p.TwinShots > 0 && !loading)
            {
                TgGo(s, p.TwinShots >= last ? 3 : p.TwinShots % 2 == 1 ? 1 : 2, p.TwinShots >= last ? TgLastAt : 0f, rate, now);
                if (p.TwinShots >= last)
                {
                    TgDustAt(s, p.Disp + V2.FromAngle(p.Aim) * 14f, 24f, now);
                    if (mine)
                        TwinBeat(0);  // ClipFeel.cs
                }
            }
            else if (s.Clip == 3 && at > TgEnd || (s.Clip == 1 || s.Clip == 2) && (p.Parrying || p.StunT > 0f || at > 0.45f || !held && at > 0.12f) || s.Clip == 4)
                TgGo(s, 0, 0f, 1f, now);  // (let go of, or cut short)
            s.Shots = p.TwinShots; s.Loading = loading;
            b.Walks = s.Clip != 4 || TgTime(s, now) > 1.16f;
            b.LegsOn = Mathf.MoveTowards(b.LegsOn, s.Clip > 0 ? 1f : 0f, dt / 0.1f);
            b.Loose = 1f - b.LegsOn;
            at = TgTime(s, now);
            if (s.Clip == 3 && at >= TgDrop && now - s.DropT > 0.7f) { s.DropT = now; s.DropFrom = p.Disp; s.DropWay = V2.FromAngle(p.Aim); }
            if (mine && s.Clip == 3 && s.Loading && at >= TgCatch && at < TgCatch + 0.15f && now - s.CaughtT > 0.5f) { s.CaughtT = now; TwinBeat(1); }
            if (s.Clip == 4 && at >= TgLand && at < TgLand + 0.1f && now - s.DustT > 0.4f)
            {
                TgDustAt(s, p.Disp, 26f, now);
                if (mine)
                    TwinBeat(3);
            }
            if (!PwLone)
                s.Meet += (Mathf.Clamp(game.TwinMeetDistance(p, p.Aim), 70f, 420f) - s.Meet) * (1f - Mathf.Exp(-18f * dt));
            foreach (var f in s.Fired)
                f.RemoveAll(t => now - t > 0.25f || t > now);
            TgShown(s, now);
            s.Clock = b.Clock = now; b.Disp = p.Disp; b.Aim = p.Aim;
            return s;
        }

        static void TgDustAt(TgState s, V2 at, float r, float now) { s.Dust = at; s.DustR = r; s.DustT = now; }

        /// The body and the rifles at `t`: the move's, out of the last pose.
        static void TgShown(TgState s, float t)
        {
            KtClip body = TgBodyClip(s.Clip), guns = TgGunClip(s.Clip);
            float at = TgTime(s, t), into = KtSoft((t - s.K.At) / (s.Clip == 0 ? 0.2f : s.Clip == 4 ? 0.06f : 0.045f)), calm = Mathf.Sin(t * 2.4f);
            var v = s.K.Now;
            for (int k = 0; k < KtN; k++)
            {
                v[k] = Mathf.Lerp(s.K.From[k], body.At(k, at, 0f), into);
                s.Guns[k] = Mathf.Lerp(s.GunsFrom[k], guns.At(k, at, 0f), into);
            }
            v[KtHand + 2] += 0.4f * calm * into; v[KtLeft + 2] += 0.4f * calm * into; v[KtCrouch] += 0.35f * calm * into;
        }

        // the arena's px (from its feet: ahead, right, up) and the figure's own frame
        static Vector3 TgFig(float[] v, Vector3 px, float u)
        {
            var hips = new Vector3(0f, 0f, KtHips);
            return KtUnturn(v, px / u - hips - new Vector3(0f, 0f, v[KtUp])) + hips;
        }
        static Vector3 TgPx(float[] v, Vector3 fig, float u)
        {
            var d = KtTurn(v, fig - new Vector3(0f, 0f, KtHips));
            return new Vector3(d.x, d.y, d.z + KtHips + v[KtUp]) * u;
        }

        /// How firmly the rifles are on their mark, not where the move has them.
        static float TgAim(int clip, float t) => clip == 3 ? 1f - OaS(t, TgLoadAt, 0.34f) + OaS(t, 0.94f, 1f) : clip == 4 ? OaS(t, 0.36f, 0.46f) : 1f;

        /// A rifle now (`g` 1 the right, -1 the left): its mount and the way it points, in the figure's frame, kicked back by what it has just fired.
        void TgGun(TgState s, int g, float u, out Vector3 at, out Vector3 way)
        {
            var c = s.Guns; var v = s.K.Now;
            at = KtV(c, g > 0 ? KtHand : KtLeft) + new Vector3(0f, 0f, 0.5f * Mathf.Sin(KtClock * 2.4f + g));
            way = g > 0 ? KtWay(c[KtBlade], c[KtBlade + 1]) : KtWay(c[TmBlade], c[TmBlade + 1]);
            float w = TgAim(s.Clip, TgTime(s, KtClock));
            if (w > 0f)
                way = Vector3.Lerp(way, (TgFig(v, new Vector3(s.Meet, 0f, 20f), u) - at).normalized, Mathf.Clamp01(w)).normalized;
            float kick = 0f;
            foreach (float t in s.Fired[g > 0 ? 1 : 0])
                kick += Mathf.Exp((t - KtClock) / 0.045f);
            kick = Mathf.Min(kick, 2.4f);
            at -= way * (3.4f * kick);
            way = (way + KtUnturn(v, Vector3.forward) * (0.05f * kick)).normalized;
        }

        /// A round has just left rifle `gun` (0 the left): it kicks and flashes. False: this isn't the one drawing it.
        bool TgShot(Player p, int gun)
        {
            if (!TgHas(p))
                return false;
            TgOf(p).Fired[gun].Add(KtClock);
            return true;
        }

        // --- The figure ----------------------------------------------------------------------------------------------------------

        /// The whole Soldier: the figure in its pose, the arms and rifles (PvSoldier3D).
        bool TgSoldier(Player p, float r, float t, Rgba col)
        {
            EngFrame(p.Disp, p.Aim, r, t, col.A, p.Flash > 0f ? 0.85f : 0f);
            if (!PvModelBegin(mO))
                return false;
            float unit = mU, u = p.Def.BodyR / 18f * MsHeroU;
            MsBeginHere(unit * M3Scale, MsHeroEdge(p.Def.Color));
            HeroLean(p);
            msCast = true;
            var s = TgOf(p);
            var v = s.K.Now;
            int role = Mathf.Min((int)p.Role, 2);
            Vector3 rh = KtV(v, KtHand), lh = KtV(v, KtLeft);
            var body = WpBodyOf(p.Id);
            if (body.R.sqrMagnitude > 1f)  // (no further than the arms go)
            {
                rh = body.R + Vector3.ClampMagnitude(rh - body.R, 27f); lh = body.L + Vector3.ClampMagnitude(lh - body.L, 27f);
            }
            Vector3 free = Vector3.zero;
            float acting = s.Clip == 4 ? 0f : SdGesture(p, false, rh / SdK, lh / SdK, 0f, out free, out _);  // (its free hand throws and calls: SoldierPose3D.cs)
            if (acting > 0f)
            {
                if (sdMoveNow != null)
                    SdOwnTurn(v[KtTwist] * Mathf.Deg2Rad, acting);
                lh = Vector3.Lerp(lh, free * SdK, acting);
            }
            mU = unit * MsHeroU;
            heroRodR = heroRodL = new Vector3(0.3f, 0f, 0.95f); heroTwist = float.NaN; heroBrace = 0f; heroElbowR = Vector3.zero;
            HaGun(body, 0f, ref rh, ref lh);  // (nor in its own body: HeroArms.cs)
            MsHero(p, role, rh, lh, true, true, t);
            heroRodL = heroRodR = Vector3.right;
            if (sdOn)
                SdHeld(p);
            sdOn = false; sdMoveNow = null;
            mU = unit * MsHeroU;
            msGloss = 0.7f; m3Bias = 0f;
            float heat = dpsSeen.TryGetValue(p.Id, out var seen) ? Mathf.Clamp01(1.6f * (seen.Heat - TwinHeatDown * (juiceClock - seen.T)) - 0.6f) : 0f;
            V2.Axes(p.Aim, out V2 dir, out _);
            var side = new V2(-dir.Y, dir.X);
            for (int g = 1; g >= -1; g -= 2)
            {
                TgGun(s, g, u, out var at, out var way);
                OaArm((g > 0 ? body.R : body.L) + new Vector3(-3f, g * 1.5f, 4.5f), at, way, g);
                Vector3 over = Vector3.Cross(KtUnturn(v, Vector3.forward), way);
                over = over.sqrMagnitude < 0.02f ? Vector3.up : over.normalized;
                OaPart("TwinRifle", at, way, Vector3.Cross(way, over), SdK * OaGunSize, 1f, heat > 0f ? new Rgba(1f, 0.38f + 0.3f * heat, 0.1f, 0.4f * heat) : default(Rgba));
                Vector3 tip = TgPx(v, TgTip(at, way), u);
                MarkGunTip(p, g > 0 ? 1 : 0, new Vector3(p.Disp.X + dir.X * tip.x + side.X * tip.y, p.Disp.Y + dir.Y * tip.x + side.Y * tip.y, tip.z));
            }
            msCast = false;
            MsEnd(MsHeroKey(p.Id, 0), p.Aim, Time.frameCount);
            PvModelEnd();
            return true;
        }

        static Vector3 TgTip(Vector3 at, Vector3 way) => at + way * (OaFar(0f) + 1f) + new Vector3(0f, 0f, 2.4f);

        // --- What it throws about ------------------------------------------------------------------------------------------------

        /// KtTrails: everything of the Twin Rifle's in the air; `glow`: the additive pass.
        void TgDraw(bool glow)
        {
            foreach (var p in game.Players.Values)
            {
                if (!TgOn(p))
                    continue;
                var s = TgOf(p);
                float u = p.Def.BodyR / 18f * MsHeroU, now = KtClock, at = TgTime(s, now);
                for (int g = 1; g >= -1; g -= 2)
                {
                    var fired = s.Fired[g > 0 ? 1 : 0];
                    float a = fired.Count == 0 ? 9f : now - fired[fired.Count - 1];
                    if (a < TgFlash)
                    {
                        TgGun(s, g, u, out var mount, out var way);
                        Vector3 mz = TgArena(p, TgPx(s.K.Now, TgTip(mount, way), u)), to = TgArena(p, TgPx(s.K.Now, TgTip(mount, way) + way * 10f, u));
                        TgMuzzle(mz, (to - mz).normalized, 1f - a / TgFlash, s.Clip == 3 ? 1.35f : 1.15f, glow);
                    }
                    float fallen = now - s.DropT;
                    if (fallen >= 0f && fallen < 1.5f)
                    {
                        float x = Mathf.Min(fallen, 0.24f), gone = Mathf.Clamp01((1.5f - fallen) / 0.3f);
                        V2 q = s.DropFrom + s.DropWay * (26f + 20f * x) + new V2(-s.DropWay.Y, s.DropWay.X) * (g * (24f + 55f * x));
                        TgMag(new Vector3(q.X, q.Y, Mathf.Max(2.2f, 28f - 470f * x * x)), s.DropWay, fallen < 0.24f ? 500f * fallen : 96f, gone, glow);
                    }
                    if (s.Clip == 3 && at > 0.47f && at < TgCatch)
                    {
                        float up = OaS(at, 0.47f, TgToss), fly = Mathf.Clamp01((at - TgToss) / (TgCatch - TgToss));
                        Vector3 w = at < TgToss ? new Vector3(16f + 14f * up, g * 12f, 14f + 22f * up) : new Vector3(30f - fly, g * (12f + 10f * fly), 36f - 9f * fly + 34f * Mathf.Sin(MathX.Pi * fly));
                        TgMag(TgArena(p, w), V2.FromAngle(p.Aim), 720f * fly, 1f, glow);
                    }
                    if (s.Clip == 3 && at >= TgCatch && at < TgCatch + 0.3f)  // (in it goes)
                    {
                        Vector3 w = TgArena(p, new Vector3(32f, g * 21f, 28f));
                        oaCol = OaGold;
                        EfBegin(new V2(w.x, w.y), w.z);
                        OaHit(w, p.Aim + g * 1.2f, 0.45f, (at - TgCatch) / Mathf.Max(0.2f, s.Rate), p.Id * 31 + g, glow);
                        EfEnd();
                    }
                }
                if (!glow && now >= s.DustT && now - s.DustT < 0.6f)
                {
                    EfBegin(s.Dust, 6f);
                    TgKickUp(s.Dust, s.DustR, now - s.DustT, p.Id * 17);
                    EfEnd();
                }
            }
            foreach (var fx in game.Effects)
                if (fx.Kind == FxKind.TwinBlast && fx.T < fx.Dur)
                {
                    EfBegin(fx.Pos, 8f);
                    TgBoom(fx.Pos, 5f, fx.Radius, fx.T, (int)Mathf.Abs(fx.Pos.X * 7f + fx.Pos.Y * 13f) % 9973, glow);
                    EfEnd();
                }
        }

        static Vector3 TgArena(Player p, Vector3 px)
        {
            KtAxes(p.Aim, out V2 dir, out V2 side);
            return new Vector3(p.Disp.X + dir.X * px.x + side.X * px.y, p.Disp.Y + dir.Y * px.x + side.Y * px.y, Mathf.Max(1.5f, px.z));
        }

        /// The flash at a muzzle, `f` of it left, and its light on the floor.
        void TgMuzzle(Vector3 mz, Vector3 way, float f, float big, bool glow)
        {
            V2 c = new V2(mz.x, mz.y);
            EfBegin(c, mz.z);
            if (glow)
            {
                EfPuff(c, mz.z, 22f * big * f + 6f, TgHot.WithAlpha(0.75f * f));
                EfPuff(c, 2f, 34f * big, TgFire.WithAlpha(0.28f * f));
            }
            else
            {
                Rgba col = new Rgba(1f, 0.7f, 0.3f);
                Vector3 across = new Vector3(-way.y, way.x, 0f);
                EfBar(mz, mz + way * (24f * big), 7f * big * f + 1f, 0.5f, TgPale, col.WithAlpha(0.4f));
                for (int k = -1; k <= 1; k += 2)
                {
                    EfBar(mz, mz + (way * 0.55f + across * (0.7f * k)) * (15f * big), 4f * big * f, 0.4f, TgPale.WithAlpha(f), col.WithAlpha(0.2f));
                    EfBar(mz, mz + (way * 0.5f + Vector3.forward * (0.6f * k)) * (12f * big), 3.4f * big * f, 0.4f, TgPale.WithAlpha(f), col.WithAlpha(0.2f));
                }
                EfPuff(c, mz.z, 6.5f * big * f, TgPale.WithAlpha(f));
            }
            EfEnd();
        }

        /// A magazine at `w`, turned `over` degrees end over end.
        void TgMag(Vector3 w, V2 dir, float over, float a, bool glow)
        {
            V2 c = new V2(w.x, w.y);
            float g = over * Mathf.Deg2Rad;
            Vector3 up = new Vector3(-dir.X * Mathf.Sin(g), -dir.Y * Mathf.Sin(g), Mathf.Cos(g));
            EfBegin(c, w.z);
            if (glow)
                EfPuff(c, w.z, 6f, TgBrass.WithAlpha(0.3f * a));
            else
            {
                EfBar(w - up * 5f, w + up * 5f, 5.4f, 5.4f, TgInk.WithAlpha(a), TgInk.WithAlpha(a));
                EfBar(w - up * 4.2f, w + up * 4.2f, 3.8f, 3.8f, new Rgba(0.34f, 0.37f, 0.43f, a), new Rgba(0.5f, 0.54f, 0.62f, a));
                EfBar(w + up * 2.8f, w + up * 4.6f, 3f, 2.4f, TgBrass.WithAlpha(a), TgPale.Mix(TgBrass, 0.5f).WithAlpha(a));
            }
            EfEnd();
        }

        /// Dust off the floor in a ring.
        void TgKickUp(V2 c, float r, float a, int seed)
        {
            float v = a / 0.6f;
            for (int i = 0; i < 8; i++)
                EfPuff(c + V2.FromAngle(i * MathX.Tau / 8f + 0.5f * EfNoise(seed + i)) * (r * (0.3f + 0.9f * KnUp(v))), 4f + 10f * v, r * (0.22f + 0.3f * v), TgDust.WithAlpha(0.34f * (1f - v)));
        }

        /// The tubes gone off into the floor: a white ball, fire rolling out of it, splinters, smoke, a wave and a scorch.
        void TgBoom(V2 c, float z, float r, float a, int seed, bool glow)
        {
            float u = a / 0.34f, grow = KnUp(u), fade = Mathf.Clamp01(1f - u);
            if (glow)
            {
                if (u < 1f) { EfPuff(c, z, r * (0.45f + 0.35f * grow), TgHot.WithAlpha(0.85f * fade)); EfPuff(c, 3f, r * 0.9f, TgFire.WithAlpha(0.4f * fade)); }
                return;
            }
            float cool = Mathf.Clamp01(1f - (a - 0.7f) / 0.7f);
            EfDown(); Circle(c, r * 0.42f * KnUp(a / 0.08f), TgInk.WithAlpha(0.6f * cool), 28); EfUp();
            for (int i = 0; i < 16; i++)  // smoke
            {
                float v = Mathf.Clamp01((a - 0.06f) / 0.95f), g = i * 2.4f, h = EfNoise(seed + i * 3);
                if (v > 0f && v < 1f)
                    EfPuff(c + V2.FromAngle(g) * (r * (0.16f + 0.42f * Mathf.Abs(EfNoise(seed + i * 7))) * KnUp(v)), Mathf.Max(6f, z + r * 0.3f * h * KnUp(v) + 26f * v), r * (0.12f + 0.15f * v), new Rgba(0.3f, 0.28f, 0.3f, 0.5f * (1f - v)));
            }
            if (u >= 1f)
                return;
            EfWave(c, r * grow, 26f * fade + 4f, TgHot.WithAlpha(0.9f * fade)); EfWave(c, r * grow * 0.95f, 12f * fade + 3f, TgPale.WithAlpha(fade));
            for (int i = 0; i < 26; i++)
            {
                float g = i * 2.4f + 0.6f, h = EfNoise(seed + i * 9);
                EfPuff(c + V2.FromAngle(g) * (r * 0.42f * grow * (0.6f + 0.4f * Mathf.Abs(h))), Mathf.Max(5f, z + r * 0.34f * h * grow), r * (0.13f + 0.07f * Mathf.Abs(EfNoise(seed + i * 17)) - 0.07f * u), (i % 3 == 0 ? TgPale : i % 3 == 1 ? TgHot : TgFire).WithAlpha(0.95f * fade));
            }
            EfPuff(c, Mathf.Max(6f, z), r * 0.3f * Mathf.Clamp01(1f - 2.2f * u), TgPale.WithAlpha(1f));
            for (int i = 0; i < 18; i++)
            {
                float g = i * 2.4f, l0 = r * (0.25f + 0.75f * grow);
                Vector3 d = new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0.2f + 0.7f * Mathf.Abs(EfNoise(seed + i * 13))).normalized, o = new Vector3(c.X, c.Y, z);
                EfBar(o + d * l0, o + d * (l0 + r * 0.22f * fade), 3.6f * fade, 0.4f, TgPale.WithAlpha(fade), TgHot.WithAlpha(fade));
            }
        }
    }
}
