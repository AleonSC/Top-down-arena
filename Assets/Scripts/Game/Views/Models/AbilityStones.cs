using UnityEngine;

namespace Arena
{
    /// The abilities' living stone and shaped blood, made in Blender (AbilityBlender.cs, whose switch they share; Tools/Blender/stones.py), with the poses,
    /// sizes and tells of the figures they stand in for: the golems and the Stone Colossus, Rock Gloves, the rocks that fall; the Blood Golem, the
    /// hearts, the Blood Totem, the ravager's legs, the garden's saplings, the Clot Crystals, the Blood Wall and Crimson Harvest's ball.
    public partial class ArenaApp
    {
        static readonly Rgba AbMagma = new Rgba(1f, 0.86f, 0.5f), AbWhite = new Rgba(1f, 0.97f, 0.9f);

        /// Where a place `d` from the figure on the arena's floor, `z` px up, is in its frame.
        Vector3 AbIn(V2 d, float z) => V3((d.X * mDir.X + d.Y * mDir.Y) / mU, (d.X * mSide.X + d.Y * mSide.Y) / mU, z / mU);

        /// An arm of two pieces `a` and `b` long that reaches for `to`, stretched as far as `most` times its length to get there. Where it got.
        Vector3 AbReach(string upper, string lower, float a, float b, Vector3 from, Vector3 to, Vector3 bend, bool other, float most, out BmBone end)
        {
            Vector3 d = to - from;
            float far = Mathf.Max(0.01f, d.magnitude), s = Mathf.Clamp(far / ((a + b) * 0.985f), 1f, most), len = (a + b) * s * 0.999f;
            if (far > len)
                to = from + d * (len / far);
            Vector3 joint = BmKnee(from, to, a * s, b * s, bend);
            BmBone u = BmBone.Along(from, joint - from, bend);
            end = BmBone.Along(joint, to - joint, bend);
            if (other)
            {
                u = u.Mirror(); end = end.Mirror();
            }
            BmHang(upper, u, 0f, 1f, s);
            BmHang(lower, end, 0f, 1f, s);
            end.O = to;
            return to;
        }

        // --- Golems -----------------------------------------------------------------------------------------------------

        /// The Golem, the Titan and the Stone Colossus (MsTitanBody's own clocks: `w` its slam, 0 to 1); false: no model, or switched off.
        bool BmTitanBody(float swing, float amt, V2 mv, float w)
        {
            if (!BmAb(TitanGlow.R > TitanGlow.B ? "StoneColossus" : "RuneGolem"))
                return false;
            float k = swing * amt * 7f, up = w <= 0f ? 0f : w < 0.5f ? TEase(w / 0.5f) : Mathf.Clamp01(1f - (w - 0.5f) / 0.12f), slam = w >= 0.5f ? Mathf.Clamp01((w - 0.5f) / 0.12f) * Mathf.Clamp01((1f - w) / 0.3f) : 0f;
            Vector3 h = Vector3.Lerp(Vector3.Lerp(V3(8f, 23f, 15f), V3(4f, 13f, 60f), up), V3(28f, 10f, 6.6f), slam);
            h = Vector3.Lerp(h, V3(17f, 9f, 27f), 0.8f * stHit * (1f - up) * (1f - slam));  // (struck: its fists come up)
            bmHot = AbWhite.WithAlpha(0.55f * Mathf.Max(up * (w < 0.5f ? 1f : 0f), slam));  // (its light burns whiter as the blow gathers and lands)
            BmStoneBody(swing, amt, mv, h + V3(-k * (1f - up), 0f, 0f), V3(h.x + k * (1f - up), -h.y, h.z), up * (1f - slam), slam);
            bmHot = default(Rgba);
            return true;
        }

        /// A golem of the Golem Wall: its arms up across its chest, hotter and more cracked the more it has taken.
        bool BmBasalt(Minion m, Enemy e, float t)
        {
            if (!BmAb("BasaltGolem"))
                return false;
            float dmg = 1f - Mathf.Clamp01(m.GuardFrac), pulse = 0.5f + 0.5f * Mathf.Sin(t * 3f + m.Id);
            MsWalk(e, out float swing, out float amt, out V2 mv);
            bmHot = dmg < 0.3f ? GwDark.Mix(GwEmber, 0.35f).WithAlpha((0.3f - dmg) * (1.2f - 0.5f * pulse)) : AbMagma.WithAlpha(Mathf.Clamp01((dmg - 0.3f) * (0.7f + 0.5f * pulse)));
            var mn = MnOf(m, t);
            StLife(mn, m.Id, t);
            var chest = BmStoneBody(swing, amt, mv, V3(17.5f - 3f * stHit, 8f, 26f + 2f * stHit), V3(19f - 3f * stHit, -7.4f, 19f + 2f * stHit), 0f, 0f);
            StLife(null, 0, t);
            for (int i = 0; i < 4 && dmg > 0.12f + i * 0.2f; i++)
                BmHang("crack" + i, chest, 1f);
            bmHot = default(Rgba);
            return true;
        }

        // What's alive in the next stone body: its breath (-1 to 1), where it looks (-1 to 1), a blow it just took (0 to 1). None (null): a statue on the move.
        float stBreath, stLook, stHit;

        void StLife(MnView v, int id, float t)
        {
            stBreath = v == null ? 0f : Mathf.Sin(t * 1.7f + id);
            stLook = v == null ? 0f : MnGlance(t, id, 2.6f) * (1f - v.Fast);
            stHit = v == null ? 0f : v.Hit;
        }

        /// Hips, chest, head and four limbs: the fists at `right` and `left`, reared back by `up`, thrown forward by `slam`. Its chest.
        BmBone BmStoneBody(float swing, float amt, V2 mv, Vector3 right, Vector3 left, float up, float slam)
        {
            float k = swing * amt, still = 1f - Mathf.Max(amt, Mathf.Max(up, slam)), bob = Mathf.Abs(swing) * amt * 1.5f - slam * 3.4f + 0.35f * stBreath * still - 1.2f * stHit;
            left.z += 0.7f * stBreath * still; right.z += 0.7f * stBreath * still;
            var hips = BmBone.Root.Turn(V3(0f, 0f, 19f), 0.05f * amt - 0.05f * up + 0.20f * slam, 0.10f * k, 0.05f * k, V3(slam * 3.4f - up * 1.4f, 0f, bob));
            BmHang("hips", hips);
            var chest = hips.Turn(V3(0f, 0f, 22f), 0.05f * amt - 0.18f * up + 0.46f * slam + 0.02f * stBreath * still - 0.13f * stHit, -0.20f * k + 0.10f * stLook * still, -0.03f * k, V3(0f, 0f, 0.4f * stBreath * still));
            BmHang("chest", chest);
            var head = chest;
            head.O = chest.At(V3(9.4f, 0f, 41.6f));
            BmHang("head", head.Turn(Vector3.zero, 0.02f - 0.10f * up - 0.42f * slam + 0.16f * stHit, 0.10f * k + 0.45f * stLook * still, 0.10f * stLook * still), 0.5f);
            for (int s = -1; s <= 1; s += 2)
            {
                float step = k * s * 7f, lift = Mathf.Max(0f, k * s);
                AbLeg("thigh", "shin", "foot", 7.5f, 7.5f, hips.At(V3(0f, s * 8.2f, 18f)), V3(mv.X * step - slam * 2f * s, s * (10.5f + slam) + mv.Y * step, 5f + lift * 3f), V3(1f, s * 0.15f, 0.1f), 5f, -lift * 0.22f, s * 0.12f);
                AbReach("upper", "fore", 13f, 13f, chest.At(V3(0f, s * 17.6f, 35.5f)), s > 0 ? right : left, V3(-0.7f, s * 0.9f, 0.1f), s > 0, 1.22f, out _);
            }
            return chest;
        }

        // --- Rock Gloves ------------------------------------------------------------------------------------------------

        /// Rock Gloves in the 3D view: the stones that fly in while they gather, then the two fists afloat (their dust and the rest: RockGlovesLook.cs).
        void AbGloves(Player p, float t)
        {
            int mode = pvMode;
            float age = p.GlvAge, form = age < Game.GlvGather ? Mathf.Clamp01((age - 0.4f) / 0.2f) : 1f;
            bool warn = p.GlvT < Game.GlvCrumbleWarn;
            var edge = TitanLite.Mix(Game.GlvLava, 0.45f);
            if (age < Game.GlvGather && MsThingBegin(FormThings + 900000 + p.Id, p.Disp, 0f, 1f, edge, 130f, FormPose(t)))
            {
                if (BmAb("RockGlove"))
                    for (int i = 0; i < GlvShards; i++)  // (DrawRockGlovesOver's own paths)
                    {
                        float side = i % 2 == 0 ? -1f : 1f, delay = GlvH(i * 2.9f + 4f) * 0.2f, k = Mathf.Clamp01((age - 0.12f - delay) / 0.36f), e = k * k * (3f - 2f * k), rise = Mathf.Clamp01(age / (0.12f + delay));
                        V2 from = V2.FromAngle(GlvH(i + p.Id * 7) * MathX.Tau) * (70f + GlvH(i * 3.3f + 1f) * 90f), to = GlvFistAt(p, side, t, out _, out _) - p.Disp;
                        if (form > 0.8f && k >= 1f)
                            continue;
                        BmHang("shard", BmAt(AbIn(V2.Lerp(from, to, e), Mathf.Lerp(4f + 14f * rise, 26f, e) + 26f * Mathf.Sin(e * MathX.Pi)), t * 7f + i, i * 1.3f, t * 5f), 0f, (5f + GlvH(i * 7.7f) * 5f) * (0.6f + 0.4f * rise) / 10f);
                    }
                MsThingEnd();
            }
            for (int s = -1; s <= 1 && form > 0f; s += 2)
            {
                V2 f = GlvFistAt(p, s, t, out float ext, out bool hay);
                float glow = 0.6f + 0.4f * Mathf.Sin(t * 8f + s) + (hay ? 0.5f * ext : 0f), sc = GlvScale * (1f + ext * (hay ? 0.25f : 0.12f)) * (0.35f + 0.65f * EaseOut3(form));
                if (warn && fxOn)
                    f += new V2(Mathf.Sin(t * 47f + s) * 1.6f, Mathf.Cos(t * 53f + s) * 1.2f);
                if (!MsThingBegin(FormThings + p.Id * 16 + (s > 0 ? 7 : 6), f, p.Aim, sc, edge, 40f, FormPose(t), form, 0f, 27f + 2f * Mathf.Sin(t * 2.6f + s * 1.2f) * (1f - ext)))
                    continue;
                if (BmAb("RockGlove"))
                {
                    var on = BmBone.Root.Turn(Vector3.zero, 0.05f * Mathf.Sin(t * 2.1f + s) * (1f - ext) - 0.06f * ext, 0f, s * (0.16f - (hay ? 0.5f : 0.3f) * ext));
                    if (s > 0)
                        on = on.Mirror();  // (its thumb on the inner side)
                    bmHot = ext > 0.3f ? AbWhite.WithAlpha(0.85f * ext) : AbMagma.WithAlpha(Mathf.Clamp01(glow - 0.3f) * 0.7f);
                    BmHang("fist", on);
                    BmHang("stones", BmBone.Root.Turn(Vector3.zero, 0f, 0f, t * (1.4f + 5f * ext) * s, V3(-9f * ext, 0f, 0f)), 0f, 1f + 0.06f * Mathf.Sin(t * 3f + s) + (warn ? 0.35f * Mathf.Repeat(t * 3f, 1f) : 0f));
                    bmHot = default(Rgba);
                }
                MsThingEnd();
            }
            FormDone(p.Disp, mode);
        }

        // --- What falls -------------------------------------------------------------------------------------------------

        /// A burning rock `r` px across the half, `high` px over `at`, come down along `lean` (px along the floor for each px of height).
        void AbMeteor(int id, V2 at, float high, V2 lean, float r, float t)
        {
            int mode = pvMode;
            if (MsThingBegin(id, at, lean.Angle, r / 21f, new Rgba(1f, 0.62f, 0.24f), 62f, FormPose(t), 1f, 0f, high))
            {
                if (BmAb("Meteor"))
                {
                    bmHot = AbMagma.WithAlpha(0.35f + 0.25f * Mathf.Sin(t * 20f));
                    var back = BmBone.Along(Vector3.zero, V3(lean.Length, 0f, 1f), Vector3.right);
                    BmHang("rock", BmBone.Root.Turn(Vector3.zero, t * 3.1f + id, id * 1.7f, t * 1.9f));
                    bmHot = default(Rgba);
                    BmHang("fire", back.Turn(Vector3.zero, 0f, 0f, t * 4f + id), 0f, 1f + 0.05f * Mathf.Sin(t * 31f), 1f + 0.16f * Mathf.Sin(t * 23f + id));
                }
                MsThingEnd();
            }
            FormDone(at, mode);
        }

        /// The Elementalist's Meteor (DrawMeteorWarning, `f` 0 as it's called to 1 as it lands), down out of the sky from the upper right.
        void AbMeteorFall(Zone z, float f, float t)
        {
            float high = 14f + 620f * (1f - f * f), size = 15f + 18f * f * f;
            V2 lean = new V2(0.5f, -0.16f), at = z.Pos + lean * (high - 14f);
            EfBegin(at, high);
            for (int q = 1; q <= 9; q++)
                EfPuff(at + lean * (q * 19f) + new V2(Hash01(q * 3.1f + z.Id) - 0.5f, Hash01(q * 5.3f) - 0.5f) * 12f, high + q * 19f, size * (1.15f - q * 0.07f), q < 4 ? MeteorFire.WithAlpha(0.5f - q * 0.1f) : new Rgba(0.33f, 0.28f, 0.26f, 0.42f - q * 0.035f));
            EfPuff(at, high, size * 2.1f, MeteorFire.WithAlpha(0.35f));
            EfEnd();
            AbMeteor(z.Id, at, high, lean, size, t);
        }

        /// Cave-In's pillar: its top drum slips as it is worn down, its cracks open under 60% health, and its light flickers before it crumbles.
        void BmCaveIn(Zone z, float drop)
        {
            float hp = Mathf.Clamp01(z.GuardFrac), worn = Mathf.Clamp01((0.6f - hp) / 0.6f), t = game.AnimT, last = z.T < 0.6f ? 0.5f + 0.5f * Mathf.Sin(t * 40f) : 0f;
            var on = BmBone.Root;
            on.O = V3(last * 0.5f, 0f, 0f);
            bmHot = AbWhite.WithAlpha(0.8f * last);
            BmHang("drum0", on);
            BmHang("drum1", on.Turn(V3(0f, 0f, 20f), 0.05f * worn, 0.16f * worn, -0.03f * worn, V3(1.4f * worn, -0.8f * worn, 0f)));
            BmHang("drum2", on.Turn(V3(0f, 0f, 37f), -0.04f - 0.16f * worn, 0.4f * worn, 0.10f * worn, V3(-1.6f * worn, 2.4f * worn, -1.6f * worn)), 0f, 1f - 0.12f * worn);
            if (hp < 0.6f || last > 0f)
                BmHang("crack", on, 1f);
            bmHot = default(Rgba);
            if (drop >= 1f)
                BmHang("rubble", BmBone.Root);
        }

        // --- The Blood Golem --------------------------------------------------------------------------------------------

        /// The Hemomancer's Blood Golem (MsBloodGolemForm's own clocks): darker the more coats it wears, its heart bare in its chest.
        void BmBloodGolem(Player p, float coats, float t)
        {
            float worn = Mathf.Clamp01(coats / Game.GolCoatsMax), b = Mathf.Sin(t * 2.6f) * 0.7f, beat = 1f + 0.22f * Mathf.Max(0f, Mathf.Sin(t * 9f)), tone = 1.16f - 0.42f * worn;
            int no = Game.GolPunchNo(p);
            float swing = p.GolPunch - no;
            bool slam = Game.GolIsSlam(no) && swing > 0f;
            float ext = swing <= 0f ? 0f : swing < 0.2f ? swing / 0.2f : 1f - (swing - 0.2f) / 0.8f, rear = slam ? (swing < 0.1f ? swing / 0.1f : swing < 0.2f ? 1f - (swing - 0.1f) / 0.1f : 0f) : 0f, down = slam ? (swing < 0.1f ? 0f : swing < 0.2f ? (swing - 0.1f) / 0.1f : 1f - GolEase((swing - 0.2f) / 0.8f)) : 0f;
            int with = no % 2 == 1 ? -1 : 1;
            bmTint = new Rgba(tone, tone, tone);
            var body = BmBone.Root.Turn(V3(0f, 0f, 22f), slam ? 0.42f * down - 0.18f * rear : 0.14f * ext, slam ? 0f : -with * 0.30f * ext, 0.03f * Mathf.Sin(t * 1.7f), V3(slam ? 3f * down : 1.5f * ext, 0f, b - 2.6f * down));
            BmHang("body", body, 0f, 1f + 0.05f * worn);
            BmHang("head", body.Turn(V3(1f, 0f, 43f), -0.6f * (slam ? 0.42f * down - 0.18f * rear : 0.14f * ext), slam ? 0f : with * 0.24f * ext, 0.03f * Mathf.Sin(t * 1.3f + 1f)), 0.5f);
            for (int s = -1; s <= 1; s += 2)
            {
                BmBone leg = BmBone.Root.Turn(V3(0f, s * 9f, 0f), 0.02f * Mathf.Sin(t * 2.6f + s), 0f, 0.03f * Mathf.Sin(t * 1.7f));
                BmHang("leg", s > 0 ? leg : leg.Mirror());
                bool mine = slam || swing > 0f && with == s;
                Vector3 rest = V3(9f, s * 21f, 14f + b + Mathf.Sin(t * 2.6f + s) * 0.8f), hand = rest, high = V3(5f, s * 10f, 58f), low = V3(28f, s * 8f, 6.6f);
                if (mine && slam)
                    hand = swing < 0.1f ? Vector3.Lerp(rest, high, swing / 0.1f) : swing < 0.2f ? Vector3.Lerp(high, low, (swing - 0.1f) / 0.1f) : Vector3.Lerp(low, rest, GolEase((swing - 0.2f) / 0.8f));
                else if (mine)
                    hand = Vector3.Lerp(rest, V3(37f, s * 8f, 30f), ext);
                Vector3 from = body.At(V3(-0.5f, s * 17.6f, 38.6f));
                AbReach("upper", "fore", 15f, 15f, from, hand - (hand - from).normalized * 2.6f, V3(-0.7f, s, 0.05f), s > 0, 1.5f, out BmBone end);
                float big = mine ? 1.14f : 1f;
                BmHang("fist", end, 0f, big);
                float drip = Mathf.Repeat(t * 0.9f + s * 0.3f, 1f);
                BmHang("drop", BmAt(V3(hand.x - 3f, hand.y, Mathf.Max(1f, hand.z - 9f - drip * 11f))), 0f, 1.2f - 0.9f * drip);
            }
            float glow = Mathf.Clamp01((beat - 1f) / 0.22f);
            bmTint = Rgba.White;
            bmHot = AbWhite.WithAlpha(0.6f * glow);
            BmHang("heart", new BmBone { O = body.At(V3(12.6f, 0f, 35.4f)), X = body.X, Y = body.Y, Z = body.Z }, 1f, beat);
            bmHot = default(Rgba);
        }

        // --- Hearts -----------------------------------------------------------------------------------------------------

        /// Sacrificial Ritual's heart and Heart of the Swarm's: `body` its colour, `sq` how hard it squeezes: its lower half shuts as the upper fills.
        void BmHeart(Rgba body, float sq, float t)
        {
            Rgba own = Game.HbBlood;
            bmTint = new Rgba(body.R / own.R, Mathf.Lerp(1f, body.G / own.G, 0.7f), Mathf.Lerp(1f, body.B / own.B, 0.7f));
            sq = Mathf.Clamp01(sq * 2f);
            var low = BmBone.Root; var top = BmBone.Root;
            float a = 1f - 0.07f * sq, c = 1f + 0.05f * sq, lean = 0.03f * Mathf.Sin(t * 1.9f);
            low.O = V3(0f, 0f, 15f * (1f - a)); top.O = V3(0f, 0f, 16f * (1f - c));
            BmHang("low", low.Turn(V3(0f, 0f, 16f), lean, 0.05f * sq), 0f, a);
            BmHang("high", top.Turn(V3(0f, 0f, 16f), lean * 0.5f), 0f, c);
            bmTint = Rgba.White;
        }

        /// A Blood Totem: up out of the floor by `up`, its heart thudding between its ribs, the side it hangs in toward you.
        void AbTotem(Zone z, float up, float beat, float t)
        {
            V2 cam = new V2(pvCam.x - z.Pos.X, pvCam.y - z.Pos.Y);
            if (!MsThingBegin(z.Id, z.Pos, cam.Angle + 0.22f, 1f, BtRib.Mix(TvPulse, 0.35f * Mathf.Clamp01(beat)), 62f, FormPose(t)))
                return;
            if (BmAb("BloodTotem"))
            {
                float wide = 0.45f + 0.55f * up, sway = 0.02f * Mathf.Sin(t * 1.4f + z.Id);
                BmBone on = BmBone.Root.Turn(Vector3.zero, sway, 0f, 0.6f * sway);
                AbPut("body", on.O, on.X * wide, on.Y * wide, on.Z * up);
                AbPut("roots", Vector3.zero, Vector3.right * up, Vector3.up * up, Vector3.forward * up);
                bmHot = AbWhite.WithAlpha(0.5f * Mathf.Clamp01(beat));
                BmHang("heart", new BmBone { O = on.At(V3(10.2f * wide, 0f, 33.5f * up)), X = on.X, Y = on.Y, Z = on.Z }, 1f, up * (0.92f + 0.2f * Mathf.Clamp01(beat)));
                bmHot = default(Rgba);
            }
            MsThingEnd();
        }

        // --- The ravager's legs -----------------------------------------------------------------------------------------

        /// One leg of the Blood Ravager's: off the back, up to the knee, down to its claw (the joints and heights: DrawRavagerLeg).
        void AbRavagerLeg(Player p, int i, Vector3 hip, Vector3 knee, Vector3 foot, bool lash)
        {
            int mode = pvMode;
            V2 at = new V2(hip.x, hip.y);
            if (MsThingBegin(FormThings + p.Id * 16 + 8 + i, at, 0f, 1f, Game.RvBloodHi, 110f, FormPose(game.AnimT)))
            {
                if (BmAb("RavagerLeg"))
                {
                    Vector3 h = AbIn(V2.Zero, hip.z), k = AbIn(new V2(knee.x, knee.y) - at, knee.z), f = AbIn(new V2(foot.x, foot.y) - at, foot.z), outward = V3(k.x - h.x, k.y - h.y, 0f).normalized;
                    bmHot = lash ? AbWhite.WithAlpha(0.5f) : default(Rgba);
                    BmHang("legU", BmBone.Along(h, k - h, Vector3.forward), 0f, 1f, (k - h).magnitude / 44f);
                    BmHang("legL", BmBone.Along(k, f - k, outward + Vector3.forward * 0.5f), 0f, 1f, (f - k).magnitude / 62f);
                    bmHot = default(Rgba);
                }
                MsThingEnd();
            }
            FormDone(p.Disp, mode);
        }

        // --- The Blood Garden, the clots, the wall ----------------------------------------------------------------------

        /// A sapling: its petals open and the blood rises in its bulb as it `fill`s; full, it trembles.
        void BmSapling(Zone z, float fill, float t)
        {
            bool full = fill > 0.85f;
            float shake = full ? Mathf.Sin(t * 20f) : 0f, big = (7.6f + 1.8f * fill) / 7.9f * (1f + 0.05f * shake), sway = 0.03f * Mathf.Sin(t * 1.6f + z.Id);
            var on = BmBone.Root.Turn(Vector3.zero, sway, 0f, 0.7f * sway);
            BmHang("stem", on);
            var cup = new BmBone { O = on.At(V3(0f, 0f, 18f)), X = on.X, Y = on.Y, Z = on.Z };
            for (int i = 0; i < 5; i++)
            {
                float a = i * MathX.Tau / 5f + 0.3f;
                var pt = cup.Turn(Vector3.zero, 0f, a);
                pt.O = cup.At(V3(Mathf.Cos(a) * 3.2f, Mathf.Sin(a) * 3.2f, 0f));
                BmHang("petal", pt.Turn(Vector3.zero, Mathf.Lerp(-0.62f, 0.12f, fill) + 0.04f * Mathf.Sin(t * 2f + i)));
            }
            float tone = 0.62f + 0.55f * fill + 0.12f * shake;
            bmTint = new Rgba(tone, tone, tone);
            BmHang("blood", cup, 0f, big * Mathf.Lerp(0.34f, 1f, Mathf.Pow(Mathf.Clamp01(fill), 0.5f)));
            bmTint = Rgba.White;
            BmHang("bulb", cup, 1f, big);
        }

        /// A clot crystal: turning as it waits, spinning as it flies; its light beats, and it cracks as it takes shots.
        bool BmClotCrystal(Minion m, float t)
        {
            if (!BmAb("ClotCrystal"))
                return false;
            bool idle = m.Stacks == Game.CryIdle;
            float frac = Mathf.Clamp01(m.GuardFrac), pulse = 0.5f + 0.5f * Mathf.Sin(t * 6f + m.Id);
            var on = BmBone.Root.Turn(Vector3.zero, idle ? 0.10f * Mathf.Sin(t * 1.8f + m.Id) : 0f, 0f, t * (idle ? 0.7f : 7f) + m.Id, V3(3f, 0f, 19f + (idle ? Mathf.Sin(t * 3f + m.Id * 2f) * 1.5f : 0f)));
            BmHang("body", on);
            bmHot = CryRed.WithAlpha(0.6f * (1f - pulse));
            BmHang("vein", on, 0.5f);
            bmHot = default(Rgba);
            for (int i = 0; i < 4 && frac < 0.8f - i * 0.2f; i++)
                BmHang("crack" + i, on, 1f);
            return true;
        }

        /// A stretch of Blood Wall: three veins braided from the last node, `len` back, to this one (MsBloodWall's own curves), drying as `dark` goes to 1.
        void BmBloodWall(Zone z, float len, bool end, float sd, float k, float grow, float dark, float beat)
        {
            bmTint = Rgba.White.Mix(new Rgba(0.30f, 0.42f, 0.42f), dark);
            bmTint = new Rgba(bmTint.R * (1f + 0.5f * beat), bmTint.G * (1f + 2.6f * beat), bmTint.B * (1f + 1.8f * beat));
            if (end)
                BmHang("knot", BmAt(V3(-1f, 0f, 12f * grow), 0f, MathX.Pi), 0f, Mathf.Max(0.05f, grow));
            Rgba all = bmTint;
            for (int s = 0; s < 3 && !end; s++)
            {
                bmTint = s == 0 ? all : all.Mix(new Rgba(0.10f, 0.02f, 0.06f), 0.26f * s);  // (each strand its own red, so the braid reads)
                for (int i = 0; i <= 4; i++)
                {
                    float u = i / 4f, q = (k - 1f + u) * BraidStep * 1.4f + s * MathX.Tau / 3f;
                    abC[i] = V3(-len * (1f - u), sd * Mathf.Sin(q) * 4.4f, (12f + 7.4f * Mathf.Cos(q)) * grow);
                }
                AbAlong("strand", 5, 24f, Vector3.forward, Mathf.Max(0.05f, grow) * 1.04f);
            }
            bmTint = all;
            int ki = Mathf.RoundToInt(k);
            if (ki % 3 == 0)
            {
                float tl = (1f + 0.6f * SprayHash(z.Id * 0.37f)) * grow, s = ki / 3 % 2 == 0 ? -sd : sd;
                BmHang("thorn", BmBone.Along(V3(0f, s * 6f, 14f * grow), V3(1f, 0f, 0.1f), V3(0.1f, s, 0.35f)), 0f, tl);
                BmHang("thorn", BmBone.Along(V3(-3f, -s * 2f, 21f * grow), V3(1f, 0f, 0f), V3(0f, -s * 0.35f, 1f)), 0f, tl * 0.85f);
                BmHang("thorn", BmBone.Along(V3(-len * 0.5f, -s * 6f, 11f * grow), V3(1f, 0f, 0f), V3(-0.2f, -s, 0.2f)), 0f, tl * 0.7f);
            }
            bmTint = Rgba.White;
        }

        // --- Crimson Harvest --------------------------------------------------------------------------------------------

        /// Crimson Harvest's ball, `R` px across the half, its middle `high` px over `at`: turning, beating, drops of it whirling round (3D). False: no model.
        bool AbHarvestBall(int id, V2 at, float high, float R, float t, float heat)
        {
            if (!Ef3D || !AbMade("HarvestOrb"))
                return false;
            float beat = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 5.2f)), 3f);
            R *= 1f + 0.05f * beat;
            EfStand(at, high);
            GlowDisc(at, R * 1.7f, HvRim, 0.22f + 0.2f * heat);
            EfStandEnd();
            int mode = pvMode;
            if (MsThingBegin(FormThings + 820000 + id, at, 0.4f, R / 20f, HvRim.Mix(HvAmber, 0.5f * heat), 40f, FormPose(t), 1f, 0f, high))
            {
                if (BmAb("HarvestOrb"))
                {
                    float tone = 0.94f + 0.10f * heat + 0.16f * beat;
                    bmTint = new Rgba(tone, tone, tone);
                    BmHang("ball", BmBone.Root.Turn(Vector3.zero, 0.35f, 0f).Turn(Vector3.zero, 0f, t * 0.9f));
                    BmHang("drops", BmBone.Root.Turn(Vector3.zero, 0.2f, 0f, 0.15f).Turn(Vector3.zero, 0f, -t * (1.6f + heat)), 0f, 1f + 0.05f * Mathf.Sin(t * 2.2f));
                    bmTint = Rgba.White;
                }
                MsThingEnd();
            }
            FormDone(at, mode);
            return true;
        }
    }
}
