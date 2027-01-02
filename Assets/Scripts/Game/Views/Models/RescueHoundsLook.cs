using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Rescue Hounds (the Healer Soldier's fourth ultimate, Core/Abilities/Soldier/RescueHounds.cs), from its mockup (Docs/RescueHounds.md).
    /// The dog is made in Blender (`RescueHound`, Tools/Blender/rescue_hound.py) and posed here from the minion sync alone: Stacks says what it does,
    /// Wind for how long, LinkTo to whom.
    ///   - RhSee, once a frame: each dog's gait, leap, jaws, needle and howl, and what there is to light up (a landing, a bite, a heal, ...).
    ///   - DrawRescueHound (DrawMinion): the figure; the same without the 3D view, a plain marker.
    ///   - RhOver (EnemyLean, Bodies.cs): the enemy it has pinned, turned over onto its back and thrashing.
    ///   - RhAir (CfBossDraw, CardBossMoves.cs): the whistle's waves, the light the pack trails, sparks, heals. Off with Visual effects.
    /// The whistle's own move is in SoldierCasts.cs, its sounds in SoldierAbilitySoundBank.cs.
    public partial class ArenaApp
    {
        sealed class RhDog
        {
            public int Act = -1, Link, Stage;
            public bool Live, Big;
            public V2 At, PreyAt;
            public float T, Face, Z, Phase, Gait, Jaw, Pitch, Nod, Shake, Rear, Needle, Howl, Brace, Wag, Bank, PreyR;
            public readonly List<Vector3> Path = new List<Vector3>();
        }
        struct RhSpark { public int Kind, Seed; public float T0, Turn, Size; public Vector3 At; }
        struct RhPin { public float Over, Way; public bool On; }

        const int RhLands = 0, RhBites = 1, RhHeals = 2, RhJumps = 3, RhStands = 4, RhSkids = 5, RhRips = 6, RhHowls = 7, RhCalls = 8;
        static readonly Rgba RhPale = new Rgba(0.85f, 1f, 0.92f), RhHot = new Rgba(1f, 0.62f, 0.25f);
        readonly Dictionary<int, RhDog> rhDogs = new Dictionary<int, RhDog>();
        readonly Dictionary<int, RhPin> rhPins = new Dictionary<int, RhPin>();
        readonly List<RhSpark> rhSparks = new List<RhSpark>();
        readonly List<Effect> rhCalls = new List<Effect>();
        readonly List<int> rhGone = new List<int>();
        int rhFrame = -1, rhSeed;
        float rhWas;

        static float RhTo(float a, float b, float rate, float dt) => a + (b - a) * (1f - Mathf.Exp(-rate * dt));

        void RhAdd(int kind, Vector3 at, float size = 1f, float turn = 0f, float late = 0f) =>
            rhSparks.Add(new RhSpark { Kind = kind, At = at, T0 = CfNow + late, Size = size, Turn = turn, Seed = rhSeed += 17 });

        /// Once a frame, before anything asks.
        void RhSee()
        {
            if (rhFrame == DrawnFrame || game == null)
                return;
            rhFrame = DrawnFrame;
            float now = CfNow, dt = Mathf.Clamp(now - rhWas, 0f, 0.1f);
            rhWas = now;
            rhSparks.RemoveAll(s => now - s.T0 > 1.4f || now < s.T0 - 0.5f);
            rhCalls.RemoveAll(fx => fx.T > 0.6f);
            foreach (var fx in FxOf(FxKind.Callout))
                if (fx.Kind == FxKind.Callout && fx.T < 0.5f && (AbilityId)(int)fx.Pos2.Y == AbilityId.RescueHounds && !rhCalls.Contains(fx) && game.Players.TryGetValue((int)fx.Pos2.X, out var p))
                {
                    rhCalls.Add(fx);
                    RhAdd(RhCalls, new Vector3(p.Disp.X, p.Disp.Y, 0f), 1f, p.Aim, 0.28f - fx.T);
                }
            foreach (var d in rhDogs.Values)
                d.Live = false;
            foreach (var m in game.Minions.Values)
            {
                if (m.Kind != MinionKind.RescueHound)
                    continue;
                if (!rhDogs.TryGetValue(m.Id, out var d))
                    rhDogs[m.Id] = d = new RhDog { At = m.Disp, Face = m.Aim, Phase = m.Id * 1.3f };
                d.Live = true;
                RhTick(m, d, dt);
            }
            if (rhDogs.Count == 0 && rhPins.Count == 0)
                return;
            rhGone.Clear();
            foreach (var d in rhDogs)
                if (!d.Value.Live)
                    rhGone.Add(d.Key);
            foreach (int id in rhGone)
                rhDogs.Remove(id);
            foreach (var e in game.Enemies.Values)  // who lies on its back, and who gets up again
            {
                bool had = rhPins.TryGetValue(e.Id, out var pin), on = game.HoundsHold(e, out float way);
                if (!had && !on)
                    continue;
                pin.On = on;
                if (on && pin.Over < 0.05f)
                    pin.Way = way;
                pin.Over = Mathf.Clamp01(pin.Over + (on ? dt / 0.14f : -dt / 0.3f));
                if (pin.Over > 0f)
                    rhPins[e.Id] = pin;
                else
                    rhPins.Remove(e.Id);
            }
            rhGone.Clear();
            foreach (int id in rhPins.Keys)
                if (!game.Enemies.ContainsKey(id))
                    rhGone.Add(id);
            foreach (int id in rhGone)
                rhPins.Remove(id);
        }

        void RhTick(Minion m, RhDog d, float dt)
        {
            if (m.Stacks != d.Act || m.LinkTo != d.Link && m.Stacks != Game.HoundRuns)
            {
                if (d.Act == Game.HoundBites && (!game.Enemies.TryGetValue(d.Link, out var was) || was.Hp <= 0f))  // the last rip
                {
                    V2 w = V2.FromAngle(d.Face) * (d.PreyR * 0.6f);
                    RhAdd(RhRips, new Vector3(d.PreyAt.X + w.X, d.PreyAt.Y + w.Y, 16f), d.Big ? 1.8f : 1.1f);
                }
                if (m.Stacks == Game.HoundLeaps)
                    RhAdd(RhJumps, new Vector3(m.Disp.X, m.Disp.Y, 2f));
                d.Act = m.Stacks;
                d.T = m.Wind;
                d.Stage = 0;
            }
            d.Link = m.LinkTo;
            bool helps = d.Act == Game.HoundMends || d.Act == Game.HoundHauls, there = !helps || m.Wind > 0f;
            d.T = !there ? 0f : Mathf.Abs(d.T + dt - m.Wind) > 0.15f ? m.Wind : d.T + dt;
            Player pal = null;
            if (helps)
                game.Players.TryGetValue(m.LinkTo, out pal);
            Enemy prey = null;
            if (d.Act <= Game.HoundBites && game.Enemies.TryGetValue(m.LinkTo, out prey))
            {
                d.PreyAt = prey.Disp;
                d.PreyR = prey.Radius;
                d.Big = Game.HoundsBig(prey);
            }
            V2 went = m.Disp - d.At;
            d.At = m.Disp;
            float fast = dt > 0f ? Mathf.Min(went.Length / dt, 800f) : 0f, turn = MathX.WrapPi(m.Aim - d.Face);
            d.Face = m.Aim;
            float jaw = 0.15f, pitch = 0f, nod = 0f, shake = 0f, rear = 0f, brace = 0f, z = 0f, wag = 0f, t = d.T;
            bool runs = d.Act == Game.HoundRuns || d.Act == Game.HoundLeaves || !there;
            d.Needle = d.Howl = 0f;
            bool big = d.Big;
            V2 way = V2.FromAngle(d.Face);
            switch (d.Act)
            {
                case Game.HoundRuns:
                    jaw = prey != null ? 0.5f * (1f - Mathf.Clamp01(m.Disp.DistanceTo(d.PreyAt) / 200f)) : 0.15f;
                    wag = prey == null && fast < 60f ? 0.6f : 0f;
                    break;
                case Game.HoundLeaps:
                {
                    float u = Mathf.Clamp01(t / Game.RhLeapTime);
                    z = 4f * (big ? 40f : 30f) * u * (1f - u) + (big ? 20f : 12f) * u;
                    pitch = -0.62f * (1f - 1.9f * u);
                    jaw = 1f;
                    brace = -1f;
                    break;
                }
                case Game.HoundBites:  // on its chest: bites, and shakes what it has
                {
                    if (d.Stage == 0)
                    {
                        d.Stage = 1;
                        RhAdd(RhLands, new Vector3(d.PreyAt.X + way.X * 12f, d.PreyAt.Y + way.Y * 12f, 4f), big ? 1.7f : 1.1f, way.Angle);
                        if (game.Me != null && game.Me.Disp.CloserThan(m.Disp, 420f))
                            Shake(big ? 0.1f : 0.06f);
                    }
                    z = RhTo(d.Z, 7f, 18f, dt);
                    rear = CfStep(t, 0f, 0.1f);
                    float beat = Mathf.Repeat(t, Game.RhBiteEvery), bite = CfStep(beat, 0f, 0.07f) * (1f - CfStep(beat, 0.34f, 0.42f));
                    nod = 0.35f + 0.55f * bite;
                    jaw = 1f - 0.85f * bite;
                    shake = bite * CfStep(beat, 0.08f, 0.13f) * Mathf.Sin(t * 46f);
                    int k = (int)((t - 0.06f) / Game.RhBiteEvery + 1f);
                    if (t > 0.06f && k >= d.Stage)
                    {
                        d.Stage = k + 1;
                        RhAdd(RhBites, new Vector3(d.PreyAt.X + way.X * d.PreyR, d.PreyAt.Y + way.Y * d.PreyR, 15f), big ? 1.3f : 1f, m.Id % 2 == 0 ? 0.7f : 2.4f);
                    }
                    break;
                }
                case Game.HoundMends:
                    if (!there)
                        break;
                    if (d.Stage == 0)
                    {
                        d.Stage = 1;
                        RhAdd(RhSkids, new Vector3(m.Disp.X, m.Disp.Y, 2f), 1f, d.Face);
                    }
                    brace = 1f - CfStep(t, 0.1f, 0.3f);
                    d.Needle = CfStep(t, 0.12f, 0.3f) * (1f - CfStep(t, 1.05f, Game.RhMendTime));
                    wag = d.Needle;
                    if (pal != null && (d.Stage == 1 && t > 0.34f || d.Stage == 2 && t > 0.72f))
                        RhAdd(RhHeals, new Vector3(pal.Disp.X, pal.Disp.Y, 0f), d.Stage++ == 1 ? 1f : 0.7f);
                    break;
                case Game.HoundHauls:  // takes them by the collar, backs off with them, then heaves them onto their feet
                    if (!there)
                        break;
                    if (d.Stage == 0)
                    {
                        d.Stage = 1;
                        RhAdd(RhSkids, new Vector3(m.Disp.X, m.Disp.Y, 2f), 1f, d.Face);
                    }
                    if (t < Game.RhRaiseAt)
                    {
                        float tug = Game.HoundTug(t);
                        nod = 0.62f * CfStep(t, 0.05f, 0.25f);
                        jaw = 0.9f * (1f - CfStep(t, 0.22f, 0.3f));
                        d.Phase -= dt * 10f * tug;
                        brace = CfStep(t, 0.3f, 0.45f);
                        shake = 0.25f * tug * Mathf.Sin(t * 17f);
                        break;
                    }
                    if (d.Stage == 1)
                    {
                        d.Stage = 2;
                        if (pal != null)
                            RhAdd(RhStands, new Vector3(pal.Disp.X, pal.Disp.Y, 0f));
                    }
                    nod = Mathf.Lerp(0.6f, -0.5f, CfStep(t, 1.15f, 1.28f)) * (1f - CfStep(t, 1.5f, 1.7f));
                    pitch = -0.3f * CfStep(t, 1.15f, 1.28f) * (1f - CfStep(t, 1.45f, 1.65f));
                    wag = 1f;
                    break;
                case Game.HoundHowls:
                {
                    float late = 0.05f * (m.Id % 6), len = Game.RhHowlAt - Game.RhOffAt;
                    d.Howl = CfStep(t, 0.1f + late, 0.3f + late) * (1f - CfStep(t, len - 0.2f, len));
                    jaw = 0.8f * d.Howl;
                    wag = 1f;
                    if (d.Stage == 0 && t > 0.3f + late)
                    {
                        d.Stage = 1;
                        RhAdd(RhHowls, new Vector3(m.Disp.X + 10f * way.X, m.Disp.Y + 10f * way.Y, 46f));
                    }
                    break;
                }
            }
            if (!runs)
                fast = 0f;
            d.Gait = RhTo(d.Gait, Mathf.Clamp01(fast / 300f), 12f, dt);
            d.Phase += fast * dt / 17f;
            d.Bank = RhTo(d.Bank, runs ? Mathf.Clamp(turn / Mathf.Max(dt, 0.005f) * 0.1f, -0.4f, 0.4f) : 0f, 10f, dt);
            d.Z = z > 0f ? z : RhTo(d.Z, 0f, 20f, dt);
            d.Jaw = RhTo(d.Jaw, jaw, 40f, dt);
            d.Pitch = RhTo(d.Pitch, pitch, 26f, dt);
            d.Nod = RhTo(d.Nod, nod, 30f, dt);
            d.Shake = RhTo(d.Shake, shake, 60f, dt);
            d.Rear = RhTo(d.Rear, rear, 24f, dt);
            d.Brace = RhTo(d.Brace, brace, 16f, dt);
            d.Wag = RhTo(d.Wag, wag, 12f, dt);
            if (dt > 0f && d.Act != Game.HoundWaits)
            {
                d.Path.Add(new Vector3(m.Disp.X, m.Disp.Y, d.Z));
                if (d.Path.Count > 13)
                    d.Path.RemoveAt(0);
            }
        }

        // --- The dog ------------------------------------------------------------------------------------------------------------------

        const float RhUnit = 1.12f;
        static readonly AbGait rhGait = new AbGait { Fore = V3(7.4f, 5.4f, 16.4f), Hind = V3(-9.6f, 4.8f, 17f), ForeA = 7.4f, ForeB = 7.6f, HindA = 7.8f, HindB = 8.2f, Ankle = 2f };

        /// A dog of the pack (DrawMinion).
        void DrawRescueHound(Minion m, float t)
        {
            RhSee();
            if (m.Stacks == Game.HoundWaits || !rhDogs.TryGetValue(m.Id, out var d))
                return;  // (still on its way)
            float alpha = m.Stacks == Game.HoundLeaves ? Mathf.Clamp01(m.T / 0.25f) : Mathf.Clamp01(d.Path.Count / 6f);
            if (MsMinion(m, t, alpha, 1f, d.Z))
                return;
            V2.Axes(m.Aim, out V2 f, out V2 side);
            V2 c = m.Disp - new V2(0f, d.Z);
            Line(c - f * 11f, c + f * 9f, 11f, MsMinionEdge(m).WithAlpha(alpha));
            Line(c - f * 10f, c + f * 8f, 8f, CfWhite.WithAlpha(alpha));
            Circle(c + f * 13f, 5.5f, CfWhite.WithAlpha(alpha), 10);
            Line(c - side * 3f, c + side * 3f, 2f, Game.HoundGreen.WithAlpha(alpha));
            Line(c - f * 3f, c + f * 3f, 2f, Game.HoundGreen.WithAlpha(alpha));
        }

        /// Its model, posed (BmMinion, AbilityBeasts.cs).
        bool BmHound(Minion m, float t)
        {
            if (!rhDogs.TryGetValue(m.Id, out var d) || !BmAb("RescueHound"))
                return false;
            msGloss = 0.6f;
            float run = d.Gait, air = Mathf.Max(0f, -d.Brace), brace = Mathf.Max(0f, d.Brace), ph = d.Phase, sit = d.Howl;
            float bound = run * (1f - air) * Mathf.Sin(ph + 0.6f), still = 1f - run, breath = Mathf.Sin(t * 4f + m.Id) * still;
            var body = BmBone.Root.Turn(V3(-4f, 0f, 16f), d.Pitch + 0.19f * bound - 0.16f * brace + 0.14f * d.Rear - 0.36f * sit, 0.12f * d.Shake, -d.Bank * run,
                V3(-1.5f * brace, 0f, 0.3f * breath + run * (0.6f + 1.6f * Mathf.Cos(ph * 2f)) * (1f - air) - 2.4f * brace - 3.6f * sit));
            BmHang("body", body);
            for (int i = 0; i < 4; i++)
            {
                bool fore = i < 2;
                float s = i % 2 == 0 ? 1f : -1f, p = ph + s * 0.4f + (fore ? 0f : 2.6f), up = Mathf.Max(0f, Mathf.Sin(p)) * run, toes = up * 0.9f;
                Vector3 j = fore ? rhGait.Fore : rhGait.Hind, foot = V3(j.x - Mathf.Cos(p) * 8.4f * run, s * j.y, rhGait.Ankle + up * 5f);
                if (run < 0.05f)
                    foot.x += (i == 0 || i == 3 ? 1f : -1f) * 0.8f;
                if (brace > 0f)
                    foot = Vector3.Lerp(foot, V3(j.x + (fore ? 7f : 5f), s * (j.y + 2.4f), rhGait.Ankle), brace);
                if (sit > 0f && !fore)
                    foot = Vector3.Lerp(foot, V3(j.x + 5f, s * (j.y + 1.6f), rhGait.Ankle), sit);
                if (d.Rear > 0f)
                    foot = Vector3.Lerp(foot, fore ? V3(j.x + 3.5f, s * (j.y + 1.2f), 7.4f) : V3(j.x - 3f, s * (j.y + 4.6f), -3.6f), d.Rear);
                if (air > 0f)
                {
                    foot = Vector3.Lerp(foot, body.At(fore ? V3(j.x + 12f, s * (j.y + 1f), 12.5f) : V3(j.x - 11.5f, s * j.y, 7.5f)), air);
                    toes = Mathf.Lerp(toes, fore ? -0.2f : 1.3f, air);
                }
                Vector3 hip = body.At(V3(j.x, s * j.y, j.z));
                if (fore)
                    AbLeg("foreU", "foreL", "paw", rhGait.ForeA, rhGait.ForeB, hip, foot, V3(-1f, 0f, 0.1f), rhGait.Ankle, toes);
                else
                    AbLeg("hindU", "hindL", "paw", rhGait.HindA, rhGait.HindB, hip, foot, V3(1f, 0f, 0.1f), rhGait.Ankle, toes);
            }
            float look = still * (1f - sit) * (1f - d.Rear) * 0.3f * Mathf.Sin(t * 1.9f + m.Id * 2f);
            var neck = body.Turn(V3(7.5f, 0f, 20f), 0.3f * run * (1f - air) - 0.18f * bound + 0.75f * d.Nod - 0.35f * sit, 0.5f * d.Shake + 0.5f * look, 0f);
            BmHang("neckF", neck);
            var head = neck.Turn(V3(13.5f, 0f, 26f), 0.02f + 0.5f * d.Nod - 0.12f * d.Jaw - 0.25f * run * (1f - air) - 0.5f * sit, 0.55f * d.Shake + 0.5f * look, 0.5f * d.Shake);
            BmHang("head", head, 0.3f);
            BmHang("jaw", head.Turn(V3(14.6f, 0f, 24.6f), 0.06f + 0.62f * d.Jaw), 0.3f);
            float wag = Mathf.Sin(t * 26f + m.Id) * 5f * d.Wag + 2.2f * Mathf.Sin(ph) * run;
            abC[0] = body.At(V3(-13.2f, 0f, 19.4f));
            abC[1] = abC[0] + V3(-4f, 0.3f * wag, 3.2f - 2f * run);
            abC[2] = abC[0] + V3(-7.6f, 0.8f * wag, 8f - 4f * run);
            abC[3] = abC[0] + V3(-9.4f - 3f * run, 1.4f * wag, 13.4f - 6f * run);
            AbAlong("tail", 4, 16f, Vector3.forward);
            if (d.Needle > 0.02f)  // the injector's arm, off its back
            {
                Vector3 from = body.At(V3(0f, 6f, 24f)), tip = V3(18f + 1.4f * Mathf.Sin(t * 30f) * d.Needle, 9.5f, 29f);
                Vector3 mid = Vector3.Lerp(from, tip, 0.45f * d.Needle) + V3(-2f, 3f * d.Needle, 9f * d.Needle), end = Vector3.Lerp(from, tip, d.Needle);
                MsLimb(from, mid, 1.5f, 1.3f, CfIron, 8);
                MsLimb(mid, end, 1.3f, 1.1f, CfSteel, 8);
                MsBlob(mid, Vector3.right, Vector3.up, Vector3.forward, 2f, 2f, 2f, Game.HoundGreen);
                BmHang("needle", BmBone.Along(end, V3(1f, 0f, -0.35f), Vector3.forward), 0.3f);
            }
            return true;
        }

        /// EnemyLean (Bodies.cs): an enemy a dog has pinned lies on its back, thrashing; it gets up again if it's let go.
        bool RhOver(Enemy e)
        {
            RhSee();
            if (PwLone || !rhPins.TryGetValue(e.Id, out var pin))
                return false;
            float over = pin.Over * pin.Over * (3f - 2f * pin.Over), jerk = pin.On && !FxCalm ? Mathf.Sin(CfNow * 39f + e.Id) : 0f;
            float a = 1.47f * over - 0.05f * jerk, c = Mathf.Cos(a), k = Mathf.Sin(a), roll = pin.Way + 0.1f * jerk * over;
            V2 w = V2.FromAngle(roll), from = V2.FromAngle(pin.Way);
            Vector3 along = new Vector3(w.X * c, w.Y * c, -k), across = new Vector3(-w.Y, w.X, 0f);
            M3Lean(along * from.X - across * from.Y, along * from.Y + across * from.X, new Vector3(w.X * k, w.Y * k, c),
                new Vector3(0f, 0f, e.Radius * (0.45f * over + 0.06f * Mathf.Abs(jerk) * over)));
            return true;
        }

        // --- Light and air ------------------------------------------------------------------------------------------------------------

        void RhAir(bool glow)
        {
            RhSee();
            if (rhDogs.Count == 0 && rhSparks.Count == 0)
                return;
            foreach (var m in game.Minions.Values)
                if (m.Kind == MinionKind.RescueHound && m.Stacks != Game.HoundWaits && rhDogs.TryGetValue(m.Id, out var d))
                    RhTrail(m, d, glow);
            foreach (var s in rhSparks)
                RhLight(s, CfNow - s.T0, glow);
        }

        void RhTrail(Minion m, RhDog d, bool glow)
        {
            CfFrame(V2.Zero);
            float fast = d.Gait, t = CfNow;
            var path = d.Path;
            int n = path.Count - 1;
            if (n > 2 && fast > 0.25f)
                for (int j = 0; j < 3; j++)  // light off its packs and eyes, where it has run
                {
                    float off = (j - 1) * 9f, z = j == 1 ? 30f : 20f;
                    CfStroke(u =>
                    {
                        int k = Mathf.Min((int)(u * n), n - 1);
                        Vector3 a = path[k], b = path[k + 1], p = Vector3.Lerp(a, b, u * n - k);
                        V2 v = new V2(b.x - a.x, b.y - a.y).Normalized().Orthogonal() * off;
                        return new Vector3(p.x + v.X, p.y + v.Y, p.z + z);
                    }, j == 1 ? 4.4f : 3f, Game.HoundGreen, 0.6f * fast, glow, 14, 0.35f);
                }
            if (fast > 0.5f && d.Z < 2f && n > 0 && !glow && !FxCalm)
                for (int i = 0; i < 3; i++)  // dust off its feet
                {
                    float u = Mathf.Repeat(t * 3.2f + i / 3f + m.Id * 0.17f, 1f);
                    Vector3 p = path[Mathf.Clamp((int)((1f - u) * n), 0, n)];
                    EfBegin(new V2(p.x, p.y), 5f);
                    EfPuff(new V2(p.x, p.y) + V2.FromAngle(i * 2.4f + m.Id) * 7f, 4f + 8f * u, 4f + 7f * u, CfDust.WithAlpha(0.32f * (1f - u) * fast));
                    EfEnd();
                }
            V2 f = V2.FromAngle(d.Face);
            if (glow)
            {
                CfGlow(new Vector3(m.Disp.X, m.Disp.Y, d.Z + 26f), 17f, Game.HoundGreen, 0.3f, true);
                CfGlow(new Vector3(m.Disp.X + f.X * 23f, m.Disp.Y + f.Y * 23f, d.Z + 31f), 7f, Game.HoundGreen, 0.4f, true);
            }
            if (d.Needle > 0.5f && game.Players.TryGetValue(m.LinkTo, out var q))
                CfGlow(Vector3.Lerp(new Vector3(m.Disp.X, m.Disp.Y, 33f), new Vector3(q.Disp.X, q.Disp.Y, 27f), 0.82f), 11f + 3f * Mathf.Sin(t * 30f), Game.HoundGreen, 0.8f * d.Needle, glow);
        }

        void RhLight(RhSpark q, float a, bool glow)
        {
            if (a < 0f)
                return;
            CfFrame(new V2(q.At.x, q.At.y), q.Turn);
            Vector3 up = new Vector3(0f, 0f, q.At.z);
            Rgba green = Game.HoundGreen;
            switch (q.Kind)
            {
                case RhCalls:  // the whistle
                    for (int i = 0; i < 3; i++)
                        CfWave(Vector3.zero, a - 0.02f - 0.07f * i, 210f + 40f * i, 0.55f, 9f, green, 0.9f, glow);
                    if (a < 0.3f)
                        CfFlash(new Vector3(13f, 0f, 43f), a, 22f, new Vector3(1f, 0f, 0f), RhPale, glow);
                    break;
                case RhLands:
                    CfSlam(Vector3.zero, 46f * q.Size, a, CfDust, q.Seed, glow, q.Size > 1.5f);
                    if (glow)
                        break;
                    CfFlash(up + new Vector3(0f, 0f, 10f), a, 16f * q.Size, new Vector3(1f, 0f, 0f), RhPale, false);
                    CfSparks(up + new Vector3(0f, 0f, 8f), a, 0.5f, 16, 190f, 150f, RhHot, q.Seed);
                    break;
                case RhBites:
                    if (glow)
                        break;
                    CfFlash(up, a, 9f * q.Size, new Vector3(0f, 0.3f, 1f), RhHot, false);
                    for (int j = -1; j <= 1; j++)
                        CfCut(up + new Vector3(0f, 7f * j, 9f + 3f * j), a - 0.015f * (j + 1), 30f * q.Size, q.Turn, 3.4f * q.Size, RhHot, false);
                    CfSparks(up, a, 0.42f, 12, 170f, 170f, RhHot, q.Seed);
                    break;
                case RhHeals:
                    CfPower(Vector3.zero, a, green, RhPale, q.Seed, glow);
                    CfWave(Vector3.zero, a, 74f * q.Size, 0.5f, 16f, green, 1f, glow);
                    RhCrosses(a, q.Seed, 7, glow);
                    break;
                case RhJumps:
                    CfPuff(Vector3.zero, a, 32f, q.Seed, glow);
                    break;
                case RhStands:
                    CfPower(Vector3.zero, a, green, RhPale, q.Seed, glow);
                    CfSlam(Vector3.zero, 84f, a, green, q.Seed, glow, false);
                    CfFlash(new Vector3(0f, 0f, 28f), a, 26f, new Vector3(0f, 0f, 1f), green, glow);
                    RhCrosses(a, q.Seed, 12, glow);
                    break;
                case RhSkids:
                    CfPuff(new Vector3(12f, 0f, 0f), a, 34f, q.Seed, glow);
                    if (!glow)
                        CfSparks(new Vector3(6f, 0f, 2f), a, 0.35f, 14, 210f, 70f, RhHot, q.Seed, 0f, 0.6f);
                    break;
                case RhRips:
                    if (glow)
                        break;
                    CfFlash(up, a, 22f * q.Size, new Vector3(0.3f, 0f, 1f), RhHot, false);
                    for (int j = -1; j <= 1; j++)
                        CfCut(up + new Vector3(0f, 10f * j, 8f + 4f * j), a, 54f * q.Size, 0.5f, 4.4f * q.Size, RhHot, false);
                    CfSparks(up, a, 0.7f, 26, 240f, 230f, RhHot, q.Seed);
                    break;
                case RhHowls:
                    if (glow)
                        break;
                    CfFrame(V2.Zero);
                    EfBegin(new V2(q.At.x, q.At.y), q.At.z);
                    for (int j = 0; j < 3; j++)
                    {
                        float u = (a - 0.14f * j) / 0.6f;
                        if (u > 0f && u < 1f)
                            CfHoop(q.At + new Vector3(0f, 0f, 34f * u), new Vector3(0f, 0f, 1f), 4f + 22f * u, 3f * (1f - u), green.WithAlpha(0.9f * (1f - u)), 24);
                    }
                    EfEnd();
                    break;
            }
        }

        /// Small crosses rising off somebody healed.
        void RhCrosses(float a, int seed, int n, bool glow)
        {
            if (a > 1f)
                return;
            Rgba green = Game.HoundGreen;
            EfAir(30f);
            for (int i = 0; i < n; i++)
            {
                float u = (a - 0.05f * i) / 0.7f;
                if (u <= 0f || u >= 1f)
                    continue;
                float g = i * 2.4f + seed, r = 12f + 10f * CfRnd(seed + i), k = Mathf.Min(1f, u * 6f) * (1f - u * u), z = 4f + 5f * CfRnd(seed + i * 5);
                Vector3 p = CfPut(new Vector3(Mathf.Cos(g) * r, Mathf.Sin(g) * r, 12f + 62f * u));
                if (glow)
                {
                    EfPuff(CfFlat(p), p.z, z * 1.5f, green.WithAlpha(0.4f * k));
                    continue;
                }
                for (int j = 0; j < 2; j++)
                {
                    Vector3 v = MdcFace(j * MathX.Pi * 0.5f) * (z * 0.75f);
                    EfStick(p - v, p + v, z * 0.62f, z * 0.62f, green.WithAlpha(k), green.WithAlpha(k));
                    EfStick(p - v * 0.7f, p + v * 0.7f, z * 0.28f, z * 0.28f, Rgba.White.WithAlpha(k), Rgba.White.WithAlpha(k));
                }
            }
            EfEnd();
        }
    }
}
