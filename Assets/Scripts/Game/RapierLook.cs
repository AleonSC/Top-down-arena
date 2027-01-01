using UnityEngine;

namespace Arena
{
    /// The Knight's Rapier, held and moved (Docs/RapierRework.md; the rules: Core/Rapier.cs). Drawing only.
    ///   - With Visual effects on it's drawn in its hand (DrawRapierIdle, from the player loop: the model leaves its own blade out). On a figure it's laid flat
    ///     ahead and the stance's clips do the rest (Views/Models/RapierMoves.cs: the body, the light of each move, the hits); otherwise the same poses
    ///     (RapierMotion) seen from above.
    ///   - From above, or with them off, a move is a plain bar, arc or crescent (DrawRapierStepFx, DrawRapierWaveFx, DrawRapierMarkFx).
    ///   - Tempo's diamonds: MeleeLooks.cs DrawRapierPips.
    public partial class ArenaApp
    {
        /// The Rapier's move `p` is in (or has just been in), its newest; null: none, or the parry or a plain change of stance took it back.
        Effect RpPlaying(Player p, out RapierMotion.Move move)
        {
            var best = StepNewest(p, FxKind.RapierStep);
            move = best == null ? null : RapierMotion.Of(HbMoveOf(best));
            if (move == null || p.Parrying || move.To != p.RapierStance && best.T > 0.12f)  // (a guest may see the move before the stance, or after)
                return null;
            return best;
        }

        static float RpShown(Effect fx, RapierMotion.Move m) => StepShown(fx, m.Len, Game.RapierFxTail);

        /// In the middle of one of its moves: what carries it is the move's own, not a dash.
        bool RpMoving(Player p) => p.Weapon.Id == WeaponId.Rapier && RpPlaying(p, out var m) is Effect fx && RpShown(fx, m) <= m.Len;

        /// On the Passata or the Riposte: drawn solid, though nothing hits it.
        bool RpChanges(Player p) => p.Weapon.Id == WeaponId.Rapier && RpPlaying(p, out var m) != null && m.Stance != m.To;

        /// Its light, `s` into a move: violet on Point, rose in Edge; it turns on the way through a switch.
        static Rgba RpColor(RapierMotion.Move m, float s) =>
            m.To != m.Stance ? (m.To == 1 ? s >= RapierMotion.EdgeAt : s < RapierMotion.PointAt) ? Game.RapierRose : Game.RapierViolet : m.To == 1 ? Game.RapierRose : Game.RapierViolet;

        /// The Rapier in its hand, at the ready or on a move: drawn over the body, in place of the model's own blade.
        void DrawRapierIdle(Player p, float t)
        {
            if (p.Weapon.Id != WeaponId.Rapier || !fxOn || p.Downed)
                return;
            float far = Game.MeleeReach(p, p.Weapon.Reach) / Game.RapierBaseReach;
            if (KmOn(p) && WpPose(p.Disp, 1f, "Rapier", p))  // flat ahead: the clip has the rest, and how long the blade is (RapierMoves.cs)
            {
                V2 dir = V2.FromAngle(p.Aim), side = new V2(-dir.Y, dir.X), h = p.Disp + dir * 12f;
                WpAdd("Rapier", h, dir);
                WpAdd("RapierBlade", h + dir * 8f, dir, 1f, Mathf.Max(0.3f, KmOf(p).Held[KtGrip] * far));
                WpArm(1, h, dir);
                WpArm(-1, p.Disp - dir * 10f - side * 9f, side * -1f);
                WpDone();
                return;
            }
            var fx = RpPlaying(p, out var m);
            PosedMove pose = RapierMotion.Guard(p.RapierStance);
            float s = 0f;
            if (fx != null && RpShown(fx, m) < m.Len)
            {
                pose = m; s = RpShown(fx, m);
            }
            float blade = pose.At('g', 0, s, 0.8f), hand = pose.At('h', 0, s, 15f);
            DrawMeleeModel(WeaponId.Rapier, p.Disp, p.Aim + pose.Bearing(s), (20f + hand + 78f * blade) * far, 1f, MeleeColor(WeaponId.Rapier, Rgba.White), false, 0f, ArmColor(p.Id));
        }

        /// A move seen from above, or with Visual effects off: a bar for a stab, an arc for a cut.
        void DrawRapierStepFx(Effect fx)
        {
            var m = fxOn && Ef3D ? null : RapierMotion.Of(HbMoveOf(fx));
            if (m == null)
                return;
            game.Players.TryGetValue(HbOwnerOf(fx), out var owner);
            V2 o = owner != null ? owner.Disp : fx.Pos;
            float s = RpShown(fx, m), aim = owner != null ? owner.Aim : (fx.Pos2 - fx.Pos).Angle, far = (fx.Pos2 - fx.Pos).Length / Game.RapierBaseReach;
            Rgba col = RpColor(m, s);
            foreach (var h in m.Hits)
            {
                if (h.Kind == RpHit.Cut)
                {
                    float f = (s - h.To) / 0.15f;
                    if (s < h.At || f >= 1f)
                        continue;
                    float a = m.Bearing(h.At), b = m.Bearing(Mathf.Min(s, h.To)), al = 1f - Mathf.Clamp01(f), turn = Mathf.Min(MathX.Tau, Mathf.Abs(b - a)), from = aim + (b > a ? b - turn : b), r = h.Reach * far;
                    Arc(o, r * 0.8f, r * 0.36f, col.WithAlpha(0.28f * al), 24, from, turn);
                    Arc(o, r, 3f, Rgba.White.WithAlpha(0.9f * al), 24, from, turn);
                }
                else if (h.Kind == RpHit.Line)
                {
                    float k = (s - h.At) / 0.16f;
                    if (k < 0f || k >= 1f)
                        continue;
                    V2 tip = o + V2.FromAngle(aim) * (h.Reach * far);
                    Line(o, tip, h.Half * (1f - k), col.WithAlpha(0.35f * (1f - k)));
                    Line(o, tip, 2.5f, Rgba.White.WithAlpha(0.9f * (1f - k)));
                }
            }
            if (m.Id == RpMove.Riposte && s >= RapierMotion.WheelFrom && s < RapierMotion.WheelTo)  // (the blade going round: shots that meet it go back)
                Arc(o, Game.RapierWheelR, 3f, col.WithAlpha(0.8f), 24, aim - Game.RapierWheelHalf, 2f * Game.RapierWheelHalf);
        }

        /// A crescent of the Flourish's, likewise.
        void DrawRapierWaveFx(Effect fx)
        {
            var h = RpCrescent(fx);
            if (h == null || fxOn && Ef3D)
                return;
            V2 way = fx.Pos2 - fx.Pos;
            float far = way.Length, x = RapierMotion.WaveSpeed * fx.T;
            if (x >= far)
                return;
            V2 d = way / Mathf.Max(1f, far), c = fx.Pos + d * (x - h.Half);
            float half = Mathf.PI * 0.3f, al = 1f - 0.5f * x / far;
            Arc(c, h.Half * 1.25f, 7f, Game.RapierRose.WithAlpha(0.45f * al), 16, d.Angle - half, 2f * half);
            Arc(c, h.Half * 1.25f + 2f, 2.5f, Rgba.White.WithAlpha(0.9f * al), 16, d.Angle - half, 2f * half);
        }

        /// One that the Passata went past, likewise: a line on them until it opens.
        void DrawRapierMarkFx(Effect fx)
        {
            if (fxOn && Ef3D)
                return;
            float a = fx.T - fx.Pos2.Y, fade = a < 0f ? 0.75f : 1f - a / 0.2f;
            if (fade <= 0f)
                return;
            V2 d = V2.FromAngle(fx.Pos2.X) * (a < 0f ? 16f : 40f), c = RpMarked(fx);
            Line(c - d, c + d, a < 0f ? 2f : 4f * fade, Rgba.White.WithAlpha(fade));
        }

        V2 RpMarked(Effect fx) => game.Enemies.TryGetValue(Mathf.RoundToInt(fx.Radius), out var e) ? e.Disp : fx.Pos;

        static RapierMotion.Hit RpCrescent(Effect fx)
        {
            var hits = RapierMotion.Of(RpMove.Flourish).Hits;
            int i = Mathf.RoundToInt(fx.Radius);
            return i >= 0 && i < hits.Length ? hits[i] : null;
        }
    }
}
