using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Twin Pistols' Alt: Downpour (Docs/TwinPistolsRework.md). A leap over them toward your cursor, upside down and spinning, both guns
    /// straight down: PourRounds rounds of PourDamage, spread evenly over whoever is within PourRadius px under you; the first one throws a light enemy
    /// up and out of the way (heavies and bosses only take the damage).
    ///   - PourWind s of crouch and run-up, then PourFlight s in the air, always PourFar px; nothing can hit you up there, then PourLand s on one knee.
    ///   - Your own game moves you (LocalDownpour: a dash whose speed it sets) and sends Msg.WeaponDash (WeaponAlt.Downpour); the host has the rounds.
    ///   - Over pits you fly; walls stop you; a stun or going down ends it. Ready again PourCd s after the press.
    /// Replicated: TpPour (s left of it) and TpCd (TwinPistols.cs); every screen draws the rounds from its clock (Game/Views/Models/PistolMoves.cs).
    public partial class Game
    {
        public const float PourWind = 0.24f, PourFlight = 1f, PourLand = 0.16f, PourTime = PourWind + PourFlight + PourLand;
        public const float PourRun = 26f, PourOver = 236f, PourFar = PourRun + PourOver;  // px: the run-up, the leap
        public const int PourRounds = 24, PourExtra = 7;
        public const float PourFrom = 0.52f, PourFor = 0.504f;  // s after the press the first round goes, and for how long
        public const float PourDamage = 9f, PourRadius = 66f, PourPush = 34f, PourAir = 0.42f, PourCd = 8f;

        /// How far along the leap you are `t` s after the press, px.
        public static float PourAt(float t)
        {
            float a = MathX.Clamp01(t / PourWind), b = MathX.Clamp01((t - PourWind) / PourFlight);
            return PourRun * a * a * (3f - 2f * a) + PourOver * 0.5f * (b * b * (3f - 2f * b) + b);
        }

        /// How many rounds `p` fires in a Downpour, and when (s after the press) round `i` of `n` goes.
        public int PourCount(Player p) => PourRounds + PourExtra * ExtraShots(p);
        public static float PourWhen(int i, int n) => PourFrom + PourFor * i / n;

        /// Host: a player pressed Alt with the Twin Pistols.
        void HostDownpour(Player p)
        {
            if (p.Weapon.Id != WeaponId.TwinPistols || p.Downed || p.StunT > 0f || p.SwallowT > 0f || p.TpCd > 0f || State == MatchState.GameOver)
                return;
            p.TpPour = PourTime;
            p.TpCd = PourCd;
            p.TpToss = 0f;  // (a gun in the air is caught)
            p.TpStep = 0;
            p.TpPourShots = 0;
            (p.TpPoured = p.TpPoured ?? new Dictionary<int, int>()).Clear();
            p.FireCd = Math.Max(p.FireCd, PourTime);
        }

        /// Host, every tick of it: up you go, and the rounds.
        void TickDownpour(Player p, float dt)
        {
            float was = PourTime - p.TpPour, now = was + dt;
            p.TpPour = Math.Max(0f, p.TpPour - dt);
            if (was < PourWind && now >= PourWind)
            {
                p.InvulnT = Math.Max(p.InvulnT, PourFlight);
                BroadcastSound(Sfx.LeapSlamJump);
            }
            int rounds = PourCount(p);
            while (p.TpPourShots < rounds && now >= PourWhen(p.TpPourShots, rounds))
            {
                if (p.TpPourShots % 6 == 0)
                    PropBlast(p.Pos, PourRadius, p.Id);  // sets barrels off (Props.cs)
                p.TpPourShots++;
                BroadcastSound(Sfx.TwinPistolsShot);
                PourRound(p);
            }
            if (was < PourWind + PourFlight && now >= PourWind + PourFlight)
                BroadcastSound(Sfx.StepThump);
        }

        /// One round down: for whoever under you has had the fewest.
        void PourRound(Player p)
        {
            Enemy at = null;
            int least = int.MaxValue;
            foreach (var e in FoesInCircle(p.Pos, PourRadius * p.Stats.ShotSizeMult, by: p.Id))
            {
                p.TpPoured.TryGetValue(e.Id, out int had);
                if (had < least)
                {
                    least = had;
                    at = e;
                }
            }
            if (at == null)
                return;
            p.TpPoured[at.Id] = least + 1;
            WeaponHurt(at, PourDamage * p.Stats.DmgMult, p.Id);
            if (least > 0 || at.Hp <= 0f)
                return;
            PushFoe(at, AwayFrom(at.Pos, p.Pos, V2.FromAngle(p.Aim)) * PourPush);
            if (!Heavy(at))
                Launch(at, PourAir);
        }

        // --- Your own game: the press, and the leap ---

        float pourT = -1f, pourLocalCd;  // s since you pressed it, under 0: not in it; the press's own short cooldown
        V2 pourDir;                      // the way you leap

        /// How far into your own Downpour you are, s (the look's clock on your screen; under 0: not in it).
        public float PourNow => pourT;

        /// Every tick (LocalWeaponAlt, Ninja.cs). True: the press was Downpour's.
        bool LocalDownpour(Player me, V2 aimAt, bool pressed, float dt)
        {
            pourLocalCd -= dt;
            if (pourT >= 0f)
            {
                float was = PourAt(pourT);
                pourT += dt;
                if (DashDir.DistanceTo(pourDir) > 0.01f)
                {
                    pourT = -1f;  // (an ability's own dash has taken over)
                    return false;
                }
                if (DashT <= 0f || me.Weapon.Id != WeaponId.TwinPistols || me.Downed || me.StunT > 0f)  // (landed, or cut short)
                {
                    pourT = -1f;
                    DashT = 0f;
                    return false;
                }
                dashSpeed = dt > 0f ? (PourAt(pourT) - was) / dt : 0f;
                return true;
            }
            if (!pressed || me.Weapon.Id != WeaponId.TwinPistols || pourLocalCd > 0f || me.TpCd > 0f || me.Downed || me.StunT > 0f || me.Parrying || HoldControls || DashT > 0f)
                return false;
            pourLocalCd = 0.3f;  // (the host's TpCd arrives with the next snapshot)
            DashDir = pourDir = AwayFrom(aimAt, me.Pos, V2.FromAngle(me.Aim));
            dashSpeed = 0f;
            DashT = PourTime;
            kickDash = false;
            pourT = 0f;
            if (IsHost)
                HostWeaponDash(MyId, WeaponAlt.Downpour, aimAt);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(WeaponAlt.Downpour);
                w.Write(aimAt);
                session.SendToHost(Proto.End(w));
            }
            return true;
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): over a pair or more, or a boss, with floor to land on.
        static bool TwinPistolsBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var me = v.Me;
            if (late || me.TpCd > 0f || v.ShootAt == null || v.ShootD > PourFar)
                return false;
            V2 dir = AwayFrom(v.ShootAt.Pos, me.Pos, V2.FromAngle(me.Aim)), land = me.Pos + dir * PourFar;
            bool worth = v.ShootAt.Def.IsBoss && v.ShootD > 90f || g.EnemiesNear(me.Pos + dir * PourAt(PourFrom + PourFor * 0.5f), 90f) >= 2;  // (24 rounds of 9 on them: more than it'd shoot meanwhile)
            return g.Tap(worth && g.VoidAt(land) < 0 && g.ClampToArena(land, me.Def.BodyR).CloserThan(land, 60f), 1f);
        }
    }
}
