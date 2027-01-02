using System;

namespace Arena
{
    /// The Blood Brawler's Alt, the Puppet Flail (Docs/BloodBrawler.md; the string itself: BloodBrawler.cs).
    ///   - The claws grab the enemy nearest the cursor (BfTarget), yank it in and swing it PuppetRounds times round you: it's harmless and
    ///     counts as thrown in the air (Launch.cs) while they have it. Whatever it sweeps over is hit once a round and knocked along its way
    ///     (the last round throws them up and out), and the puppet itself takes a little from each. Then it goes up over your head and down where
    ///     you aim: a crater.
    ///   - If the puppet dies on the way, the fists finish the swing and the slam without it.
    ///   - Heavies, bosses, what never moves, other players and what another player already carries aren't lifted: the fists hammer them twice
    ///     where they stand, the second blow with the same crater.
    ///   - You can walk and aim meanwhile, but not fire. A stun, going down or putting the weapon away drops it.
    /// Player.PuppetT (s since the press, 0: none), PuppetSrc, PuppetFrom, PuppetArc (the angle it starts from), PuppetTurns (rounds; 0: the
    /// hammering) and PuppetTo (where it lands) are replicated. PuppetAt and PuppetHigh say where it is: the host moves it there, and every
    /// screen draws it there on its own clock (Game/BloodBoxer3D.cs, BfCarry).
    public partial class Game
    {
        public const float PuppetCost = 0.04f, PuppetCooldown = 10f;  // (a share of your max health; from the press)
        public const float PuppetR = 112f, PuppetCrater = 80f, PuppetMin = 60f, PuppetFar = 200f;  // the swing's reach, the crater's, how near and far it can land
        public const float PuppetGrab = 0.17f, PuppetYank = 0.32f, PuppetRound = 0.49f, PuppetDrop = 0.32f, PuppetAfter = 0.3f;  // s: the claws close, it's swinging, a round, the slam's arc, the fists' way home
        public const float PuppetPound1 = 0.42f, PuppetPound2 = 0.86f;  // the hammering's two blows
        public const float PuppetBash = 2f, PuppetHurt = 0.8f, PuppetCrash = 6f, PuppetPoundMult = 3f;  // x the weapon's Damage: what it's swung into, itself for each, the crater, the first hammer blow
        public const float PuppetStun = 1f, PuppetCrashStun = 0.5f, PuppetHop = 0.4f;
        public const int PuppetRounds = 2;

        // FxKind.BsBlow codes (its Radius): the grab, something swung into, the crater (its Pos the middle), the first hammer blow.
        public const int BfCodeGrab = 30, BfCodeBash = 21, BfCodeCrash = 31, BfCodePound = 32;
        public const float BfBashFx = 0.4f, BfCrashFx = 1.6f;

        /// When the swinging stops, when the crater comes, and when the fists are home again (s after the press).
        public static float PuppetSpun(int turns) => PuppetYank + PuppetRound * turns;
        public static float PuppetLands(int turns) => turns == 0 ? PuppetPound2 : PuppetSpun(turns) + PuppetDrop;
        public static float PuppetOver(int turns) => PuppetLands(turns) + PuppetAfter;

        /// How far round it has been swung by `t`, picking up speed.
        public static float PuppetTurn(float t, int turns)
        {
            float u = MathX.Clamp01((t - PuppetYank) / (PuppetRound * Math.Max(1, turns)));
            return MathX.Tau * turns * (0.22f * u * u + 0.78f * u);
        }

        /// The slam's arc: 0 as it leaves the round, 0.5 over your head, 1 down.
        static float PuppetArcAt(float t, int turns)
        {
            float o = MathX.Clamp01((t - PuppetSpun(turns)) / PuppetDrop);
            return 0.55f * o * o * o + 0.45f * o;
        }

        /// Where it is at `t`, grabbed at `from`, for a player at `you`.
        public static V2 PuppetAt(V2 you, V2 from, float arc, int turns, V2 to, float t)
        {
            if (t < PuppetYank)
            {
                float k = MathX.Clamp01((t - PuppetGrab) / (PuppetYank - PuppetGrab));
                return V2.Lerp(from, you + V2.FromAngle(arc) * PuppetR, k * k * (3f - 2f * k));
            }
            if (t < PuppetSpun(turns))
                return you + V2.FromAngle(arc + PuppetTurn(t, turns)) * PuppetR;
            float o = PuppetArcAt(t, turns), off = 1f - (float)Math.Sin(Math.PI * o);
            return o < 0.5f ? you + V2.FromAngle(arc) * (PuppetR * off) : V2.Lerp(you, to, off);
        }

        /// How high its feet are off the floor at `t`.
        public static float PuppetHigh(float t, int turns)
        {
            if (t < PuppetSpun(turns))
                return 30f * MathX.Clamp01((t - PuppetGrab) / (PuppetYank - PuppetGrab));
            float o = PuppetArcAt(t, turns), z = 30f + 66f * (float)Math.Sin(Math.PI * o), d = Math.Max(0f, o - 0.5f) * 2f;
            return z * (1f - d * d * d);
        }

        /// Is it in some player's claws?
        bool IsPuppet(int id)
        {
            foreach (var p in Players.Values)
                if (p.PuppetT > 0f && p.PuppetTurns > 0 && p.PuppetSrc == id)
                    return true;
            return false;
        }

        /// Host: Alt with the Blood Brawler (`at`: the cursor).
        void HostPuppet(Player p, V2 at)
        {
            if (p.Weapon.Id != WeaponId.BloodBrawler || p.Downed || p.StunT > 0f || p.PuppetCd > 0f || p.PuppetT > 0f || State == MatchState.GameOver)
                return;
            var t = BfTarget(p, at, false, false) ?? BfTarget(p, at);  // (the cursor when Alt was pressed)
            if (t == null || !Targetable(t))
                return;
            if (!casting)
                PayHealth(p, p.MaxHp * PuppetCost, p.Weapon.Name);
            bool lifts = Skewerable(t);
            p.PuppetSrc = t.Id;
            p.PuppetFrom = p.PuppetTo = t.Pos;
            p.PuppetArc = AwayFrom(t.Pos, p.Pos, V2.FromAngle(p.Aim)).Angle;
            p.PuppetTurns = lifts ? PuppetRounds + p.Stats.PuppetRounds : 0;  // (Puppeteer: more)
            p.PuppetT = 0.001f;
            p.PuppetCd = PuppetCooldown;
            p.PuppetHits.Clear();
            float lands = PuppetLands(p.PuppetTurns);
            p.FireCd = Math.Max(p.FireCd, lands + 0.12f);
            p.BsTarget = t.Id;  // (the string carries on with it after)
            p.BsT = lands + BfThread;
            bsHits.RemoveAll(h => h.Owner == p.Id);  // (the claws let go of the move they were in)
            BroadcastFx(FxKind.BsBlow, t.Pos, new V2(t.Id, p.Id), BsRed, BfCodeGrab, PuppetOver(p.PuppetTurns), Sfx.BrawlerGrab);
        }

        /// Where a slam at `aimAt` comes down: short of the first wall on its way.
        V2 PuppetLanding(Player p, V2 aimAt)
        {
            V2 to = aimAt - p.Pos;
            V2 dir = to.LengthSq > 1f ? to.Normalized() : V2.FromAngle(p.Aim);
            float far = Math.Max(PuppetMin, Math.Min(PuppetFar, to.Length));
            V2 at = p.Pos;
            for (float d = 0f; d < far;)
            {
                d = Math.Min(far, d + 12f);
                V2 next = p.Pos + dir * d;
                if (FangHitsWall(next))
                    break;
                at = next;
            }
            return at;
        }

        /// Host, every tick (TickBloodBrawler) while the claws are at it.
        void TickPuppet(Player p, float dt)
        {
            if (p.StunT > 0f)
            {
                EndPuppet(p);
                return;
            }
            int turns = p.PuppetTurns;
            float was = p.PuppetT, t = p.PuppetT = was + dt, lands = PuppetLands(turns);
            Enemy e;
            if (p.PuppetSrc == 0 || !TryFoe(p.PuppetSrc, out e) || e.Hp <= 0f)
                e = null;  // (it died: the fists go on without it)
            if (turns == 0)
            {
                if (e != null)
                    p.PuppetTo = e.Pos;
                if (e != null && Targetable(e) && was < PuppetPound1 && t >= PuppetPound1)
                {
                    BsHurt(p, e, p.Weapon.Damage * p.Stats.DmgMult * PuppetPoundMult, AwayFrom(e.Pos, p.Pos, V2.FromAngle(p.Aim)));
                    BroadcastFx(FxKind.BsBlow, e.Pos, new V2(e.Id, p.Id), BsRed, BfCodePound, BfBashFx, Sfx.BrawlerFinisher);
                }
            }
            else if (t < lands)
            {
                if (PuppetArcAt(t, turns) < 0.5f)
                    p.PuppetTo = PuppetLanding(p, p.AimAt);
                if (e != null)
                {
                    if (t >= PuppetGrab)
                    {
                        e.Pos = ClampToArena(PuppetAt(p.Pos, p.PuppetFrom, p.PuppetArc, turns, p.PuppetTo, t), e.Radius);
                        e.AirT = e.AirMax = 0.4f;
                        e.AirFrom = 0f;  // (PuppetHigh has how high it is)
                        e.AirRestT = 0f;
                    }
                    e.KnockLeft = V2.Zero;
                    e.KnockSpeed = 0f;
                    Stun(e, 0.2f);
                }
                if (t > PuppetYank && was < PuppetSpun(turns))
                    SweepPuppet(p, e, was, t);
            }
            if (was < lands && t >= lands)
                CrashPuppet(p, e);
            if (t >= PuppetOver(turns))
                EndPuppet(p);
        }

        /// What the puppet (`e`; null: the fists alone) passed over since the last tick.
        void SweepPuppet(Player p, Enemy e, float was, float t)
        {
            int turns = p.PuppetTurns;
            float body = e != null ? e.Radius : 14f, at = p.PuppetArc + PuppetTurn(t, turns), moved = PuppetTurn(t, turns) - PuppetTurn(was, turns), dmg = p.Weapon.Damage * p.Stats.DmgMult;
            bool last = t > PuppetSpun(turns) - PuppetRound;
            foreach (var o in FoesInCircle(p.Pos, PuppetR + body, by: p.Id))
            {
                if (o == e || !Targetable(o) || p.PuppetHits.TryGetValue(o.Id, out float hit) && t - hit < PuppetRound * 0.75f)
                    continue;
                V2 rel = o.Pos - p.Pos;
                float slack = Math.Min(0.6f, (body + o.Radius) / Math.Max(40f, rel.Length)), back = MathX.WrapPi(at - rel.Angle);  // (how far behind the puppet it is)
                if (back < -slack || back > moved + slack)
                    continue;
                p.PuppetHits[o.Id] = t;
                V2 d = AwayFrom(o.Pos, p.Pos, V2.FromAngle(at)), along = new V2(-d.Y, d.X);
                BsHurt(p, o, dmg * PuppetBash, along);
                BroadcastFx(FxKind.BsBlow, o.Pos, new V2(o.Id, p.Id), BsRed, BfCodeBash, BfBashFx, Sfx.BrawlerJab);
                if (e != null)
                    BsHurt(p, e, dmg * PuppetHurt, -along);
                PushFoe(o, last ? d * 46f + along * 34f : along * 46f);
                if (Heavy(o))
                    continue;
                if (last)
                    Launch(o, PuppetHop);
                else
                    Stun(o, 0.25f);
            }
        }

        /// It comes down (or the second hammer blow does): everything round there.
        void CrashPuppet(Player p, Enemy e)
        {
            V2 at = p.PuppetTo;
            if (e != null && p.PuppetTurns > 0)
            {
                e.Pos = LayoutOn ? PushOutOfSolids(ClampToArena(at, e.Radius), e.Radius * 0.8f) : ClampToArena(at, e.Radius);
                e.AirT = 0f;
                e.AirRestT = LaunchRest;
                Stun(e, PuppetStun);
            }
            float dmg = p.Weapon.Damage * p.Stats.DmgMult * PuppetCrash;
            BroadcastFx(FxKind.BsBlow, at, new V2(p.PuppetSrc, p.Id), BsRed, BfCodeCrash, BfCrashFx, Sfx.BrawlerCrash);
            foreach (var o in FoesInCircle(at, PuppetCrater, by: p.Id))
            {
                if (!Targetable(o))
                    continue;
                V2 away = AwayFrom(o.Pos, at, V2.FromAngle(p.Aim));
                BsHurt(p, o, dmg, away);
                if (o == e)
                    continue;
                PushFoe(o, away * 40f);
                if (Heavy(o))
                    continue;
                Stun(o, PuppetCrashStun);
                Launch(o, PuppetHop);
            }
            p.PuppetSrc = 0;  // (let go)
        }

        /// Over, or cut short: whoever is still in the claws falls.
        void EndPuppet(Player p)
        {
            Enemy e;
            if (p.PuppetT >= PuppetGrab && p.PuppetTurns > 0 && p.PuppetSrc != 0 && TryFoe(p.PuppetSrc, out e))
            {
                e.AirT = e.AirMax = 0.2f;
                e.AirFrom = PuppetHigh(p.PuppetT, p.PuppetTurns);
                if (LayoutOn)
                    e.Pos = PushOutOfSolids(e.Pos, e.Radius * 0.8f);
            }
            p.PuppetT = 0f;
            p.PuppetSrc = p.PuppetTurns = 0;
            p.PuppetHits.Clear();
        }

        /// Your own game: Alt was pressed with the Blood Brawler (the host checks the rest).
        bool LocalPuppet(Player me, bool pressed, V2 aimAt)
        {
            if (me.Weapon.Id != WeaponId.BloodBrawler)
                return false;
            if (!pressed)
                return true;
            if (IsHost)
                HostWeaponDash(MyId, WeaponAlt.Puppet, aimAt);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(WeaponAlt.Puppet);
                w.Write(aimAt);
                session.SendToHost(Proto.End(w));
            }
            return true;
        }

        /// The Puppet Flail's part of a player's snapshot (SyncBloodBrawler).
        void SyncPuppet(NetSync s, Player p)
        {
            s.Float(ref p.PuppetT);
            s.Int(ref p.PuppetSrc);
            s.Byte(ref p.PuppetTurns);
            s.Float(ref p.PuppetArc);
            s.Vec(ref p.PuppetFrom);
            s.Vec(ref p.PuppetTo);
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): with others round it to swing one into, or at a heavy one.
        static bool BloodBrawlerBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var me = v.Me;
            if (late || me.PuppetT > 0f || me.PuppetCd > 0f)
                return false;
            var t = g.BfTarget(me, aimAt, false, false);
            if (t == null)
                return false;
            return g.Tap(g.EnemiesNear(me.Pos, PuppetR + 40f) >= 2 || g.EnemiesNear(t.Pos, PuppetCrater) >= 3 || Heavy(t), 10.5f);
        }
    }
}
