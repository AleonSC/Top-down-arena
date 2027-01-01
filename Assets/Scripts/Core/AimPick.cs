using System;
using System.Collections.Generic;

namespace Arena
{
    /// The aim pick: an ability that lands at the cursor (Bullet Rain, Blizzard, Airstrike), goes to the player or enemy nearest it
    /// (Aeroaegis, Sigil of Ruin) or carries you there (Leap Slam, Blink) doesn't go off on its key any more: the key opens a
    /// ghost of it at the cursor (`AimPickSlot`, drawn by Game/AimPickLook.cs), left click (Fire) casts it there, and the key
    /// again, right click (Parry) or Esc (ArenaApp.cs, `CancelPicks`) put it away with nothing spent. Your own game only: the
    /// click sends the ordinary Msg.Ability with the cursor as its target, so nothing on the wire changes. Off with the
    /// Settings switch "Aim abilities first" (`AimPicksOn`, false for bots, the lobby preview and the sim tests).
    /// Right click and Esc also cancel the older picks (Guardian's Oath, Field Hospital, Octopus Familiar, Mending Web); Deployable
    /// Cover keeps right click for turning its ghost.
    public partial class Game
    {
        /// What the ghost shows: a spot (a ring of Radius at the cursor, kept within Range of you), a player or an enemy near the
        /// cursor (within Range of you), where a dash or blink would put you, or the lane across your aim the Airstrike's jet bombs
        /// (Radius to each side, wall to wall: `AirLane`, Airstrike.cs).
        public enum AimShape : byte { None, Spot, Ally, Mate, Foe, Dash, Lane }

        public struct AimSpec
        {
            public AimShape Shape;
            public float Radius, Range;  // the ring at the landing spot; the reach from you (0: anywhere)
            public AimSpec(AimShape shape, float radius, float range) { Shape = shape; Radius = radius; Range = range; }
        }

        /// The settings switch (ArenaApp: PlayerPrefs "aim_picks", on by default). Off: every key casts at once, as before.
        public bool AimPicksOn;

        /// Your own game: the slot whose ghost is up (-1: none).
        public int AimPickSlot = -1;
        bool aimFireWas, aimFireHold, aimParryWas, aimParryHold;  // Fire / Parry last tick; held since the click that cast or cancelled

        static AimSpec Spot(float radius, float range = 0f) => new AimSpec(AimShape.Spot, radius, range);
        static AimSpec Ally(float range = 0f) => new AimSpec(AimShape.Ally, 0f, range);
        static AimSpec Mate(float range = 0f) => new AimSpec(AimShape.Mate, 0f, range);
        static AimSpec Foe(float range = 0f) => new AimSpec(AimShape.Foe, 0f, range);
        static AimSpec Dash(float range, float slam = 0f) => new AimSpec(AimShape.Dash, slam, range);

        /// Every ability with a ghost, keyed by id (the rest cast on the key, as before).
        public static readonly Dictionary<AbilityId, AimSpec> AimSpecs = new Dictionary<AbilityId, AimSpec>
        {
            // Spots: (radius of what lands, reach from you; 0 = anywhere)
            [AbilityId.AegisStandard] = Spot(StdShieldRadius, BannerThrowReach),
            [AbilityId.Airstrike] = new AimSpec(AimShape.Lane, AirFireHalf, 0f),
            [AbilityId.ArmorDrop] = Spot(ArmorBlast, ArmorReach),
            [AbilityId.Blizzard] = Spot(130f, SpellRange),
            [AbilityId.BloodRitual] = Spot(RitRadius, RitReach),
            [AbilityId.BloodTotem] = Spot(BtReach, BtThrow),
            [AbilityId.BonePrison] = Spot(PrisonR, BoneCastRange),
            [AbilityId.BroodQueen] = Spot(BqLandRadius, BqRange),
            [AbilityId.BulletRain] = Spot(BulletRainRadius),
            [AbilityId.CannonCall] = Spot(CcRadius, CcReach),
            [AbilityId.ChaliceOfLife] = Spot(40f, ChReach),
            [AbilityId.Claymore] = Spot(ClaymoreTrigReach, ClaymoreRange),
            [AbilityId.DeathLotus] = Spot(LotusRange),
            [AbilityId.DecoyDummy] = Spot(DecoyR, DecoyRange),
            [AbilityId.DragPylon] = Spot(PylonRadius, PylonReach),
            [AbilityId.Earthquake] = Spot(60f, BurrowerReach),
            [AbilityId.FlameWall] = Spot(90f, SpellRange),
            [AbilityId.GustGate] = Spot(GgRadius, GgReach),
            [AbilityId.HallowedBlade] = Spot(200f),
            [AbilityId.HealingRain] = Spot(130f),
            [AbilityId.HeartOfTheSwarm] = Spot(HsReach),
            [AbilityId.KineticGrasp] = Spot(GraspPick, GraspRange),
            [AbilityId.HoneyRaid] = Spot(HrRadius, HrRange),
            [AbilityId.Hydra] = Spot(40f),
            [AbilityId.LandShark] = Spot(LandSharkRadius, LandSharkRange),
            [AbilityId.MammothFall] = Spot(60f, MfRange),
            [AbilityId.Medkit] = Spot(68f, MedkitReach),
            [AbilityId.MedPylon] = Spot(30f, PylonReach),
            [AbilityId.MeteorCall] = Spot(MeteorCallR + MeteorSpread, MeteorCallRange),
            [AbilityId.OrbitalLaser] = Spot(OrbRadius),
            [AbilityId.PilgrimsStandard] = Spot(PilgrimRadius, BannerThrowReach),
            [AbilityId.RocketDrop] = Spot(RocketSlamR, RocketReach),
            [AbilityId.RodCage] = Spot(RodR, RodRange),
            [AbilityId.ScytheThrow] = Spot(30f, ThrowRange),
            [AbilityId.SpiritWard] = Spot(WardRadius),
            [AbilityId.SupplyDrop] = Spot(SupplyRadius, SupplyReach),
            [AbilityId.TelekineticCrush] = Spot(CrushGripR, CrushLeash),
            [AbilityId.TortoiseOracle] = Spot(ToRadius, ToRange),
            [AbilityId.WarStandard] = Spot(WarRadius, BannerThrowReach),
            // Players: whoever the cursor is nearest (Ally counts you, Mate only the others), within reach
            [AbilityId.Adrenaline] = Ally(),
            [AbilityId.Aeroaegis] = Ally(),
            [AbilityId.ArcaneTether] = Mate(TetherRange),
            [AbilityId.ChakraReserves] = Mate(CrRange),
            [AbilityId.Martyr] = Mate(),
            [AbilityId.SoulLantern] = Ally(),
            [AbilityId.Substitution] = Mate(),
            // Enemies: the one nearest the cursor, within reach
            [AbilityId.ForcePact] = Foe(),
            [AbilityId.Gauntlet] = Foe(GauntletRange),
            [AbilityId.PoisonDart] = Foe(),
            [AbilityId.Possess] = Foe(PsReach),
            [AbilityId.ShadowStep] = Foe(StepRange),
            [AbilityId.SigilOfRuin] = Foe(RuinReach),
            // Dashes and blinks: where you'd land
            [AbilityId.BladedDive] = Dash(BladedRange, BladedSlashR),
            [AbilityId.Blink] = Dash(BlinkRange),
            [AbilityId.LeapSlam] = Dash(LeapRange, SlamRadius),
            [AbilityId.PhaseStep] = Dash(PhaseRange),
            [AbilityId.RoyalDive] = Dash(RoyalDiveRange, RoyalDiveRadius),
            [AbilityId.Salute] = Dash(SaluteRange),
        };

        public static AimSpec AimSpecOf(AbilityId id) => AimSpecs.TryGetValue(id, out var s) ? s : default;

        /// The key opens a ghost for this slot (not for a bot, the lobby preview, or with the setting off).
        bool AimPicks(Player me, int slot) => AimPicksOn && !Bot && !ShowcaseMode && AimSpecOf(me.Slots[slot].Id).Shape != AimShape.None && !PressAgain(me, slot);

        /// The ability is out and its key now lets it go (a banner up, a knot or grip held, a body possessed): no ghost, the key
        /// does what it always did.
        bool PressAgain(Player me, int slot) => BannerPress(me, slot) || GraspRelease(me, slot) || CrushRelease(me, slot) || PsRelease(me, slot);

        /// Where the ghost stands: the cursor, kept within the ability's reach of you (and in the arena).
        public V2 AimPickSpot(Player me, V2 aimAt)
        {
            if (AimPickSlot < 0)
                return aimAt;
            var s = AimSpecOf(me.Slots[AimPickSlot].Id);
            V2 at = s.Range > 0f ? me.Pos + (aimAt - me.Pos).LimitLength(s.Range) : aimAt;
            return ClampToArena(at, s.Shape == AimShape.Dash ? me.Def.BodyR : s.Shape == AimShape.Lane ? AirEdgeInset : 10f);
        }

        /// While aiming an Ally ability: the player a click sends it to (the one nearest the cursor within reach; you count), or null.
        public Player AimPickAlly(Player me, V2 aimAt)
        {
            if (AimPickSlot < 0)
                return null;
            var s = AimSpecOf(me.Slots[AimPickSlot].Id);
            float range = s.Range;
            Player best = null;
            foreach (var q in Players.Values)
                if (!q.Downed && (s.Shape == AimShape.Ally || q != me) && (range <= 0f || q.Pos.CloserThan(me.Pos, range)) && (best == null || q.Pos.DistanceSq(aimAt) < best.Pos.DistanceSq(aimAt)))
                    best = q;
            return best;
        }

        /// While aiming a Foe ability: the enemy a click would mark (the one nearest the cursor within reach), or null.
        public Enemy AimPickFoe(Player me, V2 aimAt)
        {
            if (AimPickSlot < 0)
                return null;
            float range = AimSpecOf(me.Slots[AimPickSlot].Id).Range;
            Enemy best = null;
            foreach (var e in Enemies.Values)
                if (!IsSpawning(e) && !SoulBound(e) && (range <= 0f || e.Pos.CloserThan(me.Pos, range)) && (best == null || e.Pos.DistanceSq(aimAt) < best.Pos.DistanceSq(aimAt)))
                    best = e;
            return best;
        }

        /// The ghost's ring: what lands at the spot, or the slam where a dash lands, with your cards' size on it (0: none).
        public float AimPickRadius(Player me)
        {
            if (AimPickSlot < 0)
                return 0f;
            var id = me.Slots[AimPickSlot].Id;
            float r = AimSpecOf(id).Radius;
            return id == AbilityId.LeapSlam ? r * me.Stats.SlamRadiusMult : r;
        }

        /// The key pressed: up comes the ghost (nothing is spent; no charge left: nothing happens).
        void StartAimPick(Player me, int slot)
        {
            if (me.Slots[slot].Charges > 0)
                AimPickSlot = slot;
        }

        /// Your own game, each tick before the ability keys: while aiming, Fire casts instead of shooting and Parry cancels instead
        /// of raising the shield. Returns true on the tick of the click (the cast). Cancels when you go down, the controls are held,
        /// the slot changes or its charges run out; also cancels the older picks on right click.
        bool LocalAimPick(Player me, bool fireDown, bool parryDown, ref bool firing, ref bool parry)
        {
            bool click = fireDown && !aimFireWas, cancel = parryDown && !aimParryWas;
            aimFireWas = fireDown;
            aimParryWas = parryDown;
            if (aimFireHold && !fireDown)
                aimFireHold = false;
            if (aimParryHold && !parryDown)
                aimParryHold = false;
            if (AimPickSlot >= 0 && (me.Downed || HoldControls || State == MatchState.GameOver || me.Slots[AimPickSlot].Charges <= 0
                || AimSpecOf(me.Slots[AimPickSlot].Id).Shape == AimShape.None || PressAgain(me, AimPickSlot)))
                AimPickSlot = -1;
            if (cancel && (OathPickSlot >= 0 || HospPickSlot >= 0 || OctoPickSlot >= 0 || WebPickSlot >= 0))
            {
                CancelPicks();  // right click: the older picks put away too
                aimParryHold = true;
            }
            if (AimPickSlot < 0)
            {
                if (aimFireHold)
                    firing = false;  // (the click that cast doesn't also shoot)
                if (aimParryHold)
                    parry = false;   // (nor the right click that cancelled raise the shield)
                return false;
            }
            firing = false;
            parry = false;
            if (cancel)
            {
                AimPickSlot = -1;
                aimParryHold = true;
                return false;
            }
            if (!click)
                return false;
            aimFireHold = true;
            return true;
        }

        /// Puts away every ghost and pick (Esc, right click): nothing is cast or spent. True if one was up.
        public bool CancelPicks()
        {
            bool any = AimPickSlot >= 0 || OathPickSlot >= 0 || HospPickSlot >= 0 || OctoPickSlot >= 0 || WebPickSlot >= 0 || CoverPickSlot >= 0;
            AimPickSlot = OathPickSlot = HospPickSlot = OctoPickSlot = WebPickSlot = CoverPickSlot = -1;
            WebFirst = null;
            return any;
        }
    }
}
