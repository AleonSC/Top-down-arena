using UnityEngine;

namespace Arena
{
    /// The Twin Reapers and the Dual Reaper made in Blender (Docs/BlenderModels.md; Tools/Blender/reapers.py) in the 3D view, in place of
    /// the figures built in code (MsTwin, MsDual, SculptedRulers.cs). One figure, Dusk with his scythe in his right hand, Dawn in his left; the
    /// Dual Reaper is both of them back to back. How it moves is ReaperMoves.cs; the poses here are for without its file.
    public partial class ArenaApp
    {
        /// How a Reaper stands, in its own frame: the scythe's hand, its shaft and which way its blade points, the other hand; Body: lean,
        /// twist, roll; Head: nod, look, jaw.
        struct ReaperPose
        {
            public Vector3 Grip, Rod, Blade, Free, Palm, PalmUp, Body, Head, Trail;
            public int Hand;      // the scythe's side: 1 left, -1 right
            public bool Two;      // both hands on it
            public float Wave, Flare, Orb, Rate;
            public Rgba Eyes;     // (A 0: their own light)
            public string Hood;   // null: its own; else the Dual Reaper's
        }

        /// Afloat, the scythe upright at its side, a light over its other palm.
        static ReaperPose BmReaperRest(int h, float t, float seed)
        {
            float bob = Mathf.Sin(t * 2.1f + seed);
            return new ReaperPose
            {
                Hand = h, Wave = 1f, Flare = 1f, Orb = 1f, Rate = 12f,
                Grip = V3(10.5f, h * 15.5f, 27f + 0.6f * bob), Rod = V3(0.10f, h * 0.12f, 1f), Blade = V3(0.25f, h, 0f),
                Free = V3(13f, -h * 11f, 30.5f - 0.8f * bob), Palm = V3(0.75f, h * 0.25f, 0.45f), PalmUp = V3(-0.45f, 0f, 0.9f),
                Body = V3(0.05f + 0.02f * bob, 0f, 0f), Head = V3(0.03f * bob, 0.05f * Mathf.Sin(t * 0.9f + seed), 0.10f),
            };
        }

        /// Both hands on the scythe, swung level: `a` -1 drawn back to its own side, at `from` round it, to 1 swung through, at `to`.
        static void BmReaperSlash(ref ReaperPose p, float a, float from, float to, float k = 1f)
        {
            float aim = p.Hand * Mathf.Lerp(from, to, 0.5f + 0.5f * a), mid = p.Hand * (from + to) * 0.5f, up = 0.14f - 0.10f * a;
            Vector3 d = V3(Mathf.Cos(aim), Mathf.Sin(aim), up).normalized, o = V3(Mathf.Sin(aim), -Mathf.Cos(aim), 0f) * p.Hand;
            Vector3 grip = V3(4f, p.Hand * 2f, 27f + 3f * up) + d * 13f;
            p.Grip = Vector3.Lerp(p.Grip, grip, k); p.Rod = Vector3.Lerp(p.Rod, d, k); p.Blade = Vector3.Lerp(p.Blade, o, k); p.Free = Vector3.Lerp(p.Free, grip - d * 9f, k);
            p.Two = k > 0.5f; p.Orb *= 1f - k; p.Rate = 26f;
            p.Body = Vector3.Lerp(p.Body, V3(0.14f, Mathf.Clamp(aim, -1.1f, 1.1f) * 0.55f, 0f), k);
            p.Head = Vector3.Lerp(p.Head, V3(-0.05f, Mathf.Clamp(mid, -0.9f, 0.9f) * 0.6f - p.Body.y * 0.6f, 0.22f + 0.15f * a), k);
        }

        bool BmTwin(Enemy e, float t)
        {
            bool dusk = e.Type == EnemyType.ReaperOfDusk;
            if (BmBoss(dusk ? "ReaperOfDusk" : "ReaperOfDawn") == null)
                return false;
            if (RpMoves)
            {
                RpTwin(e, t);  // (ReaperMoves.cs)
                return true;
            }
            var R = game.Reapers;
            var rp = R == null ? null : dusk ? R.ReapA : R.ReapB;
            int h = dusk ? -1 : 1;
            MsWalk(e, out _, out float amt, out V2 mv);
            var p = BmReaperRest(h, t, dusk ? 0f : 2f);
            p.Trail = V3(-mv.X, -mv.Y, 0f) * (9f * amt);
            p.Body += V3(0.10f * mv.X, 0f, -0.10f * mv.Y) * amt;
            float tt = R != null ? R.TurnT : 0f, b = 4f + Mathf.Sin(t * 2.4f + (dusk ? 0f : 2f)) * 1.6f, whirl = 0f;
            Vector3 jolt = Vector3.zero;
            if (R != null && R.Trans == 1)  // drawn into each other, reaching
            {
                float k = Mathf.Clamp01(R.TransT / Game.FuseMerge);
                p.Body = V3(0.28f, 0f, 0f); p.Head = V3(-0.22f, 0f, 0.45f); p.Wave = 2f; p.Trail = V3(-12f, 0f, 3f); p.Orb = 1f + k;
                p.Grip = V3(9f, h * 14f, 36f + 3f * k); p.Rod = V3(0.55f, -h * 0.1f, 1f); p.Free = V3(19f, -h * 6f, 38f); p.Palm = V3(0.8f, h * 0.2f, 0.5f);
            }
            else if (R != null && R.Trans == 2)  // flung apart
            {
                float k = 1f - Mathf.Clamp01((R.TransT - Game.SplitBurst) / 0.9f);
                p.Body = V3(-0.38f * k, 0f, 0.1f * h * k); p.Head = V3(-0.25f * k, 0f, 0.55f * k); p.Wave = 1f + 2f * k; p.Trail += V3(12f * k, 0f, 5f * k); p.Orb = 1f - k;
                p.Grip += V3(-2f, h * 7f, 9f) * k; p.Free += V3(-7f, -h * 11f, 9f) * k;
            }
            else if (R != null && R.Stage == ReaperStage.Sundered && rp.Phase > 0)  // a reap: marked, dashing, swung
            {
                BmReaperSlash(ref p, rp.Phase < 3 ? -1f : BmStrike(rp.T, 99f, 0.2f), 1.75f, -1.25f);
                if (rp.Phase == 1)
                    jolt = V3(Mathf.Sin(t * 47f), Mathf.Cos(t * 41f), 0f) * 0.3f;
                if (rp.Phase == 2)
                {
                    p.Body.x = 0.55f; p.Head.x = -0.40f; p.Trail = V3(-19f, 0f, 5f); p.Wave = 3f;
                }
            }
            else if (R != null)
                switch (R.Turn)
                {
                    case ReaperTurn.Sweep:  // the chain between them drawn taut
                    {
                        Vector3 to = BmToTwin(e, dusk);
                        float k = TEase(tt / 0.6f), turn = Mathf.Clamp(Mathf.Atan2(to.y, to.x), -1.3f, 1.3f);
                        Vector3 hand = V3(to.x * 18f + 2f, -h * 7f + to.y * 15f, 34f);
                        if (hand.x < 11f && Mathf.Abs(hand.y) < 15f)
                            hand.x = 11f;
                        p.Free = Vector3.Lerp(p.Free, hand, k); p.Palm = Vector3.Lerp(p.Palm, to + V3(0f, 0f, 0.15f), k);
                        p.Body = V3(-0.10f * to.x, turn * 0.4f, 0.12f * to.y) * k; p.Head = V3(0f, turn * 0.4f, 0.15f);
                        p.Grip += V3(-4f, h * 3f, 6f) * k; p.Rod += V3(-0.1f, h * 0.35f, 0f) * k; p.Orb = 1f + 0.5f * k; p.Wave = 1.8f;
                        break;
                    }
                    case ReaperTurn.Lines:  // a swing for each volley
                        BmReaperSlash(ref p, BmStrike(tt - 0.6f, 1.4f), 1.6f, -1.0f, TEase(tt / 0.35f));
                        break;
                    case ReaperTurn.Cross:  // the scythe whirling at its side
                    {
                        float k = TEase(tt / 0.4f), a = tt * 8f;
                        p.Grip = Vector3.Lerp(p.Grip, V3(10f, h * 20f, 37f), k); p.Rate = 40f;
                        p.Rod = Vector3.Lerp(p.Rod, V3(0.10f, h * Mathf.Sin(a), Mathf.Cos(a)), k); p.Blade = Vector3.Lerp(p.Blade, V3(0f, h * Mathf.Cos(a), -Mathf.Sin(a)), k);
                        p.Free = Vector3.Lerp(p.Free, V3(8f, -h * 18f, 43f), k); p.Palm = V3(0.3f, -h * 0.2f, 0.9f); p.PalmUp = V3(-0.9f, 0f, 0.3f);
                        p.Body = V3(-0.08f, -h * 0.15f, 0f); p.Head.z = 0.35f; p.Orb = 1f + 0.4f * Mathf.Sin(tt * 7f);
                        break;
                    }
                    case ReaperTurn.Spiral:  // whirling, the scythe held out
                    {
                        float k = TEase(tt / 0.7f);
                        whirl = h * 5.5f * k; p.Wave = 1.6f; p.Flare = 1f + 0.35f * k; p.Rate = 16f;
                        p.Grip = Vector3.Lerp(p.Grip, V3(6f, h * 20f, 31f), k); p.Rod = Vector3.Lerp(p.Rod, V3(0.2f, h, 0.10f), k); p.Blade = Vector3.Lerp(p.Blade, V3(-1f, 0f, 0f), k);
                        p.Free = Vector3.Lerp(p.Free, V3(3f, -h * 23f, 36f), k); p.Palm = V3(0.2f, -h, 0.3f); p.Head.z = 0.3f;
                        break;
                    }
                    case ReaperTurn.Crossfire:  // the light thrown from its palm
                    {
                        float k = TEase(tt / 0.35f), a = BmStrike(tt - (dusk ? 0.6f : 1.2f), 1.2f), u = 0.5f + 0.5f * a;
                        p.Free = Vector3.Lerp(p.Free, Vector3.Lerp(V3(1f, -h * 19f, 42f), V3(21f, -h * 4f, 33f), u), k); p.Palm = Vector3.Lerp(V3(0.1f, -h * 0.3f, 1f), V3(1f, h * 0.1f, 0.25f), u); p.Rate = 24f;
                        p.Body = V3(-0.05f + 0.2f * u, h * (0.35f - 0.7f * (1f - u)), 0f); p.Head = V3(0f, -p.Body.y * 0.7f, 0.15f + 0.2f * u); p.Orb = Mathf.Clamp(1.4f - 1.9f * u, 0f, 1.4f);
                        break;
                    }
                }
            if (e.Phase == 1)  // enraged
            {
                p.Eyes = new Rgba(1f, 0.22f, 0.14f); p.Head.z = Mathf.Max(p.Head.z, 0.38f); p.Body.x += 0.08f; p.Wave += 0.8f;
            }
            else if (e.Phase == 2)  // in the other's keeping
                p.Eyes = new Rgba(0.92f, 0.94f, 1f);
            BmEaseFor(e.Id * 4, t, p.Rate);
            // (a whirl ends facing ahead again)
            float yaw = bmFlow.V[9].x, last = Mathf.Round(yaw / MathX.Tau) * MathX.Tau;
            yaw = bmFlowK >= 1f ? whirl * Mathf.Max(0f, tt - 0.35f) : whirl != 0f ? yaw + whirl * bmFlowDt : Mathf.Lerp(yaw, last, 1f - Mathf.Exp(-7f * bmFlowDt));
            bmFlow.V[9].x = yaw;
            bmRoot = BmBone.Root.Turn(Vector3.zero, 0f, yaw, 0f, jolt + V3(0f, 0f, b - 3f));
            BmReaper(ref p, t);
            return true;
        }

        /// Which way the other Reaper is, in this one's frame.
        Vector3 BmToTwin(Enemy e, bool dusk)
        {
            foreach (var o in EnemiesOf(dusk ? EnemyType.ReaperOfDawn : EnemyType.ReaperOfDusk))
                if (o != e && o.Type != e.Type)
                    return BmToward(o.Disp - e.Disp);
            return V3(0.5f, dusk ? 0.87f : -0.87f, 0f);
        }

        /// One Reaper, posed (after bmRoot and BmEaseFor): its cloak, chest, arms, scythe, light and head.
        void BmReaper(ref ReaperPose p, float t)
        {
            var own = bmM;
            Vector3 grip = BmEase(0, p.Grip), rod = BmEase(1, p.Rod), blade = BmEase(2, p.Blade), free = BmEase(3, p.Free), palm = BmEase(4, p.Palm), palmUp = BmEase(5, p.PalmUp), body = BmEase(6, p.Body), face = BmEase(7, p.Head), trail = BmEase(8, p.Trail);
            var hips = bmRoot.Turn(V3(0f, 0f, 23f), body.x * 0.4f, body.y * 0.4f, body.z * 0.5f);
            var chest = hips.Turn(V3(0f, 0f, 25f), body.x * 0.6f, body.y * 0.6f, body.z * 0.5f);
            var head = chest.Turn(V3(0.6f, 0f, 41f), face.x - body.x * 0.4f, face.y, 0f);
            BmCloth("robe", hips, V3(0f, 0f, 27f), trail, p.Wave, t, p.Flare, 0.8f);
            BmHang("chest", chest);
            BmCloth("cape", chest, V3(0f, 0f, 39f), trail * 0.3f, p.Wave * 0.4f, t, 1f, 0.35f, 0f, 1.2f);
            rod = bmRoot.Way(rod).normalized;
            for (int s = -1; s <= 1; s += 2)
            {
                bool held = s == p.Hand;
                Vector3 sh = chest.At(V3(0f, s * 11.8f, 36.5f)), to = bmRoot.At(held ? grip : free);
                to = BmSleeve("sleeve", sh, to, bmRoot.Way(V3(-0.6f, s * 0.7f, -1f)), out Vector3 end);
                float lift = Mathf.Clamp01((to.z - sh.z + 6f) / 16f);
                BmHang(s < 0 ? "padR" : "padL", chest.Turn(V3(0f, s * 7f, 38f), 0f, 0f, s * 0.35f * lift, V3(0f, 0f, 0.8f * lift)), 0.6f);
                if (held || p.Two)
                {
                    BmFist("grip", to, end, rod, s, 0.4f);
                    if (held)
                    {
                        Vector3 o = bmRoot.Way(blade);
                        o = (o - rod * Vector3.Dot(o, rod)).normalized;
                        BmHang("scythe", new BmBone { O = to + end * 3.4f, X = Vector3.Cross(rod, o), Y = -o, Z = rod }, 0.3f);
                    }
                    continue;
                }
                Vector3 x = bmRoot.Way(palm).normalized;
                BmHang("open", BmBone.Along(to, x, -bmRoot.Way(palmUp)), 0.4f);
                if (p.Orb > 0.05f)
                    BmHang("orb", BmBone.Along(to + x * 6f + V3(0f, 0f, 5f), V3(Mathf.Cos(t * 1.7f), Mathf.Sin(t * 1.7f), 0f), V3(0.2f * Mathf.Sin(t * 2.3f), 0.2f * Mathf.Cos(t * 1.9f), 1f)), 0.8f, p.Orb * (1f + 0.06f * Mathf.Sin(t * 11f)));
            }
            if (p.Hood != null)
                bmM = BmModel.Get("DualReaper") ?? own;
            BmHang(p.Hood ?? "hood", head, 0.3f);
            bmM = own;
            Rgba hot = bmHot;
            if (p.Eyes.A > 0f)
                bmHot = p.Eyes;
            BmHang("skull", head, 0.5f);
            BmHang("jaw", head.Turn(V3(3.9f, 0f, 45.3f), face.z), 0.4f);
            bmHot = hot;
        }

        /// The Dual Reaper: Dawn ahead, Dusk behind, back to back, a seam of gold light where they join and a ring of thorns over them. It
        /// unfurls out of the merge (`birth` 0-1) and shakes apart as it splits (`crack` 0-1).
        bool BmDual(Enemy e, float birth, float crack, float t)
        {
            BmModel dawn = BmBoss("ReaperOfDawn"), dusk = BmBoss("ReaperOfDusk"), join = BmBoss("DualReaper");
            if (dawn == null || dusk == null || join == null)
                return false;
            if (RpMoves)
            {
                RpDual(e, birth, crack, t, dawn, dusk, join);
                return true;
            }
            var R = game.Reapers;
            MsWalk(e, out _, out float amt, out V2 mv);
            bool still = R == null || R.Trans != 0, trapped = !still && R.Trapped, open = trapped && R.ShieldFrac <= 0f, leap = !still && R.Leap > 0f, chase = !still && !trapped && !leap && R.Turn == ReaperTurn.Chase, lasers = !still && !trapped && !leap && R.Turn == ReaperTurn.Lasers;
            float suck = lasers && R.Suck > 0f ? Mathf.Clamp01(R.Suck / 2f) : 0f, air = leap ? 34f * Mathf.Sin(MathX.Pi * Mathf.Clamp01(R.Leap)) : 0f, b = 1.2f + 1.4f * Mathf.Sin(t * 2.4f);
            Vector3 shake = V3(Mathf.Sin(t * 61f), Mathf.Cos(t * 53f), 0f) * (2.4f * crack + 0.8f * suck + (trapped && !open ? 0.4f : 0f)) + V3(0f, 0f, trapped ? 0f : b + air);
            int lv = bmLv;
            bmLv = Mathf.Min(2, lv + 1);  // (two whole figures: each a fineness down)
            for (int k = 0; k < 2; k++)
            {
                float f = k == 0 ? 1f : -1f;
                bmM = k == 0 ? dawn : dusk;
                var p = BmReaperRest(1, t, k * 2f);
                p.Hood = k == 0 ? "hoodDawn" : "hoodDusk";
                p.Trail = V3(-mv.X, -mv.Y, 0f) * (7f * amt * f);
                if (crack > 0f)  // tearing apart
                {
                    p.Body = V3(-0.12f + 0.30f * crack, 0f, 0.1f * f * crack); p.Head = V3(-0.35f * crack, 0f, 0.6f * crack); p.Wave = 1f + 2f * crack; p.Orb = 1f - crack;
                    p.Grip += V3(-2f, 6f, 9f) * crack; p.Free += V3(-4f, -10f, 12f) * crack;
                }
                else if (birth < 1f)  // unfurling: from folded in
                {
                    float q = 1f - birth;
                    p.Body.x += 0.35f * q; p.Head.x += 0.3f * q; p.Grip += V3(2f, -9f, 2f) * q; p.Free += V3(-1f, 9f, 2f) * q; p.Flare = 1f - 0.3f * q; p.Wave = 1f + 2f * q;
                }
                else if (trapped)  // caught in the hole: braced under its shield, then slumped open
                {
                    p.Trail = Vector3.zero;
                    if (open)
                    {
                        p.Body = V3(0.42f + 0.03f * Mathf.Sin(t * 3.4f + k), 0f, 0.05f * Mathf.Sin(t * 1.9f + k)); p.Head = V3(0.25f, 0f, 0.45f); p.Orb = 0f; p.Wave = 0.5f;
                        p.Grip = V3(14f, 13f, 24f); p.Rod = V3(0.25f, 0.45f, 0.9f); p.Free = V3(13f, -10f, 19f); p.Palm = V3(0.5f, 0f, -0.85f); p.PalmUp = V3(-0.8f, 0f, -0.4f);
                    }
                    else
                    {
                        p.Body = V3(0.22f, 0f, 0f); p.Head = V3(0.05f, 0.15f * Mathf.Sin(t * 5f), 0.3f); p.Two = true; p.Orb = 0f;
                        p.Grip = V3(15f, 5f, 31f); p.Rod = V3(0.06f, 0.10f, 1f); p.Free = p.Grip - p.Rod.normalized * 8f;
                    }
                }
                else if (leap)
                {
                    p.Body = V3(-0.10f, 0f, 0f); p.Trail = V3(0f, 0f, 8f * (0.5f - Mathf.Clamp01(R.Leap))); p.Flare = 1.3f; p.Wave = 2.5f; p.Head.z = 0.4f;
                    p.Grip = V3(4f, 20f, 38f); p.Free = V3(4f, -20f, 40f);
                }
                else if (chase)  // both sides cut at once: Dawn his left, Dusk the other
                {
                    float since = 1.1f - R.SwingT;
                    BmReaperSlash(ref p, since < 0.18f ? -1f + 2f * TEase(since / 0.18f) : since < 0.7f ? 1f - 1.2f * TEase((since - 0.18f) / 0.5f) : -0.2f - 0.8f * TEase((since - 0.7f) / 0.2f), 2.45f, 0.45f);
                    p.Trail = V3(-mv.X, -mv.Y, 0f) * (11f * amt * f);
                }
                else if (suck > 0f)  // drawing them all in, before it blows
                {
                    p.Body = V3(-0.16f, 0f, 0f); p.Head = V3(-0.35f, 0f, 0.55f + 0.05f * Mathf.Sin(t * 31f)); p.Wave = 3f; p.Flare = 1f - 0.15f * suck; p.Orb = 1f + 1.6f * suck; p.Trail = V3(0f, 0f, 5f * suck);
                    p.Grip = V3(4f, 21f, 36f); p.Rod = V3(0f, 0.35f, 1f); p.Free = V3(6f, -20f, 40f); p.Palm = V3(0.2f, -0.2f, 1f);
                }
                else if (lasers)  // a palm held out behind each beam
                {
                    float q = TEase(R.TurnT / 0.8f), fire = R.TurnT > Game.DualLaserWarm ? 1f : 0f;
                    p.Free = Vector3.Lerp(p.Free, V3(21f, -4f, 33f) + V3(Mathf.Sin(t * 43f), Mathf.Cos(t * 39f), 0f) * 0.3f * fire, q); p.Palm = V3(0.35f, 0f, 0.95f); p.PalmUp = V3(1f, 0f, -0.2f); p.Orb = 1f + 0.5f * q;
                    p.Grip = Vector3.Lerp(p.Grip, V3(6f, 20f, 30f), q); p.Rod = V3(0.05f, 0.40f, 1f); p.Body = V3(0.06f, 0.14f * q, 0f); p.Head = V3(-0.05f, -0.10f * q, 0.2f + 0.2f * fire); p.Wave = 1f + fire;
                }
                if (open || crack > 0.5f)
                    p.Eyes = new Rgba(1f, 0.3f, 0.22f);
                else if (birth < 0.85f)
                    p.Eyes = new Rgba(0.10f, 0.08f, 0.12f);  // (they light once it's whole)
                bmRoot = BmBone.Root.Turn(Vector3.zero, 0f, k == 0 ? 0f : MathX.Pi, 0f, V3(f * (9.6f + 4f * crack), 0f, 0f) + shake);
                BmEaseFor(e.Id * 4 + 1 + k, t, p.Rate);
                BmReaper(ref p, t);
            }
            bmLv = lv;
            bmM = join;
            bmRoot = BmBone.Root;
            if (crack > 0f)
                bmHot = Rgba.White.WithAlpha(crack);
            var mid = BmBone.Root.Turn(Vector3.zero, 0f, 0f, 0f, shake);
            BmHang("seam", mid, 1f, 1f, 1f + 3f * crack);
            BmHang("ring", mid.Turn(V3(0f, 0f, 63f), 0.06f * Mathf.Sin(t * 1.3f), 0f, 0.06f * Mathf.Cos(t * 1.1f), V3(0f, 0f, 0.8f * Mathf.Sin(t * 1.9f))).Turn(Vector3.zero, 0f, t * (0.5f + 5f * suck), 0f, V3(0f, 0f, 63f)), 0f, (0.4f + 0.6f * birth) * (1f + 0.5f * crack - 0.25f * suck));
            bmHot = default(Rgba);
            if (crack > 0f)
                MsGlow(shake.x, shake.y, 24f, 5f + 14f * crack, 20f, 24f, new Rgba(1f, 0.94f, 0.78f).Mix(Rgba.White, crack).WithAlpha(0.3f * crack));
            return true;
        }
    }
}
