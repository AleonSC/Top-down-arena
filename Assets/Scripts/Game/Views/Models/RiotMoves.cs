using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Riot Repeater with the whole body, in the 3D view (rules: Core/RiotRepeater.cs; what was picked: Docs/RiotRepeaterRework.md).
    ///   - The moves are KatanaMoves.cs's pose clips (RrBody: h b the gun's grip and the way it points, l the left hand when it's off the gun): the guard; Lever
    ///     Action, a shot, then the gun spun right round its lever and caught; Beanbag, the gun broken open under the arm, a fat shell out of the belt and pushed in,
    ///     feet set, the shot and the slide.
    ///   - While it fires the gun points along the aim (RrAim); each shot kicks it (RrFired, from TankGunLooks.cs RiotRepeaterShot).
    ///   - RrDraw, in both passes: the light and smoke at the muzzle (no flash: the tank guns have none), the spent case, the shell in the hand, the dust, and the rubber
    ///     balls and beanbags in flight.
    /// The view from above (retired) keeps TankGunLooks.cs.
    public partial class ArenaApp
    {
        const string RrH0 = "9.5 7.5 29", RrR0 = "-8 7 0", RrF0 = "7.5 -5 0", RrL0 = "12 -8 24";
        const float RrLeverEnd = 0.6f, RrBagShot = 0.8f, RrBagEnd = 2.1f;  // s into the clips: a Lever Action shot's whole turn; the Beanbag's shot, and the guard again
        const float RrShellFrom = 0.26f, RrShellIn = 0.47f;                // s into the Beanbag's: the shell in the left hand

        /// 0 the guard, 1 a Lever Action shot (from the moment it fires), 2 the Beanbag (from the press).
        static readonly string[] RrBody =
        {
            "h 0 " + RrH0 + "|b 0 0 0|g 0 1|l 0 " + RrL0 + "|w 0 34|c 0 1.5|n 0 5|R 0 " + RrR0 + "|L 0 " + RrF0,
            "h 0 " + RrH0 + ",.1 9 8 30,.2 17 14 29,.38 18 14 25,.5 " + RrH0 + "|b 0 0 0,.1 0 0,.2 6 -70,.36 6 -310,.46 0 -360|g 0 1,.06 1,.14 0,.42 0,.5 1|l 0 20 -3 27,.06 20 -3 27,.2 9 -16 23,.36 12 -13 24,.5 20 -3 27"
                + "|w 0 34,.24 2,.36 4,.5 34|c 0 1.5,.25 4,.5 1.5|n 0 7,.25 12,.5 5|R 0 " + RrR0 + "|L 0 " + RrF0 + ",.12 " + RrF0 + ",.24 11 -5 4,.34 13 -5 0,.6 " + RrF0,
            "h 0 " + RrH0 + ",.16 12 8 22,.5 12 8 22,.64 " + RrH0 + ",1.3 9 8 28,2.1 " + RrH0 + "|b 0 0 0,.16 -34 14,.42 -34 14,.47 -34 6,.62 0 0|g 0 1,.06 1,.12 0,.5 0,.62 1|l 0 " + RrL0 + ",.06 20 -3 25,.2 2 -11 17,.27 2 -11 17,.4 17 -1 34,.46 18 1 27,.62 21 -3 26"
                + "|w 0 34,.18 6,.44 10,.62 38,.8 38,1.2 34,2.1 34|c 0 1.5,.2 4,.62 4,.8 5,1.2 6,1.6 4,2.1 1.5|n 0 5,.2 13,.44 14,.62 12,.8 13,.92 -14,1.3 4,2.1 5|R 0 " + RrR0 + ",.5 -8 7 0,.64 -14 9 0,1.5 -14 9 0,1.75 -11 8 4,2.0 " + RrR0
                + "|L 0 " + RrF0 + ",.5 7.5 -5 0,.6 11 -6 5,.68 13 -6 0,1.6 13 -6 0,2.1 " + RrF0,
        };
        static readonly KtClip[] rrClips = new KtClip[RrBody.Length];
        static KtClip RrClip(int i) => rrClips[i] ?? (rrClips[i] = new KtClip(RrBody[i]));

        static readonly Rgba RrInk = new Rgba(0.03f, 0.03f, 0.05f), RrPale = new Rgba(1f, 0.98f, 0.92f), RrBrass = new Rgba(1f, 0.78f, 0.32f), RrRubber = new Rgba(1f, 0.52f, 0.16f), RrCanvas = new Rgba(0.86f, 0.74f, 0.5f);

        // --- A player's pose now -----------------------------------------------------------------------------------------------

        /// A shot it has just fired: where the muzzle and the breech were (the arena's px), and which way.
        struct RrShot { public float T, Late; public Vector3 Muzzle, Mount, Way; public V2 Dir; public bool Bag; public int Seed; }

        sealed class RrState
        {
            public readonly KtBody K = new KtBody { Loose = 1f, Walks = true, Legs = 99f };
            public int Clip;
            public float T, Rate = 1f, Clock = -9f, Bag;                 // s into the clip; how fast it plays; Player.BagT as last seen
            public readonly List<RrShot> Shots = new List<RrShot>();
            public V2 Dust; public float DustT = -9f, ShellAt = -9f;
            public Vector3 Tip; public bool Tipped;                      // the barrel's end while it's on its mark, px from its feet
        }
        readonly Dictionary<int, RrState> rrStates = new Dictionary<int, RrState>();

        bool RrOn(Player p) => WpReady && RrHas(p);

        /// Its body is this file's: also asked while the effects catch up (RrFired), before the 3D pass begins and WpReady is true.
        bool RrHas(Player p) => In3D && msOn && HeroBlender && p != null && p.Weapon != null && p.Weapon.Id == WeaponId.RiotRepeater && !p.Downed && !IsChicken(p) && !Game.FoamOn(p) && !Game.RocketOn(p) && !Game.TankOn(p);

        static void RrGo(RrState s, int clip, float from, float now)
        {
            System.Array.Copy(s.K.Now, s.K.From, KtN);
            foreach (int k in KtRound)
                s.K.From[k] -= 360f * Mathf.Round(s.K.From[k] / 360f);
            s.K.From[KtBlade + 1] -= 360f * Mathf.Round(s.K.From[KtBlade + 1] / 360f);  // (the gun has gone right round)
            s.Clip = clip; s.T = from; s.K.At = now; s.K.Stepped = clip > 0;
        }

        /// How far into the Beanbag's clip a player `left` s from its end is: it plays the loading a little quicker than it was made, to fire as the host does.
        static float RrBagAt(float left)
        {
            float e = Game.BagTime - left;
            return e < Game.BagLoad ? e * RrBagShot / Game.BagLoad : RrBagShot + e - Game.BagLoad;
        }

        RrState RrOf(Player p)
        {
            int key = unchecked(p.Id + pwSalt);
            if (!rrStates.TryGetValue(key, out var s))
                rrStates[key] = s = new RrState();
            float now = KtClock;
            if (now == s.Clock)
                return s;
            var b = s.K;
            b.Weapon = p.Weapon.Id;
            if (now - s.Clock > 0.3f || now < s.Clock)  // (out of sight till now)
            {
                s.Shots.Clear(); s.DustT = -9f; s.Bag = 0f; b.LegsOn = 0f;
                RrGo(s, 0, 0f, now - 9f);
                RrShown(s, now);
            }
            float dt = Mathf.Clamp(now - s.Clock, 0f, 0.1f), bag = PwLone ? 0f : p.BagT;
            s.T += dt * (s.Clip == 2 && s.T < RrBagShot ? RrBagShot / Game.BagLoad : s.Clip == 2 ? 1f : s.Rate);
            if (bag > 0f)
            {
                float at = RrBagAt(bag);
                if (s.Clip != 2 || bag > s.Bag + 0.3f)
                    RrGo(s, 2, at, now);
                else if (Mathf.Abs(s.T - at) > 0.12f)
                    s.T = at;
                if (p == game.Me && s.T >= RrShellIn && s.T < RrShellIn + 0.15f && now - s.ShellAt > 0.6f)
                {
                    s.ShellAt = now;
                    ClipBlow(0.02f, 2f);  // (the shell pushed home: ClipFeel.cs)
                }
            }
            else if (s.Clip == 2 && (s.Bag > Game.BagRest + 0.05f || s.T > RrBagEnd || p.Parrying || p.StunT > 0f) || s.Clip == 1 && (s.T > RrLeverEnd || p.Parrying || p.StunT > 0f))
                RrGo(s, 0, 0f, now);  // (over, or cut short)
            s.Bag = bag;
            b.Walks = s.Clip != 2 || s.T < 0.5f || s.T > 1.3f;
            b.LegsOn = Mathf.MoveTowards(b.LegsOn, s.Clip > 0 ? 1f : 0f, dt / 0.1f);
            b.Loose = 1f - b.LegsOn;
            s.Shots.RemoveAll(q => now - q.T > 1.3f || q.T > now);
            RrShown(s, now);
            s.Clock = b.Clock = now; b.Disp = p.Disp; b.Aim = p.Aim;
            return s;
        }

        static void RrShown(RrState s, float now)
        {
            var clip = RrClip(s.Clip);
            float into = KtSoft((now - s.K.At) / (s.Clip == 0 ? 0.2f : s.Clip == 1 ? 0.045f : 0.08f)), calm = Mathf.Sin(now * 2.4f);
            var v = s.K.Now;
            for (int k = 0; k < KtN; k++)
                v[k] = Mathf.Lerp(s.K.From[k], clip.At(k, s.T, 0f), into);
            v[KtHand + 2] += 0.4f * calm * into; v[KtLeft + 2] += 0.4f * calm * into; v[KtCrouch] += 0.35f * calm * into;
            float kick = RrKick(s, now, 0.09f, 3.5f);  // (thrown back by each shot)
            v[KtLean] -= 4.5f * kick; v[KtTwist] += 3f * kick; v[KtCrouch] += 0.6f * kick;
        }

        /// What is left of its shots' kicks, each gone in about `fade` s.
        static float RrKick(RrState s, float now, float fade, float most)
        {
            float kick = 0f;
            foreach (var q in s.Shots)
                kick += (q.Bag ? 5f : 2.6f) * Mathf.Exp((q.T - now) / fade);
            return Mathf.Min(kick, most);
        }

        /// How firmly the gun is on its mark, not where the move has it.
        static float RrAim(int clip, float t) => clip == 1 ? 1f - OaS(t, 0.06f, 0.12f) + OaS(t, 0.42f, 0.5f) : clip == 2 ? 1f - OaS(t, 0f, 0.1f) + OaS(t, 0.54f, 0.64f) : 1f;

        /// The gun now: its grip, the way it points and its top, in the figure's frame, kicked back by what it has just fired.
        void RrGun(RrState s, float u, out Vector3 at, out Vector3 way, out Vector3 up)
        {
            var v = s.K.Now;
            float r = v[KtBlade] * Mathf.Deg2Rad, q = v[KtBlade + 1] * Mathf.Deg2Rad;
            at = KtV(v, KtHand);
            way = KtWay(v[KtBlade], v[KtBlade + 1]);
            up = Vector3.Cross(way, new Vector3(-Mathf.Sin(r), Mathf.Cos(r), 0f));
            float w = RrAim(s.Clip, s.T);
            if (w > 0f && Mathf.Cos(q) > 0f)
                way = Vector3.Lerp(way, (TgFig(v, new Vector3(158f, 0f, 25f), u) - at).normalized, Mathf.Clamp01(w)).normalized;
            float kick = RrKick(s, KtClock, 0.055f, 3.4f);
            at -= way * (2f * kick);
            way = (way + up * (0.06f * kick)).normalized;
            up = (up - way * Vector3.Dot(up, way)).normalized;
        }

        const float RrFar = 25.8f * SdK;  // from the grip to the muzzle

        /// It has just fired (`bag`: the Beanbag): the lever goes round, the gun kicks. False: this isn't the one drawing it.
        bool RrFired(Player p, bool bag)
        {
            if (!RrHas(p))
                return false;
            var s = RrOf(p);
            float now = KtClock, u = p.Def.BodyR / 18f * MsHeroU;
            if (!bag)
            {
                s.Rate = PwLone ? 1f : Mathf.Max(0.5f, game.FireRate(p));
                RrGo(s, 1, 0f, now);
            }
            else
            {
                if (s.Clip != 2 || s.T < RrBagShot)
                    s.T = RrBagShot;
                s.Clip = 2;
                s.Dust = p.Disp - V2.FromAngle(p.Aim) * 10f; s.DustT = now;
            }
            RrGun(s, u, out var at, out var way, out var up);
            Vector3 mz = TgArena(p, TgPx(s.K.Now, at + way * RrFar + up * 2.5f, u)), to = TgArena(p, TgPx(s.K.Now, at + way * (RrFar + 20f) + up * 2.5f, u));
            s.Shots.Add(new RrShot { T = now, Late = bag ? 0.1f : 0.18f / s.Rate, Bag = bag, Muzzle = mz, Mount = TgArena(p, TgPx(s.K.Now, at + way * 2f + up * 4f, u)), Way = (to - mz).normalized, Dir = V2.FromAngle(p.Aim), Seed = p.Id * 31 + (int)(now * 97f) % 9973 });
            RrShown(s, now);
            return true;
        }

        /// A rubber ball that bounced off someone, or a Flak Cannon shell on from a skip: not one out of the gun (they can start close to you too).
        static bool ShotBounced(Player owner, Bullet b, V2 from) => (b.Kind == Defs.RubberBall || b.Kind == Defs.SkipShell) && from.DistanceTo(owner.Pos) > owner.Def.BodyR + 18f;

        // --- The figure ----------------------------------------------------------------------------------------------------------

        /// The whole Soldier: the figure in its pose, the gun and its lever (PvSoldier3D).
        bool RrSoldier(Player p, float r, float t, Rgba col)
        {
            EngFrame(p.Disp, p.Aim, r, t, col.A, p.Flash > 0f ? 0.85f : 0f);
            if (!PvModelBegin(mO))
                return false;
            float unit = mU, u = p.Def.BodyR / 18f * MsHeroU;
            MsBeginHere(unit * M3Scale, MsHeroEdge(p.Def.Color));
            HeroLean(p);
            msCast = true;
            var s = RrOf(p);
            var v = s.K.Now;
            int role = Mathf.Min((int)p.Role, 2);
            RrGun(s, u, out var rh, out var way, out var up);
            var body = WpBodyOf(p.Id);
            if (body.R.sqrMagnitude > 1f)  // (no further than the arm goes)
                rh = body.R + Vector3.ClampMagnitude(rh - body.R, 27f);
            float grip = Mathf.Clamp01(v[KtGrip]);
            Vector3 lh = Vector3.Lerp(KtV(v, KtLeft), rh + way * (11.4f * SdK) - up * (1.4f * SdK), grip);
            Vector3 free = Vector3.zero;
            float acting = s.Clip == 2 ? 0f : SdGesture(p, false, rh / SdK, lh / SdK, 0f, out free, out _);  // (its free hand throws and calls: SoldierPose3D.cs)
            if (acting > 0f)
            {
                if (sdMoveNow != null)
                    SdOwnTurn(v[KtTwist] * Mathf.Deg2Rad, acting);
                lh = Vector3.Lerp(lh, free * SdK, acting); grip *= 1f - acting;
            }
            if (body.L.sqrMagnitude > 1f)
                lh = body.L + Vector3.ClampMagnitude(lh - body.L, 27f);
            mU = unit * MsHeroU;
            heroRodR = way; heroRodL = Vector3.Lerp(new Vector3(0.2f, 0f, 1f), way, grip).normalized; heroTwist = float.NaN; heroBrace = 0f; heroElbowR = Vector3.zero;
            HaGun(body, grip, ref rh, ref lh);  // (nor in its own body: HeroArms.cs)
            MsHero(p, role, rh, lh, true, true, t);
            heroRodL = heroRodR = Vector3.right;
            if (sdOn)
                SdHeld(p);
            sdOn = false; sdMoveNow = null;
            mU = unit * MsHeroU;
            msGloss = 0.7f; m3Bias = 0f;
            OaPart("RiotRepeater", rh, way, up, SdK, 1f);
            {
                // the lever: a brass loop under the grip, swung open while the gun goes round (and for the shell)
                float open = s.Clip == 1 ? OaS(s.T, 0.12f, 0.2f) * (1f - OaS(s.T, 0.38f, 0.46f)) : s.Clip == 2 ? OaS(s.T, 0.1f, 0.18f) * (1f - OaS(s.T, 0.46f, 0.54f)) : 0f, a = 1.1f * open;
                Vector3 side = Vector3.Cross(up, way), d = way * Mathf.Cos(a) - up * Mathf.Sin(a), e = Vector3.Cross(d, side), o = rh + way * 3.4f - up;
                M3OBox(o - e * 4f, d, side, e, new Vector3(0.7f, 0.8f, 4.6f), RrBrass);
                M3OBox(o - e * 8.4f - d * 4f, d, side, e, new Vector3(4.6f, 0.8f, 0.7f), RrBrass);
                M3OBox(o - e * 5.4f - d * 8f, d, side, e, new Vector3(0.7f, 0.8f, 3.4f), RrBrass);
            }
            V2.Axes(p.Aim, out V2 dir, out _);
            if (!s.Tipped || RrAim(s.Clip, s.T) > 0.98f)
            {
                s.Tip = TgPx(v, rh + way * RrFar + up * 2.5f, u);
                s.Tipped = true;
            }
            Vector3 tip = s.Tip;  // (the aim line stays put while the gun goes round)
            MarkGunTip(p, 1, new Vector3(p.Disp.X + dir.X * tip.x - dir.Y * tip.y, p.Disp.Y + dir.Y * tip.x + dir.X * tip.y, tip.z));
            msCast = false;
            MsEnd(MsHeroKey(p.Id, 0), p.Aim, Time.frameCount);
            PvModelEnd();
            return true;
        }

        // --- What it fires -------------------------------------------------------------------------------------------------------

        /// KtTrails: everything of the Riot Repeater's in the air; `glow`: the additive pass.
        void RrDraw(bool glow)
        {
            foreach (var p in game.Players.Values)
            {
                if (!RrOn(p))
                    continue;
                var s = RrOf(p);
                float now = KtClock;
                foreach (var q in s.Shots)
                    RrMuzzle(q, now - q.T, glow);
                if (s.Clip == 2 && s.T > RrShellFrom && s.T < RrShellIn)
                {
                    float k = OaS(s.T, RrShellFrom, 0.41f);
                    RrShell(TgArena(p, new Vector3(Mathf.Lerp(4f, 23f, k), Mathf.Lerp(-13f, 1f, k), Mathf.Lerp(19f, 42f, OaS(s.T, RrShellFrom, 0.4f)) - 10f * OaS(s.T, 0.41f, RrShellIn))), glow);
                }
                if (!glow && now >= s.DustT && now - s.DustT < 0.6f)
                {
                    EfBegin(s.Dust, 6f);
                    TgKickUp(s.Dust, 24f, now - s.DustT, p.Id * 17);
                    EfEnd();
                }
            }
            float keep = glAlpha;
            foreach (var b in game.Bullets.Values)
                if (b.Kind == Defs.RubberBall || b.Kind == Defs.Beanbag)
                {
                    glAlpha = keep * TeammateShotAlpha(b);
                    RrBall(b, glow);
                }
            glAlpha = keep;
        }

        /// A rubber ball or a beanbag in flight: its trail, the ball (dark round the edge, a light on top) and a bag's loose tails.
        void RrBall(Bullet b, bool glow)
        {
            bool bag = b.Kind == Defs.Beanbag;
            float z = GunShotZ(b), speed = Mathf.Max(1f, b.Vel.Length), r = (bag ? 6.4f : 4.4f) * b.Radius / Defs.BulletRadius(b.Kind), flown = Mathf.Max(0f, b.Life0 - b.Life);
            if (z <= 0f)
                z = 24f;
            V2 c = ShotShown(b);
            Rgba col = bag ? RrCanvas : RrRubber;
            Vector3 way = new Vector3(b.Vel.X / speed, b.Vel.Y / speed, 0f), h = new Vector3(c.X, c.Y, z), back = h - way * Mathf.Min(speed * flown, bag ? 46f : 58f);
            EfBegin(c, z);
            if (glow)
                EfPuff(c, z, r * 3f, col.WithAlpha(bag ? 0.25f : 0.5f));
            else
            {
                float edge = bag ? 1.35f : 1.7f, full = bag ? 1.05f : 1.35f;
                EfBar(h, back, r * 1.7f, 0.6f, col.WithAlpha(bag ? 0.45f : 0.8f), col.WithAlpha(0f));
                EfBall(c, z, r * edge, RrInk, 14); EfBall(c, z + 0.4f, r * full, col, 14); EfBall(new V2(c.X - r * 0.33f, c.Y - r * 0.2f), z + r * 0.8f, r * 0.42f, RrPale, 8);
                if (bag)
                {
                    Vector3 across = new Vector3(-way.y, way.x, 0f);
                    for (int j = 0; j < 4; j++)
                    {
                        float g = flown * 34f + j * 1.6f;
                        EfBar(h - way * r, h + (across * Mathf.Cos(g) + Vector3.forward * Mathf.Sin(g)) * 9f - way * 14f, 3.4f, 1.2f, col, col.WithAlpha(0.7f));
                    }
                }
            }
            EfEnd();
        }

        /// `a` s after a shot: a little light and a wisp of smoke at the muzzle, then the spent case thrown out to the right.
        void RrMuzzle(RrShot q, float a, bool glow)
        {
            Rgba col = q.Bag ? RrCanvas : RrRubber;
            Vector3 mz = q.Muzzle;
            if (a < 0.5f)
            {
                V2 c = new V2(mz.x, mz.y);
                float big = q.Bag ? 2.4f : 1.5f, f = Mathf.Clamp01(1f - a / 0.07f), k0 = a / 0.5f;
                EfBegin(c, mz.z);
                if (glow)
                {
                    if (f > 0f)
                    {
                        EfPuff(c, mz.z, 13f * big * f + 4f, col.WithAlpha(0.5f * f));
                        EfPuff(c, 2f, 26f * big, col.WithAlpha(0.16f * f));
                    }
                }
                else
                    for (int k = 0; k < 9; k++)
                    {
                        Vector3 d = q.Way * ((8f + 26f * Mathf.Abs(EfNoise(q.Seed + k * 3))) * KnUp(k0) * big * 0.6f);
                        EfPuff(new V2(mz.x + d.x + 5f * big * EfNoise(q.Seed + k * 5) * k0, mz.y + d.y + 5f * big * EfNoise(q.Seed + k * 7) * k0), mz.z + d.z + 9f * k0 + 4f * EfNoise(q.Seed + k * 11) * k0,
                            (1.6f + 4.5f * k0) * Mathf.Sqrt(big), new Rgba(0.85f, 0.88f, 0.94f, 0.3f * (1f - k0)));
                    }
                EfEnd();
            }
            float w = a - q.Late;
            if (glow || w < 0f || w > 1f)
                return;
            float out1 = 58f + 26f * EfNoise(q.Seed * 3), rise = 92f + 30f * EfNoise(q.Seed * 5), z = q.Mount.z + rise * w - 380f * w * w, stop = Mathf.Min(w, 0.6f), turn = q.Seed + w * 19f, gone = Mathf.Clamp01((1f - w) / 0.25f);
            V2 at = new V2(q.Mount.x, q.Mount.y) - q.Dir.Orthogonal() * (out1 * stop) - q.Dir * ((14f + 12f * EfNoise(q.Seed * 9)) * stop);
            if (z < 1.5f) { z = 1.5f; turn = q.Seed; }
            Vector3 half = new Vector3(Mathf.Cos(turn), Mathf.Sin(turn), z > 1.6f ? 0.6f * Mathf.Sin(turn * 1.3f) : 0f) * 3.6f, m = new Vector3(at.X, at.Y, z);
            EfBegin(at, z);
            EfBar(m - half, m + half, 3.2f, 3.2f, RrRubber.WithAlpha(gone), RrPale.Mix(RrBrass, 0.4f).WithAlpha(gone));
            EfEnd();
        }

        /// The Beanbag's shell in the left hand.
        void RrShell(Vector3 w, bool glow)
        {
            V2 c = new V2(w.x, w.y);
            Vector3 up = Vector3.forward;
            EfBegin(c, w.z);
            if (glow)
                EfPuff(c, w.z, 7f, RrBrass.WithAlpha(0.2f));
            else
            {
                EfBar(w - up * 7f, w + up * 7f, 8.4f, 8.4f, RrInk, RrInk);
                EfBar(w - up * 6f, w + up * 6f, 6.6f, 6.6f, RrRubber.Mix(RrInk, 0.2f), RrRubber);
                EfBar(w - up * 6f, w - up * 2.6f, 7f, 7f, RrBrass, RrBrass);
            }
            EfEnd();
        }
    }
}
