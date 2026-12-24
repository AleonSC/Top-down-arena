using UnityEngine;

namespace Arena
{
    /// The Eclipse's faction, the Penumbral Court, made in Blender (Docs/BlenderModels.md; Tools/Blender/penumbral.py, drawn by BlenderModel.cs)
    /// in the 3D view, in place of the figures built in code (SculptedPenumbral.cs), with the same sizes, reach and tells: a Moonward's moon
    /// goes round where it hits, a Gnomon's lantern swells as it's about to flash, a Nova reddens down to its blast. F1, World: Blender
    /// Penumbral Court switches between the two.
    public partial class ArenaApp
    {
        static bool penumbralBlenderRead, penumbralBlender;

        internal static bool PenumbralBlender
        {
            get
            {
                if (!penumbralBlenderRead)
                {
                    penumbralBlenderRead = true;
                    penumbralBlender = PlayerPrefs.GetInt("penumbral_blender", 1) != 0;
                }
                return penumbralBlender;
            }
            set
            {
                penumbralBlenderRead = true;
                penumbralBlender = value;
                PlayerPrefs.SetInt("penumbral_blender", value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        /// The model to pose next; false: none, or switched off (the figure built in code then).
        bool BmPenumbral(string name)
        {
            bmM = PenumbralBlender ? BmModel.Get(name) : null;
            if (bmM == null)
                return false;
            bmLv = Mathf.Min(2, BossLevel >= 0 ? BossLevel : BmLevel);
            bmTint = Rgba.White; bmHot = default(Rgba); bmRoot = BmBone.Root;
            return true;
        }

        /// What is seen along x at `c`, turned by `a` round the way it looks, tipped back by `back`.
        static BmBone BmWheel(Vector3 c, float a, float back = 0f)
        {
            BmBone on = BmAt(c, -back);
            return new BmBone { O = c, X = on.X, Y = on.Way(V3(0f, Mathf.Cos(a), Mathf.Sin(a))), Z = on.Way(V3(0f, -Mathf.Sin(a), Mathf.Cos(a))) };
        }

        /// An arm on side `s` in its sleeve, its fist shut at `at` round a rod standing up along `rod`.
        void BmHold(BmBone chest, int s, Vector3 at, Vector3 rod, float bias = 0.5f)
        {
            Vector3 sh = chest.At(V3(0f, s * 9f, 31.5f)), to = BmSleeve("sleeve", sh, at - (at - sh).normalized * 3.2f, V3(-0.5f, s * 0.8f, -0.8f), out Vector3 end);
            // the hand as modelled is the other side's: its rod runs to +y as it stands, its back is up
            Vector3 way = V3(end.x, end.y * -s, end.z), up = V3(rod.x, rod.y * -s, rod.z), back = Vector3.Cross(way, up);
            var hand = BmBone.Along(V3(to.x, to.y * -s, to.z), way, back);
            BmHang("hand", s < 0 ? hand : BmOther(hand), bias);
        }

        /// An arm on side `s`, its hand open at `at`, the fingers along `way`, the palm to `palm` (both for the +y side).
        void BmOffer(BmBone chest, int s, Vector3 at, Vector3 way, Vector3 palm, string hand = "hand", float bias = 0.5f)
        {
            Vector3 wrist = V3(at.x, at.y * s, at.z) - V3(way.x, way.y * s, way.z).normalized * 3.4f, to = BmSleeve("sleeve", chest.At(V3(0f, s * 8.8f, 31.5f)), wrist, V3(-0.5f, s * 0.8f, -0.8f), out _);
            var b = BmBone.Along(V3(to.x, to.y * s, to.z), way, palm);
            BmHang(hand, s > 0 ? b : BmOther(b), bias);
        }

        /// The Ember: a small face in a flame that streams behind it as it runs at you, shedding sparks.
        bool BmEmber(Enemy e, float t)
        {
            if (!BmPenumbral("Ember"))
                return false;
            MsWalk(e, out _, out float amt, out V2 mv);
            float w = t * 5f + e.Id, sway = Mathf.Sin(t * 2.6f + e.Id * 1.7f);
            Vector3 at = V3(0f, 1.2f * sway * amt, 24f + 1.6f * Mathf.Sin(w)), back = V3(-0.5f - mv.X * amt, -mv.Y * amt + 0.25f * sway, 0f), pull = back * (3f + 7f * amt);
            var body = BmBone.Root.Turn(Vector3.zero, 0.12f * amt + 0.05f * Mathf.Sin(w * 0.7f), 0.10f * sway, 0.06f * sway, at);
            float beat = 1f + 0.03f * Mathf.Sin(t * 11f + e.Id);
            BmCloth("halo", body, Vector3.zero, pull * 1.2f, 2f, t * 1.7f + e.Id, beat, 0f, 0f, -6f);
            BmHang("core", body);
            BmCloth("flame", body, Vector3.zero, pull * 0.8f, 1.3f, t * 2.3f + e.Id, 1f, 0f);
            BmCloth("heart", body, Vector3.zero, pull, 1.6f, t * 2.3f + e.Id + 0.6f, 1f, 0f, 0f, 0.6f);
            BmHang("mask", body, 1.2f);
            Vector3 lag = back.normalized;
            for (int k = 0; k < 3; k++)  // the sparks it sheds
            {
                float u = MathX.Fmod(t * 0.9f + k / 3f + e.Id * 0.17f, 1f), side = Mathf.Sin(k * 2.7f + e.Id + t * 3f) * 5f;
                BmHang("ember", BmBone.Along(at + lag * (12f + 15f * u) + V3(-lag.y, lag.x, 0f) * side + V3(0f, 0f, -2f + 20f * u), V3(1f, 0f, 0f), V3(lag.x * 0.8f, lag.y * 0.8f, 1f)), -1f, 1.1f * Mathf.Sin(MathX.Pi * Mathf.Min(1f, 0.25f + 0.75f * u)));
            }
            return true;
        }

        /// The Nova: its spikes wheeling round its scowl; lit, it swells, reddens and shakes, its mouth opening.
        bool BmNova(Enemy e, float t)
        {
            if (!BmPenumbral("Nova"))
                return false;
            bool lit = e.Phase == 1;
            float hot = lit ? Mathf.Clamp01(e.SeenT / Game.NovaFuse) : 0f, shake = lit ? Mathf.Sin(t * 30f) * hot : 0f, R = 14.5f * (1f + 0.5f * hot) + 1.6f * shake, k = R / 14.5f;
            Vector3 c = V3(0f, 0.5f * hot * Mathf.Sin(t * 47f), 25f + Mathf.Sin(t * 3f + e.Id) * 1.4f + 5f * hot);
            Rgba ray = PenOrange.Mix(PenRed, hot);
            MsGlow(c.x, c.y, c.z, R * 1.5f, R * 1.5f, R * 1.5f, ray.WithAlpha(0.14f + 0.14f * hot));
            var on = BmAt(c, 0.06f * Mathf.Sin(t * 2.1f + e.Id) - 0.10f * hot, 0.10f * Mathf.Sin(t * 1.4f + e.Id) * (1f - hot), 0.10f * Mathf.Sin(t * 1.7f + e.Id));
            bmTint = Rgba.White.Mix(new Rgba(1f, 0.36f, 0.42f), lit ? 0.2f + 0.8f * hot : 0f);
            float spin = t * (lit ? 5f : 2f), far = 8f + 5f * hot;
            for (int i = 0; i < 8; i++)  // round its face, leaning back from it by turns
            {
                float a = spin + i * 0.785f, v = i % 2 == 0 ? 0.10f : -0.38f, h = Mathf.Sqrt(1f - v * v);
                Vector3 d = on.Way(V3(v, Mathf.Cos(a) * h, Mathf.Sin(a) * h));
                BmHang("spike", BmBone.Along(c + d * R, d, on.X), 0f, k, far / (8f * k));
            }
            for (int i = 0; i < 5; i++)  // four behind those, and one at its back
            {
                float a = spin + i * 1.571f, h = i < 4 ? 0.694f : 0f;
                Vector3 d = on.Way(V3(i < 4 ? -0.72f : -1f, Mathf.Cos(a) * h, Mathf.Sin(a) * h));
                BmHang("spike", BmBone.Along(c + d * R, d, on.Y), 0f, k, far / (8f * k));
            }
            BmHang("star", on, 0f, k);
            BmHang("eyes", on, 1f, k);
            var mouth = on.Turn(Vector3.zero, 0f, 0f, 0f, V3(0f, 0f, -6f * k));
            mouth.Z = mouth.Z * (0.55f + 0.95f * hot + 0.10f * shake);
            BmHang("mouth", mouth, 1f, k);
            return true;
        }

        /// The Corona Priest: a small sun cupped before it; calling, its arms go up and out, a sun in each hand, and the halo behind its head blazes, its rays
        /// drawn out.
        bool BmCoronaPriest(Enemy e, float t)
        {
            if (!BmPenumbral("CoronaPriest"))
                return false;
            CultEaseFor(e, t, 11f);
            float wind = e.Winding ? 0.5f + 0.5f * Mathf.Sin(t * 16f) : 0f, k = CultEase(0, V3(e.Winding ? 1f : 0f, 0f, 0f)).x, spin = t * 0.8f + e.Id, white = mWhite;
            var chest = BmPilgrim(e, 0.04f - 0.10f * k, 0.03f - 0.14f * k, t);
            Vector3 c = chest.At(V3(-7.5f, 0f, 44.5f));
            var crown = BmWheel(c, spin, 0.10f + 0.06f * k);
            if (wind > 0f)
            {
                m3Bias = -10f;  // (behind its head)
                MsGlow(c.x, c.y, c.z, 14f + 6f * wind, 14f + 6f * wind, 14f + 6f * wind, PenSun.WithAlpha(0.2f * wind));
                m3Bias = 0f;
            }
            mWhite = Mathf.Max(white, 0.45f * wind);
            bmHot = Rgba.White.WithAlpha(0.8f * wind);
            BmHang("crown", crown, -0.4f);
            for (int i = 0; i < 12; i++)
            {
                float a = i * MathX.Tau / 12f, long_ = i % 2 == 0 ? 6f : 10f;
                Vector3 d = crown.Way(V3(0f, Mathf.Cos(a), Mathf.Sin(a)));
                BmHang(i % 2 == 0 ? "wave" : "blade", BmBone.Along(c + d * 13f, d, crown.X), -0.4f, 1f, (long_ + 9f * wind) / long_);
            }
            mWhite = white; bmHot = default(Rgba);
            float b = chest.At(V3(0f, 0f, 24f)).z - 24f, r = 2.4f + 2.4f * wind;
            Vector3 at = Vector3.Lerp(V3(14f, 4.6f, 24.5f + b), V3(12f, 16f, 38f + b), k), way = Vector3.Lerp(V3(0.75f, -0.55f, 0.25f), V3(0.55f, 0.60f, 0.45f), k), palm = Vector3.Lerp(V3(-0.15f, -0.35f, 1f), V3(-0.35f, -0.10f, 1f), k);
            for (int s = -1; s <= 1; s += 2)
            {
                BmOffer(chest, s, at, way, palm);
                if (s < 0 && k < 0.05f)
                    continue;  // (one sun in both hands)
                Vector3 o = V3(at.x + 2f * (1f - k), s * at.y * k, at.z + 3.6f + k);
                MsGlow(o.x, o.y, o.z, r * 2f, r * 2f, r * 2f, PenSun.WithAlpha(0.18f + 0.14f * wind));
                BmHang("orb", BmAt(o, 0.35f, s * (t * 1.6f + e.Id)), 0.6f, r / 2.4f);
            }
            return true;
        }

        /// The Heliograph: the mirror held out in both fists; it whitens as it aims, and burns.
        bool BmHeliograph(Enemy e, float t)
        {
            if (!BmPenumbral("Heliograph"))
                return false;
            MsWalk(e, out float swing, out float amt, out _);
            float heat = e.Phase == 1 ? Mathf.Clamp01(e.SeenT / Game.HelioWarn) : e.Phase == 2 ? 1f : 0f, burn = e.Phase == 2 ? 0.5f + 0.5f * Mathf.Sin(t * 40f) : 0f, sway = Mathf.Sin(t * 1.3f + e.Id) * (1f - heat);
            var chest = BmPilgrim(e, 0.02f - 0.07f * burn, 0.03f, t);
            Vector3 c = V3(25f - 0.8f * burn, 0f, 27f + Mathf.Abs(swing) * amt);
            var glass = BmAt(c, 0.03f * sway + 0.03f * swing * amt, 0.03f * sway, 0.05f * sway);
            for (int s = -1; s <= 1; s += 2)
                BmHold(chest, s, glass.At(V3(-5f, s * 11.4f, -5f)), V3(0f, 0f, 1f));
            BmHang("mirror", glass);
            bmHot = Rgba.White.WithAlpha(heat);
            BmHang("glass", glass, 1.4f);
            bmHot = default(Rgba);
            if (heat > 0f)
            {
                m3Bias = 4f;
                MsGlow(c.x + 4f, 0f, c.z, 6f + 8f * heat, 14f + 6f * heat, 14f + 6f * heat, PenSun.WithAlpha(0.15f + 0.3f * heat));
                m3Bias = 0f;
            }
            else  // a glint sliding over it
            {
                float a = 2.4f + 0.5f * Mathf.Sin(t * 1.1f + e.Id);
                Vector3 g = glass.At(V3(2.9f, 8.2f * Mathf.Cos(a), 8.2f * Mathf.Sin(a)));
                m3Bias = 6f;
                MsGlow(g.x, g.y, g.z, 0.9f, 1.5f, 1.5f, Rgba.White);
                m3Bias = 0f;
            }
            return true;
        }

        /// The Moonward: turned to the nearest player, its moon going round it where it hits.
        bool BmMoonward(Enemy e, float t)
        {
            if (!BmPenumbral("Moonward"))
                return false;
            V2 keepDir = mDir, keepSide = mSide, f = FacingNearest(e.Disp);
            mDir = f; mSide = f.Orthogonal();
            MsWalk(e, out float swing, out float amt, out V2 mv);
            float b = Mathf.Abs(swing) * amt * 1.2f, breath = Mathf.Sin(t * 1.8f + e.Id);
            var hips = BmBone.Root.Turn(V3(0f, 0f, 17f), 0.02f + 0.05f * mv.X * amt, 0.08f * swing * amt, 0.04f * swing * amt, V3(0f, 0f, b));
            var chest = hips.Turn(V3(0f, 0f, 21f), 0.03f + 0.04f * mv.X * amt, -0.16f * swing * amt, -0.05f * swing * amt, V3(0f, 0f, 0.25f * breath));
            Vector3 trail = V3(-mv.X, -mv.Y, 0f) * (6f * amt) + V3(0f, 1.6f * swing * amt, 0f);
            BmCloth("cape", chest, V3(0f, 0f, 34f), trail + V3(-0.5f, 0f, 0f), 0.5f + 0.8f * amt, t + e.Id, 1f, 0.8f, 0f, -0.6f);
            for (int s = -1; s <= 1; s += 2)
            {
                float k = swing * s * 7.5f * amt, high = Mathf.Max(0f, Mathf.Cos(swing * 1.57f)) * (s * swing > 0f ? 3f : 0f) * amt;
                Vector3 foot = V3(mv.X * k, s * 7f + mv.Y * k, 4f + high);
                foot = BmLimb("thigh", "shin", 7.6f, 7.6f, hips.At(V3(0f, s * 4.9f, 17.4f)), foot, V3(1f, 0.22f * s, 0f), out _);
                BmHang("boot", BmAt(foot, 0.06f * high, 0.16f * s));
            }
            BmHang("hips", hips);
            BmCloth("skirt", hips, V3(0f, 0f, 19f), trail * 0.6f, 0.3f + 0.5f * amt, t + e.Id, 1f, 0.7f, 0f, 0.4f);
            BmHang("chest", chest);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 sh = chest.At(V3(0.2f, s * 12.6f, 31.4f)), to = hips.At(V3(8.6f - 3.5f * swing * s * amt, s * 15f, 20.5f + 0.3f * breath));
                to = BmLimb("upper", "fore", 8.8f, 8.4f, sh, to, V3(-0.6f, s * 0.9f, -0.35f), out Vector3 end);
                var fist = BmBone.Along(V3(to.x, to.y * -s, to.z), V3(end.x + 0.1f, end.y * -s, end.z + 0.1f), V3(0f, -1f, 0.35f));
                BmHang("fist", s < 0 ? fist : BmOther(fist), 0.4f);
                var pad = chest.Turn(Vector3.zero, 0f, 0f, 0f, V3(0f, s * 13.6f, 33.2f));
                BmHang("pad", s > 0 ? pad : pad.Mirror(), 0.8f);
            }
            BmHang("helm", chest.Turn(V3(0.4f, 0f, 38f), 0.02f * breath, 0.06f * Mathf.Sin(t * 0.8f + e.Id)), 0.6f);
            mDir = keepDir; mSide = keepSide;

            float R = Game.MoonwardMoonR / mU;
            Vector3 at = V3(Game.MoonwardOrbit / mU, 0f, 24f);
            MsGlow(at.x, at.y, at.z, R * 1.5f, R * 1.5f, R * 1.5f, PenMoon.WithAlpha(0.13f));
            BmHang("moon", BmAt(at, 0.3f, t * 0.7f + e.Id), 0f, R / 10f);
            return true;
        }

        /// The Gnomon: walking on its stone paws, its hand going round; planted, its sun swells in the cage and light runs in its cracks.
        bool BmGnomon(Enemy e, float t)
        {
            if (!BmPenumbral("Gnomon"))
                return false;
            bool planted = e.Phase == 1 || e.Phase == 2;
            float swell = e.Phase == 1 ? Mathf.Clamp01(e.SeenT / Game.GnomonSwell) : e.Phase == 2 ? 1f - Mathf.Clamp01(e.SeenT / Game.GnomonRecover) : 0f, shake = e.Phase == 1 ? 0.012f * swell * Mathf.Sin(t * 41f) : 0f;
            MsWalk(e, out float swing, out float amt, out V2 mv);
            float b = Mathf.Abs(swing) * amt * 1.4f + (planted ? -2f : 0f);
            for (int s = -1; s <= 1; s += 2)
            {
                float k = swing * s * 6f * amt, high = Mathf.Max(0f, Mathf.Cos(swing * 1.57f)) * (s * swing > 0f ? 2.6f : 0f) * amt;
                BmHang("foot", BmAt(V3(3f + mv.X * k, s * 12f + mv.Y * k, 5f + high), 0.05f * high, 0.10f * s), -0.4f);
            }
            var slab = BmBone.Root.Turn(Vector3.zero, -0.08f + 0.03f * mv.X * amt, 0.03f * swing * amt, 0.05f * swing * amt + shake, V3(4f, 0f, 27f + b));
            bmHot = Rgba.White.WithAlpha(0.65f * swell);
            BmHang("slab", slab);
            var pin = slab.Turn(Vector3.zero, 0f, 0f, 0f, V3(7.4f, 0f, 0.8f));
            float a = -t * 0.4f + e.Id;
            BmHang("hand", new BmBone { O = pin.O, X = pin.X, Y = pin.Way(V3(0f, Mathf.Cos(a), Mathf.Sin(a))), Z = pin.Way(V3(0f, -Mathf.Sin(a), Mathf.Cos(a))) }, 2.4f);
            float R = 7f + 4.4f * swell, k0 = R / 7f;
            Vector3 lamp = slab.At(V3(-25.6f, 0f, 23.4f)) + V3(0f, 0f, 0.6f * (R - 7f));
            MsGlow(lamp.x, lamp.y, lamp.z, R * (1.7f + swell), R * (1.7f + swell), R * (1.7f + swell), PenSun.WithAlpha(0.14f + 0.22f * swell));
            bmHot = Rgba.White.WithAlpha(swell);
            BmHang("sun", BmAt(lamp, 0f, t * 0.9f + e.Id), 0f, k0 * (1f + 0.02f * Mathf.Sin(t * 5f + e.Id)));
            bmHot = default(Rgba);
            BmHang("lamp", slab.Turn(Vector3.zero, 0.08f, 0f, 0f, lamp - slab.O), 1f, k0);
            return true;
        }

        /// The Dusk Lobber: its ball of night over its palm, lifted overhead and thrown; a new one gathers once that has landed.
        bool BmDuskLobber(Enemy e, float t)
        {
            if (!BmPenumbral("DuskLobber"))
                return false;
            float back = 0f, grown = 1f, thrown = 0f;
            bool hold = true;
            if (GasLobOf(e, out float age, out float throwAt, out float flight))
            {
                float gone = (age - throwAt) / Mathf.Max(0.01f, flight);
                back = age < throwAt ? Mathf.Clamp01(age / Mathf.Max(0.01f, throwAt)) : 0f;
                hold = age < throwAt || gone > 0.55f;
                grown = age < throwAt ? 1f : Mathf.Clamp01((gone - 0.55f) / 0.25f);
                thrown = age < throwAt ? 0f : Mathf.Clamp01(1f - (gone - 0.35f) / 0.2f);
            }
            else if (e.Winding)
                back = 0.6f;
            CultEaseFor(e, t, 16f);
            Vector3 k = CultEase(0, V3(TEase(back), thrown, 0f));
            var chest = BmPilgrim(e, 0.04f - 0.12f * k.x + 0.14f * k.y, 0.03f - 0.14f * k.x + 0.05f * k.y, t);
            float b = chest.At(V3(0f, 0f, 24f)).z - 24f;
            Vector3 hand = Vector3.Lerp(Vector3.Lerp(V3(15f, 11f, 26f + b), V3(-2f, 14f, 45f + b), k.x), V3(21f, 6f, 26f + b), k.y);
            Vector3 way = Vector3.Lerp(Vector3.Lerp(V3(0.9f, -0.15f, 0.12f), V3(-0.7f, 0.25f, 0.2f), k.x), V3(1f, -0.1f, -0.25f), k.y), palm = Vector3.Lerp(Vector3.Lerp(V3(-0.1f, 0f, 1f), V3(0.15f, 0.1f, 1f), k.x), V3(0.35f, -0.35f, -1f), k.y);
            BmOffer(chest, 1, hand, way, palm);
            BmOffer(chest, -1, V3(13f, 9f, 23f + b + 0.6f * Mathf.Sin(t * 1.9f + e.Id)), V3(0.85f, -0.35f, 0.25f), V3(-0.3f, -0.45f, 1f));
            if (hold && grown > 0.05f)
            {
                Vector3 o = hand + V3(0f, 0f, 10f + 0.5f * Mathf.Sin(t * 2.7f + e.Id));
                MsGlow(o.x, o.y, o.z, 11f * grown, 11f * grown, 11f * grown, PenDusk.WithAlpha(0.20f));
                BmHang("night", BmAt(o, 0.35f, t * 0.8f), 0f, grown);
                BmHang("ring", BmAt(o, 0.32f, 0f, 0.22f * Mathf.Sin(t * 0.9f)).Turn(Vector3.zero, 0f, t * 3f), 0.4f, grown);
            }
            return true;
        }

        /// The Sickle: its crescent held upright beside it, drawn up and shining as it winds up.
        bool BmSickle(Enemy e, float t)
        {
            if (!BmPenumbral("Sickle"))
                return false;
            CultEaseFor(e, t, 14f);
            float wind = e.Winding ? 0.5f + 0.5f * Mathf.Sin(t * 18f) : 0f, k = CultEase(0, V3(e.Winding ? 1f : 0f, 0f, 0f)).x;
            var chest = BmPilgrim(e, 0.05f - 0.06f * k, 0.04f - 0.04f * k, t);
            float b = chest.At(V3(0f, 0f, 24f)).z - 24f;
            Vector3 hand = V3(14f + 4f * wind, 14f, 26f + b + 9f * k), rod = V3(-0.12f * k, 0.10f * k, 1f).normalized;
            BmHold(chest, 1, hand, rod);
            BmOffer(chest, -1, V3(13f - 1.5f * k, 9f + 3f * k, 22.5f + b), V3(0.85f, -0.30f + 0.4f * k, 0.15f), V3(-0.25f, -0.5f, 1f), "palm");
            var blade = BmBone.Along(hand, V3(0.82f, 0.57f, 0f), rod);
            float white = mWhite;
            mWhite = Mathf.Max(white, 0.55f * wind);
            BmHang("crescent", blade, 0.6f);
            mWhite = white;
            if (wind > 0f)
            {
                Vector3 g = blade.At(V3(6f, 0f, 0f));
                MsGlow(g.x, g.y, g.z, 8f, 4f, 15f, PenMoon.WithAlpha(0.2f * wind));
            }
            return true;
        }
    }
}
