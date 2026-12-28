using UnityEngine;

namespace Arena
{
    /// The familiars that come from weapons, passives and cards, made in Blender (AbilityBlender.cs, whose switch they share; Tools/Blender/familiars.py): the
    /// Arcanist's shards, blades, glyphs and book, the storm cloud, the storm, light and bile balls, the sprites and the lantern's wisps, the Echo's little
    /// eclipse and the wailing spirits. Each on the clock and at the size and height of the figure it stands in for (SculptedFamiliars.cs, SculptedSummons.cs).
    public partial class ArenaApp
    {
        /// A frame at `c` facing the camera: z toward you, y up the screen, x across it (MsScreen).
        BmBone AbFacing(Vector3 c)
        {
            MsScreen(c, out Vector3 right, out Vector3 up, out Vector3 to);
            return new BmBone { O = c, X = right, Y = up, Z = to };
        }

        // --- The Arcanist's -----------------------------------------------------------------------------------------------

        /// An Orbit Shard, rolling slowly as it hangs there and fast as it flies, its splinters circling it; as a lance they stream behind it.
        bool BmShard(Minion m, float t)
        {
            if (!BmAb("OrbitShard"))
                return false;
            bool fly = m.Wind > 0f, lance = m.Wind > 0.7f && m.Wind < 0.9f;
            var b = BmBone.Root.Turn(Vector3.zero, fly ? 0f : 0.12f * Mathf.Sin(t * 2.1f + m.Id), 0f, t * (fly ? 11f : 0.9f) + m.Id * 1.3f, V3(1.5f, 0f, 18f + (fly ? 0f : Mathf.Sin(t * 3f + m.Id) * 1.4f)));
            BmHang("body", b);
            bmHot = lance ? ArcGold : ArcViolet.WithAlpha(fly ? 0f : 0.5f + 0.5f * Mathf.Sin(t * 2.6f + m.Id));
            BmHang("vein", b, 0.3f);
            bmHot = default(Rgba);
            for (int i = 0; i < 3; i++)
            {
                float a = t * (fly ? 9f : 2.1f) + i * 2.094f + m.Id, r = lance ? 2.6f + i : 7.4f, x = lance ? -14f - 5f * i : -3.5f + 1.6f * Mathf.Sin(t * 2.7f + i * 2f);
                BmHang("chip", BmBone.Root.Turn(Vector3.zero, a * 0.7f, 0f, a * 1.3f, V3(1.5f + x, Mathf.Cos(a) * r, 18f + Mathf.Sin(a) * r)), 0f, 1f - 0.12f * i);
            }
            if (lance)
                MsRays(V3(15.5f, 0f, 18f), 1f, 6f, t * 4f, ArcGold, 0.9f);
            return true;
        }

        /// A Dancing Blade hanging in the air, its runes breathing and its ribbon stirring; on its way out or home it lies flat and the ribbon streams.
        bool BmDancer(Minion m, float t)
        {
            if (!BmAb("DancingBlade"))
                return false;
            AbDancer(m.Id, m.Wind > 0f ? 1f : 0f, t);
            return true;
        }

        /// The blade as it stands, 19 off the floor: `fly` 0 idle to 1 in the air.
        void AbDancer(int id, float fly, float t)
        {
            float still = 1f - fly, s = t * 1.7f + id * 1.7f;
            var b = BmBone.Root.Turn(V3(-6f, 0f, 0f), still * (0.05f + 0.07f * Mathf.Sin(s)), still * 0.05f * Mathf.Sin(s * 0.7f), still * 0.32f * Mathf.Sin(s * 0.8f + 1f), V3(0f, 0f, 19f + still * 1.6f * Mathf.Sin(t * 3f + id * 1.7f)));
            BmHang("body", b);
            bmHot = Rgba.White.WithAlpha(fly > 0f ? 0.8f : 0.35f + 0.35f * Mathf.Sin(t * 3.4f + id));
            BmHang("runes", b);
            bmHot = default(Rgba);
            abC[0] = b.At(V3(-15.4f, 0f, 0f));
            float w = Mathf.Lerp(5f, 14f, fly);
            for (int i = 1; i < 4; i++)
            {
                float u = i / 3f, wave = Mathf.Sin(t * w - u * 3.2f + id);
                abC[i] = abC[0] + V3(-14f * u * Mathf.Lerp(0.62f, 1f, fly), wave * Mathf.Lerp(3.2f, 2.2f, fly) * u, -9f * u * u * still + 1.2f * u * Mathf.Cos(t * w - u * 3f));
            }
            AbAlong("ribbon", 4, 15f, Vector3.forward);
        }

        /// A blade cutting through an enemy (DrawBladeDance), over it, as high as the trail it leaves; `t`: how long it has danced.
        void AbDanceBlade(Minion m, V2 at, float ang, float t)
        {
            int mode = FormFloor();
            if (MsThingBegin(FormCopy(), at, ang, 1f, ArcGold, 18f, FormPose(t), 1f, 0f, EfHand - 19f))
            {
                if (BmAb("DancingBlade"))
                    AbDancer(m.Id, 1f, t);
                MsThingEnd();
            }
            FormDone(at, mode);
        }

        /// A glyph stuck to a target (DrawGlyphsOver), over it; `alpha`: it blinks as its time runs out.
        void AbStuckGlyph(Minion m, float alpha, float t)
        {
            int mode = FormFloor();
            if (MsThingBegin(FormCopy(), m.Disp, m.Aim, 0.95f, GlyphCol(Game.GlyphIsMend(m)), 18f, FormPose(t), alpha, 0f, EfHand - 21f))
            {
                if (BmAb("Glyph"))
                    AbGlyph(m, V3(0f, 0f, 21f), false, 1f, t);
                MsThingEnd();
            }
            FormDone(m.Disp, mode);
        }

        /// A glyph: its tablet and rune facing you, tipping a little, in Harm's ring of blades or Mend's wreath, which rolls round it the other way; sent off, all of it whirls.
        bool BmGlyph(Minion m, float t)
        {
            if (!BmAb("Glyph"))
                return false;
            AbGlyph(m, V3(0f, 0f, 21f), Game.GlyphState(m) == Game.GlyFly, 1f, t);
            return true;
        }

        static readonly string[] abHarmRunes = { "harm0", "harm1", "harm2", "harm3", "harm4" }, abMendRunes = { "mend0", "mend1", "mend2", "mend3", "mend4" };

        void AbGlyph(Minion m, Vector3 at, bool fly, float size, float t)
        {
            bool mend = Game.GlyphIsMend(m);
            float s = t * 1.4f + m.Id * 1.9f, tip = fly ? 0.12f : 0.26f;
            var b = AbFacing(at + V3(0f, 0f, fly ? 0f : Mathf.Sin(t * 3f + m.Id) * 2f));
            var slab = b.Turn(Vector3.zero, tip * Mathf.Sin(s), fly ? t * 14f + m.Id : Mathf.Sin(t * 2f + m.Id) * 0.25f, tip * Mathf.Cos(s));
            BmHang(mend ? "mend" : "harm", slab, 0f, size);
            BmHang((mend ? abMendRunes : abHarmRunes)[((m.Id / 2 % 5) + 5) % 5], slab, 0.4f, size);
            BmHang(mend ? "mendRing" : "harmRing", b.Turn(Vector3.zero, -tip * 1.2f * Mathf.Sin(s), fly ? -t * 14f : (mend ? -0.9f : 1.5f) * t + m.Id, -tip * 1.2f * Mathf.Cos(s)), 0f, size);
        }

        /// The Rift Grimoire, open and tipped toward you: its writing burns violet, or gold while its page is held; loose leaves stir on it, one turns over
        /// (m.Wind), and the open spell's sign floats above.
        bool BmTome(Minion m, float t)
        {
            if (!BmAb("Grimoire"))
                return false;
            bool held = Game.GrimoireHeld(m);
            float turn = m.Wind > 0.02f ? 1f - m.Wind : -1f, hop = turn < 0f ? 0f : Mathf.Sin(turn * MathX.Pi), s = t * 1.3f + m.Id;
            Rgba ink = held ? ArcGold : ArcLite;
            Vector3 c = V3(0f, 0f, 20f + Mathf.Sin(t * 2.4f + m.Id) * 1.4f + hop);
            var b = BmBone.Along(c, V3(-0.86f, 0f, 0.5f), V3(0.5f, 0f, 0.86f)).Turn(Vector3.zero, 0.05f * Mathf.Sin(s), 0.05f * Mathf.Sin(s * 0.7f), 0.07f * Mathf.Cos(s * 0.9f));
            BmHang("book", b);
            bmHot = ink.WithAlpha(1f);
            BmHang("ink", b, 0.4f);
            bmHot = default(Rgba);
            for (int k = -1; k <= 1; k += 2)
                AbLeaf(b, k > 0 ? 0.17f + 0.05f * Mathf.Sin(t * 2.2f + m.Id) + 0.12f * hop : MathX.Pi - 0.17f - 0.05f * Mathf.Sin(t * 1.9f + m.Id + 2f), k * 0.30f);
            if (turn >= 0f)
                AbLeaf(b, 0.2f + turn * (MathX.Pi - 0.4f), 0.95f * hop);
            if (held)
            {
                abC[0] = b.At(V3(-11f, 0.5f, 0.6f)); abC[1] = abC[0] + b.X * -2.6f + b.Z * 0.6f;
                abC[2] = abC[1] + V3(1.4f, 0.8f * Mathf.Sin(t * 3f), -3.6f); abC[3] = abC[2] + V3(1.2f + 0.8f * Mathf.Sin(t * 2.3f), 1.8f * Mathf.Sin(t * 3f - 0.9f), -3.8f);
                AbAlong("ribbon", 4, 11f, b.Z);
            }
            bmM = BmModel.Get("WeaponsArcanist");  // (the spells' signs: the Grimoire's own, weapon_arcanist.py)
            if (bmM == null)
                return true;
            var f = AbFacing(c + V3(-6f, 0f, 19f + 1.5f * Mathf.Sin(t * 3f)));
            int page = Game.GrimoirePage(m);
            var sign = new BmBone { O = f.O, X = f.Z, Y = -f.X, Z = f.Y }.Turn(Vector3.zero, 0f, 0.45f * Mathf.Sin(t * 1.8f), page == Game.GrNova ? t * 1.5f : 0f);
            bmHot = ink.WithAlpha(1f);
            BmHang(page == Game.GrBolt ? "SpellBolt" : page == Game.GrArc ? "SpellArc" : "SpellNova", sign, 1f, 1.7f + 0.5f * hop);
            bmHot = default(Rgba);
            return true;
        }

        /// A page of it at `a` round the spine, 0 lying on its right half, curled back by `curl`.
        void AbLeaf(BmBone book, float a, float curl)
        {
            Vector3 x = book.Y * Mathf.Cos(a) + book.Z * Mathf.Sin(a), z = book.Z * Mathf.Cos(a) - book.Y * Mathf.Sin(a);
            AbPut("leaf", book.At(V3(0f, 0f, 1.9f)), x, Vector3.Cross(z, x), z, curl);
        }

        // --- Weather and light ----------------------------------------------------------------------------------------------

        /// The storm cloud, high over its rain: it breathes, its heaps drift about it, it blinks, a spark jumps under its belly now and then; the rain falls from it and
        /// splashes. A strike of its lightning flashes it white (mWhite).
        bool BmNimbus(Minion m, float t)
        {
            if (!BmAb("Nimbus"))
                return false;
            bool hot = mWhite > 0f;
            float r = (game.Players.TryGetValue(m.Owner, out var owner) ? Game.NimbusRainRadius(owner) : Game.NimbusRain) * 0.8f, s = t * 0.9f + m.Id;
            Vector3 c = V3(0f, 0f, 74f + Mathf.Sin(t * 2f) * 2f);
            int n = bmLv == 0 ? 11 : 7;
            for (int i = 0; i < n; i++)  // rain, from its belly to the floor, and where the last of it landed
            {
                float a = i * 2.4f, q = Mathf.Sqrt((i + 0.5f) / n), f = MathX.Fmod(t * 1.6f + i * 0.37f, 1f), wide = Mathf.Lerp(24f, r, f);
                BmHang("drop", BmBone.Root.Turn(Vector3.zero, 0f, i * 1.7f, 0f, V3(Mathf.Cos(a) * q * wide, Mathf.Sin(a) * q * wide, Mathf.Lerp(c.z - 18f, 5f, f))));
                if (f < 0.3f)
                    BmHang("splash", BmBone.Root.Turn(Vector3.zero, 0f, i, 0f, V3(Mathf.Cos(a) * q * r, Mathf.Sin(a) * q * r, 0f)), 0f, 0.35f + 3f * f);
            }
            var b = BmBone.Root.Turn(Vector3.zero, 0.03f * Mathf.Sin(s), 0.05f * Mathf.Sin(s * 0.7f), 0.04f * Mathf.Cos(s * 0.8f), c);
            BmHang("cloud", b, 0f, 1f + 0.012f * Mathf.Sin(t * 2.4f));
            BmHang("crown", b.Turn(Vector3.zero, 0f, 0.35f * Mathf.Sin(t * 0.23f + m.Id), 0f, V3(-4f, 0f, 17f + 0.8f * Mathf.Sin(t * 2f - 0.8f))), 0f, 1f + 0.025f * Mathf.Sin(t * 1.7f + 1f));
            for (int k = 0; k < 5; k++)
            {
                float a = MathX.Pi + (k - 2) * 0.92f + 0.13f * Mathf.Sin(t * 0.6f + k * 1.3f);
                BmHang("puff", b.Turn(Vector3.zero, 0f, a, 0f, V3(Mathf.Cos(a) * 21f, Mathf.Sin(a) * 27f, -3f + (k % 2) * 4f + 1.2f * Mathf.Sin(t * 2f - 1.2f + k))), 0f, 1f + 0.07f * Mathf.Sin(t * 1.4f + k * 2.1f));
            }
            float wink = MathX.Fmod(t * 0.27f + m.Id * 0.31f, 1f), open = wink < 0.045f ? Mathf.Max(0.12f, Mathf.Abs(wink / 0.0225f - 1f)) : 1f;
            bmHot = hot ? CloudBody : default(Rgba);
            BmHang("eyes", BmBone.Along(b.At(V3(25.6f, 0f, 10.4f)), b.Way(V3(-0.47f, 0f, 0.88f)), b.Way(V3(0.88f, 0f, 0.47f))), 1f, 1f, open);
            bmHot = default(Rgba);
            int spark = (int)(t * 5f) + m.Id * 7;
            if (HHash(spark) > 0.72f && MathX.Fmod(t * 5f, 1f) < 0.55f)
                BmHang("bolt", BmBone.Root.Turn(Vector3.zero, 0f, HHash(spark + 3) * 6.28f, 0f, c + V3(14f * (HHash(spark + 1) - 0.3f), 34f * (HHash(spark + 2) - 0.5f), -6f)), 0f, 0.7f);
            return true;
        }

        /// The Storm Orb: a ball of storm glass turning in a steel gimbal, its two rings tumbling about it, sparks jumping from it to them.
        bool BmStormOrb(Minion m, float t)
        {
            if (!BmAb("StormOrb"))
                return false;
            Vector3 c = V3(0f, 0f, 24f + Mathf.Sin(t * 2.6f + m.Id) * 2f);
            BmHang("core", BmBone.Root.Turn(Vector3.zero, 0.4f, t * 2.4f, 0f, c), 0f, 1f + 0.03f * Mathf.Sin(t * 9f + m.Id));
            var outer = BmBone.Root.Turn(Vector3.zero, 0.5f * Mathf.Sin(t * 0.9f + m.Id), t * 1.1f + m.Id, 0f, c);
            BmHang("outer", outer);
            BmHang("inner", outer.Turn(Vector3.zero, 0f, t * 1.7f, 0f));
            int seed = (int)(t * 20f) + m.Id;
            for (int k = 0; k < 4; k++)
            {
                float a = HHash(seed * 3 + k) * 1.5f + k * 1.571f, up = HHash(seed * 5 + k) * 1.8f - 0.7f;
                BmHang("arc", BmBone.Along(c, MsRound(a, 1f, up), MsRound(a + 1f, 1f, HHash(seed + k) - 0.5f)), 0.5f);
            }
            return true;
        }

        /// A Light Orb: a pearl in an open gold flower, a ring rolling round it.
        bool BmLightOrb(Minion m, float t)
        {
            if (!BmAb("LightOrb"))
                return false;
            float s = t * 1.7f + m.Id, beat = Mathf.Sin(t * 6f + m.Id);
            Vector3 c = V3(0f, 0f, 20f + Mathf.Sin(t * 3f + m.Id) * 1.4f);
            BmHang("pearl", BmBone.Root.Turn(Vector3.zero, 0f, -t * 0.8f, 0f, c), 0f, 1f + 0.03f * beat);
            BmHang("calyx", BmBone.Root.Turn(Vector3.zero, 0.08f * Mathf.Sin(s), t * 0.6f + m.Id, 0.08f * Mathf.Cos(s), c), 0f, 1f - 0.02f * beat);
            BmHang("halo", BmBone.Root.Turn(Vector3.zero, 0.42f * Mathf.Sin(s), 0f, 0.42f * Mathf.Cos(s), c).Turn(Vector3.zero, 0f, t * 1.2f));
            return true;
        }

        /// A Sprite, looking at you: it flutters on two leaf wings, its sprout and its tail swaying after it.
        bool BmSprite(Minion m, float t)
        {
            if (!BmAb("Sprite"))
                return false;
            // it leans the way it darts, its sprout and tail left behind; now and then, and each time you flick the staff, a skip and a twirl (MinionMoves.cs)
            var mn = MnOf(m, t);
            Vector3 go = MnWay(mn);
            float own = MathX.Fmod(t + m.Id * 1.37f, 6.3f), skip = Mathf.Max(MnOnce(t, mn.Cue, 0.34f), 0.7f * MnOnce(own, 0f, 0.7f)), twirl = MathX.Tau * Mathf.Max(KtSoft((t - mn.Cue) / 0.36f) * (t - mn.Cue < 0.36f ? 1f : 0f), own < 0.7f ? KtSoft(own / 0.7f) : 0f);
            twirl += MathX.Tau * 1.5f * (1f - KtSoft(MnIn(mn, m, t)));
            float s = t * 4f + m.Id, flap = 0.30f + 0.35f * skip + 0.55f * Mathf.Sin(t * (17f + 9f * Mathf.Round(mn.Fast)) + m.Id), lag = Mathf.Sin(s - 1.1f);
            var b = MnTip(mn, 16f, 0.42f, 0f).Turn(Vector3.zero, -0.10f + 0.05f * Mathf.Cos(s), 0.12f * Mathf.Sin(t * 1.3f + m.Id) + 0.35f * MnGlance(t, m.Id) + twirl, 0.09f * Mathf.Sin(t * 2.1f + m.Id), V3(0f, 0f, 16f + Mathf.Sin(s) * 2f + 7f * skip));
            BmHang("tail", BmBone.Along(b.At(V3(-0.4f, 0f, -4.8f)), V3(-0.35f - 0.9f * go.x, 0.35f * Mathf.Sin(t * 5f + m.Id) - 0.9f * go.y, -1f + 0.15f * lag), V3(-1f, 0f, 0f)));
            for (int k = -1; k <= 1; k += 2)
                AbPut("wing", b.At(V3(-3.6f, k * 3.4f, 1.4f)), b.Way(V3(-0.36f, k * Mathf.Cos(flap), Mathf.Sin(flap)).normalized), b.Way(V3(0f, -k * Mathf.Sin(flap), Mathf.Cos(flap))), b.Way(V3(0.93f, 0.36f * k * Mathf.Cos(flap), 0f)));
            BmHang("body", b);
            BmHang("sprout", BmBone.Along(b.At(V3(-0.4f, 0f, 9.4f)), b.Way(V3(-0.12f - 0.16f * lag, 0.22f * Mathf.Sin(t * 2.1f + m.Id - 0.9f), 1f + 0.5f * skip)) - go * 0.7f, b.Way(V3(1f, 0f, 0.1f))));
            return true;
        }

        /// A wisp of the Wisp Lantern, looking at you out of the burner's cup: tongues of it lick up round it, a bit of chain swings below.
        bool BmLanternWisp(Minion m, float t)
        {
            if (!BmAb("LanternWisp"))
                return false;
            // sent, it's a comet: over on its side, its flames and its bit of chain streaming out behind (MinionMoves.cs)
            var mn = MnOf(m, t);
            Vector3 go = MnWay(mn);
            float s = t * 4f + m.Id, rush = KtSoft((go.magnitude - 0.55f) / 0.7f), spin = MathX.Tau * 1.5f * (1f - KtSoft(MnIn(mn, m, t)));
            var b = MnTip(mn, 15f, 0.22f + 0.42f * rush, 0f).Turn(V3(0f, 0f, -8f), -0.08f + 0.05f * Mathf.Cos(s), 0.10f * Mathf.Sin(t * 1.3f + m.Id) + 0.4f * (1f - rush) * MnGlance(t, m.Id) + spin, 0.10f * Mathf.Sin(t * 2.3f + m.Id), V3(0f, 0f, 15f + Mathf.Sin(s) * 2f));
            BmHang("link", BmBone.Along(b.At(V3(0f, 0f, -9.2f)), V3(0.10f * Mathf.Sin(s - 1f) - 1.3f * go.x, 0.34f * Mathf.Sin(t * 2.3f + m.Id - 0.9f) - 1.3f * go.y, -1f), Vector3.right));
            for (int k = 0; k < 5; k++)
            {
                float a = MathX.Pi + (k - 2) * 0.92f, f = Mathf.Sin(t * 11f + k * 2.3f + m.Id);
                Vector3 o = V3(Mathf.Cos(a), Mathf.Sin(a), 0f), x = (b.Way(V3(o.x * 0.42f, o.y * 0.42f, 0.9f + 0.05f * f).normalized) - go * (0.35f + 0.5f * rush)).normalized, z = b.Way(o);
                z = (z - x * Vector3.Dot(z, x)).normalized;
                AbPut("lick", b.At(V3(o.x * 4.3f, o.y * 4.6f, -2.6f)), x, Vector3.Cross(z, x), z, -0.35f + 0.45f * Mathf.Sin(t * 7f + k * 1.9f + m.Id), 0f, 0f, 0.98f + 0.14f * f + (k == 2 ? 0.25f : 0f) + 0.45f * rush);
            }
            BmHang("body", b);
            return true;
        }

        /// A Bile Ball, rolling over itself as it flies, quivering, bubbles swelling and bursting on it; drops of it fall off behind.
        bool BmBile(Minion m, float t)
        {
            if (!BmAb("BileBall"))
                return false;
            float w = 0.07f * Mathf.Sin(t * 16f + m.Id);
            var b = BmBone.Root.Turn(Vector3.zero, t * 5f, 0f, 0.5f * Mathf.Sin(t * 1.3f + m.Id));
            var wob = new BmBone { O = V3(0f, 0f, 16f), X = V3(b.X.x * (1f + w), b.X.y * (1f - w), b.X.z * (1f - w)), Y = V3(b.Y.x * (1f + w), b.Y.y * (1f - w), b.Y.z * (1f - w)), Z = V3(b.Z.x * (1f + w), b.Z.y * (1f - w), b.Z.z * (1f - w)) };
            BmHang("ball", wob);
            for (int k = 0; k < 4; k++)
            {
                float f = MathX.Fmod(t * 1.7f + k * 0.27f + m.Id * 0.13f, 1f), a = k * 2.4f + 1f, z = 0.75f - 0.5f * k;
                Vector3 d = b.Way(MsRound(a, Mathf.Sqrt(1f - z * z), z));
                BmHang("bubble", BmBone.Along(V3(d.x * 10.4f, d.y * 10.4f, 16f + d.z * 10.4f), d, Vector3.forward), 0f, 0.3f + 1.0f * f);
            }
            for (int k = 1; k <= 3; k++)
                BmHang("drip", BmBone.Along(V3(-9f - k * 7f, Mathf.Sin(t * 20f + k) * 3f, 15f - k * 3.4f), V3(1f, 0.1f * Mathf.Cos(t * 20f + k), 0.35f), Vector3.forward), 0f, 1.45f - 0.3f * k);
            return true;
        }

        // --- The late bosses' ------------------------------------------------------------------------------------------------

        /// The Echo: the Eclipse in little. Its blades turn one way and its fire the other; as it borrows a boss's strike (m.Wind) they flare out, its eyes open in that
        /// boss's colour and the diamond on its rim blazes.
        bool BmEcho(Minion m, float t)
        {
            if (!BmAb("Echo"))
                return false;
            float w = Mathf.Clamp01(m.Wind), s = t * 1.1f + m.Id;
            var f = AbFacing(V3(0f, 0f, 26f + Mathf.Sin(t * 2f + m.Id) * 2f));
            var b = new BmBone { O = f.O, X = f.Z, Y = f.X, Z = f.Y }.Turn(Vector3.zero, 0.16f * Mathf.Sin(s), 0.24f * Mathf.Cos(s), 0f);
            BmHang("flares", b.Turn(Vector3.zero, 0f, 0f, -t * 0.55f), 0f, 1f + 0.08f * Mathf.Sin(t * 5f + m.Id) + 0.32f * w);
            BmHang("rays", b.Turn(Vector3.zero, 0f, 0f, t * 0.4f), 0f, 1f + 0.04f * Mathf.Sin(t * 2.3f + m.Id) + 0.24f * w);
            Rgba col = EchoColor(m.LinkTo % Game.EchoKinds);
            bmHot = col.WithAlpha(0.8f * w);
            BmHang("crown", b);
            BmHang("moon", b.Turn(Vector3.zero, 0f, 0f, 0f, V3(1.5f, 0.8f * Mathf.Cos(t * 0.6f), 0.8f * Mathf.Sin(t * 0.6f))));
            bmHot = col.WithAlpha(w);
            BmHang("eyes", BmBone.Along(b.At(V3(9.6f, 0f, 1.6f)), b.Way(V3(-0.17f, 0f, 0.98f)), b.Way(V3(0.98f, 0f, 0.17f))), 1f, 1f, 0.22f + 0.9f * w);
            bmHot = default(Rgba);
            BmHang("bead", b.Turn(Vector3.zero, 0f, 0f, t * 0.9f, V3(1.6f, 7.2f, 7.2f)), 1f, 0.62f + 0.14f * Mathf.Sin(t * 4f + m.Id) + 0.9f * w);
            return true;
        }

        /// A Wailing Spirit: a skull in cold fire, wailing as it circles, its soul fire trailing after it; in a dive its jaw gapes and the fire streams out long.
        bool BmWailer(Minion m, float t)
        {
            if (!BmAb("WailingSpirit"))
                return false;
            bool dive = m.Wind > 0.5f;
            float z = 22f + Mathf.Sin(t * 3f + m.Id) * 2f, len = dive ? 33f : 21f, wail = Mathf.Max(0f, Mathf.Sin(t * 2.6f + m.Id));
            var b = BmBone.Root.Turn(Vector3.zero, dive ? 0.10f : 0.04f - 0.22f * wail, 0.10f * Mathf.Sin(t * 1.7f + m.Id), 0.16f * Mathf.Sin(t * 2.1f + m.Id), V3(2f, 0f, z));
            abC[0] = b.At(V3(-3f, 0f, 1f));
            for (int i = 1; i < 4; i++)
            {
                float u = i / 3f, a = t * 10f - u * 3.4f + m.Id;
                abC[i] = abC[0] + V3(-len * u, Mathf.Sin(a) * 4.2f * u, (dive ? 1f : 4.5f) * u * u + 1.6f * Mathf.Cos(a * 0.8f) * u);
            }
            AbAlong("trail", 4, 24f, Vector3.forward, dive ? 1.05f : 1f);
            BmHang("mane", b.Turn(Vector3.zero, 0f, 0f, 0.22f * Mathf.Sin(t * 7f + m.Id)), 0f, 1f + 0.04f * Mathf.Sin(t * 13f + m.Id), dive ? 1.35f : 1f + 0.10f * Mathf.Sin(t * 9f + m.Id));
            BmHang("skull", b);
            BmHang("jaw", b.Turn(V3(-1.1f, 0f, -2.6f), dive ? 0.52f + 0.06f * Mathf.Sin(t * 31f) : 0.05f + 0.42f * wail));
            return true;
        }
    }
}
