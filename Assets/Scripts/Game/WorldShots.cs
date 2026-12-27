using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Arena
{
    /// Bullets and charges in the arena: the player weapons' shots (fireballs, boulders, Storm Hammers, small and
    /// Ninja shots, shot mods) and the in-world charge overlays (bow draw, hammer and boulder charge, revolver cylinder).
    public partial class ArenaApp
    {
        int fireballsFrame = -1;
        float fireballsSoft = 1f;

        /// 1 for a lone fireball, falling toward 0.25 as more fly at once (every +1 adds one), so their haze and trails don't
        /// pile into a white-out. The ball and its core stay solid. Counted once a frame.
        float FireballSoftness()
        {
            if (fireballsFrame != Time.frameCount)
            {
                fireballsFrame = Time.frameCount;
                int n = 0;
                foreach (var b in game.Bullets.Values)
                    if (b.Kind == Defs.FireballShot)
                        n++;
                fireballsSoft = Mathf.Clamp(1.6f / Mathf.Max(1, n), 0.25f, 1f);
            }
            return fireballsSoft;
        }

        /// The Golem Staff's boulder in flight: its shadow on the ground where it is, and the rock itself lifted
        /// above it along its arc (higher on longer throws), tumbling as it goes.
        void DrawBoulder(Bullet b, Rgba c, float t)
        {
            float flight = Mathf.Max(0.01f, b.Life0), k = 1f - MathX.Clamp01(b.Life / flight);
            float lift = Mathf.Sin(k * MathX.Pi) * (40f + 90f * (flight - 0.4f) / 0.3f);
            V2 at = b.Pos + new V2(0f, -lift);  // the arena's y points down the screen
            float r = b.Radius;
            Circle(b.Pos, r * (0.9f - 0.3f * lift / 130f), new Rgba(0f, 0f, 0f, 0.35f), 16);  // its shadow, smaller the higher it is
            PvShotUp(lift);  // (the 3D view: up its arc, Views/Models/ReliefShots.cs)
            float spin = t * 6f + b.Id;
            if (ShotFlies("EarthChip", b))  // (the 3D view: Views/Models/ShotModels.cs)
            {
                wpTint = c;
                ShotRolling("EarthChip", b, at, b.Vel.Angle, r / 1.25f, spin);
                return;
            }
            Polygon(at, r, 7, spin, c);
            Polygon(at, r * 0.72f, 7, spin + 0.3f, c.Mix(new Rgba(0.85f, 0.78f, 0.68f), 0.35f));
            V2 crack = V2.FromAngle(spin + 1f);
            Line(at - crack * r * 0.6f, at + crack * r * 0.2f, 1.5f, new Rgba(0.3f, 0.25f, 0.2f, 0.8f));
            Circle(at + V2.FromAngle(spin + 2.4f) * r * 0.35f, r * 0.18f, new Rgba(0.4f, 0.34f, 0.28f), 6);
        }

        /// The Storm Hammer: a war hammer tumbling end over end, its head crackling with sparks.
        void DrawStormHammer(Bullet b, Rgba c, float t)
        {
            DrawStormHammerThunder(b, c, t);  // StormHammerLook.cs
            return;
        }

        /// Small shots (enemies', arrows, sword waves...), drawn over everything else.
        void DrawSmallShot(Bullet b, float t)
        {
            if (PacSkin)
            {
                DrawPacDot(b, t);  // PacmanLook.cs
                return;
            }
            float keep = glAlpha;
            glAlpha = keep * TeammateShotAlpha(b);  // a teammate's shot, as faded in Settings > Gameplay
            DrawSmallShotLook(b, t);
            glAlpha = keep;
        }

        /// How opaque a shot is drawn: 1 for yours and the enemies', the Settings > Gameplay "Teammate shots" value for another player's.
        float TeammateShotAlpha(Bullet b) => mateShotAlpha < 1f && b.Owner != game.MyId && !Defs.IsEnemyShot(b.Kind) && game.Players.ContainsKey(b.Owner) ? mateShotAlpha : 1f;

        void DrawSmallShotLook(Bullet b, float t)
        {
            if (Game.IsFtWave(b.Kind))
            {
                DrawFtWave(b, t);  // a stream weapon's tap: a wave of fire, water or wind (FlameStreamLook.cs)
                return;
            }
            if (!Defs.IsEnemyShot(b.Kind))
                DrawShotMods(b, t);
            Rgba c = Defs.BulletColor(b.Kind);
            if (b.Kind == Defs.Caltrop)
            {
                DrawCaltrop(b, t);  // KatanaLook.cs
                return;
            }
            if (b.Kind == Defs.HoneyGlob)
            {
                DrawHoneyGlob(b);  // HoneybeeLook.cs
                return;
            }
            if (b.Kind == Defs.FoamGlob)
            {
                DrawFoamGlob(b);  // HazardFoamLook.cs
                return;
            }
            if (b.Kind == Defs.PaperCrane)
            {
                DrawCraneShot(b, t);  // HundredPaperCranesLook.cs
                return;
            }
            if (b.Kind == Defs.Senbon)
            {
                DrawSenbonShot(b, t);  // SenbonSeekersLook.cs
                return;
            }
            if (b.Kind == Defs.StoneSpear)
            {
                DrawStoneSpearShot(b, t);  // StonespearLook.cs
                return;
            }
            if (b.Kind == Defs.ParryNeedle)
            {
                DrawParryNeedle(b);  // ParryLook.cs
                return;
            }
            if (DrawWeaponShot(b, t))
                return;  // its weapon's new look (ShotLooks.cs)
            foreach (var look in KitLooks)  // a class's own shots (KitLook.Shot in ClassLooks.cs: the Ninja's, the Hemomancer's)
                if (look.Shot != null && look.Shot(this, b, c, t))
                    return;
            if (b.Kind == Defs.SteelShard)
            {
                DrawSteelShardShot(b);  // KnightDpsLook.cs
                return;
            }
            if (b.Kind == Defs.HammerShot)
            {
                DrawStormHammer(b, c, t);
                return;
            }
            if (b.Kind == Defs.TreantSeed)
            {
                DrawThornDart(b);  // SeedLook.cs
                return;
            }
            if (b.Kind == Defs.MedkitShot)
            {
                DrawMedkitShot(b, t);  // HealerKitLooks.cs
                return;
            }
            if (b.Kind == Defs.BoulderShot)
            {
                DrawBoulder(b, c, t);
                return;
            }
            if (Game.IsBallShot(b.Kind))
            {
                DrawBallShot(b, t);  // the Fireball, Waterball and Earthball (BallChargeLook.cs)
                return;
            }
            if (DrawCallingShot(b, t))
                return;  // a Soldier Calling weapon's shot (SoldierCallingsLook.cs)
            if (b.Kind == Defs.RocketShell)
            {
                DrawRocketShell(b, t);  // RocketDropLook.cs
                return;
            }
            if (b.Kind == Defs.TankShell)
            {
                DrawTankShell(b, t);  // LiteralTankLook.cs
                return;
            }
            if (b.Kind == Defs.RodentShot)
            {
                DrawRodentShot(b, t);  // RodentMinigunLook.cs
                return;
            }
            if (b.Kind == Defs.StunShot || b.Kind == Defs.StunBolt)  // the Stun Gun fires the Warden's own stun shots
            {
                DrawStunShot(b, t);  // WardenLook.cs
                return;
            }
            if (b.Kind == Defs.ThrownDagger)
            {
                DrawThrownDagger(b, t);  // CourtLook.cs
                return;
            }
            if (b.Kind == Defs.MagmaBolt)
            {
                DrawMagmaBolt(b, t);  // QuarryLook.cs
                return;
            }
            if (b.Kind == Defs.BottleShot)
            {
                if (ShotFlies("Bottle", b, ThrownFile))  // (the 3D view: Views/Models/ShotModels.cs)
                    ShotRolling("Bottle", b, b.Pos, b.Vel.Angle, 1f, t * 14f + b.Id, "BottleFlame", new Rgba(1f, 0.62f, 0.18f).Mix(Rgba.White, 0.25f + 0.25f * Mathf.Sin(t * 31f + b.Id)));
                else
                    DrawBottle(b.Pos, t * 14f + b.Id, 18f);  // WardenLook.cs: it tumbles as it flies
                return;
            }
            if (b.Kind == Defs.EmberSpark)
            {
                DrawEmberSpark(b, t);  // PenumbralLook.cs
                return;
            }
            if (b.Kind == Defs.TaserBolt)
            {
                DrawTaserBolt(b, t);  // TaserLook.cs
                return;
            }
            if (b.Kind == Defs.StingBolt)
            {
                DrawStingBolt(b, t);  // HiveLook.cs
                return;
            }
            if (b.Kind == Defs.TracerRound)
            {
                DrawTracerRound(b, t);  // SecurityLook.cs
                return;
            }
            if (b.Kind == Defs.HoneyShot)
            {
                DrawHoneyShot(b);  // QueenLook.cs
                return;
            }
            if (b.Kind == Defs.BileShot || b.Kind == Defs.ToothShot)
            {
                DrawDevourerShot(b, t);  // DevourerLook.cs
                return;
            }
            if (b.Kind == Defs.HollowShot)
            {
                DrawHollowShot(b);  // DuelistLook.cs
                return;
            }
            if (b.Kind == Defs.CrescentShot)
            {
                DrawCrescentShot(b, t);  // EclipseLook.cs
                return;
            }
            if (b.Kind == Defs.BallistaBolt)
            {
                DrawBallistaBolt(b);  // BallistaLook.cs
                return;
            }
            if (b.Kind == Defs.FocusArrow)
            {
                DrawFocusArrow(b, t);  // BowFocusLook.cs
                return;
            }
            if (b.Kind == Defs.ScatterArrow)
            {
                DrawScatterArrow(b);  // BowFocusLook.cs
                return;
            }
            if (b.Kind == Defs.ArrowShot || b.Kind == Defs.HorseArrow)  // a Mender's Bow arrow: wooden shaft, steel head, green fletching (a Trojan Horse's: gold, TrojanHorse.cs)
            {
                V2 dir = b.Vel.Normalized(), side = dir.Orthogonal();
                V2 tip = b.Pos + dir * 9f, neck = b.Pos + dir * 3f, tail = b.Pos - dir * 15f;
                if (Juicy)
                    DrawArrowStreak(b, dir, tail, c);                                     // a longer streak, by how hard it was drawn (GunBowLooks.cs)
                else
                    Line(tail - dir * 10f, tail, 2f, c.WithAlpha(0.25f));                // faint green streak behind
                if (ShotFlies("BowArrow", b))  // (the 3D view: Views/Models/ShotModels.cs)
                {
                    ShotPart("BowArrow", b, tip, dir.Angle, 1.5f);
                    return;
                }
                Line(tail, neck, 2f, new Rgba(0.78f, 0.6f, 0.38f));                      // shaft
                SetColor(new Rgba(0.9f, 0.95f, 1f));                                      // head
                Tri(tip, neck + side * 3.5f, neck - side * 3.5f);
                for (int k = 0; k < 2; k++)                                               // fletching
                {
                    V2 at = tail + dir * (2f + k * 3f);
                    Line(at, at - dir * 4f + side * 3.5f, 1.5f, c);
                    Line(at, at - dir * 4f - side * 3.5f, 1.5f, c);
                }
                return;
            }
            if (IsLightCrescent(b))  // a Lightbringer's Dawn or Mercy crescent (LightbringerFxLook.cs; in the glow pass when Visual effects are on)
            {
                if (!Juicy)
                    DrawSunriseCrescent(b);
                return;
            }
            if (b.Kind == Defs.KnightWave)  // a crescent of steel (or light) flying edge-first
            {
                float a = b.Vel.Angle;
                Player bo;
                if (fxOn && game.Players.TryGetValue(b.Owner, out bo) && bo.Weapon != null && bo.Weapon.Id == WeaponId.Greatsword)
                {
                    // Moonlit Crescent's sword beam: a trail of fading crescents behind a bright one.
                    V2 bd = V2.FromAngle(a);
                    var moon = new Rgba(0.78f, 0.88f, 1f);
                    for (int k = 9; k >= 1; k--)
                        Arc(b.Pos - bd * (8f + 12f * k), b.Radius + 6f, 3f * (1f - k / 12f), moon.WithAlpha((1f - k / 10f) * 0.5f), 12, a - 0.95f, 1.9f);
                    GlowDisc(b.Pos, 30f, moon, 0.3f);
                    Arc(b.Pos - bd * 8f, b.Radius + 6f, 7f, moon.WithAlpha(0.8f), 12, a - 0.95f, 1.9f);
                    Arc(b.Pos - bd * 8f, b.Radius + 6f, 2.4f, Rgba.White, 12, a - 0.95f, 1.9f);
                    return;
                }
                Arc(b.Pos - V2.FromAngle(a) * 8f, b.Radius + 6f, 5f, c.WithAlpha(0.45f), 12, a - 0.9f, 1.8f);
                Arc(b.Pos - V2.FromAngle(a) * 8f, b.Radius + 6f, 2f, Rgba.White.WithAlpha(0.95f), 12, a - 0.8f, 1.6f);
                return;
            }
            if (b.Kind == Defs.PierceShot)  // a boss's unblockable shot: a barbed red spear (RedShotLook.cs)
            {
                DrawRedShot(b);
                return;
            }
            if (b.FromBoss)  // other boss shots: violet glow, spinning spikes, dark core (they wear blockers down)
            {
                Circle(b.Pos, b.Radius + 5f, BossShotGlow.WithAlpha(0.3f), 12);
                Polygon(b.Pos, b.Radius + 4f, 4, t * 5f + b.Id, BossShotGlow);
                Circle(b.Pos, b.Radius, c, 12);
                Circle(b.Pos, b.Radius * 0.5f, new Rgba(0.08f, 0f, 0.12f, 1f), 8);
                return;
            }
            if (b.Look != ShotLook.Round && b.Owner == 0)
            {
                DrawShapedShot(b, c);  // an aimed dart or a curving crescent (VarietyLook.cs)
                return;
            }
            if (b.Kind == Defs.MineShot)  // mortar bomb: pulses faster as it's about to burst
                Arc(b.Pos, b.Radius + 5f + 3f * Mathf.Sin(t * (10f + 20f * (1.3f - b.Life))), 2f, c.WithAlpha(0.8f), 16);
            Circle(b.Pos, b.Radius + 2.5f, c.WithAlpha(0.3f), 12);
            Circle(b.Pos, b.Radius, c, 12);
            Circle(b.Pos, b.Radius * 0.45f, new Rgba(1f, 1f, 1f, 0.9f), 8);
        }

        /// The Ninja's thrown things: spinning stars, needles, knives, paper charms (OfudaLook.cs) and gusts of wind.
        /// The Ninja's shots (KitLook.Shot): false for any other kind.
        bool DrawNinjaShot(Bullet b, Rgba c, float t)
        {
            if (b.Kind == Defs.GreatStar)
            {
                DrawGreatStarShot(b, t);  // the Shuriken's Great Star (GreatStarLook.cs)
                return true;
            }
            if (b.Kind == Defs.DragonFang)
            {
                DrawDragonFangShot(b, t);  // the Dragon Fang Kunai and its fire dragon (DragonFangLook.cs)
                return true;
            }
            if (b.Kind == Defs.OfudaShot || b.Kind == Defs.BlastOfudaShot)
            {
                DrawOfudaShot(b, t);  // the Ofuda's charms (OfudaLook.cs)
                return true;
            }
            if (b.Kind == Defs.NeedleShot || b.Kind == Defs.BloodNeedle)
            {
                DrawAcuNeedleShot(b);  // the Acupuncture Needles (AcupunctureLook.cs)
                return true;
            }
            if (b.Kind < Defs.StarShot || b.Kind > Defs.FumaStar)
                return false;
            V2 dir = b.Vel.IsZero ? new V2(1f, 0f) : b.Vel.Normalized(), side = dir.Orthogonal();
            switch (b.Kind)
            {
                case Defs.StarShot:
                    if (Juicy)  // motion-blur arcs as it spins (ShotLooks.cs)
                        for (int k = 0; k < 4; k++)
                        {
                            float a = t * 20f + b.Id + k * MathX.Tau / 4f;
                            Arc(b.Pos, b.Radius + 2f, 3.5f, c.WithAlpha(0.22f), 6, a - 0.9f, 0.9f);
                        }
                    if (ShotFlies("Shuriken", b))  // (the 3D view: Views/Models/ShotModels.cs)
                        ShotPart("Shuriken", b, b.Pos, 0f, (b.Radius + 3f) / 10f, t * 20f + b.Id);
                    else
                        DrawStar(b.Pos, b.Radius + 2f, t * 20f + b.Id, c);
                    break;
                case Defs.FumaStar:  // the hooked four-bladed star with its trail (FumaLook.cs)
                    DrawFumaShot(b, t);
                    break;
                case Defs.KunaiShot:
                    if (ShotFlies("Kunai", b))
                    {
                        ShotPart("Kunai", b, b.Pos - dir * 3f, dir.Angle, 0.7f);
                        break;
                    }
                    Line(b.Pos - dir * 8f, b.Pos, 2f, NinjaCloth.Mix(c, 0.4f));
                    SetColor(c);
                    Tri(b.Pos + dir * 7f, b.Pos + side * 3f, b.Pos - side * 3f);
                    break;
                default:  // GustShot: soft puffs of air
                    if (b.AngVel == Game.SgShotSpin)
                    {
                        DrawGaleShot(b, t);  // a shot the Spirit Gale turned (NinjaEngineerAltsLook.cs)
                        break;
                    }
                    GustCrescents(b, c);
                    break;
            }
            return true;
        }

        /// Weapon mods show on the shots themselves: a trail for homing, embers for fire,
        /// frost rings, sparks for shock and a hot rim for explosive rounds.
        void DrawShotMods(Bullet b, float t)
        {
            Player p;
            if (b.Owner == 0 || b.Kind == Defs.GrenadeShot || b.Kind == Defs.SwarmShot || !game.Players.TryGetValue(b.Owner, out p))
                return;
            var s = p.Stats;
            V2 back = b.Vel.Normalized();
            if (b.Homing > 0f)
                Line(b.Pos - back * (b.Radius * 4f), b.Pos, b.Radius * 0.9f, Defs.BulletColor(b.Kind).WithAlpha(0.3f));
            if (s.BurnFrac > 0f)
                Circle(b.Pos - back * (b.Radius * 1.8f) + V2.FromAngle(t * 20f + b.Id) * 1.5f, b.Radius * 0.7f, new Rgba(1f, 0.45f, 0.1f, 0.7f), 8);
            if (s.CryoSlow > 0f)
                Arc(b.Pos, b.Radius + 3f, 1.5f, new Rgba(0.65f, 0.92f, 1f, 0.8f), 10);
            if (s.ShockChance > 0f && MathX.Fmod(t * 7f + b.Id * 0.37f, 1f) < 0.5f)
            {
                V2 side = back.Orthogonal();
                Line(b.Pos + side * (b.Radius + 2f), b.Pos + side * (b.Radius + 6f) - back * 3f, 1.5f, new Rgba(0.75f, 0.85f, 1f, 0.9f));
                Line(b.Pos - side * (b.Radius + 2f), b.Pos - side * (b.Radius + 6f) + back * 3f, 1.5f, new Rgba(0.75f, 0.85f, 1f, 0.9f));
            }
            if (s.ExplosiveRadius > 0f)
                Arc(b.Pos, b.Radius + 1.5f, 1.5f, new Rgba(1f, 0.3f, 0.15f, 0.9f), 10);
        }

        static readonly Rgba BossShotGlow = new Rgba(0.85f, 0.3f, 1f);

        /// The aim line: a soft glow from your gun along your aim in your role's color, out to your weapon's
        /// range (Game.WeaponRange) with a small cap there, fading with distance, motes drifting outward.
        /// Mender's Bow: a ring that fills as you draw (gold at full draw, pulsing while a release would be a
        /// Focus shot); your own aim line and Focus meter are BowFocusLook.cs.
        void DrawBowDraw(Player p, bool mine, float t)
        {
            float c = game.BowCharge(p, p.DrawT);
            bool full = c >= 1f, perfect = mine && game.BowInZone(p, p.DrawT);
            float r = p.Def.BodyR + 11f;
            var role = p.Def.Color;
            var gold = Rgba.Gold;
            PvFloor();
            IndRing(p.Disp, r, 2.5f, new Rgba(1f, 1f, 1f, 0.12f), perfect ? 4f : 2.5f, (full ? gold : role).WithAlpha(perfect ? 0.75f + 0.25f * Mathf.Sin(t * 30f) : 0.85f), Mathf.Max(0.02f, c), 32);
            DrawBowFullPop(p);  // a gold ring as the draw reaches full (GunBowLooks.cs)
            // Your own aim line, and the Focus meter it becomes at full draw: BowFocusLook.cs DrawBowFocusUi.
        }

        /// A gust of air: three crescents one behind the other, each thinner and fainter, so a fan of gusts joins into one wave.
        void GustCrescents(Bullet b, Rgba c)
        {
            const int N = 12;
            float ang = b.Vel.Angle;
            V2 dir = V2.FromAngle(ang);
            var air = c.Mix(Rgba.White, 0.35f);
            for (int k = 0; k < 3; k++)
            {
                float r = b.Radius * (2.4f - 0.4f * k), half = 0.95f - 0.12f * k, wide = 7f - 2f * k, alpha = 0.85f - 0.27f * k;
                V2 at = b.Pos - dir * (b.Radius * (1.1f + 0.75f * k)), d0 = V2.Zero;
                float w0 = 0f;
                Rgba c0 = air, clear = air.WithAlpha(0f);
                for (int i = 0; i <= N; i++)
                {
                    float u = 2f * i / N - 1f, full = 1f - u * u, w1 = wide * full + 0.3f;  // fat in the middle, nothing at the horns
                    V2 d1 = V2.FromAngle(ang + half * u);
                    var c1 = air.WithAlpha(alpha * full);
                    if (i > 0)
                    {
                        VTri(at + d0 * (r - w0), clear, at + d0 * r, c0, at + d1 * r, c1);
                        VTri(at + d0 * (r - w0), clear, at + d1 * r, c1, at + d1 * (r - w1), clear);
                    }
                    d0 = d1; w0 = w1; c0 = c1;
                }
            }
        }

        /// The Warhammer's charge: a ring filling round you (gold when full) and, in front, the circle it will slam: always the
        /// same size, a faint outline with a glowing ring growing inside it as the charge builds.
        void DrawHammerCharge(Player p, bool mine, float t)
        {
            float c = game.BowCharge(p, p.DrawT);
            bool full = c >= 1f;
            DrawHammerRaised(p, c);  // raised over the shoulder, with Visual effects on (MeleeLooks.cs)
            var gold = Rgba.Gold;
            PvFloor();
            float r = p.Def.BodyR + 11f + (Ef3D && fxOn && c > 0.2f ? Mathf.Sin(t * 70f) * 0.8f * c : 0f);
            if (Ef3D)
                IndRing(p.Disp, r, 2.5f, new Rgba(1f, 1f, 1f, 0.12f), full ? 4f : 2.5f, (full ? gold : p.Def.Color).WithAlpha(full ? 0.75f + 0.25f * Mathf.Sin(t * 20f) : 0.85f), Mathf.Max(0.02f, c), 32);
            else
            {
                Arc(p.Disp, r, 2.5f, new Rgba(1f, 1f, 1f, 0.12f), 32);
                Arc(p.Disp, r + (fxOn && c > 0.2f ? Mathf.Sin(t * 70f) * 1.2f * c : 0f), full ? 4f : 2.5f, (full ? gold : p.Def.Color).WithAlpha(full ? 0.75f + 0.25f * Mathf.Sin(t * 20f) : 0.85f), 32, -MathX.Pi / 2f, MathX.Tau * Mathf.Max(0.02f, c));  // (Quake: the ring trembles as it fills)
            }
            // Where the slam will land: always the same circle. A faint outline marks the area; the charge grows an
            // inner ring from a small core out to the outline, gold and pulsing when it's full.
            V2 at = p.Disp + V2.FromAngle(p.Aim) * Game.HammerCentre(Game.MeleeReach(p, p.Weapon.Reach));
            float R = Game.HammerR(p);  // (Quake Hammer widens it)
            float a = mine ? 1f : 0.6f;
            Circle(at, R, new Rgba(0.9f, 0.85f, 0.75f, 0.05f * a), 40);
            Arc(at, R, 2f, new Rgba(0.9f, 0.85f, 0.75f, 0.3f * a), 48);
            float inner = Mathf.Lerp(8f, R, c);
            var fill = full ? gold : new Rgba(1f, 0.7f, 0.4f);
            // A glow at its rim with the middle left clear, so the enemies you're aiming at show through, and four ticks that lengthen.
            Circle(at, inner, fill.WithAlpha(0.05f * a), 40);
            BfBand(at, inner * 0.72f, inner, fill.WithAlpha(0f), fill.WithAlpha((0.16f + 0.16f * c) * a), 40);
            for (int k = 0; k < 4; k++)
            {
                V2 d = V2.FromAngle(p.Aim + MathX.Pi / 4f + k * MathX.Pi / 2f);
                Line(at + d * (inner - 4f), at + d * (inner - 4f - 10f * c), 2.5f, fill.WithAlpha(0.8f * a));
                if (c > 0.05f)
                    EfSlab(at + d * (inner - 4f), at + d * (inner - 4f - 10f * c), 3f, 0f, 3f + 6f * c, fill.WithAlpha(0.8f * a), fill.Mix(Rgba.White, 0.5f).WithAlpha(a));  // (the 3D view: four wedges)
            }
            Arc(at, inner, full ? 4f : 2.5f, fill.WithAlpha((full ? 0.75f + 0.25f * Mathf.Sin(t * 20f) : 0.55f + 0.3f * c) * a), 40);
            IndWall(at, R, 7f, new Rgba(0.9f, 0.85f, 0.75f, 0.3f * a));  // (and the edges standing: Views/Models/Indicators.cs)
            IndWall(at, inner, full ? 17f : 8f + 7f * c, fill.WithAlpha((full ? 0.65f + 0.2f * Mathf.Sin(t * 20f) : 0.4f + 0.25f * c) * a));
            if (fxOn && c > 0f)  // Quake: dust is pulled in toward the circle as the charge builds
                for (int i = 0; i < 14; i++)
                {
                    float ph = Mathf.Repeat(t * 0.9f + i * 0.137f, 1f), an = i * 2.399f;
                    float rr = R * (1.9f - 1.5f * ph);
                    Circle(at + new V2(Mathf.Cos(an) * rr, Mathf.Sin(an) * rr * 0.9f), 2f + 2f * (1f - ph), new Rgba(0.69f, 0.64f, 0.57f, (1f - ph) * 0.5f * Mathf.Clamp01(c * 2f) * a), 8);
                }
        }

        /// The Golem Staff's charge: a ring filling round you (gold when full) and, for your own, where the boulder
        /// will land and how much it will crush, with a dotted arc out to it.
        void DrawBoulderCharge(Player p, bool mine, float t)
        {
            float c = game.BowCharge(p, p.DrawT);
            bool full = c >= 1f;
            var gold = Rgba.Gold;
            var stone = new Rgba(0.85f, 0.78f, 0.65f);
            float r = p.Def.BodyR + 11f;
            PvFloor();
            IndRing(p.Disp, r, 2.5f, new Rgba(1f, 1f, 1f, 0.12f), full ? 4f : 2.5f, (full ? gold : stone).WithAlpha(full ? 0.75f + 0.25f * Mathf.Sin(t * 20f) : 0.85f), Mathf.Max(0.02f, c), 32);
            if (!mine)
                return;
            V2 land = p.Disp + V2.FromAngle(p.Aim) * (Game.BoulderDistance(c) * p.Stats.ShotSpeedMult);
            float splash = Game.BoulderSplash * Game.AreaMult(p);
            var col = (full ? gold : stone);
            IndLob(p.Disp, 0f, land, 40f + 90f * c, 12, 1.8f, 3.2f, col.WithAlpha(0.85f), MathX.Fmod(t * 1.5f, 1f) - 0.5f);  // (the 3D view: up the boulder's own arc, DrawBoulder)
            for (int k = 1; k < 10 && !Ef3D; k++)  // the throw's arc, as dots
            {
                float f = k / 10f;
                V2 dot = V2.Lerp(p.Disp, land, f) + new V2(0f, -Mathf.Sin(f * MathX.Pi) * 30f);
                Circle(dot, 2f, col.WithAlpha(0.5f), 6);
            }
            Circle(land, splash, col.WithAlpha(0.06f + 0.08f * c), 32);
            Arc(land, splash, 2f, col.WithAlpha(0.45f + 0.35f * c), 40);
            IndWall(land, splash, 9f + 6f * c, col.WithAlpha(0.35f + 0.25f * c));
        }

        static readonly Rgba RevGold = new Rgba(1f, 0.8f, 0.3f), RevFanCol = new Rgba(1f, 0.6f, 0.24f);

        /// Revolver, under you: the hammer as one pip (gold when cocked: the next click fires; an arc filling while it's pulled
        /// back; dim when the next click cocks), the Pistol Whip as a diamond to its left (lit when ready, a filling arc while it
        /// cools down), Fan the Hammer's chambers in an arc below while you hold Fire (lit one by one as rounds load), and a
        /// ring filling while the fan reloads.
        void DrawRevolverPips(Player p, float t)
        {
            float r = p.Def.BodyR + 13f;
            V2 at = p.Disp + new V2(0f, r);
            if (p.RevCockT > 0f)
            {
                float f = 1f - MathX.Clamp01(p.RevCockT / Mathf.Max(0.01f, game.RevCockTime(p)));
                if (Ef3D)
                    IndGem(at, 3.6f * (0.4f + 0.6f * f), RevGold.WithAlpha(0.35f + 0.6f * f));
                else
                {
                    Arc(at, 4.5f, 1.6f, new Rgba(1f, 1f, 1f, 0.15f), 16);
                    Arc(at, 4.5f, 1.6f, RevGold.WithAlpha(0.9f), 16, -MathX.Pi / 2f, MathX.Tau * f);
                }
            }
            else if (Ef3D)
                IndGem(at, p.RevCocked ? 4f : 3f, p.RevCocked ? RevGold.WithAlpha(0.95f) : new Rgba(0.85f, 0.95f, 1f, 0.25f));
            else
                Circle(at, p.RevCocked ? 3.4f : 2.6f, p.RevCocked ? RevGold.WithAlpha(0.95f) : new Rgba(0.85f, 0.95f, 1f, 0.25f), 10);
            V2 whip = at + new V2(-11f, 0f);
            if (p.RevWhipCd > 0f)
            {
                float f = 1f - MathX.Clamp01(p.RevWhipCd / Game.WhipCd);
                IndGem(whip, 3.2f, Game.WhipColor.WithAlpha(0.15f));
                IndRing(whip, 5.5f, 1.4f, default(Rgba), 1.4f, Game.WhipColor.WithAlpha(0.75f), f, 16);
            }
            else
                IndGem(whip, 4f, Game.WhipColor.WithAlpha(0.9f));
            if (p.RevStep == Game.RevCharge)
            {
                int n = game.FanRoundsOf(p);
                float rr = r + 10f, spread = 9f / rr * (n - 1);
                for (int i = 0; i < n; i++)
                {
                    float a = MathX.Pi / 2f + spread / 2f - spread * i / Mathf.Max(1, n - 1);
                    V2 c = p.Disp + V2.FromAngle(a) * rr;
                    bool loaded = i < p.RevCharge, newest = i == p.RevCharge - 1;
                    if (IndRound(c, RevFanCol, loaded, newest ? 1.2f : 1f))
                        continue;  // (the 3D view: cartridges stood on end)
                    if (loaded)
                    {
                        if (newest)
                            Circle(c, 4.6f, RevFanCol.WithAlpha(0.25f), 12);
                        Circle(c, 2.9f, RevFanCol.WithAlpha(0.95f), 10);
                    }
                    else
                        Arc(c, 2.6f, 1f, new Rgba(1f, 1f, 1f, 0.3f), 10);
                }
            }
            if (p.RevFanReload > 0f)
            {
                float f = 1f - MathX.Clamp01(p.RevFanReload / Game.RevFanReload);
                IndRing(p.Disp, r, 2f, new Rgba(1f, 1f, 1f, 0.12f), 2f, RevFanCol.WithAlpha(0.7f), f, 32);
            }
        }
    }
}
