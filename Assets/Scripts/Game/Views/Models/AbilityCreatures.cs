using UnityEngine;

namespace Arena
{
    /// The creatures that weapons, passives and cards call in, made in Blender (AbilityBlender.cs, whose switch they share; Tools/Blender/creatures.py), posed on
    /// the same clocks as the figures they stand in for: the Demon and the Fairy, the butterflies, the Wyvern, the imps, the bees, the Treant, the Stone Sentinel.
    public partial class ArenaApp
    {
        /// An insect's or a fairy's wing (one flat group out along x) on side `s` (1: +y), from `root`, raised `up`, swept back by `sweep`; `k` its size.
        void AbVane(string group, BmBone on, Vector3 root, float s, float up, float sweep, float k = 1f)
        {
            AbWingAxes(on, s, up, sweep, out Vector3 x, out Vector3 y, out Vector3 z);
            AbPut(group, on.At(V3(root.x, s * root.y, root.z) * k), x * k, y * k, z * k);
        }

        // --- The Callings' two ------------------------------------------------------------------------------------------

        /// The Demon: beating its wings on the spot, a fireball kindling in its claw; wreathed in flame as it rages (`m.Wind`).
        bool BmDemon(Minion m, float t)
        {
            if (!BmAb("Demon"))
                return false;
            float rage = Mathf.Clamp01(m.Wind), w = t * 7f + m.Id, beat = Mathf.Sin(w), breath = Mathf.Sin(t * 2.6f + m.Id), fl = 0.6f + 0.4f * Mathf.Sin(t * 12f + m.Id);
            bmTint = Rgba.White.Mix(new Rgba(1.35f, 0.95f, 0.7f), rage);
            bmHot = AbWhite.WithAlpha(0.35f * rage);
            var body = BmBone.Root.Turn(Vector3.zero, 0.14f + 0.05f * beat - 0.16f * rage, 0f, 0.03f * breath, V3(0f, 0f, 21f - beat * 1.2f));
            BmHang("body", body);
            var head = body.Turn(V3(0f, 0f, 10f), -0.06f - 0.05f * beat - 0.20f * rage, 0.10f * breath);
            BmHang("head", head, 0.5f);
            for (int s = -1; s <= 1; s += 2)
            {
                AbWing(body, V3(-3.8f, 2.6f, 6.4f), s, 27f, 0.30f + 0.50f * beat, 0.28f, 0.42f * Mathf.Cos(w), 0.16f + 0.22f * Mathf.Max(0f, Mathf.Cos(w)));
                Vector3 hand = s > 0 ? V3(12.4f, 6.4f, 0.6f + 0.6f * breath + rage * 3f) : V3(9.6f - rage * 2f, -9.4f - rage * 3f, -2.4f + rage * 7f);
                BmLimb("armU", "armL", 8.4f, 8f, body.At(V3(0.2f, s * 7.2f, 6.6f)), body.At(hand), body.Way(V3(-0.6f, s * 0.8f, -0.4f)), out _, 0.4f);
                var leg = body.Turn(V3(0f, s * 2.6f, -8f), -0.20f - 0.10f * beat + s * 0.12f, 0f, 0f);
                leg.O = body.At(V3(0f, s * 2.6f, -8f));
                BmHang("leg", s > 0 ? leg : leg.Mirror());
            }
            abC[0] = body.At(V3(-2f, 0f, -7f)); abC[1] = abC[0] + V3(-6f, 1.6f * beat, -4f); abC[2] = abC[0] + V3(-12.5f, 3.4f * Mathf.Sin(w - 1f), -3f); abC[3] = abC[0] + V3(-17f, 4.4f * Mathf.Sin(w - 1.8f), 3f);
            AbAlong("tail", 4, 25f, Vector3.up);
            bmTint = Rgba.White; bmHot = default(Rgba);
            for (int i = -1; i <= 1; i++)  // a crown of flame between its horns
            {
                float h = (0.55f + 0.25f * Mathf.Abs(Mathf.Sin(t * 10f + i * 2.1f))) * (1f + rage * 0.6f) * (i == 0 ? 1.15f : 0.85f);
                AbPut("flame", head.At(V3(-0.6f - 0.5f * Mathf.Abs(i), i * 1.9f, 17f)), head.X * 0.75f, head.Y * 0.75f, head.Way(V3(-0.35f, i * 0.12f, 0.93f)) * h);
            }
            for (int i = 0; i < 8 && rage > 0.05f; i++)
            {
                Vector3 p = MsRound(MathX.Tau * i / 8f + t * 2f, 15f, 2f);
                AbPut("flame", p, V3(p.x, p.y, 0f).normalized * rage, V3(-p.y, p.x, 0f).normalized * rage, V3(p.x * 0.012f, p.y * 0.012f, (0.7f + 0.5f * Mathf.Abs(Mathf.Sin(t * 9f + i * 1.7f))) * rage));
            }
            Vector3 ball = body.At(V3(15.8f, 6.2f, 3.6f + rage * 3f));
            for (int k = 0; k < 3; k++)  // the fireball: licked by three tongues
            {
                float a = t * 5f + k * MathX.Tau / 3f;
                Vector3 o = V3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                AbPut("flame", ball + o * 1.2f - V3(0f, 0f, 1.4f), o * 0.7f, V3(-o.y, o.x, 0f) * 0.7f, V3(o.x * 0.12f, o.y * 0.12f, 0.55f + 0.18f * Mathf.Sin(t * 17f + k * 2f)));
            }
            MsGlow(ball.x, ball.y, ball.z, 2.2f + fl, 2.2f + fl, 2.2f + fl, DemonEye); MsGlow(ball.x, ball.y, ball.z, 4.6f + fl, 4.6f + fl, 4.6f + fl, DemonFlame.WithAlpha(0.32f));
            return true;
        }

        /// The Fairy, her wand lifted as she heals (`m.Wind`).
        bool BmFairy(Minion m, float t)
        {
            if (!BmAb("Fairy"))
                return false;
            float heal = Mathf.Clamp01(m.Wind), flap = Mathf.Sin(t * 26f + m.Id), sway = Mathf.Sin(t * 2.4f + m.Id), z = 22f + 0.8f * Mathf.Sin(t * 3.1f + m.Id);
            var body = BmBone.Root.Turn(Vector3.zero, 0.08f - 0.10f * heal, 0.12f * sway, 0.05f * sway, V3(0f, 0f, z));
            for (int s = -1; s <= 1; s += 2)
            {
                AbVane("wingF", body, V3(-1.2f, 0.5f, 2.4f), s, 0.62f + flap * 0.34f, 0.30f);
                AbVane("wingH", body, V3(-1.2f, 0.5f, 1.6f), s, -0.10f + flap * 0.28f, 0.45f);
                Vector3 way = s > 0 ? V3(0.75f, 0.42f, -0.10f + 0.95f * heal + 0.06f * sway) : V3(0.35f, -0.62f, -0.62f + 0.5f * heal);
                var arm = BmBone.Along(body.At(V3(0.1f, s * 1.6f, 2.9f)), body.Way(way), Vector3.forward);
                BmHang("arm", arm);
                if (s > 0)
                    BmHang("wand", BmBone.Along(arm.At(V3(4.8f, 0f, 0f)), body.Way(V3(0.55f, 0.15f, 0.75f)), Vector3.right), 0.5f);
            }
            BmHang("body", body);
            MsGlow(0f, 0f, z, 8f + 3f * heal, 8f + 3f * heal, 8f + 3f * heal, FairyGlow.WithAlpha(0.10f + 0.14f * heal));
            return true;
        }

        // --- On the wing ------------------------------------------------------------------------------------------------

        bool BmButterfly(Minion m, float t)
        {
            if (!BmAb("Butterfly"))
                return false;
            float w = t * (20f + m.Id % 5) + m.Id * 1.3f, beat = Mathf.Sin(w);
            var body = BmBone.Root.Turn(Vector3.zero, -0.14f + 0.10f * Mathf.Cos(w), 0f, 0.10f * Mathf.Sin(t * 2.2f + m.Id), V3(0f, 0f, 20f - beat * 1.1f));
            BmHang("body", body);
            for (int s = -1; s <= 1; s += 2)
            {
                bmTint = WingOrange;
                AbVane("wingH", body, V3(0.6f, 0.7f, 0.6f), s, 0.40f + beat * 0.66f - 0.12f * Mathf.Cos(w), 0.10f);
                bmTint = WingColors[m.Id % WingColors.Length];
                AbVane("wingF", body, V3(2.6f, 0.7f, 0.9f), s, 0.45f + beat * 0.75f, 0f);
            }
            bmTint = Rgba.White;
            return true;
        }

        /// The Wyvern Staff's Wyvern: circling (`m.Wind` 0), breathing fire (1), diving on its prey (2).
        bool BmWyvern(Minion m, float t)
        {
            if (!BmAb("Wyvern"))
                return false;
            bool breathing = m.Wind == 1f;
            var mn = MnOf(m, t);  // (MinionMoves.cs: its states run into each other)
            float dive = KtSoft(mn.Dive), fire = KtSoft(mn.Breath) * (1f - dive), easy = (1f - dive) * (1f - fire), turn = Mathf.Clamp(mn.Turn / 3f, -1f, 1f);
            // rowing along, with a long glide now and then; hovering reared up as it breathes; wings shut as it drops
            float w = t * 11f + m.Id + 0.8f * Mathf.Sin(t * 0.9f + m.Id), glide = easy * KtSoft(Mathf.Sin(t * 0.8f + m.Id * 1.9f) * 3f - 1.2f), row = 1f - 0.85f * glide, flap = Mathf.Sin(w) * row, back = Mathf.Cos(w) * row;
            float z = Mathf.Lerp(30f - flap * (1.8f + 1.4f * fire), 16f, dive), kick = fire * Mathf.Sin(t * 27f);
            var body = BmBone.Root.Turn(Vector3.zero, dive * (0.10f + 0.75f * (1f - dive)) - 0.24f * fire + easy * (-0.04f + 0.05f * back), 0f, -0.42f * turn * (1f - 0.6f * fire), V3(-2f * fire + 0.5f * kick, 0f, z));
            BmHang("body", body);
            for (int i = 0; i <= 5; i++)
                abC[i] = body.At(V3(-12.6f - i * 10.4f, 0f, 0f)) + V3(0f, (1f - 0.7f * dive) * Mathf.Sin(t * 4.5f - i * 1.1f + m.Id) * i * 2f - turn * i * i * 1.1f, -i * 0.9f * (1f - dive) - fire * i * i * 0.35f);
            AbAlong("tail", 6, 58f, Vector3.forward);
            float seek = MnGlance(t, m.Id, 1.7f) * easy;
            Vector3 root = body.At(V3(13f, 0f, 2f)), way = V3(0.86f, 0.24f * seek + 0.22f * turn + 0.10f * fire * Mathf.Sin(t * 3.1f), 0.46f * easy + 0.10f * fire + 0.02f * kick).normalized;
            var neck = BmBone.Along(root, way, Vector3.forward);
            BmHang("neck", neck, 0f, 1f, 0.72f + 0.14f * fire + 0.10f * dive);
            var head = BmBone.Root.Turn(Vector3.zero, 0.14f * easy + 0.10f * fire + 0.02f * dive + 0.02f * kick, 0.42f * seek + 0.25f * turn + 0.10f * fire * Mathf.Sin(t * 3.1f + 0.5f), 0f, neck.At(V3(11.4f * (1f + 0.14f * fire), 0f, 0f)));
            BmHang("head", head);
            var jaw = head.Turn(Vector3.zero, 0.12f + 0.05f * Mathf.Sin(t * 2f + m.Id) + fire * (0.52f + 0.05f * Mathf.Sin(t * 31f)) + 0.4f * dive * (1f - dive) * 4f);
            jaw.O = head.At(V3(1.6f, 0f, -1.4f));
            BmHang("jaw", jaw);
            if (breathing)
                for (int k = 0; k < 2; k++)
                {
                    Vector3 mouth = head.At(V3(13f + k * 4f, 0f, -2.6f));
                    MsGlow(mouth.x, mouth.y, mouth.z, 5f - k * 1.4f, 3.4f - k, 3.4f - k, (k == 0 ? WyvFlame : WyvHot).WithAlpha(0.6f + 0.2f * Mathf.Sin(t * 40f + k)));
                }
            for (int s = -1; s <= 1; s += 2)
            {
                AbWing(body, V3(5f, 4.6f, 3f), s, 44f, Mathf.Lerp(0.20f + 0.10f * glide + (0.56f + 0.16f * fire) * flap, 0.16f + flap * 0.05f, dive), Mathf.Lerp(0.10f - 0.08f * flap - 0.12f * fire, 0.72f, dive),
                    Mathf.Lerp(0.44f * back, 0.10f, dive), Mathf.Lerp(0.06f + 0.26f * Mathf.Max(0f, back), 0.52f, dive));
                var leg = body.Turn(Vector3.zero, 0.06f * flap - 0.5f * dive - 0.35f * fire + 0.05f * s * Mathf.Sin(t * 5f));
                leg.O = body.At(V3(-5f, s * 4.4f, -2.6f));
                BmHang("leg", s > 0 ? leg : leg.Mirror());
            }
            return true;
        }

        bool BmBee(Minion m, float t)
        {
            if (!BmAb("Bee"))
                return false;
            var mn = MnOf(m, t);  // (MinionMoves.cs)
            MsBiteOf(BearViewOf(m, t), 1f, out float aim, out float sting);
            float beat = Mathf.Sin(t * 60f + m.Id);  // (nose down as it flies, its tail tucked under to sting)
            var body = MnTip(mn, 17f, 0.28f, 0.5f).Turn(Vector3.zero, 0.06f + 0.08f * Mathf.Sin(t * 4f + m.Id) - 0.5f * aim - 0.9f * sting, 0f, 0.10f * Mathf.Sin(t * 5f + m.Id * 1.7f), V3(2f * sting, 0f, 17f + Mathf.Sin(t * 6f + m.Id) * 1.2f + 2f * aim - 2f * sting));
            const float K = 0.62f;  // (its size, as drawn before)
            AbPut("body", body.O, body.X * K, body.Y * K, body.Z * K);
            for (int s = -1; s <= 1; s += 2)
            {
                AbVane("wingF", body, V3(2.4f, 1.4f, 3.6f), s, 0.52f + beat * 0.40f, 0.34f, K);
                AbVane("wingH", body, V3(0.4f, 1.4f, 3.4f), s, 0.34f + beat * 0.36f, 0.66f, K);
            }
            return true;
        }

        // --- Rooted and hewn --------------------------------------------------------------------------------------------

        /// The Treant: stooped and faded while its guard is broken.
        bool BmTreant(Minion m, float t)
        {
            if (!BmAb("Treant"))
                return false;
            bool dazed = m.Def.BlockRadius > 0f && m.GuardFrac <= 0f;
            float sway = dazed ? 0f : Mathf.Sin(t * 1.4f + m.Id), lag = dazed ? 0f : Mathf.Sin(t * 1.4f + m.Id - 0.7f);
            // your root goes out: it heaves both arms up and drives them down after it. Struck: its leaves shake. Coming up: arms out of the floor to the sky
            var mn = MnOf(m, t);  // (MinionMoves.cs)
            float s0 = dazed ? 9f : t - mn.Cue, raise = KtSoft(s0 / 0.09f) * (1f - KtSoft((s0 - 0.09f) / 0.08f)), slam = KtSoft((s0 - 0.09f) / 0.08f) * (1f - KtSoft((s0 - 0.24f) / 0.3f)), come = 1f - KtSoft(MnIn(mn, m, t));
            var q = PwLone ? default(TnPose) : TnPoseOf(m, t);  // the chain's moves and its own, planted or on its feet (TreantRodMoves.cs)
            raise = Mathf.Max(raise, q.Raise); slam = Mathf.Max(slam, q.Slam);
            float rattle = mn.Hit * Mathf.Sin(t * 52f), look = dazed ? 0f : MnGlance(t, m.Id, 3.1f);
            if (dazed)
                bmTint = new Rgba(0.6f, 0.6f, 0.6f);
            for (int k = 0; k < 7; k++)
            {
                float a = MathX.Tau * k / 7f + 0.3f + Mathf.Sin(t * 1.4f + k * 1.9f) * (dazed ? 0.02f : 0.07f);
                var root = BmBone.Along(MsRound(a, 9f, 7f), V3(Mathf.Cos(a), Mathf.Sin(a), 0f), Vector3.forward);
                root = TnFoot(q, k, root);
                BmHang("root", k % 2 == 0 ? root : root.Mirror());
            }
            float lean = (dazed ? 0.16f : 0f) + 0.012f * sway - 0.12f * raise + 0.20f * slam - 0.05f * mn.Hit + q.Lean;
            BmHang("trunkF", BmBone.Root.Turn(Vector3.zero, lean * 0.4f, 0.10f * look, 0.012f * sway + 0.01f * rattle));
            var top = BmBone.Root.Turn(V3(0f, 0f, 6f), lean, 0.08f * look, 0.030f * lag + 0.03f * rattle);
            for (int i = 0; i < 2; i++)
            {
                var crown = i == 0 ? top.Turn(V3(0f, 0f, 46f), 0.05f * rattle, 0.03f * sway) : top.Turn(V3(0f, 0f, 46f), lean * 0.5f - 0.05f * rattle, -0.04f * lag, 0.03f * lag, V3(0f, 0f, 2.5f * raise - 3f * slam));
                AbPut(i == 0 ? "crownA" : "crownB", crown.At(V3(0f, 0f, 3.5f)), crown.X * 0.9f, crown.Y * 0.9f, crown.Z * 0.9f);  // (a little smaller than modelled: what is behind it shows)
            }
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 hand = dazed ? V3(17f, s * 20f, 9f) : V3(20f + lag * s, s * 24f, 17f + sway * 2f * s);
                hand = Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(hand, V3(10f, s * 21f, 54f), Mathf.Max(raise, come)), V3(26f, s * 15f, 4f), slam), V3(17f, s * 13f, 34f), 0.5f * mn.Hit);
                hand = s > 0 ? Vector3.Lerp(hand, q.HR, q.WR) : Vector3.Lerp(hand, q.HL, q.WL);
                BmLimb("armU", "armL", 16.4f, 13f, V3(1f, s * 9f, 33f), hand, V3(-0.35f, s * 0.8f, 0.55f), out _);
            }
            bmTint = Rgba.White;
            return true;
        }

        /// The Stone Sentinel: a golem out of the Colossus's own quarry, its fists going up as its stomp gathers (`m.Wind`).
        bool BmStoneSentinel(Minion m, Enemy e)
        {
            if (!BmAb("StoneSentinel"))
                return false;
            MsWalk(e, out float swing, out float amt, out V2 mv);
            float up = Mathf.Sin(Mathf.Clamp01(m.Wind) * Mathf.PI * 0.5f), k = swing * amt * 7f * (1f - up);
            Vector3 h = Vector3.Lerp(V3(8f, 23f, 15f), V3(9f, 14f, 61f), up);
            bmHot = AbWhite.WithAlpha(0.45f * up);
            BmStoneBody(swing, amt, mv, h + V3(-k, 0f, 0f), V3(h.x + k, -h.y, h.z), up, 0f);
            bmHot = default(Rgba);
            return true;
        }
    }
}
