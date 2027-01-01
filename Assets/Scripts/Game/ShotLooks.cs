using UnityEngine;

namespace Arena
{
    /// New looks for player weapons' shots (Docs/Mockups/projectiles.html), with Visual effects on (Juice.cs); off, every
    /// shot draws as before. Drawing only: the shots fly, hit and hurt exactly as they did.
    ///   Twin Rifle, Burst SMG   tracers: a bright head and a long thin streak
    ///   Railgun                 a heavy slug pushing rings of air ahead of it
    ///   Revolver                a brass magnum round with twin rifling trails (RevolverRoundLook.cs)
    ///   Scattergun              flechettes: hair-thin needles
    ///   Ice Shards (was Arcane Missiles)   faceted ice kites with a trail of glints (EmitFromShot)
    ///   lightning               flickering, re-forking bolts with a white-hot core (DrawJuicyBolt)
    ///   Shuriken                motion-blur arcs while it spins
    ///   Needle Swarm (Alt)      the swarm's needle with a fading red streak (NeedleSwarmLook.cs)
    ///   Fireball, boulder, Needle Swarm   embers and smoke, dust, drips (EmitFromShot)
    /// Each one's glow in the glow pass is the mockup's too (ShotGlow): small for flechettes, at the exhaust for missiles,
    /// none for the boulder and blood.
    public partial class ArenaApp
    {
        /// The weapon that fired a player's shot, if the shot is that weapon's own (not a turret's, an ability's...).
        WeaponId? ShotWeapon(Bullet b) => ShotWeapon(b.Kind, b.Owner);

        WeaponId? ShotWeapon(byte kind, int owner)
        {
            Player p;
            if (owner <= 0 || !game.Players.TryGetValue(owner, out p))
                return null;
            var w = p.Weapon.Id;
            switch (kind)
            {
                case Defs.DpsShot: return w == WeaponId.TwinRifleAuto ? WeaponId.TwinRifle : w == WeaponId.TwinRifle || w == WeaponId.TwinPistols || w == WeaponId.DoubleBarrel ? w : (WeaponId?)null;  // (the Twin Rifle Auto's rounds look like the Twin Rifle's)
                case Defs.RailShot: return w == WeaponId.Railgun ? w : (WeaponId?)null;
                case Defs.HealerShot: return w == WeaponId.Revolver || w == WeaponId.BurstSmg ? w : (WeaponId?)null;
                case Defs.TankShot: return w == WeaponId.Scattergun ? w : (WeaponId?)null;
                case Defs.RubberBall: case Defs.Beanbag: return WeaponId.RiotRepeater;  // (whatever its owner holds by now)
                case Defs.SkipShell: return WeaponId.FlakCannon;
                case Defs.GrenadeShot: return w == WeaponId.GrenadeLauncher ? w : (WeaponId?)null;
                case Defs.ArcaneShot: return w == WeaponId.IceShards || w == WeaponId.Nunchaku ? w : (WeaponId?)null;
                case Defs.BloodShot: return w == WeaponId.NeedleSwarm ? w : (WeaponId?)null;
                case Defs.BoulderShot: return w == WeaponId.GolemStaff ? w : (WeaponId?)null;
                case Defs.FireflyShot: return w == WeaponId.SpriteStaff ? w : (WeaponId?)null;
            }
            return null;
        }

        /// Ice Shards (WeaponId.IceShards, Docs/Mockups/ice-shards.html look A): frost blue, with a pale and a deep half.
        /// Defs.BulletColor(ArcaneShot) stays violet for the other arcane shots (Aeroaegis reflections and rings).
        static readonly Rgba IceCol = new Rgba(0.56f, 0.89f, 1f), IceLight = new Rgba(0.94f, 0.99f, 1f), IceDark = new Rgba(0.29f, 0.64f, 0.88f);

        /// A shot's colour: Ice Shards' frost blue, the wind of one the Nunchaku sent back, or the kind's own.
        Rgba ShotColor(byte kind, int owner)
        {
            var w = kind == Defs.ArcaneShot ? ShotWeapon(kind, owner) : null;
            return w == WeaponId.IceShards ? IceCol : w == WeaponId.Nunchaku ? Game.NunWind : Defs.BulletColor(kind);
        }

        /// One ice shard (a kite: pale half, deep half) pointing along `dir`, `len` long and `wid` across.
        void IceShard(V2 at, V2 dir, float len, float wid, float alpha)
        {
            V2 side = dir.Orthogonal();
            SetColor(IceLight.WithAlpha(alpha));
            Tri(at + dir * len, at + side * wid, at - dir * (len * 0.45f));
            SetColor(IceDark.WithAlpha(alpha));
            Tri(at + dir * len, at - side * wid, at - dir * (len * 0.45f));
        }

        /// The mockup's taper(): a trail as long as the shot's last `frames` frames (never longer than it has flown), from
        /// `width` at the shot to 0.6 px and from `alpha` to nothing, colour per vertex so it's smooth.
        void TaperTrail(Bullet b, int frames, float width, Rgba c, float alpha)
        {
            float speed = b.Vel.Length, flown = Mathf.Max(0f, (b.Life0 - b.Life) * speed);
            float len = Mathf.Min(speed / 60f * frames, flown);
            if (len <= 1f)
                return;
            V2 dir = b.Vel.Normalized(), side = dir.Orthogonal(), tail = b.Pos - dir * len;
            Rgba head = c.WithAlpha(alpha), clear = c.WithAlpha(0f);
            VTri(b.Pos + side * (width / 2f), head, tail + side * 0.3f, clear, tail - side * 0.3f, clear);
            VTri(b.Pos + side * (width / 2f), head, tail - side * 0.3f, clear, b.Pos - side * (width / 2f), head);
        }

        /// The glow pass's glow for a shot: the tracers' is the mockup's (14 px at 0.8), the rest the usual soft glow.
        void ShotGlow(Bullet b)
        {
            if (Game.IsBallShot(b.Kind))
            {
                BallGlow(b);  // sized by its charge (BallChargeLook.cs)
                return;
            }
            if (b.Kind == Defs.RepulsedShot)
                return;  // it carries its own glow (BulwarkBarrierLook.cs)
            if (b.Kind == Defs.Caltrop)
                return;  // a caltrop has no glow (KatanaLook.cs)
            if (SrDraws(b.Kind))
                return;  // the Shuriken's stars shine by themselves (StarMoves.cs)
            if (b.Kind == Defs.RodentShot || b.Kind == Defs.Senbon || b.Kind == Defs.PaperCrane)
                return;  // a rodent is fur, not light (RodentMinigunLook.cs); a senbon carries its own glint (SenbonSeekersLook.cs)
            if (Game.IsFtWave(b.Kind))
                return;  // a stream weapon's wave carries its own light (FlameStreamLook.cs)
            if (b.Kind == Defs.ParryNeedle)
            {
                GlowDisc(b.Pos, 16f, Rgba.White, 0.5f);  // the parried needle (ParryLook.cs)
                return;
            }
            if (b.Kind == Defs.ClotShot)
            {
                GlowDisc(b.Pos + new V2(0f, -ClotLift(b)), 34f, Defs.BulletColor(b.Kind), 0.3f);  // up on its arc with it (GoreMortarLook.cs)
                return;
            }
            if (b.Kind == Defs.PierceShot)
            {
                for (int k = 0; k < 6; k++)  // a ring of glow round the rim, so the black heart shows (RedShotLook.cs)
                    GlowDisc(b.Pos + V2.FromAngle(MathX.Tau * k / 6f) * (b.Radius * 1.5f), b.Radius * 1.6f, new Rgba(1f, 0.1f, 0.05f), 0.22f);
                return;
            }
            if (b.Kind == Defs.BloodShot || b.Kind == Defs.LeechShot || b.Kind == Defs.TransfuseShot || b.Kind == Defs.SanguineShot)
            {
                GlowDisc(b.Pos, 22f, BloodRim(b.Owner), 0.45f);  // the owner's colour, not enemy red (HemomancerLook.cs)
                return;
            }
            var w = ShotWeapon(b);
            var c = Defs.BulletColor(b.Kind);
            switch (w)
            {
                case WeaponId.TwinRifle:
                case WeaponId.BurstSmg:
                    GlowDisc(b.Pos, 14f, c, 0.8f);  // the mockup's tracer
                    return;
                case WeaponId.GrenadeLauncher:
                {
                    float gz;
                    int gph;
                    V2 at = GlNadeAt(b, out gz, out gph);
                    if (Pv3D)
                    {
                        PvStandSprite(at, 0f, gz + 3f + GlNadeUp(b));
                        gz = 0f;
                    }
                    GlowDisc(at + new V2(0f, -gz), 12f, new Rgba(1f, 0.6f, 0.3f), 0.35f);  // a faint warm glow up on its arc
                    if (Pv3D)
                        PvFloor();
                    return;
                }
                case WeaponId.Revolver:
                    RevolverRoundGlow(b);  // RevolverRoundLook.cs
                    return;
                case WeaponId.DoubleBarrel:
                    GlowDisc(b.Pos, 9f, c, 0.55f * DbPelletFade(b));  // (dims as the pellet's damage falls off)
                    return;
                case WeaponId.TwinPistols:
                    if (!Ef3D)  // (3D: PmRound, PistolMoves.cs)
                        GlowDisc(b.Pos, 11f, TpGold, 0.6f);  // (TwinPistolsLook.cs)
                    return;
                case WeaponId.Scattergun:
                    GlowDisc(b.Pos, 7f, c, 0.6f);  // flechettes: a pin of light each, not a blob
                    return;
                case WeaponId.FlakCannon:
                {
                    if (Ef3D)
                        return;  // (FkShell, FlakMoves.cs)
                    float sc = 1f + FlakLift(b) / 70f;  // the shell's glow rides up the arc with it (TankGunLooks.cs)
                    GlowDisc(b.Pos + new V2(0f, -FlakLift(b)), Mathf.Max(14f, b.Radius * 4.5f) * sc, c, 0.5f);
                    return;
                }
                case WeaponId.IceShards:
                    GlowDisc(b.Pos, 16f, IceCol, 0.7f);  // a cold glow round the shard
                    return;
                case WeaponId.GolemStaff:
                    return;  // a rock doesn't glow (as in the mockup)
                case WeaponId.NeedleSwarm:
                    GlowDisc(b.Pos, 9f, new Rgba(0.59f, 0.04f, 0.11f), 0.3f);  // the swarm's needles' faint red glow
                    return;
            }
            GlowDisc(b.Pos, Mathf.Max(14f, b.Radius * 4.5f), Defs.BulletColor(b.Kind), (b.Owner != 0 ? 0.47f : foeQuiet ? 0.5f * FoeQuietGlow : 0.5f) * ShotGlowShare(b));  // (a crowd of them shares its glow: GlowBudget.cs)
        }

        /// DrawBigShot / DrawSmallShot: draws the shot its new way and says so (false: draw it as before).
        bool DrawWeaponShot(Bullet b, float t)
        {
            if (!Juicy)
                return false;
            var w = ShotWeapon(b);
            if (w == null)
                return false;
            var c = Defs.BulletColor(b.Kind);
            V2 dir = b.Vel.IsZero ? new V2(1f, 0f) : b.Vel.Normalized(), side = dir.Orthogonal();
            float r = b.Radius;
            switch (w.Value)
            {
                case WeaponId.TwinRifle:
                case WeaponId.BurstSmg:
                {
                    // The mockup's tracer: a streak as long as its last 10 frames (never longer than it has flown),
                    // tapering from 3 px to 0.6 and fading from 0.8 to nothing, colour per vertex so it's smooth; a white
                    // head; its glow (TracerGlow) is drawn in the glow pass.
                    TaperTrail(b, 10, 3f, c, 0.8f);
                    Circle(b.Pos, 3f, Rgba.White, 10);
                    return true;
                }
                case WeaponId.TwinPistols:
                    if (!Ef3D)  // (3D: PmRound, PistolMoves.cs)
                        DrawTpShot(b);  // TwinPistolsLook.cs
                    return true;
                case WeaponId.GrenadeLauncher:
                    DrawGlGrenade(b, t);  // on its arc over its shadow (GrenadeLauncherLook.cs)
                    return true;
                case WeaponId.DoubleBarrel:
                {
                    // A shotgun pellet: a short hot streak that thins and dims as its damage falls off with range (the mockup's tracer).
                    float f = DbPelletFade(b);
                    TaperTrail(b, 6, 2.4f, c, 0.8f * f);
                    Circle(b.Pos, 1.8f, Rgba.White.WithAlpha(0.5f + 0.5f * f), 8);
                    return true;
                }
                case WeaponId.Revolver:
                    DrawRevolverRound(b, dir, t);  // RevolverRoundLook.cs
                    return true;
                case WeaponId.Railgun:
                {
                    // A blunt slug: a stretched body, a hot nose, and rings of air pushed ahead of it.
                    for (int k = 0; k < 3; k++)
                    {
                        float f = MathX.Fmod(t * 6f + k / 3f + b.Id * 0.13f, 1f);
                        Arc(b.Pos - dir * (f * 26f), r + 5f + f * 9f, 1.8f, c.WithAlpha(0.5f * (1f - f)), 10, dir.Angle + MathX.Pi - 1f, 2f);
                    }
                    float l = r * 2.4f, h = r * 0.8f;
                    SetColor(c);
                    Quad(b.Pos + dir * l + side * (h * 0.6f), b.Pos + dir * l - side * (h * 0.6f), b.Pos - dir * l - side * h, b.Pos - dir * l + side * h);
                    Circle(b.Pos + dir * (l * 0.7f), h * 0.7f, Rgba.White.WithAlpha(0.9f), 8);
                    Line(b.Pos - dir * (l + 30f), b.Pos - dir * l, h * 0.8f, c.WithAlpha(0.3f));
                    return true;
                }
                case WeaponId.Scattergun:
                    // A flechette: a thin needle with a bright point.
                    Line(b.Pos - dir * 11f, b.Pos + dir * 3f, 1.6f, c);
                    Line(b.Pos - dir * 11f, b.Pos - dir * 7f, 3f, c.WithAlpha(0.5f));
                    Circle(b.Pos + dir * 3f, 1.5f, Rgba.White, 6);
                    return true;
                case WeaponId.FlakCannon:
                    DrawFlakShell(b, c);  // TankGunLooks.cs
                    return true;
                case WeaponId.RiotRepeater:
                    DrawRiotRound(b, c);
                    return true;
                case WeaponId.NeedleSwarm:
                    // A needle thrown out of the swarm (the Alt): a fading red streak, then the swarm's needle (NeedleSwarmLook.cs).
                    Line(b.Pos - dir * 26f, b.Pos - dir * 8f, 1.2f, new Rgba(0.73f, 0.06f, 0.16f, 0.35f));
                    if (ShotFlies("SwarmNeedle", b))  // (the 3D view: Views/Models/ShotModels.cs)
                    {
                        ShotPart("SwarmNeedle", b, b.Pos - dir * 3f, dir.Angle, 1.5f, 0f, t * 8f + b.Id);
                        return true;
                    }
                    Line(b.Pos - dir * 9f, b.Pos + dir * 3f, 5f, new Rgba(0.59f, 0.04f, 0.11f, 0.22f));
                    Line(b.Pos - dir * 9f, b.Pos + dir * 2f, 2f, new Rgba(0.73f, 0.06f, 0.16f, 0.95f));
                    Line(b.Pos, b.Pos + dir * 3.5f, 1.1f, new Rgba(1f, 0.47f, 0.51f, 0.9f));
                    return true;
                case WeaponId.SpriteStaff:
                    DrawFlutterSprite(b, dir, c, t);
                    return true;
                case WeaponId.GolemStaff:
                    return false;  // drawn by DrawBoulder (WorldShots.cs); only its glow is set here (ShotGlow: none, it's a rock)
                case WeaponId.IceShards:
                {
                    // An ice shard: a faceted kite, pale above and deep blue below, with a white ridge down the middle.
                    if (ShotFlies("IceShard", b))  // (the 3D view: Views/Models/ShotModels.cs)
                    {
                        ShotPart("IceShard", b, b.Pos, dir.Angle, 1.8f, 0f, t * 5f + b.Id);
                        return true;
                    }
                    IceShard(b.Pos, dir, 11f, 4f, 1f);
                    Line(b.Pos - dir * 3f, b.Pos + dir * 10f, 1f, Rgba.White.WithAlpha(0.9f));
                    return true;
                }
            }
            return false;
        }

        static readonly Rgba SpriteWing = new Rgba(0.62f, 1f, 0.84f), SpriteWingEye = new Rgba(1f, 0.85f, 0.4f), SpriteWingRim = new Rgba(0.1f, 0.45f, 0.38f, 0.9f);

        /// The Sprite Staff's shot: a little glowing sprite on butterfly wings (it weaves to its enemy: Game.SteerFirefly).
        /// Seen from above, wings beating up and down look wide open, then thin as they fold.
        void DrawFlutterSprite(Bullet b, V2 dir, Rgba c, float t)
        {
            TaperTrail(b, 7, 3f, c, 0.3f);
            Circle(b.Pos, 9f, c.WithAlpha(0.14f), 14);
            float beat = t * 26f + b.Id * 1.3f, open = 0.2f + 0.8f * Mathf.Abs(Mathf.Sin(beat));
            float a0 = dir.Angle;
            for (int s = -1; s <= 1; s += 2)
            {
                // The forewing, out and a little forward; the hindwing, smaller, out and back.
                float fa = a0 + s * (MathX.Pi / 2f - 0.5f), ha = a0 + s * (MathX.Pi / 2f + 0.65f);
                float fl = 3.5f + 9f * open, hl = 2.5f + 6f * open;
                V2 fc = b.Pos + V2.FromAngle(fa) * (fl * 0.5f + 0.5f), hc = b.Pos + V2.FromAngle(ha) * (hl * 0.5f + 0.5f);
                Ellipse(hc, hl * 0.5f + 1f, 4f, ha, SpriteWingRim, 10);  // a dark rim so the wings read on the glow
                Ellipse(fc, fl * 0.5f + 1f, 5f, fa, SpriteWingRim, 12);
                Ellipse(hc, hl * 0.5f, 3f, ha, SpriteWing.WithAlpha(0.85f), 10);
                Ellipse(fc, fl * 0.5f, 4f, fa, SpriteWing.WithAlpha(0.9f), 12);
                Ellipse(fc + V2.FromAngle(fa) * (fl * 0.15f), fl * 0.22f, 1.8f, fa, SpriteWingEye.WithAlpha(0.9f), 8);  // the eyespot
            }
            Line(b.Pos - dir * 4.5f, b.Pos + dir * 2f, 2.2f, c);  // the body
            Circle(b.Pos + dir * 3f, 2.1f, Rgba.White, 8);  // the glowing head
        }

        /// UpdateJuice, for each shot still flying: what it sheds as it goes (smoke, embers, dust, drips).
        void EmitFromShot(Bullet b, float dt)
        {
            if (dt <= 0f)
                return;
            V2 back = b.Vel.IsZero ? V2.Zero : -b.Vel.Normalized();
            if (b.Kind == Defs.ArcaneShot && ShotWeapon(b) == WeaponId.IceShards)
            {
                if (Rnd(0f, 1f) < dt * 40f)  // glints shed behind it, fading
                    AddPart(new Part { Kind = PSpark, Pos = b.Pos + back * (b.Radius + 4f) + new V2(Rnd(-3f, 3f), Rnd(-3f, 3f)), Vel = back * 12f + new V2(Rnd(-8f, 8f), Rnd(-8f, 8f)), Life = 0.45f, Max = 0.45f, Size = 2.2f, Col = new Rgba(0.82f, 0.96f, 1f) });
            }
            else if (Game.IsBallShot(b.Kind))
                EmitBall(b, back, dt);  // BallChargeLook.cs
            else if (b.Kind == Defs.FireflyShot)
            {
                if (Rnd(0f, 1f) < dt * 45f)  // pollen glitter shed behind it
                    AddPart(new Part { Kind = PSpark, Pos = b.Pos + back * 4f + new V2(Rnd(-3f, 3f), Rnd(-3f, 3f)), Vel = back * 25f + new V2(Rnd(-14f, 14f), Rnd(-14f, 14f)), Life = 0.4f, Max = 0.4f, Size = 1.8f, Col = new Rgba(0.92f, 1f, 0.65f) });
            }
            else if (b.Kind == Defs.BoulderShot)
            {
                if (Rnd(0f, 1f) < dt * 14f)
                    AddPart(new Part { Kind = PDust, Pos = b.Pos + back * 8f, Vel = back * 25f + new V2(Rnd(-12f, 12f), Rnd(-12f, 12f)), Life = 0.6f, Max = 0.6f, Size = 3.5f, Col = new Rgba(0.6f, 0.52f, 0.45f) });
            }
            else if (b.Kind == Defs.BloodShot && b.Owner > 0)
            {
                if (Rnd(0f, 1f) < dt * 10f)
                    AddPart(new Part { Kind = PSpark, Pos = b.Pos + back * 4f, Vel = back * 20f + new V2(0f, 50f), Life = 0.35f, Max = 0.35f, Size = 1.6f, Col = new Rgba(0.8f, 0.08f, 0.15f) });
            }
        }

        /// DrawBoltFx with Visual effects on: the bolt re-forks every few frames, with a white-hot core and a side branch.
        bool DrawJuicyBolt(Effect fx, float f)
        {
            if (!Juicy)
                return false;
            V2 a = fx.Pos, b = fx.Pos2, n = (b - a).Normalized().Orthogonal();
            int seed = (int)(juiceClock * 24f) * 31 + (int)fx.Pos.X;
            V2 prev = a, fork = a;
            for (int k = 1; k <= 7; k++)
            {
                float jit = ((seed * 7 + k * 53) % 19) - 9.5f;
                V2 pt = k == 7 ? b : V2.Lerp(a, b, k / 7f) + n * jit;
                Line(prev, pt, 4f, fx.Color.WithAlpha(0.55f * (1f - f)));
                Line(prev, pt, 1.6f, Rgba.White.WithAlpha(1f - f));
                if (k == 3)
                    fork = pt;
                prev = pt;
            }
            V2 branch = fork + ((b - a).Normalized() * 0.5f + n * (((seed % 2) == 0) ? 1f : -1f)).Normalized() * Mathf.Min(40f, (b - a).Length * 0.3f);
            Line(fork, branch, 1.5f, fx.Color.WithAlpha(0.7f * (1f - f)));
            return true;
        }
    }
}
