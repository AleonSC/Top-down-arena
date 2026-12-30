using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Enemies as sculpted figures in the camera views (Docs/Models3D.md), built with the kit in Sculpt.cs: the table of them, how one is
    /// placed and drawn, and the parts they share (legs, robes, hoods). The figures: here the Grunt, Brute and Acolyte; the rest a
    /// file per faction (Sculpted*.cs). Each walks, winds up and strikes from the same state as its top-down look, and its weapon
    /// reaches exactly as far. Top-down and first person are never touched.
    /// In units of r / MsUnits: x along its facing, y to its right, z up; a person stands about 50 tall.
    public partial class ArenaApp
    {
        const float MsUnits = 23f;
        bool msOn = true;  // (false: the enemies as before; the preview's SCULPT=-1)

        static Vector3 V3(float x, float y, float z) => new Vector3(x, y, z);

        sealed class MsLook
        {
            public System.Action<Enemy, Rgba, float> Draw;           // (its colour, the time)
            public System.Action<Enemy, V2, float, float> Tells;     // what its top-down look shows round it as a warning, on the floor
            public System.Func<Enemy, float, float> Face;                   // which way it stands, if not as it faces
            public float Top;                                        // how tall it stands: what's drawn next lies up there
        }
        MsLook[] msLooks;  // (by id)

        void MsAdd(System.Action<Enemy, Rgba, float> draw, float top, System.Action<Enemy, V2, float, float> tells, params EnemyType[] types)
        {
            foreach (var type in types)
                msLooks[(int)type] = new MsLook { Draw = draw, Top = top, Tells = tells };
        }

        MsLook MsLookOf(EnemyType type)
        {
            if (msLooks == null)
            {
                msLooks = new MsLook[Defs.Enemies.Length];
                MsAdd(MsGrunt, 52f, null, EnemyType.Grunt);
                MsAdd(MsBrute, 46f, null, EnemyType.Brute);
                MsAdd(MsAcolyte, 52f, null, EnemyType.Acolyte);
                MsAdd(MsCourt, 52f, MsCourtTells, EnemyType.Fencer, EnemyType.BladeDancer, EnemyType.Parrier, EnemyType.Second, EnemyType.Marshal, EnemyType.Gallant, EnemyType.Harlequin, EnemyType.Mummer, EnemyType.MummerCopy);
                MsAdd(MsInsect, 40f, null, EnemyType.Worker, EnemyType.Soldier, EnemyType.CombShield, EnemyType.HoneyLobber, EnemyType.Needler, EnemyType.Bumble, EnemyType.Hornet);
                MsAdd(MsInsect, 28f, null, EnemyType.Stinger);
                MsAdd(MsShambler, 46f, null, EnemyType.Shambler);
                MsAdd(MsRunner, 44f, null, EnemyType.Runner);
                MsAdd(MsCrawler, 24f, null, EnemyType.Crawler);
                MsAdd(MsBloater, 44f, null, EnemyType.Bloater);
                MsAdd(MsSpitter, 46f, null, EnemyType.Spitter);
                MsAdd(MsShrieker, 52f, null, EnemyType.Shrieker);
                MsAdd(MsMender, 50f, null, EnemyType.Mender);
                MsAdd(MsGraveCaller, 54f, null, EnemyType.GraveCaller);
                MsAdd(MsRubble, 36f, null, EnemyType.Rubble);
                MsAdd(MsQuarryman, 52f, MsQuarryTells, EnemyType.Quarryman);
                MsAdd(MsSlabBearer, 52f, null, EnemyType.SlabBearer);
                MsAdd(MsDriller, 52f, null, EnemyType.Driller);
                MsAdd(MsStomper, 50f, null, EnemyType.Stomper);
                MsAdd(MsRockHurler, 50f, null, EnemyType.RockHurler);
                MsAdd(MsGeomancer, 52f, MsQuarryTells, EnemyType.Geomancer);
                MsAdd(MsCinderPriest, 52f, null, EnemyType.CinderPriest);
                MsAdd(MsGnawling, 36f, null, EnemyType.Gnawling);
                MsAdd(MsGulper, 46f, null, EnemyType.Gulper);
                MsAdd(MsBileSpitter, 46f, null, EnemyType.BileSpitter);
                MsAdd(MsGutworm, 38f, null, EnemyType.Gutworm);
                MsAdd(MsButcher, 52f, null, EnemyType.Butcher);
                MsAdd(MsCarcassBearer, 52f, null, EnemyType.CarcassBearer);
                MsAdd(MsHookThrower, 52f, null, EnemyType.HookThrower);
                MsAdd(MsMawPriest, 52f, null, EnemyType.MawPriest);
                MsAdd(MsDustDevil, 50f, null, EnemyType.DustDevil);
                MsAdd(MsSquallGunner, 52f, null, EnemyType.SquallGunner);
                MsAdd(MsGrounder, 52f, null, EnemyType.Grounder);
                MsAdd(MsPylon, 60f, null, EnemyType.Pylon);
                MsAdd(MsLineman, 52f, null, EnemyType.Lineman);
                MsAdd(MsThunderhead, 50f, null, EnemyType.Thunderhead);
                MsAdd(MsStormcaller, 52f, null, EnemyType.Stormcaller);
                MsAdd(MsDebris, 38f, null, EnemyType.Debris);
                MsAdd(MsVoidAcolyte, 52f, null, EnemyType.VoidAcolyte);
                MsAdd(MsPulsar, 48f, null, EnemyType.Pulsar);
                MsAdd(MsGraviton, 50f, null, EnemyType.Graviton);
                MsAdd(MsSmallWell, 36f, MsInfallTells, EnemyType.SmallWell);
                MsAdd(MsOrbiter, 44f, MsInfallTells, EnemyType.Orbiter);
                MsAdd(MsCollapsar, 50f, null, EnemyType.Collapsar);
                MsAdd(MsLens, 52f, MsInfallTells, EnemyType.Lens);
                MsAdd(MsWhiteDwarf, 46f, MsInfallTells, EnemyType.WhiteDwarf);
                MsAdd(MsImplosion, 34f, MsInfallTells, EnemyType.Implosion);
                MsAdd(MsEmber, 46f, null, EnemyType.Ember);
                MsAdd(MsCoronaPriest, 58f, null, EnemyType.CoronaPriest);
                MsAdd(MsHeliograph, 52f, null, EnemyType.Heliograph);
                MsAdd(MsMoonward, 54f, MsPenumbralTells, EnemyType.Moonward);
                MsAdd(MsGnomon, 50f, null, EnemyType.Gnomon);
                MsAdd(MsDuskLobber, 52f, null, EnemyType.DuskLobber);
                MsAdd(MsSickle, 52f, null, EnemyType.Sickle);
                MsAdd(MsNova, 44f, MsPenumbralTells, EnemyType.Nova);
                MsAdd(MsWisp, 46f, null, EnemyType.Wisp);
                MsAdd(MsBoundWraith, 56f, null, EnemyType.BoundWraith);
                MsAdd(MsScytheWraith, 56f, MsCultTells, EnemyType.ScytheWraith);
                MsAdd(MsLamplighter, 56f, null, EnemyType.Lamplighter);
                MsAdd(MsMourner, 52f, null, EnemyType.Mourner);
                MsAdd(MsGravedigger, 52f, null, EnemyType.Gravedigger);
                MsAdd(MsShade, 56f, null, EnemyType.Shade);
                MsAdd(MsSniper, 52f, null, EnemyType.Sniper);
                MsAdd(MsSpinner, 42f, null, EnemyType.Spinner);
                MsAdd(MsMortar, 50f, null, EnemyType.Mortar);
                MsAdd(MsShielder, 52f, null, EnemyType.Shielder);
                MsAdd(MsLunger, 40f, null, EnemyType.Lunger);
                MsAdd(MsSwarmer, 42f, null, EnemyType.Swarmer);
                MsAdd(MsGuard, 54f, null, EnemyType.Guard);
                MsAdd(MsRiotShield, 52f, null, EnemyType.RiotShield);
                MsAdd(MsGrenadier, 52f, null, EnemyType.GasGrenadier);
                MsAdd(MsTaserGuard, 54f, null, EnemyType.TaserGuard);
                MsAdd(MsSecurity, 54f, MsPrisonTells, EnemyType.SecurityGuard);
                MsAdd(MsTurnkey, 54f, MsPrisonTells, EnemyType.Turnkey);
                MsAdd(MsRioter, 50f, MsPrisonTells, EnemyType.Rioter);
                MsAdd(MsShiv, 50f, null, EnemyType.Shiv);
                MsAdd(MsThug, 50f, null, EnemyType.Thug);
                MsAdd(MsCaptain, 66f, null, EnemyType.RiotCaptain);
                MsAdd(MsColossus, 58f, null, EnemyType.Colossus);
                msLooks[(int)EnemyType.Colossus].Face = ColFacing;
                MsAdd(MsQueen, 44f, null, EnemyType.HiveQueen);
                msLooks[(int)EnemyType.HiveQueen].Face = MsQueenFacing;
                MsAdd(MsDevourer, 48f, null, EnemyType.Devourer);
                msLooks[(int)EnemyType.Devourer].Face = DevourFaces;
                MsAdd(MsWarden, 58f, WardenFloorFx, EnemyType.Warden);
                msLooks[(int)EnemyType.Warden].Face = WardenFacing;
                MsAdd(MsHerald, 58f, null, EnemyType.StormHerald);
                msLooks[(int)EnemyType.StormHerald].Face = HeraldFaces;
                MsAdd(MsTwin, 56f, null, EnemyType.ReaperOfDusk, EnemyType.ReaperOfDawn);
                msLooks[(int)EnemyType.ReaperOfDusk].Face = msLooks[(int)EnemyType.ReaperOfDawn].Face = ReaperFacing;
                MsAdd(MsDual, 58f, null, EnemyType.DualReaper);
                msLooks[(int)EnemyType.DualReaper].Face = ReaperFacing;
                MsAdd(MsLich, 60f, null, EnemyType.Lich);
                msLooks[(int)EnemyType.Lich].Face = LichFaces;
                MsAdd(MsPhylactery, 46f, null, EnemyType.Phylactery);
                MsAdd(MsMaestro, 52f, MsMaestroTells, EnemyType.Duelist, EnemyType.Decoy);
                msLooks[(int)EnemyType.Duelist].Face = msLooks[(int)EnemyType.Decoy].Face = DuelFacing;
                MsAdd(MsSingularity, 50f, null, EnemyType.Singularity);
                msLooks[(int)EnemyType.Singularity].Face = SingFacing;
                MsAdd(MsSingSmall, 46f, null, EnemyType.SingularityShard, EnemyType.GravityWell, EnemyType.CageWell);
                MsAdd(MsEclipse, 54f, null, EnemyType.Eclipse);
                MsAdd(MsGatekeeper, 52f, MsGateTells, EnemyType.Gatekeeper);
                MsAdd(MsCamera, 56f, MsCameraTells, EnemyType.SecurityCamera);  // (the rest: SculptedFixtures.cs)
                MsAdd(MsEgg, 50f, MsEggTells, EnemyType.HiveEgg);
                msLooks[(int)EnemyType.HiveEgg].Face = (e, t) => EggFacing(e);
                MsAdd(MsHiveDrone, 40f, null, EnemyType.Shard);  // (the Hive Queen's: IsHiveDrone, QueenKinBlender.cs)
                MsAdd(MsPillar, 94f, null, EnemyType.ReaperPillar);
                MsAdd(MsMeat, 34f, null, EnemyType.Morsel);
                MsAdd(MsBallBolt, 54f, null, EnemyType.BallLightning);
                MsAdd(MsBomber, 40f, MsBomberTells, EnemyType.HiveBomber);
            }
            return msLooks[(int)type];
        }

        /// Whether the figure itself holds what DrawEnemyDetails would lay on its head.
        static bool MsHoldsAll(EnemyType type) => type == EnemyType.Brute || type == EnemyType.Mortar || type == EnemyType.Shielder || type == EnemyType.RiotShield
            || type == EnemyType.GasGrenadier || type == EnemyType.TaserGuard || Game.IsReaperCult(type);

        /// Whether `e` has a sculpted figure in this view.
        bool PvSculpted(Enemy e) => MsFigures && MsLookOf(e.Type) != null && (e.Type != EnemyType.Shard || IsHiveDrone(e));

        /// The figure in place of the enemy's drawing; false: none for it. What's drawn next lies on its head.
        bool PvSculptModel(Enemy e, V2 pos, float r, Rgba col, float t)
        {
            if (!PvSculpted(e))
                return false;
            var look = MsLookOf(e.Type);
            var show = BossShowOf(e);
            var stood = ShowPoseOf(show);  // (a boss coming or falling: BossShow.cs)
            r *= stood.K;
            if (show == null && !thrownOn && (look.Tells != null || WindGlows(e)))  // (first, flat on the floor: under it)
            {
                int keepMode = pvMode;
                float keepLift = pvLift;
                bool keepLid = pvEnemyLid;
                pvMode = 3; pvLift = 0.5f; pvEnemyLid = true;  // (its own: not a prop that hides those behind it)
                if (look.Tells != null)
                    look.Tells(e, pos, r, t);
                if (WindGlows(e))
                    DrawWindRing(e, pos, r, WindPulse(t));
                pvMode = keepMode; pvLift = keepLift; pvEnemyLid = keepLid;
            }
            if (!PvModelBegin(pos))
                return false;
            Rgba edge = (Game.IsReaperCult(e.Type) ? CultTint(e) : QuarryKin.Is(e.Type) ? MsAmber : LarderKin.Is(e.Type) ? MsRaw : e.Type == EnemyType.Gnomon ? PenGold : e.Type == EnemyType.Lich ? LichStageCol(e) : e.Def.Color).Mix(Rgba.White, 0.15f).WithAlpha(1f);  // (the Quarry's own colours are dust, the Larder's hide)
            float wide = r * 5f;
            if (PvOffScreen(pos.X - wide, pos.Y - wide, 0f, pos.X + wide, pos.Y + wide, r * 3f))
            {
                PvModelEnd();
                return true;
            }
            MsStepOn(e, r / MsUnits);
            float face = pwHeld ?? (look.Face != null ? look.Face(e, t) : e.Facing);  // (pwHeld: turned by hand in a menu)
            MsBegin(pos, face, r / MsUnits, edge);
            mWhite = e.Flash > 0f || JuiceFlash(e) ? 0.7f * HitFlashMix(e) : e.Winding ? 0.12f + 0.12f * Mathf.Sin(t * 30f) : 0f;
            mAlpha = col.A * stood.A;  // (spawning: a ghost of itself)
            col = col.WithAlpha(1f);
            m3Rise = stood.Z + pvAloft; mTintCol = stood.Ink; mTintA = stood.Tint;
            if (thrownOn)
            {
                m3Rise += thrownRise; mWhite = thrownWhite;
                if (pvFallIn != null)
                    FallSink(fallDown);  // (down a pit: Views/ThreeD/ThreeDFalls.cs)
            }
            EnemyLean(e);  // (tipped by a blow, or knocked flying: Bodies.cs)
            int stage = thrownOn || show != null || e.Type == EnemyType.HiveEgg && EggFlown(e) < 1f ? 256 + Time.frameCount : e.Phase;  // (a boss coming or falling, an egg in the air: built anew each frame)
            if (!MsAgain(e.Id, face, stage))
            {
                look.Draw(e, col, t);
                MsEnd(e.Id, face, stage);
            }
            m3Rise = 0f; mTintA = 0f; mAlpha = 1f;
            PvModelEnd();
            pvMode = 3;
            pvLift = look.Top * mU;
            pvTopShift = V2.Zero;
            pvEnemyLid = true;
            return true;
        }

        // How each figure walks: its steps go by the ground it covers, so its feet don't slide.
        sealed class MsStep
        {
            public V2 Last, Dir = new V2(1f, 0f);
            public float Speed, Way;  // (Way: ground covered, in its units)
            public int Frame;
            public float[] Pose;    // a Blender figure's last pose and when (FigureEase, FigureMesh.cs)
            public Vector3[] Places;  // the same for a cultist's (CultEase, CultBlender.cs)
            public float PoseT;
            public int Phase = -1;  // its Enemy.Phase as last drawn, and since when (FigurePhase)
            public float PhaseT;
            public bool WasUp, Tumbles;  // a prisoner off his feet (FigureTumble, ThugMoves.cs): he was up as last drawn, and he goes over as he is
            public float Tip, Turn, DownT, TumbleT;  // lying head first 0-1, how far he has turned over, s since he landed, and when last drawn
        }
        readonly Dictionary<int, MsStep> msSteps = new Dictionary<int, MsStep>();
        readonly List<int> msStepsGone = new List<int>();
        int msStepsSwept;

        /// Once a frame, before it's drawn: what it covered since the last. (Also for the boots of the Thug from above, ThugLook.cs.)
        void MsStepOn(Enemy e, float unit)
        {
            int now = Time.frameCount;
            if (now - msStepsSwept > 120)  // forget those not drawn lately
            {
                msStepsSwept = now;
                msStepsGone.Clear();
                foreach (var q in msSteps)
                    if (now - q.Value.Frame > 120)
                        msStepsGone.Add(q.Key);
                foreach (int g in msStepsGone)
                    msSteps.Remove(g);
            }
            if (!msSteps.TryGetValue(e.Id, out var s))
                msSteps[e.Id] = s = new MsStep { Last = e.Disp, Frame = -1 };
            if (s.Frame == Time.frameCount)
                return;
            s.Frame = Time.frameCount;
            V2 d = e.Disp - s.Last;
            s.Last = e.Disp;
            float dt = Time.deltaTime, len = hopOn == e ? 0f : d.Length;  // (its legs hang while it hovers out of a hatch: FloorShaftLook.cs)
            if (dt <= 0f || len > 80f)  // (paused; or it blinked, or wrapped round the edge)
                return;
            s.Speed = Mathf.Lerp(s.Speed, len / dt, 1f - Mathf.Exp(-dt * 12f));
            s.Way += len / unit;
            if (len > 0.05f)
                s.Dir = V2.Lerp(s.Dir, d / len, 1f - Mathf.Exp(-dt * 14f));
        }

        /// Its step now: `swing` -1 to 1 (which leg is ahead), how much of a walk it is (0 standing), and which way in its own frame.
        void MsWalk(Enemy e, out float swing, out float amt, out V2 mv)
        {
            swing = 0f; amt = 0f; mv = new V2(1f, 0f); msCycle = 0f; msRound = MsTwoSteps;
            if (!msSteps.TryGetValue(e.Id, out var s) || s.Speed < 6f)
                return;
            amt = Mathf.Clamp01(s.Speed / 60f);
            msCycle = s.Way / MsTwoSteps;
            swing = Mathf.Sin(msCycle * MathX.Tau);
            mv = new V2(s.Dir.X * mDir.X + s.Dir.Y * mDir.Y, s.Dir.X * mSide.X + s.Dir.Y * mSide.Y);
        }

        const float MsTwoSteps = 42f;  // the ground two steps cover, in its units
        float msCycle, msRound = MsTwoSteps;  // how far the figure MsWalk was last asked for is through its two steps (`swing` is this turn's sine), and what they cover

        /// How far ahead of its place a walking foot is (`s`: the side `swing` leads with), `far` at most, and how high (`up`, `high` at most). On the floor
        /// it goes back as fast as the body goes on, so it stays where it landed; behind, it is picked up and swung ahead. `amt`: MsWalk's.
        float MsFoot(float s, float far, float high, float amt, out float up)
        {
            amt = Mathf.Min(1f, amt * 2.4f);  // (whole steps from a slow walk on: shorter ones would slide)
            float q = msCycle + (s > 0f ? 0f : 0.5f), share = Mathf.Min(0.62f, 2f * far / msRound), into;  // (share: of the two steps, on the floor)
            far = share * msRound * 0.5f;
            into = MathX.Fmod(q - 0.5f + share * 0.5f, 1f);
            up = 0f;
            if (into < share)
                return far * (1f - 2f * into / share) * amt;
            float k = (into - share) / (1f - share);
            up = high * Mathf.Sin(MathX.Pi * Mathf.Pow(k, 0.8f)) * amt;
            return far * (2f * k * k * (3f - 2f * k) - 1f - 1.2f * k * (1f - k) * (1f - 2f * k)) * amt;
        }

        /// Two legs walking, knees bending forward: hips `gap` apart at height `hip`; how far the body bobs with the step.
        float MsLegs(Enemy e, float hip, float gap, float thick, Rgba thigh, Rgba shin, Rgba boot, float stride = 9f)
        {
            MsWalk(e, out float swing, out float amt, out V2 mv);
            return MsStride(swing, amt, mv, hip, gap, thick, thigh, shin, boot, stride);
        }

        float MsStride(float swing, float amt, V2 mv, float hip, float gap, float thick, Rgba thigh, Rgba shin, Rgba boot, float stride = 9f)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                float k = MsFoot(s, stride, 4f, amt, out float up);
                Vector3 foot = V3(mv.X * k, s * gap * 1.15f + mv.Y * k, 4f + up), knee = V3(1f, 0.12f * s, 0f);
                MsArm(V3(0f, s * gap * 0.8f, hip), foot, knee, hip - 3f, thick * 1.15f, thick * 0.85f, thick * 0.75f, thigh, shin);
                MsBlob(foot.x + 2f, foot.y, foot.z - 1.2f, thick * 1.75f, thick * 1.05f, thick * 0.8f, boot);
            }
            return Mathf.Abs(swing) * amt * 1.3f;
        }

        /// Whether the camera sees the front of the part it is on.
        bool MsFront() => Vector3.Dot(MsDir(V3(1f, 0f, 0f)), msEye) > 0f;

        static readonly Rgba MsAmber = new Rgba(1f, 0.6f, 0.27f), MsRaw = new Rgba(1f, 0.36f, 0.46f);
        static readonly Rgba MsSuit = new Rgba(0.17f, 0.18f, 0.24f), MsBoot = new Rgba(0.12f, 0.12f, 0.15f), MsSteel = new Rgba(0.62f, 0.66f, 0.74f),
            MsGun = new Rgba(0.2f, 0.22f, 0.28f), MsLeather = new Rgba(0.34f, 0.22f, 0.14f);

        /// The Grunt: a foot soldier in red plate over a dark suit, its helmet the red triangle it is from above, a lit visor, a blaster.
        void MsGrunt(Enemy e, Rgba col, float t)
        {
            if (BmGrunt(e, t))
                return;  // (made in Blender: BasicBlender.cs)
            Rgba dark = col.Mix(MsBoot, 0.5f), lit = col.Mix(Rgba.White, 0.25f);
            float b = MsLegs(e, 18f, 6f, 3.4f, MsSuit, dark, MsBoot);
            msGloss = 0.1f;
            MsO(0f, 15f + b, 6.5f, 8f); MsO(0f, 19f + b, 6f, 7.5f); MsO(0.5f, 27f + b, 7.5f, 10.5f); MsO(0f, 32f + b, 5.5f, 8.5f); MsO(0f, 35f + b, 3f, 4f);
            MsLathe(MsSuit);
            msGloss = 0.6f;
            MsPart(V3(5.2f, 0f, 27f + b), -0.18f);
            MsBox(0f, 0f, 0f, 3.2f, 8.6f, 5.4f, 1.8f, col);              // the chest plate
            MsBox(2.6f, 0f, -0.5f, 1.2f, 2f, 3.2f, 0.7f, lit);            // its keel
            MsWhole();
            MsBox(0f, 0f, 18.5f + b, 7.2f, 8.8f, 1.6f, 0.8f, MsBoot);     // the belt
            MsBox(-7.6f, 0f, 27f + b, 2.8f, 6f, 6f, 1.2f, dark);          // the power pack
            MsLimb(V3(-9.5f, 3.4f, 24f + b), V3(-9.5f, 3.4f, 33f + b), 1.5f, 1.5f, MsGun);
            MsLimb(V3(-9.5f, -3.4f, 24f + b), V3(-9.5f, -3.4f, 33f + b), 1.5f, 1.5f, MsGun);
            // both hands on the blaster
            Vector3 grip = V3(9f, 5.5f, 22.5f + b), fore = V3(17f, 2.5f, 23f + b);
            msGloss = 0.15f;
            MsArm(V3(0f, 10.8f, 30.5f + b), grip, V3(-0.4f, 1f, -0.5f), 19f, 2.9f, 2.6f, 2.3f, MsSuit, MsSuit);
            MsArm(V3(0f, -10.8f, 30.5f + b), fore, V3(-0.2f, -1f, -0.6f), 25f, 2.9f, 2.6f, 2.3f, MsSuit, MsSuit);
            msGloss = 0.6f;
            for (int s = -1; s <= 1; s += 2)
            {
                MsPart(V3(0f, s * 11.6f, 32f + b), 0f, 0f, -s * 0.35f);
                MsBlob(0f, 0f, 0f, 5.4f, 4.6f, 3.9f, col);                // the shoulder plates
                MsWhole();
            }
            MsPart(V3(13f, 4f, 23.5f + b), 0f, -0.06f);
            MsBox(0f, 0f, 0f, 7f, 1.9f, 2.6f, 0.7f, MsGun);
            MsBox(-8f, 0f, -0.6f, 3f, 1.5f, 2f, 0.6f, dark);
            MsBox(1f, 0f, 3f, 3f, 0.9f, 0.9f, 0.4f, MsSteel);
            MsLimb(V3(6f, 0f, 0.4f), V3(14f, 0f, 0.4f), 1.4f, 1.4f, MsSteel);
            MsGlow(15.5f, 0f, 0.4f, 1.3f, 1.3f, 1.3f, new Rgba(1f, 0.72f, 0.4f));
            MsWhole();
            // the helmet: a rounded three-cornered dome, a point ahead
            float z = 35f + b;
            MsBlob(0f, 0f, z + 2f, 5.4f, 5.4f, 5f, MsSuit);
            msTri = 0.26f;
            MsO(0.6f, z + 0.5f, 7.6f, 7.6f); MsO(0.8f, z + 3.6f, 8.8f, 8.8f); MsO(0.6f, z + 7.4f, 9f, 9f); MsO(-0.2f, z + 11f, 7.4f, 7.4f); MsO(-1f, z + 13.4f, 4.4f, 4.4f); MsO(-1.4f, z + 14.2f, 1.4f, 1.4f);
            MsLathe(col, 18);
            m3Bias = 1.5f;
            MsO(0.7f, z + 0.1f, 8f, 8f); MsO(0.8f, z + 1.7f, 8.6f, 8.6f);
            MsLathe(dark, 18);                                            // its rim
            m3Bias = 1.5f;
            MsO(1.3f, z + 4.4f, 8.9f, 8.5f); MsO(1.4f, z + 5.4f, 9.1f, 8.7f); MsO(1.3f, z + 6.4f, 9f, 8.6f);
            MsLathe(new Rgba(1f, 0.93f, 0.66f), 18, 0, 0f, 0f, 1.25f, false);  // the visor, lit, round its front
            msTri = 0f;
            m3Bias = 2f;
            MsPart(V3(-0.6f, 0f, z + 13.4f), 0f);
            MsSpike(V3(3f, 0f, -1.6f), V3(-11f, 0f, 3.6f), 1.9f, lit);    // the crest
            MsWhole();
            m3Bias = 0f;
        }

        /// The Brute: a hulk leaning on its fists, horned, spines down its back, its eyes and veins hotter as its rage grows.
        void MsBrute(Enemy e, Rgba col, float t)
        {
            if (BmBrute(e, t))  // (made in Blender: BasicBlender.cs)
                return;
            MsWalk(e, out float swing, out float amt, out V2 mv);
            float rage = Game.BruteRage(e), breath = Mathf.Sin(t * (2.2f + 3f * rage) + e.Id) * 0.6f;
            Rgba hide = col, belly = col.Mix(new Rgba(1f, 0.86f, 0.72f), 0.35f), dark = col.Mix(new Rgba(0.16f, 0.07f, 0.07f), 0.6f),
                bone = new Rgba(0.93f, 0.86f, 0.72f), hot = new Rgba(1f, 0.75f, 0.25f).Mix(new Rgba(1f, 0.3f, 0.12f), rage);
            MsLegs(e, 15f, 7.5f, 4.8f, dark, hide, dark, 7f);
            msGloss = 0.18f;
            MsBlob(-2f, 0f, 16f, 9f, 11f, 6.5f, dark);                       // the hips, in hide shorts
            MsPart(V3(0f, 0f, 25f + breath), 0.5f);
            MsBlob(0f, 0f, 2f, 11f, 15.5f + breath * 0.4f, 11.5f, hide);      // the barrel of its body
            MsBlob(6.5f, 0f, -2f, 6.5f, 10f, 8.5f, belly);
            MsBlob(-3f, 0f, 9f, 9.5f, 14f, 8f, hide);                       // the hump
            for (int k = 0; k < 4; k++)                                       // spines
                MsSpike(V3(-8f - k * 0.8f, 0f, 14f - k * 6f), V3(-17f - k * 0.5f, 0f, 19f - k * 7f), 2.8f - k * 0.3f, bone);
            MsWhole();
            for (int s = -1; s <= 1; s += 2)
            {
                float k = -swing * s * 6f * amt;
                Vector3 sh = V3(3f, s * 16f, 32f + breath), fist = V3(13f + k + mv.X * 2f, s * 17.5f, 7.5f + Mathf.Max(0f, k) * 0.6f);
                MsBlob(sh.x, sh.y, sh.z, 7.8f, 7.2f, 7.4f, hide);
                MsArm(sh, fist, V3(-0.5f, s * 1f, 0f), 29f, 5.6f, 5.8f, 6.6f, hide, hide);
                MsBlob(fist.x + 1f, fist.y, fist.z - 1f, 7.4f, 6.8f, 6.6f, belly);
                for (int q = 0; q < 3; q++)                                   // knuckles
                    MsBlob(fist.x + 6.6f, fist.y + (q - 1) * 4f, fist.z + 1.4f, 2.4f, 2f, 2.4f, hide);
                MsSpike(V3(sh.x - 1f, sh.y + s * 3f, sh.z + 5f), V3(sh.x - 3f, sh.y + s * 10f, sh.z + 13f), 2.6f, bone);
                MsLimb(V3(8.8f, s * 17.6f, 14f), V3(9.6f, s * 17.6f, 17f), 6.6f, 6.6f, dark);  // the wrist wraps
            }
            // the head, thrust ahead between its shoulders
            MsPart(V3(14f, 0f, 34f + breath), 0.1f);
            MsBlob(0f, 0f, 0f, 7f, 6.8f, 6.6f, hide);
            MsBlob(4f, 0f, -3.8f, 5f, 5.6f, 3.6f, belly);                     // the jaw
            m3Bias = 2f;
            MsBlob(4.6f, 0f, 2.9f, 3f, 5.4f, 1.5f, hide.Mix(dark, 0.55f));      // the brow
            for (int s = -1; s <= 1; s += 2)
            {
                MsGlow(6.6f, s * 2.7f, 0.7f, 1f, 1.4f, 0.9f, hot);
                MsSpike(V3(7f, s * 3.4f, -3.4f), V3(9f, s * 4f, 1.6f), 1.1f, bone, 5);  // tusks
            }
            m3Bias = 0f;
            for (int s = -1; s <= 1; s += 2)
            {
                MsLimb(V3(-1f, s * 4.5f, 4f), V3(-0.5f, s * 10f, 6.5f), 2.4f, 2f, bone);
                MsSpike(V3(-0.5f, s * 10f, 6.5f), V3(5f, s * 13f, 13f), 2f, bone);
            }
            MsWhole();
        }

        /// The Acolyte: a cultist in a long robe, a deep hood with two lights in it, a sickle on a haft swung across its cone.
        void MsAcolyte(Enemy e, Rgba col, float t)
        {
            if (BmCult(e, t))  // (made in Blender: CultBlender.cs)
                return;
            Rgba robe = col.Mix(MsBoot, 0.38f), deep = col.Mix(MsBoot, 0.72f), trim = col.Mix(Rgba.White, 0.3f), bone = CultBone;
            float b = MsRobe(e, robe, deep, trim, t);
            // the sickle: its haft out along the swing, the blade's tip on the cone's rim
            float rel = SwordRel(e), reach = Game.SwordReachOf(e.Type) / mU, inner = Game.SwordInnerOf(e.Type) / mU, hz = 24f + b;
            Vector3 d = V3(Mathf.Cos(rel), Mathf.Sin(rel), 0f), q = V3(-Mathf.Sin(rel), Mathf.Cos(rel), 0f), hand = d * Mathf.Min(inner, 17f) + V3(0f, 0f, hz);
            MsArm(V3(0f, 10f, 30f + b), hand, V3(-0.3f, 0.7f, -0.7f), 24f, 3.6f, 4.2f, 5f, robe, robe);  // wide sleeves
            MsArm(V3(0f, -10f, 30f + b), d * 8f + V3(0f, 0f, hz - 1f), V3(-0.3f, -0.8f, -0.6f), 22f, 3.6f, 4.2f, 5f, robe, robe);
            MsBlob(hand.x, hand.y, hand.z, 2.6f, 2.6f, 2.6f, bone);
            Vector3 head = d * (reach - 15f / mU) + V3(0f, 0f, hz + 2f);
            MsLimb(d * 4f + V3(0f, 0f, hz - 1f), head, 1.4f, 1.3f, MsLeather);
            MsBlob(head.x, head.y, head.z, 2.4f, 2.4f, 2.4f, trim);
            msGloss = 1f;
            const int bn = 7;
            float br = 15f / mU;
            Vector3 cc = head - q * br;
            for (int k = 0; k <= bn; k++)                                     // the crescent, thinning to its point
            {
                float an = 1.65f - k * 2.7f / bn, w = 4.2f * Mathf.Sin(Mathf.PI * (0.25f + 0.74f * k / bn)) + 0.1f;
                Vector3 o = d * Mathf.Cos(an) + q * Mathf.Sin(an);
                MsE(cc + o * (br + w * 0.3f), cc + o * (br - w * 0.7f) + V3(0f, 0f, 1.6f));
            }
            MsSheet(bone.Mix(Rgba.White, 0.3f));
            MsHood(robe, trim, new Rgba(1f, 0.95f, 0.8f), b);
        }

        /// A long robe to the floor, swaying as it walks, its hem in `trim`, a rope belt, a stole and a shoulder cape in `deep`; how far the
        /// body bobs with the step.
        float MsRobe(Enemy e, Rgba robe, Rgba deep, Rgba trim, float t, bool stole = true)
        {
            MsWalk(e, out float swing, out float amt, out V2 mv);
            float b = Mathf.Abs(swing) * amt, sway = swing * amt * 1.6f, back = -amt * 3f;
            msGloss = 0.08f;
            MsO(back - 1f + mv.X * sway, 0.5f, 13f, 13.5f); MsO(back * 0.7f, 6f, 11f, 11.5f); MsO(0f, 14f + b, 8.6f, 9.6f); MsO(0f, 20f + b, 7f, 8f);
            MsO(0.5f, 28f + b, 7.6f, 10.8f); MsO(0f, 33f + b, 5.4f, 7.6f); MsO(0f, 35f + b, 3f, 4f);
            MsLathe(robe, 20, 0, 0.09f, t * 0.3f * amt);
            MsO(back - 1f + mv.X * sway, 0.2f, 13.4f, 13.9f); MsO(back - 0.7f + mv.X * sway, 2.4f, 12.8f, 13.2f);
            m3Bias = 1f; MsLathe(trim, 20, 0, 0.09f, t * 0.3f * amt); m3Bias = 0f;  // the hem
            MsO(0f, 19f + b, 7.7f, 8.8f); MsO(0f, 21.5f + b, 7.7f, 8.8f);
            m3Bias = 1f; MsLathe(MsLeather); m3Bias = 0f;                    // the rope belt
            if (stole)
                MsLimb(V3(7.4f, -3f, 19f + b), V3(8.6f, -3.6f, 9f + b), 1f, 0.8f, MsLeather);
            if (stole)
                MsBox(6.6f, 0f, 27f + b, 1.6f, 2.6f, 6.5f, 0.6f, deep);
            MsO(0f, 27.5f + b, 9.6f, 14f); MsO(0f, 32.5f + b, 7.6f, 11f); MsO(0.5f, 36f + b, 4.4f, 5.4f);
            m3Bias = 0.6f; MsLathe(deep, 18, 0, 0.05f); m3Bias = 0f;         // the cape
            return b;
        }

        /// A robe's wide sleeves down to both hands.
        void MsSleeves(Vector3 right, Vector3 left, Rgba robe, Rgba hands, float b)
        {
            msGloss = 0.08f;
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 h = s > 0 ? right : left;
                MsArm(V3(0f, s * 10f, 30f + b), h, V3(-0.3f, s * 0.8f, -0.6f), 24f, 3.6f, 4.2f, 5f, robe, robe);
                MsBlob(h.x, h.y, h.z, 2.6f, 2.6f, 2.6f, hands);
            }
        }

        /// A deep hood, its peak fallen back, two lights in the dark of it.
        void MsHood(Rgba robe, Rgba trim, Rgba eyes, float b)
        {
            msGloss = 0.08f;
            MsPart(V3(1f, 0f, 41f + b), 0.12f);
            MsBlob(0f, 0f, 0f, 7.6f, 7f, 8f, robe);
            MsSpike(V3(-3f, 0f, 4f), V3(-13f, 0f, 6.5f), 5.6f, robe, 10);
            m3Bias = 1f;
            MsBlob(4.4f, 0f, -0.6f, 4f, 5.2f, 6f, trim);                      // its lip
            m3Bias = 2f;
            MsBlob(6f, 0f, -0.8f, 3.2f, 4.2f, 5f, new Rgba(0.05f, 0.03f, 0.07f));
            m3Bias = 3f;
            for (int s = -1; s <= 1; s += 2)
                MsGlow(8.9f, s * 1.9f, 0.4f, 0.8f, 1.3f, 0.9f, eyes);
            m3Bias = 0f;
            MsWhole();
        }

        /// A lit line on a surface, from a to b.
        void MsVein(Vector3 a, Vector3 b, float w, Rgba col)
        {
            Vector3 d = (b - a).normalized, u = Vector3.Cross(d, Mathf.Abs(d.z) > 0.8f ? Vector3.right : Vector3.forward).normalized;
            MsBlob((a + b) * 0.5f, d, u, Vector3.Cross(d, u), (b - a).magnitude * 0.55f, w, w, col, false);
        }

    }
}
