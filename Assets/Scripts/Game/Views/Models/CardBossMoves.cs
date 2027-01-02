using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Arena
{
    /// The nine ability cards the bosses drop, in the 3D view (Docs/CardAbilityRework.md; who has cast what, and the five plain ones: CardPlainMoves.cs).
    ///   Stun Gun "Taser": barbs on wires, then the switch.             Royal Dive "Queen's Sting": wings, and a great sting under you as you come down.
    ///   Scythe Throw "Dusk and Dawn": a scythe each way round.         Meteor Call "Stone Fists": you punch the floor, and the floor punches back.
    ///   Salute "Encore": five more of you, and then you.               Bone Prison "Ribcage": great ribs close over them, and squeeze.
    ///   Rod Cage "Javelins": rods thrown from your hand, fenced.       Swallow "Maw": a mouth opens in front of you, and spits it all back.
    ///   Totality "Black Sun": you hold it up, and nobody can see you.
    public partial class ArenaApp
    {
        // --- Stun Gun ------------------------------------------------------------------------------------------------------------------

        const float CfLive = 1f;  // s the current runs

        /// The throw of the switch for a barb; null: not yet.
        Effect CfSwitchOf(int owner, int enemy, float barbAge)
        {
            foreach (var fx in CfParts(CardPart.TaserSwitch))
                if (fx.T <= barbAge && Game.CardOwnerOf(fx) == owner && (int)fx.Pos2.X == enemy)
                    return fx;
            return null;
        }

        /// How far the current is from the switch in `p`'s hand, s (-1: wires out, not thrown; -9: no wires).
        float CfSwitched(Player p)
        {
            float best = -9f;
            foreach (var fx in CfParts(CardPart.TaserBarb))
            {
                if (Game.CardOwnerOf(fx) != p.Id)
                    continue;
                var sw = CfSwitchOf(p.Id, (int)fx.Pos2.X, fx.T);
                if (sw == null)
                    return fx.T < 1.5f ? -1f : best;
                best = best < 0f ? sw.T : Mathf.Min(best, sw.T);
            }
            return best;
        }

        /// The taser is out: bolts left in it, or its wires still in somebody.
        bool CfTaserOut(Player p)
        {
            if (!CfLook || p.Downed || p.ParryActive)
                return false;
            if (p.StunShots > 0)
                return true;
            float s = CfSwitched(p);
            return s > -2f && s < CfLive + 0.1f;
        }

        /// The gesture of whoever holds it (CgOf: SharedCasts.cs): the arm out with it; the switch thrown, shaking with the current.
        bool CfTaserBody(Player p, float[] now)
        {
            if (!CfTaserOut(p))
                return false;
            System.Array.Clear(now, 0, KtN);
            CfTaserPose(p, now);
            return true;
        }

        /// The Summoner's (SummonerMoves.cs).
        void CfTaserSummoner(Player p, float[] now)
        {
            if (!CfTaserOut(p))
                return;
            CfTaserPose(p, now);
            now[KtGrip] = 0f;
        }

        static SdMove cfTaserMove;

        /// The Soldier's (SoldierPose3D.cs).
        void CfTaserSoldier(Player p, SdBody b)
        {
            if (PwLone || drawingStatue || !CfTaserOut(p))
                return;
            if (b.Move != cfTaserMove && SdActOf(b) >= 0f && SdActOf(b) < b.Move?.Time - 0.1f)
                return;
            if (cfTaserMove == null)
                cfTaserMove = new SdMove { Keys = new[] { Sk(0f, 0.5f, 0.12f, 3f, 0f, 25f, -5f, 34f, -1f, 0f), Sk(0.6f, 0.5f, 0.12f, 3f, 0f, 25f, -5f, 34f, -1f, 0f), Sk(0.85f, 0f, 0f, 0f, 0f, 12f, -6f, 24f, -1f, 0f) } };
            b.Move = cfTaserMove;
            b.Call = false;
            b.ActAt = KtClock - 0.2f;
        }

        void CfTaserPose(Player p, float[] now)
        {
            float s = CfSwitched(p), kick = Mathf.Exp(-16f * CfShotAge(p)), on = s < 0f ? 0f : CfStep(s, 0f, 0.05f) * (1f - CfStep(s, CfLive - 0.1f, CfLive + 0.08f)), shake = on * Mathf.Sin(CfNow * 70f);
            now[KtLeft] = 25f - 5f * kick - 6f * on;
            now[KtLeft + 1] = -5f + 0.6f * shake;
            now[KtLeft + 2] = 34f + 5f * kick + 3f * on + 0.5f * shake;
            now[KtGrip] = 1f;
            now[KtTwist] = 30f - 6f * kick - 20f * on;
            now[KtLean] = 7f - 6f * kick - 16f * on + 1.2f * shake;
            now[KtCrouch] = 3f + 5f * on;
        }

        readonly Dictionary<int, Vector2> cfTaserShots = new Dictionary<int, Vector2>();  // whose: the bolts it had left, and when one last went

        float CfShotAge(Player p)
        {
            if (!cfTaserShots.TryGetValue(p.Id, out var s) || p.StunShots > s.x)
                s = new Vector2(p.StunShots, -9f);
            else if (p.StunShots < s.x)
                s = new Vector2(p.StunShots, CfNow);
            cfTaserShots[p.Id] = s;
            return Mathf.Max(0f, CfNow - s.y);
        }

        Vector3 CfTaserTip(Player p)
        {
            V2 f = V2.FromAngle(p.Aim);
            return CfHand(p, true) + EfV(f * 26f, 3f);
        }

        void CfTaserGun(Player p)
        {
            if (!CfTaserOut(p) || LaunchHides(p))
                return;
            float kick = Mathf.Exp(-16f * CfShotAge(p)), s = CfSwitched(p), on = s < 0f ? 0f : 1f - CfStep(s, CfLive - 0.1f, CfLive + 0.1f);
            CfFrame(p.Disp, p.Aim);
            CfThing(p.Id, CfOf(CfHand(p, true)), 0f, 0.9f, 30f, () =>
            {
                if (!BmAb("Warden"))
                    return;
                var b = BmBone.Root.Turn(Vector3.zero, -0.5f * kick);
                BmHang("gun", b);
                Rgba c = CfVolt.Mix(Rgba.White, 0.4f * on);
                for (int i = 0; i < 3; i++)
                    MsHoop2(b.At(new Vector3(18f + 5f * i, 0.6f, 1.2f)), b.X, 3.9f, 0.9f + 0.4f * on, c, 12);
                for (int k = -1; k <= 1; k += 2)
                    MsSpike(b.At(new Vector3(31f, k * 2.2f, 1f)), b.At(new Vector3(38f, k * 2.8f, 1f)), 1.1f, CfGold, 6);
            }, CfVolt);
        }

        void CfTaser(bool glow)
        {
            foreach (var p in game.Players.Values)
            {
                if (!CfTaserOut(p))
                    continue;
                float shot = CfShotAge(p);
                Vector3 tip = CfTaserTip(p);
                if (shot < 0.07f)
                {
                    CfFrame(p.Disp, p.Aim);
                    CfMuzzle(CfOf(tip), 0f, 0.9f * (1f - shot / 0.07f), p.Id * 7 + p.StunShots, CfVolt, glow);
                }
                float s = CfSwitched(p), on = s < 0f ? 0f : 1f - CfStep(s, CfLive - 0.1f, CfLive);
                if (on > 0f)
                {
                    CfFrame(p.Disp, p.Aim);
                    CfGlow(CfOf(tip), 15f, CfVolt, 0.8f * on, glow);
                    if (!glow)
                        CfCrackle(CfOf(tip), 9f, on, CfVolt, 3);
                }
            }
            foreach (var fx in CfParts(CardPart.TaserBarb))
            {
                int who = Game.CardOwnerOf(fx), id = (int)fx.Pos2.X;
                if (!game.Players.TryGetValue(who, out var p) || p.Downed)
                    continue;
                bool there = game.Enemies.TryGetValue(id, out var e);
                var sw = CfSwitchOf(who, id, fx.T);
                float s = sw == null ? -1f : sw.T, live = s < 0f ? 0f : CfStep(s, 0f, 0.05f) * (1f - CfStep(s, CfLive - 0.1f, CfLive)), fall = s < 0f ? 0f : Mathf.Clamp01((s - CfLive) / 0.3f);
                if (fall >= 1f || !there && s < 0f)
                    continue;
                V2 at = there ? e.Disp : sw.Pos;
                CfFrame(at, (at - p.Disp).Angle);
                Vector3 b = new Vector3(there ? -0.35f * e.Radius : 0f, 0f, 22f), tip = CfOf(CfTaserTip(p));
                CfFlash(b, fx.T, 13f, Vector3.right, CfVolt, glow);
                CfWire(tip, b - new Vector3(0f, 0f, 18f * fall), 14f * (1f - 0.8f * CfStep(s, -0.01f, 0.06f)) + 22f * fall, live, 20 + id * 9, 1f - fall, glow);
                if (s < 0f)
                    continue;
                CfFlash(b, s, 17f, Vector3.right, CfVolt, glow);
                if (live > 0f)
                {
                    CfGlow(b, 16f, CfVolt, 0.35f * live * (0.75f + 0.25f * Mathf.Sin(CfNow * 50f + id)), glow);
                    if (!glow)
                    {
                        CfCrackle(b, there ? e.Radius + 3f : 15f, live * 0.85f, CfVolt, 40 + id);
                        if (((int)(CfNow * 9f) + id) % 2 == 0)
                            CfZap(b, CfPolar(MathX.Tau * CfRnd(id * 3 + (int)(CfNow * 18f)), 34f, 1f), 2.4f, live, CfVolt, 60 + id, false);
                    }
                }
                if (glow)
                    continue;
                for (int k = 0; k < 3; k++)
                    CfSparks(b, s - 0.33f * k, 0.5f, 10, 110f, 130f, k == 1 ? CfGold : CfVolt, id * 5 + k * 11);
                CfSmoke(new Vector3(0f, 0f, 30f), s - CfLive, id);
            }
        }

        /// A wire with a barb at its end, hanging `sag` low; `live`: the current in it.
        void CfWire(Vector3 a, Vector3 b, float sag, float live, int seed, float k, bool glow)
        {
            System.Func<float, Vector3> way = u => Vector3.Lerp(a, b, u) - new Vector3(0f, 0f, sag * 4f * u * (1f - u));
            if (glow)
            {
                for (int i = 1; i < 8 && live > 0f; i++)
                    CfGlow(way(i / 8f), 9f, CfVolt, 0.35f * live, true);
                return;
            }
            Rgba steel = CfSteel.Mix(Rgba.White, 0.35f).WithAlpha(k);
            EfAir(24f);
            Vector3 was = CfPut(a);
            for (int i = 1; i <= 12; i++)
            {
                Vector3 q = CfPut(way(i / 12f));
                q.z = Mathf.Max(1f, q.z);
                EfStick(was, q, 1.5f, 1.5f, steel, steel);
                was = q;
            }
            CfDisc(CfPut(b), 2.6f, Rgba.White.WithAlpha(k), CfGold.WithAlpha(k), CfGold.WithAlpha(k));
            EfEnd();
            for (int i = 0; i < 4 && live > 0f; i++)
            {
                CfZap(way(i / 4f), way((i + 1) / 4f), 2.7f, live, CfVolt, seed + i, false, 3.4f);
                if (i % 2 == 0)
                    CfGlow(way(Mathf.Repeat(CfNow * 4f + i * 0.3f + seed, 1f)), 6f, CfVolt, 0.9f * live, false);
            }
        }

        // --- Royal Dive ---------------------------------------------------------------------------------------------------------------

        void CfSting(Player p, float a)
        {
            float k = CfSpring(a, CfDive - 0.14f, 14f) * (1f - CfStep(a, Game.RoyalDiveTime + 0.18f, Game.RoyalDiveTime + 0.34f));
            if (k < 0.05f || a > Game.RoyalDiveTime + 0.34f)
                return;
            V2 at = p.Disp;
            foreach (var fx in CfParts(CardPart.DiveHit))  // (stood in the floor where you came down, while you walk off it)
                if (Game.CardOwnerOf(fx) == p.Id)
                    at = fx.Pos;
            CfFrame(at);
            CfThing(400 + p.Id, new Vector3(0f, 0f, CfAloft(p) + 4f), 0f, Mathf.Min(1.1f, k), 90f, () =>
            {
                msGloss = 0.8f;
                Rgba dark = new Rgba(0.2f, 0.12f, 0.06f);
                float[] r = { 6f, 11f, 12.5f, 11.5f, 9.5f, 7f, 4.8f };
                for (int i = 0; i < 6; i++)
                    MsLimb(new Vector3(0f, 0f, 26f - i * 8f), new Vector3(0f, 0f, 18f - i * 8f), r[i], r[i + 1], i % 2 == 0 ? CfHoney : dark, 16);
                MsSpike(new Vector3(0f, 0f, -21f), new Vector3(0f, 0f, -50f), 4.7f, CfPale, 12);
            }, CfPale);
        }

        void CfDiving(CfCast c, Player p, float a, bool glow)
        {
            float land = Game.RoyalDiveTime, high = CfAloft(p), w = CfSpring(a, 0.03f, 13f) * (1f - CfStep(a, land + 0.1f, land + 0.3f));
            CfFrame(c.At, c.Aim);
            CfPuff(Vector3.zero, a - 0.05f, 44f, 3, glow);
            CfWave(Vector3.zero, a - 0.05f, 60f, 0.34f, 14f, CfHoney, 0.8f, glow);
            CfFrame(p.Disp, p.Aim);
            if (w > 0.03f)
                CfWings(new Vector3(-4f, 0f, high + 32f), Mathf.Min(1.1f, w), CfOn(a, CfDive - 0.04f, land + 0.04f) ? 1f : 0f, CfHoney, glow);
            if (glow || a > land || a < CfDive - 0.1f)
                return;
            CfFrame(p.Disp);
            CfMark(Vector3.zero, Game.RoyalDiveRadius, (a - CfDive + 0.1f) / (land - CfDive + 0.1f), CfHoney, false);
            if (a > CfDive)
                for (int i = -2; i <= 2; i++)
                    CfStreak(new Vector3(i * 7f, 0f, high + 120f - 10f * Mathf.Abs(i)), new Vector3(i * 4f, 0f, high + 20f), 9f - 2f * Mathf.Abs(i), CfHoney, 0.8f);
        }

        /// Four wings of light beating behind it: `fold` laid back along the dive.
        void CfWings(Vector3 px, float k, float fold, Rgba col, bool glow)
        {
            Vector3 c = CfPut(px);
            float t = CfNow;
            EfBegin(CfFlat(c), c.z);
            if (glow)
            {
                for (int s = -1; s <= 1; s += 2)
                    EfPuff(CfFlat(c) + new V2(s * 28f * k, 0f), c.z + 10f, 24f * k, col.WithAlpha(0.28f * k));
                EfEnd();
                return;
            }
            Rgba vein = Rgba.White.WithAlpha(0.95f * k), edge = col.WithAlpha(0.9f * k), rib = col.WithAlpha(0.8f * k);
            for (int s = -1; s <= 1; s += 2)
                for (int w = 0; w < 2; w++)
                {
                    float beat = (1f - fold) * 0.3f * Mathf.Sin(t * 42f + w * 0.9f), up = Mathf.Lerp(0.62f - 0.75f * w + beat, 1.3f - 0.25f * w, fold), len = (w == 0 ? 62f : 42f) * k;
                    Vector3 d = MdcFace(s > 0 ? up : MathX.Pi - up), e = MdcFace(s > 0 ? up - MathX.Pi * 0.5f : MathX.Pi * 1.5f - up), lead = c, trail = c;
                    for (int i = 1; i <= 9; i++)
                    {
                        float u = i / 9f, wide = (w == 0 ? 20f : 15f) * k * Mathf.Sin(MathX.Pi * Mathf.Pow(u, 0.75f)) + 0.5f;
                        Vector3 a = c + d * (len * u), b = a + e * wide;
                        EfStick((a + b) * 0.5f, (lead + trail) * 0.5f, wide * 0.62f, wide * 0.6f, col.Mix(Rgba.White, 0.45f).WithAlpha(0.34f * k), col.Mix(Rgba.White, 0.3f).WithAlpha(0.34f * k));
                        EfStick(lead, a, 2.2f * k, 2.2f * k, vein, vein);
                        EfStick(trail, b, 1.1f, 1.1f, edge, edge);
                        if (i % 2 == 0)
                            EfStick(a, b, 0.9f, 0.9f, rib, rib);
                        lead = a;
                        trail = b;
                    }
                }
            EfEnd();
        }

        void CfDiveHit(Effect fx, bool glow)
        {
            float a = fx.T, R = fx.Pos2.X;
            CfFrame(fx.Pos);
            CfSlam(Vector3.zero, R, a, CfHoney, 41, glow);
            CfFlash(new Vector3(0f, 0f, 14f), a, 50f, new Vector3(0f, 0.4f, 0.9f), CfPale, glow);
            if (glow || a > 0.8f)
                return;
            Vector3 c = EfV(fx.Pos, 0f);  // drops thrown out, falling back
            EfAir(30f);
            for (int i = 0; i < 26; i++)
            {
                float g = i * 2.4f + EfNoise(9 + i), sp = 120f * (0.4f + 0.8f * CfRnd(9 + i * 3)), vz = 150f + 120f * CfRnd(9 + i * 5), z = 6f + vz * a - 420f * a * a, w = 2.4f + 2.6f * CfRnd(9 + i * 7);
                if (z < 1f)
                    continue;
                Vector3 q = c + CfPolar(g, 16f + sp * a * 1.5f, z), v = (CfPolar(g, sp * 1.5f) + new Vector3(0f, 0f, vz - 840f * a)).normalized;
                EfStick(q - v * (w * 2.6f), q, 0.4f, w * 1.5f, CfHoney.WithAlpha(0.9f), CfHoney.WithAlpha(0.95f));
                CfDisc(q, w, CfPale, CfHoney, CfHoney);
            }
            EfEnd();
        }

        /// A crown of honey thrown up by something falling in it.
        void CfCrown(Effect fx)
        {
            float a = fx.T, r = 58f;
            if (a > 0.62f)
                return;
            float u = a / 0.62f, up = Mathf.Sin(MathX.Pi * Mathf.Pow(u, 0.55f)), q = r * (0.45f + 0.75f * KnUp(u));
            CfFrame(fx.Pos);
            CfThing(420 + Game.CardOwnerOf(fx), Vector3.zero, 0f, 1f, r * 1.6f, () =>
            {
                msGloss = 1f;
                for (int i = 0; i < 18; i++)
                {
                    float g = i * MathX.Tau / 18f, tall = r * (0.55f + 0.4f * CfRnd(i * 3)) * up, w = 5.4f * (1f - 0.55f * u);
                    Vector3 b = CfPolar(g, q), m = CfPolar(g, q * 1.08f, tall * 0.6f), e = CfPolar(g, q * 1.24f, tall);
                    Rgba c = CfHoney.Mix(CfPale, 0.25f * CfRnd(i));
                    MsLimb(b, m, w * 1.5f, w * 0.9f, c, 7);
                    MsLimb(m, e, w * 0.9f, w * 0.5f, c, 7);
                    MsBlob(e, Vector3.right, Vector3.up, Vector3.forward, w, w, w * 1.15f, CfPale.Mix(CfHoney, 0.4f));
                }
            }, CfHoney);
        }

        /// DrawHoneyPool's, 3D: honey spreading over the floor, its comb showing through.
        void CfPool(Zone z, float t)
        {
            float age = z.Duration - z.T, r = z.Radius * KnUp(Mathf.Clamp01(age / 0.45f)), k = Mathf.Clamp01(age / 0.15f) * Mathf.Clamp01(z.T / 0.5f), hx = 15f;
            if (r < 4f || k < 0.02f)
                return;
            V2 c = z.Pos;
            Rgba deep = new Rgba(0.78f, 0.42f, 0.04f);
            System.Func<float, float, float> rim = (g, q) => q * (1f + 0.055f * Mathf.Sin(g * 5f + 0.8f * t) + 0.04f * Mathf.Sin(g * 9f - 1.1f * t + 1f));
            EfBegin(c, 2f);
            EfDown();
            for (int j = 0; j < 3; j++)
            {
                float q = r * (1f - 0.07f * j);
                Rgba col = j == 0 ? deep.WithAlpha(0.7f * k) : j == 1 ? CfHoney.WithAlpha(0.5f * k) : CfHoney.Mix(CfPale, 0.25f).WithAlpha(0.3f * k);
                for (int i = 0; i < 46; i++)
                {
                    float g0 = i * MathX.Tau / 46f, g1 = (i + 1) * MathX.Tau / 46f;
                    Tri3(c, c + V2.FromAngle(g0) * rim(g0, q), c + V2.FromAngle(g1) * rim(g1, q), col);
                }
            }
            int n = (int)(r / (hx * 1.5f)) + 1;
            for (int iy = -n; iy <= n; iy++)
                for (int ix = -n; ix <= n; ix++)
                {
                    V2 h = c + new V2((ix + 0.5f * (iy & 1)) * hx * 1.732f, iy * hx * 1.5f);
                    float d = (h - c).Length;
                    if (d > r * 0.84f)
                        continue;
                    for (int s = 0; s < 3; s++)
                        Line(h + V2.FromAngle(MathX.Pi / 6f + s * MathX.Pi / 3f) * hx, h + V2.FromAngle(MathX.Pi / 6f + (s + 1) * MathX.Pi / 3f) * hx, 1.6f, deep.WithAlpha(0.5f * k * (1f - d / r)));
                }
            for (int i = 0; i < 9; i++)  // bubbles
            {
                float b = Mathf.Repeat(t * 0.9f + CfRnd(i), 1f);
                Arc(c + V2.FromAngle(i * 2.4f) * (r * (0.25f + 0.6f * CfRnd(i * 7))), 2f + 4f * b, 1.3f, CfPale.WithAlpha(0.9f * k * (1f - b)), 14);
            }
            Arc(c + new V2(-r * 0.04f, -r * 0.03f), r * 0.8f, 2.4f, Rgba.White.WithAlpha(0.22f * k), 44);
            EfUp();
            EfEnd();
        }

        // --- Scythe Throw ---------------------------------------------------------------------------------------------------------------

        /// A thrown scythe as seen: where it's been, and where it went.
        sealed class CfThrown
        {
            public int Side, Owner;
            public float Last;
            public bool Gone;
            public readonly List<Vector3> Was = new List<Vector3>();  // x, y, when
        }
        readonly Dictionary<int, CfThrown> cfThrown = new Dictionary<int, CfThrown>();
        readonly List<int> cfThrownDone = new List<int>();
        int cfThrownFrame = -1;

        static Rgba CfScytheCol(int side) => side == 0 ? CfRose : CfBlue;
        /// Which way round it is now (dusk turns one way, dawn the other).
        static float CfScytheTurn(Minion m, float t) => (t * 19f + m.Id) * (m.Stacks == 0 ? 1f : -1f);

        void CfSeeThrown()
        {
            if (cfThrownFrame == DrawnFrame)
                return;
            cfThrownFrame = DrawnFrame;
            float now = CfNow;
            foreach (var m in game.Minions.Values)
            {
                if (m.Kind != MinionKind.ThrownScythe)
                    continue;
                if (!cfThrown.TryGetValue(m.Id, out var s))
                    cfThrown[m.Id] = s = new CfThrown { Side = m.Stacks, Owner = m.Owner };
                s.Last = now;
                s.Was.Add(new Vector3(m.Disp.X, m.Disp.Y, now));
            }
            cfThrownDone.Clear();
            foreach (var kv in cfThrown)
            {
                kv.Value.Gone = !game.Minions.ContainsKey(kv.Key);
                kv.Value.Was.RemoveAll(w => now - w.z > 0.34f || now < w.z);
                if (now - kv.Value.Last > 0.5f || now < kv.Value.Last)
                    cfThrownDone.Add(kv.Key);
            }
            foreach (int id in cfThrownDone)
                cfThrown.Remove(id);
        }

        void CfScythes(bool glow)
        {
            CfSeeThrown();
            float now = CfNow;
            foreach (var kv in cfThrown)
            {
                var s = kv.Value;
                Rgba c = CfScytheCol(s.Side);
                int n = s.Was.Count;
                if (n > 1)
                {
                    CfFrame(V2.Zero);
                    CfStroke(u =>
                    {
                        float q = u * (n - 1);
                        int i = Mathf.Min(n - 2, (int)q);
                        Vector3 w = Vector3.Lerp(s.Was[i], s.Was[i + 1], q - i);
                        return new Vector3(w.x, w.y, 20f);
                    }, 15f, c, glow ? 0.4f : 0.75f, glow);
                }
                if (s.Gone)  // caught
                {
                    if (!game.Players.TryGetValue(s.Owner, out var p))
                        continue;
                    CfFrame(p.Disp, p.Aim);
                    CfFlash(CfOf(CfHand(p, s.Side == 1)), now - s.Last, 18f, new Vector3(0f, 0f, 1f), c, glow);
                    if (!glow)
                        CfSparks(CfOf(CfHand(p, s.Side == 1)), now - s.Last, 0.35f, 8, 110f, 90f, c, kv.Key);
                    continue;
                }
                if (!game.Minions.TryGetValue(kv.Key, out var m))
                    continue;
                float turn = CfScytheTurn(m, now), way = s.Side == 0 ? 1f : -1f;
                CfFrame(m.Disp);
                CfStroke(u => CfPolar(turn - way * 2.6f * (1f - u), 33f, 24f), 12f, c, glow ? 0.4f : 0.95f, glow);
                CfStroke(u => CfPolar(turn + MathX.Pi - way * 1.6f * (1f - u), 22f, 22f), 7f, c, glow ? 0.25f : 0.6f, glow, 14);
                CfGlow(new Vector3(0f, 0f, 22f), 24f, c, 0.25f, glow);
                foreach (var e in game.Enemies.Values)  // cut as it goes by
                {
                    if (e.Flash <= 0f || e.Disp.DistanceTo(m.Disp) > Game.ThrowReach + e.Radius + 14f)
                        continue;
                    CfFrame(e.Disp);
                    CfCut(new Vector3(0f, 0f, 22f), 0.05f, 66f, turn, 6.5f, c, glow);
                    if (!glow)
                        CfSparks(new Vector3(0f, 0f, 22f), 0.1f, 0.4f, 9, 130f, 90f, c, e.Id + (int)(now * 20f));
                }
            }
        }

        // --- Meteor Call ----------------------------------------------------------------------------------------------------------------

        static KtClip cfFists, cfFistsAll;

        static string CfNum(float x) => x.ToString("0.###", CultureInfo.InvariantCulture);

        /// The punches, one for each fist of the floor's: reared up, driven down as it comes.
        static string CfFistWords(int n, float next)
        {
            StringBuilder l = new StringBuilder("l 0 11 -10 26"), lean = new StringBuilder("n 0 0"), down = new StringBuilder("c 0 0"), turn = new StringBuilder("w 0 0"), up = new StringBuilder("u 0 0");
            float hit = 0f, back = Mathf.Min(0.26f, next * 0.55f);
            for (int i = 0; i < n; i++)
            {
                hit = Game.MeteorFirstFall + next * i;
                float rear = hit - (i == 0 ? 0.24f : back), mid = hit - 0.09f;
                string a = CfNum(rear), m = CfNum(mid), h = CfNum(hit), s = CfNum(hit + 0.1f);
                l.Append("," + a + " -3 -15 56," + m + " 2 -14 62," + h + " 18 -6 3," + s + " 17 -6 4");
                lean.Append("," + a + " -16," + m + " -18," + h + " 46," + s + " 42");
                down.Append("," + a + " 0," + m + " -1," + h + " 15," + s + " 14");
                turn.Append("," + a + " -24," + m + " -26," + h + " 24," + s + " 20");
                up.Append("," + a + " 2," + m + " 5," + h + " 0");
            }
            string end = CfNum(hit + 0.42f), rest = CfNum(hit + 0.2f);
            return l + "|g 0 0,.1 1," + rest + " 1," + end + " 0|" + lean + "," + end + " 0|" + down + "," + end + " 0|" + turn + "," + end + " 0|" + up + "," + end + " 0";
        }

        void CfFistMark(Zone z, bool glow)
        {
            float k = Mathf.Clamp01(1f - z.T / Mathf.Max(0.01f, z.Duration)), near = CfStep(z.T, 0.35f, 0f);
            CfFrame(z.Pos);
            CfMark(Vector3.zero, z.Radius, k, CfLava, glow);
            CfGlow(new Vector3(0f, 0f, 6f), 14f + 24f * near, CfLava, 0.2f + 0.4f * near, glow);
            if (!glow && near > 0f)  // the floor heaving
                CfSparks(new Vector3(0f, 0f, 3f), Mathf.Repeat(CfNow, 0.24f), 0.3f, 6, 60f, 90f, CfLava, z.Id + (int)(CfNow / 0.24f) * 7);
        }

        void CfFistLands(Zone z, bool glow)
        {
            float a = z.Duration - z.T, R = Game.MeteorCallR;
            if (a > 1.3f)
                return;
            CfFrame(z.Pos);
            CfSlam(Vector3.zero, R * 1.1f, a, CfLava, 50 + z.Id, glow);
            CfFlash(new Vector3(0f, 0f, 10f), a, 46f, new Vector3(0f, 0.3f, 0.9f), CfLava, glow);
            if (!glow)
            {
                CfSparks(new Vector3(0f, 0f, 6f), a, 0.7f, 22, 170f, 190f, CfLava, z.Id * 9);
                CfPuff(Vector3.zero, a, 64f, z.Id, false);
            }
            if (!game.Players.TryGetValue(z.Owner, out var p) || a > 0.5f || CfAge(p, AbilityId.MeteorCall) < 0f)
                return;
            CfFrame(p.Disp, p.Aim);  // where you struck it
            Vector3 me = new Vector3(15f, -4f, 0f);
            CfSlam(me, 32f, a, CfLava, 80 + z.Id, glow, false);
            if (!glow)
                CfSparks(me, a, 0.4f, 10, 110f, 110f, CfLava, z.Id * 5);
        }

        /// MsCaveIn's: a fist of stone punched up out of the floor; its cracks glow as it's worn, and it sinks back when its time is up.
        bool CfFist(Zone z)
        {
            if (!CfLook || !AbMade("RockGlove"))
                return false;
            float a = z.Duration - z.T, hp = Mathf.Clamp01(z.GuardFrac), up = Mathf.Min(1.1f, CfSpring(a, -0.02f, 15f)) * Mathf.Clamp01(z.T / 0.3f), hot = Mathf.Max(Mathf.Exp(-a * 1.3f), Mathf.Max(0.75f * (1f - hp), z.T < 0.9f ? 0.5f + 0.5f * Mathf.Sin(CfNow * 30f) : 0f));
            CfFrame(z.Pos);
            CfThing(1000 + z.Id, Vector3.zero, 0.5f * Mathf.Sin(z.Id * 1.7f), z.Radius / 20f, 74f, () =>
            {
                if (!BmAb("RockGlove"))
                    return;
                bmHot = CfLava.WithAlpha(0.8f * hot);
                BmHang("fist", BmBone.Along(new Vector3(0f, 0f, 31f - 66f * (1f - up)), new Vector3(0.16f, 0f, 1f), new Vector3(1f, 0f, -0.16f)));
                bmHot = default(Rgba);
                for (int i = 0; i < 9; i++)
                {
                    float g = i * MathX.Tau / 9f;
                    BmHang("shard", BmBone.Root.Turn(Vector3.zero, g, g * 2f, 0f, CfPolar(g, 24f + 5f * CfRnd(i * 3), 1f)), 0f, (0.5f + 0.35f * CfRnd(i)) * Mathf.Clamp01(up));
                }
            }, z.T < 0.6f ? CfPale : CfLava.Mix(CfPale, 0.4f));
            return true;
        }

        // --- Salute ----------------------------------------------------------------------------------------------------------------------

        static readonly float[] CfRound = { MathX.Pi + 0.62f, MathX.Pi - 0.62f, MathX.Pi + 2.2f, MathX.Pi - 2.2f, MathX.Pi + 1.35f };  // where its doubles stand round the mark, from the way you face
        const float CfStand = 78f, CfThrough = 0.11f;

        /// Whoever `fx` marks, where it is now.
        V2 CfMarked(Effect fx) => fx.Pos2.X > 0f && game.Enemies.TryGetValue((int)fx.Pos2.X, out var e) ? e.Disp : fx.Pos;

        static V2 CfDoubleAt(V2 mark, float aim, int i, float a)
        {
            float strike = Game.SaluteStrike(i);
            return mark + V2.FromAngle(aim + CfRound[i]) * Mathf.Lerp(CfStand, -CfStand, CfStep(a, strike - 0.03f, strike + CfThrough - 0.03f));
        }

        /// Under a player (WorldRenderer.cs, with its dash's copies): five more of them, in violet, each through the mark in turn.
        void CfDoubles(Player p, float t)
        {
            if (!CfLook || p.Downed || cfCasts.Count == 0)
                return;
            var c = CfLast(p.Id, AbilityId.Salute);
            if (c == null || CfNow - c.T0 > 1f)
                return;
            foreach (var fx in CfParts(CardPart.SaluteMark))
            {
                if (Game.CardOwnerOf(fx) != p.Id || fx.T > 0.9f)
                    continue;
                V2 keepAt = p.Disp, mark = CfMarked(fx);
                float keepAim = p.Aim;
                for (int i = 0; i < Game.SaluteDoubles; i++)
                {
                    float after = fx.T - Game.SaluteStrike(i) - CfThrough, k = CfStep(fx.T, -0.05f, 0.05f) * (1f - CfStep(after, 0.12f, 0.36f));
                    if (k < 0.04f)
                        continue;
                    p.Disp = CfDoubleAt(mark, c.Aim, i, fx.T);
                    p.Aim = c.Aim + CfRound[i] + MathX.Pi;
                    msGhost = 20 + i;
                    DrawPlayerModel(p, p.Def.BodyR, t, CfViolet.WithAlpha(0.75f * k));
                }
                msGhost = 0;
                p.Disp = keepAt;
                p.Aim = keepAim;
            }
        }

        void CfEncore(Effect fx, bool glow)
        {
            var owner = game.Players.TryGetValue(Game.CardOwnerOf(fx), out var p) ? CfLast(p.Id, AbilityId.Salute) : null;
            if (owner == null)
                return;
            float t = fx.T, last = Game.SaluteWind + 0.24f;
            V2 mark = CfMarked(fx);
            CfFrame(mark, owner.Aim);
            Vector3 c = new Vector3(0f, 0f, 24f);
            for (int i = 0; i < Game.SaluteDoubles; i++)
            {
                float a = t - Game.SaluteStrike(i) + 0.03f, f = 1f - a / 0.32f;
                CfFlash(CfPolar(CfRound[i], CfStand, 20f), t, 18f, new Vector3(0f, 0f, 1f), CfViolet, glow);
                if (a < 0f)
                    continue;
                if (!glow && f > 0f)
                    CfStreak(CfPolar(CfRound[i], CfStand, 24f), CfPolar(CfRound[i], Mathf.Lerp(CfStand, -CfStand - 26f, CfStep(a, 0f, CfThrough)), 24f), 11f * f, CfViolet, f);
                CfCut(c, a - 0.05f, 120f, 0.5f + i * 1.9f, 8f, i % 2 == 0 ? CfLilac : CfViolet, glow);
                if (!glow)
                    CfSparks(c, a - 0.05f, 0.4f, 10, 150f, 110f, CfLilac, i * 9, CfRound[i] + MathX.Pi, 0.9f);
            }
            float b = t - Game.SaluteWind;
            if (b < 0f)
                return;
            if (!glow && b < 0.55f)  // and then you
            {
                float f = 1f - Mathf.Clamp01((b - 0.2f) / 0.35f);
                Vector3 from = CfOf(owner.At, 24f), to = b < 0.26f ? CfOf(p.Disp, 24f) : CfOf(owner.At, 24f) + (CfOf(p.Disp, 24f) - CfOf(owner.At, 24f));
                CfStreak(from, to, 18f * f, CfLilac, f);
                CfStreak(Vector3.Lerp(from, to, 0.15f), to, 7f * f, Rgba.White, f);
            }
            b = t - last;
            CfFlash(c, b, 50f, Vector3.right, CfViolet, glow);
            for (int i = 0; i < 6; i++)
                CfCut(c, b, 160f, i * MathX.Pi / 6f + 0.2f, 8f, i % 2 == 0 ? Rgba.White : CfViolet, glow);
            CfWave(Vector3.zero, b, 84f, 0.4f, 20f, CfViolet, 1f, glow);
            if (!glow)
                CfSparks(c, b, 0.6f, 26, 190f, 150f, CfLilac, 3);
        }

        // --- Bone Prison -------------------------------------------------------------------------------------------------------------------

        const int CfRibs = 11;
        static float CfRibAngle(Zone z, int i) => z.Aim + Game.BoneGapHalf + (MathX.Tau - 2f * Game.BoneGapHalf) * (i + 0.15f) / (CfRibs - 0.7f);

        /// How hard it squeezes just now (1: this moment).
        static float CfSqueeze(Zone z)
        {
            float a = z.Duration - z.T - Game.BoneRise;
            return a < 0f ? 0f : Mathf.Exp(-7f * MathX.Fmod(a, Game.BoneEvery));
        }

        /// DrawBonePrisonZone's, 3D: great ribs out of the floor all round, closing over, but for the gap facing you.
        void CfRibcage(Zone z)
        {
            float a = z.Duration - z.T, sink = CfStep(z.T, 0f, 0.35f), squeeze = CfSqueeze(z);
            CfFrame(z.Pos);
            CfShade(Vector3.zero, z.Radius * CfStep(a, 0.1f, Game.BoneRise), new Rgba(0f, 0.12f, 0.09f), 0.3f * sink);
            for (int i = 0; i < CfRibs; i++)
            {
                float g = CfRibAngle(z, i), up = Mathf.Min(1.1f, CfSpring(a, 0.06f + 0.014f * ((i * 5) % CfRibs), 10f)) * sink, shut = CfStep(a, Game.BoneRise - 0.2f, Game.BoneRise), lean = -0.5f + 0.86f * shut * shut + 0.12f * squeeze;
                if (up < 0.02f)
                    continue;
                bool flip = (i & 1) == 1;
                float hot = a < Game.BoneRise ? 0.2f : 0.35f + 0.65f * squeeze;
                CfThing(2000 + z.Id * 16 + i, CfPolar(g, z.Radius * (1f - 0.04f * shut)), g + MathX.Pi, 2.3f, 46f, () =>
                {
                    if (!BmAb("PrisonRib"))
                        return;
                    BmHang("mound", BmBone.Root, 0f, 0.6f + 0.4f * Mathf.Min(1f, up));
                    var b = BmBone.Root.Turn(Vector3.zero, lean);
                    b.O = new Vector3(0f, 0f, -34f * (1f - up));
                    BmHang("rib", flip ? b.Mirror() : b);
                    bmHot = CfSoul;
                    BmHang("tip", BmBone.Root.Turn(Vector3.zero, 0f, 0f, 0f, b.At(new Vector3(15.4f, flip ? -5f : 5f, 38.4f))), 0.5f, 0.35f + 0.75f * hot);
                    bmHot = default(Rgba);
                }, CfBone.Mix(CfSoul, 0.35f));
            }
        }

        void CfRibLight(Zone z, bool glow)
        {
            float a = z.Duration - z.T, R = z.Radius, shut = a - Game.BoneRise;
            CfFrame(z.Pos);
            if (a < 0.16f)
                CfMark(Vector3.zero, R, a / 0.16f, CfSoul, glow);
            CfSlam(Vector3.zero, R, a - 0.06f, CfSoul, 71, glow);
            for (int i = 0; i < CfRibs && !glow; i++)
                CfPuff(CfPolar(CfRibAngle(z, i), R), a - 0.06f - 0.014f * ((i * 5) % CfRibs), 26f, i, false);
            if (shut < 0f)
                return;
            int n = (int)(shut / Game.BoneEvery);
            float s = shut - n * Game.BoneEvery;
            bool first = n == 0;
            CfWave(Vector3.zero, s, -R, 0.3f, 15f, CfSoul, 1f, glow);
            CfFlash(new Vector3(0f, 0f, first ? 70f : 24f), s, first ? 50f : 26f, new Vector3(0f, 0.5f, 0.9f), CfSoul, glow);
            if (!glow)
                CfSparks(new Vector3(0f, 0f, first ? 76f : 30f), s, 0.45f, first ? 20 : 12, 130f, 90f, first ? CfBone : CfSoul, z.Id + n * 7);
            float k = Mathf.Clamp01(z.T / 0.4f);
            for (int i = 0; i < 8; i++)  // lost souls going up out of it
            {
                float u = Mathf.Repeat(CfNow * 0.8f + CfRnd(i * 3), 1f), al = Mathf.Sin(u * MathX.Pi) * k;
                Vector3 p = CfPolar(i * 2.4f, 66f * (0.4f + 0.6f * CfRnd(i)), 10f + 80f * u);
                if (glow)
                    CfGlow(p, 7f, CfSoul, 0.4f * al, true);
                else
                    CfStreak(p - new Vector3(4f * Mathf.Sin(u * 9f + i), 0f, 17f), p, 5f, CfSoul, 0.7f * al);
            }
        }

        // --- Rod Cage ------------------------------------------------------------------------------------------------------------------------

        const float CfFly = 0.17f;    // s a rod is in the air
        const float CfRodTop = 47f;

        /// From whose hand, where (the cast's, not wherever it has gone since).
        Vector3 CfThrownFrom(Zone z)
        {
            if (!game.Players.TryGetValue(z.Owner, out var p))
                return EfV(z.Pos, 200f);
            var c = CfLast(p.Id, AbilityId.RodCage);
            V2 at = c != null ? c.At : p.Disp;
            return EfV(at + V2.FromAngle(p.Aim) * 14f, 42f);
        }

        Vector3 CfRodAt(Zone z, float a)
        {
            float u = Mathf.Clamp01(a / CfFly);
            return Vector3.Lerp(CfThrownFrom(z), EfV(z.Pos, 2f), u) + new Vector3(0f, 0f, 26f * 4f * u * (1f - u));
        }

        /// DrawStormRod's, 3D: the rod, thrown, then standing and shivering where it stuck.
        void CfRod(Zone z)
        {
            float a = z.Duration - z.T, in_ = a - CfFly, t = CfNow, sink = 1f - Mathf.Clamp01(z.T / 0.3f);
            Vector3 at, up;
            if (in_ < 0f)
            {
                Vector3 d = (CfRodAt(z, a + 0.01f) - CfRodAt(z, Mathf.Max(0f, a - 0.01f))).normalized;
                at = CfRodAt(z, a) - d * 20f;
                up = -d;
            }
            else
            {
                at = EfV(z.Pos, 0f) - new Vector3(0f, 0f, 54f * sink);
                up = new Vector3(0.22f * Mathf.Exp(-in_ * 7f) * Mathf.Sin(in_ * 46f), 0f, 1f);
            }
            CfFrame(V2.Zero);
            CfThing(4000 + z.Id, at, 0f, 1.2f, 52f, () =>
            {
                if (!BmAb("StormRod"))
                    return;
                Vector3 n = up.normalized;
                var b = BmBone.Along(Vector3.zero, Vector3.Cross(Mathf.Abs(n.y) > 0.9f ? Vector3.right : Vector3.up, n), n);
                BmHang("body", b);
                var orb = b;
                orb.O = b.At(new Vector3(0f, 0f, 37.4f));
                BmHang("orb", orb, 0f, 1f + 0.16f * Mathf.Sin(t * 19f));
            }, CfVolt);
        }

        void CfRodLight(Zone z, bool glow)
        {
            float a = z.Duration - z.T, h = a - CfFly, fade = Mathf.Clamp01(z.T / 0.4f);
            CfFrame(V2.Zero);
            if (h < 0f)
            {
                if (!glow)
                {
                    CfStreak(CfRodAt(z, a - 0.07f), CfRodAt(z, a), 14f, CfVolt, 0.8f);
                    CfStreak(CfRodAt(z, a - 0.04f), CfRodAt(z, a), 6f, Rgba.White, 0.8f);
                }
                CfFrame(z.Pos);
                CfMark(Vector3.zero, 26f, a / CfFly, CfVolt, glow);
                return;
            }
            CfFrame(z.Pos);
            Vector3 top = new Vector3(0f, 0f, CfRodTop);
            CfSlam(Vector3.zero, 56f, h, CfVolt, 90 + z.Id, glow);
            CfFlash(top, h, 30f, new Vector3(0f, 0.4f, 0.9f), CfVolt, glow);
            if (h < 0.18f)
            {
                float f = 1f - h / 0.18f;
                CfZap(new Vector3(-20f, 0f, 250f), top, (glow ? 3f : 4.5f) * f, (glow ? 0.6f : 1f) * f, CfVolt, 110 + z.Id, glow, 9f);
            }
            CfGlow(top, 13f, CfVolt, 0.5f * fade, glow);
            if (!glow && CfRnd(z.Id + (int)(CfNow * 14f)) > 0.45f)
                CfCrackle(top, 10f, 0.9f * fade * (z.T < 1.5f ? 0.5f + 0.5f * Mathf.Sin(CfNow * 30f) : 1f), CfVolt, z.Id);
            float pulse = Mathf.Exp(-6f * MathX.Fmod(Mathf.Max(0f, h), Game.FenceEvery));
            Zone second = null;
            foreach (var o in game.Zones.Values)  // its fences to the rods planted after it
            {
                if (o.Id <= z.Id || !Game.RodsLinked(z, o))
                    continue;
                float oa = o.Duration - o.T - CfFly, on = Mathf.Clamp01(oa / 0.08f) * fade * Mathf.Clamp01(o.T / 0.4f);
                if (oa < 0f)
                    continue;
                CfFrame(V2.Zero);
                CfFence(EfV(z.Pos, 0f), EfV(o.Pos, 0f), 44f, on * (0.7f + 0.3f * pulse), 130 + z.Id * 11 + o.Id, glow);
                if (second != null && Game.RodsLinked(second, o) && !glow)  // all three: the ground between them lit
                {
                    EfBegin((z.Pos + o.Pos + second.Pos) / 3f, 2f);
                    EfDown();
                    Tri3(z.Pos, o.Pos, second.Pos, CfVolt.WithAlpha((0.07f + 0.13f * pulse) * on));
                    EfUp();
                    EfEnd();
                }
                second = o;
            }
        }

        /// Lightning strung between two rods.
        void CfFence(Vector3 a, Vector3 b, float high, float k, int seed, bool glow)
        {
            Vector3 mid = Vector3.Lerp(a, b, 0.5f);
            if (glow)
            {
                for (int i = 1; i < 6; i++)
                    CfGlow(Vector3.Lerp(a, b, i / 6f) + new Vector3(0f, 0f, high * 0.5f), 8f, CfVolt, 0.16f * k, true);
                return;
            }
            for (int r = 0; r < 3; r++)
            {
                Vector3 up = new Vector3(0f, 0f, high * (r + 0.35f) / 3f);
                Rgba c = r % 2 == 0 ? CfVolt : CfViolet;
                CfZap(a + up, mid + up, r == 2 ? 2.4f : 1.5f, k * (r % 2 == 0 ? 1f : 0.75f), c, seed + r * 2, false, 4f);
                CfZap(mid + up, b + up, r == 2 ? 2.4f : 1.5f, k * (r % 2 == 0 ? 1f : 0.75f), c, seed + r * 2 + 1, false, 4f);
            }
        }

        /// Salute's gold line (Salute.cs): CfEncore draws its own.
        bool CfSaluteStreak(Effect fx) => CfLook && fx.Radius == 9f && SameRgb(fx.Color, new Rgba(1f, 0.84f, 0.42f));

        /// The Rod Cage's bolt out of the sky (RodCage.cs PlantRod): it's thrown by hand now, so it isn't drawn.
        bool CfRodBolt(Effect fx) => CfLook && fx.Radius == 5f && fx.Pos2.X == fx.Pos.X && Mathf.Abs(fx.Pos2.Y - fx.Pos.Y - 300f) < 1f;

        // --- Swallow ---------------------------------------------------------------------------------------------------------------------------

        const float CfSpitDone = 0.3f;
        static readonly Vector3 CfMouth = new Vector3(28f, 0f, 31f);

        void CfMaw(Player p, float a)
        {
            float shut = Game.InhaleCardTime, k = Mathf.Min(1.1f, CfSpring(a, 0.02f, 13f)) * (1f - CfStep(a, shut + 0.14f, shut + CfSpitDone));
            if (k < 0.04f || a > shut + CfSpitDone)
                return;
            float gape = a < shut ? 1f - CfStep(a, shut - 0.09f, shut - 0.02f) : CfStep(a, shut, shut + 0.05f), t = CfNow, back = a > shut ? 7f * Mathf.Exp(-9f * (a - shut)) : 0f, full = CfStep(a, 0.1f, shut);
            CfFrame(p.Disp, p.Aim);
            CfThing(5000 + p.Id, CfMouth - new Vector3(back, 0f, 0f), 0f, 1.35f * k * (1f + 0.1f * full * (a < shut ? 1f : 0f)), 46f, () =>
            {
                if (!BmAb("Devourer"))
                    return;
                float open = 0.45f + 0.55f * gape;
                var b = BmBone.Root.Turn(Vector3.zero, 0.05f * Mathf.Sin(t * 13f), 0f, 0.06f * Mathf.Sin(t * 9f));
                BmHang("maw", b, 0f, 0.92f + 0.08f * open);
                bmHot = CfBile;
                BmHang("throat", b);
                bmHot = default(Rgba);
                for (int i = 0; i < 3; i++)
                    BmHang("teeth" + i, b.Turn(Vector3.zero, 0f, 0f, (i % 2 == 0 ? 5f : -6f) * t), 0.2f, open * (1f + 0.05f * Mathf.Sin(t * 21f + i)));
                for (int i = 0; i < 6; i++)
                {
                    float g = i * MathX.Tau / 6f;
                    Vector3 o = new Vector3(0f, Mathf.Cos(g), Mathf.Sin(g));
                    MsSpike(o * 19f - Vector3.right * 5f, o * (27f + 2f * Mathf.Sin(t * 9f + i)) - Vector3.right * 15f, 3f, new Rgba(0.34f, 0.16f, 0.24f), 7);
                }
            }, CfBile);
        }

        void CfGulp(Player p, float a, bool glow)
        {
            float shut = Game.InhaleCardTime, k = CfStep(a, 0.04f, 0.2f) * (1f - CfStep(a, shut - 0.1f, shut - 0.02f));
            if (a > shut + 0.5f)
                return;
            CfFrame(p.Disp, p.Aim);
            if (!glow && k > 0.03f)
                for (int i = 0; i < 30; i++)  // the air drawn in
                {
                    float u = Mathf.Repeat(CfNow * 2.1f + CfRnd(i * 3), 1f), g = (CfRnd(i * 5) - 0.5f) * 2f * Game.InhaleCardHalf;
                    System.Func<float, Vector3> at = w =>
                    {
                        float d = (Game.InhaleCardReach - 20f) * (1f - w * w);
                        return CfMouth + new Vector3(Mathf.Cos(g) * d, Mathf.Sin(g) * d * (0.95f - 0.25f * w) + 12f * (1f - w) * Mathf.Sin(7f * w + i), (CfRnd(i * 7) - 0.4f) * 30f * (1f - w));
                    };
                    CfStreak(at(Mathf.Max(0f, u - 0.16f)), at(u), 4.4f, i % 3 == 0 ? CfBile : Rgba.White, 0.6f * k * Mathf.Sin(u * MathX.Pi));
                }
            CfGlow(CfMouth, 20f, CfBile, (0.15f + 0.45f * CfStep(a, 0.1f, shut)) * (1f - CfStep(a, shut, shut + 0.2f)), glow);
            CfFlash(CfMouth + new Vector3(4f, 0f, 0f), a - shut, 38f, Vector3.right, CfBile, glow);
            if (!glow)
                CfSparks(CfMouth, a - shut, 0.45f, 16, 190f, 90f, CfBile, p.Id, 0f, 0.6f, 3.4f);
        }

        void CfBileTrail(Minion m, bool glow)
        {
            float w = m.Def.Radius * m.Scale;
            CfFrame(m.Disp, m.Aim);
            CfStroke(u => new Vector3(-62f * (1f - u), 3f * Mathf.Sin(u * 9f - CfNow * 30f), 20f), w * 1.5f, CfBile, glow ? 0.35f : 0.8f, glow, 14);
            CfGlow(new Vector3(0f, 0f, 20f), w * 2f, CfBile, 0.35f, glow);
        }

        static readonly Rgba CfBileBoom = new Rgba(0.78f, 0.88f, 0.35f);
        bool CfIsBile(Effect fx) => fx.Kind == FxKind.Boom && SameRgb(fx.Color, CfBileBoom) && Mathf.Abs(fx.Radius - Game.BileBurstR) < 1f;

        void CfSplash(Effect fx, bool glow)
        {
            float a = fx.T, r = fx.Radius, al = 1f - Mathf.Clamp01((a - 0.15f) / 0.25f);
            CfFrame(fx.Pos);
            CfSlam(Vector3.zero, r, a, CfBile, 97, glow);
            CfFlash(new Vector3(0f, 0f, 18f), a, 56f, new Vector3(0f, 0.4f, 0.9f), CfBile, glow);
            if (glow)
                return;
            CfSparks(new Vector3(0f, 0f, 10f), a, 0.4f, 30, 230f, 210f, CfBile, 5, 0f, MathX.Pi, 4f);
            EfBegin(fx.Pos, 2f);
            EfDown();
            for (int i = 0; i < 15; i++)
            {
                float d = r * (i == 0 ? 0f : 0.3f + 0.6f * CfRnd(i * 3)) * KnUp(Mathf.Min(1f, a / 0.16f)), s = (i == 0 ? 30f : 5f + 11f * CfRnd(i * 5)) * Mathf.Min(1f, a / 0.1f);
                V2 at = fx.Pos + V2.FromAngle(i * 2.4f) * d;
                Circle(at, s, CfBile.Mix(CfInk, 0.35f).WithAlpha(0.8f * al), 20);
                Circle(at - new V2(s * 0.2f, s * 0.2f), s * 0.6f, CfBile.WithAlpha(0.7f * al), 16);
            }
            EfUp();
            EfEnd();
        }

        // --- Totality -----------------------------------------------------------------------------------------------------------------------------

        readonly HashSet<int> cfDark = new HashSet<int>();  // whose dark is out: their shots burn crimson
        const float CfSunUp = 0.4f;                         // s: held up, and the light goes

        void CfBlackSun(Zone z, bool glow)
        {
            if (!game.Players.TryGetValue(z.Owner, out var p) || p.Downed)
                return;
            float a = z.Duration - z.T, off = Mathf.Clamp01(z.T / 0.4f), k = Mathf.Min(1.08f, CfSpring(a, CfSunUp - 0.1f, 8f)) * off, t = CfNow;
            CfFrame(p.Disp, 0f);
            if (!glow)
            {
                CfShade(Vector3.zero, z.Radius * KnUp(Mathf.Clamp01((a - CfSunUp + 0.1f) / 0.5f)), CfNight, 0.44f * off);
                if (a > CfSunUp)
                {
                    EfBegin(p.Disp, 2f);
                    EfDown();
                    Arc(p.Disp, z.Radius, 2f, CfCrimson.WithAlpha(0.35f * off), 64);
                    IndClock(p.Disp, 30f, 2f, CfPale.WithAlpha(0.6f * off), Mathf.Clamp01(z.T / Mathf.Max(0.01f, z.Duration)), 32);
                    EfUp();
                    EfEnd();
                }
            }
            Vector3 hand = new Vector3(4f, 0f, 62f), sun = new Vector3(0f, -10f, 104f + 3f * Mathf.Sin(t * 1.7f)), at = Vector3.Lerp(hand, sun, CfStep(a, 0.18f, CfSunUp + 0.16f));
            CfSunDisc(at, 4f + 19f * CfStep(a, 0.1f, CfSunUp) * Mathf.Max(0.2f, k), t, CfStep(a, 0.04f, 0.16f) * off, glow);
            CfWave(Vector3.zero, a - CfSunUp, 300f, 0.6f, 34f, CfCrimson, 0.8f, glow);
            CfFlash(at, a - CfSunUp, 52f, new Vector3(0f, 0.5f, 0.8f), CfCrimson, glow);
            float on = CfStep(a, CfSunUp, CfSunUp + 0.3f) * off;
            EfBegin(p.Disp, 20f);
            if (glow)
                EfPuff(p.Disp, 20f, 20f, CfCrimson.WithAlpha(0.22f * on));
            else
                for (int i = 0; i < 16; i++)  // night standing off them like smoke
                {
                    float u = Mathf.Repeat(t * 1.3f + CfRnd(i * 3), 1f);
                    Vector3 q = EfV(p.Disp, 0f) + CfPolar(i * 2.4f, 12f + 5f * u, 6f + 50f * u);
                    EfStick(q, q + new Vector3(-5f * u, 0f, 15f), 4.4f * (1f - u), 0.4f, (i % 4 == 0 ? CfCrimson : CfNight).WithAlpha(0.75f * on * Mathf.Sin(u * MathX.Pi)), CfNight.WithAlpha(0f));
                }
            EfEnd();
            if (glow || a > CfSunUp + 2.2f)
                return;
            foreach (var e in game.Enemies.Values)  // they've lost you
                if (e.Hp > 0f && e.Disp.DistanceTo(p.Disp) < z.Radius)
                    CfAsk(e.Disp, 36f + 1.4f * e.Radius, a - CfSunUp - 0.2f - 0.05f * (e.Id % 7), 1.5f);
        }

        void CfSunDisc(Vector3 px, float r, float t, float k, bool glow)
        {
            if (r < 1f || k < 0.03f)
                return;
            Vector3 p = CfPut(px);
            EfBegin(CfFlat(p), p.z);
            if (glow)
            {
                for (int i = 0; i < 14; i++)
                {
                    Vector3 q = p + MdcFace(i * MathX.Tau / 14f) * (r * 1.5f);
                    EfPuff(CfFlat(q), q.z, r * 0.52f, (i % 2 == 0 ? CfCrimson : CfLava).WithAlpha(0.3f * k));
                }
                EfEnd();
                return;
            }
            for (int j = 0; j < 2; j++)
                for (int i = 0; i < 20; i++)
                {
                    float g = i * MathX.Tau / 20f + (j == 0 ? 0.35f : -0.25f) * t + 0.16f * j, l = r * (1.3f + (j == 0 ? 0.75f : 0.35f) * CfRnd(i * 3 + j) + 0.14f * Mathf.Sin(t * 9f + i * 2f));
                    EfStick(p + MdcFace(g) * (r * 0.95f), p + MdcFace(g + 0.24f) * l, r * 0.26f, 0.3f, (j == 0 ? CfCrimson : CfLava).WithAlpha(0.8f * k), CfCrimson.WithAlpha(0f));
                }
            CfDisc(p, r * 1.15f, CfPale.WithAlpha(k), CfPale.WithAlpha(k), CfLava.WithAlpha(k));
            CfDisc(p, r * 1.03f, CfNight, CfNight, CfNight);
            Vector3 bead = p + MdcFace(0.8f) * (r * 1.07f);
            EfBall(CfFlat(bead), bead.z, r * 0.1f * (1f + 0.3f * Mathf.Sin(t * 7f)), Rgba.White.WithAlpha(k), 10);
            EfEnd();
        }

        static readonly float[] CfAskAt = { -4.6f, 4.5f, -3.6f, 8.2f, 0f, 9.8f, 3.8f, 8.4f, 4.6f, 5f, 2.6f, 1.8f, 0.2f, -0.6f, 0f, -3.6f };

        /// Somebody who has lost it: a question mark.
        void CfAsk(V2 at, float high, float a, float life)
        {
            if (a < 0f || a > life)
                return;
            float s = Mathf.Min(1.1f, 1f - Mathf.Exp(-a * 14f) * Mathf.Cos(a * 26f)), al = 1f - Mathf.Clamp01((a - life + 0.2f) / 0.2f);
            Vector3 c = EfV(at, high + 2f * Mathf.Sin(a * 6f)), R = MdcFace(0f), U = MdcFace(MathX.Pi * 0.5f);
            EfBegin(at, c.z);
            for (int pass = 0; pass < 2; pass++)
            {
                Rgba col = pass == 0 ? CfInk.WithAlpha(0.8f * al) : CfGold.WithAlpha(al);
                float w = (pass == 0 ? 6.4f : 3.6f) * s;
                for (int i = 0; i + 3 < CfAskAt.Length; i += 2)
                    EfStick(c + (R * CfAskAt[i] + U * CfAskAt[i + 1]) * s, c + (R * CfAskAt[i + 2] + U * CfAskAt[i + 3]) * s, w, w, col, col);
                Vector3 dot = c - U * (8f * s);
                EfBall(CfFlat(dot), dot.z, w * 0.62f, col, 9);
            }
            EfEnd();
        }

        // --- All of them ---------------------------------------------------------------------------------------------------------------------------

        void CfBossCast(CfCast c, Player p, float a, bool glow)
        {
            switch (c.Id)
            {
                case AbilityId.RoyalDive:
                    if (a < Game.RoyalDiveTime + 0.4f)
                        CfDiving(c, p, a, glow);
                    break;
                case AbilityId.Swallow: CfGulp(p, a, glow); break;
            }
        }

        void CfBossDraw(bool glow)
        {
            RhAir(glow);  // Rescue Hounds (RescueHoundsLook.cs)
            CfTaser(glow);
            foreach (var fx in CfParts(CardPart.DiveHit))
                CfDiveHit(fx, glow);
            foreach (var fx in CfParts(CardPart.SaluteMark))
                CfEncore(fx, glow);
            CfScythes(glow);
            cfDark.Clear();
            foreach (var z in game.Zones.Values)
                switch (z.Kind)
                {
                    case ZoneKind.MeteorCall: CfFistMark(z, glow); break;
                    case ZoneKind.CaveInPillar: CfFistLands(z, glow); break;
                    case ZoneKind.BonePrison: CfRibLight(z, glow); break;
                    case ZoneKind.LightningRod: CfRodLight(z, glow); break;
                    case ZoneKind.Totality: cfDark.Add(z.Owner); CfBlackSun(z, glow); break;
                }
            foreach (var m in game.Minions.Values)
                if (m.Kind == MinionKind.BileBall)
                    CfBileTrail(m, glow);
            foreach (var fx in FxOf(FxKind.Boom))
                if (CfIsBile(fx))
                    CfSplash(fx, glow);
        }

        /// WorldRenderer.cs, over the arena's contents: what's solid, and in the air or in a hand.
        void CfThings()
        {
            if (!CfLook)
                return;
            CfSee();
            foreach (var p in game.Players.Values)
                CfTaserGun(p);
            foreach (var c in cfCasts)
            {
                if (c.Id != AbilityId.RoyalDive && c.Id != AbilityId.Swallow || !game.Players.TryGetValue(c.Who, out var p) || p.Downed)
                    continue;
                if (c.Id == AbilityId.RoyalDive)
                    CfSting(p, CfNow - c.T0);
                else
                    CfMaw(p, CfNow - c.T0);
            }
            foreach (var fx in CfParts(CardPart.DiveHit))
                CfCrown(fx);
        }

        // --- Heard and felt ---------------------------------------------------------------------------------------------------------------------------

        void CfBossSounds(CfCast c, float a, V2 at)
        {
            switch (c.Id)
            {
                case AbilityId.Salute:
                    for (int i = 0; i < Game.SaluteDoubles; i++)
                        CfSound(c.Key, i, a - Game.SaluteStrike(i), Sfx.SwingLight, c.Who, at);
                    break;
                case AbilityId.RodCage: CfSound(c.Key, 0, a - CfFly, Sfx.RodStrike, c.Who, at); break;
                case AbilityId.Swallow: CfSound(c.Key, 0, a - Game.InhaleCardTime + 0.06f, Sfx.SwallowGulp, c.Who, at); break;
            }
        }

        void CfBossSounds()
        {
            foreach (var z in game.Zones.Values)
                if (z.Kind == ZoneKind.BonePrison)
                    CfSound(z.Id + 7000000, 0, z.Duration - z.T - Game.BoneRise, Sfx.PhalanxBoneBreak, z.Owner, z.Pos);
            foreach (var fx in CfParts(CardPart.TaserSwitch))
                if (fx.Pos2.Y > 0f)
                    CfSound(CfKeyOf(fx), 0, fx.T, Sfx.StaticCrackle, Game.CardOwnerOf(fx), fx.Pos);
        }

        /// Your own casts, as they land.
        void CfBossFeel(CfCast c, float a)
        {
            switch (c.Id)
            {
                case AbilityId.Salute:
                    for (int i = 0; i < Game.SaluteDoubles; i++)
                        CfBlow(c.Key, i, a - Game.SaluteStrike(i), 0f, 3f);
                    CfBlow(c.Key, 7, a - Game.SaluteWind - 0.24f, 0.09f, 11f);
                    break;
                case AbilityId.MeteorCall:
                    foreach (var z in game.Zones.Values)
                        if (z.Kind == ZoneKind.CaveInPillar && z.Owner == c.Who)
                            CfBlow(z.Id + 7000000, 0, z.Duration - z.T, 0.05f, 9f);
                    break;
                case AbilityId.BonePrison:
                    foreach (var z in game.Zones.Values)
                        if (z.Kind == ZoneKind.BonePrison && z.Owner == c.Who)
                            CfBlow(z.Id + 7000000, 0, z.Duration - z.T - Game.BoneRise, 0.06f, 9f);
                    break;
                case AbilityId.RodCage: CfBlow(c.Key, 0, a - CfFly, 0f, 6f); break;
                case AbilityId.Swallow: CfBlow(c.Key, 0, a - Game.InhaleCardTime, 0.03f, 6f); break;
                case AbilityId.Totality: CfBlow(c.Key, 0, a - CfSunUp, 0.06f, 8f); break;
            }
        }

        void CfBossFeel(Effect fx)
        {
            var part = Game.CardPartOf(fx);
            if (part == CardPart.Blink)
                CfBlow(CfKeyOf(fx), 0, fx.T - CfBolt, 0.03f, 8f);
            else if (part == CardPart.DiveHit)
                CfBlow(CfKeyOf(fx), 0, fx.T, 0.09f, 13f);
            else if (part == CardPart.TaserSwitch && fx.Pos2.Y > 0f)
                CfBlow(CfKeyOf(fx), 0, fx.T, 0.07f, 8f);
        }
    }
}
