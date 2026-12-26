using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// What the abilities and ultimates call in, made in Blender (Docs/AbilityModels.md: which ability has which model) in the 3D view, in place of the
    /// figures built in code (SculptedMinions.cs, SculptedDeployables.cs, SculptedHerd.cs, SculptedForms.cs) and of the flat drawings raised off the floor
    /// (ReliefThings.cs), with the same sizes, reach and tells. F1, World: Blender abilities switches between the two. Here the switch and what the poses
    /// share; the poses, each with its script in Tools/Blender: AbilityBeasts.cs (beasts.py), AbilityHerd.cs (herd.py), AbilityWilds.cs (wilds.py),
    /// AbilityStones.cs (stones.py), AbilityRelics.cs (relics.py), AbilityEngines.cs (engines.py), AbilitySpirits.cs (spirits.py),
    /// and what weapons, passives and cards bring: AbilityCreatures.cs (creatures.py), AbilityBots.cs (bots.py), AbilityFamiliars.cs (familiars.py).
    public partial class ArenaApp
    {
        static bool abilityBlenderRead, abilityBlender;

        internal static bool AbilityBlender
        {
            get
            {
                if (!abilityBlenderRead)
                {
                    abilityBlenderRead = true;
                    abilityBlender = PlayerPrefs.GetInt("ability_blender", 1) != 0;
                }
                return abilityBlender;
            }
            set
            {
                abilityBlenderRead = true;
                abilityBlender = value;
                PlayerPrefs.SetInt("ability_blender", value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        /// The models an ability brings in, where that isn't one of its own name.
        static readonly Dictionary<AbilityId, string> AbModels = new Dictionary<AbilityId, string>
        {
            [AbilityId.Airstrike] = "Jet", [AbilityId.AlphaCall] = "WolfAlpha", [AbilityId.ArmorDrop] = "ArmorCrate",
            [AbilityId.AttackHelicopter] = "Helicopter", [AbilityId.Ballista] = "Ballista BallistaBolt", [AbilityId.BambooGrove] = "BambooStalk",
            [AbilityId.Bastion] = "VectorBlock", [AbilityId.BatSwarm] = "Bat", [AbilityId.BloodGarden] = "BloodSapling",
            [AbilityId.BloodRavager] = "RavagerLeg", [AbilityId.BloodRitual] = "BloodImp", [AbilityId.BonePhalanx] = "BoneSoldier",
            [AbilityId.BonePrison] = "PrisonRib", [AbilityId.Breach] = "BreachHammer", [AbilityId.BroodQueen] = "BroodQueen Broodling",
            [AbilityId.CaltropRun] = "Caltrop", [AbilityId.CannonCall] = "Cannonball", [AbilityId.CavalryCall] = "Lancer",
            [AbilityId.CeremonialArmor] = "CerePlate", [AbilityId.ChaliceOfLife] = "Chalice", [AbilityId.ClotCrystals] = "ClotCrystal",
            [AbilityId.CrimsonHarvest] = "HarvestOrb", [AbilityId.DeployableCover] = "Cover", [AbilityId.DeployableTurret] = "DeployTurret",
            [AbilityId.DragonsDogma] = "SpiritDragon", [AbilityId.Earthquake] = "Burrower", [AbilityId.FieldHospital] = "Shrine",
            [AbilityId.FiveShadowGong] = "ShadowGong", [AbilityId.ForbiddenPath] = "ForbiddenBeast", [AbilityId.Fortress] = "RampartPlate",
            [AbilityId.GolemWall] = "BasaltGolem", [AbilityId.HeartOfTheSwarm] = "BloodHeart", [AbilityId.HolyLanceRain] = "HolyLance",
            [AbilityId.HoneyRaid] = "HoneyBee", [AbilityId.HundredPaperCranes] = "WeaponsThrown", [AbilityId.JuggernautSuit] = "JuggPlate",
            [AbilityId.LastStand] = "ShieldPlate", [AbilityId.Legion] = "Wolf", [AbilityId.MammothFall] = "Mammoth", [AbilityId.Medkit] = "Gadgets",
            [AbilityId.MendingWeb] = "MendingSpider", [AbilityId.MeteorCall] = "Meteor", [AbilityId.OctopusFamiliar] = "Octopus",
            [AbilityId.RockGloves] = "RockGlove", [AbilityId.RocketDrop] = "RocketPod", [AbilityId.RodCage] = "StormRod",
            [AbilityId.RodentMinigun] = "Mouse Rat Hamster RodentPortal", [AbilityId.RunicArray] = "SpectralBlade",
            [AbilityId.SacrificialRitual] = "BloodHeart", [AbilityId.SafeRoom] = "Gadgets", [AbilityId.ScytheThrow] = "Scythes",
            [AbilityId.SenbonSeekers] = "WeaponsThrown", [AbilityId.ShieldWall] = "ShieldPlate", [AbilityId.SleepyCat] = "SleepyCat SleepyCatNap",
            [AbilityId.SpiritWard] = "Talisman", [AbilityId.Stampede] = "Bison Boar Stag", [AbilityId.SupplyDrop] = "SupplyCrate",
            [AbilityId.TacticalVest] = "Gadgets", [AbilityId.Titan] = "RuneGolem", [AbilityId.Turret] = "Sentry",
            [AbilityId.VectorWall] = "VectorBlock", [AbilityId.WarhornVolley] = "Warhorn",
        };
        readonly HashSet<AbilityId> abReady = new HashSet<AbilityId>();
        readonly HashSet<MinionKind> abReadyKinds = new HashSet<MinionKind>();

        /// The models of p's abilities and of what comes with their weapon and cards, read before the first cast needs them (the 3D view; DrawPlayer).
        void AbReady(Player p)
        {
            if (!AbilityBlender)
                return;
            foreach (var s in p.Slots)
                if (s.Id != AbilityId.None && abReady.Add(s.Id))
                    foreach (string name in (AbModels.TryGetValue(s.Id, out string made) ? made : s.Id.ToString()).Split(' '))
                        BmModel.Ready(name);
            AbReady(p.Weapon.Id == WeaponId.RadiantOrb ? MinionKind.LightOrb : p.Weapon.Companion);
            AbReady(Game.BotFor(p.Weapon.Id));
            AbReady(Game.CallingMinion((CallingId)p.Stats.Calling));
            if (p.Weapon.Id == WeaponId.HoneybeeStaff || p.Weapon.Id == WeaponId.BumbleRemote)
                AbReady(MinionKind.Bee);
            if (p.Weapon.Companion == MinionKind.SkeletonGuard)
                BmModel.Ready("BoneColossus");  // (nothing to do once it is read)
            if (p.Stats.Sentinel > 0)
                AbReady(MinionKind.StoneSentinel);
            if (p.Stats.WailingSpirits > 0)
                AbReady(MinionKind.WailingSpirit);
            if (p.Stats.StormOrb > 0)
                AbReady(MinionKind.StormOrb);
            if (p.Stats.Echo > 0)
                AbReady(MinionKind.Echo);
        }

        /// The same for what a weapon, a Calling or a card calls in: a minion's model has its name (AbKind).
        void AbReady(MinionKind k)
        {
            if (k != MinionKind.None && abReadyKinds.Add(k))
                BmModel.Ready(AbKind(k));
        }

        static string AbKind(MinionKind k)
        {
            switch (k)
            {
                case MinionKind.Golem: return "RuneGolem";
                case MinionKind.SkeletonGuard: return "BoneSoldier";
                case MinionKind.Wisp: return "LanternWisp";  // (the cult has a Wisp of its own)
            }
            return k.ToString();
        }

        /// The model to pose next; false: none, or switched off (the older figure then).
        bool BmAb(string name)
        {
            bmM = AbilityBlender ? BmModel.Get(name) : null;
            if (bmM == null)
                return false;
            bmLv = BmLevel;
            bmTint = Rgba.White; bmHot = default(Rgba); bmRoot = BmBone.Root;
            return true;
        }

        /// Whether a thing of an ability's stands as a Blender model in this view (its look then calls it in place of its flat drawing).
        bool AbThing(string name) => MsThings && AbMade(name);

        static bool AbMade(string name) => AbilityBlender && BmModel.Get(name) != null;

        /// The zones whose look used to be its flat drawing raised off the floor (PvZoneBegin, ReliefThings.cs) and now has a model.
        static bool AbZone(ZoneKind k)
        {
            switch (k)
            {
                case ZoneKind.ArmorDrop: return AbMade("ArmorCrate");
                case ZoneKind.Ballista: return AbMade("Ballista");
                case ZoneKind.DragPylon: return AbMade("DragPylon");
                case ZoneKind.Drawbridge: return AbMade("Drawbridge");
                case ZoneKind.MedPylon: return AbMade("MedPylon");
                case ZoneKind.RocketDrop: return AbMade("RocketPod");
                case ZoneKind.SupplyDrop: return AbMade("SupplyCrate");
            }
            return false;
        }

        /// A thing with nothing that moves: its one group, `body`, as modelled. Between MsThingBegin and MsThingEnd (AbStill does it all).
        void AbStill(string name, int id, V2 at, float face, float unit, Rgba edge, float tall, float alpha = 1f, float white = 0f, float z = 0f, int pose = 0)
        {
            if (!MsThingBegin(id, at, face, unit, edge, tall, pose, alpha, white, z))
                return;
            if (BmAb(name))
                BmHang("body", BmBone.Root);
            MsThingEnd();
        }

        // --- Pieces -----------------------------------------------------------------------------------------------------

        /// A group at `o` with its three axes as given (y the other way round: its mirror image), bent by `bend` round its own y at (`bx`, 0, `bz`).
        void AbPut(string group, Vector3 o, Vector3 x, Vector3 y, Vector3 z, float bend = 0f, float bx = 0f, float bz = 0f, float scale = 1f, float bias = 0f, float sx = 1f)
        {
            bmO = o; bmX = x; bmY = y; bmZ = z;
            bmBend = bend; bmBendX = bx; bmBendZ = bz;
            bmScale = scale; bmWarp = null;
            BmDraw(bmM.Part(group, bmLv), sx, bias);
            bmBend = 0f;
        }

        /// A standing group on `on`, bent by its weight.
        void AbBent(string group, BmBone on, float bend, float bx, float bz, float bias = 0f) => AbPut(group, on.O, on.X, on.Y, on.Z, bend, bx, bz, 1f, bias);

        /// A leg of two halves `a` and `b` long and the foot it stands on, `ankle` over the ground; its toes drop as it lifts.
        void AbLeg(string upper, string lower, string foot, float a, float b, Vector3 hip, Vector3 to, Vector3 bend, float ankle, float toes = 0f, float yaw = 0f)
        {
            Vector3 at = BmLimb(upper, lower, a, b, hip, to, bend, out _);
            if (foot != null)
                BmHang(foot, BmBone.Root.Turn(Vector3.zero, toes, yaw, 0f, V3(at.x, at.y, at.z - ankle)));
        }

        /// How an animal's four legs go: where they hang on it, how long their halves are, how far they step.
        class AbGait
        {
            public Vector3 Fore, Hind;            // the right shoulder and hip, as modelled
            public float ForeA, ForeB, HindA, HindB, Ankle, Wide = 1f;
            public float Stride = 5f, Lift = 2f;
            public string Paw = "paw", HindPaw = "paw";
            public bool Gallop;                   // both fores, then both hinds; otherwise a trot, corner by corner
            public bool OneLeg;                   // the hind legs are the fore ones' models
        }

        void AbLegs(AbGait g, BmBone body, float phase, float run)
        {
            for (int i = 0; i < 4; i++)
            {
                float s = i % 2 == 0 ? 1f : -1f, p = g.Gallop ? phase + s * 0.35f + (i < 2 ? 0f : 2.5f) : phase + (i == 0 || i == 3 ? 0f : MathX.Pi), up = Mathf.Max(0f, Mathf.Sin(p)) * run;
                Vector3 j = i < 2 ? g.Fore : g.Hind, foot = V3(j.x - Mathf.Cos(p) * g.Stride * run, s * j.y * g.Wide, g.Ankle + up * g.Lift);
                if (run < 0.05f)
                    foot.x += (i == 0 || i == 3 ? 0.12f : -0.12f) * g.Stride;
                if (i < 2)
                    AbLeg("foreU", "foreL", g.Paw, g.ForeA, g.ForeB, body.At(V3(j.x, s * j.y, j.z)), foot, V3(-1f, 0f, 0.1f), g.Ankle, up * 0.7f);
                else
                    AbLeg(g.OneLeg ? "foreU" : "hindU", g.OneLeg ? "foreL" : "hindL", g.HindPaw, g.HindA, g.HindB, body.At(V3(j.x, s * j.y, j.z)), foot, V3(1f, 0f, 0.1f), g.Ankle, up * 0.8f);
            }
        }

        /// A skin wing of two pieces (ability_kit.py's skinwing, `span` long) on side `s` (1: +y), from `root`: raised `up`, swept back by `sweep`, its hand `lag`
        /// behind it and folded in by `fold`.
        void AbWing(BmBone on, Vector3 root, float s, float span, float up, float sweep, float lag, float fold, float bias = 0f)
        {
            Vector3 o = on.At(V3(root.x, s * root.y, root.z));
            AbWingAxes(on, s, up, sweep, out Vector3 x, out Vector3 y, out Vector3 z);
            AbPut("wingA", o, x, y, z, 0f, 0f, 0f, 1f, bias);
            Vector3 wrist = o + x * (0.42f * span) + y * (0.06f * span);
            AbWingAxes(on, s, up + lag, sweep + fold, out x, out y, out z);
            AbPut("wingB", wrist, x, y, z, 0f, 0f, 0f, 1f, bias);
        }

        void AbWingAxes(BmBone on, float s, float up, float sweep, out Vector3 x, out Vector3 y, out Vector3 z)
        {
            float c = Mathf.Cos(up);
            x = on.Way(V3(-Mathf.Sin(sweep) * c, s * Mathf.Cos(sweep) * c, Mathf.Sin(up)));
            y = on.X * Mathf.Cos(sweep) + on.Y * (s * Mathf.Sin(sweep));
            y = (y - x * Vector3.Dot(y, x)).normalized;
            z = Vector3.Cross(y, x) * s;
        }

        // --- Along a curve ----------------------------------------------------------------------------------------------

        // A curve a straight group is laid along (AbAlong): its places evenly spaced, and the frame at each
        const int AbSteps = 24;
        readonly Vector3[] abAt = new Vector3[AbSteps + 1], abAx = new Vector3[AbSteps + 1], abAy = new Vector3[AbSteps + 1], abAz = new Vector3[AbSteps + 1], abFine = new Vector3[65];
        readonly float[] abFar = new float[65];
        readonly Vector3[] abC = new Vector3[16];  // (the curve's own points: what its caller fills in)
        float abLen, abThick;
        Vector3 abWx, abWy, abWz;
        System.Func<Vector3, float, Vector3> abWarp;
        System.Func<Vector3, Vector3> abWay;

        /// A group `len` long, straight along x as modelled, laid along the smooth curve through abC's first `n` points; its z starts near `up`.
        void AbAlong(string group, int n, float len, Vector3 up, float thick = 1f, float bias = 0f)
        {
            int k = 0;
            for (int i = 0; i < n - 1; i++)
            {
                Vector3 b = abC[i], c = abC[i + 1], a = i > 0 ? abC[i - 1] : b * 2f - c, d = i < n - 2 ? abC[i + 2] : c * 2f - b;
                int to = 64 * (i + 1) / (n - 1), from = k;
                for (; k < to || i == n - 2 && k == 64; k++)
                {
                    float u = (k - from) / (float)(to - from), u2 = u * u, u3 = u2 * u;
                    abFine[k] = (b * 2f + (c - a) * u + (a * 2f - b * 5f + c * 4f - d) * u2 + (b * 3f - a - c * 3f + d) * u3) * 0.5f;
                }
            }
            abFar[0] = 0f;
            for (int i = 1; i <= 64; i++)
                abFar[i] = abFar[i - 1] + (abFine[i] - abFine[i - 1]).magnitude;
            for (int i = 0, j = 0; i <= AbSteps; i++)
            {
                float far = abFar[64] * i / AbSteps;
                while (j < 63 && abFar[j + 1] < far)
                    j++;
                abAt[i] = Vector3.Lerp(abFine[j], abFine[j + 1], (far - abFar[j]) / Mathf.Max(1e-4f, abFar[j + 1] - abFar[j]));
            }
            for (int i = 0; i <= AbSteps; i++)
            {
                Vector3 x = (abAt[Mathf.Min(i + 1, AbSteps)] - abAt[Mathf.Max(i - 1, 0)]).normalized;
                up -= x * Vector3.Dot(up, x);
                if (up.sqrMagnitude < 1e-4f)
                    up = Vector3.Cross(x, Mathf.Abs(x.y) < 0.9f ? Vector3.up : Vector3.right);
                abAx[i] = x; abAz[i] = up = up.normalized; abAy[i] = Vector3.Cross(up, x);
            }
            abLen = len; abThick = thick;
            if (abWarp == null)
            {
                abWarp = AbCurve; abWay = AbCurveWay;
            }
            BmPlace(Vector3.zero, Vector3.right, Vector3.forward);
            bmWarp = abWarp; bmWarpWay = abWay;
            BmDraw(bmM.Part(group, bmLv), 1f, bias);
            bmWarp = null; bmWarpWay = null;
        }

        Vector3 AbCurve(Vector3 p, float w)
        {
            float u = Mathf.Clamp01(p.x / abLen) * AbSteps, past = p.x - Mathf.Clamp(p.x, 0f, abLen);
            int i = Mathf.Min((int)u, AbSteps - 1);
            u -= i;
            abWx = Vector3.Lerp(abAx[i], abAx[i + 1], u); abWy = Vector3.Lerp(abAy[i], abAy[i + 1], u); abWz = Vector3.Lerp(abAz[i], abAz[i + 1], u);
            return Vector3.Lerp(abAt[i], abAt[i + 1], u) + abWx * past + abWy * (p.y * abThick) + abWz * (p.z * abThick);
        }

        Vector3 AbCurveWay(Vector3 d) => abWx * d.x + abWy * d.y + abWz * d.z;

        // --- Its lights -------------------------------------------------------------------------------------------------

        /// A place in the figure's frame as one of the arena's, and how high (for what a look draws at a model's own lamp or muzzle).
        V2 AbOnFloor(Vector3 p, out float z)
        {
            z = p.z * mU + m3Rise;
            return mO + mDir * (p.x * mU) + mSide * (p.y * mU);
        }
    }
}
