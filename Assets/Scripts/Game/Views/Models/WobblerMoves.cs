using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Healer Soldier's Decoy Dummy in the 3D view (rules: Core/DecoyDummy.cs; "Wobbler", Docs/HealerSoldierRework.md).
    ///   - WobClip: crouched, its canister pressed to the floor, then a hop back from it.
    ///   - WobToy: each dummy's own sway, a weight on a spring: a blow tips it over, it swings back up and past, bonking whoever hit it (FxKind.DecoyBonk).
    ///   - WobModel: the blow-up medic on a round weighted foot, tipped. WobDraw: rings drawing enemies in, a "!" over each as they see it, the bonks.
    /// The rest of it (its health bar, the pop, the deflating, its sounds): DecoyDummyLook.cs.
    public partial class ArenaApp
    {
        static readonly KtClip WobClip = new KtClip("h 0 9 12 21,.12 6 14 20,.24 20 6 16,.36 23 3 3,.46 23 3 3,.58 12 13 26,.72 8 20 32,.9 9 12 24,1.06 9 12 21|l 0 11 -10 23,.24 14 -8 18,.36 20 -6 6,.46 20 -6 6,.58 12 -13 26,.72 8 -20 32,.9 11 -11 24,1.06 11 -10 23"
            + "|c 0 2,.2 8,.36 16,.46 16,.58 3,.84 2,.9 8,1.06 2|n 0 4,.2 26,.36 46,.46 46,.58 2,.72 -6,.92 12,1.06 4|u .48 0,.62 10,.76 0|R 0 -7 7 0,.24 -10 8 0,.48 -10 8 0,.62 2 8 5,.8 -7 9 0,1.06 -7 7 0|L 0 7 -7 0,.24 11 -7 0,.48 11 -7 0,.62 6 -8 7,.8 9 -8 0,1.06 7 -7 0").Part(0.12f, 1.06f);
        static readonly Rgba WobFoot = new Rgba(0.3f, 0.78f, 0.44f);

        sealed class WobToy
        {
            public Vector2 Tilt, Way;   // rad along the arena's x and y, and how fast
            public float Hit = 9f, Clock = -9f;
            public readonly HashSet<Effect> Seen = new HashSet<Effect>();
        }
        readonly Dictionary<int, WobToy> wobToys = new Dictionary<int, WobToy>();

        /// DzSoldier: its canister in his right hand.
        void WobHeld(float t, Vector3 r)
        {
            if (t < Game.DecoyFly && BmAb("DecoyDummy"))
                BmHang("canister", new BmBone { O = r + new Vector3(3f, 0f, -1f), X = Vector3.right, Y = Vector3.up, Z = Vector3.forward }, 0f, 1.3f);
        }

        /// How it's swaying now.
        WobToy WobOf(Zone z)
        {
            if (!wobToys.TryGetValue(z.Id, out var b))
            {
                if (wobToys.Count > 24)
                    wobToys.Clear();
                wobToys[z.Id] = b = new WobToy();
            }
            float now = KtClock, dt = Mathf.Clamp(now - b.Clock, 0f, 0.05f);
            if (dt <= 0f)
                return b;
            b.Clock = now;
            b.Hit += dt;
            V2 key = z.Pos + V2.FromAngle(z.Aim);
            foreach (var fx in FxOf(FxKind.DecoyHit))
            {
                if (fx.Pos2.DistanceSq(key) > 1f || !b.Seen.Add(fx))
                    continue;
                V2 d = (z.Pos - fx.Pos).Normalized();
                b.Way += new Vector2(d.X, d.Y) * 4.6f;
                b.Hit = 0f;
            }
            if (b.Seen.Count > 200)
                b.Seen.Clear();
            for (int i = 0; i < 4; i++)  // (a swing of 0.75 s, dying away)
            {
                b.Way += (b.Tilt * -71f - b.Way * 4.6f) * (dt / 4f);
                b.Tilt += b.Way * (dt / 4f);
            }
            b.Tilt = Vector2.ClampMagnitude(b.Tilt, 0.85f);
            return b;
        }

        /// The blow-up medic facing the camera at `face`, on its round foot: `sx` and `sy` how far it's stretched, `sway` its head, `tilt` how it leans.
        void WobModel(float face, float sx, float sy, float sway, Vector2 tilt)
        {
            float p = tilt.magnitude, g = p > 0.001f ? Mathf.Atan2(tilt.y, tilt.x) - face : 0f, cp = Mathf.Cos(p), sp = Mathf.Sin(p);
            Vector3 w = new Vector3(Mathf.Cos(g), Mathf.Sin(g), 0f), ax = new Vector3(-w.y, w.x, 0f);
            var b = new BmBone { X = WobTip(Vector3.right, w, ax, cp, sp), Y = WobTip(Vector3.up, w, ax, cp, sp), Z = WobTip(Vector3.forward, w, ax, cp, sp) };
            b.O = b.Z * 6f + new Vector3(0f, 0f, 4f * (1f - cp));
            AbPut("body", b.O, b.X * sx, b.Y * sx, b.Z * sy + b.Y * (0.06f * sway));
            BmHang("head", b.Turn(new Vector3(0f, 0f, 28f), -0.26f, 0f, -0.16f * sway, new Vector3(0f, sway * 2.6f, 28f * (sy - 1f))), 0.3f, 0.5f + 0.5f * sx);
            MsBlob(b.O + b.Z, b.X, b.Y, b.Z, 19f * sx, 19f * sx, 9f, WobFoot);
            MsHoop2(b.O + b.Z * 4.5f, b.Z, 17.5f * sx, 1.5f, MdcYellow, 22);
        }
        static Vector3 WobTip(Vector3 v, Vector3 w, Vector3 ax, float cp, float sp)
        {
            float a = Vector3.Dot(v, w);
            return ax * Vector3.Dot(v, ax) + w * (a * cp + v.z * sp) + Vector3.forward * (v.z * cp - a * sp);
        }

        void WobDraw(bool glow)
        {
            foreach (var z in game.Zones.Values)
            {
                if (z.Kind != ZoneKind.DecoyDummy || z.T <= 0f)
                    continue;
                float up = Game.DecoyAge(z) - Game.DecoyFly, full = up - Game.DecoyInflate;
                MdcPuff(Mdc3(z.Pos), up, 38f, z.Id, glow);
                if (glow || up < 0f)
                    continue;
                MdcPaper(Mdc3(z.Pos, 24f), up - 0.02f, 40f, 44f, 14, z.Id, 1f, DecoyConfetti);
                WobCall(z, full);
                if (full < 0f || full > 0.75f)
                    continue;
                foreach (var e in game.Enemies.Values)
                {
                    float d = e.Disp.DistanceTo(z.Pos);
                    if (d < Game.DecoyPull && e.SpawnT <= 0f && Game.DecoyFools(e))
                        WobBang(Mdc3(e.Disp, 34f + e.Radius * 1.2f), full - 0.15f * d / Game.DecoyPull);
                }
            }
            foreach (var fx in FxOf(FxKind.DecoyBonk))
            {
                V2 d = (fx.Pos - fx.Pos2).Normalized();
                Vector3 at = Mdc3(fx.Pos - d * (fx.Radius * 0.7f), 32f);
                MdcFlash(at, fx.T, 24f, Mdc3(d), MdcYellow, glow);
                if (!glow)
                    MdcSparks(at, fx.T, 0.35f, 8, 110f, 70f, MdcYellow, MdcSeed(fx.Pos));
            }
            foreach (var fx in FxOf(FxKind.DecoyHit))
                MdcFlash(Mdc3(fx.Pos, 24f), fx.T, 11f, Mdc3((fx.Pos - fx.Pos2).Normalized()), MdcWhite, glow);
        }

        /// Broken rings running in to it over the floor: from as far as it pulls as it goes up, then close round it.
        void WobCall(Zone z, float full)
        {
            if (full < 0f)
                return;
            float r = Mathf.Lerp(Game.DecoyPull, 92f, KtSoft((full - 0.5f) / 0.6f)), a = z.Owner == game.MyId ? 0.6f : 0.4f;
            EfBegin(z.Pos, 3f);
            EfDown();
            for (int i = 0; i < 2; i++)
            {
                float u = Mathf.Repeat(full * 1.1f + i * 0.5f, 1f), q = r * (1f - 0.8f * u);
                for (int k = 0; k < 12; k++)
                    Arc(z.Pos, q, 3f * u + 1f, MdcYellow.WithAlpha(a * Mathf.Sin(u * MathX.Pi)), 5, k * MathX.Tau / 12f + juiceClock * 0.8f, MathX.Tau / 20f);
            }
            EfUp();
            EfEnd();
        }

        /// An enemy has seen it.
        void WobBang(Vector3 c, float a)
        {
            if (a < 0f || a > 0.55f)
                return;
            float s = Mathf.Min(1f, a / 0.06f) * (1f + 0.4f * Mathf.Exp(-a * 14f));
            Rgba col = MdcYellow.WithAlpha(1f - Mathf.Clamp01((a - 0.4f) / 0.15f));
            EfBegin(DzV(c), c.z);
            EfStick(c + new Vector3(0f, 0f, 5f * s), c + new Vector3(0f, 0f, 19f * s), 3f * s, 6f * s, col, col);
            EfBall(DzV(c), c.z, 2.6f * s, col, 8);
            EfEnd();
        }
    }
}
