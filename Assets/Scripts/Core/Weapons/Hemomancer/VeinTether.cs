using System;
using System.Collections.Generic;

namespace Arena
{
    /// Heartline, Vein Tether's Fire (picked from Docs/VeinTetherRework.md): a beam held on your aim, like a vein run into whoever is first on the line.
    ///   - Every HlTicks beam ticks it stays on the same enemy is a heartbeat: the beam swells a step (HlSteps at most), each HlStep more damage to that enemy.
    ///   - Move off them (HlSlack ticks), let go, or let them die, and what has built up bursts: HlBurstDmg a step in HlBurstR, shoving everyone; a full one throws them up.
    ///   - Ticks and bursts both heal as the Vein Tether does (BloodShotHit): VeinSteal of the damage, split with the nearest ally (VeinAlly).
    /// Whoever pierced shots or Barrage's extra beams touch is hurt, but only the main beam's first enemy has the heart. Every screen works the beam out for itself
    /// (BeamOn, BeamEnd); the beats and the burst are FxKind.Heartline. The look: Game/Views/Models/VeinMoves.cs.
    public partial class Game
    {
        /// Its entry (HemomancerWeapons, Hemomancer.cs): its numbers, its place in the lobby and its text.
        static WeaponDef VeinTetherDef() => new WeaponDef
        {
            Damage = 3.2f, FireInterval = 0.08f, Reach = 350f, Grow = 0.25f,
            Id = WeaponId.VeinTether, Kit = Kit.Hemomancer, Role = Role.Healer, Choice = 2, Sound = Sfx.VeinTetherHum,
            BotAlt = VeinTetherBotAlt,
            Range = (g, p, w, x) => p.Def.BodyR + w.Reach * (1f + w.Grow * x) * p.Stats.ShotSpeedMult,
            Name = "Vein Tether",
            Desc = "Primary Fire: Heartline, a draining beam that swells with every heartbeat you keep it on the same enemy, then bursts when you move off or let go. Its damage heals you and the nearest ally.\n\nAlternative Fire: Lamprey, a giant lamprey swallows everyone on a line, drinks from them three times, then pours the blood over your most hurt ally, healing everyone there (9 s cooldown).",
            ExtraDesc = "+25% beam length and +25% damage",
            AreaDesc = "the beam, its burst and the Lamprey 25% wider",
        };

        /// Its upgrade card (HemomancerCards, Hemomancer.cs).
        static UpgradeDef VeinTetherCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.VeinTether }, MaxStacks = 2, Name = "Red Thread", Desc = "15% more of the Vein Tether's damage heals",
            Apply = s => { s.VeinStealBonus += 0.15f; } };

        const float VeinThrobEvery = 0.4f;  // its held cue
        const float VeinSteal = 0.4f, VeinRange = 300f;

        public const float VeinBeamHalfWidth = 6f;  // (its length and damage a tick are the weapon's Reach and Damage)
        public const int HlTicks = 5, HlSteps = 3, HlSlack = 2;
        public const float HlStep = 0.25f, HlBurstDmg = 10f, HlBurstR = 62f, HlFxBeatTime = 0.45f, HlFxBurstTime = 1f;
        const float HlShove = 34f, HlAir = 0.35f;
        /// FxKind.Heartline's Pos2.Y: a beat, to this many steps; from HlFxBurst on, a burst of this many.
        public const int HlFxBurst = 10;

        class VeinBeam { public int Owner, Pierce; public float Aim, Range, Dmg, HalfWidth; public bool Lead; }

        readonly List<VeinBeam> pendingBeams = new List<VeinBeam>();
        readonly List<Enemy> beamHits = new List<Enemy>();
        readonly List<KeyValuePair<float, Enemy>> beamOrder = new List<KeyValuePair<float, Enemy>>();

        /// From FireHemomancer: one tick of the beam. It hits whatever is on your aim line right now, so you have to keep it on them.
        void FireVein(Player p, float aim, float dmg, int extra)
        {
            var w = p.Weapon;
            float k = 1f + w.Grow * extra;
            pendingBeams.Add(new VeinBeam
            {
                Owner = p.Id, Aim = aim, Range = w.Reach * k * p.Stats.ShotSpeedMult, Pierce = p.Stats.Pierce, HalfWidth = VeinBeamHalfWidth * AreaMult(p),  // Velocity Rounds stretch it
                Dmg = w.Damage * k * dmg * HomingCost(p) * (casting && !firingWeapon ? castPower : 1f),
                Lead = firingWeapon && !pendingBeams.Exists(b => b.Owner == p.Id && b.Lead),  // (Barrage's others come after it)
            });
        }

        /// Where a beam from `from` along `aim` stops: at the first enemy it can't pass (a shield, or the last it
        /// pierces), else at its full range. Fills `hits` (if given) with the enemies it touches, nearest first.
        /// The host uses real positions; screens pass `drawn` to use where enemies are drawn.
        public V2 BeamEnd(V2 from, float aim, float range, int pierce, List<Enemy> hits, bool drawn = false, int by = 0, float halfWidth = VeinBeamHalfWidth)
        {
            V2.Axes(aim, out V2 dir, out V2 side);
            beamOrder.Clear();
            foreach (var e in AllFoes(by: by))
            {
                if (!Targetable(e))
                    continue;
                V2 rel = (drawn ? e.Disp : e.Pos) - from;
                float along = rel.X * dir.X + rel.Y * dir.Y, across = Math.Abs(rel.X * side.X + rel.Y * side.Y), reach = e.Radius + halfWidth;
                if (across > reach || along < -e.Radius || along - e.Radius > range)
                    continue;
                float enter = along - (float)Math.Sqrt(Math.Max(0f, reach * reach - across * across));
                beamOrder.Add(new KeyValuePair<float, Enemy>(Math.Max(0f, enter), e));
            }
            beamOrder.Sort((a, b) => a.Key.CompareTo(b.Key));
            hits?.Clear();
            int left = pierce;
            foreach (var kv in beamOrder)
            {
                if (BlocksShot(kv.Value, from))
                    return from + dir * kv.Key;  // shields stop it cold
                hits?.Add(kv.Value);
                if (left-- <= 0)
                    return from + dir * kv.Key;
            }
            return from + dir * range;
        }

        /// Called from Collide with the swings: each beam tick hurts what's on the line, through the usual on-hit
        /// effects (weapon mods, legendaries) and Vein Tether's drain.
        void ResolveBeams()
        {
            foreach (var beam in pendingBeams)
            {
                Player p;
                if (!Players.TryGetValue(beam.Owner, out p) || p.Downed)
                    continue;
                V2 dir = V2.FromAngle(beam.Aim), from = p.Pos + dir * p.Def.BodyR;  // from your edge, like shots (so it ends where the aim line does)
                BeamEnd(from, beam.Aim, beam.Range, beam.Pierce, beamHits, false, p.Id, beam.HalfWidth);
                GateLockStrike(q =>  // a Warden gate's lock on the beam's line takes a hit too (Warden.cs)
                {
                    V2 rel = q - from;
                    float along = Dot(rel, dir), across = Math.Abs(Dot(rel, dir.Orthogonal()));
                    return along > -LockW / 2f && along < beam.Range + LockW / 2f && across < beam.HalfWidth + LockW / 2f;
                });
                p.Run.ShotsFired++;
                if (beamHits.Count > 0)
                    p.Run.ShotsHit++;
                HeldCue(p, beamHits.Count > 0 ? Sfx.VeinTetherDrain : Sfx.VeinTetherHum, VeinThrobEvery);  // the beam's throb, from the press and every 0.4 s while held (SpellWeaponSoundBank.cs)
                var h = p.Heart;
                foreach (var e in beamHits)
                {
                    float hit = beam.Dmg * (e.Id == h.Foe ? 1f + HlStep * h.Steps : 1f) * NinjaHitMult(p.Id, Defs.VeinShot, e);
                    HurtEnemy(e, hit, p.Id);
                    var pseudo = new Bullet { Pos = e.Pos, Vel = dir, Owner = p.Id, Dmg = hit, Kind = Defs.VeinShot };
                    BloodShotHit(pseudo, e, hit);
                    OnBulletHit(pseudo, e);
                }
                if (beam.Lead)
                    HlHolds(p, beam);
            }
            pendingBeams.Clear();
        }

        /// The main beam has ticked: is it still on the same one?
        void HlHolds(Player p, VeinBeam beam)
        {
            var h = p.Heart;
            Enemy on = null;
            foreach (var e in beamHits)
                if (e.Id == h.Foe)
                    on = e;
            if (on == null)
            {
                if (h.Foe != 0 && ++h.Missed < HlSlack)
                    return;
                HlLetsGo(p);
                if (beamHits.Count == 0)
                    return;
                on = beamHits[0];
                h.Foe = on.Id;
            }
            h.Missed = 0;
            h.At = on.Pos;
            h.Power = beam.Dmg / Math.Max(0.01f, p.Weapon.Damage);
            if (++h.Ticks < HlTicks)
                return;
            h.Ticks = 0;
            h.Steps = Math.Min(HlSteps, h.Steps + 1);
            BroadcastFx(FxKind.Heartline, on.Pos, new V2(p.Id, h.Steps), Defs.BulletColor(Defs.VeinShot), on.Id, HlFxBeatTime, Sfx.HeartlineBeat);
        }

        /// Host, every tick, for whoever has the Vein Tether or had somebody on it.
        void TickHeartline(Player p)
        {
            var h = p.Heart;
            if (h.Foe == 0)
                return;
            Enemy e;
            if (p.Downed || p.Weapon.Id != WeaponId.VeinTether)
                h.Clear();
            else if (!BeamOn(p) || !TryFoe(h.Foe, out e) || e.Hp <= 0f)
                HlLetsGo(p);
            else
                h.At = e.Pos;
        }

        /// The vein lets go of whoever it had: what it has built up in them bursts.
        void HlLetsGo(Player p)
        {
            var h = p.Heart;
            int steps = h.Steps;
            V2 at = h.At;
            float dmg = HlBurstDmg * steps * h.Power, r = HlBurstR * AreaMult(p);
            h.Clear();
            if (steps == 0)
                return;
            BroadcastFx(FxKind.Heartline, at, new V2(p.Id, HlFxBurst + steps), Defs.BulletColor(Defs.VeinShot), r, HlFxBurstTime, Sfx.HeartlineBurst);
            string src = CreditTo("weapon");
            bool was = firingWeapon;
            firingWeapon = true;
            V2 ahead = V2.FromAngle(p.Aim);
            foreach (var e in FoesInCircle(at, r, by: p.Id))
            {
                if (!Targetable(e))
                    continue;
                HurtEnemy(e, dmg, p.Id);
                BloodShotHit(new Bullet { Pos = e.Pos, Vel = ahead, Owner = p.Id, Dmg = dmg, Kind = Defs.VeinShot }, e, dmg);
                RockBack(e, AwayFrom(e.Pos, at, ahead) * HlShove);  // (only the ones too heavy to shove)
                if (StaysDown(e) || e.Hp <= 0f)
                    continue;
                ShoveFrom(e, at, HlShove, ahead);
                if (steps == HlSteps)
                    Launch(e, HlAir);
            }
            firingWeapon = was;
            dmgSrc = src;
            GateLockBlast(at, r, p.Id);  // Warden.cs
            PropBlast(at, r, p.Id);
        }

        /// Is this player's Vein Tether beam showing? (Each screen draws the beams itself.)
        public bool BeamOn(Player p) =>
            p.Weapon.Id == WeaponId.VeinTether && p.StunShots == 0 && !p.Downed && !p.ParryActive && (p.Id == MyId || !IsHost ? p.FiringSeen : p.Firing)
            && State != MatchState.GameOver && State != MatchState.Victory && !LampreyBusy(p);

        /// Who shares what `p`'s Vein Tether drinks: the nearest ally within VeinRange (null: it's all theirs). `drawn`: by where they're drawn.
        public Player VeinAlly(Player p, bool drawn = false)
        {
            Player ally = null;
            float best = VeinRange;
            foreach (var q in Players.Values)
            {
                float d = drawn ? q.Disp.DistanceTo(p.Disp) : q.Pos.DistanceTo(p.Pos);
                if (q == p || q.Downed || d >= best)
                    continue;
                ally = q;
                best = d;
            }
            return ally;
        }
    }

    public partial class Player
    {
        public readonly HeartPlay Heart = new HeartPlay();  // host: whom its Vein Tether is in (VeinTether.cs)
    }

    /// Host: one player's Heartline (VeinTether.cs).
    public class HeartPlay
    {
        public int Foe, Ticks, Steps, Missed;  // whom it's in; beam ticks since the last beat; how far it has swelled; ticks in a row it wasn't on them
        public float Power = 1f;
        public V2 At;
        public void Clear() { Foe = Ticks = Steps = Missed = 0; }
    }
}
