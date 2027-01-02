using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Movement feel: what moving looks like, on this screen only (nothing sent, the game untouched). From each player's
    /// drawn position every frame (TickMoveFeel, from UpdateJuice, so Visual effects off turns it all off):
    ///   stretch  the body stretches along where it's heading (up to FeelStretchWalk at walking speed, FeelStretchDash in a
    ///            dash) and leans FeelLeanPx ahead of its footprint; stopping or landing a dash squashes it, and a spring
    ///            lets it wobble back (FeelSpringK, FeelSpringDamp). Applied to the model's vertices in Px (WorldRenderer.cs).
    ///   dust     a puff off each foot as it lands (Footsteps.cs), a burst behind a dash as it starts,
    ///            and a skid puff when you turn hard at speed.
    ///   ghosts   a dash leaves FeelGhostMax fading copies of the model behind it (DrawMoveGhosts).
    ///   camera   your own dash kicks the camera lean (CameraLean.cs) FeelCamKick ahead, and it eases back.
    /// A dash is any burst over FeelDashSpeed (the Dodge, the Soldier's Dash, a Leap...), so teammates' dashes show too.
    /// Reduced effects keeps the dust and ghosts but leaves the body and the camera still.
    public partial class ArenaApp
    {
        const float FeelStretchWalk = 0.14f, FeelStretchDash = 0.32f, FeelSquashStop = -3.2f, FeelSquashLand = -4.6f;
        const float FeelSpringK = 520f, FeelSpringDamp = 19f, FeelLeanPx = 3.5f, FeelWalkRef = 280f;
        const float FeelDashSpeed = 620f, FeelJump = 120f, FeelGhostGap = 0.03f, FeelGhostLife = 0.24f, FeelCamKick = 9f;
        const int FeelGhostMax = 5;

        struct FeelGhost { public V2 Pos; public float T; public float Aim; }
        class FeelState
        {
            public V2 Last, Dir = new V2(1f, 0f);
            public bool Seen, Dashing, Spirit;
            public float Speed, S, SV, SkidCd, GhostCd, Raw;
            public V2 RawDir;
            public readonly FeelGhost[] Ghosts = new FeelGhost[FeelGhostMax];
            public int GhostN;
            public float DashAt = -9f, DodgeAt = -9f, BlinkAt = -9f;  // the 3D view's dodge moves (DodgeLook.cs)
            public V2 DodgeWay;
            public int Dodges = -1;
        }
        readonly Dictionary<int, FeelState> feel = new Dictionary<int, FeelState>();

        // The body transform Px applies while a model is drawn (DrawPlayer): about BodyC, scaled by BodyAlong along BodyAx and
        // BodyAcross across it, then moved by BodyOff.
        bool bodyXfOn;
        V2 bodyC, bodyAx, bodyOff;
        float bodyAlong = 1f, bodyAcross = 1f;

        float feelAnimT = -1f;  // game.AnimT when speeds were last measured

        void ClearMoveFeel()
        {
            feel.Clear();
            feelAnimT = -1f;
        }

        /// The game time since this was last asked (0 on a frame no game step ran), or -1 for no measure (a new game, a long
        /// hold). Positions move only in the game's fixed 60 Hz steps, so a speed is the distance over this, not over the
        /// frame's dt: at a higher frame rate a step frame would read several times your speed and the next one 0, and a
        /// sprint would flicker over FeelDashSpeed (the camera kicked and the body squashed again and again).
        static float GameStepDt(float animT, ref float last)
        {
            float d = last < 0f ? -1f : animT - last;
            last = animT;
            return d < 0f || d > 0.25f ? -1f : d;
        }

        /// Each frame from UpdateJuice (dt already 0 while paused or held).
        void TickMoveFeel(float dt)
        {
            if (dt <= 0f)
                return;
            var me = game.Me;
            float stepDt = GameStepDt(game.AnimT, ref feelAnimT);
            foreach (var p in game.Players.Values)
            {
                FeelState s;
                if (!feel.TryGetValue(p.Id, out s))
                    feel[p.Id] = s = new FeelState();
                V2 d = p.Disp - s.Last;
                bool spirit = Game.SacSpirit(p), jump = !s.Seen || d.Length > FeelJump || stepDt < 0f || spirit != s.Spirit;  // a wrap round the edge, a blink, a respawn or Sacrificial Ritual's way back: not movement
                s.Spirit = spirit;
                s.Last = p.Disp;
                s.Seen = true;
                if (jump || p.Downed || BoltHides(p))  // (ball lightning has no feet: LivingBoltLook.cs)
                    s.Raw = 0f;
                else if (stepDt > 0f)
                    s.Raw = d.Length / stepDt;  // (no step this frame: the last speed holds)
                if (stepDt != 0f)
                    s.RawDir = s.Raw > 1f ? d / d.Length : V2.Zero;
                float raw = s.Raw;
                V2 rawDir = s.RawDir;
                bool dashing = raw > FeelDashSpeed && !RpMoving(p);
                float before = s.Speed;
                s.Speed += (raw - s.Speed) * (1f - Mathf.Exp(-dt * (dashing ? 40f : 18f)));  // (smooths the snapshots' uneven steps)
                s.SkidCd -= dt;
                s.GhostCd -= dt;

                // Turning hard at speed: a skid puff where your feet were.
                if (!dashing && raw > 150f && before > 150f && rawDir.Dot(s.Dir) < -0.2f && s.SkidCd <= 0f && !Floats(p))
                {
                    s.SkidCd = 0.18f;
                    FeelDust(p, s.Dir, 3, 7f, 70f, 0.4f);
                }
                if (raw > 30f)
                    s.Dir += (rawDir - s.Dir) * Mathf.Min(1f, dt * (dashing ? 40f : 14f));
                if (s.Dir.LengthSq < 0.0001f)
                    s.Dir = rawDir.IsZero ? new V2(1f, 0f) : rawDir;
                s.Dir = s.Dir.Normalized();

                bool dashStarts = dashing && !s.Dashing;

                // A dash: a burst of dust as it starts, copies left behind, a squash as it lands, your camera kicked ahead.
                if (dashStarts)
                {
                    FeelDust(p, rawDir, 6, 8f, 130f, 0.45f);
                    s.GhostCd = 0f;
                    if (p == me && camLean && !FxCalm)
                        lean += LeanTurn(rawDir * FeelCamKick);
                }
                else if (!dashing && s.Dashing)
                    s.SV += FeelSquashLand;
                s.Dashing = dashing;
                SeeDodge(p, s, dashStarts);
                bool boosted = p.AdrenalineT > 0f && !fxReduced && s.Speed > 120f && !dashing;  // (an Adrenaline Shot: fewer, farther apart)
                if ((dashing || boosted) && s.GhostCd <= 0f && !(KsOn(p) && p.KusariMove != 0))  // (the Kusarigama's steps leave ink instead)
                {
                    s.GhostCd = dashing ? FeelGhostGap : FeelGhostGap * 2.6f;
                    for (int i = FeelGhostMax - 1; i > 0; i--)
                        s.Ghosts[i] = s.Ghosts[i - 1];
                    s.Ghosts[0] = new FeelGhost { Pos = p.Disp, T = juiceClock, Aim = p.Aim };
                    s.GhostN = Mathf.Min(FeelGhostMax, s.GhostN + 1);
                }

                // Stopping from a run squashes the body.
                if (!dashing && before > 160f && s.Speed < 60f && raw < 20f && !Floats(p))
                    s.SV += FeelSquashStop * Mathf.Clamp01(before / FeelWalkRef);

                // Footfalls: a little dust where a foot has just landed.
                if (raw > 110f && !dashing && walks.TryGetValue(p.Id, out var walk))
                    for (int i = 0; i < 2; i++)
                        if ((walk.Motion.Landed & (1 << i)) != 0)
                        {
                            V2 foot = walk.Motion.Foot[i];
                            AddPart(new Part { Kind = PDust, Pos = p.Disp + foot - s.Dir * (p.Def.BodyR * 0.2f), Vel = -s.Dir * 22f + (foot - s.Dir * foot.Dot(s.Dir)) * 0.6f,
                                Life = 0.38f, Max = 0.38f, Size = 3.6f + s.Speed * 0.006f, Col = DustColor });
                        }

                // The spring: the stretch eases toward what the speed asks for, kicked by stops and landings.
                float want = s.Dashing ? FeelStretchDash : FeelStretchWalk * Mathf.Clamp01(s.Speed / FeelWalkRef);
                float st = Mathf.Min(dt, 1f / 60f), left = dt;
                while (left > 0f)  // (small steps: the spring is stiff)
                {
                    float h = Mathf.Min(st, left);
                    s.SV += (-FeelSpringK * (s.S - want) - FeelSpringDamp * s.SV) * h;
                    s.S = Mathf.Clamp(s.S + s.SV * h, -0.22f, 0.36f);
                    left -= h;
                }
            }
        }

        /// A few puffs behind you, fanned out: `dir` is where you're heading.
        void FeelDust(Player p, V2 dir, int n, float size, float speed, float life)
        {
            V2 back = -dir, side = dir.Orthogonal();
            for (int i = 0; i < n; i++)
            {
                float u = n == 1 ? 0f : (i / (n - 1f)) * 2f - 1f;
                V2 v = (back + side * (u * 0.9f)).Normalized() * (speed * Rnd(0.6f, 1f));
                AddPart(new Part { Kind = PDust, Pos = p.Disp + back * (p.Def.BodyR * 0.5f) + side * (u * p.Def.BodyR * 0.5f), Vel = v,
                    Life = life * Rnd(0.8f, 1.1f), Max = life, Size = size * Rnd(0.75f, 1.15f), Col = DustColor });
            }
        }

        /// DrawPlayer, round the model: stretch and lean it (no-op with effects calm, in a menu preview or downed).
        void BeginBodyFeel(Player p, bool preview)
        {
            FeelState s;
            if (preview || FxCalm || p.Downed || !feel.TryGetValue(p.Id, out s) || Mathf.Abs(s.S) < 0.004f && s.Speed < 20f)
                return;
            bodyXfOn = true;
            bodyC = p.Disp;
            bodyAx = s.Dir;
            bodyAlong = 1f + s.S;
            bodyAcross = 1f - s.S * 0.6f;
            bodyOff = s.Dir * (FeelLeanPx * Mathf.Clamp01(s.Speed / FeelWalkRef));
        }

        void EndBodyFeel() => bodyXfOn = false;

        /// Px: a point of the model, stretched and leaned.
        V2 BodyFeelPoint(V2 q)
        {
            V2 d = q - bodyC;
            float along = d.Dot(bodyAx);
            V2 across = d - bodyAx * along;
            return bodyC + bodyAx * (along * bodyAlong) + across * bodyAcross + bodyOff;
        }

        sealed class HurtSeen { public float Invuln, Hp, Flash; public bool Downed, Blinks; }
        readonly Dictionary<int, HurtSeen> hurtSeen = new Dictionary<int, HurtSeen>();

        /// Each frame from UpdateJuice, held picture or not: did each player's untouchable time begin with a hit or a revive, or is it a move's own?
        void TickHurtBlink()
        {
            foreach (var p in game.Players.Values)
            {
                int key = unchecked(p.Id + pwSalt);
                if (!hurtSeen.TryGetValue(key, out var s))
                    hurtSeen[key] = s = new HurtSeen { Hp = p.Hp, Downed = p.Downed };
                if (p.InvulnT > s.Invuln + 0.01f)
                {
                    bool flashed = p.Flash > s.Flash, lost = p.Hp < s.Hp - 0.01f;
                    if (Game.IsHemomancer(p) || Game.FpOn(p))  // (they spend health on their own moves, and a guest's game flashes for any health lost: a hit by the grace it gives)
                    {
                        float grace = game.D(DiffKnob.HitGrace);
                        lost = false;
                        flashed &= session.IsHost || Mathf.Abs(p.InvulnT - grace) < 0.05f || Mathf.Abs(p.InvulnT - grace * Game.RedShotGrace) < 0.05f;
                    }
                    s.Blinks = flashed || lost || s.Downed && !p.Downed;
                }
                s.Invuln = p.InvulnT; s.Hp = p.Hp; s.Flash = p.Flash; s.Downed = p.Downed;
            }
        }

        /// Blinking: untouchable after a hit or a revive (DrawPlayer). A leap or a dash that can't be hurt stays solid, so its move shows.
        bool HurtBlinks(Player p) => p.InvulnT > 0f && hurtSeen.TryGetValue(unchecked(p.Id + pwSalt), out var s) && s.Blinks;

        /// Under a player: the fading copies a dash left behind.
        void DrawMoveGhosts(Player p, float t)
        {
            FeelState s;
            if (!fxOn || p.Downed || !feel.TryGetValue(p.Id, out s) || s.GhostN == 0)
                return;
            V2 keepAt = p.Disp;
            float keepAim = p.Aim;
            Rgba col = p.Def.Color;
            wpBodies.TryGetValue(p.Id, out var body);
            for (int i = s.GhostN - 1; i >= 0; i--)
            {
                var g = s.Ghosts[i];
                float f = 1f - (juiceClock - g.T) / FeelGhostLife;
                if (f <= 0f)
                {
                    s.GhostN = i;  // (older ones are gone too)
                    continue;
                }
                if (g.Pos.DistanceTo(keepAt) < p.Def.BodyR * 0.6f)
                    continue;  // (still under you)
                p.Disp = g.Pos;
                p.Aim = g.Aim;
                msGhost = i + 1;
                float a = 0.42f * f * (1f - i * 0.12f);
                WpCopyOf(p.Id, body, g.Pos, g.Aim, a);  // (Views/Models/WeaponBlender.cs)
                DrawPlayerModel(p, p.Def.BodyR * (0.92f + 0.08f * f), t, col.WithAlpha(a));
            }
            msGhost = 0;
            if (body != null)
                wpBodies[p.Id] = body;
            p.Disp = keepAt;
            p.Aim = keepAim;
        }
    }
}
