using System;
using System.Collections.Generic;

namespace Arena
{
    /// How the lobby's loadout preview (Showcase.cs) presses a weapon's Alt (PlayerInput.WeaponAction): one entry per weapon with a
    /// secondary, so the preview shows it too. An entry gets the preview's clock and says whether Alt is held this tick; it may also
    /// stage what the Alt needs (loaded grenades, a mark...). To preview a new weapon's Alt, add a line to Table and nothing else.
    public static class ShowcaseAlt
    {
        public delegate bool Demo(Game game, Player me, float t, float dt);

        /// True on the single tick when the clock passes `at` seconds into each `period`: a tap of the key.
        public static bool Tap(float t, float dt, float period, float at)
        {
            float p = MathX.Fmod(t, period);
            return p >= at && p - dt < at;
        }

        /// True while the clock is within `len` seconds after `at` into each `period`: the key held down.
        public static bool Hold(float t, float period, float at, float len)
        {
            float p = MathX.Fmod(t, period);
            return p >= at && p < at + len;
        }

        public const float BoStaffEvery = 5.2f, BoStaffShove = 3.3f;  // two full chains and a third cut short by the shove (BoStaff.cs)
        public const float TwinBlowEvery = 3f, TwinBlowAt = 0.8f;    // Blowback, then the walk back (TwinBlowback.cs)

        public const float DoubleEvery = 5.5f, DoubleAt = 1.2f;      // Both Barrels (5 s cooldown; BothBarrels.cs)

        public const float HiveEvery = 6.5f, HiveAt = 3f, LeashEvery = 8f, LeashAt = 2.4f;

        public const float ToriiEvery = 9.5f, ToriiAt = 1.2f;  // (9 s cooldown)

        /// On ALT FIRE the trigger is never pulled, but for an Alt that works on what Fire leaves: held a moment before it (Hive Call's swarms, Martyr's Leash's chains), or after it (the Paper Serpent through its Torii Gate).
        public static bool FiresFirst(WeaponId id, float t) =>
            id == WeaponId.HiveCenser ? Hold(t, HiveEvery, 0.4f, HiveAt - 0.5f) : id == WeaponId.Ofuda ? Hold(t, ToriiEvery, ToriiAt + 0.8f, 3.4f) : id == WeaponId.BloodLash && Hold(t, LeashEvery, 0.4f, LeashAt - 0.5f);

        /// How close the dummies stand on ALT FIRE, for an Alt that reaches less than the weapon's Fire (the Pistol Whip, the Ring Dance); 0: as for its Fire.
        public static float Near(WeaponId id) => id == WeaponId.Revolver ? Game.WhipReach * 0.75f : id == WeaponId.ImpCaller ? Game.RingDanceR + 40f : id == WeaponId.TwinPistols ? Game.PourOver * 0.65f : id == WeaponId.BurstSmg ? Game.MagReach : 0f;

        static readonly Dictionary<WeaponId, Demo> Table = new Dictionary<WeaponId, Demo>
        {
            // The Flamethrower and its variants: the stream breaks into a ball 0.7 s into each 5 s loop (Showcase holds Fire round it).
            { WeaponId.Flamethrower, (g, me, t, dt) => Tap(t, dt, Showcase.FtLoop, 0.7f) },
            { WeaponId.WaterGun, (g, me, t, dt) => Tap(t, dt, Showcase.FtLoop, 0.7f) },
            { WeaponId.GaleGun, (g, me, t, dt) => Tap(t, dt, Showcase.FtLoop, 0.7f) },
            // The Bo Staff: the shove, partway into a chain so the reset shows.
            { WeaponId.BoStaff, (g, me, t, dt) => Tap(t, dt, BoStaffEvery, BoStaffShove) },
            // The Twin Rifle: hits would load Blowback (60 of them each), too slow for a preview, so it is loaded just before the press.
            { WeaponId.TwinRifle, (g, me, t, dt) =>
                {
                    bool tap = Tap(t, dt, TwinBlowEvery, TwinBlowAt);
                    if (tap && me.TwinBlasts == 0)
                        me.TwinBlasts = 1;
                    return tap;
                } },
            // The Railgun: Heat Dump every 6 s, once a few charged shots have heated it.
            { WeaponId.Railgun, (g, me, t, dt) => Primed(t, dt, 3f, 1.5f, () => { me.RailHeatF = Game.RailHeatMax; me.RailHeat = (byte)Game.RailHeatMax; }) },
            // The Twin Rifle Auto: lock on, and let go again a few seconds later (a dummy under the cursor is locked if one is near; TwinAuto.cs).
            { WeaponId.TwinRifleAuto, (g, me, t, dt) => Tap(t, dt, 4f, 1f) || Tap(t, dt, 4f, 3f) },
            // Out of Ammo: the Mincer, every 5 s.
            { WeaponId.OutOfAmmo, (g, me, t, dt) => Tap(t, dt, 5f, 2.5f) },
            // The Nimbus: the Eye of the Storm, every 14 s (its cooldown is 12).
            { WeaponId.Nimbus, (g, me, t, dt) => Tap(t, dt, 14f, 1f) },
            // Arc Lightning: Forked Volley between draws (the preview holds fire 1.05 s of every 1.3 s).
            { WeaponId.ArcLightning, (g, me, t, dt) => Tap(t, dt, 2.6f, 1.15f) },
            // Spirit Chalk: Ignite, just after the loop round the middle dummy seals (ChalkAim).
            { WeaponId.SpiritChalk, (g, me, t, dt) => Tap(t, dt, ChalkEvery, ChalkIgniteAt) },

            // --- Soldier ---
            // The Scattergun: Skeet, the grenades topped up first (they load back slowly).
            { WeaponId.Scattergun, (g, me, t, dt) => Fill(Tap(t, dt, 3f, 1.5f), () => { if (me.ScatShells < 2) me.ScatShells = Game.ScatShellMax; }) },
            { WeaponId.FlakCannon, (g, me, t, dt) => Tap(t, dt, 9.5f, 1f) },        // Fire for Effect (9 s cooldown)
            { WeaponId.RiotRepeater, (g, me, t, dt) => Tap(t, dt, 8.5f, 1.5f) },    // the Beanbag (8 s cooldown)
            { WeaponId.TwinPistols, (g, me, t, dt) => Tap(t, dt, 8.5f, 1.2f) },     // Downpour (8 s cooldown), then the walk back
            { WeaponId.Revolver, (g, me, t, dt) => Tap(t, dt, 2.5f, 1.5f) },        // the Pistol Whip (2 s cooldown)
            { WeaponId.MendersBow, (g, me, t, dt) => Tap(t, dt, 3.5f, 1.5f) },      // Scatter (3 s cooldown)
            // The Air Cannon: Undertow pulls them in while held, with the meter full.
            { WeaponId.AirCannon, (g, me, t, dt) => Fill(Hold(t, 6f, 1.5f, 1.8f), () => { me.RepelMeterF = Game.RepelMeterMax; me.RepelMeter = (byte)Game.RepelMeterMax; }) },
            // The Double Barrel: Both Barrels.
            { WeaponId.DoubleBarrel, (g, me, t, dt) => Tap(t, dt, DoubleEvery, DoubleAt) },
            { WeaponId.BurstSmg, (g, me, t, dt) => Tap(t, dt, 7.5f, 1.5f) },        // Mag Dump (7 s cooldown)
            // --- Elementalist ---
            { WeaponId.FrostLance, (g, me, t, dt) => Tap(t, dt, 10.5f, 1.5f) || Tap(t, dt, 10.5f, 3.4f) },  // Winterfall (10 s cooldown), then back
            { WeaponId.StormHammer, (g, me, t, dt) => Tap(t, dt, 9.5f, 1.5f) },     // the Charged Slam (9 s cooldown)
            { WeaponId.RadiantOrb, (g, me, t, dt) => Tap(t, dt, 8.5f, 1.5f) },      // Supernova at the cursor (8 s cooldown)
            { WeaponId.ChainLight, (g, me, t, dt) => Tap(t, dt, 9.5f, 1.5f) },      // the Chain Wheel (9 s cooldown)
            // --- Summoner ---
            { WeaponId.BoneGuard, (g, me, t, dt) => Fill(Tap(t, dt, 6.5f, 1.5f), () => g.ShowcaseSkeletons(me, 3)) },  // Ossuary Fusion (6 s cooldown), with skeletons to fuse
            { WeaponId.BearTotem, (g, me, t, dt) => Tap(t, dt, 7.5f, 1.5f) },      // Bear Rush (7 s cooldown): a charge through the dummies
            { WeaponId.WolfWhistle, (g, me, t, dt) => Fill(Tap(t, dt, 10.5f, 3.5f), () => g.ShowcaseWolves(me, 4)) },  // Moon Howl (10 s cooldown); kills would grow the pack (10 each), too slow for a preview
            { WeaponId.RivetGun, (g, me, t, dt) => Tap(t, dt, 5.5f, 1.5f) },       // the Rivet Fan (5 s cooldown)
            { WeaponId.SpiritFan, (g, me, t, dt) => Tap(t, dt, 6.5f, 1.5f) },       // the Spirit Gale (6 s cooldown)
            // The robot weapons: the preview never pulls the trigger, so the robot is put out first (and you hurt, for Triage).
            { WeaponId.IronFist, (g, me, t, dt) => Primed(t, dt, 8.5f, 1.5f, () => g.ShowcaseBot(me)) },     // Ram (8 s cooldown)
            { WeaponId.StasisGun, (g, me, t, dt) => Primed(t, dt, 8.5f, 1.5f, () => g.ShowcaseBot(me)) },    // Triage (8 s cooldown)
            { WeaponId.VectorBlade, (g, me, t, dt) => Primed(t, dt, 10.5f, 1.5f, () => g.ShowcaseBot(me)) }, // Overdrive (10 s cooldown)
            { WeaponId.Fireball, (g, me, t, dt) => Hold(t, 4.5f, 1.5f, 0.7f) },     // the Lob: aimed, then let go (3 s cooldown)
            { WeaponId.IceShards, (g, me, t, dt) => Hold(t, 6f, 2f, 2.5f) },      // the Shard Spin, held
            { WeaponId.Waterball, (g, me, t, dt) => Hold(t, 4.5f, 1.5f, 0.7f) },
            { WeaponId.Earthball, (g, me, t, dt) => Hold(t, 4.5f, 1.5f, 0.7f) },
            { WeaponId.BumbleRemote, (g, me, t, dt) => Tap(t, dt, 6.5f, 1.5f) },    // the Swarm Burst (6 s cooldown)
            { WeaponId.WyvernStaff, (g, me, t, dt) => Tap(t, dt, 7.5f, 1.5f) },     // the Wyrm Slam (7 s cooldown)
            { WeaponId.GolemStaff, (g, me, t, dt) => Tap(t, dt, 7.5f, 2.5f) },      // Rally (7 s cooldown; the Golem has stood up by then)
            { WeaponId.SpriteStaff, (g, me, t, dt) => Primed(t, dt, 6.5f, 2.5f, () => SeedDummies(g, me)) },  // Bloom (6 s cooldown), the dummies seeded as fireflies would
            { WeaponId.TreantRod, (g, me, t, dt) => Tap(t, dt, 4.4f, 2f) },         // Uproot (4 s between changes)
            { WeaponId.WispLantern, (g, me, t, dt) => Tap(t, dt, 9.5f, 1.5f) },     // Lock-Up at the cursor (9 s cooldown)
            { WeaponId.ImpCaller, (g, me, t, dt) => Hold(t, 12f, 3f, 2.2f) },         // the Ring Dance, held (8 s cooldown), with the imps waiting
            // The Honeybee Staff: the honey spray, held while the meter lasts.
            { WeaponId.HoneybeeStaff, (g, me, t, dt) => Hold(t, 6f, 1.5f, 2f) },
            { WeaponId.TwinTessen, (g, me, t, dt) => Hold(t, 10f, 1.5f, 1.2f) },  // the Kamikaze Gust: held back, let go (9 s cooldown)
            // --- Knight ---
            { WeaponId.Warhammer, (g, me, t, dt) => Tap(t, dt, 6.5f, 1.5f) },      // Batter Up (6 s cooldown)
            { WeaponId.Lance, (g, me, t, dt) => Tap(t, dt, 4.5f, 1.5f) },           // Hook & Haul (4 s cooldown)
            // The Lightbringer: Searing Dawn (9 s cooldown) with hurt teammates standing near (stand-ins).
            { WeaponId.Lightbringer, (g, me, t, dt) => Fill(Tap(t, dt, 9.5f, 1.5f), () => g.ShowcaseHurtAllies(false)) },
            { WeaponId.Censer, (g, me, t, dt) => Fill(Tap(t, dt, 6.5f, 1.5f), () => { if (me.Embers < 3) me.Embers = 3; }) },  // Censer Cast with Embers lit
            { WeaponId.TwinBlades, (g, me, t, dt) => Tap(t, dt, 4f, 1.5f) },        // Twin Fang (3.5 s cooldown)
            { WeaponId.Greatsword, (g, me, t, dt) => Tap(t, dt, 6f, 1.5f) },      // Skewer and Hurl (5 s cooldown)
            { WeaponId.Rapier, (g, me, t, dt) => Tap(t, dt, 6f, 1f) || Tap(t, dt, 6f, 3.5f) },  // Passata, then Riposte (5 s cooldowns)
            { WeaponId.BulwarkBarrier, (g, me, t, dt) => Hold(t, 7f, 1f, 3f) },      // Brace, held
            // The Quarterstaff: Gathering Light with Radiance full, and hurt teammates standing near (stand-ins).
            { WeaponId.Quarterstaff, (g, me, t, dt) => Fill(Tap(t, dt, 5f, 2.5f), () => { me.Radiance = (byte)Game.RadianceMax; g.ShowcaseHurtAllies(false); }) },
            // --- Ninja ---
            { WeaponId.Kusarigama, (g, me, t, dt) => Tap(t, dt, 8f, 4f) },        // Dragnet
            { WeaponId.FumaShuriken, (g, me, t, dt) => Tap(t, dt, 6f, 1.5f) || Tap(t, dt, 6f, 4.5f) },  // Orbit, then Throw again
            { WeaponId.Katana, (g, me, t, dt) => Tap(t, dt, 2.5f, 1.5f) },          // the Hayate dash
            { WeaponId.Nodachi, (g, me, t, dt) => Tap(t, dt, 4f, 1.5f) },
            { WeaponId.Vowguard, (g, me, t, dt) => Tap(t, dt, 4f, 1.5f) },        // the stance switch           // the stance switch
            { WeaponId.DragonFangKunai, (g, me, t, dt) => Primed(t, dt, 3f, 1.5f, () => { var e = Dummy(g, me); if (e != null && me.KunaiMarkT <= 0f) { me.KunaiMark = e.Pos + new V2(45f, 35f); me.KunaiMarkT = 1f; } }) },             // blink to the mark
            { WeaponId.Shuriken, (g, me, t, dt) => Tap(t, dt, StarEvery, 0.5f) || Tap(t, dt, StarEvery, 5.2f) },  // to the Great Star, a route drawn and ridden (StarAim), and back
            { WeaponId.Nunchaku, (g, me, t, dt) => Tap(t, dt, 8f, 1.5f) || Tap(t, dt, 8f, 5.5f) },  // Rotor into the Windmill, and Hammerfall back
            // --- Hemomancer ---
            { WeaponId.BloodLash, (g, me, t, dt) => Hold(t, LeashEvery, LeashAt, 2.5f) },        // Martyr's Leash, held
            { WeaponId.BloodBrawler, (g, me, t, dt) => Tap(t, dt, 11f, 1.5f) },      // Puppet Flail (10 s cooldown)
            { WeaponId.Implosion, (g, me, t, dt) => Tap(t, dt, 4f, 2f) },     // Hemorrhage on the dummy (a charge back every click)
            { WeaponId.NeedleSwarm, (g, me, t, dt) => Tap(t, dt, 5f, 3f) },     // a fan of needles out of the swarm every 5 s
            { WeaponId.EmbolusSpears, (g, me, t, dt) => Primed(t, dt, 3f, 1.5f, () => StickSpears(g, me)) },     // burst the spears
            { WeaponId.BloodBlast, (g, me, t, dt) => Tap(t, dt, 8.5f, 1.5f) },      // the Crimson Tide (8 s cooldown)
            // The late Alts (HemomancerAlts.cs): the preview never fires in ALT FIRE, so each stages what Fire would have made.
            { WeaponId.GoreMortar, (g, me, t, dt) => Primed(t, dt, 6f, 2f, () => { var e = Dummy(g, me); if (e != null && g.Zones.Count == 0) g.AddZone(ZoneKind.BloodPool, me, e.Pos, Game.ClotPoolRadius, Game.ClotPoolTime); }) },  // Burst Pool on a pool round the dummy
            { WeaponId.LeechTendrils, (g, me, t, dt) => Fill(Tap(t, dt, 7f, 2f), () => { foreach (var e in g.Enemies.Values) if (me.Grasp.Count < 3 && e.Hp > 0f) { me.Grasp.Add(e.Id); me.GraspCharge.Add(0.3f); } }) },  // Reel the dummies in
            { WeaponId.TransfusionDarts, (g, me, t, dt) => Tap(t, dt, 13f, 1.5f) },  // Blood Bond on a stand-in teammate (12 s cooldown)
            { WeaponId.SanguineOrb, (g, me, t, dt) => Fill(Tap(t, dt, 9f, 1.5f), () => me.BloodReserve = Math.Max(me.BloodReserve, 60f)) },  // Outpour a filled reserve
            { WeaponId.VeinTether, (g, me, t, dt) => Fill(Tap(t, dt, 7f, 2f), () => { var e = Dummy(g, me); if (e != null) g.SnapStage(me, e, 60f); }) },  // Snap, the beam's last 2 s staged on the dummy
            // --- Fourth weapons ---
            { WeaponId.ArcKnuckles, (g, me, t, dt) => Tap(t, dt, 4.5f, 1.5f) },     // Chain Fist (4 s cooldown)
            { WeaponId.Stonespear, (g, me, t, dt) => Primed(t, dt, 4f, 2f, () => { if (me.SsMask == 0) { int n = g.SsSideCount(me); me.SsSide = n; me.SsMask = (1 << (2 * n)) - 1; me.SsAge = 0f; } }) },          // the spear volley
            { WeaponId.GrenadeLauncher, (g, me, t, dt) => Tap(t, dt, 10f, 3f) },  // Danger Close
            { WeaponId.HiveCenser, (g, me, t, dt) => Tap(t, dt, HiveEvery, HiveAt) },       // Hive Call (6 s cooldown)
            { WeaponId.HeartFlail, (g, me, t, dt) => me.HfMode == Game.HfRoot ? me.HfT > 1.5f && me.HfT < 1.5f + dt * 2f : me.HfCd <= 0f && Tap(t, dt, 6f, 2f) },  // Open Heart (12 s cooldown: the key waits for it), then the Rupture
            { WeaponId.StaticShock, (g, me, t, dt) => Tap(t, dt, 5.5f, 1.5f) },
            { WeaponId.AcupunctureNeedles, (g, me, t, dt) => Tap(t, dt, 9.5f, 1.5f) },  // the Straw Doll (9 s cooldown)
            { WeaponId.Ofuda, (g, me, t, dt) => Tap(t, dt, ToriiEvery, ToriiAt) },  // the Torii Gate
            { WeaponId.WindClash, (g, me, t, dt) => Tap(t, dt, 4.5f, 1.5f) },       // Tailwind and Thunderclap, in turn (4 s cooldown each)
        };

        // Spirit Chalk draws where the cursor goes, so its preview moves the cursor (Chalk.cs): a loop round the middle dummy (it's penned in),
        // Ignite, then once that ring has gone a line swept across all three. Each fits the 600 px of ink (ChalkLoopR: about 470 px of ring).
        public const float ChalkEvery = 6.5f, ChalkLoopEnd = 1.1f, ChalkIgniteAt = 1.4f, ChalkLineAt = 4.7f, ChalkLineEnd = 5.5f;
        public const float ChalkLoopR = 75f, ChalkLoopTurns = 1.15f, ChalkLineHalf = 150f;

        /// Where the Spirit Chalk's preview puts the cursor at `t`, and whether the button is held (drawing). `target`: the middle dummy's spot.
        public static V2 ChalkAim(float t, V2 target, V2 home, out bool draw)
        {
            float p = MathX.Fmod(t, ChalkEvery);
            if (p < ChalkLoopEnd)
            {
                draw = true;
                float a = MathX.Pi / 2f + MathX.Tau * ChalkLoopTurns * p / ChalkLoopEnd;  // from the side nearest you, round
                return target + V2.FromAngle(a) * ChalkLoopR;
            }
            if (p >= ChalkLineAt && p < ChalkLineEnd)
            {
                draw = true;
                float u = (p - ChalkLineAt) / (ChalkLineEnd - ChalkLineAt) * 2f - 1f;  // -1..1, left to right
                float dist = home.DistanceTo(target);
                // Along the dummies' arc (they stand on a circle round you), so the line runs through each.
                return home + V2.FromAngle(-MathX.Pi / 2f + u * ChalkLineHalf / dist) * dist;
            }
            draw = false;
            return target;
        }

        public const float StarEvery = 6f, StarDrawAt = 1f, StarDrawEnd = 1.9f;

        /// The Shuriken's preview draws a route with the Great Star: round behind the dummies (Fire held while `draw`). `target`: the middle dummy's spot.
        public static V2 StarAim(float t, V2 target, out bool draw)
        {
            float p = MathX.Fmod(t, StarEvery);
            draw = p >= StarDrawAt && p < StarDrawEnd;
            float u = MathX.Clamp01((p - StarDrawAt) / (StarDrawEnd - StarDrawAt - 0.1f));
            return target + V2.FromAngle(MathX.Pi * (0.85f - 1.25f * u) * -1f) * 110f;
        }

        // ALT FIRE shows the Alt without the trigger, so an Alt that spends what the main fire builds (heat, stacks, a mark, spears out)
        // gets it set up just before the press (PrimeLead seconds, so it shows first).
        const float PrimeLead = 0.7f;

        /// A tap at `at` into each `period`, with `stage` run every tick of the PrimeLead before it.
        static bool Primed(float t, float dt, float period, float at, Action stage)
        {
            if (Hold(t, period, at - PrimeLead, PrimeLead + dt))
                stage();
            return Tap(t, dt, period, at);
        }

        /// The dummy the preview aims at (the one nearest the cursor's spot ahead of you).
        static Enemy Dummy(Game g, Player me)
        {
            V2 at = me.Pos + V2.FromAngle(me.Aim) * 250f;
            Enemy best = null;
            foreach (var e in g.Enemies.Values)
                if (e.Hp > 0f && (best == null || e.Pos.DistanceTo(at) < best.Pos.DistanceTo(at)))
                    best = e;
            return best;
        }

        /// The Sprite Staff: a firefly's seed in every dummy, for Bloom.
        static void SeedDummies(Game g, Player me)
        {
            foreach (var e in g.Enemies.Values)
                if (e.Hp > 0f)
                {
                    e.SeededT = Game.SeedTime;
                    e.SeededBy = me.Id;
                }
        }

        /// The Embolus Spears: both spears pinned into the aimed dummy, ready to burst.
        static void StickSpears(Game g, Player me)
        {
            var e = Dummy(g, me);
            if (e == null)
                return;
            for (int i = 0; i < 2; i++)
                if (me.EsSt[i] == Game.EsInHand || me.EsSt[i] == Game.EsStuck)
                {
                    V2 dir = (e.Pos - me.Pos).Normalized();
                    me.EsSt[i] = Game.EsStuck;
                    me.EsDir[i] = dir;
                    me.EsPos[i] = e.Pos + new V2(-dir.Y, dir.X) * (i == 0 ? -14f : 14f);
                }
        }

        /// Runs `stage` (it sets up what the Alt needs) when the key is about to go down; passes `down` through.
        static bool Fill(bool down, Action stage)
        {
            if (down)
                stage();
            return down;
        }

        /// Alts that help teammates (the Lightbringer's Searing Dawn, the Quarterstaff's Gathering Light): the preview brings stand-in teammates and aims the press at one.
        public static bool NeedsAlly(WeaponId id) => id == WeaponId.Lightbringer || id == WeaponId.Quarterstaff || id == WeaponId.TransfusionDarts;  // (Blood Bond: HemomancerAlts.cs)

        public static bool Off;  // tests: the preview never presses Alt (to compare a run with and without it)

        public static bool Has(WeaponId id) => Table.ContainsKey(id);

        /// Is Alt held this tick for this weapon?
        public static bool Held(Game game, Player me, float t, float dt) =>
            !Off && Table.TryGetValue(me.Weapon.Id, out var demo) && demo(game, me, t, dt);
    }
}
