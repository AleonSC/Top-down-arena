using UnityEngine;

namespace Arena
{
    /// The strange and the small that abilities call, made in Blender (AbilityBlender.cs, whose switch they share; Tools/Blender/wilds.py), posed on the
    /// same clocks as the figures they stand in for: the Hydra, the Octopus, the Phoenix, Earthquake's Burrower, the Tunnel Worm (SculptedMinions.cs), the World Tree
    /// (SculptedDeployables.cs), the Iron Armadillo's ball (SculptedForms.cs), the Rodent Minigun's portal and rodents (RodentMinigunLook.cs).
    public partial class ArenaApp
    {
        // --- The Hydra ----------------------------------------------------------------------------------------------------

        bool BmHydra(Minion m, float t)
        {
            if (!BmAb("Hydra"))
                return false;
            float age = m.Duration > 0f ? m.Duration - m.T : 1f, k = Mathf.Min(MathX.Clamp01(age / 0.5f), m.T >= 0f ? MathX.Clamp01(m.T / 0.5f) : 1f);
            if (k <= 0.02f)
                return true;
            int heads = Game.HydraHeads(m);
            BmHang("body", BmBone.Root.Turn(Vector3.zero, 0f, 0.05f * Mathf.Sin(t * 0.7f + m.Id)), 0f, k * (1f + 0.012f * Mathf.Sin(t * 2f)));
            for (int i = 0; i < heads; i++)
            {
                var tg = Game.HydraTarget(game.Enemies.Values, m, i);
                float a = tg != null ? (tg.Pos - m.Pos).Angle : MathX.Pi / 2f + (i - (heads - 1) / 2f) * 0.8f + Mathf.Sin(t * 1.3f + i) * 0.2f, len = 50f + 4f * Mathf.Sin(t * 3f + i * 2f);
                V2 w = V2.FromAngle(a);
                Vector3 d = V3(w.X * mDir.X + w.Y * mDir.Y, w.X * mSide.X + w.Y * mSide.Y, 0f), q = Vector3.Cross(Vector3.forward, d);
                float hz = 46f + 3f * Mathf.Sin(t * 2.4f + i * 1.9f), bend = 9f * Mathf.Sin(t * 2f + i);
                for (int s = 0; s < 7; s++)
                {
                    float f = s / 6f;
                    abC[s] = (d * (4f + (len - 8f) * f * f * 0.9f + 5f * f) + q * bend * Mathf.Sin(f * 3.1f) + V3(0f, 0f, 15f + (hz - 15f) * Mathf.Sin(f * 1.9f) / 0.95f)) * k;
                }
                AbAlong("neck", 7, 62f, Vector3.forward, k);
                float jaw = 0.10f + 0.34f * Mathf.Max(0f, Mathf.Sin(t * 5f + i * 1.7f)), spit = MnSpit(m, i, tg);  // (drawn back, then snapped forward as it spits)
                if (spit != 0f)
                {
                    jaw = Mathf.Max(jaw, 0.75f * Mathf.Abs(spit));
                    for (int s = 3; s < 7; s++)
                        abC[s] += d * (spit * k * (s - 2) * (spit > 0f ? 4.4f : 2.6f)) + V3(0f, 0f, -spit * k * (s - 2) * 2.2f);
                }
                var head = BmBone.Along(abC[6] - d * (1.5f * k), d + V3(0f, 0f, -0.22f + 0.5f * jaw), Vector3.forward);
                BmHang("head", head, 0.4f, k);
                Vector3 hinge = V3(-1f, 0f, -0.6f);
                var j = head.Turn(Vector3.zero, jaw * 1.3f);
                j.O = head.At(hinge * k) - j.Way(hinge * k);
                BmHang("jaw", j, 0.4f, k);
            }
            return true;
        }

        // --- The Octopus --------------------------------------------------------------------------------------------------

        bool BmOctopus(Minion m, float t)
        {
            if (!BmAb("Octopus"))
                return false;
            var mn = MnOf(m, t);  // (it swims along: a squeeze, a glide, its head tipped into it and its arms behind, MinionMoves.cs)
            Vector3 go = MnWay(mn);
            float z = 30f + 3f * Mathf.Sin(t * 2.4f + m.Id), puff = (0.02f + 0.05f * mn.Fast) * Mathf.Sin(t * (2.4f + 2f * Mathf.Round(mn.Fast)) + m.Id + 1f);
            for (int i = 0; i < Game.OctoArms; i++)
            {
                float a = m.Aim - OctoArmAngle(m, i, t), k = octoStrike[i], wave = Mathf.Sin(t * 2.2f + i * 1.7f);
                Vector3 d = V3(Mathf.Cos(a), Mathf.Sin(a), 0f), q = Vector3.Cross(Vector3.forward, d), root = d * 6f + V3(0f, 0f, z - 8f);
                Vector3 idle = d * (27f + 3f * Mathf.Sin(t * 3f + i)) + q * wave * 7f - go * 11f + V3(0f, 0f, z - 21f + 3f * wave), tip = k > 0f ? Vector3.Lerp(idle, MsTo(octoGoal[i], 10f), k) : idle;
                abC[0] = root;
                for (int s = 1; s <= 5; s++)
                {
                    float f = s / 5f;
                    abC[s] = Vector3.Lerp(root, tip, f) + q * Mathf.Sin(f * 5f + t * 3f + i) * 3.4f * f * (1f - k) + V3(0f, 0f, Mathf.Sin(f * 3.1f) * (k > 0f ? 9f : -4f) + 5f * f * f * (1f - k));
                }
                AbAlong("tent", 6, 40f, Vector3.forward);
            }
            var body = MnTip(mn, z, 0.45f, 0f).Turn(Vector3.zero, 0.05f * Mathf.Sin(t * 1.7f + m.Id), 0.22f * MnGlance(t, m.Id), 0.05f * Mathf.Sin(t * 1.3f + m.Id), V3(0f, 0f, z));
            AbPut("body", body.O, body.X * (1f - puff), body.Y * (1f - puff), body.Z * (1f + 2f * puff));
            return true;
        }

        // --- The Phoenix --------------------------------------------------------------------------------------------------

        bool BmPhoenix(Minion m, float t)
        {
            if (!BmAb("Phoenix"))
                return false;
            var mn = MnOf(m, t);  // (it banks round you, rowing, then sailing on spread wings: MinionMoves.cs)
            float age = m.Duration > 0f && m.T >= 0f ? m.Duration - m.T : t, w = age * 9f + m.Id, sail = KtSoft(Mathf.Sin(age * 1.5f + m.Id) * 3f - 1f), row = 1f - 0.85f * sail, turn = Mathf.Clamp(mn.Turn / 3f, -1f, 1f);
            float flap = Mathf.Sin(w) * row, back = Mathf.Cos(w) * row, z = 26f - flap * 1.6f + 4f * Mathf.Sin(age * 1.5f + m.Id - 0.6f);
            var body = BmBone.Root.Turn(Vector3.zero, -0.05f + 0.04f * back + 0.10f * Mathf.Cos(age * 1.5f + m.Id - 0.6f), 0f, -0.40f * turn, V3(0f, 0f, z));
            BmHang("body", body);
            for (int s = -1; s <= 1; s += 2)
                AbWing(body, V3(3f, 3.6f, 2.4f), s, 40f, 0.25f + 0.08f * sail + 0.58f * flap, 0.10f - 0.08f * flap - 0.06f * sail, 0.42f * back, 0.10f + 0.22f * Mathf.Max(0f, back));
            for (int k = -1; k <= 1; k++)
            {
                for (int i = 0; i <= 5; i++)
                {
                    float u = i / 5f;
                    abC[i] = V3(-11f - u * (k == 0 ? 44f : 37f), k * (0.8f + u * 15f) + Mathf.Sin(age * 8f - i * 1.3f + k * 1.3f) * 5f * u - 22f * turn * u * u, z - 0.6f - u * 9f + Mathf.Sin(age * 6f - i) * 1.6f * u);
                }
                AbAlong("plume", 6, 46f, Vector3.forward, 1f, k == 0 ? 0.5f : 0f);
            }
            return true;
        }

        // --- Under the floor ----------------------------------------------------------------------------------------------

        /// Earthquake's Burrower: rearing out of its hole with its mandibles wide, then a mound of soil on the move, its claws breaking the surface ahead.
        bool BmBurrower(Minion m, float t)
        {
            if (!BmAb("Burrower"))
                return false;
            float age = m.Duration > 0f ? m.Duration - m.T : 1f, runEnd = Game.BurrowerSurface + Game.BurrowerRun, rel = age - Game.BurrowerTelegraph, sc = 0f;
            if (age >= Game.BurrowerSurface)
                sc = Mathf.Min(Mathf.Clamp01((age - Game.BurrowerSurface) / 0.2f), age < runEnd ? 1f : Mathf.Clamp01(1f - (Game.BurrowerSink - m.T) / 0.5f));
            if (sc > 0.01f)
                AbPut("mound", V3(-3f, 0f, 0f), Vector3.right * (0.6f + 0.4f * sc), Vector3.up * (0.6f + 0.4f * sc) * (1f + 0.03f * Mathf.Sin(t * 19f)), Vector3.forward * (sc * (1f + 0.07f * Mathf.Sin(t * 23f))));
            float u = rel >= 0f && rel < 0.6f ? rel < 0.3f ? TEase(rel / 0.3f) : rel < 0.35f ? 1f : 1f - TEase((rel - 0.35f) / 0.25f) : 0f;
            for (int s = -1; s <= 1 && (sc > 0.5f || u > 0.02f); s += 2)
            {
                float dig = Mathf.Sin(t * 14f + s * 1.3f);  // its claws: digging ahead, or thrown wide as it rears
                var hand = u > 0.02f ? BmBone.Along(V3(9f, s * 15f, 46f * u * 0.55f), V3(0.8f, s * 0.7f, 0.5f - 0.3f * u), Vector3.forward) : BmBone.Along(V3(19f + 2.5f * dig, s * 11f, 3.4f + 1.4f * Mathf.Cos(t * 14f + s * 1.3f)), V3(1f, s * 0.18f, 0.18f * dig), Vector3.forward);
                BmHang("hand", s > 0 ? hand : hand.Mirror());
            }
            if (u <= 0.02f)
                return true;
            float top = 44f * u;
            for (int k = 0; k <= 4; k++)
            {
                float f = k / 4f;
                abC[k] = V3(-6f + 16f * f * f, 0f, -6f + (top + 4f) * Mathf.Sin(f * 1.45f));
            }
            AbAlong("neck", 5, 50f, -Vector3.right);
            var head = BmBone.Along(abC[4], V3(1f, 0.08f * Mathf.Sin(t * 21f), 0.35f - 0.5f * u), Vector3.forward);
            BmHang("head", head);
            for (int s = -1; s <= 1; s += 2)
            {
                var j = head.Turn(Vector3.zero, 0f, s * (0.12f + 0.62f * Mathf.Clamp01(u * 1.4f - 0.4f)), 0f, V3(14f, s * 9f, -1.6f));
                BmHang("mandible", s > 0 ? j : j.Mirror(), 0.5f);
            }
            return true;
        }

        /// The Tunnel Worm, up out of the floor by `m.Wind`.

        bool BmWorm(Minion m, float t)
        {
            float up = m.Wind, top = 34f * up;
            if (up <= 0.02f)
                return AbMade("TunnelWorm");
            if (!BmAb("TunnelWorm"))
                return false;
            for (int k = 0; k <= 5; k++)
            {
                float f = k / 5f;
                abC[k] = V3(-7f + 11f * f * f, Mathf.Sin(t * 8f - k * 0.8f + m.Id) * 2f * f, -4f + (top + 4f) * Mathf.Sin(f * 1.571f));
            }
            AbAlong("neck", 6, 44f, -Vector3.right);
            BmHang("dirt", BmBone.Root.Turn(Vector3.zero, 0f, m.Id * 0.9f), 0f, 0.6f + 0.4f * up);
            float open = 0.15f + 0.75f * up * Mathf.Abs(Mathf.Sin(t * 9f + m.Id));
            var head = BmBone.Along(abC[5] + V3(1f, 0f, 1f), V3(1f, 0.10f * Mathf.Sin(t * 8f - 4f + m.Id), 0.28f), Vector3.forward);
            BmHang("head", head);
            for (int i = 0; i < 4; i++)                                                                                  // its mouth's four petals, closing over the teeth
            {
                float a = (i + 0.5f) * MathX.Pi * 0.5f, o = -0.42f + 1.35f * open, c = Mathf.Cos(o), n = Mathf.Sin(o);
                Vector3 r = head.Way(V3(0f, Mathf.Sin(a), Mathf.Cos(a)));
                BmHang("petal", BmBone.Along(head.At(V3(7.4f, 0f, 0f)) + r * 10.2f, head.X * c + r * n, r * c - head.X * n), 0.3f);
            }
            return true;
        }

        // --- The World Tree -----------------------------------------------------------------------------------------------

        void AbWorldTree(float t)
        {
            BmHang("trunkF", BmBone.Root);
            var on = BmBone.Root;
            for (int i = 0; i < 3; i++)                                                                                  // its crown's three tiers, each swaying on the one below
            {
                on = on.Turn(V3(0f, 0f, i == 0 ? 44f : 56f + 15f * i), 0.012f * Mathf.Sin(t * 0.8f + i), 0.02f * Mathf.Sin(t * 0.5f + i * 0.8f), 0.014f * Mathf.Sin(t * 0.67f + i * 0.9f));
                BmHang(i == 0 ? "crownA" : i == 1 ? "crownB" : "crownC", on);
            }
        }

        // --- The Rodent Minigun -------------------------------------------------------------------------------------------

        const int RodentThings = 110000000;  // (their ids for MsThingBegin, past the Stampede's: + the player's or the bullet's)
        static readonly string[] rodentNames = { "Mouse", "Rat", "Hamster" };
        static readonly float[] rodentLong = { 9.5f, 13f, 9.6f }, rodentWide = { 4.2f, 4.8f, 5.8f };
        const float RodentGate = 21f;       // (how high the middle of the portal stands: the shots' height, near enough)

        /// The portal in front of the player, `o` open: the hoop, its dark, the swirl in it, its six barrels turning.
        void AbRodentPortal(Player p, V2 at, float o, float spin, float barrel, float heat)
        {
            if (!MsThingBegin(RodentThings + p.Id, at, p.RmAng, 1f, RmViolet, 46f, 0, 1f, 0f))
                return;
            if (BmAb("RodentPortal"))
            {
                float k = Mathf.Max(0.05f, o);
                bmHot = Rgba.White.WithAlpha(0.35f * heat);
                BmHang("ring", BmBone.Root.Turn(Vector3.zero, 0f, 0f, 0.4f * spin * 0.1f, V3(0f, 0f, RodentGate)), 0f, k);
                BmHang("disc", BmBone.Root.Turn(Vector3.zero, 0f, 0f, 0f, V3(0f, 0f, RodentGate)), 0f, k);
                BmHang("swirl", BmBone.Root.Turn(Vector3.zero, 0f, 0f, -spin, V3(0f, 0f, RodentGate)), 0.6f, k);
                BmHang("studs", BmBone.Root.Turn(Vector3.zero, 0f, 0f, -barrel, V3(0f, 0f, RodentGate)), 0.3f, k);
                bmHot = default(Rgba);
            }
            MsThingEnd();
        }

        /// A rodent `z` off the floor, its legs and tail at `phase`, nose up by `pitch`.
        void AbRodent(int id, V2 at, float ang, Game.Rodent kind, float phase, float stretch, float alpha, float z, float pitch = 0f)
        {
            int n = (int)kind;
            if (!MsThingBegin(RodentThings + 64 + id, at, ang, 0.82f + 0.18f * Mathf.Clamp01((stretch - 1f) / 0.35f), RmViolet, 18f, 0, alpha, 0f, z))
                return;
            if (BmAb(rodentNames[n]))
            {
                float l = rodentLong[n], w = rodentWide[n], run = Mathf.Sin(phase);
                var body = BmBone.Root.Turn(V3(0f, 0f, w), -pitch + 0.10f * Mathf.Cos(phase), 0f, 0f, V3(0f, 0f, 0.4f * Mathf.Abs(run)));
                BmHang("body", body);
                for (int i = 0; i < 4; i++)
                {
                    float s = i % 2 == 0 ? 1f : -1f, swing = (i == 0 || i == 3 ? run : -run) * 0.9f;
                    var leg = BmBone.Along(body.At(V3(l * (i < 2 ? 0.55f : -0.5f), s * w * 0.55f, w * 0.62f)), body.Way(V3(Mathf.Sin(swing), s * 0.25f, -Mathf.Cos(swing))), body.X);
                    BmHang("leg", leg);
                }
                if (kind != Game.Rodent.Hamster)
                {
                    float wig = run * w * 0.7f, len = l * 1.7f;
                    abC[0] = body.At(V3(-l * 0.98f, 0f, w * 0.8f)); abC[1] = abC[0] + V3(-len * 0.33f, wig * 0.5f, 0.6f); abC[2] = abC[0] + V3(-len * 0.66f, wig, 1.4f); abC[3] = abC[0] + V3(-len * 0.96f, -wig, 3f);
                    AbAlong("tail", 4, len, Vector3.forward);
                }
            }
            MsThingEnd();
        }
    }
}
