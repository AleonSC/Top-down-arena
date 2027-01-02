using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Ice Armor in the 3D view (Core/IceArmor.cs, Docs/IceArmor.md): rime and a mane of icicles burst out of the caster and are worn on its
    /// body: crust, hump, mask and claws (IaWear, HeroBlender.cs), a skirt of ice that hangs as its robe does (IaSkirt). The icicles are the
    /// armour that's left: a shot snaps some on the side it came from, a blow up close shoots them into whoever struck, and at the end all fly off.
    /// The model is IceArmor (Tools/Blender/ice_armor.py); the cast's move is SpellClips.cs's. Replicated are Player.IceT, IceHp, IceMax and the
    /// effects IceArmorHit and IceArmorBurst; the rest is kept here (IaState). With Visual effects off only the worn ice and a ring show.
    public partial class ArenaApp
    {
        static readonly Rgba IaIce = new Rgba(0.55f, 0.84f, 0.98f), IaDeep = new Rgba(0.26f, 0.6f, 0.92f), IaPale = new Rgba(0.9f, 0.98f, 1f), IaLit = new Rgba(0.55f, 0.86f, 1f);
        internal const float IaBreak = 0.34f;   // s from the cast till it bursts out (the clip: curled in, then thrown open)
        const float IaTrail = 1.1f;    // s its end is drawn
        const int IaLeast = 6;         // icicles that stay as long as the armour does

        /// A piece of the crust: where it hangs (0 chest, 1 hips, 2 head, 3 the right forearm, 4 the left), its middle, when it grows.
        struct IaPiece { public string Part; public int On; public float Born; public Vector3 Mid; }
        static readonly IaPiece[] iaCrust =
        {
            new IaPiece { Part = "skirt", On = 1, Born = 0.12f, Mid = new Vector3(0f, 0f, 6f) }, new IaPiece { Part = "crust", On = 0, Born = 0.24f, Mid = new Vector3(0f, 0f, 24f) },
            new IaPiece { Part = "hump", On = 0, Born = 0.3f, Mid = new Vector3(-5f, 0f, 29f) }, new IaPiece { Part = "claw", On = 3, Born = 0.34f, Mid = new Vector3(18f, 0f, 0f) },
            new IaPiece { Part = "claw", On = 4, Born = 0.34f, Mid = new Vector3(18f, 0f, 0f) }, new IaPiece { Part = "mask", On = 2, Born = 0.36f, Mid = new Vector3(0f, 0f, 41f) },
        };

        /// An icicle: where it stands on that bone, which way, how long and thick, when it grows.
        struct IaSpine { public int On, Seed; public Vector3 At, Way; public float Long, Fat, Born; }
        static IaSpine[] iaSpines;

        /// An icicle of one player's: when it left (or -1), which way, and where it was last.
        struct IaQuill { public float Lost, Fly; public bool Shot; public Vector3 P; public V2 D; }
        struct IaBit { public float T0, Life, Size, Spin; public Vector3 P, V; public Rgba C; public bool Puff; }

        sealed class IaState
        {
            public float At, Over = -1f, Was, Seen, Ticked = -1f, HitAt = -9f, HitWay, Wide;  // (cast, ended; IceT last seen; when that was; the last blow and where from; the mastered burst's reach)
            public bool Blow, Broke, Ended;
            public IaQuill[] Quills;
            public readonly List<Effect> Hits = new List<Effect>();
            public readonly List<IaBit> Bits = new List<IaBit>();
        }
        readonly Dictionary<int, IaState> iaStates = new Dictionary<int, IaState>();
        int iaSeed;
        BmBone iaArmR, iaArmL;

        static float IaSs(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3f - 2f * x); }
        static float IaBack(float u) { u = Mathf.Clamp01(u) - 1f; return 1f + 2.4f * u * u * u + 1.4f * u * u; }  // (past its size, and back)
        float IaRnd() => Hash01(++iaSeed * 3 + 11);

        /// Where each icicle stands: a mane down the back, a fan off each shoulder, a ring about the hips, some on the forearms.
        static IaSpine[] IaSpines()
        {
            if (iaSpines != null)
                return iaSpines;
            var all = new List<IaSpine>();
            for (int row = 0; row < 4; row++)
                for (int i = -2; i <= 2; i++)
                {
                    if (row == 3 && Mathf.Abs(i) == 2)
                        continue;
                    float y = i * (row == 0 ? 5f : 4.4f) + (row % 2) * 2f;
                    IaPut(all, 0, new Vector3(-9f - 3.5f * Mathf.Cos(y * 0.1f), y, 37f - 6.2f * row), new Vector3(-0.85f - 0.1f * row, y * 0.055f, 0.95f - 0.28f * row), 21f - 2.4f * row - 1.6f * Mathf.Abs(i), 1.25f);
                }
            for (int s = -1; s <= 1; s += 2)
                for (int i = 0; i < 6; i++)
                {
                    float a = -0.9f + 0.42f * i;
                    IaPut(all, 0, new Vector3(6f * Mathf.Sin(a) - 1f, s * (17f + 2.5f * Mathf.Cos(a)), 37f - 1.5f * (i % 2)), new Vector3(0.9f * Mathf.Sin(a) - 0.1f, s * (0.75f + 0.25f * (i % 2)), 0.9f - 0.35f * (i % 2)), (s > 0 ? 17f : 14f) + 3f * (i % 2), 1.2f);
                }
            for (int i = 0; i < 12; i++)
            {
                float a = MathX.Tau * i / 12f + 0.2f;
                IaPut(all, 1, new Vector3(15f * Mathf.Cos(a), 15.6f * Mathf.Sin(a), 7f + 4f * (i % 2)), new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0.38f + 0.3f * (i % 2)), 10f + 2f * (i % 3), 1.05f);
            }
            for (int k = 3; k <= 4; k++)
                for (int i = 0; i < 4; i++)
                    IaPut(all, k, new Vector3(14f + 2.6f * i, i % 2 == 0 ? 2.5f : -2.5f, 5f), new Vector3(-0.55f, i % 2 == 0 ? 0.4f : -0.4f, 1f), 10.5f - i, 0.95f);
            return iaSpines = all.ToArray();
        }

        static void IaPut(List<IaSpine> all, int on, Vector3 at, Vector3 way, float len, float fat)
        {
            int s = all.Count;
            way = (way + new Vector3(0.12f * EfNoise(s * 3), 0.12f * EfNoise(s * 5), 0.1f * EfNoise(s * 7))).normalized;
            all.Add(new IaSpine { On = on, Seed = s, At = at, Way = way, Long = len * (0.9f + 0.2f * Mathf.Abs(EfNoise(s * 11))), Fat = fat, Born = IaBreak + 0.012f * (s * 7 % 13) - (on == 1 ? 0.1f : 0f) });
        }

        /// This player's ice, brought up to now; null when there is none to draw.
        IaState IaOf(Player p)
        {
            float t = game.AnimT;
            bool on = Game.IceArmorOn(p);
            if (!iaStates.TryGetValue(p.Id, out var s) || t < s.Seen - 0.01f)
            {
                iaStates.Remove(p.Id);
                if (!on)
                    return null;
                iaStates[p.Id] = s = new IaState { At = t, Was = p.IceT };
            }
            else if (on && (s.Over >= 0f || p.IceT > s.Was + 0.3f))
            {
                s.At = t; s.Over = -1f; s.Quills = null; s.Broke = s.Ended = false; s.Wide = 0f; s.HitAt = -9f;  // (cast again)
            }
            else if (!on && s.Over < 0f)
                s.Over = t;
            s.Was = p.IceT; s.Seen = t;
            if (!on && t - s.Over > IaTrail)
            {
                iaStates.Remove(p.Id);
                return null;
            }
            if (s.Quills == null)
            {
                s.Quills = new IaQuill[IaSpines().Length];
                for (int i = 0; i < s.Quills.Length; i++)
                    s.Quills[i].Lost = -1f;
            }
            return s;
        }

        /// The forearm's frame as the arm is drawn, bent at its elbow (BmHeroArm).
        void IaArm(int side)
        {
            var b = new BmBone { O = bmO, X = bmX, Y = bmY, Z = bmZ }.Turn(new Vector3(bmBendX, 0f, bmBendZ), bmBend);
            if (side > 0) iaArmR = b; else iaArmL = b;
        }

        bool IaShown(Player p, out IaState s)
        {
            s = null;
            return p.IceT > 0f && msGhost == 0 && !drawingStatue && !PwLone && (s = IaOf(p)) != null && s.Over < 0f && BmModel.Get("IceArmor") != null;
        }

        /// What hangs about the hips, as the robe hangs; right after the robe is drawn (HeroBlender.cs).
        void IaSkirt(Player p)
        {
            if (!IaShown(p, out var s) || game.AnimT - s.At < iaCrust[0].Born + 0.16f)
                return;
            var was = bmM; var tint = bmTint;
            bmM = BmModel.Get("IceArmor"); bmTint = Rgba.White;
            BmPlace(Vector3.zero, Vector3.right, Vector3.forward);
            bmWarp = robeWarp;
            BmDraw(bmM.Part("skirt", bmLv), 1f, 0.3f);
            bmWarp = null; bmM = was; bmTint = tint;
        }

        /// The ice worn on the body, in the figure's own frame; after its arms (HeroBlender.cs).
        void IaWear(Player p, BmBone hips, BmBone chest, BmBone head, bool robed)
        {
            if (!IaShown(p, out var s))
                return;
            var was = bmM; var tint = bmTint; var hot = bmHot;
            bmM = BmModel.Get("IceArmor"); bmTint = Rgba.White; bmHot = default(Rgba);
            float now = game.AnimT, t = now - s.At;
            foreach (var q in iaCrust)
            {
                float since = t - q.Born;
                if (since < 0f || q.On == 1 && since > 0.16f || !robed && (q.On == 1 || q.On == 2))  // (grown, the skirt hangs on the robe: IaSkirt; the mask is made for the mage's hat)
                    continue;
                var b = IaBone(q.On, hips, chest, head);
                float size = Mathf.Max(0.03f, IaBack(since / 0.16f));
                b.O += (b.At(q.Mid) - b.O) * (1f - size);
                BmHang(q.Part, b, 0.4f, size);
            }
            float shiver = Mathf.Max(Mathf.Exp(-Mathf.Abs(now - s.HitAt) * 14f), p.IceT < 0.8f ? 0.7f : 0f);  // (struck, or about to go)
            var spines = IaSpines();
            for (int i = 0; i < spines.Length; i++)
            {
                var q = spines[i];
                float since = t - q.Born;
                if (since < 0f || s.Quills[i].Lost >= 0f)
                    continue;
                var b = IaBone(q.On, hips, chest, head);
                Vector3 at = b.At(q.At), way = (b.Way(q.Way).normalized + new Vector3(0f, 0f, 0.1f * shiver * Mathf.Sin(now * 70f + q.Seed))).normalized;
                Vector3 d = MsTurn(way);
                s.Quills[i].P = MsW(at); s.Quills[i].D = new V2(d.x, d.y);
                BmHang("quill", BmBone.Along(at, way, Mathf.Abs(way.z) > 0.9f ? Vector3.right : Vector3.forward), 0.2f, q.Fat * Mathf.Max(0.05f, IaBack(since / 0.13f)), q.Long / 10f / q.Fat);
            }
            bmM = was; bmTint = tint; bmHot = hot;
        }

        BmBone IaBone(int on, BmBone hips, BmBone chest, BmBone head) => on == 0 ? chest : on == 1 ? hips : on == 2 ? head : on == 3 ? iaArmR : iaArmL;

        // --- What it throws off ---------------------------------------------------------------------------------------------------

        /// Splinters (and breath) out of `at` along `way`, `wide` round it.
        void IaChips(IaState s, Vector3 at, float way, float wide, int n, float fast, float size, int puffs)
        {
            float now = game.AnimT;
            for (int i = 0; i < n; i++)
            {
                float a = way + (IaRnd() - 0.5f) * wide, v = fast * (0.35f + 0.75f * IaRnd());
                s.Bits.Add(new IaBit { T0 = now, Life = 0.4f + 0.45f * IaRnd(), Size = size * (0.5f + 0.8f * IaRnd()), Spin = IaRnd() * 6f, P = at + new Vector3((IaRnd() - 0.5f) * 8f, (IaRnd() - 0.5f) * 8f, (IaRnd() - 0.5f) * 10f),
                    V = new Vector3(Mathf.Cos(a) * v, Mathf.Sin(a) * v, 20f + 90f * IaRnd()), C = i % 3 == 0 ? IaPale : i % 3 == 1 ? IaIce : IaDeep.Mix(IaIce, 0.5f) });
            }
            for (int i = 0; i < puffs; i++)
            {
                float a = way + (IaRnd() - 0.5f) * wide;
                s.Bits.Add(new IaBit { T0 = now, Life = 0.5f + 0.4f * IaRnd(), Size = 7f + 7f * IaRnd(), P = at, V = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0.2f) * (fast * 0.3f * (0.4f + IaRnd())), C = IaPale, Puff = true });
            }
        }

        /// The standing icicle that points most toward `way`, or -1.
        static int IaNearest(IaState s, float way, out int standing)
        {
            int best = -1;
            float least = 99f;
            standing = 0;
            for (int i = 0; i < s.Quills.Length; i++)
            {
                if (s.Quills[i].Lost >= 0f)
                    continue;
                standing++;
                float off = Mathf.Abs(MathX.WrapPi(s.Quills[i].D.Angle - way)) + 0.15f * (i % 3);
                if (off < least) { least = off; best = i; }
            }
            return best;
        }

        /// Once a frame: what it has just been hit by, what broke off, its bursting out and its end.
        void IaTick(Player p, IaState s)
        {
            float now = game.AnimT, t = now - s.At;
            if (s.Ticked == now)
                return;
            s.Ticked = now;
            V2 c = p.Disp;
            Vector3 body = new Vector3(c.X, c.Y, 24f);
            bool mine = p.Id == game.MyId && !game.ShowcaseMode;
            if (!s.Broke && t >= IaBreak && s.Over < 0f)
            {
                s.Broke = true;
                IaChips(s, body, 0f, MathX.Tau, 30, 190f, 3.4f, 9);
                if (mine) Rattle(3f, 0.14f);
            }
            for (int i = s.Hits.Count - 1; i >= 0; i--)
                if (s.Hits[i].T > Game.IaHitFx * 0.9f)
                    s.Hits.RemoveAt(i);
            foreach (var fx in FxOf(FxKind.IceArmorHit))
            {
                if ((int)fx.Pos2.X != p.Id || fx.T > 0.3f || s.Hits.Contains(fx))
                    continue;
                s.Hits.Add(fx);
                s.HitAt = now; s.HitWay = fx.Radius; s.Blow = fx.Pos2.Y > 0.5f;
                V2 d = V2.FromAngle(fx.Radius);
                IaChips(s, body + new Vector3(d.X * 17f, d.Y * 17f, 2f), fx.Radius, 1.8f, s.Blow ? 15 : 9, 160f, 3.3f, s.Blow ? 4 : 1);
                if (mine && s.Blow) Rattle(2.5f, 0.12f);
                for (int k = 0; k < 7 && s.Blow && s.Over < 0f; k++)  // into whoever struck it
                {
                    int i = IaNearest(s, s.HitWay, out int left);
                    if (i < 0 || left <= IaLeast)
                        break;
                    s.Quills[i].Lost = now + 0.006f * k; s.Quills[i].Fly = s.HitWay; s.Quills[i].Shot = true;
                }
            }
            if (s.Over < 0f)
            {
                int keep = Mathf.Max(IaLeast, Mathf.CeilToInt(s.Quills.Length * Mathf.Clamp01(p.IceHp / Mathf.Max(1f, p.IceMax))));
                for (int i = IaNearest(s, s.HitWay, out int left); t > IaBreak + 0.2f && i >= 0 && left > keep; i = IaNearest(s, s.HitWay, out left))  // (snapped off: as many as the share that's gone)
                {
                    s.Quills[i].Lost = now;
                    IaChips(s, s.Quills[i].P, s.HitWay, 2.6f, 2, 110f, 2.6f, 0);
                }
            }
            else
                IaEnd(p, s, body);
            int n = 0;
            for (int i = 0; i < s.Bits.Count; i++)
                if (now - s.Bits[i].T0 < s.Bits[i].Life)
                    s.Bits[n++] = s.Bits[i];
            s.Bits.RemoveRange(n, s.Bits.Count - n);
        }

        void IaEnd(Player p, IaState s, Vector3 body)
        {
            float now = game.AnimT;
            foreach (var fx in FxOf(FxKind.IceArmorBurst))
                if ((int)fx.Pos2.X == p.Id && fx.T < 0.3f)
                    s.Wide = fx.Radius;
            if (s.Ended)
                return;
            s.Ended = true;
            IaChips(s, body, 0f, MathX.Tau, 60, 290f, 4.6f, 14);
            if (p.Id == game.MyId && !game.ShowcaseMode) Rattle(7f, 0.22f);
            for (int i = 0; i < s.Quills.Length; i++)
                if (s.Quills[i].Lost < 0f)
                {
                    s.Quills[i].Lost = now; s.Quills[i].Shot = true;
                    s.Quills[i].Fly = new V2(s.Quills[i].P.x - body.x, s.Quills[i].P.y - body.y).Angle;
                }
        }

        /// Every player's ice that isn't worn: the cold on the floor, splinters, flying icicles, flashes (KatanaMoves.cs, with the other moves).
        void IaDraw(bool glow)
        {
            if (!fxOn)
                return;
            foreach (var p in game.Players.Values)
            {
                if (p.IceT <= 0f && !iaStates.ContainsKey(p.Id))
                    continue;
                var s = IaOf(p);
                if (s == null)
                    continue;
                if (!glow)
                    IaTick(p, s);
                IaDrawOne(p, s, glow);
            }
        }

        void IaDrawOne(Player p, IaState s, bool glow)
        {
            float now = game.AnimT, t = now - s.At, gone = s.Over < 0f ? -1f : now - s.Over;
            V2 c = p.Disp;
            EfBegin(c, 20f);
            if (glow)
            {
                float flash = Mathf.Max(0f, 1f - Mathf.Abs(t - IaBreak - 0.04f) / 0.12f), over = gone >= 0f ? Mathf.Max(0f, 1f - gone / 0.18f) : 0f;
                if (flash + over > 0f)
                    GlowDisc(c, 46f + 50f * over, IaLit, 0.5f * flash + 0.8f * over);
                float hit = (now - s.HitAt) / 0.12f;
                if (hit >= 0f && hit < 1f)
                    GlowDisc(c + V2.FromAngle(s.HitWay) * 18f, (s.Blow ? 19f : 12f) * (1f + 0.36f * hit), IaPale, 0.9f * (1f - hit));
                EfEnd();
                return;
            }
            float ground = IaSs(0f, 0.25f, t) * (gone < 0f ? 1f : 1f - IaSs(0.2f, 1f, gone));
            EfDown();  // frost creeping out over the floor, and with its wearer
            float far = EaseOut3(Mathf.Clamp01(t / 0.3f));
            for (int k = 0; k < 3; k++)
                Circle(c, (34f - 8f * k) * far, IaLit.WithAlpha(0.07f * ground), 40);
            for (int i = 0; i < 9; i++)
            {
                float a = i * MathX.Tau / 9f + 0.2f, len = (30f + 9f * Hash01(i * 7)) * far;
                V2 d = V2.FromAngle(a);
                Line(c + d * 13f, c + d * len, 1.4f, IaPale.WithAlpha(0.5f * ground));
                for (int j = 1; j <= 2; j++)
                    for (int side = -1; side <= 1; side += 2)
                    {
                        V2 o = c + d * (len * (0.45f + 0.25f * j));
                        Line(o, o + V2.FromAngle(a + side * 0.9f) * (len * 0.2f), 1.1f, IaPale.WithAlpha(0.4f * ground));
                    }
            }
            EfUp();
            if (gone >= 0f && gone < 0.5f)
            {
                float u = gone / 0.5f;
                EfWave(c, 20f + Mathf.Max(92f, s.Wide - 20f) * EaseOut3(u), 20f * (1f - u), IaPale.WithAlpha(0.6f * (1f - u)), 40);
            }
            EfEnd();
            if (gone < 0f && t > 0.6f)
                for (int i = 0; i < 7; i++)  // cold coming off it
                {
                    float k = t * 0.9f + i / 7f, u = k - Mathf.Floor(k);
                    int seed = i * 31 + (int)k * 17;
                    V2 o = c + V2.FromAngle(Hash01(seed) * MathX.Tau) * (14f + 16f * u);
                    EfBegin(o, 10f);
                    EfPuff(o, 12f + 14f * Hash01(seed + 1) - 9f * u, 6f + 5f * u, IaPale.WithAlpha(0.15f * Mathf.Sin(MathX.Pi * u)));
                    EfEnd();
                }
            foreach (var b in s.Bits)
            {
                float a = now - b.T0, u = a / b.Life;
                if (u < 0f || u >= 1f)
                    continue;
                Vector3 at = b.P + b.V * (b.Puff ? 0.5f * (1f - Mathf.Exp(-3f * a)) : a);
                V2 over = new V2(at.x, at.y);
                EfBegin(over, at.z);
                if (b.Puff)
                    EfPuff(over, Mathf.Max(6f, at.z), b.Size * (0.7f + 0.9f * u), b.C.WithAlpha(0.28f * (1f - u)));
                else
                {
                    at.z = Mathf.Max(1.5f, at.z - 260f * a * a);
                    EfShard(at, b.Size * (1f - 0.5f * u * u), b.Spin + a * 14f * (at.z > 2f ? 1f : 0f), b.C.WithAlpha(1f - u * u));
                }
                EfEnd();
            }
            for (int i = 0; i < s.Quills.Length; i++)
                IaFlying(s, i, now);
            if (s.Wide > 0f && gone >= 0f)
                for (int i = 0; i < 18; i++)  // mastered: a volley to the edge of what it hurts, however few were left on it
                    IaFly(new Vector3(c.X, c.Y, 26f), i * MathX.Tau / 18f + 0.12f * EfNoise(i * 5), gone, s.Wide * (0.72f + 0.24f * Hash01(i * 3)), 520f, 2f, 17f, 1.25f);
        }

        /// An icicle loosed: straight out, into whoever is there or the floor.
        void IaFlying(IaState s, int i, float now)
        {
            var q = s.Quills[i];
            float a = now - q.Lost;
            if (!q.Shot || q.Lost < 0f || a < 0f || a > 0.75f || q.P.sqrMagnitude < 1f)
                return;
            bool last = s.Over >= 0f && q.Lost >= s.Over;
            float wide = last ? Mathf.Max(1f, s.Wide / 110f) : 1f;
            IaFly(q.P, q.Fly + (last ? 0.3f : 0.55f) * EfNoise(i * 13), a, (last ? 74f + 40f * Hash01(i) : 19f + 9f * Hash01(i)) * wide, last ? 430f * wide : 300f,
                last ? 1f : 13f + 14f * Hash01(i * 3), iaSpines[i].Long * 0.95f, iaSpines[i].Fat);
        }

        void IaFly(Vector3 from, float way, float a, float reach, float fast, float end, float len, float fat)
        {
            float d = Mathf.Min(reach, a * fast), stuck = a * fast > reach ? a - reach / fast : 0f, fade = 1f - IaSs(0.25f, 0.5f, stuck);
            if (fade <= 0f)
                return;
            V2 f = V2.FromAngle(way);
            float z = Mathf.Lerp(from.z, end, d / reach);
            var along = new Vector3(f.X, f.Y, (end - from.z) / reach).normalized;
            var tip = new Vector3(from.x + f.X * d, from.y + f.Y * d, z);
            EfBegin(new V2(tip.x, tip.y), z);
            EfCrystal(tip - along * (len * 0.72f), tip + along * (len * 0.28f), 1.9f * fat, IaIce.WithAlpha(fade), IaPale.WithAlpha(fade), 0.5f, 0.6f);
            EfEnd();
        }

        /// The ring of a cast, a hit or its end, when the ice itself isn't drawn there (Visual effects off; not the 3D view).
        void IaPlain(Effect fx, float f)
        {
            if (fxOn && In3D)
                return;
            float r = fx.Kind == FxKind.IceArmorHit ? 26f : Mathf.Max(40f, fx.Radius);
            Arc(fx.Pos, r * (0.5f + 0.5f * f), 3f, IaIce.WithAlpha(0.8f * (1f - f)), 40);
        }

        /// What the ice can still soak, over the health bar (the rows over a player's head: OverheadStack.cs).
        void DrawIceArmorBar(Player p)
        {
            if (!Game.IceArmorOn(p) || p.IceMax <= 0f)
                return;
            const float w = 40f, h = 4f;
            float share = Mathf.Clamp01(p.IceHp / p.IceMax);
            V2 at = p.Disp + new V2(-w / 2f, OverheadRow(h));
            FillRect(at.X - 1f, at.Y - 1f, w + 2f, h + 2f, new Rgba(0f, 0f, 0f, 0.65f));
            FillRect(at.X, at.Y, w * share, h, IaLit);
            FillRect(at.X, at.Y, w * share, 1f, new Rgba(1f, 1f, 1f, 0.5f));
        }
    }
}
