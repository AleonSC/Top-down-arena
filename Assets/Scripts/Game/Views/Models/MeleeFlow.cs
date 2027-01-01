using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// What makes a melee weapon's moves run into each other in the 3D view. Each look (GreatswordLook.cs, KatanaLook.cs, ...) says where the
    /// weapon and both hands are now; between two of its poses (held to a wind-up, a cut's end to the next cut's start) that can be anywhere from
    /// one frame to the next. MeleeFlow, just before the pose is drawn (WpFlush, WeaponBlender.cs), carries the weapon from where it was
    /// shown to where it should be:
    ///   - a jump (FlowJump px at the weapon's end in one frame, that isn't its own cut carrying on, nor you turning) is taken up as a turn round the
    ///     body and a shift, which then run out on a spring that keeps the speed the weapon had; quicker while the look itself is
    ///     moving (a cut) than when it's at rest (a recovery);
    ///   - a turn of more than a right angle or so goes up over the shoulder on its way, not flat through the air;
    ///   - what one hand holds goes with that hand, a weapon in both hands with both; what flies on a chain has only its own shift, and the chain
    ///     goes from the one to the other;
    ///   - a part's length (a blade drawn longer in a thrust) never jumps either.
    /// The hits, their timing and the lights stay the look's own.
    public partial class ArenaApp
    {
        const float FlowJump = 28f, FlowOwnJump = 75f;   // px in a frame that count as a jump (a look that blends its own moves: only a big one)
        const float FlowLashJump = 7f;                  // (the Blood Lash: its handle's short, its hands start each swing close by)
        const float FlowEnd = 50f;                       // measured this far along the weapon
        const float FlowRest = 26f, FlowCut = 44f;       // the spring (1/s): settling into a pose, chasing a cut
        const float FlowCutSpeed = 1500f;                // px/s at the weapon's end: a cut
        const float FlowKeep = 0.5f, FlowKeepMost = 11f; // how much of its speed the weapon keeps through a jump (rad/s at most)
        const float FlowSwing = 60f, FlowFlight = 90f;   // px a frame that are a fast cut, not a jump: just after a jump or a hit-pause; on a chain already flying
        const float FlowGather = 0.25f;                  // how much of a new move's speed it has to gather first
        const float FlowGripRate = 14f, FlowGripMost = 40f;  // a grip sliding into a stance's (1/s; px)
        const float FlowLift = 0.6f;                     // how far a half turn goes up on its way (rad)

        /// One hand's (or both hands', or a flying end's) way from where it was shown to where its look has it.
        sealed class FlowHand
        {
            public Vector3 P, X, Step;        // the look's: where, along what, and how its end moved last
            public Vector3 At, To;            // shown: where, along what
            public Vector3 Turn, TurnV, Shift, ShiftV;  // what's left of the jump (Turn: an axis and an angle, round the body)
            public Vector3 Spin, Move;        // how fast it was shown to turn and to move
            public float Whole, Aim;          // the turn it began with; your aim then
            public int Frame = -99, Real;     // when it was last drawn (DrawnFrame; Time.frameCount, which goes on through a hit-pause)
            public bool Jumped;               // it jumped last frame
        }

        sealed class FlowBody
        {
            public WeaponId Weapon;
            public readonly FlowHand Right = new FlowHand(), Left = new FlowHand(), Both = new FlowHand(), End = new FlowHand();
            public bool Joined;               // it was in both hands last frame
            public bool Rested;               // it was at its stance then (ReadyStance.cs)
            public readonly float[] Grip = new float[3], Slip = new float[3];  // in both hands: where along it the right one, the left one and the weapon itself are, and what's left of a jump in that
            public int Gripped = -99;         // when that was last taken
            public readonly Dictionary<string, Vector3> Long = new Dictionary<string, Vector3>();  // a part's length shown, its speed, the frame
        }
        readonly Dictionary<int, FlowBody> flowBodies = new Dictionary<int, FlowBody>();
        readonly Vector3[] flowHands = new Vector3[2];  // (FlowPose's scratch)
        internal static bool MeleeFlowOff;               // Tools/Preview (melee.sh, a look's 4th number 0): as the looks have it

        void MeleeFlow(Player p)
        {
            if (KsOn(p))
                return;  // (KusariMoves.cs)
            if (p.Weapon != null && FlowsHere(p.Weapon) && !p.Downed && !MeleeFlowOff && !ExkOn(p) && !KtOn(p) && !KnOn(p) && !BearOn(p) && !SmOn(p))
                FlowPose(p);
        }

        /// The parts that hang or fly at a chain's end.
        static bool FlowFlies(string part) => part == "KusariWeight" || part == "Heart" || part == "HeartGlow" || part == "Censer";
        static bool FlowChain(string part) => part == "ChainLink" || part == "VeinLink";

        /// Not the Heart Flail (its physics never jump: HeartFlailRig.cs), nor the Nunchaku (it goes on from where its chucks were by itself: NunHands) nor the Twin Tessen (its moves go on from where its fans were: TtSeen) or the Bulwark Barrier (its clips have it whole: BulwarkMoves.cs).
        static bool FlowsHere(WeaponDef w) => (w.Melee && w.Id != WeaponId.HeartFlail && w.Id != WeaponId.Nunchaku && w.Id != WeaponId.TwinTessen && w.Id != WeaponId.BulwarkBarrier) || w.Id == WeaponId.FrostLance;

        /// The looks whose own moves already run into each other.
        static bool FlowsItself(WeaponId id) => id == WeaponId.TwinBlades || id == WeaponId.Greatsword || id == WeaponId.Nodachi || id == WeaponId.Quarterstaff || id == WeaponId.Vowguard
            || id == WeaponId.Lightbringer || id == WeaponId.Lance || id == WeaponId.Rapier || id == WeaponId.Kusarigama;
        float flowJump = FlowJump;
        bool flowStance;                                 // into or out of its stance this frame: a jump, however short

        void FlowPose(Player p)
        {
            flowJump = FlowsItself(p.Weapon.Id) ? FlowOwnJump : p.Weapon.Id == WeaponId.BloodLash ? FlowLashJump : FlowJump;
            int key = unchecked(p.Id + pwSalt);  // (a menu preview's own)
            if (!flowBodies.TryGetValue(key, out var b))
                flowBodies[key] = b = new FlowBody();
            if (b.Weapon != p.Weapon.Id)
            {
                b.Weapon = p.Weapon.Id;
                b.Right.Frame = b.Left.Frame = b.Both.Frame = b.End.Frame = -99;
                b.Long.Clear();
            }
            flowStance = b.Rested != wpRested;
            b.Rested = wpRested;
            int r = -1, l = -1, end = -1;
            for (int i = 0; i < wpItems.Count; i++)
            {
                var w = wpItems[i];
                if (w.Arm > 0) r = i;
                else if (w.Arm < 0) l = i;
                else if (end < 0 && w.A >= 0.5f && FlowFlies(w.G.Name)) end = i;
            }
            if (end >= 0)
                FlowStep(b.End, wpItems[end].At, Vector3.zero, p.Aim, false);
            if (r < 0 && l < 0)
            {
                FlowParts(p, b, end);
                return;
            }
            bool joined = false;
            if (r >= 0 && l >= 0 && p.Weapon.Id != WeaponId.BloodLash)  // (a whip's in one hand, however near the other one comes)
            {
                Vector3 x = wpItems[r].X.normalized, off = wpItems[l].At - wpItems[r].At;
                joined = Vector3.Dot(x, wpItems[l].X.normalized) > 0.97f && (off - x * Vector3.Dot(off, x)).sqrMagnitude < 20f;
            }
            // Which way each hand's weapon points: its first part's way, or (an empty hand, a staff the same at both ends) what the hand is round
            int inR = -1, inL = -1;
            bool lit = false;  // (a blade shining: it's cutting)
            for (int i = 0; i < wpItems.Count; i++)
            {
                var w = wpItems[i];
                if (w.G == null || w.A < 0.5f || FlowFlies(w.G.Name) || FlowChain(w.G.Name) || w.G.Name == "BoStaff")
                    continue;
                lit |= w.Hot.A > 0.5f;
                var by = FlowNearest(b, w, r, l);
                if (inR < 0 && by == b.Right) inR = i;
                if (inL < 0 && by == b.Left) inL = i;
            }
            if (joined && inL >= 0 && inR >= 0 && inL != inR && wpItems[inL].G == wpItems[inR].G)
                joined = false;  // (one of a pair in each hand, side by side)
            if (joined)
            {
                if (!b.Joined)  // (a hand on each until now: both's from between them)
                {
                    FlowTake(b.Both, b.Right);
                    b.Both.P = (b.Right.P + b.Left.P) * 0.5f;
                    b.Both.At = (b.Right.At + b.Left.At) * 0.5f;
                }
                FlowStep(b.Both, (wpItems[r].At + wpItems[l].At) * 0.5f, wpItems[inR >= 0 ? inR : inL >= 0 ? inL : r].X.normalized, p.Aim, inR < 0 && inL < 0, lit);
            }
            else
            {
                if (r >= 0)
                    FlowStep(b.Right, wpItems[r].At, wpItems[inR >= 0 ? inR : r].X.normalized, p.Aim, inR < 0, lit);
                if (l >= 0)
                    FlowStep(b.Left, wpItems[l].At, wpItems[inL >= 0 ? inL : l].X.normalized, p.Aim, inL < 0, lit);
            }
            if (joined)
                FlowGrip(b, r, l, inR >= 0 ? inR : inL);
            b.Joined = joined;

            var hands = flowHands;
            if (joined)
            {
                hands[0] = wpItems[r].At; hands[1] = wpItems[l].At;
            }
            for (int i = 0; i < wpItems.Count; i++)
            {
                var w = wpItems[i];
                if (w.G != null && FlowFlies(w.G.Name))
                    w.At += b.End.Shift;
                else if (w.G != null && end >= 0 && FlowChain(w.G.Name) && (r >= 0 || l >= 0))
                {
                    // (a chain's link: its share of what holds it and of what flies at its end)
                    Vector3 to = wpItems[end].At;
                    float h = r >= 0 ? (w.At - (joined ? (wpItems[r].At + wpItems[l].At) * 0.5f : wpItems[r].At)).magnitude : 1e6f, f = (w.At - to).magnitude;
                    if (l >= 0 && !joined)
                        h = Mathf.Min(h, (w.At - wpItems[l].At).magnitude);
                    FlowHand by = joined ? b.Both : l < 0 || (r >= 0 && (w.At - wpItems[r].At).sqrMagnitude <= (w.At - wpItems[l].At).sqrMagnitude) ? b.Right : b.Left;
                    Vector3 at = w.At, x = w.X;
                    FlowMove(by, ref at, ref x);
                    w.At = Vector3.Lerp(at, w.At + b.End.Shift, h / Mathf.Max(0.01f, h + f));
                    w.X = Vector3.Lerp(x, w.X, h / Mathf.Max(0.01f, h + f)).normalized;
                }
                else
                {
                    var by = joined ? b.Both : w.Arm > 0 ? b.Right : w.Arm < 0 ? b.Left : FlowNearest(b, w, r, l);
                    if (joined)
                        w.At += b.Both.X * b.Slip[w.Arm > 0 ? 0 : w.Arm < 0 ? 1 : 2];
                    if (by != null && by.Frame == DrawnFrame)
                        FlowMove(by, ref w.At, ref w.X);
                    if (w.G != null && !FlowChain(w.G.Name))
                        w.Sx = FlowLength(b, w.G.Name, w.Sx, w.A);
                }
                wpItems[i] = w;
            }
            if (joined)  // (each hand's own, for when they part)
                for (int s = 0; s < 2; s++)
                {
                    var w = wpItems[s == 0 ? r : l];
                    var h = s == 0 ? b.Right : b.Left;
                    FlowTake(h, b.Both);
                    h.At = w.At;
                    h.P = hands[s];
                }
        }

        /// In both hands: where along the weapon each one is, and the weapon in them. A stance's grip isn't its moves', so into or out of one the hands
        /// slide along it (and it through them) from where they were.
        void FlowGrip(FlowBody b, int r, int l, int main)
        {
            if (b.Gripped == DrawnFrame)
                return;  // (drawn twice in a frame: as it was)
            bool slides = b.Joined && flowStance && DrawnFrame - b.Gripped <= 5;
            float keep = b.Joined && DrawnFrame - b.Gripped <= 5 ? Mathf.Exp(-FlowGripRate * Mathf.Clamp(Time.unscaledDeltaTime, 0f, 0.05f)) : 0f;
            for (int s = 0; s < 3; s++)
            {
                int i = s == 0 ? r : s == 1 ? l : main;
                float at = i < 0 ? 0f : Vector3.Dot(wpItems[i].At - b.Both.P, b.Both.X);
                b.Slip[s] = (b.Slip[s] + (slides && i >= 0 ? Mathf.Clamp(b.Grip[s] - at, -FlowGripMost, FlowGripMost) : 0f)) * keep;
                b.Grip[s] = at;
            }
            b.Gripped = DrawnFrame;
        }

        /// A pose without arms of its own (the model's hands hold it, or it floats): all of it goes as one.
        void FlowParts(Player p, FlowBody b, int end)
        {
            int lead = -1;
            for (int i = 0; i < wpItems.Count; i++)
                if (wpItems[i].A >= 0.5f && !FlowFlies(wpItems[i].G.Name) && !FlowChain(wpItems[i].G.Name) && lead < 0)
                    lead = i;
            if (lead >= 0)
                FlowStep(b.Both, wpItems[lead].At, wpItems[lead].X.normalized, p.Aim, false);
            for (int i = 0; i < wpItems.Count; i++)
            {
                var w = wpItems[i];
                if (FlowFlies(w.G.Name))
                    w.At += b.End.Shift;
                else if (lead >= 0 && !FlowChain(w.G.Name))
                {
                    FlowMove(b.Both, ref w.At, ref w.X);
                    w.Sx = FlowLength(b, w.G.Name, w.Sx, w.A);
                }
                wpItems[i] = w;
            }
        }

        /// The hand a part is in: the one nearest to it and to the line along it (null: neither, a mask on the head).
        FlowHand FlowNearest(FlowBody b, WpItem w, int r, int l)
        {
            float dr = r < 0 ? 1e6f : FlowFrom(w, wpItems[r].At), dl = l < 0 ? 1e6f : FlowFrom(w, wpItems[l].At);
            return w.G.Name == "BearMask" ? null : dr <= dl ? b.Right : b.Left;
        }

        static float FlowFrom(WpItem w, Vector3 hand)
        {
            Vector3 d = hand - w.At, x = w.X.normalized;
            return (d - x * Mathf.Clamp(Vector3.Dot(d, x), -30f, 30f)).magnitude + 0.6f * d.magnitude;
        }

        static void FlowTake(FlowHand to, FlowHand from)
        {
            to.P = from.P; to.X = from.X; to.Step = from.Step; to.At = from.At; to.To = from.To; to.Turn = from.Turn; to.TurnV = from.TurnV;
            to.Shift = from.Shift; to.ShiftV = from.ShiftV; to.Spin = from.Spin; to.Move = from.Move; to.Whole = from.Whole; to.Aim = from.Aim; to.Frame = from.Frame; to.Real = from.Real; to.Jumped = from.Jumped;
        }

        /// This frame's place from the look (`at`, along `x`; no `x`: a flying end): takes up a jump, and lets the last one run out.
        /// `either`: the same both ways round.
        void FlowStep(FlowHand h, Vector3 at, Vector3 x, float aim, bool either, bool lit = false)
        {
            if (h.Frame == DrawnFrame)
                return;  // (drawn twice in a frame: as it was)
            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0.0005f, 0.05f);
            bool flies = x.sqrMagnitude < 0.5f, seen = DrawnFrame - h.Frame <= 5;
            if (seen && either && Vector3.Dot(x, h.X) < 0f)
                x = x * -1f;
            if (!seen)
            {
                h.Jumped = false;
                h.Turn = h.TurnV = h.Shift = h.ShiftV = h.Spin = h.Move = h.Step = Vector3.zero;
                h.Whole = 0f;
            }
            else
            {
                // How the look's own pose moved: against the arena, or against your aim where that's less (you turning, it with you)
                float turned = MathX.WrapPi(aim - h.Aim);
                Vector3 step = at + x * FlowEnd - h.P - h.X * FlowEnd, by = step, was = h.Step;
                int gap = Time.frameCount - h.Real;  // (over 1: a hit-pause held the picture, the look went on)
                if (Mathf.Abs(turned) > 0.001f)
                {
                    Vector3 v = V3(0f, 0f, turned), with = at + x * FlowEnd - FlowTurn(h.P + h.X * FlowEnd, v);
                    if (with.sqrMagnitude < step.sqrMagnitude)
                    {
                        by = with;
                        h.At = FlowTurn(h.At, v);
                        h.To = FlowTurn(h.To, v);
                        h.Turn = FlowTurn(h.Turn, v); h.Shift = FlowTurn(h.Shift, v);
                    }
                }
                float far = by.magnitude, last = was.magnitude;
                bool carriesOn = !flowStance && (Vector3.Dot(by, was) > 0.4f * far * last && far < last * 1.6f + 6f || (by - was).sqrMagnitude < flowJump * flowJump
                    || (h.Jumped || gap > 1) && far < FlowSwing * gap || flies && last > 15f && far < FlowFlight);
                float k = lit ? FlowCut : Mathf.Lerp(FlowRest, FlowCut, far / dt / FlowCutSpeed);
                if (far > (flowStance ? 3f : flowJump * 0.6f) && !carriesOn)
                {
                    h.Jumped = true;
                    // From where it was shown, going on as it went
                    Vector3 spin = Vector3.zero;
                    if (!flies)
                    {
                        spin = h.Spin * FlowKeep;
                        if (spin.magnitude > FlowKeepMost)
                            spin = spin.normalized * FlowKeepMost;
                        h.Turn = FlowBetween(x, FlowTurn(h.To, spin * dt));
                    }
                    h.TurnV = spin;
                    Vector3 move = h.Move * FlowKeep;
                    h.Shift = h.At + move * dt - FlowTurn(at, h.Turn);
                    h.ShiftV = move;
                    h.Whole = h.Turn.magnitude;
                }
                else
                {
                    if (h.Jumped)  // (now it shows how fast the new move goes: into it from the speed it had)
                    {
                        h.Jumped = false;
                        if (flies)
                            h.ShiftV -= by * (FlowGather / dt);
                        else
                            h.TurnV -= FlowBetween(h.X, x) * (FlowGather / dt);
                    }
                    FlowSettle(ref h.Turn, ref h.TurnV, k, dt);
                    FlowSettle(ref h.Shift, ref h.ShiftV, k, dt);
                }
                h.Step = by / Mathf.Max(1, gap);
            }
            Vector3 shownAt = at, shownX = x, turnAt = h.At, turnX = h.To;
            h.Frame = DrawnFrame; h.Real = Time.frameCount;
            h.P = at; h.X = x; h.Aim = aim;
            FlowMove(h, ref shownAt, ref shownX);
            if (seen)
            {
                h.Spin = flies ? Vector3.zero : FlowBetween(turnX, shownX) / dt;
                h.Move = (shownAt - turnAt) / dt;
                if (h.Move.magnitude > 400f)
                    h.Move = h.Move.normalized * 400f;
            }
            h.At = shownAt; h.To = shownX;
        }

        /// A place and a direction as shown: turned round the body and shifted by what's left of the last jump, a big turn over the shoulder.
        void FlowMove(FlowHand h, ref Vector3 at, ref Vector3 x)
        {
            if (h.Turn.sqrMagnitude > 1e-6f)
            {
                at = FlowTurn(at, h.Turn);
                x = FlowTurn(x, h.Turn);
            }
            float up = 0f;
            if (h.Whole > 0.9f)
            {
                float u = Mathf.Clamp01(h.Turn.magnitude / h.Whole);
                up = FlowLift * Mathf.Clamp01((h.Whole - 0.9f) / 1.6f) * 4f * u * (1f - u);
            }
            at += h.Shift;
            if (up > 0.001f)
            {
                Vector3 shown = FlowTurn(h.X, h.Turn), side = V3(shown.y, -shown.x, 0f);
                if (side.sqrMagnitude > 0.01f)
                {
                    side = side.normalized * up;
                    at = FlowTurn(at, side);
                    x = FlowTurn(x, side);
                }
            }
        }

        /// A part's length as shown (`sx`), a jump in it run out as the pose's is.
        float FlowLength(FlowBody b, string part, float sx, float a)
        {
            if (a < 0.5f)
                return sx;
            int now = DrawnFrame;
            // (x: what's left of the jump; y: the look's length last; z: when)
            if (b.Long.TryGetValue(part, out var v) && now - v.z <= 5f)
            {
                if ((int)v.z == now)
                    return sx + v.x;
                v.x *= Mathf.Exp(-Time.unscaledDeltaTime * 22f);
                if (Mathf.Abs(sx - v.y) > 0.18f * Mathf.Max(sx, v.y))
                    v.x += v.y - sx;
            }
            else
                v.x = 0f;
            v.y = sx; v.z = now;
            b.Long[part] = v;
            return Mathf.Max(0.05f, sx + v.x);
        }

        /// A spring that runs out without swinging past.
        static void FlowSettle(ref Vector3 x, ref Vector3 v, float k, float dt)
        {
            float e = Mathf.Exp(-k * dt);
            Vector3 c = v + x * k;
            x = (x + c * dt) * e;
            v = (v - c * (k * dt)) * e;
        }

        /// `v` turned by `by` (an axis as long as the angle).
        static Vector3 FlowTurn(Vector3 v, Vector3 by)
        {
            float a = by.magnitude;
            if (a < 1e-5f)
                return v;
            Vector3 n = by / a;
            float c = Mathf.Cos(a), s = Mathf.Sin(a);
            return v * c + Vector3.Cross(n, v) * s + n * (Vector3.Dot(n, v) * (1f - c));
        }

        /// The turn that takes `a` to `b`: the short way, round the upright for a half turn.
        static Vector3 FlowBetween(Vector3 a, Vector3 b)
        {
            Vector3 n = Vector3.Cross(a, b);
            float s = n.magnitude, c = Vector3.Dot(a, b);
            float ang = Mathf.Atan2(s, c);
            if (ang < 1e-5f)
                return Vector3.zero;
            if (s < 0.05f)
                return V3(0f, 0f, ang);
            return n * (ang / s);
        }
    }
}
