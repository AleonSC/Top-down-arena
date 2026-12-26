using UnityEngine;

namespace Arena
{
    /// What the Ninja and the dead call up, made in Blender (AbilityBlender.cs, whose switch they share; Tools/Blender/spirits.py): Dragon's Dogma's
    /// dragon, the Spirit Avatar, the Oni Mask, Forbidden Path's beast, the Five Shadow Gong, the paper cranes, the bamboo, the armor plates, the needles
    /// and kunai, Spirit Ward's charm; the bone soldiers of the Phalanx and the Skeleton Guards, the Bone Prison's ribs, the thrown scythes; the Runic
    /// Array's swords and the Soul Lantern. Each on the clock and at the size of the look it stands in for (SculptedForms.cs, SculptedHerd.cs, ...).
    public partial class ArenaApp
    {
        const int SpiritThings = 80000000;  // (their ids for MsThingBegin, past the relics': + 16 a player, + 2000000 the gongs, + 4000000 the plates)

        /// A place in the arena, `z` px off the floor, in the figure's frame.
        Vector3 AbHere(V2 p, float z)
        {
            V2 d = p - mO;
            return V3((d.X * mDir.X + d.Y * mDir.Y) / mU, (d.X * mSide.X + d.Y * mSide.Y) / mU, (z - m3Rise) / mU);
        }

        /// How high a shot being drawn flies (PvShotAt).
        float AbShotZ => rlOn && rlShot ? rlZ0 : PvShotLift;

        /// A thing of one group, `body`, lying in the air along `ang`: a needle, a kunai, a sword. Many at once, none of them with an id of its own.
        void AbDart(string name, V2 at, float z, float ang, float unit, Rgba edge, float alpha, float roll = 0f, float white = 0f)
        {
            bool shot = rlOn;  // (its relief ends here; PvFloor follows)
            int mode = FormFloor();
            if (MsThingBegin(FormCopy(), at, ang, unit, edge, 22f, ((int)(at.X * 7f) * 31 + (int)(at.Y * 7f)) & 0xfffff, alpha * glAlpha, white, z))
            {
                if (BmAb(name))
                    BmHang("body", BmBone.Root.Turn(Vector3.zero, 0f, 0f, roll));
                MsThingEnd();
            }
            if (!shot)
                FormDone(at, mode);
        }

        // --- Dragon's Dogma -----------------------------------------------------------------------------------------------

        // Its path (dgPts) in the figure's frame, and half how thick it is there; the length of body being laid along it now
        Vector3[] abDgAt = new Vector3[128];
        float[] abDgWide = new float[128];
        int abDgN;
        float abDgFrom, abDgLong;
        System.Func<Vector3, float, Vector3> abDgWarp;

        /// The dragon along dgPts (DrawDogma), rising and falling as it flies: it comes up out of the seal and goes back down into it.
        void AbDragon(Player p, float t, float life)
        {
            int n = Mathf.Min(dgPts.Count, abDgAt.Length);
            if (n < 4 || life <= 0.02f)
                return;
            V2 mid = dgPts[n / 2];
            if (!MsThingBegin(SpiritThings + p.Id * 16, mid, 0f, 1f, DgCore, 260f, FormPose(t), life, 0f, -0.001f))  // (under the floor: cut off there)
                return;
            if (!BmAb("SpiritDragon"))
            {
                MsThingEnd();
                return;
            }
            bmLv = gmOn ? 0 : 1;
            abDgN = n;
            bool tailOut = dgU[n - 1] > 0.9f;
            for (int i = 0; i < n; i++)
            {
                float far = dgU[i] * Game.DogmaLen, w = DogmaWidth(dgU[i], t);
                abDgWide[i] = w = Mathf.Lerp(w / (1f + 0.7f * DogmaLump(dgU[i])), w, 0.45f);  // (what it swallows: less of a swelling than in the flat drawing)
                abDgAt[i].z = 6f + w * 0.9f + 8f * (1f + Mathf.Sin(far * 0.021f - t * 5f)) * Mathf.Min(1f, far / 60f + 0.35f);
            }
            for (int i = n - 2; i >= 0; i--)  // where it winds round its prey, it lies on its own coils, its head on top of them
            {
                float w = abDgWide[i], z = Mathf.Max(abDgAt[i].z, abDgAt[i + 1].z - 5f);
                for (int j = i + 9; j < n; j += 2)
                {
                    float near = (w + abDgWide[j]) * 0.95f, d2 = (dgPts[i] - dgPts[j]).LengthSq;
                    if (d2 < near * near)
                        z = Mathf.Max(z, abDgAt[j].z + 0.72f * Mathf.Sqrt(near * near - d2));
                }
                abDgAt[i].z = Mathf.Min(z, 128f + 0.25f * w);
            }
            for (int i = 1; i < n; i++)
                abDgAt[i].z = Mathf.Max(abDgAt[i].z, abDgAt[i - 1].z - 6f);
            for (int i = 0; i < n; i++)
            {
                float z = abDgAt[i].z, under = -abDgWide[i] * 1.1f;
                if (!tailOut)
                    z = Mathf.Lerp(under, z, Mathf.SmoothStep(0f, 1f, (n - 1 - i) / 9f));
                if (!dgHead)
                    z = Mathf.Lerp(under, z, Mathf.SmoothStep(0f, 1f, i / 9f));
                abDgAt[i] = AbHere(dgPts[i], z);
            }
            // the body, one length after another
            if (abDgWarp == null)
                abDgWarp = AbDragonCurve;
            float all = n - 1f;
            int parts = Mathf.Max(1, Mathf.RoundToInt(all / 4f));
            abDgLong = all / parts;
            var seg = bmM.Part("seg", bmLv);
            for (int k = 0; k < parts; k++)
            {
                abDgFrom = k * abDgLong;
                BmPlace(Vector3.zero, Vector3.right, Vector3.forward);
                bmWarp = abDgWarp; bmWarpWay = abWay ?? (abWay = AbCurveWay);
                BmDraw(seg);
                bmWarp = null; bmWarpWay = null;
            }
            for (int k = 0; k < 2; k++)
                AbDragonLegs(k == 0 ? 0.2f : 0.5f, t);
            if (tailOut)
                for (int k = -1; k <= 1; k++)  // the fronds of its tail
                {
                    float flick = Mathf.Sin(t * 14f + k * 2.1f), len = (k == 0 ? 62f : 46f) * (1f + 0.12f * flick);
                    Vector3 end = abDgAt[n - 1], back = (end - abDgAt[n - 4]).normalized, side = Vector3.Cross(Vector3.forward, back).normalized;
                    for (int i = 0; i < 4; i++)
                    {
                        float u = i / 3f;
                        abC[i] = end + back * (len * (u - 0.05f) * (1f - 0.12f * Mathf.Abs(k))) + side * (k * 21f * u * (1f - 0.25f * u) + 6f * Mathf.Sin(t * 14f + k * 2.1f - u * 3f) * u) + V3(0f, 0f, (k == 0 ? 9f : 2f) * u + 4f * Mathf.Sin(t * 9f - u * 3f + k) * u);
                    }
                    AbAlong("frond", 4, 62f, Vector3.forward, k == 0 ? 1.15f : 0.85f);
                }
            if (dgHead)
                AbDragonHead(p, t);
            MsThingEnd();
        }

        Vector3 AbDragonCurve(Vector3 p, float w)
        {
            float s = abDgFrom + p.x / 36f * abDgLong, c = Mathf.Clamp(s, 0f, abDgN - 1.001f);
            int i = (int)c;
            float u = c - i;
            Vector3 a = abDgAt[i], b = abDgAt[i + 1], x = (Vector3.Lerp(b, abDgAt[Mathf.Min(i + 2, abDgN - 1)], u) - Vector3.Lerp(abDgAt[Mathf.Max(0, i - 1)], a, u)).normalized;
            abWx = x;
            abWy = Vector3.Cross(Vector3.forward, x).normalized;
            abWz = Vector3.Cross(x, abWy);
            float r = Mathf.Lerp(abDgWide[i], abDgWide[i + 1], u) * 0.1f;
            return Vector3.Lerp(a, b, u) + x * ((s - c) * 9f) + abWy * (p.y * r) + abWz * (p.z * r);
        }

        /// A pair of legs, paddling at the air.
        void AbDragonLegs(float u, float t)
        {
            int i = 1;
            while (i < abDgN - 2 && dgU[i] < u)
                i++;
            if (dgU[i] < u - 0.03f || dgU[i] > u + 0.03f || abDgAt[i].z < 8f)  // (that part isn't out, or has gone back in)
                return;
            Vector3 fwd = (abDgAt[i - 1] - abDgAt[i + 1]).normalized, left = Vector3.Cross(Vector3.forward, fwd).normalized;
            float w = abDgWide[i];
            for (int s = -1; s <= 1; s += 2)
            {
                float paddle = Mathf.Sin(t * 10f + s * 1.6f + u * 9f);
                Vector3 hip = abDgAt[i] + left * (s * w * 0.62f) - V3(0f, 0f, w * 0.35f);
                Vector3 foot = hip + left * (s * 25f) + fwd * (22f + paddle * 13f) + V3(0f, 0f, -13f + 5f * Mathf.Cos(t * 10f + s * 1.6f + u * 9f));
                foot.z = Mathf.Max(5f, foot.z);
                Vector3 at = BmLimb("legU", "legL", 26f, 24f, hip, foot, left * s - fwd * 0.8f + V3(0f, 0f, 0.5f), out Vector3 end);
                var f = BmBone.Along(at, (fwd + end * 0.5f + left * (s * 0.2f)).normalized, Vector3.forward);
                BmHang("claw", s > 0 ? f : f.Mirror());
            }
        }

        void AbDragonHead(Player p, float t)
        {
            const float HS = 1.55f;
            float jaw = DogmaJaw(p), up = Mathf.Clamp01(p.DogmaSince / 0.12f);
            Vector3 f = abDgAt[0] - abDgAt[3];
            f.z *= 0.6f;
            var neck = BmBone.Along(abDgAt[0], f, Vector3.forward);
            var head = neck.Turn(Vector3.zero, 0.05f * Mathf.Sin(t * 5f) - 0.16f * jaw, 0.06f * Mathf.Sin(t * 3.1f), 0.05f * Mathf.Sin(t * 4f));
            float s0 = HS * Mathf.Lerp(0.5f, 1f, up);
            BmHang("head", head, 0f, s0);
            BmHang("jaw", head.Turn(V3(0f, 0f, -4f) * s0, 0.05f + 0.62f * jaw), 0f, s0);
            for (int k = 0; k < 12; k++)  // the mane, streaming back over its shoulders
            {
                float s = k % 2 == 0 ? 1f : -1f, j = k / 2, a = 1.45f - 0.42f * j, r = 10.6f * s0;
                Vector3 o = V3(0f, s * Mathf.Cos(a), Mathf.Sin(a));
                for (int i = 0; i < 4; i++)
                {
                    float u = i / 3f, wave = Mathf.Sin(t * 10f + k * 1.3f - u * 3.4f) * 6.5f * u;
                    int q = Mathf.Min((int)(u * 5.4f), abDgN - 1);
                    Vector3 on = Vector3.Lerp(head.At(V3((-7f - 2f * (j % 3f)) * s0, 0f, 0f)), abDgAt[q], u * 0.85f);
                    abC[i] = on + head.Way(o) * (r * (0.86f + (0.95f + 0.12f * j) * u)) + head.Y * wave - head.X * (14f * u);
                }
                AbAlong("strand", 4, 48f, head.Way(o), s0 * (1.05f - 0.08f * j));
            }
            for (int s = -1; s <= 1; s += 2)  // the whiskers
            {
                for (int i = 0; i < 6; i++)
                {
                    float u = i / 5f;
                    abC[i] = head.At(V3(35f + 5f * u - 72f * u * u, s * (5.6f + 27f * u + Mathf.Sin(t * 8f - u * 5f) * 8f * u), 0.6f + 7f * Mathf.Sin(u * 2.2f) + 4f * Mathf.Sin(t * 6f - u * 4f + s) * u) * s0);
                }
                AbAlong("whisk", 6, 74f, Vector3.forward, s0);
            }
        }

        // --- The Ninja's forms --------------------------------------------------------------------------------------------

        /// Spirit Avatar's ink giant (MsSpiritForm begins and ends it): `blade` the brush's angle to its left.
        void AbAvatar(float blade, float t)
        {
            float b = Mathf.Sin(t * 1.8f) * 2f, lean = Mathf.Clamp(blade, -1.6f, 1.6f) * 0.22f;
            for (int i = 0; i < 5; i++)  // the tail of ink it rises on
            {
                float u = i / 4f;
                abC[i] = V3(-1f - 17f * u * u, Mathf.Sin(t * 3f + u * 5f) * 7f * u, 63f + b - 60f * u);
            }
            AbAlong("tail", 5, 78f, Vector3.right);
            var body = BmBone.Root.Turn(V3(0f, 0f, 60f), 0.10f, lean, 0f, V3(0f, 0f, b));
            BmHang("body", body);
            BmHang("head", body.Turn(V3(3f, 0f, 94f), 0.10f + 0.03f * Mathf.Sin(t * 1.8f + 1f), lean * 0.7f));
            float c = Mathf.Cos(blade), s2 = Mathf.Sin(blade);
            Vector3 butt = V3(10f + c * 22f, s2 * 22f, 68f), tip = V3(10f + c * 164f, s2 * 164f, 3f), way = (tip - butt).normalized;
            BmHang("brush", BmBone.Along(butt, way, Vector3.forward));
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 sh = body.At(V3(-1f, s * 23f, 85f)), hand = butt + way * (s > 0 ? 13f : 31f), end;
                hand = BmLimb("armU", "armL", 38f, 40f, sh, hand, V3(-0.6f, s * 0.8f, -0.9f), out end);
                Vector3 x = (end - way * Vector3.Dot(end, way)).normalized;
                BmHang("hand", new BmBone { O = hand, X = x, Y = way, Z = Vector3.Cross(x, way) });
            }
        }

        /// The Oni Mask (MsOniForm).
        void AbOni(float glow, bool cracked)
        {
            bmHot = Rgba.White.WithAlpha(0.6f * glow);
            BmHang("mask", BmBone.Root);
            bmHot = default(Rgba);
            if (cracked)
                BmHang("crack", BmBone.Root);
        }

        /// Forbidden Path's beast (MsBeastForm): `ph` its stride, `leap` how far off the ground it is (0..1).
        void AbBeast(float ph, bool moving, float leap, float t)
        {
            float run = moving ? 1f - leap : 0f, idle = moving || leap > 0f ? 0f : 1f, bob = Mathf.Sin(ph * 2f) * 1.1f * (moving ? 1f : 0.3f), breath = Mathf.Sin(t * 4f) * idle;
            var body = BmBone.Root.Turn(V3(-4f, 0f, 24f), 0.08f * run * Mathf.Sin(ph) - 0.20f * leap, 0f, 0f, V3(0f, 0f, bob * 0.7f + 0.4f * breath));
            BmHang("body", body);
            var neck = body.Turn(V3(18f, 0f, 29f), 0.10f * run - 0.07f * run * Mathf.Sin(ph) + 0.12f * leap + 0.02f * breath, 0.10f * idle * Mathf.Sin(t * 0.9f));
            BmHang("neckF", neck);
            var head = neck.Turn(V3(31f, 0f, 37f), 0.12f + 0.05f * leap, 0.14f * idle * Mathf.Sin(t * 0.9f + 0.4f));
            BmHang("head", head, 0.4f);
            BmHang("jaw", head.Turn(V3(34f, 0f, 35f), 0.12f + 0.16f * Mathf.Abs(Mathf.Sin(t * 3f)) + 0.35f * leap), 0.4f);
            for (int l = 0; l < 4; l++)
            {
                bool front = l < 2;
                float s = l % 2 == 0 ? -1f : 1f, q = ph + (front ? 0f : MathX.Pi) + (l % 2) * 0.6f, lift = Mathf.Max(0f, Mathf.Cos(q)) * run;
                Vector3 hip = body.At(V3(front ? 14f : -21f, s * 7.4f, 23.6f)), foot = V3((front ? 18f : -20f) + Mathf.Sin(q) * 14f * run + (front ? 15f : -16f) * leap, s * 10f, 2.6f + 6f * lift + 9f * leap);
                AbLeg(front ? "foreU" : "hindU", front ? "foreL" : "hindL", "paw", front ? 13f : 13.6f, front ? 13.6f : 14.6f, hip, foot, V3(front ? -1f : 1f, s * 0.12f, 0.1f), 2.6f, 0.6f * lift + 0.7f * leap);
            }
            for (int i = 0; i < 5; i++)
            {
                float u = i / 4f;
                abC[i] = body.At(V3(-30f, 0f, 27.4f)) + V3(-40f * u, Mathf.Sin(ph * 0.5f + t * 2f - u * 4f) * 9f * u, -9f * u + 20f * u * u);
            }
            AbAlong("tail", 5, 42f, Vector3.forward);
        }

        // --- What the Ninja sets out --------------------------------------------------------------------------------------

        /// The Five Shadow Gong at `g`, `high` off the floor as it falls; `swing`: its disc after the strike, `glow`: how it rings with light.
        void AbGong(V2 g, float high, float fade, float swing, float glow)
        {
            int mode = FormFloor(), id = SpiritThings + 2000000 + (((int)g.X * 31 + (int)g.Y) & 0xffff) * 2;
            if (MsThingBegin(id, g, MathX.Pi / 2f, 1f, FsgPale.WithAlpha(0.8f), 118f, (int)(high) + (int)(swing * 200f) * 1024, fade, 0f, high))
            {
                if (BmAb("ShadowGong"))
                {
                    BmHang("frame", BmBone.Root);
                    float k = 1f + 0.9f * glow;
                    bmTint = new Rgba(k, k, k);
                    BmHang("disc", BmBone.Root.Turn(V3(0f, 0f, 98f), swing * 1.2f, 0f, swing * 0.35f), 0.3f);
                    bmTint = Rgba.White;
                }
                MsThingEnd();
            }
            FormDone(g, mode);
        }

        /// The Ninja's mallet, from the hands at `grip` out along `dir`.
        void AbGongMallet(V2 grip, V2 dir)
        {
            int mode = FormFloor();
            if (MsThingBegin(FormCopy(), grip, dir.Angle, 1f, FsgPale.WithAlpha(0.7f), 50f, (int)(dir.Angle * 100f)))
            {
                if (BmAb("ShadowGong"))
                    BmHang("mallet", BmBone.Along(V3(0f, 0f, 26f), V3(46f, 0f, 12f), Vector3.forward));
                MsThingEnd();
            }
            FormDone(grip, mode);
        }

        static readonly Rgba CraneEdge = new Rgba(0.78f, 0.7f, 0.95f);

        /// One of the paper cranes, `scale` its size, in the figure now begun.
        void AbCrane(Vector3 at, float heading, float flap, float bank, float scale)
        {
            float beat = Mathf.Sin(flap);
            var b = BmBone.Along(at + V3(0f, 0f, -beat * 1.2f * scale), V3(Mathf.Cos(heading), Mathf.Sin(heading), 0f), Vector3.forward).Turn(Vector3.zero, -0.08f + 0.06f * beat, 0f, bank);
            BmHang("body", b, 0f, scale);
            for (int s = -1; s <= 1; s += 2)
            {
                float up = 0.30f + 0.72f * beat;
                var w = b.Turn(V3(-1f, s * 0.9f, 1.4f) * scale, 0f, 0f, -s * up);
                w.O = b.At(V3(0f, s * 0.9f, 1.4f) * scale);
                BmHang("wing", s > 0 ? w : w.Mirror(), 0f, scale);
            }
        }

        /// The ring of them round p (DrawCraneRing): in two figures, what flies behind the player and what flies before.
        void AbCraneRing(Player p, float clock)
        {
            int mode = FormFloor();
            V2 c = p.Disp, into = new V2(pvFwd.x, pvFwd.y).Normalized();
            for (int half = 0; half < 2; half++)
            {
                if (!MsThingBegin(SpiritThings + p.Id * 16 + 1 + half, c + into * (half == 0 ? 46f : -46f), 0f, 1f, CraneEdge.WithAlpha(0.5f), 130f, FormPose(clock)))
                    continue;
                if (BmAb("PaperCrane"))
                {
                    bmLv = gmOn ? 0 : 1;
                    for (int i = 0; i < p.HpcN; i++)
                    {
                        float born = Game.HpcBorn(i), heading;
                        if (clock < born)
                            continue;
                        V2 at = Game.HpcSlot(i, clock, out heading);
                        if (at.Dot(into) > 0f != (half == 0))
                            continue;
                        float z = Mathf.Lerp(20f, 27f + 15f * Mathf.Sin(i * 2.4f + clock * 1.3f), Mathf.Clamp01((clock - born) * 2f));
                        V2 way = V2.FromAngle(heading);
                        AbCrane(AbHere(c + at, z), Mathf.Atan2(way.X * mSide.X + way.Y * mSide.Y, way.X * mDir.X + way.Y * mDir.Y), clock * 14f + i * 1.7f, 0.22f, 0.95f);
                    }
                }
                MsThingEnd();
            }
            FormDone(c, mode);
        }

        /// A crane in flight (DrawCraneShot).
        void AbCraneShot(V2 at, float ang, float t, int id)
        {
            float z = AbShotZ;
            if (!MsThingBegin(FormCopy(), at, ang, 1.2f, CraneEdge, 26f, FormPose(t), glAlpha, 0f, z))
                return;
            if (BmAb("PaperCrane"))
                AbCrane(Vector3.zero, 0f, t * 26f + id * 1.7f, 0.3f * Mathf.Sin(t * 5f + id), 1f);
            MsThingEnd();
        }

        /// A stalk of the Bamboo Grove, `h` px of it out of the floor, leaning `lean` to the right of the screen.
        void AbBamboo(BgStalk s, float h, V2 up)
        {
            float unit = s.W / 5f * 1.12f;
            int seed = (int)Mathf.Abs(s.Base.X * 7f + s.Base.Y * 13f);
            if (h <= 0.5f || !MsThingBegin(FormCopy(), s.Base, (up * -1f).Angle, unit, BgNode.WithAlpha(0.45f), 40f, ((int)(h * 8f) << 8) + (seed & 255), 1f, 0f, h - 61f * unit))
                return;
            if (BmAb("BambooStalk"))
            {
                float k = s.Fence ? 1.12f : 0.92f + 0.05f * (seed % 5);
                bmTint = new Rgba(k, k, k * 0.96f);
                BmHang(seed % 3 == 0 ? "caneB" : "cane", BmBone.Root.Turn(V3(0f, 0f, 61f - h / unit), 0f, 0f, Mathf.Atan2(s.Lean, 1f) * (mSide.Dot(new V2(-up.Y, up.X)) > 0f ? -1f : 1f)));
                bmTint = Rgba.White;
            }
            MsThingEnd();
        }

        /// One plate of the Ceremonial Armor (DrawCerePlate) hanging at `slot`, its face out along `ang`; `e`: how far it has dropped in.
        void AbPlate(V2 slot, float ang, float spawn, float e, float hpFrac, float flash, float seed, float t)
        {
            int mode = FormFloor(), hurt = hpFrac < 0.34f ? 2 : hpFrac < 0.67f ? 1 : 0;
            float glint = Mathf.Max(0f, 1f - Mathf.Abs(MathX.Fmod(t * 0.7f + seed, 2.4f) - 0.6f) * 5f) * (fxReduced ? 0f : 0.22f);
            if (MsThingBegin(SpiritThings + 4000000 + Mathf.RoundToInt(seed * 10f), slot, ang + (1f - spawn) * MathX.Tau * 1.5f, CereK * (1f + (1f - e) * 0.6f), CereGoldLt.WithAlpha(0.8f), 18f, hurt + FormPose(t) * 4, glAlpha * Mathf.Min(1f, spawn * 2.5f),
                Mathf.Max(flash, glint), 24f + Mathf.Sin(t * 4f + seed) * 0.9f + (1f - e) * 46f * CereK))
            {
                if (spawn < 1f)
                    MsGlow(0f, 0f, 60f, 0.5f, 0.5f, 56f, CereGoldLt.WithAlpha(0.3f * (1f - spawn)));  // the beam it comes down
                if (BmAb("CerePlate"))
                {
                    var b = BmBone.Root.Turn(V3(0f, 0f, 8f), 0.10f + 0.05f * Mathf.Sin(t * 3f + seed), 0f, 0.05f * Mathf.Sin(t * 2.2f + seed * 2f));
                    BmHang("plate", b);
                    if (hurt > 0)
                        BmHang("crackA", b);
                    if (hurt > 1)
                        BmHang("crackB", b);
                }
                MsThingEnd();
            }
            FormDone(slot, mode);
        }

        /// Spirit Ward's paper charm hanging in the air over the middle of it, slips of it turning round.
        void AbTalisman(Zone z, float t)
        {
            float left = Mathf.Clamp01(z.T / 0.4f), age = z.Duration - z.T, born = Mathf.Clamp01(age / 0.25f), hang = 21f + 2.2f * Mathf.Sin(t * 2f + z.Id) + 26f * (1f - born) * (1f - born);
            if (!MsThingBegin(z.Id * 2, z.Pos, MathX.Pi / 2f, 1f, new Rgba(1f, 0.6f, 0.45f, 0.8f), 40f, FormPose(t), left * born, 0f, hang))
                return;
            if (BmAb("Talisman"))
            {
                BmHang("paper", BmBone.Root.Turn(V3(0f, 0f, 14f), 0.06f * Mathf.Sin(t * 2.6f), 0.45f * Mathf.Sin(t * 0.9f + z.Id), 0.05f * Mathf.Sin(t * 1.7f), V3(0f, 0f, 1f)));
                for (int i = 0; i < 4; i++)
                {
                    float a = -t * 1.1f + MathX.Tau * i / 4f;
                    var o = V3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    BmHang("slip", BmBone.Along(o * 19f + V3(0f, 0f, 2f * Mathf.Sin(t * 3f + i * 1.7f) - 3f), o + V3(0f, 0f, 0.15f * Mathf.Sin(t * 4f + i)), Vector3.forward));
                }
            }
            MsThingEnd();
        }

        // --- The dead -----------------------------------------------------------------------------------------------------

        /// A bone soldier's body, legs and skull, its hips at (`x`, 0, 12): `st` the swing of its stride, `run` how much it walks.
        BmBone AbBones(float x, float st, float run, float lean, float yaw, float nod, bool helm, bool hood, float t)
        {
            float b = Mathf.Abs(st) * run;
            var body = BmBone.Root.Turn(V3(0f, 0f, 12f), lean, yaw, 0.05f * st * run, V3(x, 0f, b));
            BmHang("body", body);
            for (int s = -1; s <= 1; s += 2)
            {
                float k = st * s * run;
                AbLeg("legU", "legL", "paw", 5.4f, 5.7f, body.At(V3(-0.2f, s * 2.4f, 11.7f)), V3(x + k * 4.4f + 0.4f * s * (1f - run), s * 3f, 0.9f + Mathf.Max(0f, k) * 1.4f), V3(1f, s * 0.2f, 0f), 0.9f, Mathf.Max(0f, k) * 0.5f, s * 0.15f);
            }
            var head = body.Turn(V3(0f, 0f, 25f), nod - lean, -yaw * 0.7f + 0.05f * Mathf.Sin(t * 1.7f + x), 0f);
            BmHang("skull", head);
            BmHang("jaw", head.Turn(V3(0.2f, 0f, 27.3f), 0.05f + 0.10f * Mathf.Max(0f, Mathf.Sin(t * 5f + x))));
            if (helm)
                BmHang("helm", head, 0.3f);
            if (hood)
                BmHang("hood", head, 0.3f);
            return body;
        }

        /// Its arm on side `s` to `to`, the hand closed round what lies along `rod`.
        void AbBoneArm(BmBone body, float s, Vector3 to, Vector3 bend, Vector3 rod)
        {
            Vector3 at = BmLimb("armU", "armL", 6f, 6.4f, body.At(V3(-0.2f, s * 6f, 23.8f)), to, bend, out Vector3 end), x = (end - rod * Vector3.Dot(end, rod)).normalized;
            BmHang("hand", new BmBone { O = at, X = x, Y = rod * s, Z = Vector3.Cross(x, rod * s) * s });
        }

        /// One of the Bone Phalanx behind its shield (MsPhalanxer): the spear thrust by `th`.
        void AbPhalanxer(float hp, float walk, float th, float t)
        {
            float b = Mathf.Abs(Mathf.Cos(walk)) * 0.7f;
            var body = AbBones(-7.5f, Mathf.Sin(walk), 1f, 0.10f + 0.12f * th, -0.10f + 0.28f * th, 0.05f, true, false, t);
            Vector3 d = V3(1f, -0.04f, -0.12f).normalized, grip = V3(-1.5f + 8.8f * th, 7.6f, 25.4f + b);
            BmHang("spear", BmBone.Along(grip, d, Vector3.forward));
            AbBoneArm(body, 1f, grip, V3(-0.6f, 0.7f, -0.3f), d);
            AbBoneArm(body, -1f, V3(1.4f, -3.2f, 17f + b), V3(-0.3f, -0.8f, -0.5f), Vector3.forward);
            var shield = BmBone.Root.Turn(V3(0f, 0f, 14f), -0.05f, 0f, 0f, V3(1.2f * th, 0f, b * 0.6f));
            BmHang(hp < 0.34f ? "shieldB" : "shield", shield);
            if (hp < 0.67f)
                BmHang("crackA", shield);
            if (hp < 0.34f)
                BmHang("crackB", shield);
        }

        /// A Skeleton Guard (MsSkeleton): bare, helmed or hooded, its blade cut across by m.Wind.
        bool BmSkeleton(Minion m, float t)
        {
            if (Game.IsColossus(m) || !BmAb("BoneSoldier"))
                return false;
            var v = SkelViewOf(m, t);
            float st = Mathf.Sin(v.Phase), w = m.Wind, cut = w > 0f ? ClubEase(Mathf.Clamp01(w / 0.55f)) : 0f, a = w > 0f ? Mathf.Lerp(1.4f, -1.2f, cut) : 0.30f + st * 0.05f * v.Run;
            var body = AbBones(0f, st, v.Run, 0.06f + 0.10f * v.Run + 0.10f * cut, w > 0f ? 0.4f - 0.8f * cut : 0f, 0.04f, m.Id % 3 == 1, m.Id % 3 == 2, t + m.Id);
            Vector3 d = V3(Mathf.Cos(a), Mathf.Sin(a), w > 0f ? 0.05f : 0.62f).normalized, h = V3(4.4f + Mathf.Cos(a) * 5f, 5.6f + Mathf.Sin(a) * 4f, 17.4f);
            BmHang("sword", BmBone.Along(h, d, Vector3.forward));
            AbBoneArm(body, 1f, h, V3(-0.4f, 0.7f, -0.6f), d);
            Vector3 lh = V3(6.4f, -5.8f - st * 0.6f * v.Run, 17f);
            AbBoneArm(body, -1f, lh, V3(-0.5f, -0.6f, -0.6f), Vector3.forward);
            BmHang("buckler", BmBone.Root.Turn(Vector3.zero, -0.05f, -0.3f, 0f, lh + V3(1.6f, -0.4f, 0f)), 0.3f);
            return true;
        }

        /// A rib of the Bone Prison (MsPrisonBone), `k` of it out of the ground.
        void AbPrisonBone(float k, float bend, bool post, float spent, float charge, float t)
        {
            float g = 1f - 0.42f * spent;
            BmHang("mound", BmBone.Root, 0f, 0.6f + 0.4f * k);
            bmTint = new Rgba(g, g, g);
            var b = BmBone.Root.Turn(Vector3.zero, 0.18f * (1f - k));
            BmHang(post ? "post" : "rib", bend < 0f ? b.Mirror() : b, 0f, Mathf.Max(0.05f, k));
            bmTint = Rgba.White;
            if (!post && spent < 0.95f)
                BmHang("tip", BmBone.Root.Turn(Vector3.zero, 0f, 0f, 0f, b.At(V3(15.4f, bend < 0f ? -5f : 5f, 38.4f) * k)), 0.5f, (0.45f + 0.75f * charge) * (1f - spent) * (1f + 0.12f * Mathf.Sin(t * 11f + bend)));
        }

        /// Scythe Throw's pair back to back; a Twin Scythe on its own.
        bool BmScythes(Minion m)
        {
            if (!BmAb("Scythes"))
                return false;
            var b = BmBone.Root.Turn(Vector3.zero, 0f, 0f, 0f, V3(0f, 0f, 20f));
            if (m.Kind == MinionKind.ThrownScythe)
            {
                BmHang("dusk", b);
                BmHang("dawn", BmBone.Root.Turn(Vector3.zero, 0f, MathX.Pi, 0f, V3(0f, 0f, 21.6f)));
                return true;
            }
            var col = TwinScytheCol(m);
            BmHang(col.R > 0.9f && col.G < 0.5f ? "dusk" : col.B > 0.9f ? "dawn" : "gold", b, 0f, 38f / 58f);
            return true;
        }

        /// The Soul Lantern, swinging a little in the air, its soul flickering in it.
        bool BmSoulLantern(Minion m, float t)
        {
            if (!BmAb("SoulLantern"))
                return false;
            var b = BmBone.Root.Turn(V3(0f, 0f, 26f), 0.07f * Mathf.Sin(t * 1.9f + m.Id), 0.5f * Mathf.Sin(t * 0.5f + m.Id), 0.09f * Mathf.Sin(t * 2.3f + m.Id * 2f), V3(0f, 0f, 24f + 3f * Mathf.Sin(t * 2.3f + m.Id)));
            BmHang("cage", b);
            BmHang("flame", b.Turn(V3(0f, 0f, -7f), 0.12f * Mathf.Sin(t * 6f + m.Id), t * 1.3f, 0.12f * Mathf.Cos(t * 7f + m.Id), Vector3.zero), 0f, 1f + 0.06f * Mathf.Sin(t * 13f + m.Id));
            return true;
        }
    }
}
