using UnityEngine;

namespace Arena
{
    /// The great beasts that abilities call, made in Blender (AbilityBlender.cs, whose switch they share; Tools/Blender/herd.py), posed on the same clocks
    /// as the figures they stand in for (SculptedHerd.cs, SleepyCatLook.cs): Mammoth Fall's mammoth, the Tidal Tusker, the Tortoise Oracle, the Land
    /// Shark, the Stampede, Honey Raid's bee, the Sleepy Cat.
    public partial class ArenaApp
    {
        // --- Tusks --------------------------------------------------------------------------------------------------------

        static readonly AbGait mammothGait = new AbGait { Fore = V3(18f, 15f, 34f), Hind = V3(-24f, 15f, 34f), ForeA = 16.5f, ForeB = 15f, HindA = 16.5f, HindB = 15f, Ankle = 3.9f, Wide = 1.1f, Stride = 6f, Lift = 5f, OneLeg = true };

        void AbMammoth(float form, float stomp)
        {
            bmTint = Rgba.White.Mix(MfViolet, 0.55f * (1f - form));
            float b = Mathf.Abs(Mathf.Sin(stomp)) * 1.6f, sway = Mathf.Sin(stomp * 0.8f), tail = Mathf.Sin(stomp) * 4f;
            var body = BmBone.Root.Turn(V3(0f, 0f, 40f), 0.02f * Mathf.Sin(stomp * 2f), 0f, 0.035f * Mathf.Sin(stomp), V3(0f, 0f, b));
            BmHang("body", body);
            AbLegs(mammothGait, body, stomp + MathX.Pi * 0.5f, 1f);
            BmHang("tail", BmBone.Along(body.At(V3(-41f, 0f, 45f)), V3(-0.42f, tail * 0.06f, -1f), V3(-1f, 0f, 0.42f)));
            var head = body.Turn(V3(30f, 0f, 56f), 0.05f * sway, 0f, -0.03f * Mathf.Sin(stomp));
            BmHang("head", head);
            abC[0] = head.At(V3(54.5f, 0f, 50f)); abC[1] = head.At(V3(60f, sway * 1f, 40f)); abC[2] = head.At(V3(61f, sway * 3f, 28f)); abC[3] = head.At(V3(62.5f, sway * 5f, 17f)); abC[4] = head.At(V3(70f, sway * 6f, 12.5f));
            AbAlong("trunk", 5, 46f, Vector3.forward);
        }

        void AbTusker(Zone z, TkView v, float rear, float t)
        {
            float st = Mathf.Sin(v.Step * 0.14f), ct = Mathf.Cos(v.Step * 0.14f), sw = Mathf.Sin(t * 5f);
            var body = BmBone.Root.Turn(V3(-20f, 0f, 4f), -0.55f * rear, 0f, 0.03f * st, V3(0f, 0f, 0.8f * Mathf.Abs(st)));  // (rearing: everything turns up round the hind feet)
            BmHang("body", body);
            for (int i = 0; i < 4; i++)
            {
                float s = i % 2 == 0 ? -1f : 1f, ph = i == 0 || i == 3 ? 1f : -1f, x = i < 2 ? 13f : -16f, up = Mathf.Max(0f, ct * ph) * 2f * Mathf.Min(1f, v.Step);
                Vector3 hip = body.At(V3(x, s * 11f, 24f)), foot = V3((i < 2 ? 13f : -17f) + st * 4f * ph, s * 12.5f, 2.7f + up);
                if (i < 2 && rear > 0.05f)
                    foot = Vector3.Lerp(foot, hip + V3(9f, 0f, -14f - 4f * s), Mathf.Clamp01(rear * 1.5f));
                AbLeg("foreU", "foreL", "paw", 11.5f, 10.5f, hip, foot, V3(i < 2 ? -1f : 1f, 0f, 0.1f), 2.7f, i < 2 ? 0.6f * rear : 0.1f * up);
            }
            BmHang("tail", BmBone.Along(body.At(V3(-29f, 0f, 35f)), body.Way(V3(-0.45f, sw * 0.25f, -1f)), body.Way(V3(-1f, 0f, 0.45f))));
            var head = body.Turn(V3(17f, 0f, 44f), 0.15f * rear + 0.03f * Mathf.Sin(t * 1.3f), 0f, 0f);
            BmHang("head", head);
            float ea = 0.5f + v.Flap * 0.6f + Mathf.Sin(t * 3f) * 0.12f;
            for (int s = -1; s <= 1; s += 2)
                AbPut("ear", head.At(V3(26f, s * 9.4f, 46f)), head.Way(V3(-Mathf.Sin(ea), s * Mathf.Cos(ea), 0f)), head.Way(V3(Mathf.Cos(ea), s * Mathf.Sin(ea), 0f)), head.Z);
            float off = rear > 0.05f ? 0f : MathX.WrapPi(v.Trunk - v.Face), live = Mathf.Sin(t * 2.2f);                  // the trunk: out toward what it sprays, curled up as it rears
            for (int i = 0; i < 5; i++)
            {
                float u = i / 4f, g = off * u, far = 30f * u, up = Mathf.Clamp01(rear * 3f);
                Vector3 to = V3(40f + Mathf.Cos(g) * far, Mathf.Sin(g) * far + live * 1.5f * u, 40f - 12f * Mathf.Sin(u * MathX.Pi * 0.72f) + 4f * u * u), curl = V3(40f + 14f * Mathf.Sin(u * 2.4f), 0f, 40f + 24f * u * u + 3f * u);
                abC[i] = head.At(Vector3.Lerp(to, curl, up));
            }
            bmHot = z.Side != 0 ? TkFoam.WithAlpha(0.5f) : default(Rgba);
            AbAlong("trunk", 5, 34f, Vector3.forward);
            bmHot = default(Rgba);
        }

        // --- A shell and a fin --------------------------------------------------------------------------------------------

        void AbTortoise(float t)
        {
            float b = Mathf.Sin(t * 0.8f), turn = Mathf.Sin(t * 0.35f) * 0.35f;
            AbPut("body", Vector3.zero, Vector3.right, Vector3.up, Vector3.forward * (1f + 0.022f * b));  // (its shell lifts as it breathes, its feet stay down)
            float top = 45.4f * (1f + 0.022f * b);
            BmHang("hand1", BmBone.Root.Turn(Vector3.zero, 0f, t * 0.6f + MathX.Pi * 0.5f, 0f, V3(0f, 0f, top + 0.5f)), 3f);
            BmHang("hand2", BmBone.Root.Turn(Vector3.zero, 0f, t * 0.05f + MathX.Pi * 0.5f, 0f, V3(0f, 0f, top)), 2f);
            Vector3 n0 = V3(37f, 0f, 17f + 0.4f * b), n1 = V3(38f + 17f * Mathf.Cos(turn), 17f * Mathf.Sin(turn), 27f + 1.2f * b), d = n1 - n0;
            BmHang("neck", BmBone.Along(n0, d, Vector3.forward), 0f, 1f, d.magnitude / 21f);
            BmHang("head", BmBone.Root.Turn(Vector3.zero, 0.12f + 0.03f * b, turn * 1.3f, 0f, n1 + V3(3f, 0f, 3f)), 0.5f);
        }

        void AbLandShark(float pitch, float open, float t)
        {
            float wag = Mathf.Sin(t * 14f) * 5f;
            var body = BmBone.Root.Turn(V3(0f, 0f, 16f), -pitch, -0.012f * wag);
            BmHang("body", body);
            BmHang("jaw", body.Turn(V3(27f, 0f, 11f), 0.66f * open), 0.3f);
            abC[0] = body.At(V3(-24f, 0f, 16.5f)); abC[1] = body.At(V3(-40f, wag * 0.3f, 16.8f)); abC[2] = body.At(V3(-56f, wag * 0.9f, 17.4f)); abC[3] = body.At(V3(-71f, wag * 1.8f, 18f));
            AbAlong("tail", 4, 47f, body.Z);
        }

        // --- The Stampede -------------------------------------------------------------------------------------------------

        static readonly string[] herdNames = { "Bison", "Boar", "Stag" };
        static readonly Vector3[] herdNeck = { V3(15f, 0f, 23f), V3(11f, 0f, 17f), V3(8f, 0f, 26f) };
        static readonly AbGait[] herdGaits =
        {
            new AbGait { Fore = V3(10.6f, 6f, 16f), Hind = V3(-13.4f, 5.6f, 16f), ForeA = 8.8f, ForeB = 7.8f, HindA = 8.8f, HindB = 7.8f, Ankle = 2.8f, Stride = 8.6f, Lift = 4.6f, Gallop = true, OneLeg = true },
            new AbGait { Fore = V3(8.4f, 4.4f, 12f), Hind = V3(-11.6f, 4.2f, 12f), ForeA = 6.6f, ForeB = 6f, HindA = 6.6f, HindB = 6f, Ankle = 2.4f, Stride = 7.4f, Lift = 4f, Gallop = true, OneLeg = true },
            new AbGait { Fore = V3(8.6f, 3.8f, 19.6f), Hind = V3(-12.4f, 3.8f, 19.6f), ForeA = 10.2f, ForeB = 9.4f, HindA = 10.2f, HindB = 9.4f, Ankle = 1.8f, Stride = 10f, Lift = 5.4f, Gallop = true, OneLeg = true },
        };

        void AbStampeder(int kind, float run)
        {
            float ph = run * 1.6f, bound = Mathf.Sin(ph + 0.6f);
            var body = BmBone.Root.Turn(V3(0f, 0f, herdGaits[kind].Fore.z), 0.11f * bound, 0f, 0f, V3(0f, 0f, 0.4f + 1.8f * Mathf.Abs(Mathf.Cos(ph))));
            BmHang("body", body);
            AbLegs(herdGaits[kind], body, ph, 1f);
            BmHang("head", body.Turn(herdNeck[kind], -0.16f * bound + (kind == 2 ? 0f : 0.06f)), 0.3f);
        }

        // --- Honey Raid's bee ---------------------------------------------------------------------------------------------

        void AbHoneyBee(int id, bool full, float t)
        {
            float beat = Mathf.Sin(t * 60f + id);
            var body = BmBone.Root.Turn(V3(0f, 0f, 17f), 0.05f * Mathf.Sin(t * 2.6f + id), 0f, 0.04f * Mathf.Sin(t * 3.1f + id), V3(0f, 0f, 1.2f * Mathf.Sin(t * 6f + id)));
            BmHang("body", body);
            if (full)
                BmHang("pot", BmBone.Root.Turn(V3(-6f, 0f, 8f), 0.07f * Mathf.Sin(t * 2.6f + id - 0.7f), 0f, 0.06f * Mathf.Sin(t * 3.1f + id - 0.7f)));
            for (int s = -1; s <= 1; s += 2)
            {
                AbWingAxes(body, s, 0.42f + 0.38f * beat, 0.24f, out Vector3 x, out Vector3 y, out Vector3 z);
                AbPut("wingH", body.At(V3(2f, s * 9f, 35f)), x, y, z, 0f, 0f, 0f, 1f, 1f);
            }
        }

        // --- The Sleepy Cat -----------------------------------------------------------------------------------------------

        static readonly AbGait catGait = new AbGait { Fore = V3(10.4f, 4.4f, 15.4f), Hind = V3(-12.6f, 4.6f, 16.4f), ForeA = 8f, ForeB = 8.4f, HindA = 8f, HindB = 8.4f, Ankle = 2.2f, Stride = 9f, Lift = 4.4f, Gallop = true };

        /// Prowling at `sp` of its full speed, its stride at `s`; a fresh meow opens its mouth. Where its mouth is, on the floor and off it.
        void AbCatRuns(Zone z, V2 at, float sp, float s, float alpha, float t, out V2 mouth, out float up)
        {
            float meow = z.GunCd < 0.3f ? Mathf.Sin(Mathf.Clamp01(z.GunCd / 0.3f) * MathX.Pi * 0.9f + 0.2f) : 0f, k = CatScale;
            mouth = at + V2.FromAngle(z.Aim) * (36f * k);
            up = 24f * k;
            if (!MsThingBegin(z.Id, at, z.Aim, k, CatGold, 44f, 0, alpha))
                return;
            if (BmAb("SleepyCat"))
            {
                float bound = sp * Mathf.Sin(s + 0.6f), still = 1f - sp;
                var body = BmBone.Root.Turn(V3(-2f, 0f, 16f), 0.12f * bound, 0f, 0f, V3(0f, 0f, 0.25f * still * Mathf.Sin(t * 2.4f) + 1.8f * sp * Mathf.Abs(Mathf.Sin(s))));
                BmHang("body", body);
                AbLegs(catGait, body, s, sp);
                var head = body.Turn(Vector3.zero, -0.12f * bound - 0.18f * meow, 0.18f * still * Mathf.Sin(t * 0.8f + z.Id), 0f, V3(21f + 2.5f * sp, 0f, 26f - 1.5f * sp));
                BmHang("head", head, 0.4f);
                BmHang("jaw", head.Turn(V3(1f, 0f, -4f), 0.06f + 0.6f * meow), 0.4f);
                float sway = still > 0.5f ? 4f * Mathf.Sin(t * 1.8f + z.Id) : 3f * Mathf.Sin(s * 0.5f);
                abC[0] = body.At(V3(-17.6f, 0f, 20.4f)); abC[1] = abC[0] + V3(-8.6f, sway * 0.3f, 2f + 2f * still); abC[2] = abC[0] + V3(-16f - 2f * sp, sway * 0.9f, 7f + 5f * still); abC[3] = abC[0] + V3(-21f - 5f * sp, sway * 1.6f, 14f + 7f * still - 3f * Mathf.Cos(s) * sp);
                AbAlong("tail", 4, 28f, Vector3.forward);
            }
            MsThingEnd();
        }

        /// Curled up asleep, breathing slowly, its face toward you.
        void AbCatNaps(Zone z, V2 at, float alpha, float t)
        {
            if (!MsThingBegin(z.Id, at, MathX.Pi, CatScale, CatLilac, 44f, 0, alpha))
                return;
            if (BmAb("SleepyCatNap"))
            {
                float b = fxOn ? Mathf.Sin(t * 2.4f) : 0f;
                AbPut("body", Vector3.zero, Vector3.right * (1f + 0.012f * b), Vector3.up * (1f + 0.012f * b), Vector3.forward * (1f + 0.045f * b));
                BmHang("head", BmBone.Root.Turn(Vector3.zero, 0.10f, 0.95f, 0.12f, V3(14f, 12f, 11.4f + 0.3f * b)), 0.6f);
            }
            MsThingEnd();
        }
    }
}
