using System;

namespace Arena
{
    /// The Vowguard's moves (Healer Knight, the fourth weapon; Docs/Vowguard.md): five of Valor's and two of Sanctuary's, that
    /// a player strings into a chain of up to ten steps a stance (VgChain), and the two the stance switch plays (Slam and
    /// Snap). Each move is data: its length, its key poses (sword and shield round the knight, timed 0-1 through the move),
    /// its hits and heals, and what else it does (a launch, the shield thrown, a ring of light, a wall). The host times all
    /// of it from these (Vowguard.cs), and every screen draws the arms, sword and shield from the same poses
    /// (Game/VowguardLook.cs, Game/Views/Models/KnightClips.cs).
    public enum VgMove : byte
    {
        // Valor (stance 0): four links, then the finisher
        EdgeCut, BackCut, RisingCut, ShieldToss, VowLance,
        // Sanctuary (stance 1): two finishers
        Halo, Rampart,
        // the stance switch: into Sanctuary, into Valor (never in a chain)
        Slam, Snap,
        None,
    }

    /// A pose: the sword's angle from the aim (degrees, + to the right), its reach (1 = at rest), the shield's angle and its
    /// distance from the knight's centre, the knight's lean (px forward and to the right) and the shield's size.
    public struct VgPose
    {
        public float Sword, Reach, Shield, ShieldD, Dx, Dy, ShieldS;

        public static VgPose Of(float[] k, int at) => new VgPose { Sword = k[at], Reach = k[at + 1], Shield = k[at + 2], ShieldD = k[at + 3], Dx = k[at + 4], Dy = k[at + 5], ShieldS = k[at + 6] };

        public static VgPose Lerp(VgPose a, VgPose b, float u) => new VgPose
        {
            Sword = a.Sword + (b.Sword - a.Sword) * u, Reach = a.Reach + (b.Reach - a.Reach) * u, Shield = a.Shield + (b.Shield - a.Shield) * u,
            ShieldD = a.ShieldD + (b.ShieldD - a.ShieldD) * u, Dx = a.Dx + (b.Dx - a.Dx) * u, Dy = a.Dy + (b.Dy - a.Dy) * u, ShieldS = a.ShieldS + (b.ShieldS - a.ShieldS) * u,
        };
    }

    public static class VowguardMotion
    {
        public enum Shape : byte { Arc, Lane }
        public enum HealKind : byte { Near, Lane }

        /// One hit, `T` (0-1) through the move: an arc `Half` degrees either side of the aim, or a lane `Width` either side of it;
        /// out to `Reach`. Dmg is against the weapon's Damage (16).
        public class Hit
        {
            public float T, Half, Reach, Width, Dmg;
            public Shape K;
        }

        /// One heal, `T` through the move: allies within `R` (Near), or allies on a lane out to `R`, `Width` either side (Lane).
        public class Heal
        {
            public float T, R, Width, Amt;
            public HealKind K;
        }

        public class Move
        {
            public VgMove Id;
            public string Name, Blurb;
            public float Dur;
            public bool Fin;
            public float[][] Keys;          // { t, sword, reach, shield, shieldD, dx, dy, shieldS }
            public Hit[] Hits = NoHits;
            public Heal[] Heals = NoHeals;
            public bool Launch;             // its hit throws small foes into the air (Launch.cs)
            public float TossT = -1f;       // the shield leaves your hand here (Shield Toss)
            public float WardT = -1f;       // here everyone within HaloR is warded and foes are pushed out (Halo)
            public float WallT = -1f;       // here the shield is planted and the wall of light goes up (Rampart)
            public Sfx Sound = Sfx.SwingLight;
            public int Stance => StanceOf(Id);
        }

        static readonly Hit[] NoHits = new Hit[0];
        static readonly Heal[] NoHeals = new Heal[0];

        public const int ChainMax = 10;           // steps a stance's chain can hold
        public static readonly float[] RestV = { 35f, 1f, -60f, 15f, 0f, 0f, 1f }, RestS = { 60f, 0.75f, 0f, 24f, 0f, 0f, 1.1f };

        /// The moves a stance's chain can be built from.
        public static readonly VgMove[][] Pool =
        {
            new[] { VgMove.EdgeCut, VgMove.BackCut, VgMove.RisingCut, VgMove.ShieldToss, VgMove.VowLance },
            new[] { VgMove.Halo, VgMove.Rampart },
        };

        // Shield Toss: foes it bounces through, its damage, the heal it takes to a hurt ally, how far it looks and how fast it flies
        public const int TossHops = 3;
        public const float TossDmg = 14f, TossHeal = 10f, TossRange = 320f, TossHopRange = 220f, TossSpeed = 1000f, TossMinHop = 0.08f;
        // Halo: who it wards and heals, and how far it pushes
        public const float HaloR = 160f, HaloPush = 70f, WardAmt = 15f;
        // Rampart: the crescent wall, this far ahead, this wide either side of the aim (radians), for this long; heals behind it
        public const float WallR = 84f, WallHalf = 1.3f, WallLife = 3f, WallHeal = 3f;

        static Hit Arc(float t, float half, float reach, float dmg) => new Hit { T = t, K = Shape.Arc, Half = half, Reach = reach, Dmg = dmg };
        static Hit Lane(float t, float reach, float width, float dmg) => new Hit { T = t, K = Shape.Lane, Reach = reach, Width = width, Dmg = dmg };

        public static readonly Move[] Moves =
        {
            // --- Valor ---
            new Move { Id = VgMove.EdgeCut, Name = "Edge Cut", Dur = 0.30f, Sound = Sfx.VowCut, Blurb = "A forehand cut, 110° and 115 px: 16. Cuts small shots in its arc.",
                Keys = new[] { new[] { 0.28f, 100f, 0.95f, -70f, 13f, 0f, 0f, 1f }, new[] { 0.62f, -65f, 1.1f, -45f, 15f, 8f, 0f, 1f } },
                Hits = new[] { Arc(0.5f, 55f, 115f, 16f) } },
            new Move { Id = VgMove.BackCut, Name = "Backhand Cut", Dur = 0.30f, Sound = Sfx.VowCut, Blurb = "The cut back the other way, 110° and 115 px: 16. Cuts small shots in its arc.",
                Keys = new[] { new[] { 0.28f, -95f, 0.95f, -40f, 14f, 0f, 0f, 1f }, new[] { 0.62f, 80f, 1.1f, -70f, 13f, 8f, 0f, 1f } },
                Hits = new[] { Arc(0.5f, 55f, 115f, 16f) } },
            new Move { Id = VgMove.RisingCut, Name = "Rising Cut", Dur = 0.40f, Sound = Sfx.VowSpin, Blurb = "An uppercut from the floor, 90° and 115 px: 16, and small foes are thrown into the air.",
                Keys = new[] { new[] { 0.3f, 130f, 0.7f, -50f, 14f, -4f, 0f, 1f }, new[] { 0.55f, -20f, 1.45f, -60f, 13f, 12f, 0f, 1f }, new[] { 0.75f, -60f, 1.35f, -60f, 13f, 10f, 0f, 1f } },
                Hits = new[] { Arc(0.5f, 45f, 115f, 16f) }, Launch = true },
            new Move { Id = VgMove.ShieldToss, Name = "Shield Toss", Dur = 0.40f, Sound = Sfx.VowBash, Blurb = "Throw the shield: it bounces through 3 foes (14 each) to a hurt ally, who heals 10, and flies home.",
                Keys = new[] { new[] { 0.25f, 50f, 0.9f, -130f, 14f, -4f, 0f, 1f }, new[] { 0.45f, 40f, 0.9f, 5f, 48f, 10f, 0f, 1.1f }, new[] { 0.8f, 40f, 0.9f, -20f, 30f, 4f, 0f, 1f } },
                TossT = 0.35f },
            new Move { Id = VgMove.VowLance, Name = "Vow Lance", Fin = true, Dur = 0.62f, Sound = Sfx.VowCleave, Blurb = "A spear of light down your aim: 40 on a 340 px line, and allies it crosses heal 10.",
                Keys = new[] { new[] { 0.35f, 40f, 0.35f, -50f, 14f, -10f, 0f, 1f }, new[] { 0.55f, 0f, 1.8f, -55f, 14f, 30f, 0f, 1f }, new[] { 0.8f, 2f, 1.6f, -55f, 14f, 26f, 0f, 1f } },
                Hits = new[] { Lane(0.55f, 340f, 22f, 40f) }, Heals = new[] { new Heal { T = 0.58f, K = HealKind.Lane, R = 340f, Width = 30f, Amt = 10f } } },
            // --- Sanctuary ---
            new Move { Id = VgMove.Halo, Name = "Halo", Fin = true, Dur = 0.60f, Sound = Sfx.LightWard, Blurb = "A ring of light falls 160 px round you: allies get a 15 HP ward and heal 10, foes are pushed out.",
                Keys = new[] { new[] { 0.35f, 100f, 1f, -100f, 14f, 0f, 0f, 1.2f }, new[] { 0.58f, 40f, 0.8f, 0f, 32f, 4f, 0f, 1.35f }, new[] { 0.85f, 40f, 0.8f, 0f, 28f, 4f, 0f, 1.25f } },
                Heals = new[] { new Heal { T = 0.55f, K = HealKind.Near, R = 160f, Amt = 10f } }, WardT = 0.55f },
            new Move { Id = VgMove.Rampart, Name = "Rampart", Fin = true, Dur = 0.55f, Sound = Sfx.VowDome, Blurb = "Plant the shield: a crescent wall of light ahead for 3 s that stops shots; allies behind it heal 3 a second.",
                Keys = new[] { new[] { 0.3f, 60f, 0.8f, 0f, 16f, -4f, 0f, 1.2f }, new[] { 0.45f, 60f, 0.8f, 0f, 46f, 8f, 0f, 1.45f }, new[] { 0.95f, 60f, 0.8f, 0f, 38f, 4f, 0f, 1.3f } },
                WallT = 0.45f },
            // --- The stance switch ---
            new Move { Id = VgMove.Slam, Name = "Slam", Dur = 0.45f, Sound = Sfx.VowSlam, Blurb = "Into Sanctuary: the shield slams down, popping small shots and shoving foes within 120 px.",
                Keys = new[] { new[] { 0.18f, 60f, 0.8f, -30f, 20f, 0f, 0f, 1.35f }, new[] { 0.3f, 60f, 0.8f, 0f, 34f, 6f, 0f, 1.5f }, new[] { 0.65f, 60f, 0.75f, 0f, 26f, 2f, 0f, 1.35f } } },
            new Move { Id = VgMove.Snap, Name = "Snap", Dur = 0.55f, Sound = Sfx.VowCharge, Blurb = "Into Valor: the shield flies out and snaps back, 20 to everything in a line.",
                Keys = new[] { new[] { 0.12f, 30f, 0.9f, -100f, 14f, -4f, 0f, 1.1f }, new[] { 0.25f, 30f, 0.9f, 0f, 46f, 10f, 0f, 1.2f }, new[] { 0.85f, 35f, 1f, -40f, 22f, 4f, 0f, 1.1f } } },
        };

        public static Move Of(VgMove id) => id < VgMove.None ? Moves[(int)id] : null;
        public static Move Of(int id) => id >= 0 && id < Moves.Length ? Moves[id] : null;
        public static int StanceOf(VgMove id) => id == VgMove.Halo || id == VgMove.Rampart || id == VgMove.Slam ? 1 : 0;

        /// The pose at rest in a stance.
        public static VgPose Rest(int stance) => VgPose.Of(stance == 0 ? RestV : RestS, 0);

        static float Ease(float x) => x < 0.5f ? 2f * x * x : 1f - (-2f * x + 2f) * (-2f * x + 2f) / 2f;

        /// The pose `t` (0-1) through a move: eased between its keys, from and back to its stance's rest pose.
        public static VgPose PoseAt(Move m, float t) => Walk(m, t, false);

        /// The pose as drawn (Radiant motion, Docs/Mockups/vowguard-models.html): like PoseAt, but a strike (a segment that
        /// swings the sword over 50°, punches the shield out or thrusts) first pulls back a little, then lets go fast.
        /// It ends on the same keys, so the hits the host times from Move.Hits are unchanged.
        public static VgPose ShownPoseAt(Move m, float t) => Walk(m, t, true);

        public const float StopHit = 0.06f, StopFin = 0.09f;  // the drawn hit-stop on each hit (s)

        /// The time (s) to draw a move at, `tau` s into it: it holds on each hit for StopHit (StopFin on a finisher), then
        /// plays the rest a little faster so it still ends at Dur. `stopped`: in a hold.
        public static float ShownT(Move m, float tau, out bool stopped)
        {
            stopped = false;
            float t = Math.Max(0f, Math.Min(m.Dur, tau)), s = m.Fin ? StopFin : StopHit;
            for (int i = 0; i < m.Hits.Length; i++)
            {
                float h = m.Hits[i].T * m.Dur, rest = m.Dur - h - s;
                if (rest < 0.04f || t < h)
                    continue;
                if (t < h + s)
                {
                    stopped = true;
                    t = h;
                }
                else
                    t = h + (t - h - s) * (m.Dur - h) / rest;
            }
            return t;
        }

        static float EaseCubic(float x) => x < 0.5f ? 4f * x * x * x : 1f - (-2f * x + 2f) * (-2f * x + 2f) * (-2f * x + 2f) / 2f;

        static VgPose Walk(Move m, float t, bool sharp)
        {
            var rest = Rest(m.Stance);
            float prevT = 0f;
            var prev = rest;
            for (int i = 0; i <= m.Keys.Length; i++)
            {
                float kt = i < m.Keys.Length ? m.Keys[i][0] : 1f;
                var k = i < m.Keys.Length ? VgPose.Of(m.Keys[i], 1) : rest;
                if (t <= kt)
                {
                    float u = Math.Max(0f, Math.Min(1f, kt > prevT ? (t - prevT) / (kt - prevT) : 1f));
                    return sharp ? Sharp(prev, k, u) : VgPose.Lerp(prev, k, Ease(u));
                }
                prev = k;
                prevT = kt;
            }
            return rest;
        }

        /// One segment from a to b, `u` through it, with the pull back before a strike.
        static VgPose Sharp(VgPose a, VgPose b, float u)
        {
            float dS = b.Sword - a.Sword;
            bool bash = b.ShieldD - a.ShieldD > 14f, thrust = b.Reach - a.Reach > 0.5f;
            if (Math.Abs(dS) <= 50f && !bash && !thrust)
                return VgPose.Lerp(a, b, EaseCubic(u));
            float e = Math.Max(0f, Math.Min(1f, (u - 0.28f) / 0.72f));
            var o = VgPose.Lerp(a, b, 1f - (1f - e) * (1f - e) * (1f - e));
            float w = u < 0.28f ? (float)Math.Sin(Math.PI * u / 0.28f * 0.5f) : Math.Max(0f, 1f - (u - 0.28f) / 0.2f);  // wind up, then let go
            o.Sword -= Math.Sign(dS) * Math.Min(20f, Math.Abs(dS) * 0.16f) * w;
            if (bash)
                o.ShieldD -= 5f * w;
            if (thrust)
                o.Reach -= 0.25f * w;
            return o;
        }

        // --- Chains -------------------------------------------------------------------------------------------------

        /// The presets (the editor's keys; bots and anyone who never edited play the first).
        public static readonly string[] PresetNames = { "Default" };
        public static readonly VgMove[][][] Presets =
        {
            new[] { new[] { VgMove.EdgeCut, VgMove.BackCut, VgMove.RisingCut, VgMove.ShieldToss, VgMove.VowLance },
                    new[] { VgMove.Halo, VgMove.Rampart } },
        };

        /// A chain pair on the wire and in the profile: the Valor chain's length, its moves, then the Sanctuary chain's.
        public static byte[] Pack(VgMove[] valor, VgMove[] sanct)
        {
            var b = new byte[2 + valor.Length + sanct.Length];
            b[0] = (byte)valor.Length;
            for (int i = 0; i < valor.Length; i++)
                b[1 + i] = (byte)valor[i];
            b[1 + valor.Length] = (byte)sanct.Length;
            for (int i = 0; i < sanct.Length; i++)
                b[2 + valor.Length + i] = (byte)sanct[i];
            return b;
        }

        public static readonly byte[] DefaultPack = Pack(Presets[0][0], Presets[0][1]);

        /// One stance's chain out of a pack; a missing or broken pack gives the default.
        public static VgMove[] Chain(byte[] pack, int stance)
        {
            if (!Valid(pack))
                pack = DefaultPack;
            int at = stance == 0 ? 0 : 1 + pack[0];
            var c = new VgMove[pack[at]];
            for (int i = 0; i < c.Length; i++)
                c[i] = (VgMove)pack[at + 1 + i];
            return c;
        }

        /// A pack that holds two chains of 1 to ChainMax moves, each of its own stance.
        public static bool Valid(byte[] pack)
        {
            if (pack == null || pack.Length < 4)
                return false;
            int at = 0;
            for (int st = 0; st < 2; st++)
            {
                if (at >= pack.Length)
                    return false;
                int n = pack[at];
                if (n < 1 || n > ChainMax || at + 1 + n > pack.Length)
                    return false;
                for (int i = 0; i < n; i++)
                {
                    int m = pack[at + 1 + i];
                    if (m >= (int)VgMove.Slam || StanceOf((VgMove)m) != st)  // (the switch's two are never in a chain)
                        return false;
                }
                at += 1 + n;
            }
            return at == pack.Length;
        }

        public static bool SamePack(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length)
                return false;
            for (int i = 0; i < a.Length; i++)
                if (a[i] != b[i])
                    return false;
            return true;
        }

        /// The pack read off the wire: kept when valid, else the default.
        public static byte[] Clean(byte[] pack) => Valid(pack) ? pack : DefaultPack;

        /// The profile's line: "EdgeCut,BackCut;Halo,Rampart" (names, so a reordered enum keeps a save).
        public static string ToLine(byte[] pack)
        {
            var v = Chain(pack, 0);
            var s = Chain(pack, 1);
            return string.Join(",", Array.ConvertAll(v, m => m.ToString())) + ";" + string.Join(",", Array.ConvertAll(s, m => m.ToString()));
        }

        public static byte[] FromLine(string line)
        {
            if (string.IsNullOrEmpty(line))
                return DefaultPack;
            var halves = line.Split(';');
            if (halves.Length != 2)
                return DefaultPack;
            var chains = new VgMove[2][];
            for (int st = 0; st < 2; st++)
            {
                var names = halves[st].Split(',');
                chains[st] = new VgMove[names.Length];
                for (int i = 0; i < names.Length; i++)
                {
                    VgMove m;
                    if (!Enum.TryParse(names[i], out m) || m >= VgMove.Slam)
                        return DefaultPack;
                    chains[st][i] = m;
                }
            }
            return Clean(Pack(chains[0], chains[1]));
        }
    }
}
