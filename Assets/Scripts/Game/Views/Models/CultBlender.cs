using UnityEngine;

namespace Arena
{
    /// The Twin Reapers' cult made in Blender (Docs/BlenderModels.md; Tools/Blender/cult.py, drawn by BlenderModel.cs) in the 3D view, in place of
    /// the figures built in code (SculptedCult.cs, MsAcolyte), with the same reach: a sickle ends on its cone's rim. One model each, in Dusk's
    /// rose with a crescent or Dawn's blue with a sun. F1, World: Blender cult switches between the two.
    public partial class ArenaApp
    {
        static bool cultBlenderRead, cultBlender;

        internal static bool CultBlender
        {
            get
            {
                if (!cultBlenderRead)
                {
                    cultBlenderRead = true;
                    cultBlender = PlayerPrefs.GetInt("cult_blender", 1) != 0;
                }
                return cultBlender;
            }
            set
            {
                cultBlenderRead = true;
                cultBlender = value;
                PlayerPrefs.SetInt("cult_blender", value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        bool cultDusk;  // which side the one being drawn is sworn to

        /// The cultist's model in place of its figure; false: none, or switched off.
        bool BmCult(Enemy e, float t)
        {
            var m = CultBlender ? BmModel.Get(e.Type.ToString()) : null;
            if (m == null)
                return false;
            cultDusk = (e.Id & 1) == 0;  // (as CultTint)
            bmM = cultDusk ? m : m.Dawn();
            bmLv = BmLevel;
            bmTint = Rgba.White; bmHot = default(Rgba); bmRoot = BmBone.Root;
            switch (e.Type)
            {
                case EnemyType.Wisp: BmWisp(e, t); break;
                case EnemyType.Acolyte: BmAcolyte(e, t); break;
                case EnemyType.BoundWraith: BmBoundWraith(e, t); break;
                case EnemyType.Lamplighter: BmLamplighter(e, t); break;
                case EnemyType.Gravedigger: BmGravedigger(e, t); break;
                case EnemyType.Mourner: BmMourner(e, t, m); break;
                case EnemyType.ScytheWraith: BmScytheWraith(e, t); break;
                case EnemyType.Shade: BmShadeWraith(e, t); break;
            }
            return true;
        }

        const int CultEased = 11;  // (a courtier's pose takes ten: CourtBlender.cs)
        readonly Vector3[] cultSpare = new Vector3[CultEased];
        Vector3[] cultPose;  // what this one's pose goes to, reached smoothly (kept with its steps), and how far it goes this time
        float cultK;

        /// Before CultEase: whose pose it is; `rate`: about 1 / rate s to get there.
        void CultEaseFor(Enemy e, float t, float rate)
        {
            cultPose = cultSpare; cultK = 1f;
            if (!msSteps.TryGetValue(e.Id, out var s))
                return;
            float dt = t - s.PoseT;
            cultK = s.Places != null && dt >= 0f && dt < 0.35f ? 1f - Mathf.Exp(-dt * rate) : 1f;
            cultPose = s.Places = s.Places ?? new Vector3[CultEased];
            s.PoseT = t;
        }

        Vector3 CultEase(int i, Vector3 to) => cultPose[i] = Vector3.Lerp(cultPose[i], to, cultK);

        /// From one direction round to another.
        static Vector3 CultSwing(Vector3 a, Vector3 b, float k) => Vector3.Lerp(a, b, k).normalized;

        /// Its side's sign, hung where the model has it.
        void CultSign(BmBone b, string where = "", float bias = 0f) => BmHang((cultDusk ? "moon" : "sun") + where, b, bias);

        /// A robed one standing: its hips and chest leaning into its walk, its robe and mantle hung on them.
        void CultBody(Enemy e, float t, Vector3 lean, out BmBone chest, float wave = 0.7f, bool cape = true, bool sign = true)
        {
            MsWalk(e, out float swing, out float amt, out V2 mv);
            float bob = Mathf.Abs(swing) * amt * 1.3f, breath = 0.25f * Mathf.Sin(t * 2.3f + e.Id * 1.3f);
            Vector3 trail = V3(-mv.X, -mv.Y, 0f) * (5f * amt) + V3(0f, swing * amt * 2.2f, 0f);
            var hips = bmRoot.Turn(V3(0f, 0f, 20f), lean.x * 0.4f + 0.1f * mv.X * amt, lean.y * 0.4f, lean.z * 0.5f - 0.05f * mv.Y * amt + 0.05f * swing * amt, V3(0f, 0f, bob));
            chest = hips.Turn(V3(0f, 0f, 24f), lean.x * 0.6f, lean.y * 0.6f, lean.z * 0.5f, V3(0f, 0f, breath));
            BmCloth("robe", hips, V3(0f, 0f, 26f), trail, wave + amt, t + e.Id, 1f, 0.85f);
            if (cape)
                BmCloth("mantle", chest, V3(0f, 0f, 33f), trail * 0.25f, 0.3f + 0.3f * amt, t + e.Id, 1f, 0.3f, 0f, 1.2f);
            if (sign)
                CultSign(chest, "", 1.2f);
        }

        /// A hood on `chest`, nodded `nod`, turned `look`: its lit eyes follow you a little. The sign on its brow.
        BmBone CultHood(BmBone chest, float nod, float look, float bias = 0.8f, bool sign = true)
        {
            var head = chest.Turn(V3(0f, 0f, 35.5f), nod, look);
            BmHang("hood", head, bias);
            if (sign)
                CultSign(head, "Brow", bias);
            return head;
        }

        /// An arm from the shoulder `sh` (`s` 1 left, -1 right), its hand closed on a rod at `at` running along `rod`.
        void CultGrip(int s, Vector3 sh, Vector3 at, Vector3 rod, float bias = 0.4f, string hand = "grip")
        {
            Vector3 way = (at - sh).normalized, to = BmSleeve("sleeve", sh, at - way * 4f, V3(-0.5f, s * 0.8f, -0.8f), out Vector3 end, 24f, -1.2f);
            Vector3 back = Vector3.Cross(end, rod);
            if (back.z + back.y * s * 0.6f < 0f)
                back = -back;
            CultHand(hand, s, to + (at - (to + end * 4f - back.normalized * 1.6f)) * 0.6f, end, back, bias);
        }

        /// A hand with its wrist at `at`, pointing along `way`, its back to `back`: modelled left, mirrored for the right.
        void CultHand(string group, int s, Vector3 at, Vector3 way, Vector3 back, float bias = 0.4f, float scale = 1f)
        {
            var b = BmBone.Along(at, way, back);
            BmHang(group, s > 0 ? b : b.Mirror(), bias, scale);
        }

        /// The Acolyte: its sickle upright at its side; raised, the blade flies out on a haft of light to the cone's rim, swings, and comes home.
        void BmAcolyte(Enemy e, float t)
        {
            float rel = SwordRel(e), wind = e.Phase == 1 ? SmoothStep(e.SeenT / Game.SwordWindOf(e.Type)) : 0f, cut = e.Phase == 2 ? Mathf.Clamp01(e.SeenT / Game.SwordCut) : 0f;
            float back = e.Phase == 3 ? SmoothStep(e.SeenT / (Game.SwordRecoverOf(e.Type) * 0.7f)) : 0f;
            float k = e.Phase == 0 ? 0f : e.Phase == 1 ? Mathf.Clamp01(wind * 2.2f) : e.Phase == 2 ? 1f : 1f - back, far = e.Phase == 1 ? Mathf.Clamp01(wind * 1.5f - 0.35f) : k;  // (how far it is raised, how far out the blade is)
            CultBody(e, t, V3(0.08f - 0.14f * wind + 0.24f * cut + 0.12f * (e.Phase == 3 ? 1f - back : 0f), k * rel * 0.55f, 0f), out var chest);
            Vector3 dir = V3(Mathf.Cos(rel), Mathf.Sin(rel), 0f), side = V3(-Mathf.Sin(rel), Mathf.Cos(rel), 0f);
            Vector3 d = CultSwing(V3(0.05f, 0.34f, 0.93f).normalized, dir, k), o = CultSwing(V3(0.45f, 0.85f, 0f).normalized, side, k), hand = Vector3.Lerp(V3(9f, 14f, 25f), dir * 15f + V3(0f, 0f, 24f), k);
            o = (o - d * Vector3.Dot(o, d)).normalized;
            Vector3 up = Vector3.Cross(d, o);
            float reach = (Game.SwordReachOf(e.Type)) / mU, big = Mathf.Lerp(0.56f, 1f, far), neck = 19f, head = Mathf.Lerp(neck + 1.4f, reach - 15f - 24f * big, far);
            CultGrip(1, chest.At(V3(0f, 9f, 30.5f)), hand, d);
            if (k > 0.35f)
                CultGrip(-1, chest.At(V3(0f, -9f, 30.5f)), hand - d * 8.5f, d);
            else
                CultReach(-1, chest.At(V3(0f, -9f, 30.5f)), V3(11f, -10f + 4f * k, 20f), V3(0.8f, 0.35f, -0.5f), V3(0.5f, -0.4f, 0.8f), out _);
            BmHang("haft", BmBone.Along(hand, d, up), 0.2f);
            if (head > neck + 2f)
                BmHang("beam", BmBone.Along(hand + d * neck, d, up), 0.2f, 1f, (head - neck) / 10f);
            BmHang("blade", BmBone.Along(hand + d * head, d, up), 0.6f, big);
            CultHood(chest, 0.05f - 0.1f * k, -0.35f * k * rel);
        }

        /// A ghost afloat: its shroud and tail streaming behind it, its mantle; how high it hovers.
        float CultGhost(Enemy e, float t, Vector3 lean, out BmBone hips, out BmBone chest, float wave = 1f, float stream = 1f, string tail = "tail")
        {
            MsWalk(e, out _, out float amt, out V2 mv);
            float b = 3f + 1.6f * Mathf.Sin(t * 2.6f + e.Id), sway = Mathf.Sin(t * 1.7f + e.Id * 1.9f);
            Vector3 trail = V3(-mv.X, -mv.Y, 0f) * (9f * amt * stream) + V3(-1.5f, 1.6f * sway, 0f);
            hips = bmRoot.Turn(V3(0f, 0f, 20f), lean.x * 0.4f + 0.12f * mv.X * amt, lean.y * 0.4f, lean.z * 0.5f - 0.10f * mv.Y * amt + 0.03f * sway, V3(0f, 0f, b));
            chest = hips.Turn(V3(0f, 0f, 25f), lean.x * 0.6f, lean.y * 0.6f, lean.z * 0.5f);
            if (tail != null)
                BmCloth(tail, hips, V3(0f, 0f, 16f), trail * 1.1f, wave * 1.3f, t + e.Id, 1f, 0.9f, 0f, -1f);
            BmCloth("shroud", hips, V3(0f, 0f, 27f), trail, wave, t + e.Id, 1f, 0.85f);
            BmCloth("mantle", chest, V3(0f, 0f, 33f), trail * 0.35f, wave * 0.5f, t + e.Id, 1f, 0.4f, 0f, 1.2f);
            return b;
        }

        /// An open hand at the end of an arm: `at` its wrist, `way` it points along, `back` its back.
        Vector3 CultReach(int s, Vector3 sh, Vector3 at, Vector3 way, Vector3 back, out Vector3 end, float bias = 0.4f)
        {
            Vector3 to = BmSleeve("sleeve", sh, at, V3(-0.5f, s * 0.9f, -0.7f), out end, 24f, -1.2f);
            CultHand("open", s, to - way.normalized * 0.4f, way, back, bias);
            return to;
        }

        /// The Bound Wraith: reaching for you, its chain turning round it; channelling, both hands raised to its partner, the chain whirling.
        void BmBoundWraith(Enemy e, float t)
        {
            bool channel = e.Phase == Game.BoundChanneling;
            CultEaseFor(e, t, 9f);
            float k = CultEase(0, V3(channel ? 1f : 0f, 0f, 0f)).x, b = CultGhost(e, t, V3(0.14f - 0.30f * k, 0f, 0f), out var hips, out var chest, 1f + 0.8f * k), claw = Mathf.Sin(t * 3f + e.Id);
            BmHang("irons", chest, 1.6f);
            CultSign(chest, "", 1.6f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 at = Vector3.Lerp(V3(14.5f + 1.8f * claw * s, s * 12.5f, 25f - 0.8f * claw * s), V3(9f, s * 13.5f, 46f + 0.9f * Mathf.Sin(t * 13f + s)), k) + V3(0f, 0f, b);
                Vector3 to = CultReach(s, chest.At(V3(0f, s * 9.4f, 31f)), at, CultSwing(V3(1f, -0.15f * s, -0.10f + 0.12f * claw * s), V3(0.35f, 0.12f * s, 0.95f), k), CultSwing(V3(0.25f, 0.1f * s, 1f), V3(-1f, 0.2f * s, 0.3f), k), out Vector3 end);
                CultHand("cuff", s, to - end * 2.4f, end, V3(0f, 0f, 1f), 0.6f);
            }
            float turn = t * 1.5f * (e.Id % 4 < 2 ? 1f : -1f) + CultSpin(e, 5f * k);
            Vector3 up = V3(0.10f * Mathf.Sin(t * 1.1f + e.Id), 0.12f * Mathf.Cos(t * 0.9f + e.Id), 1f);
            BmHang("chain", BmBone.Along(V3(0f, 0f, 18f + b + 5f * k), V3(Mathf.Cos(turn), Mathf.Sin(turn), 0f), up), 0f, 1f + 0.12f * k);
            CultHood(chest, 0.02f - 0.26f * k, 0.12f * Mathf.Sin(t * 0.8f + e.Id), 0.8f, false);
        }

        /// A turn that gathers speed and keeps what it has: `speed` more radians a second now.
        float CultSpin(Enemy e, float speed)
        {
            cultPose[CultEased - 1].x += speed * Time.deltaTime;
            return cultPose[CultEased - 1].x;
        }

        /// The Scythe Wraith: its scythe slung out beside it; marking you, drawn back over its shoulder; reaping, swung right round it.
        void BmScytheWraith(Enemy e, float t)
        {
            float wind = Mathf.Max(0f, LungeWindT(e, t)), cut = e.Phase == 2 && msSteps.TryGetValue(e.Id, out var step) ? Mathf.Clamp01((FigurePhase(e, step, t) + 0.02f) / (Game.ScytheDash * 0.75f)) : 0f, bob = Mathf.Sin(t * 2.6f + e.Id + 0.6f);
            Vector3 grip = V3(12f, 9.5f, 27f + 1.0f * bob), rod = V3(0.10f, 0.42f, 0.90f), blade = V3(0.55f, 0.75f, -0.4f), lean = V3(0.10f, 0.06f, 0f);
            if (e.Phase != 2 && msSteps.TryGetValue(e.Id, out var walked))
                FigurePhase(e, walked, t);  // (so its reap is timed from its start)
            float shake = wind > 0.6f ? 0.5f * Mathf.Sin(t * 53f) * (wind - 0.6f) / 0.4f : 0f;
            if (e.Phase == 1)
            {
                float a = 1.75f;
                grip = V3(5f, 14f + shake, 35f); rod = V3(Mathf.Cos(a) * 0.7f, Mathf.Sin(a) * 0.7f, 0.72f); blade = V3(0.45f, 0.35f, 0.85f); lean = V3(0.06f, 0.75f, -0.06f);
            }
            else if (e.Phase == 2)
            {
                float a = Mathf.Lerp(1.9f, -1.9f, cut * cut * (3f - 2f * cut));
                rod = V3(Mathf.Cos(a), Mathf.Sin(a), 0.06f); blade = V3(Mathf.Sin(a), -Mathf.Cos(a), 0f); grip = V3(3f, 0f, 27f) + rod * 13f; lean = V3(0.42f, a * 0.5f, 0f);
            }
            CultEaseFor(e, t, e.Phase == 2 ? 40f : 11f);
            grip = CultEase(0, grip); rod = CultEase(1, rod).normalized; blade = CultEase(2, blade); lean = CultEase(3, lean);
            float b = CultGhost(e, t, lean, out var hips, out var chest, e.Phase == 2 ? 2.2f : 1.2f, e.Phase == 2 ? 1.8f : 1f);
            BmHang("chest", chest, -0.6f);
            grip.z += b - 3f;
            BmHang("scythe", CultRod(grip, rod, blade), 0.4f);
            CultGrip(1, chest.At(V3(0f, 10f, 31.5f)), grip + rod * 1.5f, rod);
            CultGrip(-1, chest.At(V3(0f, -10f, 31.5f)), grip - rod * 11f, rod);
            var head = CultHood(chest, 0.10f - lean.x * 0.7f, -lean.y * 0.75f);
            BmHang("skull", head, 1f);
        }

        /// Where a thing modelled along z, its blade toward -y, is held: at `grip`, along `rod`, its blade toward `blade`.
        static BmBone CultRod(Vector3 grip, Vector3 rod, Vector3 blade)
        {
            Vector3 o = (blade - rod * Vector3.Dot(blade, rod)).normalized;
            return new BmBone { O = grip, X = Vector3.Cross(rod, o), Y = -o, Z = rod };
        }

        static readonly Rgba CultNight = new Rgba(0.07f, 0.06f, 0.11f);

        /// The Shade: claws out, smoke curling off its back; about to blink, it crouches, claws up, and goes dark, smoking. Where the game fades it in and out
        /// (its colour's alpha) it darkens and its lit edge goes, so what's inside its cowl never shows through.
        void BmShadeWraith(Enemy e, float t)
        {
            CultEaseFor(e, t, 7f);
            float k = CultEase(0, V3(e.Phase == 1 ? 1f : 0f, 0f, 0f)).x, w = Mathf.Sin(t * 2.2f + e.Id), own = mAlpha, tint = mTintA;
            var tinted = mTintCol;
            if (tint <= 0f)
            {
                mTintCol = CultNight; mTintA = Mathf.Max(0.5f * (1f - Mathf.Clamp01(own * 1.3f)), 0.6f * k);
            }
            bmRoot = BmBone.Root.Turn(Vector3.zero, 0f, 0f, 0f, V3(0f, 0f, -7f * k));
            mAlpha = 1f;
            float b = CultGhost(e, t, V3(0.22f + 0.20f * k, 0.05f * w, 0f), out var hips, out var chest, 1.5f + 1.5f * k, 1.3f, "core");
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 at = Vector3.Lerp(V3(13f + 1.6f * w * s, s * 14.5f, 24f - 1.2f * w * s), V3(10f, s * 15f + 0.6f * Mathf.Sin(t * 31f + s), 35f), k) + V3(0f, 0f, b - 7f * k);
                CultReach(s, chest.At(V3(0f, s * 9.4f, 31f)), at, CultSwing(V3(1f, 0.10f * s, -0.42f), V3(0.55f, -0.10f * s, 0.8f), k), CultSwing(V3(0.35f, 0.15f * s, 1f), V3(-0.8f, 0.1f * s, 0.5f), k), out _);
            }
            CultHood(chest, -0.06f - 0.16f * k, 0.18f * Mathf.Sin(t * 1.1f + e.Id));
            for (int i = 0; i < 5; i++)
            {
                float u = MathX.Fmod(t * (0.45f + 0.5f * k) + i * 0.2f + e.Id * 0.13f, 1f), a = i * 2.4f + e.Id;
                mAlpha = Mathf.Max(0.4f + 0.6f * own, k) * Mathf.Sin(MathX.Pi * u);
                BmHang("smoke", BmBone.Along(V3(-7f - 8f * u, 7f * Mathf.Sin(a), 20f + b + 18f * u - 7f * k), V3(Mathf.Cos(a + u), Mathf.Sin(a + u), 0f), V3(-0.3f, 0f, 1f)), -2f, 0.55f + 0.6f * u);
            }
            mAlpha = own; mTintCol = tinted; mTintA = tint;
        }

        /// The Wisp: a flame adrift, licking back from where it goes, its mask bobbing in it, three embers after it.
        void BmWisp(Enemy e, float t)
        {
            MsWalk(e, out _, out float amt, out V2 mv);
            float w = t * 4f + e.Id, sway = Mathf.Sin(t * 2.3f + e.Id * 1.7f);
            Vector3 at = V3(0f, 1.5f * sway * amt, 24f + 2f * Mathf.Sin(w)), back = V3(-0.6f - mv.X * amt, -mv.Y * amt + 0.25f * sway, 0f), pull = back * (4f + 7f * amt);
            var body = BmBone.Root.Turn(Vector3.zero, 0.10f * amt + 0.05f * Mathf.Sin(w * 0.7f), 0.12f * sway, 0.05f * sway, at);
            BmCloth("halo", body, Vector3.zero, pull * 1.2f, 2.2f, t * 1.7f + e.Id, 1f, 0f, 0f, -6f);
            BmCloth("flame", body, Vector3.zero, pull, 1.7f, t * 2.2f + e.Id, 1f, 0f);
            BmCloth("heart", body, Vector3.zero, pull * 0.8f, 1.4f, t * 2.2f + e.Id, 1f, 0f, 0f, 9f);   // (paler flames inside it, seen through it)
            BmCloth("core", body, Vector3.zero, pull * 0.6f, 1.1f, t * 2.2f + e.Id, 1f, 0f, 0f, 14f);
            float front = 20f * Mathf.Clamp01(3f * Vector3.Dot(MsDir(body.Way(V3(0.9f, 0f, 0.42f))), msEye));
            BmHang("mask", body, front);
            CultSign(body, "Brow", front);
            Vector3 lag = back.normalized;
            for (int k = 0; k < 3; k++)                                         // the embers it sheds
            {
                float u = MathX.Fmod(t * 0.9f + k / 3f + e.Id * 0.17f, 1f), side = Mathf.Sin(k * 2.7f + e.Id + t * 3f) * 4f;
                BmHang("ember", BmBone.Along(at + lag * (13f + 17f * u) + V3(-lag.y, lag.x, 0f) * side + V3(0f, 0f, -5f + 15f * u), V3(1f, 0f, 0f), V3(lag.x * 0.8f, lag.y * 0.8f, 1f)), -1f, 1.15f * Mathf.Sin(MathX.Pi * Mathf.Min(1f, 0.25f + 0.75f * u)));
            }
        }

        /// 0 to 1 as a shooter of the cult winds up its shot, 0 otherwise.
        float CultWind(Enemy e, float t) => !e.Winding ? 0f : aimSince.TryGetValue(e.Id, out float since) ? MathX.Clamp01((t - since) / Game.WindUpOf(e.Type)) : 1f;

        /// The Lamplighter: its crook planted beside it, the lantern swinging from it, a taper in its other hand; winding up, the crook is
        /// thrust out and the flame flares.
        void BmLamplighter(Enemy e, float t)
        {
            CultEaseFor(e, t, 10f);
            float wind = CultWind(e, t), k = CultEase(0, V3(e.Winding ? 1f : 0f, 0f, 0f)).x;
            CultBody(e, t, V3(0.10f - 0.04f * k, 0.12f * k, 0f), out var chest);
            MsWalk(e, out float swing, out float amt, out V2 mv);
            Vector3 hand = Vector3.Lerp(V3(10.5f, 15.5f, 26.5f + 0.8f * swing * amt), V3(16f, 14f, 29f), k), rod = Vector3.Lerp(V3(0.05f + 0.10f * swing * amt, 0.10f, 1f), V3(0.30f, -0.05f, 1f), k).normalized, ahead = Vector3.Lerp(V3(0.8f, 0.6f, 0f), V3(1f, -0.35f, 0f), k);
            var staff = CultRod(hand, rod, Vector3.Cross(ahead, rod));
            CultGrip(1, chest.At(V3(0f, 9.5f, 30f)), hand, rod);
            BmHang("staff", staff, 0.2f);
            Vector3 taper = Vector3.Lerp(V3(13f, -10.5f, 22.5f), V3(14f, -12f, 30f), k) + V3(0f, 0f, 0.6f * Mathf.Sin(t * 2f + e.Id));
            CultGrip(-1, chest.At(V3(0f, -9.5f, 30f)), taper, V3(0.1f, 0f, 1f));
            BmHang("taper", BmBone.Along(taper + V3(0f, 0f, 3f), V3(1f, 0f, 0f), Vector3.forward), 0.6f);
            Vector3 hook = staff.At(V3(10.6f, 0f, 24.6f)), hung = V3(0.09f * Mathf.Sin(t * 2.7f + e.Id) - 0.22f * mv.X * amt - 0.25f * k, 0.10f * Mathf.Sin(t * 2.1f + e.Id * 2f) - 0.22f * mv.Y * amt, 1f);
            BmHang("lantern", BmBone.Along(hook, V3(1f, 0f, -hung.x), hung), 0.8f);
            Vector3 light = hook - hung.normalized * 15f;
            float glow = 0.30f + 0.08f * Mathf.Sin(t * 5f + e.Id) + 0.9f * wind, r = 8f + 9f * glow;
            MsGlow(light.x, light.y, light.z, r, r, r, new Rgba(1f, 0.82f, 0.42f, 0.04f + 0.06f * glow));
            MsGlow(light.x, light.y, light.z, r * 0.6f, r * 0.6f, r * 0.6f, new Rgba(1f, 0.88f, 0.55f, 0.10f + 0.20f * glow));
            CultHood(chest, -0.10f, 0.10f * Mathf.Sin(t * 0.9f + e.Id) * (1f - k) + 0.16f * k);
        }

        float cmFrom, cmWide, cmR, cmZ, cmTall, cmT;
        System.Func<Vector3, float, Vector3> cmRibbon;

        /// Along one of the Mourner's ribbons (`p.x` 0 to 10), laid round her.
        Vector3 CultRibbonAt(Vector3 p, float w)
        {
            float u = p.x * 0.1f, a = cmFrom + u * cmWide, r = cmR + 0.7f * p.z + 1.2f * Mathf.Sin(u * 7f - cmT * 3f);
            return V3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, cmZ + 5f * (u - 0.5f) + 1.6f * Mathf.Sin(a * 3f + cmT * 2f) + p.z * cmTall);
        }

        /// The Mourner: hands clasped before her, a Dusk and a Dawn ribbon turning round her; weeping, her face in her hands, they fly out.
        void BmMourner(Enemy e, float t, BmModel dusk)
        {
            CultEaseFor(e, t, 5f);
            bool weep = e.Phase == 1;
            float k = CultEase(0, V3(weep ? 1f : 0f, 0f, 0f)).x, near = CultEase(1, V3(e.Winding && !weep ? 1f : 0f, 0f, 0f)).x, sob = weep ? 0.05f * Mathf.Sin(t * 7f) : 0f;
            CultBody(e, t, V3(-0.02f + 0.22f * k - 0.10f * near, 0f, 0f), out var chest, 0.6f + 0.8f * k, false);
            MsWalk(e, out _, out float amt, out V2 mv);
            BmCloth("veil", chest, V3(0f, 0f, 38f), V3(-mv.X, -mv.Y, 0f) * (7f * amt) + V3(-2.5f * k, 0f, 0f), 0.7f + 1.0f * k, t + e.Id, 1f + 0.08f * k, 0.6f);
            var head = chest.Turn(V3(0f, 0f, 38f), 0.30f * k + sob - 0.12f * near, 0.10f * Mathf.Sin(t * 0.7f + e.Id) * (1f - k));
            BmHang("halo", chest, -3f);
            BmHang("face", head, 1f);
            CultSign(head, "Brow", 1f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 at = Vector3.Lerp(Vector3.Lerp(V3(11.5f, s * 2.6f, 24f), V3(12f, s * 12f, 33f), near), V3(11f, s * 4.8f, 34.5f + 12f * sob), k);
                CultReach(s, chest.At(V3(0f, s * 6.0f, 31f)), at, Vector3.Lerp(Vector3.Lerp(V3(0.75f, -0.62f * s, 0.25f), V3(0.6f, 0.5f * s, 0.6f), near), V3(0.12f, -0.28f * s, 0.95f), k), Vector3.Lerp(V3(0.5f, 0.5f * s, 0.7f), V3(1f, 0.25f * s, -0.1f), Mathf.Max(k, near * 0.4f)), out _);
            }
            if (cmRibbon == null)
                cmRibbon = CultRibbonAt;
            float spread = 0.4f + 0.6f * k, turn = t * 1.5f + CultSpin(e, 1.6f * k);
            for (int v = 0; v < 2; v++)
            {
                bmM = v == 0 ? dusk : dusk.Dawn();
                cmFrom = v == 0 ? turn + e.Id : -turn + e.Id + MathX.Pi; cmWide = 1.5f + spread * 1.2f; cmR = 17f + 9f * spread; cmZ = v == 0 ? 26f : 17f; cmTall = 2.6f + 2.6f * spread; cmT = t;
                BmPlace(Vector3.zero, Vector3.right, Vector3.forward);
                bmWarp = cmRibbon;
                BmDraw(bmM.Part("ribbon", bmLv), 1f, 0f);
            }
        }

        static readonly Rgba CultRage = new Rgba(1f, 0.10f, 0.06f);

        /// The Gravedigger: trudging, a coffin on its back, its spade over its shoulder; the more of its health is gone the lower it hunches,
        /// the harder it breathes and the redder its eyes and lantern burn.
        void BmGravedigger(Enemy e, float t)
        {
            float rage = Game.BruteRage(e), breath = Mathf.Sin(t * (2f + 3f * rage) + e.Id);
            MsWalk(e, out float swing, out float amt, out V2 mv);
            float bob = Mathf.Abs(swing) * amt * 1.4f, sway = swing * amt;
            for (int s = -1; s <= 1; s += 2)                                    // its boots
            {
                float k = sway * s * 8f, lift = Mathf.Max(0f, Mathf.Cos(swing * 1.57f)) * (s * swing > 0f ? 3f : 0f) * amt;
                BmHang("boot", BmBone.Root.Turn(V3(0f, 0f, 3f), 0.12f * lift, 0.14f * s, 0f, V3(1.5f + mv.X * k, s * 7f + mv.Y * k, lift)), -1f);
            }
            var hips = bmRoot.Turn(V3(0f, 0f, 14f), 0.05f + 0.06f * amt, 0.06f * sway, 0.05f * sway, V3(0f, 0f, bob));
            var chest = hips.Turn(V3(0f, 0f, 22f), 0.05f + 0.13f * rage + 0.02f * breath, -0.10f * sway, 0.04f * sway, V3(0f, 0f, 0.35f * breath));
            BmCloth("coat", hips, V3(0f, 0f, 20f), V3(-mv.X, -mv.Y, 0f) * (4f * amt) + V3(0f, sway * 1.8f, 0f), 0.35f + 0.6f * amt, t + e.Id, 1f, 0.8f, 0f, -0.4f);
            BmHang("torso", chest);
            BmHang("mantle", chest, 0.4f);
            CultSign(chest, "", 1.4f);
            var keep = bmHot;
            bmHot = CultRage; bmHot.A = 0.85f * rage;
            Vector3 lamp = chest.At(V3(11.6f, -6.6f, 19.5f));
            BmHang("lamp", BmBone.Along(lamp - V3(0f, 0f, 5f), V3(1f, 0f, 0f), V3(0.10f * mv.X * amt, 0.10f * sway + 0.05f * Mathf.Sin(t * 2f + e.Id), 1f)), 1.6f);
            var head = chest.Turn(V3(2f, 0f, 38f), -0.10f - 0.10f * rage, 0.12f * Mathf.Sin(t * 0.8f + e.Id));
            BmHang("head", head, 1f);
            bmHot = keep;
            CultSign(head, "Brow", 1f);
            Vector3 hand = chest.At(V3(12.5f, 14.5f, 21f)), rod = chest.Way(V3(-0.46f, 0.16f, 0.87f).normalized), face = V3(1f, 0.25f, 0.3f);
            face = (face - rod * Vector3.Dot(face, rod)).normalized;
            BmHang("shovel", new BmBone { O = hand, X = face, Y = Vector3.Cross(rod, face), Z = rod }, 0.3f);
            CultGrip(1, chest.At(V3(0f, 13.5f, 32f)), hand, rod);
            float open = Mathf.Lerp(1f, 1.35f, rage);
            Vector3 left = V3(6f + 5f * open * -sway * mv.X + 3f * rage, -18.5f * open, 15f + bob + 2f * rage), sh = chest.At(V3(0f, -13.5f, 32f)), to = BmSleeve("sleeve", sh, left, V3(-0.6f, -0.9f, -0.2f), out Vector3 end, 24f, -1.2f);
            CultHand("grip", -1, to, CultSwing(end, V3(0.5f, 0f, -0.9f), 0.5f), V3(0.6f, -0.8f, 0f));
        }
    }
}
