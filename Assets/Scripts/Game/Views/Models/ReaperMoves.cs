using UnityEngine;

namespace Arena
{
    /// Where each number of a Reaper's poses is (Tools/Blender/reaper_moves.py, CHANNELS; BossMoves.cs plays them): places and ways in the figure's
    /// frame, the scythe in its left hand (Dusk, and the Dual Reaper's halves: all of it mirrored). What's loose is its robe, then its cape, on its chest.
    static class ReaperClips
    {
        public const int At = 0, Hip = 3, Chest = 6, Head = 9, Grip = 12, Rod = 15, Blade = 18, Free = 21, Palm = 24, PalmUp = 27, GripElbow = 30, FreeElbow = 33, Jaw = 36, Orb = 37, Glow = 38, Whirl = 39;
        public const byte Fist = 1, Chain = 2;  // (a frame's bits: its other hand closed, on the shaft or on the chain)

        /// Null when the file isn't there (they're posed in code instead: BmTwin, BmDual).
        public static BossClips Get() => BossClips.Get("ReaperMoves");
    }

    public partial class ArenaApp
    {
        /// The motion of a Twin Reaper, or of the Dual Reaper (`Back`: its other half's).
        sealed class RpMotion : BossMotion
        {
            public BossMotion Back;
            public ReaperTurn Turn;
            public byte Phase;            // of its reap, last frame
            public int Reaps;             // this turn: the second goes back the other way
            public float Swung = 99f;     // seconds since that reached its mark
            public float Fell = 99f;      // the Dual Reaper: since it fell into a hole
            public bool Pulled, Blew;     // it was pulling everyone in last frame; its lasers follow the blast that ended it
        }

        const float RpCutAt = 0.12f, RpCutEnd = 0.75f, RpLine = 1.4f, RpChainWay = 0.61f, RpStreamWay = MathX.Pi / 3f;  // (reaper_moves.py: the scythe is through; the chain and the scythe's stream, off which way it faces)

        /// Whether they play Blender's moves, in the 3D view.
        static bool RpMoves => BossBlender && ReaperClips.Get() != null;

        float ReaperFacing(Enemy e, float t) => RpMoves ? RpMotionOf(e, t).Face : e.Type == EnemyType.DualReaper ? DualFacing(e, t) : TwinFacing(e, t);

        /// Its motion this frame: worked out the first time it's asked for.
        RpMotion RpMotionOf(Enemy e, float t)
        {
            var s = BossMotionOf<RpMotion>(e, ReaperClips.Get());
            if (!s.Tick(t))
                return s;
            var R = game.Reapers;
            float at = t, face = e.Facing, quick = 9f;
            bool along = false;
            string clip = R == null || game.IsSpawning(e) ? s.Round("Stand", ref at) : e.Type == EnemyType.DualReaper ? RpDualClip(e, R, s, ref at, ref face, ref quick, ref along) : RpClip(e, R, s, ref at, ref face, ref quick, ref along);
            s.Look(face, quick, along);
            float over = clip.StartsWith("Reap") || clip.StartsWith("Dash") ? 0.05f : clip == "Blast" || clip == "Broken" || clip == "Leap" || clip == "FallIn" ? 0.08f : clip == "Stand" ? 0.26f : 0.16f;
            s.Play(clip, at, over);
            if (e.Type == EnemyType.DualReaper)  // (its two halves breathe by turns, and strike together)
            {
                if (s.Back == null)
                    s.Back = new BossMotion { Clips = s.Clips };
                s.Back.Tick(t);
                bool own = clip == "Stand" || clip == "Beam" || clip == "Braced" || clip == "Hung";
                s.Back.Play(clip, own ? MathX.Fmod(at + s.Clips[clip].Len * 0.4f, s.Clips[clip].Len) : at, over);
            }
            return s;
        }

        /// What a twin is doing, as a clip and how far into it; which way it faces, how quickly it turns there, and whether it goes along with it as it moves.
        string RpClip(Enemy e, ReaperFight R, RpMotion s, ref float at, ref float face, ref float quick, ref bool along)
        {
            bool dusk = e.Type == EnemyType.ReaperOfDusk, rest = R.Turn == ReaperTurn.Rest;
            int h = dusk ? -1 : 1;
            var beat = dusk ? R.BeatA : R.BeatB;
            var rp = dusk ? R.ReapA : R.ReapB;
            if (R.Turn != s.Turn)
            {
                s.Turn = R.Turn;
                s.Reaps = 0;
                if (!rest)
                    s.Shots = 0;
            }
            s.Count(beat.ShotIn, beat.ShotEvery, (int)R.Turn, rest);
            s.Swung = R.Trans == 0 && rp.Phase == 3 ? rp.T : s.Swung + s.Dt;
            if (R.Trans == 1)  // drawn into each other
            {
                face = (Game.ArenaMid - e.Disp).Angle; quick = 14f; along = true;
                at = Mathf.Min(R.TransT, Game.FuseMerge);
                return "Fuse";
            }
            if (R.Trans == 2)  // flung apart, facing where it was torn from until it has caught itself
            {
                at = R.TransT - Game.SplitBurst;
                if (at < 0.75f)
                    face = (Game.ArenaMid - e.Disp).Angle;
                quick = 6f;
                return "Flung";
            }
            if (R.Turn == ReaperTurn.Reap)
            {
                if (rp.Phase == 1 && s.Phase != 1)
                    s.Reaps++;
                s.Phase = rp.Phase;
                bool back = s.Reaps % 2 == 0 && s.Reaps > 0;
                float left = rp.Len / Game.ReapDash - rp.T;
                if (rp.Phase > 0)
                    face = rp.A;
                quick = rp.Phase == 1 ? 13f : rp.Phase == 2 ? 30f : 0f;
                if (rp.Phase == 1)
                {
                    at = Mathf.Min(rp.T, Game.ReapMark);
                    return back ? "MarkBack" : "Mark";
                }
                if (rp.Phase == 2 && left > RpCutAt)
                {
                    at = rp.T;
                    return s.Round(back ? "DashBack" : "Dash", ref at);
                }
                if (rp.Phase >= 2 || s.Swung < RpCutEnd - RpCutAt)
                {
                    at = Mathf.Min(RpCutEnd, RpCutAt + (rp.Phase == 2 ? -Mathf.Max(0f, left) : s.Swung));
                    return back ? "ReapBack" : "Reap";
                }
                quick = 5f;
                return s.Round("Stand", ref at);
            }
            s.Phase = 0;
            var turn = R.Turn;
            float tt = R.TurnT;
            if (rest)  // the breather: the last turn's follow-through, then the wind-up of the next one's first volley
            {
                var was = Game.ReaperTurnBeside(R, -1);
                if (was == ReaperTurn.Reap && s.Swung < RpCutEnd - RpCutAt)
                {
                    at = RpCutAt + s.Swung; quick = 0f;
                    return s.Reaps % 2 == 0 && s.Clip == "ReapBack" ? "ReapBack" : "Reap";
                }
                if (s.Shot < (was == ReaperTurn.Lines ? 0.62f : was == ReaperTurn.Cross ? 0.17f : was == ReaperTurn.Crossfire ? 0.42f : 0f))
                    turn = was;
                else
                {
                    turn = Game.ReaperTurnBeside(R, 1);
                    s.Shots = 0;
                    if (turn == ReaperTurn.Sweep || turn == ReaperTurn.Spiral || turn == ReaperTurn.Reap)
                        return s.Round("Stand", ref at);
                }
            }
            bool more = rest ? turn != Game.ReaperTurnBeside(R, -1) : tt + beat.ShotIn < R.TurnLen;  // (the turn may be over before the next)
            switch (turn)
            {
                case ReaperTurn.Sweep:
                {
                    // his weight back on the chain, wherever the other one is
                    foreach (var o in EnemiesOf(dusk ? EnemyType.ReaperOfDawn : EnemyType.ReaperOfDusk))
                        if (Game.IsTwin(o.Type) && o.Type != e.Type)
                            face = (o.Disp - e.Disp).Angle - h * RpChainWay;
                    quick = 11f; along = tt > 0.4f;
                    if (tt < Game.SweepWarm)
                    {
                        at = tt;
                        return "Haul";
                    }
                    at = tt - Game.SweepWarm;
                    return s.Round("Taut", ref at);
                }
                case ReaperTurn.Lines:
                {
                    float into = s.ShotAt(beat.ShotIn, beat.ShotEvery, more, 0.62f, RpLine, out bool winding);
                    if (s.Shots == 0 && !winding)
                        return s.Round("Stand", ref at);
                    if (winding && beat.ShotIn < Game.RedWarnTime || into < 0.12f)
                        quick = 2f;  // (the lanes are out: they stay where they are)
                    at = into + RpLine * ((s.Shots + 1) % 2);
                    return "Lines";
                }
                case ReaperTurn.Cross:
                {
                    float into = s.ShotAt(beat.ShotIn, beat.ShotEvery, more, 0.17f, s.Clips["Cross"].Len, out bool winding);
                    if (s.Shots == 0 && !winding)
                        return s.Round("Stand", ref at);
                    at = into; quick = 5f;
                    return "Cross";
                }
                case ReaperTurn.Crossfire:
                {
                    float into = s.ShotAt(beat.ShotIn, beat.ShotEvery, more, 0.42f, s.Clips["Hurl"].Len, out bool winding);
                    if (s.Shots == 0 && !winding)
                        return s.Round("Stand", ref at);
                    at = into;
                    return "Hurl";
                }
                case ReaperTurn.Spiral:
                    // the scythe along the nearest of its three streams, its light along the next
                    face = beat.Arm + h * RpStreamWay;
                    face += Mathf.Round(MathX.WrapPi(s.Face - face) / (MathX.Tau / 3f)) * (MathX.Tau / 3f);
                    quick = 9f; along = s.Clip == "Spiral" && Mathf.Abs(MathX.WrapPi(face - s.Aim)) < 0.7f;
                    if (tt < 0.5f)
                    {
                        at = tt;
                        return "Unfold";
                    }
                    at = tt - 0.5f;
                    return s.Round("Spiral", ref at);
            }
            return s.Round("Stand", ref at);
        }

        /// The same for the Dual Reaper.
        string RpDualClip(Enemy e, ReaperFight R, RpMotion s, ref float at, ref float face, ref float quick, ref bool along)
        {
            if (R.Turn != s.Turn)
            {
                s.Turn = R.Turn;
                s.Shots = 0;
            }
            s.Count(R.SwingT, R.Turn == ReaperTurn.Chase ? Game.SwingEvery : 0f, (int)R.Turn, false);
            bool pulled = s.Pulled;
            s.Pulled = R.Trans == 0 && R.Turn == ReaperTurn.Lasers && R.Suck > 0f;
            s.Blew = pulled && !s.Pulled || s.Blew && R.TurnT < 1f && !s.Pulled;
            s.Fell = !R.Trapped || R.Trans != 0 ? 0f : s.Fell + s.Dt;
            quick = 0f;
            if (R.Trans == 1)
            {
                at = Mathf.Clamp(R.TransT - Game.FuseMerge, 0f, 2.9f);
                return "Unfurl";
            }
            if (R.Trans == 2)
            {
                at = Mathf.Min(R.TransT, Game.SplitBurst);
                return "Crack";
            }
            if (R.Leap > 0f)
            {
                at = Mathf.Clamp01(1f - R.Leap / Game.DualLeapTime);
                return "Leap";
            }
            if (R.Trapped && R.ShieldFrac > 0f)
            {
                at = s.Fell;
                if (at < 0.7f)
                    return "FallIn";
                at -= 0.7f;
                return s.Round("Braced", ref at);
            }
            if (R.Trapped)
            {
                at = Game.OpenTime - R.Open;
                if (at < 0.8f)
                    return "Broken";
                at -= 0.8f;
                return s.Round("Hung", ref at);
            }
            if (R.Turn == ReaperTurn.Lasers)
            {
                face = R.Laser; quick = 12f; along = Mathf.Abs(MathX.WrapPi(face - s.Aim)) < 0.3f;
                if (R.Suck > 0f)
                {
                    at = Mathf.Min(R.Suck, Game.SuckTime);
                    return "Suck";
                }
                at = R.TurnT;
                if (at < Game.DualLaserWarm)
                    return s.Blew ? "Blast" : "Warm";
                at -= Game.DualLaserWarm;
                return s.Round("Beam", ref at);
            }
            if (R.Turn == ReaperTurn.Chase)
            {
                face = R.Heading; quick = 10f;
                at = Game.SwingEvery * ((s.Shots + 1) % 2) + Mathf.Clamp(Game.SwingEvery - R.SwingT, 0f, Game.SwingEvery - 0.0001f);
                return "Chase";
            }
            return s.Round("Stand", ref at);
        }

        // --- Drawn from the moves ------------------------------------------------------------------------------------------------

        void RpTwin(Enemy e, float t)
        {
            var s = RpMotionOf(e, t);
            bool dusk = e.Type == EnemyType.ReaperOfDusk, own = s.Clip.StartsWith("Dash") || s.Clip.StartsWith("Reap") || s.Clip == "Flung" || s.Clip == "Spiral";  // (its cloth has that in it already)
            MsWalk(e, out _, out float amt, out V2 mv);
            Rgba soul = dusk ? DuskCol : DawnCol, eyes = soul.Mix(Rgba.White, 0.35f);
            float burn = 0.75f * s.V[ReaperClips.Glow];
            if (e.Phase == 1)  // enraged
            {
                eyes = new Rgba(1f, 0.22f, 0.14f); burn = 1f;
            }
            else if (e.Phase == 2)  // in the other's keeping
            {
                eyes = new Rgba(0.92f, 0.94f, 1f); burn = 1f;
            }
            bmRoot = BmBone.Root;
            RpFigure(s, dusk ? -1 : 1, t, null, V3(-mv.X, -mv.Y, 0f) * (own ? 0f : 9f * amt), eyes.WithAlpha(burn));
            RpSweep(s, dusk ? -1 : 1, 0f, soul);
            if (s.Bits >= ReaperClips.Chain)
                RpChain(e, dusk, soul, t);
        }

        void RpDual(Enemy e, float birth, float crack, float t, BmModel dawn, BmModel dusk, BmModel join)
        {
            var R = game.Reapers;
            var s = RpMotionOf(e, t);
            MsWalk(e, out _, out float amt, out V2 mv);
            bool open = R != null && R.Trans == 0 && R.Trapped && R.ShieldFrac <= 0f;
            float suck = s.Clip == "Suck" ? Mathf.Clamp01(s.At / Game.SuckTime) : 0f, lift = s.V[ReaperClips.At + 2] - 3f;
            int lv = bmLv;
            bmLv = Mathf.Min(2, lv + 1);  // (two whole figures: each a fineness down)
            for (int k = 0; k < 2; k++)
            {
                var half = k == 0 ? s : s.Back;
                float f = k == 0 ? 1f : -1f;
                bmM = k == 0 ? dawn : dusk;
                Rgba eyes = (k == 0 ? DawnCol : DuskCol).Mix(Rgba.White, 0.35f).WithAlpha(0.75f * half.V[ReaperClips.Glow]);
                if (open || crack > 0.5f)
                    eyes = new Rgba(1f, 0.3f, 0.22f);
                else if (birth < 0.85f)
                    eyes = new Rgba(0.10f, 0.08f, 0.12f);  // (they light once it's whole)
                bmRoot = RpHalf(-half.V[ReaperClips.Whirl], f * (9.6f + 4f * crack));
                RpFigure(half, -1, t, k == 0 ? "hoodDawn" : "hoodDusk", V3(-mv.X, -mv.Y, 0f) * (7f * amt * f), eyes);
                RpSweep(half, -1, f * 9.6f, k == 0 ? DawnCol : DuskCol);
            }
            bmLv = lv;
            bmM = join;
            bmRoot = BmBone.Root;
            if (crack > 0f)
                bmHot = Rgba.White.WithAlpha(crack);
            var mid = BmBone.Root.Turn(Vector3.zero, 0f, -s.V[ReaperClips.Whirl], 0f, V3(0f, 0f, lift));
            BmHang("seam", mid, 1f, 1f, 1f + 3f * crack);
            BmHang("ring", mid.Turn(V3(0f, 0f, 63f), 0.06f * Mathf.Sin(t * 1.3f), 0f, 0.06f * Mathf.Cos(t * 1.1f), V3(0f, 0f, 0.8f * Mathf.Sin(t * 1.9f))).Turn(Vector3.zero, 0f, t * (0.5f + 5f * suck), 0f, V3(0f, 0f, 63f)), 0f, (0.4f + 0.6f * birth) * (1f + 0.5f * crack - 0.25f * suck));
            bmHot = default(Rgba);
            if (crack > 0f)
                MsGlow(0f, 0f, 24f, 5f + 14f * crack, 20f, 24f, new Rgba(1f, 0.94f, 0.78f).Mix(Rgba.White, crack).WithAlpha(0.3f * crack));
        }

        /// Where half of the Dual Reaper stands: `ahead` of the middle (Dusk behind it, turned round), the whole of it wheeled round by `whirl`. Both
        /// halves have the scythe in their right hand, so each cuts to its own colour's side of a chase.
        static BmBone RpHalf(float whirl, float ahead) => BmBone.Root.Turn(Vector3.zero, 0f, whirl).Turn(Vector3.zero, 0f, ahead < 0f ? MathX.Pi : 0f, 0f, V3(ahead, 0f, 0f));

        /// The light its scythe leaves behind where it cuts: from its clip's last tenth of a second, the brighter the faster.
        void RpSweep(BossMotion s, int h, float ahead, Rgba soul)
        {
            const int Steps = 12;
            const float Step = 0.009f;
            var clip = s.Clips[s.Clip];
            Rgba lit = soul.Mix(Rgba.White, 0.3f);
            Vector3 wasIn = Vector3.zero, wasOut = Vector3.zero;
            msPlain = true;
            for (int k = 0; k <= Steps; k++)
            {
                float at = s.At - k * Step;
                if (at < 0f && !clip.Loops)
                    break;
                Vector3 grip = s.Clips.At(clip, at, ReaperClips.Grip), rod = s.Clips.At(clip, at, ReaperClips.Rod), blade = s.Clips.At(clip, at, ReaperClips.Blade), a = grip + rod * 15f + blade * 4f, b = grip + rod * 27f + blade * 9f;
                a.y *= h; b.y *= h;
                if (ahead != 0f)
                {
                    var on = RpHalf(h * s.Clips.At(clip, at, ReaperClips.Whirl - 2).z, ahead);
                    a = on.At(a); b = on.At(b);
                }
                if (k > 0)
                {
                    float hot = Mathf.Clamp01(((b - wasOut).magnitude / Step - 260f) / 500f) * (1f - (k - 0.5f) / Steps);
                    if (hot > 0.03f)
                    {
                        MsE(wasIn, wasOut); MsE(a, b);
                        MsSheet(lit.WithAlpha(0.7f * hot), 0f, false);
                    }
                }
                wasIn = a; wasOut = b;
            }
            msPlain = false;
        }

        BossMotion rpS;  // whose robe is being hung: its cloth, its chest, its side, how it trails
        BmBone rpChest;
        int rpSide, rpRow;
        Vector3 rpTrail;
        System.Func<Vector3, float, Vector3> rpCloth;
        System.Func<Vector3, Vector3> rpClothWay;

        /// A place or a way in its pose, on its own side; `RpTurn`: how far a part is turned.
        static Vector3 RpAt(BossMotion s, int i, int h) => V3(s.V[i], s.V[i + 1] * h, s.V[i + 2]);
        static Vector3 RpTurn(BossMotion s, int i, int h) => V3(s.V[i], s.V[i + 1] * h, s.V[i + 2] * h);

        /// One Reaper as its motion has it (after bmRoot), its scythe on side `h` (1 left, -1 right: the clips mirrored).
        void RpFigure(BossMotion s, int h, float t, string hood, Vector3 trail, Rgba eyes)
        {
            var own = bmM;
            Vector3 hip = RpTurn(s, ReaperClips.Hip, h), rib = RpTurn(s, ReaperClips.Chest, h), look = RpTurn(s, ReaperClips.Head, h);
            var chest = bmRoot.Turn(V3(0f, 0f, 23f), hip.x, hip.y, hip.z, RpAt(s, ReaperClips.At, h)).Turn(V3(0f, 0f, 25f), rib.x, rib.y, rib.z);
            var head = bmRoot.Turn(Vector3.zero, look.x, look.y, look.z);  // (its own way to look, whatever its back does)
            head.O = chest.At(V3(0.6f, 0f, 41f)) - head.Way(V3(0.6f, 0f, 41f));
            rpS = s; rpChest = chest; rpSide = h; rpTrail = bmRoot.Way(trail);
            RpHung("robe", 0, 0f);
            BmHang("chest", chest);
            RpHung("cape", 4, 1.2f);
            Vector3 rod = bmRoot.Way(RpAt(s, ReaperClips.Rod, h)).normalized;
            for (int d = -1; d <= 1; d += 2)
            {
                bool held = d == h;
                Vector3 sh = chest.At(V3(0f, d * 11.8f, 36.5f)), to = bmRoot.At(RpAt(s, held ? ReaperClips.Grip : ReaperClips.Free, h));
                bool fist = held || (s.Bits & ReaperClips.Fist) != 0;
                if (fist)  // (the wrist, this side of what the fist is closed on)
                    to -= (to - sh).normalized * 3.4f;
                to = BmSleeve("sleeve", sh, to, bmRoot.Way(RpAt(s, held ? ReaperClips.GripElbow : ReaperClips.FreeElbow, h)), out Vector3 end);
                float lift = Mathf.Clamp01((to.z - sh.z + 6f) / 16f);
                BmHang(d < 0 ? "padR" : "padL", chest.Turn(V3(0f, d * 7f, 38f), 0f, 0f, d * 0.35f * lift, V3(0f, 0f, 0.8f * lift)), 0.6f);
                Vector3 x = bmRoot.Way(RpAt(s, ReaperClips.Palm, h)).normalized;
                if (fist)
                {
                    BmFist("grip", to, end, held ? rod : x, d, 0.4f);
                    if (held)
                    {
                        Vector3 o = bmRoot.Way(RpAt(s, ReaperClips.Blade, h));
                        o = (o - rod * Vector3.Dot(o, rod)).normalized;
                        BmHang("scythe", new BmBone { O = to + end * 3.4f, X = Vector3.Cross(rod, o), Y = -o, Z = rod }, 0.3f);
                    }
                    continue;
                }
                Vector3 up = bmRoot.Way(RpAt(s, ReaperClips.PalmUp, h)).normalized;
                BmHang("open", BmBone.Along(to, x, -up), 0.4f);
                float orb = s.V[ReaperClips.Orb];
                if (orb > 0.05f)  // the light over his palm
                    BmHang("orb", BmBone.Along(to + x * 6f + up * 5f, V3(Mathf.Cos(t * 1.7f), Mathf.Sin(t * 1.7f), 0f), V3(0.2f * Mathf.Sin(t * 2.3f), 0.2f * Mathf.Cos(t * 1.9f), 1f)), 0.8f, orb * (1f + 0.06f * Mathf.Sin(t * 11f)));
            }
            if (hood != null)
                bmM = BmModel.Get("DualReaper") ?? own;
            BmHang(hood ?? "hood", head, 0.3f);
            bmM = own;
            Rgba hot = bmHot;
            if (eyes.A > 0f)
                bmHot = eyes;
            BmHang("skull", head, 0.5f);
            BmHang("jaw", head.Turn(V3(3.9f, 0f, 45.3f), s.V[ReaperClips.Jaw]), 0.4f);
            bmHot = hot;
        }

        /// Its robe, or its cape, as the clip's cloth has it from `row` on.
        void RpHung(string group, int row, float bias)
        {
            rpRow = row;
            if (rpCloth == null)
            {
                rpCloth = RpClothAt; rpClothWay = d => rpChest.Way(d);
            }
            BmPlace(Vector3.zero, Vector3.right, Vector3.forward);
            bmWarp = rpCloth; bmWarpWay = rpClothWay;
            BmDraw(bmM.Part(group, bmLv), 1f, bias);
            bmWarp = null; bmWarpWay = null;
        }

        static readonly float[] RpRobeAt = { 0f, 0.226f, 0.451f, 0.677f, 1.01f }, RpCapeAt = { 0f, 0.617f, 0.925f };  // (how far down each kept row of it hangs: reaper_moves.py, `loose`)

        /// Where a corner of it is: its place on his chest, moved as far as Blender's cloth has gone from there, between the nearest columns and rows.
        Vector3 RpClothAt(Vector3 p, float w)
        {
            if (w <= 0f)
                return rpChest.At(p);
            bool cape = rpRow > 0;
            var at = cape ? RpCapeAt : RpRobeAt;
            float a = Mathf.Atan2(p.y * rpSide, p.x);
            if (a < 0f)
                a += MathX.Tau;
            int cols = rpS.Clips.Columns, r = 0;
            float u = cape ? Mathf.Clamp01((a - 0.57f) / (MathX.Tau - 1.14f)) * (cols - 1) : a / MathX.Tau * (cols - 1);
            int c = Mathf.Min((int)u, cols - 2);
            while (r < at.Length - 2 && w > at[r + 1])
                r++;
            Vector3 off = Vector3.LerpUnclamped(RpClothBy(r - 1, c, u - c), RpClothBy(r, c, u - c), (w - at[r]) / (at[r + 1] - at[r]));
            off.y *= rpSide;
            Vector3 v = rpChest.At(p + off) + rpTrail * Mathf.Pow(w, 1.5f) * (cape ? 0.3f : 1f);
            v.z = Mathf.Max(0.5f, v.z);
            return v;
        }

        Vector3 RpClothBy(int row, int col, float k)
        {
            if (row < 0)
                return Vector3.zero;  // (where it's fastened)
            var d = rpS.Loose;
            int i = ((rpRow + row) * rpS.Clips.Columns + col) * 3;
            return V3(d[i] + (d[i + 3] - d[i]) * k, d[i + 1] + (d[i + 4] - d[i + 1]) * k, d[i + 2] + (d[i + 5] - d[i + 2]) * k);
        }

        /// The chain between the two, up off the floor to his fist: its last links, taut.
        void RpChain(Enemy e, bool dusk, Rgba soul, float t)
        {
            var s = RpMotionOf(e, t);
            var R = game.Reapers;
            int h = dusk ? -1 : 1;
            Vector3 fist = RpAt(s, ReaperClips.Free, h), to = BmToTwin(e, dusk) * 62f, d = to - fist;
            float len = d.magnitude, taut = R != null && R.Turn == ReaperTurn.Sweep ? Mathf.Clamp01(R.TurnT / Game.SweepWarm) : 1f;
            Vector3 along = d / len, side = Vector3.Cross(Vector3.forward, along).normalized, up = Vector3.Cross(along, side);
            Rgba lit = soul.Mix(Rgba.White, 0.15f + 0.35f * taut);
            int n = 9;
            for (int k = -1; k < n; k++)  // (one more, hanging out behind his fist)
            {
                float u = (k + 0.5f) / n, sag = 5f * (1f - taut) * Mathf.Sin(MathX.Pi * Mathf.Clamp01(u));
                Vector3 c = fist + d * u - Vector3.forward * sag + side * (0.5f * taut * Mathf.Sin(t * 43f + k * 1.9f)), a = along * (len / n * 0.62f), b = (k & 1) == 0 ? side : up;
                c.z = Mathf.Max(1f, c.z);
                for (int q = 0; q < 6; q++)  // a long link: its six sides
                {
                    float a0 = q * MathX.Tau / 6f, a1 = (q + 1) * MathX.Tau / 6f;
                    MsLimb(c + a * Mathf.Cos(a0) + b * (2.1f * Mathf.Sin(a0)), c + a * Mathf.Cos(a1) + b * (2.1f * Mathf.Sin(a1)), 0.62f, 0.62f, lit, 5);
                }
            }
        }
    }
}
