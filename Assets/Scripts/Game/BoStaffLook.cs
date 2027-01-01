using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Bo Staff in the hands (Core/BoStaff.cs; Docs/BoStaffRework.md). Each step (FxKind.BoStep) is a press (BoSeen), and the staff, the
    /// hands on it and the body (Views/Models/NinjaMoves.cs) follow its move (BoStaffPose.cs) from its age, turned the way it was pressed and back
    /// to the aim by the time the next one counts; a switch with no move turns from one guard to the other. Here too: the two rows of pips over
    /// the head, and the flat view's crescents and streaks. The wake and what the moves throw up in the 3D view: BoStaffFxLook.cs.
    public partial class ArenaApp
    {
        sealed class BoPress
        {
            public BoPoses.Move M;
            public int Slot;
            public float At, Aim, Far = 1f;   // when, which way, how much farther than stock it strikes
            public float Stop = 99f;          // how far into it a switch or the parry cut it off
            public V2 O;
        }

        sealed class BoView
        {
            public readonly List<BoPress> Presses = new List<BoPress>();
            public BoPress Now, Was;
            public Effect Fx;
            public int Stance;                // as last seen
            public float Clock = -9f, Into;
            public bool Parry;
            public V2 Keep;                   // its place, while it's drawn off it (BoSlide)
            public bool Slid;
        }
        readonly Dictionary<int, BoView> boViews = new Dictionary<int, BoView>();

        const float BoUnit = 67f / BoHalfU, BoHalfU = 64.4f;  // (half the staff, in the figure's units; px a unit)
        static readonly Rgba[] BoLight = { Game.BoJade, Game.BoAmber }, BoPale = { new Rgba(0.95f, 1f, 0.92f), new Rgba(1f, 0.96f, 0.86f) };

        bool BoHeld(Player p) => fxOn && p.Weapon.Id == WeaponId.BoStaff && !p.Downed;

        /// `p`'s newest Bo Staff step playing; null: none.
        Effect BoFxOf(int id)
        {
            Effect best = null;
            foreach (var fx in FxOf(FxKind.BoStep))
                if (fx.Kind == FxKind.BoStep && Mathf.RoundToInt(fx.Radius) / 100 == id && (best == null || fx.T < best.T))
                    best = fx;
            return best;
        }

        /// What `p` has done with its staff, as of this frame.
        BoView BoSeen(Player p)
        {
            int key = unchecked(p.Id + pwSalt);
            float now = KtClock;
            if (!boViews.TryGetValue(key, out var v))
                boViews[key] = v = new BoView { Stance = p.BoStance };
            if (v.Clock == now && v.Now != null)
                return v;
            if (now < v.Clock || now - v.Clock > 0.5f || v.Now == null)  // (not seen for a while: in its guard)
            {
                v.Presses.Clear();
                v.Was = null; v.Fx = null;
                v.Stance = p.BoStance;
                v.Now = new BoPress { Slot = BoPoses.Settle(p.BoStance), M = BoPoses.Moves[BoPoses.Settle(p.BoStance)], At = now - 9f, O = p.Disp, Aim = p.Aim };
            }
            v.Clock = now;
            if (PwLone || game == null)
            {
                if (v.Now.M.To != p.BoStance)
                    v.Now = null;
                return v.Now == null ? BoSeen(p) : v;
            }
            var fx = BoFxOf(p.Id);
            bool parry = p.Parrying && !v.Parry;
            v.Parry = p.Parrying;
            if (fx != null && fx != v.Fx)
            {
                v.Fx = fx;
                int code = Mathf.RoundToInt(fx.Radius) % 100;
                var s = BoMotion.StepOf(code);
                if (s != null && fx.T < s.Dur)
                {
                    V2 to = fx.Pos2 - fx.Pos;
                    BoBegins(v, BoPoses.Slot(code), now - fx.T, fx.Pos, to.Angle, to.Length / s.Reach, BoMotion.IsChange(code));
                    v.Stance = BoMotion.StanceOf(code);
                }
            }
            else if (p.BoStance != v.Stance && !(v.Now.M.Step != null && now - v.Now.At < 0.3f && v.Now.M.To != p.BoStance && BoMotion.IsChange(v.Now.M.Code)))  // (a change's effect can come before its stance)
            {
                v.Stance = p.BoStance;
                BoBegins(v, BoPoses.Turn(p.BoStance), now, p.Disp, p.Aim, 1f, true);
            }
            else if (parry && v.Now.M.Step != null && now - v.Now.At < v.Now.M.Dur)
                BoBegins(v, BoPoses.Settle(v.Now.M.To), now, p.Disp, p.Aim, 1f, true);
            for (int i = v.Presses.Count - 1; i >= 0; i--)
                if (now - v.Presses[i].At > v.Presses[i].M.Dur + 1.3f)
                    v.Presses.RemoveAt(i);
            return v;
        }

        void BoBegins(BoView v, int slot, float at, V2 o, float aim, float far, bool cuts)
        {
            float age = at - v.Now.At;
            if (cuts && v.Now.M.Step != null && age < v.Now.M.Dur)
                v.Now.Stop = age;
            v.Was = v.Now;
            v.Into = age >= v.Was.M.Next - 0.03f ? 0.05f : 0.12f;
            v.Now = new BoPress { Slot = slot, M = BoPoses.Moves[slot], At = at, O = o, Aim = aim, Far = far };
            if (v.Now.M.Step != null)
                v.Presses.Add(v.Now);
        }

        /// The way its body faces: as it was pressed while it strikes, then back to where it aims now.
        float BoFacing(Player p)
        {
            var v = BoSeen(p);
            float t = KtClock - v.Now.At, a = BoFacingOf(v.Now, t, p.Aim);
            if (v.Was == null || t >= v.Into)
                return a;
            float w = BoFacingOf(v.Was, KtClock - v.Was.At, p.Aim);
            return w + MathX.WrapPi(a - w) * KtSoft(t / v.Into);
        }

        static float BoFacingOf(BoPress b, float t, float aim)
        {
            var s = b.M.Step;
            if (s == null || t >= b.M.Next)
                return aim;
            float over = 0f;
            foreach (var h in s.Hits)
                over = Mathf.Max(over, h.T1);
            return b.Aim + MathX.WrapPi(aim - b.Aim) * KtSoft((t - over) / Mathf.Max(0.05f, b.M.Next - over));
        }

        struct BoPoseNow { public Vector3 P, X; public float Off, Gap, Len, Wide; }

        /// The staff now, in the figure's frame: the place between the hands, the way it points, its middle from there along it, the hands' half gap.
        BoPoseNow BoNow(Player p)
        {
            var v = BoSeen(p);
            float t = Mathf.Max(0f, KtClock - v.Now.At);
            var r = BoIn(v.Now, t, p);
            if (v.Was != null && t < v.Into)
            {
                var q = BoIn(v.Was, KtClock - v.Was.At, p);
                float u = KtSoft(t / v.Into);
                r.P = Vector3.Lerp(q.P, r.P, u);
                Vector3 x = Vector3.Lerp(q.X, r.X, u);
                r.X = x.sqrMagnitude < 0.02f ? r.X : x.normalized;
                r.Off = Mathf.Lerp(q.Off, r.Off, u); r.Gap = Mathf.Lerp(q.Gap, r.Gap, u);
                r.Len = Mathf.Lerp(q.Len, r.Len, u); r.Wide = Mathf.Lerp(q.Wide, r.Wide, u);
            }
            return r;
        }

        BoPoseNow BoIn(BoPress b, float t, Player p)
        {
            var m = b.M;
            var s = m.Staff;
            var r = new BoPoseNow { X = KtWay(s.At(0, t), s.At(1, t)), P = new Vector3(s.At(2, t), s.At(3, t), s.At(4, t)), Off = s.At(5, t), Gap = s.At(6, t), Len = 1f, Wide = 1f };
            if (m.Way != null)
                r.X = m.Way(t, r.X);
            if (m.Planted != null && NjOn(p))  // (it stays where it was planted, whatever the body does round it)
            {
                float on = KtSoft((t - m.Fixed[0] + m.Fixed[2] * 0.5f) / m.Fixed[2]) * KtSoft((m.Fixed[1] + m.Fixed[2] * 0.5f - t) / m.Fixed[2]);
                if (on > 0f)
                {
                    var w = m.Planted;
                    var v = NjOf(p).K.Now;
                    V2 at2 = NodOn(b.O, V2.FromAngle(b.Aim), w.At(2, t) * BoUnit, w.At(3, t) * BoUnit) - p.Disp, f = V2.FromAngle(p.Aim), x2 = V2.FromAngle(b.Aim - p.Aim);
                    Vector3 hips = new Vector3(0f, 0f, KtHips), way = KtWay(w.At(0, t), w.At(1, t));
                    way = new Vector3(way.x * x2.X - way.y * x2.Y, way.x * x2.Y + way.y * x2.X, way.z);
                    var at = new Vector3(at2.Dot(f) / BoUnit, -at2.Dot(f.Orthogonal()) / BoUnit, w.At(4, t));
                    at = KtUnturn(v, at - hips - new Vector3(0f, 0f, v[KtUp])) + hips;
                    way = KtUnturn(v, way);
                    r.P = Vector3.Lerp(r.P, at, on);
                    r.X = Vector3.Lerp(r.X, way, on);
                    r.X = r.X.sqrMagnitude < 0.02f ? way : r.X.normalized;
                    r.Off = Mathf.Lerp(r.Off, w.At(5, t), on);
                    r.Gap = Mathf.Lerp(r.Gap, w.At(6, t), on);
                }
            }
            if (m.Long != null)
            {
                r.Len = m.Long.At(0, t);
                r.Wide = m.Long.At(1, t);
                if (!m.Middle)
                    r.Off += BoHalfU * (r.Len - 1f);
            }
            return r;
        }

        /// DrawArenaContents, first and last: the Ram's lunge and the Pole Kick's way round the staff are the figure drawn off its place.
        void BoSlide(bool on)
        {
            if (!fxOn || game == null)
                return;
            foreach (var p in game.Players.Values)
            {
                if (p.Weapon.Id != WeaponId.BoStaff)
                    continue;
                if (!on)
                {
                    if (boViews.TryGetValue(unchecked(p.Id + pwSalt), out var was) && was.Slid)
                    {
                        p.Disp = was.Keep;
                        was.Slid = false;
                    }
                    continue;
                }
                if (p.Downed || LaunchHides(p))
                    continue;
                var v = BoSeen(p);
                float t = KtClock - v.Now.At;
                V2 off = BoSlideOf(v.Now, t);
                if (v.Was != null && t < v.Into)
                    off = V2.Lerp(BoSlideOf(v.Was, KtClock - v.Was.At), off, KtSoft(t / v.Into));
                if (off.LengthSq < 0.01f)
                    continue;
                v.Keep = p.Disp;
                v.Slid = true;
                p.Disp += off;
            }
        }

        static V2 BoSlideOf(BoPress b, float t)
        {
            if (b.M.Slide == null)
                return V2.Zero;
            return NodOn(V2.Zero, V2.FromAngle(b.Aim), b.M.Slide.At(0, t), b.M.Slide.At(1, t));
        }

        /// NjHands and NjPlace (the 3D view): a hand's place on the staff.
        static Vector3 BoHand(BoPoseNow s, bool left) => s.P + s.X * (left ? s.Gap : -s.Gap);

        /// WpFlush: the staff as long and as thick as it is now, lit as it grows.
        WpItem BoGrown(Player p, WpItem w)
        {
            if (w.G == null || w.G.Name != "BoStaff")
                return w;
            var s = BoNow(p);
            w.Px *= s.Wide;
            w.Sx *= s.Len / s.Wide;
            float lit = Mathf.Clamp01((s.Len - 1f) * 1.4f);
            if (lit > 0f)
                w.Hot = BoLight[1].WithAlpha(0.55f * lit);
            return w;
        }

        /// The Bo Staff in both gloved hands, drawn over the body in place of the model's own stick.
        void DrawBoStaff(Player p, float t)
        {
            if (!BoHeld(p))
                return;
            var s = BoNow(p);
            float yaw = BoFacing(p);
            if (!In3D)
            {
                var v = BoSeen(p);
                yaw += NjFire[WeaponId.BoStaff][v.Now.Slot].Clip.At(KtYaw, KtClock - v.Now.At, 0f) * Mathf.Deg2Rad;  // (the flat view has no body to turn with it)
            }
            V2 f = V2.FromAngle(yaw), side = -f.Orthogonal(), o = p.Disp;  // (to its right)
            V2 x = f * s.X.x + side * s.X.y, h = o + (f * s.P.x + side * s.P.y) * BoUnit, c = h + x * (s.Off * BoUnit), dir = x.Length < 0.05f ? f : x.Normalized();
            V2 h1 = h - x * (s.Gap * BoUnit), h2 = h + x * (s.Gap * BoUnit);
            if (WpPose(o, 1f, "BoStaff"))  // (the 3D view: Views/Models/WeaponBlender.cs; NjPlace has it where the body does)
            {
                WpAdd("BoStaff", c, dir);
                WpArms(h1, h2, dir);
                WpDone();
                return;
            }
            float half = BoHalfU * BoUnit * s.Len;
            V2 tip = c + x * half, back = c - x * half;
            Rgba arm = ArmColor(p.Id), dark = new Rgba(0.05f, 0.08f, 0.03f), leather = new Rgba(0.72f, 0.55f, 0.34f);
            if (arm.A <= 0f)
                arm = new Rgba(0.36f, 0.49f, 0.26f);
            V2 s1 = o + f + side * 12f, s2 = o + f - side * 12f;
            Line(s1, h1, 7.4f, dark);
            Line(s2, h2, 7.4f, dark);
            Line(s1, h1, 5.2f, arm);
            Line(s2, h2, 5.2f, arm);
            // dark rim, wood, a pale highlight, a ferrule at each end
            Line(back, tip, 5.8f * s.Wide, new Rgba(0.08f, 0.055f, 0.03f));
            Line(back, tip, 4.1f * s.Wide, new Rgba(0.77f, 0.59f, 0.38f));
            Line(back + side * 1.1f, tip + side * 1.1f, 1f, new Rgba(1f, 0.94f, 0.84f, 0.35f));
            Line(back, back + x * 10f, 6.4f * s.Wide, Game.BoStaffSage);
            Line(tip, tip - x * 10f, 6.4f * s.Wide, Game.BoStaffSage);
            Circle(h1, 6.2f, dark, 14);
            Circle(h1, 4.9f, leather, 14);
            Circle(h2, 6.2f, dark, 14);
            Circle(h2, 4.9f, leather, 14);
        }

        /// Two rows of four pips over the head: the stance you're in on top, lit up to its place (the finisher larger, pulsing when it's next),
        /// and the other stance's kept place dim and small under it. There's no timer, so this is the only way to see where you are.
        void DrawBoStaffPips(Player p, float t)
        {
            if (p.Downed)
                return;
            V2 c = p.Disp + new V2(0f, -p.Def.BodyR - 17f);
            for (int row = 0; row < 2; row++)
            {
                int stance = row == 0 ? p.BoStance : p.BoStance ^ 1, at = Game.BoAt(p, stance);
                float sc = row == 0 ? 1f : 0.62f, gap = 9f * sc;
                for (int i = 0; i < BoMotion.Steps; i++)
                {
                    bool fin = BoMotion.StepOf(BoMotion.Code(stance, i)).Finisher, lit = i < at, next = i == at && fin;
                    float r = (fin ? 3.8f : 3f) * sc;
                    Rgba col = BoLight[stance];
                    Rgba fill = lit ? col.WithAlpha(row == 0 ? 1f : 0.55f) : next ? BoPale[stance].WithAlpha((0.6f + 0.4f * Mathf.Sin(t * 12f)) * (row == 0 ? 1f : 0.5f)) : new Rgba(1f, 1f, 1f, 0.14f);
                    IndOver(p, c + new V2((i - 1.5f) * gap, row * 8f), r, new Rgba(0f, 0f, 0f, 0.55f), r + 1f, fill);
                }
            }
        }

        /// A step on the ground in the flat view, or with Visual effects off: each arc's crescent and each line's streak as it lands.
        void DrawBoStepFx(Effect fx)
        {
            var s = BoMotion.StepOf(Mathf.RoundToInt(fx.Radius) % 100);
            if (s == null || Ef3D && fxOn)
                return;
            V2 to = fx.Pos2 - fx.Pos, f = to.Normalized(), o = fx.Pos + f * (s.Pole + (s.Path == null ? 0f : s.Path.At(0, fx.T)));
            float aim = to.Angle, far = to.Length / s.Reach;
            foreach (var h in s.Hits)
            {
                float u = (fx.T - h.T0) / Mathf.Max(0.04f, h.T1 - h.T0), al = u < 0f ? 0f : 1f - Mathf.Clamp01((fx.T - h.T1) / 0.2f);
                if (al <= 0f)
                    continue;
                if (!h.Arc)
                {
                    Line(o, o + f * (h.Reach * far), h.Half * 2f * al, fx.Color.WithAlpha(0.3f * al));
                    continue;
                }
                float a0 = aim + h.A0 * Mathf.Deg2Rad, span = (h.A1 - h.A0) * Mathf.Deg2Rad * Mathf.Clamp01(u);
                Arc(o, h.Reach * far * 0.9f, 14f * al, fx.Color.WithAlpha(0.35f * al), 40, span < 0f ? a0 + span : a0, Mathf.Abs(span));
            }
        }
    }
}
