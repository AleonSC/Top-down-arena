using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Arena
{
    /// One-off effects in the arena (DrawEffect and its FxKind looks: repulse, shatter, slashes, claws, chains,
    /// arc fields, icicles, jabs, bolts).
    public partial class ArenaApp
    {
        delegate void FxDraw(Effect fx, float f, float t);
        FxDraw[] fxDraws;

        /// A short-lived effect, by kind: each kind's look is one entry of the table (BuildFxDraws); kinds without one draw nothing.
        void DrawEffect(Effect fx, float t)
        {
            var draws = fxDraws ?? (fxDraws = BuildFxDraws());
            int k = (int)fx.Kind;
            if (k >= draws.Length || draws[k] == null)
                return;
            EfBegin(fx.Pos, EfShapeOf(fx.Kind), fx.Radius, (fx.Pos2 - fx.Pos).Angle);  // (3D: up off the floor, Views/Models/EffectsAir.cs)
            draws[k](fx, fx.T / fx.Dur, t);
            EfEnd();
        }

        /// Every FxKind's draw (f: how far through the effect it is, 0-1; t: the animation clock).
        FxDraw[] BuildFxDraws()
        {
            var d = new FxDraw[Enum.GetValues(typeof(FxKind)).Length];
            d[(int)FxKind.Boom] = DrawFxBoom;
            d[(int)FxKind.CardMove] = (fx, f, t) => DrawCardMove(fx, f);  // Views/Models/CardPlainMoves.cs
            d[(int)FxKind.LootStreak] = DrawLootStreak;  // LateLootLook.cs
            d[(int)FxKind.BallLobBurst] = (fx, f, t) => DrawBallBurst(fx, f);  // BallChargeLook.cs (3D: BallLobLook.cs)
            d[(int)FxKind.BallBurst] = (fx, f, t) => DrawBallBurst(fx, f);  // BallChargeLook.cs
            d[(int)FxKind.BloodFreeze] = (fx, f, t) => DrawBloodFreeze(fx);  // BloodFreezeLook.cs
            d[(int)FxKind.Shockwave] = (fx, f, t) => DrawShockwave(fx);  // ShockwaveLook.cs
            d[(int)FxKind.GraspBurst] = (fx, f, t) => DrawGraspBurst(fx, f);  // ArcanistLook.cs
            d[(int)FxKind.RuinBurst] = (fx, f, t) => DrawRuinBurst(fx, f);  // SigilOfRuinLook.cs
            d[(int)FxKind.PhaseRune] = DrawPhaseRune;  // PhaseStepLook.cs
            d[(int)FxKind.RiftCollapse] = (fx, f, t) => DrawRiftCollapse(fx, f);  // RiftGrimoireLook.cs
            d[(int)FxKind.GrimoireArc] = (fx, f, t) => DrawGrimoireArc(fx, f);  // RiftGrimoireLook.cs
            d[(int)FxKind.GrimoireNova] = (fx, f, t) => DrawGrimoireNova(fx, f);  // RiftGrimoireLook.cs
            d[(int)FxKind.DomainEnd] = (fx, f, t) => DrawDomainEnd(fx, f);  // MyDomainLook.cs
            d[(int)FxKind.DomainHit] = (fx, f, t) => DrawDomainHit(fx, f);  // MyDomainLook.cs
            d[(int)FxKind.DomainSand] = (fx, f, t) => DrawDomainSand(fx, f);  // MyDomainLook.cs
            d[(int)FxKind.Sentry] = (fx, f, t) => DrawSentryFx(fx);  // SentryNovaLook.cs
            d[(int)FxKind.Nova] = (fx, f, t) => DrawNovaFx(fx);  // SentryNovaLook.cs
            d[(int)FxKind.Debris] = (fx, f, t) => DrawDebrisFx(fx, f);  // PropsLook.cs
            d[(int)FxKind.Spark] = (fx, f, t) => Arc(fx.Pos, Mathf.Max(1f, fx.Radius * f), 2f, fx.Color.WithAlpha(1f - f), 12);
            d[(int)FxKind.Ring] = DrawFxRing;
            d[(int)FxKind.AeroaegisCast] = (fx, f, t) => { if (!HcOn) DrawFxRing(fx, f, t); };  // (the 3D view: AeroaegisFxLook.cs)
            d[(int)FxKind.CameraWreck] = (fx, f, t) => DrawCameraWreck(fx, t);  // SecurityCameraLook.cs
            d[(int)FxKind.Target] = DrawFxTarget;
            d[(int)FxKind.PortalSeal] = (fx, f, t) => DrawPortalSeal(fx, f);  // SpawnPortalLook.cs
            d[(int)FxKind.SpawnGate] = (fx, f, t) => DrawSpawnGate(fx, f, t);  // SpawnGateLook.cs
            d[(int)FxKind.SquadWarn] = (fx, f, t) => DrawSquadWarn(fx, f, t);  // SquadWarnLook.cs
            d[(int)FxKind.LowWallSmash] = (fx, f, t) => DrawLowWallSmash(fx, f);  // LowWallLook.cs
            d[(int)FxKind.PitFall] = (fx, f, t) => DrawPitFall(fx, f);  // PitLook.cs
            d[(int)FxKind.Graze] = (fx, f, t) => DrawGrazeFx(fx, f);  // GrazeLook.cs
            d[(int)FxKind.GasLob] = (fx, f, t) => DrawGasLobFx(fx, t);  // GasLobLook.cs
            d[(int)FxKind.Slash] = DrawFxSlash;
            d[(int)FxKind.Jab] = (fx, f, t) => DrawJabFx(fx, f);
            d[(int)FxKind.Claw] = DrawFxClaw;
            d[(int)FxKind.Bolt] = (fx, f, t) => DrawBoltFx(fx, f);
            d[(int)FxKind.Shatter] = (fx, f, t) => { if (!CshBroke(fx)) DrawShatterFx(fx, f); };  // (ParryShields.cs)
            d[(int)FxKind.Implode] = (fx, f, t) => DrawImplodeFx(fx, f);  // HemomancerLook.cs
            d[(int)FxKind.Bleed] = (fx, f, t) => DrawBleedFx(fx, f);  // HemomancerLook.cs, like the four below
            d[(int)FxKind.BloodShell] = (fx, f, t) => DrawBloodShellFx(fx, f);
            d[(int)FxKind.ShellHit] = (fx, f, t) => DrawShellHitFx(fx, f);  // BloodShellLook.cs
            d[(int)FxKind.StandHit] = (fx, f, t) => DrawStandHitFx(fx, f);  // LastStandLook.cs
            d[(int)FxKind.HolyCross] = (fx, f, t) => DrawHolyCrossFx(fx);  // HolyCrossLook.cs
            d[(int)FxKind.HammerSlam] = (fx, f, t) => DrawHammerSlamFx(fx);  // StormHammerLook.cs
            d[(int)FxKind.HammerFly] = (fx, f, t) => DrawHammerFlyFx(fx);  // StormHammerLook.cs; the 3D view: StormFxLook.cs
            d[(int)FxKind.HammerHit] = (fx, f, t) => { };  // (StormFxLook.cs)
            d[(int)FxKind.HammerThrow] = DrawFxHammerThrow;
            d[(int)FxKind.KatanaDash] = (fx, f, t) => DrawKatanaDashFx(fx);  // KatanaLook.cs (its light: DrawKatanaGlow)
            d[(int)FxKind.KatanaSweep] = DrawFxKatanaHop;
            d[(int)FxKind.KatanaBurst] = DrawFxKatanaHop;
            d[(int)FxKind.PerfectParry] = (fx, f, t) => DrawPerfectParryFx(fx);  // ParryLook.cs
            d[(int)FxKind.PerfectDodge] = (fx, f, t) => DrawPerfectDodgeFx(fx, f, t);  // SkillLook.cs
            d[(int)FxKind.CounterHit] = (fx, f, t) => DrawCounterHitFx(fx, f);  // SkillLook.cs
            d[(int)FxKind.KatanaCut] = (fx, f, t) => DrawKatanaCutFx(fx);
            d[(int)FxKind.CavalryCall] = (fx, f, t) => DrawCavalryCallFx(fx);  // CavalryCallLook.cs
            d[(int)FxKind.WarhornVolley] = (fx, f, t) => DrawWarhornGround(fx);  // WarhornVolleyLook.cs
            d[(int)FxKind.CannonCall] = (fx, f, t) => DrawCannonGround(fx);  // CannonCallLook.cs
            d[(int)FxKind.OrbitalLaser] = (fx, f, t) => DrawOrbitalGround(fx);  // OrbitalLaserLook.cs
            d[(int)FxKind.ChaliceOfLife] = (fx, f, t) => DrawChaliceGround(fx);  // ChaliceOfLifeLook.cs
            d[(int)FxKind.ChaliceSip] = (fx, f, t) => DrawChaliceGround(fx);
            d[(int)FxKind.HolyLanceRain] = (fx, f, t) => DrawLanceRainGround(fx);  // HolyLanceRainLook.cs
            d[(int)FxKind.HolyLanceSpear] = (fx, f, t) => DrawLanceRainGround(fx);
            d[(int)FxKind.Airstrike] = (fx, f, t) => DrawAirstrikeFx(fx);  // AirstrikeLook.cs
            d[(int)FxKind.BsBlow] = (fx, f, t) => DrawBsBlowFx(fx);  // BloodBrawlerLook.cs
            d[(int)FxKind.EmbolusBlast] = (fx, f, t) => { };  // these four: EmDraw (EmbolusLook.cs)
            d[(int)FxKind.EmbolusCast] = (fx, f, t) => { };
            d[(int)FxKind.EmbolusHit] = (fx, f, t) => { };
            d[(int)FxKind.EmbolusMove] = (fx, f, t) => { };
            d[(int)FxKind.NeedleSwarm] = (fx, f, t) => { };  // over the arena: DrawSwarms (Views/Models/SwarmMoves.cs)
            d[(int)FxKind.ToriiPass] = (fx, f, t) => { };  // drawn with the gate (Views/Models/SerpentMoves.cs)
            d[(int)FxKind.NeedleBurst] = d[(int)FxKind.NeedleHeal] = d[(int)FxKind.NeedlePalm] = d[(int)FxKind.PinSwing] = d[(int)FxKind.DollBind] = d[(int)FxKind.DollStab] = d[(int)FxKind.DollWisp] = d[(int)FxKind.StrawDoll] = (fx, f, t) => { };  // over the arena: DrawNeedles (Views/Models/NeedleMoves.cs)
            d[(int)FxKind.DartDive] = d[(int)FxKind.DartGive] = d[(int)FxKind.DartHeal] = d[(int)FxKind.DartIn] = d[(int)FxKind.DartLand] = d[(int)FxKind.DartSwing] = d[(int)FxKind.DartTear] = d[(int)FxKind.DrawDrink] = d[(int)FxKind.DrawRam] = d[(int)FxKind.FullDraw] = (fx, f, t) => { };  // over the arena: DrawDarts (Views/Models/DartMoves.cs)
            d[(int)FxKind.BoilEnd] = (fx, f, t) => DrawBoilEndFx(fx, f);  // BloodBoilLook.cs
            d[(int)FxKind.TrojanEnd] = (fx, f, t) => DrawTrojanEndFx(fx, f);  // TrojanHorseLook.cs
            d[(int)FxKind.GolemFx] = (fx, f, t) => DrawGolemFx(fx, f);  // BloodGolemLook.cs
            d[(int)FxKind.SacScythe] = (fx, f, t) => DrawSacScytheFx(fx);  // SacrificialRitualLook.cs
            d[(int)FxKind.PistolWhip] = (fx, f, t) => DrawPistolWhipFx(fx);  // PistolWhipLook.cs
            d[(int)FxKind.StoneSlam] = (fx, f, t) => DrawStoneSlamFx(fx);  // StonespearLook.cs
            d[(int)FxKind.DragonFangBite] = (fx, f, t) => DrawDragonFangFx(fx, f);  // DragonFangLook.cs
            d[(int)FxKind.BeeBounce] = (fx, f, t) => { };  // DrawHoneyBees (Views/Models/HoneyBeeMoves.cs)
            d[(int)FxKind.BeeSting] = (fx, f, t) => DrawBeeStingFx(fx, t);  // HoneybeeLook.cs
            d[(int)FxKind.WyvernSlam] = (fx, f, t) => DrawWyvernSlamFx(fx);  // WyvernStaffLook.cs
            SummonerAltFxDraws(d);  // the Summoner's late Alts (SummonerAltsLook.cs)
            d[(int)FxKind.BumbleBurst] = (fx, f, t) => DrawBumbleBurstFx(fx);  // BumbleRemoteLook.cs
            d[(int)FxKind.HoneyHarvest] = (fx, f, t) => DrawHoneyHarvestFx(fx);  // HoneybeeLook.cs
            d[(int)FxKind.WindStep] = (fx, f, t) => DrawWindStepFlat(fx);  // WindClashLook.cs
            d[(int)FxKind.WindHit] = (fx, f, t) => { };  // drawn with the moves (WgDraw)
            d[(int)FxKind.HiveCall] = (fx, f, t) => DrawHiveCallFx(fx);  // HiveCenserLook.cs
            d[(int)FxKind.FtBurst] = (fx, f, t) => { };  // drawn with the streams (FlameStreamLook.cs)
            d[(int)FxKind.ArcBall] = (fx, f, t) => DrawArcBallPlain(fx);  // StaticShockLook.cs (Visual effects on: the glow pass)
            d[(int)FxKind.ArcBurst] = (fx, f, t) => DrawArcBurstPlain(fx);
            d[(int)FxKind.BlastCut] = d[(int)FxKind.BlastTide] = d[(int)FxKind.BlastHit] = d[(int)FxKind.BlastDrink] = (fx, f, t) => { };  // the Blood Blast's moves and hits (VbDraw3D, BloodBlastFxLook.cs)
            d[(int)FxKind.Excalibur] = (fx, f, t) => DrawExcalibur(fx);  // ExcaliburLook.cs
            d[(int)FxKind.BlastReturn] = (fx, f, t) => DrawBlastReturn(fx);  // BloodBlastLook.cs
            d[(int)FxKind.FrostStep] = (fx, f, t) => DrawFrostStepFx(fx);  // FrostLanceLook.cs
            d[(int)FxKind.FrostBurst] = (fx, f, t) => DrawFrostBurstFx(fx);  // FrostLanceLook.cs
            d[(int)FxKind.FrostBreak] = (fx, f, t) => DrawFrostBreakFx(fx);  // FrostLanceLook.cs
            d[(int)FxKind.WinterfallBack] = (fx, f, t) => { };  // (over the arena: WinterfallLook.cs)
            d[(int)FxKind.FumaBlow] = (fx, f, t) => DrawFumaBlowFx(fx);  // FumaLook.cs
            d[(int)FxKind.HalberdStep] = (fx, f, t) => DrawHalberdStepFx(fx, false);  // HalberdLook.cs
            d[(int)FxKind.HalberdRend] = (fx, f, t) => DrawHalberdRendFx(fx, false);  // HalberdLook.cs
            d[(int)FxKind.RapierStep] = (fx, f, t) => DrawRapierStepFx(fx);  // RapierLook.cs
            d[(int)FxKind.RapierWave] = (fx, f, t) => DrawRapierWaveFx(fx);  // RapierLook.cs
            d[(int)FxKind.RapierMark] = (fx, f, t) => DrawRapierMarkFx(fx);  // RapierLook.cs
            d[(int)FxKind.EyeGust] = (fx, f, t) => DrawEyeGustFx(fx);  // EyeOfCalmLook.cs
            d[(int)FxKind.VortexWisp] = (fx, f, t) => DrawVortexWispFx(fx);  // VortexLook.cs
            d[(int)FxKind.LivingBolt] = (fx, f, t) => DrawLivingBoltFx(fx);  // (the 3D view: Views/Models/BallLightning.cs)
            d[(int)FxKind.LivingBoltSlam] = (fx, f, t) => DrawBoltSlamFx(fx);
            d[(int)FxKind.StaticBurst] = (fx, f, t) => DrawStaticBurstFx(fx);  // StaticBubbleLook.cs  // LivingBoltLook.cs
            d[(int)FxKind.OniMask] = (fx, f, t) => DrawOniMaskFx(fx, t);  // OniMaskLook.cs
            d[(int)FxKind.PaperCrane] = (fx, f, t) => DrawPaperCraneFx(fx);  // HundredPaperCranesLook.cs
            d[(int)FxKind.PressurePoint] = (fx, f, t) => DrawPressurePointFx(fx);  // PressurePointPressLook.cs
            d[(int)FxKind.ForbiddenPath] = (fx, f, t) => DrawForbiddenFx(fx, t);  // ForbiddenPathLook.cs (the crescents, claw marks and black sun are the floor pass: DrawForbiddenFloor)
            d[(int)FxKind.BambooGrove] = (fx, f, t) => { };  // drawn in the floor and body passes (BambooGroveLook.cs)
            d[(int)FxKind.OctoSlap] = (fx, f, t) => { };  // drawn with its octopus (OctopusFamiliarLook.cs)
            d[(int)FxKind.CloneMedicPuff] = (fx, f, t) => DrawCloneMedicPuffFx(fx, f);  // ShadowCloneMedicsLook.cs
            d[(int)FxKind.OctoInk] = (fx, f, t) => DrawOctoInkFx(fx, f);  // OctopusFamiliarLook.cs
            d[(int)FxKind.SpiderWeb] = (fx, f, t) => DrawSpiderWebFx(fx, f);  // CallingsLook.cs
            d[(int)FxKind.SiegeBell] = (fx, f, t) => { };  // drawn in the floor, over and glow passes (SiegeBellLook.cs)
            d[(int)FxKind.FlashFire] = (fx, f, t) => { };  // drawn in the floor and body passes (FlashFireLook.cs)
            d[(int)FxKind.SpiritInk] = (fx, f, t) => DrawSpiritInkFx(fx);  // SpiritAvatarLook.cs (the strokes and stains are the floor pass: DrawSpiritFloor)
            d[(int)FxKind.AmmoHit] = d[(int)FxKind.AmmoSwat] = d[(int)FxKind.AmmoWave] = (fx, f, t) => { };  // drawn with the moves (Views/Models/AmmoMoves.cs: OaDraw)
            d[(int)FxKind.TwinBlast] = (fx, f, t) => { if (!Ef3D) DrawFragBlast(fx, Mathf.Clamp01(fx.T / 0.35f)); };  // (the 3D view's: Views/Models/TwinRifleMoves.cs)
            d[(int)FxKind.BothBarrels] = d[(int)FxKind.DragonBreath] = (fx, f, t) => { };  // (the 3D view's: Views/Models/DoubleBarrelMoves.cs)
            d[(int)FxKind.BulwarkStep] = (fx, f, t) => DrawBulwarkStepFx(fx);  // BulwarkBarrierLook.cs
            d[(int)FxKind.BulwarkRepulse] = (fx, f, t) => DrawBulwarkRepulseFx(fx);  // BulwarkBarrierLook.cs
            d[(int)FxKind.BulwarkBlock] = (fx, f, t) => DrawBulwarkBlockFx(fx);  // BulwarkBarrierLook.cs
            d[(int)FxKind.BulwarkThrow] = (fx, f, t) => DrawBulwarkThrowFx(fx);  // BulwarkBarrierLook.cs
            d[(int)FxKind.GaleCatch] = (fx, f, t) => DrawGaleCatchFx(fx);  // GaleWallLook.cs
            d[(int)FxKind.GaleBlast] = (fx, f, t) => DrawGaleBlastFx(fx);  // GaleWallLook.cs
            d[(int)FxKind.GlassMote] = (fx, f, t) => DrawGlassMoteFx(fx);  // SanctumGlassLook.cs
            d[(int)FxKind.GlassShatter] = (fx, f, t) => DrawGlassShatterFx(fx);  // SanctumGlassLook.cs
            d[(int)FxKind.WwSplash] = (fx, f, t) => DrawWwSplashFx(fx);  // WaterWardLook.cs
            d[(int)FxKind.WwBurst] = (fx, f, t) => DrawWwBurstFx(fx);  // WaterWardLook.cs
            d[(int)FxKind.CoverFold] = (fx, f, t) => DrawCoverFoldFx(fx);  // DeployableCoverLook.cs
            d[(int)FxKind.ClaymoreBlast] = (fx, f, t) => DrawClaymoreBlastFx(fx);  // ClaymoreLook.cs
            d[(int)FxKind.RocketBlast] = (fx, f, t) => DrawRocketBlastFx(fx);  // RocketDropLook.cs
            d[(int)FxKind.AdrenalineDart] = d[(int)FxKind.DecoyBonk] = d[(int)FxKind.DecoyHit] = (fx, f, t) => { };  // drawn with the moves, like those below (Views/Models/HealerSoldierMoves.cs)
            d[(int)FxKind.MedPill] = (fx, f, t) => DrawMedPillFx(fx);
            d[(int)FxKind.MedPillLand] = d[(int)FxKind.PulseBeat] = d[(int)FxKind.PulseClose] = d[(int)FxKind.PulseFist] = (fx, f, t) => { if (!fxOn) DrawFxRing(fx, f, t); };
            d[(int)FxKind.DecoyPop] = (fx, f, t) => DrawDecoyPopFx(fx);  // DecoyDummyLook.cs
            d[(int)FxKind.DecoyFold] = (fx, f, t) => DrawDecoyFoldFx(fx);  // DecoyDummyLook.cs
            d[(int)FxKind.WindCatch] = (fx, f, t) => DrawWindCatch(fx);  // WindClashLook.cs
            d[(int)FxKind.TessenStep] = (fx, f, t) => DrawTessenStep(fx);  // TwinTessenLook.cs
            d[(int)FxKind.TessenPetals] = (fx, f, t) => DrawTessenPetals(fx);
            d[(int)FxKind.TessenCrane] = (fx, f, t) => DrawTessenCrane(fx);
            d[(int)FxKind.HeartDrops] = (fx, f, t) => DrawHeartDrops(fx);  // HeartFlailLook.cs
            d[(int)FxKind.HeartPulse] = (fx, f, t) => DrawHeartPulse(fx);
            d[(int)FxKind.HeartBurst] = (fx, f, t) => DrawHeartBurst(fx);
            d[(int)FxKind.Skeet] = (fx, f, t) => { if (!In3D) DrawSkeetShot(fx); };  // ShockGrenadeLook.cs (3D: ScatterMoves.cs)
            d[(int)FxKind.Calling] = (fx, f, t) => { if (!In3D) DrawFlakBlast(fx, Mathf.Clamp01(fx.T / 0.3f)); };  // (3D: Views/Models/CallingMoves.cs)
            d[(int)FxKind.FlakBurst] = (fx, f, t) => { if (!In3D) DrawFlakBlast(fx, Mathf.Clamp01(fx.T / 0.3f)); };  // TankGunLooks.cs (3D: FlakMoves.cs)
            d[(int)FxKind.SmgPop] = (fx, f, t) => { };  // over the arena: DrawSmgMoves (Views/Models/SmgMoves.cs)
            d[(int)FxKind.ScatterSlam] = (fx, f, t) => { };  // drawn with the moves (Views/Models/ScatterMoves.cs: ScDraw)
            d[(int)FxKind.NadeBlast] = (fx, f, t) => { if (!In3D) DrawGlBlast(fx, f); };  // GrenadeLauncherLook.cs (3D: Views/Models/NadeMoves.cs)
            d[(int)FxKind.JuggShard] = (fx, f, t) => DrawJuggShardFx(fx);  // JuggernautLook.cs
            d[(int)FxKind.BossBeam] = (fx, f, t) => DrawBossBeamFx(fx);  // BossBeamLook.cs
            d[(int)FxKind.RedWarn] = (fx, f, t) => DrawRedWarnFx(fx);  // RedVolleyLook.cs
            d[(int)FxKind.TaserHit] = (fx, f, t) => DrawTaserHitFx(fx);  // TaserLook.cs
            d[(int)FxKind.VenomDart] = (fx, f, t) => DrawVenomDartFx(fx);  // PoisonDartLook.cs, like the one below
            d[(int)FxKind.VenomSpread] = (fx, f, t) => DrawVenomSpreadFx(fx);
            d[(int)FxKind.PactBind] = (fx, f, t) => DrawPactBindFx(fx, f, t);  // ForcePactLook.cs, like the three below
            d[(int)FxKind.PactSnap] = (fx, f, t) => DrawPactSnapFx(fx, f);
            d[(int)FxKind.PactDissolve] = (fx, f, t) => DrawPactDissolveFx(fx, f);
            d[(int)FxKind.PactRise] = (fx, f, t) => DrawPactRiseFx(fx, f);
            d[(int)FxKind.TitheSnap] = (fx, f, t) => { if (!MsThings) DrawTitheSnapFx(fx, f); };  // VeinTitheLook.cs (this and the two below in the 3D view: OpenHeartMoves.cs)
            d[(int)FxKind.TitheCrush] = (fx, f, t) => { if (!MsThings) DrawTitheBurstFx(fx); };
            d[(int)FxKind.TitheBurst] = (fx, f, t) => { if (!MsThings) DrawTitheBurstFx(fx); };
            d[(int)FxKind.Exsanguinate] = (fx, f, t) => { };  // over the arena: DrawExsanguinate (ExsanguinateLook.cs)
            d[(int)FxKind.RainRelease] = (fx, f, t) => DrawRainReleaseFx(fx, f);  // SanguineRainLook.cs
            d[(int)FxKind.HarvestThrow] = (fx, f, t) => DrawHarvestThrowFx(fx);  // CrimsonHarvestLook.cs
            d[(int)FxKind.ThugSlam] = (fx, f, t) => { };  // TbDraw (Views/Models/ThugMoves.cs)
            d[(int)FxKind.TitanSlam] = (fx, f, t) => DrawTitanFx(fx, false);  // TitanLook.cs (its rubble is the floor pass: DrawTitanFloor)
            d[(int)FxKind.BurrowSnap] = (fx, f, t) => DrawBurrowSnapFx(fx);  // BurrowerLook.cs
            d[(int)FxKind.ShellPop] = (fx, f, t) => DrawShellPopFx(fx, f);
            d[(int)FxKind.MartyrCast] = (fx, f, t) => DrawMartyrFx(fx, f);  // MartyrLook.cs
            d[(int)FxKind.Drain] = (fx, f, t) => { if (!CrpFx(fx)) DrawDrainFx(fx, f); };  // (Sacrificial Ritual's kills: Views/Models/CrimsonReaper.cs)
            d[(int)FxKind.BloodSeed] = (fx, f, t) => DrawBloodSeedFx(fx, f);  // BloodGardenLook.cs
            d[(int)FxKind.DebtCoin] = (fx, f, t) => DrawDebtCoinFx(fx, f);  // BloodDebtLook.cs
            d[(int)FxKind.DebtSettle] = (fx, f, t) => DrawDebtSettleFx(fx, f);  // BloodDebtLook.cs (its stamp is on the HUD)
            d[(int)FxKind.VeinRush] = (fx, f, t) => DrawVeinRushFx(fx, t);  // VeinRushLook.cs
            d[(int)FxKind.GauntletThrow] = (fx, f, t) => DrawGauntletThrowFx(fx, t);  // KnightDpsLook.cs
            d[(int)FxKind.GauntletCharge] = (fx, f, t) => DrawGauntletChargeFx(fx, t);
            d[(int)FxKind.GauntletBowl] = (fx, f, t) => DrawGauntletBowlFx(fx);
            d[(int)FxKind.GauntletImpact] = (fx, f, t) => DrawGauntletImpactFx(fx);
            d[(int)FxKind.GauntletBack] = (fx, f, t) => DrawGauntletBackFx(fx, t);
            d[(int)FxKind.DiveRush] = (fx, f, t) => DrawDiveRushFx(fx, t);  // KnightDpsLook.cs
            d[(int)FxKind.DiveHit] = (fx, f, t) => DrawDiveHitFx(fx);
            d[(int)FxKind.DiveReset] = (fx, f, t) => DrawDiveResetFx(fx, t);
            d[(int)FxKind.BridgeSpark] = (fx, f, t) => DrawBridgeSparkFx(fx);  // DrawbridgeLook.cs
            d[(int)FxKind.BathHeal] = DrawFxBathHeal;
            d[(int)FxKind.DragonBite] = DrawFxDragonBite;
            d[(int)FxKind.Cauterize] = (fx, f, t) => DrawCauterizeFx(fx);  // CauterizeLook.cs
            d[(int)FxKind.BreachSmash] = (fx, f, t) => DrawBreachFx(fx);  // EngineerLook.cs
            d[(int)FxKind.FistShove] = (fx, f, t) => DrawFistShoveFx(fx, f);  // EngineerBotLook.cs
            d[(int)FxKind.FanDownburst] = d[(int)FxKind.FanHit] = d[(int)FxKind.FanStep] = d[(int)FxKind.FanWhirl] = d[(int)FxKind.GreatFan] = d[(int)FxKind.GreatFanSweep] = (fx, f, t) => { };  // over the arena: DrawFans (Views/Models/FanMoves.cs)
            d[(int)FxKind.BotRam] = (fx, f, t) => DrawBotRamFx(fx, f);
            d[(int)FxKind.BotTriage] = (fx, f, t) => DrawBotTriageFx(fx, f);
            d[(int)FxKind.BotOverdrive] = (fx, f, t) => DrawBotOverdriveFx(fx, f);
            d[(int)FxKind.RodBolt] = (fx, f, t) => DrawRodBoltFx(fx);  // LightningRodLook.cs
            d[(int)FxKind.RodArc] = (fx, f, t) => DrawRodArcFx(fx);
            d[(int)FxKind.RodGround] = DrawFxRodGround;
            d[(int)FxKind.PhalanxSpark] = (fx, f, t) => DrawPhalanxSparkFx(fx);  // BonePhalanxLook.cs
            d[(int)FxKind.PhalanxBreak] = (fx, f, t) => DrawPhalanxBreakFx(fx);
            d[(int)FxKind.PhalanxJab] = DrawFxPhalanxJab;
            d[(int)FxKind.CaltropHit] = (fx, f, t) => DrawCaltropHitFx(fx);  // CaltropRunLook.cs
            d[(int)FxKind.CaltropRun] = (fx, f, t) => DrawCaltropRunFx(fx);
            d[(int)FxKind.CaltropBreak] = (fx, f, t) => DrawCaltropBreakFx(fx);
            d[(int)FxKind.VeinCut] = (fx, f, t) => DrawVeinCutFx(fx, t);  // VeinRushLook.cs
            d[(int)FxKind.ClotShatter] = (fx, f, t) => DrawClotShatterFx(fx);  // ClotCrystalsLook.cs
            d[(int)FxKind.ThornBloom] = (fx, f, t) => DrawThornBloomFx(fx);  // ThornBloomLook.cs
            d[(int)FxKind.ThornNeedle] = (fx, f, t) => DrawThornNeedleFx(fx);
            d[(int)FxKind.ThornTendril] = (fx, f, t) => DrawThornTendrilFx(fx, t);
            d[(int)FxKind.WallGrab] = (fx, f, t) => DrawWallGrabFx(fx);  // BloodWallLook.cs
            d[(int)FxKind.WallSplash] = (fx, f, t) => DrawWallSplashFx(fx, f);  // BloodWallLook.cs
            d[(int)FxKind.Link] = DrawFxLink;
            d[(int)FxKind.ChakraThread] = (fx, f, t) => DrawChakraThreadFx(fx, t);  // Chakra Reserves (ChakraReservesLook.cs)
            d[(int)FxKind.Callout] = (fx, f, t) => DrawTankCastFx(fx);  // Roar's floor look (TankLooks.cs); the name over the caster is on the HUD (AbilityLooks.cs)
            d[(int)FxKind.Repulse] = (fx, f, t) => DrawRepulseFx(fx, f);
            d[(int)FxKind.Knock] = (fx, f, t) => DrawKnockFx(fx);
            d[(int)FxKind.RockBack] = (fx, f, t) => { };  // the figure rocks (RockBackLook.cs)
            d[(int)FxKind.BullCharge] = (fx, f, t) => DrawBulldoze(fx);  // flat; TankLooks.cs (3D: BulldozeMoves.cs)
            d[(int)FxKind.BarrierBlast] = (fx, f, t) => DrawBarrierBlastFx(fx);  // BarrierLook.cs
            d[(int)FxKind.IronLion] = (fx, f, t) => IlFlat(fx);  // the Tank Soldier's Roar (Views/Models/IronLion.cs)
            d[(int)FxKind.BarrierPush] = (fx, f, t) => DrawBarrierPushFx(fx, f);  // BarrierLook.cs
            d[(int)FxKind.TreantStep] = (fx, f, t) => DrawTreantStepFx(fx);  // RootLook.cs (the 3D view: TreantRodMoves.cs)
            d[(int)FxKind.Strike] = (fx, f, t) => DrawStrikeFx(fx, f);  // NimbusLook.cs
            d[(int)FxKind.NimbusStrike] = (fx, f, t) => DrawNimbusStrikeFx(fx);  // NimbusLook.cs
            d[(int)FxKind.NimbusStorm] = DrawFxNimbusStorm;
            d[(int)FxKind.Lifeline] = (fx, f, t) => DrawLifelineFx(fx);  // LifelineLook.cs
            d[(int)FxKind.Meteor] = (fx, f, t) => DrawMeteorFx(fx);  // MeteorLook.cs
            d[(int)FxKind.Tsunami] = (fx, f, t) => DrawTsunamiFx(fx, t);  // ElementalistLooks.cs
            d[(int)FxKind.DeathLotus] = (fx, f, t) => DrawDeathLotusFx(fx);  // DeathLotusLook.cs
            d[(int)FxKind.CereBlock] = (fx, f, t) => DrawCereBlockFx(fx);  // CeremonialArmorLook.cs
            d[(int)FxKind.CereBreak] = (fx, f, t) => DrawCereBreakFx(fx);
            d[(int)FxKind.RiotBlock] = (fx, f, t) => DrawRiotBlockFx(fx);  // RiotGearLook.cs
            d[(int)FxKind.ShadowStep] = (fx, f, t) => DrawShadowStepFx(fx);  // ShadowStepLook.cs
            d[(int)FxKind.LeapSlam] = (fx, f, t) => DrawLeapSlamFx(fx);  // LeapSlamLook.cs
            d[(int)FxKind.ChainCrack] = d[(int)FxKind.ChainWheel] = d[(int)FxKind.LiveBlast] = d[(int)FxKind.LiveLink] = d[(int)FxKind.LiveRun] = (fx, f, t) => { };  // over the arena: DrawChains (Views/Models/ChainMoves.cs)
            d[(int)FxKind.OrbFlight] = d[(int)FxKind.OrbHeal] = d[(int)FxKind.OrbSpike] = d[(int)FxKind.OrbSwing] = d[(int)FxKind.Supernova] = d[(int)FxKind.SupernovaBlast] = (fx, f, t) => { };  // over the arena: DrawOrbs (Views/Models/OrbMoves.cs)
            d[(int)FxKind.BoneSwing] = (fx, f, t) => { };  // drawn with its swinger (DrawBoneGuard, BoneGuardLook.cs)
            d[(int)FxKind.BoneRise] = (fx, f, t) => DrawBoneRiseFx(fx, f, t);  // BoneGuardLook.cs
            d[(int)FxKind.BoneCrumble] = (fx, f, t) => DrawBoneCrumbleFx(fx, f, t);
            d[(int)FxKind.BoneFuse] = (fx, f, t) => DrawBoneFuseFx(fx, f, t);
            d[(int)FxKind.BoneSlam] = (fx, f, t) => DrawBoneSlamFx(fx, f, t);
            d[(int)FxKind.Heartline] = d[(int)FxKind.Lamprey] = (fx, f, t) => { };  // over the arena: DrawVeins (Views/Models/VeinMoves.cs)
            d[(int)FxKind.SwallowWhole] = d[(int)FxKind.Thresh] = (fx, f, t) => { };  // over the arena: DrawLeeches (Views/Models/LeechMoves.cs)
            d[(int)FxKind.MortarShell] = d[(int)FxKind.MortarWind] = d[(int)FxKind.RedLeap] = (fx, f, t) => { };  // over the arena: DrawGore (Views/Models/GoreMoves.cs)
            d[(int)FxKind.CrimsonMaw] = d[(int)FxKind.VolleyBurst] = d[(int)FxKind.VolleyGift] = d[(int)FxKind.VolleyHop] = d[(int)FxKind.VolleySwing] = (fx, f, t) => { };  // over the arena: DrawVolleys (Views/Models/SanguineMoves.cs)
            d[(int)FxKind.ArcTag] = (fx, f, t) => DrawArcLockFlatFx(fx);  // Arc Lightning's lock-on chain with Visual effects off (ArcLockLook.cs)
            d[(int)FxKind.ArcLink] = (fx, f, t) => DrawArcLockFlatFx(fx);  // Arc Lightning's lock-on chain with Visual effects off (ArcLockLook.cs)
            d[(int)FxKind.ArcFork] = (fx, f, t) => DrawArcLockFlatFx(fx);  // Arc Lightning's lock-on chain with Visual effects off (ArcLockLook.cs)
            d[(int)FxKind.RailBeam] = (fx, f, t) => DrawRailBeamFx(fx);  // RailBeamLook.cs
            d[(int)FxKind.HeatDump] = (fx, f, t) => DrawHeatDumpFx(fx);
            d[(int)FxKind.TwinStep] = (fx, f, t) => DrawTwinStepFx(fx);  // TwinBladesLook.cs
            d[(int)FxKind.NunStep] = (fx, f, t) => DrawNunStepFx(fx);  // the Nunchaku's hits from above (NunchakuLook.cs; the 3D view's: NunchakuFxLook.cs)
            d[(int)FxKind.BoStep] = (fx, f, t) => DrawBoStepFx(fx);  // the Bo Staff's, flat or plain (BoStaffLook.cs; the 3D view's: BoStaffFxLook.cs)
            d[(int)FxKind.NodStep] = (fx, f, t) => DrawNodStepFx(fx);  // the Nodachi's crescents and streaks (NodachiLook.cs; the 3D view's: NodachiFxLook.cs)
            d[(int)FxKind.VgStep] = (fx, f, t) => DrawVgStepFx(fx);  // the Vowguard's cuts, lanes, pulses (VowguardLook.cs)
            d[(int)FxKind.VgWall] = (fx, f, t) => DrawVgWallFx(fx);  // Rampart's wall (the standing light: VgDraw, VowguardFxLook.cs)
            d[(int)FxKind.NunSwat] = (fx, f, t) => DrawNunSwatFx(fx);  // a shot turned round (NunchakuLook.cs)
            d[(int)FxKind.KnuckleSlam] = (fx, f, t) => DrawKnuckleSlamFx(fx);  // ArcKnucklesLook.cs
            d[(int)FxKind.KnuckleArc] = (fx, f, t) => DrawKnuckleArcFx(fx);
            d[(int)FxKind.LightStep] = (fx, f, t) => DrawLightStepFx(fx);  // LightbringerLook.cs
            d[(int)FxKind.StaffGather] = (fx, f, t) => DrawStaffPlain(fx);  // QuarterstaffLook.cs
            d[(int)FxKind.StaffStep] = (fx, f, t) => DrawStaffPlain(fx);
            d[(int)FxKind.SearingDawn] = (fx, f, t) => DrawSearingDawnFx(fx);
            d[(int)FxKind.LightShaft] = (fx, f, t) => DrawLightShaftFlat(fx);  // (the standing light: LbDraw, LightbringerFxLook.cs)
            d[(int)FxKind.LightMark] = DrawFxLightMark;
            d[(int)FxKind.TwinFang] = (fx, f, t) => DrawTwinFangFx(fx);
            d[(int)FxKind.LashStep] = (fx, f, t) => DrawLashStepFx(fx);  // BloodLashFxLook.cs (in the 3D view: LashMoves.cs)
            d[(int)FxKind.LashMark] = d[(int)FxKind.LashHit] = d[(int)FxKind.LashRip] = (fx, f, t) => { };  // drawn with the moves (BlDraw)
            d[(int)FxKind.LanceStep] = (fx, f, t) => DrawLanceStepFx(fx);  // LanceLook.cs
            d[(int)FxKind.LanceHook] = (fx, f, t) => DrawLanceHookFx(fx);
            d[(int)FxKind.KusariHit] = (fx, f, t) => DrawKusariHitFx(fx, f);
            d[(int)FxKind.LanceSpark] = (fx, f, t) => DrawLanceSparkFx(fx);
            d[(int)FxKind.LanceImpact] = (fx, f, t) => DrawLanceImpactFx(fx);
            d[(int)FxKind.GrappleHook] = (fx, f, t) => DrawGrappleFx(fx);  // GrappleLook.cs
            return d;
        }

        void DrawFxBoom(Effect fx, float f, float t)
        {
            if (CfLook && CfIsBile(fx))
                return;  // (Swallow's, its own splash: Views/Models/CardBossMoves.cs)
            if (HgBoom(fx))
                return;  // (a Blood Totem burst: HeartgripLook.cs)
            if (IsAirBoom(fx))
            {
                Arc(fx.Pos, fx.Radius * EaseOut3(f), 3f, FragGold.WithAlpha(0.9f * (1f - f)), 40);  // how far it reaches; the rest: AirBlast (Views/Models/StrikeFx.cs)
                return;
            }
            if (IsGrenadeBoom(fx))
            {
                DrawFragBlast(fx, f);  // SoldierLooks.cs
                return;
            }
            if (IsFlakBoom(fx))
            {
                DrawFlakBlast(fx, f);  // TankGunLooks.cs
                return;
            }
            if (IsTankBoom(fx))
            {
                DrawTankBlast(fx, f);  // LiteralTankLook.cs
                return;
            }
            if (IsGlBoom(fx))
            {
                DrawGlBlast(fx, f);  // GrenadeLauncherLook.cs
                return;
            }
            Circle(fx.Pos, fx.Radius * (0.4f + 0.6f * f), fx.Color.WithAlpha(0.35f * (1f - f)), 24);
            Arc(fx.Pos, fx.Radius * (0.5f + f), 3f, fx.Color.WithAlpha(1f - f), 32);
        }

        void DrawFxRing(Effect fx, float f, float t)
        {
            if (IsFrostNova(fx))
            {
                return;  // drawn on the floor, under everything: DrawFrostNovaGround (FrostNovaLook.cs)
            }
            if (IsGlacialTomb(fx))
            {
                DrawGlacialTomb(fx);  // GlacialTombLook.cs
                return;
            }
            if (CrpFx(fx))
                return;  // (Sacrificial Ritual's: Views/Models/CrimsonReaper.cs)
            if (ThdFx(fx))
                return;  // (Lightning Rod's cast: Views/Models/Thunderhead.cs)
            if (HgRing(fx))
                return;  // (a Blood Totem planted: HeartgripLook.cs)
            if (IsLifelinePlain(fx))
                return;  // Lifeline's plain ring: its look draws from FxKind.Lifeline (LifelineLook.cs)
            if (IsShadowStepPlain(fx))
                return;  // the Shadow Step's plain ring: its look draws from FxKind.ShadowStep (ShadowStepLook.cs)
            Arc(fx.Pos, fx.Radius * (0.2f + 0.8f * f), 4f, fx.Color.WithAlpha(1f - f), 64);
        }

        static bool SameInk(Rgba a, Rgba b) => Mathf.Abs(a.R - b.R) + Mathf.Abs(a.G - b.G) + Mathf.Abs(a.B - b.B) < 0.03f;
        static bool IsRiser(Effect fx) => SameInk(fx.Color, Zombies.RiserInk);
        static bool IsBotPick(Effect fx) => SameInk(fx.Color, Kits.Get(MinionKind.AssaultBot).Color) || SameInk(fx.Color, Kits.Get(MinionKind.MedicBot).Color) || SameInk(fx.Color, Kits.Get(MinionKind.TankBot).Color);

        /// Where something comes down, for as long as it's on its way.
        void DrawFxTarget(Effect fx, float f, float t)
        {
            bool blow = !IsBotPick(fx) && !IsRiser(fx);  // (a robot of yours sent at an enemy, a zombie about to get up: their own colours)
            ZnWarnDisc(fx.Pos, fx.Radius, f, blow && ZnLate(f), t, 1f, -1, blow ? (Rgba?)null : fx.Color);
        }

        void DrawFxSlash(Effect fx, float f, float t)
        {
            if (IsShadowStepPlain(fx))
                return;  // the Shadow Step's strike is drawn by its look
            DrawSlashFx(fx, f, t);
        }

        void DrawFxClaw(Effect fx, float f, float t)
        {
            if (fxOn && IsBearClaw(fx))
                DrawBearClawFx(fx);  // BearLooks.cs
            else
                DrawClawFx(fx, f);
        }

        void DrawFxHammerThrow(Effect fx, float f, float t)
        {
            return;  // a move of the body (Views/Models/StormMoves.cs)
        }

        void DrawFxKatanaHop(Effect fx, float f, float t)
        {
            return;  // all light (KatanaLook.cs DrawKatanaGlow); the Burst's rippling ground is DrawGroundRipples
        }

        void DrawFxBathHeal(Effect fx, float f, float t)
        {
            return;  // a Bloodbath tick's heal: a number on the HUD (BloodbathLook.cs DrawBathPops)
        }

        void DrawFxDragonBite(Effect fx, float f, float t)
        {
            return;  // drawn with its dragon (DragonsDogmaLook.cs)
        }

        void DrawFxRodGround(Effect fx, float f, float t)
        {
            return;  // its grey number is on the HUD (LightningRodLook.cs DrawRodPops)
        }

        void DrawFxPhalanxJab(Effect fx, float f, float t)
        {
            return;  // drawn as the skeleton's spear thrust (BonePhalanxLook.cs DrawPhalanx)
        }

        void DrawFxLink(Effect fx, float f, float t)
        {
            if (!IsLifelinePlain(fx))  // (Lifeline's own beams: LifelineLook.cs)
                DrawLinkFx(fx, f);  // AbilityLooks.cs
        }

        void DrawFxNimbusStorm(Effect fx, float f, float t)
        {
            return;  // drawn with its cloud (NimbusLook.cs DrawNimbus)
        }

        void DrawFxLightMark(Effect fx, float f, float t)
        {
            if (!Juicy)
                DrawLightMark(fx);  // LightbringerFxLook.cs (in the glow pass when Visual effects are on)
        }

        /// A parry shield breaking: cracks flash across it, then it bursts into jagged pieces with sparks.
        /// The pieces come from a generator seeded by where it broke, so everyone sees the same burst.
        /// The Air Cannon's blast: a cone of air that flashes, then pressure waves rolling out to its reach,
        /// with streaks flying along it. Pos is the gun, Pos2 the reach along the aim, Radius half the cone.
        static readonly Rgba KnockDust = new Rgba(0.78f, 0.72f, 0.62f);

        /// A push sliding (Knock.cs): Pos where it was hit, Pos2 where it ends up, Radius the enemy's size. An impact
        /// puff where it was hit, a motion streak behind the enemy as it slides (following the same path and timing as
        /// the host's TickKnock), and puffs of dust kicked up along the way that linger and fade.
        void DrawKnockFx(Effect fx)
        {
            V2 path = fx.Pos2 - fx.Pos;
            float len = path.Length;
            if (len < 1f)
                return;
            V2 dir = path / len, side = dir.Orthogonal();
            float r = Mathf.Max(6f, fx.Radius), slide = Game.KnockTime;
            float head = Mathf.Clamp01(fx.T / slide), tail = Mathf.Clamp01((fx.T - 0.1f) / slide);
            float fade = 1f - Mathf.Clamp01((fx.T - slide) / (fx.Dur - slide));
            // Impact: a quick ring and a flash on the side it was hit from.
            if (fx.T < 0.18f)
            {
                float k = fx.T / 0.18f;
                Arc(fx.Pos, r + 4f + 16f * k, 3f * (1f - k) + 1f, Rgba.White.WithAlpha(0.7f * (1f - k)), 18);
                Circle(fx.Pos - dir * r * 0.6f, r * 0.55f * (1f - k), Rgba.White.WithAlpha(0.45f * (1f - k)), 10);
            }
            // The streak: a band from tail to head, wide at the head, in the enemy's colour going pale.
            V2 h = fx.Pos + path * head, tl = fx.Pos + path * tail;
            if ((h - tl).Length > 1f && fade > 0f)
            {
                var col = fx.Color.Mix(Rgba.White, 0.5f);
                if (Ef3D)  // (streaks all round the body, from thin tails)
                    for (int i = 0; i < 7; i++)
                    {
                        float ang = 0.35f + i * MathX.Tau / 7f, o = Mathf.Cos(ang) * r * 0.7f, z = 20f + Mathf.Sin(ang) * Mathf.Min(17f, r * 0.8f), back = 0.12f * (i % 3);
                        EfStick(EfV(V2.Lerp(tl, h, back) + side * (o * 0.35f), 18f), EfV(h + side * o, z), 0.3f, 2.6f, col.WithAlpha(0f), col.WithAlpha(0.42f * fade));
                    }
                else
                {
                    SetColor(col.WithAlpha(0.32f * fade));
                    Tri(tl, h + side * r * 0.8f, h - side * r * 0.8f);
                    for (int i = -1; i <= 1; i += 2)  // two thin speed lines at its edges
                        Line(tl + side * (i * r * 0.35f), h + side * (i * r * 0.7f), 1.5f, Rgba.White.WithAlpha(0.35f * fade));
                }
            }
            // Dust kicked up behind it: each puff starts when the enemy passes, grows and fades.
            for (int i = 0; i < 4; i++)
            {
                float at = 0.15f + 0.22f * i;
                if (head < at)
                    break;
                float age = fx.T - at * slide, life = fx.Dur - at * slide;
                float k = Mathf.Clamp01(age / life);
                if (k >= 1f)
                    continue;
                V2 c = fx.Pos + path * at + side * ((i % 2 == 0 ? 1f : -1f) * r * 0.5f) - dir * (4f * k);
                Circle(c, r * (0.35f + 0.5f * k), KnockDust.WithAlpha(0.3f * (1f - k)), 10);
            }
        }

        void DrawRepulseFx(Effect fx, float f)
        {
            if (fxOn)
            {
                DrawRepulseBlast(fx, f);  // the cannon blast (AirCannonLook.cs); with Visual effects off, the plain cone below
                return;
            }
            f = Mathf.Min(1f, f * (Game.RepulseFxTime / 0.35f));  // (the effect lives longer now, for the smoke; this look keeps its timing)
            V2 c = fx.Pos, mid = fx.Pos2 - fx.Pos;
            float aim = mid.Angle, reach = mid.Length, half = fx.Radius;
            var col = fx.Color;
            if (f < 0.25f)  // the cone flashes
            {
                float k = 1f - f / 0.25f;
                SetColor(col.WithAlpha(0.22f * k));
                for (int i = 0; i < 10; i++)
                {
                    float a0 = aim - half + 2f * half * i / 10f, a1 = aim - half + 2f * half * (i + 1) / 10f;
                    Tri(c, c + V2.FromAngle(a0) * reach, c + V2.FromAngle(a1) * reach);
                }
            }
            for (int k = 0; k < 3; k++)  // pressure waves
            {
                float g = Mathf.Clamp01(f * 1.6f - k * 0.18f);
                if (g <= 0f || g >= 1f)
                    continue;
                Arc(c, 20f + (reach - 20f) * g, 5f * (1f - g) + 1.5f, col.Mix(Rgba.White, 0.4f).WithAlpha(0.85f * (1f - g)), 14, aim - half, 2f * half);
            }
            for (int i = 0; i < 7; i++)  // streaks
            {
                float a = aim - half * 0.85f + 1.7f * half * i / 6f, d0 = reach * (0.2f + 0.8f * f), d1 = d0 + 30f;
                Line(c + V2.FromAngle(a) * d0, c + V2.FromAngle(a) * Mathf.Min(reach, d1), 2f, Rgba.White.WithAlpha(0.6f * (1f - f)));
            }
        }

        /// A small repeatable random number in [0, 1) from seed (xorshift), advancing it. The effects that crackle the same
        /// way each frame use it (no closure allocated per effect per frame).
        static float XorRand(ref uint seed)
        {
            seed ^= seed << 13;
            seed ^= seed >> 17;
            seed ^= seed << 5;
            return (seed & 0xFFFFFF) / 16777216f;
        }
        void DrawShatterFx(Effect fx, float f)
        {
            V2 c = fx.Pos, mid = fx.Pos2 - fx.Pos;
            float aim = mid.Angle, rr = mid.Length, half = fx.Radius, from = aim - half, span = half * 2f;
            float r0 = rr - 7f, r1 = rr + 9f;
            uint seed = (uint)((int)fx.Pos.X * 73856093 ^ (int)fx.Pos.Y * 19349663) | 1u;
            const float crackEnd = 0.18f;
            if (f < crackEnd)  // the shield whitens and cracks run across it
            {
                float k = f / crackEnd;
                Arc(c, rr, 14f, fx.Color.Mix(Rgba.White, 0.5f).WithAlpha(0.6f), 20, from, span);
                Arc(c, rr + 7f, 4f, Rgba.White.WithAlpha(0.95f), 20, from, span);
                for (int n = 0; n < 5; n++)
                {
                    float a = from + span * (0.1f + 0.8f * XorRand(ref seed)), rad = r1 + 1f;
                    V2 prev = c + V2.FromAngle(a) * rad;
                    for (int s = 1; s <= 3; s++)
                    {
                        rad = r1 + 1f - (r1 - r0 + 2f) * s / 3f * Mathf.Min(1f, k * 1.4f);
                        a += (XorRand(ref seed) - 0.5f) * 0.25f;
                        V2 next = c + V2.FromAngle(a) * rad;
                        Line(prev, next, 1.6f, Rgba.White.WithAlpha(0.6f + 0.4f * k));
                        prev = next;
                    }
                }
                return;
            }
            float g = (f - crackEnd) / (1f - crackEnd);
            float e = 1f - (float)Math.Pow(1f - g, 2.6f), fade = Mathf.Max(0f, 1f - (float)Math.Pow(g, 1.4f));
            Circle(c + V2.FromAngle(aim) * rr, (r1 - r0) * (0.4f + 0.5f * e), new Rgba(0.67f, 0.9f, 1f, 0.3f * (1f - g) * (1f - g)), 20);  // burst glow
            var bright = fx.Color.Mix(Rgba.White, 0.7f).WithAlpha(fade);
            for (int n = 0; n < 10; n++)  // sparks
            {
                V2 d = V2.FromAngle(aim + (XorRand(ref seed) - 0.5f) * span * 1.3f);
                V2 tip = c + d * (rr + (40f + 50f * XorRand(ref seed)) * e);
                Line(tip - d * 7f * (1f - g), tip, 2f, bright);
            }
            const int pieces = 9;
            var edges = new float[pieces + 1];
            for (int i = 1; i < pieces; i++)
                edges[i] = (i + (XorRand(ref seed) - 0.5f) * 0.6f) / pieces;
            edges[pieces] = 1f;
            for (int i = 0; i < pieces; i++)
            {
                float a0 = from + span * edges[i] + 0.02f, a1 = from + span * edges[i + 1] - 0.02f;
                float speed = 40f + 25f * XorRand(ref seed), spin = (XorRand(ref seed) - 0.5f) * 5f;
                V2 off = V2.FromAngle((a0 + a1) / 2f + (XorRand(ref seed) - 0.5f) * 0.4f) * (speed * e);
                DrawShieldPiece(c, a0, a1, r0 + 2f * XorRand(ref seed), r1 - 2f * XorRand(ref seed), off, spin * e, (a1 - a0) * 0.25f, fx.Color.WithAlpha(0.55f * fade), bright);
            }
        }

        /// One curved piece of a broken shield (angles a0..a1, radii r0..r1, pointed sides), moved by off and
        /// turned by rot around its own middle.
        void DrawShieldPiece(V2 c, float a0, float a1, float r0, float r1, V2 off, float rot, float jag, Rgba fill, Rgba edge)
        {
            const int n = 4;
            float rm = (r0 + r1) / 2f;
            V2 mid = c + V2.FromAngle((a0 + a1) / 2f) * rm;
            var pts = new V2[2 * n + 4];
            int m = 0;
            for (int i = 0; i <= n; i++)
                pts[m++] = c + V2.FromAngle(a0 + (a1 - a0) * i / n) * r1;
            pts[m++] = c + V2.FromAngle(a1 + jag) * rm;
            for (int i = n; i >= 0; i--)
                pts[m++] = c + V2.FromAngle(a0 + (a1 - a0) * i / n) * r0;
            pts[m++] = c + V2.FromAngle(a0 - jag) * rm;
            float cs = Mathf.Cos(rot), sn = Mathf.Sin(rot);
            for (int i = 0; i < m; i++)
            {
                V2 d = pts[i] - mid;
                pts[i] = mid + off + new V2(d.X * cs - d.Y * sn, d.X * sn + d.Y * cs);
            }
            SetColor(fill);
            for (int i = 0; i < m; i++)
                Tri(mid + off, pts[i], pts[(i + 1) % m]);
            for (int i = 0; i < n; i++)  // bright outer edge
                Line(pts[i], pts[i + 1], 2.5f, edge);
        }

        /// A melee swing: a bright crescent sweeping across the arc, fading out (a jab or thrust is a streak).
        void DrawSlashFx(Effect fx, float f, float t)
        {
            if (DrawSlashE(fx, t))
                return;  // a player's melee swing with Visual effects on: the weapon + energy look (MeleeLooks.cs)
            V2 to = fx.Pos2 - fx.Pos;
            float reach = to.Length, aim = to.Angle, half = fx.Radius;
            if (reach < 1f)
                return;
            if (half < 0f)  // a jab: the blade shoots forward, with speed lines along the cone
            {
                float grow = Mathf.Min(1f, f * 4f), len = reach * (0.3f + 0.7f * grow), fade = 1f - f;
                V2.Axes(aim, out V2 dir, out V2 side);
                V2 tipAt = fx.Pos + dir * len;
                for (int k = -1; k <= 1; k += 2)  // the cone it covers, faintly
                    Line(fx.Pos, fx.Pos + V2.FromAngle(aim + k * -half) * len * 0.9f, 1.5f, fx.Color.WithAlpha(0.25f * fade));
                for (int k = 0; k < 4; k++)  // speed lines
                {
                    float o = (k % 2 == 0 ? 1f : -1f) * (0.35f + 0.15f * k) * (float)Math.Tan(-half) * len * 0.5f;
                    V2 a0 = fx.Pos + dir * len * (0.35f + 0.12f * k) + side * o;
                    Line(a0, a0 + dir * len * 0.25f, 1.5f, Rgba.White.WithAlpha(0.5f * fade));
                }
                Line(fx.Pos, tipAt, 10f * fade + 2f, fx.Color.WithAlpha(0.35f * fade));
                Line(fx.Pos, tipAt - dir * 6f, 3f, Rgba.White.WithAlpha(0.9f * fade));
                SetColor(Rgba.White.WithAlpha(0.95f * fade));
                Tri(tipAt + dir * 8f, tipAt - dir * 4f + side * 6f, tipAt - dir * 4f - side * 6f);
                return;
            }
            if (half < 0.2f)  // a thrust or a lunge: a streak along the line
            {
                Line(fx.Pos, fx.Pos2, 8f * (1f - f), fx.Color.WithAlpha(0.35f * (1f - f)));
                Line(fx.Pos, fx.Pos2, 2.5f, Rgba.White.WithAlpha(0.9f * (1f - f)));
                return;
            }
            float sweep = 2f * half * Mathf.Min(1f, f * 3f);
            float from = half >= MathX.Pi - 0.01f ? aim + t * 6f : aim - half;
            Arc(fx.Pos, reach * 0.78f, reach * 0.4f, fx.Color.WithAlpha(0.28f * (1f - f)), 24, from, sweep);
            Arc(fx.Pos, reach, 3f, Rgba.White.WithAlpha(0.9f * (1f - f)), 24, from, sweep);
        }

        /// Bear Totem: three claw marks rake across the arc (the sign of Radius says which way), over a faint
        /// crescent; they draw on quickly, then fade.
        void DrawClawFx(Effect fx, float f)
        {
            V2 to = fx.Pos2 - fx.Pos;
            float reach = to.Length, aim = to.Angle, half = Mathf.Abs(fx.Radius), side = fx.Radius >= 0f ? 1f : -1f;
            if (reach < 1f)
                return;
            float g = Mathf.Min(1f, f * 4f), fade = 1f - f, sweep = 2f * half * g;
            float from = side > 0f ? aim - half : aim + half - sweep;  // rakes from one side to the other
            Arc(fx.Pos, reach * 0.72f, reach * 0.5f, new Rgba(0.9f, 0.3f, 0.25f, 0.16f * fade), 20, from, sweep);
            for (int k = -1; k <= 1; k++)
            {
                float r = reach * (0.78f + 0.13f * k);
                float lag = (1 - k * side) * 0.06f;  // the marks are staggered a little, like a paw's claws
                float a0 = from + (side > 0f ? 0f : sweep * lag), a1 = sweep * (1f - lag);
                Arc(fx.Pos, r, 4.5f * fade + 1f, fx.Color.WithAlpha(0.9f * fade), 14, a0, a1);
                Arc(fx.Pos, r, 1.5f, new Rgba(0.85f, 0.15f, 0.15f, 0.7f * fade), 14, a0, a1);  // a red core
            }
        }

        /// The Lance: its rectangular hitbox slides out from the Knight, lance tip leading.
        void DrawJabFx(Effect fx, float f)
        {
            if (DrawJabE(fx, Time.unscaledTime))
                return;  // the Lance or the Warhammer with Visual effects on (MeleeLooks.cs)
            if (IsHammerSlam(fx))
            {
                Arc(fx.Pos2, fx.Radius * (0.6f + 0.4f * f), 5f * (1f - f) + 1f, HammerFlash.WithAlpha(0.8f * (1f - f)), 40);  // the Warhammer's Slam with the melee look off: a plain ring
                return;
            }
            V2 to = fx.Pos2 - fx.Pos;
            float reach = to.Length, w = fx.Radius;
            if (reach < 1f)
                return;
            V2 dir = to / reach, side = dir.Orthogonal();
            float g = Mathf.Min(1f, f / 0.35f);
            g = 1f - (1f - g) * (1f - g) * (1f - g);  // fast out, easing in to full reach
            float fade = f < 0.35f ? 1f : 1f - (f - 0.35f) / 0.65f;
            float front = reach * g;
            // The box, from your body to its sliding front edge.
            EfDown();
            V2 a0 = fx.Pos + side * w, a1 = fx.Pos - side * w, b0 = a0 + dir * front, b1 = a1 + dir * front;
            SetColor(fx.Color.WithAlpha(0.2f * fade));
            Tri(a0, b0, b1);
            Tri(a0, b1, a1);
            Line(a0, b0, 1.5f, fx.Color.WithAlpha(0.6f * fade));
            Line(a1, b1, 1.5f, fx.Color.WithAlpha(0.6f * fade));
            Line(b0, b1, 4f, Rgba.White.WithAlpha(0.9f * fade));  // the leading edge
            EfUp();
            // Speed streaks riding along inside it.
            for (int k = 0; k < 4; k++)
            {
                float o = (k - 1.5f) / 1.5f * w * 0.7f, at = front * (0.25f + 0.15f * (k % 2));
                V2 s0 = fx.Pos + dir * at + side * o;
                Line(s0, s0 + dir * front * 0.35f, 1.5f, Rgba.White.WithAlpha(0.45f * fade));
            }
            // The lance itself, slid out with its tip at the front edge.
            V2 tipAt = fx.Pos + dir * front, tail = fx.Pos + dir * Mathf.Max(0f, front - reach * 0.8f);
            Line(tail, tipAt - dir * 10f, 4f, Rgba.White.WithAlpha(0.85f * fade));
            if (EfCrystal(EfV(tipAt - dir * 14f, 17f), EfV(tipAt + dir * 8f, 17f), 5f, Rgba.White.WithAlpha(0.95f * fade), 0.25f, 0.5f))
                return;
            SetColor(Rgba.White.WithAlpha(0.95f * fade));
            Tri(tipAt + dir * 6f, tipAt - dir * 14f + side * 7f, tipAt - dir * 14f - side * 7f);
        }

        /// Jagged lightning between two points.
        void DrawBoltFx(Effect fx, float f)
        {
            if (In3D && fxOn && fx.Color.R == Game.ShockColor.R && fx.Color.G == Game.ShockColor.G && fx.Color.B == Game.ShockColor.B)
                return;  // Skeet's comes down from the grenade (Views/Models/ScatterMoves.cs)
            if (DrawJuicyBolt(fx, f))
                return;  // flickering, with a white-hot core (ShotLooks.cs)
            V2 a = fx.Pos, b = fx.Pos2, n = (b - a).Normalized().Orthogonal();
            V2 prev = a;
            for (int k = 1; k <= 6; k++)
            {
                V2 pt = k == 6 ? b : V2.Lerp(a, b, k / 6f) + n * (((k * 37 + fx.Pos.X) % 17f) - 8.5f);
                Line(prev, pt, 3f, fx.Color.WithAlpha(1f - f));
                prev = pt;
            }
        }

        bool ImCaged()
        {
            foreach (var c in game.Cages.Values)
                if (c.PlayerId == game.MyId)
                    return true;
            return false;
        }

        bool AnyWells()
        {
            foreach (var o in EnemiesOf(EnemyType.GravityWell))
                if (o.Type == EnemyType.GravityWell)
                    return true;
            return false;
        }
    }
}
