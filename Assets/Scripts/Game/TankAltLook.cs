using UnityEngine;

namespace Arena
{
    /// The Tank Soldier's Alt fires (Core/TankAlts.cs): Double Barrel's shells behind you and its blast, the Land Mine gadget's shell lobbed in and
    /// lying armed (ZoneKind.ProximityShell), the Gas Grenade gadget's canister and cloud (ZoneKind.GasGrenade), and a ring under your own feet while the
    /// shell or canister comes back.
    public partial class ArenaApp
    {
        static readonly Rgba GrenadeBody = new Rgba(0.3f, 0.34f, 0.4f), ShockBlue = new Rgba(0.45f, 0.85f, 1f);
        static readonly Rgba MineSteel = new Rgba(0.3f, 0.32f, 0.36f), MineAmber = new Rgba(1f, 0.72f, 0.3f);
        static readonly Rgba GasPale = new Rgba(0.92f, 0.9f, 0.7f), CanisterGrey = new Rgba(0.55f, 0.58f, 0.6f);

        /// Behind you: the Scattergun's three shock grenades as Tesla canisters, prongs pointing away (grey with a glowing coil and a spark between the prongs, lit when loaded, the next one filling ringed by its progress).
        /// Under your own feet: Fire for Effect's or the Beanbag's cooldown filling.
        void DrawTankAltPips(Player p)
        {
            if (p.Downed)
                return;
            if (p.Id == game.MyId)
            {
                float cd = p.Weapon.Id == WeaponId.Implosion ? game.DeadWeightLocalCd / Game.DeadWeightCd : p.Weapon.Id == WeaponId.FlakCannon ? game.FfeLocalCd / Game.FfeWait : p.Weapon.Id == WeaponId.RiotRepeater ? game.BagLocalCd / Game.BagCd
                    : p.Weapon.Id == WeaponId.BoneGuard ? game.BoneFuseLocalCd / Game.BoneFuseCd
                    : p.Weapon.Id == WeaponId.Nimbus ? game.StormLocalCd / Game.NimbusStormCd
                    : p.Weapon.Id == WeaponId.WindClash ? game.WcAltLocalCd(p) / Game.WcAltCd  // (the switch's Tailwind and Thunderclap: WindClash.cs)
                    : p.Weapon.Id == WeaponId.TwinTessen ? p.TtDanceCd / Game.TtDanceCd  // (the Twin Tessen's Swallow Dance: TwinTessen.cs)
                    : p.Weapon.Id == WeaponId.Ofuda ? game.ToriiLocalCd / Game.ToriiCd  // (the Ofuda's Torii Gate: ToriiGate.cs)
                    : p.Weapon.Id == WeaponId.AcupunctureNeedles ? game.StrawDollLocalCd / Game.DollCd  // (the Straw Doll: StrawDoll.cs)
                    : p.Weapon.Id == WeaponId.NeedleSwarm ? p.MaidenCool / Game.MaidenCd  // (the Iron Maiden: NeedleSwarm.cs)
                    : p.Weapon.Id == WeaponId.HiveCenser ? game.HiveLocalCd / Game.HiveCallCd  // (the Hive Censer's Hive Call: HiveCenser.cs)
                    : p.Weapon.Id == WeaponId.StaticShock ? game.ArcLocalCd / Game.CannonCd  // (Static Shock's Arc Cannon: StaticShock.cs)
                    : p.Weapon.Id == WeaponId.WyvernStaff ? game.WyvernSlamLocalCd / Game.WyvernSlamCd
                    : p.Weapon.Id == WeaponId.BumbleRemote ? game.BumbleBurstLocalCd / Game.BumbleBurstCd  // (the Bumble Remote's Swarm Burst: BumbleRemote.cs)
                    : p.Weapon.Id == WeaponId.BloodBlast ? game.TideLocalCd / Game.TideCd
                    : p.Weapon.Id == WeaponId.BearTotem ? game.BearRushLocalCd / Game.BearRushCd  // (the Bear Totem's Bear Rush: BearTotem.cs)
                    : Game.IsBall(p.Weapon.Id) ? game.BallLobLocalCd / Game.BallLobCd  // (the balls' Lob: BallLob.cs)
                    : p.Weapon.Id == WeaponId.FrostLance ? game.WinterfallLocalCd / Game.WfCd  // (the Frost Lance's Winterfall: Winterfall.cs)
                    : p.Weapon.Id == WeaponId.EmbolusSpears ? game.EsGreatLeft / Game.EsGreatCd  // (Great Embolus: EmbolusSpears.cs)
                    : p.Weapon.Id == WeaponId.StormHammer ? game.HammerSlamLeft / Game.HammerSlamCd  // (the Charged Slam: StormHammer.cs)
                    : p.Weapon.Id == WeaponId.Warhammer ? game.HamBatLeft / Game.HamBatCd  // (Batter Up: Warhammer.cs)
                    : p.Weapon.Id == WeaponId.Vowguard ? game.VgAltLocalCd(p) / Game.VgAltCd  // (the switch's Slam and Snap: Vowguard.cs)
                    : p.Weapon.Id == WeaponId.Halberd ? game.HbAltLocalCd(p) / Game.HbAltCd  // (the switch's Hook and Whirl: Halberd.cs)
                    : p.Weapon.Id == WeaponId.FumaShuriken ? game.FumaAltLocalCd(p) / Game.FumaAltCd  // (the switch's Reel In and Fling Off: FumaShuriken.cs)
                    : p.Weapon.Id == WeaponId.Rapier ? game.RapierAltLocalCd(p) / Game.RapierAltCd  // (the switch's Passata and Riposte: Rapier.cs)
                    : p.Weapon.Id == WeaponId.BoStaff ? game.BoChangeLocalCd(p) / Game.BoChangeCd  // (the switch's Pole Kick and Floodgate: BoStaff.cs)
                    : p.Weapon.Id == WeaponId.Nodachi ? game.NodChangeLocalCd(p) / Game.NodChangeCd  // (the switch's Ebb and Surge: Nodachi.cs)
                    : p.Weapon.Id == WeaponId.Nunchaku ? game.NunChangeLocalCd(p) / Game.NunChangeCd  // (the switch's Rotor and Hammerfall: Nunchaku.cs)
                    : p.Weapon.Id == WeaponId.ArcKnuckles ? game.ChainFistLocalCd / Game.KnuckleChainCd  // (the Arc Knuckles' Chain Fist: ArcKnucklesChain.cs)
                    : game.LateAltCd(p.Weapon.Id) > 0f ? game.LateAltCd(p.Weapon.Id) : 0f;  // (the late Alts: LateAlts.cs)  // (the Nimbus's Eye of the Storm: Nimbus.cs)  // (the Bone Guard's Ossuary Fusion: BoneGuard.cs)
                if (cd > 0f)
                {
                    Rgba col = Game.HasLateAlt(p.Weapon.Id) ? Game.LateAltColor(p.Weapon.Id) : p.Weapon.Id == WeaponId.StormHammer ? Game.HammerStormColor : p.Weapon.Id == WeaponId.Warhammer ? Game.HamGold : p.Weapon.Id == WeaponId.Vowguard ? Game.VgGold : p.Weapon.Id == WeaponId.Rapier ? p.RapierStance == 0 ? Game.RapierRose : Game.RapierViolet : p.Weapon.Id == WeaponId.Halberd ? Game.HbSpark : p.Weapon.Id == WeaponId.FumaShuriken ? p.FumaStance == 0 ? Game.FumaHot : Game.FumaInk : p.Weapon.Id == WeaponId.BoStaff ? p.BoStance == 0 ? Game.BoAmber : Game.BoJade : p.Weapon.Id == WeaponId.Nodachi ? p.NodStance == 0 ? Game.NodJade : Game.NodVermilion : p.Weapon.Id == WeaponId.Nunchaku ? NunCol(1 - p.NunStance) : p.Weapon.Id == WeaponId.WyvernStaff ? Game.WyvColor : p.Weapon.Id == WeaponId.BumbleRemote ? Game.BumbleGold : p.Weapon.Id == WeaponId.FlakCannon ? MineAmber : p.Weapon.Id == WeaponId.BoneGuard ? Game.BoneSoul : p.Weapon.Id == WeaponId.Nimbus ? Game.NimbusBoltColor : p.Weapon.Id == WeaponId.WindClash ? Game.WcColor : p.Weapon.Id == WeaponId.TwinTessen ? Game.TtWind : p.Weapon.Id == WeaponId.StaticShock ? Game.CannonViolet : p.Weapon.Id == WeaponId.HiveCenser ? Game.HiveGold : p.Weapon.Id == WeaponId.Ofuda ? Game.OfudaRed : p.Weapon.Id == WeaponId.AcupunctureNeedles ? Game.NeedleBlood : p.Weapon.Id == WeaponId.NeedleSwarm ? Game.NsBlood : p.Weapon.Id == WeaponId.BloodBlast || p.Weapon.Id == WeaponId.Implosion ? new Rgba(0.88f, 0.12f, 0.24f) : p.Weapon.Id == WeaponId.BearTotem ? Game.BearClawColor : p.Weapon.Id == WeaponId.FrostLance ? Game.FlColor : p.Weapon.Id == WeaponId.SpiritChalk ? new Rgba(1f, 0.55f, 0.15f) : p.Weapon.Id == WeaponId.ArcKnuckles ? Game.ArcBlue : Game.IsBall(p.Weapon.Id) ? Defs.BulletColor(Game.BallShotOf(p.Weapon.Id)) : p.Weapon.Id == WeaponId.RiotRepeater ? Defs.BulletColor(Defs.RubberBall) : GasPale;
                    IndRing(p.Disp, p.Def.BodyR + 7f, 2f, new Rgba(1f, 1f, 1f, 0.1f), 2f, col.WithAlpha(0.6f), 1f - cd, 28);
                }
            }
            if (p.Weapon.Id != WeaponId.Scattergun || p.ScatShells >= Game.ScatShellMax && p.Id != game.MyId)
                return;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f);
            float popAge = fxOn ? ShellLoadAge(p) : 99f;
            for (int i = 0; i < Game.ScatShellMax; i++)
            {
                V2 c = ShellPipAt(p, i);
                bool on = i < p.ScatShells;
                // The shell that just loaded drops in from above and bounces (a squash, then an overshoot).
                float sc = 1f, drop = 0f;
                if (on && i == p.ScatShells - 1 && popAge < ShellPop)
                {
                    float k = popAge / ShellPop;
                    drop = k < 0.35f ? -14f * Sq(1f - k / 0.35f) : 0f;
                    sc = k < 0.35f ? 1f : 1f + 0.35f * Mathf.Sin((k - 0.35f) / 0.65f * MathX.Pi) * (1f - k);
                }
                if (!Ef3D)
                    c += new V2(0f, drop);
                if (on && fxOn)
                    Circle(c, 9f * sc, ShockBlue.WithAlpha(0.08f + 0.07f * pulse), 12);
                if (IndCanister(c, sc, -drop, on, i == p.ScatShells ? p.ScatCharge / 100f : 0f))
                    continue;  // (the 3D view: stood on its end, Views/Models/Indicators.cs)
                Rgba body = on ? GrenadeBody : new Rgba(1f, 1f, 1f, 0.14f), cap = on ? ShockBlue : new Rgba(1f, 1f, 1f, 0.2f);
                // a Tesla canister lying with its prongs pointing away from you (as it flies: ShockGrenadeLook.cs): the body, its glowing coil
                V2.Axes(p.Aim + MathX.Pi, out V2 up, out V2 across);
                float hw = 4f * sc, hh = 6.5f * sc;
                Quad(c - across * hw - up * hh, c + across * hw - up * hh, c + across * hw + up * hh, c - across * hw + up * hh, body);
                Quad(c - across * (hw + 0.6f) - up * 1.8f * sc, c + across * (hw + 0.6f) - up * 1.8f * sc, c + across * (hw + 0.6f) + up * 1.8f * sc, c - across * (hw + 0.6f) + up * 1.8f * sc, cap);
                if (on)
                    Line(c - across * (hw - 1f) - up * (hh - 1.2f), c - across * (hw - 1f) + up * (hh - 1.2f), 1f, new Rgba(1f, 1f, 1f, 0.22f));  // a glint down its side
                Rgba prong = on ? new Rgba(0.75f, 0.78f, 0.82f) : new Rgba(1f, 1f, 1f, 0.2f);
                V2 l0 = c + up * hh - across * 2.2f * sc, r0 = c + up * hh + across * 2.2f * sc;
                V2 l1 = l0 + (up * 3.4f - across * 1.6f) * sc, r1 = r0 + (up * 3.4f + across * 1.6f) * sc;
                Line(l0, l1, 1.4f * sc, prong);
                Line(r0, r1, 1.4f * sc, prong);
                if (on && fxOn && SgHash((int)(Time.unscaledTime * 20f) * 7 + i + p.Id * 3) < 0.55f)  // a spark jumping between the prongs now and then
                    Zig(l1, r1, 3, 1.8f, (int)(Time.unscaledTime * 20f) * 5 + i, 0.8f, 0.9f);
                if (i == p.ScatShells && p.ScatCharge > 0)  // a ring closing round the next one as your point-blank hits load it
                    Arc(c, 11f, 1.8f, ShockBlue.WithAlpha(0.75f), 16, -MathX.Pi / 2f, MathX.Tau * Mathf.Clamp01(p.ScatCharge / 100f));
            }
        }

        /// Where shell pip `i` sits: behind you, side by side.
        V2 ShellPipAt(Player p, int i)
        {
            V2.Axes(p.Aim + MathX.Pi, out V2 back, out V2 side);
            return p.Disp + back * 30f + side * ((i - (Game.ScatShellMax - 1) / 2f) * 15f);
        }

        /// Where a lobbed shell or canister is on its way in (an arc from 140 px back along its flight, over its shadow).
        V2 LobbedAt(Zone z, float k, out float lift)
        {
            V2 from = z.Pos - V2.FromAngle(z.Aim) * 140f * (1f - k);
            lift = 50f * 4f * k * (1f - k);
            return from;
        }

        /// The Proximity Shell: lobbed in (with a ring where it lands), then a squat finned shell lying armed: an amber light blinking
        /// faster as its time runs out, and a faint ring showing how far its burst reaches.
        void DrawFlakMine(Zone z, float t)
        {
            float age = z.Duration - z.T;
            if (age < Game.MineArm)
            {
                float k = age / Game.MineArm, lift;
                V2 at = LobbedAt(z, k, out lift);
                IndRim(z.Pos, Game.MineTrigger * (1.6f - 0.6f * k), 2f, MineAmber.WithAlpha(0.5f), 24, 5f);
                Circle(at, 5f * (1f - 0.4f * k), new Rgba(0f, 0f, 0f, 0.25f), 10);
                V2 up = at + new V2(0f, -lift), nose = V2.FromAngle(z.Aim + t * 0f) * 7f;
                Line(up - nose, up + nose, 8f, MineSteel);  // the shell, nose first, fins folded
                Circle(up + nose, 4f, MineSteel.Mix(Rgba.White, 0.2f), 8);
                Circle(up, 2.5f, MineAmber, 8);
                return;
            }
            float since = age - Game.MineArm, settle = Mathf.Clamp01(since / 0.2f);
            float unfold = fxOn ? Mathf.Clamp01((since - 0.05f) / 0.25f) : 1f;               // the fins spring out after the thump
            float squash = fxOn && since < 0.25f ? 0.3f * Mathf.Sin(since / 0.25f * MathX.Pi) * (1f - since / 0.25f) : 0f;
            float left = z.T / Mathf.Max(0.01f, z.Duration);
            float rate = left < 0.2f ? 10f : 3.5f;
            bool blink = Mathf.Sin(t * rate * MathX.Tau + z.Id) > 0.3f;
            Arc(z.Pos, z.Radius, 1.5f, MineAmber.WithAlpha(0.16f * settle), 40);
            Arc(z.Pos, Game.MineTrigger, 1.5f, MineAmber.WithAlpha((blink ? 0.35f : 0.15f) * settle), 24);
            if (fxOn && blink)
                Circle(z.Pos, 20f, MineAmber.WithAlpha(0.18f), 14);
            Circle(z.Pos + new V2(2f, 3f), 12f, new Rgba(0f, 0f, 0f, 0.3f), 12);  // shadow
            if (fxOn && settle >= 1f)  // the proximity sensor sweeping round, a wedge of amber light
            {
                float sw = t * 3.2f + z.Id;
                for (int k = 0; k < 4; k++)
                    Arc(z.Pos, Game.MineTrigger * (0.45f + 0.18f * k), Game.MineTrigger * 0.18f, MineAmber.WithAlpha(0.1f), 10, sw - 0.6f, 0.6f);
                Line(z.Pos, z.Pos + V2.FromAngle(sw) * Game.MineTrigger, 1.5f, MineAmber.WithAlpha(0.45f));
            }
            for (int i = 0; i < 3; i++)  // fins splayed out from the shell's tail, opening after it lands
            {
                V2 u = V2.FromAngle(z.Aim + MathX.Pi + (i - 1) * 0.7f * unfold);
                Line(z.Pos + u * 6f, z.Pos + u * (8f + 8f * unfold), 3.5f, MineSteel.Mix(Rgba.White, 0.25f));
            }
            Circle(z.Pos, 10f * (1f + squash), MineSteel, 14);
            Arc(z.Pos, 10f, 1.5f, MineAmber.WithAlpha(0.5f), 14);
            Circle(z.Pos, 4f, blink ? MineAmber : MineAmber.Mix(MineSteel, 0.6f), 8);
        }

        /// A Gas Grenade (Core/Gadgets.cs): the canister tumbling in, then a purple churning cloud, the canister still hissing in its middle.
        void DrawGasGrenade(Zone z, float t)
        {
            float age = z.Duration - z.T;
            if (age < Game.GadgetGasFlight)
            {
                float k = age / Game.GadgetGasFlight, lift;
                V2 at = LobbedAt(z, k, out lift);
                Arc(z.Pos, z.Radius, 2f, ToxicPale.WithAlpha(0.25f + 0.35f * k), 32);
                Arc(z.Pos, z.Radius * (1f - k), 1.5f, ToxicPale.WithAlpha(0.5f), 32);
                Circle(at, 4f, new Rgba(0f, 0f, 0f, 0.25f), 8);
                EfZone(at);
                EfStand(at, 3f);
                V2 u = V2.FromAngle(t * 16f) * 5f;
                Line(at + new V2(0f, -lift) - u, at + new V2(0f, -lift) + u, 5f, CanisterGrey);
                EfEnd();
                        return;
            }
            float grow = Mathf.Clamp01((age - Game.GadgetGasFlight) / 0.45f), fade = Mathf.Clamp01(z.T / 0.8f);
            float r = z.Radius * (0.4f + 0.6f * grow);
            Circle(z.Pos, r, ToxicPale.WithAlpha(0.13f * fade), 36);
            int puffs = fxOn ? 9 : 5;
            for (int k = 0; k < puffs; k++)  // puffs churning round, drifting up
            {
                float a = t * (0.4f + 0.07f * k) * (k % 2 == 0 ? 1f : -1f) + k * 0.7f + z.Id, d = r * (0.2f + 0.07f * k);
                V2 at = z.Pos + V2.FromAngle(a) * Mathf.Min(d, r * 0.62f) + new V2(0f, -3f * Mathf.Sin(t * 1.3f + k));
                if (Ef3D)
                    EfPuff(at, r * (0.16f + 0.05f * (k % 4)) + 3f * Mathf.Sin(t * 1.3f + k), r * (0.34f + 0.05f * Mathf.Sin(t * 2f + k)), ToxicPale.WithAlpha(0.26f * fade));
                else
                    Circle(at, r * (0.32f + 0.05f * Mathf.Sin(t * 2f + k)), ToxicPale.WithAlpha(0.11f * fade), 18);
            }
            Arc(z.Pos, r, 1.5f, ToxicPale.WithAlpha(0.3f * fade), 40);
            // The canister: a small bounce as it lands, then spinning slowly on the ground as it vents from both ends.
            float since = age - Game.GadgetGasFlight, hop = fxOn && since < 0.35f ? 10f * Mathf.Sin(since / 0.35f * MathX.Pi) : 0f;
            float spin = fxOn ? z.Aim + since * 2.2f / (1f + since * 0.4f) : 0f;
            V2 cn = z.Pos + new V2(0f, Ef3D ? 0f : -hop), ax = V2.FromAngle(spin) * 6f;
            Circle(z.Pos + new V2(1f, 2f), 5f, new Rgba(0f, 0f, 0f, 0.25f * fade), 8);
            EfZone(cn, 3.5f + hop);
            Line(cn - ax, cn + ax, 5f, CanisterGrey.WithAlpha(fade));
            Line(cn + ax * 0.6f, cn + ax, 5.4f, new Rgba(0.72f, 0.42f, 1f, fade));  // its purple band
            if (fxOn)
                for (int end = -1; end <= 1; end += 2)  // a jet of gas out of each end
                    for (int k = 0; k < 4; k++)
                    {
                        float f = Mathf.Repeat(t * 2.2f + k / 4f + (end > 0 ? 0.125f : 0f), 1f);
                        V2 jet = cn + ax * end * (1f + 3.5f * f) + ax.Orthogonal() * (0.6f * f * Mathf.Sin(t * 9f + k));
                        Circle(jet, 2f + 6f * f, ToxicPale.WithAlpha(0.4f * (1f - f) * fade), 8);
                    }
            EfEnd();
        }

        static readonly Rgba ToxicPale = new Rgba(0.74f, 0.5f, 1f);
    }
}
