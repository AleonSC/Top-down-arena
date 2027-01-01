using System;
using System.Collections.Generic;

namespace Arena
{
    /// One melee strike, waiting to land (host only). Swings are resolved inside Collide so a hit goes
    /// through the same on-hit pipeline as a bullet: weapon mods, legendaries, crits, lifesteal, kills.
    public class Swing
    {
        public int Owner;
        public float Aim, Reach, HalfArc, Dmg, Knock, Delay;  // Knock 0 = the weapon's normal shove, by its size (MeleeHit.cs)
        public bool NoKnock;          // dazes but doesn't shove (the Flurry's jabs)
        public int MaxTargets;        // 0 = everything in the arc; otherwise the nearest few (a Rapier's stab)
        public HashSet<int> Only;     // just these, by id (who the Rapier's Passata marked)
        public bool FollowAim;        // Aim is off wherever they're aiming as it lands (the Rapier)
        public float HealPerHit;      // the Quarterstaff: what each enemy it hits heals (StaffLanded)
        public float HealRange;
        public float HealSpin;        // heals allies near you once per swing (Censer)
        public bool Heavy, Silent;
        public bool FromWeapon;       // queued by the player's weapon (QueueSwing): the session recording credits its hits to the weapon
        public byte Great;            // a Greatsword hit (Game.GreatMove; GreatswordChain.cs): its hit cue, and the parry takes back one still winding up
        public int Waves;             // sword waves launched as it lands (the Greatsword's Crater with extra projectiles)
        public float WaveDmg;
        public byte StaffStep;        // a Quarterstaff step (QuarterstaffMotion; Quarterstaff.cs): its hits fill Radiance and heal
        public bool StaffRing;        // the Halo closing, or the Lantern Slam: bats every bullet in its ring out, and heals
        public bool Thrust;           // a forward jab (Lance, Halberd, Rapier): drawn as a thrust, not a sweep
        public float Stun;            // freezes what it hits for this long (not bosses)
        public float Launch;          // throws what it hits up in the air for this long (Launch.cs; not Heavies or bosses)
        public bool StarStun;         // the Stun is a plain stun (Daze.cs Stun: stars, not ice; the Arc Knuckles)
        public float Circle, CircleAt, Power;  // Circle > 0: hits everything within this radius of the point CircleAt px along the aim (the Warhammer's Slam); Power 0..1 is how strong it looks
        public float HalfWidth;       // > 0: hits a rectangle this wide either side of the aim line, out to Reach (Lance), not an arc
        public bool NoCut;            // doesn't cut bullets (the Ninja's Kusarigama: a chain, not a blade)
        public bool Deflect;          // bats enemy bullets in the arc back as your own (the Quarterstaff: it parries as it swings)
        public byte Kusari;           // a Kusarigama piece (Game.KusariCut ...; Kusarigama.cs): its sparks, and the parry takes back one still winding up
        public float Bleed;           // each hit bleeds for this much of its damage per second (Bear Totem)
        public float ClawSide;        // != 0: a bear-claw swipe, drawn as claw marks raking this way (+1 / -1)
        public bool LaunchAgain;      // throws up even what's in the air or only just down (the Bear Totem's Bear Rush)
        public bool Drive;            // shoves what it hits straight along its aim, not away from you (the Bear Totem's Bear Rush; BearClaws.cs)
        public int FromMinion;        // lands from this minion of yours, wherever it is by then, not from you (the Bear's part in a Maul or a Bear Rush)
        public float Tip;             // > 0: a whip (the Hemomancer's Blood Lash): hits beyond this distance crack for double
        public int Links;             // > 0: a Blood Lash step: hooks a chain on what it hits, this many links (BloodLash.cs)
        public float Taunt;           // taunts what it hits for this long (the Blood Lash's Snap)
        public int Sweep;             // > 0: one step of a sweep (Halberd): each enemy is hit once per sweep, however many steps reach it
        public bool NoFx;             // draws nothing itself (a Halberd step after the first: the first draws the whole sweep)
        public byte KatanaMove;       // a Katana cut (Katana.cs): 1 the dash, else 2 + the combo's step
        public bool FromSet;          // lands from From, not from where the swinger stands by then (the Katana's dash-cut, along the line you dashed)
        public V2 From;
        public Sfx Sound;             // played in place of the usual swing sound (the Katana's own: KatanaSoundBank.cs)
        public byte Treant;           // a Treant Rod step (TreantMove; TreantRod.cs): which way it shoves
        public float RootHeal;        // what an ally touched by the Treant Rod's root is healed
        public float RootHealArc;     // > 0: the Bramble Sweep: every ally in front of you, this far either side of your aim
        public bool Twin;             // a Twin Blades step (TwinBlades.cs): Twin Fang and the parry take back one still winding up
        public byte TwinKind;         // which step (1-5): its hit cue's sound and your hit-pause (TwinHitCue)
        public byte LightKind;        // a Lightbringer cut (1 Dawn, 2 Mercy, 3 Halo) or strike (a shaft or the column of sun; Lightbringer.cs): fills the gauge, heals what it falls on
        public float LightRing;       // > 0: Halo Turn's ring of light goes this far as it lands
        public bool LightRadiant;     // a Radiant Noon's column: double the healing, a ward on everyone in it
        public byte BoneStep;         // a Bone Guard combo step (1 Sweep, 2 Backhand, 3 Crush; BoneGuard.cs): its hits mark and charge
        public byte CenserStep;       // a Censer move (CnMove; Censer.cs): its hits light Embers, and the parry takes back one still winding up
        public byte LanceKind;        // a Lance move (LanceMove; Lance.cs): its hits are cued and spark, and what it shoves can Impact; the stance change takes back one still winding up
        public float LanceAcross;     // the Lance's Wide Sweep: the way its swing bats what it hits (LanceKnockDir)
        public byte Ham;              // a Warhammer step (1 Sweep, 2 Upswing, 3 Slam; Warhammer.cs): its hit cue and push, and the parry takes back one still winding up
        public Game.RapierBlow Rapier;  // a Rapier blow (Rapier.cs): its marks and Tempo; the parry and the switch take back one still winding up
        public float RapierSide;      // the Rapier's: how much of its push goes sideways
        public bool Skewer;           // stops enemy shots along its line, big ones too, a few of them (a Rapier's stab)
        public byte Halberd;          // a Halberd move (HbMove, or Game.HbHit...; Halberd.cs): its marks, and the parry and the switch take back one still winding up
        public bool Slice;            // a later part of the same move (a Halberd cut lands in slices): its first stands for it in the accuracy
        public byte Bulwark;          // a Bulwark Barrier hit (1-4 the chain, 6 Repulse; BulwarkBarrier.cs): the parry takes back a chain step still winding up
        public byte Knuckle;          // an Arc Knuckles hit (its KnuckleMove; ArcKnuckles.cs): the parry takes back one still winding up
        public bool Nun;              // a Nunchaku hit (Nunchaku.cs): a stick landing sounds Sfx.NunHit
        public byte Tessen;           // a Twin Tessen hit (its step * 10 + which of it; TwinTessen.cs): Breeze, its healing and petals
        public byte Vg;               // a Vowguard hit (Vowguard.cs): 1 a Valor link (lights Faith), 2 any other; the parry and the switch take back one still winding up
        public bool Nod;              // a Nodachi hit (Nodachi.cs): the parry and the stance switch take back one still winding up
        public byte Bo;               // a Bo Staff hit (BoStaff.cs): 1 pushes away from where it's struck, 2 straight ahead; the parry and the switch take back one still winding up
        public int BlastPress;        // != 0: a Blood Blast cut, this press's number: what it hits gets one blood stack per press (BloodBlast.cs)
    }

    /// The Knight: a melee class for every role. Its weapons swing instead of shooting, cutting small
    /// bullets out of the air; its abilities close the distance and keep it standing.
    public partial class Game
    {
        readonly List<Swing> pendingSwings = new List<Swing>();

        const float LeapRange = 320f, SlamRadius = 130f, SlamDamage = 50f;
        public const float LeapTime = 0.45f, LeapFxTail = 0.5f;  // the leap's length, and how long its look outlasts the stun (Game/LeapSlamLook.cs)
        public static readonly Rgba LeapBoomColor = new Rgba(0.6f, 0.78f, 1f);  // the landing's Boom: the Bulwark look draws its own impact
        const float WallCapacity = 400f, WallHalfArc = 1.05f;  // 120 degrees across; the capacity is shared out between the plates
        public const float RootHalfWidth = 22f, RootHeal = 10f;  // the Treant Rod's root (TreantRod.cs)
        // The Warhammer's Slam: a circle in front of you.
        public const float HammerRadius = 80f;
        /// How far in front of you the Warhammer's circle is centred, for a weapon reach (Reach upgrades push it out and, through the radius, widen it).
        public static float HammerCentre(float reach) => 0.53f * reach;
        /// The Warhammer's blast colour: it also marks the blast as the hammer's, so the screen's melee look (MeleeLooks.cs),
        /// which draws the whole slam itself, can leave it out.
        public static readonly Rgba HammerBoomColor = new Rgba(0.85f, 0.8f, 0.7f);
        /// The Warhammer's slam radius for this player: Reach upgrades widen it, and Quake Hammer.
        public static float HammerR(Player p) => HammerRadius * MeleeReach(p, p.Weapon.Reach) / p.Weapon.Reach * p.Stats.HammerAreaMult;

        int sweepCount;

        // --- Weapons ------------------------------------------------------------------

        /// Piercing Rounds on weapons that don't fire bullets that run out of pierce (melee, beams, cones, sprays, loops,
        /// sent companions, wards): each stack makes the weapon reach 15% farther.
        public const float PierceReachPerStack = 0.075f;  // per point of pierce: Piercing Rounds give 2 a stack (15%), Dark Matter 1
        public static float PierceReach(Player p) => 1f + PierceReachPerStack * p.Stats.Pierce;

        /// How far a melee weapon reaches (Piercing Rounds lengthen it 15% a stack).
        public static float MeleeReach(Player p, float baseReach) => baseReach * PierceReach(p) * (1f + p.Stats.HomingReach);  // Piercing Rounds and Homing Rounds reach farther

        /// A melee weapon's base swing reach (Defs; bots and tests use it).
        public static float MeleeRange(WeaponId w) => Defs.WeaponOf(w).Reach;

        Swing NewSwing(Player p, float aim, float reach, float arcDeg, float dmg)
        {
            return new Swing { Owner = p.Id, Aim = aim, Reach = MeleeReach(p, reach), HalfArc = arcDeg * MathX.Pi / 360f, Dmg = dmg };
        }

        /// A Knight weapon's attack. `extra` is the number of extra projectiles; each weapon uses them its own way.
        void FireKnightWeapon(Player p, float aim, float dmg, int extra)
        {
            p.SwingCount++;
            var w = p.Weapon;  // its Reach, Damage and Grow (Defs)
            switch (w.Id)
            {
                case WeaponId.Warhammer:
                    FireHammer(p, aim, dmg, extra);  // Hammer and Nail's next step (Warhammer.cs)
                    break;
                case WeaponId.Lance:
                    FireLance(p, aim, dmg, extra);  // the Breach's next step (Lance.cs)
                    break;
                case WeaponId.BulwarkBarrier:
                    FireBulwark(p, aim, dmg, extra);  // the chain's next step, or Repulse while braced (BulwarkBarrier.cs)
                    break;
                case WeaponId.Halberd:
                    FireHalberd(p, aim, dmg, extra);  // the stance's next step (Halberd.cs)
                    break;
                case WeaponId.Quarterstaff:
                    FireQuarterstaff(p, aim, dmg, extra);  // Sweep, Return Sweep, Halo, Lantern Slam (Quarterstaff.cs)
                    break;
                case WeaponId.Lightbringer:
                    FireLightbringer(p, aim, dmg, extra);  // Dawn, Mercy, Halo, Noon (Lightbringer.cs)
                    break;
                case WeaponId.Censer:
                    FireCenser(p, aim, dmg, extra);  // the chain's next step (Censer.cs)
                    break;
                case WeaponId.TwinBlades:
                    FireTwinBlades(p, aim, dmg, extra);  // the Crescent Waltz's next step (TwinBlades.cs)
                    break;
                case WeaponId.Greatsword:
                    FireGreatsword(p, aim, dmg, extra);  // the chain's next step (GreatswordChain.cs)
                    break;
                case WeaponId.Vowguard:
                    FireVowguard(p, aim, dmg, extra);  // the next step of the stance's chain (Vowguard.cs)
                    break;
                case WeaponId.ArcKnuckles:
                    FireArcKnuckles(p, aim, dmg, extra);  // the next punch, the Haymaker or the Counter Hammer (ArcKnuckles.cs)
                    break;
                case WeaponId.Rapier:
                    FireRapier(p, dmg, extra);  // the stance's next step (Rapier.cs)
                    break;
            }

        }

        /// Barrage on a Knight weapon: a sword wave per stack, fanned out to the sides.
        void FireKnightWaves(Player p, float aim)
        {
            if (p.Weapon.Id == WeaponId.Katana && p.KatanaStep < KatanaSlashes && (p.KatanaStep & 1) == 1)
                return;  // (its quick slashes come nine a second: every other one)
            for (int v = 1; v <= p.Stats.Fan; v++)
            {
                float a = aim + (v % 2 == 1 ? 1f : -1f) * 0.14f * ((v + 1) / 2);
                SpawnBullet(Defs.KnightWave, p.Pos + V2.FromAngle(a) * p.Def.BodyR, V2.FromAngle(a) * 650f, 0f, 0.5f, 9f * p.Stats.DmgMult, p.Id);
            }
        }

        /// Lightbringer: each enemy its swings hit fills the light gauge; full, the next Noon Sunburst is Radiant (Lightbringer.cs).
        public const int LightMax = 12;
        public const float LightRadiant = 2f;

        /// Queue a swing to land after its Delay; one the weapon throws (as it fires, or in a Katana step) is marked as the weapon's.
        void QueueSwing(Swing s)
        {
            s.FromWeapon = (firingWeapon || dmgSrc == "weapon") && !casting;
            pendingSwings.Add(s);
        }

        /// Called from Collide (after it clears its queues): land every swing that's due.
        void ResolveSwings()
        {
            for (int i = pendingSwings.Count - 1; i >= 0; i--)
            {
                var s = pendingSwings[i];
                s.Delay -= tickDt;
                if (s.Delay > 0f)
                    continue;
                pendingSwings.RemoveAt(i);
                Player p;
                if (Players.TryGetValue(s.Owner, out p) && !p.Downed)
                {
                    string was = CreditTo(s.FromWeapon ? "weapon" : null);
                    if (s.FollowAim)
                        s.Aim += p.Aim;
                    LandSwing(p, s);
                    dmgSrc = was;
                }
            }
        }

        static float Dot(V2 a, V2 b) => a.X * b.X + a.Y * b.Y;

        /// How much wider a cone reaches for a body of radius r at distance d (its edge counts, not just its centre);
        /// right on top of it (d up to 1 px), any direction does.
        static float BodySlack(float d, float r) => d > 1f ? (float)Math.Asin(Math.Min(1f, r / d)) : MathX.Pi;

        /// The enemy shots (blockable ones) on an arc: within band of radius from center (plus the shot's size), and
        /// within halfArc of aim. Added to into (not cleared first), for a wall or guard to stop them.
        void CollectShotsInArc(V2 center, float aim, float radius, float band, float halfArc, List<int> into)
        {
            foreach (var b in Bullets.Values)
            {
                if (!Defs.IsEnemyShot(b.Kind) || Defs.Unblockable(b.Kind))
                    continue;
                if (Math.Abs(b.Pos.DistanceTo(center) - radius) > band + b.Radius || AngleTo(center, b.Pos, aim) > halfArc)
                    continue;
                into.Add(b.Id);
            }
        }

        static float AngleTo(V2 from, V2 to, float aim) => Math.Abs(MathX.WrapPi((to - from).Angle - aim));

        // Reused by every swing (swings land one at a time, from ResolveSwings).
        readonly List<Enemy> swingHits = new List<Enemy>();
        readonly EnemyByDistance swingByDist = new EnemyByDistance();

        /// Nearest first from Origin (a reused comparer: no closure each swing).
        sealed class EnemyByDistance : IComparer<Enemy>
        {
            public V2 Origin;
            public int Compare(Enemy a, Enemy b) => a.Pos.DistanceSq(Origin).CompareTo(b.Pos.DistanceSq(Origin));
        }
        readonly List<Bullet> swingDeflected = new List<Bullet>();
        readonly List<int> swingCut = new List<int>();

        void LandSwing(Player p, Swing s)
        {
            Minion striker = null;
            if (s.FromMinion != 0 && !Minions.TryGetValue(s.FromMinion, out striker))
                return;
            V2 origin = striker != null ? striker.Pos : s.FromSet ? s.From : p.Pos, dir = V2.FromAngle(s.Aim);
            bool full = s.HalfArc >= MathX.Pi - 0.01f, box = s.HalfWidth > 0f, circle = s.Circle > 0f;
            V2 circleAt = origin + dir * s.CircleAt;
            for (int i = 0; i < s.Waves; i++)  // the Crater's sword waves (GreatswordChain.cs)
            {
                float f = s.Waves == 1 ? 0f : i * 2f / (s.Waves - 1) - 1f;
                var wave = SpawnBullet(Defs.KnightWave, origin + dir * p.Def.BodyR, V2.FromAngle(s.Aim + f * 0.25f) * 700f, 0f, 0.6f, s.WaveDmg, p.Id);
                wave.Pierce += 99;
            }
            if (s.NoFx)
            {
                if (!s.Silent && !((s.Twin || s.LanceKind > 0 || s.Knuckle > 0 || s.Nod || s.Bo > 0 || s.Vg > 0 || s.Ham > 0 || s.Halberd > 0 || s.CenserStep > 0 || s.StaffStep > 0 || s.Rapier != null) && s.Sound == Sfx.None))  // (a Twin Blades or Lance hit with no sound of its own: the step's is already playing)
                    BroadcastSound(s.Sound != Sfx.None ? s.Sound : Sfx.SwingHeavy);  // a Halberd sweep's or Twin Blades step's whoosh (its effect was sent at the click)
            }
            else if (s.ClawSide != 0f)
                BroadcastFx(FxKind.Claw, origin, origin + dir * s.Reach, BearClawColor, s.ClawSide * s.HalfArc, 0.2f,
                    s.Silent ? Sfx.None : s.Sound != Sfx.None ? s.Sound : Sfx.SwingLight);
            else if (circle && s.Great != 0)  // a Greatsword ring (the Crater, a skewered lot crashing)
                BroadcastFx(FxKind.Ring, circleAt, GreatRingColor, s.Circle, 0.4f, Sfx.GreatCrash);
            else if (circle)  // the Warhammer's slam: its power rides in the colour's alpha, its radius in the effect's
                BroadcastFx(FxKind.Jab, origin, circleAt, HammerBoomColor.WithAlpha(0.2f + 0.8f * s.Power), s.Circle, 0.26f, s.Silent ? Sfx.None : s.Sound != Sfx.None ? s.Sound : Sfx.SwingHeavy);
            else if (box)
                BroadcastFx(FxKind.Jab, origin, origin + dir * s.Reach, Defs.BulletColor(Defs.KnightSlash), s.HalfWidth, 0.26f,
                    s.Silent ? Sfx.None : s.Sound != Sfx.None ? s.Sound : Sfx.SwingHeavy);
            else
                BroadcastFx(FxKind.Slash, origin, origin + dir * s.Reach, s.Tip > 0f || s.Links > 0 || s.BlastPress != 0 ? LashRed : Defs.BulletColor(Defs.KnightSlash), s.Thrust ? -s.HalfArc : s.HalfArc, s.Heavy ? 0.24f : 0.16f,
                    s.Silent ? Sfx.None : s.Sound != Sfx.None ? s.Sound : s.Heavy ? Sfx.SwingHeavy : Sfx.SwingLight);

            // Who's in the arc (a Rapier's stab only takes the nearest few).
            var hits = swingHits;
            hits.Clear();
            foreach (var e in AllFoes(by: p.Id))  // (with PvP on, the other players too: Pvp.cs)
            {
                float d = e.Pos.DistanceTo(origin);
                if (s.Only != null && !s.Only.Contains(e.Id))
                    continue;
                if (circle)
                {
                    if (e.Pos.FartherThan(circleAt, s.Circle + e.Radius))
                        continue;
                    if (!BlocksShot(e, origin))
                        hits.Add(e);
                    else
                        WearShield(e, s.Dmg);
                    continue;
                }
                if (box)
                {
                    // The Lance's box: from your body out to its reach, HalfWidth either side of the aim line.
                    V2 rel = e.Pos - origin;
                    float along = Dot(rel, dir), across = Math.Abs(Dot(rel, dir.Orthogonal()));
                    if (along < (s.Skewer ? 0f : -e.Radius - p.Def.BodyR) || along > s.Reach + e.Radius || across > s.HalfWidth + e.Radius)
                        continue;
                    // A Katana dash-cut that runs past an enemy's centre cuts it from behind: a shield facing you can't stop it.
                    V2 blockFrom = s.KatanaMove == 1 && along < s.Reach ? origin + dir * s.Reach : origin;
                    if (!BlocksShot(e, blockFrom))
                        hits.Add(e);
                    else
                        WearShield(e, s.Dmg);
                    continue;
                }
                if (d - e.Radius > s.Reach)
                    continue;
                float slack = BodySlack(d, e.Radius);
                if (!full && AngleTo(origin, e.Pos, s.Aim) > s.HalfArc + slack && d > e.Radius + p.Def.BodyR)
                    continue;
                if (BlocksShot(e, origin))
                {
                    WearShield(e, s.Dmg);
                    continue;  // shields stop swords too (and wear)
                }
                hits.Add(e);
            }
            if (s.Only == null) GateLockStrike(q =>  // a Warden gate's lock in reach takes the swing as a target LockW wide (Warden.cs)
            {
                float lr = LockW / 2f;
                if (circle)
                    return q.WithinReach(circleAt, s.Circle + lr);
                if (box)
                {
                    V2 rel = q - origin;
                    float along = Dot(rel, dir), across = Math.Abs(Dot(rel, dir.Orthogonal()));
                    return along >= -lr - p.Def.BodyR && along <= s.Reach + lr && across <= s.HalfWidth + lr;
                }
                float d = q.DistanceTo(origin);
                if (d - lr > s.Reach)
                    return false;
                float slack = BodySlack(d, lr);
                return full || AngleTo(origin, q, s.Aim) <= s.HalfArc + slack || d <= lr + p.Def.BodyR;
            });
            if (s.Sweep > 0)
            {
                for (int i = hits.Count - 1; i >= 0; i--)
                    if (hits[i].SweepMark == s.Sweep)
                        hits.RemoveAt(i);  // already hit by an earlier step of this sweep
                foreach (var e in hits)
                    e.SweepMark = s.Sweep;
            }
            if (s.MaxTargets > 0 && hits.Count > s.MaxTargets)
            {
                swingByDist.Origin = origin;
                hits.Sort(swingByDist);
                hits.RemoveRange(s.MaxTargets, hits.Count - s.MaxTargets);
            }

            bool news = s.Rapier != null ? hits.Count > 0 && RapierLands(p, s, hits) : s.StaffStep > 0 ? StaffLanded(p, s, circleAt, hits) : s.CenserStep > 0 ? hits.Count > 0 && CenserLands(p, s, hits) : s.Halberd == 0 || hits.Count > 0 && HalberdLands(p, s, hits);  // a mark on each, what Hook caught, where Whirl sends them (Halberd.cs)
            if (s.FromWeapon)  // the session's accuracy counts the weapon's swings, not an ability's
            {
                if (!s.Slice)
                    p.Run.ShotsFired++;
                if (hits.Count > 0 && news && s.Halberd != HbHitWheel && s.Halberd != HbHitRend && s.CenserStep != (int)CnMove.Lifeline)
                    p.Run.ShotsHit++;
            }
            if (s.LightKind > 0)  // a Lightbringer cut or strike: the gauge and the strike's healing (Lightbringer.cs)
                LightLanded(p, s, circleAt, hits.Count);
            if (hits.Count > 0 && p.Weapon.Melee && !s.Silent)
                p.MeleeGraceT = MeleeContactGrace;  // you're in the thick of it: touching bodies don't hurt for a moment
            if (s.TwinKind == 5)
                BroadcastFx(FxKind.Ring, origin, TwinMoon, s.Reach, 0.35f, Sfx.None);  // the Moonfall lands
            if (hits.Count > 0 && s.TwinKind > 0)
                TwinHitCue(p, s.TwinKind, hits.Count);  // a Twin Blades step cut something: its sound, your hit-pause and shake (TwinBlades.cs)
            if (s.Great > 0)
                GreatLands(p, s, origin, hits);  // a Greatsword hit: its cue, who stays on the blade (GreatswordSkewer.cs)
            if (s.Ham > 0)
                HammerLands(p, s, hits);  // a mark on what the Warhammer struck, and its sound (Warhammer.cs)
            if (hits.Count > 0 && s.LanceKind > 0)
                LanceHitCue(p, (LanceMove)s.LanceKind, hits.Count);  // a Lance step hit something: its sound, your hit-pause and shake (Lance.cs)
            if (hits.Count > 0 && s.FromWeapon)
                MeleeBiteCue(p);  // the ones whose hits sounded like a miss (MeleeHit.cs)
            if (hits.Count > 0 && s.FromWeapon)
                MeleeWeightCue(p, hits.Count, s.Dmg);  // the melee weapons without a cue of their own: your hit-pause and shake (MeleeHit.cs)
            if (s.Nod && hits.Count > 0)
                BroadcastSound(Sfx.NodHit);  // the Nodachi bit something (the step's own sound was sent at the press)
            if (s.Bo > 0 && hits.Count > 0)
                BroadcastSound(Sfx.BoHit);  // the Bo Staff struck something (the step's own sound was sent at the press)
            if (s.Vg > 0 && hits.Count > 0)
            {
                VgLanded(p, s, hits.Count);  // a Vowguard link lights Faith (Vowguard.cs)
                BroadcastSound(Sfx.TwinHit);
            }
            if (s.Nun && hits.Count > 0)
                BroadcastSound(Sfx.NunHit);  // a Nunchaku stick landed (the step's own sound was sent at the press)
            if (s.Knuckle > 0)
                KnuckleLands(p, s, hits);  // an Arc Knuckles blow: up in the air, down again, its crack, your hit-pause and shake (ArcKnuckles.cs)
            if (s.Bulwark > 0 && hits.Count > 0)
                BulwarkLands(p, s, hits);  // a mark on what the Bulwark Barrier struck (BulwarkBarrier.cs)
            foreach (var e in hits)
            {
                float dmg = s.Dmg;
                bool crack = s.Tip > 0f && e.Pos.DistanceTo(origin) + e.Radius >= s.Tip;
                if (crack)
                    dmg *= LashCrack;
                dmg *= NinjaHitMult(p.Id, Defs.KnightSlash, e);  // Vanish's ambush (Ninja.cs)
                HurtEnemy(e, dmg, p.Id);
                if (s.Knuckle > 0)
                    KnuckleHitExtra(p, s, e);  // charged; kept up, driven down or thrown (ArcKnuckles.cs)
                Daze(e);  // a melee hit: it can't hit back for a split second (Daze.cs)
                float knock = MeleeKnockOf(s, p);  // by the weapon's size, unless the move has its own (MeleeHit.cs)
                ModHit(e, p.Id, dmg, Defs.KnightSlash, dir);
                if (s.Bleed > 0f)
                    ApplyBleed(e, dmg * s.Bleed, p.Id, true);  // KitWeapons.cs
                if (s.Stun > 0f && !e.Def.IsBoss && s.StarStun)
                    Stun(e, s.Stun);
                else if (s.Stun > 0f && !e.Def.IsBoss)
                {
                    Hold(e, s.Stun);
                }
                bool nailed = s.Ham == 3 && HamNail(e);  // the Warhammer's Slam on one in the air: straight down (Warhammer.cs)
                if (s.Launch > 0f && !nailed)
                    Launch(e, s.Launch, (s.TwinKind >= 4 || s.LaunchAgain) && e.Stand == null);  // up in the air (Launch.cs), after its own damage; the Twin Blades' last two keep up what their Low Reaper tripped, a Bear Rush's uppercut takes anything
                if (s.Kusari > 0)
                    BroadcastFx(FxKind.KusariHit, e.Pos, e.Pos + V2.FromAngle(s.Aim + (s.Kusari == KusariCut ? -1.2f : s.Kusari == KusariBackhand ? 1.2f : 0f)), KusariColor, s.Heavy ? 1.2f : 0.8f, 0.5f, Sfx.None);
                if (s.LanceKind > 0)  // a Lance step: drives straight ahead (the sweep bats along its swing), sparks, and arms Impact (Lance.cs)
                {
                    V2 away = (e.Pos - origin).Normalized(), kd = LanceKnockDir(s, away, dir);
                    if (knock > 0f && !Heavy(e))
                    {
                        KnockEnemy(e, kd * knock);
                        e.ImpactBy = p.Id + 1;
                        e.ImpactLast = -1;
                    }
                    else if (knock > 0f)
                        RockBack(e, kd * knock);
                    BroadcastFx(FxKind.LanceSpark, e.Pos, e.Pos + kd, LanceColor(p), LanceHeavy((LanceMove)s.LanceKind) ? 1f : 0.5f, 0.4f, Sfx.None);
                }
                else if (s.Ham > 0)  // the Warhammer's Sweep bats along its swing, the Slam throws out from its middle (Warhammer.cs)
                {
                    if (knock > 0f && !nailed)
                        PushFoe(e, HamKnockDir(s, (e.Pos - (circle ? circleAt : origin)).Normalized(), dir) * knock);
                }
                else if (s.Rapier != null)  // a cut outward and along its swing, a stab ahead (Rapier.cs)
                {
                    if (knock > 0f)
                        PushFoe(e, RapierKnockDir(s, AwayFrom(e.Pos, origin, dir), e.Pos - origin, dir) * knock);
                }
                else if (s.Treant > 0)
                {
                    if (knock > 0f)
                        PushFoe(e, TreantKnockDir(s, origin, circleAt, e.Pos, dir) * knock);
                }
                else if (s.Bo == 2)  // a Bo Staff's end driven into them: straight ahead
                {
                    if (knock > 0f)
                        PushFoe(e, dir * knock);
                }
                else if (s.Drive)
                {
                    if (!Heavy(e))
                        RushDrive(e, origin, dir, knock, p.Def.BodyR);  // (BearClaws.cs)
                    else
                        RockBack(e, dir * knock);
                }
                else if (knock > 0f)
                {
                    PushFoeFrom(e, s.Bulwark == 4 ? origin - dir * 60f : s.StaffStep > 0 ? circleAt : origin, knock, dir);  // (the Vault's kick goes ahead, the Lantern Slam throws out from its middle)  // slides (Knock.cs)
                }
                else if (knock < 0f && !Heavy(e))  // pulled in (Kusarigama), but never into you
                {
                    float d = Math.Max(e.Pos.DistanceTo(origin) + knock, e.Radius + p.Def.BodyR + 4f);
                    e.Pos = ClampToArena(origin + AwayFrom(e.Pos, origin, dir) * d, e.Radius);
                }
                else if (knock < 0f)
                    RockBack(e, AwayFrom(e.Pos, origin, dir) * knock);
                if (s.BlastPress != 0)
                    BlastLanded(p, e, s);  // a blood stack (BloodBlast.cs)
                if (s.Links > 0)
                    LashLanded(p, e, s, crack);  // the tip's taunt and the chains (BloodLash.cs)
                else if (s.Taunt > 0f)
                    TauntEnemy(p, e, s.Taunt);
            }
            if (s.Tessen > 0)
                TessenLanded(p, s, origin, hits.Count);  // Breeze, the healing, Tailwind and petals (TwinTessen.cs)
            if (s.KatanaMove > 0)
                KatanaLanded(p, s, hits);  // each cut's look, the hit cue (Katana.cs)
            if (s.BoneStep > 0)
                BoneClubLanded(p, s, hits);  // marks and the skeleton charge (BoneGuard.cs)
            if (s.HealSpin > 0f)
                foreach (var q in Players.Values)
                    if (q.Pos.CloserThan(origin, s.HealRange))
                        Heal(q, s.HealSpin, p);
            if (s.RootHeal > 0f)  // the root lash mends the allies it touches (not you)
                foreach (var q in Players.Values)
                {
                    if (q.Id == p.Id || q.Downed)
                        continue;
                    V2 rel = q.Pos - origin;
                    float along = Dot(rel, dir), across = Math.Abs(Dot(rel, dir.Orthogonal()));
                    bool touched = s.RootHealArc > 0f ? rel.Length < s.Reach + q.Def.BodyR && AngleTo(origin, q.Pos, p.Aim) < s.RootHealArc + BodySlack(rel.Length, q.Def.BodyR)
                        : along > -q.Def.BodyR && along < s.Reach + q.Def.BodyR && across < s.HalfWidth + q.Def.BodyR;
                    if (touched)
                        Heal(q, s.RootHeal, p);
                }

            if (s.Deflect)
                DeflectBullets(p, origin, s.Aim, s.Reach + p.Def.BodyR * 0.5f, s.HalfArc);
            else if (s.Skewer)
            {
                // The Rapier's stab skewers enemy bullets along its line (big ones too, never red aimed shots). They add no Tempo.
                int skewered = CutBullets(origin, s.Aim, s.Reach + p.Def.BodyR * 0.5f, 0f, true, RapierSkewerWidth, RapierSkewerMax + p.Stats.SkewerBonus);  // Duelist's Edge: one more
                if (skewered > 0)
                    BroadcastFx(FxKind.Spark, origin + dir * (s.Reach * 0.6f), new Rgba(1f, 1f, 1f), 14f, 0.2f, Sfx.None);
            }
            else if (!s.NoCut && circle)
                CutBulletsInCircle(circleAt, s.Circle * p.Stats.CutReachMult);  // the slam clears small bullets over its whole circle (Plate Armour: wider)
            else if (!s.NoCut)
                CutBullets(origin, s.Aim, (s.Reach + p.Def.BodyR * 0.5f) * p.Stats.CutReachMult, full ? MathX.Pi : s.HalfArc, false, s.HalfWidth);  // Plate Armour: farther out
        }

        const float DeflectSpeed = 520f, DeflectDamage = 12f;

        /// The Quarterstaff parries as it swings: enemy bullets in the arc (big orbs too, but never red aimed shots) are
        /// batted back out the way the staff was swinging, as the swinger's own holy shots.
        int DeflectBullets(Player p, V2 origin, float aim, float reach, float halfArc)
        {
            var hit = swingDeflected;
            hit.Clear();
            foreach (var b in Bullets.Values)
            {
                if (!Defs.IsEnemyShot(b.Kind) || Defs.Unblockable(b.Kind))
                    continue;
                if (b.Pos.FartherThan(origin, reach + b.Radius) || AngleTo(origin, b.Pos, aim) > halfArc)
                    continue;
                hit.Add(b);
            }
            foreach (var b in hit)
            {
                KillBullet(b.Id);
                V2 away = (b.Pos - origin).Normalized();
                if (away.IsZero)
                    away = V2.FromAngle(aim);
                SpawnBullet(Defs.HolyShot, b.Pos, away * DeflectSpeed, 0f, 1f, DeflectDamage * p.Stats.DmgMult, p.Id);
            }
            if (hit.Count > 0)
                BroadcastFx(FxKind.Spark, origin + V2.FromAngle(aim) * reach * 0.6f, new Rgba(1f, 0.92f, 0.6f), 26f, 0.25f, Sfx.Clang);
            return hit.Count;
        }

        /// Swings slice small enemy bullets out of the air (the Rapier's skewer stops big orbs too).
        /// Bosses' red aimed shots always get through.
        public const float RapierSkewerWidth = 14f;
        public const int RapierSkewerMax = 3;

        void CutBulletsInCircle(V2 at, float radius)
        {
            var cut = swingCut;
            cut.Clear();
            foreach (var b in Bullets.Values)
            {
                if (!Defs.IsEnemyShot(b.Kind) || Defs.Unblockable(b.Kind) || b.Kind != Defs.SmallShot && b.Kind != Defs.FastShot)
                    continue;
                if (b.Pos.WithinReach(at, radius + b.Radius))
                    cut.Add(b.Id);
            }
            foreach (int id in cut)
            {
                KillBullet(id);
            }
        }

        int CutBullets(V2 origin, float aim, float reach, float halfArc, bool all, float halfWidth = 0f, int max = int.MaxValue)
        {
            var cut = swingCut;
            cut.Clear();
            foreach (var b in Bullets.Values)
            {
                if (cut.Count >= max)
                    break;
                if (!Defs.IsEnemyShot(b.Kind) || Defs.Unblockable(b.Kind))
                    continue;
                if (!all && b.Kind != Defs.SmallShot && b.Kind != Defs.FastShot)
                    continue;
                if (halfWidth > 0f)
                {
                    V2 dir = V2.FromAngle(aim), rel = b.Pos - origin;
                    float along = Dot(rel, dir);
                    if (along < -b.Radius || along > reach + b.Radius || Math.Abs(Dot(rel, dir.Orthogonal())) > halfWidth + b.Radius)
                        continue;
                    cut.Add(b.Id);
                    continue;
                }
                if (b.Pos.FartherThan(origin, reach + b.Radius))
                    continue;
                if (halfArc < MathX.Pi && AngleTo(origin, b.Pos, aim) > halfArc)
                    continue;
                cut.Add(b.Id);
            }
            foreach (int id in cut)
            {
                KillBullet(id);
            }
            return cut.Count;
        }

        // --- Abilities ------------------------------------------------------------------

        /// The Knight: swings in FireKnightWeapon, abilities in KnightAbility. See KitDef (Classes.cs) for what each hook does.
        internal static readonly KitDef KnightKit = new KitDef
        {
            Id = Kit.Knight, Name = "Knight", Icon = "class_knight", HpMult = 1.05f,
            Blurb = "Melee. Holding fire swings instead of shooting, hitting every enemy in the arc and cutting small bullets out of the air in front of you (big orbs, mines and red aimed shots still get through). Armoured for the thick of it: 105% health plus Chainmail, a 15-point shield that takes half of every hit and refills 3 s after the last one (on a Tank it adds to Ironhide). A bigger parry shield: 30% wider and reaching further out.",
            Fire = (g, p, aim, dir, muzzle, dmg, extra) => g.FireKnightWeapon(p, aim, dmg, extra),
            Ability = (g, p, id, target) => g.KnightAbility(p, id, target),
            OnKill = (g, e) => { g.GauntletKill(e); g.KnuckleGrabKill(e); },  // a Challenged enemy's death sends the gauntlet back (Gauntlet.cs); a Chain Fist's catch takes half its cooldown off (ArcKnucklesChain.cs)
            OnShotHit = (g, b, e, hit) => g.RepulsedShotHit(b, e),  // the shots the Bulwark Barrier sends back striking (BulwarkBarrier.cs)
        };

        /// The Knight's weapons (swung in FireKnightWeapon).
        /// Each entry's Kit, Role and Choice place it in the lobby (Defs.Weapons gathers every class's list).
        internal static readonly WeaponDef[] KnightWeapons =
        {
            // Tank
            new WeaponDef { Id = WeaponId.Warhammer, Range = WarhammerRange, BotAlt = WarhammerBotAlt, Kit = Kit.Knight, Role = Role.Tank, Choice = 0, Damage = 60f, Reach = 110f, Grow = 75f, Melee = true, ExtraDesc = "+1 aftershock: another slam 0.2 s later, 40 px further out, at 60% damage. The swings reach 20 px further and hit 10% harder", Name = "Warhammer", FireInterval = 0.52f,
                Desc = "Primary Fire: Sweep their legs, swing them up into the air, then leap and drive them back into the floor.\n\nAlternative Fire: Batter Up: knock the nearest enemy like a ball, through everyone behind it (6 s cooldown)." },
            new WeaponDef { Id = WeaponId.Lance, Range = LanceRange, BotAlt = LanceBotAlt, Kit = Kit.Knight, Role = Role.Tank, Choice = 1, Damage = 14f, Reach = 178f, Grow = 30f, Melee = true, ExtraDesc = "The Breaching Thrust and Timber: +30 px reach, 24 px wider and +60 px knockback (Timber +30 px)", Name = "Lance", FireInterval = 0.24f,
                Desc = "Primary Fire: A four-step combo for each stance: the Shield stance keeps them off you, the Rush stance drives through them.\n\nAlternative Fire: Change stance with a move: vault over them into Rush, hook one onto your shield to go back (a boss hauls you in instead)." },
            new WeaponDef { Id = WeaponId.Halberd, BotAlt = HalberdBotAlt, Kit = Kit.Knight, Role = Role.Tank, Choice = 2, Damage = 30f, Reach = 200f, Grow = 30f, Melee = true, ExtraDesc = "+30 px reach and +10% damage on every move", Name = "Halberd", FireInterval = 0.6f,
                Desc = "Primary Fire: A chain of four by stance. Reaper sweeps the crowd in front and all round you. Pike thrusts down a line and splits the ground.\n\nAlternative Fire: Change stance with a move. Hook hauls the crowd into a line, Whirl bats it back out." },
            new WeaponDef { Id = WeaponId.BulwarkBarrier, BotAlt = BulwarkBarrierBotAlt, BotAltHold = true, Kit = Kit.Knight, Role = Role.Tank, Choice = 3, Damage = 12f, Reach = 80f, Grow = 15f, Melee = true, ExtraDesc = "+15 px reach and +10% damage on the chain, and +20% Repulse damage", Name = "Bulwark Barrier", FireInterval = 0.3f,
                Desc = "Primary Fire: A shield that stops every shot at your front. Two stabs, spike it into the floor, vault over it into them, then throw it: it bounces between enemies and comes back.\n\nAlternative Fire: Hold to brace and catch shots, let go to send them all back in one blast." },
            // Healer
            new WeaponDef { Id = WeaponId.Quarterstaff, BotAlt = QuarterstaffBotAlt, BotAltHold = true, Kit = Kit.Knight, Role = Role.Healer, Choice = 0, Damage = 12f, Reach = 145f, Melee = true, ExtraDesc = "Halo and the Lantern Slam 10% wider", Name = "Quarterstaff", FireInterval = 0.5f,
                Desc = "Primary Fire: Sweep, Return Sweep, a Halo all round you, then a Lantern Slam that throws enemies in the air. Swings bat bullets back and heal you and allies.\n\nAlternative Fire: With full Radiance, Gathering Light: drains every enemy near you to heal you and allies, then bursts." },
            new WeaponDef { Id = WeaponId.Lightbringer, Range = (g, p, w, x) => ShaftDist + ShaftRadius, BotAlt = LightbringerBotAlt, Kit = Kit.Knight, Role = Role.Healer, Choice = 1, Damage = 16f, Reach = 80f, Melee = true, ExtraDesc = "+1 shaft of sunlight on Dawn and Mercy, fanned out; Halo Turn cuts 15% harder; +30 px on its ring and the Noon column", Name = "Lightbringer", FireInterval = 0.5f,
                Desc = "Primary Fire: A four-step sword combo that drops healing shafts of sunlight, spins out a healing ring and ends in a column of sun.\n\nAlternative Fire: Searing Dawn, a sunburst that burns and stuns foes, pops shots and heals allies near you." },
            new WeaponDef { Id = WeaponId.Censer, BotAlt = CenserBotAlt, Kit = Kit.Knight, Role = Role.Healer, Choice = 2, Damage = 18f, Reach = 104f, Grow = 18f, Melee = true, ExtraDesc = "+18 px reach, +1 HP on every heal and +1 Ember", Name = "Censer", FireInterval = 0.26f,
                Desc = "Primary Fire: A four-step censer chain that heals allies, throws enemies in the air and leaves incense that makes enemy shots stray.\n\nAlternative Fire: Lifeline: haul an ally to your side through the crowd, heal them and send out a shockwave." },
            new WeaponDef { Id = WeaponId.Vowguard, BotAlt = VowguardBotAlt, Kit = Kit.Knight, Role = Role.Healer, Choice = 3, Damage = 16f, Reach = 115f, Melee = true, BotRange = 100f, ExtraDesc = "+15% damage and healing on every step", Name = "Vowguard", FireInterval = 0.3f,
                Desc = "Primary Fire: A sword and shield with two stances and chains you build in the lobby.\n\nAlternative Fire: Switch stance, with a Slam into Sanctuary or a Snap back to Valor." },
            // DPS
            new WeaponDef { Id = WeaponId.TwinBlades, BotAlt = TwinFangBotAlt, Kit = Kit.Knight, Role = Role.Dps, Choice = 0, Damage = 16f, Reach = 90f, Melee = true, ExtraDesc = "+1 crescent: the Rising Spiral and the Moonfall each launch a piercing wave, fanned out", Name = "Twin Blades", FireInterval = 0.18f,
                Desc = "Primary Fire: A five-step sabre combo that carries you forward, throws enemies in the air and ends in a leap down on them.\n\nAlternative Fire: Hurl both sabres, spinning, to follow your cursor and fly back." },
            new WeaponDef { Id = WeaponId.Greatsword, BotAlt = SkewerBotAlt, Kit = Kit.Knight, Role = Role.Dps, Choice = 1, Damage = 40f, Reach = GreatReach, Melee = true, ExtraDesc = "+1 sword wave: the Crater launches a piercing crescent", Name = "Greatsword", FireInterval = 0.5f,
                Desc = "Primary Fire: An eight-step flurry with a sword too heavy to stop. It drags you along, throws enemies in the air and ends in a crater.\n\nAlternative Fire: Skewer up to five enemies on the blade and hurl them at your cursor. In a boss or a heavy it sticks fast: you wrench it out and leap off." },
            new WeaponDef { Id = WeaponId.Rapier, BotAlt = RapierBotAlt, Kit = Kit.Knight, Role = Role.Dps, Choice = 2, Damage = 18f, Reach = 130f, Melee = true, ExtraDesc = "+1 enemy for every stab of Point, and +10% damage on every other move", Name = "Rapier", FireInterval = 0.36f,  // the Thrust; Tempo makes every move quicker (Rapier.cs)
                Desc = "Primary Fire: A chain of four by stance. Point stabs down one line, Edge cuts all round you. Every hit builds Tempo, which speeds you up.\n\nAlternative Fire: Change stance with a move. Passata spins straight through the crowd, Riposte sends shots back and lunges." },
            new WeaponDef { Id = WeaponId.ArcKnuckles, BotAlt = ArcKnucklesBotAlt, Kit = Kit.Knight, Role = Role.Dps, Choice = 3, Damage = 22f, Reach = 80f, Melee = true, ExtraDesc = "+1 aftershock: the Meteor Hammer and the Counter Hammer slam again 0.2 s later, 40 px farther out (60% damage)", Name = "Arc Knuckles", FireInterval = 0.24f,
                Desc = "Primary Fire: Sky Breaker: jab, cross, hook, an uppercut that takes the group up in the air with you, a flurry up there, then both fists down like a meteor.\n\nAlternative Fire: Chain Fist, any time, even in mid-air: your gauntlet flies out on its chain and reels an enemy in (or you, to a heavy one). Your next punch throws it through the others. Kill what you caught and half the cooldown comes back." },
        };

        /// The Knight's own upgrade cards: Rare upgrades of its 1st abilities (RequiresAbility), and cards for its weapons
        /// (Weapons) or the whole class (Kit). Upgrades.All gathers every class's list (Docs/UpgradePools.md).
        internal static readonly UpgradeDef[] KnightCards =
        {
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.ShieldWall, MaxStacks = 2, Name = "Tower Shield", Desc = "Shield Wall covers 160° and its plates take 50% more before they break",
                Apply = s => { s.WallArcMult += 0.33f; s.WallCapMult += 0.5f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.LeapSlam, MaxStacks = 2, Name = "Earthshaker", Desc = "Leap Slam hits 40% wider and stuns for 1 s longer",
                Apply = s => { s.SlamRadiusMult += 0.4f; s.SlamStunBonus += 1f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.CavalryCall, MaxStacks = 2, Name = "Iron Will", Desc = "Cavalry Call blocks 10% more damage while the lancers ride and every lance hits for 10 more",
                Apply = s => { s.UnbreakBonus += 0.1f; s.CavalryDmgBonus += 10f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.SiegeBell, MaxStacks = 2, Name = "Great Bell", Desc = "Siege Bell's shockwave reaches 25% farther and stuns for 0.5 s longer",
                Apply = s => { s.BellRadiusMult += 0.25f; s.BellStunBonus += 0.5f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.Consecrate, MaxStacks = 2, Name = "Sacred Ground", Desc = "Consecrate flies 40% farther and its Swiftness lasts 2 s longer",
                Apply = s => { s.HolyRangeMult += 0.4f; s.HolySwiftBonus += 2f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.GuardiansOath, MaxStacks = 2, Name = "Bulwark", Desc = "Guardian's Oath ward cuts 15% more damage", Apply = s => s.OathCut += 0.15f },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.LayOnHands, MaxStacks = 2, Name = "Miracle", Desc = "Lay on Hands heals 60% more and reaches 30% further", Apply = s => s.LayMult += 0.6f },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.SanctumGlass, MaxStacks = 2, Name = "Rose Window", Desc = "Sanctum Glass can heal 40% more before it shatters",
                Apply = s => s.GlassCapMult += 0.4f },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.BladedDive, MaxStacks = 2, Name = "Coup de Grace", Desc = "Bladed Dive's cuts deal 25% more damage and it rushes 40 px further",
                Apply = s => { s.BladedDamage += 0.25f; s.BladedReach += 40f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.Gauntlet, MaxStacks = 2, Name = "Iron Grip", Desc = "The Gauntlet flies 40% further and its charge hits 50% harder",
                Apply = s => { s.GauntletRange += 0.4f; s.GauntletDamage += 0.5f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.CaltropRun, MaxStacks = 2, Name = "Barbed Iron", Desc = "Caltrop Run drops 4 more caltrops, and each hits 4 harder",
                Apply = s => { s.CaltropMore += 4; s.CaltropDamage += 4f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.CannonCall, MaxStacks = 2, Name = "Siege Powder", Desc = "Cannon Call hits 25% harder and its blast is 15% wider",
                Apply = s => { s.CannonDamage += 0.25f; s.CannonWide += 0.15f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.WarhornVolley, MaxStacks = 2, Name = "Bodkin Points", Desc = "Warhorn Volley's arrows hit 25% harder and the volley is 20% wider",
                Apply = s => { s.VolleyDamage += 0.25f; s.VolleyWide += 0.2f; } },
            new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.Ballista, MaxStacks = 2, Name = "Windlass", Desc = "The Ballista holds 2 more bolts and reloads 25% faster",
                Apply = s => { s.BaWindlass++; } },
            new UpgradeDef { Rarity = Rarity.Rare, Kit = Arena.Kit.Knight, MaxStacks = 2, Name = "Plate Armour", Desc = "Take 8% less damage, and your swings cut bullets out of the air 20% farther out",
                Apply = s => { s.DamageTaken *= 0.92f; s.CutReachMult += 0.2f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Warhammer }, MaxStacks = 2, Name = "Quake Hammer", Desc = "The Warhammer's Slam is 20% wider and stuns 0.3 s longer",
                Apply = s => { s.HammerAreaMult += 0.2f; s.HammerStunBonus += 0.3f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Lance }, MaxStacks = 2, Name = "Breacher", Desc = "Breaching Thrust shoves 30% farther, and Impact damage is 50% higher",
                Apply = s => { s.BreachKnockMult += 0.3f; s.ImpactMult += 0.5f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Halberd }, MaxStacks = 2, Name = "Long Haft", Desc = "The Halberd's blade reaches 15% farther and sweeps 20° wider",
                Apply = s => { s.HalberdReachMult += 0.15f; s.HalberdSweepBonus += 10f * MathX.Pi / 180f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.BulwarkBarrier }, MaxStacks = 2, Name = "Iron Boss", Desc = "Bulwark Barrier: Ram fills 30% faster, and Repulse and the shots it sends back hit 30% harder",
                Apply = s => { s.BbRamMult += 0.3f; s.BbBlastMult += 0.3f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Quarterstaff }, MaxStacks = 2, Name = "Pilgrim's Staff", Desc = "Each Quarterstaff hit heals 1 more, and Radiance fills 25% faster",
                Apply = s => { s.StaffHealBonus += 1f; s.StaffGainMult += 0.25f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Lightbringer }, MaxStacks = 2, Name = "Daybreak", Desc = "The light gauge fills 30% faster and Searing Dawn heals 30% more",
                Apply = s => { s.LightGainMult += 0.3f; s.SearHealMult += 0.3f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Censer }, MaxStacks = 2, Name = "Thick Incense", Desc = "The Censer's incense clouds are 30% bigger and last 2 s longer",
                Apply = s => { s.IncenseSizeMult += 0.3f; s.IncenseBonusTime += 2f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.TwinBlades }, MaxStacks = 2, Name = "Whirling Sabres", Desc = "The thrown sabres follow your cursor 25% longer and hit 30% harder",
                Apply = s => { s.FangTimeMult += 0.25f; s.FangDmgMult += 0.3f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Greatsword }, MaxStacks = 2, Name = "Lunar Arc", Desc = "Skewer and Hurl reaches and throws 25% farther and hits 30% harder",
                Apply = s => { s.SkewerRangeMult += 0.25f; s.SkewerDmgMult += 0.3f; } },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Rapier }, MaxStacks = 2, Name = "Duelist's Edge", Desc = "Each stab skewers 1 more bullet, and Tempo holds 0.5 s longer",
                Apply = s => { s.SkewerBonus += 1; s.TempoHoldBonus += 0.5f; } },
            new UpgradeDef { Kind = CardKind.WeaponMod, ShieldCard = true, Rarity = Rarity.Rare, Weapons = new[] { WeaponId.ArcKnuckles }, MaxStacks = 1, Name = "Counter Hammer", Desc = "A perfect parry arms the Arc Knuckles' Counter Hammer: your next click is a gold slam that knocks back and stuns",
                Apply = s => s.CounterHammer = true },
            new UpgradeDef { Kind = CardKind.WeaponMod, ShieldCard = true, Rarity = Rarity.Rare, Weapons = new[] { WeaponId.Vowguard }, MaxStacks = 1, Name = "Steadfast Faith", Desc = "A perfect parry fills the Vowguard's Faith",
                Apply = s => s.SteadfastFaith = true },
            new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.ArcKnuckles }, MaxStacks = 2, Name = "Live Wire", Desc = "Chain Fist reaches 25% farther, and the Meteor Hammer and Counter Hammer stun 0.3 s longer",
                Apply = s => { s.KnuckleChainMult += 0.25f; s.KnuckleStunBonus += 0.3f; } },
        };

        /// The Knight's abilities and ultimates. (Upgrades.Abilities gathers every class's list.)
        internal static readonly AbilityDef[] KnightAbilities =
        {
            new AbilityDef
            {
                Id = AbilityId.ShieldWall, Kit = Kit.Knight, Role = Role.Tank, Choice = 0,
                Name = "Shield Wall", Cooldown = 12f, Desc = "Raise a wall of steel plates that blocks bullets at your front.",
                Capstone = "Bullets that hit the shield are reflected back as your own.",
                Bot = b => b.Danger,
            },
            new AbilityDef
            {
                Id = AbilityId.LeapSlam, Kit = Kit.Knight, Role = Role.Tank, Choice = 1,
                Name = "Leap Slam", Cooldown = 9f, Desc = "Leap to your cursor untouchable, then slam and stun.",
                Capstone = "The landing also erases enemy bullets within 160 px.",
                Bot = b => b.HaveTarget && b.TargetD > 140f && b.TargetD < 340f || b.BotDanger > 2.5f,
            },
            new AbilityDef
            {
                Id = AbilityId.CavalryCall, Kit = Kit.Knight, Role = Role.Tank, Choice = 2,
                Name = "Cavalry Call", Cooldown = 18f, Desc = "Two lancers charge across the map, shoving and slowing enemies.",
                Capstone = "Two more lancers ride outside the first pair, and the guard lasts 5 s.",
                Bot = b => b.HaveTarget && b.TargetD < 700f,
            },
            new AbilityDef
            {
                Id = AbilityId.SiegeBell, Kit = Kit.Knight, Role = Role.Tank, Choice = AbilityDef.Fourth,  // the lobby's 4th choice (SiegeBell.cs)
                Name = "Siege Bell", Cooldown = BellCooldown, Desc = "Ring a ghostly bell three times; the last toll's shockwave stuns enemies around it.",
                Capstone = "The stun lasts 3.5 s and the shockwave erases enemy bullets.",
                Bot = b => b.NearEnemies >= 4 && b.TargetD < 220f,
            },
            new AbilityDef
            {
                Id = AbilityId.Consecrate, Kit = Kit.Knight, Role = Role.Healer, Choice = 0,
                Name = "Consecrate", Cooldown = 14f, Desc = "Throw a Holy Cross that heals and speeds allies and hurts enemies.",
                Capstone = "Two more crosses fly out at 22 degrees either side (each target is hit once).",
                Bot = b => b.AllyHurt,
            },
            new AbilityDef
            {
                Id = AbilityId.GuardiansOath, Kit = Kit.Knight, Role = Role.Healer, Choice = 1,
                Name = "Guardian's Oath", Cooldown = 15f, Desc = "Haul an ally to safety and protect everyone in a ward of light.",
                Capstone = "Charges up to 800 px. The ward is wider, follows you, and stands a downed ally back up at 25% health.",
                Bot = b => b.AllyHurt,
            },
            new AbilityDef
            {
                Id = AbilityId.LayOnHands, Kit = Kit.Knight, Role = Role.Healer, Choice = 2,
                Name = "Lay on Hands", Cooldown = 18f, Desc = "Heal the most hurt ally, or revive a downed one.",
                Capstone = "Also heals everyone else near them for half as much.",
                Bot = b => b.AllyHurt,
            },
            new AbilityDef
            {
                Id = AbilityId.SanctumGlass, Kit = Kit.Knight, Role = Role.Healer, Choice = AbilityDef.Fourth,  // the lobby's 4th choice (SanctumGlass.cs)
                Name = "Sanctum Glass", Cooldown = 16f, Desc = "Raise a pane of stained glass ahead that turns enemy shots passing through into healing.",
                Capstone = "The pane is 40% wider and its motes heal 50% more.",
                Bot = b => b.Danger || b.AllyHurt,
            },
            new AbilityDef
            {
                Id = AbilityId.BladedDive, Kit = Kit.Knight, Role = Role.Dps, Choice = 0, Instant = true,  // Bladed Dive (BladedDive.cs) so the numbers stay put
                Name = "Bladed Dive", Cooldown = 10f, Desc = "Rush forward untouchable with a spinning blade; a kill resets the cooldown.",
                Capstone = "Each kill heals you 5% of your health.",
                Bot = b => b.HaveTarget && b.TargetD < 260f,
            },
            new AbilityDef
            {
                Id = AbilityId.Gauntlet, Kit = Kit.Knight, Role = Role.Dps, Choice = 1, Instant = true,  // The Gauntlet (Gauntlet.cs); the id is Lunge's
                Name = "The Gauntlet", Cooldown = 9f, Desc = "Challenge an enemy and charge it; kill it in time to reset the cooldown.",
                Capstone = "The Challenge lasts 8 s, and the charge's impact stuns for 1 s.",
                Bot = b => b.HaveTarget && b.TargetD > 90f && b.TargetD < 380f,
            },
            new AbilityDef
            {
                Id = AbilityId.CaltropRun, Kit = Kit.Knight, Role = Role.Dps, Choice = 2,  // Caltrop Run (CaltropRun.cs; took Caught Steel's place and number)
                Name = "Caltrop Run", Cooldown = CaltropCooldown, Desc = "Sprint and scatter caltrops behind you that cut, bleed and slow enemies.",
                Capstone = "Caltrops last 9 s and each catches 3 enemies.",
                Bot = b => b.HaveTarget && b.TargetD < 300f,
            },
            new AbilityDef
            {
                Id = AbilityId.CannonCall, Kit = Kit.Knight, Role = Role.Dps, Choice = AbilityDef.Fourth,  // the lobby's 4th choice (CannonCall.cs)
                Name = "Cannon Call", Cooldown = 12f, Desc = "Flare a spot and a cannonball slams into it, blasting and stunning the pack; 3 kills give back half the cooldown.",
                Capstone = "Two smaller balls land either side of the mark along your aim.",
                Bot = b => b.HaveTarget && b.TargetD > 120f && b.TargetD < 420f,
            },
            new AbilityDef
            {
                Id = AbilityId.LastStand, Kit = Kit.Knight, Role = Role.Tank, Choice = AbilityDef.Ult,
                Name = "Last Stand", Cooldown = 70f, Desc = "Plant yourself behind a wall of steel plates that blocks every bullet in front.",
                Capstone = "You take 5% of the damage instead of 10%.",
                Bot = b => b.Danger || b.AllyDown && b.DownedD < 70f,  // planted over a downed ally, the reviver stands in the lee
            },
            new AbilityDef
            {
                Id = AbilityId.HallowedBlade, Kit = Kit.Knight, Role = Role.Healer, Choice = AbilityDef.Ult,
                Name = "Hallowed Blade", Cooldown = 80f, Desc = "A giant holy sword lands, healing allies and burning enemies for a while.",
                Capstone = "Three swords fall: one at your cursor and one either side.",
            },
            new AbilityDef
            {
                Id = AbilityId.Drawbridge, Kit = Kit.Knight, Role = Role.Tank, Choice = AbilityDef.Ult, UltKey = 2,  // the Drawbridge (Drawbridge.cs): key 2 of the Tank Knight's Ultimate row
                Name = "Drawbridge", Cooldown = 75f, Desc = "A drawbridge crushes the lane ahead, then blocks enemies and shots.",
                Capstone = "The bridge stands for 8 s.",
                Bot = b => b.HaveTarget && b.TargetD < 450f,
            },
            new AbilityDef
            {
                Id = AbilityId.WarhornVolley, Kit = Kit.Knight, Role = Role.Dps, Choice = AbilityDef.Ult,  // the DPS Knight's default ultimate (WarhornVolley.cs)
                Name = "Warhorn Volley", Cooldown = 70f,
                Desc = "A volley of fire arrows sweeps the field, burning and pinning enemies.",
                Capstone = "The volley is 40% wider and the fire burns for 8 s.",
                Bot = b => b.HaveTarget && b.TargetD < 900f,
            },
        };

        /// Knight abilities and ultimates. Returns false if `id` isn't one.
        bool KnightAbility(Player p, AbilityId id, V2 target)
        {
            var s = p.Stats;
            bool cap = castMastered;
            float pw = castPower;
            switch (id)
            {
                case AbilityId.ShieldWall:
                    p.WallPlateMax = WallCapacity * s.WallCapMult * pw / Player.WallPlates;
                    for (int k = 0; k < Player.WallPlates; k++)
                    {
                        p.WallPlateHp[k] = p.WallPlateMax;
                        p.WallPlate[k] = 255;
                    }
                    p.WallReflect = cap;
                    BroadcastFx(FxKind.Ring, p.Pos, new Rgba(0.75f, 0.85f, 1f), 50f, 0.35f, Sfx.ShieldWallRaise);
                    return true;
                case AbilityId.LeapSlam:
                    // The player's own game moves them (LocalControl); the slam lands where they come down.
                    p.InvulnT = Math.Max(p.InvulnT, LeapTime + 0.1f);
                    slams.Add(new Slam { Owner = p.Id, Pos = target, T = LeapTime, Power = pw, Mastered = cap,
                        Radius = SlamRadius * s.SlamRadiusMult, Stun = 1f + s.SlamStunBonus });
                    // The Bulwark look (Game/LeapSlamLook.cs) covers the whole leap, landing and stun from this one effect.
                    BroadcastFx(FxKind.LeapSlam, p.Pos, target, LeapBoomColor.WithAlpha(cap ? 1f : 0.5f), p.Id * 1000f + SlamRadius * s.SlamRadiusMult, LeapTime + LeapFxTail + 1f + s.SlamStunBonus, Sfx.LeapSlamJump);
                    return true;
                case AbilityId.CavalryCall:
                    CastCavalryCall(p, target, cap, pw);  // CavalryCall.cs
                    return true;
                case AbilityId.SiegeBell:  // Siege Bell (SiegeBell.cs)
                    CastSiegeBell(p, pw, cap);
                    return true;
                case AbilityId.Consecrate:
                {
                    CastHolyCross(p, target, cap, pw);  // HolyCross.cs
                    return true;
                }
                case AbilityId.GuardiansOath:
                    return OathCast(p, target, cap);  // GuardiansOath.cs
                case AbilityId.LayOnHands:
                {
                    float range = 300f * (1f + 0.5f * (s.LayMult - 1f));
                    Player best = null;
                    foreach (var q in Players.Values)
                    {
                        if (q.Pos.FartherThan(p.Pos, range))
                            continue;
                        if (best == null || q.Downed && !best.Downed || q.Downed == best.Downed && q.Hp / q.MaxHp < best.Hp / best.MaxHp)
                            best = q;
                    }
                    if (best != null)
                    {
                        if (best.Downed)
                            RevivePlayer(best, 0.5f, p);
                        else
                            Heal(best, 70f * s.LayMult, p);
                        castHits++;
                        if (best != p)
                            BroadcastFx(FxKind.Link, p.Pos, best.Pos, new Rgba(1f, 0.95f, 0.6f), 0f, 0.5f, Sfx.None);
                        BroadcastFx(FxKind.Ring, best.Pos, new Rgba(1f, 0.95f, 0.6f), 70f, 0.5f, Sfx.LayOnHands);
                        if (cap)
                            foreach (var q in Players.Values)
                                if (q != best && !q.Downed && q.Pos.CloserThan(best.Pos, 200f))
                                    Heal(q, 35f * s.LayMult, p);
                    }
                    return true;
                }
                case AbilityId.SanctumGlass:
                    CastSanctumGlass(p, cap);  // SanctumGlass.cs
                    return true;
                case AbilityId.BladedDive:
                    CastBladedDive(p, target, pw, cap);  // BladedDive.cs
                    return true;
                case AbilityId.Gauntlet:
                    CastGauntlet(p, target, pw, cap);  // Gauntlet.cs
                    return true;
                case AbilityId.CaltropRun:
                    CastCaltropRun(p, pw, cap);  // CaltropRun.cs
                    return true;
                case AbilityId.CannonCall:
                    CastCannonCall(p, target, cap, pw);  // CannonCall.cs (the 4th choice)
                    return true;

                // Ultimates
                case AbilityId.LastStand:
                    PlantStand(p, cap);  // LastStand.cs
                    return true;
                case AbilityId.HallowedBlade:
                {
                    var spots = new List<V2> { target };
                    if (cap)
                    {
                        V2 side = (target - p.Pos).Normalized().Orthogonal();
                        if (side.IsZero)
                            side = new V2(1f, 0f);
                        spots.Add(ClampToArena(target + side * 220f, 10f));
                        spots.Add(ClampToArena(target - side * 220f, 10f));
                    }
                    foreach (var at in spots)
                        AddZone(ZoneKind.HallowedBladeFall, p, at, 200f, 0.6f).Consecrates = true;
                    Sounds.Add(Sfx.HallowedBladeCall);
                    return true;
                }
                case AbilityId.Drawbridge:
                    CastDrawbridge(p, target, cap);  // Drawbridge.cs (the Tank Knight's key 2)
                    return true;
                case AbilityId.WarhornVolley:
                    CastWarhornVolley(p, target, cap, pw);  // WarhornVolley.cs
                    return true;
                case AbilityId.Ballista:
                    CastBallista(p, target, cap);  // Ballista.cs (key 1)
                    return true;
                case AbilityId.ChaliceOfLife:
                    CastChalice(p, target, cap);  // ChaliceOfLife.cs (the Healer Knight's key 3)
                    return true;
                case AbilityId.Excalibur:
                    CastExcalibur(p, cap);  // Excalibur.cs (key 3)
                    return true;
                case AbilityId.HolyLanceRain:
                    CastLanceRain(p, cap);  // HolyLanceRain.cs (the Healer Knight's key 2)
                    return true;
                case AbilityId.AegisStandard:
                case AbilityId.PilgrimsStandard:
                case AbilityId.WarStandard:
                    CastBanner(p, id, target, cap);  // KnightBanners.cs
                    return true;
            }
            return false;
        }

        // --- Timed effects ---------------------------------------------------------------

        class Slam
        {
            public int Owner;
            public V2 Pos;
            public float T, Power, Radius, Stun;
            public bool Mastered;
        }

        readonly List<Slam> slams = new List<Slam>();

        /// Host, every tick: Knight buffs run down, the DPS Knight's abilities run, Leap Slams land.
        void TickKnights(float dt)
        {
            TickOath(dt);  // GuardiansOath.cs
            TickCaltropRuns(dt);  // CaltropRun.cs: the run dropping caltrops
            TickGauntlets(dt);  // Gauntlet.cs
            TickBladed(dt);      // BladedDive.cs
            TickBells(dt);       // SiegeBell.cs: the tolls and the shockwave
            foreach (var p in Players.Values)
            {
                p.UnbreakT = Math.Max(0f, p.UnbreakT - dt);
                p.BossContactT = Math.Max(0f, p.BossContactT - dt);
                p.MeleeGraceT = Math.Max(0f, p.MeleeGraceT - dt);
                TickStand(p, dt);  // LastStand.cs
                TickStdShield(p, dt);  // the Aegis Standard's shield (KnightBanners.cs)
                if (p.Downed)
                {
                    Array.Clear(p.WallPlate, 0, Player.WallPlates);
                    p.UnbreakT = 0f;
                }
            }
            for (int i = slams.Count - 1; i >= 0; i--)
            {
                var sl = slams[i];
                sl.T -= dt;
                if (sl.T > 0f)
                    continue;
                slams.RemoveAt(i);
                Player p;
                if (!Players.TryGetValue(sl.Owner, out p) || p.Downed)
                    continue;  // (downed mid-leap: no landing)
                foreach (var e in FoesInCircle(sl.Pos, sl.Radius, by: p.Id))
                {
                    HurtEnemy(e, SlamDamage * p.Stats.DmgMult * sl.Power, p.Id);
                    if (!e.Def.IsBoss)
                    {
                        Hold(e, sl.Stun);
                    }
                }
                if (sl.Mastered)
                    EraseEnemyBullets(sl.Pos, 160f);
                BroadcastFx(FxKind.Boom, sl.Pos, LeapBoomColor, sl.Radius, 0.4f, Sfx.LeapSlamLand);
            }
        }

        /// Does a raised Shield Wall cover this point (in front of the knight)? `plate` is the one it would hit; a
        /// broken plate leaves a gap, so only a plate that is still standing covers.
        bool WallCovers(Player p, V2 pos, float radius, out int plate)
        {
            plate = -1;
            V2 d = pos - p.Pos;
            float reach = p.Def.BodyR + 34f + radius;
            if (d.LengthSq > reach * reach)
                return false;
            float half = WallHalfArc * p.Stats.WallArcMult;
            float off = MathX.WrapPi(d.Angle - p.Aim);  // -pi..pi, signed
            if (Math.Abs(off) >= half)
                return false;
            plate = Math.Min(Player.WallPlates - 1, (int)((off + half) / (2f * half) * Player.WallPlates));
            return p.WallPlate[plate] > 0;
        }

        /// A blocked shot wears its plate down; at zero the plate breaks and the wall has a hole there.
        void WearWall(Player p, int plate, float wear, V2 at)
        {
            p.WallPlateHp[plate] -= wear;
            if (p.WallPlateHp[plate] <= 0f)
            {
                p.WallPlate[plate] = 0;
                BroadcastFx(FxKind.Boom, at, new Rgba(0.75f, 0.85f, 1f), 26f, 0.3f, Sfx.ShieldWallBreak);
            }
            else
                p.WallPlate[plate] = (byte)Math.Max(1, (int)Math.Ceiling(255f * p.WallPlateHp[plate] / p.WallPlateMax));
        }

        // --- Network: the player's Knight fields (SyncPlayer) ---

        void SyncKnight(NetSync s, Player p)
        {
            for (int k = 0; k < Player.WallPlates; k++)
                s.Byte(ref p.WallPlate[k]);
            s.Float(ref p.UnbreakT);
        }
    }
}
