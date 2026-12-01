using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Boss Lab's world overlays (Docs/BossLabWatch.md): the heatmaps on the floor (where the seats stood, were hit or went
    /// down; a batch adds up all its fights) and each bot's plan over it (BotDebugInfo, filled by BotBrain while the lab's
    /// DEBUG is on): the 8 ways it scored, green to red by danger, the one it took in white, the shots it noticed, where it
    /// wants to be, its target and aim, and the Warden gate door it lines up with.
    public partial class ArenaApp
    {
        /// Under the arena's contents: the chosen heatmap.
        void DrawLabHeat()
        {
            if (!lab.Active || labHeat == 0)
                return;
            bool batch = labBatch.Runs > 1;
            List<LabMark> marks = labHeat == 1 ? (batch ? labBatch.Spots : LabRec.Spots)
                : labHeat == 2 ? (batch ? labBatch.Hits : LabRec.Hits)
                : (batch ? labBatch.DownSpots : LabRec.Downs);
            float max;
            var cells = LabHeat.Cells(marks, labHeatSeat, labHeat != 2, out max);
            if (max <= 0f)
                return;
            float c = LabHeat.Cell;
            foreach (var kv in cells)
            {
                float k = Mathf.Sqrt(kv.Value / max);  // (a square root: the cooler cells still show)
                FillRect(LabHeat.KeyX(kv.Key) * c + 1f, LabHeat.KeyY(kv.Key) * c + 1f, c - 2f, c - 2f, LabHeatInk(k));
            }
        }

        /// Cold to hot: blue, then yellow, then red, more opaque as it heats.
        static Rgba LabHeatInk(float k)
        {
            var cold = new Rgba(0.2f, 0.45f, 1f);
            var warm = new Rgba(1f, 0.85f, 0.25f);
            var hot = new Rgba(1f, 0.22f, 0.2f);
            var col = k < 0.5f ? cold.Mix(warm, k * 2f) : warm.Mix(hot, (k - 0.5f) * 2f);
            return col.WithAlpha(0.12f + 0.45f * k);
        }

        /// Over the arena: each covered bot's plan.
        void DrawLabWorld(float t)
        {
            if (!lab.Active || !labDebug)
                return;
            for (int s = 0; s < lab.SeatCount; s++)
                if (LabDebugSeat(s))
                    DrawBotPlan(lab.SessionOf(s).Game.BotDbg, LabSeatInk[s], t);
        }

        void DrawBotPlan(BotDebugInfo d, Rgba ink, float t)
        {
            var pos = d.Pos;
            foreach (var p in game.Players.Values)
                if (p.Pos.DistanceSq(d.Pos) < 60f * 60f && !p.Downed == !d.Downed)
                {
                    pos = p.Pos;  // (drawn where this screen shows it)
                    break;
                }
            if (d.Downed)
                return;

            // The 9 ways: green safe to red dangerous; the one taken white and thick.
            float worst = 0.5f;
            for (int i = 0; i < 9; i++)
                worst = Mathf.Max(worst, d.DirDanger[i]);
            var safe = new Rgba(0.3f, 1f, 0.45f);
            var bad = new Rgba(1f, 0.25f, 0.25f);
            for (int i = 0; i < 8; i++)
            {
                float k = Mathf.Clamp01(d.DirDanger[i] / Mathf.Max(2.5f, worst));
                var c = safe.Mix(bad, k).WithAlpha(0.75f);
                V2 dir = BotDebugInfo.Dir(i);
                V2 a = pos + dir * 26f, b = pos + dir * (26f + 34f);
                Line(a, b, i == d.Best ? 4f : 2f, i == d.Best ? new Rgba(1f, 1f, 1f, 0.95f) : c);
                if (i == d.Best)
                {
                    V2 side = new V2(-dir.Y, dir.X);
                    Line(b, b - dir * 9f + side * 6f, 3f, new Rgba(1f, 1f, 1f, 0.95f));
                    Line(b, b - dir * 9f - side * 6f, 3f, new Rgba(1f, 1f, 1f, 0.95f));
                }
            }
            {
                float k = Mathf.Clamp01(d.DirDanger[8] / Mathf.Max(2.5f, worst));
                Arc(pos, 20f, d.Best == 8 ? 3f : 1.5f, d.Best == 8 ? new Rgba(1f, 1f, 1f, 0.9f) : safe.Mix(bad, k).WithAlpha(0.6f), 24);  // standing still
            }

            // The shots it noticed.
            var warn = new Rgba(1f, 0.9f, 0.3f, 0.8f);
            foreach (var b in d.Threats)
                Arc(b, 9f, 1.5f, warn, 12);

            // Where it wants to be: a dashed line to the anchor and a diamond there.
            if (!d.Anchor.IsZero)
            {
                DashedLine(pos, d.Anchor, 1.5f, ink.WithAlpha(0.6f));
                float r = 9f;
                var col = ink.WithAlpha(0.9f);
                Line(d.Anchor + new V2(0, -r), d.Anchor + new V2(r, 0), 2f, col);
                Line(d.Anchor + new V2(r, 0), d.Anchor + new V2(0, r), 2f, col);
                Line(d.Anchor + new V2(0, r), d.Anchor + new V2(-r, 0), 2f, col);
                Line(d.Anchor + new V2(-r, 0), d.Anchor + new V2(0, -r), 2f, col);
            }

            // Its target (and the distance it wants from it), what it's shooting, where it aims.
            Enemy target, shoot;
            if (d.TargetId >= 0 && game.Enemies.TryGetValue(d.TargetId, out target))
            {
                Arc(target.Pos, target.Def.Radius + 10f, 2f, new Rgba(1f, 0.35f, 0.35f, 0.8f), 32);
                if (d.Pref > 0f && d.Pref < 2000f)
                    Arc(target.Pos, d.Pref, 1f, ink.WithAlpha(0.25f), 64);
            }
            if (d.ShootId >= 0 && d.ShootId != d.TargetId && game.Enemies.TryGetValue(d.ShootId, out shoot))
                Arc(shoot.Pos, shoot.Def.Radius + 6f, 1.5f, new Rgba(1f, 0.6f, 0.3f, 0.8f), 24);
            if (d.Firing && !d.AimAt.IsZero)
                Line(pos, d.AimAt, 1f, new Rgba(0.4f, 0.9f, 1f, 0.45f));
            Player ally;
            if (d.DownedId >= 0 && game.Players.TryGetValue(d.DownedId, out ally))
                DashedLine(pos, ally.Pos, 2f, new Rgba(0.3f, 1f, 0.5f, 0.8f));

            // The Warden's gate: the door it lines up with.
            if (d.Gate)
            {
                var gold = new Rgba(1f, 0.8f, 0.35f, 0.35f + 0.6f * Mathf.Clamp01(d.GateUrg));
                Line(new V2(d.GateX, pos.Y - 90f), new V2(d.GateX, pos.Y + 90f), 3f, gold);
                DashedLine(pos, new V2(d.GateX, pos.Y), 1.5f, gold);
            }

            // Parry and dodge: a ring that flashes.
            if (d.Parry || d.Dodge)
                Arc(pos, 34f + 3f * Mathf.Sin(t * 20f), 2.5f, d.Parry ? new Rgba(0.5f, 0.8f, 1f, 0.9f) : new Rgba(1f, 1f, 1f, 0.8f), 32);
        }
    }
}
