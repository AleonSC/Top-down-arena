using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The five ability cards any class can find, in the 3D view (Docs/CardAbilityRework.md), and what all fourteen share: who has cast what (`CfCast`), how high a
    /// move lifts its figure, when it's gone or untouchable, and the sounds and blows in time with it. The bodies' own moves are SharedCasts.cs's; the boss cards
    /// are in CardBossMoves.cs, the pieces in CardFx.cs.
    ///   Blink "Live Wire": gone as lightning, struck down where you land.        Overdrive "Red Hot": your weapon worked up until it glows, its shots and wakes too.
    ///   Shockwave "Quake": a leap and a fist in the floor; the wave runs out.    Starburst "Pinwheel": two turns in the air, stars off both hands.
    ///   Turret "Gun Dog": whistled for; it drops in, stands up on four legs and trots beside you (its body: BmDog).
    public partial class ArenaApp
    {
        /// The 3D view's own looks are on; else the plain ones are drawn.
        bool CfLook => Pv3D && Ef3D && fxOn && game != null;

        /// One cast seen: whose, of what, where it began and when (the game's clock).
        sealed class CfCast
        {
            public int Who, Key;
            public AbilityId Id;
            public V2 At;
            public float Aim, T0;
            public Effect From;
        }
        readonly List<CfCast> cfCasts = new List<CfCast>();
        int cfKey, cfFrame = -1;
        const float CfKeep = 3f;  // s a cast is remembered

        /// How hot somebody's weapon is (Overdrive), and what its tips have drawn in the air.
        sealed class CfHeat
        {
            public float K, Over = -9f, Seen;       // 0 to 1; when it ended
            public readonly List<CfTip> Tips = new List<CfTip>();
        }
        struct CfTip { public Vector3 Tip, Mid; public float T; public int Part; }
        readonly Dictionary<int, CfHeat> cfHeat = new Dictionary<int, CfHeat>();
        const float CfStrikeFirst = 0.14f, CfStrikeNext = 0.14f, CfHotAt = 0.5f, CfWake = 0.16f;  // Red Hot: the three strikes, alight; s of its wake
        float cfWarm;      // the weapon being drawn now: how hot
        int cfWarmOf, cfWarmPart;
        bool cfWarmEdge;   // it's swung: its tips burn a trail in the air

        void ClearCardLooks()
        {
            cfCasts.Clear();
            cfHeat.Clear();
            cfHeard.Clear();
            cfFelt.Clear();
        }

        /// Once a frame, before anything asks: new casts, and everyone's heat.
        void CfSee()
        {
            if (cfFrame == DrawnFrame || game == null)
                return;
            cfFrame = DrawnFrame;
            float now = CfNow;
            cfCasts.RemoveAll(c => now - c.T0 > CfKeep || now < c.T0 - 0.5f);
            foreach (var fx in FxOf(FxKind.Callout))
            {
                if (fx.Kind != FxKind.Callout || fx.T > 0.5f || !CfOurs((AbilityId)(int)fx.Pos2.Y) || cfCasts.Exists(c => c.From == fx) || !game.Players.TryGetValue((int)fx.Pos2.X, out var p))
                    continue;
                cfCasts.Add(new CfCast { Who = p.Id, Id = (AbilityId)(int)fx.Pos2.Y, At = p.Disp, Aim = p.Aim, T0 = now - fx.T, From = fx, Key = ++cfKey });
            }
            foreach (var p in game.Players.Values)
            {
                bool on = p.OverdriveT > 0f && !p.Downed;
                if (!cfHeat.TryGetValue(p.Id, out var h))
                {
                    if (!on)
                        continue;
                    cfHeat[p.Id] = h = new CfHeat { Seen = now };
                }
                float dt = Mathf.Clamp(now - h.Seen, 0f, 0.1f), a = CfAge(p, AbilityId.Overdrive);
                h.Seen = now;
                if (on)
                {
                    float to = a < 0f || a >= CfHotAt ? 1f : 0f;
                    for (int i = 0; i < 3 && to < 1f && a >= 0f; i++)
                        to += a >= CfStrikeFirst + CfStrikeNext * i ? 0.3f : 0f;
                    h.K = Mathf.MoveTowards(h.K, to, dt * 9f);
                    h.Over = now;
                }
                else
                    h.K = Mathf.MoveTowards(h.K, 0f, dt / 1.2f);
                h.Tips.RemoveAll(q => now - q.T > CfWake || now < q.T);
            }
        }

        static bool CfOurs(AbilityId id)
        {
            switch (id)
            {
                case AbilityId.Blink: case AbilityId.Overdrive: case AbilityId.Shockwave: case AbilityId.Starburst: case AbilityId.Turret: case AbilityId.StunGun: case AbilityId.RoyalDive:
                case AbilityId.ScytheThrow: case AbilityId.MeteorCall: case AbilityId.Salute: case AbilityId.BonePrison: case AbilityId.RodCage: case AbilityId.Swallow: case AbilityId.Totality:
                    return true;
            }
            return false;
        }

        CfCast CfLast(int who, AbilityId id)
        {
            CfCast best = null;
            foreach (var c in cfCasts)
                if (c.Who == who && c.Id == id && (best == null || c.T0 > best.T0))
                    best = c;
            return best;
        }

        /// s since `p` last cast `id`; -1: not lately.
        float CfAge(Player p, AbilityId id)
        {
            var c = cfCasts.Count == 0 ? null : CfLast(p.Id, id);
            return c == null ? -1f : Mathf.Max(0f, CfNow - c.T0);
        }

        /// The effects CardMoves.cs sends, of one part.
        IEnumerable<Effect> CfParts(CardPart part)
        {
            foreach (var fx in FxOf(FxKind.CardMove))
                if (fx.Kind == FxKind.CardMove && Game.CardPartOf(fx) == part)
                    yield return fx;
        }

        /// A hand of `p` as last drawn, in the arena (z up); not seen: about where it would be.
        Vector3 CfHand(Player p, bool left)
        {
            float up = HeroAloft(p);
            if (HandsOf(p, out Vector3 r, out Vector3 l))
                return (left ? l : r) + new Vector3(0f, 0f, up);
            V2 f = V2.FromAngle(p.Aim);
            return EfV(p.Disp + f * 9f + f.Orthogonal() * (left ? -8f : 8f), 20f + up);
        }

        // --- What a move does to its figure ------------------------------------------------------------------------------------------

        /// How high a card's move has it off the floor (HeroAloft: LeapSlamLook.cs).
        float CfAloft(Player p)
        {
            if (!CfLook)
                return 0f;
            CfSee();
            if (cfCasts.Count == 0)
                return 0f;
            float a = CfAge(p, AbilityId.Shockwave), up = 0f;
            if (a > 0.05f && a < Game.ShockwaveLeap)
                up = Mathf.Max(up, 54f * Mathf.Sin(MathX.Pi * Mathf.Pow((a - 0.05f) / (Game.ShockwaveLeap - 0.05f), 0.8f)));
            a = CfAge(p, AbilityId.Starburst);
            if (a > 0f && a < Game.NovaWind + Game.NovaSpin + 0.12f)
                up = Mathf.Max(up, 30f * CfStep(a, 0.02f, Game.NovaWind + 0.08f) * (1f - CfStep(a, Game.NovaWind + Game.NovaSpin - 0.05f, Game.NovaWind + Game.NovaSpin + 0.1f)));
            a = CfAge(p, AbilityId.RoyalDive);
            if (a > 0f && a < Game.RoyalDiveTime)
                up = Mathf.Max(up, CfDiveHigh(a));
            return up;
        }

        const float CfDive = 0.45f;  // Royal Dive: when she drops
        static float CfDiveHigh(float a)
        {
            float u = Mathf.Clamp01((a - CfDive) / (Game.RoyalDiveTime - CfDive));
            return 92f * KnUp(Mathf.Clamp01((a - 0.05f) / 0.3f)) * (1f - u * u);
        }

        /// How far Starburst's spin has turned it round (DrawPlayer's aim).
        float CfSpun(Player p)
        {
            if (!CfLook || cfCasts.Count == 0)
                return 0f;
            float a = CfAge(p, AbilityId.Starburst) - Game.NovaWind;
            return a <= 0f || a >= Game.NovaSpin ? 0f : 2f * MathX.Tau * a / Game.NovaSpin;
        }

        const float CfBolt = 0.1f;  // s you're nothing but lightning

        /// Gone for the moment: on its way as a bolt.
        bool CfHides(Player p)
        {
            if (!CfLook)
                return false;
            foreach (var fx in CfParts(CardPart.Blink))
                if (Game.CardOwnerOf(fx) == p.Id && fx.T < CfBolt)
                    return true;
            return false;
        }

        /// Untouchable because of a card's move: it doesn't blink for it.
        bool CfSteady(Player p)
        {
            if (!CfLook)
                return false;
            foreach (var fx in CfParts(CardPart.Blink))
                if (Game.CardOwnerOf(fx) == p.Id && fx.T < 0.4f)
                    return true;
            float a = CfAge(p, AbilityId.Shockwave), b = CfAge(p, AbilityId.RoyalDive), c = CfAge(p, AbilityId.Salute);
            return a >= 0f && a < 0.5f || b >= 0f && b < 0.9f || c >= 0f && c < 0.85f;
        }

        // --- Red Hot: the weapon ---------------------------------------------------------------------------------------------------

        enum CfGrip { Gun, Blade, Fist, Bow, Magic, Snap }

        /// How a weapon is worked up: by what it is, whoever holds it.
        static CfGrip CfGripOf(WeaponId id)
        {
            switch (id)
            {
                case WeaponId.ArcKnuckles: case WeaponId.BloodBrawler: case WeaponId.IronFist: return CfGrip.Fist;
                case WeaponId.MendersBow: return CfGrip.Bow;
                case WeaponId.VectorBlade: return CfGrip.Blade;
            }
            var def = Defs.WeaponOf(id);
            if (def.Kit == Kit.Summoner)
                return CfGrip.Snap;
            if (def.Melee || def.Kit == Kit.Knight || def.Kit == Kit.Ninja)
                return CfGrip.Blade;
            return def.Kit == Kit.Soldier || def.Kit == Kit.Engineer ? CfGrip.Gun : CfGrip.Magic;
        }

        /// The left hand's part in it (SharedCasts.cs's letters), three times over; the gun's is the table's own.
        static readonly Dictionary<CfGrip, string> CfStrikes = new Dictionary<CfGrip, string>
        {
            // struck with the heel of the hand
            [CfGrip.Blade] = "l 0 10 -10 28,.08 4 -16 46,.14 15 3 31,.21 3 -17 48,.28 16 4 31,.35 2 -18 51,.42 17 5 30,.56 4 -20 34|g 0 0,.06 1,.56 1,.78 0|w 0 0,.08 -10,.14 12,.21 -12,.28 14,.35 -16,.42 20,.56 6,.78 0|n 0 0,.08 -4,.14 8,.21 -5,.28 9,.35 -8,.42 16,.56 -6,.78 0|c 0 0,.14 3,.28 4,.42 8,.56 1,.78 0",
            // knocked together
            [CfGrip.Fist] = "l 0 12 -9 30,.08 10 -17 32,.14 15 0 32,.21 9 -19 33,.28 15 0 32,.35 8 -21 34,.42 16 1 31,.56 8 -18 34|g 0 0,.06 1,.56 1,.78 0|n 0 0,.14 8,.21 0,.28 9,.35 -6,.42 18,.56 -6,.78 0|c 0 0,.14 3,.28 4,.42 9,.56 1,.78 0",
            // the string plucked
            [CfGrip.Bow] = "l 0 14 -4 31,.1 8 -9 33,.14 14 -2 34,.24 6 -10 34,.28 14 -2 34,.38 3 -12 35,.42 15 -2 34,.56 8 -16 33|g 0 0,.06 1,.56 1,.78 0|w 0 0,.1 -8,.24 -11,.38 -16,.42 6,.78 0|n 0 0,.38 -6,.42 8,.78 0",
            // the hand opened on it, a pulse at a time
            [CfGrip.Magic] = "l 0 12 -9 30,.07 11 -2 28,.14 15 -7 36,.21 11 -2 29,.28 16 -8 39,.35 11 -1 29,.42 18 -10 43,.56 14 -17 38|g 0 0,.06 1,.56 1,.78 0|n 0 0,.07 8,.14 -3,.21 9,.28 -5,.35 12,.42 -12,.78 0|c 0 0,.07 4,.14 0,.21 5,.28 0,.35 7,.42 -1,.78 0|u .35 0,.42 3,.56 0",
            // three snaps of the fingers
            [CfGrip.Snap] = "l 0 12 -10 30,.1 13 -12 42,.14 14 -14 46,.24 12 -12 42,.28 14 -14 47,.38 11 -12 43,.42 15 -15 50,.58 12 -17 44|g 0 0,.07 1,.58 1,.8 0|n 0 0,.14 4,.28 5,.42 -10,.8 0|w 0 0,.14 8,.24 2,.28 10,.38 2,.42 18,.8 0",
        };
        static readonly Dictionary<CfGrip, KtClip> cfStrikeClips = new Dictionary<CfGrip, KtClip>();

        /// A gesture that isn't the same for everyone; null: the table's (CgOf: SharedCasts.cs).
        static KtClip CfClipOf(Player p, AbilityId id)
        {
            if (id == AbilityId.MeteorCall)
                return Game.Mastered(p, id) ? cfFistsAll ?? (cfFistsAll = new KtClip(CfFistWords(Game.MeteorCountMastered, Game.MeteorNextMastered))) : cfFists ?? (cfFists = new KtClip(CfFistWords(Game.MeteorCount, Game.MeteorNextFall)));
            if (id != AbilityId.Overdrive)
                return null;
            var grip = CfGripOf(p.Weapon.Id);
            if (!cfStrikeClips.TryGetValue(grip, out var c))
                cfStrikeClips[grip] = c = CfStrikes.TryGetValue(grip, out string s) ? new KtClip(s) : null;
            return c;
        }

        static readonly Dictionary<KtClip, SdMove> cfSoldierMoves = new Dictionary<KtClip, SdMove>();

        /// Those for the Soldier's engine; null: the table's.
        SdMove CfSoldier(AbilityId id, Effect cast)
        {
            var c = cast != null && game.Players.TryGetValue((int)cast.Pos2.X, out var p) ? CfClipOf(p, id) : null;
            if (c == null)
                return null;
            if (!cfSoldierMoves.TryGetValue(c, out var m))
                cfSoldierMoves[c] = m = CgSoldierMove(c);
            return m;
        }

        static readonly Dictionary<KtClip, KtClip> cfSummonerClips = new Dictionary<KtClip, KtClip>();

        /// And for the Summoner's, whose clips hold the staff too: in the right hand, at its side; null: its own (SmCasts).
        static KtClip CfSummoner(Player p, AbilityId id)
        {
            if (!CfOurs(id))
                return null;
            var c = CfClipOf(p, id) ?? CgClipOf(id);
            if (!cfSummonerClips.TryGetValue(c, out var m))
            {
                cfSummonerClips[c] = m = new KtClip("h 0 11 14 27|b 0 -6 60|e 0 .2");
                for (int k = KtLeft; k < KtN; k++)
                    if (c.T[k] != null && c.T[k].Count > 0)
                    {
                        m.T[k] = c.T[k];
                        m.V[k] = c.V[k];
                    }
                m.End = c.End;
            }
            return m;
        }

        /// WorldRenderer.cs, round everything a player holds: its weapon glows by this much.
        void CfWear(Player p)
        {
            cfWarm = CfLook && p != null && cfHeat.TryGetValue(p.Id, out var h) ? h.K : 0f;
            cfWarmOf = p != null ? p.Id : 0;
            cfWarmPart = 0;
            cfWarmEdge = cfWarm > 0f && CfGripOf(p.Weapon.Id) == CfGrip.Blade;
        }

        /// WeaponBlender.cs (WpDraw), a part about to be drawn: its heat over its own colours.
        void CfWarmUp(BmPart part, float sx)
        {
            if (cfWarm < 0.03f || msGhost != 0)
                return;
            float pulse = 0.86f + 0.14f * Mathf.Sin(CfNow * 17f);
            Rgba hot = CfLava.Mix(CfPale, 0.25f * cfWarm * cfWarm).WithAlpha(0.72f * cfWarm * pulse);
            bmHot = bmHot.A > 0f ? bmHot.Mix(hot, 0.6f).WithAlpha(Mathf.Max(bmHot.A, hot.A)) : hot;
            mTintCol = mTintA > 0f ? mTintCol.Mix(CfLava, 0.7f) : CfLava;  // (its dark steel too)
            mTintA = Mathf.Max(mTintA, 0.62f * cfWarm * pulse);
            if (!cfReach.TryGetValue(part, out float far))
            {
                foreach (var v in part.V)
                    far = Mathf.Max(far, v.x);
                cfReach[part] = far;
            }
            far *= sx;
            if (far * bmScale < 12f || cfWarmPart >= 3 || !cfWarmEdge || cfWarm < 0.5f || !cfHeat.TryGetValue(cfWarmOf, out var h))
                return;
            h.Tips.Add(new CfTip { Tip = MsW(bmO + bmX * (far * bmScale)), Mid = MsW(bmO + bmX * (far * bmScale * 0.45f)), T = CfNow, Part = cfWarmPart++ });
        }
        readonly Dictionary<BmPart, float> cfReach = new Dictionary<BmPart, float>();

        /// The strikes, the fire off it, its embers and wakes, and the smoke once it's over.
        void CfRedHot(bool glow)
        {
            float now = CfNow;
            foreach (var kv in cfHeat)
            {
                var h = kv.Value;
                if (h.K < 0.03f || !game.Players.TryGetValue(kv.Key, out var p) || p.Downed || LaunchHides(p))
                    continue;
                Vector3 r = CfHand(p, false), l = CfHand(p, true), fwd = EfV(V2.FromAngle(p.Aim), 0f);
                var grip = CfGripOf(p.Weapon.Id);
                Vector3 at = grip == CfGrip.Fist ? (r + l) * 0.5f : grip == CfGrip.Bow || grip == CfGrip.Snap ? l : r + fwd * 9f;
                if (GunTipOf(p, 1, out V2 tip, out float tz))
                    at = Vector3.Lerp(r, EfV(tip, tz), 0.45f);
                float a = CfAge(p, AbilityId.Overdrive);
                CfFrame(p.Disp, p.Aim);
                Vector3 c = CfOf(at);
                if (a >= 0f && a < 1.4f)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        float q = a - CfStrikeFirst - CfStrikeNext * i;
                        CfFlash(c, q, 13f + 5f * i, new Vector3(0f, 1f, 0.3f), CfLava, glow);
                        if (!glow)
                            CfSparks(c, q, 0.42f, 10 + 4 * i, 95f + 20f * i, 130f, CfLava, kv.Key * 31 + i * 9);
                    }
                    CfPower(Vector3.zero, a - CfHotAt + 0.06f, CfLava, CfPale, 5, glow);
                }
                float on = h.K * h.K;
                CfFlames(Vector3.zero, on * (p.OverdriveT > 0f ? 0.34f : 0.12f), CfLava, CfGold, kv.Key * 7, glow);
                CfGlow(c, 13f, CfLava, 0.34f * on, glow);
                if (grip == CfGrip.Fist || grip == CfGrip.Magic || grip == CfGrip.Snap)
                    CfGlow(CfOf(l), 9f, CfLava, 0.34f * on, glow);
                if (h.K > 0.8f && !glow)  // embers dropping off it
                    for (int i = 0; i < 3; i++)
                    {
                        float q = Mathf.Repeat(now * 1.9f + i * 0.33f, 1f);
                        int n = (int)(now * 1.9f + i * 0.33f) * 5 + i;
                        CfStreak(c + new Vector3(14f * EfNoise(n), 9f * EfNoise(n + 3), 3f - 30f * q * q), c + new Vector3(14f * EfNoise(n), 9f * EfNoise(n + 3), -30f * q * q), 2.4f * (1f - q), CfGold, 1f - q);
                    }
                CfEmbers(h, glow);
                if (p.OverdriveT <= 0f && !glow)
                {
                    CfSmoke(c + new Vector3(0f, 0f, 3f), now - h.Over, kv.Key, Mathf.Min(1f, h.K * 1.6f));
                    CfSmoke(c + new Vector3(9f, 0f, 3f), now - h.Over - 0.08f, kv.Key + 5, Mathf.Min(1f, h.K * 1.6f));
                }
            }
        }

        /// A glowing edge through the air burns a trail in it: molten along the tip, dying out over its inside.
        void CfEmbers(CfHeat h, bool glow)
        {
            float now = CfNow;
            for (int part = 0; part < 3; part++)
            {
                bool any = false;
                CfTip was = default(CfTip);
                foreach (var q in h.Tips)
                {
                    if (q.Part != part)
                        continue;
                    if (any)
                    {
                        float len = (q.Tip - was.Tip).magnitude, f = 1f - (now - q.T) / CfWake;
                        if (len > 1.5f && len < 110f && f > 0f)
                        {
                            EfBegin(CfFlat(q.Tip), Mathf.Max(3f, q.Tip.z));
                            if (glow)
                                EfPuff(CfFlat(q.Tip), Mathf.Max(2f, q.Tip.z), 11f * f, CfLava.WithAlpha(0.3f * f * h.K));
                            else
                            {
                                EfStick(was.Tip, q.Tip, 7f * f, 7f * f, CfLava.WithAlpha(0.8f * f * h.K), CfLava.WithAlpha(0.8f * f * h.K));
                                EfStick(was.Tip, q.Tip, 2.8f * f, 2.8f * f, CfPale.WithAlpha(f * h.K), CfPale.WithAlpha(f * h.K));
                                EfStick(Vector3.Lerp(was.Mid, was.Tip, 0.6f), Vector3.Lerp(q.Mid, q.Tip, 0.6f), 13f * f, 13f * f, CfCrimson.WithAlpha(0.22f * f * h.K), CfCrimson.WithAlpha(0.22f * f * h.K));
                            }
                            EfEnd();
                        }
                    }
                    was = q;
                    any = true;
                }
            }
        }

        /// Shots that leave a red-hot weapon, and Starburst's stars.
        void CfShots(bool glow)
        {
            foreach (var b in game.Bullets.Values)
            {
                if (b.Owner <= 0 || Defs.IsEnemyShot(b.Kind) || b.Kind == Defs.TurretShot || b.Kind == Defs.MinionShot || b.Kind == Defs.StunBolt)
                    continue;
                bool star = b.Kind == Defs.NovaShot;
                float k = star ? 1f : cfHeat.TryGetValue(b.Owner, out var h) ? h.K : 0f;
                bool dark = !star && k < 0.3f && cfDark.Contains(b.Owner);  // (Totality's 50% more)
                if (dark)
                    k = 1f;
                if (k < 0.3f || b.Vel.IsZero)
                    continue;
                CfFrame(b.Pos, b.Vel.Angle);
                if (star)
                {
                    CfStar(new Vector3(0f, 0f, PvShotLift + 2f), 6.5f, CfNow * 14f + b.Id, 1f, b.Id % 2 == 0 ? CfLilac : CfViolet, glow);
                    continue;
                }
                Rgba hot = dark ? CfCrimson : CfLava, heart = dark ? CfRose : CfPale;
                float w = Mathf.Clamp(b.Radius * 1.7f, 3.5f, 12f), len = Mathf.Clamp(b.Vel.Length * 0.045f, 14f, 46f);
                if (glow)
                    CfGlow(new Vector3(0f, 0f, PvShotLift), w * 1.5f, hot, 0.5f * k, true);
                else
                {
                    CfStreak(new Vector3(-len, 0f, PvShotLift), new Vector3(2f, 0f, PvShotLift), w, hot, 0.8f * k);
                    CfStreak(new Vector3(-len * 0.5f, 0f, PvShotLift + 1f), new Vector3(3f, 0f, PvShotLift + 1f), w * 0.45f, heart, 0.9f * k);
                }
            }
        }

        /// A star of light in flight along the frame's x: four points turning, a tail.
        void CfStar(Vector3 px, float s, float turn, float k, Rgba col, bool glow)
        {
            Vector3 p = CfPut(px);
            EfBegin(CfFlat(p), p.z);
            if (glow)
                EfPuff(CfFlat(p), p.z, s * 2.6f, col.WithAlpha(0.55f * k));
            else
            {
                EfStick(p - CfWay(Vector3.right) * (s * 5.5f), p, 0.4f, s * 1.1f, col.WithAlpha(0f), col.WithAlpha(0.75f * k));
                for (int i = 0; i < 4; i++)
                    EfStick(p, p + MdcFace(turn + i * MathX.Pi * 0.5f) * (s * 2f), s * 0.95f, 0.3f, Rgba.White.Mix(col, 0.25f).WithAlpha(k), col.WithAlpha(k));
                CfDisc(p, s * 0.72f, Rgba.White, Rgba.White.Mix(col, 0.25f), col);
            }
            EfEnd();
        }

        // --- Live Wire ---------------------------------------------------------------------------------------------------------------

        static readonly Vector3[] CfKinks = { new Vector3(0f, 0f, 24f), new Vector3(0.21f, -24f, 46f), new Vector3(0.41f, 24f, 18f), new Vector3(0.58f, -26f, 52f), new Vector3(0.79f, 30f, 20f), new Vector3(1f, 0f, 20f) };

        static Vector3 CfKink(int i, float far, float wide) => new Vector3(CfKinks[i].x * far, CfKinks[i].y * wide, CfKinks[i].z);

        void CfLiveWire(Effect fx, bool glow)
        {
            float t = fx.T, far = fx.Pos.DistanceTo(fx.Pos2), fade = t < CfBolt ? 1f : 1f - Mathf.Clamp01((t - CfBolt) / 0.42f), head = Mathf.Clamp01(t / CfBolt), wide = Mathf.Clamp01(far / 170f);
            CfFrame(fx.Pos, (fx.Pos2 - fx.Pos).Angle);
            Vector3 end = new Vector3(far, 0f, 0f), chest = new Vector3(0f, 0f, 24f);
            if (fade > 0f)
                for (int i = 0; i < 5; i++)
                {
                    float u = Mathf.Clamp01(head * 5f - i);
                    if (u <= 0f)
                        break;
                    Vector3 a = CfKink(i, far, wide), b = Vector3.Lerp(a, CfKink(i + 1, far, wide), u);
                    CfZap(a, b, (glow ? 2.2f : 5.5f) * fade, fade * (glow ? 0.55f : 1f), CfVolt, 30 + i, glow, 7f);
                    if (glow)
                        continue;
                    CfZap(a, b, 4f * fade, fade * 0.9f, CfViolet, 50 + i, false, 17f);
                    CfSparks(b, t - (i + 1) * CfBolt / 5f, 0.4f, 9, 120f, 90f, CfVolt, 60 + i);
                }
            CfSlam(Vector3.zero, 46f, t, CfVolt, 11, glow, false);
            CfFlash(chest, t, 30f, Vector3.forward, CfVolt, glow);
            float h = t - CfBolt + 0.02f;
            CfSlam(end, 84f, h, CfVolt, 17, glow);
            CfFlash(end + new Vector3(0f, 0f, 14f), h, 44f, new Vector3(0f, 0.4f, 0.9f), CfVolt, glow);
            if (h >= 0f && h < 0.34f)
            {
                float k = 1f - h / 0.34f;
                CfZap(end + new Vector3(-16f, 0f, 190f), end + new Vector3(0f, 0f, 6f), (glow ? 3f : 7.5f) * k, k * (glow ? 0.6f : 1f), CfVolt, 91, glow, 12f);
                for (int i = 0; i < 8 && !glow; i++)
                    CfZap(end + new Vector3(0f, 0f, 3f), end + CfPolar(i * MathX.Tau / 8f + 0.3f * CfRnd(i), 74f, 2f), 2.8f, k, CfVolt, 70 + i, false, 10f);
            }
            if (!glow && h > 0f)
            {
                CfCrackle(end + chest, 19f, 1f - h / 0.9f, CfVolt, 5);
                CfSmoke(new Vector3(0f, 0f, 4f), t, 9, 1f - t / fx.Dur);
            }
        }

        // --- Quake -------------------------------------------------------------------------------------------------------------------

        void CfLeap(CfCast c, Player p, float a, bool glow)
        {
            CfFrame(c.At, c.Aim);
            CfPuff(Vector3.zero, a - 0.05f, 34f, 3, glow);
            CfWave(Vector3.zero, a - 0.05f, 46f, 0.28f, 12f, CfGold, 0.7f, glow);
            if (a > 0.18f && a < Game.ShockwaveLeap + 0.05f && !glow)  // the fist coming down
            {
                CfFrame(p.Disp, p.Aim);
                Vector3 h = CfOf(CfHand(p, true));
                CfStreak(h + new Vector3(-10f, 0f, 84f), h, 20f, CfGold, 0.8f);
                CfStreak(h + new Vector3(-6f, 4f, 60f), h, 9f, Rgba.White, 0.8f);
            }
        }

        /// The wave: its front is where the blow is (Game.ShockwaveR), standing on the floor as it ripples.
        void CfQuake(Effect fx, bool glow)
        {
            float a = fx.T, R = fx.Radius, r = Game.ShockwaveR(a, R), f = a < Game.ShockwaveSweep ? 1f - 0.45f * a / Game.ShockwaveSweep : 0.55f * Mathf.Clamp01(1f - (a - Game.ShockwaveSweep) / 0.25f);
            float aim = game.Players.TryGetValue((int)fx.Pos2.X, out var p) ? p.Aim : 0f;
            CfFrame(fx.Pos, aim);
            CfSlam(new Vector3(12f, 0f, 0f), R * 0.6f, a, CfLava, 31, glow, false);
            CfFlash(new Vector3(12f, 0f, 8f), a, 56f, new Vector3(0f, 0.3f, 0.9f), CfGold, glow);
            if (!glow)
                GrRing(fx.Pos, R / 1.35f, a, 1.5f);  // (it runs on past this; its heave is the front)
            if (f > 0.02f && r > 6f)
            {
                EfBegin(fx.Pos, 6f);
                if (glow)
                    EfWave(fx.Pos, r, 34f * f + 6f, CfLava.WithAlpha(0.5f * f), 60);
                else
                {
                    EfWave(fx.Pos, r, 42f * f + 4f, CfLava.WithAlpha(0.85f * f), 60);
                    EfWave(fx.Pos, r * 0.97f, 20f * f + 3f, CfPale.WithAlpha(f), 60);
                    EfWave(fx.Pos, r * 0.78f, 24f * f + 2f, CfGold.WithAlpha(0.4f * f), 52);
                }
                EfEnd();
            }
            if (glow)
                return;
            CfSparks(new Vector3(12f, 0f, 3f), a, 0.7f, 30, 190f, 190f, CfLava, 9);
            for (int i = 0; i < (fxReduced ? 6 : 14); i++)  // dust where the front has been
            {
                float d = R * (0.35f + 0.6f * CfRnd(i * 5));
                CfPuff(CfPolar(i * 2.4f, d), a - Game.ShockwaveSweep * (1f - Mathf.Sqrt(1f - d / R)), 24f, i * 7, false);
            }
        }

        // --- Pinwheel ------------------------------------------------------------------------------------------------------------------

        void CfPinwheel(CfCast c, Player p, float a, bool glow)
        {
            float a1 = Game.NovaWind + Game.NovaSpin, on = CfStep(a, 0.04f, Game.NovaWind + 0.06f) * (1f - CfStep(a, a1, a1 + 0.14f)), up = CfAloft(p);
            CfFrame(c.At);
            CfPuff(Vector3.zero, a - 0.04f, 30f, 3, glow);
            CfFrame(p.Disp, p.Aim + CfSpun(p));
            if (on > 0.02f)
            {
                for (int k = 0; k < 2; k++)
                {
                    float y = MathX.Pi * (0.5f + k);
                    CfStroke(u => CfPolar(y - 2.5f * (1f - u), 31f, up + 31f), 11f, k == 0 ? CfLilac : CfViolet, glow ? 0.35f * on : on, glow);
                    CfStroke(u => CfPolar(y - 1.5f * (1f - u), 23f, up + 22f), 6f, k == 0 ? CfViolet : CfLilac, glow ? 0.2f * on : 0.7f * on, glow, 14);
                    CfFlash(CfPolar(y, 30f, up + 31f), Mathf.Repeat(a, 0.1f), 9f * on, CfPolar(y, 1f), CfLilac, glow);
                }
                CfGlow(new Vector3(0f, 0f, up + 28f), 26f, CfViolet, 0.14f * on, glow);
                if (!glow)
                    CfSparks(new Vector3(0f, 0f, up + 30f), Mathf.Repeat(a, 0.2f), 0.3f, 8, 150f, 40f, CfLilac, (int)(a * 5f) * 7);
            }
            CfPuff(Vector3.zero, a - a1 - 0.08f, 36f, 5, glow);
            CfWave(Vector3.zero, a - a1 - 0.08f, 62f, 0.34f, 14f, CfLilac, 0.8f, glow);
        }

        // --- Gun Dog ---------------------------------------------------------------------------------------------------------------------

        /// A whistle: two notes going out of it.
        void CfWhistle(Player p, float a, bool glow)
        {
            if (glow || a < 0.04f || a > 0.6f)
                return;
            CfFrame(p.Disp, p.Aim);
            Vector3 c = new Vector3(13f, 0f, 46f);
            for (int i = 0; i < 2; i++)
            {
                float q = a - 0.06f - 0.16f * i, f = 1f - q / 0.3f;
                if (q < 0f || f < 0f)
                    continue;
                for (int k = -1; k <= 1; k++)
                {
                    Vector3 d = new Vector3(Mathf.Cos(0.5f * k), Mathf.Sin(0.5f * k), 0.5f);
                    CfStreak(c + d * (8f + 60f * q), c + d * (18f + 76f * q), 3.4f * f, k == 0 ? CfVolt : Rgba.White, f);
                }
            }
        }

        void CfDogLands(Effect fx, bool glow)
        {
            float a = fx.T;
            CfFrame(fx.Pos);
            if (a < Game.SentryLand)
            {
                if (!glow)
                    CfStreak(new Vector3(0f, 0f, 260f), new Vector3(0f, 0f, 30f), 18f, CfVolt, 0.7f);
                CfMark(Vector3.zero, 30f, a / Game.SentryLand, CfVolt, glow);
                return;
            }
            CfSlam(Vector3.zero, 62f, a - Game.SentryLand, CfVolt, 8, glow);
            CfFlash(new Vector3(0f, 0f, 10f), a - Game.SentryLand, 32f, new Vector3(0f, 0.3f, 0.9f), CfVolt, glow);
            if (!glow)
                CfSparks(new Vector3(0f, 0f, 6f), a - Game.SentryLand, 0.5f, 14, 130f, 130f, CfVolt, (int)fx.Pos.X);
        }

        /// How a card's turret stands and trots, as last seen.
        sealed class CfDog { public V2 At; public float Face, Run, Step, Clock = -9f; }
        readonly Dictionary<int, CfDog> cfDogs = new Dictionary<int, CfDog>();

        CfDog CfDogOf(Minion m)
        {
            float now = CfNow;
            if (!cfDogs.TryGetValue(m.Id, out var d))
            {
                if (cfDogs.Count > 40)
                    cfDogs.Clear();
                cfDogs[m.Id] = d = new CfDog { At = m.Disp, Face = m.Aim, Clock = now };
            }
            float dt = now - d.Clock;
            if (dt <= 0f)
                return d;
            dt = Mathf.Min(dt, 0.1f);
            V2 go = m.Disp - d.At;
            float speed = go.Length / dt;
            d.Run = Mathf.MoveTowards(d.Run, Mathf.Clamp01((speed - 8f) / 90f), dt * 7f);
            d.Step += dt * (9f + 9f * d.Run) * (d.Run > 0.02f ? 1f : 0f);
            if (speed > 20f && speed < 1500f)
                d.Face += MathX.WrapPi(go.Angle - d.Face) * (1f - Mathf.Exp(-10f * dt));
            d.At = m.Disp;
            d.Clock = now;
            return d;
        }

        /// BmSentry's, for the card's own: the same gun on four legs, its tail going (the frame is turned to its gun: msGunAng).
        void BmDog(Minion m)
        {
            var d = CfDogOf(m);
            Vector3 Y = Vector3.up, Z = Vector3.forward;
            float t = CfNow, k = Mathf.Clamp(msGunOpen, 0.05f, 1.15f), run = d.Run, tip = 0.05f * run * Mathf.Sin(d.Step), hz = 5f + 12f * k + 1.6f * run * Mathf.Abs(Mathf.Sin(d.Step)), turn = d.Face - msGunAng;
            Rgba plate = new Rgba(0.3f, 0.4f, 0.47f), dark = CfIron;
            var body = BmBone.Root.Turn(Vector3.zero, 0f, turn);
            System.Func<Vector3, Vector3> at = v => body.At(v), way = v => body.Way(v);
            Vector3 x = way(new Vector3(Mathf.Cos(tip), 0f, Mathf.Sin(tip))), y = way(Y), z = way(new Vector3(-Mathf.Sin(tip), 0f, Mathf.Cos(tip))), c = new Vector3(0f, 0f, hz);
            MsBox(c, x, y, z, new Vector3(13f, 6f, 4.6f), 1.8f, plate);
            MsBox(c + z * 3f, x, y, z, new Vector3(9f, 4f, 2.6f), 0.8f, CfWhite.Mix(plate, 0.3f));
            for (int s = -1; s <= 1; s += 2)
                MsBox(c + y * (s * 6f), x, y, z, new Vector3(9f, 0.7f, 1f), 0.2f, CfVolt);
            for (int i = 0; i < 4; i++)
            {
                float fx = i < 2 ? 1f : -1f, s = (i & 1) == 0 ? 1f : -1f, ph = d.Step + (i == 0 || i == 3 ? 0f : MathX.Pi), sw = run * Mathf.Sin(ph), lift = run * Mathf.Max(0f, Mathf.Cos(ph)) * 5f;
                Vector3 hip = c + x * (fx * 10f) + y * (s * 6.4f), foot = at(new Vector3(fx * (11f + 5f * (1f - k)) + 7f * sw, s * (8f + 5f * (1f - k)), 1.6f + lift)), knee = (hip + foot) * 0.5f + way(new Vector3(-fx * 5f - 2f, s * 2f, 2f));
                MsLimb(hip, knee, 2.6f, 2.1f, dark, 9);
                MsLimb(knee, foot, 2f, 1.4f, CfSteel, 9);
                MsBlob(knee, x, y, Z, 2.5f, 2.5f, 2.5f, CfVolt);
                MsBlob(foot, x, y, Z, 2.9f, 2.3f, 1.6f, dark);
            }
            bool idle = msGunShot > 1f && run < 0.2f;
            Vector3 tail = c - x * 12.5f + z * 2f;
            MsLimb(tail, tail + way(new Vector3(-7f, 7f * Mathf.Sin(t * (idle ? 24f : 12f)) * (idle ? 0.9f : 0.4f), 8f)), 1.2f, 0.5f, CfVolt, 7);
            float o = 1.05f * msGunHead;
            var head = BmBone.Along(c + x * 6f + z * 9.5f - Vector3.right * (0.5f * msGunKick), new Vector3(1f, 0f, 0.02f), new Vector3(0f, idle ? 0.26f * Mathf.Sin(t * 3f + m.Id) : 0f, 1f));
            MsLimb(c + x * 6f, head.O, 3f, 2.6f, dark, 9);
            BmHang("head", head, 0f, o);
            Rgba eye = msGunWarn ? (msGunBlink ? SnAmber : SnAmber.Darkened(0.5f)) : Game.SentryColor;
            bmHot = eye.Mix(SnSteel0, 1f - msGunEye);
            BmHang("eye", head, 0f, o);
            bmHot = default(Rgba);
            for (int b = 0; b < 2; b++)
            {
                var gun = head;
                gun.O = head.At(new Vector3(4.6f - (b == msGunBarrel ? msGunKick : 0f), b == 0 ? 4.4f : -4.4f, -2.4f));
                BmHang("barrel", gun, 0f, o);
                if (b != msGunBarrel || msGunShot >= 0.07f)
                    continue;
                gun.O = gun.At(new Vector3(17f, 0f, 0f));
                BmHang("flash", gun, 2f, 0.5f + 0.8f * (1f - msGunShot / 0.07f));
            }
            for (int s = -1; s <= 1; s += 2)  // its ears, back as it runs
            {
                Vector3 e = head.At(new Vector3(-2f, s * 5f, 5f));
                MsSpike(e, e + head.Way(new Vector3(-3f - 3f * run, s * 2.4f, 7f - 2f * run)), 2.4f, plate, 7);
            }
        }

        // --- All of them ---------------------------------------------------------------------------------------------------------------

        /// KtTrails; `glow`: the additive pass.
        void CfDraw(bool glow)
        {
            if (!CfLook)
                return;
            CfSee();
            foreach (var c in cfCasts)
            {
                if (!game.Players.TryGetValue(c.Who, out var p) || LaunchHides(p))
                    continue;
                float a = Mathf.Max(0f, CfNow - c.T0);
                switch (c.Id)
                {
                    case AbilityId.Shockwave: CfLeap(c, p, a, glow); break;
                    case AbilityId.Starburst: CfPinwheel(c, p, a, glow); break;
                    case AbilityId.Turret: CfWhistle(p, a, glow); break;
                    default: CfBossCast(c, p, a, glow); break;
                }
            }
            foreach (var fx in CfParts(CardPart.Blink))
                CfLiveWire(fx, glow);
            foreach (var fx in FxOf(FxKind.Shockwave))
                if (fx.Kind == FxKind.Shockwave)
                    CfQuake(fx, glow);
            foreach (var fx in FxOf(FxKind.Sentry))
                if (fx.Kind == FxKind.Sentry && fx.Pos2.X != 1f)
                    CfDogLands(fx, glow);
            CfRedHot(glow);
            CfShots(glow);
            CfBossDraw(glow);
        }

        /// WorldEffects.cs: a CardMove with these looks off (flat, or effects off).
        void DrawCardMove(Effect fx, float f)
        {
            if (CfLook)
                return;
            var part = Game.CardPartOf(fx);
            float k = Mathf.Clamp01(fx.T / 0.35f);
            if (k >= 1f)
                return;
            if (part == CardPart.Blink)
            {
                Arc(fx.Pos, 30f * k, 3f, fx.Color.WithAlpha(1f - k), 32);
                Arc(fx.Pos2, 40f * k, 3f, fx.Color.WithAlpha(1f - k), 32);
                Line(fx.Pos, fx.Pos2, 3f * (1f - k), fx.Color.WithAlpha(0.7f * (1f - k)));
                return;
            }
            float r = part == CardPart.DiveHit ? fx.Pos2.X : 26f;
            if (part == CardPart.DiveHit)
                Circle(fx.Pos, r * (0.4f + 0.6f * k), fx.Color.WithAlpha(0.5f * (1f - k)), 40);
            Arc(fx.Pos, r * (0.3f + 0.9f * k), 3f, fx.Color.WithAlpha(1f - k), 32);
        }

        // --- Heard and felt -----------------------------------------------------------------------------------------------------------

        readonly HashSet<long> cfHeard = new HashSet<long>(), cfFelt = new HashSet<long>();

        /// A part of a move, `since` s ago: its sound, once.
        void CfSound(int id, int part, float since, Sfx sfx, int whose, V2 at)
        {
            if (since < 0f || since > 0.3f || !cfHeard.Add(id * 64L + part))
                return;
            bool mine = whose == game.MyId;
            sounds?.Play(new SoundCue { Sfx = sfx, Ally = !mine, Quiet = mine ? 0f : game.QuietAt(at) }, Time.unscaledTime);
        }

        /// And how it's felt, once: the picture held, and shaken.
        void CfBlow(int id, int part, float since, float stop, float shake)
        {
            if (since >= 0f && since < 0.2f && cfFelt.Add(id * 64L + part))
                ClipBlow(stop, shake);
        }

        static int CfKeyOf(Effect fx) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(fx);

        /// Juice.cs, each frame.
        void UpdateCardSounds()
        {
            if (game == null)
                return;
            CfSee();
            if (cfHeard.Count > 500)
                cfHeard.Clear();
            foreach (var c in cfCasts)
            {
                float a = CfNow - c.T0;
                V2 at = game.Players.TryGetValue(c.Who, out var p) ? p.Pos : c.At;
                if (c.Id == AbilityId.Overdrive && p != null)
                    for (int i = 0; i < 3; i++)
                        CfSound(c.Key, i, a - CfStrikeFirst - CfStrikeNext * i, CfStrikeSound(CfGripOf(p.Weapon.Id)), c.Who, at);
                else
                    CfBossSounds(c, a, at);
            }
            CfBossSounds();
        }

        static Sfx CfStrikeSound(CfGrip g) => g == CfGrip.Fist ? Sfx.KnuckleJab : g == CfGrip.Snap ? Sfx.ImpSnap : g == CfGrip.Magic ? Sfx.StaticCrackle : Sfx.KusariSnap;

        /// UpdateTankLooks, each frame: your own, felt as they land.
        void CfFeel()
        {
            var me = game.Me;
            if (me == null || !CfLook)
                return;
            CfSee();
            if (cfFelt.Count > 400)
                cfFelt.Clear();
            foreach (var c in cfCasts)
            {
                if (c.Who != me.Id)
                    continue;
                float a = CfNow - c.T0;
                switch (c.Id)
                {
                    case AbilityId.Overdrive:
                        for (int i = 0; i < 3; i++)
                            CfBlow(c.Key, i, a - CfStrikeFirst - CfStrikeNext * i, 0f, 2f + i);
                        CfBlow(c.Key, 3, a - CfHotAt + 0.06f, 0.03f, 6f);
                        break;
                    case AbilityId.Starburst: CfBlow(c.Key, 0, a - Game.NovaWind - Game.NovaSpin - 0.08f, 0.02f, 4f); break;
                    default: CfBossFeel(c, a); break;
                }
            }
            foreach (var fx in FxOf(FxKind.CardMove))
                if (fx.Kind == FxKind.CardMove && Game.CardOwnerOf(fx) == me.Id)
                    CfBossFeel(fx);
            foreach (var fx in FxOf(FxKind.Shockwave))
                if (fx.Kind == FxKind.Shockwave && (int)fx.Pos2.X == me.Id)
                    CfBlow(CfKeyOf(fx), 0, fx.T, 0.09f, 12f);
        }
    }
}
