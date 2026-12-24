using UnityEngine;

namespace Arena
{
    /// The Singularity's faction, the Infall, made in Blender (Docs/BlenderModels.md; Tools/Blender/infall.py, drawn by BlenderModel.cs) in the
    /// 3D view, in place of the figures built in code (SculptedInfall.cs), with the same sizes, reach and tells: an Orbiter's orbs turn where
    /// they hit, a Pulsar's lamps point down its beams, a Collapsar shrinks and darkens as it's hurt. F1, World: Blender Infall switches
    /// between the two.
    public partial class ArenaApp
    {
        static bool infallBlenderRead, infallBlender;

        internal static bool InfallBlender
        {
            get
            {
                if (!infallBlenderRead)
                {
                    infallBlenderRead = true;
                    infallBlender = PlayerPrefs.GetInt("infall_blender", 1) != 0;
                }
                return infallBlender;
            }
            set
            {
                infallBlenderRead = true;
                infallBlender = value;
                PlayerPrefs.SetInt("infall_blender", value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        /// The model to pose next, `coarser` finenesses down; false: none, or switched off (the figure built in code then).
        bool BmInfall(string name, int coarser = 0)
        {
            bmM = InfallBlender ? BmModel.Get(name) : null;
            if (bmM == null)
                return false;
            bmLv = Mathf.Min(2, (BossLevel >= 0 ? BossLevel : BmLevel) + coarser);
            bmTint = Rgba.White; bmHot = default(Rgba); bmRoot = BmBone.Root;
            return true;
        }

        /// What stands or floats at `at`, nodded, turned and rolled about its own middle.
        static BmBone BmAt(Vector3 at, float pitch = 0f, float yaw = 0f, float roll = 0f) => BmBone.Root.Turn(Vector3.zero, pitch, yaw, roll, at);

        /// A hole `R` across its half at `c`: the light round its rim faces you, its arms wind in on a disc leaning toward you; `hot`: how
        /// white they burn. Leaves the hole's model as the one posed.
        void BmHole(Vector3 c, float R, float t, float hot, int coarser = 0)
        {
            if (!BmInfall("SmallWell", coarser))
                return;
            float k = R / 13f;
            BmBone on = BmFacing(c), disc = BmBone.Along(c, on.Y, Vector3.forward * 0.62f + on.X * 0.55f);
            bmHot = Rgba.White.WithAlpha(0.55f * hot);
            BmHang("arms", disc.Turn(Vector3.zero, 0f, -t * 4f), 0f, k);
            BmHang("ball", on, 0f, k);
            BmHang("ring", on, 1f, k * (1f + 0.04f * hot));
            bmHot = default(Rgba);
        }

        /// The same on its other side: a hand or a leg's mirror image.
        static BmBone BmOther(BmBone b) => new BmBone { O = V3(b.O.x, -b.O.y, b.O.z), X = V3(b.X.x, -b.X.y, b.X.z), Y = V3(b.Y.x, -b.Y.y, b.Y.z), Z = V3(b.Z.x, -b.Z.y, b.Z.z) };

        /// What the two in robes share: the robe swaying round their steps, the cape over it, the cowl; `nod`: how far it looks down. Where
        /// its chest is.
        BmBone BmPilgrim(Enemy e, float lean, float nod, float t)
        {
            MsWalk(e, out float swing, out float amt, out V2 mv);
            float breath = Mathf.Sin(t * 1.9f + e.Id);
            var hips = BmBone.Root.Turn(V3(0f, 0f, 18f), 0.4f * lean, 0.05f * swing * amt, 0.04f * swing * amt, V3(0f, 0f, Mathf.Abs(swing) * amt));
            var chest = hips.Turn(V3(0f, 0f, 22f), 0.6f * lean + 0.06f * mv.X * amt, -0.09f * swing * amt, -0.05f * swing * amt, V3(0f, 0f, 0.25f * breath));
            BmCloth("robe", hips, V3(0f, 0f, 27f), V3(-3.5f * mv.X, -3.5f * mv.Y + 1.8f * swing, 0f) * amt, 0.35f + 0.55f * amt, t + e.Id, 1f + 0.05f * amt * Mathf.Abs(swing));
            BmHang("chest", chest);
            BmHang("hood", chest.Turn(V3(0.6f, 0f, 37f), nod + 0.02f * breath - 0.5f * lean, 0.05f * Mathf.Sin(t * 0.9f + e.Id)), 0.3f);
            return chest;
        }

        /// The Void Acolyte: bent over the little hole it feeds, which swells between its hands as it winds up.
        bool BmVoidAcolyte(Enemy e, float t)
        {
            if (!BmInfall("VoidAcolyte"))
                return false;
            MsWalk(e, out float swing, out float amt, out _);
            float wind = e.Winding ? 0.5f + 0.5f * Mathf.Sin(t * 18f) : 0f, strain = e.Winding ? 1f : 0f, R = 4.6f + 3.4f * wind;
            Vector3 c = V3(21f, 0f, 29f + Mathf.Abs(swing) * amt + 0.5f * Mathf.Sin(t * 2.3f + e.Id));
            MsGlow(c.x, c.y, c.z, R * 2.1f, R * 2.1f, R * 2.1f, InfPink.WithAlpha(0.10f + 0.12f * wind));
            bmHot = Rgba.White.WithAlpha(0.6f * wind);
            var chest = BmPilgrim(e, 0.06f + 0.08f * strain, 0.05f - 0.12f * strain, t);
            bmHot = default(Rgba);
            for (int s = -1; s <= 1; s += 2)  // both hands cupped round it, trembling as it swells
            {
                Vector3 fingers = V3(0.80f, 0.10f, 0.52f - 0.25f * wind), wrist = V3(c.x - 5.2f, R + 3.6f, c.z - 3.4f + 0.3f * strain * Mathf.Sin(t * 47f + s));
                Vector3 to = BmSleeve("sleeve", chest.At(V3(0f, s * 8.8f, 31.5f)), V3(wrist.x, wrist.y * s, wrist.z), V3(-0.5f, s * 0.8f, -0.8f), out _);
                var hand = BmBone.Along(V3(to.x, to.y * s, to.z), fingers, V3(c.x, 0f, c.z) - wrist - fingers * 3.4f);
                BmHang("hand", s > 0 ? hand : BmOther(hand), 0.5f);
            }
            BmHole(c, R, t, wind);
            return true;
        }

        /// The Lens: the glass held up before it by its bar, a glint sliding over it.
        bool BmLens(Enemy e, float t)
        {
            if (!BmInfall("Lens"))
                return false;
            MsWalk(e, out float swing, out float amt, out _);
            float sway = Mathf.Sin(t * 1.3f + e.Id);
            var chest = BmPilgrim(e, 0.03f, 0.02f, t);
            var glass = BmBone.Root.Turn(V3(0f, 0f, -11f), 0.025f * sway + 0.03f * swing * amt, 0f, 0.02f * swing * amt, V3(22f, 0f, 28f + 0.6f * Mathf.Abs(swing) * amt));
            for (int s = -1; s <= 1; s += 2)  // a fist on either end of the bar
            {
                Vector3 bar = glass.At(V3(-2.6f, s * 13f, -11f)), sh = chest.At(V3(0f, s * 9.2f, 31.5f)), bend = V3(-0.5f, s * 0.8f, -0.8f), reach = (bar - sh).normalized;
                Vector3 to = BmSleeve("sleeve", sh, bar - reach * 3.2f, bend, out Vector3 end);
                end = V3(end.x, end.y * -s, end.z);
                var hand = BmBone.Along(V3(to.x, to.y * -s, to.z), end, V3(0.5f, 0f, 1f));
                BmHang("hand", s < 0 ? hand : BmOther(hand), 0.5f);
            }
            BmHang("glass", glass);
            float a = 2.5f + 0.22f * Mathf.Sin(t * 1.1f + e.Id);
            Vector3 g = glass.At(V3(3.8f, 26.2f * 0.62f * Mathf.Cos(a), 23.2f * 0.62f * Mathf.Sin(a)));
            m3Bias = 6f;
            MsGlow(g.x, g.y, g.z, 1f, 1.7f, 1.7f, Rgba.White);
            m3Bias = 0f;
            return true;
        }

        /// The Graviton: squat under its reactor, a well wheeling over its open hand, raised as it winds up to throw it.
        bool BmGraviton(Enemy e, float t)
        {
            if (!BmInfall("Graviton"))
                return false;
            MsWalk(e, out float swing, out float amt, out V2 mv);
            float lift = e.Winding ? 0.5f + 0.5f * Mathf.Sin(t * 16f) : 0f, up = e.Winding ? 1f : 0f, b = Mathf.Abs(swing) * amt * 1.3f, breath = Mathf.Sin(t * 1.8f + e.Id);
            var hips = BmBone.Root.Turn(V3(0f, 0f, 16f), 0.02f, 0.08f * swing * amt, 0.04f * swing * amt, V3(0f, 0f, b));
            var chest = hips.Turn(V3(0f, 0f, 20f), 0.07f - 0.05f * up + 0.05f * mv.X * amt, 0.06f - 0.12f * swing * amt - 0.10f * lift, -0.04f * swing * amt, V3(0f, 0f, 0.3f * breath));
            for (int s = -1; s <= 1; s += 2)
            {
                float k = swing * s * 7f * amt, high = Mathf.Max(0f, Mathf.Cos(swing * 1.57f)) * (s * swing > 0f ? 3f : 0f) * amt;
                Vector3 foot = V3(mv.X * k, s * 8.4f + mv.Y * k, 4f + high);
                foot = BmLimb("thigh", "shin", 7.5f, 7.5f, hips.At(V3(0f, s * 5.8f, 14.8f)), foot, V3(1f, 0.25f * s, 0f), out _);
                BmHang("boot", BmAt(foot, 0.06f * high, 0.12f * s));
            }
            BmHang("hips", hips);
            BmHang("chest", chest);
            bmHot = Rgba.White.WithAlpha(0.5f * lift);
            BmHang("swirl", chest.Turn(Vector3.zero, 0f, 3.1416f, -t * (e.Winding ? 7f : 2.2f), V3(-14.6f, 0f, 28.6f)), 1f);
            bmHot = default(Rgba);

            Vector3 hand = V3(17f, 9f, 24f + b + lift * 10f), hole = hand + V3(2f, 0f, 11f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 sh = chest.At(V3(0.4f, s * 13.6f, 31f)), to = s > 0 ? hand - V3(1.6f, 0f, 0f) : V3(8f - 4f * swing * amt, -17.4f, 17f + b);
                to = BmLimb("upper", "fore", 10.5f, 10.5f, sh, to, V3(-0.5f, s * 0.8f, -0.5f), out Vector3 end);
                if (s > 0)
                    BmHang("palm", BmBone.Along(to, V3(1f, 0f, 0.12f), V3(0f, 0.12f, 1f)), 0.4f);
                else
                    BmHang("fist", BmBone.Along(to, end + V3(0.15f, 0f, -0.3f), V3(0f, -1f, 0.1f)), 0.4f);
                var pad = chest.Turn(Vector3.zero, 0f, 0f, 0f, V3(0f, s * 14.4f, 32.4f + 1.2f * Mathf.Clamp01((to.z - sh.z + 6f) / 16f)));
                BmHang("pad", s > 0 ? pad : pad.Mirror(), 0.8f);
            }
            BmHang("helm", chest.Turn(V3(1.6f, 0f, 38f), 0.02f * breath - 0.10f * lift, 0.06f * Mathf.Sin(t * 0.8f + e.Id)), 0.4f);
            MsGlow(hole.x, hole.y, hole.z, 12f, 12f, 12f, InfPink.WithAlpha(0.09f + 0.12f * lift));
            BmHole(hole, 5.6f, t, lift);
            return true;
        }

        /// The Graviton's well on the floor: a hole, chips of rock winding down into it.
        bool BmSmallWell(Enemy e, float t)
        {
            if (!BmInfall("SmallWell"))
                return false;
            Vector3 c = V3(0f, 0f, 20f);
            BmHole(c, 13f, t, 0f);
            for (int i = 0; i < 6; i++)
            {
                float f = MathX.Fmod(t * 0.42f + i * 0.381f, 1f), far = Mathf.Lerp(43f, 14f, f * f), a = i * 2.4f - t * 1.1f - 3.2f * f * f, big = Mathf.Min(1f, f * 6f) * (1.25f - 0.75f * f);
                BmHang("chip", BmAt(c + MsRound(a, far, 7f * (1f - f) * Mathf.Sin(i * 2.1f)), t * 3f + i, i, t * 2f), 0f, big);
            }
            return true;
        }

        /// Debris: one of three broken boulders, tumbling at you with the fire in it showing, two chips drifting along.
        bool BmDebris(Enemy e, float t)
        {
            if (!BmInfall("Debris"))
                return false;
            float rot = t * 2.4f + e.Id * 1.7f, z = 21f + Mathf.Sin(t * 3f + e.Id) * 1.5f;
            bmHot = Rgba.White.WithAlpha(0.16f + 0.16f * Mathf.Sin(t * 7f + e.Id));
            BmHang(e.Id % 3 == 0 ? "rock0" : e.Id % 3 == 1 ? "rock1" : "rock2", BmAt(V3(0f, 0f, z), rot, 0.3f), 0f, 1.18f);
            for (int k = 0; k < 2; k++)
                BmHang(k == 0 ? "chip0" : "chip1", BmAt(MsRound(-rot * 0.7f + k * 2.6f, 23f, z + (k == 0 ? 9f : -7f)), rot * 1.4f, k * 2f, rot * 0.9f));
            return true;
        }

        /// The Pulsar: its star winding round the way it faces, both hoops turning; lit, its field stands out round it and the lamps burn red.
        bool BmPulsar(Enemy e, float t)
        {
            if (!BmInfall("Pulsar"))
                return false;
            bool live = e.Phase == 1 || e.Phase == 2;
            float spin = t * (live ? 9f : 3f), pulse = live ? 0.5f + 0.5f * Mathf.Sin(t * 20f) : 0f, sway = live ? 0f : 1f, warn = e.Phase == 1 ? Mathf.Clamp01(e.SeenT / Game.PulsarWarn) : live ? 1f : 0f;
            Vector3 c = V3(0f, 0f, 24f + Mathf.Sin(t * 2f + e.Id) * 1.4f);
            BmBone on = BmAt(c, 0.10f * sway * Mathf.Sin(t * 1.1f + e.Id), 0.12f * sway * Mathf.Cos(t * 0.9f + e.Id));
            MsGlow(0f, 0f, c.z, 15f + 3f * pulse, 15f + 3f * pulse, 15f + 3f * pulse, InfCyan.WithAlpha(0.10f + 0.12f * pulse));
            bmHot = Rgba.White.WithAlpha(0.7f * pulse);
            BmHang("star", on.Turn(Vector3.zero, 0f, 0f, spin * 0.8f));
            BmHang("hoopa", on.Turn(Vector3.zero, 0f, 0f, spin));
            BmHang("hoopb", BmAt(c, 0f, (spin + 1.571f) * 0.6f));
            if (live)
                BmHang("field", on.Turn(Vector3.zero, 0f, 0f, -spin * 0.35f), 0f, Mathf.Lerp(0.55f, 1f, TEase(warn)) * (1f + 0.03f * pulse));
            bmHot = InfRed.Mix(Rgba.White, 0.3f * pulse).WithAlpha(live ? 1f : 0f);
            for (int s = -1; s <= 1; s += 2)
            {
                BmHang("pole", new BmBone { O = on.O, X = on.X * s, Y = on.Y * s, Z = on.Z }, 0.4f);
                Vector3 tip = on.At(V3(s * 21.5f, 0f, 0f));
                float g = live ? 5.4f + 1.6f * pulse : 3.8f;
                MsGlow(tip.x, tip.y, tip.z, g, g, g, (live ? InfRed : InfCyan).WithAlpha(0.28f));
            }
            return true;
        }

        /// The Orbiter: its eye on you, blinking, wide open and white as it winds up; three little worlds round it at the distance they hit.
        bool BmOrbiter(Enemy e, Rgba col, float t)
        {
            if (!BmInfall("Orbiter"))
                return false;
            float z = 23f + Mathf.Sin(t * 2.4f + e.Id) * 1.2f, R = Game.OrbiterOrbit / mU, nap = MathX.Fmod(t * 0.27f + e.Id * 0.37f, 1f);
            float blink = e.Winding ? 0f : Mathf.Clamp01(1f - Mathf.Abs(nap - 0.5f) * 34f), open = Mathf.Lerp(e.Winding ? 1.15f : 0.62f, -0.02f, blink);
            BmBone on = BmAt(V3(0f, 0f, z), -0.34f + 0.05f * Mathf.Sin(t * 1.7f + e.Id), 0f, 0.07f * Mathf.Sin(t * 1.3f + e.Id));
            BmHang("shell", on);
            BmBone eye = on.Turn(Vector3.zero, 0f, 0f, 0f, V3(8.4f, 0f, 0.8f));
            bmHot = Rgba.White.WithAlpha(e.Winding ? 0.45f + 0.35f * Mathf.Sin(t * 30f) : 0f);
            BmHang("eye", eye.Turn(Vector3.zero, 0.10f * Mathf.Sin(t * 1.9f + e.Id), 0.14f * Mathf.Sin(t * 0.8f + e.Id * 2f)), 1.5f, e.Winding ? 1.06f : 1f);
            bmHot = default(Rgba);
            for (int s = -1; s <= 1; s += 2)  // the lids: hinged at its middle, the lower the upper turned over
            {
                BmBone lid = s > 0 ? eye : new BmBone { O = eye.O, X = eye.X, Y = eye.Y, Z = -eye.Z };
                BmHang("lid", lid.Turn(Vector3.zero, -open * (s > 0 ? 1f : 0.8f)), 2.5f);
            }
            int gone = (e.Phase + 2) % 3;
            float regrow = Mathf.Clamp01(e.SeenT / 0.9f);
            for (int k = 0; k < 3; k++)
            {
                Vector3 at = MsRound(t * 3f + k * MathX.Tau / 3f + e.Id - e.Facing, R, z);
                float big = k == gone ? regrow : 1f;
                if (big < 0.1f)
                    continue;
                float g = 11.5f * big;
                MsGlow(at.x, at.y, at.z, g, g, g, col.WithAlpha(0.18f));
                BmHang("orb", BmAt(at, 0.45f, t * 4f + k * 2f, 0.35f), 0f, big);
            }
            if (e.Winding)  // the one it's about to sling
            {
                float fl = 0.6f + 0.4f * Mathf.Sin(t * 30f);
                MsGlow(R, 0f, z, 20f * fl, 20f * fl, 20f * fl, col.WithAlpha(0.3f));
                MsGlow(R, 0f, z, 9f, 9f, 9f, Rgba.White);
            }
            return true;
        }

        /// The Collapsar: hurt, its star shrinks and burns down to a cinder while the crust comes away from it.
        bool BmCollapsar(Enemy e, float t)
        {
            if (!BmInfall("Collapsar"))
                return false;
            float hp = e.MaxHp > 0f ? Mathf.Clamp01(e.Hp / e.MaxHp) : 1f, hurt = 1f - hp, R = 21f * (0.6f + 0.4f * hp), k0 = R / 21f, turn = -t * 0.5f, beat = Mathf.Sin(t * (2f + 6f * hurt));
            Vector3 c = V3(0f, 0f, 28f + Mathf.Sin(t * 1.6f + e.Id));
            float g = R * (1.12f + 0.03f * beat);
            MsGlow(0f, 0f, c.z, g, g, g, InfPink.WithAlpha(0.12f + 0.08f * hurt));
            BmBone star = BmAt(c, 0f, turn);
            bmTint = Rgba.White.Mix(new Rgba(0.16f, 0.06f, 0.13f), hurt * 0.95f);
            bmHot = InfPink.Mix(new Rgba(0.95f, 0.18f, 0.55f), hurt).WithAlpha(0.25f + 0.55f * hurt);
            BmHang("star", star, 0f, k0 * (1f + 0.015f * beat));
            bmTint = Rgba.White;
            for (int i = 0; i < 3; i++)  // loops of fire between the slabs, leaping and dying down
            {
                float up = 0.5f + 0.5f * Mathf.Sin(t * 1.3f + i * 2.1f), a = 1.15f + i * 2.4f, v = i == 1 ? 0.62f : i == 0 ? 0.12f : 0.34f, h = Mathf.Sqrt(1f - v * v);
                Vector3 d = star.Way(V3(Mathf.Cos(a) * h, Mathf.Sin(a) * h, v));
                BmHang("loop", BmBone.Along(c + d * (R * 0.78f), d, star.Way(V3(-Mathf.Sin(a), Mathf.Cos(a), 0.6f))), 0.5f, k0, 0.6f + 0.5f * up);
            }
            bmHot = Rgba.White.WithAlpha(0.35f * hurt);
            for (int k = 0; k < 10; k++)
            {
                float a = k * 2.4f, v = -0.75f + 1.5f * (k + 0.5f) / 10f, h = Mathf.Sqrt(1f - v * v), far = R * (0.87f + 0.20f * hurt + 0.012f * Mathf.Sin(t * 2.2f + k * 1.9f));
                Vector3 d = star.Way(V3(Mathf.Cos(a) * h, Mathf.Sin(a) * h, v));
                BmBone slab = BmBone.Along(c + d * far, d, star.Way(V3(-Mathf.Sin(a), Mathf.Cos(a), 0.5f)));
                BmHang(k % 3 == 0 ? "crust0" : k % 3 == 1 ? "crust1" : "crust2", slab.Turn(Vector3.zero, 0.4f * hurt * Mathf.Sin(k * 2.7f + t * 0.8f), 0.4f * hurt * Mathf.Cos(k * 1.9f + t * 0.7f), k * 1.3f), 0.5f, k0 * (0.95f + 0.06f * (k % 2)));
            }
            bmHot = InfPink.WithAlpha(0.5f * hurt);
            for (int k = 0; k < 2; k++)
            {
                float a = -t * 1.5f + k * 2f;
                Vector3 x = V3(Mathf.Cos(a), Mathf.Sin(a), k == 0 ? 0.3f : -0.3f), y = V3(-Mathf.Sin(a), Mathf.Cos(a), 0f);
                BmHang("arc", BmBone.Along(c, x, Vector3.Cross(x, y)), 0f, k0);
            }
            return true;
        }

        /// The White Dwarf: a diamond turning in its ring; before its pulse it swells and its points grow, white-hot.
        bool BmWhiteDwarf(Enemy e, float t)
        {
            if (!BmInfall("WhiteDwarf"))
                return false;
            float flash = e.Phase == 1 ? Mathf.Clamp01(e.SeenT / Game.WhiteFlash) : 0f, R = 14f * (0.85f + 0.3f * flash), k = R / 13f, white = mWhite;
            Vector3 c = V3(0f, 0f, 25f + Mathf.Sin(t * 3f + e.Id) * 1.4f);
            for (int i = 0; i < 2; i++)
            {
                float g = R * (1.2f + 0.35f * i) * (1f + 0.5f * flash);
                MsGlow(0f, 0f, c.z, g, g, g, InfCyan.Mix(Rgba.White, 0.6f).WithAlpha(0.09f + 0.13f * flash));
            }
            mWhite = Mathf.Max(white, 0.85f * flash);
            BmBone on = BmAt(c, 0.22f * Mathf.Sin(t * 1.4f + e.Id), 0f, 0.22f * Mathf.Cos(t * 1.4f + e.Id)).Turn(Vector3.zero, 0f, t * 2.6f);
            BmHang("star", on, 0f, k);
            float reach = (R + 12f + 10f * flash) / (26f * k);
            for (int i = 0; i < 4; i++)
                BmHang("ray", on.Turn(Vector3.zero, 0f, i * 1.571f), 0f, k, reach);
            BmHang("ray", BmBone.Along(c, on.Z, on.X), 0f, k, reach);
            BmHang("ray", BmBone.Along(c, -on.Z, on.X), 0f, k, Mathf.Min(reach, (c.z - 1f) / (26f * k)));
            BmHang("ring", BmBone.Along(c, V3(-0.43f, 0f, 0.9f), V3(0f, 1f, 0f)).Turn(Vector3.zero, 0f, 0f, -t * 1.7f), 0f, k * (1f + 0.25f * flash));
            mWhite = white;
            return true;
        }

        /// An Implosion: what was the Collapsar's crust dragged in after it, down into a hole that shrinks to nothing.
        bool BmImplosion(Enemy e, float t)
        {
            if (!BmInfall("Collapsar", 1))
                return false;
            float k = Mathf.Clamp01(e.SeenT / Game.ImplosionTime), u = MsUnits / e.Radius, R = Mathf.Lerp(12f, 3f, k) * u;
            Vector3 c = V3(0f, 0f, 20f);
            MsGlow(0f, 0f, 20f, 12f * u, 12f * u, 12f * u, Rgba.White.WithAlpha(0.10f + 0.25f * k));
            bmHot = Rgba.White.WithAlpha(0.3f + 0.6f * k);
            for (int i = 0; i < 10; i++)
            {
                float a = i * 2.4f - 5f * k * k, v = -0.35f + 0.9f * (i + 0.5f) / 10f, h = Mathf.Sqrt(1f - v * v), far = Mathf.Lerp(24f * u, R * 0.8f, Mathf.Clamp01(k * (1.15f + 0.05f * (i % 4)))), big = 0.5f * u * (1f - 0.75f * k);
                Vector3 d = V3(Mathf.Cos(a) * h, Mathf.Sin(a) * h, v);
                BmHang(i % 3 == 0 ? "crust0" : i % 3 == 1 ? "crust1" : "crust2", BmBone.Along(c + d * far, d, Vector3.forward).Turn(Vector3.zero, 3f * k + i, 4f * k * (i % 2 == 0 ? 1f : -1f), i), 0f, big);
            }
            for (int i = 0; i < 3; i++)
            {
                float ring = MathX.Fmod(t * 2.2f + i / 3f, 1f), a = i * 2.1f - 6f * ring;
                Vector3 x = V3(Mathf.Cos(a), Mathf.Sin(a), 0.25f * (i - 1)), y = V3(-Mathf.Sin(a), Mathf.Cos(a), 0f);
                BmHang("arc", BmBone.Along(c, x, Vector3.Cross(x, y)), 0f, (R + 30f * (1f - ring)) / 29f);
            }
            BmHole(c, R, t * 1.6f, k, 0);
            return true;
        }
    }
}
