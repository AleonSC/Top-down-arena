using UnityEngine;

namespace Arena
{
    /// Minions as sculpted figures in the camera views (Docs/Models3D.md step 5; the kit: Sculpt.cs). MsMinion is called from each one's look, in
    /// place of its flat body: what the look draws round it (its rings, links, tells) lies on the floor, its bars over it (PvOverMinion).
    /// The parts made for enemies take an Enemy: a stand-in with the minion's id, place and facing (MsStandIn). Here the beasts, the
    /// insects and the winged ones; the golems, bones, robots, spirits and doubles in SculptedSummons.cs, the things in SculptedFamiliars.cs.
    /// In units of the look's own (their heads out along x, y to the right), z up.
    public partial class ArenaApp
    {
        readonly Enemy msAlias = new Enemy();
        const int MsMinionIds = 1000000000;  // (theirs, for the kept triangles and the steps: far over any enemy's)

        /// Whether this kind has a sculpted figure in this view.
        bool PvSculpted(MinionKind k)
        {
            if (!MsFigures)
                return false;
            return k != MinionKind.None;
        }

        /// It stands (from PvStandMinion): everything its look draws lies flat on the floor, under every figure.
        void PvFlatRound()
        {
            PvGroupAt(float.MaxValue);
            pvMode = 3;
            pvLift = 0.5f;
            pvEnemyLid = true;  // (its own: not a prop that hides those behind it)
        }

        /// What's drawn next lies over a minion's figure, `z` high (a bar); 0: on the floor again.
        void PvOverMinion(Minion m, float z)
        {
            if (!PvSculpted(m.Kind))
                return;
            PvGroupAt(z <= 0f ? float.MaxValue : (m.Disp.X - pvCam.x) * pvFwd.x + (m.Disp.Y - pvCam.y) * pvFwd.y - 1f);
            pvLift = Mathf.Max(0.5f, z);
        }

        /// An enemy to hand the shared parts: the minion's place, facing and steps.
        Enemy MsStandIn(Minion m, EnemyType type, float unit)
        {
            var e = msAlias;
            e.Id = MsMinionIds + m.Id;
            e.Type = type;
            e.Def = Defs.Get(type);
            e.Pos = e.Disp = m.Disp;
            e.Facing = m.Aim;
            MsStepOn(e, unit);
            return e;
        }

        /// The figure in place of a minion's flat body; false: none in this view. `z`: how high it's off the floor, `size` and `alpha`: coming
        /// or going, `white`: just hit, `off`: drawn beside its place.
        bool MsMinion(Minion m, float t, float alpha = 1f, float size = 1f, float z = 0f, float white = 0f, V2 off = default(V2))
        {
            if (!PvSculpted(m.Kind))
                return false;
            MnCome(m, t, ref size, ref z);  // (as it comes in: MinionMoves.cs)
            float r = m.Def.Radius * m.Scale, unit = Mathf.Max(0.02f, size) * MsMinionUnit(m), wide = Mathf.Max(r * 3f, unit * 40f);
            if (alpha < 0.02f || PvOffScreen(m.Disp.X - wide, m.Disp.Y - wide, 0f, m.Disp.X + wide, m.Disp.Y + wide, wide + 60f + z) || !PvModelBegin(m.Disp))
                return true;
            var e = MsStandIn(m, m.Kind == MinionKind.Thrall ? (EnemyType)m.Pact : m.Kind == MinionKind.WardenGuard ? EnemyType.Guard : m.Kind == MinionKind.MaskedDouble ? EnemyType.Decoy : EnemyType.Grunt, unit);
            float face = MsMinionFace(m, t);
            MsBegin(m.Disp + off, face, unit, MsMinionEdge(m), MsMinionTall(m.Kind));
            mAlpha = alpha;
            mWhite = white;
            m3Rise = z;
            int pose = m.Wind > 0f ? 1 + (int)(m.Wind * 12f) : 0;
            if (!MsAgain(e.Id, face, pose))
            {
                MsMinionBody(m, e, t);
                MsEnd(e.Id, face, pose);
            }
            m3Rise = 0f;
            mAlpha = 1f; mWhite = 0f; mTintA = 0f;
            PvModelEnd();
            return true;
        }

        /// Which way its figure faces: its aim, but the ones without a front of their own toward you.
        float MsMinionFace(Minion m, float t)
        {
            switch (m.Kind)
            {
                case MinionKind.Hydra: case MinionKind.Fairy: case MinionKind.Grimoire: case MinionKind.Nimbus: case MinionKind.Sprite: case MinionKind.Wisp:
                    return MathX.Pi / 2f;
                case MinionKind.Treant: return PwLone ? MathX.Pi / 2f : TnFace(m, t);  // (TreantRodMoves.cs)
                case MinionKind.Turret: return msGunAng;
                case MinionKind.Imp: return icNow != null ? icNow.Face : m.Aim;  // (ImpCallerLook.cs)
                case MinionKind.ThrownScythe: return t * 18f + m.Id;
                case MinionKind.OrbitShard: return m.Wind > 0.4f && m.Wind < 0.6f ? m.Aim + t * 24f + m.Id : m.Aim;  // (flung: spinning)
            }
            return m.Aim;
        }

        float MsMinionUnit(Minion m)
        {
            float r = m.Def.Radius;
            switch (m.Kind)
            {
                case MinionKind.Spider: return r * m.Scale / 11f;
                case MinionKind.Broodling: return r / 11f;
                case MinionKind.BroodQueen: return r / 11.5f;
                case MinionKind.Golem: case MinionKind.Titan: return m.Scale * TitanUnit * 1.2f;
                case MinionKind.StoneSentinel: return SentinelDrawR / 26f;
                case MinionKind.SkeletonGuard: return Game.IsColossus(m) ? m.Scale / Game.ColossusScale : 1f;
                case MinionKind.AssaultBot: case MinionKind.TankBot: case MinionKind.MedicBot: return r / 21f;
                case MinionKind.WardenGuard: return r * 1.2f / MsUnits;
                case MinionKind.MaskedDouble: return 16f / MsUnits;
                case MinionKind.Thrall: return Defs.Get((EnemyType)m.Pact).Radius / MsUnits;
                case MinionKind.ShadowClone: case MinionKind.CloneMedic: return 0.86f;
                case MinionKind.ShadowCloneWall: return r / 16f;
                case MinionKind.BumbleBot: return r / 18f;
                case MinionKind.BloodImp: return 1.6f * Mathf.Max(0.2f, m.Scale);
                case MinionKind.Imp: return 1.5f * m.Scale;
                case MinionKind.Demon: return r / 9f;
                case MinionKind.Bee: case MinionKind.Butterfly: return 1f;
                case MinionKind.HiveBomber: case MinionKind.HiveDrone: return HiveBlender ? r * 1.2f / MsUnits : r / 7f;
                case MinionKind.BasaltGolem: return r * m.Scale / 27f;
                case MinionKind.Phoenix: case MinionKind.Hydra: case MinionKind.Octopus: case MinionKind.Burrower: case MinionKind.TunnelWorm: case MinionKind.WailingSpirit: case MinionKind.Echo:
                case MinionKind.Turret: case MinionKind.VectorBlock: case MinionKind.Nimbus: case MinionKind.SoulLantern: case MinionKind.OrbitShard: case MinionKind.DancingBlade: case MinionKind.Glyph: case MinionKind.Grimoire:
                case MinionKind.TwinScythe: case MinionKind.ThrownScythe: case MinionKind.ClotCrystal: case MinionKind.StormOrb: case MinionKind.LightOrb:
                    return 1f;
                case MinionKind.Treant: return r * m.Scale / 20f;
                case MinionKind.Wyvern: return 1.2f;
            }
            return m.Scale;
        }

        /// About how tall it is, in its units (how fine it's built).
        static float MsMinionTall(MinionKind k)
        {
            if (HiveBlender && (k == MinionKind.HiveDrone || k == MinionKind.HiveBomber))
                return 40f;  // (their Blender models: QueenKinBlender.cs)
            switch (k)
            {
                case MinionKind.Bee: case MinionKind.HiveDrone: case MinionKind.HiveBomber: case MinionKind.Butterfly: case MinionKind.Bat: case MinionKind.Fairy: case MinionKind.Imp: case MinionKind.BloodImp:
                case MinionKind.OrbitShard: case MinionKind.DancingBlade: case MinionKind.Glyph: case MinionKind.ClotCrystal: case MinionKind.LightOrb: case MinionKind.Sprite: case MinionKind.Wisp: case MinionKind.BileBall:
                    return 18f;
                case MinionKind.Bear: case MinionKind.Wolf: case MinionKind.Spider: case MinionKind.Broodling: case MinionKind.BroodQueen: case MinionKind.Demon: case MinionKind.WailingSpirit: case MinionKind.SkeletonGuard:
                    return 30f;
            }
            return 50f;
        }

        Rgba MsMinionEdge(Minion m)
        {
            Rgba c = m.Def.Color;
            switch (m.Kind)
            {
                case MinionKind.Wolf: c = m.Scale > 1.01f ? AlphaGlow : WolfRuff; break;
                case MinionKind.Bat: c = BatEdge; break;
                case MinionKind.BroodQueen: case MinionKind.Broodling: c = BqRim; break;
                case MinionKind.SkeletonGuard: c = OssuSoul; break;
                case MinionKind.Thrall: c = FpViolet; break;
                case MinionKind.MaskedDouble: c = DuelViolet; break;
                case MinionKind.ShadowClone: c = InkEcho; break;
                case MinionKind.ShadowCloneWall: c = CwCyan; break;
                case MinionKind.CloneMedic: c = Game.ScmJade; break;
                case MinionKind.BloodImp: c = RitEye; break;
                case MinionKind.WailingSpirit: c = OssuSoul; break;
                case MinionKind.Burrower: c = BurrowLight; break;
                case MinionKind.Bee: c = BeeGold; break;
                case MinionKind.Turret: c = Game.SentryColor; break;
                case MinionKind.VectorBlock: c = EngInk; break;
                case MinionKind.BasaltGolem: c = GwEmber; break;
                case MinionKind.Nimbus: c = CloudEdge; break;
                case MinionKind.OrbitShard: c = ArcViolet; break;
                case MinionKind.DancingBlade: c = ArcGold; break;
                case MinionKind.Glyph: c = GlyphCol(Game.GlyphIsMend(m)); break;
                case MinionKind.Grimoire: c = Game.GrimoireHeld(m) ? ArcGold : ArcViolet; break;
                case MinionKind.TwinScythe: c = TwinScytheCol(m); break;
                case MinionKind.ThrownScythe: c = DuskCol.Mix(DawnCol, 0.5f); break;
                case MinionKind.ClotCrystal: c = CryLit; break;
                case MinionKind.Butterfly: c = WingColors[m.Id % WingColors.Length]; break;
            }
            return c.Mix(Rgba.White, 0.15f).WithAlpha(1f);
        }

        void MsMinionBody(Minion m, Enemy e, float t)
        {
            if (m.Kind == MinionKind.HiveDrone && BmDrone("HiveDroneGold", e, m.GuardFrac <= 0f, false, t) || m.Kind == MinionKind.HiveBomber && BmBomber(e, false, 25f, t))
                return;  // (their Blender models: QueenKinBlender.cs)
            if (BmMinion(m, e, t))  // (made in Blender: AbilityBeasts.cs)
                return;
            switch (m.Kind)
            {
                case MinionKind.Bear: MsBear(m, t); break;
                case MinionKind.Wolf: MsWolf(m, t); break;
                case MinionKind.Spider: MsArachnid(SpiderBody, SpiderBack, SpiderLeg, SpiderMark, SpiderMark, SpiderEye, t * 11f + m.Id, Mathf.Clamp01(m.Wind), 0f, false); break;
                case MinionKind.Broodling: MsArachnid(BqBody, BqBack, BqLegLit.Mix(BqLeg, 0.4f), BqGold, BqFang, BqEye, t * (m.Stacks == 0 ? 30f : 12f) + m.Id, 0f, m.Wind, false); break;
                case MinionKind.BroodQueen: MsArachnid(BqBody, BqBack, BqLeg.Mix(BqLegLit, 0.25f), BqGold, BqFang, BqEye, m.Stacks == 1 ? t * 9f + m.Id : m.Stacks == 2 ? Mathf.Sin(t * 3f) * 0.6f : t * 2f, 0f, Mathf.Clamp01(m.Wind), true); break;
                case MinionKind.Bat: MsBat(m, t); break;
                case MinionKind.Imp: MsImpling(m, m.Def.Color, m.Def.Color.Darkened(0.45f), RitImpHorn, Rgba.Gold, t); break;
                case MinionKind.BloodImp: MsImpling(m, RitImpBody, RitImpWing, RitImpHorn, RitEye, t); break;
                case MinionKind.Demon: MsDemon(m, t); break;
                case MinionKind.Fairy: MsFairy(m, t); break;
                case MinionKind.Butterfly: MsButterfly(m, t); break;
                case MinionKind.Phoenix: MsPhoenix(m, t); break;
                case MinionKind.Wyvern: MsWyvern(m, t); break;
                case MinionKind.Bee: MsBeelet(BeeGold, BeeStripe, 0.62f, m.Id, t); break;
                case MinionKind.HiveDrone: MsBeelet(m.GuardFrac <= 0f ? HoneyGold.Darkened(0.4f) : HoneyGold, BeeStripe, 1f, m.Id, t); break;
                case MinionKind.HiveBomber:
                    MsBeelet(m.Def.Color, BeeStripe, 1f, m.Id, t);
                    MsBlob(-1f, 0f, 7f, 4f, 4f, 4f, MsGun);                                                              // the charge slung under it
                    m3Bias = 1f; MsGlow(2.6f, 0f, 6.6f, 1.2f, 1.8f, 1.8f, new Rgba(1f, 0.92f, 0.6f).Mix(m.Def.Color, 0.5f + 0.5f * Mathf.Sin(t * 25f))); m3Bias = 0f;
                    break;
                case MinionKind.BumbleBot: MsBumbler(m, t); break;
                case MinionKind.Hydra: MsHydra(m, t); break;
                case MinionKind.Octopus: MsOctopus(m, t); break;
                case MinionKind.Treant: MsTreant(m, t); break;
                case MinionKind.Burrower: MsBurrower(m, t); break;
                case MinionKind.TunnelWorm: MsTunneller(m, t); break;
                default: MsSummon(m, e, t); break;
            }
        }

        // --- Beasts -----------------------------------------------------------------------------------------------------

        /// Its bite: how far its jaws part and it lunges (from the same clock as its flat look).
        static void MsBiteOf(BearView v, float far, out float jaw, out float lunge)
        {
            jaw = lunge = 0f;
            if (!v.Biting)
                return;
            float age = v.Cycle >= 0.44f ? v.Cycle - 0.6f : v.Cycle;   // the bite lands at 0; the jaw opens in the 0.16 s before it
            if (age >= -0.16f && age < 0f)
                jaw = (age + 0.16f) / 0.16f;
            else if (age >= 0f && age < 0.14f)
                jaw = 1f - age / 0.14f;
            if (age >= -0.12f && age < 0.22f)
                lunge = far * Mathf.Sin(MathX.Pi * Mathf.Clamp01((age + 0.12f) / 0.34f));
        }

        /// Four legs in a trot, diagonal pairs together: fore and hind `xf`, `xb` along it, `y` out, `h` tall.
        void MsFourLegs(float st, float run, float xf, float xb, float y, float h, float thick, Rgba fur, Rgba paw)
        {
            for (int i = 0; i < 4; i++)
            {
                float s = i % 2 == 0 ? -1f : 1f, ph = i == 0 || i == 3 ? 1f : -1f, x = i < 2 ? xf : xb, k = st * 5f * ph * run, up = Mathf.Max(0f, Mathf.Sqrt(Mathf.Max(0f, 1f - st * st)) * ph) * 1.6f * run;
                Vector3 hip = V3(x, s * y * 0.8f, h), foot = V3(x + k, s * y, 1.6f + up), knee = Vector3.Lerp(hip, foot, 0.52f) + V3(i < 2 ? 0.9f : -1.6f, 0f, 0f);
                MsLimb(hip, knee, thick * 1.25f, thick * 0.9f, fur, 8);
                MsLimb(knee, foot, thick * 0.9f, thick * 0.72f, fur, 8);
                MsBlob(foot.x + thick * 0.5f, foot.y, foot.z - 0.3f, thick * 1.25f, thick, thick * 0.65f, paw);
            }
        }

        void MsBear(Minion m, float t)
        {
            var v = BearViewOf(m, t);
            MsBiteOf(v, 9f, out float jaw, out float lunge);
            float st = Mathf.Sin(v.Phase), br = 1f + 0.02f * Mathf.Sin(t * 3f), b = Mathf.Abs(st) * v.Run * 0.9f;
            msGloss = 0.06f;
            MsFourLegs(st, v.Run, 9f, -10f, 7.6f, 12f + b, 3.9f, BearBodyC, BearPaw);
            MsBlob(-8f, 0f, 15f + b, 10f * br, 9.4f * br, 9f * br, BearBodyC);
            MsBlob(2f, 0f, 16.6f + b, 12f * br, 10f * br, 9.6f * br, BearBodyC);
            m3Bias = 1f;
            MsBlob(4.5f, 0f, 21.6f + b, 8f, 7f, 5.6f, BearHump);                                                            // the hump over its shoulders
            MsBlob(-7f, 0f, 19.4f + b, 9f, 6f, 5f, BearBack);
            m3Bias = 0f;
            MsBlob(-18f, 0f, 17f + b, 2.4f, 2.4f, 2.4f, BearBack);
            MsPart(V3(15.5f + lunge, 0f, 19f + b), 0.12f - jaw * 0.25f);
            MsBlob(0f, 0f, 0f, 7.4f, 7.2f, 6.6f, BearHead);
            for (int s = -1; s <= 1; s += 2)
            {
                MsBlob(-2.6f, s * 5.2f, 5.6f, 1.8f, 2.6f, 2.6f, BearBodyC);
                m3Bias = 1f; MsBlob(-1.4f, s * 5.2f, 5.6f, 1.2f, 1.6f, 1.6f, BearSnout); m3Bias = 0f;
            }
            MsBlob(7f, 0f, -0.6f, 5.4f, 3.7f, 2.9f, BearSnout);
            m3Bias = 1f;
            msGloss = 0.8f;
            MsBlob(12f, 0f, 0.9f, 1.3f, 1.9f, 1.4f, BearNose);
            Rgba eye = jaw > 0.5f ? new Rgba(1f, 0.35f, 0.29f) : BearNose;
            m3Bias = 2f;
            for (int s = -1; s <= 1; s += 2)
                MsBlob(5.6f, s * 3.6f, 2.8f, 1f, 1.1f, 1.2f, eye);
            m3Bias = 0f;
            MsPart(V3(16.5f + lunge, 0f, 16.4f + b), 0.15f + jaw * 0.7f);                                                         // its lower jaw
            MsBlob(5f, 0f, 0f, 5.2f, 3f, 1.7f, BearSnout.Mix(BearFurDark, 0.3f));
            if (jaw > 0.05f)
            {
                m3Bias = 1f;
                MsBlob(5f, 0f, 1.2f, 4.2f, 2.2f, 0.9f, BearMouth);
                for (int s = -1; s <= 1; s += 2)
                    MsSpike(V3(8.4f, s * 1.9f, 1f), V3(8.6f, s * 1.9f, 4f), 0.8f, BearTooth, 5);
                m3Bias = 0f;
            }
            MsWhole();
        }

        void MsWolf(Minion m, float t)
        {
            var v = BearViewOf(m, t);
            bool alpha = m.Scale > 1.01f;
            MsBiteOf(v, 6f, out float jaw, out float lunge);
            HwJaws(m, ref jaw, ref lunge);
            float st = Mathf.Sin(v.Phase * 1.3f), b = Mathf.Abs(st) * v.Run * 1.1f, br = 1f + 0.03f * Mathf.Sin(t * 3.4f + m.Id);
            Rgba body = alpha ? AlphaBody : WolfBody, saddle = alpha ? AlphaSaddle : WolfSaddle, ruff = alpha ? AlphaMane : WolfRuff, muzzle = alpha ? AlphaMuzzle : WolfMuzzle,
                eye = jaw > 0.5f ? new Rgba(1f, 0.35f, 0.29f) : alpha ? AlphaEye : WolfEye;
            msGloss = 0.08f;
            float sway = v.Run > 0.3f ? st * 3.5f * v.Run : 2.2f * Mathf.Sin(t * 5f + m.Id);
            MsLimb(V3(-12f, 0f, 15f + b), V3(-18f, sway * 0.4f, 13f + b), 1.6f, 2.7f, body, 8);                                            // a bushy tail
            MsLimb(V3(-18f, sway * 0.4f, 13f + b), V3(-25f, sway, 10f + b), 2.7f, 1f, saddle, 8);
            MsSpike(V3(-24f, sway * 0.9f, 10.4f + b), V3(-28.4f, sway * 1.2f, 9f + b), 1.5f, WolfTailTip, 6);
            MsFourLegs(st, v.Run, 8f, -9f, 4.6f, 12f + b, 2f, body, WolfPaw);
            MsBlob(-8f, 0f, 14.4f + b, 6.4f * br, 4.9f * br, 5f * br, body);
            MsBlob(-1f, 0f, 14.4f + b, 9f, 4.8f, 4.8f, body);
            MsBlob(5f, 0f, 14.6f + b, 7f * br, 5.8f * br, 6.4f * br, body);
            m3Bias = 1f;
            MsBlob(-3f, 0f, 18.2f + b, 10f, 2.9f, 2f, saddle);
            m3Bias = 0.5f;
            MsLimb(V3(7f, 0f, 16.4f + b), V3(12.6f + lunge * 0.7f, 0f, 20.4f + b), 5.4f, 4f, ruff, 9);
            for (int s = -1; s <= 1 && alpha; s += 2)
                for (int k = 0; k < 3; k++)                                                                                                 // the mane's shaggy points
                    MsSpike(V3(9f - k * 3f, s * 3.6f, 19f - k + b), V3(3f - k * 3f, s * 7f, 20.6f - k * 1.6f + b), 2.2f, ruff, 5);
            m3Bias = 0f;
            MsPart(V3(14f + lunge, 0f, 22f + b), 0.1f - jaw * 0.2f);
            MsBlob(0f, 0f, 0f, 4.9f, 4.4f, 4.2f, body);
            m3Bias = 1f;
            MsBlob(-0.6f, 0f, 2.6f, 3.6f, 2.4f, 1.8f, saddle);
            MsLimb(V3(2.6f, 0f, -0.4f), V3(9.2f, 0f, -1.4f), 2.6f, 1.5f, muzzle, 8);
            msGloss = 0.8f;
            MsBlob(10.2f, 0f, -0.8f, 1.1f, 1.2f, 1f, WolfNose);
            msGloss = 0.08f;
            for (int s = -1; s <= 1; s += 2)
            {
                MsSpike(V3(-1.4f, s * 2.7f, 2.8f), V3(-2.4f, s * 3.6f, 9f), 1.9f, WolfEar, 6);
                m3Bias = 2f; MsSpike(V3(-0.7f, s * 2.7f, 3f), V3(-1.8f, s * 3.5f, 7.2f), 1f, WolfEarIn, 5);
                MsGlow(3.7f, s * 2.4f, 1.1f, 0.7f, 0.9f, 0.7f, eye);
                m3Bias = 1f;
            }
            m3Bias = 0f;
            MsPart(V3(15f + lunge, 0f, 20f + b), 0.16f + jaw * 0.75f);
            MsLimb(V3(1.6f, 0f, 0f), V3(7.6f, 0f, 0f), 1.8f, 1.1f, muzzle.Mix(saddle, 0.3f), 7);
            for (int s = -1; s <= 1 && jaw > 0.05f; s += 2)
                MsSpike(V3(6.8f, s * 0.9f, 0.6f), V3(6.9f, s * 0.9f, 3.2f), 0.5f, WolfFang, 5);
            MsWhole();
        }

        /// A spider, 11 units round: eight jointed legs stepping in turn (tucked in a leap), a marked abdomen, fangs and eyes; a queen's crown.
        void MsArachnid(Rgba body, Rgba back, Rgba leg, Rgba mark, Rgba fang, Rgba eye, float walk, float leap, float bite, bool crown)
        {
            float z = 9.5f + leap * 9f;
            msGloss = 0.6f;
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 4; i++)
                {
                    float a = 0.95f - 0.62f * i + Mathf.Sin(walk + i * 1.6f + (s > 0 ? 0f : 3.14f)) * 0.17f * (1f - leap), lift = Mathf.Max(0f, Mathf.Cos(walk + i * 1.6f + (s > 0 ? 0f : 3.14f))) * 2.4f * (1f - leap), far = 20f - 8f * leap;
                    Vector3 d = V3(Mathf.Sin(a), s * Mathf.Cos(a), 0f), hip = V3(3.6f - i * 2.2f, s * 3.4f, z), knee = hip + d * far * 0.46f + V3(0f, 0f, 8.4f), foot = hip + d * far;
                    foot.z = Mathf.Max(0.4f, 0.4f + lift + leap * 12f);
                    MsLimb(hip, knee, 1.5f, 1.2f, leg, 7);
                    MsLimb(knee, foot, 1.2f, 0.45f, leg, 7);
                    m3Bias = 0.5f; MsBlob(knee.x, knee.y, knee.z, 1.5f, 1.5f, 1.5f, leg.Mix(mark, 0.25f)); m3Bias = 0f;
                }
            MsBlob(V3(-8.6f, 0f, z + 3f), V3(1f, 0f, -0.2f).normalized, Vector3.up, V3(0.2f, 0f, 1f).normalized, 10.6f, 8.6f, 8.2f, body);
            m3Bias = 1f;
            MsBlob(V3(-8.8f, 0f, z + 6.6f), V3(1f, 0f, -0.2f).normalized, Vector3.up, V3(0.2f, 0f, 1f).normalized, 8.2f, 6.4f, 5.2f, back);
            m3Bias = 2f;
            for (int k = -1; k <= 1; k += 2)                                                                                                  // the hourglass on its back
                MsSpike(V3(-8.8f + k * 4.2f, 0f, z + 11.2f - k * 0.9f), V3(-8.8f, 0f, z + 11.9f), 2f, mark, 6);
            m3Bias = 0f;
            float hx = 4.6f + 3f * bite;
            MsBlob(hx, 0f, z, 6.2f, 5.6f, 5f, body.Mix(back, 0.4f));
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 root = V3(hx + 4.6f, s * 1.9f, z - 1.6f), mid = root + V3(3f, s * (0.8f + bite), -0.6f);
                MsLimb(root, mid, 1.1f, 0.9f, fang, 6); MsSpike(mid, mid + V3(0.6f, -s * 1.2f, -3.4f), 0.9f, fang, 6);
                m3Bias = 2f;
                MsGlow(hx + 5f, s * 1.7f, z + 1.9f, 0.9f, 1.1f, 1.1f, eye); MsGlow(hx + 3.7f, s * 3.5f, z + 2f, 0.8f, 0.8f, 0.8f, eye); MsGlow(hx + 5.6f, s * 0.7f, z + 0.1f, 0.6f, 0.6f, 0.6f, eye);
                m3Bias = 0f;
            }
            if (!crown)
                return;
            msGloss = 1f;
            m3Bias = 2f;
            MsO(hx - 0.6f, z + 3.6f, 3.6f, 3.6f); MsO(hx - 0.6f, z + 5.2f, 3.8f, 3.8f); MsLathe(mark, 12);
            for (int k = 0; k < 7; k++)
            {
                Vector3 p = MsRound(k * MathX.Tau / 7f, 3.6f, z + 5f) + V3(hx - 0.6f, 0f, 0f);
                MsSpike(p, p + V3(0f, 0f, k % 2 == 0 ? 3.6f : 2.6f), 1f, mark, 5);
            }
            m3Bias = 0f;
        }

        // --- Winged ones ------------------------------------------------------------------------------------------------

        /// A bat's wing on side `s`: three fingers from the shoulder, skin between, beating by `flap` (-1..1).
        void MsBatWing(Vector3 root, float s, float span, float flap, Rgba skin, Rgba bone)
        {
            float up = 0.35f + 0.55f * flap;
            Vector3 o = V3(0f, s * Mathf.Cos(up), Mathf.Sin(up)), elbow = root + o * span * 0.42f + V3(span * 0.1f, 0f, span * 0.12f);
            Vector3[] tip = { root + o * span + V3(span * 0.1f, 0f, 0f), root + o * span * 0.92f - V3(span * 0.42f, 0f, span * 0.06f), root + o * span * 0.55f - V3(span * 0.66f, 0f, span * 0.05f), root - V3(span * 0.5f, 0f, 0f) };
            for (int k = 0; k < 3; k++)
            {
                Vector3 low = (tip[k] + tip[k + 1]) * 0.5f + (elbow - (tip[k] + tip[k + 1]) * 0.5f) * 0.28f;                                         // (the skin scalloped between the fingers)
                MsE(elbow, tip[k]); MsE(Vector3.Lerp(elbow, root, k / 3f), low); MsE(Vector3.Lerp(elbow, root, (k + 1) / 3f), tip[k + 1]);
                MsSheet(skin);
            }
            m3Bias = 1.6f;  // (well before the skin at any beat of the wing: closer, the two fight)
            MsLimb(root, elbow, span * 0.055f, span * 0.045f, bone, 6);
            for (int k = 0; k < 3; k++)
                MsLimb(elbow, tip[k], span * 0.04f, span * 0.015f, bone, 5);
            m3Bias = 0f;
        }

        void MsBat(Minion m, float t)
        {
            float flap = Mathf.Sin(t * 30f + m.Id * 1.7f), z = 24f - flap * 1.2f;
            Rgba fur = BatBody.Mix(BatEdge, 0.18f);
            msGloss = 0.1f;
            MsBlob(0f, 0f, z, 5.4f, 3.8f, 3.8f, fur);
            MsBlob(5f, 0f, z + 1.4f, 3.4f, 3.3f, 3.1f, fur);
            for (int s = -1; s <= 1; s += 2)
            {
                MsBatWing(V3(1f, s * 2.6f, z + 1f), s, 19f, flap, BatBody.Mix(BatEdge, 0.3f), BatEdge.Mix(BatBody, 0.4f));
                MsSpike(V3(4.6f, s * 1.9f, z + 3.4f), V3(4.2f, s * 3.4f, z + 8.4f), 1.5f, fur, 6);
                m3Bias = 2f; MsGlow(7.8f, s * 1.3f, z + 2f, 0.6f, 0.8f, 0.8f, new Rgba(1f, 0.82f, 0.88f)); m3Bias = 0f;
            }
        }

        /// An imp in the air: a small horned body hunched over its claws, bat wings, a barbed tail; `m.Wind` its claw coming down.
        void MsImpling(Minion m, Rgba body, Rgba wing, Rgba horn, Rgba eye, float t)
        {
            float flap = Mathf.Sin(t * 26f + m.Id * 1.9f), z = 11f - flap * 0.6f, tail = Mathf.Sin(t * 9f + m.Id) * 3f, w = Mathf.Clamp01(m.Wind);
            msGloss = 0.3f;
            MsBlob(V3(0f, 0f, z), V3(0.5f, 0f, 0.86f), Vector3.up, V3(-0.86f, 0f, 0.5f), 4.8f, 3.4f, 3.2f, body);
            MsBlob(3.4f, 0f, z + 5f, 3.3f, 3.2f, 3.1f, body);
            Vector3 t1 = V3(-6.5f, tail, z - 4f), t2 = V3(-10.5f, tail * 1.3f, z - 2f);
            MsLimb(V3(-2f, 0f, z - 3f), t1, 1f, 0.8f, body, 6); MsLimb(t1, t2, 0.8f, 0.6f, body, 6); MsSpike(t2, t2 + V3(-3.4f, 0f, 1.6f), 1.5f, body, 4);
            for (int s = -1; s <= 1; s += 2)
            {
                MsBatWing(V3(-1.6f, s * 1.8f, z + 2f), s, 12.5f, flap, wing, horn.Mix(wing, 0.4f));
                MsSpike(V3(3.2f, s * 2f, z + 7f), V3(4.6f, s * 4.4f, z + 11f), 1.1f, horn.Mix(MBone, 0.35f), 6);
                m3Bias = 2f; MsGlow(6.1f, s * 1.3f, z + 5.4f, 0.6f, 0.9f, 0.8f, eye); m3Bias = 0f;
                Vector3 h = V3(6f + w * 3f, s * (3.4f - w * 1.4f), z - 0.6f + (s > 0 ? w * 3f : 0f));
                MsArm(V3(1.4f, s * 2.6f, z + 2.4f), h, V3(-0.4f, s * 0.8f, -0.4f), 7.6f, 1.1f, 0.9f, 0.9f, body, body);
                for (int k = -1; k <= 1; k++)
                    MsSpike(h, h + V3(2.8f, k * 1.1f, -1f), 0.5f, horn.Mix(MBone, 0.5f), 4);
                MsLimb(V3(-1f, s * 1.6f, z - 3f), V3(-1.4f, s * 2f, z - 8f), 1.2f, 0.7f, body, 6);
            }
        }

        /// The Calling's demon: a horned brute of an imp with a crown of flame, wreathed in it when it rages, a fireball kindling in its claw.
        void MsDemon(Minion m, float t)
        {
            float rage = Mathf.Clamp01(m.Wind), beat = Mathf.Sin(t * 7f + m.Id), z = 20f + beat, fl = 0.6f + 0.4f * Mathf.Sin(t * 12f + m.Id);
            Rgba skin = DemonSkin.Mix(DemonFlame, 0.35f * rage);
            msGloss = 0.35f;
            MsO(-1f, z - 9f, 1.2f, 1.2f); MsO(0f, z - 4f, 4.4f, 5f); MsO(0.6f, z + 3f, 6f, 8f); MsO(0f, z + 7.6f, 4.6f, 6.4f); MsO(0f, z + 10f, 2f, 2.4f); MsLathe(skin, 14);
            m3Bias = 1f;
            for (int s = -1; s <= 1; s += 2)
                MsBlob(5f, s * 3f, z + 4f, 2.2f, 3f, 2.4f, skin.Mix(Rgba.White, 0.1f));
            m3Bias = 0f;
            MsSpike(V3(-1f, 0f, z - 7f), V3(-7f, beat * 2f, z - 15f), 2.4f, skin, 7);
            for (int s = -1; s <= 1; s += 2)
            {
                MsBatWing(V3(-3.6f, s * 3f, z + 6f), s, 24f, beat * 0.45f, DemonDark.Mix(DemonSkin, 0.25f), DemonSkin);
                Vector3 h = V3(12f, s * 6f, z + (s > 0 ? 1f : -3f));
                MsArm(V3(0f, s * 7f, z + 6.6f), h, V3(-0.5f, s * 0.8f, -0.5f), 16f, 2.4f, 2f, 2.2f, skin, DemonDark.Mix(skin, 0.4f));
                for (int k = -1; k <= 1; k++)
                    MsSpike(h, h + V3(3.6f, k * 1.7f, 1f), 0.8f, DemonHorn, 5);
            }
            MsBlob(2f, 0f, z + 13f, 4.6f, 4.2f, 4.4f, skin);
            MsBlob(4.6f, 0f, z + 10.6f, 2.8f, 2.6f, 1.8f, DemonDark);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 h0 = V3(1.6f, s * 3f, z + 15.6f), h1 = h0 + V3(0.6f, s * 3.6f, 2f);
                MsLimb(h0, h1, 1.6f, 1.2f, DemonHorn, 7); MsSpike(h1, h1 + V3(1.8f, s * 0.6f, 5.4f), 1.2f, DemonHorn, 7);
                m3Bias = 2f; MsGlow(6f, s * 1.8f, z + 13.6f, 0.8f, 1.2f, 0.8f, DemonEye); m3Bias = 0f;
            }
            for (int i = -1; i <= 1; i++)
            {
                float h = (4f + 2f * Mathf.Abs(Mathf.Sin(t * 10f + i * 2.1f))) * (1f + rage * 0.6f);
                MsSpike(V3(0.4f, i * 2f, z + 16.6f), V3(-2f, i * 2.4f, z + 17f + h), 1.5f, DemonFlame, 6);
            }
            Vector3 ball = V3(17.6f, 6f, z + 2.4f);
            MsGlow(ball.x, ball.y, ball.z, 2.6f + fl, 2.6f + fl, 2.6f + fl, DemonEye); MsGlow(ball.x, ball.y, ball.z, 5f + fl, 5f + fl, 5f + fl, DemonFlame.WithAlpha(0.35f));
            for (int i = 0; i < 8 && rage > 0.05f; i++)
            {
                Vector3 p = MsRound(MathX.Tau * i / 8f + t * 2f, 15f, 3f);
                MsSpike(p, p * 1.1f + V3(0f, 0f, (6f + 5f * Mathf.Abs(Mathf.Sin(t * 9f + i * 1.7f))) * rage), 2f * rage, DemonFlame, 5);
            }
        }

        void MsFairy(Minion m, float t)
        {
            float heal = Mathf.Clamp01(m.Wind), z = 22f, flap = Mathf.Sin(t * 26f + m.Id);
            msGloss = 0.2f;
            MsO(0f, z - 5f, 3.4f, 3.4f); MsO(0f, z - 1f, 1.6f, 1.7f); MsO(0f, z + 2f, 1.7f, 2.1f); MsO(0f, z + 3.4f, 0.8f, 0.8f); MsLathe(FairyGlow, 12, 0, 0.12f);     // a petal dress
            for (int s = -1; s <= 1; s += 2)
            {
                MsLimb(V3(0f, s * 0.8f, z - 4f), V3(-0.8f, s * 0.9f, z - 9f), 0.6f, 0.4f, FairyCore, 5);
                MsLimb(V3(0f, s * 1.8f, z + 2.4f), V3(2.4f, s * (2.8f - heal), z + heal * 3f), 0.6f, 0.45f, FairyCore, 5);
                for (int k = 0; k < 2; k++)
                {
                    float up = (k == 0 ? 0.7f : -0.25f) + flap * 0.35f, len = k == 0 ? 10f : 7f;
                    Vector3 root = V3(-1f, 0f, z + 2f), o = V3(-0.25f, s * Mathf.Cos(up), Mathf.Sin(up)), q = V3(0f, -s * Mathf.Sin(up), Mathf.Cos(up)) * len * 0.3f;
                    MsE(root, root); MsE(root + o * len * 0.4f - q * 0.8f, root + o * len * 0.4f + q); MsE(root + o * len * 0.8f - q * 0.7f, root + o * len * 0.8f + q); MsE(root + o * len, root + o * len + q * 0.3f);
                    MsSheet(FairyWing.WithAlpha(0.7f));
                }
            }
            MsBlob(0f, 0f, z + 5.4f, 2.3f, 2.2f, 2.3f, FairyCore);
            m3Bias = 1f;
            MsBlob(-0.6f, 0f, z + 6.6f, 2.3f, 2.4f, 1.9f, FairyGlow.Mix(Rgba.White, 0.3f));
            m3Bias = 0f;
            MsGlow(0f, 0f, z, 8f + 3f * heal, 8f + 3f * heal, 8f + 3f * heal, FairyGlow.WithAlpha(0.14f + 0.14f * heal));
        }

        void MsButterfly(Minion m, float t)
        {
            Rgba col = WingColors[m.Id % WingColors.Length];
            float beat = Mathf.Sin(t * (20f + m.Id % 5) + m.Id * 1.3f), z = 20f + beat * 0.8f;
            msGloss = 0.1f;
            MsLimb(V3(-6f, 0f, z - 1f), V3(5f, 0f, z), 0.8f, 1.2f, MWhite, 6);
            for (int s = -1; s <= 1; s += 2)
            {
                MsLimb(V3(5f, s * 0.4f, z + 0.6f), V3(9f, s * 2.4f, z + 3.4f), 0.3f, 0.3f, MWhite, 4);
                for (int k = 0; k < 2; k++)
                {
                    float up = 0.45f + beat * 0.75f, len = k == 0 ? 15f : 10f, back = k == 0 ? 3f : -4f;
                    Vector3 o = V3(0f, s * Mathf.Cos(up), Mathf.Sin(up)), root = V3(k == 0 ? 2f : -1f, 0f, z);
                    MsE(root - V3(1.6f, 0f, 0f), root + V3(1.6f, 0f, 0f));
                    MsE(root + o * len * 0.45f + V3(back - len * 0.34f, 0f, 0f), root + o * len * 0.45f + V3(back + len * 0.26f, 0f, 0f));
                    MsE(root + o * len * 0.85f + V3(back - len * 0.3f, 0f, 0f), root + o * len * 0.85f + V3(back + len * 0.38f, 0f, 0f));
                    MsE(root + o * len + V3(back, 0f, 0f), root + o * len + V3(back + len * 0.24f, 0f, 0f));
                    MsSheet(k == 0 ? col : WingOrange);
                }
            }
        }

        /// A bird of fire: a gold body, wings in three rows of feathers, three plumes rippling behind.
        void MsPhoenix(Minion m, float t)
        {
            float age = m.Duration > 0f && m.T >= 0f ? m.Duration - m.T : t, flap = Mathf.Sin(age * 9f + m.Id), z = 26f - flap * 1.6f;
            msGloss = 0.4f;
            MsBlob(-2f, 0f, z, 10f, 6f, 5.6f, PhxOrange);
            MsBlob(4f, 0f, z + 1.4f, 7f, 5.4f, 5.4f, PhxGold);
            MsLimb(V3(7f, 0f, z + 3f), V3(13f, 0f, z + 9f), 3.6f, 2.8f, PhxGold, 9);
            MsBlob(14f, 0f, z + 10.4f, 4f, 3.6f, 3.4f, PhxGold);
            MsSpike(V3(17f, 0f, z + 10f), V3(23.6f, 0f, z + 8f), 1.8f, PhxRed, 6);
            for (int s = -1; s <= 1; s += 2)
            {
                m3Bias = 2f; MsGlow(16.6f, s * 2f, z + 11.4f, 0.7f, 0.9f, 0.9f, PhxCore); m3Bias = 0f;
                float up = 0.25f + flap * 0.6f;
                Vector3 o = V3(0f, s * Mathf.Cos(up), Mathf.Sin(up)), root = V3(3f, s * 4f, z + 2.4f);
                for (int row = 0; row < 3; row++)
                {
                    float len = 34f - row * 9f;
                    Rgba c = row == 0 ? PhxRed : row == 1 ? PhxOrange : PhxGold;
                    int n = 6 - row;
                    for (int i = 0; i < n; i++)                                                                                            // each feather swept back from the wing's bone
                    {
                        float u = (i + 0.6f) / n;
                        Vector3 a = root + o * len * u * 0.9f + V3(3f * Mathf.Sin(u * 2.6f), 0f, row * 0.7f), d = V3(-1f, s * (0.25f + 0.9f * u) * Mathf.Cos(up), Mathf.Sin(up) * u).normalized;
                        m3Bias = row * 0.6f;
                        MsSpike(a, a + d * (17f - row * 4f) * (1f - 0.25f * u), 2.6f - row * 0.4f, c, 5);
                    }
                }
                m3Bias = 1.5f;
                MsLimb(root, root + o * 16f + V3(3f, 0f, 0f), 2.4f, 1.8f, PhxGold, 7); MsLimb(root + o * 16f + V3(3f, 0f, 0f), root + o * 31f, 1.8f, 0.8f, PhxGold, 7);
                m3Bias = 0f;
            }
            for (int i = 0; i < 3; i++)
                MsSpike(V3(12.6f - i, 0f, z + 13f), V3(8f - i * 2f, (i - 1) * 2.4f, z + 19f - i), 1.2f, i == 0 ? PhxCore : PhxOrange, 5);
            for (int k = -1; k <= 1; k++)
            {
                Vector3 last = V3(-9f, k * 1.6f, z);
                for (int i = 1; i <= 5; i++)
                {
                    float u = i / 5f;
                    Vector3 at = V3(-9f - u * (k == 0 ? 46f : 38f), k * u * 15f + Mathf.Sin(age * 8f - i * 1.3f + k * 1.3f) * 5f * u, z - u * 9f + Mathf.Sin(age * 6f - i) * 1.6f);
                    MsLimb(last, at, Mathf.Lerp(3f, 1f, u - 0.2f), Mathf.Lerp(3f, 1f, u), u < 0.35f ? PhxGold : u < 0.7f ? PhxOrange : PhxRed, 6);
                    last = at;
                }
                MsBlob(last.x, last.y, last.z, 3f, 3f, 1.6f, PhxRed); m3Bias = 1f; MsGlow(last.x, last.y, last.z + 0.8f, 1.5f, 1.5f, 1f, PhxGold); m3Bias = 0f;
            }
        }

        void MsWyvern(Minion m, float t)
        {
            bool diving = m.Wind == 2f, breathing = m.Wind == 1f;
            float flap = Mathf.Sin(t * (diving ? 30f : 11f) + m.Id), z = diving ? 16f : 30f - flap * 1.6f;
            msGloss = 0.5f;
            MsBlob(0f, 0f, z, 15f, 6.8f, 6.2f, WyvBody);
            m3Bias = 1f; MsBlob(1f, 0f, z - 2.4f, 12f, 5f, 4.4f, WyvBelly); m3Bias = 0f;
            Vector3 last = V3(-11f, 0f, z);
            for (int i = 1; i <= 6; i++)
            {
                Vector3 at = V3(-11f - i * 8f, Mathf.Sin(t * 4.5f - i * 0.95f + m.Id) * (1.5f + i * 1.7f), z - i * 0.9f);
                MsLimb(last, at, 4.4f - (i - 1) * 0.55f, 4.4f - i * 0.55f, i % 2 == 0 ? WyvBody : WyvBody.Mix(WyvDark, 0.25f), 8);
                last = at;
            }
            MsSpike(last, last + V3(-9f, 0f, 0f), 3.4f, WyvGold, 4);
            MsSpike(last + V3(-2f, 0f, 0f), last + V3(-2f, 6f, 0f), 1.8f, WyvGold, 4); MsSpike(last + V3(-2f, 0f, 0f), last + V3(-2f, -6f, 0f), 1.8f, WyvGold, 4);
            m3Bias = 1.6f;
            for (int i = -3; i <= 3; i++)
                MsSpike(V3(i * 4f, 0f, z + 5f), V3(i * 4f - 2.4f, 0f, z + 9.4f - Mathf.Abs(i) * 0.6f), 1.5f, WyvGold, 5);
            m3Bias = 0f;
            Vector3 neck = V3(20f, 0f, z + (diving ? 1f : 7f));
            MsLimb(V3(11f, 0f, z + 1.4f), neck, 5f, 3.6f, WyvBody, 9);
            MsPart(neck + V3(3f, 0f, 1f), breathing ? -0.05f : 0.12f);
            MsBlob(0f, 0f, 0f, 5.6f, 4.6f, 4f, WyvBody);
            MsLimb(V3(3f, 0f, 0.4f), V3(12f, 0f, -0.6f), 3.4f, 1.9f, WyvBelly, 8);
            for (int s = -1; s <= 1; s += 2)
            {
                MsLimb(V3(-1.6f, s * 2.8f, 2.6f), V3(-8f, s * 5.4f, 5f), 1.4f, 1.1f, WyvGold, 6); MsSpike(V3(-8f, s * 5.4f, 5f), V3(-13f, s * 8.6f, 9f), 1.1f, WyvGold, 6);
                m3Bias = 2f; MsGlow(4f, s * 3.2f, 2f, 1f, 1f, 0.9f, breathing ? WyvHot : WyvGold); m3Bias = 0f;
            }
            MsPart(neck + V3(4f, 0f, -1.4f), breathing ? 0.6f : 0.16f);
            MsLimb(V3(0f, 0f, 0f), V3(9.6f, 0f, 0f), 2.4f, 1.3f, WyvBody.Mix(WyvDark, 0.3f), 7);
            MsWhole();
            if (breathing)
                MsGlow(neck.x + 16f, 0f, neck.z, 5f, 3.6f, 3.6f, WyvHot.WithAlpha(0.7f + 0.2f * Mathf.Sin(t * 40f)));
            for (int s = -1; s <= 1; s += 2)
            {
                MsBatWing(V3(4f, s * 4.4f, z + 2.6f), s, 42f, diving ? -0.3f + flap * 0.15f : flap * 0.8f, WyvMembrane.Mix(WyvBody, 0.35f), WyvDark.Mix(WyvBody, 0.5f));
                Vector3 hip = V3(-6f, s * 4.4f, z - 3f), foot = V3(-11f, s * 6f, z - 10f);
                MsLimb(hip, foot, 2.6f, 1.5f, WyvBody, 7);
                for (int k = -1; k <= 1; k++)
                    MsSpike(foot, foot + V3(3.4f, k * 1.8f, -2.4f), 0.8f, WyvGold, 4);
            }
        }

        // --- Bees -------------------------------------------------------------------------------------------------------

        /// A fat little bee, `k` its size: banded, furred at the collar, two pairs of wings a blur.
        void MsBeelet(Rgba gold, Rgba dark, float k, int id, float t)
        {
            float z = 17f + Mathf.Sin(t * 6f + id) * 1.2f, beat = Mathf.Sin(t * 60f + id);
            dark = dark.WithAlpha(1f);
            msGloss = 0.35f;
            for (int i = 0; i < 4; i++)
                MsBlob((-1.6f - i * 2.5f) * k, 0f, z - i * i * 0.2f, 2.3f * k, (5f - i * i * 0.36f) * k, (4.8f - i * i * 0.34f) * k, i % 2 == 0 ? gold : dark);
            MsSpike(V3(-10f * k, 0f, z - 2f), V3(-14.4f * k, 0f, z - 3.6f), 1.2f * k, dark, 5);
            msGloss = 0.05f;
            MsBlob(2f * k, 0f, z + 0.4f, 4f * k, 4.2f * k, 4f * k, gold.Mix(MWhite, 0.35f));
            msGloss = 0.6f;
            MsBlob(6f * k, 0f, z, 3f * k, 3.2f * k, 3f * k, dark);
            for (int s = -1; s <= 1; s += 2)
            {
                m3Bias = 1f; MsBlob(7.6f * k, s * 1.8f * k, z + 0.6f, 1.3f * k, 1.4f * k, 1.6f * k, MWhite.Mix(gold, 0.2f)); m3Bias = 0f;
                MsLimb(V3(7f * k, s * k, z + 2.4f * k), V3(10.4f * k, s * 2.8f * k, z + 5f * k), 0.35f, 0.35f, dark, 4);
                for (int w = 0; w < 2; w++)
                {
                    float up = 0.5f + beat * 0.35f - w * 0.15f, len = (w == 0 ? 10f : 7f) * k;
                    Vector3 o = V3(-0.25f - w * 0.35f, s * Mathf.Cos(up), Mathf.Sin(up)), root = V3((1.6f - w * 2f) * k, s * 1.6f * k, z + 3.4f * k);
                    MsE(root, root); MsE(root + o * len * 0.5f - V3(1.7f * k, 0f, 0f), root + o * len * 0.5f + V3(1.7f * k, 0f, 0f)); MsE(root + o * len * 0.85f - V3(1.8f * k, 0f, 0f), root + o * len * 0.85f + V3(1.6f * k, 0f, 0f)); MsE(root + o * len, root + o * len);
                    MsSheet(new Rgba(0.9f, 0.98f, 1f, 0.6f));
                }
            }
        }

        /// The Bumble Bot: gold plates banded dark with cyan seams, a steel thorax with a lit core, a helmet and visor, a cannon under the chin.
        void MsBumbler(Minion m, float t)
        {
            float dive = m.Wind == 2f ? 1f : 0f, held = m.Wind == 1f ? 1f : 0f, z = 26f - 8f * dive + Mathf.Sin(t * 5f + m.Id) * 2.5f * (1f - dive), beat = Mathf.Sin(t * (held > 0f ? 70f : 48f) + m.Id);
            msGloss = 0.9f;
            MsPart(V3(0f, 0f, z), dive * 0.35f);
            for (int i = 0; i < 6; i++)
            {
                float u = (i + 0.5f) / 6f;
                MsBlob(-3f - i * 3.4f, 0f, -i * i * 0.14f, 2.5f, 10.4f * Mathf.Sin(Mathf.PI * (0.3f + 0.6f * u)), 9.6f * Mathf.Sin(Mathf.PI * (0.3f + 0.6f * u)), i % 2 == 0 ? BumPlate : BumDark);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                m3Bias = 1.5f; MsVein(V3(-3f, s * 6f, 7f), V3(-16f, s * 5f, 4f), 0.6f, EngCyan); m3Bias = 0f;
            }
            MsLimb(V3(-22f, 0f, -4f), V3(-26f, 0f, -5f), 2.6f, 1.6f, EngIron, 7); MsSpike(V3(-26f, 0f, -5f), V3(-33f, 0f, -6.6f), 1.6f, EngSteel, 6);
            MsBox(4f, 0f, 0f, 5.4f, 7f, 6f, 2f, EngIron);
            m3Bias = 1.5f;
            MsGlow(4f, 0f, 6.2f, 3f, 3f, 1f, EngCyan.Mix(Rgba.White, 0.25f + 0.25f * beat));
            m3Bias = 0f;
            MsBlob(13f, 0f, 1f, 7.2f, 7f, 6.6f, BumDark);
            m3Bias = 1.5f;
            MsGlow(16f, 0f, 1.8f, 4.6f, 5.4f, 2f, EngCyan);
            m3Bias = 0f;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 tip = V3(21f, s * 6f, 11f);
                MsLimb(V3(14f, s * 2.6f, 6.4f), tip, 0.7f, 0.6f, EngIron, 5);
                MsGlow(tip.x, tip.y, tip.z, 1.5f, 1.5f, 1.5f, held > 0f && Mathf.Sin(t * 20f) > 0f ? Rgba.White : BumShine);
                for (int n = 0; n < 3; n++)
                    MsArm(V3(6f - n * 3f, s * 5f, -4f), V3(4f - n * 5f, s * 9f, -12f), V3(0.2f, s * 1f, 0.6f), 11f, 1f, 0.8f, 0.5f, EngIron, BumDark);
                for (int w = 0; w < 2; w++)
                {
                    float up = 0.4f + beat * 0.3f - w * 0.12f, len = w == 0 ? 24f : 17f;
                    Vector3 o = V3(-0.2f - w * 0.45f, s * Mathf.Cos(up), Mathf.Sin(up)), root = V3(2f - w * 4f, s * 4f, 6f);
                    MsE(root, root); MsE(root + o * len * 0.45f - V3(3.6f, 0f, 0f), root + o * len * 0.45f + V3(3f, 0f, 0f)); MsE(root + o * len * 0.85f - V3(4f, 0f, 0f), root + o * len * 0.85f + V3(2.4f, 0f, 0f)); MsE(root + o * len, root + o * len);
                    MsSheet(new Rgba(0.7f, 0.9f, 1f, 0.45f));
                    m3Bias = 0.5f; MsVein(root, root + o * len * 0.9f, 0.5f, EngCyan); m3Bias = 0f;
                }
            }
            MsLimb(V3(12f, 0f, -5.4f), V3(22f, 0f, -5.4f), 2.2f, 1.8f, EngSteel, 8);
            MsGlow(22.6f, 0f, -5.4f, 1.6f + 1.6f * held, 1.6f + held, 1.6f + held, EngCyan.Mix(Rgba.White, 0.5f * held));
            MsWhole();
        }

        // --- Rooted and buried --------------------------------------------------------------------------------------------

        /// A spot of the arena in the figure's frame.
        Vector3 MsTo(V2 at, float z)
        {
            V2 d = at - mO;
            return V3((d.X * mDir.X + d.Y * mDir.Y) / mU, (d.X * mSide.X + d.Y * mSide.Y) / mU, z);
        }

        void MsHydra(Minion m, float t)
        {
            float age = m.Duration > 0f ? m.Duration - m.T : 1f, k = Mathf.Min(MathX.Clamp01(age / 0.5f), m.T >= 0f ? MathX.Clamp01(m.T / 0.5f) : 1f);
            int heads = Game.HydraHeads(m);
            msGloss = 0.5f;
            MsO(0f, 0f, 27f * k, 27f * k); MsO(0f, 7f * k, 25f * k, 25f * k); MsO(0f, 15f * k, 17f * k, 17f * k); MsO(0f, 20f * k, 8f * k, 8f * k); MsLathe(HydraDark, 18, 0, 0.05f);
            m3Bias = 1f;
            for (int i = 0; i < 9; i++)                                                                                                  // scales over the coil
            {
                Vector3 p = MsRound(i * MathX.Tau / 9f, 20f * k, 13f * k);
                MsBlob(p.x, p.y, p.z, 5f * k, 5f * k, 3.4f * k, HydraMid);
            }
            m3Bias = 0f;
            for (int i = 0; i < heads; i++)
            {
                var tg = Game.HydraTarget(game.Enemies.Values, m, i);
                float a = tg != null ? (tg.Pos - m.Pos).Angle : MathX.Pi / 2f + (i - (heads - 1) / 2f) * 0.8f + Mathf.Sin(t * 1.3f + i) * 0.2f, len = (50f + 4f * Mathf.Sin(t * 3f + i * 2f)) * k;
                V2 w = V2.FromAngle(a);
                Vector3 d = V3(w.X * mDir.X + w.Y * mDir.Y, w.X * mSide.X + w.Y * mSide.Y, 0f), q = Vector3.Cross(Vector3.forward, d);
                float hz = (44f + 3f * Mathf.Sin(t * 2.4f + i * 1.9f)) * k, bend = 9f * Mathf.Sin(t * 2f + i) * k;
                Vector3 last = d * 8f * k + V3(0f, 0f, 10f * k);
                for (int s = 1; s <= 6; s++)
                {
                    float f = s / 6f;
                    Vector3 p = d * (8f + (len - 8f) * f * f * 0.9f + 4f * f) * k + q * bend * Mathf.Sin(f * 3.1f) + V3(0f, 0f, 10f * k + (hz - 10f * k) * Mathf.Sin(f * 1.9f) / 0.95f);
                    MsLimb(last, p, (7.6f - (s - 1) * 0.55f) * k, (7.6f - s * 0.55f) * k, s % 2 == 0 ? HydraMid : HydraDark, 9);
                    if (msSeg >= 0.8f)
                        MsSpike(p + V3(0f, 0f, 3f * k), p - d * 3f * k + V3(0f, 0f, 9f * k), 1.8f * k, HydraLight, 5);
                    last = p;
                }
                float jaw = 0.18f + 0.22f * Mathf.Max(0f, Mathf.Sin(t * 5f + i * 1.7f));
                Vector3 up = V3(0f, 0f, 1f);
                MsBlob(last + d * 3f * k, d, q, up, 9f * k, 7f * k, 6f * k, HydraMid);
                MsLimb(last + d * 7f * k + up * 1.4f * k, last + d * 18f * k + up * (1f + jaw * 9f) * k, 4.4f * k, 2.6f * k, HydraLight, 8);
                MsLimb(last + d * 6f * k - up * 2.4f * k, last + d * 16f * k - up * (3f + jaw * 14f) * k, 3.4f * k, 2f * k, HydraMid, 8);
                for (int s = -1; s <= 1; s += 2)
                {
                    MsSpike(last + d * 16f * k + q * (s * 1.7f * k) + up * jaw * 8f * k, last + d * 16.6f * k + q * (s * 1.7f * k) - up * (5f - jaw * 5f) * k, 0.9f * k, MBone, 5);
                    MsSpike(last - d * 2f * k + q * (s * 4f * k) + up * 4f * k, last - d * 9f * k + q * (s * 7f * k) + up * 10f * k, 1.8f * k, HydraLight, 6);
                    m3Bias = 2f;
                    Vector3 e = last + d * 8f * k + q * (s * 4.6f * k) + up * 4f * k;
                    MsGlow(e.x, e.y, e.z, 1.6f * k, 1.6f * k, 1.6f * k, HydraEye);
                    m3Bias = 0f;
                }
            }
        }

        void MsOctopus(Minion m, float t)
        {
            float z = 30f + 3f * Mathf.Sin(t * 2.4f + m.Id);
            msGloss = 0.6f;
            for (int i = 0; i < Game.OctoArms; i++)
            {
                float a = m.Aim - OctoArmAngle(m, i, t), k = octoStrike[i];
                Vector3 d = V3(Mathf.Cos(a), Mathf.Sin(a), 0f), q = Vector3.Cross(Vector3.forward, d), root = d * 8f + V3(0f, 0f, z - 8f);
                float wave = Mathf.Sin(t * 2.2f + i * 1.7f);
                Vector3 idle = d * (26f + 3f * Mathf.Sin(t * 3f + i)) + q * wave * 7f + V3(0f, 0f, z - 22f + 3f * wave), tip = k > 0f ? Vector3.Lerp(idle, MsTo(octoGoal[i], 10f), k) : idle;
                Vector3 last = root;
                int n = msSeg < 0.8f ? 3 : 5;
                for (int s = 1; s <= n; s++)
                {
                    float f = s / (float)n;
                    Vector3 p = Vector3.Lerp(root, tip, f) + q * Mathf.Sin(f * 5f + t * 3f + i) * 3f * (1f - k) + V3(0f, 0f, Mathf.Sin(f * 3.1f) * (k > 0f ? 9f : -4f));
                    float r0 = Mathf.Lerp(3.9f, 1.1f, f - 1f / n), r1 = Mathf.Lerp(3.9f, 1.1f, f);
                    MsLimb(last, p, r0, r1, OctoArm, 8);
                    m3Bias = 0.6f; MsBlob(p.x, p.y, p.z - r1 * 0.8f, r1 * 0.55f, r1 * 0.55f, r1 * 0.4f, OctoSucker); m3Bias = 0f;
                    last = p;
                }
            }
            MsBlob(0f, 0f, z - 7f, 13f, 14f, 7f, OctoBody);
            MsBlob(V3(-4f, 0f, z + 7f), V3(0.94f, 0f, -0.34f), Vector3.up, V3(0.34f, 0f, 0.94f), 14f, 14f, 17f, OctoArm);
            m3Bias = 1f;
            MsBlob(-6f, 0f, z + 16f, 10f, 10.6f, 9f, OctoArm.Mix(OctoPale, 0.4f));
            m3Bias = 2f;
            MsBlob(-3f, 6f, z + 21f, 2f, 2f, 1.6f, OctoBody); MsBlob(-8f, -5f, z + 23.6f, 1.8f, 1.8f, 1.2f, OctoBody); MsBlob(1.5f, -6f, z + 17.4f, 1.6f, 1.5f, 1.6f, OctoBody);
            for (int s = -1; s <= 1; s += 2)
            {
                MsBlob(8.6f, s * 6f, z + 2f, 3.8f, 4.2f, 4.8f, MWhite);
                m3Bias = 3f; MsBlob(11.4f, s * 5.6f, z + 1.6f, 1.8f, 2.2f, 2.9f, new Rgba(0.14f, 0.07f, 0.23f)); m3Bias = 4f; MsGlow(13f, s * 5f, z + 2.8f, 0.5f, 0.7f, 0.8f, MWhite);
                m3Bias = 2f;
            }
            m3Bias = 0f;
        }

        void MsTreant(Minion m, float t)
        {
            bool dazed = m.Def.BlockRadius > 0f && m.GuardFrac <= 0f;
            float dim = dazed ? 0.4f : 0f, sway = dazed ? 0f : Mathf.Sin(t * 1.4f) * 1f;
            Rgba bark = RootBark.Darkened(dim), hi = RootBarkHi.Darkened(dim), leaf = new Rgba(0.2f, 0.5f, 0.28f).Darkened(dim), light = leaf.Mix(new Rgba(0.45f, 0.8f, 0.4f), 0.45f);
            msGloss = 0.05f;
            for (int k = 0; k < 7; k++)                                                                                                    // roots gripping the floor
            {
                float a = MathX.Tau * k / 7f + 0.3f + Mathf.Sin(t * 1.4f + k * 1.9f) * (dazed ? 0.02f : 0.07f);
                Vector3 p0 = MsRound(a, 11f, 7f), p1 = MsRound(a + 0.12f, 24f, 3f), p2 = MsRound(a, 34f, 0.6f);
                MsLimb(p0, p1, 5f, 3.2f, bark, 7); MsLimb(p1, p2, 3.2f, 1f, bark, 7);
                MsSpike(p2, p2 + MsRound(a + 0.5f, 5f, 0.4f), 0.9f, RootThorn, 4);
            }
            MsO(0f, 0f, 20f, 20f); MsO(0f, 7f, 14f, 14f); MsO(0f, 18f, 12f, 12.6f); MsO(0f, 32f, 13f, 14f); MsO(sway, 42f, 10f, 11f); MsLathe(bark, 16, 0, 0.1f);
            m3Bias = 1f;
            for (int k = 0; k < 5; k++)                                                                                                      // ridges in the bark
                MsLimb(MsRound(k * 0.9f + 1.35f, 12.6f, 9f), MsRound(k * 0.9f + 1.45f, 13f, 31f), 1.3f, 0.9f, hi, 5);
            m3Bias = 2f;
            for (int s = -1; s <= 1; s += 2)
            {
                MsBlob(12f, s * 5f, 27f, 2.4f, 3.6f, 3f, RootKnot);
                m3Bias = 3f; MsGlow(13.8f, s * 5f, 26.8f, 1.2f, 1.9f, 1.4f, Rgba.Gold.Darkened(dim)); m3Bias = 2f;
                MsLimb(V3(12.6f, s * 1.6f, 31f), V3(12f, s * 8.6f, 33.4f), 1.6f, 1f, hi, 5);
            }
            MsBlob(12.8f, 0f, 18.6f, 1.8f, 5f, 1.8f, RootKnot);
            m3Bias = 0f;
            for (int s = -1; s <= 1; s += 2)                                                                                                   // branches for arms
            {
                Vector3 e = V3(8f, s * 24f, 26f + sway * s), h = V3(20f, s * 23f, 16f + sway * 2f * s);
                MsLimb(V3(0f, s * 11f, 32f), e, 4f, 3f, bark, 7); MsLimb(e, h, 3f, 2.2f, bark, 7);
                for (int k = -1; k <= 1; k++)
                    MsSpike(h, h + V3(7f, k * 3.4f, -3f), 1.2f, hi, 5);
                MsBlob(6f, s * 24f, 29.6f + sway * s, 5f, 5f, 3.6f, light);
            }
            for (int k = 0; k < 6; k++)                                                                                                        // the crown
            {
                Vector3 p = MsRound(k * 1.047f + 0.5f, 11.4f, 47f + (k % 2) * 4f + Mathf.Sin(t * 1.6f + k) * 0.8f);
                MsBlob(p.x + sway, p.y, p.z, 10.6f, 10.6f, 9f, k % 2 == 0 ? leaf : leaf.Mix(light, 0.45f));
            }
            MsBlob(sway, 0f, 58f, 12f, 12f, 9.4f, light);
        }

        void MsBurrower(Minion m, float t)
        {
            float age = m.Duration > 0f ? m.Duration - m.T : 1f, runEnd = Game.BurrowerSurface + Game.BurrowerRun, rel = age - Game.BurrowerTelegraph, seed = m.Id * 3.7f, sc = 0f;
            if (age >= Game.BurrowerSurface)
                sc = Mathf.Min(Mathf.Clamp01((age - Game.BurrowerSurface) / 0.2f), age < runEnd ? 1f : Mathf.Clamp01(1f - (Game.BurrowerSink - m.T) / 0.5f));
            msGloss = 0.04f;
            for (int i = 0; i < 9 && sc > 0.01f; i++)                                                                                             // the soil heaped over it as it tunnels
            {
                float x = 20f - (i / 3) * 17f, y = (i % 3 - 1) * 10f, h = (1f - Mathf.Abs(i % 3 - 1) * 0.35f) * (13f - (i / 3) * 2.4f) * sc;
                MsRock(V3(x + TH(seed + i) * 5f, y + TH(seed + i + 9f) * 4f, h * 0.45f), 12f * sc, 9.4f * sc, h, i + 3, i % 2 == 0 ? BurrowMid : BurrowDark.Mix(BurrowMid, 0.4f));
            }
            float u = rel >= 0f && rel < 0.6f ? rel < 0.3f ? TEase(rel / 0.3f) : rel < 0.35f ? 1f : 1f - TEase((rel - 0.35f) / 0.25f) : 0f;
            if (u <= 0.02f)
            {
                for (int s = -1; s <= 1 && sc > 0.5f; s += 2)                                                                                         // its claws breaking the surface ahead
                    for (int k = 0; k < 3; k++)
                        MsSpike(V3(22f, s * (9f + k * 3f), 3f), V3(33f - k * 2f, s * (8f + k * 4f), 6f + 3f * Mathf.Sin(t * 14f + s + k * 0.4f)), 1.6f, MBone, 5);
                return;
            }
            float top = 46f * u;                                                                                                                      // the breach: it rears up out of the hole
            msGloss = 0.2f;
            MsO(0f, 0f, 19f, 19f); MsO(0f, top * 0.4f, 17f, 17f); MsO(5f, top * 0.8f, 14f, 14f); MsO(9f, top, 8f, 9f); MsLathe(BurrowMid, 16, 0, 0.05f);
            m3Bias = 1f;
            for (int i = 1; i < 4; i++)
            {
                MsO(i * 1.4f, top * (0.2f * i) - 1.4f, 18.6f - i, 18.6f - i); MsO(i * 1.4f, top * (0.2f * i) + 1.4f, 18.4f - i, 18.4f - i); MsLathe(BurrowLight, 16);
            }
            m3Bias = 2f;
            Vector3 mouth = V3(17f, 0f, top * 0.9f);
            MsBlob(mouth.x, 0f, mouth.z, 5f, 9f, 9f, BurrowScar);
            for (int k = 0; k < 8; k++)
            {
                Vector3 p = mouth + MsArcYZ(k * MathX.Tau / 8f, 8f);
                MsSpike(p, p + V3(9f, 0f, 0f) - MsArcYZ(k * MathX.Tau / 8f, 4f) * u, 1.8f, MBone, 5);
            }
            m3Bias = 0f;
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 3; k++)
                    MsSpike(V3(10f, s * 15f, top * 0.55f + k * 2f), V3(24f - k * 2f, s * (17f + k * 3f), top * 0.4f + k * 4f), 2f, MBone, 5);
        }

        void MsTunneller(Minion m, float t)
        {
            float up = m.Wind, top = 34f * up;
            if (up <= 0.02f)
                return;
            Rgba flesh = DevourFlesh(0), deep = flesh.Mix(LarderBlood, 0.4f);
            msGloss = 0.5f;
            Vector3 last = V3(-7f, 0f, -4f);
            for (int k = 1; k <= 5; k++)
            {
                float f = k / 5f;
                Vector3 p = V3(-7f + 11f * f * f, Mathf.Sin(t * 8f - k * 0.8f + m.Id) * 2f * f, -4f + (top + 4f) * Mathf.Sin(f * 1.571f));
                MsLimb(last, p, 9.6f - k * 0.2f, 9.4f - k * 0.2f, k % 2 == 0 ? flesh : deep, 11);
                last = p;
            }
            msGloss = 0.05f;
            for (int k = 0; k < 7; k++)
                MsRock(MsRound(k * 0.9f + m.Id, 15f, 1.6f), 5f, 5f, 3.6f, k + 5, DirtBrown);
            MsMouth(last + V3(5f, 0f, 2f), 12.5f, 0.35f + 0.5f * up * Mathf.Abs(Mathf.Sin(t * 9f + m.Id)), flesh, 0f);
        }
    }
}
