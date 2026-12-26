using UnityEngine;

namespace Arena
{
    /// The Soldier's and the Engineer's machines, made in Blender (AbilityBlender.cs, whose switch they share; Tools/Blender/engines.py), each called by its
    /// own look in place of its flat drawing or of the figure built in code: the Deployable Turret and the Turret card's sentry, the Attack Helicopter, the
    /// Airstrike's jet and bombs, Rocket Drop's pod, the Supply and Armor Drop's crates under their chutes, the Deployable Cover, the Claymore, A Literal
    /// Tank, the Juggernaut Suit's plates, the pylons, a Vector Wall's blocks, the storm rod, the vest's gadgets and medkits, the Field Hospital's shrine.
    /// (A kit figure's y runs to its left: an arena angle `a` is a turn of face - a here, and a look's `side` of +8 is y -8.)
    public partial class ArenaApp
    {
        const int EngineThings = 54000000;  // (their ids for MsThingBegin, where a look has no zone's)
        int engineCopies;

        int EngineId() => EngineThings + (++engineCopies & 0xfff);

        static Vector3 AbRound(float a, float r, float z) => new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, z);

        /// How far a thing that falls open is, `u` of its time gone: faster and faster, then a small bounce.
        static float AbSwing(float u)
        {
            u = Mathf.Clamp01(u);
            return u < 0.7f ? u * u / 0.49f : 1f - 0.07f * Mathf.Sin((u - 0.7f) / 0.3f * MathX.Pi);
        }

        // --- The Deployable Turret --------------------------------------------------------------------------------------

        /// The whole of it in the 3D view: the drop crate, then its sides falling flat, four outriggers folding out, the twin guns on your aim.
        void AbDeployTurret(DtVis v, float t)
        {
            V2 c = v.Z.Pos;
            float end = v.FireEnd, age = v.Age;
            if (age < Game.DtLand)
            {
                float q = age / Game.DtLand;
                Circle(c, 22f + 26f * q, new Rgba(0f, 0f, 0f, 0.25f + 0.35f * q), 18);
                Arc(c, 46f * (1.3f - q * 0.3f), 2f, DtGold.WithAlpha(0.4f + 0.4f * Mathf.Sin(age * 40f)), 28);
                if (MsThingBegin(v.Z.Id, c, 0f, 1f, DtGold, 60f, FormPose(t), 1f, 0f, (1f - q * q) * 200f))
                {
                    if (BmAb("DeployTurret"))
                    {
                        var box = BmBone.Root.Turn(V3(0f, 0f, 14f), 0.10f * Mathf.Sin(age * 14f), (1f - q) * 0.9f);
                        BmHang("crate", box);
                        for (int i = 0; i < 4; i++)
                            BmHang("wall", BmBone.Along(box.At(AbRound(i * MathX.Pi / 2f, 22f, 0.6f)), box.Way(AbRound(i * MathX.Pi / 2f, 1f, 0f)), box.Z));
                    }
                    MsThingEnd();
                }
                return;
            }
            float u = Mathf.Clamp01((age - Game.DtLand) / (Game.DtDeploy - Game.DtLand)), shake = age >= end ? 2.5f : 0f;
            if (shake > 0f)
                c += new V2(Rnd(-shake, shake), Rnd(-shake, shake));
            V2 f = V2.FromAngle(v.Aim), s = f.Orthogonal();
            bool low = age >= Game.DtDeploy && age < end && end - age < 3f && Mathf.Sin(t * 22f) > 0f;
            Rgba ink = low ? DtDanger : DtGold;
            Circle(c, 44f, new Rgba(0f, 0f, 0f, 0.35f), 18);
            if (Juicy && v.Flash > 0f)  // the light the barrels throw on the floor
                FanGradient(c + f * 90f, 230f + v.Spool * 140f, new Rgba(1f, 0.74f, 0.35f, 0.3f * v.Flash / 0.07f), new Rgba(1f, 0.47f, 0.12f, 0f), 20);
            if (age >= Game.DtDeploy)
            {
                float frac = Mathf.Clamp01((end - age) / (end - Game.DtDeploy));
                Arc(c, 58f, 4f, new Rgba(1f, 1f, 1f, 0.08f), 40);
                if (frac > 0f)
                    Arc(c, 58f, 4f, ink, 40, -MathX.Pi * 0.5f, MathX.Tau * frac);
            }
            if (MsThingBegin(v.Z.Id, c, 0f, 1f, DtGold, 60f, FormPose(t), 1f, 0.45f * v.HitT / 0.12f))
            {
                if (BmAb("DeployTurret"))
                    BmDeployTurret(v, u, ink);
                MsThingEnd();
            }
            if (v.Flash > 0f || Juicy && v.Heat > 0.35f)
            {
                float hk = Mathf.Max(0f, (v.Heat - 0.35f) * 0.5f), fl = v.Flash / 0.07f;
                V2 tip = HeliPt(c, f, s, 1f, 54f - v.Rec[v.Side] * 6f, v.Side == 0 ? -8f : 8f);
                EfBegin(c + f * 48f, 25f);
                if (hk > 0f)
                    GlowDisc(c + f * 48f, 22f, DtOrange, 0.35f * hk);
                if (fl > 0f)
                {
                    GlowDisc(tip, 40f, new Rgba(1f, 0.6f, 0.2f), 0.6f * fl);
                    EfBar(EfV(tip, 25f), EfV(tip + f * (50f + 40f * v.Spool), 25f), 9f * fl, 1f, DtWhiteHot.WithAlpha(0.9f * fl), DtGold.WithAlpha(0f));
                }
                EfEnd();
                PvFloor();
            }
            if (!v.Out)
            {
                MsThingBars(c, 14f);
                DrawTurretHealth(v, c, age);
                PvFloor();
            }
        }

        void BmDeployTurret(DtVis v, float u, Rgba ink)
        {
            for (int i = 0; i < 4; i++)
            {
                BmHang("wall", BmBone.Along(AbRound(i * MathX.Pi / 2f, 22f, 2.1f), AbRound(i * MathX.Pi / 2f, 1f, 0f), Vector3.forward).Turn(Vector3.zero, MathX.Pi / 2f * AbSwing(u * 1.5f)));
                BmHang("leg", BmBone.Along(AbRound((i + 0.5f) * MathX.Pi / 2f, 17f, 8.6f), AbRound((i + 0.5f) * MathX.Pi / 2f, 1f, 0f), Vector3.forward).Turn(Vector3.zero, -1.45f * (1f - AbSwing(u * 1.2f - 0.1f))));
            }
            BmHang("base", BmBone.Root);
            bmHot = ink;
            BmHang("ring", BmBone.Root);
            float up = Mathf.Clamp01(u * 1.4f - 0.4f), k = Mathf.Lerp(0.6f, 1f, up);
            var gun = BmBone.Root.Turn(Vector3.zero, 0f, -v.Aim, 0f, V3(0f, 0f, -9f * (1f - up)));
            bmHot = default(Rgba);
            BmHang("gun", gun, 0f, k);
            Rgba hot = DtDark.Mix(DtHeat(v.Heat), Mathf.Clamp01(v.Heat * 3f));
            for (int g = 0; g < 2; g++)
            {
                var b = gun;
                b.O = gun.At(V3(9f - v.Rec[g] * 7f, g == 0 ? 8f : -8f, 25f) * k);
                BmHang("barrel", b, 0f, k);
                bmHot = hot;
                BmHang("heat", b, 0f, k);
                bmHot = default(Rgba);
                if (g == v.Side && v.Flash > 0f)
                {
                    b.O = b.At(V3(44f, 0f, 0f));
                    BmHang("flash", b.Turn(Vector3.zero, 0f, 0f, v.Flash * 90f), 2f, 0.6f + 1.1f * v.Flash / 0.07f);
                }
            }
        }

        // --- The Turret card's sentry -----------------------------------------------------------------------------------

        bool BmSentry(Minion m)
        {
            if (!BmAb("Sentry"))
                return false;
            if (msGunOpen <= 0f)
            {
                BmHang("ball", BmBone.Root);
                return true;
            }
            float o = Mathf.Clamp01(msGunOpen), top = 12f + 9f * o, back = msGunAng - m.Id * 1.9f, s = msGunHead;
            for (int k = 0; k < 3; k++)
            {
                float a = back + k * 2.094f;
                AbLeg("legU", "legL", "foot", 9.6f, 19.2f, AbRound(a, 6.8f, top - 4.4f), AbRound(a, 8f + 12f * o, 1.8f), AbRound(a, 0.7f, 0.8f), 1.8f, 0f, a);
            }
            var hub = BmBone.Root.Turn(Vector3.zero, 0f, back);
            hub.O = V3(0f, 0f, top);
            BmHang("base", hub);
            var head = BmBone.Root.Turn(Vector3.zero, -0.05f * msGunKick);
            head.O = V3(-0.25f * msGunKick, 0f, top + 6.2f * s);
            BmHang("head", head, 0f, s);
            Rgba eye = msGunWarn ? (msGunBlink ? SnAmber : SnAmber.Darkened(0.5f)) : Game.SentryColor;
            bmHot = eye.Mix(SnSteel0, 1f - msGunEye);
            BmHang("eye", head, 0f, s);
            bmHot = default(Rgba);
            for (int b = 0; b < 2; b++)
            {
                var gun = head;
                gun.O = head.At(V3(4.6f - (b == msGunBarrel ? msGunKick : 0f), b == 0 ? 4.4f : -4.4f, -2.4f) * s);
                BmHang("barrel", gun, 0f, s);
                if (b != msGunBarrel || msGunShot >= 0.07f)
                    continue;
                gun.O = gun.At(V3(17f, 0f, 0f) * s);
                BmHang("flash", gun, 2f, (0.5f + 0.8f * (1f - msGunShot / 0.07f)) * s);
            }
            return true;
        }

        // --- Walls and rods --------------------------------------------------------------------------------------------

        bool BmVectorBlock(Minion m)
        {
            if (!BmAb("VectorBlock"))
                return false;
            float left = Mathf.Clamp01(m.GuardFrac);
            bmTint = Rgba.White.Mix(new Rgba(0.55f, 0.58f, 0.62f), 1f - left);
            BmHang("body", BmBone.Root);
            bmHot = EngInk.Mix(EngPlate, 0.45f * (1f - left));
            BmHang("ink", BmBone.Root);
            return true;
        }

        /// The rod's body stands still; its light breathes, and sparks jump from its prongs. After its MsThingBegin.
        void AbStormRod(Zone z, float t)
        {
            BmHang("body", BmBone.Root);
            var orb = BmBone.Root;
            orb.O = V3(0f, 0f, 37.4f + 0.6f * Mathf.Sin(t * 2.2f + z.Id));
            BmHang("orb", orb, 0f, 0.92f + 0.12f * Mathf.Sin(t * 9f + z.Id));
            for (int i = 0; i < 3; i++)
            {
                float k = Mathf.Repeat(t * 3.1f + i * 0.37f + z.Id * 0.21f, 1f);
                if (k > 0.4f)
                    continue;
                float a = Mathf.Floor(t * 3.1f + i * 0.37f) * 2.3f + i * 2.094f;
                Vector3 from = AbRound(i * 2.094f, 4.2f, 41.5f), to = k < 0.2f ? orb.O : AbRound(a, 5f, 26f - 5f * (i % 3));
                BmHang("arc", BmBone.Along(from, to - from, AbRound(a, 1f, 0.2f)), 1f, (to - from).magnitude);
            }
        }

        void AbClaymore(bool lit, bool spare)
        {
            BmHang("body", BmBone.Root);
            bmHot = lit ? ClayRed : ClayRed.Darkened(0.65f);
            BmHang("lamp", BmBone.Root);
            bmHot = spare ? ClayGold : ClayLeg;
            BmHang("spare", BmBone.Root);
        }

        // --- Deployable Cover ------------------------------------------------------------------------------------------

        /// Four steel panels between two posts, a wing back from each: panel by panel shot to pieces as it takes damage. After its MsThingBegin.
        void AbCover(Zone z, float wall, float arm, float dmg, float led)
        {
            float half = Game.CoverHalf * Mathf.Min(1.05f, wall), w = half / 4f, wide = w / (Game.CoverHalf / 4f), back = Mathf.Clamp01(arm);
            int first = z.Id & 3, cracks = Mathf.FloorToInt(dmg * 7f);
            for (int i = 0; i < 4; i++)
            {
                int k = (i * 3 + first) & 3;  // (which panel goes first: its own to each cover)
                bool bent = dmg > 0.30f + 0.18f * k;
                Vector3 at = V3(0f, -half + w * (2 * i + 1), 0f);
                AbPut(bent ? "bent" : "panel", at, Vector3.right, Vector3.up * wide, Vector3.forward);
                if (!bent && cracks > k)
                    AbPut("crack", at, Vector3.right, Vector3.up * ((i + first) % 2 == 0 ? wide : -wide), Vector3.forward);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                float y = s * (Game.CoverHalf - Game.CoverArmW * 0.5f) * Mathf.Min(1f, wall);
                var post = BmBone.Root;
                post.O = V3(-1f, y + s * 4.6f * Mathf.Min(1f, wall), 0f);
                BmHang("post", post);
                if (back < 0.06f)
                    continue;
                post.O = V3(-4f, y, 0f);
                BmHang("arm", post, 0f, 1f, back * (Game.CoverArm - 4f) / 31f);
                if (back > 0.6f)
                {
                    post.O = V3(0f, s * half * 0.42f, 0f);
                    BmHang("strut", post, 0f, 1f, back);
                }
            }
            if (led <= 0f)
                return;
            bmHot = CoverLed.Mix(CoverSide, 1f - led);
            BmHang("led", BmBone.Root);
        }

        // --- What falls from the sky -----------------------------------------------------------------------------------

        /// A drop's crate: `z0` px up under its chute, or landed, its sides falling flat with their share of the lid folded in on them (`open`).
        void AbCrate(string name, Zone z, float z0, float open, float alpha, Rgba edge, float t)
        {
            if (!MsThingBegin(z.Id, z.Pos, 0f, 1f, edge, 70f, FormPose(t), alpha, 0f, z0))
                return;
            if (BmAb(name))
            {
                bool big = name == "ArmorCrate", falling = z0 > 0.5f;
                float w = big ? 26f : 22f, h = big ? 22f : 18f, tall = big ? 26f : 24f, sway = falling ? 0.09f * Mathf.Sin(t * 3.4f) : 0f;
                var box = BmBone.Root.Turn(V3(0f, 0f, 90f), sway, 0f, falling ? 0.07f * Mathf.Sin(t * 2.7f + 1f) : 0f);
                BmHang("floor", box);
                float fall = MathX.Pi / 2f * AbSwing(open * 1.25f), fold = MathX.Pi / 2f * AbSwing(open * 1.6f - 0.6f);
                for (int i = 0; i < 4; i++)
                {
                    bool along = i % 2 == 0;
                    Vector3 way = AbRound(i * MathX.Pi / 2f, 1f, 0f);
                    way = V3(Mathf.Round(way.x), Mathf.Round(way.y), 0f);
                    var side = BmBone.Along(box.At(way * (along ? w : h) + V3(0f, 0f, 1.6f * open)), box.Way(way), box.Z).Turn(Vector3.zero, fall);
                    BmHang(along ? "sideX" : "sideY", side);
                    var lid = side.Turn(Vector3.zero, -fold);  // (folds in to lie on the fallen side's inner face)
                    lid.O = side.At(V3(-1.9f * open, 0f, tall));
                    BmHang(along ? "lidX" : "lidY", lid);
                }
                if (falling)
                    BmHang("chute", box.Turn(V3(0f, 0f, tall), sway * 0.6f, 0f, 0f));
            }
            MsThingEnd();
        }

        /// An Armor Drop's vest, waiting to be put on: standing, turning.
        void AbVest(Orb o, float t)
        {
            float bob = fxReduced ? 0f : 2f + Mathf.Sin(t * 3f + o.Id) * 2f;
            if (!MsThingBegin(EngineThings + 100000 + (o.Id & 0xffff), o.Disp, t * 0.9f + o.Id, 1f, VestSteel, 30f, FormPose(t), 1f, 0f, bob))
                return;
            if (BmAb("ArmorCrate"))
                BmHang("vest", BmBone.Root);
            MsThingEnd();
        }

        /// Rocket Drop's pod coming in (`q` 0-1 of its fall): shut, slanting down out of its own fire.
        void AbRocketPodFalls(Zone z, float q, float t)
        {
            V2 at = z.Pos + new V2(RdFall.X * (1f - q), 0f);
            float up = -RdFall.Y * (1f - q);
            if (MsThingBegin(z.Id, at, 0f, 1f, RdOrange, 80f, FormPose(t), 1f, 0f, up))
            {
                if (BmAb("RocketPod"))
                {
                    var pod = BmBone.Root.Turn(Vector3.zero, 0.36f * (1f - q * q));
                    AbRocketPod(pod, 0f);
                    var fire = pod;
                    fire.O = pod.At(V3(0f, 0f, 22f));
                    BmHang("burn", fire.Turn(Vector3.zero, 0f, t * 9f), 0f, 1.5f + 0.12f * Mathf.Sin(t * 60f));
                }
                MsThingEnd();
            }
            if (!fxOn)
                return;
            EfBegin(at, up);
            for (int i = 1; i <= 6; i++)  // the re-entry trail
            {
                V2 p = at + new V2(-i * 8f, 0f);
                EfPuff(p, up + 58f + i * 17f, 15f - i * 1.2f, RdOrange.Mix(RdSmoke, 0.25f + i / 8f).WithAlpha(0.42f * (1f - i / 7f)));
            }
            EfEnd();
            PvFloor();
        }

        void AbRocketPod(BmBone pod, float open)
        {
            BmHang("core", pod);
            for (int i = 0; i < 4; i++)
            {
                Vector3 way = AbRound((i + 0.5f) * MathX.Pi / 2f, 1f, 0f);
                BmHang("petal", BmBone.Along(pod.At(way * 15.6f + V3(0f, 0f, 4.4f)), pod.Way(way), pod.Z).Turn(Vector3.zero, 1.62f * AbSwing(open)));
            }
        }

        /// Landed: its petals fallen open round the core, the launcher risen on its rack while it's there to take.
        void AbRocketPodStands(Zone z, float open, bool loaded, float rise, float alpha, float t)
        {
            if (!MsThingBegin(z.Id, z.Pos, 0f, 1f, RdOrange, 60f, FormPose(t), alpha))
                return;
            if (BmAb("RocketPod"))
            {
                AbRocketPod(BmBone.Root, open);
                if (loaded)
                {
                    var rack = BmBone.Root.Turn(Vector3.zero, -0.30f * rise, t * 0.35f * rise);
                    rack.O = V3(0f, 0f, 9f + 17f * rise);
                    BmHang("rack", rack, 0f, 0.85f);
                    BmHang("launcher", rack, 0f, 0.85f);
                    BmHang("warhead", rack, 0f, 0.85f);
                }
            }
            MsThingEnd();
        }

        /// The launcher on your shoulder, `unit` the figure's: kicked back by a shot, a fresh warhead in it once it's loaded.
        void AbRocketTube(Player p, V2 at, float unit, float t)
        {
            float since = RocketSince(p), kick = since < RdRecoil ? 1f - since / RdRecoil : 0f;
            int mode = pvMode;
            if (MsThingBegin(FormThings + p.Id * 16 + 6, at, p.Aim, unit, RdOrange, 60f, FormPose(t), 1f, 0f, 36f * unit))
            {
                if (BmAb("RocketPod"))
                {
                    var tube = BmBone.Root.Turn(Vector3.zero, -0.16f * kick);
                    tube.O = V3(-5f * kick, -9.5f, 0f);
                    BmHang("launcher", tube, 0f, 0.86f);
                    if (since > RdReload)
                        BmHang("warhead", tube, 0f, 0.86f);
                }
                MsThingEnd();
            }
            FormDone(at, mode);
        }

        // --- The Attack Helicopter and the Airstrike's jet -------------------------------------------------------------

        void AbHelicopter(HeliVis v, float t)
        {
            float k = HeliK(v), up = Mathf.Max(24f * k, 70f * v.Alt);
            int guns = v.Gun[1] != 0f ? 2 : 1;
            V2 f = V2.FromAngle(v.Ang), side = f.Orthogonal();
            if (Juicy)
                for (int g = 0; g < guns; g++)
                    if (v.Flash[g] > 0f)  // the light its guns throw on the floor
                        FanGradient(HeliMount(v, g, guns) + V2.FromAngle(v.Gun[g]) * 40f, 60f, new Rgba(1f, 0.7f, 0.31f, 0.14f), new Rgba(1f, 0.7f, 0.31f, 0f), 14);
            if (!MsThingBegin(EngineThings + 200000 + (int)(v.From.X * 7f + v.From.Y) % 5000, v.Pos, v.Ang, k, HeliBody, 110f, FormPose(t), 1f, 0f, up))
                return;
            if (BmAb("Helicopter"))
            {
                float along = Mathf.Clamp(v.Vel.Dot(f) / 420f, -1f, 1f), across = Mathf.Clamp(v.Vel.Dot(side) / 420f, -1f, 1f);
                var hull = BmBone.Root.Turn(V3(0f, 0f, 20f), 0.05f + 0.24f * along + 0.015f * Mathf.Sin(t * 1.7f), 0f, 0.28f * across + 0.02f * Mathf.Sin(t * 2.3f));
                BmHang("body", hull);
                if (Mathf.Repeat(t * 1.6f, 1f) < 0.08f)
                    BmHang("strobe", hull, 1f);
                var tail = hull;
                tail.O = hull.At(V3(-98f, 4.6f, 22f));
                BmHang("tail", tail.Turn(Vector3.zero, v.Rotor * 2.3f));
                for (int g = 0; g < guns; g++)
                {
                    var gun = hull;
                    gun.O = hull.At(guns == 1 ? V3(46f, 0f, -12f) : V3(10f, g == 0 ? 34f : -34f, -18f));
                    gun = gun.Turn(Vector3.zero, 0.34f, v.Ang - v.Gun[g]);
                    BmHang("mount", gun);
                    BmHang("guns", gun.Turn(Vector3.zero, 0f, 0f, v.Barrel[g]));
                    if (v.Flash[g] > 0f)
                    {
                        gun.O = gun.At(V3(24f, 0f, 0f));
                        BmHang("flash", gun.Turn(Vector3.zero, 0f, 0f, t * 50f), 2f, 0.5f + 0.35f * v.Flash[g] / 0.05f);
                    }
                }
                var rotor = hull.Turn(Vector3.zero, 0f, -v.Rotor);
                BmHang("rotor", rotor);
                BmHang("blur", rotor);
            }
            MsThingEnd();
            EfBegin(v.Pos, up - 12f * k);
            for (int g = 0; g < guns; g++)
                if (v.Flash[g] > 0f)
                    GlowDisc(HeliMount(v, g, guns) + V2.FromAngle(v.Gun[g]) * (26f * k), 24f * k, new Rgba(1f, 0.78f, 0.35f), 0.7f * v.Flash[g] / 0.05f);
            EfEnd();
            PvFloor();
        }

        const float JetHeight = 112f;

        /// The jet over `c`: its trails, its fire, itself, rolling a little.
        void AbJet(V2 c, V2 dir, float t)
        {
            V2 side = dir.Orthogonal();
            EfBegin(c, JetHeight);
            for (int k = 1; k < 24; k++)
                for (int s = -1; s <= 1; s += 2)
                    EfPuff(c - dir * (20f + k * 34f) + side * (s * 58f), JetHeight, 3f + k * 0.35f, new Rgba(0.9f, 0.92f, 0.94f, 0.3f * (1f - k / 24f)));
            EfEnd();
            PvFloor();
            if (!MsThingBegin(EngineId(), c, dir.Angle, 1f, AirJetLight, 90f, FormPose(t), 1f, 0f, JetHeight))
                return;
            if (BmAb("Jet"))
            {
                var jet = BmBone.Root.Turn(Vector3.zero, 0.03f, 0f, 0.16f * Mathf.Sin(t * 5f));
                BmHang("body", jet);
                jet.O = jet.At(V3(-60f, 0f, 0f));
                BmHang("burn", jet, 0f, 1f, 0.9f + 0.2f * Mathf.Sin(t * 70f));
            }
            MsThingEnd();
        }

        /// A bomb of its, `u` of its fall gone, over `at`: nosing down, spinning.
        void AbAirBomb(V2 at, V2 dir, float u, int i)
        {
            if (!MsThingBegin(EngineId(), at, dir.Angle, 1.15f, AirBomb, 16f, FormPose(u), 1f, 0f, 6f + (JetHeight - 14f) * (1f - u * u)))
                return;
            if (BmAb("Jet"))
                BmHang("bomb", BmBone.Root.Turn(Vector3.zero, 0.15f + 1.05f * u, 0f, u * 5f + i));
            MsThingEnd();
        }

        // --- A Literal Tank --------------------------------------------------------------------------------------------

        /// After its MsThingBegin: `yaw` its turret's turn, `kick` its shot, `roll` how far its tracks have run (0-8).
        void AbLiteralTank(float yaw, float kick, float roll, float sway, bool wreck, bool warn)
        {
            if (wreck)
                bmTint = new Rgba(0.24f, 0.225f, 0.22f);
            else if (warn)
                bmTint = new Rgba(1.7f, 0.62f, 0.55f);
            if (wreck)
                bmHot = new Rgba(0.08f, 0.08f, 0.08f);
            BmHang("hull", BmBone.Root);
            for (int s = -1; s <= 1; s += 2)
            {
                var run = BmBone.Root;
                run.O = V3(roll - 4f, s * 31f, 0f);
                BmHang("cleat", run);
                run.O = V3(41f, s * 31f, 10.3f);
                BmHang("sprocket", run.Turn(Vector3.zero, roll / 8f * MathX.Tau / 8f));
                run.O = V3(-41f, s * 31f, 10.3f);
                BmHang("sprocket", run.Turn(Vector3.zero, roll / 8f * MathX.Tau / 8f));
            }
            var turret = BmBone.Root.Turn(Vector3.zero, wreck ? 0.08f : -0.02f * kick, yaw);
            turret.O = V3(-kick * 2f * Mathf.Cos(yaw), -kick * 2f * Mathf.Sin(yaw), 27f);
            BmHang("turret", turret);
            var gun = turret;
            gun.O = turret.At(V3(-kick * 9f, 0f, 8.4f));
            BmHang("barrel", wreck ? gun.Turn(V3(17f, 0f, 0f), 0.16f) : gun);
            var whip = turret;
            whip.O = turret.At(V3(-17.6f, -13f, 16f));
            BmHang("whip", whip.Turn(Vector3.zero, -0.03f * sway, 0f, 0.05f * sway));
        }

        // --- The Juggernaut Suit ---------------------------------------------------------------------------------------

        /// Its six plates round the body in the 3D view: each swings in and bolts on, flares where it's hit, and is thrown off tumbling when it's lost.
        void AbJuggernaut(Player p, JuggVis v, float r, float t, float alpha)
        {
            float s = r / 10f, sc = s / 1.3f, since = t - v.OnAt;
            int mode = FormFloor();
            for (int k = 0; k < JuggPlates; k++)
            {
                float land = Mathf.Clamp01((since - k * 0.08f) / 0.2f), fall = v.LostAt[k] > -9f ? (t - v.LostAt[k]) / JuggFall : -1f;
                if (fall >= 1f || fall < 0f && (!v.Up || land <= 0f || k >= v.Plates))
                    continue;
                float a = JuggPlateAngle(p, k), glow = JuggHitGlow(p, a, t), pr = Mathf.Lerp(36f, 11.6f, JuggEase(land)) * s, high = 21f, tip = -0.10f, spin = 0f;
                if (fall >= 0f)
                {
                    pr = 11.6f * s + 32f * fall;
                    high = 21f + 24f * fall - 42f * fall * fall;
                    spin = (k % 2 == 0 ? 1f : -1f) * 5f * fall; tip = 4f * fall - 0.10f;
                }
                V2 c = p.Disp + V2.FromAngle(a) * pr;  // (each stands on its own spot: the far ones behind you, the near ones before)
                if (MsThingBegin(EngineThings + 300000 + p.Id * 16 + k, c, a, sc * 0.84f, JuggPlateHi, 40f, FormPose(t), alpha * (fall >= 0f ? 1f - fall * fall : land), 0.55f * glow, high))
                {
                    if (BmAb("JuggPlate"))
                    {
                        BmHang("plate", BmBone.Root.Turn(Vector3.zero, tip, 0f, spin));
                        if (fall < 0f && since > Game.JuggClamp && k + 1 < v.Plates)
                        {
                            float round = MathX.Pi / JuggPlates, far = pr / (sc * 0.84f);  // (half a plate on, round your middle)
                            var link = BmBone.Root.Turn(Vector3.zero, 0f, -round);
                            link.O = V3((far - 0.6f) * Mathf.Cos(round) - far, -(far - 0.6f) * Mathf.Sin(round), 0f);
                            BmHang("link", link);
                        }
                    }
                    MsThingEnd();
                }
                if (fall >= 0f || land >= 1f && since - k * 0.08f - 0.2f >= 0.05f)
                    continue;
                if (land < 1f)  // the spark as it bolts on
                {
                    EfBegin(c, high);
                    GlowDisc(c, 9f * sc * (1f - land) + 2f, JuggSpark, 0.9f * (1f - land) * alpha);
                    EfEnd();
                }
                else if (Juicy)
                    Sparks(c, JuggSpark, 4, 90f, 0.25f, 1.6f);
            }
            FormDone(p.Disp, mode);
        }

        // --- The pylons ------------------------------------------------------------------------------------------------

        /// `k`: how far it has unfolded; a Med Pylon's head turns to `aimAt`, a Drag Pylon's coils spin.
        void AbPylon(V2 at, float k, float t, Rgba ink, bool med, V2? aimAt)
        {
            Rgba acc = med ? PyHeal : ink;
            Circle(at, 26f * k, new Rgba(0f, 0f, 0f, 0.35f), 18);
            if (!MsThingBegin(EngineThings + 400000 + ((int)(at.X * 3f) + (int)at.Y * 7 & 0xffff), at, 0f, Mathf.Lerp(0.55f, 1f, k), acc, 40f, FormPose(t), Mathf.Clamp01(k * 4f)))
                return;
            if (BmAb(med ? "MedPylon" : "DragPylon"))
            {
                for (int i = 0; i < 3; i++)
                {
                    float a = MathX.Pi / 3f - i * MathX.Tau / 3f;  // (-90 + 30 degrees and on, seen from over it)
                    BmHang("leg", BmBone.Along(AbRound(a, 13f, 6f), AbRound(a, 1f, 0f), Vector3.forward).Turn(Vector3.zero, -1.5f * (1f - AbSwing(k * 1.3f))));
                }
                BmHang("base", BmBone.Root);
                bmHot = acc.Mix(PyDark, 0.45f - 0.45f * Mathf.Sin(t * 3f));
                BmHang("ring", BmBone.Root);
                for (int i = 0; i < 3; i++)  // three status lamps blinking in turn
                {
                    var lamp = BmBone.Root;
                    lamp.O = AbRound(MathX.Pi / 2f - i * MathX.Tau / 3f, 16.3f, 8.8f);
                    bmHot = Mathf.Repeat(t * 1.2f - i / 3f, 1f) < 0.33f ? acc : acc.Darkened(0.7f);
                    BmHang("lamp", lamp);
                }
                bmHot = default(Rgba);
                float up = -12f * (1f - Mathf.Clamp01(k * 1.6f - 0.6f));
                if (med)
                {
                    V2 f = aimAt.HasValue && (aimAt.Value - at).Length > 1f ? (aimAt.Value - at).Normalized() : new V2(0f, -1f);
                    BmHang("head", BmBone.Root.Turn(Vector3.zero, 0f, -f.Angle, 0f, V3(0f, 0f, up)));
                }
                else
                {
                    var head = BmBone.Root.Turn(Vector3.zero, 0f, t * 2f, 0f, V3(0f, 0f, up));
                    BmHang("head", head);
                    head.O = V3(0f, 0f, 21.6f + up + 0.7f * Mathf.Sin(t * 3f));
                    BmHang("spark", head, 0f, 0.92f + 0.14f * Mathf.Sin(t * 13f));
                }
            }
            MsThingEnd();
        }

        /// A Med Pylon's heal beam, from its lens rather than along the floor.
        void AbMedBeam(V2 at, V2 to, float t)
        {
            EfBegin(at, 21f);
            DrawMedBeam(PylonMuzzle(at, to), to, t);
            EfEnd();
            PvFloor();
        }

        // --- Gadgets, medkits, the shrine ------------------------------------------------------------------------------

        static string AbGadgetPart(GadgetId g)
        {
            switch (g)
            {
                case GadgetId.Emp: return "emp";
                case GadgetId.GasGrenade: return "gas";
                case GadgetId.Grenade: return "grenade";
                case GadgetId.Incendiary: return "bottle";
                case GadgetId.LandMine: return "mine";
                case GadgetId.Medkit: return "medkit";
                case GadgetId.SmokeBomb: return "smoke";
            }
            return null;
        }

        /// A gadget off its owner's vest (or a Safe Room's Medkit), `s` about its radius, `up` px off the floor: tumbling as it's thrown, turning as it lies.
        bool AbGadget(GadgetId kind, int id, V2 at, float up, float s, float spin, bool flying, float t)
        {
            string part = AbGadgetPart(kind);
            if (part == null || !AbThing("Gadgets"))
                return false;
            if (!MsThingBegin(EngineThings + 500000 + (id & 0xffff), at, flying ? spin : t * 0.8f + id, s / 8.5f, GadgetTone(kind), 14f, FormPose(t), 1f, 0f, up + s))
                return true;
            if (BmAb("Gadgets"))
            {
                var b = BmBone.Root.Turn(Vector3.zero, flying ? spin * 0.8f : 0.22f, 0f, flying ? spin * 0.5f : 0.12f * Mathf.Sin(t * 2f + id));
                BmHang(part, b);
                if (kind == GadgetId.LandMine)
                {
                    bmHot = Mathf.Repeat(t * 1.5f, 1f) < 0.3f ? MineSalmon : MineSalmon.Mix(MineBody, 0.6f);
                    BmHang("minelamp", b);
                }
            }
            MsThingEnd();
            return true;
        }

        /// The Deployable Medkit in flight, `lift` px up: a first-aid case tumbling.
        void AbMedkitShot(Bullet b, float lift, float spin)
        {
            if (!MsThingBegin(EngineThings + 600000 + (b.Id & 0xffff), b.Pos, b.Vel.Angle, 1.33f, KitGreen, 16f, FormPose(spin), 1f, 0f, lift + 7f))
                return;
            if (BmAb("Gadgets"))
                BmHang("medkit", BmBone.Root.Turn(Vector3.zero, spin, spin * 0.35f));
            MsThingEnd();
        }

        /// The Field Hospital's shrine (and a map's): stone steps and lit posts, the cross turning over them; grey and still once you've had yours.
        void AbShrine(V2 c, bool used, Rgba ink, float pulse, float t)
        {
            if (MsThingBegin(EngineThings + 700000 + ((int)c.X * 3 + (int)c.Y * 7 & 0xffff), c, 0f, 1f, ink, 70f, FormPose(t)))
            {
                if (BmAb("Shrine"))
                {
                    bmTint = used ? new Rgba(0.8f, 0.8f, 0.82f) : Rgba.White;
                    BmHang("stone", BmBone.Root);
                    bmHot = used ? ink.Mix(ShrineStone, 0.6f) : ink.Mix(ShrineStone, 0.3f - 0.3f * pulse);
                    BmHang("ink", BmBone.Root);
                    var x = BmBone.Root.Turn(Vector3.zero, 0f, used ? MathX.Pi / 2f : t * 0.9f);
                    x.O = V3(0f, 0f, used ? 27f : 40f + 4f * Mathf.Sin(t * 2.6f));
                    BmHang("cross", x, 0f, used ? 0.75f : 1f);
                }
                MsThingEnd();
            }
            if (used)
                return;
            EfBegin(c, 40f);
            GlowDisc(c, 34f, ink, 0.22f + 0.12f * pulse);
            for (int k = 0; k < 6; k++)  // motes rising off the steps
            {
                float ph = (t * 0.5f + k / 6f) % 1f;
                EfPuff(c + V2.FromAngle(k * 2.4f) * 26f, 14f + 62f * ph, 2.5f * (1f - ph) + 1f, ink.WithAlpha(0.8f * (1f - ph)));
            }
            EfEnd();
            PvFloor();
        }
    }
}
