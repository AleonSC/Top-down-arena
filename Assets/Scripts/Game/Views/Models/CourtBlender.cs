using UnityEngine;

namespace Arena
{
    /// The Duelist's faction, the Masked Court, made in Blender (Docs/BlenderModels.md; Tools/Blender/court.py, drawn by BlenderModel.cs) in the
    /// 3D view, in place of the figures built in code (SculptedCourt.cs), with the same blades, reach and tells: each stands on guard its own
    /// way, draws back, lunges, salutes, reels. A Mummer Copy is the Mummer's own model in the Mummer's own pose: nothing tells them apart.
    /// F1, World: Blender court switches between the two.
    public partial class ArenaApp
    {
        static bool courtBlenderRead, courtBlender;

        internal static bool CourtBlender
        {
            get
            {
                if (!courtBlenderRead)
                {
                    courtBlenderRead = true;
                    courtBlender = PlayerPrefs.GetInt("court_blender", 1) != 0;
                }
                return courtBlender;
            }
            set
            {
                courtBlenderRead = true;
                courtBlender = value;
                PlayerPrefs.SetInt("court_blender", value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        enum CourtAct { Guard, Wind, Leap, Salute, Reel, Low, Broken }

        /// How one stands: places in the figure's frame, the right hand (his sword's, -y) first. Eased one by one (CourtEase).
        struct CourtPose
        {
            public Vector3 Right, Left;   // his hands' middles
            public Vector3 Blade, Off;    // the way what each holds points; an empty left hand's fingers
            public Vector3 Palm;          // an empty left hand's back
            public Vector3 Front, Rear;   // his ankles, the sword's side first
            public Vector3 Body;          // lean, twist, tip
            public Vector3 Head;          // nod, look, tilt
            public Vector3 Hips;          // moved by
        }

        /// What it is doing, from the same fields as MsCourt.
        static CourtAct CourtDoes(Enemy e)
        {
            var d = e.Duel;
            bool line = d != null && d.Dash != DuelDash.None;
            switch (e.Type)
            {
                case EnemyType.Fencer: case EnemyType.Mummer: case EnemyType.MummerCopy: return e.Phase == 1 ? CourtAct.Wind : e.Phase == 2 ? CourtAct.Leap : CourtAct.Guard;
                case EnemyType.Second: case EnemyType.Marshal: return e.Winding ? CourtAct.Wind : CourtAct.Guard;
                case EnemyType.Parrier:
                    byte st = Game.RiotState(e);
                    return st == Game.RiotStaggered ? CourtAct.Reel : Game.RiotCrack(e) >= Game.RiotCracked ? CourtAct.Broken : st == Game.RiotWinding ? CourtAct.Wind : st == Game.RiotLunging ? CourtAct.Leap : st == Game.RiotLow ? CourtAct.Low : CourtAct.Guard;
            }
            return d != null && d.StaggerT > 0f ? CourtAct.Reel : d != null && d.SaluteT > 0f ? CourtAct.Salute : !line ? CourtAct.Guard : d.DashWarn > 0f ? CourtAct.Wind : CourtAct.Leap;
        }

        /// A fencer's own moves: side on behind his blade, drawn back over his rear leg, at full length, saluting, thrown off balance.
        static CourtPose CourtFence(CourtAct act, float breath, float t)
        {
            var p = new CourtPose
            {
                Right = V3(14f, -9.5f, 26f + 0.5f * breath), Blade = V3(1f, 0.12f, 0.10f), Left = V3(-9f, 13.5f, 40f + 0.4f * breath), Off = V3(0.75f, -0.35f, 0.55f), Palm = V3(-0.35f, -0.75f, 0.1f),
                Front = V3(6.4f, -5.6f, 4.1f), Rear = V3(-6.8f, 7.4f, 4.1f), Body = V3(0.05f, 0.38f, 0f), Head = V3(0f, -0.32f, 0f), Hips = V3(0f, 0f, 0.3f * breath - 0.4f),
            };
            switch (act)
            {
                case CourtAct.Wind:
                    p.Right = V3(-2f, -13.5f, 31f); p.Blade = V3(1f, 0.30f, 0.02f); p.Left = V3(9f, 11f, 33f); p.Off = V3(0.9f, -0.2f, 0.3f); p.Palm = V3(-0.2f, 0.3f, 0.9f);
                    p.Front = V3(8f, -5f, 4.1f); p.Body = V3(-0.14f, 0.70f, 0f); p.Head = V3(-0.06f, -0.62f, 0f); p.Hips = V3(-3.6f, 0f, -3.2f);
                    break;
                case CourtAct.Leap:
                    p.Right = V3(24f, -3.5f, 26f); p.Blade = V3(1f, 0f, 0f); p.Left = V3(-13f, 11f, 33f); p.Off = V3(-0.85f, 0.2f, 0.3f); p.Palm = V3(0f, 0.3f, 0.9f);
                    p.Front = V3(13.5f, -4f, 4.1f); p.Rear = V3(-12.5f, 6.5f, 5.2f); p.Body = V3(0.42f, 0.62f, 0f); p.Head = V3(-0.26f, -0.50f, 0f); p.Hips = V3(3.5f, 0f, -4f);
                    break;
                case CourtAct.Salute:
                    p.Right = V3(10f, -2.6f, 29.5f); p.Blade = V3(0.10f, 0.02f, 1f); p.Left = V3(-4.5f, 12f, 18f); p.Off = V3(-0.2f, 0.1f, -1f); p.Palm = V3(-0.3f, 0.9f, 0f);
                    p.Front = V3(2.4f, -4f, 4.1f); p.Rear = V3(-2f, 4.2f, 4.1f); p.Body = V3(-0.06f, 0.10f, 0f); p.Head = V3(0f, -0.08f, 0f); p.Hips = V3(0f, 0f, 1.2f);
                    break;
                case CourtAct.Reel:
                    float sway = Mathf.Sin(t * 5.2f);
                    p.Right = V3(8f, -17f, 21f + sway); p.Blade = V3(0.70f, -0.35f, -0.42f); p.Left = V3(10.5f, 4.6f, 38f); p.Off = V3(-0.35f, -0.55f, 0.75f); p.Palm = V3(0.9f, 0.1f, 0.4f);
                    p.Front = V3(4.5f, -8.5f, 4.1f); p.Rear = V3(-6f, 8.5f, 4.1f); p.Body = V3(0.24f + 0.08f * Mathf.Sin(t * 3.7f), -0.1f + 0.15f * sway, 0.15f * sway); p.Head = V3(0.28f, 0.1f, -0.08f * sway); p.Hips = V3(-1.5f, 0f, -1.6f);
                    break;
            }
            return p;
        }

        /// How this one stands, doing that.
        CourtPose CourtStance(Enemy e, CourtAct act, float t)
        {
            float breath = Mathf.Sin(t * 2.6f + e.Id), sway = Mathf.Sin(t * 1.7f + e.Id * 1.3f);
            var p = CourtFence(act, breath, t);
            bool guard = act == CourtAct.Guard;
            switch (e.Type)
            {
                case EnemyType.BladeDancer:  // light on her feet, an arm out; drawn back, the sabre wide of her
                    if (guard)
                    {
                        p.Right = V3(11.5f, -13f, 25f + 0.6f * breath); p.Blade = V3(0.96f, 0.20f, 0.16f); p.Left = V3(-3f, 17.5f, 31f + 1.2f * sway); p.Off = V3(0.1f, 0.85f, 0.45f); p.Palm = V3(-0.3f, -0.4f, 0.85f);
                        p.Front = V3(5f, -4.6f, 4.1f); p.Rear = V3(-5.6f, 6.4f, 4.1f); p.Body = V3(0.02f, 0.18f + 0.06f * sway, 0.05f * sway); p.Head = V3(0f, -0.14f, 0f);
                    }
                    else if (act == CourtAct.Wind)
                    {
                        p.Right = V3(-3f, -15.5f, 33f); p.Blade = V3(0.45f, -0.60f, 0.30f); p.Left = V3(12f, 9f, 30f); p.Off = V3(0.95f, -0.15f, 0.2f);
                    }
                    break;
                case EnemyType.Gallant:  // upright, a fist at his hip
                    if (guard)
                    {
                        p.Right = V3(13f, -10.5f, 25f + 0.4f * breath); p.Blade = V3(1f, 0.10f, 0.12f); p.Left = V3(-3f, 12.5f, 20.5f); p.Off = V3(0.2f, -0.75f, -0.6f); p.Palm = V3(-0.4f, 0.8f, -0.5f);
                        p.Front = V3(4.4f, -5f, 4.1f); p.Rear = V3(-4.4f, 5.8f, 4.1f); p.Body = V3(-0.02f, 0.20f, 0f); p.Head = V3(0f, -0.16f, 0f); p.Hips = V3(0f, 0f, 0.3f * breath + 0.3f);
                    }
                    break;
                case EnemyType.Mummer: case EnemyType.MummerCopy:  // creeping, a hand before him
                    if (guard)
                    {
                        p.Right = V3(11f, -12f, 22f + 0.6f * breath); p.Blade = V3(0.95f, 0.30f, 0.10f); p.Left = V3(13f, 8f, 28.5f + 0.8f * sway); p.Off = V3(0.75f, -0.30f, 0.55f); p.Palm = V3(-0.6f, 0.1f, 0.75f);
                        p.Front = V3(4.8f, -5f, 4.1f); p.Rear = V3(-5.6f, 6f, 4.1f); p.Body = V3(0.20f, 0.10f + 0.05f * sway, 0f); p.Head = V3(-0.04f, -0.08f, 0.10f * sway); p.Hips = V3(-0.8f, 0f, -1.6f + 0.3f * breath);
                    }
                    break;
                case EnemyType.Parrier: CourtParry(ref p, act, breath, Mathf.Max(0f, LungeWindT(e, t)), t); break;
                case EnemyType.Second:  // a fan of daggers before him; winding up, over his shoulder, a dagger pointing the way
                    p.Front = V3(4.6f, -4.8f, 4.1f); p.Rear = V3(-4.8f, 5.6f, 4.1f); p.Head = V3(0f, -0.14f, 0f);
                    if (guard)
                    {
                        p.Right = V3(12.5f, -9f, 26f + 0.5f * breath); p.Blade = V3(0.92f, 0.10f, 0.38f); p.Left = V3(8.5f, 10.5f, 23.5f); p.Off = V3(0.9f, -0.35f, 0.2f); p.Body = V3(0.04f, 0.14f, 0f);
                    }
                    else
                    {
                        p.Right = V3(-4f, -14f, 37f); p.Blade = V3(0.62f, -0.15f, 0.77f); p.Left = V3(15f, 5f, 29f); p.Off = V3(1f, -0.05f, 0.05f); p.Body = V3(-0.12f, -0.42f, 0f); p.Head = V3(-0.04f, 0.38f, 0f);
                        p.Front = V3(-3.4f, -5.6f, 4.1f); p.Rear = V3(6f, 4.6f, 4.1f); p.Hips = V3(-1.4f, 0f, -0.8f);
                    }
                    break;
                case EnemyType.Marshal:  // a hand behind his back; the baton raised to draw his circle
                    p.Front = V3(3f, -4.6f, 4.1f); p.Rear = V3(-3.4f, 4.8f, 4.1f); p.Head = V3(0f, -0.08f, 0f); p.Left = V3(-6.5f, 5.5f, 21.5f); p.Off = V3(0.1f, -0.95f, -0.2f); p.Palm = V3(-0.95f, 0f, 0.1f);
                    if (guard)
                    {
                        p.Right = V3(11f, -9.5f, 25.5f + 0.4f * breath); p.Blade = V3(0.92f, 0.22f, 0.32f); p.Body = V3(-0.04f, 0.10f, 0f); p.Hips = V3(0f, 0f, 0.3f * breath + 0.5f);
                    }
                    else
                    {
                        p.Right = V3(4f, -10.5f, 43f); p.Blade = V3(0.25f, 0.06f + 0.10f * Mathf.Sin(t * 9f), 1f); p.Body = V3(-0.12f, 0.16f, 0.04f); p.Head = V3(-0.10f, -0.10f, 0f); p.Hips = V3(0f, 0f, 0.9f);
                    }
                    break;
                case EnemyType.Harlequin:  // arms flung wide, never still; before a crossing, both blades ahead of him
                    p.Front = V3(3.6f, -6.4f, 4.1f); p.Rear = V3(-1.8f, 6.8f, 4.1f); p.Palm = V3(0f, 0f, 1f);
                    float hop = Mathf.Abs(Mathf.Sin(t * 2.2f + e.Id));
                    if (guard)
                    {
                        p.Right = V3(6f, -18f, 27f + 1.5f * hop); p.Left = V3(6f, 18f, 27f + 1.5f * hop); p.Blade = V3(0.55f, -0.62f, 0.34f); p.Off = V3(0.55f, 0.62f, 0.34f);
                        p.Body = V3(0.05f, 0.08f * sway, 0.09f * sway); p.Head = V3(0.02f, 0.10f * sway, -0.20f * sway); p.Hips = V3(0f, 0f, 0.9f * hop - 1f);
                    }
                    else if (act == CourtAct.Wind)
                    {
                        float shake = 0.4f * Mathf.Sin(t * 50f);
                        p.Right = V3(9f, -13f + shake, 29f); p.Left = V3(9f, 13f - shake, 29f); p.Blade = V3(0.94f, -0.24f, 0.22f); p.Off = V3(0.94f, 0.24f, 0.22f);
                        p.Front = V3(5f, -8f, 4.1f); p.Rear = V3(-4f, 8f, 4.1f); p.Body = V3(0.22f, 0f, 0f); p.Head = V3(-0.16f, 0f, 0f); p.Hips = V3(-2.5f, 0f, -3.6f);
                    }
                    else
                    {
                        p.Right = V3(20f, -9f, 27f); p.Left = V3(20f, 9f, 27f); p.Blade = V3(1f, -0.07f, 0.04f); p.Off = V3(1f, 0.07f, 0.04f);
                        p.Front = V3(11f, -5f, 4.1f); p.Rear = V3(-11f, 6f, 5.2f); p.Body = V3(0.46f, 0.12f, 0f); p.Head = V3(-0.30f, -0.08f, 0f); p.Hips = V3(2f, 0f, -3.4f);
                    }
                    break;
            }
            return p;
        }

        /// The Parrier behind his buckler, the main-gauche back; drawn in and trembling, thrust out with all his weight, sunk low, gone.
        static void CourtParry(ref CourtPose p, CourtAct act, float breath, float wind, float t)
        {
            p.Front = V3(-3.6f, -6.4f, 4.1f); p.Rear = V3(5f, 5.6f, 4.1f); p.Palm = V3(0f, 0f, 1f);  // (his buckler's side first)
            p.Left = V3(13f, 4.5f, 27.5f + 0.4f * breath); p.Off = V3(1f, 0.05f, 0.12f); p.Right = V3(6f, -14.5f, 24f); p.Blade = V3(0.86f, 0.10f, 0.42f);
            p.Body = V3(0.06f, -0.22f, 0f); p.Head = V3(0f, 0.18f, 0f); p.Hips = V3(0f, 0f, -0.8f + 0.3f * breath);
            switch (act)
            {
                case CourtAct.Wind:
                    float shake = wind > 0.7f ? 0.6f * Mathf.Sin(t * 60f) * (wind - 0.7f) / 0.3f : 0f;
                    p.Left = V3(9f, 6f + shake, 30f); p.Body = V3(-0.10f, -0.45f, 0f); p.Head = V3(0f, 0.40f, 0f); p.Hips = V3(-3.4f, 0f, -3f); p.Right = V3(-3f, -14.5f, 27f);
                    break;
                case CourtAct.Leap:
                    p.Left = V3(19f, 2f, 28f); p.Off = V3(1f, 0f, 0.05f); p.Rear = V3(11f, 4.4f, 4.1f); p.Front = V3(-10.5f, -6.5f, 5f); p.Body = V3(0.40f, -0.40f, 0f); p.Head = V3(-0.24f, 0.36f, 0f); p.Hips = V3(2.5f, 0f, -3.4f); p.Right = V3(-8f, -15f, 27f);
                    break;
                case CourtAct.Low:
                    p.Left = V3(13f, 7f, 18f); p.Off = V3(0.80f, 0.15f, -0.50f); p.Body = V3(0.24f, -0.10f, 0f); p.Head = V3(-0.04f, 0.08f, 0f); p.Hips = V3(0f, 0f, -1.8f + 0.7f * breath);
                    break;
                case CourtAct.Reel:
                    float sway = Mathf.Sin(t * 14f);
                    p.Left = V3(-4f, 15.5f, 27f + sway); p.Off = V3(0.4f, 0.7f, 0.5f); p.Right = V3(3f, -17f, 22f - sway); p.Blade = V3(0.6f, -0.5f, -0.5f); p.Body = V3(-0.20f, 0.10f * sway, 0.10f * sway); p.Head = V3(0.22f, 0f, 0.10f * sway); p.Hips = V3(-2f, 0f, -1.6f);
                    break;
                case CourtAct.Broken:  // the main-gauche alone, held out before him
                    p.Front = V3(5f, -5.6f, 4.1f); p.Rear = V3(-4.6f, 6.4f, 4.1f); p.Right = V3(14.5f, -8f, 26.5f); p.Blade = V3(1f, 0.10f, 0.12f); p.Left = V3(-2f, 14f, 21f + 0.6f * breath); p.Off = V3(0.5f, 0.2f, -0.85f); p.Body = V3(0.16f, 0.30f, 0f); p.Head = V3(-0.04f, -0.24f, 0f);
                    break;
            }
        }

        static float CourtRate(CourtAct a) => a == CourtAct.Leap ? 38f : a == CourtAct.Wind || a == CourtAct.Reel ? 18f : 11f;

        /// The courtier's model in place of its figure; false: none, or switched off.
        bool BmCourt(Enemy e, float t)
        {
            var type = e.Type == EnemyType.MummerCopy ? EnemyType.Mummer : e.Type;
            bmM = CourtBlender ? BmModel.Get(type.ToString()) : null;
            if (bmM == null)
                return false;
            bmLv = BmLevel;
            bmTint = Rgba.White; bmHot = default(Rgba); bmRoot = BmBone.Root;
            var act = CourtDoes(e);
            if (act == CourtAct.Reel && type == EnemyType.Gallant)
            {
                bmHot = CourtCrimson.WithAlpha(0.9f); bmTint = new Rgba(1.08f, 0.78f, 0.82f);  // (open to be struck: flushed crimson)
            }
            var p = CourtStance(e, act, t);
            CultEaseFor(e, t, CourtRate(act));
            p.Right = CultEase(0, p.Right); p.Left = CultEase(1, p.Left); p.Blade = CultEase(2, p.Blade.normalized); p.Off = CultEase(3, p.Off.normalized); p.Palm = CultEase(4, p.Palm.normalized);
            p.Front = CultEase(5, p.Front); p.Rear = CultEase(6, p.Rear); p.Body = CultEase(7, p.Body); p.Head = CultEase(8, p.Head); p.Hips = CultEase(9, p.Hips);
            bool planted = act != CourtAct.Guard && act != CourtAct.Low && act != CourtAct.Broken;
            float wide = type == EnemyType.Parrier || type == EnemyType.Harlequin ? 10f : type == EnemyType.Gallant || type == EnemyType.Marshal ? 9.1f : 8.7f;
            MsWalk(e, out float swing, out float amt, out V2 mv);
            if (planted)
                amt = 0f;
            Vector3 drop = p.Hips + V3(0f, 0f, 0.8f * Mathf.Abs(swing) * amt);
            var hips = bmRoot.Turn(V3(0f, 0f, 17f), p.Body.x * 0.25f, p.Body.y * 0.4f, 0f, drop);
            var body = hips.Turn(V3(0f, 0f, 18.5f), p.Body.x * 0.75f, p.Body.y * 0.6f, p.Body.z + 0.03f * swing * amt);
            var head = body.Turn(V3(0.4f, 0f, 36f), p.Head.x - p.Body.x * 0.6f, p.Head.y, p.Head.z);
            BmHang("hips", hips);
            BmHang("body", body);

            // legs: short steps the way it goes
            for (int s = -1; s <= 1; s += 2)
            {
                float k = swing * s * 6f * amt, up = Mathf.Max(0f, Mathf.Cos(swing * 1.57f)) * (s * swing > 0f ? 3f : 0f) * amt, yaw = s < 0 ? -0.05f : Mathf.Clamp(p.Body.y * 1.6f, -0.2f, 0.8f);
                Vector3 toe = V3(Mathf.Cos(yaw), Mathf.Sin(yaw), 0f), foot = (s < 0 ? p.Front : p.Rear) + V3(mv.X * k, mv.Y * k, up);
                foot = BmLimb(CourtSide("thigh", s), CourtSide("shin", s), 9.2f, 8.4f, hips.At(V3(0f, s * 3.9f, 16.8f)), foot, toe + V3(0f, 0f, 0.1f), out _, -1f);
                BmHang(CourtSide("foot", s), BmBone.Along(foot, toe - V3(0f, 0f, 0.07f * up), Vector3.forward));
            }

            // cloth, trailing what it does
            Vector3 trail = V3(-mv.X, -mv.Y, 0f) * (5f * amt) + (act == CourtAct.Leap ? V3(-19f, 2f, 10f) : act == CourtAct.Wind ? V3(3f, 0f, 0f) : Vector3.zero);
            float wave = act == CourtAct.Leap ? 1.5f : 0.6f + 0.6f * amt, c = t + e.Id;
            BmCloth("tails", hips, V3(0f, 0f, 17.8f), trail * 0.5f, 0.6f * wave, c, 1f, 0.6f, 0f, type == EnemyType.Harlequin ? 1f : -1.4f);
            if (bmM.Has("cape"))
                BmCloth("cape", body, V3(-3f, 0f, 35.5f), trail, wave, c, 1f, 0.8f);
            BmHang("head", head, 0.3f);
            if (bmM.Has("plume"))
                BmCloth("plume", head, V3(0f, 0f, 48f), trail * 0.3f, 0.8f * wave, c, 1f, 0f, 0f, 0.6f);

            if (bmM.Has("mantle"))
                BmCloth("mantle", body, V3(0f, 0f, 35.5f), trail * 0.2f, 0.4f * wave, c, 1f, 0.3f, 0f, 1f);

            // arms, and what they hold
            int crack = type == EnemyType.Parrier ? Game.RiotCrack(e) : 0;
            for (int s = 1; s >= -1; s -= 2)
            {
                Vector3 sh = body.At(V3(0.2f, s * wide, 32f)), way = (s > 0 ? p.Off : p.Blade).normalized;
                Vector3 h = BmLimb(CourtSide("upper", s), CourtSide("fore", s), 9f, 12f, sh, (s > 0 ? p.Left : p.Right) + V3(0f, 0f, drop.z), V3(-0.5f, s, act == CourtAct.Leap && s < 0 ? -0.2f : -0.9f), out Vector3 end);
                if (bmM.Has("pad"))
                {
                    float shrug = Mathf.Clamp((h.z - sh.z) / 16f, -0.1f, 1f);
                    BmHang("pad", (s > 0 ? body : body.Mirror()).Turn(V3(0f, 6f, 33f), 0f, 0f, 0.45f * shrug, V3(0f, 0f, 1.4f * Mathf.Max(0f, shrug))), 1.4f);
                }
                string holds = s < 0 ? (type == EnemyType.Second ? "fan" : type == EnemyType.Marshal ? "baton" : "blade") : type == EnemyType.Second ? "dagger" : type == EnemyType.Harlequin ? "blade" : type == EnemyType.Parrier ? "buckler" : null;
                if (holds == null)
                {
                    BmHang("palm", BmBone.Along(h, way, p.Palm), 0.3f);
                    continue;
                }
                Vector3 grip = holds == "buckler" ? V3(0f, 0.4f, 1f) : way;  // (its bar is upright)
                var fist = BmBone.Along(h, end, grip - end * Vector3.Dot(grip, end) + V3(0f, 0f, 0.3f));
                BmHang("fist", s > 0 ? fist.Mirror() : fist, 0.3f);
                if (holds == "buckler" && crack >= Game.RiotCracked)
                    continue;  // (shattered)
                var held = BmBone.Along(h, way, Mathf.Abs(way.z) > 0.9f ? V3(1f, 0f, 0f) : Vector3.forward);
                BmHang(holds, held, 0.4f);
                for (int k = 1; holds == "buckler" && k <= Mathf.Min(3, crack); k++)
                    BmHang(k == 1 ? "crack1" : k == 2 ? "crack2" : "crack3", held, 0.6f);
            }
            return true;
        }

        /// A limb's group: the Harlequin's right ones are of the other colour.
        string CourtSide(string limb, int s) => s < 0 && bmM.Has("upperR") ? CourtRight[System.Array.IndexOf(CourtLeft, limb)] : limb;

        static readonly string[] CourtLeft = { "upper", "fore", "thigh", "shin", "foot" }, CourtRight = { "upperR", "foreR", "thighR", "shinR", "footR" };
    }
}
