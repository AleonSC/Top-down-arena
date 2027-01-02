using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Where each number of the Duelist's poses is (Tools/Blender/duelist_moves.py, CHANNELS; BossMoves.cs plays them): places and ways in the figure's
    /// frame, turned by `Way` as he spins. What's loose is his cape, on his chest, then his coat's tails, on his hips.
    static class DuelClips
    {
        public const int At = 0, Hip = 3, Chest = 6, Head = 9, R = 12, Rod = 15, ElbowR = 18, L = 21, Palm = 24, PalmUp = 27, ElbowL = 30, FootR = 33, FootL = 38, Mask = 43, Walk = 44, Hot = 45, Way = 46;
        public const int CapeRows = 7, TailRows = 4;  // (as many of each sheet's as are drawn; the tails' first is their waistband, which the file leaves out)

        /// Null when the file isn't there (he's posed in code instead: BmDuelist).
        public static BossClips Get() => BossClips.Get("DuelistMoves");
    }

    public partial class ArenaApp
    {
        /// The motion of the Duelist, or of one of his decoys.
        sealed class DlMotion : BossMotion
        {
            public DuelTurn Turn;
            public DuelDash Dash;          // his last dash, and how long since it ended
            public float Landed = 99f;
            public int Parried = -1;       // the parries seen; since the last one shown, and which it was
            public float Parry = 99f;
            public string Flick = "ParryC";
            public bool Fan, WasFan;       // whether the volley to come is a fan, and whether the last one was
            public float Spun;             // how far he has whirled
            public V2 Last;
            public BossMotion Cape;        // the one he has thrown off, in the air: where he stood, and faced, as he let go of it
            public V2 CapeAt;
            public float CapeFace;
        }

        const float DlSettled = 0.43f, DlVanish = 0.5f, DlFlurry = 4f, DlFlurryEnd = 3.4f, DlMaskTurn = 0.62f, DlParryEvery = 0.15f, DlLetGo = 0.55f, DlThrown = 0.77f;  // (duelist_moves.py's times: a volley's round and when he's back on guard after one, and so on for the rest)

        /// Whether he plays Blender's moves, in the 3D view.
        static bool DlMoves => BossBlender && DuelClips.Get() != null && BmModel.Get("Duelist") != null;

        float DuelFacing(Enemy e, float t) => DlMoves ? DlMotionOf(e, t).Face : MaestroPoseOf(e, t).Face;

        /// His motion this frame: worked out the first time it's asked for.
        DlMotion DlMotionOf(Enemy e, float t)
        {
            var s = BossMotionOf<DlMotion>(e, DuelClips.Get());
            if (!s.Tick(t))
                return s;
            float at = t + e.Id * 0.37f, face = e.Facing, quick = 11f, was = s.Face;
            bool along = false;
            if ((e.Disp - s.Last).LengthSq > 90f * 90f)  // (he's elsewhere: not turning there)
                s.Face = s.Aim = face;
            s.Last = e.Disp;
            string clip = e.Type == EnemyType.Decoy ? DlDecoyClip(e, s, t, ref at) : BossShowClip(e, ref at, ref face) ?? (e.Duel == null || game.IsSpawning(e) ? s.Round("Stand", ref at) : DlClip(e, e.Duel, s, t, ref at, ref face, ref quick, ref along));
            s.Look(face, quick, along);
            s.Spun = clip == "Whirl" ? s.Spun + Mathf.Clamp(MathX.WrapPi(s.Face - was), 0f, 0.5f) : 0f;
            s.Play(clip, at, clip == "Stand" ? 0.24f : clip.StartsWith("Parry") ? 0.03f : clip == "Flight" || clip == "Cross" || clip == "Land" || clip == "Skid" || clip == "Rake" || clip == "Reel" ? 0.04f
                : clip == "CrossUp" || clip == "Unveil" ? 0.02f : clip == "Whirl" ? 0.2f : clip.StartsWith("To") || clip == "Throw" ? 0.12f : 0.10f);
            return s;
        }

        /// A decoy: one of the Masquerade's four does as the others do, in its turn; one he left behind him opens the cape he went into.
        string DlDecoyClip(Enemy e, DlMotion s, float t, ref float at)
        {
            int slot = game.MaskSlotOf(e, out var d);
            if (slot >= 0)
                return DlMaskClip(d, s, slot, ref at);
            if (decoySeen.TryGetValue(e.Id, out var seen) && t - seen.At < 0.3f + s.Clips["Unveil"].Len)
            {
                at = Mathf.Max(0f, t - seen.At - 0.3f);
                return "Unveil";
            }
            return s.Round("Stand", ref at);
        }

        /// The Masquerade: a whirl as they part, then each whips its blade over and out when its own place's turn comes.
        string DlMaskClip(DuelState d, DlMotion s, int slot, ref float at)
        {
            float every = 4f * d.ShotEvery, left = d.ShotIn + ((slot - d.MaskShot) & 3) * d.ShotEvery;
            s.Count(left, every, (int)d.Turn, false);
            float into = s.ShotAt(left, every, d.TurnT + left < d.TurnLen, 0.62f, s.Clips["Flick"].Len, out bool winding);
            if (d.TurnT < DlMaskTurn && !(winding && left < 0.3f))
            {
                at = d.TurnT;
                return "Split";
            }
            if (s.Shot > 90f && !winding)
                return s.Round("Stand", ref at);
            at = into;
            return "Flick";
        }

        /// What he's doing, as a clip and how far into it; which way he faces, how quickly he turns there, and whether he goes round with it as it moves.
        string DlClip(Enemy e, DuelState d, DlMotion s, float t, ref float at, ref float face, ref float quick, ref bool along)
        {
            bool rest = d.Turn == DuelTurn.Rest, last = d.Stage == DuelStage.LastStand;
            float left = d.TurnLen - d.TurnT, since = DuelLastSince(e, t);  // (of the turn; into his last stand)
            if (d.Turn != s.Turn)
            {
                s.Turn = d.Turn;
                if (!rest)
                    s.Shots = 0;
            }
            s.Landed += s.Dt; s.Parry += s.Dt;
            if (d.Dash != DuelDash.None)
            {
                s.Dash = d.Dash; s.Landed = d.DashWarn > 0f ? 99f : 0f;
            }
            if (d.TransT > 0f)
            {
                s.Landed = 99f; quick = 8f;
                at = Game.DuelTransTime - d.TransT;
                return d.TransTo == DuelStage.Masquerade ? "ToMask" : "ToDeath";
            }
            if (d.StaggerT > 0f)
            {
                s.Landed = 99f; quick = 0f;
                at = Game.StaggerTime - d.StaggerT;
                return "Reel";
            }
            if (d.Dash != DuelDash.None)
            {
                face = d.DashAng; quick = 30f;
                if (d.DashWarn > 0f)
                {
                    bool cross = d.Dash == DuelDash.Cross;
                    float warn = cross ? Game.CrossWarn : d.Turn == DuelTurn.LungeChain ? Game.ChainWarn : Game.DuelLungeWarn;
                    string up = cross ? "CrossUp" : "Coil";
                    at = s.Clips[up].Len * Mathf.Clamp01(1f - d.DashWarn / warn);
                    return up;
                }
                at = t;
                return s.Round(d.Dash == DuelDash.Cross ? "Cross" : "Flight", ref at);
            }
            if (d.SaluteT > 0f)
            {
                quick = 16f;
                at = s.Clips["Salute"].Len * Mathf.Clamp01(1f - d.SaluteT / (last ? Game.SaluteTellLast : Game.SaluteTell));
                return "Salute";
            }
            var next = Game.DuelTurnBeside(d, 1);
            // into his cape, just before he's elsewhere
            float gone = rest && (next == DuelTurn.Blink || next == DuelTurn.Crossing) ? left : 99f;
            if (d.Turn == DuelTurn.Crossing)
                foreach (float a in Game.CrossAt)
                    gone = a > d.TurnT ? Mathf.Min(gone, a - d.TurnT) : gone;
            if (gone < (s.Clip == "Guard" || s.Clip == "Vanish" && s.At > 0.2f ? 0.24f : DlVanish))  // (from his guard, the cape's in his hand already)
            {
                at = DlVanish - gone; quick = 5f;
                return "Vanish";
            }
            if (d.Turn == DuelTurn.Blink && d.TurnT < s.Clips["Unveil"].Len)
            {
                at = d.TurnT;
                return "Unveil";
            }
            // the end of a dash
            string end = s.Dash == DuelDash.Cross ? "Skid" : s.Dash == DuelDash.Salute && !d.Connected ? "Rake" : "Land";
            if (s.Landed < (last ? 0.32f : s.Clips[end].Len))
            {
                at = s.Landed; quick = end == "Skid" ? 7f : end == "Rake" ? 24f : s.Landed < 0.2f ? 0f : 6f;
                return end;
            }
            if (last)
            {
                if (since < DlLetGo)
                {
                    s.CapeAt = e.Disp; s.CapeFace = s.Face;
                }
                if (since < DlThrown)
                {
                    at = since;
                    return "Throw";
                }
                // his blade out along the nearest of the spiral's three arms, round with it
                const float Third = MathX.Tau / 3f;
                face = d.Arm - 1.396f;  // (80 degrees to his right)
                face += Mathf.Round(MathX.WrapPi(s.Face - face) / Third) * Third;
                quick = 10f; along = s.Clip == "Whirl" && Mathf.Abs(MathX.WrapPi(face - s.Aim)) < 0.7f;
                at = s.Spun / MathX.Tau * s.Clips["Whirl"].Len;
                return s.Round("Whirl", ref at);
            }
            if (d.Turn == DuelTurn.Guard || rest && next == DuelTurn.Guard && left < s.Clips["GuardUp"].Len)
            {
                if (rest)
                {
                    at = s.Clips["GuardUp"].Len - left; s.Parried = d.Parried;
                    return "GuardUp";
                }
                quick = 20f;
                if (s.Parried != d.Parried && s.Parry > DlParryEvery)
                {
                    float a = d.ParryAt;  // (+ to his right)
                    string way = a > 0.45f ? "ParryR" : a < -0.45f ? "ParryL" : "ParryC";
                    s.Flick = s.Parry > 0.5f || way != s.Flick ? way : way == "ParryC" ? "ParryR" : "ParryC";  // (never the same twice running)
                    s.Parry = 0f; s.Parried = d.Parried;
                }
                if (s.Parry < s.Clips[s.Flick].Len)
                {
                    at = s.Parry;
                    return s.Flick;
                }
                at = d.TurnT;
                return s.Round("Guard", ref at);
            }
            s.Parried = d.Parried;
            if (d.Turn == DuelTurn.Masquerade)
                return DlMaskClip(d, s, d.RealSlot, ref at);
            if (d.Turn == DuelTurn.Flurry && d.TurnT < DlFlurryEnd || rest && next == DuelTurn.Flurry && left < 0.5f)
            {
                at = rest ? DlFlurry - left : d.TurnT; quick = 16f;
                return s.Round("Flurry", ref at);
            }
            bool volleys = d.Turn == DuelTurn.Volleys, before = rest && next == DuelTurn.Volleys, after = rest && Game.DuelTurnBeside(d, -1) == DuelTurn.Volleys;
            if (!volleys && !before && !after)
                return s.Round("Stand", ref at);
            if (s.Count(d, (int)d.Turn, rest))
                s.WasFan = s.Fan;
            s.Fan = d.Fan;
            float into = after && !before ? s.Shot : s.ShotAt(d, before, DlSettled, "Thrust", out bool winding);
            bool ahead = into > DlSettled;
            if (s.Shot > (after ? DlSettled : 90f) && !ahead)
                return s.Round("Stand", ref at);
            if (ahead && (d.Fan || d.ShotIn < Game.RedWarnTime))
                quick = d.Fan ? 11f : 2f;  // (the lane is out: it stays where it is)
            at = into;
            return (ahead ? s.Fan : s.WasFan) ? "Fan" : "Thrust";
        }

        // --- Drawn from the moves ------------------------------------------------------------------------------------------------

        void DlFigure(Enemy e, MaestroPose m, float t)
        {
            var s = DlMotionOf(e, t);
            var v = s.V;
            MsWalk(e, out float swing, out float amt, out V2 mv);
            amt *= Mathf.Clamp01(v[DuelClips.Walk]);
            bool last = m.Last;
            Rgba lit = m.Worn ? DuelCrimson : DuelSteel;
            bmRoot = BmBone.Root.Turn(Vector3.zero, 0f, Mathf.Atan2(v[DuelClips.Way + 1], v[DuelClips.Way]));
            Vector3 hip = s[DuelClips.Hip], rib = s[DuelClips.Chest], look = s[DuelClips.Head], by = s[DuelClips.At];
            var hips = bmRoot.Turn(V3(0f, 0f, 17f), hip.x, hip.y, hip.z, by);
            var body = hips.Turn(V3(0f, 0f, 18.5f), rib.x, rib.y, rib.z);
            var head = bmRoot.Turn(Vector3.zero, look.x, look.y, look.z);  // (its own way to look, whatever his back does)
            head.O = body.At(V3(0.4f, 0f, 37.4f)) - head.Way(V3(0.4f, 0f, 37.4f));
            BmHang("hips", hips);
            BmHang("body", body);

            for (int k = -1; k <= 1; k += 2)
            {
                int f = k < 0 ? DuelClips.FootR : DuelClips.FootL;
                float step = MsFoot(k, 6.5f, 3.9f, amt, out float up), down = v[f + 3], yaw = v[f + 4];
                Vector3 foot = bmRoot.At(s[f] + V3(mv.X * step, mv.Y * step, up)), toe = bmRoot.Way(V3(Mathf.Cos(yaw) * Mathf.Cos(down), Mathf.Sin(yaw) * Mathf.Cos(down), -Mathf.Sin(down)));
                foot = BmLimb("thigh", "shin", 9.6f, 8.6f, hips.At(V3(0f, k * 4.4f, 17.4f)), foot, V3(toe.x, toe.y, 0.1f), out _, -1f);
                BmHang(k < 0 ? "footR" : "footL", BmBone.Along(foot, toe - V3(0f, 0f, 0.07f * up), bmRoot.Way(V3(Mathf.Sin(down) * Mathf.Cos(yaw), Mathf.Sin(down) * Mathf.Sin(yaw), Mathf.Cos(down)))));
            }

            Vector3 trail = bmRoot.Way(V3(-mv.X, -mv.Y, 0f)) * (6f * amt);
            DlHung(s, "tails", hips, DuelClips.CapeRows - 1, trail * 0.4f, 0f);
            if (!last)
                DlHung(s, "cape", body, 0, trail, m.Worn ? 0.2f : 0f);
            else if (m.LastSince < s.Clips["Throw"].Len)
                DlCapeOff(e, s, m.LastSince, body, t);

            // his head: the mask on, lifted aside, cracked, or half of it gone
            BmHang("head", head, 0.3f);
            float aside = Mathf.Clamp01(v[DuelClips.Mask]), fall = last ? Mathf.Clamp01((m.LastSince - 0.3f) / 0.8f) : 0f;
            if (aside > 0.02f || fall > 0f)
            {
                bmHot = (last ? DuelCrimson : DuelViolet).Mix(Rgba.White, 0.2f).WithAlpha(1f);
                BmHang("face", head, 0.5f);
                bmHot = default(Rgba);
            }
            var mask = head.Turn(V3(5f, 0f, 42f), 0f, 0.5f * aside, 0f, V3(4.5f, 9.5f, -1f) * aside);
            BmHang("maskL", mask, 0.8f);
            if (fall <= 0f)
                BmHang("maskR", mask, 0.8f);
            else if (fall < 1f)  // its sword side breaking away
                BmHang("maskR", head.Turn(V3(5f, -2f, 42f), 2.2f * fall, -1.2f * fall, -1.6f * fall, V3(5f * fall, -7f * fall, 4f * fall - 40f * fall * fall)), 1.2f);
            if (m.Worn && fall <= 0f)
                BmHang("crack", mask, 0.8f);

            // his arms: the free hand, the rapier
            for (int k = 1; k >= -1; k -= 2)
            {
                Vector3 sh = body.At(V3(0.2f, k * 10.8f, 33.2f)), h = bmRoot.At(s[k > 0 ? DuelClips.L : DuelClips.R]);
                if (k > 0 && aside > 0f)
                    h = Vector3.Lerp(h, mask.At(V3(4.5f, 6.4f, 40.5f)), aside);
                h = BmLimb("upper", "fore", 10.4f, 12.6f, sh, h, bmRoot.Way(s[k > 0 ? DuelClips.ElbowL : DuelClips.ElbowR]), out Vector3 end);
                float shrug = Mathf.Clamp((h.z - sh.z) / 16f, -0.15f, 1f);
                BmHang(k > 0 ? "padL" : "padR", body.Turn(V3(0f, k * 7f, 34f), 0f, 0f, k * 0.5f * shrug, V3(0f, 0f, 1.6f * Mathf.Max(0f, shrug) + 0.5f)), 1.6f);
                if (k > 0)
                {
                    BmHang("palm", BmBone.Along(h, bmRoot.Way(s[DuelClips.Palm]), bmRoot.Way(s[DuelClips.PalmUp])), 0.3f);
                    continue;
                }
                Vector3 rod = bmRoot.Way(s[DuelClips.Rod]).normalized;
                BmHang("fist", BmBone.Along(h, end, rod - end * Vector3.Dot(rod, end) + V3(0f, 0f, 0.3f)), 0.3f);
                BmHang("rapier", BmBone.Along(h, rod, Mathf.Abs(rod.z) > 0.9f ? bmRoot.X : Vector3.forward), 0.4f);
                Vector3 tip = h + rod * 52f;
                float hot = Mathf.Max(Mathf.Clamp01(v[DuelClips.Hot]), last ? 0.7f : 0f), tw = 0.9f + 0.5f * Mathf.Sin(t * 9f), glow = 1.6f + 1.8f * hot;
                if (hot > 0.05f)
                    MsLimb(h + rod * 6f, tip, 2.2f, 1.5f, lit.WithAlpha((0.32f + 0.08f * Mathf.Sin(t * 14f)) * hot), 7);
                MsGlow(tip.x, tip.y, tip.z, tw, tw, tw, Rgba.White);
                if (hot > 0.05f)
                    MsGlow(tip.x, tip.y, tip.z, glow, glow, glow, lit.WithAlpha(0.5f * hot));
            }
            DlSweep(s, lit);
            MsDuelGhosts(m, t);
        }

        /// His cape as he tears it off for the last stand: in his hand, then flung away where he stood, fading as it comes down.
        void DlCapeOff(Enemy e, DlMotion s, float since, BmBone body, float t)
        {
            BossMotion of = s;
            float a = mAlpha, gone = Mathf.Clamp01((since - 1.15f) / 0.5f);
            if (since >= DlLetGo)
            {
                if (s.Cape == null)
                    s.Cape = new BossMotion { Clips = s.Clips };
                if (s.Cape.Tick(t))
                    s.Cape.Play("Throw", since, 0f);
                of = s.Cape;
                V2 d = (s.CapeAt - e.Disp) * (1f / mU);
                Vector3 hip = of[DuelClips.Hip], rib = of[DuelClips.Chest];
                body = BmBone.Root.Turn(Vector3.zero, 0f, s.Face - s.CapeFace, 0f, V3(d.X * mDir.X + d.Y * mDir.Y, d.X * mSide.X + d.Y * mSide.Y, 0f)).Turn(V3(0f, 0f, 17f), hip.x, hip.y, hip.z, of[DuelClips.At]).Turn(V3(0f, 0f, 18.5f), rib.x, rib.y, rib.z);
            }
            mAlpha *= 1f - gone * gone;
            DlHung(of, "cape", body, 0, Vector3.zero, 0.2f);
            mAlpha = a;
        }

        /// The light his blade leaves where it cuts: from its clip's last tenth of a second, the brighter the faster (and hardly any for a flourish).
        void DlSweep(BossMotion s, Rgba col)
        {
            const int Steps = 14;
            const float Step = 0.0075f;
            var clip = s.Clips[s.Clip];
            Rgba lit = col.Mix(Rgba.White, 0.5f);
            Vector3 wasIn = Vector3.zero, wasMid = Vector3.zero, wasOut = Vector3.zero;
            msPlain = true;
            for (int k = 0; k <= Steps; k++)
            {
                float at = s.At - k * Step;
                if (at < 0f && !clip.Loops)
                    break;
                Vector3 grip = s.Clips.At(clip, at, DuelClips.R), rod = s.Clips.At(clip, at, DuelClips.Rod), way = s.Clips.At(clip, at, DuelClips.Hot);  // (how hot it is, then which way he's turned)
                var on = BmBone.Root.Turn(Vector3.zero, 0f, Mathf.Atan2(way.z, way.y));
                Vector3 a = on.At(grip + rod * 22f), c = on.At(grip + rod * 44f), b = on.At(grip + rod * 52.5f);
                if (k > 0)
                {
                    float hot = Mathf.Clamp01(((b - wasOut).magnitude / Step - 380f) / 700f) * (1f - (k - 0.5f) / Steps) * (0.15f + 0.85f * Mathf.Clamp01(way.x));
                    if (hot > 0.03f)
                    {
                        MsE(wasMid, wasOut); MsE(c, b);
                        MsSheet(lit.WithAlpha(0.72f * hot), 0f, false);
                        MsE(wasIn, wasMid); MsE(a, c);
                        MsSheet(lit.WithAlpha(0.20f * hot), 0f, false);
                    }
                }
                wasIn = a; wasMid = c; wasOut = b;
            }
            msPlain = false;
        }

        // --- His cape and his coat's tails: each corner of the model stands on a spot of the sheet Blender's cloth is, and goes and turns with it ---

        /// A corner's spot: which patch of the sheet (its first node, how far across it and down), how far off it, and which way it faces there.
        struct DlSpot
        {
            public short Node;           // (-1: on his chest, not the sheet)
            public float Kr, Kc;
            public Vector3 Off, T, B, N;
        }

        const int DlFine = 3;             // nodes a step between the kept rows and columns
        readonly Dictionary<BmPart, List<DlSpot>> dlSpots = new Dictionary<BmPart, List<DlSpot>>(), dlSpotsGpu = new Dictionary<BmPart, List<DlSpot>>();
        List<DlSpot> dlOf;                // the group being drawn: its corners' spots (made as it's first drawn), the one it's at,
        bool dlNew;
        int dlNear;                       // the node the last corner was nearest to,
        float dlSpan;                     // how far a patch of the sheet at rest reaches from its first node, at most,
        int dlNext, dlRow, dlRows, dlCols;  // which of the clip's rows are its own, and its nodes down and across,
        BmBone dlOn;                      // what it hangs on,
        Vector3 dlTrail, dlT, dlB, dlN;   // how it trails, the last corner's frame at rest,
        Vector3 dlT1, dlB1, dlN1;         // and now
        float dlRag;
        readonly Vector3[] dlP = new Vector3[19 * 37], dlU = new Vector3[19 * 37], dlV = new Vector3[19 * 37];  // the sheet now: each node's place, which way is down it and out of it
        readonly Vector3[] dlP0 = new Vector3[19 * 37], dlU0 = new Vector3[19 * 37], dlV0 = new Vector3[19 * 37];  // and at rest
        readonly Vector3[] dlKept = new Vector3[8 * 13];
        System.Func<Vector3, float, Vector3> dlCloth;
        System.Func<Vector3, Vector3> dlClothWay;

        void DlHung(BossMotion s, string group, BmBone on, int row, Vector3 trail, float rag)
        {
            var part = bmM.Part(group, bmLv);
            bool cape = group == "cape";
            int rows = cape ? DuelClips.CapeRows : DuelClips.TailRows;
            var spots = gmOn ? dlSpotsGpu : dlSpots;
            dlNew = !spots.TryGetValue(part, out dlOf);
            dlOn = on; dlRow = row; dlRows = (rows - 1) * DlFine + 1; dlCols = (s.Clips.Columns - 1) * DlFine + 1; dlTrail = trail; dlRag = rag; dlNext = 0;
            if (dlNew)
            {
                spots[part] = dlOf = new List<DlSpot>();
                dlNear = 0;
                DlSheet(s, rows, false, dlP0, dlU0, dlV0);
                dlSpan = 0f;
                for (int i = 0; i < (dlRows - 1) * dlCols; i++)
                    if (i % dlCols < dlCols - 1)
                        dlSpan = Mathf.Max(dlSpan, Mathf.Max((dlP0[i + 1] - dlP0[i]).magnitude, Mathf.Max((dlP0[i + dlCols] - dlP0[i]).magnitude, (dlP0[i + dlCols + 1] - dlP0[i]).magnitude)));
            }
            DlSheet(s, rows, true, dlP, dlU, dlV);
            if (dlCloth == null)
            {
                dlCloth = DlClothAt; dlClothWay = DlClothTurn;
            }
            BmPlace(Vector3.zero, Vector3.right, Vector3.forward);
            bmWarp = dlCloth; bmWarpWay = dlClothWay;
            BmDraw(part, 1f, cape ? 0.6f : 0f);
            bmWarp = null; bmWarpWay = null;
        }

        /// The sheet's nodes, smooth between the clip's kept spots: `now`, or at rest.
        void DlSheet(BossMotion s, int rows, bool now, Vector3[] at, Vector3[] down, Vector3[] outward)
        {
            int cols = s.Clips.Columns, keep = 0;
            bool band = dlRow > 0;  // (the tails': their waistband, always where it is, is not among them)
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++, keep++)
                {
                    int i = (dlRow + r) * cols + c;
                    if (band && r == 0)
                    {
                        Vector3 p = s.Clips.Rest[i + cols], q = s.Clips.Rest[i + 2 * cols];
                        dlKept[keep] = V3(p.x * 1.5f - q.x * 0.5f, p.y * 1.5f - q.y * 0.5f, 17.8f);
                        continue;
                    }
                    dlKept[keep] = s.Clips.Rest[i];
                    if (now)
                        dlKept[keep] += V3(s.Loose[i * 3], s.Loose[i * 3 + 1], s.Loose[i * 3 + 2]);
                }
            for (int r = 0; r < dlRows; r++)
                for (int c = 0; c < dlCols; c++)
                {
                    int r1 = Mathf.Min(r / DlFine, rows - 2), c1 = Mathf.Min(c / DlFine, cols - 2);
                    float kr = r / (float)DlFine - r1, kc = c / (float)DlFine - c1;
                    at[r * dlCols + c] = DlCurve(DlAcross(r1 - 1, c1, kc, rows, cols), DlAcross(r1, c1, kc, rows, cols), DlAcross(r1 + 1, c1, kc, rows, cols), DlAcross(r1 + 2, c1, kc, rows, cols), kr);
                }
            for (int r = 0; r < dlRows; r++)
                for (int c = 0; c < dlCols; c++)
                {
                    int i = r * dlCols + c, up = r > 0 ? dlCols : 0, dn = r < dlRows - 1 ? dlCols : 0, a = c > 0 ? 1 : 0, b = c < dlCols - 1 ? 1 : 0;
                    Vector3 u = (at[i + dn] - at[i - up]).normalized, n = Vector3.Cross(u, at[i + b] - at[i - a]).normalized;
                    down[i] = u; outward[i] = n;
                }
        }

        Vector3 DlAcross(int r, int c, float k, int rows, int cols)
        {
            int i = Mathf.Clamp(r, 0, rows - 1) * cols;
            Vector3 b = dlKept[i + c], d = dlKept[i + c + 1], a = c > 0 ? dlKept[i + c - 1] : b * 2f - d, e = c + 2 < cols ? dlKept[i + c + 2] : d * 2f - b;
            return DlCurve(a, b, d, e, k);
        }

        static Vector3 DlCurve(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float k) => b + (c - a + (a * 2f - b * 5f + c * 4f - d + (b * 3f - a - c * 3f + d) * k) * k) * (0.5f * k);

        /// Where a corner is now.
        Vector3 DlClothAt(Vector3 p, float w)
        {
            if (dlNew)
                dlOf.Add(DlSpotOf(p, w));
            var q = dlOf[dlNext++];
            dlT = q.T; dlB = q.B; dlN = q.N;
            if (q.Node < 0)
            {
                dlT1 = q.T; dlB1 = q.B; dlN1 = q.N;
                return dlOn.At(p);
            }
            int i = q.Node;
            float kr = q.Kr, kc = q.Kc, u = (i / dlCols + kr) / (dlRows - 1f);
            if (dlRag > 0f && u > 0.5f)  // (its hem in rags: drawn up, further here than there)
            {
                float across = i % dlCols + kc, r = (u - 0.5f) * 2f * dlRag * (dlRows - 1) * Mathf.Abs(Mathf.Sin(across * 0.9f) + 0.5f * Mathf.Sin(across * 2.3f));
                kr = i / dlCols + kr - r;
                int row = Mathf.Clamp((int)kr, 0, dlRows - 2);
                i = row * dlCols + i % dlCols; kr -= row;
            }
            float a = (1f - kr) * (1f - kc), b = (1f - kr) * kc, c = kr * (1f - kc), d = kr * kc;
            int j = i + dlCols;
            Vector3 at = dlP[i] * a + dlP[i + 1] * b + dlP[j] * c + dlP[j + 1] * d;
            DlFrame(dlU, dlV, i, a, b, c, d, out dlT1, out dlB1, out dlN1);
            Vector3 v = dlOn.At(at + dlT1 * q.Off.x + dlB1 * q.Off.y + dlN1 * q.Off.z) + dlTrail * (u * Mathf.Sqrt(u));
            v.z = Mathf.Max(0.4f, v.z);
            return v;
        }

        Vector3 DlClothTurn(Vector3 d) => dlOn.Way(dlT1 * Vector3.Dot(d, dlT) + dlB1 * Vector3.Dot(d, dlB) + dlN1 * Vector3.Dot(d, dlN));

        void DlFrame(Vector3[] down, Vector3[] outward, int i, float a, float b, float c, float d, out Vector3 t, out Vector3 s, out Vector3 n)
        {
            int j = i + dlCols;
            n = (outward[i] * a + outward[i + 1] * b + outward[j] * c + outward[j + 1] * d).normalized;
            t = down[i] * a + down[i + 1] * b + down[j] * c + down[j + 1] * d;
            t = (t - n * Vector3.Dot(t, n)).normalized;
            s = Vector3.Cross(n, t);
        }

        /// The spot of the sheet at rest that a corner of the model belongs to.
        DlSpot DlSpotOf(Vector3 p, float w)
        {
            var q = new DlSpot { Node = -1, T = Vector3.right, B = Vector3.up, N = Vector3.forward };
            if (w <= 0f && p.x > 1.5f)
                return q;  // (the clasp's chain, across his chest)
            float best = float.MaxValue, most = (p - dlP0[dlNear]).magnitude + dlSpan;  // (most: a patch starting further off isn't the nearest; to begin with, from the last one's)
            most *= most;
            for (int r = 0; r < dlRows - 1; r++)
                for (int c = 0; c < dlCols - 1; c++)
                {
                    int i = r * dlCols + c;
                    Vector3 o = dlP0[i];
                    float ox = p.x - o.x, oy = p.y - o.y, oz = p.z - o.z;
                    if (ox * ox + oy * oy + oz * oz > most)
                        continue;
                    Vector3 x = dlP0[i + 1] - o, y = dlP0[i + dlCols] - o, d = p - o;
                    float xx = Vector3.Dot(x, x), xy = Vector3.Dot(x, y), yy = Vector3.Dot(y, y), dx = Vector3.Dot(d, x), dy = Vector3.Dot(d, y), det = Mathf.Max(1e-6f, xx * yy - xy * xy);
                    float kc = Mathf.Clamp01((dx * yy - dy * xy) / det), kr = Mathf.Clamp01((dy * xx - dx * xy) / det);
                    Vector3 at = o * ((1f - kr) * (1f - kc)) + dlP0[i + 1] * ((1f - kr) * kc) + dlP0[i + dlCols] * (kr * (1f - kc)) + dlP0[i + dlCols + 1] * (kr * kc);
                    float far = (p - at).sqrMagnitude;
                    if (far >= best)
                        continue;
                    best = far;
                    float reach = Mathf.Sqrt(far) + dlSpan + 0.01f;
                    most = Mathf.Min(most, reach * reach);
                    dlNear = i;
                    q.Node = (short)i; q.Kr = kr; q.Kc = kc; q.Off = p - at;
                }
            DlFrame(dlU0, dlV0, q.Node, (1f - q.Kr) * (1f - q.Kc), (1f - q.Kr) * q.Kc, q.Kr * (1f - q.Kc), q.Kr * q.Kc, out q.T, out q.B, out q.N);
            q.Off = V3(Vector3.Dot(q.Off, q.T), Vector3.Dot(q.Off, q.B), Vector3.Dot(q.Off, q.N));
            return q;
        }
    }
}
