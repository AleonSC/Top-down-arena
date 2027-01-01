using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Ofuda's Paper Serpent and Torii Gate in the 3D view (rules: Core/Ofuda.cs, Core/ToriiGate.cs; what was picked: Docs/OfudaRework.md).
    ///   - The Ninja's own moves are NinjaMoves.cs's and NinjaAlts.cs's.
    ///   - Paper Serpent (SerpentTick, SerpentDraw): every screen lays the charms behind Player.Serpent.Head itself, nose to tail on a red cord, and coils them up off
    ///     the floor where it goes round and round. Green by whoever it heals, gold once it's through a gate; dropped, the charms flutter down.
    ///   - Torii Gate (ToriiFloor, ToriiStands): from its zone. The charm skims the floor, the gate springs up, sinks at the end.
    ///   - A shot that has been through a gate (Bullet.Gilt) is drawn in gold (ToriiBolt).
    /// Seen from above (Top-down): plain lines.
    public partial class ArenaApp
    {
        const float SerpentFall = 0.45f, SerpentHigh = 29f, ToriiHigh = 104f, ToriiSkim = 0.31f, ToriiSink = 0.25f;
        static readonly Rgba ToriiInk = new Rgba(0.1f, 0.06f, 0.07f), ToriiLacquer = new Rgba(0.86f, 0.16f, 0.12f), ToriiStone = new Rgba(0.22f, 0.18f, 0.22f);
        static readonly Rgba[] OfudaScrap = { new Rgba(1f, 0.95f, 0.82f), new Rgba(0.98f, 0.88f, 0.72f) };

        /// A serpent as this screen has it.
        sealed class SerpentSeen
        {
            public V2 Head;
            public readonly List<V2> Body = new List<V2>();
            public int Charms, Laid;           // Laid: charms' lengths it has gone since it left the hand
            public float Off = -1f;            // since it was dropped (below 0: it's out)
            public bool Gold;
            public readonly List<Vector3> At = new List<Vector3>();  // this frame: the head, then every charm behind it
            public readonly List<float> Way = new List<float>();     // ... the px each has gone
            public readonly Dictionary<int, float> Cut = new Dictionary<int, float>();  // the enemies on it: since when
        }
        readonly Dictionary<int, SerpentSeen> serpentsSeen = new Dictionary<int, SerpentSeen>();
        readonly HashSet<int> toriiStood = new HashSet<int>();  // the gates that have come up
        readonly List<int> serpentOld = new List<int>();

        // --- Where it is ---------------------------------------------------------------------------------------------------------

        /// Once a frame, beside ChainTick.
        void SerpentTick()
        {
            float dt = Time.deltaTime;
            foreach (var p in game.Players.Values)
            {
                serpentsSeen.TryGetValue(p.Id, out var s);
                int charms = p.Serpent.Charms;
                if (charms == 0)
                {
                    if (s == null)
                        continue;
                    s.Off = s.Off < 0f ? 0f : s.Off + dt;
                    if (s.Off >= SerpentFall)
                        serpentsSeen.Remove(p.Id);
                    continue;
                }
                if (s == null || s.Off >= 0f || s.Head.FartherThan(p.Serpent.Head, 130f))  // (anew from the hand)
                {
                    serpentsSeen[p.Id] = s = new SerpentSeen { Head = p.Serpent.Head };
                    if (p.Id == game.MyId)
                        OrbBlow(0f, 2f);  // ClipFeel.cs
                }
                s.Charms = charms;
                s.Head += (p.Serpent.Head - s.Head) * (1f - Mathf.Exp(-dt * 30f));
                s.Laid += Game.SerpentLay(s.Body, s.Head, Game.SerpentCap);
                s.Gold = game.ToriiGilds(s.Gold, s.Body, charms, s.Head);
                SerpentShape(s);
                SerpentTouches(p, s);
            }
            serpentOld.Clear();
            foreach (int id in serpentsSeen.Keys)
                if (!game.Players.ContainsKey(id))
                    serpentOld.Add(id);
            foreach (int id in serpentOld)
                serpentsSeen.Remove(id);
            ToriiTick();
        }

        /// Every charm's place: along the way the head went, higher the more it has wound about itself.
        void SerpentShape(SerpentSeen s)
        {
            s.At.Clear();
            s.Way.Clear();
            var b = s.Body;
            int n = b.Count;
            float into = Mathf.Clamp01(s.Head.DistanceTo(b[n - 1]) / Game.SerpentGap), gone = s.Laid + into;
            s.At.Add(new Vector3(s.Head.X, s.Head.Y, 0f));
            s.Way.Add(gone * Game.SerpentGap);
            for (int i = 1; i <= s.Charms && n - i >= 0; i++)
            {
                V2 q = n - 1 - i >= 0 ? b[n - i] + (b[n - 1 - i] - b[n - i]) * (1f - into) : b[n - i];
                s.At.Add(new Vector3(q.X, q.Y, 0f));
                s.Way.Add((gone - i) * Game.SerpentGap);
            }
            float wound = 0f, was = 0f;
            for (int i = s.At.Count - 1; i >= 0; i--)
            {
                if (i < s.At.Count - 1)
                {
                    Vector3 d = s.At[i] - s.At[i + 1];
                    float a = d.sqrMagnitude > 0.01f ? Mathf.Atan2(d.y, d.x) : was;
                    if (i < s.At.Count - 2)
                        wound += MathX.WrapPi(a - was);
                    was = a;
                }
                Vector3 p = s.At[i];
                float w = s.Way[i];
                p.z = SerpentHigh + Mathf.Min(20f, 1.3f * Mathf.Max(0f, Mathf.Abs(wound) - 1.5f)) + 4f * Mathf.Sin(w * 0.05f - juiceClock * 11f) * Mathf.Clamp01(w / 40f);
                s.At[i] = p;
            }
        }

        bool SerpentOn(SerpentSeen s, V2 at, float r)
        {
            foreach (Vector3 q in s.At)
                if (at.WithinReach(OrbXY(q), r))
                    return true;
            return false;
        }

        void SerpentTouches(Player p, SerpentSeen s)
        {
            float wide = Game.SerpentWide * Game.AreaMult(p);
            foreach (var e in game.Enemies.Values)
            {
                bool on = e.Hp > 0f && e.SpawnT <= 0f && SerpentOn(s, e.Disp, wide + e.Radius);
                if (!on)
                    s.Cut.Remove(e.Id);
                else if (!s.Cut.ContainsKey(e.Id))
                    s.Cut[e.Id] = juiceClock;
            }
        }

        /// The gates coming up: a thump.
        void ToriiTick()
        {
            toriiStood.RemoveWhere(id => !game.Zones.ContainsKey(id));
            foreach (var z in game.Zones.Values)
            {
                if (z.Kind != ZoneKind.ToriiGate || z.Duration - z.T < Game.ToriiRise || !toriiStood.Add(z.Id) || z.Duration - z.T > Game.ToriiRise + 0.3f)
                    continue;
                if (z.Owner == game.MyId)
                    OrbBlow(0.05f, 8f);
                else if (trauma < 0.3f && game.Me != null && game.Me.Pos.DistanceTo(z.Pos) < 500f)
                    Shake(0.1f);
            }
        }

        /// The Ninja's right hand, as its body has it this frame.
        Vector3 OfudaHand(Player p)
        {
            var b = NjOn(p) ? NjOf(p) : null;
            return b == null ? OrbBy(p, 26f, 2f, 30f) : KtAt(b.K.Now, p.Disp, p.Aim, HammerUnit(p), KtV(b.K.Now, KtHand));
        }

        /// How many charms its right hand fans out (HeldWeaponsBlender.cs).
        int OfudaFan(Player p)
        {
            if (game == null || PwLone)
                return 3;
            var z = ToriiOf(p);
            float t = z == null ? 9f : z.Duration - z.T;
            return t < 1.1f ? t < 0.3f ? 1 : 0 : p.Serpent.Charms > 0 ? 1 : 3;
        }

        /// The newest Torii Gate of theirs.
        Zone ToriiOf(Player p)
        {
            Zone best = null;
            foreach (var z in game.Zones.Values)
                if (z.Kind == ZoneKind.ToriiGate && z.Owner == p.Id && (best == null || z.Id > best.Id))
                    best = z;
            return best;
        }

        // --- Drawn ---------------------------------------------------------------------------------------------------------------

        /// KtTrails, both passes (`glow`: the additive one).
        void SerpentDraw(bool glow)
        {
            foreach (var kv in serpentsSeen)
            {
                if (!game.Players.TryGetValue(kv.Key, out var p))
                    continue;
                SerpentBody(p, kv.Value, glow);
                if (kv.Value.Off < 0f)
                    SerpentWorks(p, kv.Value, glow);
            }
            foreach (var z in game.Zones.Values)
                if (z.Kind == ZoneKind.ToriiGate)
                    ToriiStands(z, glow);
            foreach (var fx in FxOf(FxKind.ToriiPass))
                if (game.Players.TryGetValue((int)fx.Pos2.X, out var q))
                    OfudaMend(q.Disp, fx.T, 1.5f, 7, fx.T < 0f ? 0 : (int)fx.Pos2.Y, glow);
            foreach (var b in game.Bullets.Values)
                if (b.Gilt)
                    ToriiBolt(b, glow);
        }

        /// A charm with its middle at `p`, pointing `ang` round and `slope` up, rolled about that.
        void OfudaPaper(Vector3 p, float ang, float size, float roll, float slope, Rgba light, float lit, float alpha = 1f)
        {
            p.z = Mathf.Max(1f, p.z);
            float c = 1f / Mathf.Sqrt(1f + slope * slope), s = slope * c;
            wpTint = Rgba.White;
            if (lit > 0.01f)
                wpHot = light.WithAlpha(lit);
            WpLoose("Ofuda", OrbXY(p) - V2.FromAngle(ang) * (6.5f * size * c), ang, p.z - 6.5f * size * s, alpha, size, roll, slope, null, 0f, light);
            wpTint = Rgba.White; wpHot = default(Rgba);
        }

        /// The ribbon: its charms nose to tail behind its head, a cord through them, and while it pours a thread from the hand to its tail.
        void SerpentBody(Player p, SerpentSeen s, bool glow)
        {
            int n = s.At.Count;
            if (n == 0)
                return;
            float cut = Mathf.Clamp01(s.Off / SerpentFall), t = juiceClock, big = 0.5f + 0.5f * Game.AreaMult(p), near = Game.SerpentHealWide * Game.AreaMult(p);
            Rgba own = s.Gold ? Game.OfudaGold : Game.OfudaRed;
            Vector3 was = s.At[0];
            for (int i = 0; i < n; i++)
            {
                Vector3 at = s.At[i], w = i == 0 ? n > 1 ? s.At[0] - s.At[1] : new Vector3(Mathf.Cos(p.Aim), Mathf.Sin(p.Aim), 0f) : s.At[i - 1] - at;
                float flat = Mathf.Max(0.01f, Mathf.Sqrt(w.x * w.x + w.y * w.y)), ang = Mathf.Atan2(w.y, w.x);
                Rgba col = own;
                foreach (var q in game.Players.Values)
                    if (!q.Downed && (q != p || q.Hp < q.MaxHp - 0.5f) && q.Disp.WithinReach(OrbXY(at), near))
                        col = Game.OfudaGreen;
                if (cut > 0f)
                {
                    at.z = Mathf.Max(2f, at.z * (1f - cut * (0.6f + 0.4f * Mathf.Abs(EfNoise(i)))));
                    at.x += 14f * cut * EfNoise(i * 3);
                    at.y += 14f * cut * EfNoise(i * 5);
                }
                V2 o = OrbXY(at);
                if (glow)
                {
                    if (i % 2 == 0)
                    {
                        EfBegin(o, at.z);
                        EfPuff(o, at.z, (i == 0 ? 26f : 15f) * big, col.WithAlpha((i == 0 ? 0.55f : 0.26f) * (1f - cut)));
                        EfEnd();
                    }
                    continue;
                }
                if (i > 0 && cut < 0.3f)
                {
                    EfBegin(o, at.z);
                    EfBar(was, at, 3f, 3f, col, col);
                    EfEnd();
                }
                float size = (i == 0 ? 2.1f : Mathf.Lerp(1.5f, 0.95f, i / (float)Mathf.Max(n, 20))) * big;
                OfudaPaper(at, ang, size, 0.55f * Mathf.Sin(s.Way[i] * 0.045f - t * 9f) + 0.35f + cut * 4f * EfNoise(i), w.z / flat, col, i == 0 ? 0.35f : s.Gold ? 0.3f : 0.12f, 1f - cut);
                if (i == 0 && cut < 0.2f)
                    SerpentFace(at, w / Mathf.Max(0.01f, w.magnitude), big);
                was = at;
            }
            if (!glow && s.Off < 0f && n <= s.Charms && s.Laid < s.Charms)  // (still pouring out)
            {
                Vector3 a = OfudaHand(p), b = s.At[n - 1];
                EfBegin(OrbXY(Vector3.Lerp(a, b, 0.5f)), a.z);
                EfBar(a, b, 2.7f, 2.7f, own.WithAlpha(0.45f), own.WithAlpha(0.45f));
                EfBar(a, b, 1.1f, 1.1f, own.Mix(Rgba.White, 0.75f).WithAlpha(0.8f), own.Mix(Rgba.White, 0.75f).WithAlpha(0.8f));
                EfEnd();
            }
        }

        /// Its horns and whiskers: strips of paper.
        void SerpentFace(Vector3 p, Vector3 f, float big)
        {
            Vector3 side = new Vector3(-f.y, f.x, 0f);
            EfBegin(OrbXY(p), p.z + 4f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 q = p + (f * 9f + side * (5f * s)) * big, e = q + (side * (13f * s) - f * (16f + 4f * Mathf.Sin(juiceClock * 20f + s)) + new Vector3(0f, 0f, 9f)) * big;
                Vector3 k = p + (f * 2f + side * (4f * s)) * big, x = k + (side * (6f * s) - f * 15f + new Vector3(0f, 0f, 15f)) * big;
                EfBar(q, e, 2.6f * big, 0.5f, Game.OfudaRed, Game.OfudaRed.WithAlpha(0.6f));
                EfBar(k, x, 4f * big, 0.8f, Game.OfudaGold, Game.OfudaGold);
            }
            EfEnd();
        }

        /// What it does to whoever is on it: cuts in time with its ticks, and healing rising.
        void SerpentWorks(Player p, SerpentSeen s, bool glow)
        {
            float every = Mathf.Max(0.12f, p.Weapon.FireInterval / Mathf.Max(0.2f, p.Stats.FireRateMult));
            foreach (var kv in s.Cut)
            {
                if (!game.Enemies.TryGetValue(kv.Key, out var e))
                    continue;
                float since = juiceClock - kv.Value;
                int k = (int)(since / every);
                float age = since - k * every;
                Vector3 best = s.At[0];
                foreach (Vector3 q in s.At)
                    if (OrbXY(q).DistanceSq(e.Disp) < OrbXY(best).DistanceSq(e.Disp))
                        best = q;
                V2 at = e.Disp + (OrbXY(best) - e.Disp) * Mathf.Min(1f, e.Radius * 0.6f / Mathf.Max(1f, OrbXY(best).DistanceTo(e.Disp)));
                oaCol = s.Gold ? Game.OfudaGold : Game.OfudaRed;
                EfBegin(at, best.z);
                OaHit(new Vector3(at.X, at.Y, best.z), 1.2f * k + e.Id, k == 0 ? 0.75f : 0.42f, age, e.Id * 31 + k * 7, glow);
                EfEnd();
            }
            float near = Game.SerpentHealWide * Game.AreaMult(p);
            foreach (var q in game.Players.Values)
                if (!q.Downed && q.Hp < q.MaxHp - 0.5f && SerpentOn(s, q.Disp, near))
                {
                    float beat = juiceClock / 0.55f;
                    for (int j = 0; j < 2; j++)  // (one rising into the next)
                    {
                        float v = beat + j * 0.5f;
                        OfudaMend(q.Disp, (v - Mathf.Floor(v)) * 0.75f, 1f, 3, (int)v * 2 + j, glow);
                    }
                }
        }

        /// A ring off the floor and crosses rising round whoever is healed, `age` of 0.75 s in.
        void OfudaMend(V2 c, float age, float k, int crosses, int seed, bool glow)
        {
            float u = age / 0.75f;
            if (u < 0f || u >= 1f)
                return;
            EfBegin(c, 20f);
            if (glow)
                EfPuff(c, 26f, 26f * k, Game.OfudaGreen.WithAlpha(0.4f * (1f - u) * (1f - u)));
            else
            {
                EfWave(c, (16f + 18f * KnUp(u)) * k, 9f * (1f - u) * k + 1f, Game.OfudaGreen.WithAlpha(0.75f * (1f - u)));
                Rgba light = Game.OfudaGreen.Mix(Rgba.White, 0.25f);
                for (int i = 0; i < crosses; i++)
                {
                    float g = i * 2.4f + seed * 1.7f, r = 15f + 5f * EfNoise(i + seed * 5), v = Mathf.Clamp01(u * 1.25f - 0.05f * i);
                    if (v <= 0f || v >= 1f)
                        continue;
                    Vector3 w = new Vector3(c.X + Mathf.Cos(g) * r, c.Y + Mathf.Sin(g) * r, 22f + 46f * KnUp(v));
                    float s = 3.4f * (1f - v * v) * (k > 1f ? 1.2f : 1f);
                    Rgba col = light.WithAlpha(1f - v * v);
                    EfBar(w - new Vector3(s, 0f, 0f), w + new Vector3(s, 0f, 0f), s * 0.62f, s * 0.62f, col, col);
                    EfBar(w - new Vector3(0f, 0f, s * 1.15f), w + new Vector3(0f, 0f, s * 1.15f), s * 0.62f, s * 0.62f, col, col);
                }
            }
            EfEnd();
        }

        // --- Torii Gate ----------------------------------------------------------------------------------------------------------

        /// How much of it there is, by its age.
        static float ToriiThere(Zone z) => Mathf.Clamp01((z.Duration - z.T - Game.ToriiRise) / 0.08f) * Mathf.Clamp01(z.T / ToriiSink);

        /// Its marks on the floor (DrawZones): a seal, and arrows through it. From above, the gate's line as well.
        void ToriiFloor(Zone z)
        {
            float k = ToriiThere(z), t = juiceClock;
            if (k <= 0.01f)
                return;
            V2 d = V2.FromAngle(z.Aim), s = d.Orthogonal(), c = z.Pos;
            OfudaSeal(c, z.Radius * 0.67f, t * 0.4f, 0.55f * k, Game.OfudaRed);
            for (int i = 0; i < 4; i++)
            {
                float u = Mathf.Repeat(t * 0.9f + i * 0.25f, 1f), al = Mathf.Sin(MathX.Pi * u) * 0.5f * k;
                V2 q = c + d * (12f + 74f * u);
                for (int m = -1; m <= 1; m += 2)
                    Line(q, q + s * (26f * m) - d * 14f, 3f, Game.OfudaGold.WithAlpha(al));
            }
            if (!Ef3D)
                Line(c - s * z.Radius, c + s * z.Radius, 8f, ToriiLacquer.WithAlpha(k));
        }

        void OfudaSeal(V2 c, float r, float turn, float a, Rgba col)
        {
            Arc(c, r, 2.4f, col.WithAlpha(a), 40);
            Arc(c, r * 0.8f, 1.3f, col.WithAlpha(a * 0.8f), 36);
            for (int i = 0; i < 12; i++)
            {
                V2 u = V2.FromAngle(turn + i * MathX.Tau / 12f), v = u.Orthogonal(), q = c + u * (r * 0.9f);
                float w = r * 0.045f * (i % 3 == 0 ? 2f : 1f);
                Line(q - v * w, q + v * w, 1.6f, col.WithAlpha(a));
                if (i % 3 == 0)
                    Line(q - u * w * 0.7f, q + u * w * 0.7f, 1.6f, col.WithAlpha(a));
            }
            for (int i = 0; i < 4; i++)
                Line(c + V2.FromAngle(-turn + i * MathX.Tau / 4f) * r * 0.78f, c + V2.FromAngle(-turn + (i + 1) * MathX.Tau / 4f) * r * 0.78f, 1.7f, col.WithAlpha(a));
        }

        /// The charm skimming the floor to where it will stand, then the gate: two lacquered posts, the beam through them and the roof beam with its ends
        /// turned up, charms under it, a veil of light in it. It springs up out of the floor, and sinks back.
        void ToriiStands(Zone z, bool glow)
        {
            float age = z.Duration - z.T, a = age - Game.ToriiRise, k = ToriiThere(z);
            if (a < 0f)
            {
                ToriiCharm(z, (age - ToriiSkim) / (Game.ToriiRise - ToriiSkim), glow);
                return;
            }
            if (!glow)
                ToriiLands(z, a);
            if (k <= 0.01f)
                return;
            float flash = 0f;
            foreach (var fx in FxOf(FxKind.ToriiPass))
                if ((int)fx.Pos2.Y == z.Id)
                    flash = Mathf.Max(flash, Mathf.Exp(-fx.T * 5f));
            float up = 1f - Mathf.Exp(-a * 11f) * Mathf.Cos(a * 17f), dz = -ToriiHigh * (1f - up) - ToriiHigh * 1.05f * (1f - Mathf.Clamp01(z.T / ToriiSink)), W = z.Radius, t = juiceClock;
            V2 s = V2.FromAngle(z.Aim).Orthogonal(), c = z.Pos;
            Func<float, float, Vector3> At = (x, h) => new Vector3(c.X + s.X * x, c.Y + s.Y * x, Mathf.Max(0.5f, h + dz));
            Action<Vector3, Vector3, float, float, Rgba> Beam = (u, v, wa, wb, col) =>
            {
                if ((v - u).magnitude < 0.5f || dz < 0f && u.z < 0.6f && v.z < 0.6f)
                    return;  // (still under the floor)
                int n = Mathf.Max(1, (int)((v - u).magnitude / 16f));
                for (int pass = 0; pass < 2; pass++)  // its ink, then itself
                    for (int i = 0; i < n; i++)
                    {
                        float f = i / (float)n, g = (i + 1f) / n, edge = pass == 0 ? 2.4f : 0f;
                        Rgba ink = (pass == 0 ? ToriiInk : col).WithAlpha(k);
                        EfBar(Vector3.Lerp(u, v, f), Vector3.Lerp(u, v, g), Mathf.Lerp(wa, wb, f) + edge, Mathf.Lerp(wa, wb, g) + edge, ink, ink);
                    }
            };
            EfBegin(c, 40f);
            if (glow)
            {
                EfPuff(c, 44f, W + 2f, Game.OfudaRed.WithAlpha(0.16f * k + 0.35f * flash));
                for (int m = -1; m <= 1; m += 2)
                    EfBar(At(m * W, 6f), At(m * W, ToriiHigh * 0.9f), 24f, 24f, Game.OfudaRed.WithAlpha(0.14f * k), Game.OfudaRed.WithAlpha(0.14f * k));
                EfEnd();
                return;
            }
            Rgba veil = Game.OfudaGold.Mix(Game.OfudaRed, 0.35f);
            for (int i = 0; i < 12; i++)
            {
                float x0 = -W + i * W / 6f, x1 = x0 + W / 6f, al = (0.15f + 0.07f * Mathf.Sin(t * 6f + i * 1.3f) + 0.35f * flash) * k;
                Color low = EfInk(veil.WithAlpha(al * 1.5f)), high = EfInk(veil.WithAlpha(al * 0.5f));
                EfSolidAt(c + s * ((x0 + x1) * 0.5f));
                EfQuadCam(EfCam(At(x0, 1f)), EfCam(At(x1, 1f)), EfCam(At(x1, ToriiHigh * 0.72f)), EfCam(At(x0, ToriiHigh * 0.72f)), low, low, high, high);
                EfSolidDone();
            }
            Rgba red = ToriiLacquer.Mix(Rgba.White, 0.5f * flash + 0.6f * Mathf.Exp(-a * 8f));
            for (int m = -1; m <= 1; m += 2)
            {
                Beam(At(m * (W + 3f), 0f), At(m * W * 0.97f, ToriiHigh * 0.93f), 12f, 10f, red);
                Beam(At(m * (W + 3f), 0f), At(m * (W + 3f), 11f), 15f, 14f, ToriiStone);
            }
            Beam(At(-W - 13f, ToriiHigh * 0.72f), At(W + 13f, ToriiHigh * 0.72f), 9f, 9f, red);
            Beam(At(0f, ToriiHigh * 0.74f), At(0f, ToriiHigh * 0.92f), 10f, 10f, Game.OfudaGold);
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < 10; i++)
                {
                    float x0 = -1f + 0.2f * i, x1 = x0 + 0.2f, h = ToriiHigh * (pass == 0 ? 0.95f : 1.03f), w = pass == 0 ? 11f : 7f;
                    Beam(At(x0 * (W + 27f), h + 9f * x0 * x0), At(x1 * (W + 27f), h + 9f * x1 * x1), w, w, pass == 0 ? red : ToriiStone);
                }
            EfEnd();
            for (int i = 0; i < 5; i++)
            {
                float x = (i - 2) * W * 0.37f, h = ToriiHigh * 0.72f - 15f - (i % 2 == 0 ? 3f : 0f) + dz;
                if (h > 8f)
                    OfudaPaper(new Vector3(c.X + s.X * x, c.Y + s.Y * x + 3f, h), MathX.Pi / 2f + 0.16f * Mathf.Sin(t * 4f + i) + 0.5f * flash * Mathf.Sin(t * 30f + i), 1.35f, 0f, -3.2f, Game.OfudaRed, 0.15f + 0.5f * flash, k);
            }
        }

        void ToriiCharm(Zone z, float u, bool glow)
        {
            if (u < 0f || !game.Players.TryGetValue(z.Owner, out var p))
                return;
            V2 a = p.Disp + V2.FromAngle(z.Aim) * 22f, q = a + (z.Pos - a) * Mathf.Min(1f, u);
            EfBegin(q, 4f);
            if (glow)
                EfPuff(q, 5f, 18f, Game.OfudaRed.WithAlpha(0.6f));
            else
                EfBar(Orb3(a, 2f), Orb3(q, 2f), 1f, 8f, Game.OfudaRed.WithAlpha(0f), Game.OfudaRed.WithAlpha(0.85f));
            EfEnd();
            if (!glow)
                OfudaPaper(Orb3(q, 4f), z.Aim, 1.6f, 0f, 0f, Game.OfudaRed, 0.5f);
        }

        /// As it comes up: a ring over the floor, dust off its feet, scraps of paper flung about.
        void ToriiLands(Zone z, float a)
        {
            if (a > 0.9f)
                return;
            V2 c = z.Pos, s = V2.FromAngle(z.Aim).Orthogonal();
            EfBegin(c, 8f);
            if (a < 0.4f)
                EfWave(c, z.Radius * (0.3f + 1.1f * KnUp(a / 0.4f)), 16f * (1f - a / 0.4f), Game.OfudaGold.Mix(Rgba.White, 0.3f).WithAlpha(0.8f * (1f - a / 0.4f)), 44);
            for (int i = 0; i < 12 && a < 0.6f; i++)
            {
                float u = a / 0.6f, g = i * 2.4f;
                V2 foot = c + s * (i % 2 == 0 ? z.Radius : -z.Radius) + V2.FromAngle(g) * (8f + 24f * KnUp(u));
                EfPuff(foot, 5f + 12f * u, 9f * (0.6f + u), new Rgba(0.72f, 0.66f, 0.62f).WithAlpha(0.4f * (1f - u)));
            }
            for (int i = 0; i < 18; i++)
            {
                float g = i * 2.4f + EfNoise(z.Id + i), v = a / (0.65f + 0.25f * Mathf.Abs(EfNoise(z.Id + i * 3)));
                if (v >= 1f)
                    continue;
                float r = z.Radius * 1.4f * (0.35f + 0.65f * Mathf.Abs(EfNoise(z.Id + i * 7))) * KnUp(v), spin = a * 14f + i, wide = 5f * Mathf.Abs(Mathf.Sin(spin * 1.1f)) + 1f;
                Vector3 at = new Vector3(c.X + Mathf.Cos(g) * r, c.Y + Mathf.Sin(g) * r, 40f * (1f - v * v) + 46f * Mathf.Sin(MathX.Pi * v) * Mathf.Abs(EfNoise(z.Id + i * 11)) + 2f);
                Vector3 d = new Vector3(Mathf.Cos(spin), Mathf.Sin(spin * 0.7f), 0.6f * Mathf.Sin(spin * 1.3f)) * 3.6f;
                Rgba col = OfudaScrap[i % 2].WithAlpha(1f - v * v);
                EfBar(at - d, at + d, wide, wide, col, col);
            }
            EfEnd();
        }

        /// A shot that has been through a gate: gold, with a long tail, round the shot's own look.
        void ToriiBolt(Bullet b, bool glow)
        {
            V2 dir = b.Vel.IsZero ? new V2(1f, 0f) : b.Vel.Normalized();
            float k = Mathf.Clamp(b.Radius / 5f, 0.8f, 2f);
            EfBegin(b.Pos, EfHand);
            if (glow)
                EfPuff(b.Pos, EfHand, 20f * k, Game.OfudaGold.WithAlpha(0.6f));
            else
                EfBar(EfV(b.Pos, EfHand), EfV(b.Pos - dir * Mathf.Min(70f, 12f + b.Vel.Length * 0.1f), EfHand), 9f * k, 0.5f, Game.OfudaGold.WithAlpha(0.9f), Game.OfudaGold.WithAlpha(0f));
            EfEnd();
        }

        /// DrawArenaOver, from above (Top-down): a line through the charms.
        void DrawSerpentsFlat()
        {
            if (Ef3D)
                return;
            foreach (var s in serpentsSeen.Values)
                for (int i = 1; i < s.At.Count && s.Off < 0f; i++)
                    Line(OrbXY(s.At[i - 1]), OrbXY(s.At[i]), 5f, (s.Gold ? Game.OfudaGold : i % 2 == 0 ? OfudaScrap[0] : Game.OfudaRed).WithAlpha(0.9f));
        }
    }
}
