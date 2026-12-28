using UnityEngine;

namespace Arena
{
    /// The Summoner's beasts, made in Blender (AbilityBlender.cs, whose switch they share; Tools/Blender/beasts.py), posed on the same clocks as the
    /// figures they stand in for: the wolves and the Bear, the spiders and the Brood Queen, the bats, the imps.
    public partial class ArenaApp
    {
        /// A minion's Blender model; false: none, or switched off.
        bool BmMinion(Minion m, Enemy e, float t)
        {
            switch (m.Kind)
            {
                case MinionKind.Wolf: return BmWolf(m, t);
                case MinionKind.Bear: return BmBear(m, t);
                case MinionKind.Spider: return BmSpider("Spider", t * 11f + m.Id, Mathf.Clamp01(m.Wind), 0f);
                case MinionKind.Broodling: return BmSpider("Broodling", t * (m.Stacks == 0 ? 30f : 12f) + m.Id, 0f, m.Wind);
                case MinionKind.BroodQueen: return BmSpider("BroodQueen", m.Stacks == 1 ? t * 9f + m.Id : m.Stacks == 2 ? Mathf.Sin(t * 3f) * 0.6f : t * 2f, 0f, Mathf.Clamp01(m.Wind));
                case MinionKind.Bat: return BmBat(m, t);
                case MinionKind.BloodImp: return BmImp("BloodImp", m, t);
                case MinionKind.Imp: return BmImp("Imp", m, t);
                case MinionKind.Hydra: return BmHydra(m, t);  // (AbilityWilds.cs, with the four below)
                case MinionKind.Octopus: return BmOctopus(m, t);
                case MinionKind.Phoenix: return BmPhoenix(m, t);
                case MinionKind.TunnelWorm: return BmWorm(m, t);
                case MinionKind.Burrower: return BmBurrower(m, t);
                case MinionKind.BasaltGolem: return BmBasalt(m, e, t);  // (these two: AbilityStones.cs)
                case MinionKind.ClotCrystal: return BmClotCrystal(m, t);
                case MinionKind.SkeletonGuard: return Game.IsColossus(m) ? BmBoneColossus(m, t) : BmSkeleton(m, t);
                case MinionKind.SoulLantern: return BmSoulLantern(m, t);
                case MinionKind.ThrownScythe: case MinionKind.TwinScythe: return BmScythes(m);
                case MinionKind.Turret: return BmSentry(m);
                case MinionKind.VectorBlock: return BmVectorBlock(m);
                case MinionKind.Demon: return BmDemon(m, t);  // (AbilityCreatures.cs, to the Stone Sentinel)
                case MinionKind.Fairy: return BmFairy(m, t);
                case MinionKind.Butterfly: return BmButterfly(m, t);
                case MinionKind.Wyvern: return BmWyvern(m, t);
                case MinionKind.Bee: return BmBee(m, t);
                case MinionKind.Treant: return BmTreant(m, t);
                case MinionKind.StoneSentinel: return BmStoneSentinel(m, e);
                case MinionKind.OrbitShard: return BmShard(m, t);  // (AbilityFamiliars.cs, with those below)
                case MinionKind.DancingBlade: return BmDancer(m, t);
                case MinionKind.Glyph: return BmGlyph(m, t);
                case MinionKind.Grimoire: return BmTome(m, t);
                case MinionKind.Nimbus: return BmNimbus(m, t);
                case MinionKind.StormOrb: return BmStormOrb(m, t);
                case MinionKind.LightOrb: return BmLightOrb(m, t);
                case MinionKind.Sprite: return BmSprite(m, t);
                case MinionKind.Wisp: return BmLanternWisp(m, t);
                case MinionKind.BileBall: return BmBile(m, t);
                case MinionKind.Echo: return BmEcho(m, t);
                case MinionKind.WailingSpirit: return BmWailer(m, t);
                case MinionKind.AssaultBot: case MinionKind.TankBot: case MinionKind.MedicBot: return BmBot(m, e, t);  // (AbilityBots.cs)
                case MinionKind.BumbleBot: return BmBumbleBot(m, t);
            }
            return false;
        }

        // --- Four legs --------------------------------------------------------------------------------------------------

        static readonly AbGait wolfGait = new AbGait { Fore = V3(7.4f, 3.7f, 13.4f), Hind = V3(-9.6f, 3.5f, 13.8f), ForeA = 6.4f, ForeB = 6.8f, HindA = 6.6f, HindB = 7.6f, Ankle = 1.4f, Stride = 6.6f, Lift = 3.4f, Gallop = true };
        static readonly AbGait bearGait = new AbGait { Fore = V3(8.6f, 5.8f, 13.4f), Hind = V3(-10.6f, 6f, 13.2f), ForeA = 6.6f, ForeB = 6.6f, HindA = 6.6f, HindB = 6.6f, Ankle = 2f, Wide = 1.1f, Stride = 5.6f, Lift = 2.6f };
        static readonly Rgba BeastRage = new Rgba(1f, 0.35f, 0.29f);

        bool BmWolf(Minion m, float t)
        {
            bool alpha = m.Scale > 1.01f;
            if (!BmAb(alpha ? "WolfAlpha" : "Wolf"))
                return false;
            var v = BearViewOf(m, t);
            MsBiteOf(v, 6f, out float jaw, out float lunge);
            float ph = v.Phase * 1.9f, bound = v.Run * Mathf.Sin(ph + 0.6f), still = 1f - v.Run, breath = Mathf.Sin(t * 3.4f + m.Id) * still;
            var body = BmBone.Root.Turn(V3(-2f, 0f, 13f), 0.13f * bound - 0.03f * jaw, 0f, 0f, V3(lunge * 0.25f, 0f, 0.2f * breath + v.Run * (0.8f + 1.1f * Mathf.Cos(ph * 2f))));
            BmHang("body", body);
            AbLegs(wolfGait, body, ph, v.Run);
            var neck = body.Turn(V3(5f, 0f, 16f), 0.20f * v.Run - 0.16f * bound - 0.1f * jaw + 0.02f * breath, 0.10f * still * Mathf.Sin(t * 0.8f + m.Id), 0f, V3(lunge * 0.35f, 0f, 0f));
            BmHang("neckF", neck);
            var head = neck.Turn(V3(13f, 0f, 22f), 0.02f - 0.08f * v.Run - 0.22f * jaw, 0.16f * still * Mathf.Sin(t * 0.8f + m.Id + 0.4f), 0f, V3(lunge * 0.4f, 0f, 0f));
            bmHot = jaw > 0.5f ? BeastRage : default(Rgba);
            BmHang("head", head, 0.5f);
            bmHot = default(Rgba);
            BmHang("jaw", head.Turn(V3(14.6f, 0f, 20.2f), 0.10f + 0.62f * jaw), 0.5f);
            float sway = v.Run > 0.3f ? Mathf.Sin(ph) * 2.6f * v.Run : 2.4f * Mathf.Sin(t * 5f + m.Id), lift = 2.6f * v.Run;
            abC[0] = body.At(V3(-13.4f, 0f, 16f)); abC[1] = abC[0] + V3(-5.6f, sway * 0.3f, -1.6f + lift * 0.6f); abC[2] = abC[0] + V3(-10.6f, sway * 0.8f, -4.4f + lift * 1.3f); abC[3] = abC[0] + V3(-15f, sway * 1.5f, -6.4f + lift * 2f);
            AbAlong("tail", 4, 18f, Vector3.forward);
            return true;
        }

        bool BmBear(Minion m, float t)
        {
            if (!BmAb("Bear"))
                return false;
            bool mocked = false;
            BearMockBear(m, t, ref mocked);
            if (mocked)
                return true;
            var v = BearViewOf(m, t);
            MsBiteOf(v, 9f, out float jaw, out float lunge);
            float ph = v.Phase * 1.2f, still = 1f - v.Run, breath = Mathf.Sin(t * 2.6f + m.Id) * still, roll = 0.05f * v.Run * Mathf.Sin(ph);
            var body = BmBone.Root.Turn(V3(-2f, 0f, 12f), 0.05f * v.Run * Mathf.Sin(ph * 2f) - 0.06f * jaw, 0f, roll, V3(lunge * 0.2f, 0f, 0.3f * breath + v.Run * 0.7f * Mathf.Abs(Mathf.Cos(ph))));
            BmHang("body", body);
            AbLegs(bearGait, body, ph, v.Run);
            var neck = body.Turn(V3(8f, 0f, 18f), 0.12f * v.Run - 0.12f * jaw + 0.02f * breath, 0.08f * still * Mathf.Sin(t * 0.7f + m.Id), 0f, V3(lunge * 0.4f, 0f, 0f));
            BmHang("neckF", neck);
            var head = neck.Turn(V3(15f, 0f, 20f), 0.04f - 0.2f * jaw, 0.14f * still * Mathf.Sin(t * 0.7f + m.Id + 0.4f), 0f, V3(lunge * 0.4f, 0f, 0f));
            bmHot = jaw > 0.5f ? BeastRage : default(Rgba);
            BmHang("head", head, 0.5f);
            bmHot = default(Rgba);
            BmHang("jaw", head.Turn(V3(17f, 0f, 17.8f), 0.08f + 0.6f * jaw), 0.5f);
            return true;
        }

        // --- Eight legs -------------------------------------------------------------------------------------------------

        /// A spider: its legs step in turn, tuck under it in a `leap`, and it rears to `bite`.
        bool BmSpider(string model, float walk, float leap, float bite)
        {
            if (!BmAb(model))
                return false;
            float up = 9f * leap, rear = 0.22f * bite - 0.25f * leap;
            var body = BmBone.Root.Turn(V3(0f, 0f, 9.5f), -rear, 0f, 0f, V3(0f, 0f, up + 0.35f * Mathf.Sin(walk * 2f)));
            BmHang("belly", body.Turn(V3(-0.6f, 0f, 9.6f), 0.05f * Mathf.Sin(walk * 0.5f) - 0.12f * bite, 0.05f * Mathf.Sin(walk)));
            var front = body.Turn(V3(0f, 0f, 9.6f), 0f, 0f, 0f, V3(3f * bite, 0f, 0f));
            BmHang("front", front);
            for (int s = -1; s <= 1; s += 2)
            {
                float open = 0.12f + 0.5f * bite, y = s * open;  // its fangs, spread and struck down
                Vector3 x = front.Way(V3(Mathf.Cos(0.75f - 0.5f * bite), Mathf.Sin(y) * 0.7f, -Mathf.Sin(0.75f - 0.5f * bite))).normalized, z = front.Way(V3(Mathf.Sin(0.75f), 0f, Mathf.Cos(0.75f)));
                var f = BmBone.Along(front.At(V3(8.6f, s * 1.9f, 8.4f)), x, z);
                BmHang("fang", s > 0 ? f : f.Mirror(), 0.6f);
                for (int i = 0; i < 4; i++)
                {
                    float p = walk + i * 1.6f + (s > 0 ? 0f : MathX.Pi), a = 1.02f - 0.68f * i + Mathf.Sin(p) * 0.17f * (1f - leap), lift = Mathf.Max(0f, Mathf.Cos(p)) * 2.6f * (1f - leap), far = (i == 0 || i == 3 ? 22.5f : 20f) - 9f * leap;
                    Vector3 d = V3(Mathf.Sin(a), s * Mathf.Cos(a), 0f), hip = body.At(V3(3.8f - i * 2.1f, s * 3f, 9f)), foot = V3(3.8f - i * 2.1f, s * 3f, 0f) + d * far;
                    foot.z = 0.4f + lift + leap * 11f;
                    if (i == 0 && bite > 0f)
                        foot = Vector3.Lerp(foot, hip + V3(17f, s * 7f, 8f), bite * 0.8f);  // (its front pair raised at you)
                    BmLimb("legU", "legL", 12.5f, 20.5f, hip, foot, V3(0f, 0f, 1f) + d * 0.15f, out _);
                }
            }
            return true;
        }

        /// Mending Web's spider: scuttling as it weaves, then at rest at the middle.
        void AbWebSpider(Zone z, V2 at, V2 face, bool busy, float t, float alpha)
        {
            if (!MsThingBegin(z.Id, at, face.Angle, 0.85f, Game.WebColor, 30f, 0, alpha))
                return;
            BmSpider("MendingSpider", busy ? t * 24f : Mathf.Sin(t * 1.6f) * 0.5f, 0f, 0f);
            MsThingEnd();
        }

        // --- Skin wings -------------------------------------------------------------------------------------------------

        bool BmBat(Minion m, float t)
        {
            if (!BmAb("Bat"))
                return false;
            float w = t * 30f + m.Id * 1.7f, flap = Mathf.Sin(w), glide = 0.5f + 0.5f * Mathf.Sin(t * 1.9f + m.Id * 2.3f);
            var body = BmBone.Root.Turn(Vector3.zero, 0.10f + 0.12f * Mathf.Sin(t * 5f + m.Id), 0f, 0.3f * Mathf.Sin(t * 2.4f + m.Id * 1.3f), V3(0f, 0f, 24f - flap * 1.4f));
            BmHang("body", body);
            for (int s = -1; s <= 1; s += 2)
                AbWing(body, V3(1.4f, 2.4f, 1.2f), s, 20f, 0.22f + 0.72f * flap, 0.12f - 0.10f * flap, 0.55f * Mathf.Cos(w), 0.18f + 0.30f * Mathf.Max(0f, Mathf.Cos(w)) * (1.2f - glide));
            return true;
        }

        /// An imp in the air (`name`: whose), its claw coming down by `m.Wind`.
        bool BmImp(string name, Minion m, float t)
        {
            if (!BmAb(name))
                return false;
            float w = t * 26f + m.Id * 1.9f, flap = Mathf.Sin(w), strike = Mathf.Clamp01(m.Wind), tail = Mathf.Sin(t * 9f + m.Id);
            var body = BmBone.Root.Turn(Vector3.zero, 0.12f + 0.35f * strike, 0f, 0.08f * Mathf.Sin(t * 3f + m.Id), V3(1.5f * strike, 0f, 13f - flap * 0.6f));
            BmHang("body", body);
            for (int s = -1; s <= 1; s += 2)
            {
                AbWing(body, V3(-1.4f, 1.6f, 2.4f), s, 13.5f, 0.42f + 0.62f * flap, 0.35f, 0.5f * Mathf.Cos(w), 0.25f);
                float up = s > 0 ? strike : strike * 0.3f;
                Vector3 from = body.At(V3(1.2f, s * 3.2f, 2.2f)), to = body.At(V3(6.2f + 3f * up, s * (4.4f - 1.6f * up), -1.2f + 3f * Mathf.Sin(up * MathX.Pi) - 1.5f * up));
                BmLimb("armU", "armL", 4.2f, 5.2f, from, to, V3(-0.5f, s * 0.9f, -0.4f), out _, 0.4f);
            }
            abC[0] = body.At(V3(-2f, 0f, -4.4f)); abC[1] = abC[0] + V3(-3.6f, tail * 1.2f, -1.6f); abC[2] = abC[0] + V3(-7f, tail * 2.6f, 0.6f); abC[3] = abC[0] + V3(-9.6f, tail * 3.4f, 4.4f);
            AbAlong("tail", 4, 14.6f, Vector3.up);
            return true;
        }
    }
}
