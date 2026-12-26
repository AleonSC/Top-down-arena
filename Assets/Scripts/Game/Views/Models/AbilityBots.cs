using UnityEngine;

namespace Arena
{
    /// What weapons and cards call in that is built or dug up, made in Blender (AbilityBlender.cs, whose switch they share; Tools/Blender/bots.py): the
    /// Engineer's Assault, Tank and Medic Bots, the Bumble Remote's bee, the Bone Colossus; a grave's headstone (the Lich's own too) and the hands
    /// clawing up out of it. On the clocks and at the sizes of the figures they stand in for (SculptedSummons.cs, SculptedMinions.cs, SculptedDeployables.cs).
    public partial class ArenaApp
    {
        // --- The Engineer's robots --------------------------------------------------------------------------------------

        /// A robot (MsBot): its feet on the ground it covers, its trunk leaning into the walk and kicked back by each shot (`Wind` under 2); past 2 it's
        /// being put together, from the feet up. An Alt on it: Overdrive's barrels glow, a ramming Tank Bot shuts its shields, a Medic Bot dashes low.
        bool BmBot(Minion m, Enemy e, float t)
        {
            int role = BotRole(m.Kind);
            if (!BmAb(role == 0 ? "TankBot" : role == 1 ? "MedicBot" : "AssaultBot"))
                return false;
            Rgba c = m.Def.Color, lit = c.Mix(Rgba.White, 0.3f);
            float build = m.Wind >= 2f ? MathX.Clamp01(m.Wind - 2f) : 1f, recoil = m.Wind < 2f ? m.Wind : 0f, wd = role == 0 ? 1.36f : role == 1 ? 0.92f : 1f, out1 = role == 0 ? 15.8f : role == 1 ? 11.4f : 11.8f, id = m.Id * 1.7f;
            bool hot = (m.Stacks & Game.NeBitOverdrive) != 0, ram = (m.Stacks & Game.NeBitRam) != 0, dash = (m.Stacks & Game.NeBitTriage) != 0;
            MsWalk(e, out float swing, out float amt, out V2 mv);
            float still = 1f - amt, b = Mathf.Abs(swing) * amt * 1.3f + 0.25f * still * Mathf.Sin(t * 2.2f + id), lean = (0.10f * amt + (ram ? 0.24f : dash ? 0.2f : 0f)) * Mathf.Max(0f, mv.X) - 0.08f * recoil, roll = 0.045f * swing * amt;
            var hips = BmBone.Root.Turn(V3(0f, 0f, 17f), lean * 0.4f, -0.08f * swing * amt * mv.X, roll, V3(0f, 0f, b));
            BmHang("hips", hips);
            for (int s = -1; s <= 1; s += 2)
            {
                float k = MsFoot(s, 8.4f, 4.2f, amt, out float up), far = mv.X * k, y = s * 6.4f * wd + mv.Y * k;
                Vector3 hip = hips.At(V3(0f, s * 5f * wd, 17f)), ankle = V3(far + (role == 2 ? 1f : 0.4f * s * still), y, 3.2f + up), bend = role == 2 ? V3(-1f, s * 0.15f, 0.1f) : V3(1f, s * 0.22f, 0f);
                AbLeg("thigh", "shin", "foot", 7.4f, 7.6f, hip, ankle, bend, 3.2f, up * 0.07f, s * 0.10f);
            }
            if (build < 0.35f)
                return true;
            float drop = 1f - MathX.Clamp01((build - 0.35f) / 0.25f), fit = 1f - MathX.Clamp01((build - 0.7f) / 0.2f);  // (the trunk let down onto its hips, then its arms and head into it)
            var body = hips.Turn(V3(0f, 0f, 19f), lean, 0.10f * swing * amt * mv.X + (role == 2 ? -0.04f : 0f), -roll * 0.6f, V3(-recoil * 0.9f, 0f, 9f * drop * drop));
            BmHang("body", body);
            float beat = role == 1 ? 0.5f + 0.5f * Mathf.Sin(t * 3f) : 0.5f + 0.5f * Mathf.Sin(t * 5f + m.Id);
            bmHot = c.Mix(Rgba.White, 0.2f + 0.35f * beat);
            BmHang("core", body, 0.5f);
            if (role == 1)
                BmHang("tanks", body, 0.3f);  // (they brighten as its ring heals)
            bmHot = default(Rgba);
            if (build < 0.7f)
                return true;
            // the head, looking about as it stands
            float look = still * (1f - recoil) * 0.22f * Mathf.Sin(t * 0.7f + id) * Mathf.Clamp01(1.4f * Mathf.Sin(t * 0.23f + id) + 0.4f);
            var head = body.Turn(V3(0.4f, 0f, 35f), 0.04f - lean * 0.7f + 0.06f * recoil, look, 0f, V3(0f, 0f, 8f * fit));
            BmHang("head", head);
            bmHot = EngCyan.Mix(Rgba.White, 0.1f);
            BmHang("visor", head, 0.5f);
            bmHot = lit;
            float whip = 0.10f * Mathf.Sin(t * 5f + id) * (0.4f + amt) + 0.25f * recoil - 0.15f * amt;
            if (role == 1)
                BmHang("mast", body.Turn(Vector3.zero, whip * 0.4f, 0.5f * Mathf.Sin(t * 0.9f + id), 0f, V3(-14.4f, 0f, 35.2f)), 0f, 1f + 0.07f * beat);
            else
                BmHang("mast", role == 0 ? head.Turn(Vector3.zero, whip, 0f, 0.1f, V3(-3.6f, -6.6f, 43.6f)) : body.Turn(Vector3.zero, whip, 0f, 0.2f, V3(-8.4f, -4.6f, 34f)));
            bmHot = default(Rgba);
            for (int s = -1; s <= 1; s += 2)
            {
                var pad = body.Turn(Vector3.zero, 0f, 0f, -s * (0.05f + 0.05f * recoil), V3(0f, s * (out1 + 5f * fit), 31f));
                BmHang("pad", s > 0 ? pad : pad.Mirror(), 0.4f);
            }
            if (role == 0)
                BotShields(body, out1 + 5f * fit, recoil, ram, hot, swing * amt, c, t);
            else
                BotGun(body, role, out1 + 5f * fit, recoil, hot, fit, swing * amt, c, t);
            return true;
        }

        /// The Tank Bot's two shields, one on each forearm: each jolts as its port fires; shut together ahead of it as it rams.
        void BotShields(BmBone body, float sh, float recoil, bool ram, bool hot, float st, Rgba c, float t)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                float idle = 0.5f * Mathf.Sin(t * 2.2f + s);
                Vector3 at = body.At(ram ? V3(19f + 0.6f * Mathf.Sin(t * 40f + s), s * 7.6f, 23f) : V3(19.4f - recoil * 4.4f + s * st * 1.4f, s * 14.4f, 23.4f + idle));
                var plate = BmBone.Root.Turn(Vector3.zero, ram ? 0.16f : -0.05f, ram ? s * 0.2f : -s * 0.22f, 0f, at);
                Vector3 hand = plate.At(V3(-4.6f, 0f, -0.9f));
                AbArm(body.At(V3(0f, s * sh, 31f)), hand, V3(-0.5f, s * 0.9f, -0.7f), plate.Z, s);
                BmHang("shield", plate, 0.6f);
                Vector3 port = plate.At(V3(6.6f, 0f, 7.1f));
                Rgba fire = (hot ? Game.OdHeat : c).Mix(Rgba.White, 0.35f + 0.3f * recoil);
                MsGlow(port.x, port.y, port.z, 0.5f + 2.6f * recoil, 0.9f + 1.5f * recoil, 0.9f + 1.5f * recoil, fire);
            }
        }

        /// The gun in both hands: the Assault Bot's three barrels go round with each shot, the Medic Bot's emitter runs off a lit vial.
        void BotGun(BmBone body, int role, float sh, float recoil, bool hot, float fit, float st, Rgba c, float t)
        {
            var gun = body.Turn(Vector3.zero, -0.02f - 0.07f * recoil, role == 2 ? -0.05f : -0.08f, 0f, V3(15.4f - recoil * 4f - 5f * fit, 4.6f, 24f + 0.4f * st));
            BmHang("gun", gun, 0.4f);
            if (role == 2)
            {
                bmTint = hot ? new Rgba(1.5f, 0.75f, 0.55f) : Rgba.White;
                BmHang("spin", gun.Turn(Vector3.zero, 0f, 0f, recoil * recoil * 2f * MathX.Tau / 3f, V3(0f, 0f, 0.6f)), 0.4f);
                bmTint = Rgba.White;
                // the belt that feeds it, from the drum on its back round under its arm; each shot gives it a tug
                abC[0] = body.At(V3(-9.4f, 7f, 25.4f)); abC[1] = body.At(V3(-2f, 11.2f, 21.4f + recoil)); abC[2] = body.At(V3(6f, 11f, 20f + 1.6f * recoil + 0.4f * st)); abC[3] = gun.At(V3(-2.6f, 3.4f, 0f));
                AbAlong("belt", 4, 26f, V3(0f, 0.7f, 0.7f));
            }
            else
            {
                bmHot = c.Mix(Rgba.White, 0.25f + 0.25f * Mathf.Sin(t * 3f));
                BmHang("vial", gun, 0.4f);
            }
            bmHot = default(Rgba);
            Vector3 way = gun.Z;
            AbArm(body.At(V3(0f, sh, 31f)), gun.At(V3(-5.2f, 0f, -3.4f)), V3(-0.6f, 0.9f, -0.5f), way, 1f);
            AbArm(body.At(V3(0f, -sh, 31f)), gun.At(V3(4.4f, -3.6f, -1.6f)), V3(-0.3f, -0.8f, -0.8f), way, -1f);
            Vector3 end = gun.At(V3(16.4f, 0f, 0.6f));
            Rgba fire = (hot ? Game.OdHeat : c).Mix(Rgba.White, 0.35f + 0.35f * recoil);
            MsGlow(end.x, end.y, end.z, 0.7f + 2.8f * recoil, 1.2f + 1.7f * recoil, 1.2f + 1.7f * recoil, fire);
        }

        /// A robot's arm from its shoulder to a hand closed round a grip that runs along `rod`.
        void AbArm(Vector3 from, Vector3 to, Vector3 bend, Vector3 rod, float s)
        {
            Vector3 at = BmLimb("armU", "armL", 9f, 9.6f, from, to, bend, out Vector3 end), x = (end - rod * Vector3.Dot(end, rod)).normalized;
            BmHang("hand", new BmBone { O = at, X = x, Y = rod * s, Z = Vector3.Cross(x, rod * s) });
        }

        // --- The Bumble Remote's bee ------------------------------------------------------------------------------------

        /// The robot bee (MsBumbler): it hangs in the air on beating wings, its tail swaying; held on something its feelers flash and its gun is lit,
        /// diving it drops its nose, wings swept back, legs tucked up and stinger straight behind.
        bool BmBumbleBot(Minion m, float t)
        {
            if (!BmAb("BumbleBot"))
                return false;
            float dive = m.Wind == 2f ? 1f : 0f, held = m.Wind == 1f ? 1f : 0f, id = m.Id, z = 26f - 8f * dive + Mathf.Sin(t * 5f + id) * 2.5f * (1f - dive), w = t * (held > 0f ? 70f : 48f) + id, beat = Mathf.Sin(w);
            float sway = Mathf.Sin(t * 2.3f + id) * (1f - dive), rise = Mathf.Cos(t * 5f + id) * (1f - dive);
            var body = BmBone.Root.Turn(Vector3.zero, dive * 0.42f - 0.06f * rise - 0.05f * (1f - dive), 0.05f * sway, 0.09f * sway, V3(0f, 0f, z));
            BmHang("thorax", body);
            bmHot = EngCyan;
            AbBent("belly", body.Turn(V3(-2f, 0f, 0.6f), 0f, -0.10f * sway), -0.30f * (1f - dive) + 0.10f * dive + 0.10f * rise, -3f, 0.6f);
            bmHot = EngCyan.Mix(Rgba.White, 0.25f + 0.25f * beat);
            BmHang("core", body, 0.5f);
            var head = body.Turn(V3(8.8f, 0f, 0.8f), -0.28f * dive + 0.05f * rise, 0.16f * sway * (1f - held), 0f);
            head.O = head.At(V3(8.8f, 0f, 0.8f));
            BmHang("head", head);
            bmHot = EngCyan.Mix(Rgba.White, 0.05f + 0.25f * held);
            BmHang("eyes", head, 0.5f);
            // the gun under its chin, kicking about a little while it's held on its mark
            var gun = body.Turn(Vector3.zero, -dive * 0.2f, 0f, 0f, V3(5.4f - 0.5f * held * Mathf.Abs(Mathf.Sin(t * 20f)), 0f, -8.2f));
            BmHang("gun", gun);
            Vector3 end = gun.At(V3(11.6f, 0f, 0f));
            MsGlow(end.x, end.y, end.z, 1.2f + 1.8f * held, 1.3f + 1.2f * held, 1.3f + 1.2f * held, EngCyan.Mix(Rgba.White, 0.5f * held));
            bool blink = held > 0f && Mathf.Sin(t * 20f) > 0f;
            for (int s = -1; s <= 1; s += 2)
            {
                var feel = BmBone.Along(head.At(V3(8f, s * 2.8f, 7f)), head.Way(V3(0.72f - 1.5f * dive, s * (0.42f + 0.04f * Mathf.Sin(t * 7f + s)), 0.62f + 0.06f * rise)), head.Way(V3(-0.6f, 0f, 0.8f)));
                BmHang("feeler", feel);
                bmHot = blink ? Rgba.White : BumShine;
                BmHang("tip", feel, 0f, blink ? 1.25f : 1f);
                bmHot = EngCyan.Mix(Rgba.White, 0.15f);
                for (int i = 0; i < 2; i++)
                {
                    // the hind wing a little behind the fore one's beat; swept back and low as it dives
                    float up = 0.42f + (i == 0 ? beat : Mathf.Sin(w - 0.7f)) * 0.42f * (1f - 0.55f * dive) - i * 0.14f - 0.10f * dive, sweep = 0.05f + i * 0.5f + 0.75f * dive;
                    AbWingAxes(body, s, up, sweep, out Vector3 x, out Vector3 y, out Vector3 n);
                    float twist = 0.45f * Mathf.Cos(w - i * 0.7f) * (1f - 0.5f * dive);
                    AbPut(i == 0 ? "wing" : "hind", body.At(V3(1.6f - i * 3.4f, s * 6f, 6.6f - i * 0.4f)), x, y * Mathf.Cos(twist) - n * Mathf.Sin(twist), n * Mathf.Cos(twist) + y * Mathf.Sin(twist), 0f, 0f, 0f, 1f, 0.4f);
                }
                for (int i = 0; i < 3; i++)
                {
                    float hang = 0.7f * Mathf.Sin(t * 3f + i * 1.3f + s + id) + rise;
                    Vector3 hip = body.At(V3(6f - i * 3.2f, s * 4.6f, -4.6f)), toe = body.At(Vector3.Lerp(V3(6.4f - i * 5.6f + 0.4f * hang, s * (9.4f + 0.3f * hang), -14f - 0.5f * hang), V3(-2f - i * 4.6f, s * 7.6f, -8.8f), dive));
                    BmLimb("legU", "legL", 6.4f, 7.4f, hip, toe, body.Way(V3(-0.1f - 0.9f * dive, s, 0.9f - dive)), out _);
                }
            }
            bmHot = default(Rgba);
            return true;
        }

        // --- The Bone Colossus ------------------------------------------------------------------------------------------

        /// The Bone Colossus (MsBoneColossus): it rolls from foot to foot, knuckles low; `Wind` past 0 its right fist is hauled up over its head, then
        /// brought down in front of it with its whole back behind it. The soul in its ribs swells with the blow.
        bool BmBoneColossus(Minion m, float t)
        {
            if (!BmAb("BoneColossus"))
                return false;
            const float windFrac = Game.ColossusWind / (Game.ColossusWind + Game.ColossusFollow);
            var v = SkelViewOf(m, t);
            float st = Mathf.Sin(v.Phase * 0.7f), run = v.Run, w = m.Wind, id = m.Id, b = Mathf.Abs(st) * run * 1.6f, breath = Mathf.Sin(t * 1.6f + id), lift = 0f, slam = 0f;
            if (w > 0f)
            {
                lift = w < windFrac ? ClubEase(w / windFrac) : 0f;
                slam = w < windFrac ? 0f : ClubEase(Mathf.Clamp01((w - windFrac) / 0.12f)) * (1f - ClubEase(Mathf.Clamp01((w - 0.86f) / 0.14f)));
            }
            var pelvis = BmBone.Root.Turn(V3(-8f, 0f, 22f), 0.05f * run + 0.14f * slam - 0.06f * lift, -0.10f * st * run, 0.05f * st * run, V3(2f * slam - 1f * lift, 0f, b - 2.4f * slam));
            BmHang("pelvis", pelvis);
            AbBent("rags", pelvis, 0.10f * Mathf.Sin(t * 2.1f + id) + 0.16f * st * run, -7f, 25f);
            for (int s = -1; s <= 1; s += 2)
            {
                float k = st * s * 7f * run;
                AbLeg("thigh", "shin", "foot", 11f, 10.4f, pelvis.At(V3(-8f, s * 7.4f, 22f)), V3(-3f + k + 2f * s * lift, s * 10f, 3.4f + Mathf.Max(0f, k) * 0.45f), V3(1f, s * 0.35f, 0.1f), 3.4f, Mathf.Max(0f, k) * 0.05f, s * 0.16f);
            }
            float sway = Mathf.Sin(t * 2.6f + id);
            abC[0] = pelvis.At(V3(-11f, 0f, 22.4f)); abC[1] = abC[0] + V3(-9f, sway * 1.2f, -5f); abC[2] = abC[0] + V3(-17f, sway * 3f, -8.6f); abC[3] = abC[0] + V3(-24f, sway * 5.4f, -10.6f);
            AbAlong("tail", 4, 27f, Vector3.forward);
            // the trunk: bowed over its fists, wound back and to the right, then thrown down after the blow
            var chest = pelvis.Turn(V3(-8f, 0f, 27f), 0.02f * breath + 0.05f * run - 0.20f * lift + 0.44f * slam, 0.10f * st * run - 0.30f * lift + 0.26f * slam, -0.06f * st * run - 0.10f * lift, V3(0f, 0f, 0.3f * breath));
            BmHang("chest", chest);
            float pulse = Mathf.Sin(t * 5f);
            BmHang("soul", BmBone.Root.Turn(Vector3.zero, 0.10f * pulse, t * 1.4f, 0f, chest.At(V3(1.6f, 0f, 41f))), 0f, 1f + 0.10f * pulse + 0.22f * lift);
            var head = chest.Turn(Vector3.zero, 0.14f - 0.10f * lift - 0.42f * slam + 0.02f * breath, 0.10f * Mathf.Sin(t * 0.8f + id) * (1f - lift) * (1f - slam) + 0.18f * lift - 0.2f * slam, 0.04f * st * run, V3(9f, 0f, 60f));
            BmHang("head", head);
            BmHang("jaw", head.Turn(Vector3.zero, 0.06f + 0.03f * breath + 0.30f * lift + 0.45f * slam, 0f, 0f, V3(-1.76f, 0f, -4.2f)));
            for (int s = -1; s <= 1; s += 2)
            {
                float up = s > 0 ? lift : 0f, down = s > 0 ? slam : 0f;
                var pad = chest.Turn(Vector3.zero, 0.12f - 0.5f * up, s * 0.42f, -s * (0.16f - 0.3f * up), V3(0.6f - 1f * up, s * 18.4f, 55.4f + 1.4f * up));
                BmHang("pad", s > 0 ? pad : pad.Mirror());
                // where the fist is, and which way the forearm brings it there
                Vector3 h = Vector3.Lerp(Vector3.Lerp(V3(15f + s * st * 3f * run, s * 21f, 17f + b + 0.6f * breath), V3(2f, 22f, 86f), up), V3(35f, 15f, 6.6f), down), sh = chest.At(V3(0f, s * 17f, 52f));
                Vector3 bend = Vector3.Lerp(Vector3.Lerp(V3(-0.7f, s * 1f, 0.1f), V3(-0.3f, s * 1f, -0.3f), up), V3(-0.5f, s * 0.9f, 0.4f), down), aim = Vector3.Lerp(Vector3.Lerp(V3(0.25f, -s * 0.12f, -1f), V3(0.6f, -s * 0.3f, 0.75f), up), V3(0.62f, 0f, -0.8f), down).normalized;
                Vector3 wrist = BmLimb("armU", "armL", 19f, 20f, sh, h - aim * 5f, bend, out _);
                var fist = BmBone.Along(wrist, aim, Vector3.Lerp(V3(1f, s * 0.25f, 0.3f), V3(-0.4f, 0f, 1f), up));
                BmHang("fist", s > 0 ? fist : fist.Mirror());
                if (s < 0)
                    BmHang("chain", BmBone.Along(wrist + V3(-1.6f, -3.6f, 1.4f), V3(-0.12f - 0.35f * st * run, -0.12f + 0.14f * Mathf.Sin(t * 1.9f + id), -1f), Vector3.right));
            }
            return true;
        }

        // --- A grave ----------------------------------------------------------------------------------------------------

        /// A headstone (MsHeadstone): it comes up through its plinth as the grave rises, tipped by `lean`; what's cut in it burns with `heat`.
        void AbHeadstone(float lean, Rgba glow, float heat, float rise)
        {
            BmHang("plinth", BmBone.Root.Turn(Vector3.zero, 0f, 0f, 0f, V3(0f, 0f, -7f * (1f - rise))));
            var slab = BmBone.Root.Turn(Vector3.zero, 0f, 0f, lean, V3(0f, 0f, -50f * (1f - rise)));
            BmHang("slab", slab);
            bmHot = LSocket.Mix(glow, 0.15f + 0.85f * heat);
            BmHang("rune", slab);
            bmHot = default(Rgba);
        }

        /// The Lich's own graves' heap of earth (DrawGrave, LichBodyLook.cs), its cracks lit as they stir.
        void AbGraveMound(int id, V2 at, Rgba glow, float heat)
        {
            if (!MsThingBegin(id, at, MathX.Pi / 2f, 1.3f, glow.Mix(LStoneHi, 0.4f), 20f, (int)(heat * 12f)))
                return;
            if (BmAb("GraveHands"))
            {
                BmHang("mound", BmBone.Root);
                bmHot = LSocket.Mix(glow, 0.25f + 0.75f * heat);
                BmHang("veins", BmBone.Root, 0.4f);
                bmHot = default(Rgba);
            }
            MsThingEnd();
        }

        /// The hands out of a grave (MsGraveHands): each works its way up as `reach` grows, swaying, its fingers clawing at the air in turn.
        void AbGraveHands(float pulse, float reach, float t)
        {
            BmHang("mound", BmBone.Root);
            bmHot = SoulCol.Mix(LSocket, 0.45f * (1f - pulse));
            BmHang("veins", BmBone.Root, 0.4f);
            bmHot = default(Rgba);
            for (int s = -1; s <= 1; s += 2)
            {
                float w = t * 2.6f + s * 1.3f, claw = 0.5f + 0.5f * Mathf.Sin(w), up = 1.4f + 6f * reach + 0.8f * Mathf.Sin(w + 0.8f);
                var hand = BmBone.Along(V3(3f, s * 7f, up), V3(0.16f + 0.12f * Mathf.Sin(t * 1.7f + s), s * 0.16f + 0.14f * Mathf.Sin(t * 1.3f + s * 2f), 1f), V3(-1f, s * -0.35f, 0.3f));
                if (s < 0)
                    hand = hand.Mirror();
                BmHang("hand", hand);
                AbBent("fingers", hand, -0.25f + 0.80f * claw, 3.8f, 0.4f);
            }
        }
    }
}
