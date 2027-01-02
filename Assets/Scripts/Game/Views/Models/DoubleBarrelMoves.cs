using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Double Barrel with the whole body, in the 3D view (rules: Core/DoubleBarrel.cs, Core/BothBarrels.cs; what was picked: Docs/DoubleBarrelRework.md).
    ///   - The moves are KatanaMoves.cs's pose clips (DqClips): the guard, side on with the stock in the shoulder; the reload, by how far through it is (0 to 1):
    ///     broken open, the hulls out, two from the belt, flicked shut with one hand at DbSnapAt; Both Barrels, by its own seconds: planted, off, thrown back.
    ///   - What it fires kicks it (DqKick): a barrel as its pellets appear (DqShoot, from DoubleBarrelLook.cs), both with FxKind.BothBarrels.
    ///   - DqDraw, in both passes: the flashes and smoke, the hulls, the shells in its fingers, the snap (gold when timed), the dragon's breath, the great blast.
    ///   - DrawDoubleBarrelMarks: your own ring closing on the snap, and Both Barrels cooling down behind you.
    /// The view from above (retired) keeps DoubleBarrelLook.cs.
    public partial class ArenaApp
    {
        const string DqH0 = "13.5 7 29.5", DqL0 = "20 -6 28", DqR0 = "-7 7 0", DqF0 = "7 -5 0";
        const float DqEject = 0.17f, DqHoldFrom = 0.32f, DqHoldTo = 0.55f, DqOpenFrom = 0.09f;  // of the reload: the hulls out, the new ones in its fingers, the gun breaking open
        static readonly string[] DqClips =
        {
            "h 0 " + DqH0 + "|b 0 0 0|g 0 1|l 0 " + DqL0 + "|w 0 38|c 0 1|n 0 4|R 0 " + DqR0 + "|L 0 " + DqF0,
            "h 0 " + DqH0 + ",.08 " + DqH0 + ",.18 9 10 23,.55 9 10 23,.64 7 15 18,.74 15 8 35,.86 " + DqH0 + "|b 0 0 0,.08 0 0,.18 -14 -16,.55 -14 -18,.64 16 -34,.74 -4 30,.86 0 0|g 0 1,.24 1,.32 0,.74 0,.86 1"
                + "|l 0 " + DqL0 + ",.14 20 -6 26,.24 18 0 20,.32 -1 -13 19,.48 17 3 30,.55 16 6 25,.64 6 -15 24,.74 0 -20 21,.86 " + DqL0 + "|w 0 38,.08 38,.18 28,.32 22,.55 30,.64 58,.74 26,.86 38"
                + "|c 0 1,.08 1,.18 3,.55 3,.64 6,.74 0,.86 2,1 1|n 0 4,.08 4,.18 14,.55 16,.64 18,.74 -8,.86 8,1 4|R 0 " + DqR0 + "|L 0 " + DqF0,
            "h 0 " + DqH0 + ",.11 3 13 22,.2 3 13 22,.25 2 13 34,.4 4 12 31,.62 6 11 26|b 0 0 0,.2 0 0,.25 0 50,.4 0 34,.62 0 6|g 0 1|l 0 " + DqL0 + "|w 0 38,.11 52,.2 52,.25 60,.4 46,.62 40"
                + "|c 0 1,.11 8,.2 8,.25 4,.4 11,.62 8|n 0 4,.11 18,.2 18,.25 -24,.4 20,.62 20|R 0 " + DqR0 + ",.11 -13 10 0,.25 -13 10 0,.4 -15 11 0|L 0 " + DqF0 + ",.11 15 -8 0,.25 13 -8 0,.4 16 -9 0",
        };
        static readonly KtClip[] dqClips = new KtClip[DqClips.Length];
        static KtClip DqClip(int i) => dqClips[i] ?? (dqClips[i] = new KtClip(DqClips[i]));

        static readonly Rgba DqShellRed = new Rgba(0.86f, 0.2f, 0.14f), DqSmoke = new Rgba(0.5f, 0.49f, 0.52f);

        // --- A player's pose now -----------------------------------------------------------------------------------------------

        struct DqBlast { public float T, Size, Kick; public int Bar; public Vector3 Muzzle, Way; }  // Bar: 0 left, 1 right, 2 both
        struct DqPuff { public float T, R; public V2 At; }

        sealed class DqState
        {
            public readonly KtBody K = new KtBody { Loose = 1f, Walks = true, Legs = 99f };
            public readonly float[] Base = new float[KtN];           // the pose without what it has just fired
            public int Clip, Hot;
            public float At, Move, Clock = -9f, Open;                // when it took this clip up; how far into it; the barrels broken open, radians
            public readonly List<DqBlast> Blasts = new List<DqBlast>();
            public readonly List<DqPuff> Dust = new List<DqPuff>();
            public float HullT = -9f; public Vector3 HullAt, HullWay;
            public float SnapT = -9f; public bool Gold; public Vector3 SnapAt;
        }
        readonly Dictionary<int, DqState> dqStates = new Dictionary<int, DqState>();

        bool DqOn(Player p) => WpReady && DqHas(p);

        /// Its body is this file's: also asked while the effects catch up (DqShoot), before the 3D pass begins and WpReady is true.
        bool DqHas(Player p) => In3D && msOn && HeroBlender && p != null && p.Weapon != null && p.Weapon.Id == WeaponId.DoubleBarrel && !p.Downed && !IsChicken(p) && !Game.FoamOn(p) && !Game.RocketOn(p) && !Game.TankOn(p);

        /// How far into Both Barrels `p` is, s; under 0: not in it. (Your own starts as you press, before the host has heard.)
        float DqBoth(Player p) => PwLone ? -1f : p.Id == game.MyId ? game.DbBothNow : p.DbAlt > 0f ? Game.DbBothTime - p.DbAlt : -1f;

        /// How far through its reload, 0 to 1; under 0: not in one. (Your own ends as you snap it.)
        float DqLoading(Player p) => PwLone ? -1f : p.Id == game.MyId ? (game.DbTry == Game.DbSnapped ? -1f : game.DbSeen) : Game.DbReloadU(p);

        static void DqGo(DqState s, int clip, float now)
        {
            System.Array.Copy(s.Base, s.K.From, KtN);
            s.Clip = clip; s.At = now; s.Move = 0f;
            s.K.At = now; s.K.Stepped = true;
        }

        DqState DqOf(Player p)
        {
            int key = unchecked(p.Id + pwSalt);
            if (!dqStates.TryGetValue(key, out var s))
                dqStates[key] = s = new DqState();
            float now = KtClock;
            if (now == s.Clock)
                return s;
            var b = s.K;
            b.Weapon = p.Weapon.Id;
            float dt = Mathf.Clamp(now - s.Clock, 0f, 0.05f), both = DqBoth(p), load = DqLoading(p), secs = PwLone ? 1f : Game.DbReloadSecs(p), was = s.Move;
            if (now - s.Clock > 0.3f || now < s.Clock)  // (out of sight till now)
            {
                s.Blasts.Clear(); s.Dust.Clear(); s.HullT = s.SnapT = -9f; s.Hot = p.DbHot; s.Open = 0f;
                DqGo(s, 0, now - 9f);
                was = 2f;
            }
            int wasClip = s.Clip;
            if (both >= 0f)
            {
                if (s.Clip != 2)
                    DqGo(s, 2, now);
                s.Move = Mathf.Abs(both - s.Move - dt) > 0.1f ? both : s.Move + dt;
            }
            else if (s.Clip == 2 && load < 0f && s.Move > 0.4f && s.Move < Game.DbBothTime + 0.15f)
                s.Move += dt;  // (the reload is on its way)
            else if (load >= 0f)
            {
                if (s.Clip != 1 || load < s.Move - 0.4f)
                {
                    DqGo(s, 1, now);
                    s.Move = load;
                }
                else  // it runs on by itself between snapshots
                    s.Move = Mathf.Abs(load - s.Move) > 0.2f ? load : Mathf.Min(1f, s.Move + dt / secs + (load - s.Move) * Mathf.Min(1f, 6f * dt));
            }
            else if (s.Clip != 0)
                DqGo(s, 0, now);
            bool snapped = p.DbHot > s.Hot || !PwLone && p.Id == game.MyId && game.DbTry == Game.DbSnapped && now - s.SnapT > 0.6f;
            s.Hot = p.DbHot;
            float open = s.Clip == 1 ? 0.8f * OaS(s.Move, DqOpenFrom, DqEject) * (1f - OaS(s.Move, Game.DbSnapAt - 0.07f, Game.DbSnapAt)) : 0f;
            s.Open = Mathf.MoveTowards(s.Open, open, dt * 20f);
            b.LegsOn = Mathf.MoveTowards(b.LegsOn, s.Clip == 2 ? 1f : 0.6f, dt / 0.08f);
            b.Walks = s.Clip != 2; b.Loose = s.Clip == 2 ? 0f : 0.6f;
            s.Blasts.RemoveAll(f => now - f.T > 1.4f || f.T > now);
            s.Dust.RemoveAll(f => now - f.T > 0.6f || f.T > now);
            DqShown(s, now);
            float u = p.Def.BodyR / 18f * MsHeroU;
            if (s.Clip == 1 && s.Move >= DqEject && s.Move < 0.5f && (wasClip != 1 || was < DqEject))
            {
                DqGun(s, now, u, out var at, out var way, out var up);
                s.HullT = now;
                s.HullAt = TgArena(p, TgPx(b.Now, DqPart(at, way, up, 7f, 0f, 3f), u));
                s.HullWay = (TgArena(p, TgPx(b.Now, DqPart(at, way, up, 3f, 0f, 3f), u)) - s.HullAt).normalized;
            }
            if (snapped || s.Clip == 1 && wasClip == 1 && s.Move >= Game.DbSnapAt && was < Game.DbSnapAt && now - s.SnapT > 0.2f)
            {
                DqGun(s, now, u, out var at, out var way, out var up);
                if (!(s.Gold && now - s.SnapT < 0.6f))  // (yours showed as you pressed; the host's word follows)
                {
                    s.SnapT = now; s.Gold = snapped;
                    if (!PwLone && p == game.Me)
                        DbShut(snapped);  // ClipFeel.cs
                    s.SnapAt = TgArena(p, TgPx(b.Now, DqPart(at, way, up, 6f, 0f, 3f), u));
                }
            }
            if (s.Clip == 2 && s.Move >= Game.DbBothWind && s.Move < Game.DbBothWind + 0.36f && (s.Dust.Count == 0 || now - s.Dust[s.Dust.Count - 1].T > 0.07f))
            {
                s.Dust.Add(new DqPuff { T = now, R = 24f, At = p.Disp + V2.FromAngle(p.Aim).Orthogonal() * (s.Dust.Count % 2 == 0 ? 7f : -7f) });
                if (!PwLone && p == game.Me)
                    Rattle(1f);  // (the slide)
            }
            s.Clock = b.Clock = now; b.Disp = p.Disp; b.Aim = p.Aim;
            return s;
        }

        /// How hard what it has just fired throws it back now.
        static float DqKick(DqState s, float now)
        {
            float k = 0f;
            foreach (var f in s.Blasts)
            {
                float a = now - f.T;
                if (a >= 0f && a < 0.6f)
                    k += f.Kick * (a < 0.02f ? a / 0.02f : Mathf.Exp((0.02f - a) * 9f));
            }
            return Mathf.Min(k, 2f);
        }

        /// The body at `t`: the move's, out of the last pose, thrown back.
        static void DqShown(DqState s, float t)
        {
            var clip = DqClip(s.Clip);
            float into = KtSoft((t - s.At) / (s.Clip == 0 ? 0.07f : 0.06f)), calm = Mathf.Sin(t * 2.4f), kick = DqKick(s, t);
            var v = s.K.Now;
            for (int k = 0; k < KtN; k++)
                v[k] = s.Base[k] = Mathf.Lerp(s.K.From[k], clip.At(k, s.Move, 0f), into);
            v[KtHand + 2] += 0.4f * calm; v[KtLeft + 2] += 0.4f * calm; v[KtCrouch] += 0.35f * calm + 1.4f * kick;
            v[KtTwist] += 11f * kick; v[KtLean] -= 11f * kick;
        }

        /// The gun, in the figure's frame: its grip and the way it points, kicked up about its butt.
        static void DqGun(DqState s, float now, float u, out Vector3 at, out Vector3 way, out Vector3 up)
        {
            var v = s.K.Now;
            at = KtV(v, KtHand); way = KtWay(v[KtBlade], v[KtBlade + 1]);
            float kick = DqKick(s, now);
            Vector3 side = Vector3.Cross(Vector3.forward, way);
            side = side.sqrMagnitude < 0.02f ? Vector3.up : side.normalized;
            up = Vector3.Cross(way, side);
            Vector3 to = (way + up * (0.36f * kick)).normalized;
            at += (to - way) * (12.8f * SdK) - way * (4.6f * kick);
            way = to; up = Vector3.Cross(way, side);
        }

        static Vector3 DqPart(Vector3 at, Vector3 way, Vector3 up, float x, float y, float z) => at + (way * x + Vector3.Cross(up, way) * y + up * z) * SdK;

        /// Barrel `bar` (2: both) has just gone off: it kicks and flashes. False: this isn't the one drawing it.
        bool DqShoot(Player p, int bar, float size, float kick)
        {
            if (!DqHas(p))
                return false;
            var s = DqOf(p);
            float u = p.Def.BodyR / 18f * MsHeroU;
            DqGun(s, KtClock, u, out var at, out var way, out var up);
            V2 dir = V2.FromAngle(p.Aim);
            s.Blasts.Add(new DqBlast { T = KtClock, Bar = bar, Size = size, Kick = kick, Way = new Vector3(dir.X, dir.Y, 0f),
                Muzzle = TgArena(p, TgPx(s.K.Now, DqPart(at, way, up, 24.5f, bar == 2 ? 0f : bar == 0 ? -1.3f : 1.3f, 2.4f), u)) });
            return true;
        }

        /// Juice's new-effects pass: Both Barrels has just gone off; your own holds, shakes and blurs the picture (LaunchBlur.cs).
        void OnBothBarrels(Effect fx)
        {
            int id = (int)fx.Radius;
            if (game.Players.TryGetValue(id, out var p))
                DqShoot(p, 2, 2.2f, 1.8f);
            if (id != game.MyId || game.Me == null)
                return;
            DbBlast(V2.FromAngle(game.Me.Aim), 1.8f);  // ClipFeel.cs
            ScreenBlur(V2.FromAngle(game.Me.Aim), TwinBlastBlurPx, TwinBlastBlurTime);
        }

        // --- The figure ----------------------------------------------------------------------------------------------------------

        /// The whole Soldier: the figure in its pose, both hands on the gun or one (PvSoldier3D).
        bool DqSoldier(Player p, float r, float t, Rgba col)
        {
            EngFrame(p.Disp, p.Aim, r, t, col.A, p.Flash > 0f ? 0.85f : 0f);
            if (!PvModelBegin(mO))
                return false;
            float unit = mU, u = p.Def.BodyR / 18f * MsHeroU;
            MsBeginHere(unit * M3Scale, MsHeroEdge(p.Def.Color));
            HeroLean(p);
            msCast = true;
            var s = DqOf(p);
            var v = s.K.Now;
            int role = Mathf.Min((int)p.Role, 2);
            DqGun(s, KtClock, u, out var at, out var way, out var up);
            float hold = Mathf.Clamp01(v[KtGrip]), c = Mathf.Cos(s.Open), n = Mathf.Sin(s.Open);
            var body = WpBodyOf(p.Id);
            Vector3 lh = KtV(v, KtLeft);
            if (body.R.sqrMagnitude > 1f)  // (no further than the arms go)
            {
                at = body.R + Vector3.ClampMagnitude(at - body.R, 27f);
                lh = body.L + Vector3.ClampMagnitude(lh - body.L, 27f);
                lh = Vector3.Lerp(lh, WpReach(body.L, DqPart(at, way, up, 6.2f + 5.8f * c, 0f, -5.8f * n), (way * c - up * n).normalized), hold);
            }
            Vector3 free = Vector3.zero;
            float acting = s.Clip == 2 ? 0f : SdGesture(p, false, at / SdK, lh / SdK, 0f, out free, out _);  // (its free hand throws and calls: SoldierPose3D.cs)
            if (acting > 0f)
            {
                if (sdMoveNow != null)
                    SdOwnTurn(v[KtTwist] * Mathf.Deg2Rad, acting);
                lh = Vector3.Lerp(lh, free * SdK, acting);
                hold *= 1f - acting;
            }
            mU = unit * MsHeroU;
            heroRodR = way; heroRodL = Vector3.Lerp(new Vector3(0.2f, 0f, 1f), way, hold).normalized; heroTwist = float.NaN; heroBrace = 0f; heroElbowR = Vector3.zero;
            HaGun(body, hold, ref at, ref lh);  // (nor in its own body: HeroArms.cs)
            MsHero(p, role, at, lh, true, true, t);
            heroRodL = heroRodR = Vector3.right;
            if (sdOn)
                SdHeld(p);
            sdOn = false; sdMoveNow = null;
            mU = unit * MsHeroU;
            msGloss = 0.7f; m3Bias = 0f;
            if (s.Open > 0.01f)
            {
                sdOpen = s.Open; bmWarp = sdHinge ?? (sdHinge = SdHinge); bmWarpWay = sdHingeWay ?? (sdHingeWay = SdHingeWay);
                GnBowPart("DoubleBarrel", at, way, up, SdK, 1f);
                bmWarpWay = null; sdOpen = 0f;
            }
            else
                OaPart("DoubleBarrel", at, way, up, SdK, 1f);
            for (int g = 0; g < 2; g++)
            {
                Vector3 tip = TgArena(p, TgPx(v, DqPart(at, way, up, 24.5f, g == 0 ? -1.3f : 1.3f, 2.4f), u));
                MarkGunTip(p, g, tip);
            }
            msCast = false;
            MsEnd(MsHeroKey(p.Id, 0), p.Aim, Time.frameCount);
            PvModelEnd();
            return true;
        }

        // --- What it throws about ------------------------------------------------------------------------------------------------

        /// KtTrails: everything of the Double Barrel's in the air; `glow`: the additive pass.
        void DqDraw(bool glow)
        {
            foreach (var p in game.Players.Values)
            {
                if (!DqOn(p))
                    continue;
                var s = DqOf(p);
                float u = p.Def.BodyR / 18f * MsHeroU, now = KtClock;
                foreach (var f in s.Blasts)
                    DqFlash(f, now - f.T, p.Id * 31 + (int)(f.T * 60f) % 9973, glow);
                DqGun(s, now, u, out var at, out var way, out var up);
                if (p.DbHot > 0)  // the fire waiting in the barrels
                    for (int g = 0; g < 2; g++)
                        if (g == 0 ? p.DbHot > 1 : true)
                        {
                            Vector3 q = TgArena(p, TgPx(s.K.Now, DqPart(at, way, up, 25f, g == 0 ? -1.3f : 1.3f, 2.4f), u));
                            V2 c = new V2(q.x, q.y); float lick = 0.7f + 0.3f * EfNoise((int)(now * 24f) + g * 7);
                            EfBegin(c, q.z);
                            if (glow) EfPuff(c, q.z, 11f * lick, TgFire.WithAlpha(0.6f));
                            else EfBar(q, q + new Vector3(0f, 0f, 8f * lick), 3.4f * lick, 0.4f, TgHot, TgFire.WithAlpha(0.2f));
                            EfEnd();
                        }
                if (!glow && s.Clip == 1 && s.Move >= DqHoldFrom && s.Move < DqHoldTo)  // the two in its fingers
                    for (int k = -1; k <= 1; k += 2)
                    {
                        Vector3 q = TgArena(p, TgPx(s.K.Now, KtV(s.K.Now, KtLeft) + new Vector3(2.6f, 1.6f * k, 1.6f), u));
                        V2 dir = V2.FromAngle(p.Aim);
                        EfBegin(new V2(q.x, q.y), q.z);
                        DqShell(q, new Vector3(dir.X * 0.8f, dir.Y * 0.8f, -0.6f), 1f, false);
                        EfEnd();
                    }
                if (!glow)
                    DqHulls(s, now - s.HullT);
                if (now >= s.SnapT)
                    DqSnap(s.SnapAt, s.Gold ? 1.1f : 0.5f, now - s.SnapT, s.Gold, glow);
                if (!glow)
                    foreach (var d in s.Dust)
                    {
                        EfBegin(d.At, 6f);
                        TgKickUp(d.At, d.R, now - d.T, p.Id * 17 + (int)(d.T * 60f) % 997);
                        EfEnd();
                    }
            }
            foreach (var fx in game.Effects)
            {
                if (fx.Kind != FxKind.DragonBreath && fx.Kind != FxKind.BothBarrels || fx.T >= fx.Dur)
                    continue;
                V2 to = fx.Pos2 - fx.Pos;
                int seed = (int)Mathf.Abs(fx.Pos.X * 7f + fx.Pos.Y * 13f) % 9973;
                if (fx.Kind == FxKind.DragonBreath)
                    DqBreath(fx.Pos, to.Normalized(), to.Length, 0.22f, fx.T, seed, glow);
                else
                    DqBoom(fx.Pos, to.Normalized(), to.Length, fx.T, seed, glow);
            }
        }

        const float DqGunZ = 21f;  // px up: a barrel at the shoulder or the hip

        /// A barrel (or both) going off: the flash, its light on the floor, sparks, the smoke rolling out after.
        void DqFlash(DqBlast s, float a, int seed, bool glow)
        {
            Vector3 mz = s.Muzzle, w = s.Way, o = new Vector3(-w.y, w.x, 0f), up = Vector3.forward;
            V2 c = new V2(mz.x, mz.y);
            float big = s.Size;
            const float flash = 0.075f;
            Rgba col = new Rgba(1f, 0.76f, 0.38f);
            EfBegin(c, mz.z);
            if (a < flash)
            {
                float f = 1f - a / flash;
                if (glow)
                {
                    EfPuff(c, mz.z, 34f * big * f + 8f, TgHot.WithAlpha(0.8f * f)); EfPuff(c, 2f, 62f * big, TgFire.WithAlpha(0.32f * f));
                }
                else
                {
                    for (int b = s.Bar == 2 ? -1 : 0; b <= (s.Bar == 2 ? 1 : 0); b += 2)
                    {
                        Vector3 q = mz + o * (3f * b);
                        EfBar(q, q + (w + o * (0.16f * b)).normalized * (44f * big), 12f * big * f + 1f, 0.6f, TgPale, col.WithAlpha(0.4f));
                    }
                    for (int k = 0; k < 7; k++)
                    {
                        float g = k * MathX.Tau / 7f + seed;
                        Vector3 e = (w * 0.75f + (o * Mathf.Cos(g) + up * Mathf.Sin(g)) * 0.62f).normalized;
                        EfBar(mz, mz + e * ((22f + 8f * EfNoise(seed + k)) * big), 6.5f * big * f, 0.5f, TgPale.WithAlpha(f), col.WithAlpha(0.2f));
                    }
                    EfPuff(c, mz.z, 9f * big * f, TgPale.WithAlpha(f));
                }
            }
            if (!glow)
            {
                for (int i = 0; i < 9; i++)  // the smoke
                {
                    float life = 0.6f + 0.3f * Mathf.Abs(EfNoise(seed + i * 29)), v = (a - 0.02f) / life;
                    if (v <= 0f || v >= 1f)
                        continue;
                    Vector3 q = mz + w * ((10f + 46f * Mathf.Abs(EfNoise(seed + i * 31))) * big * KnUp(v)) + o * (13f * big * EfNoise(seed + i * 37) * KnUp(v));
                    EfPuff(new V2(q.x, q.y), Mathf.Max(4f, q.z + 16f * v), (4f + 11f * KnUp(v)) * (0.7f + 0.3f * big), DqSmoke.WithAlpha(0.3f * (1f - v)));
                }
                float sp = a / 0.3f;
                for (int i = 0; i < 12 && sp < 1f; i++)  // the sparks
                {
                    Vector3 d = (w + o * (EfNoise(seed + i * 41) * 0.6f) + up * (0.35f * EfNoise(seed + i * 43) + 0.15f)).normalized, q = mz + d * ((30f + 60f * Mathf.Abs(EfNoise(seed + i * 47))) * big * KnUp(sp));
                    q.z -= 30f * sp * sp;
                    if (q.z > 1.5f)
                        EfBar(q, q - d * (9f * (1f - sp)), 1.8f * (1f - sp), 0.3f, TgPale.WithAlpha(1f - sp), TgFire.WithAlpha(0f));
                }
            }
            EfEnd();
        }

        /// Dragon's breath: fire all the way out from `at`, `half` wide.
        void DqBreath(V2 at, V2 dir, float far, float half, float a, int seed, bool glow)
        {
            V2 side = dir.Orthogonal();
            EfBegin(at, DqGunZ);
            for (int i = 0; i < 34; i++)
            {
                float born = 0.12f * i / 34f, v = (a - born) / 0.3f;
                if (v <= 0f || v >= 1f)
                    continue;
                V2 run = dir + side * (EfNoise(seed + i * 17) * half * 1.1f), e = at + run * (far * KnUp(v) * (0.75f + 0.25f * EfNoise(seed + i * 19)));
                float z = DqGunZ + 9f * v * v + 4f * EfNoise(seed + i * 23) * v, r = (4f + 13f * v) * (1f - 0.35f * v);
                if (glow)
                {
                    if (i % 3 == 0)
                        EfPuff(e, z, r * 1.6f, TgFire.WithAlpha(0.42f * (1f - v)));
                    continue;
                }
                Vector3 q = new Vector3(e.X, e.Y, z), w = new Vector3(run.X, run.Y, 0f).normalized;
                Rgba hue = (v < 0.25f ? TgPale : v < 0.55f ? TgHot : TgFire).WithAlpha(0.9f * (1f - v));
                EfBar(q + w * (r * 0.5f), q - w * (r * 2.6f), r * 1.05f, 0.6f, hue, TgFire.WithAlpha(0f));
                EfBar(q + w * (r * 0.5f), q + w * (r * 1.7f), r * 1.05f, 0.4f, hue, hue);  // (to a point at both ends)
                if (i % 2 == 0)
                    EfPuff(e, z, r * 0.6f, hue);
            }
            EfEnd();
        }

        /// Both Barrels: a fireball at the muzzles, a wave, and the shot fanning out to the end of its cone.
        void DqBoom(V2 at, V2 dir, float far, float a, int seed, bool glow)
        {
            V2 side = dir.Orthogonal(), c = at + dir * 40f;
            EfBegin(at, DqGunZ);
            const int pellets = 26;
            float wide = Mathf.Tan(Game.DbBothHalf);
            for (int i = 0; i < pellets; i++)
            {
                V2 d = (dir + side * (((i + 0.5f) / pellets * 2f - 1f + 0.06f * EfNoise(seed + i * 3)) * wide)).Normalized();
                float reach = far * (0.92f + 0.08f * EfNoise(seed + i * 11)), sp = 1300f * (1f + 0.08f * EfNoise(seed + i * 13)), head = Mathf.Min(reach, a * sp), tail = Mathf.Max(0f, a * sp - 58f);
                if (tail >= reach)
                    continue;
                float dim = 1f - 0.6f * head / reach, drop = 0.35f * EfNoise(seed + i * 7 + 2) * 0.2f;
                V2 h = at + d * head, b = at + d * tail;
                if (glow)
                {
                    EfPuff(h, DqGunZ, 9f * dim, TgFire.WithAlpha(0.45f * dim));
                    continue;
                }
                Vector3 h3 = new Vector3(h.X, h.Y, Mathf.Max(1.5f, DqGunZ + drop * head)), b3 = new Vector3(b.X, b.Y, Mathf.Max(1.5f, DqGunZ + drop * tail));
                EfBar(h3, b3, 3.8f, 0.5f, TgHot.WithAlpha(0.95f * dim), TgHot.WithAlpha(0f));
                EfBar(h3, Vector3.Lerp(b3, h3, 0.5f), 2.2f, 0.4f, TgPale.WithAlpha(dim), TgPale.WithAlpha(0f));
            }
            float u = a / 0.26f, grow = KnUp(u), fade = Mathf.Clamp01(1f - u);
            const float r = 46f;
            if (u < 1f)
            {
                if (glow)
                {
                    EfPuff(c, DqGunZ, r * (0.8f + 0.5f * grow), TgHot.WithAlpha(0.7f * fade)); EfPuff(c, 3f, r * 1.7f, TgFire.WithAlpha(0.4f * fade));
                }
                else
                {
                    EfWave(c, r * (0.6f + 1.5f * grow), 22f * fade + 3f, TgHot.WithAlpha(0.55f * fade));
                    for (int i = 0; i < 24; i++)
                    {
                        float g = i * 2.4f, h = EfNoise(seed + i * 9);
                        V2 q = c + (dir * (Mathf.Cos(g) * 1.35f) + side * Mathf.Sin(g)) * (r * 0.7f * grow * (0.5f + 0.5f * Mathf.Abs(h)));
                        EfPuff(q, Mathf.Max(5f, DqGunZ + r * 0.3f * h * grow), r * (0.24f - 0.12f * u), (i % 3 == 0 ? TgPale : i % 3 == 1 ? TgHot : TgFire).Mix(TgPale, Mathf.Clamp01(1f - 3f * u)).WithAlpha(0.85f * fade));  // (white-hot as it goes off)
                    }
                }
            }
            EfEnd();
        }

        void DqShell(Vector3 at, Vector3 along, float a, bool spent)
        {
            const float k = 1.15f;
            along = along.normalized;
            Rgba red = (spent ? DqShellRed.Mix(new Rgba(0.2f, 0.05f, 0.05f), 0.35f) : DqShellRed).WithAlpha(a);
            EfBar(at - along * (3.6f * k), at + along * (3.8f * k), 3.6f * k, 3.6f * k, red, red);
            EfBar(at + along * (1.6f * k), at + along * (4f * k), 4f * k, 4f * k, TgBrass.WithAlpha(a), TgPale.Mix(TgBrass, 0.4f).WithAlpha(a));
        }

        /// The two spent hulls, out of the breech and over the shoulder, smoking, then on the floor.
        void DqHulls(DqState st, float a)
        {
            if (a < 0f || a > 1.1f)
                return;
            Vector3 way = st.HullWay, side = Vector3.Cross(Vector3.forward, way).normalized, from = st.HullAt;
            for (int s = -1; s <= 1; s += 2)
            {
                float rise = 120f + 18f * s, z = from.z + rise * a - 400f * a * a, on = a;
                bool down = z < 2f;
                if (down)
                {
                    z = 2f;
                    on = (rise + Mathf.Sqrt(rise * rise + 1600f * from.z)) / 800f;
                }
                float turn = on * (17f + 4f * s), gone = Mathf.Clamp01((1.1f - a) / 0.25f);
                Vector3 q = from + (way * 78f + side * (34f * s)) * on;
                q.z = z;
                EfBegin(new V2(q.x, q.y), q.z);
                DqShell(q, way * Mathf.Cos(turn) + (down ? side : Vector3.forward) * Mathf.Sin(turn), gone, true);
                for (int i = 1; i < 4; i++)
                {
                    float v = a - 0.05f * i;
                    if (v <= 0f || a >= 0.5f)
                        continue;
                    Vector3 e = from + (way * 78f + side * (34f * s)) * v;
                    EfPuff(new V2(e.x, e.y), Mathf.Max(3f, from.z + rise * v - 400f * v * v), 2.4f + i, DqSmoke.WithAlpha(0.3f - 0.07f * i));
                }
                EfEnd();
            }
        }

        /// The gun shut: a click of light; gold and a ring when it was timed.
        void DqSnap(Vector3 at, float k, float a, bool gold, bool glow)
        {
            float v = a / 0.28f, f = 1f - v;
            if (v >= 1f)
                return;
            V2 c = new V2(at.x, at.y);
            EfBegin(c, at.z);
            if (glow)
                EfPuff(c, at.z, 22f * k * f + 4f, (gold ? TgHot : TgPale).WithAlpha((gold ? 0.8f : 0.4f) * f));
            else
            {
                int n = gold ? 12 : 6;
                for (int i = 0; i < n; i++)
                {
                    float g = i * MathX.Tau / n + 0.3f;
                    Vector3 d = new Vector3(Mathf.Cos(g), Mathf.Sin(g) * 0.6f, Mathf.Sin(g)).normalized;
                    float l = (8f + 24f * KnUp(v)) * k;
                    EfBar(at + d * l, at + d * (l + 11f * f * k), 2.6f * f, 0.4f, TgPale.WithAlpha(f), TgHot.WithAlpha(f));
                }
                if (gold)
                {
                    float r = 30f * KnUp(v);
                    Vector3 was = at + new Vector3(r, 0f, 0f);  // (standing across the view)
                    for (int i = 1; i <= 28; i++)
                    {
                        float g = i * MathX.Tau / 28f;
                        Vector3 q = at + new Vector3(Mathf.Cos(g), 0f, Mathf.Sin(g)) * r;
                        EfBar(was, q, 3.4f * f, 3.4f * f, TgHot.WithAlpha(f), TgHot.WithAlpha(f));
                        was = q;
                    }
                }
            }
            EfEnd();
        }

        // --- Round you -----------------------------------------------------------------------------------------------------------

        const float DqRingFrom = 0.3f, DqRingOut = 34f;  // of the reload: your ring appears, this many px out

        /// Both Barrels behind you (a gem, or its ring filling as it cools down), and your own ring closing on the snap.
        void DrawDoubleBarrelMarks(Player p)
        {
            if (!fxOn || p.Downed)
                return;
            V2 at = p.Disp + V2.FromAngle(p.Aim + MathX.Pi) * 28f;
            if (p.DbAltCd > 0f)
            {
                IndGem(at, 3.2f, TgBrass.WithAlpha(0.15f));
                IndRing(at, 5.5f, 1.4f, default(Rgba), 1.4f, TgBrass.WithAlpha(0.75f), 1f - Mathf.Clamp01(p.DbAltCd / Game.DbBothCd), 16);
            }
            else
                IndGem(at, 4.2f, TgBrass.WithAlpha(0.95f));
            float u = game.DbSeen, r = p.Def.BodyR + 13f;
            if (p.Id != game.MyId || u < DqRingFrom || game.DbTry == Game.DbSnapped)
                return;
            Game.DbWindow(p, out float from, out float to);
            if (u > to)
                return;
            bool missed = game.DbTry == Game.DbMissed, now = !missed && u >= from;
            Rgba col = missed ? new Rgba(0.6f, 0.62f, 0.68f, 0.35f) : TgBrass.WithAlpha(now ? 1f : 0.35f + 0.4f * Mathf.Clamp01((u - DqRingFrom) / (from - DqRingFrom)));
            float near = 1f - Mathf.Clamp01((u - DqRingFrom) / (Game.DbSnapAt - DqRingFrom));
            IndRim(p.Disp, r, 2f, (missed ? col : TgBrass).WithAlpha(missed ? 0.25f : now ? 0.9f : 0.4f), 40, 3f);
            IndRim(p.Disp, r + DqRingOut * near, now ? 3.6f : 2.6f, col, 44, now ? 7f : 5f);
        }
    }
}
