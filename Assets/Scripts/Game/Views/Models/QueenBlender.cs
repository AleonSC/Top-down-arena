using UnityEngine;

namespace Arena
{
    /// The Hive Queen made in Blender (Docs/BlenderModels.md; Tools/Blender/queen.py) in the 3D view, in place of the figure built in code
    /// (MsQueen, SculptedBeasts.cs): six legs that step in threes, a belly that breathes, swells and curls to lay, wings, mandibles and
    /// antennae with something to do in each turn of her fight. She reddens in the Frenzy.
    public partial class ArenaApp
    {
        // Her legs, the left ones: hip, knee, foot as modelled
        static readonly Vector3[] QueenHip = { V3(22.5f, 6.6f, 19f), V3(18.5f, 6.6f, 19f), V3(14f, 6.6f, 19f) };
        static readonly Vector3[] QueenKnee = { V3(31f, 17.5f, 25f), V3(20f, 24.5f, 28f), V3(6.5f, 27.5f, 27f) };
        static readonly Vector3[] QueenFoot = { V3(35.5f, 22.5f, 0.6f), V3(19.5f, 32.5f, 0.6f), V3(-2.5f, 34f, 0.6f) };

        // Her belly's warp (BmBellyAt): how wide, how high, curled up (below 0: under her), swung to her left; the wave along it
        BmBone bmqOn;
        float bmqWide, bmqTall, bmqCurl, bmqWag, bmqWave, bmqT;
        System.Func<Vector3, float, Vector3> bmqWarp;

        Vector3 BmBellyAt(Vector3 p, float w)
        {
            float mid = 23f - 17f * Mathf.Pow(w, 1.8f), k = Mathf.Min(1f, w * 5f), wave = 1f + bmqWave * Mathf.Sin(bmqT * 3.2f + w * 9f);
            p.y *= Mathf.Lerp(1f, bmqWide * wave, k);
            p.z = mid + (p.z - mid) * Mathf.Lerp(1f, bmqTall * wave, k);
            float a = bmqCurl * w, c = Mathf.Cos(a), s = Mathf.Sin(a), dx = p.x - 6f, dz = p.z - 23f;
            p.x = 6f + dx * c + dz * s; p.z = 23f + dz * c - dx * s;
            a = bmqWag * w; c = Mathf.Cos(a); s = Mathf.Sin(a); dx = p.x - 6f;
            float y = p.y;
            p.x = 6f + dx * c - y * s; p.y = y * c + dx * s;
            Vector3 v = bmqOn.At(p);
            v.z = Mathf.Max(0.4f, v.z);
            return v;
        }

        bool BmQueen(Enemy e, float t)
        {
            if (BmBoss("HiveQueen") == null)
                return false;
            if (QnMoves)
            {
                BmQueenMove(e, QnMotionOf(e, t), t);  // (moves animated in Blender: QueenMoves.cs)
                return true;
            }
            queenTipHigh = 0f;
            var q = e.Queen;
            int stage = q == null ? 0 : (int)q.Stage;
            bool frz = stage >= (int)QueenStage.Frenzy, last = stage == (int)QueenStage.LastStand, boil = stage == (int)QueenStage.Frenzy, shift = q != null && q.TransT > 0f;
            float air = q != null ? Game.QueenAir(q) : 0f, swell = Game.QueenSwell(q), squash = QueenSquash(q), tt = q != null ? q.TurnT : 0f;
            var turn = q == null || shift ? QueenTurn.Rest : q.Turn;
            bool laying = swell > 0f && turn == QueenTurn.Eggs;
            if (frz)
            {
                bmTint = last ? new Rgba(0.92f, 0.56f, 0.46f) : new Rgba(1.05f, 0.66f, 0.48f);
                bmHot = QRed.WithAlpha(last ? 0.55f + 0.3f * Mathf.Sin(t * 5f) : 0.8f);
            }

            // what each turn has her do: reared up, crouched, the head's nod and turn, mandibles, belly, wings
            float breath = Mathf.Sin(t * 2.3f), rear = 0f, crouch = 0f, nod = 0.04f * breath, look = 0.08f * Mathf.Sin(t * 0.9f), jaw = 0.10f + 0.08f * Mathf.Max(0f, Mathf.Sin(t * 1.7f)), curl = 0.06f * breath, wag = 0.08f * Mathf.Sin(t * 1.1f), buzz = Mathf.Max(0f, Mathf.Sin(t * 0.7f) - 0.75f) * 2f, spread = 0f, pump = 0f, paw = 0f, shake = 0f, rate = 14f;
            if (shift)  // reared up, screaming
            {
                rear = 1f; jaw = 0.75f + 0.1f * Mathf.Sin(t * 37f); nod = -0.25f; buzz = 1f; spread = 0.7f; curl = -0.25f; shake = 0.7f; paw = 1f;
            }
            else
                switch (turn)
                {
                    case QueenTurn.Drones:  // calling her guard out, then sheltering behind it
                    {
                        float k = 1f - Mathf.Clamp01((tt - 1.2f) / 0.5f);
                        rear = 0.55f * k; jaw = 0.2f + 0.4f * k; buzz = 0.35f + 0.65f * k; spread = 0.5f * k; crouch = 0.35f * (1f - k); pump = k; curl = 0.25f * k; break;
                    }
                    case QueenTurn.Bombers:  // one flung off with each beat of her wings
                    case QueenTurn.Barrage:
                    {
                        float a = Mathf.Max(0f, BmStrike(tt - 0.6f, 0.9f, 0.12f));
                        buzz = 0.6f + 0.4f * a; spread = 0.4f + 0.3f * a; curl = 0.38f + 0.35f * a; rear = -0.15f * a; crouch = 0.15f + 0.25f * a; jaw = 0.35f; pump = a; rate = 24f; break;
                    }
                    case QueenTurn.Fan:  // a snap of the jaws, a lunge of the head
                    {
                        float a = BmStrike(tt - 0.6f, 0.9f, 0.1f), u = 0.5f + 0.5f * a;
                        rear = 0.30f * (1f - u); nod = -0.22f + 0.40f * u; jaw = Mathf.Lerp(0.75f, 0.02f, u); crouch = 0.25f * u; curl = 0.15f; rate = 28f; break;
                    }
                    case QueenTurn.Rings:  // up, and down hard with each ring
                    {
                        float a = BmStrike(tt - 0.6f, 1.6f, 0.12f), u = 0.5f + 0.5f * a;
                        rear = 0.8f * (1f - u); crouch = 0.7f * u; paw = 1f - u; jaw = 0.2f + 0.3f * (1f - u); buzz = 0.5f * (1f - u); spread = 0.4f * (1f - u); nod = 0.15f * u; pump = u; rate = 28f; break;
                    }
                    case QueenTurn.Eggs:  // her belly curled under, squeezed empty
                        rear = 0.35f * swell; curl = -0.45f * swell; jaw = 0.2f; pump = swell; crouch = laying ? 0f : 0.2f; break;
                    case QueenTurn.Cells:  // drumming on the wax
                    {
                        float a = Mathf.Max(0f, BmStrike(tt, 1.5f, 0.12f));
                        paw = -1f; crouch = 0.3f + 0.2f * a; nod = 0.12f; jaw = 0.25f; buzz = 0.4f * a; curl = 0.2f + 0.2f * a; rate = 24f; break;
                    }
                    case QueenTurn.Spray:  // honey from her mouth
                    {
                        float k = TEase(tt / 0.5f);
                        crouch = 0.35f * k; rear = 0.12f * k; nod = -0.12f + 0.04f * Mathf.Sin(t * 23f); jaw = 0.15f + 0.6f * k; curl = 0.30f * k; pump = 0.6f + 0.4f * Mathf.Sin(t * 9f); look = 0f; break;
                    }
                    case QueenTurn.Cloud:  // the swarm fanned out of her
                        buzz = 1f; spread = 0.8f; rear = 0.25f; curl = 0.45f + 0.08f * Mathf.Sin(t * 6f); jaw = 0.3f; break;
                    case QueenTurn.Dive:
                        buzz = air > 0f ? 1f : 0.3f; spread = 0.5f + 0.5f * air; curl = -0.30f * air; jaw = 0.3f + 0.4f * air; nod = -0.1f * air; rate = 30f; break;
                    case QueenTurn.LastStand:  // spent: sagging, twitching, dripping honey
                        crouch = 0.45f + 0.05f * breath; jaw = 0.45f + 0.15f * Mathf.Sin(t * 4.1f); nod = 0.10f + 0.06f * Mathf.Sin(t * 2.9f); wag = 0.20f * Mathf.Sin(t * 1.9f); buzz = Mathf.Max(0f, Mathf.Sin(t * 3.1f)); shake = 0.25f; curl = 0.1f * Mathf.Sin(t * 2.7f); break;
                }
            if (swell > 0f && turn == QueenTurn.Rest)  // heavy with the next eggs
            {
                crouch = 0.3f * swell; pump = swell; nod = 0.08f * swell;
            }
            if (boil)
                shake += 0.15f;
            BmEaseFor(e.Id * 4, t, rate);
            Vector3 v0 = BmEase(0, V3(rear, crouch, jaw)), v1 = BmEase(1, V3(nod, look, paw)), v2 = BmEase(2, V3(curl, wag, pump)), v3 = BmEase(3, V3(buzz, spread, 0f));
            rear = v0.x; crouch = v0.y; jaw = v0.z; nod = v1.x; look = v1.y; paw = v1.z; curl = v2.x; wag = v2.y; pump = v2.z; buzz = v3.x; spread = v3.y;

            MsWalk(e, out _, out float amt, out V2 mv);
            float way = msSteps.TryGetValue(e.Id, out var walked) ? walked.Way * MathX.Tau / 42f : 0f, up = air * 40f;
            Vector3 jolt = V3(Mathf.Sin(t * 61f), Mathf.Cos(t * 53f), 0f) * shake;
            bmRoot = BmBone.Root;
            var body = bmRoot.Turn(V3(9f, 0f, 21f), -0.50f * rear + 0.14f * crouch + 0.18f * air, 0.04f * Mathf.Sin(way) * amt, 0f, jolt + V3(0f, 0f, up + 3f * rear - 7f * crouch - 8f * squash + 0.7f * breath * (1f - air)));
            var head = body.Turn(V3(24f, 0f, 24f), nod + 0.30f * rear, look);
            var face = head.Turn(Vector3.zero, -0.52f, 0f, 0f, V3(31.5f, 0f, 24.5f));

            // the belly, level behind her as she rears
            bmqOn = body.Turn(V3(9f, 0f, 22.5f), 0.42f * rear - 0.10f * crouch);
            float beat = 1f + (0.02f + 0.05f * pump) * Mathf.Sin(t * (boil ? 7f : 2.6f + 8f * pump));
            bmqWide = beat * (1f + 0.26f * swell) * (last ? 0.78f : 1f) * (1f - 0.15f * air) * (1f + 0.25f * squash); bmqTall = beat * (1f + 0.18f * swell) * (last ? 0.84f : 1f) * (1f - 0.15f * air) * (1f - 0.4f * squash);
            bmqCurl = curl; bmqWag = wag - 0.05f * mv.Y * amt; bmqWave = 0.015f + 0.04f * pump; bmqT = t;
            if (bmqWarp == null)
                bmqWarp = BmBellyAt;
            BmPlace(Vector3.zero, Vector3.right, Vector3.forward);
            bmWarp = bmqWarp;
            BmDraw(bmM.Part("belly", bmLv));
            Vector3 tip = BmBellyAt(V3(-54f, 0f, 10f), 1f);
            queenTip = e.Disp + (mDir * tip.x + mSide * tip.y) * mU;
            BmHang("thorax", body);

            for (int s = -1; s <= 1; s += 2)
            {
                BmBone b = s > 0 ? body : body.Mirror(), ground = s > 0 ? BmBone.Root : BmBone.Root.Mirror();
                for (int i = 0; i < 3; i++)  // the legs: three planted while three step
                {
                    float ph = way + ((i + (s > 0 ? 0 : 1)) % 2) * MathX.Pi, idle = Mathf.Max(0f, Mathf.Sin(t * 1.3f + i * 2.1f + s) - 0.93f) * 30f * (1f - amt);
                    Vector3 hip = b.At(QueenHip[i]), foot = ground.At(QueenFoot[i] + V3(0f, 5f * Mathf.Max(0f, squash) + 3f * crouch, idle));
                    foot += V3(mv.X * 6f * Mathf.Sin(ph), mv.Y * 6f * Mathf.Sin(ph), 5f * Mathf.Max(0f, Mathf.Cos(ph))) * amt;
                    if (last)
                        foot += V3(Mathf.Sin(t * 17f + i * 3f), Mathf.Cos(t * 15f + i * 5f + s), 0f) * 0.5f;
                    if (i == 0 && paw > 0.02f)  // the front pair raised, clawing
                        foot = Vector3.Lerp(foot, b.At(V3(41f + 3f * Mathf.Sin(t * 9f + s), 15f, 16f + 3f * Mathf.Cos(t * 8f + s * 2f))), paw);
                    else if (i == 0 && paw < -0.02f)  // drumming
                        foot += V3(2f, -3f, 9f * Mathf.Max(0f, Mathf.Sin(t * 13f + s * 1.57f))) * -paw;
                    if (air > 0f)  // tucked up in the air
                        foot = Vector3.Lerp(foot, b.At(QueenHip[i] + V3(4f - 7f * i, 12f, -13f)), Mathf.Clamp01(air * 1.6f));
                    float la = (QueenKnee[i] - QueenHip[i]).magnitude, lb = (QueenFoot[i] - QueenKnee[i]).magnitude;
                    Vector3 bend = ground.Way(V3((i - 1) * -0.3f, 0.55f, 1f)), knee = BmKnee(hip, foot, la, lb, bend);
                    BmHang("thigh", BmBone.Along(hip, knee - hip, bend), 0f, 1f, (knee - hip).magnitude / 20f);
                    BmHang("shin", BmBone.Along(knee, foot - knee, bend), 0f, 1f, (foot - knee).magnitude / 27.5f);
                }
                for (int j = 0; j < 2; j++)  // the wings, beating
                {
                    float flap = Mathf.Sin(t * (air > 0f ? 80f : 57f) + j * 0.7f) * Mathf.Min(1f, buzz), back = (j == 0 ? 0.55f : 1.05f) - 0.45f * spread, rise = (j == 0 ? 0.62f : 0.42f) + 0.10f * spread + (0.22f + 0.45f * air) * flap - 0.25f * (last ? 1f - buzz : 0f);
                    Vector3 d = V3(-Mathf.Sin(back), Mathf.Cos(back), rise).normalized, ahead = Vector3.Cross(d, Vector3.forward).normalized;
                    if (ahead.x < 0f)
                        ahead = -ahead;
                    BmHang(j == 0 ? "wing" : "hindwing", new BmBone { O = b.At(V3(13.5f - 2f * j, 6.4f, 28f - 1.4f * j)), X = b.Way(d), Y = b.Way(ahead), Z = b.Way(Vector3.Cross(ahead, d)) }, 0.5f, 1f + 0.2f * spread + 0.35f * air);
                }
            }
            BmHang("head", head, 0.3f);
            BmHang("crown", last ? head.Turn(V3(30f, 0f, 32f), 0.05f, 0f, 0.28f) : head, 0.5f);  // (knocked askew by the end)
            for (int s = -1; s <= 1; s += 2)
            {
                var f = s > 0 ? face : face.Mirror();
                BmHang("mandible", f.Turn(Vector3.zero, 0f, jaw, 0f, V3(4.6f, 3f, -4.4f) * 1.12f), 0.3f);
                BmHang("antenna", f.Turn(Vector3.zero, 0.14f * Mathf.Sin(t * 3f + s) - 0.35f * rear + 0.3f * air, 0.12f * Mathf.Sin(t * 2.3f + s * 1.4f), 0f, V3(5f, 1.8f, 4.2f) * 1.12f), 0.3f);
            }

            BmQueenFx(e, t, face, tip, bmqWarp, up);
            return true;
        }

        /// What runs, drips and burns off her: honey with her eggs, the spray leaving her jaws, the leaks of her last stand, the Frenzy's embers.
        void BmQueenFx(Enemy e, float t, BmBone face, Vector3 tip, System.Func<Vector3, float, Vector3> belly, float up)
        {
            var q = e.Queen;
            if (q == null)
                return;
            var turn = q.TransT > 0f ? QueenTurn.Rest : q.Turn;
            float swell = Game.QueenSwell(q);
            if (swell > 0f && turn == QueenTurn.Eggs)  // honey running with the eggs
            {
                float p = 1f - swell, g = 4f + 4f * swell;
                MsGlow(tip.x, tip.y, tip.z, g, g, g, QHoney.WithAlpha(0.4f * swell));
                for (int i = 0; i < 4; i++)
                    MsGlow(tip.x - 2f - p * 20f, tip.y + (i - 1.5f) * 4f * p, Mathf.Max(1f, tip.z - 12f * p * p), 1.8f - p, 1.8f - p, 1.8f - p, QHoney);
            }
            if (turn == QueenTurn.Spray && q.TurnT > 0.4f)  // the stream leaving her jaws
                for (int i = 0; i < 6; i++)
                {
                    float p = MathX.Fmod(t * 3.4f + i / 6f, 1f), g = 1.4f + 1.6f * p;
                    Vector3 m = face.At(V3(9f, 0.8f * Mathf.Sin(i * 2.4f + t * 7f), -5.5f)) + V3(18f * p, 0f, -9f * p * p);
                    MsGlow(m.x, m.y, Mathf.Max(1f, m.z), g, g, g, QHoney.WithAlpha(1f - 0.6f * p));
                }
            if (q.Stage == QueenStage.LastStand)
                for (int i = 0; i < 6; i++)
                {
                    float p = MathX.Fmod(t * 0.5f + i / 6f, 1f);
                    Vector3 m = belly(V3(-12f - 5f * i, Mathf.Sin(i * 2.1f) * 12f, 8f), 0.3f + 0.1f * i);
                    MsGlow(m.x, m.y, Mathf.Max(1f, m.z - 14f * p), 2f - p, 2f - p, 1.6f - p * 0.6f, QHoney.WithAlpha(1f - 0.6f * p));
                }
            if (q.Stage == QueenStage.Frenzy)  // embers rising off her
                for (int i = 0; i < 14; i++)
                {
                    float p = MathX.Fmod(t * 0.6f + QRnd(i), 1f), a = QRnd(i + 9) * MathX.Tau, rr = 30f * (0.3f + 0.7f * QRnd(i + 3));
                    MsGlow(Mathf.Cos(a) * rr - 10f, Mathf.Sin(a) * rr, 12f + p * 44f + up, 1f, 1f, 1f, QOrange.WithAlpha(1f - p * 0.7f));
                }
        }

        // --- Played from Blender's moves (QueenMoves.cs) ------------------------------------------------------------------------

        // Her egg sac as Blender's soft body has it: each ring's middle and how far it has come, and its axes at rest and now
        const int QnRings = 10, QnRound = 8;
        readonly Vector3[] qnMid = new Vector3[QnRings], qnOff = new Vector3[QnRings], qnX = new Vector3[QnRings], qnY = new Vector3[QnRings], qnZ = new Vector3[QnRings];
        readonly float[] qnWide = new float[QnRings], qnTall = new float[QnRings];
        BmBone qnBody;          // her thorax, which the sac hangs on
        float qnBig, qnHigh;    // as she breathes and swells: how wide, how high
        float[] qnLoose;
        System.Func<Vector3, float, Vector3> qnSac;
        System.Func<Vector3, Vector3> qnSacWay;
        Vector3 qnWx, qnWy, qnWz;  // where the three directions go at the corner just placed

        void QnSacPose(BossClips c, float[] loose)
        {
            qnLoose = loose;
            for (int r = 0; r < QnRings; r++)
            {
                Vector3 off = Vector3.zero;
                for (int k = 0; k < QnRound; k++)
                    off += QnOff(r, k);
                qnOff[r] = off * (1f / QnRound);
                Vector3 top = c.Rest[r * QnRound], low = c.Rest[r * QnRound + QnRound / 2], left = c.Rest[r * QnRound + QnRound / 4];
                qnMid[r] = (top + low) * 0.5f; qnWide[r] = left.y; qnTall[r] = (top.z - low.z) * 0.5f;
            }
            for (int r = 0; r < QnRings; r++)
            {
                int a = Mathf.Max(0, r - 1), b = Mathf.Min(QnRings - 1, r + 1), left = QnRound / 4, right = left * 3;
                var was = BmBone.Along(Vector3.zero, qnMid[a] - qnMid[b], Vector3.forward);
                Vector3 x = (qnMid[a] + qnOff[a] - qnMid[b] - qnOff[b]).normalized, y = Vector3.up * (2f * qnWide[r]) + QnOff(r, left) - QnOff(r, right);
                y = (y - x * Vector3.Dot(x, y)).normalized;
                Vector3 z = Vector3.Cross(x, y);
                qnX[r] = x * was.X.x + y * was.Y.x + z * was.Z.x; qnY[r] = x * was.X.y + y * was.Y.y + z * was.Z.y; qnZ[r] = x * was.X.z + y * was.Y.z + z * was.Z.z;
            }
        }

        Vector3 QnOff(int ring, int k)
        {
            int i = (ring * QnRound + (k & QnRound - 1)) * 3;
            return new Vector3(qnLoose[i], qnLoose[i + 1], qnLoose[i + 2]);
        }

        /// How far a spot `out` of the way from a ring's middle to its rim (1), `round` it, has come.
        Vector3 QnMoved(int ring, float round, float far)
        {
            int k = (int)round;
            return Vector3.LerpUnclamped(qnOff[ring], Vector3.LerpUnclamped(QnOff(ring, k), QnOff(ring, k + 1), round - k), far);
        }

        /// A point of her sac (what's inside it too), from where it was modelled to where it is.
        Vector3 QnSacAt(Vector3 p, float w)
        {
            if (p.x >= 6f)  // her waist
            {
                qnWx = qnBody.X; qnWy = qnBody.Y; qnWz = qnBody.Z;
                return qnBody.At(p);
            }
            float along = (qnMid[0].x - p.x) / (qnMid[0].x - qnMid[QnRings - 1].x) * (QnRings - 1);
            int r = Mathf.Min((int)along, QnRings - 2);
            float f = along - r, g = Mathf.Min(f, 1f), k = Mathf.Min(1f, along * 0.55f), mid = Mathf.LerpUnclamped(qnMid[r].z, qnMid[r + 1].z, g);
            p.y *= Mathf.Lerp(1f, qnBig, k); p.z = mid + (p.z - mid) * Mathf.Lerp(1f, qnHigh, k);
            float y = p.y / Mathf.Lerp(qnWide[r], qnWide[r + 1], g), z = (p.z - mid) / Mathf.Lerp(qnTall[r], qnTall[r + 1], g), far = Mathf.Sqrt(y * y + z * z), round = far > 1e-4f ? Mathf.Atan2(y, z) / MathX.Tau * QnRound : 0f;
            if (round < 0f)
                round += QnRound;
            qnWx = Vector3.LerpUnclamped(qnX[r], qnX[r + 1], g); qnWy = Vector3.LerpUnclamped(qnY[r], qnY[r + 1], g); qnWz = Vector3.LerpUnclamped(qnZ[r], qnZ[r + 1], g);
            Vector3 off = Vector3.LerpUnclamped(QnMoved(r, round, far), QnMoved(r + 1, round, far), g);
            if (f > 1f)  // (her stinger, past the last ring: stiff, on from it)
            {
                float past = p.x - qnMid[r + 1].x;
                off += qnWx * past; off.x -= past;
            }
            p += off;
            p.z = Mathf.Max(0.4f, p.z);
            return p;
        }

        Vector3 QnSacWay(Vector3 d) => qnWx * d.x + qnWy * d.y + qnWz * d.z;

        /// The Hive Queen in a pose from Blender: every part where the clip has it, her own steps in her legs as she walks.
        void BmQueenMove(Enemy e, QnMotion s, float t)
        {
            var q = e.Queen;
            var stage = q == null ? QueenStage.Swarm : q.Stage;
            bool boil = stage == QueenStage.Frenzy, last = stage == QueenStage.LastStand, own = q == null || q.TransT > 0f || q.Turn != QueenTurn.Spray && q.Turn != QueenTurn.LastStand;
            float up = s.V[QueenClips.Up], glow = s.V[QueenClips.Glow], swell = Game.QueenSwell(q), spent = last ? Mathf.SmoothStep(0f, 1f, q.TurnT / 0.26f) : 0f;
            if (boil || last)
            {
                bmTint = last ? new Rgba(0.92f, 0.56f, 0.46f) : new Rgba(1.05f, 0.66f, 0.48f);
                bmHot = QRed.WithAlpha(Mathf.Min(1f, last ? 0.5f + 0.25f * Mathf.Sin(t * 5f) + 0.25f * glow : 0.75f + 0.2f * glow));
            }
            else if (glow > 0.01f)
                bmHot = (q != null && q.TransT > 0f && q.TransTo == QueenStage.Frenzy ? QRed : QHoney).WithAlpha(0.8f * Mathf.Min(1f, glow));
            if (q != null && q.TransT > 0f && q.TransTo == QueenStage.Frenzy)  // reddening as the scream leaves her
                bmTint = Rgba.White.Mix(new Rgba(1.05f, 0.66f, 0.48f), Mathf.Min(1f, glow));

            MsWalk(e, out _, out float amt, out V2 mv);
            amt *= s.V[QueenClips.Walk] * Mathf.Clamp01(1f - up / 8f);
            float way = msSteps.TryGetValue(e.Id, out var walked) ? walked.Way * MathX.Tau / 42f : 0f;
            // the whole of her sways as she walks; she looks where her prey is before the rest of her has turned there
            var sway = BmBone.Root.Turn(V3(9f, 0f, 0f), 0f, 0.04f * Mathf.Sin(way) * amt, 0f, V3(0f, 0f, 0.8f * amt * Mathf.Abs(Mathf.Sin(way))));
            Vector3 turn = s[QueenClips.Turn], look = s[QueenClips.Head];
            float watch = own ? Mathf.Clamp(MathX.WrapPi(s.Face - QueenFacing(e, e.Disp)), -0.6f, 0.6f) * 0.7f : 0f;
            var body = sway.Turn(V3(9f, 0f, 21f), turn.x, turn.y, turn.z, s[QueenClips.At] + V3(0f, 0f, up));
            var head = body.Turn(V3(24f, 0f, 24f), look.x, look.y + watch, look.z);
            var face = head.Turn(Vector3.zero, -0.52f, 0f, 0f, V3(31.5f, 0f, 24.5f));
            bmRoot = body;

            // the sac
            float beat = 1f + (0.02f + 0.02f * glow) * Mathf.Sin(t * (boil ? 7f : 2.6f + 7f * swell));
            qnBig = beat * (1f + 0.16f * swell) * (1f - 0.20f * spent); qnHigh = beat * (1f + 0.11f * swell) * (1f - 0.14f * spent);
            qnBody = body;
            QnSacPose(s.Clips, s.Loose);
            if (qnSac == null)
            {
                qnSac = QnSacAt; qnSacWay = QnSacWay;
            }
            BmPlace(sway.O, sway.X, sway.Z);
            qnBody = BmBone.Root.Turn(V3(9f, 0f, 21f), turn.x, turn.y, turn.z, s[QueenClips.At] + V3(0f, 0f, up));  // (in the sway's own frame)
            bmWarp = qnSac; bmWarpWay = qnSacWay;
            BmDraw(bmM.Part("belly", bmLv));
            bmWarp = null; bmWarpWay = null;
            Vector3 tip = sway.At(QnSacAt(V3(-54f, 0f, 10f), 1f));
            queenTip = e.Disp + (mDir * tip.x + mSide * tip.y) * mU; queenTipHigh = tip.z * mU;
            BmHang("thorax", body);

            for (int i = 0; i < 6; i++)  // the legs: where the clip has each foot, three planted while three step as she walks
            {
                int k = i % 3, d = i < 3 ? 1 : -1;
                BmBone b = d > 0 ? body : body.Mirror(), floor = d > 0 ? BmBone.Root : BmBone.Root.Mirror();
                float ph = way + ((k + (d > 0 ? 0 : 1)) % 2) * MathX.Pi, la = (QueenKnee[k] - QueenHip[k]).magnitude, lb = (QueenFoot[k] - QueenKnee[k]).magnitude;
                Vector3 hip = b.At(QueenHip[k]), foot = s[(d > 0 ? QueenClips.FootL : QueenClips.FootR) + 3 * k];
                if (foot.z < 3f)
                    foot += V3(mv.X * 6f * Mathf.Sin(ph), mv.Y * 6f * Mathf.Sin(ph), 5f * Mathf.Max(0f, Mathf.Cos(ph))) * amt;
                foot = hip + (foot - hip) * Mathf.Min(1f, 1.12f * (la + lb) / Mathf.Max(1f, (foot - hip).magnitude));
                Vector3 bend = (up > 1f ? b : floor).Way(V3((k - 1) * -0.3f, 0.55f, 1f)), knee = BmKnee(hip, foot, la, lb, bend);
                BmHang("thigh", BmBone.Along(hip, knee - hip, bend), 0f, 1f, (knee - hip).magnitude / 20f);
                BmHang("shin", BmBone.Along(knee, foot - knee, bend), 0f, 1f, (foot - knee).magnitude / 27.5f);
            }
            float buzz = Mathf.Clamp01(s.V[QueenClips.Buzz]), span = s.V[QueenClips.Span], beats = 0.20f + 0.25f * Mathf.Clamp01(up / 40f);
            for (int i = 0; i < 4; i++)  // the wings: where the clip has them, beating
            {
                int d = i < 2 ? 1 : -1, j = i % 2, n = (d > 0 ? QueenClips.WingL : QueenClips.WingR) + 2 * j;
                BmBone b = d > 0 ? body : body.Mirror();
                float back = s.V[n], rise = s.V[n + 1] + beats * buzz * Mathf.Sin(t * (up > 1f ? 80f : 57f) + j * 0.7f);
                Vector3 v = V3(-Mathf.Sin(back), Mathf.Cos(back), rise).normalized, ahead = V3(Mathf.Cos(back), Mathf.Sin(back), 0f);
                BmHang(j == 0 ? "wing" : "hindwing", new BmBone { O = b.At(V3(13.5f - 2f * j, 6.4f, 28f - 1.4f * j)), X = b.Way(v), Y = b.Way(ahead), Z = b.Way(Vector3.Cross(ahead, v)) }, 0.5f, span);
            }
            BmHang("head", head, 0.3f);
            BmHang("crown", spent > 0f ? head.Turn(V3(30f, 0f, 32f), 0.05f * spent, 0f, 0.28f * spent, V3(0f, 0f, 9f * Mathf.Sin(Mathf.PI * spent))) : head, 0.5f);  // (knocked askew as her last stand begins)
            for (int d = -1; d <= 1; d += 2)
            {
                var f = d > 0 ? face : face.Mirror();
                int a = d > 0 ? QueenClips.FeelerL : QueenClips.FeelerR;
                BmHang("mandible", f.Turn(Vector3.zero, 0f, s.V[QueenClips.Jaw + (d > 0 ? 0 : 1)], 0f, V3(4.6f, 3f, -4.4f) * 1.12f), 0.3f);
                BmHang("antenna", f.Turn(Vector3.zero, s.V[a] + 0.08f * Mathf.Sin(t * 3f + d), 0.08f * Mathf.Sin(t * 2.3f + d * 1.4f) - s.V[a + 1], 0f, V3(5f, 1.8f, 4.2f) * 1.12f), 0.3f);
            }
            BmQueenFx(e, t, face, tip, qnSac, up);
            if (q != null && q.TransT <= 0f)
                QnFlecks(q, s, face, tip);
        }

        /// What flies as something lands or leaves her: wax off the floor where her forelegs come down, honey off her jaws and the tip of her sac.
        void QnFlecks(QueenState q, QnMotion s, BmBone face, Vector3 tip)
        {
            Vector3 paw = V3(39f, 19f, 1f), other = V3(39f, -19f, 1f);
            switch (s.Clip)
            {
                case "Slam": QnBurst(paw, s.Shot, 9, 26f, HiveWax, s.Shots); QnBurst(other, s.Shot, 9, 26f, HiveWax, s.Shots + 7); break;
                case "Drum": QnBurst(paw, s.At - Game.CellWarn, 8, 20f, HiveWax, 3); QnBurst(other, s.At - Game.CellWarn, 8, 20f, HiveWax, 5); break;
                case "Dive": QnBurst(V3(-6f, 0f, 1f), q.DiveT - Game.DiveLand, 16, 48f, HiveWax, q.Dives); break;
                case "Spit": QnBurst(face.At(V3(9f, 0f, -5f)), s.Shot, 7, 16f, QHoney, s.Shots); break;
                case "FlingR": case "FlingL": case "Mortar": QnBurst(tip, s.Shot, 7, 15f, QHoney, s.Shots); break;
                case "Reel": QnBurst(tip, s.Shot, 9, 20f, QHoney, s.Shots); break;
            }
        }

        /// Flecks thrown out of `at`, `since` seconds ago, `far` at most, falling.
        void QnBurst(Vector3 at, float since, int n, float far, Rgba c, int seed)
        {
            float u = since / 0.42f;
            if (u < 0f || u >= 1f)
                return;
            for (int i = 0; i < n; i++)
            {
                float a = MathX.Tau * (i + QRnd(seed * 13 + i)) / n, r = far * (0.4f + 0.6f * QRnd(seed * 7 + i + 40)) * (1f - (1f - u) * (1f - u)), g = (1.5f + QRnd(seed + i * 3)) * (1f - 0.6f * u);
                float z = at.z + (14f + 18f * QRnd(seed * 5 + i)) * 4f * u * (0.6f - u);
                if (z > 0.3f)
                    MsGlow(at.x + Mathf.Cos(a) * r, at.y + Mathf.Sin(a) * r, z, g, g, g, c.WithAlpha(1f - u * u));
            }
        }
    }
}
