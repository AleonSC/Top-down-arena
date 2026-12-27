using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// How the Warden's iron balls look (Core/WardenBall.cs): a red ring closing where one is about to fall, the ball dropping in and bouncing,
    /// its shackle whipping out and snapping shut on your ankle, the ball rolling after you on a chain that lies slack or goes taut, a groove
    /// behind it, its cracks glowing hotter as it wears with a gold ring of what's left, and the burst into pieces. The game says where the ball
    /// is; the roll, the bounce and the chain are worked out here, on each screen.
    public partial class ArenaApp
    {
        const int IronLinks = 13;              // the chain's joints
        const float IronDrop = 420f, IronBurst = 1.6f;

        sealed class IronLook
        {
            public int Slot, Frame = -1;       // (Slot: its own kept models)
            public float Age, Z = IronDrop, Vz, Taut, Gone, Hp = 1f;
            public bool Landed, On, Missed;
            public V2 Pos, Ankle;
            public Vector3 Bx = Vector3.right, By = Vector3.up, Bz = Vector3.forward;  // which way up it has rolled
            public readonly V2[] C = new V2[IronLinks], P = new V2[IronLinks];
            public readonly List<V2> Track = new List<V2>();
        }

        readonly Dictionary<int, IronLook> ironLooks = new Dictionary<int, IronLook>();
        readonly List<int> ironGone = new List<int>();
        static readonly Rgba SkIron = new Rgba(0.2f, 0.215f, 0.26f), SkBand = new Rgba(0.46f, 0.5f, 0.59f), SkHeat = new Rgba(1f, 0.5f, 0.16f), SkRed = new Rgba(1f, 0.24f, 0.2f),
            SkEdge = new Rgba(0.62f, 0.7f, 0.86f), SkShade = new Rgba(0.01f, 0.01f, 0.03f);

        /// Every ball out, and the ones just broken, from DrawWardenYard.
        void DrawIronBalls(float t)
        {
            float dt = Mathf.Min(0.05f, Time.deltaTime);
            foreach (var e in game.EnemiesOf(EnemyType.IronBall))
            {
                if (e.Hp <= 0f)
                    continue;
                IronLook k;
                if (!ironLooks.TryGetValue(e.Id, out k))
                {
                    ironLooks[e.Id] = k = new IronLook { Slot = FreeIronSlot(), Pos = e.Disp };
                    for (int i = 0; i < IronLinks; i++)
                        k.C[i] = k.P[i] = e.Disp;
                }
                if (k.Frame != Time.frameCount)
                    MoveIronLook(k, e, dt);
                DrawIronBall(k, e, t);
            }
            ironGone.Clear();
            foreach (var kv in ironLooks)
            {
                var k = kv.Value;
                if (k.Frame == Time.frameCount)
                    continue;
                k.Gone += dt;  // it's gone from the game: it bursts here
                if (!k.Landed || k.Gone >= IronBurst || Time.frameCount - k.Frame > 600)
                    ironGone.Add(kv.Key);
                else
                    DrawIronBurst(k);
            }
            foreach (int id in ironGone)
                ironLooks.Remove(id);
        }

        int FreeIronSlot()
        {
            for (int slot = 0; ; slot++)
            {
                bool used = false;
                foreach (var k in ironLooks.Values)
                    used |= k.Slot == slot;
                if (!used)
                    return slot;
            }
        }

        void MoveIronLook(IronLook k, Enemy e, float dt)
        {
            Player p;
            game.Players.TryGetValue(e.LinkId, out p);
            k.Frame = Time.frameCount;
            k.Age = e.PhaseT;
            k.Hp = Mathf.Clamp01(e.Hp / Mathf.Max(1f, e.MaxHp));
            k.On = e.Phase == Game.BallOn;
            k.Missed = e.Phase == Game.BallMissed;
            if (p != null)
                k.Ankle = p.Disp + new V2(0f, 3f);
            if (e.Phase == Game.BallFalling)
            {
                float u = Mathf.Clamp01((Game.IronLand - k.Age) / Game.IronFall);
                k.Z = IronDrop * u * (0.35f + 0.65f * u);
                k.Pos = e.Disp;
                return;
            }
            if (!k.Landed)
            {
                k.Landed = true;
                k.Pos = e.Disp;
                k.Vz = k.Age < Game.IronLand + 0.3f ? 95f : 0f;
                k.Z = 0f;
                for (int i = 0; i < IronLinks; i++)
                    k.C[i] = k.P[i] = k.Pos;
            }
            k.Z += k.Vz * dt;
            k.Vz -= 620f * dt;
            if (k.Z < 0f)
            {
                k.Z = 0f;
                k.Vz = k.Vz < -40f ? -k.Vz * 0.32f : 0f;
            }
            V2 went = e.Disp - k.Pos;
            k.Pos = e.Disp;
            float roll = went.Length / Mathf.Max(1f, e.Radius);
            if (roll > 1e-4f && roll < 3f)
            {
                var ax = new Vector3(-went.Y, went.X, 0f).normalized;
                k.Bx = SkRoll(k.Bx, ax, roll); k.By = SkRoll(k.By, ax, roll); k.Bz = SkRoll(k.Bz, ax, roll);
            }
            if (k.On && (k.Track.Count == 0 || k.Track[k.Track.Count - 1].FartherThan(k.Pos, 5f)))
            {
                if (k.Track.Count > 0 && k.Track[k.Track.Count - 1].FartherThan(k.Pos, 90f))
                    k.Track.Clear();  // (put down beside you again, not dragged there)
                k.Track.Add(k.Pos);
                if (k.Track.Count > 40)
                    k.Track.RemoveAt(0);
            }
            MoveIronChain(k, e.Radius, dt);
        }

        /// The chain: joints that keep their speed, pulled back to a link's length of each other.
        void MoveIronChain(IronLook k, float r, float dt)
        {
            float far = k.Ankle.DistanceTo(k.Pos), whip = Mathf.Clamp01((k.Age - Game.IronLand - 0.05f) / (Game.IronSnap - Game.IronLand - 0.05f));
            k.Taut += (Mathf.Clamp01((far - Game.IronReach * 0.86f) / (Game.IronReach * 0.14f)) - k.Taut) * Mathf.Min(1f, 12f * dt);
            float seg = Mathf.Max(Game.IronReach, k.On ? 0f : far * whip) / (IronLinks - 1), keep = Mathf.Pow(0.86f, dt * 60f);
            for (int i = 1; i < IronLinks - 1; i++)
            {
                V2 v = (k.C[i] - k.P[i]) * keep;
                k.P[i] = k.C[i];
                k.C[i] += v;
            }
            int last = IronLinks - 1;
            V2 end = k.On ? k.Ankle : k.Missed ? k.C[last] : k.Pos + (k.Ankle - k.Pos) * (whip * whip);
            for (int it = 0; it < 24; it++)
            {
                V2 first = k.C[1] - k.Pos;
                k.C[0] = k.Pos + (first.LengthSq > 0.01f ? first.Normalized() : new V2(1f, 0f)) * (r * 0.75f);
                k.C[last] = end;
                for (int i = 0; i < last; i++)
                {
                    V2 d = k.C[i + 1] - k.C[i];
                    float l = d.Length;
                    if (l <= seg || l < 0.01f)
                        continue;
                    d *= (l - seg) / l * 0.5f;
                    if (i > 0)
                        k.C[i] += i + 1 == last ? d * 2f : d;
                    if (i + 1 < last)
                        k.C[i + 1] -= i == 0 ? d * 2f : d;
                }
            }
        }

        static Vector3 SkRoll(Vector3 v, Vector3 ax, float a) => (v * Mathf.Cos(a) + Vector3.Cross(ax, v) * Mathf.Sin(a) + ax * (Vector3.Dot(ax, v) * (1f - Mathf.Cos(a)))).normalized;

        /// On the ball: out along the way it has rolled (a figure's side runs against the arena's).
        static Vector3 SkOut(IronLook k, float x, float y, float z)
        {
            Vector3 v = k.Bx * x + k.By * y + k.Bz * z;
            return new Vector3(v.x, -v.y, v.z).normalized;
        }

        void DrawIronBall(IronLook k, Enemy e, float t)
        {
            float r = e.Radius, worn = 1f - k.Hp;
            if (!k.Landed)
            {
                float warn = Mathf.Clamp01(k.Age / Game.IronLand), down = Mathf.Clamp01(1f - k.Z / IronDrop);
                Circle(k.Pos, r * (0.9f + 0.9f * warn), SkShade.WithAlpha(0.15f + 0.4f * down), 32);
                Arc(k.Pos, r + 9f + 34f * (1f - warn), 3f, SkRed.WithAlpha(0.4f + 0.55f * warn), 40);
                if (k.Age < Game.IronLand - Game.IronFall)
                    return;
            }
            else
            {
                for (int i = 1; i < k.Track.Count; i++)
                    Line(k.Track[i - 1], k.Track[i], 13f, SkShade.WithAlpha(0.34f * i / k.Track.Count));  // the groove it leaves
                float land = k.Age - Game.IronLand, snap = k.Age - Game.IronSnap;
                if (land < 0.5f)
                {
                    GlowDisc(k.Pos, 90f, SkHeat, 0.7f * (1f - land * 2f));
                    Arc(k.Pos, 20f + 120f * land, 5f * (1f - land * 2f), SkHeat.WithAlpha(1f - land * 2f), 40);
                }
                if (k.On && snap < 0.45f)
                    Arc(k.Ankle, 14f + 60f * Mathf.Max(0f, snap), 5f * (1f - snap / 0.45f), SkRed.WithAlpha(1f - snap / 0.45f), 32);
                Circle(k.Pos, r * 1.25f, SkShade.WithAlpha(0.5f), 28);
                if (worn > 0f)
                {
                    Arc(k.Pos, r + 13f, 6f, SkShade.WithAlpha(0.75f), 48);
                    Arc(k.Pos, r + 13f, 4f, YardGold.WithAlpha(0.95f), 48, -MathX.Pi / 2f, MathX.Tau * k.Hp);
                }
                if (land > 0.05f)
                    DrawIronChain(k, r);
            }
            if (!PvModelBegin(k.Pos))
            {
                Circle(k.Pos, r + 1.5f, SkShade, 28);
                Circle(k.Pos, r, SkIron.Mix(Rgba.White, e.Flash > 0f ? 0.4f : 0f), 28);
                Arc(k.Pos, r * 0.6f, 3f, SkBand.Mix(SkHeat, worn), 28);
                return;
            }
            MsBegin(k.Pos, 0f, 1f, SkEdge, 40f);
            mWhite = e.Flash > 0f ? 0.3f : 0f;
            IronBallModel(k, V3(0f, 0f, r + k.Z), r, worn, t);
            MsEnd(MsYardIds + 300 + k.Slot * 2, 0f, Time.frameCount);
            PvModelEnd();
        }

        void IronBallModel(IronLook k, Vector3 c, float r, float worn, float t)
        {
            msGloss = 0.7f;
            MsBlob(c, Vector3.right, Vector3.up, Vector3.forward, r, r, r, SkIron);
            msGloss = 1f;
            for (int i = 0; i < 20; i++)  // the riveted band
            {
                float a = i * MathX.Tau / 20f, b = (i + 1) * MathX.Tau / 20f;
                Vector3 p = SkOut(k, Mathf.Cos(a), Mathf.Sin(a), 0f), n = SkOut(k, Mathf.Cos(b), Mathf.Sin(b), 0f);
                MsLimb(c + p * (r * 0.99f), c + n * (r * 0.99f), 1.9f, 1.9f, SkBand, 6);
                if (i % 4 == 0)
                    MsBlob(c + p * (r * 1.08f), Vector3.right, Vector3.up, Vector3.forward, 2f, 2f, 2f, Rgba.White.Mix(SkBand, 0.5f));
            }
            for (int i = 0; i < 9 && worn * 9f >= i + 0.2f; i++)  // cracks, more and hotter as it wears
            {
                float a = i * 2.39996f, z = 0.8f - 1.6f * ((i * 5) % 9) / 8f, q = Mathf.Sqrt(1f - z * z);
                Vector3 p = SkOut(k, q * Mathf.Cos(a), q * Mathf.Sin(a), z);
                for (int s = 1; s < 5; s++)
                {
                    Vector3 d = SkOut(k, q * Mathf.Cos(a + s * 0.17f), q * Mathf.Sin(a + s * 0.17f), z + (s % 2 == 0 ? 0.2f : -0.14f));
                    Vector3 way = (d - p).normalized, up = ((p + d) * 0.5f).normalized;
                    MsBlob(c + up * (r * 0.99f), way, Vector3.Cross(up, way).normalized, up, (d - p).magnitude * r * 0.55f, 0.9f + worn * 0.7f, 1.2f, SkHeat.Mix(Rgba.White, 0.25f + 0.2f * Mathf.Sin(t * 14f + i)), false);
                    p = d;
                }
            }
            msGloss = 0.25f;
        }

        void DrawIronChain(IronLook k, float r)
        {
            V2 at = (k.Pos + k.C[IronLinks - 1]) * 0.5f;
            if (!PvModelBegin(at))
            {
                for (int i = 1; i < IronLinks; i++)
                    Line(k.C[i - 1], k.C[i], 4f, i % 2 == 0 ? SkBand : SkIron);
                Arc(k.C[IronLinks - 1], 9f, 3f, SkBand, 20);
                return;
            }
            MsBegin(at, 0f, 1f, SkEdge.WithAlpha(0.7f), 40f);
            msGloss = 1f;
            const int links = (IronLinks - 1) * 2;
            float sag = 1f - 0.8f * k.Taut;
            Vector3 last = Vector3.zero;
            for (int i = 0; i <= links; i++)
            {
                int j = Mathf.Min(i / 2, IronLinks - 2);
                float u = (float)i / links;
                V2 q = V2.Lerp(k.C[j], k.C[j + 1], i / 2f - j) - at;
                Vector3 on = V3(q.X, -q.Y, Mathf.Lerp(Mathf.Lerp(r + k.Z, 6f, u), 2.6f, Mathf.Clamp01(Mathf.Sin(u * MathX.Pi) * 2.2f) * sag));
                Vector3 d = on - last;
                float len = d.magnitude;
                if (i > 0 && len >= 1.2f)
                {
                    d /= len;
                    Vector3 side = Vector3.Cross(Vector3.forward, d).normalized;
                    IronLink(last - d * 1.2f, on + d * 1.2f, i % 2 == 1 ? side : Vector3.Cross(d, side), 2.3f, 1.15f);
                }
                last = on;
            }
            V2 end = k.C[IronLinks - 1] - at;
            float open = k.On ? 0f : k.Missed ? 0.35f : 0.9f;  // the shackle, open until it snaps shut
            for (int i = 0; i < 12; i++)
            {
                float a = open + i * (MathX.Tau - 2f * open) / 12f, b = open + (i + 1) * (MathX.Tau - 2f * open) / 12f;
                MsLimb(V3(end.X + 9f * Mathf.Cos(a), -end.Y + 9f * Mathf.Sin(a), 6f), V3(end.X + 9f * Mathf.Cos(b), -end.Y + 9f * Mathf.Sin(b), 6f), 2.4f, 2.4f, SkBand, 7);
            }
            msGloss = 0.25f;
            MsEnd(MsYardIds + 301 + k.Slot * 2, 0f, Time.frameCount);
            PvModelEnd();
        }

        /// One link from a to b, `wide` to each side.
        void IronLink(Vector3 a, Vector3 b, Vector3 wide, float half, float thick)
        {
            wide *= half;
            MsLimb(a + wide, b + wide, thick, thick, SkBand, 6);
            MsLimb(a - wide, b - wide, thick, thick, SkBand, 6);
            MsLimb(a + wide, a - wide, thick, thick, SkBand, 6);
            MsLimb(b + wide, b - wide, thick, thick, SkBand, 6);
        }

        /// It bursts: a flash, pieces thrown up that fall and lie, the chain come apart.
        void DrawIronBurst(IronLook k)
        {
            float a = k.Gone, fade = Mathf.Clamp01(IronBurst - a), r = Defs.Get(EnemyType.IronBall).Radius;
            if (a < 0.45f)
            {
                float u = a / 0.45f;
                GlowDisc(k.Pos, 120f, SkHeat, 0.9f * (1f - u));
                Arc(k.Pos, 16f + 90f * u, 7f * (1f - u), SkHeat.Mix(Rgba.White, 0.4f).WithAlpha(1f - u), 48);
            }
            if (!PvModelBegin(k.Pos))
                return;
            MsBegin(k.Pos, 0f, 1f, SkEdge, 40f);
            mAlpha = fade;
            msGloss = 0.7f;
            for (int i = 0; i < 16; i++)
            {
                float an = i * 2.39996f, v = 50f + 70f * ((i * 7) % 16) / 16f, up = 130f + 14f * ((i * 5) % 11), s = Mathf.Min(a, up / 260f), size = 3f + (i * 3) % 5;
                float z = Mathf.Max(size * 0.5f, r + up * a - 330f * a * a), spin = s * (5f + i % 4);
                Vector3 x = V3(Mathf.Cos(spin), 0f, Mathf.Sin(spin)), y = Vector3.up;
                MsBox(V3(Mathf.Cos(an) * v * s, Mathf.Sin(an) * v * s, z), x, y, Vector3.Cross(x, y), V3(size, size * 0.8f, size * 0.6f), 1f, i % 3 == 0 ? SkBand : SkIron);
            }
            for (int i = 1; i < IronLinks; i++)
            {
                V2 p = k.C[i] - k.Pos;
                float an = i * 1.9f;
                Vector3 d = V3(Mathf.Cos(an), Mathf.Sin(an), 0f), c = V3(p.X, -p.Y, 2f + 60f * Mathf.Max(0f, a * (0.35f - a))) + d * (Mathf.Min(a, 0.35f) * 30f);
                IronLink(c - d * 4f, c + d * 4f, V3(-d.y, d.x, 0f), 2.4f, 1.2f);
            }
            msGloss = 0.25f;
            MsEnd(MsYardIds + 300 + k.Slot * 2, 0f, Time.frameCount);
            PvModelEnd();
        }

        /// HUD: over your own ball, what to do about it.
        void DrawIronBallTag()
        {
            var e = game.IronBallOf(game.Me);
            if (e == null)
                return;
            V2 at = ToUi(e.Disp);
            Ui.Shadowed(new Rect(at.X - 160f, at.Y - (e.Radius + 46f) * UiWorldScale, 320f, 20f), "SHOOT THE BALL", 14,
                ((Color)YardGold.ToColor()).WithAlpha(0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 8f)));
        }
    }
}
