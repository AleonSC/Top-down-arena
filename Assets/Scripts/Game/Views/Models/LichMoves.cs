using UnityEngine;

namespace Arena
{
    /// Where each number of the Lich's poses is (Tools/Blender/lich_moves.py, CHANNELS; BossMoves.cs plays them): places and ways in the figure's frame,
    /// turned by `Whirl` as he spins. What's loose is his robe, then his mantle, on his chest; the Wraith's clips (W...) have its shroud there.
    static class LichClips
    {
        public const int At = 0, Hip = 3, Chest = 6, Head = 9, Grip = 12, Rod = 15, PalmUpR = 18, Free = 21, Palm = 24, PalmUp = 27, GripElbow = 30, FreeElbow = 33, Jaw = 36, Orb = 37, Lit = 38, Glow = 39, Whirl = 40;

        /// Null when the file isn't there (he's posed in code instead: BmSorcerer, BmWraith).
        public static BossClips Get() => BossClips.Get("LichMoves");
    }

    public partial class ArenaApp
    {
        sealed class LiMotion : BossMotion
        {
            public LichTurn Turn;
            public int Souls;            // how many spirits this turn has sent, or will
            public float RiseWas, Rose = 99f;  // the Final Rite: its countdown last frame; seconds since the dead last rose
            public V2 Last;
        }

        // lich_moves.py's times: a throw and the next; one hand and the other; the dead stir; a sweep's round; a prison's, and when he's done with one; the spirits
        // fly out, and two of them sent; he's gone; the storm's arms are out
        const float LiFan = 0.85f, LiHand = 0.9f, LiRaise = 0.8f, LiPrison = 2.5f, LiPrisonDone = 2f, LiGather = 0.35f, LiFling = 0.8f, LiGone = 0.75f, LiUnfold = 0.6f, LiRite = 2f, LiRise = 0.5f, LiReel = 1.25f;
        const float LiBeamDown = 62f;  // how far ahead of him the soul beam, out of his staff's head, meets the floor

        /// Where the soul beam's bright core starts along the floor: where it comes down from his staff, if he has just been drawn so; else at his feet.
        float LiBeamFrom(Enemy e) => Mathf.Abs(Time.time - liBeam) < 0.1f ? LiBeamDown * e.Radius / MsUnits : 0f;
        float liBeam = -9f;

        /// Whether he plays Blender's moves, in the 3D view.
        static bool LiMoves => BossBlender && LichClips.Get() != null && BmModel.Get("Lich") != null;

        float LichFaces(Enemy e, float t) => LiMoves ? LiMotionOf(e, t).Face : LichFacing(e.Disp);

        /// His motion this frame: worked out the first time it's asked for.
        LiMotion LiMotionOf(Enemy e, float t)
        {
            var s = BossMotionOf<LiMotion>(e, LichClips.Get());
            if (!s.Tick(t))
                return s;
            float at = t, face = e.Facing, quick = 10f;
            bool along = false;
            if ((e.Disp - s.Last).LengthSq > 90f * 90f)  // (he's elsewhere: not turning there)
                s.Face = s.Aim = face;
            s.Last = e.Disp;
            string was = s.Clip, clip = e.Lich == null || game.IsSpawning(e) ? s.Round("Stand", ref at) : e.Lich.Stage == LichStage.LastStand ? LiRiteClip(e, e.Lich, s, t, ref at, ref quick)
                : LiClip(e, e.Lich, s, ref at, ref face, ref quick, ref along);
            s.Look(face, quick, along);
            s.Play(clip, at, clip == "Appear" || clip == "WBorn" ? 0f : clip == "Broken" ? 0.04f : clip == "Shed" ? 0.06f : clip == "Stand" ? was == "Bowed" ? 0.5f : 0.26f : clip == "Bowed" ? 0.3f : clip.StartsWith("Storm") ? 0.22f : 0.14f);
            return s;
        }

        /// What he's doing, as a clip and how far into it; which way he faces, how quickly he turns there, and whether he goes round with it as it moves.
        string LiClip(Enemy e, LichState d, LiMotion s, ref float at, ref float face, ref float quick, ref bool along)
        {
            bool rest = d.Turn == LichTurn.Rest;
            if (d.Turn != s.Turn)
            {
                s.Turn = d.Turn;
                if (!rest)
                    s.Shots = s.Souls = 0;
            }
            s.Souls = Mathf.Max(s.Souls, d.Spirits.Count);
            s.Count(d, (int)d.Turn, rest);
            if (d.TransT > 0f)
            {
                at = Game.LichTransTime - d.TransT; quick = 4f;
                return d.TransTo == LichStage.Harvest ? "ToHarvest" : "ToUndeath";
            }
            float tt = d.TurnT, left = Mathf.Max(0f, d.TurnLen - tt), open = Game.LichWindow - d.Window;
            var turn = d.Turn;
            string idle = d.Window > 0f ? "Bowed" : "Stand";
            if (d.Window > 0f && open < LiReel && d.SweepOn == 0 && d.FadeT <= 0f)  // his phylacteries just broke
            {
                at = open; quick = 3f;
                return "Broken";
            }
            if (rest)  // the breather: the last turn's follow-through, then the wind-up of the next one
            {
                turn = Game.LichTurnBeside(d, -1);
                if (s.Shot >= (turn == LichTurn.Fans || turn == LichTurn.Rings ? 0.3f : turn == LichTurn.Hands ? LiHand : turn == LichTurn.Hop ? s.Clips["Appear"].Len : 0f))
                {
                    turn = Game.LichTurnBeside(d, 1); tt = -left;
                    s.Shots = 0;
                }
                else
                    left = 0f;
            }
            bool before = rest && tt < 0f, more = before || tt + d.ShotIn < d.TurnLen;  // (the turn may be over before the next)
            switch (turn)
            {
                case LichTurn.Fans:
                case LichTurn.Rings:
                {
                    bool fan = turn == LichTurn.Fans;
                    float into = s.ShotAt(d.ShotIn, d.ShotEvery, more && (before || !rest), 0.3f, fan ? LiFan : s.Clips["Rings"].Len, out bool winding);
                    if (!winding && s.Shot > 90f || before && !winding)
                        break;
                    if (fan && winding && d.ShotIn < Game.RedWarnTime)
                        quick = 2f;  // (the lanes are out: they stay where they are)
                    at = into + (fan ? LiFan * ((s.Shots + 1) % 2) : 0f);
                    return fan ? "Fans" : "Rings";
                }
                case LichTurn.Raise:
                    if (tt < -LiRaise || tt > s.Clips["Raise"].Len - LiRaise)
                        break;
                    at = LiRaise + tt;
                    return "Raise";
                case LichTurn.Sweep:
                    // the staff down its line, all of him round with the beam
                    if (tt < 0f)
                        break;
                    at = Mathf.Min(tt, 2f * Game.LichSweepEvery - 0.01f);
                    if (d.SweepOn > 0)
                    {
                        face = sweepAngle; quick = 14f; along = d.SweepOn == 2;  // (where the beam is drawn: LichLook.cs)
                    }
                    else if (MathX.Fmod(at, Game.LichSweepEvery) > 1f)
                    {
                        face = s.Aim; quick = 0f;
                    }
                    return s.Round(d.SweepDir > 0f ? "SweepR" : "SweepL", ref at);
                case LichTurn.Prison:
                    at = tt - Game.LichPrisonFirst;
                    if (at < -0.4f || at > Game.LichPrisonEvery + LiPrisonDone)
                        break;
                    quick = 7f;
                    return s.Round("Prison", ref at);
                case LichTurn.Spirits:
                    if (tt < -LiGather)
                        break;
                    if (tt < Game.SpiritFirst)
                    {
                        at = LiGather + tt; quick = 5f;
                        return "Gather";
                    }
                    at = tt - Game.SpiritFirst;
                    if (at > Game.SpiritEvery * (s.Souls - 1) + 0.25f)
                        break;
                    return s.Round("Fling", ref at);
                case LichTurn.Hop:
                {
                    float gone = d.FadeT > 0f ? d.FadeT : more ? d.ShotIn : 99f;
                    if (gone < LiGone)
                    {
                        at = LiGone - gone; quick = 5f;
                        return "Vanish";
                    }
                    if (s.Shot >= s.Clips["Appear"].Len)
                        break;
                    at = s.Shot;
                    return "Appear";
                }
                case LichTurn.Hands:
                    if (before)
                    {
                        if (left > 0.4f)
                            break;
                        at = 2f * LiHand - left - 0.001f;
                        return "Hands";
                    }
                    if (s.Shot > 90f)
                    {
                        s.Shot = 0f; s.Shots = 1;  // (the first stir as the turn begins)
                    }
                    at = LiHand * ((s.Shots + 1) % 2) + (d.ShotEvery > 0f && !rest ? LiHand * Mathf.Clamp01(1f - d.ShotIn / d.ShotEvery) : Mathf.Min(s.Shot, LiHand)) * 0.999f;
                    quick = 7f;
                    return "Hands";
                case LichTurn.Storm:
                {
                    at = tt - Game.LichStormFirst + LiUnfold;
                    if (at < 0f)
                        break;
                    // his staff along one of its two streams, his arm along the other
                    face = d.Arm - MathX.Pi / 2f;
                    face += Mathf.Round(MathX.WrapPi(s.Face - face) / MathX.Pi) * MathX.Pi;
                    quick = 10f; along = s.Clip != null && s.Clip.StartsWith("Storm") && Mathf.Abs(MathX.WrapPi(face - s.Aim)) < 0.8f;
                    if (at < LiUnfold)
                        return "Unfold";
                    at = tt;
                    return s.Round(tt < d.TurnLen / 2f ? "StormR" : "StormL", ref at);
                }
            }
            return s.Round(idle, ref at);
        }

        /// The last stand: the cloak torn off, then the Wraith's rite: a ring, a fan, a fan and round, and every few seconds the dead of all the graves.
        string LiRiteClip(Enemy e, LichState d, LiMotion s, float t, ref float at, ref float quick)
        {
            float since = LichShed(e, t) * ShedLen, split = LichSplit * ShedLen;
            s.Rose = d.RiseIn > s.RiseWas + 1f ? 0f : s.Rose + s.Dt;
            s.RiseWas = d.RiseIn;
            if (since >= 0f && since < split)
            {
                at = since; quick = 3f;
                return "Shed";
            }
            if (since >= 0f && since < split + 0.9f)
            {
                at = since - split; quick = 5f;
                return "WBorn";
            }
            if (d.RiseIn > 0f && d.RiseIn < LiRise || s.Clip == "WRise" && s.Rose < s.Clips["WRise"].Len - LiRise - 0.2f)
            {
                at = s.Rose < 1.2f ? LiRise + s.Rose : LiRise - d.RiseIn;
                return "WRise";
            }
            // a ring at 0, a fan's shots a lane's warning after it, and again half a round on
            float every = d.ShotEvery, half = every / 2f, warn = Game.RedWarnTime, g = every - d.ShotIn, two = half + warn;
            if (every <= 2f * warn)
                return s.Round("WStand", ref at);
            if (g < warn || g > half && g < two)
                quick = 2f;  // (the lanes are out)
            at = g < warn ? g : g < two ? warn + (g - warn) / half : 1f + warn + (g - two) / (half - warn) * (LiRite - 1f - warn);
            at = Mathf.Clamp(at, 0f, LiRite - 0.001f);
            return "WRite";
        }

        // --- Drawn from the moves ------------------------------------------------------------------------------------------------

        static readonly float[] LiRobeAt = { 0f, 0.222f, 0.444f, 0.667f, 1f }, LiMantleAt = { 0f, 0.667f, 1f }, LiShroudAt = { 0f, 0.179f, 0.358f, 0.537f, 0.717f, 0.896f, 1.075f };  // (how far down each kept row of it hangs: lich_moves.py, `loose`)

        /// His chest and his head as the clip has them (after bmRoot): his head has its own way to look, whatever his back does.
        BmBone LiChest(BossMotion s, out BmBone head)
        {
            Vector3 hip = s[LichClips.Hip], rib = s[LichClips.Chest], look = s[LichClips.Head];
            bmRoot = BmBone.Root.Turn(Vector3.zero, 0f, s.V[LichClips.Whirl]);
            var chest = bmRoot.Turn(V3(0f, 0f, 24f), hip.x, hip.y, hip.z, s[LichClips.At]).Turn(V3(0f, 0f, 26f), rib.x, rib.y, rib.z);
            head = bmRoot.Turn(Vector3.zero, look.x, look.y, look.z);
            head.O = chest.At(V3(0.6f, 0f, 43f)) - head.Way(V3(0.6f, 0f, 43f));
            return chest;
        }

        /// The dead king, `strain` (0-1) through tearing his cloak off.
        void LiSorcerer(Enemy e, int stage, Rgba glow, float strain, float t)
        {
            var s = LiMotionOf(e, t);
            var chest = LiChest(s, out var head);
            liBeam = Time.time;
            MsWalk(e, out _, out float amt, out V2 mv);
            Vector3 trail = bmRoot.Way(V3(-mv.X, -mv.Y, 0f)) * (s.Clip == "Vanish" || s.Clip == "Appear" ? 0f : 9f * amt);
            float lit = s.V[LichClips.Lit], eyes = e.Lich != null && e.Lich.Window > 0f ? -1f : s.V[LichClips.Glow];  // (his phylacteries broken: their light gutters)
            BmHungCloth("robe", s, chest, 1, 0, LiRobeAt, 0f, trail, 1f, 0f);
            BmHang("chest", chest);
            BmHungCloth("mantle", s, chest, 1, 4, LiMantleAt, 0.52f, trail, 0.25f, 0.3f);
            Vector3 rod = bmRoot.Way(s[LichClips.Rod]).normalized;
            for (int k = -1; k <= 1; k += 2)
            {
                bool staff = k < 0, fist = staff || s.Bits != 0;
                Vector3 sh = chest.At(V3(0f, k * 13.2f, 38.5f)), to = bmRoot.At(s[staff ? LichClips.Grip : LichClips.Free]);
                if (fist)  // (the wrist, this side of what the fist is closed on)
                    to -= (to - sh).normalized * 3.6f;
                to = BmSleeve("sleeve", sh, to, bmRoot.Way(s[staff ? LichClips.GripElbow : LichClips.FreeElbow]), out Vector3 end);
                float lift = Mathf.Clamp01((to.z - sh.z + 6f) / 16f);
                BmHang(staff ? "padR" : "padL", chest.Turn(V3(0f, k * 8f, 41f), 0f, 0f, k * 0.35f * lift, V3(0f, 0f, 0.8f * lift)), 0.6f);
                Vector3 x = bmRoot.Way(s[LichClips.Palm]).normalized;
                if (fist)
                {
                    BmFist("grip", to, end, staff ? rod : x, k, 0.4f);
                    if (staff)
                    {
                        Vector3 grip = to + end * 3.6f, top = grip + rod * 38.6f;
                        BmHang("staff", BmBone.Along(grip, Vector3.Cross(Mathf.Abs(rod.z) > 0.8f ? bmRoot.Y : Vector3.forward, rod), rod), 0.3f);
                        if (e.Lich != null && e.Lich.SweepOn == 2)  // the beam, from its head down to where it runs along the ground
                        {
                            Vector3 down = BmToward(V2.FromAngle(sweepAngle)) * LiBeamDown + V3(0f, 0f, 1f);
                            float r = 1f + 0.12f * Mathf.Sin(t * 47f);
                            msPlain = true;
                            MsLimb(top, down, 2.6f * r, 4.6f * r, glow.WithAlpha(0.4f), 8);
                            MsLimb(top, down, 1f * r, 1.5f * r, Rgba.White.Mix(glow, 0.2f), 7);
                            msPlain = false;
                        }
                        if (lit > 0.3f)  // the souls in its head, stirred
                        {
                            float r = (4f + 3.2f * lit) * (1f + 0.07f * Mathf.Sin(t * 23f));
                            MsGlow(top.x, top.y, top.z, r, r, r, glow.WithAlpha(0.10f + 0.13f * lit));
                            MsGlow(top.x, top.y, top.z, r * 0.45f, r * 0.45f, r * 0.45f, glow.Mix(Rgba.White, 0.6f).WithAlpha(0.25f + 0.2f * lit));
                        }
                    }
                    continue;
                }
                Vector3 up = bmRoot.Way(s[LichClips.PalmUp]).normalized;
                BmHang("open", BmBone.Along(to, x, -up), 0.4f);
                float fire = s.V[LichClips.Orb];
                if (fire > 0.05f)
                    BmHang("flame", BmBone.Along(to + x * 5.5f + V3(0f, 0f, 1.6f), V3(1f, 0.1f * Mathf.Sin(t * 7f), 0.1f * Mathf.Sin(t * 9f)), V3(0.12f * Mathf.Sin(t * 8f), 0.12f * Mathf.Sin(t * 11f), 1f)), 0.8f, fire * (0.95f + 0.08f * Mathf.Sin(t * 13f)));
            }
            BmHang("hood", head, 0.3f);
            BmHang("crown", head, 0.5f);
            LiSkull(s, head, eyes, glow, t);
            float ring = s.Clip != "ToHarvest" ? 1f : s.At < 1f ? 1f - 0.6f * s.At : 1f + 0.5f * Mathf.Exp(-3f * (s.At - 1f)) - 0.9f * Mathf.Exp(-14f * (s.At - 1f));  // (he takes the souls in, and bursts with them)
            BmSouls(3 + stage, 30f * ring, 1.6f, t);
            LiTrail(s, "staff", LichClips.Grip, LichClips.Rod, 33f, 44f, glow, 330f);
            if (strain > 0f)
                BmLichSplits(strain, glow, V3(Mathf.Sin(t * 61f), Mathf.Cos(t * 53f), 0f) * (1.7f * strain * strain));
        }

        /// His skull and jaw, his eyes burning by `eyes` (below 0 they gutter).
        void LiSkull(BossMotion s, BmBone head, float eyes, Rgba glow, float t)
        {
            Rgba hot = bmHot;
            if (eyes < -0.3f)
                bmHot = LSocket.WithAlpha(0.55f + 0.3f * Mathf.Sin(t * 9f));
            else if (eyes > 0.05f)
                bmHot = glow.Mix(Rgba.White, 0.65f * eyes).WithAlpha(Mathf.Max(bmHot.A, 0.9f * eyes));
            BmHang("skull", head, 0.5f);
            BmHang("jaw", head.Turn(V3(4.2f, 0f, 47.1f), s.V[LichClips.Jaw]), 0.4f);
            bmHot = hot;
        }

        /// The Wraith: its ribs open round his beating soul, the torn shroud, its claws.
        void LiWraith(Enemy e, int stage, Rgba glow, float t)
        {
            var s = LiMotionOf(e, t);
            var chest = LiChest(s, out var head);
            MsWalk(e, out _, out float amt, out V2 mv);
            float beat = Mathf.Max(0f, Mathf.Sin(t * (4f + 2f * stage))), eyes = Mathf.Max(0f, s.V[LichClips.Glow]);
            BmHungCloth("shroud", s, chest, 1, 0, LiShroudAt, 1.10f, V3(-mv.X, -mv.Y, 0f) * (12f * amt), 1f, 0.7f);
            BmHang("cage", chest);
            BmHang("gem", BmBone.Along(chest.At(V3(4.6f, 0f, 28.5f)), V3(Mathf.Cos(t), Mathf.Sin(t), 0f), Vector3.forward), 0f, 0.9f + 0.22f * beat + 0.3f * eyes * eyes);
            for (int k = -1; k <= 1; k += 2)
            {
                Vector3 to = BmLimb("wupper", "wfore", 13f, 14.5f, chest.At(V3(0f, k * 13.5f, 38.5f)), bmRoot.At(s[k < 0 ? LichClips.Grip : LichClips.Free]), bmRoot.Way(s[k < 0 ? LichClips.GripElbow : LichClips.FreeElbow]), out _);
                BmHang(k < 0 ? "clawR" : "clawL", BmBone.Along(to, bmRoot.Way(s[k < 0 ? LichClips.Rod : LichClips.Palm]), -bmRoot.Way(s[k < 0 ? LichClips.PalmUpR : LichClips.PalmUp])), 0.3f);
            }
            LiSkull(s, head, eyes, glow, t);
            BmHang("crown", head.Turn(V3(1f, 0f, 55f), 0.05f * Mathf.Sin(t * 1.9f), 0.5f * Mathf.Sin(t * 0.8f), 0.08f, V3(-0.6f, 0f, -3.4f + 0.4f * Mathf.Sin(t * 2.4f + 1f))), 0.5f);  // (loose on the bare skull, turning)
            for (int k = 0; k < stage * 3; k++)  // embers of soul fire streaming off him
            {
                float ph = MathX.Fmod(t * 0.9f + k * 0.37f, 1f), r = 1.9f * (1f - ph);
                MsGlow(-8f - ph * 26f, Mathf.Sin(k * 2.3f) * 13f + Mathf.Sin(t * 3f + k) * 2f, 10f + 26f * TH(k * 1.7f) + ph * 12f, r, r, r, glow);
            }
            LiTrail(s, "claw", LichClips.Free, LichClips.Palm, 4f, 13f, glow, 220f);
            LiTrail(s, "claw", LichClips.Grip, LichClips.Rod, 4f, 13f, glow, 220f);
        }

        /// The light left where his staff's head, or a claw's tips, have just been: between `near` and `far` along the way at `way` from the place at `from`, over its clip's
        /// last tenth of a second, narrowing to its tail; from `slow` units a second up, the brighter the faster.
        void LiTrail(BossMotion s, string what, int from, int way, float near, float far, Rgba glow, float slow)
        {
            const int Steps = 11;
            const float Step = 0.009f;
            var clip = s.Clips[s.Clip];
            Rgba lit = glow.Mix(Rgba.White, 0.35f);
            Vector3 wasIn = Vector3.zero, wasOut = Vector3.zero;
            int lines = what == "claw" ? 3 : 1;  // (a claw's three middle fingers: a stripe each)
            float whole = s.Settled * s.Settled;  // (coming in over another pose, he isn't where the clip has him yet)
            msPlain = true;
            for (int k = 0; k <= Steps; k++)
            {
                float at = s.At - k * Step, slim = lines == 1 ? (far - near) * 0.5f * k / Steps : 0f;
                if (at < 0f && !clip.Loops)
                    break;
                Vector3 o = s.Clips.At(clip, at, from), d = s.Clips.At(clip, at, way), a = o + d * (near + slim), b = o + d * (far - slim);
                if (k > 0)
                {
                    float hot = Mathf.Clamp01(((b - wasOut).magnitude / Step - slow) / 500f) * (1f - (k - 0.5f) / Steps) * whole;
                    if (hot > 0.03f && lines == 1)  // (soft, and brighter along its middle)
                    {
                        Vector3 m = (wasIn + wasOut) * 0.5f, n = (a + b) * 0.5f;
                        MsE(bmRoot.At(wasIn), bmRoot.At(wasOut)); MsE(bmRoot.At(a), bmRoot.At(b));
                        MsSheet(lit.WithAlpha(0.20f * hot), 0f, false);
                        MsE(bmRoot.At(Vector3.Lerp(m, wasIn, 0.35f)), bmRoot.At(Vector3.Lerp(m, wasOut, 0.35f))); MsE(bmRoot.At(Vector3.Lerp(n, a, 0.35f)), bmRoot.At(Vector3.Lerp(n, b, 0.35f)));
                        MsSheet(lit.WithAlpha(0.38f * hot), 0f, false);
                    }
                    else if (hot > 0.03f)
                        for (int i = 0; i < lines; i++)
                        {
                            Vector3 up = V3(0f, 0f, (i - 1) * 4.5f);
                            MsE(bmRoot.At(wasIn + up), bmRoot.At(wasOut + up)); MsE(bmRoot.At(a + up), bmRoot.At(b + up));
                            MsSheet(lit.WithAlpha(0.42f * hot), 0f, false);
                        }
                }
                wasIn = a; wasOut = b;
            }
            msPlain = false;
        }
    }
}
