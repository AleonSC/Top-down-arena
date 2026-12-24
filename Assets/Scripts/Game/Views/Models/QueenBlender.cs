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

            if (laying)  // honey running with the eggs
            {
                float p = 1f - swell, g = 4f + 4f * swell;
                MsGlow(tip.x, tip.y, tip.z, g, g, g, QHoney.WithAlpha(0.4f * swell));
                for (int i = 0; i < 4; i++)
                    MsGlow(tip.x - 2f - p * 20f, tip.y + (i - 1.5f) * 4f * p, Mathf.Max(1f, tip.z - 12f * p * p), 1.8f - p, 1.8f - p, 1.8f - p, QHoney);
            }
            if (turn == QueenTurn.Spray && tt > 0.4f)  // the stream leaving her jaws
                for (int i = 0; i < 6; i++)
                {
                    float p = MathX.Fmod(t * 3.4f + i / 6f, 1f), g = 1.4f + 1.6f * p;
                    Vector3 m = face.At(V3(9f, 0.8f * Mathf.Sin(i * 2.4f + t * 7f), -5.5f)) + V3(18f * p, 0f, -9f * p * p);
                    MsGlow(m.x, m.y, Mathf.Max(1f, m.z), g, g, g, QHoney.WithAlpha(1f - 0.6f * p));
                }
            if (last)
                for (int i = 0; i < 6; i++)
                {
                    float p = MathX.Fmod(t * 0.5f + i / 6f, 1f);
                    Vector3 m = BmBellyAt(V3(-12f - 5f * i, Mathf.Sin(i * 2.1f) * 12f, 8f), 0.3f + 0.1f * i);
                    MsGlow(m.x, m.y, Mathf.Max(1f, m.z - 14f * p), 2f - p, 2f - p, 1.6f - p * 0.6f, QHoney.WithAlpha(1f - 0.6f * p));
                }
            if (boil)  // embers rising off her
                for (int i = 0; i < 14; i++)
                {
                    float p = MathX.Fmod(t * 0.6f + QRnd(i), 1f), a = QRnd(i + 9) * MathX.Tau, rr = 30f * (0.3f + 0.7f * QRnd(i + 3));
                    MsGlow(Mathf.Cos(a) * rr - 10f, Mathf.Sin(a) * rr, 12f + p * 44f + up, 1f, 1f, 1f, QOrange.WithAlpha(1f - p * 0.7f));
                }
            return true;
        }
    }
}
