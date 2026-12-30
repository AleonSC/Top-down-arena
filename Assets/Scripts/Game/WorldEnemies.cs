using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Arena
{
    /// Enemies, minions and zones in the arena: the Singularity's hazards, ground zones, minions, clones, every
    /// enemy's body, tells, underlay and details, status effects and their icons.
    public partial class ArenaApp
    {
        float laserAngle;  // the Singularity's laser sweep, smoothed between snapshots

        /// The Singularity's three lasers (a flickering warning first, then the beams) and the cage rings.
        void DrawSingularityHazards(float t)
        {
            Enemy sing = null;
            foreach (var e in EnemiesOf(EnemyType.Singularity))
                if (e.Type == EnemyType.Singularity && !game.IsSpawning(e))
                    sing = e;
            if (sing != null)
                DrawSingularityDisk(sing);  // SingularityLook.cs
            if (sing != null && (sing.Phase == Game.SingLaserWarn || sing.Phase == Game.SingLasers))
            {
                // Sweep smoothly at the known speed and ease toward the host's angle.
                int lasers = Game.SingLaserCount(sing);
                if (sing.Phase == Game.SingLasers)
                    laserAngle += Game.SingLaserSpin(sing) * Time.deltaTime;
                float diff = MathX.WrapPi(sing.Facing - laserAngle);
                laserAngle += Mathf.Abs(diff) > 0.5f ? diff : diff * Mathf.Min(1f, Time.deltaTime * 8f);
                for (int k = 0; k < lasers; k++)
                {
                    V2 dir = V2.FromAngle(laserAngle + MathX.Tau * k / lasers);
                    V2 from = sing.Disp + dir * sing.Def.Radius, to = sing.Disp + dir * 2000f;
                    if (sing.Phase == Game.SingLaserWarn)
                        Line(from, to, 2f, new Rgba(1f, 0.25f, 0.25f, 0.35f + 0.3f * Mathf.Sin(t * 30f)));
                    else
                    {
                        if (SgDrawn)  // (they pour down to the floor from its middle: SgMuzzles; their light on the floor under that, where they hurt all the same)
                        {
                            V2 down = sing.Disp + dir * (sing.Def.Radius / MsUnits * (SgPour - 3f));
                            Line(from, down, Game.LaserWidth, new Rgba(1f, 0.2f, 0.25f, 0.32f));
                            from = down;
                        }
                        Line(from, to, Game.LaserWidth + 12f, new Rgba(1f, 0.15f, 0.2f, 0.18f));
                        Line(from, to, Game.LaserWidth, new Rgba(1f, 0.2f, 0.25f, 0.9f));
                        Line(from, to, 2.5f, new Rgba(1f, 0.85f, 0.85f, 0.95f));
                    }
                }
            }
            else if (sing != null)
                laserAngle = sing.Facing;

            var cageCol = SingHeatCol(SingHeatNow());  // the Singularity's phase heat, like its wells (SingularityLook.cs)
            foreach (var c in game.Cages.Values)
            {
                if (c.Radius < 1f)
                    continue;
                bool mine = c.PlayerId == game.MyId;
                Arc(c.Center, c.Radius, Game.CageWallWidth + 10f, new Rgba(cageCol.R, cageCol.G, cageCol.B, 0.15f), 64);
                Arc(c.Center, c.Radius, Game.CageWallWidth, new Rgba(cageCol.R, cageCol.G, cageCol.B, mine ? 0.85f : 0.6f), 64);
                Arc(c.Center, c.Radius, 2f, new Rgba(1f, 0.9f, 1f, 0.8f), 64, t * 2f, MathX.Pi * 1.4f);  // crackle
            }
        }

        void DrawZone(Zone z, float t)
        {
            var d = z.Def;
            var c = d.Color;
            float timeLeft = MathX.Clamp01(z.T / Mathf.Max(0.01f, z.Duration));
            if (DrawLateZone(z, t))
                return;  // the last six bosses' legendaries (LateLootLook.cs)
            switch (z.Kind)
            {
                case ZoneKind.Meteor:  // warning circle that fills in while the meteor falls (ElementalistLooks.cs)
                    DrawMeteorWarning(z, t);
                    return;
                case ZoneKind.FlameWall:  // a ring of flickering flames; lower once it's done blocking
                {
                    if (fxOn)
                    {
                        DrawFlameRing(z, t);  // FlameWallLook.cs
                        return;  // no timer ring: the flames sink as it ends
                    }
                    float wall = z.GuardFrac > 0f ? 1f : 0.45f;
                    Circle(z.Pos, z.Radius, c.WithAlpha(0.12f), 40);
                    for (int k = 0; k < 18; k++)
                        Circle(z.Pos + V2.FromAngle(MathX.Tau * k / 18f) * z.Radius, (7f + 3f * Mathf.Sin(t * 14f + k)) * wall, c.WithAlpha(0.8f * wall), 8);
                    break;
                }
                case ZoneKind.BulletRain:  // Rain Barrage: a locked-on zone that rounds fall into (BulletRainLook.cs)
                    DrawBulletRain(z, t);
                    break;
                case ZoneKind.LumenWard:  // a cone of light, god rays and drifting dust (LumenWardLook.cs)
                    DrawLumenWard(z, t);
                    return;
                case ZoneKind.Blizzard:  // a whiteout of wind-driven snow (ElementalistLooks.cs)
                    DrawBlizzard(z, t);
                    break;
                case ZoneKind.HealingRain:  // Verdant Bloom: grass and flowers sprout as it rains; motes rise, drops splash (Docs/HealingRain.md)
                {
                    float age = z.Duration - z.T;
                    float fade = MathX.Clamp01(z.T);                 // the last second
                    float lush = MathX.Clamp01(age / 4f);
                    float grow = MathX.Clamp01(age / 0.4f);
                    float rad = z.Radius * (0.3f + 0.7f * grow);
                    Circle(z.Pos, rad, c.WithAlpha(0.14f * fade), 40);
                    Arc(z.Pos, rad - 1f, 2f, c.WithAlpha(0.7f * fade), 48);
                    EfZone(z.Pos);
                    for (int k = 0; k < 36; k++)  // plants, each born at its own moment
                    {
                        float born = MathX.Fmod(k * 0.173f, 0.8f);
                        if (lush < born)
                            continue;
                        float sp = MathX.Clamp01((lush - born) / 0.15f);
                        float pa = MathX.Fmod(z.Id * 1.3f + k * 2.399f, MathX.Tau), pr = z.Radius * 0.92f * Mathf.Sqrt(MathX.Fmod(k * 0.381f + z.Id * 0.17f, 1f));
                        V2 at = z.Pos + V2.FromAngle(pa) * pr;
                        EfStand(at);
                        for (int b = -1; b <= 1; b++)
                            Line(at, at + new V2(b * 3.5f, -8f * sp), 1.6f, new Rgba(0.35f, 0.9f, 0.43f, 0.9f * fade));
                        if (k % 4 == 0 && sp > 0.7f)
                            Circle(at + new V2(0f, -9f), 2.4f, (k % 8 == 0 ? new Rgba(1f, 0.94f, 0.6f) : Rgba.White).WithAlpha(fade), 6);
                        EfStandEnd();
                    }
                    for (int k = 0; k < 12; k++)  // motes drifting up
                    {
                        float f = MathX.Fmod(t * 0.35f + k * 0.37f + z.Id * 0.11f, 1f);
                        float ma = MathX.Fmod(k * 2.1f + z.Id, MathX.Tau), mr = z.Radius * 0.85f * Mathf.Sqrt(MathX.Fmod(k * 0.29f + z.Id * 0.13f, 1f));
                        EfStand(z.Pos + V2.FromAngle(ma) * mr, 3f);
                        Circle(z.Pos + V2.FromAngle(ma) * mr + new V2(Mathf.Sin(t * 2f + k) * 3f, -26f * f), 2f, new Rgba(0.35f, 1f, 0.55f, 0.8f * (1f - f) * fade), 6);
                        EfStandEnd();
                    }
                    EfDown();
                    int drops = (int)(20f * fade);
                    for (int k = 0; k < drops; k++)  // falling drops, splashing at the end of the fall
                    {
                        float f = MathX.Fmod(t * 1.2f + k * 0.173f, 1f);
                        float da = MathX.Fmod(k * 2.7f + z.Id, MathX.Tau), dr = z.Radius * 0.9f * Mathf.Sqrt(MathX.Fmod(k * 0.331f + z.Id * 0.19f, 1f));
                        V2 ground = z.Pos + V2.FromAngle(da) * dr;
                        if (f < 0.86f)
                        {
                            V2 top = ground + new V2(0f, -46f + 46f * f / 0.86f);
                            float h = 90f * (1f - f / 0.86f);
                            if (Ef3D)
                                EfStick(EfV(ground + new V2(-4f, 0f), h + 15f), EfV(ground, h), 0.8f, 1.8f, new Rgba(0.67f, 1f, 0.78f, 0.3f * fade), new Rgba(0.67f, 1f, 0.78f, 0.95f * fade));
                            else
                                Line(top + new V2(-3f, -8f), top, 1.6f, new Rgba(0.67f, 1f, 0.78f, 0.85f * fade));
                        }
                        else
                            Arc(ground, 3f + 9f * (f - 0.86f) / 0.14f, 1.2f, new Rgba(0.67f, 1f, 0.78f, 0.6f * fade * (1f - (f - 0.86f) / 0.14f)), 12);
                    }
                    EfEnd();
                    break;
                }
                case ZoneKind.Incense:  // the Censer's incense: soft puffs of smoke drifting up and thinning
                {
                    for (int k = 0; k < 3; k++)
                    {
                        float f = MathX.Fmod(t * 0.4f + k * 0.33f + z.Id * 0.21f, 1f);
                        V2 at = z.Pos + new V2(Mathf.Sin(z.Id * 2.1f + k * 2.3f) * z.Radius * 0.4f, -f * 18f);
                        if (Ef3D)
                            EfPuff(z.Pos + new V2(at.X - z.Pos.X, Mathf.Cos(z.Id * 1.3f + k * 1.9f) * z.Radius * 0.35f), 6f + f * 24f, z.Radius * (0.4f + 0.25f * f), c.WithAlpha(0.2f * timeLeft * (1f - 0.7f * f)));
                        else
                            Circle(at, z.Radius * (0.45f + 0.3f * f), c.WithAlpha(0.13f * timeLeft * (1f - 0.5f * f)), 14);
                    }
                    return;  // no timer ring: it's a trail
                }
                case ZoneKind.FlakRound:  // the Flak Cannon's Fire for Effect coming down (3D: FlakMoves.cs)
                    if (!Ef3D && Game.FfeLeft(z) > 0f)
                        IndRing(z.Pos, z.Radius, 2f, new Rgba(1f, 1f, 1f, 0.12f), 2f, z.Def.Color.WithAlpha(0.7f), 1f - Game.FfeLeft(z) / Mathf.Max(0.1f, z.Duration), 36);
                    return;
                case ZoneKind.ProximityShell:  // a Land Mine (TankAltLook.cs)
                    DrawFlakMine(z, t);
                    return;
                case ZoneKind.Steam:  // fire + water (SteamLook.cs)
                    DrawSteam(z, t);
                    return;
                case ZoneKind.ShockGrenade:  // the Scattergun's Shock Grenade (TankAltLook.cs)
                    DrawShockGrenade(z, t);
                    return;
                case ZoneKind.GasGrenade:  // a Gas Grenade gadget's cloud (TankAltLook.cs)
                    DrawGasGrenade(z, t);
                    return;
                case ZoneKind.DangerClose:  // the Grenade Launcher's volley: drawn with its moves (Views/Models/NadeMoves.cs)
                    if (In3D)
                        return;
                    break;
                case ZoneKind.SmokeShell:  // a Smoke Bomb gadget's smoke (GrenadeLauncherLook.cs)
                    DrawGlSmoke(z, t);
                    return;
                case ZoneKind.BlastOfuda:  // a Blast Ofuda stuck to an enemy or lying lit, its fuse burning (OfudaLook.cs)
                    DrawBlastOfuda(z, t);
                    return;
                case ZoneKind.Sanctum:  // a shining dome
                    if (fxOn)
                    {
                        DrawSanctum(z, t);  // SanctumLook.cs
                        return;
                    }
                    Circle(z.Pos, z.Radius, c.WithAlpha(0.12f + 0.04f * Mathf.Sin(t * 3f)), 56);
                    Arc(z.Pos, z.Radius - 6f, 2f, c.WithAlpha(0.5f), 56);
                    for (int k = 0; k < 8; k++)
                        Line(z.Pos, z.Pos + V2.FromAngle(MathX.Tau * k / 8f + t * 0.3f) * 26f, 3f, c.WithAlpha(0.8f));
                    break;
                case ZoneKind.WardOfLight:  // Guardian's Oath's ward: gold ground, a rune ring and two turning triangles; it fades out over its last second
                {
                    float fade = Mathf.Clamp01(z.T / 0.9f), grow = Mathf.Clamp01((z.Duration - z.T) / 0.4f), r = z.Radius * grow;
                    Circle(z.Pos, r, c.WithAlpha((0.14f + 0.04f * Mathf.Sin(t * 3f)) * fade), 56);
                    Circle(z.Pos, r * 0.6f, c.WithAlpha(0.10f * fade), 40);
                    Arc(z.Pos, r - 2f, 3f, c.WithAlpha(0.9f * fade), 56);
                    Arc(z.Pos, Mathf.Max(1f, r - 10f), 1.5f, c.WithAlpha(0.5f * fade), 56);
                    for (int k = 0; k < 3; k++)
                    {
                        float a = t * 0.5f + MathX.Tau * k / 3f;
                        Line(z.Pos + V2.FromAngle(a) * r * 0.7f, z.Pos + V2.FromAngle(a + MathX.Tau / 3f) * r * 0.7f, 1.5f, c.WithAlpha(0.5f * fade));
                        a = -t * 0.5f + MathX.Tau * k / 3f + 1.57f;
                        Line(z.Pos + V2.FromAngle(a) * r * 0.7f, z.Pos + V2.FromAngle(a + MathX.Tau / 3f) * r * 0.7f, 1.5f, c.WithAlpha(0.5f * fade));
                    }
                    break;
                }
                case ZoneKind.HallowedBladeFall:  // a gold circle and a beam while a giant sword drops down it (HallowedBladeLook.cs)
                    DrawHolySwordFall(z, t);
                    return;
                case ZoneKind.HallowedBlade:  // the planted sword, its ring and its arena-wide pulses (HallowedBladeLook.cs)
                    DrawHallowedBlade(z, t);
                    return;
                case ZoneKind.WorldTree:  // a great tree with roots spreading out
                    if (fxOn)
                    {
                        DrawWorldTree(z, t);  // WorldTreeLook.cs
                        return;
                    }
                    Circle(z.Pos, z.Radius, c.WithAlpha(0.1f), 48);
                    for (int k = 0; k < 7; k++)
                    {
                        float a = MathX.Tau * k / 7f + 0.3f * Mathf.Sin(t + k);
                        Line(z.Pos, z.Pos + V2.FromAngle(a) * z.Radius * 0.85f, 3f, new Rgba(0.45f, 0.32f, 0.2f, 0.7f));
                    }
                    Circle(z.Pos, 34f, c.WithAlpha(0.85f), 20);
                    Circle(z.Pos, 12f, new Rgba(0.45f, 0.32f, 0.2f), 12);
                    break;
                case ZoneKind.SmokeBomb:  // billowing grey puffs
                    if (fxOn)
                    {
                        DrawSmokeCloud(z, t);  // SmokeBombLook.cs
                        break;
                    }
                    Circle(z.Pos, z.Radius, c.WithAlpha(0.18f), 40);
                    for (int k = 0; k < 9; k++)
                    {
                        float pa = MathX.Tau * k / 9f + t * 0.25f, pr = z.Radius * (0.35f + 0.45f * MathX.Fmod(k * 0.53f + t * 0.1f, 1f));
                        Circle(z.Pos + V2.FromAngle(pa) * pr, z.Radius * 0.3f, c.WithAlpha(0.12f), 16);
                    }
                    break;
                case ZoneKind.HealingFootprint:  // a Healing Dash footprint (NinjaLooks.cs)
                    DrawFootprint(z, c, t);
                    return;
                case ZoneKind.SpiritWard:  // a paper talisman with a slowly turning seal ring; a bright rim for the damage it can still take
                    Circle(z.Pos, z.Radius, c.WithAlpha(0.08f), 48);
                    IndRing(z.Pos, z.Radius - 2f, 3f, c.WithAlpha(0.15f), 3f, c.WithAlpha(0.85f), MathX.Clamp01(z.GuardFrac), 48);
                    Arc(z.Pos, z.Radius * 0.55f, 2f, new Rgba(0.9f, 0.25f, 0.25f, 0.5f), 32, t * 0.5f, MathX.Tau * 0.8f);
                    if (AbThing("Talisman"))
                    {
                        AbTalisman(z, t);
                        break;
                    }
                    SetColor(new Rgba(1f, 0.93f, 0.78f));
                    Quad(z.Pos + new V2(-7f, -12f), z.Pos + new V2(7f, -12f), z.Pos + new V2(7f, 12f), z.Pos + new V2(-7f, 12f));
                    Line(z.Pos + new V2(0f, -8f), z.Pos + new V2(0f, 8f), 2.5f, new Rgba(0.9f, 0.2f, 0.2f));
                    break;
                case ZoneKind.BloodPool:
                    DrawBloodZone(z, c, t);  // GoreMortarLook.cs
                    break;
                case ZoneKind.VeinTrail:
                    DrawVeinTrail(z, t);  // VeinRushLook.cs
                    return;  // no timer ring: it's a trail
                case ZoneKind.StaticResidue:
                    DrawStaticResidue(z, t);  // LivingBoltLook.cs
                    return;  // no timer ring: it's a lane
                case ZoneKind.Drawbridge:
                    DrawDrawbridge(z, t);  // DrawbridgeLook.cs
                    return;
                case ZoneKind.Bloodbath:
                    DrawBloodbath(z, t);  // BloodbathLook.cs (its own time ring when Visual effects are off)
                    return;
                case ZoneKind.BloodSapling:
                    DrawBloodSapling(z, t);  // BloodGardenLook.cs (its own life ring)
                    return;
                case ZoneKind.BloodRitual:
                    DrawBloodRitual(z, t);  // BloodRitualLook.cs (no timer ring: its phases show its time)
                    return;
                case ZoneKind.Cover:
                    DrawCover(z, t);  // DeployableCoverLook.cs
                    return;
                case ZoneKind.DecoyDummy:
                    DrawDecoy(z, t);  // DecoyDummyLook.cs
                    return;
                case ZoneKind.TrojanHorse:
                    DrawTrojanHorse(z, t);  // TrojanHorseLook.cs (its own time arc)
                    return;
                case ZoneKind.MendingWeb:
                    DrawMendingWeb(z, t);  // MendingWebLook.cs (its own time line)
                    return;
                case ZoneKind.GustGate:
                    DrawGustGateZone(z, t);  // GustGateLook.cs (its own timer arc)
                    return;
                case ZoneKind.DragPylon:
                case ZoneKind.MedPylon:
                    DrawDragPylonZone(z, t);  // EngineerLook.cs
                    return;  // no timer ring: it stays until the next one
                case ZoneKind.Stasis:
                    DrawStasisZone(z, t);  // EngineerBotLook.cs
                    return;  // no timer ring: it lasts while Fire is held
                case ZoneKind.SafeRoom:
                    DrawSafeRoom(z, t);  // EngineerLook.cs (its own time ring)
                    return;
                case ZoneKind.SupplyDrop:
                    DrawSupplyDrop(z, t);  // SupplyDropLook.cs (its own time arc)
                    return;
                case ZoneKind.HazardFoam:
                    return;  // drawn all together after the zones (DrawHazardFoam, HazardFoamLook.cs)
                case ZoneKind.RocketDrop:
                    DrawRocketDrop(z, t);  // RocketDropLook.cs (no timer ring: the pod waits, then folds)
                    return;
                case ZoneKind.AegisStandard:
                case ZoneKind.PilgrimsStandard:
                case ZoneKind.WarStandard:
                    DrawKnightBanner(z, t);  // KnightBannersLook.cs (its own time arc)
                    return;
                case ZoneKind.BloodTotem:
                    DrawBloodTotemFloor(z, t);  // BloodTotemLook.cs (the wash, reach ring and roots; the totem and veins over the enemies)
                    return;
                case ZoneKind.GongSmoke:
                    DrawGongSmoke(z, t);  // FiveShadowGongLook.cs (it thins out instead of a timer ring)
                    return;
                case ZoneKind.FrostCrystal: case ZoneKind.Winterfall:  // (over the arena too: FrostLanceLook.cs, WinterfallLook.cs)
                case ZoneKind.BallLob:  // (drawn over the arena: BallLobLook.cs)
                    return;
                case ZoneKind.RocketFire:
                    DrawRocketFire(z, t);  // RocketDropLook.cs (it dies down instead of a timer ring)
                    return;
                case ZoneKind.ArmorDrop:
                    DrawArmorDrop(z, t);  // ArmorDropLook.cs (no timer ring: it folds once the vests are gone)
                    return;
                case ZoneKind.FieldHospital:
                    DrawHospitalZone(z, t);  // FieldHospitalLook.cs (its gate and time are drawn over the walls)
                    return;
                case ZoneKind.GrandSigil:
                    DrawGrandSigil(z, t);  // ArcanistLook.cs (its own time ring)
                    return;
                case ZoneKind.MyDomain:
                    DrawMyDomain(z, t);  // MyDomainLook.cs (its own time ring)
                    break;
                case ZoneKind.SanctumSigil:
                    DrawSanctumSigil(z, t);  // ArcanistLook.cs (its own time ring)
                    return;
                case ZoneKind.TelekineticCrush:
                    DrawArcCrush(z, t);  // ArcanistLook.cs
                    return;
                case ZoneKind.RiftOrb:
                    DrawRiftOrb(z, t);  // RiftGrimoireLook.cs (its own time arc)
                    return;
                case ZoneKind.Flood:
                    DrawFlood(z, t);  // FloodLook.cs (its own time ring when Visual effects are off)
                    return;
                case ZoneKind.BloodWall:
                    DrawBloodWallNode(z, t);  // BloodWallLook.cs
                    return;  // no timer ring: it's a wall
                case ZoneKind.Ballista:
                    DrawBallista(z, t);  // BallistaLook.cs (its own gauges: no timer ring)
                    return;
                case ZoneKind.DeployableTurret:
                    return;  // drawn over the arena's contents by DrawDeployTurrets (DeployTurretLook.cs)
                case ZoneKind.SleepyCat:
                    DrawSleepyCatFloor(z, t);  // SleepyCatLook.cs (the cat is drawn over the enemies: DrawSleepyCats)
                    return;  // no timer ring: it draws its own
                case ZoneKind.TortoiseOracle:
                    DrawTortoiseOracle(z, t);  // TortoiseOracleLook.cs
                    return;  // no timer ring: it draws its own
                case ZoneKind.HoneyRaid:
                    DrawHoneyRaidFloor(z, t);  // HoneyRaidLook.cs (the bee and the falling glob are drawn over the enemies: DrawHoneyRaids)
                    return;  // no timer ring: it draws its own
                case ZoneKind.TidalTusker:
                    return;  // drawn by DrawTuskerFloor and DrawTuskers (TidalTuskerLook.cs): it's its own clock
                case ZoneKind.BroodWeb:
                    DrawBroodWebFloor(z, t);  // BroodQueenLook.cs
                    return;  // no timer ring: it fades on its own
                case ZoneKind.MammothFall:
                    DrawMammothFloor(z, t);  // MammothFallLook.cs (the mammoth is drawn over the enemies: DrawMammoths)
                    return;  // no timer ring: it's its own clock
                case ZoneKind.Claymore:
                    DrawClaymore(z, t);  // ClaymoreLook.cs
                    return;  // no timer ring: the mine shows its own state
                case ZoneKind.Caltrop:
                    DrawCaltrop(z, t);  // CaltropRunLook.cs
                    return;  // no timer ring: it fades on its own
                case ZoneKind.LandShark:
                    DrawLandSharkPuddle(z, t);  // LandSharkLook.cs (the shark is drawn over the enemies: DrawLandSharks)
                    return;  // no timer ring: the puddle is its own clock
                case ZoneKind.Stampede:
                    DrawStampede(z, t);  // StampedeLook.cs
                    return;  // no timer ring: the herd is its own clock
                case ZoneKind.BonePhalanx:
                    DrawPhalanx(z, t);  // BonePhalanxLook.cs
                    return;  // no timer ring: the line is its own clock
                case ZoneKind.HoneyPool:
                    DrawHoneyPool(z, c, t);  // QueenLootLook.cs
                    break;
                case ZoneKind.HoneyPuddle:
                    DrawHoneyPuddle(z, t);  // HoneybeeLook.cs
                    return;  // no timer ring: it fades as it dries
                default:  // a zone with no look of its own: a softly pulsing circle
                    Circle(z.Pos, z.Radius, c.WithAlpha(0.1f + 0.04f * Mathf.Sin(t * 4f)), 48);
                    break;
            }
            IndClock(z.Pos, z.Radius, 2.5f, c.WithAlpha(0.7f), timeLeft, 48);
        }

        void DrawMinion(Minion m, float t)
        {
            if (m.Kind == MinionKind.ClotCrystal)
            {
                DrawClotCrystal(m, t);  // ClotCrystalsLook.cs (first: it draws its own guard, no field ring)
                return;
            }
            if (Game.IsCalling(m.Kind))
            {
                DrawCallingMinion(m, t);  // CallingsLook.cs
                return;
            }
            if (m.Kind == MinionKind.Wyvern)
            {
                DrawWyvernMinion(m, t);  // WyvernStaffLook.cs
                return;
            }
            if (m.Kind == MinionKind.BumbleBot)
            {
                DrawBumbleBot(m, t);  // BumbleRemoteLook.cs
                return;
            }
            if (m.Kind == MinionKind.Bee)
            {
                DrawBee(m, t);  // HoneybeeLook.cs
                return;
            }
            var d = m.Def;
            var c = d.Color;
            float rad = d.Radius * m.Scale, block = d.BlockRadius * m.Scale;
            if (m.T >= 0f && m.T < 1.5f && MathX.Fmod(t, 0.2f) < 0.1f)
                c = c.WithAlpha(0.4f);  // about to vanish
            bool staggered = d.BlockRadius > 0f && m.GuardFrac <= 0f;
            if (staggered)  // took too much fire: dazed, not blocking for a moment
            {
                c = c.Darkened(0.4f);
                for (int k = 0; k < 3; k++)
                    Circle(m.Disp + V2.FromAngle(t * 5f + MathX.Tau * k / 3f) * (rad + 6f), 2.5f, new Rgba(1f, 0.9f, 0.4f, 0.9f), 6);
            }
            if (block > rad && m.Kind != MinionKind.HiveDrone)  // the guardian spirit's bullet-eating field, fading as it soaks (a drone just guards its own little patch)
            {
                float g = MathX.Clamp01(m.GuardFrac);
                Circle(m.Disp, block, c.WithAlpha(0.04f + 0.1f * g), 40);
                Arc(m.Disp, block, 1f + 2f * g, c.WithAlpha(0.25f + 0.45f * g), 40);
            }
            if (Game.IsTitanLike(m.Kind))
            {
                DrawTitan(m, t);  // TitanLook.cs
                return;
            }
            if (m.Kind == MinionKind.Turret && fxOn)
            {
                DrawSentry(m, t);  // SentryNovaLook.cs
                return;
            }
            if (m.Kind == MinionKind.VectorBlock)
            {
                DrawVectorBlock(m, t);  // EngineerLook.cs
                return;
            }
            if (Game.IsBot(m.Kind))
            {
                DrawEngineerBot(m, t);  // EngineerBotLook.cs
                return;
            }
            if (m.Kind == MinionKind.Hydra)
            {
                DrawHydra(m, t);  // HydraLook.cs
                return;
            }
            if (m.Kind == MinionKind.Burrower)
            {
                DrawBurrower(m, t);  // BurrowerLook.cs
                return;
            }
            if (m.Kind == MinionKind.BasaltGolem)
            {
                DrawGolemWall(m, t);  // GolemWallLook.cs
                return;
            }
            if (m.Kind == MinionKind.ShadowCloneWall)
            {
                DrawCloneWall(m, t);  // CloneWallLook.cs
                return;
            }
            if (m.Kind == MinionKind.ShadowClone)
            {
                DrawClone(m, t);
                return;
            }
            if (m.Kind == MinionKind.Nimbus)
            {
                DrawNimbus(m, t);  // NimbusLook.cs
                return;
            }
            if (m.Kind == MinionKind.Treant)
            {
                DrawTreant(m, t, staggered);  // RootLook.cs
                return;
            }
            if (m.Kind == MinionKind.Thrall)
            {
                DrawThrall(m, t);  // ForcePactLook.cs
                return;
            }
            if (DrawLateMinion(m, t))
                return;  // the last six bosses' legendaries (LateLootLook.cs)
            if (m.Kind == MinionKind.WardenGuard)
            {
                DrawWardenGuard(m, t);  // WardenLook.cs
                return;
            }
            if (m.Kind == MinionKind.CloneMedic)
            {
                DrawCloneMedic(m, t);  // ShadowCloneMedicsLook.cs
                return;
            }
            if (m.Kind == MinionKind.Octopus)
            {
                DrawOctopus(m, t);  // OctopusFamiliarLook.cs
                return;
            }
            if (m.Kind == MinionKind.SoulLantern)
            {
                DrawSoulLantern(m, t);  // HealerKitLooks.cs
                return;
            }
            if (m.Kind == MinionKind.HiveDrone)
            {
                DrawHiveDrone(m, t);  // QueenLootLook.cs
                return;
            }
            if (m.Kind == MinionKind.HiveBomber)
            {
                DrawHiveBomber(m, t);  // QueenLootLook.cs
                return;
            }
            if (m.Kind == MinionKind.TwinScythe)
            {
                DrawTwinScythe(m, t);  // ReaperLootLook.cs
                return;
            }
            if (m.Kind == MinionKind.ThrownScythe)
            {
                DrawThrownScythe(m, t);  // ReaperLootLook.cs
                return;
            }
            if (m.Kind == MinionKind.Glyph)
            {
                DrawGlyph(m, t);  // GlyphStylusLook.cs
                return;
            }
            if (m.Kind == MinionKind.OrbitShard)
            {
                DrawArcShard(m, t);  // ArcanistLook.cs
                return;
            }
            if (m.Kind == MinionKind.Grimoire)
            {
                DrawGrimoire(m, t);  // RiftGrimoireLook.cs
                return;
            }
            if (m.Kind == MinionKind.DancingBlade)
            {
                DrawArcBlade(m, t);  // ArcanistLook.cs
                return;
            }
            if (m.Kind == MinionKind.Wolf)
            {
                DrawWolf(m, t);  // WolfLook.cs
                return;
            }
            if (m.Kind == MinionKind.SkeletonGuard)
            {
                DrawSkeleton(m, t);  // a Skeleton Guard or the Bone Colossus (BoneGuardLook.cs)
                return;
            }
            if (m.Kind == MinionKind.Bear)
            {
                DrawBear(m, t);  // BearLooks.cs
                return;
            }
            if (m.Kind == MinionKind.Butterfly)
            {
                DrawButterfly(m, t);  // WorldTreeLook.cs
                return;
            }
            if (m.Kind == MinionKind.BloodImp)
            {
                DrawBloodImp(m, t);  // BloodRitualLook.cs
                return;
            }
            if (m.Kind == MinionKind.BroodQueen)
            {
                DrawBroodQueen(m, t);  // BroodQueenLook.cs
                return;
            }
            if (m.Kind == MinionKind.Broodling)
            {
                DrawBroodling(m, t);  // BroodQueenLook.cs
                return;
            }
            if (m.Kind == MinionKind.Bat)
            {
                DrawBat(m, t);  // BatLook.cs
                return;
            }
            if (m.Kind == MinionKind.Phoenix)
            {
                DrawPhoenix(m, t);  // PhoenixLook.cs
                return;
            }
            float rot = d.Move == MinionMove.Static ? 0f : m.Aim;
            if (m.Kind == MinionKind.Wisp || m.Kind == MinionKind.Sprite)
                Circle(m.Disp, d.Radius * 2.2f, c.WithAlpha(0.2f), 12);
            if (m.Kind == MinionKind.LightOrb)  // a soft halo that pulses
                Circle(m.Disp, rad * (2.4f + 0.3f * Mathf.Sin(t * 6f + m.Id)), c.WithAlpha(0.22f), 16);
            bool fig = MsMinion(m, t);  // (a figure in the 3D view: Models/SculptedMinions.cs)
            if (!fig && m.Kind == MinionKind.Imp)
                DrawImpBody(m, rad, rot, c, t);
            else if (!fig)
                Polygon(m.Disp, rad, d.Sides, rot, c);
            if (d.Attack == MinionAttack.Shoot && !fig)
                Line(m.Disp, m.Disp + V2.FromAngle(m.Aim) * (rad + 7f), 4f, c);
            if (m.Kind == MinionKind.Sprite && !fig)
                Line(m.Disp - new V2(3, 0), m.Disp + new V2(3, 0), 1.5f, Rgba.White);
            if (m.T >= 0f && m.Duration > 0f)
                IndClock(m.Disp, rad + 5f, 2f, c.WithAlpha(0.5f), MathX.Clamp01(m.T / m.Duration), 24);
        }

        static readonly Rgba ImpInk = new Rgba(0.13f, 0.02f, 0.08f), ImpHorn = new Rgba(0.96f, 0.9f, 0.8f), ImpEye = new Rgba(1f, 0.9f, 0.35f);

        /// The Imp Caller's imp seen from above: a round body with horns, eyes, flapping bat wings and a flicking tail. (A plain
        /// red triangle was a Grunt at half size.)
        void DrawImpBody(Minion m, float rad, float rot, Rgba skin, float t)
        {
            V2 d = V2.FromAngle(rot), s = d.Orthogonal(), c = m.Disp;
            float flap = 0.75f + 0.25f * Mathf.Sin(t * 22f + m.Id), r = rad * 1.15f;
            var wing = skin.Darkened(0.35f);
            for (int k = -1; k <= 1; k += 2)
            {
                V2 w = s * (k * flap);
                SetColor(ImpInk);
                Tri(c + w * (r * 0.3f) + d * (r * 0.7f), c + w * (r * 2.6f) + d * (r * 0.35f), c + w * (r * 0.3f) - d * (r * 0.8f));
                SetColor(wing);
                Tri(c + w * (r * 0.4f) + d * (r * 0.5f), c + w * (r * 2.35f) + d * (r * 0.3f), c + w * (r * 1.4f) - d * (r * 0.75f));
                Tri(c + w * (r * 0.4f) + d * (r * 0.5f), c + w * (r * 1.4f) - d * (r * 0.1f), c + w * (r * 0.5f) - d * (r * 0.9f));
            }
            Line(c - d * (r * 0.8f), c - d * (r * 1.7f) + s * (r * 0.4f * Mathf.Sin(t * 9f + m.Id)), 2f, skin);
            Circle(c, r * 0.95f, ImpInk, 14);
            Circle(c, r * 0.78f, skin, 14);
            for (int k = -1; k <= 1; k += 2)
            {
                V2 h = c + d * (r * 0.55f) + s * (k * r * 0.5f);
                SetColor(ImpHorn);
                Tri(h - s * (k * r * 0.2f), h + s * (k * r * 0.18f), h + d * (r * 0.85f) + s * (k * r * 0.25f));
                Circle(c + d * (r * 0.28f) + s * (k * r * 0.3f), r * 0.17f, ImpEye, 8);
            }
        }

        /// A Shadow Clone: a dark copy of its ninja, flickering, with its time running out around it.
        static readonly Rgba InkEcho = new Rgba(0.65f, 0.55f, 1f);

        /// Thousand Clones, "Ink Echo": a violet brush-stroke silhouette standing in a pool of ink, with a ring that
        /// breathes and a thin health bar (Minion.GuardFrac) that turns red when it is nearly gone.
        void DrawClone(Minion m, float t)
        {
            float a = 0.9f + 0.08f * Mathf.Sin(t * 5f + m.Id);
            V2 c = m.Disp, dir = V2.FromAngle(m.Aim);
            float breathe = Mathf.Sin(t * 3f + m.Id * 1.7f);
            Circle(c, 30f, InkEcho.WithAlpha(0.10f), 28);  // the pool
            Circle(c, 22f, InkEcho.WithAlpha(0.18f), 24);
            Arc(c, 23f + breathe * 1.5f, 2f, InkEcho.WithAlpha(0.55f), 32);
            if (!MsMinion(m, t, a))
            {
                Circle(c, 13f, InkEcho.WithAlpha(a), 20);  // robe
                Circle(c + dir * 4f, 8f, InkEcho.Darkened(0.55f).WithAlpha(a), 16);  // head
                Arc(c, 13f, 3f, NinjaCloth.WithAlpha(a), 16, m.Aim - 1.0f, 2.0f);  // the headband
                Line(c + dir * 8f, c + dir * 24f, 2f, InkEcho.WithAlpha(a));  // blade
            }
            float f = Mathf.Clamp01(m.GuardFrac);
            V2 bar = c + new V2(-15f, 26f);
            Line(bar, bar + new V2(30f, 0f), 4f, new Rgba(0f, 0f, 0f, 0.6f));
            if (f > 0f)
                Line(bar, bar + new V2(30f * f, 0f), 4f, f > 0.4f ? InkEcho : new Rgba(1f, 0.38f, 0.44f));
        }

        /// An enemy, in layers: spawn ring, melee spikes, its type's effects behind the body, elite ring and
        /// status (tint, flames, mark), the body, ice, its type's details on top, then the health bar and icons.
        void DrawEnemy(Enemy e, float t)
        {
            Rgba col = Game.IsReaperCult(e.Type) ? CultTint(e) : e.Def.Color;  // the Reapers' cult: its sworn side (ReaperCultLook.cs)
            if (Game.IsBrute(e.Type))
                col = col.Mix(new Rgba(1f, 0.15f, 0.1f), 0.7f * Game.BruteRage(e));  // enrage: redder as it is shot (BruteEnrage.cs)
            float lift = LiftOf(e);  // thrown in the air: drawn above its shadow (LaunchLook.cs)
            V2 pos = Pv3D ? e.Disp : e.Disp - new V2(0f, lift);  // (the 3D view really lifts it: PvAloft)
            float r = (e.Type == EnemyType.Singularity ? e.Def.Radius : e.Radius) * JuiceScale(e);  // its Radius grows with the event horizon (SingularityLook.cs); JuiceScale: a hit's bulge (Juice.cs)
            bool spawning = game.IsSpawning(e);
            var show = spawning ? BossShowOf(e) : null;
            var stood = ShowPoseOf(show);  // a boss's entrance: how much of it is there yet, how high, how big (BossShow.cs)
            if (show != null)
            {
                if (!PvSculpted(e))
                    stood = ShowFlat(stood);
                if (stood.A <= 0.02f)
                    return;
                col = col.Mix(stood.Ink, stood.Tint);
                if (!PvSculpted(e))
                {
                    pos -= new V2(0f, stood.Z); r *= stood.K;
                }
            }
            else if (hopOn == e)
                col = col.WithAlpha(hopIn);  // (hovering out of a squad's hatch, all there: FloorShaftLook.cs)
            else if (spawning)
            {
                IndRim(pos, r + 6f + 4f * Mathf.Sin(t * 12f), 2f, col.WithAlpha(0.6f), 32, 5f);
                col = col.WithAlpha(0.35f);
            }
            if (e.Type == EnemyType.Gatekeeper || e.Type == EnemyType.Shadow)
            {
                bool hit = e.Flash > 0f || JuiceFlash(e);
                if (e.Type == EnemyType.Gatekeeper && PvSculptModel(e, pos, r, col, t)) { }  // (the 3D view: a vault door on legs, Views/Models/SculptedOmens.cs)
                else if (e.Type == EnemyType.Gatekeeper)
                    DrawGatekeeper(e, pos, r, hit, spawning, t);  // ChallengeLook.cs
                else
                    DrawShadow(e, pos, r, hit, spawning, t);
                return;
            }
            if (e.Type == EnemyType.RiotCaptain)
            {
                DrawRiotCaptain(e, pos, r, e.Flash > 0f || JuiceFlash(e), spawning, t);  // RiotCaptainLook.cs
                return;
            }
            if (e.Type == EnemyType.SpawnPortal)
            {
                DrawSpawnPortal(e, pos, r, e.Flash > 0f || JuiceFlash(e), spawning, t);  // SpawnPortalLook.cs
                return;
            }
            if (e.Type == EnemyType.HiveBomber && e.Phase >= 1)
            {
                DrawFlankBomber(e, pos, r, e.Flash > 0f || JuiceFlash(e), spawning, t);  // Swarm's flanking bombers (QueenLook.cs)
                return;
            }
            bool pac = PacSkin && !spawning && PacGhostable(e);  // the Pac-Man skin: a ghost in its role's colour (PacmanLook.cs)
            // Melee enemies are spiky, so you can tell rushers from shooters at a glance.
            if (e.Def.Melee && !pac && !spawning && e.Type != EnemyType.SecurityCamera && !HiveKin.Is(e.Type) && !QuarryKin.Is(e.Type) && !CourtKin.Is(e.Type) && !LarderKin.Is(e.Type) && !Game.IsInfall(e.Type) && !Game.IsSquall(e.Type) && !Game.IsPenumbral(e.Type) && !Game.IsReaperCult(e.Type) && e.Type != EnemyType.Swarmer && e.Type != EnemyType.Rioter && e.Type != EnemyType.Thug && e.Type != EnemyType.Shiv && e.Type != EnemyType.HiveEgg && e.Type != EnemyType.ReaperPillar && !Zombies.Is(e.Type) && !Game.IsNonShooter(e.Type) && e.Type != EnemyType.Guard && e.Type != EnemyType.RiotShield
                && !PvEnemyHasModel(e) && !PvSculpted(e))  // (its model has its own spikes: Views/Models/EnemyModels.cs)
                DrawMeleeSpikes(e, pos, r, col, t);
            if (Zombies.Is(e.Type))
                DrawZombieUnder(e, pos, r, t);  // its spore haze, frenzy streaks and the Crawler's hold (ZombieLook.cs)
            DrawEnemyShadow(e, pos + new V2(0f, Pv3D ? 0f : lift), r * (1f - lift / 120f));  // EnemyPresenceLook.cs (on the ground under a lifted one)
            float under = show == null ? 1f : stood.A * Smooth(ShowT(show), Game.EntranceTime(e.Type) - 0.7f, Game.EntranceTime(e.Type));  // (a boss's own glow on the floor: as its entrance ends)
            if (under > 0.02f)
            {
                glAlpha = under;
                col = DrawEnemyUnderlay(e, pos, r, col, spawning, t);
                glAlpha = 1f;
            }
            float lungeWind = spawning ? -1f : LungeCoil(e, ref pos, ref r, t);  // a lunger coiling back over its wind-up (LungeLaneLook.cs)
            if (Game.IsReaperCult(e.Type) && !pac)
                DrawCultUnder(e, pos, r, col, spawning, t);  // a tether, a revive's ghost, a lantern's lanes (ReaperCultLook.cs)
            if (pac)
                col = PacRoleColor(e);
            if (Game.IsSecurity(e.Type) && e.Type != EnemyType.Second && !spawning)  // (a Second fans its daggers: CourtLook.cs)
                DrawSecurityUnder(e, pos, r, t);  // its locked shot and its reload ring (SecurityLook.cs)
            if (e.Type == EnemyType.SecurityCamera && !spawning)
                DrawCameraCone(e, pos, t);  // its light across the floor (SecurityCameraLook.cs)
            if (Game.IsNonShooter(e.Type) && !spawning)
                DrawNonShooterUnder(e, pos, r, t);  // the hook's aim line and cable, the Acolyte's cone, the Turnkey's traps (NonShooterLooks.cs)
            if (e.Elite)
                IndRim(pos, r + 5f, 2.5f, new Rgba(1f, 0.85f, 0.3f, 0.9f), 32, 6f);
            col = DrawEnemyStatus(e, pos, r, col, t);
            if (e.Flash > 0f || JuiceFlash(e))
                col = col.Mix(Rgba.White, HitFlashMix(e));  // softer under steady fire (Juice.cs)
            glAlpha = stood.A;
            if (pac)
                DrawPacGhost(e, pos, r, col, t);
            else if (PvSculptModel(e, pos, r, col, t)) { }  // (the 3D view: a sculpted figure, Views/Models/SculptedEnemies.cs)
            else if (Zombies.Is(e.Type))
                DrawZombieBody(e, pos, r, col, t);  // its own shape (ZombieLook.cs)
            else if (e.Type == EnemyType.Shiv)
                DrawShivBody(e, pos, r, col, t);  // PrisonLook.cs: Hooded or Twin Shanks
            else if (e.Type == EnemyType.Thug)
                DrawThugBody(e, pos, r, col, t);  // PrisonLook.cs: the hunched bruiser
            else if (e.Type == EnemyType.Rioter)
                DrawRioterBody(e, pos, r, col, t);  // WardenLook.cs: a Brawler or a Ball and Chain
            else if (e.Type == EnemyType.Swarmer)
                DrawChomper(e, pos, r, col, t);
            else if (HiveKin.Is(e.Type))
                DrawHiveBody(e, pos, r, col, t);  // HiveLook.cs: the Hive Queen's faction
            else if (e.Type == EnemyType.HiveQueen)
                DrawQueenBody(e, pos, r, col, t);  // QueenBodyLook.cs: the Brood Mother
            else if (e.Type == EnemyType.Wisp)
                DrawWispBody(e, pos, r, col, t);  // ReaperCultLook.cs
            else if (Game.IsInfall(e.Type))
                DrawInfallBody(e, pos, r, col, t);  // InfallLook.cs: the Singularity's faction
            else if (Game.IsPenumbral(e.Type))
                DrawPenumbralBody(e, pos, r, col, t);  // PenumbralLook.cs: the Eclipse's faction
            else if (QuarryKin.Is(e.Type))
                DrawQuarryBody(e, pos, r, col, t);  // QuarryLook.cs: the Colossus's faction
            else if (CourtKin.Is(e.Type))
                DrawCourtBody(e, pos, r, col, t);   // CourtLook.cs: the Duelist's faction
            else if (e.Type == EnemyType.Duelist || e.Type == EnemyType.Decoy)
                DrawDuelistBody(e, pos, r, t);  // DuelistBodyLook.cs: the Maestro
            else if (LarderKin.Is(e.Type))
                DrawLarderBody(e, pos, r, col, t);  // LarderLook.cs: the Devourer's faction
            else if (Game.IsSquall(e.Type))
                DrawSquallBody(e, pos, r, col, t);  // SquallLook.cs: the Storm Herald's faction
            else if (e.Type == EnemyType.SecurityGuard)
                DrawSecurityBody(e, pos, r, col, t);  // SecurityLook.cs
            else if (e.Type == EnemyType.GasGrenadier)
                DrawGrenadierBody(e, pos, r, t);  // WardenLook.cs: the officer in olive drab, a canister bandolier, the mask's hood
            else if (e.Type == EnemyType.RiotShield)
                DrawRiotShieldBody(e, pos, r, t);  // WardenLook.cs: the officer in riot fatigues and helmet (its shield: DrawRiotShield)
            else if (e.Type == EnemyType.TaserGuard)
                DrawTaserGuardBody(e, pos, r, t);  // TaserLook.cs: the officer in slate, hi-vis band
            else if (e.Type == EnemyType.Guard)
                DrawGuardBody(e, pos, r, col, t);  // WardenLook.cs: the corrections officer and its nightstick swing
            else if (e.Type == EnemyType.Warden)
                DrawWardenBody(e, pos, r, col, spawning, t);  // WardenBodyLook.cs: the Chief Warden, posed for each move
            else if (e.Type == EnemyType.StormHerald && (!spawning || show != null))
                DrawHeraldBody(e, pos, r, col, t);  // HeraldBodyLook.cs: the Tempest Herald
            else if (e.Type == EnemyType.Colossus)
                DrawColossusBody(e, pos, r, t);  // ColossusBodyLook.cs: the Quarry Golem, posed for each move
            else if (e.Type == EnemyType.Devourer)
                DrawDevourerBody(e, pos, r, col, t);  // DevourerBodyLook.cs: the Lamprey
            else if (e.Type == EnemyType.Lich)
                DrawLichBody(e, pos, r, col, t);  // LichBodyLook.cs: the Hooded Sorcerer, the Wraith in the Final Rite
            else if (e.Type == EnemyType.Phylactery)
                DrawPhylactery(e, pos, r, col, t);  // LichBodyLook.cs: a soul jar
            else if (e.Type == EnemyType.SecurityCamera)
                DrawSecurityCamera(e, pos, r, col, t);  // SecurityCameraLook.cs: the dome on its corner plate
            else if (Game.IsNonShooter(e.Type))
                DrawNonShooterBody(e, pos, r, col, t);  // NonShooterLooks.cs
            else if (e.Type == EnemyType.Singularity)
                DrawSingularityCore(e, pos, r, col, t);  // SingularityLook.cs: a lensed black hole
            else if (e.Type == EnemyType.SingularityShard)
                DrawSingularityShard(e, pos, r, col, t);  // SingularityLook.cs: a small one
            else if (e.Type == EnemyType.GravityWell || e.Type == EnemyType.CageWell)
                DrawSingularityWell(e, pos, r, col, t);  // SingularityLook.cs: a small one
            else if (e.Type == EnemyType.Eclipse)
                DrawEclipseBody(e, pos, r, col, t);  // EclipseLook.cs: the sun, the moon crossing it a step each phase
            else if (Game.IsTwin(e.Type))
                DrawTwinBody(e, pos, r, col, t);  // ReaperBodyLook.cs: a Hooded Reaper
            else if (e.Type == EnemyType.DualReaper)
                DrawDualBody(e, pos, r, col, t);  // ReaperBodyLook.cs
            else if (!PvEnemyModel(e, pos, r, col, EnemyRotation(e, t), t))  // (a camera view: a basic enemy's model, Views/Models/EnemyModels.cs)
                Polygon(pos, r, e.Def.Sides, EnemyRotation(e, t), col);
            bool ice3D = EfFreeze(e, pos, r);  // (the 3D view: the ice goes round it, DrawFrozen3D, Views/Models/EffectsIce.cs)
            if (!ice3D && e.Frozen && !LeapCaged(e))  // (a Leap Slam's stun draws its own cage: LeapSlamLook.cs)
            {
                if (fxOn)
                {
                    if (!DrawBloodIce(e, pos, r, t) && !DrawTombSpires(e, pos, r, t))  // a Blood Freeze's crystal (BloodFreezeLook.cs), a Glacial Tomb's spires (GlacialTombLook.cs)
                        DrawIceBlockFacets(e, pos, r, t);  // FrostNovaLook.cs
                }
                else
                    DrawIceBlock(e, pos, r, t);
            }
            if (!ice3D)
                DrawFrostChill(e, pos, r);  // the Frost Lance's chill pips (FrostLanceLook.cs)
            if (!ice3D && bfStates.Count > 0)
                DrawBloodShatter(e, pos, r, t);  // the crystal breaking as the freeze ends (BloodFreezeLook.cs)
            if (!ice3D && tombStates.Count > 0)
                DrawTombShatter(e, pos, r, t);  // the spires breaking as the freeze ends (GlacialTombLook.cs)
            if (!pac && !(PvSculpted(e) && MsHoldsAll(e.Type)))  // (a sculpted figure has its own face and weapon)
                DrawEnemyDetails(e, pos, r, col, t);
            glAlpha = 1f;
            if (show != null)
                return;  // (nothing on it yet)
            if (lungeWind > 0.45f)
                DrawLungeGlint(e, pos, r, lungeWind);
            if (e.Venomed && !Pv3D)
                DrawVenomOver(e, pos, r, t);  // Poison Dart: the rim, bubbles and the stuck dart (PoisonDartLook.cs; the 3D view's: EffectsStatus.cs)
            LevelRound(pos);
            DrawJobMarker(e, pos, r);  // JobMarkerLook.cs
            LevelEnd();
            DrawVarietyOnEnemy(e, pos, r, t);  // bubbles, trait markers (VarietyLook.cs)
            PvOverhead(pos, r);  // (a camera view: what's next stands over its head, Views/Models/Relief.cs)
            LevelRound(pos);  // (and level, however the camera is turned: CameraRotate.cs)
            // Bosses get a bar at the top of the screen instead.
            bool bar = e.Hp < e.MaxHp && !e.Def.IsBoss && !spawning && !Game.IsTrap(e.Type) && EnemyHpBarsOn;  // (Settings > Gameplay > Health bars)
            if (bar)
            {
                float w = Mathf.Max(30f, r * 2f);
                GhostBar(pos + new V2(-w / 2f, -r - 10f), w, 4f, e.Hp / e.MaxHp, e.Venomed ? VenomBar : new Rgba(1f, 0.3f, 0.3f), EnemyKey(e.Id));  // (green while Poison Dart's venom eats it)  // HealthBars.cs
            }
            if (e.BubbleFrac > 0f && !spawning && !e.Def.IsBoss)
                DrawShieldBar(e, pos, r);  // BubbleLook.cs
            if (e.BoneMarked && !spawning)
                DrawBoneMark(e, pos, r, t);  // BoneGuardLook.cs
            if (e.BleedStacks > 0 && !Ef3D)
                DrawBleedDrops(e, pos, r, t);  // HemomancerLook.cs (the 3D view's circle its body: ElStacks, EffectsStatus.cs)
            if (e.BlastStacks > 0 && !spawning)
                DrawBlastStacks(e, pos, r, t);  // BloodBlastLook.cs
            LevelEnd();
            if (e.NeedlesIn > 0)
                DrawNeedlesInEnemy(e, pos, r);  // Bloodletting needles (AcupunctureLook.cs)
            for (int k = 0; k < e.StarsStuck && k < 8; k++)  // Shuriken stars stuck in it, waiting to be recalled
                DrawStar(pos + V2.FromAngle(k * 2.4f + e.Id) * (r * 0.75f), 4f, k * 0.7f, Defs.BulletColor(Defs.StarShot));
            foreach (var hunter in game.Players.Values)
                if (hunter.PreyId == e.Id && hunter.Weapon.Id == WeaponId.WolfWhistle)
                {
                    DrawPreyMark(pos, r, t);  // the Wolf Whistle's pack is hunting it
                    break;
                }
            LevelRound(pos);
            bool aloft = Game.Airborne(e) && !spawning;
            if (e.Dazed && !spawning && !aloft)
                DrawDazeStars(pos + new V2(0f, -r - 7f), r, t);
            if (e.Open && !spawning && !Ef3D)
                DrawOpenMark(pos, r, t);  // left open by a perfect parry (SkillLook.cs; the 3D view's stands round it: ElOpened, EffectsStatus.cs)
            if (e.CatNap > 0 && !spawning)
                DrawCatMarks(e, pos, r, t);  // a Sleepy Cat's paw, or its sleep (SleepyCatLook.cs)
            int rows = spawning ? 0 : DrawEffectBar(e, pos, r, bar);  // EffectBar.cs
            V2 over = pos + new V2(0f, -r - (bar ? 25f : 17f) - rows * 5f);
            if (aloft)
                over -= new V2(0f, DrawAirMark(over, r, t));  // up in the air: hits on it count for more (LaunchLook.cs)
            DrawStatusIcons(e, over, t);
            LevelEnd();
        }

        /// Dazed by a close-in hit (Core/Daze.cs): three little yellow stars wheel round over its head.
        void DrawDazeStars(V2 c, float r, float t)
        {
            float rx = Mathf.Clamp(r * 0.9f, 14f, 30f), ry = rx * 0.35f;
            var gold = new Rgba(1f, 0.88f, 0.3f);
            for (int k = 0; k < 3; k++)
            {
                float a = t * 7f + k * MathX.Tau / 3f;
                float depth = 0.5f + 0.5f * Mathf.Sin(a);  // 1 in front, 0 behind
                V2 at = c + new V2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
                float sz = 4.5f + 2f * depth;
                var col = gold.WithAlpha(0.55f + 0.45f * depth);
                Polygon(at, sz, 3, -MathX.Pi / 2f + t * 3f, col);   // two triangles: a six-point star
                Polygon(at, sz, 3, MathX.Pi / 2f + t * 3f, col);
                Circle(at, sz * 0.35f, Rgba.White.WithAlpha(0.8f * depth), 6);
            }
        }

        /// A Swarmer: a white disc with a wedge for a mouth that points where it runs. No eyes. The mouth gapes wider as it
        /// closes in on you, and chews quickly while it walks.
        void DrawChomper(Enemy e, V2 pos, float r, Rgba col, float t)
        {
            float nearest = 9999f;
            foreach (var p in game.Players.Values)
                if (!p.Downed)
                    nearest = Mathf.Min(nearest, p.Disp.DistanceTo(pos));
            float near = MathX.Clamp01(1f - nearest / 120f);
            float chew = 0.5f + 0.5f * Mathf.Sin(t * 11f + e.Id * 1.7f);
            float open = 0.18f + 0.5f * chew * (0.5f + 0.5f * near);
            float face = e.Facing;
            SetColor(col.Darkened(rlOn ? 0.1f : 0.45f));  // (raised in a camera view: lit)
            const int segs = 16;
            V2 prev = pos + V2.FromAngle(face + open) * r;
            for (int i = 1; i <= segs; i++)
            {
                V2 next = pos + V2.FromAngle(face + open + (MathX.Tau - 2f * open) * i / segs) * r;
                Tri(pos, prev, next);
                prev = next;
            }
            V2 lip0 = pos + V2.FromAngle(face + open) * r, lip1 = pos + V2.FromAngle(face - open) * r;
            Arc(pos, r, 2.5f, col, 20, face + open, MathX.Tau - 2f * open);
            Line(lip0, pos, 2.5f, col);
            Line(lip1, pos, 2.5f, col);
        }

        void DrawMeleeSpikes(Enemy e, V2 pos, float r, Rgba col, float t)
        {
            int spikes = Game.IsBrute(e.Type) ? 10 : 8;
            float spin = t * 0.6f;
            for (int k = 0; k < spikes; k++)
            {
                float a = spin + MathX.Tau * k / spikes;
                V2.Axes(a, out V2 d, out V2 side);
                SetColor(col.Mix(new Rgba(1f, 0.95f, 0.85f, col.A), 0.35f));
                Tri(pos + d * (r + 6f), pos + d * (r - 2f) + side * (r * 0.28f), pos + d * (r - 2f) - side * (r * 0.28f));
            }
        }

        /// Each type's effects behind its body. Returns the body colour (a Shade flickers).
        Rgba DrawEnemyUnderlay(Enemy e, V2 pos, float r, Rgba col, bool spawning, float t)
        {
            switch (Game.SharesWith(e.Type))
            {
                case EnemyType.Spinner:
                    if (e.Phase == 1 && !spawning && !(In3D && BasicBlender))  // bursting: a hot glow (its figure's ring lights up itself: BasicBlender.cs)
                        Circle(pos, r + 8f + 3f * Mathf.Sin(t * 20f), new Rgba(1f, 0.6f, 0.2f, 0.25f), 24);
                    break;
                case EnemyType.Warden:
                    DrawWardenUnderlay(e, pos, r, t);  // WardenLook.cs
                    break;
                case EnemyType.Lunger:
                case EnemyType.Shiv:
                case EnemyType.ScytheWraith:
                    DrawLungerTell(e, pos, r, col, t);
                    break;
                case EnemyType.RiotShield:
                    DrawLungeLane(e, pos, r, t);  // its bash wind-up, same lane as the others (LungeLaneLook.cs)
                    break;
                case EnemyType.HiveBomber:  // a hot glow and a faint streak along its flight line
                    if (!spawning)
                    {
                        Circle(pos, r + 5f + 2f * Mathf.Sin(t * 30f), new Rgba(1f, 0.5f, 0.15f, 0.3f), 16);
                        V2 ahead = V2.FromAngle(e.Facing);
                        Line(pos, pos + ahead * 90f, 3f, new Rgba(1f, 0.5f, 0.2f, 0.18f));
                    }
                    break;
                case EnemyType.HiveQueen:
                    DrawQueenUnderlay(e, pos, r, t);  // QueenLook.cs
                    break;
                case EnemyType.ReaperOfDusk:
                case EnemyType.ReaperOfDawn:
                    DrawTwinShell(e, pos, r, t);
                    DrawReaperShiftOn(e, pos, r, t);  // fusing or splitting (ReaperShiftLook.cs)
                    break;
                case EnemyType.DualReaper:
                    DrawDualUnderlay(e, pos, r, t);  // ReaperLook.cs
                    break;
                case EnemyType.Duelist:
                    DrawStageShiftBoss(e, pos, r, t);  // changing phase (StageShiftLook.cs)
                    break;
                case EnemyType.Singularity:
                    DrawSingularityUnderlay(e, pos, r, col, t);  // SingularityLook.cs
                    break;
                case EnemyType.Colossus:
                    DrawColossusUnderlay(e, pos, r, t);  // ColossusLook.cs
                    if (e.Colossus != null && e.Colossus.Stage >= ColStage.MoltenCore)
                        col = new Rgba(0.36f, 0.25f, 0.2f);  // its shell burnt dark over the molten core
                    break;
                case EnemyType.SingularityShard:
                    DrawSingularityShardUnderlay(e, pos, r, col, t);
                    break;
                case EnemyType.Shade:
                    col = col.WithAlpha((menuPreview ? 0.75f : 0.45f) + (menuPreview ? 0.2f : 0.35f) * Mathf.Sin(t * 9f + e.Id));  // flickers in and out
                    break;
                case EnemyType.Lich:
                    col = DrawLichUnderlay(e, pos, r, col, t);  // LichLook.cs
                    break;
                case EnemyType.Phylactery:
                    Circle(pos, r * 2.2f, col.WithAlpha(0.15f + 0.1f * Mathf.Sin(t * 6f)), 24);
                    break;
                case EnemyType.GravityWell:
                    if (!spawning)
                        DrawWellPull(e, pos, r, SingHeatCol(SingHeatNow()), t);  // in the Singularity's phase heat (SingularityLook.cs)
                    break;
                case EnemyType.StormHerald:
                    DrawHeraldUnderlay(e, pos, r, t);  // HeraldLook.cs
                    break;
                case EnemyType.Devourer:
                    DrawDevourerUnderlay(e, pos, r, t);  // DevourerLook.cs
                    break;
                case EnemyType.Eclipse:
                    DrawEclipseCorona(e, pos, r, col, t);
                    break;
            }
            return col;
        }

        /// The Warden's cross streams: faint guides along the four arms (hidden while it moves).
        void DrawWardenCrossGuides(Enemy e, V2 pos, float r)
        {
            for (int k = 0; k < 4; k++)
            {
                V2 d = V2.FromAngle(e.Facing + MathX.Pi / 2f * k);
                Line(pos + d * r, pos + d * (r + 420f), 10f, new Rgba(1f, 0.35f, 0.45f, 0.07f));
                Line(pos + d * r, pos + d * (r + 420f), 2f, new Rgba(1f, 0.45f, 0.55f, 0.18f));
            }
        }

        /// Winding up: the shared lane. Leaping: a smear behind it.
        void DrawLungerTell(Enemy e, V2 pos, float r, Rgba col, float t)
        {
            DrawLungeLane(e, pos, r, t);  // the wind-up: the shared lane (LungeLaneLook.cs)
            if (e.Phase == 2 && !(e.Type == EnemyType.Lunger && In3D && BasicBlender))  // (its figure's jets trail it: BasicBlender.cs)
                for (int k = 1; k <= 3; k++)
                    Circle(pos - V2.FromAngle(e.Facing) * (r * 0.9f * k), r * (1f - 0.2f * k), col.WithAlpha(0.35f / k), 12);
        }

        /// The Twin Reapers: an enraged glow, or Soul Bond's immune shell with orbiting runes.
        void DrawTwinShell(Enemy e, V2 pos, float r, float t)
        {
            if (e.Phase == 1)  // enraged
                Circle(pos, r + 10f + 4f * Mathf.Sin(t * 14f), new Rgba(1f, 0.2f, 0.2f, 0.25f), 32);
            else if (e.Phase == 2)  // Soul Bond: immune, wrapped in a pale shell with orbiting runes
            {
                Circle(pos, r + 14f, new Rgba(0.9f, 0.9f, 1f, 0.18f), 40);
                Arc(pos, r + 14f, 3f, new Rgba(0.95f, 0.95f, 1f, 0.85f), 40);
                for (int k = 0; k < 5; k++)
                    Polygon(pos + V2.FromAngle(t * 1.5f + MathX.Tau * k / 5f) * (r + 14f), 4f, 4, t * 3f, new Rgba(1f, 1f, 1f, 0.9f));
            }
        }

        /// A gravity well's pull range, with rings falling inward.
        void DrawWellPull(Enemy e, V2 pos, float r, Rgba col, float t)
        {
            Circle(pos, Game.WellPullRange, col.WithAlpha(0.05f), 40);
            for (int k = 0; k < 3; k++)
            {
                float f = 1f - MathX.Fmod(t * 0.9f + k / 3f + e.Id * 0.13f, 1f);
                IndRim(pos, r + 6f + f * (Game.WellPullRange - r - 6f), 1.5f, col.WithAlpha(0.4f * (1f - f)), 40, 4f);
            }
        }

        /// Status effects tint the body (frozen, chilled, burning with flames licking up) and Mark for Death
        /// adds a reticle; icons above it say which ones (see DrawStatusIcons). Returns the tinted colour.
        Rgba DrawEnemyStatus(Enemy e, V2 pos, float r, Rgba col, float t)
        {
            bool stands = ElStand(e, pos, r, ref col, t);  // the 3D view: fire, frost, water, bolts, stone and light stand round it (Views/Models/EffectsStatus.cs), not the flat marks here
            if (e.Frozen && !LeapCaged(e))
            {
                if (!(fxOn && bfStates.ContainsKey(e.Id)))  // (a Blood Freeze's crystal shows the enemy through it: BloodFreezeLook.cs)
                    col = col.Mix(new Rgba(0.75f, 0.92f, 1f), 0.85f);  // frosted almost white-blue
            }  // frosted almost white-blue
            else if (e.Chilled && !stands)
                col = col.Mix(IceColor, 0.35f);
            if (e.Burning && !stands)
            {
                col = col.Mix(FireColor, 0.25f + 0.15f * Mathf.Sin(t * 18f + e.Id));
                // Flames licking up off the top of it.
                for (int k = 0; k < 4; k++)
                {
                    float f = MathX.Fmod(t * 1.6f + k * 0.25f + e.Id * 0.17f, 1f);
                    V2 at = pos + new V2((k - 1.5f) * r * 0.45f + 2f * Mathf.Sin(t * 9f + k), -r * 0.4f - f * r * 0.9f);
                    Circle(at, (1f - f) * (4f + r * 0.28f), FireColor.Mix(new Rgba(1f, 0.85f, 0.3f), f).WithAlpha(0.9f * (1f - f)), 8);
                }
            }
            if (e.Wet && !stands)
                col = DrawWet(e, pos, r, col, t);  // Tsunami (ElementalistLooks.cs)
            if (e.Bleeding && !stands)
            {
                col = col.Mix(BleedColor, 0.18f);
                // Drops falling off it.
                for (int k = 0; k < 3; k++)
                {
                    float f = MathX.Fmod(t * 1.3f + k * 0.33f + e.Id * 0.21f, 1f);
                    V2 at = pos + new V2((k - 1f) * r * 0.5f, r * 0.2f + f * r * 1.1f);
                    Circle(at, 2.2f + r * 0.08f, BleedColor.WithAlpha(0.85f * (1f - f)), 6);
                }
                if (fxOn && e.BleedHits > 0)
                    DrawBleedScars(e, pos, r, t);  // claw scars, one set per two stacked hits (BearLooks.cs)
            }
            if (e.Venomed && !stands)
                col = DrawVenomed(e, pos, r, col, t);  // Poison Dart (PoisonDartLook.cs)
            if (e.Charged && !stands)
                col = DrawCharged(e, pos, r, col, t);  // Charged.cs
            if (e.Brittle && !stands)
                col = DrawBrittle(e, pos, r, col, t);  // Brittle.cs (ElementStatusLook.cs)
            if (e.Dazzled && !stands)
                col = DrawDazzled(e, pos, r, col, t);  // Dazzled.cs (ElementStatusLook.cs)
            if (e.Marked && fxOn && !stands)  // Mark for Death: the reticle lock and skull (SoldierLooks.cs)
            {
                col = col.Mix(new Rgba(1f, 0.42f, 0.35f), 0.2f);
                DrawMarkLook(e, pos, r, t);
            }
            else if (e.Marked && !stands)  // Mark for Death: a rotating red reticle
            {
                var mc = new Rgba(1f, 0.2f, 0.2f, 0.9f);
                for (int k = 0; k < 4; k++)
                    Arc(pos, r + 12f, 2.5f, mc, 6, t * 2f + k * MathX.Pi / 2f, 0.9f);
            }
            return col;
        }

        /// How the body is turned: toward its aim, spinning, or slowly drifting round.
        static float EnemyRotation(Enemy e, float t)
        {
            switch (e.Type)
            {
                case EnemyType.Swarmer:
                case EnemyType.Lunger:
                case EnemyType.Brute:
                case EnemyType.Wisp:
                case EnemyType.ScytheWraith:
                case EnemyType.Gravedigger:
                case EnemyType.BoundWraith:
                case EnemyType.Lamplighter:
                case EnemyType.Shard:
                case EnemyType.Mortar:
                case EnemyType.Shielder:
                case EnemyType.HiveBomber:
                case EnemyType.RiotShield:
                case EnemyType.GasGrenadier:
                case EnemyType.Shambler:
                case EnemyType.Runner:
                case EnemyType.Spitter:
                case EnemyType.Crawler:
                case EnemyType.Bloater:
                case EnemyType.Shrieker:
                case EnemyType.Mender:
                case EnemyType.GraveCaller:
                case EnemyType.HookThrower:
                case EnemyType.Spinner:
                    return t * (e.Phase == 1 ? 7f : 1.5f) + e.Id;  // revs up while it's spraying
                case EnemyType.Singularity:
                    return t * (e.Phase == 1 ? -3f : 1f);
                case EnemyType.Duelist:
                case EnemyType.Decoy:
                    return e.Facing;  // its point is its blade (DuelistLook.cs); the decoys copy it
                default:
                    return t * 0.4f + e.Id;
            }
        }

        /// Frozen: encased in an angular block of ice with a glint.
        void DrawIceBlock(Enemy e, V2 pos, float r, float t)
        {
            Arc(pos, r + 5f, 3f, IceColor.WithAlpha(0.95f), 6, MathX.Pi / 6f, MathX.Tau);
            Polygon(pos, r + 5f, 6, MathX.Pi / 6f, IceColor.WithAlpha(0.35f));
            float g = MathX.Fmod(t * 0.7f + e.Id * 0.3f, 1f);
            Line(pos + new V2(-r * 0.6f, -r * 0.2f + g * r * 0.5f), pos + new V2(-r * 0.1f, -r * 0.7f + g * r * 0.5f), 2f, Rgba.White.WithAlpha(0.8f));
        }

        /// Each type's details on top of its body.
        /// A Shielder's shield: dimmer and more cracked as it wears (Phase 1-3); gone once it shatters (Phase 4).
        void DrawShielderShield(Enemy e, V2 pos, float r)
        {
            if (e.Phase >= Game.ShieldBroken)
                return;
            float from = e.Facing - 1.13f, span = 2.26f;
            Arc(pos, r + 7f, 4f, new Rgba(0.7f, 0.85f, 1f, 0.9f - 0.15f * e.Phase), 20, from, span);
            // Cracks: fixed for each Shielder (from its id), more of them at each step.
            for (int k = 0; k < e.Phase * 2; k++)
            {
                float u = 0.12f + 0.76f * (((e.Id * 37 + k * 61) % 97) / 96f), a = from + span * u;
                V2 p0 = pos + V2.FromAngle(a) * (r + 9.5f), p1 = pos + V2.FromAngle(a + (k % 2 == 0 ? 0.06f : -0.06f)) * (r + 7f), p2 = pos + V2.FromAngle(a + (k % 2 == 0 ? 0.02f : -0.02f)) * (r + 4.5f);
                Line(p0, p1, 1.4f, new Rgba(0.15f, 0.2f, 0.35f, 0.95f));
                Line(p1, p2, 1.4f, new Rgba(0.15f, 0.2f, 0.35f, 0.95f));
            }
        }

        void DrawEnemyDetails(Enemy e, V2 pos, float r, Rgba col, float t)
        {
            switch (e.Type)
            {
                case EnemyType.Worker: case EnemyType.Soldier: case EnemyType.CombShield: case EnemyType.HoneyLobber:
                case EnemyType.Stinger: case EnemyType.Needler: case EnemyType.Bumble: case EnemyType.Hornet:
                    DrawHiveDetails(e, pos, r, t);  // HiveLook.cs
                    break;
                case EnemyType.Duelist:
                case EnemyType.Decoy:
                    DrawDuelistBlade(e, pos, r, t);  // DuelistLook.cs
                    break;
                case EnemyType.Brute:
                    DrawBruteFace(e, pos, r, col);
                    break;
                case EnemyType.BoundWraith:
                case EnemyType.ScytheWraith:
                case EnemyType.Lamplighter:
                case EnemyType.Mourner:
                case EnemyType.Gravedigger:
                case EnemyType.Shade:
                    DrawCultDetails(e, pos, r, col, t);  // ReaperCultLook.cs
                    break;
                case EnemyType.RiotShield:
                    DrawRiotShield(e, pos, r, t);  // WardenLook.cs
                    break;
                case EnemyType.GasGrenadier:
                    DrawGrenadier(e, pos, r, t);  // WardenLook.cs
                    break;
                case EnemyType.TaserGuard:
                    DrawTaserGuardDetails(e, pos, r, t);  // TaserLook.cs
                    break;
                case EnemyType.SecurityGuard:
                    DrawSecurityPips(e, pos, r);  // the rounds left (SecurityLook.cs)
                    break;
                case EnemyType.HiveEgg:
                    DrawEggDetails(e, pos, r, t);  // QueenLook.cs
                    break;
                case EnemyType.DualReaper:
                    DrawDualDetails(e, pos, r, t);  // ReaperLook.cs
                    break;
                case EnemyType.ReaperPillar:
                    DrawPillarDetails(e, pos, r, t);  // ReaperLook.cs
                    break;
                case EnemyType.Shielder:
                    DrawShielderShield(e, pos, r);
                    break;
                case EnemyType.Mortar:
                    Line(pos, pos + V2.FromAngle(e.Facing) * (r + 8f), 6f, col);
                    break;
                case EnemyType.Morsel:
                    DrawMorsel(e, pos, r, t);  // DevourerLook.cs
                    break;
                case EnemyType.BallLightning:
                    DrawBallLightning(e, pos, r, t);  // HeraldLook.cs
                    break;
            }
        }

        /// The Brute: a heavy brow and fists toward its target.
        void DrawBruteFace(Enemy e, V2 pos, float r, Rgba col)
        {
            V2.Axes(e.Facing, out V2 f, out V2 side);
            Circle(pos + f * r * 0.95f + side * r * 0.6f, r * 0.34f, col.Mix(new Rgba(1f, 0.9f, 0.8f), 0.3f), 10);
            Circle(pos + f * r * 0.95f - side * r * 0.6f, r * 0.34f, col.Mix(new Rgba(1f, 0.9f, 0.8f), 0.3f), 10);
            Line(pos + f * r * 0.35f - side * r * 0.4f, pos + f * r * 0.35f + side * r * 0.4f, 3f, new Rgba(0.15f, 0.05f, 0.05f, 0.9f));
        }

        static readonly Rgba IceColor = new Rgba(0.55f, 0.85f, 1f);
        static readonly Rgba FireColor = new Rgba(1f, 0.42f, 0.1f);
        static readonly Rgba SlowColor = new Rgba(0.82f, 0.85f, 0.9f);  // Slowed: grey-white (Chilled is the ice blue)
        static readonly Rgba MarkColor = new Rgba(1f, 0.25f, 0.25f);
        static readonly Rgba ChargeColor = new Rgba(1f, 0.9f, 0.35f);  // Charged: electric yellow
        static readonly Rgba ShortColor = new Rgba(0.75f, 0.92f, 1f);  // wet and charged: shorting out, blue-white

        /// The status row's bolt: a filled zigzag (two slanted halves) with a white core line.
        void DrawBoltIcon(V2 c, float size, Rgba col)
        {
            V2 a = c + new V2(size * 0.35f, -size * 0.85f), b = c + new V2(-size * 0.3f, size * 0.1f), m = c + new V2(size * 0.3f, -size * 0.1f), d = c + new V2(-size * 0.35f, size * 0.85f);
            Line(a, b, 3f, col);
            Line(b, m, 3f, col);
            Line(m, d, 3f, col);
            Line(a, b, 1f, Rgba.White);
            Line(m, d, 1f, Rgba.White);
        }

        /// Charged (Charged.cs): small jagged arcs crawl over the body, jumping to new spots several times a second, and a
        /// faint yellow tint. Wet too, it's shorting out: more arcs, longer, blue-white, and a flicker on the body.
        Rgba DrawCharged(Enemy e, V2 pos, float r, Rgba col, float t)
        {
            bool shorting = e.Wet;
            var arc = shorting ? ShortColor : ChargeColor;
            int n = shorting ? 5 : 3;
            float hop = Mathf.Floor(t * 9f);  // the arcs jump about nine times a second
            for (int k = 0; k < n; k++)
            {
                float seed = hop * 1.7f + k * 3.1f + e.Id * 0.73f;
                float a0 = MathX.Fmod(Mathf.Sin(seed) * 43758.5f, MathX.Tau);
                float len = (shorting ? 1.2f : 0.8f) + 0.3f * Mathf.Sin(seed * 2.3f);
                V2 prev = pos + V2.FromAngle(a0) * r * 1.05f;
                for (int j = 1; j <= 3; j++)  // three jagged steps round the rim, kinking out and in
                {
                    float a = a0 + len * j / 3f;
                    float out_ = j % 2 == 1 ? 1.4f + 0.15f * Mathf.Sin(seed + j) : 1.05f;
                    V2 q = pos + V2.FromAngle(a) * r * out_;
                    Line(prev, q, 2.2f, arc.WithAlpha(0.35f));
                    Line(prev, q, 1.2f, Rgba.White.Mix(arc, 0.4f));
                    prev = q;
                }
            }
            float flick = shorting ? 0.2f + 0.15f * Mathf.Abs(Mathf.Sin(t * 31f + e.Id)) : 0.12f;
            return col.Mix(arc, flick);
        }
        static readonly Rgba BleedColor = new Rgba(0.8f, 0.05f, 0.12f);

        /// The Wolf Whistle's prey: three claw marks circling it, pointing in.
        void DrawPreyMark(V2 pos, float r, float t)
        {
            var c = new Rgba(0.85f, 0.85f, 0.95f);
            for (int k = 0; k < 3; k++)
            {
                V2.Axes(t * 1.5f + MathX.Tau * k / 3f, out V2 d, out V2 s);
                V2 at = pos + d * (r + 12f);
                for (int j = -1; j <= 1; j++)
                    Line(at + s * (j * 3f) + d * 4f, at + s * (j * 3f) - d * 3f, 1.6f, c.WithAlpha(0.85f));
            }
        }

        /// A row of small icons over an enemy, one per status: white snowflake in ice = frozen, blue snowflake = chilled (ice), grey-white chevrons =
        /// slowed (anything), blue drop over a wave = wet (Tsunami; its effect bar drains under it), flame = burning, blood drop = bleeding, green bubbles = poisoned, a green drop with a dart through it = Poison Dart's venom, yellow zigzag bolt = charged, cracked stone = brittle, small sun = dazzled, amber pause = suppressed (shoots slower), red crosshair = marked (takes extra damage).
        void DrawStatusIcons(Enemy e, V2 center, float t)
        {
            bool iced = e.Frozen && !LeapCaged(e);
            int n = (iced ? 1 : 0) + (e.Chilled ? 1 : 0) + (e.Slowed ? 1 : 0) + (e.Wet ? 1 : 0) + (e.Burning ? 1 : 0) + (e.Bleeding ? 1 : 0) + (e.Marked ? 1 : 0) + (e.Suppressed ? 1 : 0) + (e.Poisoned ? 1 : 0) + (e.Venomed ? 1 : 0) + (e.Charged ? 1 : 0) + (e.Brittle ? 1 : 0) + (e.Dazzled ? 1 : 0);
            if (n == 0)
                return;
            const float size = 8f, step = 21f;
            float x = center.X - (n - 1) * step / 2f;
            var bg = new Rgba(0f, 0f, 0f, 0.55f);
            if (iced)  // frozen: a white snowflake in a block of ice
            {
                V2 c = new V2(x, center.Y);
                Circle(c, size + 3f, bg, 12);
                Polygon(c, size + 1.5f, 6, MathX.Pi / 6f, IceColor.WithAlpha(0.85f));
                for (int k = 0; k < 3; k++)
                {
                    V2 d = V2.FromAngle(MathX.Pi / 2f + k * MathX.Pi / 3f) * (size * 0.8f);
                    Line(c - d, c + d, 1.8f, Rgba.White);
                }
                x += step;
            }
            if (e.Chilled)  // chilled (ice only, Chill.cs): a blue snowflake with tips (its stacks are the pips under it)
            {
                V2 c = new V2(x, center.Y);
                Circle(c, size + 3f, bg, 12);
                for (int k = 0; k < 3; k++)
                {
                    V2 d = V2.FromAngle(MathX.Pi / 2f + k * MathX.Pi / 3f) * size;
                    Line(c - d, c + d, 2f, IceColor);
                    for (int j = 0; j < 2; j++)  // a little fork at each tip
                    {
                        float sgn = j == 0 ? 1f : -1f;
                        V2 tip = c + d * sgn, back = d * (-sgn * 0.35f);
                        Line(tip, tip + back.Rotated(0.6f), 1.2f, IceColor);
                        Line(tip, tip + back.Rotated(-0.6f), 1.2f, IceColor);
                    }
                }
                Circle(c, 1.6f, Rgba.White, 6);
                x += step;
            }
            if (e.Slowed)  // slowed by anything: two grey-white downward chevrons
            {
                V2 c = new V2(x, center.Y);
                Circle(c, size + 3f, bg, 12);
                for (int k = 0; k < 2; k++)
                {
                    float y = c.Y - 3f + k * 4.5f;
                    Line(new V2(c.X - size * 0.8f, y - 2f), new V2(c.X, y + 2f), 2f, SlowColor);
                    Line(new V2(c.X, y + 2f), new V2(c.X + size * 0.8f, y - 2f), 2f, SlowColor);
                }
                x += step;
            }
            if (e.Wet)  // Tsunami's wet: a water drop over a rippling wave
            {
                V2 c = new V2(x, center.Y);
                Circle(c, size + 3f, bg, 12);
                var water = new Rgba(0.3f, 0.65f, 1f);  // EffectBar.cs's WetBar
                Circle(c + new V2(0f, -0.5f), size * 0.42f, water, 10);
                Polygon(c + new V2(0f, -3.5f), size * 0.42f, 3, -MathX.Pi / 2f, water);
                Circle(c + new V2(-1.2f, -0.5f), size * 0.13f, new Rgba(0.85f, 0.95f, 1f), 6);
                float ph = t * 5f + e.Id;
                V2 prev = default;
                for (int k = 0; k <= 8; k++)  // the wave under it, gently rolling
                {
                    float u = k / 8f;
                    V2 q = c + new V2((u - 0.5f) * size * 1.7f, size * 0.62f + 1.1f * Mathf.Sin(u * MathX.Pi * 2f + ph));
                    if (k > 0)
                        Line(prev, q, 1.6f, water);
                    prev = q;
                }
                x += step;
            }
            if (e.Burning)
            {
                V2 c = new V2(x, center.Y);
                Circle(c, size + 3f, bg, 12);
                float flick = 0.8f * Mathf.Sin(t * 16f + e.Id);
                Circle(c + new V2(0f, 1.5f), size * 0.6f, FireColor, 10);       // flame: round base...
                Polygon(c + new V2(0f, -2f + flick * 0.3f), size * 0.62f, 3, -MathX.Pi / 2f, FireColor);  // ...pointed top
                Circle(c + new V2(0f, 2f), size * 0.3f, new Rgba(1f, 0.9f, 0.4f), 8);
                x += step;
            }
            if (e.Bleeding)
            {
                V2 c = new V2(x, center.Y);
                Circle(c, size + 3f, bg, 12);
                Circle(c + new V2(0f, 2f), size * 0.55f, BleedColor, 10);  // a blood drop: round base...
                Polygon(c + new V2(0f, -2f), size * 0.55f, 3, -MathX.Pi / 2f, BleedColor);  // ...pointed top
                Circle(c + new V2(-1.5f, 2f), size * 0.15f, new Rgba(1f, 0.6f, 0.6f), 6);
                x += step;
            }
            if (e.Poisoned)  // Senbon Seekers' poison: green bubbles
            {
                V2 c = new V2(x, center.Y);
                Circle(c, size + 3f, bg, 12);
                var green = new Rgba(0.45f, 0.95f, 0.35f);
                Circle(c + new V2(-2.5f, 2f), 3f, green, 8);
                Circle(c + new V2(3f, -1f), 2.2f, green, 8);
                Circle(c + new V2(0f, -4.5f), 1.6f, green, 6);
                x += step;
            }
            if (e.Venomed)  // Poison Dart's venom (PoisonDartLook.cs)
            {
                V2 c = new V2(x, center.Y);
                Circle(c, size + 3f, bg, 12);
                DrawVenomIcon(c, size);
                x += step;
            }
            if (e.Charged)  // charged by lightning: a zigzag bolt
            {
                V2 c = new V2(x, center.Y);
                Circle(c, size + 3f, bg, 12);
                DrawBoltIcon(c, size, ChargeColor);
                x += step;
            }
            if (e.Brittle)  // cracked by earth: a split stone (ElementStatusLook.cs)
            {
                V2 c = new V2(x, center.Y);
                Circle(c, size + 3f, bg, 12);
                DrawBrittleIcon(c, size);
                x += step;
            }
            if (e.Dazzled)  // dazzled by light: a small sun (ElementStatusLook.cs)
            {
                V2 c = new V2(x, center.Y);
                Circle(c, size + 3f, bg, 12);
                DrawDazzleIcon(c, size);
                x += step;
            }
            if (e.Suppressed)  // the Riot Repeater's suppression: a pause sign, its shooting slowed
            {
                V2 c = new V2(x, center.Y);
                Circle(c, size + 3f, bg, 12);
                var amber = new Rgba(1f, 0.75f, 0.25f);
                Line(c + new V2(-2.5f, -size * 0.6f), c + new V2(-2.5f, size * 0.6f), 2.5f, amber);
                Line(c + new V2(2.5f, -size * 0.6f), c + new V2(2.5f, size * 0.6f), 2.5f, amber);
                x += step;
            }
            if (e.Marked)
            {
                V2 c = new V2(x, center.Y);
                Circle(c, size + 3f, bg, 12);
                Arc(c, size * 0.75f, 1.6f, MarkColor, 12);
                Line(c - new V2(size, 0f), c + new V2(size, 0f), 1.5f, MarkColor);
                Line(c - new V2(0f, size), c + new V2(0f, size), 1.5f, MarkColor);
            }
        }
    }
}
