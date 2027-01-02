using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// A boss's moves animated in Blender (Tools/Blender/moves_kit.py writes Resources/Models/<file>.bytes; Docs/BlenderModels.md, "Moves made in
    /// Blender"): 60 poses a second for each clip, and at 30 what hangs loose on it (the Warden's coat, the Hive Queen's egg sac, a Reaper's robe).
    public sealed class BossClips
    {
        public sealed class Clip
        {
            public string Name;
            public float Len;
            public bool Loops;
            public int Frames, LooseFrames;
            public float[] V;      // Frames x Numbers
            public byte[] Bits;    // a frame's switches
            public float[] Loose;  // LooseFrames x Rows x Columns x 3: how far each spot of it is from its place at rest
        }

        public readonly int Numbers, Columns, Rows;
        public readonly Vector3[] Rest;  // each spot's place at rest, Rows x Columns (null: the file doesn't say)
        readonly Dictionary<string, Clip> clips = new Dictionary<string, Clip>();
        static readonly Dictionary<string, BossClips> files = new Dictionary<string, BossClips>();

        /// Null when the file isn't there (the boss is posed in code instead).
        public static BossClips Get(string name)
        {
            if (files.TryGetValue(name, out var c))
                return c;
            if (coming.TryGetValue(name, out var read))
            {
                coming.Remove(name);
                return files[name] = read.Result;
            }
            var file = Resources.Load<TextAsset>("Models/" + name);
            return files[name] = file == null ? null : new BossClips(file.bytes);
        }

        static readonly Dictionary<string, System.Threading.Tasks.Task<BossClips>> coming = new Dictionary<string, System.Threading.Tasks.Task<BossClips>>();

        /// Reads that file on another thread, ahead of the boss's first drawing (FoeReady.cs).
        public static void Ready(string name)
        {
            if (files.ContainsKey(name) || coming.ContainsKey(name))
                return;
            var file = Resources.Load<TextAsset>("Models/" + name);
            if (file == null)
                return;
            byte[] bytes = file.bytes;
            coming[name] = System.Threading.Tasks.Task.Run(() => new BossClips(bytes));
        }

        public Clip this[string name] => clips[name];

        BossClips(byte[] file)
        {
            var r = new System.IO.BinaryReader(new System.IO.MemoryStream(file));
            bool rest = r.ReadBytes(4)[3] == '2';  // ("WMV1", or "WMV2" with the places at rest)
            Numbers = r.ReadByte(); Columns = r.ReadByte(); Rows = r.ReadByte();
            int n = r.ReadByte();
            if (rest)
            {
                var v = Read(r, Rows * Columns * 3);
                Rest = new Vector3[Rows * Columns];
                for (int i = 0; i < Rest.Length; i++)
                    Rest[i] = new Vector3(v[i * 3], v[i * 3 + 1], v[i * 3 + 2]);
            }
            for (; n > 0; n--)
            {
                var c = new Clip { Name = System.Text.Encoding.ASCII.GetString(r.ReadBytes(r.ReadByte())), Len = r.ReadSingle(), Loops = r.ReadByte() != 0, Frames = r.ReadUInt16(), LooseFrames = r.ReadUInt16() };
                c.V = Read(r, c.Frames * Numbers);
                c.Bits = r.ReadBytes(c.Frames);
                c.Loose = Read(r, c.LooseFrames * Rows * Columns * 3);
                clips[c.Name] = c;
            }
        }

        static float[] Read(System.IO.BinaryReader r, int n)
        {
            var v = new float[n];
            byte[] b = r.ReadBytes(n * 2);
            for (int i = 0; i < n; i++)
                v[i] = (short)(b[i * 2] | b[i * 2 + 1] << 8) / 256f;
            return v;
        }

        /// The pose `at` seconds into a clip.
        public void Pose(Clip c, float at, float[] v, float[] loose, out byte bits)
        {
            Mix(c.V, c.Frames, Numbers, at * 60f, c.Loops, v);
            Mix(c.Loose, c.LooseFrames, Rows * Columns * 3, at * 30f, c.Loops, loose);
            bits = c.Bits[Mathf.Clamp((int)(at * 60f), 0, c.Frames - 1)];
        }

        /// One place (or way) of it, the `i`th number and the two after, `at` seconds into a clip.
        public Vector3 At(Clip c, float at, int i)
        {
            float f = c.Loops ? MathX.Fmod(at * 60f, c.Frames) : Mathf.Clamp(at * 60f, 0f, c.Frames - 1f);
            int a = Mathf.Min((int)f, c.Frames - 1), b = a + 1 < c.Frames ? a + 1 : c.Loops ? 0 : a;
            float k = f - a;
            a = a * Numbers + i; b = b * Numbers + i;
            return new Vector3(c.V[a] + (c.V[b] - c.V[a]) * k, c.V[a + 1] + (c.V[b + 1] - c.V[a + 1]) * k, c.V[a + 2] + (c.V[b + 2] - c.V[a + 2]) * k);
        }

        static void Mix(float[] from, int frames, int n, float f, bool loops, float[] to)
        {
            f = Mathf.Clamp(f, 0f, loops ? frames - 0.001f : frames - 1f);
            int a = (int)f, b = a + 1 < frames ? a + 1 : loops ? 0 : a;
            float k = f - a;
            a *= n; b *= n;
            for (int i = 0; i < n; i++)
                to[i] = from[a + i] + (from[b + i] - from[a + i]) * k;
        }
    }

    public partial class ArenaApp
    {
        /// One boss's motion: the clip it's in, the pose that gives, and the one it takes over from; which way it faces; its volleys, counted. Each
        /// frame: Tick, Count, then Look and Play what it does now (WardenMoves.cs, QueenMoves.cs, ReaperMoves.cs).
        class BossMotion
        {
            public BossClips Clips;
            public string Clip;
            public float At;
            public float[] V, Loose;
            public byte Bits;
            public float Face, Aim, Dt;  // which way it faces; which way it was to face last frame; the frame's time
            public float? TurnedTo;          // a menu preview's: the way it's turned to (pwHeld), whatever it would face by itself
            public int Shots;            // its volleys so far this fight
            public float Shot = 99f;     // seconds since the last one (99: none yet this turn)
            float[] fromV, fromLoose;
            byte fromBits;
            float fade, fadeLen = 1f, last = -1f, wasIn;
            int frame = -1, turn;
            bool cut;

            public Vector3 this[int i] => new Vector3(V[i], V[i + 1], V[i + 2]);

            /// The frame it was last worked out in.
            public int Seen => frame;

            /// How far the clip it's in has come in over the pose before it (0 to 1).
            public float Settled => Mathf.Clamp01(fade / fadeLen);

            /// Whether this frame's pose is still to be made.
            public bool Tick(float t)
            {
                if (frame == Time.frameCount)
                    return false;
                frame = Time.frameCount;
                if (V == null)
                {
                    V = new float[Clips.Numbers]; fromV = new float[Clips.Numbers];
                    Loose = new float[Clips.Rows * Clips.Columns * 3]; fromLoose = new float[Loose.Length];
                }
                Dt = last < 0f ? 1f : Mathf.Max(0f, t - last);
                cut = Dt > 0.4f;  // (first seen, or not for a while: straight into it)
                last = t;
                Dt = Mathf.Min(Dt, 0.4f);
                return true;
            }

            /// Counts its volleys, from the fight's countdown to the next one starting again (BossFight.ShotIn; `left`, `every`: its own, for one of the
            /// Twin Reapers). True: one left just now.
            public bool Count(BossFight w, int now, bool rest) => Count(w.ShotIn, w.ShotEvery, now, rest);

            public bool Count(float left, float every, int now, bool rest)
            {
                if (now != turn)
                {
                    if (!rest)
                        Shot = 99f;
                    turn = now;
                }
                else if (every > 0f && !rest && left > wasIn + every * 0.3f && Shot > every * 0.4f)
                {
                    Shot = Mathf.Max(0f, every - left);
                    Shots++;
                    wasIn = left;
                    return true;
                }
                wasIn = left;
                Shot += Dt;
                return false;
            }

            /// How far into a clip that goes round with its volleys it is, a volley at 0 and at its end: what follows a shot runs from the last one, what
            /// leads up to one ends on the next, quicker when they come faster than the clip; between the two it waits at `settled`.
            public float ShotAt(BossFight w, bool rest, float settled, string clip, out bool winding) =>
                ShotAt(w.ShotIn, w.ShotEvery, rest || w.TurnT + w.ShotIn < w.TurnLen, settled, Clips[clip].Len, out winding);  // (the turn may be over before the next)

            public float ShotAt(float left, float every, bool more, float settled, float len, out bool winding)
            {
                float quick = every > 0f ? Mathf.Max(1f, len / every) : 1f;
                winding = more && every > 0f && left * quick <= len - settled;
                return winding ? len - left * quick - 0.0001f : Mathf.Min(settled, Shot * quick);
            }

            /// Turns it toward `face`, `quick` times a second; `along`: going round with it as it moves.
            public void Look(float face, float quick, bool along)
            {
                if (TurnedTo.HasValue)
                    Face = face = TurnedTo.Value;
                else if (cut)
                    Face = face;
                else
                {
                    if (along)
                        Face += MathX.WrapPi(face - Aim);
                    Face += MathX.WrapPi(face - Face) * (1f - Mathf.Exp(-quick * Dt));
                }
                Aim = face;
            }

            /// The pose `at` seconds into a clip; a new clip, or a jump in the same one, comes in over `over` seconds.
            public void Play(string clip, float at, float over)
            {
                var to = Clips[clip];
                float jump = at - At;
                if (to.Loops)
                    jump -= Mathf.Round(jump / to.Len) * to.Len;
                if (cut)
                    fade = fadeLen;
                else if (clip != Clip || Mathf.Abs(jump) > 0.12f + Dt * 2f)
                {
                    V.CopyTo(fromV, 0); Loose.CopyTo(fromLoose, 0); fromBits = Bits;
                    fade = 0f;
                    fadeLen = over;
                }
                Clip = clip; At = at;
                Clips.Pose(to, at, V, Loose, out Bits);
                fade += Dt;
                if (fade >= fadeLen)
                    return;
                float k = Mathf.SmoothStep(0f, 1f, fade / fadeLen);
                for (int i = 0; i < V.Length; i++)
                    V[i] = Mathf.Lerp(fromV[i], V[i], k);
                for (int i = 0; i < Loose.Length; i++)
                    Loose[i] = Mathf.Lerp(fromLoose[i], Loose[i], k);
                if (k < 0.5f)
                    Bits = fromBits;
            }

            /// A clip that goes round by itself, `at` seconds from its start.
            public string Round(string clip, ref float at)
            {
                at = MathX.Fmod(at, Clips[clip].Len);
                return clip;
            }
        }

        // --- Its cloth, hung on its chest (a Reaper's robe and cape, the Lich's robe, mantle and shroud) ---

        BossMotion bcOf;  // whose it is: how its clip has the cloth, its chest, its side, how it trails
        BmBone bcOn;
        int bcSide, bcRow;
        float[] bcAt;
        float bcGap, bcTrails;
        Vector3 bcTrail;
        System.Func<Vector3, float, Vector3> bcCloth;
        System.Func<Vector3, Vector3> bcWay;

        /// A cloth group of the figure's as the clip has it: its place on `on`, moved as far as Blender's cloth has gone from there. Its rows in the file start at `row`, each
        /// `at` that much of its way down (the first where it's fastened); its columns run round it from `gap` off straight ahead to `gap` short of it again. `side`: 1, or -1
        /// for a mirrored figure. `trail`: how far its hem streams besides, by `trails`.
        void BmHungCloth(string group, BossMotion s, BmBone on, int side, int row, float[] at, float gap, Vector3 trail, float trails, float bias)
        {
            bcOf = s; bcOn = on; bcSide = side; bcRow = row; bcAt = at; bcGap = gap; bcTrail = trail; bcTrails = trails;
            if (bcCloth == null)
            {
                bcCloth = BmHungAt; bcWay = d => bcOn.Way(d);
            }
            BmPlace(Vector3.zero, Vector3.right, Vector3.forward);
            bmWarp = bcCloth; bmWarpWay = bcWay;
            BmDraw(bmM.Part(group, bmLv), 1f, bias);
            bmWarp = null; bmWarpWay = null;
        }

        /// Where a corner of it is, between the nearest columns and rows.
        Vector3 BmHungAt(Vector3 p, float w)
        {
            if (w <= 0f)
                return bcOn.At(p);
            float a = Mathf.Atan2(p.y * bcSide, p.x);
            if (a < 0f)
                a += MathX.Tau;
            int cols = bcOf.Clips.Columns, r = 0;
            float u = Mathf.Clamp01((a - bcGap) / (MathX.Tau - 2f * bcGap)) * (cols - 1);
            int c = Mathf.Min((int)u, cols - 2);
            while (r < bcAt.Length - 2 && w > bcAt[r + 1])
                r++;
            Vector3 off = Vector3.LerpUnclamped(BmHungBy(r - 1, c, u - c), BmHungBy(r, c, u - c), (w - bcAt[r]) / (bcAt[r + 1] - bcAt[r]));
            off.y *= bcSide;
            Vector3 v = bcOn.At(p + off) + bcTrail * Mathf.Pow(w, 1.5f) * bcTrails;
            v.z = Mathf.Max(0.5f, v.z);
            return v;
        }

        Vector3 BmHungBy(int row, int col, float k)
        {
            if (row < 0)
                return Vector3.zero;  // (where it's fastened)
            var d = bcOf.Loose;
            int i = ((bcRow + row) * bcOf.Clips.Columns + col) * 3;
            return new Vector3(d[i] + (d[i + 3] - d[i]) * k, d[i + 1] + (d[i + 4] - d[i + 1]) * k, d[i + 2] + (d[i + 5] - d[i + 2]) * k);
        }

        /// The light left where a staff's head (the Lich's, the Storm Herald's), or a claw's tips, have just been: between `near` and `far` along the way at `way` from the place at `from`, over its clip's
        /// last tenth of a second, narrowing to its tail; from `slow` units a second up, the brighter the faster.
        void BmTrail(BossMotion s, string what, int from, int way, float near, float far, Rgba glow, float slow)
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

        readonly Dictionary<int, BossMotion> bossMotions = new Dictionary<int, BossMotion>();
        readonly List<int> bossMotionsGone = new List<int>();

        /// A boss's motion, made the first time it's asked for. Each menu preview's figure has its own (pwSalt: Views/ThreeD/PreviewPane.cs), so
        /// the same boss twice on a screen (the Game Mode page's list and its scope) can face two ways.
        T BossMotionOf<T>(Enemy e, BossClips c) where T : BossMotion, new()
        {
            int id = unchecked(e.Id + pwSalt);
            if (!(BossMotionHad(e) is T s))
            {
                if (bossMotions.Count > 8)  // forget those not drawn lately
                {
                    bossMotionsGone.Clear();
                    foreach (var q in bossMotions)
                        if (Time.frameCount - q.Value.Seen > 120)
                            bossMotionsGone.Add(q.Key);
                    foreach (int g in bossMotionsGone)
                        bossMotions.Remove(g);
                }
                bossMotions[id] = s = new T { Clips = c };
            }
            s.TurnedTo = pwHeld;
            return s;
        }

        /// Its motion if it has one yet, else null.
        BossMotion BossMotionHad(Enemy e) => bossMotions.TryGetValue(unchecked(e.Id + pwSalt), out var had) ? had : null;
    }
}
