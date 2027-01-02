using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Mender's Bow's Focus shot and Scatter, its Alt (Docs/Mockups/menders-bow-rework.html).
    ///
    /// Focus: once a draw is full, the jaws round your feet turn into a meter. A marker runs in from each end and back out
    /// (BowFocusPeriod for a round trip), the two meeting in a gold zone in the middle (the last BowFocusZone of the way). Let go while the marker is in
    /// the zone and the arrow is a Focus arrow (Defs.FocusArrow): it hits much harder, goes through everything, and
    /// carries a gust of wind that shoves every enemy near its path. Let go anywhere else and it's a plain full shot.
    /// The shooter's game runs the meter and decides (LocalBow); the host is told with the release (Msg.Input), like the
    /// draw time itself.
    ///
    /// Scatter (the weapon-action key): five small arrows in a fan (Defs.ScatterArrow), each stopping in the first enemy
    /// it meets. Your game sends Msg.WeaponDash (WeaponAlt.Scatter); the host checks the cooldown and looses them.
    public partial class Game
    {
        /// Its entry (SoldierWeapons, Soldier.cs): its numbers, its place in the lobby and its text.
        static WeaponDef MendersBowDef() => new WeaponDef
        {
            FireInterval = 0.9f, BotRange = 390f,
            Id = WeaponId.MendersBow, Charge = true, Kit = Kit.Soldier, Role = Role.Healer, Choice = 2, Sound = Sfx.ShotBow,
            Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.FireMendersBow(p, aim, muzzle, dmg, extra),
            Range = (g, p, w, x) => p.Def.BodyR + MathX.Lerp(BowTapReach, BowFullReach, g.LiveDraw(p)) * p.Stats.ShotSpeedMult,
            BotAlt = MendersBowBotAlt,
            Name = "Mender's Bow",
            Desc = "Primary Fire: Hold to draw, release to fire a piercing arrow that heals allies it passes.\n\nAlternative Fire: Loose five small arrows in a fan that heal allies they pass.",
            ExtraDesc = "+1 arrow nocked: a full draw also looses an extra arrow (half damage) in a tight fan",
        };

        /// Its upgrade card (SoldierCards, Soldier.cs).
        static UpgradeDef MendersBowCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.MendersBow }, MaxStacks = 2, Name = "Steady Draw", Desc = "The Mender's Bow reaches a full draw 20% sooner, and its arrows pierce 1 more",
            Apply = s => { s.BowDrawMult *= 0.8f; s.BowPierceBonus += 1; } };

        public const float BowFullDraw = 0.9f;   // a full draw (fire-rate upgrades shorten it)
        const float BowTapDmg = 8f, BowFullDmg = 40f, BowTapHeal = 5f, BowFullHeal = 20f;  // an arrow's damage and healing: a quick tap's, a full draw's
        const float BowTapSpeed = 450f, BowFullSpeed = 950f, BowTapReach = 500f, BowFullReach = 900f;  // ...and how fast and far it flies

        public const float BowFocusPeriod = 1.3f;  // the markers run in to the middle of the jaws and back out in this long
        public const float BowFocusZone = 0.2f;    // the gold zone: this share of each marker's way, at the middle
        public const float BowFocusDmg = 90f, BowFocusHeal = 30f, BowFocusSpeed = 1150f, BowFocusReach = 1100f;
        public const float BowWindR = 34f;         // the gust shoves enemies this close to the arrow's path (plus their size)
        public const float BowWindShove = 70f;     // this far (heavies half; bosses not at all)
        public const float BowWindHeavy = 0.5f;

        public const int ScatterArrows = 5;
        public const float ScatterFan = 0.7f;      // radians from one edge of the fan to the other (40 degrees)
        public const float ScatterDmg = 12f, ScatterHeal = 6f, ScatterSpeed = 820f, ScatterReach = 400f;
        public const float ScatterCd = 3f;
        const float ScatterHold = 0.25f;           // no shots for this long after the fan

        // --- The Focus bar (the shooter's game) ----------------------------------------------------------------

        bool bowFocusOut;           // the release this frame was in the zone (sent with it)

        /// Where the gold zone starts along the meter (0 at the jaws' ends, 1 at their middle): always the last
        /// BowFocusZone of it.
        public float BowZone => 1f - BowFocusZone;

        /// The marker on the meter, `sinceFull` seconds after the draw was full: 0 at the jaws' ends, 1 at their middle.
        public static float BowMarker(float sinceFull)
        {
            float ph = (float)(sinceFull / BowFocusPeriod - Math.Floor(sinceFull / BowFocusPeriod));
            return ph < 0.5f ? ph * 2f : 2f - ph * 2f;
        }

        /// The Focus bar is up: the Mender's Bow drawn to full.
        public bool BowFocusBar(Player p, float draw) => p.Weapon != null && p.Weapon.Id == WeaponId.MendersBow && draw >= BowFull(p);

        /// Letting go now would be a Focus shot: the marker is in the gold zone.
        public bool BowInZone(Player p, float draw)
        {
            if (!BowFocusBar(p, draw))
                return false;
            float m = BowMarker(draw - BowFull(p));
            return m >= BowZone;
        }

        /// Your last release, for the bar's look as it goes (Game/BowFocusLook.cs): counted, whether the bar was up, where
        /// the marker stood, and whether it was a Focus shot.
        public int BowReleases { get; private set; }
        public bool BowLastBar { get; private set; }
        public bool BowLastFocus { get; private set; }
        public float BowLastMarker { get; private set; }
        /// Your own Scatters loosed, counted (Game/ChargeCameraFx.cs kicks the screen on each).
        public int ScatterLooses { get; private set; }

        void NoteBowRelease(Player me, float draw)
        {
            if (me.Weapon.Id != WeaponId.MendersBow)
                return;
            BowReleases++;
            BowLastBar = BowFocusBar(me, draw);
            BowLastFocus = bowFocusOut;
            BowLastMarker = BowLastBar ? BowMarker(draw - BowFull(me)) : 0f;
        }

        /// Host: a Focus arrow leaves the bow (the volley's first arrow on a Focus release).
        Bullet FocusArrow(Player p, V2 muzzle, float aim, float dmg)
        {
            float d = BowFocusDmg * dmg;
            var b = SpawnBullet(Defs.FocusArrow, muzzle, V2.FromAngle(aim) * BowFocusSpeed, 0f, BowFocusReach / BowFocusSpeed, d, p.Id);
            b.HealAlly = BowFocusHeal * 9f / d;  // (HealAllyHit scales it by Dmg / 9)
            b.Pierce = 999;                      // through everything
            b.Bolts = true;
            b.Gusted = new HashSet<int>();
            return b;
        }

        /// Host, every tick: each Focus arrow's gust shoves the enemies near its path, once each.
        void TickBowWind(float dt)
        {
            foreach (var b in Bullets.Values)
            {
                if (b.Kind != Defs.FocusArrow || b.Gusted == null)
                    continue;
                V2 fwd = b.Vel.Normalized(), from = b.Pos - b.Vel * dt;
                foreach (var e in Enemies.Values)
                {
                    if (!Targetable(e) || b.Gusted.Contains(e.Id))
                        continue;
                    if (e.Pos.DistanceToSegment(from, b.Pos) > BowWindR + e.Radius)
                        continue;
                    b.Gusted.Add(e.Id);
                    V2 rel = e.Pos - b.Pos, across = new V2(-fwd.Y, fwd.X);
                    float side = Math.Sign(rel.X * across.X + rel.Y * across.Y);
                    if (side == 0f) side = e.Id % 2 == 0 ? 1f : -1f;
                    V2 push = (fwd * 0.8f + across * (side * 0.6f)).Normalized();  // on, and away to its side of the path
                    RockBack(e, push * BowWindShove);
                    if (!e.Def.IsBoss)
                        KnockEnemy(e, push * BowWindShove * (e.Def.Heavy ? BowWindHeavy : 1f));  // slides (Knock.cs)
                }
            }
        }

        // --- Scatter (the weapon-action key) -----------------------------------------------------------------------

        float scatterLocalCd;

        /// Your own Scatter's cooldown, for the arc under you.
        public float ScatterCooldown => Math.Max(0f, scatterLocalCd);

        /// Your game: the weapon-action key with the Mender's Bow. True when the key belongs to Scatter (pressed or not).
        bool LocalScatter(Player me, bool pressed, V2 aimAt, float dt)
        {
            scatterLocalCd -= dt;
            if (me.Weapon.Id != WeaponId.MendersBow)
                return false;
            if (pressed && scatterLocalCd <= 0f && !me.Downed && me.StunShots <= 0)
            {
                scatterLocalCd = ScatterCd;
                ScatterLooses++;
                bowDraw = -1f;                       // a draw in progress is dropped
                bowCd = BowRecoverOf(me) / FireRate(me);   // and the next one waits for a fresh arrow
                if (IsHost)
                    HostWeaponDash(MyId, WeaponAlt.Scatter, aimAt);
                else
                {
                    var w = Proto.Begin(Msg.WeaponDash);
                    w.Write(WeaponAlt.Scatter);
                    w.Write(aimAt);
                    session.SendToHost(Proto.End(w));
                }
            }
            return true;
        }

        /// Host: a player loosed a Scatter, aiming at `aimAt`.
        void HostScatter(Player p, V2 aimAt)
        {
            if (p.Weapon.Id != WeaponId.MendersBow || p.Downed || p.StunT > 0f || p.ScatterCd > 0f || p.SwallowT > 0f || State == MatchState.GameOver)
                return;
            p.ScatterCd = ScatterCd - 0.1f;  // (a little slack for the round trip)
            p.BowRelease = 0f;
            p.FireCd = Math.Max(p.FireCd, ScatterHold);
            V2 toward = aimAt - p.Pos;
            float aim = toward.Length > 1f ? toward.Angle : p.Aim;
            float d = ScatterDmg * p.Stats.DmgMult;
            for (int k = 0; k < ScatterArrows; k++)
            {
                float a = aim + ScatterFan * (k / (float)(ScatterArrows - 1) - 0.5f);
                var b = SpawnBullet(Defs.ScatterArrow, p.Pos + V2.FromAngle(a) * p.Def.BodyR, V2.FromAngle(a) * ScatterSpeed, 0f, ScatterReach / ScatterSpeed, d, p.Id);
                b.HealAlly = ScatterHeal * 9f / d;
                b.Pierce = 0;
                b.WeaponDmg = true;
            }
            BroadcastFx(FxKind.Spark, p.Pos + V2.FromAngle(aim) * (p.Def.BodyR + 10f), new Rgba(0.5f, 0.9f, 0.85f), 18f, 0.2f, Sfx.Pick);
        }

        /// Host, every tick: Scatter cools down.
        void TickScatter(float dt)
        {
            foreach (var p in Players.Values)
                p.ScatterCd = Math.Max(0f, p.ScatterCd - dt);
        }

        /// The Mender's Bow's Fire: draw and release. The longer the draw, the harder, faster and farther the arrow. Let go in
        /// the Focus bar's zone and the first arrow is a Focus arrow instead (MendersBow.cs).
        void FireMendersBow(Player p, float aim, V2 muzzle, float dmg, int extra)
        {
            float c = BowCharge(p, p.BowShotDraw);
            bool focus = p.BowShotFocus && c >= 1f;
            float baseDmg = MathX.Lerp(BowTapDmg, BowFullDmg, c), speed = MathX.Lerp(BowTapSpeed, BowFullSpeed, c), reach = MathX.Lerp(BowTapReach, BowFullReach, c);
            float heal = MathX.Lerp(BowTapHeal, BowFullHeal, c);
            // A full draw also looses an extra arrow (half damage) per extra projectile, in a tight fan.
            int arrows = c >= 1f ? 1 + extra : 1;
            for (int k = 0; k < arrows; k++)
            {
                float a = aim + (k == 0 ? 0f : (k % 2 == 1 ? 1f : -1f) * 0.07f * ((k + 1) / 2));
                if (k == 0 && focus)
                {
                    FocusArrow(p, muzzle, a, dmg);
                    continue;
                }
                float d = baseDmg * (k == 0 ? 1f : 0.5f);
                var b = SpawnBullet(Defs.ArrowShot, muzzle, V2.FromAngle(a) * speed, 0f, reach / speed, d * dmg, p.Id);
                b.HealAlly = heal * (k == 0 ? 1f : 0.5f) * 9f / d;  // HealAllyHit scales it by Dmg / 9 (so damage upgrades heal more too)
                b.Pierce += (c >= 1f ? 2 : c >= 0.5f ? 1 : 0) + p.Stats.BowPierceBonus;  // (Steady Draw: one more)
                b.Bolts = c >= 0.5f;  // a drawn arrow pierces: Ricochet flings bounce bolts off it
            }
            if (focus)
                BroadcastFx(FxKind.Spark, muzzle, new Rgba(1f, 0.85f, 0.35f), 26f, 0.3f, Sfx.Pick);
        }
    }
}
