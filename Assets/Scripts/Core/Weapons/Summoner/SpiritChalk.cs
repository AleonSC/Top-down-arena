using System;
using System.Collections.Generic;

namespace Arena
{
    /// What the Spirit Chalk draws.
    public enum ChalkMove : byte { None, Crane, Fox, Tiger, Breach }

    /// When each drawing does what, in seconds from the press: read by the rules below and by the look (Game/Views/Models/ChalkMoves.cs).
    public static class ChalkMotion
    {
        public const float CraneOff = 0.22f, CraneNext = 0.56f, FoxOff = 0.22f, FoxNext = 0.54f;  // it gets up and goes; the next press
        public const float TigerRear = 0.36f, TigerLeap = 0.58f, TigerLand = 0.8f, TigerNext = 1f, TigerDur = 1.6f;
        public const float BreachRing = 0.4f, BreachUp = 0.6f, BreachDown = 1.34f, BreachRain = 1.5f, BreachDur = 4.8f;  // the circle's drawn; the whale's out; it's back down; it rains

        /// How long the press's own effect is drawn.
        public static float Dur(ChalkMove m) => m == ChalkMove.Breach ? BreachDur : m == ChalkMove.Tiger ? TigerDur : 0.7f;
    }

    /// The Spirit Chalk (Healer Summoner; Docs/SpiritChalkRework.md; the look is Game/Views/Models/ChalkMoves.cs).
    ///   - Fire, Living Drawings: a chain of three (the step in Player.Combo, as the Twin Blades'), each drawn on the floor in front of you and up off it.
    ///     A crane flies through everyone toward your cursor, each once, then round to whoever is most hurt and mends them. A fox bounds from enemy to enemy,
    ///     ChalkBites bites in all, back onto the same one if it's alone. A tiger rears up and comes down on your cursor: hurts, shoves and launches.
    ///     ChalkWindow without a press and the chain starts over.
    ///   - Alt, Whale Breach (WeaponAlt.WhaleBreach): a circle at your cursor turns to deep water. A whale leaps out under the enemies there, throws them up and comes down on
    ///     them; what it threw up falls as rain that heals. Heavy enemies and bosses are hurt but not lifted.
    ///   - Warding Ink (a card): the drawings swallow the bullets they meet.
    /// Nothing of it is in the snapshot: FxKind.ChalkStep tells of a press, FxKind.ChalkLeg of each length a crane or a fox goes.
    public partial class Game
    {
        /// Its entry (SummonerWeapons, Summoner.cs): its numbers, its place in the lobby and its text.
        static WeaponDef SpiritChalkDef() => new WeaponDef
        {
            Damage = 14f, FireInterval = 0.56f, Reach = 450f, BotRange = 300f,
            Id = WeaponId.SpiritChalk, Kit = Kit.Summoner, Role = Role.Healer, Choice = 2, Sound = Sfx.None,
            BotAlt = SpiritChalkBotAlt,
            Range = (g, p, w, x) => ChalkReach(p),
            Name = "Spirit Chalk",
            Desc = "Primary Fire: Three drawings that get up off the floor. A crane flies through your enemies and round to heal whoever is most hurt, a fox bounds from enemy to enemy, then a tiger pounces on your cursor and throws them up.\n\nAlternative Fire: Whale Breach, the floor at your cursor turns to water and a whale leaps out under your enemies, then lands on them. Its spray falls as healing rain.",
            ExtraDesc = "the fox bites once more, and the crane and the tiger hit 15% harder",
            AreaDesc = "the tiger and the whale land 25% wider, the crane and the fox look 50% farther for their next enemy",
        };

        /// Its upgrade card (SummonerCards, Summoner.cs).
        static UpgradeDef SpiritChalkCard() => new UpgradeDef { Kind = CardKind.WeaponMod, Rarity = Rarity.Rare, Weapons = new[] { WeaponId.SpiritChalk }, MaxStacks = 1, Name = "Warding Ink", Desc = "Spirit Chalk's drawings swallow the enemy bullets they meet, and its whale every one over its water",
            Apply = s => s.ChalkWard = true };

        public const float ChalkWindow = 0.7f, ChalkCraneMend = 12f, ChalkCraneSpeed = 640f, ChalkFoxSpeed = 720f, ChalkTigerRadius = 110f, ChalkTigerReach = 300f;
        public const int ChalkBites = 3, ChalkCraneLegs = 5;
        public const float ChalkSpot = 54f, ChalkTigerSpot = 84f;  // how far in front of you they're drawn
        /// Each step against the weapon's Damage (14): 14, 14 a bite, 40.
        public static readonly float[] ChalkMult = { 1f, 1f, 40f / 14f };
        public const float WhaleCd = 10f, WhaleReach = 380f, WhaleRadius = 130f, WhaleLift = 20f, WhaleDamage = 50f;
        public const float WhaleRainRadius = 200f, WhaleRainTime = 3f, WhaleRainHeal = 12f;
        public static readonly Rgba ChalkColor = new Rgba(0.72f, 0.92f, 1f);

        const float CraneTouch = 24f, CraneHop = 190f, CraneWide = 1.1f, CraneMendReach = 800f, FoxSeek = 170f, FoxHop = 240f, FoxTouch = 44f;
        const float TigerShove = 52f, TigerAir = 0.55f, WhaleIn = 0.18f, WhaleShove = 66f, WhaleAir = 0.5f, ChalkEats = 34f;

        /// How far from you they go (Piercing Rounds stretch it).
        public static float ChalkReach(Player p) => 450f * PierceReach(p);
        public static int ChalkStepId(int owner, ChalkMove m) => owner * 16 + (int)m;

        /// A leg's Radius: whose, which drawing of theirs, what it is, and whether it's on its way home.
        static float ChalkLegId(int owner, int serial, ChalkMove m, bool home) => owner * 512 + (serial & 63) * 8 + (int)m * 2 + (home ? 1 : 0);
        public static void ChalkLegOf(float id, out int owner, out int serial, out ChalkMove m, out bool home)
        {
            int n = (int)(id + 0.5f);
            owner = n / 512; serial = n / 8 & 63; m = (ChalkMove)(n / 2 & 3); home = (n & 1) != 0;
        }

        /// Host: a drawing, from the press until it crumbles.
        class ChalkBeast
        {
            public int Owner, Serial, Left, Foe, Mate;  // (Left: legs or bites to go; Foe, Mate: who it's going for)
            public ChalkMove Move;
            public float T, LegT, LegDur, Dmg, Radius;
            public bool Out, Home, Done, Landed;        // off the floor; on its way to who it mends
            public V2 From, To, At, Dir, Aim;
            public readonly HashSet<int> Hit = new HashSet<int>();
            public readonly Dictionary<int, V2> Held = new Dictionary<int, V2>();  // (thrown up by the whale: where from its middle)
        }

        readonly List<ChalkBeast> chalkBeasts = new List<ChalkBeast>();
        int chalkSerial;
        float whaleLocalCd;  // your own game: until Whale Breach is ready again (LocalSummonerAlts)

        /// Host: one press of Fire: the next drawing of the chain. Extra projectiles: another bite, and a harder crane and tiger.
        void FireSpiritChalk(Player p, float aim, float dmg, int extra)
        {
            int last = TwinBladesMotion.StepOf(p.Combo), step = last >= 1 && last < 3 && p.ComboT > 0f ? last + 1 : 1;
            p.Combo = ((((p.Combo >> 3) + 1) & 31) << 3) | step;
            float next = step == 1 ? ChalkMotion.CraneNext : step == 2 ? ChalkMotion.FoxNext : ChalkMotion.TigerNext;
            p.FireCd = next / FireRate(p);
            p.ComboT = next + ChalkWindow;
            var move = (ChalkMove)step;
            V2 dir = V2.FromAngle(aim), to = p.AimAt - p.Pos;
            float spot = move == ChalkMove.Tiger ? ChalkTigerSpot : ChalkSpot;
            var b = new ChalkBeast
            {
                Owner = p.Id, Serial = ++chalkSerial & 63, Move = move, Dir = dir, At = ClampToArena(p.Pos + dir * spot, 8f),
                Dmg = p.Weapon.Damage * dmg * HomingCost(p) * ChalkMult[step - 1] * (move == ChalkMove.Fox ? 1f : 1f + 0.15f * extra),
                Left = move == ChalkMove.Fox ? ChalkBites + extra : ChalkCraneLegs,
                Aim = p.Pos + to.LimitLength(ChalkReach(p)),
            };
            if (move == ChalkMove.Tiger)
            {
                b.Aim = ClampToArena(p.Pos + dir * Math.Min(Math.Max(to.Length, ChalkTigerSpot + 30f), ChalkTigerReach * PierceReach(p)), 10f);
                b.Radius = ChalkTigerRadius * AreaMult(p);
                b.From = b.At; b.To = b.Aim;
            }
            chalkBeasts.Add(b);
            p.Run.ShotsFired++;
            ChalkStepFx(p, move, b.At, b.Aim, b.Radius, move == ChalkMove.Tiger ? Sfx.ChalkTiger : Sfx.ChalkDraw);
        }

        /// The whole press, drawn from its age: Radius says whose and which, the colour's alpha its size (px / 400).
        void ChalkStepFx(Player p, ChalkMove m, V2 from, V2 to, float size, Sfx sound) =>
            BroadcastFx(FxKind.ChalkStep, from, to, ChalkColor.WithAlpha(Math.Min(1f, size / 400f)), ChalkStepId(p.Id, m), ChalkMotion.Dur(m), sound);

        /// Host, every tick: what every drawing is doing.
        void TickChalk(float dt)
        {
            if (chalkBeasts.Count == 0)
                return;
            string src = CreditTo("weapon");
            for (int i = chalkBeasts.Count - 1; i >= 0; i--)
            {
                var b = chalkBeasts[i];
                Player p;
                float was = b.T;
                b.T += dt;
                if (!Players.TryGetValue(b.Owner, out p))
                    b.Done = true;
                else if (b.Move == ChalkMove.Breach)
                    WhaleGoes(p, b, was, dt);
                else if (b.Move == ChalkMove.Tiger)
                    TigerGoes(p, b);
                else if (b.Out)
                    ChalkGoes(p, b, dt);
                else if (b.T >= (b.Move == ChalkMove.Crane ? ChalkMotion.CraneOff : ChalkMotion.FoxOff))
                {
                    b.Out = true;
                    ChalkNextLeg(p, b);
                }
                if (b.Done)
                    chalkBeasts.RemoveAt(i);
            }
            dmgSrc = src;
        }

        // --- The crane and the fox ------------------------------------------------------------------------------------------------

        void ChalkNextLeg(Player p, ChalkBeast b)
        {
            bool crane = b.Move == ChalkMove.Crane;
            Enemy e = b.Left-- <= 0 ? null : crane ? CraneNext(p, b) : FoxNext(p, b);
            if (e == null && !crane && (b.Left < 0 || b.Hit.Count > 0))
            {
                b.Done = true;  // (the fox has had its bites, or has nobody left)
                return;
            }
            b.From = b.At;
            b.Foe = e == null ? 0 : e.Id;
            if (e != null)
                b.To = e.Pos;
            else if (!crane)
                b.To = ClampToArena(b.At + b.Dir * 90f, 8f);  // nobody about: it runs on
            else if (b.Hit.Count == 0 && b.Left == ChalkCraneLegs - 1)
                b.To = ClampToArena(b.At + b.Dir * Math.Max(150f, b.At.DistanceTo(b.Aim)), 8f);  // (straight out, for whoever it meets)
            else
            {
                var q = CraneMends(p, b.At);
                b.Home = true;
                b.Mate = q.Id;
                b.To = q.Pos;
            }
            float far = b.From.DistanceTo(b.To);
            b.LegT = 0f;
            b.LegDur = crane ? Math.Max(0.08f, far / (b.Home ? ChalkCraneSpeed * 0.85f : ChalkCraneSpeed)) : Math.Min(Math.Max(far / ChalkFoxSpeed, 0.14f), 0.5f);
            if (far > 4f)
                b.Dir = (b.To - b.From).Normalized();
            BroadcastFx(FxKind.ChalkLeg, b.From, b.To, ChalkColor, ChalkLegId(p.Id, b.Serial, b.Move, b.Home), b.LegDur, Sfx.None);
        }

        void ChalkGoes(Player p, ChalkBeast b, float dt)
        {
            b.LegT += dt;
            Enemy e;
            Player q;
            if (b.Foe != 0 && TryFoe(b.Foe, out e) && e.Hp > 0f)
                b.To = e.Pos;
            else if (b.Home && Players.TryGetValue(b.Mate, out q))
                b.To = q.Pos;
            b.At = b.From + (b.To - b.From) * MathX.Clamp01(b.LegT / b.LegDur);
            ChalkSwallows(p, b.At, ChalkEats);
            if (b.Move == ChalkMove.Crane)
                foreach (var f in FoesInCircle(b.At, CraneTouch, by: p.Id))
                    if (Targetable(f) && b.Hit.Add(f.Id))
                        ChalkHurts(p, b, f, b.Dir, Sfx.ChalkHit);
            if (b.LegT < b.LegDur)
                return;
            if (b.Home)
            {
                b.Done = true;
                if (Players.TryGetValue(b.Mate, out q) && !q.Downed)
                {
                    Heal(q, ChalkCraneMend, p);
                    BroadcastSound(Sfx.ChalkMend);
                }
                return;
            }
            if (b.Move == ChalkMove.Fox && b.Foe != 0 && TryFoe(b.Foe, out e) && Targetable(e) && e.Pos.CloserThan(b.At, FoxTouch + e.Radius))
            {
                b.Hit.Add(e.Id);
                ChalkHurts(p, b, e, b.Dir, Sfx.ChalkBite);
            }
            ChalkNextLeg(p, b);
        }

        /// The nearest it hasn't been through, ahead of it.
        Enemy CraneNext(Player p, ChalkBeast b)
        {
            bool first = b.Hit.Count == 0;
            float hop = first ? ChalkReach(p) : CraneHop * HomingSeek(p), wide = first ? 0.5f : CraneWide, reach = ChalkReach(p) + 40f;
            return NearestEnemy(b.At, e => !b.Hit.Contains(e.Id) && e.Pos.CloserThan(p.Pos, reach) && Math.Abs(MathX.WrapPi((e.Pos - b.At).Angle - b.Dir.Angle)) < wide, hop, p.Id);
        }

        /// First whoever is by your cursor, then the nearest it hasn't bitten, then the nearest again.
        Enemy FoxNext(Player p, ChalkBeast b)
        {
            float seek = HomingSeek(p), reach = ChalkReach(p) + 40f;
            if (b.Hit.Count == 0)
                return NearestEnemy(b.Aim, e => e.Pos.CloserThan(p.Pos, reach), FoxSeek * seek, p.Id);
            return NearestEnemy(b.At, e => !b.Hit.Contains(e.Id), FoxHop * seek, p.Id) ?? NearestEnemy(b.At, e => e.Id != b.Foe, FoxHop * 0.5f, p.Id) ?? NearestEnemy(b.At, FoxHop, p.Id);
        }

        /// Homing Rounds: they look half again as far a stack.
        static float HomingSeek(Player p) => 1f + 0.25f * p.Stats.Homing;  // (2 a stack)

        /// Who the crane goes round to: the most hurt of you all, or back to you.
        Player CraneMends(Player p, V2 from)
        {
            Player best = p;
            float low = p.Hp / p.MaxHp;
            if (!PvpOn)
                foreach (var q in Players.Values)
                    if (!q.Downed && q.Hp / q.MaxHp < low - 0.001f && q.Pos.CloserThan(from, CraneMendReach))
                    {
                        best = q;
                        low = q.Hp / q.MaxHp;
                    }
            return best;
        }

        void ChalkHurts(Player p, ChalkBeast b, Enemy e, V2 way, Sfx sound)
        {
            if (!b.Landed)
                p.Run.ShotsHit++;
            b.Landed = true;
            HurtEnemy(e, b.Dmg, p.Id);
            ModHit(e, p.Id, b.Dmg, Defs.ArcaneShot, way);
            if (sound != Sfx.None)
                BroadcastSound(sound);
        }

        /// Warding Ink: the enemy bullets they meet go into the drawing.
        void ChalkSwallows(Player p, V2 at, float r)
        {
            if (!p.Stats.ChalkWard)
                return;
            chalkAte.Clear();
            foreach (var s in Bullets.Values)
                if (Defs.IsEnemyShot(s.Kind) && !Defs.Unblockable(s.Kind) && s.Pos.CloserThan(at, r + s.Radius))
                    chalkAte.Add(s);
            foreach (var s in chalkAte)
            {
                BroadcastFx(FxKind.Spark, s.Pos, ChalkColor, 12f, 0.25f, Sfx.None);
                KillBullet(s.Id);
            }
        }
        readonly List<Bullet> chalkAte = new List<Bullet>();

        // --- The tiger ------------------------------------------------------------------------------------------------------------

        void TigerGoes(Player p, ChalkBeast b)
        {
            b.At = b.From + (b.To - b.From) * MathX.Clamp01((b.T - ChalkMotion.TigerLeap) / (ChalkMotion.TigerLand - ChalkMotion.TigerLeap));
            if (b.T >= ChalkMotion.TigerRear)
                ChalkSwallows(p, b.At, ChalkEats * 1.5f);
            if (b.T < ChalkMotion.TigerLand)
                return;
            b.Done = true;
            BroadcastSound(Sfx.ChalkPounce);
            foreach (var e in FoesInCircle(b.To, b.Radius, by: p.Id))
            {
                if (!Targetable(e))
                    continue;
                ChalkHurts(p, b, e, AwayFrom(e.Pos, b.To, b.Dir), Sfx.None);
                if (e.Hp <= 0f)
                    continue;
                PushFoeFrom(e, b.To, TigerShove, b.Dir);
                Launch(e, TigerAir);
            }
            PropBlast(b.To, b.Radius, p.Id);
        }

        // --- Whale Breach ---------------------------------------------------------------------------------------------------------------

        void HostWhale(Player p, V2 target)
        {
            if (AltBlocked(p, WeaponId.SpiritChalk, p.WhaleReadyAt))
                return;
            p.WhaleReadyAt = hostClock + WhaleCd - 0.1f;  // (a little slack for the caster's own timer)
            V2 at = ClampToArena(p.Pos + (target - p.Pos).LimitLength(WhaleReach * PierceReach(p)), 30f);
            chalkBeasts.Add(new ChalkBeast { Owner = p.Id, Serial = ++chalkSerial & 63, Move = ChalkMove.Breach, At = at, To = at, Dir = (at - p.Pos).Normalized(), Radius = WhaleRadius * AreaMult(p) });
            p.Combo = (p.Combo >> 3) << 3;  // (the chain starts over)
            p.FireCd = Math.Max(p.FireCd, 0.9f);
            p.Run.ShotsFired++;
            ChalkStepFx(p, ChalkMove.Breach, p.Pos, at, WhaleRadius * AreaMult(p), Sfx.ChalkRing);
        }

        void WhaleGoes(Player p, ChalkBeast b, float was, float dt)
        {
            const float up = ChalkMotion.BreachUp, down = ChalkMotion.BreachDown;
            if (was < up && b.T >= up)
            {
                BroadcastSound(Sfx.WhaleUp);
                b.Dmg = WhaleLift * p.Stats.DmgMult;
                foreach (var e in FoesInCircle(b.At, b.Radius, by: p.Id))
                {
                    if (!Targetable(e))
                        continue;
                    ChalkHurts(p, b, e, b.Dir, Sfx.None);
                    if (e.Hp <= 0f || StaysDown(e))
                        continue;
                    b.Held[e.Id] = e.Pos - b.At;
                    Launch(e, down - up, true);
                }
            }
            if (b.T >= up && b.T < down)
            {
                ChalkSwallows(p, b.At, b.Radius);
                float k = 1f - WhaleIn * MathX.Clamp01((b.T - up) / (down - up));
                foreach (var kv in b.Held)  // drawn in toward its middle while they're up
                {
                    Enemy e;
                    if (!TryFoe(kv.Key, out e) || !Targetable(e) || e.Stand != null)
                        continue;
                    e.Pos = ClampToArena(b.At + kv.Value * k, e.Radius);
                    if (LayoutOn)
                        e.Pos = PushOutOfSolids(e.Pos, e.Radius * 0.8f);
                    e.KnockLeft = V2.Zero;
                }
            }
            if (was < down && b.T >= down)
            {
                BroadcastSound(Sfx.WhaleDown);
                b.Dmg = WhaleDamage * p.Stats.DmgMult;
                foreach (var e in FoesInCircle(b.At, b.Radius, by: p.Id))
                {
                    if (!Targetable(e))
                        continue;
                    ChalkHurts(p, b, e, AwayFrom(e.Pos, b.At, b.Dir), Sfx.None);
                    if (e.Hp <= 0f)
                        continue;
                    PushFoeFrom(e, b.At, WhaleShove);
                    Launch(e, WhaleAir, true);
                }
                PropBlast(b.At, b.Radius, p.Id);
            }
            if (b.T < ChalkMotion.BreachRain)
                return;
            foreach (var q in Players.Values)
                if (!q.Downed && (!PvpOn || q == p) && q.Pos.WithinReach(b.At, WhaleRainRadius + q.Def.BodyR))
                    Heal(q, WhaleRainHeal * dt, p);
            b.Done = b.T >= ChalkMotion.BreachRain + WhaleRainTime;
        }

        /// WeaponDef.BotAlt: on two enemies together, or something big.
        static bool SpiritChalkBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var e = v.ShootAt;
            if (late || e == null || v.ShootD > WhaleReach || !g.Tap(g.whaleLocalCd <= 0f && (Heavy(e) || g.EnemiesNear(e.Pos, WhaleRadius) >= 2), 1f))
                return false;
            aimAt = e.Pos;
            return true;
        }
    }

    public partial class Player
    {
        public float WhaleReadyAt;  // host: when Whale Breach is ready again, on the host clock
    }
}
