using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Deployable Turret in the 3D view, around its model (AbDeployTurret, AbilityEngines.cs; the state: DtVis, DeployTurretLook.cs):
    ///   - Its gunner: the Soldier hops onto the step behind the gun as it unfolds and rides round with it, both hands on its grips, their own gun slung
    ///     (DtMans, DtGunnerAt, DtGunnerPose; the figure: DzSoldier, BulldozeMoves.cs; moved there by DrawPlayer).
    ///   - DtDraw (KtTrails, both passes): each round's muzzle star, smoke, tracer at the barrels' height, sparks where it ends and a brass case that
    ///     bounces and lies; the dust of the landing and of the sides falling; smoke off hot barrels, steam as it overheats; the blast.
    ///   - DtWrecks: after the blast its plates and barrels tumble away over the burnt floor, and fade.
    public partial class ArenaApp
    {
        sealed class DtRound { public Vector3 From, To, Way, Port; public float T, Heat; public int Seed; public bool Hit; }
        sealed class DtMark { public V2 At; public float T, Aim; public byte Kind; public int Seed; }  // Kind: 0 landed, 1 its sides down, 2 blew
        readonly List<DtRound> dtRounds = new List<DtRound>();
        readonly List<DtMark> dtMarks = new List<DtMark>();
        readonly Dictionary<int, Vector3> dtMen = new Dictionary<int, Vector3>();  // a player: how far onto the step (0-1), the gun's way
        float dtNow;     // the looks' own clock, s
        int dtSeed;

        const float DtBore = 25f, DtMuzzle = 56f, DtBarrelY = 8f, DtCaseLife = 1.5f, DtWreckLife = 2.6f;
        const float DtStepBack = 45f, DtStepUp = 12f, DtGripX = -33f, DtGripY = 6f, DtGripZ = 33f;  // the step and the grips (Tools/Blender/engines.py)

        bool DtSolid => In3D && fxOn && AbMade("DeployTurret");

        void ClearDeployTurret3D()
        {
            dtRounds.Clear(); dtMarks.Clear(); dtMen.Clear();
        }

        void DtStep3D(float dt)
        {
            dtNow += dt;
            dtRounds.RemoveAll(s => dtNow - s.T > DtCaseLife);
            dtMarks.RemoveAll(m => dtNow - m.T > (m.Kind == 2 ? DtWreckLife : 1.6f));
            foreach (var p in game.Players.Values)
            {
                DtVis on = null;
                foreach (var v in dtVis.Values)
                    if (v.Z.Owner == p.Id && !v.Out && v.Age >= Game.DtLand && !p.Downed)
                        on = v;
                dtMen.TryGetValue(p.Id, out var was);
                float k = Mathf.MoveTowards(was.x, on != null ? 1f : 0f, dt / (on != null ? 0.42f : 0.16f));
                if (k > 0f)
                    dtMen[p.Id] = new Vector3(k, on != null ? on.Aim : was.y, on != null && on.Flash > 0f ? 1f : 0f);
                else
                    dtMen.Remove(p.Id);
            }
        }

        void DtMarkAt(V2 at, byte kind, float aim) => dtMarks.Add(new DtMark { At = at, T = dtNow, Kind = kind, Aim = aim, Seed = (dtSeed += 37) });

        void DtRoundOff(Zone z, DtVis v, int barrel, V2 to, bool hit)
        {
            V2 f = V2.FromAngle(v.Aim), s = f.Orthogonal(), m = z.Pos + f * DtMuzzle + s * (barrel == 0 ? -DtBarrelY : DtBarrelY), port = z.Pos + f * 2f + s * (barrel == 0 ? -13f : 13f);
            Vector3 from = new Vector3(m.X, m.Y, DtBore), end = new Vector3(to.X, to.Y, hit ? 17f : 12f);
            dtRounds.Add(new DtRound { From = from, To = end, Way = (end - from).normalized, Port = new Vector3(port.X, port.Y, DtBore + 1f), T = dtNow, Heat = Mathf.Clamp01(v.Heat), Seed = dtSeed += 37, Hit = hit });
        }

        // --- The gunner ----------------------------------------------------------------------------------------------------------

        readonly KtBody dtPose = new KtBody { Stand = 1f, Legs = 9f };

        /// On the turret's step, or on the way there or back.
        bool DtMans(Player p) => Pv3D && !PwLone && p != null && !p.Downed && dtMen.Count > 0 && dtMen.ContainsKey(p.Id) && AbMade("DeployTurret");

        /// A Soldier whose whole body is this file's while on it.
        bool DtGunner(Player p) => WpReady && p != null && p.Kit == Kit.Soldier && p.Weapon != null && DtMans(p);

        /// How far from its own spot the gunner's figure stands.
        V2 DtGunnerAt(Player p)
        {
            var m = dtMen[p.Id];
            return V2.FromAngle(m.y) * (-DtStepBack * KtSoft(m.x));
        }

        KtBody DtGunnerPose(Player p)
        {
            var m = dtMen[p.Id];
            float u = p.Def.BodyR / 18f * MsHeroU, k = KtSoft(m.x), shake = m.z * 0.35f;
            var v = dtPose.Now;
            System.Array.Clear(v, 0, KtN);
            Vector3 grip = new Vector3((DtGripX + DtStepBack) / u - 1.2f * m.z, DtGripY / u, (DtGripZ - DtStepUp) / u), idle = new Vector3(9f, 10f, 22f), hand = Vector3.Lerp(idle, grip, KtSoft((m.x - 0.45f) / 0.5f));
            v[KtHand] = hand.x; v[KtHand + 1] = hand.y; v[KtHand + 2] = hand.z + shake;
            v[KtLeft] = hand.x; v[KtLeft + 1] = -hand.y; v[KtLeft + 2] = hand.z - shake;
            v[KtUp] = (DtStepUp * k + 16f * 4f * m.x * (1f - m.x)) / u;  // (a hop up onto it)
            v[KtCrouch] = 1.6f * k; v[KtLean] = 9f * k + 1.5f * m.z;
            v[KtFootR] = -2.5f; v[KtFootR + 1] = 6.6f; v[KtFootL] = 2f; v[KtFootL + 1] = -6.2f;
            dtPose.Aim = p.Aim; dtPose.Disp = p.Disp;
            return dtPose;
        }

        // --- What it throws up ---------------------------------------------------------------------------------------------------

        void DtDraw(bool glow)
        {
            if (PwLone || dtRounds.Count + dtMarks.Count + dtVis.Count == 0 || !AbMade("DeployTurret"))
                return;
            foreach (var s in dtRounds)
                DtRoundDraw(s, dtNow - s.T, glow);
            foreach (var v in dtVis.Values)
                DtHeatDraw(v, glow);
            foreach (var m in dtMarks)
                if (m.Kind == 2)
                    DtBlastDraw(m, dtNow - m.T, glow);
                else
                    DtDustDraw(m, dtNow - m.T, glow);
        }

        void DtRoundDraw(DtRound s, float a, bool glow)
        {
            const float flash = 0.06f, speed = 2600f;
            Rgba c = CwAmber.Mix(FkFire, 0.5f * s.Heat);
            float len = (s.To - s.From).magnitude, fly = len / speed;
            if (a < flash)
            {
                float u = a / flash, big = 1f + 0.35f * CwRnd(s.Seed);
                CwLight(s.From + s.Way * 8f, 30f * big, c, 0.5f * (1f - u), glow);
                if (!glow)
                {
                    Vector3 side = new Vector3(-s.Way.y, s.Way.x, 0f).normalized, up = Vector3.forward;
                    float turn = CwRnd(s.Seed + 1) * MathX.Tau, w = 1f - 0.6f * u;
                    EfBegin(Cw2(s.From), DtBore);
                    for (int i = 0; i < 6; i++)  // a star of fire round the muzzle
                    {
                        float g = turn + i * MathX.Tau / 6f;
                        Vector3 d = (s.Way * 0.55f + side * Mathf.Cos(g) + up * Mathf.Sin(g)).normalized;
                        EfStick(s.From, s.From + d * ((9f + 8f * CwRnd(s.Seed + i * 3)) * big), 5f * w, 0.3f, CwWhite, c.WithAlpha(0.15f));
                    }
                    EfStick(s.From - s.Way * 2f, s.From + s.Way * (36f * big), 11f * w, 0.5f, c.Mix(CwWhite, 0.3f).WithAlpha(0.9f), FkFire.WithAlpha(0f));  // and a tongue of it ahead
                    EfStick(s.From - s.Way * 2f, s.From + s.Way * (22f * big), 6f * w, 0.5f, CwWhite, CwWhite.WithAlpha(0.2f));
                    EfEnd();
                }
            }
            if (a < fly + 0.06f)
                CwStreak(t => s.From + s.Way * (t * speed), a, fly, 0.05f, 5.5f + 2f * s.Heat, c, glow, 5);
            float hit = a - fly;
            if (hit >= 0f && hit < 0.24f && s.Hit)
            {
                CwLight(s.To, 20f, c, 0.45f * (1f - hit / 0.1f), glow);
                if (!glow && Juicy)
                    CwSparks(s.To, Mathf.Atan2(-s.Way.y, -s.Way.x), 1.1f, 5, 240f, hit, 0.22f, c, s.Seed, 110f);
            }
            if (glow || !Juicy)
                return;
            if (s.Seed % 3 == 0 && a < 0.5f)  // the smoke of it, drifting off ahead
            {
                float u = a / 0.5f;
                CwPuff(s.From + s.Way * (14f + 34f * KnUp(u)) + new Vector3(0f, 0f, 14f * u), 4f + 10f * u, CwSmoke.Mix(c, 0.35f * (1f - u)).WithAlpha(0.2f * (1f - u)));
            }
            DtCase(s, a);
        }

        /// Its case: thrown out of the breech's side, down, one bounce, and it lies there till it fades.
        void DtCase(DtRound s, float a)
        {
            const float g = 620f;
            V2 w = new V2(s.Way.x, s.Way.y).Normalized(), side = (Cw2(s.Port) - Cw2(s.From)).Dot(w.Orthogonal()) >= 0f ? w.Orthogonal() : w.Orthogonal() * -1f;
            float vz = 120f + 70f * CwRnd(s.Seed + 2), land = (vz + Mathf.Sqrt(vz * vz + 2f * g * s.Port.z)) / g, hop = 0.16f, q = a - land;
            float run = Mathf.Min(a, land) + 0.4f * Mathf.Clamp(q, 0f, 0.3f), z = q < 0f ? s.Port.z + vz * a - 0.5f * g * a * a : q < hop ? 70f * q * (1f - q / hop) : 0f;
            V2 at = Cw2(s.Port) + side * ((70f + 65f * CwRnd(s.Seed + 4)) * run) + w * ((-25f + 50f * EfNoise(s.Seed + 6)) * run);
            float turn = s.Seed + 24f * Mathf.Min(a, land + hop), fade = Mathf.Clamp01((DtCaseLife - a) * 4f);
            Vector3 d = new Vector3(Mathf.Cos(turn), Mathf.Sin(turn * 0.8f), q < hop ? Mathf.Sin(turn * 1.3f) : 0f).normalized * 2.9f, p = new Vector3(at.X, at.Y, Mathf.Max(1.2f, z + 1.2f));
            EfBegin(at, p.z);
            EfStick(p - d, p + d, 2.5f, 2.1f, new Rgba(0.78f, 0.56f, 0.2f, fade), new Rgba(1f, 0.82f, 0.42f, fade));
            EfEnd();
        }

        /// Hot barrels smoke and shine; overheating, it vents steam from its sides and shakes in its own light.
        void DtHeatDraw(DtVis v, bool glow)
        {
            if (v.Age < Game.DtDeploy || v.Z == null)
                return;
            V2 f = V2.FromAngle(v.Aim), s = f.Orthogonal(), c = v.Z.Pos;
            float hot = Mathf.Clamp01((v.Heat - 0.3f) / 0.7f), dying = v.Age >= v.FireEnd ? Mathf.Clamp01((v.Age - v.FireEnd) / Game.DtDying) : -1f;
            for (int b = -1; b <= 1 && hot > 0f; b += 2)
            {
                V2 m = c + f * 50f + s * (b * DtBarrelY), mid = c + f * 30f + s * (b * DtBarrelY);
                CwLight(EfV(m, DtBore), 13f, DtOrange, 0.28f * hot, glow);
                CwLight(EfV(mid, DtBore), 15f, DtOrange, 0.16f * hot, glow);
                for (int i = 0; i < 4 && !glow && Juicy; i++)
                {
                    float u = Mathf.Repeat(dtNow * 1.3f + i / 4f + 0.13f * b, 1f);
                    CwPuff(EfV(m + new V2(4f * EfNoise(i * 7 + b) + 7f * u, 0f), DtBore + 4f + 30f * u), 2.5f + 6f * u, CwSmoke.WithAlpha(0.26f * hot * (1f - u) * Mathf.Min(1f, 5f * u)));
                }
            }
            if (dying < 0f)
                return;
            CwLight(EfV(c, 22f), 46f + 34f * dying, DtOrange.Mix(CwWhite, dying * 0.5f), (0.45f + 0.5f * dying) * (0.8f + 0.2f * Mathf.Sin(dtNow * 60f)), glow);
            for (int i = 0; i < 20 && !glow && Juicy; i++)  // jets of steam, out of each side and up
            {
                float u = Mathf.Repeat(dtNow * 3.2f + i * 0.37f, 1f), side = i % 2 == 0 ? 1f : -1f;
                V2 at = c - f * (4f + 10f * (i % 3)) + s * (side * (12f + 46f * u));
                CwPuff(EfV(at, 24f + 20f * u), 4f + 12f * u, new Rgba(0.95f, 0.95f, 0.97f, 0.62f * (1f - u)));
            }
        }

        /// The crate's landing, and its four sides falling flat.
        void DtDustDraw(DtMark m, float a, bool glow)
        {
            bool land = m.Kind == 0;
            if (glow)
            {
                CwLight(EfV(m.At, 6f), land ? 70f : 50f, DtGlow, (land ? 0.55f : 0.2f) * (1f - a / 0.22f), true);
                return;
            }
            EfBegin(m.At, 6f);
            float u = a / 0.34f;
            if (land)
            {
                float fade = Mathf.Clamp01((1.6f - a) * 1.6f);
                EfDown();
                for (int i = 0; i < 9; i++)  // the floor cracks under it
                {
                    float g = i * MathX.Tau / 9f + 0.5f * EfNoise(m.Seed + i), far = (46f + 30f * CwRnd(m.Seed + i * 3)) * KnUp(a / 0.1f);
                    V2 p = m.At + V2.FromAngle(g) * 20f, q = m.At + V2.FromAngle(g + 0.16f * EfNoise(m.Seed + i * 5)) * (far * 0.7f), e = m.At + V2.FromAngle(g - 0.1f) * far;
                    Line(p, q, 3f, FkInk.WithAlpha(0.75f * fade)); Line(q, e, 1.7f, FkInk.WithAlpha(0.65f * fade));
                }
                EfUp();
                if (u < 1f)
                {
                    EfWave(m.At, 26f + 78f * KnUp(u), 20f * (1f - u) + 2f, DtGold.WithAlpha(0.8f * (1f - u)));
                    EfWave(m.At, 24f + 70f * KnUp(u), 10f * (1f - u) + 2f, CwWhite.WithAlpha(0.8f * (1f - u)));
                }
            }
            int n = land ? 14 : 16;
            float life = land ? 0.8f : 0.55f, w = a / life;
            for (int i = 0; i < n && w < 1f; i++)
            {
                float g = land ? i * MathX.Tau / n + 0.3f * EfNoise(m.Seed + i) : 0f;
                V2 d = land ? V2.FromAngle(g) : V2.FromAngle(i / 4 * MathX.Pi / 2f), at = land ? m.At + d * (26f + 54f * KnUp(w)) : m.At + d * (48f + 16f * KnUp(w)) + d.Orthogonal() * ((i % 4 - 1.5f) * 12f);
                EfPuff(at, 4f + 9f * w, (land ? 7f : 4f) + (land ? 13f : 8f) * w, new Rgba(0.56f, 0.55f, 0.56f, (land ? 0.42f : 0.34f) * (1f - w)));
            }
            EfEnd();
            if (land && Juicy)
                CwSparks(EfV(m.At, 4f), 0f, 3.14f, 22, 330f, a, 0.42f, DtGold, m.Seed, 170f);
        }

        void DtBlastDraw(DtMark m, float a, bool glow)
        {
            FkBoom(new Effect { Pos = m.At, T = a, Radius = Game.DtBlast }, glow);  // (as wide as it hurts)
            Vector3 mid = EfV(m.At, 14f);
            CwRipple(mid, a, Game.DtBlast * 0.9f, CwWhite, glow);
            if (glow)
            {
                CwLight(mid, 40f, DtOrange, 0.35f * (1f - a / 1.4f), true);  // (the floor glows on)
                return;
            }
            if (!Juicy)
                return;
            CwSparks(mid, 0f, 3.14f, 30, 520f, a, 0.6f, DtGold, m.Seed, 260f);
            for (int i = 0; i < 9; i++)  // and smokes
            {
                float u = Mathf.Repeat(a * 0.9f + i / 9f, 1f), k = Mathf.Clamp01((a - 0.25f) * 4f) * Mathf.Clamp01(DtWreckLife - a);
                CwPuff(EfV(m.At + new V2(10f * EfNoise(m.Seed + i) + 12f * u, 8f * EfNoise(m.Seed + i * 3)), 12f + 58f * u), 7f + 15f * u, new Rgba(0.17f, 0.16f, 0.17f, 0.5f * k * (1f - u)));
            }
        }

        /// What is left of it: its sides and barrels, tumbling away over the burnt floor. After the turrets (DrawDeployTurrets).
        void DtWrecks(float t)
        {
            foreach (var m in dtMarks)
            {
                if (m.Kind != 2)
                    continue;
                float a = dtNow - m.T;
                if (MsThingBegin(EngineId(), m.At, 0f, 1f, DtDark, 150f, FormPose(t), Mathf.Clamp01((DtWreckLife - a) * 1.6f)))
                {
                    if (BmAb("DeployTurret"))
                    {
                        for (int i = 0; i < 6; i++)
                        {
                            bool barrel = i >= 4;
                            float g = m.Seed * 0.7f + i * MathX.Tau / 6f + 0.4f * EfNoise(m.Seed + i), vz = 210f + 110f * CwRnd(m.Seed + i * 3), fly = 2f * vz / 520f, u = Mathf.Min(a, fly), far = 16f + (62f + 46f * CwRnd(m.Seed + i * 5)) * u + 10f * Mathf.Clamp01((a - fly) * 4f);
                            float spin = (1f - u / fly) * (7f + 5f * CwRnd(m.Seed + i * 7));  // (flat on the floor as it comes down)
                            var b = BmBone.Along(AbRound(g, far, (barrel ? 4.6f : 1.5f) + Mathf.Max(0f, vz * u - 260f * u * u)), AbRound(g + 0.8f * i, 1f, 0f), Vector3.forward);
                            b = b.Turn(Vector3.zero, spin, spin * 0.4f, spin * 0.3f);
                            bmTint = new Rgba(0.44f, 0.4f, 0.38f);
                            if (barrel)
                            {
                                BmHang("barrel", b);
                                bmHot = DtDark.Mix(DtHeat(1.1f), Mathf.Clamp01(1f - a / 1.6f));
                                BmHang("heat", b);
                                bmHot = default(Rgba);
                            }
                            else
                                BmHang("wall", b.Turn(Vector3.zero, MathX.Pi / 2f));
                        }
                    }
                    MsThingEnd();
                }
            }
        }
    }
}
