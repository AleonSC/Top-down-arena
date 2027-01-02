using System;
using System.Collections.Generic;

namespace Arena
{
    /// Spirit Fan (Healer Ninja): Updraft (picked from Docs/SpiritFanRework.md). A chain of three, run on by Fire held:
    ///   - Draw: the wind hauls everyone in a cone ahead of you (FanDrawHalf to either side, FanReachOf out) together into one clump, FanSpot;
    ///   - Lift: a scoop, and a whirlwind throws the clump up (Launch.cs) and turns it in the air;
    ///   - Downburst: you leap and bring the fan down on them: a blast FanBurstRadius wide that heals the allies in it.
    /// The Lift and the Downburst go for the clump while your cursor is by it (FanStick), else for your cursor, FanOut of the reach at most.
    /// Heavies, bosses and what never moves take the damage and stay where they are. Left alone for FanReset s, the chain starts over at the Draw.
    /// The host plays it (Player.Fan): FanTrigger starts a swing, TickSpiritFan lands it. Every screen gets one FxKind.FanStep a swing, FxKind.FanWhirl and
    /// FxKind.FanDownburst where the last two land, and FxKind.FanHit on whoever is hit (Game/Views/Models/FanMoves.cs). The Alt, the Great Fan: GreatFan.cs.
    public partial class Game
    {
        /// Its entry (NinjaWeapons, Ninja.cs): its numbers, its place in the lobby and its text.
        static WeaponDef SpiritFanDef() => new WeaponDef
        {
            Damage = 18f, FireInterval = FanBaseInterval, Reach = 250f, BotRange = 150f,
            Id = WeaponId.SpiritFan, Kit = Kit.Ninja, Role = Role.Healer, Choice = 1, Sound = Sfx.FanDraw,
            Range = (g, p, w, x) => FanReachOf(p),
            BotAlt = SpiritFanBotAlt,
            Name = "Spirit Fan",
            Desc = "Primary Fire: Updraft, a chain of three: draw every enemy ahead of you into one clump, throw it up in a whirlwind, then leap and bring the fan down on it, a blast that heals allies in it.\n\nAlternative Fire: Great Fan: your fan grows huge and sweeps everything in front of you: enemies are thrown back, their bullets turn into your own darts, and allies heal 10 (8 s cooldown).",
            ExtraDesc = "+15% damage and healing",
            AreaDesc = "the whirlwind and the Downburst 25% bigger",
            BarrageDesc = "+15% damage and healing per stack",
        };

        /// Its upgrade card (NinjaCards, Ninja.cs).
        static UpgradeDef SpiritFanCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.SpiritFan }, MaxStacks = 2, Name = "Gale Fan", Desc = "The Spirit Fan's Draw and Great Fan reach 25% farther, and it heals 30% more",
            Apply = s => { s.FanReachMult += 0.25f; s.FanHealMult += 0.3f; } };

        public const int FanDraw = 0, FanLift = 1, FanBurst = 2, FanSteps = 3, FanBroken = 3;  // the chain; a FanStep's step: FanBroken takes the last one back (a parry)
        public static readonly float[] FanGap = { 0.52f, 0.6f, 0.63f };  // s from each swing to the next
        static readonly float[] FanBusy = { 0.4f, 0.2f, 0.32f };         // ...and the least it can be, however fast you swing
        public static readonly float[] FanLands = { 0.16f, 0.16f, 0.3f };  // s into each swing that it hits (the Draw: who stands beside you; farther out, later)
        public static readonly float[] FanMult = { 1f, 22f / 18f, 60f / 18f };
        public const float FanBaseInterval = 0.58f;   // the weapon's FireInterval these times are for
        public const float FanPullFrom = 0.14f, FanPullTo = 0.4f, FanDrawHalf = 35f * MathX.Pi / 180f, FanOut = 0.56f;  // of the reach: how far out the clump is
        public const float FanWhirlTime = 0.8f, FanBurstTime = 0.95f, FanStepTail = 0.5f, FanHitTime = 0.2f;  // how long the effects last
        const float FanFar = 0.0006f, FanKnot = 20f, FanNear = 60f, FanStick = 90f, FanReset = 1f;  // s a px: the Draw's later hits; how tight the clump is, px; the nearest it is to you
        const float FanLiftR = 80f, FanBurstR = 110f, FanAir = 0.78f, FanSpin = 7.5f, FanShove = 44f, FanBurstHeal = 14f;
        const float FanMore = 0.15f;  // an extra projectile, or a Barrage: this much harder, and that much more healed
        const int FanHitFx = 12;      // claps of light a swing at most
        public static readonly Rgba FanJade = new Rgba(0.6f, 1f, 0.82f);

        /// How far the Draw goes (Velocity and Piercing Rounds, Gale Fan).
        public static float FanReachOf(Player p) => p.Weapon.Reach * p.Stats.ShotSpeedMult * PierceReach(p) * p.Stats.FanReachMult;

        /// How wide the Downburst is (Homing Rounds).
        public static float FanBurstRadius(Player p) => FanBurstR * AreaMult(p);

        /// How much harder it all hits and heals with extra projectiles and Barrage.
        public float FanPower(Player p) => 1f + FanMore * (ExtraShots(p) + p.Stats.Fan);

        float FanHealing(Player p) => p.Stats.FanHealMult * FanPower(p);

        /// Where the next swing goes: your cursor, or the clump if that's by it.
        V2 FanSpot(Player p)
        {
            var o = p.Fan;
            V2 d = p.AimAt - p.Pos;
            float reach = FanReachOf(p), len = d.Length;
            V2 dir = len > 1f ? d / len : V2.FromAngle(p.Aim);
            V2 at = ClampToArena(p.Pos + dir * Math.Max(FanNear, Math.Min(reach * FanOut, len)), 10f);
            return o.Step != FanDraw && at.CloserThan(o.Eye, FanStick) && o.Eye.CloserThan(p.Pos, reach) ? o.Eye : at;
        }

        /// Host, from TickPlayers with the weapon in hand and nothing in its way: the next swing of the chain.
        void FanTrigger(Player p)
        {
            var o = p.Fan;
            if (p.Firing && !o.Held)
                o.Want = true;
            o.Held = p.Firing;
            if (p.ParryActive || State == MatchState.GameOver)
            {
                o.Want = false;
                return;
            }
            if (!p.Firing && !o.Want || o.Swing >= 0 || p.FireCd > 0f)
                return;
            int step = o.Step;
            o.Want = o.Hit = false;
            o.Eye = FanSpot(p);
            o.From = p.Pos;
            o.Swing = step;
            o.Step = (step + 1) % FanSteps;
            o.T = o.Idle = 0f;
            o.Caught.Clear();
            p.FireCd = Math.Max(FanBusy[step], FanGap[step] * p.Weapon.FireInterval / (FanBaseInterval * FireRate(p)));
            p.Run.ShotsFired++;
            BroadcastFx(FxKind.FanStep, o.From, o.Eye, FanJade, p.Id * 10 + step, FanLands[step] + FanStepTail, step == FanDraw ? Sfx.FanDraw : step == FanLift ? Sfx.FanLift : Sfx.FanLeap);
        }

        /// Host, every tick the weapon is out: the swing under way, and the clump turning in the air.
        void TickSpiritFan(Player p, float dt)
        {
            var o = p.Fan;
            FanTurns(o, dt);
            if (o.Swing < 0)
            {
                if ((o.Idle += dt) > FanReset)
                    o.Step = FanDraw;
                return;
            }
            float was = o.T;
            o.T += dt;
            if (o.Swing == FanDraw)
            {
                FanDraws(p, was);
                if (o.T >= FanPullTo)
                    o.Swing = -1;
            }
            else if (o.T >= FanLands[o.Swing])
            {
                int step = o.Swing;
                o.Swing = -1;
                if (step == FanLift)
                    FanLifts(p);
                else
                    FanLandsOn(p);
            }
        }

        /// How much of its way into the clump an enemy has left, `t` s into the Draw.
        static float FanLeft(float t)
        {
            float u = MathX.Clamp01((t - FanPullFrom) / (FanPullTo - FanPullFrom));
            return 1f - u * u * (3f - 2f * u);
        }

        void FanDraws(Player p, float was)
        {
            var o = p.Fan;
            if (o.T < FanPullFrom)
                return;
            if (was < FanPullFrom)
                foreach (var e in FoesInCone(o.From, (o.Eye - o.From).Angle, FanDrawHalf, FanReachOf(p), by: p.Id))
                    if (Targetable(e))
                        o.Caught.Add(new FanCatch { Id = e.Id, At = FanLands[FanDraw] + e.Pos.DistanceTo(o.From) * FanFar });
            float k = FanLeft(was) <= 0.001f ? 0f : FanLeft(o.T) / FanLeft(was);
            for (int i = 0; i < o.Caught.Count; i++)
            {
                var c = o.Caught[i];
                Enemy e;
                if (!TryFoe(c.Id, out e) || !Targetable(e))
                    continue;
                if (!c.Done && o.T >= c.At)
                {
                    c.Done = true;
                    o.Caught[i] = c;
                    FanHits(p, e, FanDraw, AwayFrom(o.Eye, e.Pos, V2.FromAngle(p.Aim)), i);
                    RockBack(e, (o.Eye - e.Pos).Normalized() * RockHaul);  // (only the ones too heavy to draw in)
                }
                if (e.Hp <= 0f || e.Stand != null || StaysDown(e))
                    continue;
                V2 off = e.Pos - o.Eye;
                float d = off.Length, knot = Math.Min(d, FanKnot);
                if (d > knot)
                    FanPut(e, o.Eye + off * ((knot + (d - knot) * k) / d));
                Stun(e, 0.06f);
            }
        }

        void FanPut(Enemy e, V2 at)
        {
            e.Pos = ClampToArena(at, e.Radius);
            if (LayoutOn)
                e.Pos = PushOutOfSolids(e.Pos, e.Radius * 0.8f);
        }

        void FanHits(Player p, Enemy e, int step, V2 dir, int nth)
        {
            var o = p.Fan;
            if (!o.Hit)
                p.Run.ShotsHit++;  // (one hit a swing, however many it touches)
            o.Hit = true;
            float dmg = p.Weapon.Damage * FanMult[step] * p.Stats.DmgMult * FanPower(p);
            WindHit(e, dir);  // Wind.cs
            HurtEnemy(e, dmg, p.Id);
            ModHit(e, p.Id, dmg, Defs.GustShot, dir);  // weapon mods ride it
            if (nth < FanHitFx)
                BroadcastFx(FxKind.FanHit, e.Pos, new V2(p.Id, step), FanJade, e.Radius, FanHitTime, Sfx.None);
        }

        /// The Lift: everyone by the whirlwind goes up.
        void FanLifts(Player p)
        {
            var o = p.Fan;
            float r = FanLiftR * AreaMult(p);
            int n = 0;
            o.Up.Clear();
            o.Whirl = o.Eye;
            BroadcastFx(FxKind.FanWhirl, o.Eye, new V2(p.Id, 0f), FanJade, r, FanWhirlTime, Sfx.None);
            foreach (var e in FoesInCircle(o.Eye, r, by: p.Id))
            {
                if (!Targetable(e))
                    continue;
                FanHits(p, e, FanLift, AwayFrom(e.Pos, o.From, V2.FromAngle(p.Aim)), n++);
                Launch(e, FanAir, true);
                if (Airborne(e))
                    o.Up.Add(e.Id);
            }
            PropBlast(o.Eye, r, p.Id);
        }

        /// What the whirlwind holds goes round in it.
        void FanTurns(FanPlay o, float dt)
        {
            for (int i = o.Up.Count - 1; i >= 0; i--)
            {
                Enemy e;
                if (!TryFoe(o.Up[i], out e) || !Airborne(e) || !e.Pos.CloserThan(o.Whirl, FanLiftR * 2f))
                    o.Up.RemoveAt(i);
                else if (e.KnockLeft.IsZero)
                    FanPut(e, o.Whirl + (e.Pos - o.Whirl).Rotated(FanSpin * dt));
            }
        }

        /// The Downburst lands: on them, and they come down with it.
        void FanLandsOn(Player p)
        {
            var o = p.Fan;
            float r = FanBurstRadius(p);
            int n = 0;
            o.Up.Clear();
            BroadcastFx(FxKind.FanDownburst, o.Eye, new V2(p.Id, 0f), FanJade, r, FanBurstTime, Sfx.FanDownburst);
            foreach (var e in FoesInCircle(o.Eye, r, by: p.Id))
            {
                if (!Targetable(e))
                    continue;
                FanHits(p, e, FanBurst, AwayFrom(e.Pos, o.Eye, V2.FromAngle(p.Aim)), n++);
                if (Airborne(e))
                    SetAir(e, 0.05f, 0.05f);  // (slammed down)
                if (e.Hp > 0f)
                    PushFoeFrom(e, o.Eye, FanShove, V2.FromAngle(p.Aim));
            }
            PropBlast(o.Eye, r, p.Id);
            foreach (var q in Players.Values)
                if (q != p && !q.Downed && q.Pos.WithinReach(o.Eye, r + q.Def.BodyR))
                    FanHeals(p, q, FanBurstHeal);
        }

        void FanHeals(Player p, Player q, float amount)
        {
            Heal(q, amount * FanHealing(p), p);
            BroadcastFx(FxKind.OrbHeal, q.Pos, new V2(q.Id, 0f), FanJade, q.Def.BodyR, OrbHealTime, Sfx.None);  // (the Radiant Orb's: OrbMoves.cs)
        }

        /// Parry: a swing that hasn't landed yet is dropped, and comes again next.
        void ResetFanSwing(Player p)
        {
            var o = p.Fan;
            o.Want = false;
            if (o.Swing < 0 || o.Swing == FanDraw && o.Hit)
                return;
            o.Step = o.Swing;
            o.Swing = -1;
            p.FireCd = 0f;
            BroadcastFx(FxKind.FanStep, p.Pos, p.Pos, FanJade, p.Id * 10 + FanBroken, 0.1f, Sfx.None);
        }

        /// Down, put away, or gone into a Great Fan: the chain at its start.
        static void ClearSpiritFan(Player p)
        {
            var o = p.Fan;
            o.Swing = -1;
            o.Step = FanDraw;
            o.Want = false;
            o.Idle = 0f;
            o.Caught.Clear();
            o.Up.Clear();
        }
    }

    /// Host: one player's swings (SpiritFan.cs).
    public class FanPlay
    {
        public int Step, Swing = -1;  // the chain's next step; the one under way (-1: none)
        public float T, Idle;         // how far into it; how long since the last
        public bool Want, Held, Hit;
        public V2 From, Eye;          // where you stood as it began, and where it goes
        internal readonly List<FanCatch> Caught = new List<FanCatch>();  // who the Draw hauls in
        internal readonly List<int> Up = new List<int>();                // who the whirlwind holds...
        public V2 Whirl;                                                 // ...and where it stands
        public bool Busy => Swing >= 0 || Step != 0 || Want;
    }

    struct FanCatch
    {
        public int Id;
        public float At;   // s into the Draw that it's hit
        public bool Done;
    }

    public partial class Player
    {
        public readonly FanPlay Fan = new FanPlay();  // host: the Spirit Fan's chain (SpiritFan.cs)
    }
}
