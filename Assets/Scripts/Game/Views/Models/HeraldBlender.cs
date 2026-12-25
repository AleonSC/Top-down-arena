using UnityEngine;

namespace Arena
{
    /// The Storm Herald made in Blender (Docs/BlenderModels.md; Tools/Blender/herald.py) in the 3D view, in place of the figure built in code
    /// (MsHerald, SculptedRulers.cs): the same poses (HeraldPoseOf, HeraldBodyLook.cs), its coils arcing over its head, its cloak downwind,
    /// violet from the Supercell on.
    public partial class ArenaApp
    {
        bool BmHerald(Enemy e, float t)
        {
            if (BmBoss("StormHerald") == null)
                return false;
            var s = e.Herald;
            int stage = s == null ? 0 : (int)s.Stage, seed = (int)(t * 14f) + e.Id;
            float wind = s == null || s.TransT > 0f ? 0f : s.Wind;
            Rgba core = HeraldCore(stage);
            if (stage >= 2)
            {
                bmTint = new Rgba(0.98f, 0.72f, 1.05f);
                bmHot = (stage == 2 ? new Rgba(0.72f, 0.52f, 1f) : new Rgba(0.95f, 0.62f, 1f)).WithAlpha(0.8f);
            }
            if (HeMoves)
            {
                HeFigure(e, stage, core, seed, t);  // (his moves animated in Blender: HeraldMoves.cs; without their file, posed here)
                return true;
            }
            var pose = HeraldPoseOf(s, out float k, out float flash);
            MsWalk(e, out _, out float amt, out V2 mv);
            float bob = Mathf.Sin(t * 2.2f);
            Vector3 R = V3(12f, -16.5f, 28f + 0.5f * bob), L = V3(12f, 14.5f, 33f - 0.7f * bob), rod = V3(0.10f, -0.08f, 1f), palm = V3(0.62f, -0.25f, 0.55f), palmUp = V3(-0.5f, 0f, 0.85f);
            float lean = 0.05f + 0.10f * mv.X * amt, twist = 0f, roll = -0.08f * mv.Y * amt, nod = 0.02f * bob, look = 0.05f * Mathf.Sin(t * 0.8f), low = 0f, wave = 1f, flare = 1f, ball = 0.85f + 0.1f * Mathf.Sin(t * 13f), rate = 18f;
            bool two = false, sky = false, crack = false, level = false;
            switch (pose)
            {
                case HeraldPose.Idle:  // a jab of the staff with each volley
                    rod = Vector3.Lerp(rod, V3(1f, 0.15f, 0.55f), flash); R = Vector3.Lerp(R, V3(17f, -11f, 31f), flash); lean += 0.12f * flash; break;
                case HeraldPose.Call:  // the staff thrust up at the sky
                    R = Vector3.Lerp(R, V3(7f, -14f, 45f + 2f * flash), k); rod = V3(0.10f, 0.10f, 1f); L = Vector3.Lerp(L, V3(5f, 21f, 40f), k); palm = Vector3.Lerp(palm, V3(0.3f, 0.35f, 1f), k);
                    lean -= 0.14f * k; nod = -0.30f * k; ball += 0.4f * k; sky = flash > 0f && k > 0.5f; wave = 1f + k; break;
                case HeraldPose.Plant:  // driven into the floor
                    R = V3(15f, -3f, 34f); rod = V3(0.04f, 0f, 1f); two = true; crack = true; lean = 0.16f; nod = 0.08f; low = 2f; break;
                case HeraldPose.Conduct:  // held level in both hands, the coils live
                    level = two = true; R = V3(13.5f, -12f, 34f + bob); L = V3(13.5f, 12f, 34f + bob); rod = V3(0f, -1f, 0.02f); lean = -0.08f; nod = -0.12f; flare = 1.12f; wave = 1.8f; break;
                case HeraldPose.Slam:  // lifted, then brought down
                    two = true; crack = flash > 0f; rod = V3(0.06f, 0f, 1f); rate = 30f;
                    R = crack ? V3(15.5f, -3f, 32f) : Vector3.Lerp(V3(14f, -5f, 35f), V3(11f, -5f, 46f), k); lean = crack ? 0.30f * flash : -0.10f * k; nod = crack ? 0.10f : -0.18f * k; low = 4f * flash; flare = 1f + 0.35f * flash; wave = 1f + 2f * flash; break;
                case HeraldPose.Sweep:  // swept upwind
                {
                    Vector3 up = BmToward(new V2(wind > 0f ? -1f : 1f, 0f));
                    twist = Mathf.Clamp(Mathf.Atan2(up.y, up.x), -1.2f, 1.2f); rod = V3(up.x, up.y, 0.42f); R = V3(0f, -9f, 32f) + up * (15f + 3f * flash);
                    R.x = Mathf.Max(R.x, up.y > 0f ? 12f : 5f); L = V3(5f, 18f, 27f); palm = V3(0.2f, 0.7f, 0.3f); lean = 0.08f; twist *= 0.45f; look = twist; break;
                }
                case HeraldPose.Gather:  // both hands on it, the ball swelling at its head, then let go
                    two = true; R = V3(15f - 2f * k + 4f * flash, -5f, 30f + 2f * k); rod = V3(0.95f, 0.05f, 0.75f); lean = 0.02f - 0.10f * k + 0.24f * flash; nod = 0.05f; wave = 1f + k; rate = 26f; break;
                case HeraldPose.Downburst:  // raised, then swung down the wind
                {
                    Vector3 down = BmToward(new V2(wind >= 0f ? 1f : -1f, 0f));
                    rod = Vector3.Lerp(V3(0.05f, 0.05f, 1f), V3(down.x, down.y, 0.05f), k); R = Vector3.Lerp(V3(7f, -13f, 46f), V3(0f, -7f, 30f) + down * 16f, k); R.x = Mathf.Max(R.x, down.y > 0f ? 12f * k : 5f * k);
                    L = Vector3.Lerp(L, V3(6f, 19f, 38f), 1f - k); twist = Mathf.Clamp(Mathf.Atan2(down.y, down.x), -1.2f, 1.2f) * 0.45f * k; lean = -0.10f + 0.26f * k; sky = flash > 0f; wave = 1.8f; rate = 26f; break;
                }
                case HeraldPose.Front:  // held up, swinging slowly across
                {
                    float a = Mathf.Lerp(1f, -1f, k);
                    rod = V3(0.45f * Mathf.Cos(a), 0.75f * Mathf.Sin(a), 1f); R = V3(12f, -8f + 6f * Mathf.Sin(a), 41f); L = V3(8f, 19f, 36f); twist = 0.25f * a; nod = -0.10f; sky = flash > 0f; break;
                }
                case HeraldPose.Mark:  // pointed at the Conductor
                {
                    Vector3 to = s != null && game.Players.TryGetValue(s.CondId, out var c) ? BmToward(c.Disp - e.Disp) : Vector3.right;
                    twist = Mathf.Clamp(Mathf.Atan2(to.y, to.x), -1.2f, 1.2f) * 0.45f; look = twist; rod = V3(to.x, to.y, 0.12f + 0.05f * Mathf.Sin(t * 21f) * k); R = V3(0f, -9f, 34f) + to * 17f; R.x = Mathf.Max(R.x, to.y > 0f ? 12f : 5f); lean = 0.10f; ball += 0.5f * k; break;
                }
                case HeraldPose.Hunch:  // wrapped in its cloak, crackling, then thrown open
                    lean = Mathf.Lerp(-0.18f, 0.46f, k); nod = Mathf.Lerp(-0.35f, 0.18f, k); low = 5f * k; flare = Mathf.Lerp(1.25f, 0.85f, k); wave = 2f;
                    R = Vector3.Lerp(V3(5f, -20f, 44f), V3(15f, -9f, 27f), k); L = Vector3.Lerp(V3(5f, 21f, 44f), V3(15f, 4f, 29f), k); palm = Vector3.Lerp(V3(0.2f, 0.4f, 1f), V3(0.2f, -0.9f, 0.4f), k); ball = 1.4f * (1f - k); break;
            }
            rod = rod.normalized;
            if (two && !level)
                L = R - rod * 8f;
            // the wind, in its own frame
            Vector3 blow = BmToward(new V2(1f, 0f)) * wind, trail = V3(-mv.X, -mv.Y, 0f) * (8f * amt) + blow * 11f;
            BmEaseFor(e.Id * 4, t, rate);
            R = BmEase(0, R); L = BmEase(1, L); rod = BmEase(2, rod).normalized; palm = BmEase(3, palm); trail = BmEase(6, trail);
            Vector3 body = BmEase(4, V3(lean, twist, roll)), face = BmEase(5, V3(nod, look, low));
            Vector3 jolt = pose == HeraldPose.Hunch ? V3(Mathf.Sin(t * 59f), Mathf.Cos(t * 51f), 0f) * (0.5f * k) : Vector3.zero;
            bmRoot = BmBone.Root.Turn(Vector3.zero, 0f, 0f, 0f, jolt + V3(0f, 0f, 2.4f + 1.2f * bob));
            Vector3 sag = V3(0f, 0f, -face.z);
            var hips = bmRoot.Turn(V3(0f, 0f, 24f), body.x * 0.4f, body.y * 0.4f, body.z * 0.5f, sag * 0.6f);
            var chest = hips.Turn(V3(0f, 0f, 26f), body.x * 0.6f, body.y * 0.6f, body.z * 0.5f, sag * 0.4f);
            var head = chest.Turn(V3(0.4f, 0f, 43f), face.x - body.x * 0.4f, face.y, 0f);
            BmCloth("robe", hips, V3(0f, 0f, 28f), trail * 0.7f, wave + Mathf.Abs(wind), t, flare, 0.8f);
            BmHang("belt", hips);
            BmHang("chest", chest);
            BmCloth("cape", chest, V3(0f, 0f, 41f), trail + V3(-3f, 0f, 6f * Mathf.Abs(wind)), 0.8f * wave + 1.6f * Mathf.Abs(wind), t, flare, 0.5f, 0f, 0.3f);
            BmHang("cloud", chest, 0.5f);

            // the arms, the coils on their shoulders, the staff
            Vector3 tipL = Vector3.zero, tipR = Vector3.zero;
            for (int q = -1; q <= 1; q += 2)
            {
                Vector3 sh = chest.At(V3(0f, q * 14f, 38f)), to = bmRoot.At(q < 0 ? R : L) + bmRoot.Way(sag) * 0.5f;
                to = BmSleeve("sleeve", sh, to, bmRoot.Way(V3(-0.6f, q * 0.7f, -1f)), out Vector3 end);
                float lift = Mathf.Clamp01((to.z - sh.z + 6f) / 16f);
                var pad = chest.Turn(V3(-2f, q * 9f, 40f), 0f, 0f, q * -0.22f * lift);
                BmHang(q < 0 ? "coilR" : "coilL", pad, 0.6f);
                Vector3 tip = pad.At(V3(-3.4f, q * 22.9f, 64.5f));
                if (q < 0) tipR = tip; else tipL = tip;
                if (q < 0 || two)
                {
                    BmFist("fist", to, end, bmRoot.Way(rod), q, 0.4f);
                    continue;
                }
                Vector3 x = bmRoot.Way(palm).normalized;
                BmHang("palm", BmBone.Along(to, x, -bmRoot.Way(palmUp)), 0.4f);
                if (ball > 0.05f)
                    BmHang("spark", BmBone.Along(to + x * 7f + V3(0f, 0f, 4f), MsRound(seed * 1.3f, 1f, 0f), V3(Mathf.Sin(seed * 2.1f), 0.3f, 1f)), 0.8f, ball);
            }
            Vector3 d = bmRoot.Way(rod), hand = BmReach(chest.At(V3(0f, -14f, 38f)), bmRoot.At(R) + bmRoot.Way(sag) * 0.5f, 24f);
            Vector3 mid = hand + (level ? V3(3.6f, 12f, 0f) : (hand - chest.At(V3(0f, -14f, 38f))).normalized * 3.2f), spark = mid + d * 27.6f, foot = mid - d * 31f;
            if (foot.z < 0.5f && d.z > 0.3f)  // (its foot on the floor, no deeper)
            {
                Vector3 raise = V3(0f, 0f, 0.5f - foot.z);
                mid += raise; spark += raise; foot += raise;
            }
            BmHang("staff", BmBone.Along(mid, Vector3.Cross(Mathf.Abs(d.z) > 0.8f ? bmRoot.Y : Vector3.forward, d), d), 0.3f);
            BmHang("head", head, 0.6f);

            // lightning: over its head, off the staff, round it
            Vector3 top = (tipL + tipR) * 0.5f + V3(-2f, 0f, 6f + 2f * Mathf.Sin(seed * 1.7f));
            if (Mathf.Sin(t * 5f) > -0.3f || stage >= 2 || level || pose == HeraldPose.Hunch)
            {
                MsArcing(tipL, top, 0.8f, core, seed, 4);
                MsArcing(top, tipR, 0.8f, core, seed + 9, 4);
            }
            for (int i = 0; i < 1 + stage + (flash > 0f ? 3 : 0); i++)
                MsArcing(spark, spark + V3(Mathf.Cos(t * 4f + i * 2.3f), Mathf.Sin(t * 4f + i * 2.3f), Mathf.Sin(t * 6.8f + i * 3.9f)) * (8f + 2f * stage), 0.6f, core, seed + i * 5, 3);
            float hot = 2f * flash + (pose == HeraldPose.Gather ? 4f * k * (1f - flash) : 0f);
            if (hot > 0.1f)
            {
                m3Bias = 5f;
                for (int i = 0; i < 3; i++)
                    MsGlow(spark.x, spark.y, spark.z, (2f + hot) * (1f + 0.55f * i), (2f + hot) * (1f + 0.55f * i), (2f + hot) * (1f + 0.55f * i), core.WithAlpha(i == 0 ? 1f : i == 1 ? 0.35f : 0.16f));
                if (pose == HeraldPose.Gather)
                    for (int i = 0; i < 6; i++)  // (the ball's own arcs)
                    {
                        float a = HHash(seed + i * 3) * MathX.Tau;
                        MsArcing(spark + MsRound(a, 2f + hot, hot * Mathf.Sin(i * 1.9f)), spark + MsRound(a + 1.4f, (2f + hot) * 1.9f, hot * Mathf.Sin(i * 2.7f)), 0.7f, core, seed + i * 7, 3);
                    }
                m3Bias = 0f;
            }
            if (level)
            {
                MsArcing(spark, tipR, 0.8f, core, seed + 3, 4);
                MsArcing(foot, tipL, 0.8f, core, seed + 4, 4);
                if (flash > 0f)
                    MsArcing(spark, foot, 1f, StormWhite, seed + 6, 8);
            }
            if (crack)  // the floor alive round the planted staff
                for (int i = 0; i < 5; i++)
                {
                    Vector3 f = V3(foot.x, foot.y, 1f);
                    MsArcing(f, f + MsRound(i * 1.26f + 0.4f, 11f + 9f * flash, 0f), 0.8f, core, seed + i * 3, 3);
                }
            if (sky)  // the sky answering
                MsArcing(spark + V3(0f, 0f, 120f), spark, 1f + 1.2f * flash, StormWhite, seed + 17, 10);
            if (pose == HeraldPose.Hunch)  // charge crawling over it as it changes
                for (int i = 0; i < 6; i++)
                    MsArcing(MsRound(HHash(seed + i) * MathX.Tau, 15f, 6f + 34f * HHash(seed + i * 9)), MsRound(HHash(seed + i * 4) * MathX.Tau, 18f, 6f + 34f * HHash(seed + i * 2)), 0.7f, core, seed + i, 4);
            return true;
        }
    }
}
