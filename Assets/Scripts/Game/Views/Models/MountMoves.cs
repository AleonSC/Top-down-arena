using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The reworked shoulder mounts in the 3D view (rules: a file per mount in Core/; what was picked: Docs/CallingWeaponsRework.md): a little machine on the right shoulder that moves
    /// the body it stands on.
    ///   - What they share: where the mount is and points (CwMount, MtOf), how the body goes with it over whatever its own gun has it doing (MtBody, MtStep: HeroBlender.cs), and the machine
    ///     on its pad and arm (MtMachine).
    ///   - Each mount: its model in MtMachine, and its effects in a file of its own (MittMoves.cs: the Flak Mount; WireMoves.cs: the Lifeline Tether; ScorpionMoves.cs: the Shoulder Minigun), called from CwDraw.
    public partial class ArenaApp
    {
        static readonly Rgba MnSteel = new Rgba(0.36f, 0.4f, 0.47f), MnBright = new Rgba(0.66f, 0.71f, 0.79f), MnDark = new Rgba(0.13f, 0.14f, 0.18f), MnRed = new Rgba(1f, 0.3f, 0.3f), MnBlue = new Rgba(0.45f, 0.68f, 1f);
        static readonly Vector3 MtPad = new Vector3(-3.5f, 10.5f, 43f);  // the figure's units, on its chest

        sealed class CwMount
        {
            public CallingId Is;
            public float Clock = -9f, Spin, Heat;              // Heat: 0-1, how full or hot it is
            public float KickT = -9f, KickK, WindT = -9f, LetT = -9f;  // when it last jolted (and how hard), began to wind up, let go
            public Vector2 KickWay;                            // the way that jolt pushed, the figure's frame
            public float Turn, TurnPace, Look;                 // the lights' turn round it, rad and rad/s; the way it points off the aim, rad
            public Vector3 Off, At, Hub;                       // off its pad, the figure's units; where it is, and where its lights go round, in the arena
            public readonly List<MtLight> Lights = new List<MtLight>();
            public Vector3 Face = new Vector3(1f, 0f, 0f);     // the Scorpion: the way its barrels point, the figure's frame
            public float StingT = -9f, OutT = -9f; public int StingIn;  // ...when its sting began, when it flung them, and whom
            public int Lows;                                   // the Live Wire: how many times this jump rope has come down
            public float Odd;                                  // s its lights and Player.CallingN have not agreed
        }
        readonly Dictionary<int, CwMount> cwMounts = new Dictionary<int, CwMount>();

        /// Has this file's mount on its shoulder (not the view from above's: SoldierCallingsLook.cs).
        bool MtHas(Player p) => In3D && msOn && HeroBlender && p != null && p.Kit == Kit.Soldier && !p.Downed && !PwLone && (Game.CallingNow(p) == CallingId.FlakMount || Game.CallingNow(p) == CallingId.LifelineTether || Game.CallingNow(p) == CallingId.ShoulderMinigun);

        bool MtFigure(Player p) => MtHas(p) && !IsChicken(p) && !Game.FoamOn(p) && !Game.RocketOn(p) && !Game.TankOn(p);

        CwMount MtOf(Player p)
        {
            if (!cwMounts.TryGetValue(p.Id, out var m))
                cwMounts[p.Id] = m = new CwMount();
            float now = KtClock;
            if (now == m.Clock)
                return m;
            var c = Game.CallingNow(p);
            float dt = Mathf.Clamp(now - m.Clock, 0f, 0.1f);
            if (now < m.Clock || now - m.Clock > 0.4f || m.Is != c)  // (out of sight till now)
            {
                m.Is = c; m.Lights.Clear(); m.Look = 0f; m.Turn = 0f; m.KickT = m.WindT = m.LetT = m.StingT = m.OutT = -9f;
                m.At = m.Hub = Vector3.zero;
                dt = 0f;
            }
            m.Clock = now;
            m.Look += MathX.WrapPi(MathX.WrapPi(p.MountAim - p.Aim) - m.Look) * (1f - Mathf.Exp(-16f * dt));
            Vector3 at = MtArena(p, MtPad + m.Off);
            if (m.At.sqrMagnitude < 0.01f)
                m.Hub = at;
            m.At = at;
            switch (c)
            {
                case CallingId.FlakMount: MtMitt(p, m, now, dt); break;
                case CallingId.LifelineTether: WrStep(p, m, now, dt); break;
                case CallingId.ShoulderMinigun: SpStep(p, m, now, dt); break;
            }
            return m;
        }

        /// A place on the figure (its units), in the arena: as it stands, without what its chest is doing.
        static Vector3 MtArena(Player p, Vector3 at) => TgArena(p, at * (p.Def.BodyR / 18f * MsHeroU));

        void MtJolt(CwMount m, Player p, V2 push, float k)
        {
            V2 dir = V2.FromAngle(p.Aim);
            m.KickT = KtClock; m.KickK = k;
            m.KickWay = new Vector2(push.Dot(dir), push.Dot(new V2(-dir.Y, dir.X)));
        }

        /// How much of the last jolt is left, 0-1: at once, then eased back.
        float MtJolted(CwMount m)
        {
            float a = KtClock - m.KickT;
            return a < 0f || a > 0.3f ? 0f : m.KickK * (a < 0.03f ? a / 0.03f : 1f - KtSoft((a - 0.03f) / 0.27f));
        }

        /// Its body with the mount's moves on top of its own (BmHero): rocked by every jolt; a pitcher's wind-up and throw.
        BmBone MtBody(Player p, BmBone root)
        {
            if (!MtFigure(p))
                return root;
            var m = MtOf(p);
            float k = MtJolted(m), wind = MtWound(m), let = MtLet(m);
            float pitch = 0.13f * k * m.KickWay.x - 0.3f * wind + 0.44f * let, roll = 0.13f * k * m.KickWay.y, yaw = 0.16f * k * (m.KickWay.y > 0f ? 1f : -1f) + 0.62f * wind - 0.58f * let;
            return root.Turn(new Vector3(0f, 0f, 17.5f), pitch, yaw, roll, new Vector3(2f * k * m.KickWay.x - 2.5f * wind + 4f * let, 2f * k * m.KickWay.y, -2.2f * k - 2f * wind - 3.5f * let));
        }

        /// ...and its feet: each jolt taken on the foot behind it, the front knee up in the wind-up, then the long step into the throw.
        Vector3 MtStep(Player p, int side)
        {
            if (!MtFigure(p))
                return Vector3.zero;
            var m = MtOf(p);
            float k = MtJolted(m), wind = MtWound(m), a = KtClock - m.LetT;
            bool back = side > 0 == m.KickWay.y > 0f;
            Vector3 by = back ? new Vector3(5f * m.KickWay.x, 5f * m.KickWay.y, 0f) * k : Vector3.zero;
            if (side < 0)
            {
                by += new Vector3(4f, 0f, 13f) * wind;
                if (a >= 0f && a < 0.6f)
                    by += new Vector3(13f, 0f, 0f) * (KnUp(a / 0.07f) * (1f - KtSoft((a - 0.3f) / 0.3f))) + new Vector3(0f, 0f, 5f) * Mathf.Sin(MathX.Pi * Mathf.Clamp01((a - 0.3f) / 0.3f));
            }
            else if (a >= 0.04f && a < 0.5f)
                by += new Vector3(-4f, 0f, 6f * Mathf.Sin(MathX.Pi * Mathf.Clamp01((a - 0.04f) / 0.46f)));
            return by;
        }

        float MtWound(CwMount m)
        {
            float a = KtClock - m.WindT, b = KtClock - m.LetT;
            return m.LetT >= m.WindT ? b < 0f || b > 0.09f ? 0f : 1f - KtSoft(b / 0.09f) : a < 0f || a > 1.2f ? 0f : KtSoft(a / 0.36f);
        }

        float MtLet(CwMount m)
        {
            float a = KtClock - m.LetT;
            return a < 0f || a > 0.55f ? 0f : KnUp(a / 0.1f) * (1f - KtSoft((a - 0.16f) / 0.39f));
        }

        /// A place on a turned figure: `p` from `c`, along the machine's own axes.
        void MtTube(Vector3 a, Vector3 b, float ra, float rb, Rgba col, int sides = 12, bool lit = true)
        {
            Vector3 ax = (b - a).normalized, u = Vector3.Cross(ax, Mathf.Abs(ax.z) < 0.9f ? Vector3.forward : Vector3.right).normalized;
            MsTube(a, b, ax, u, Vector3.Cross(ax, u), ra, rb, sides, col, lit);
        }

        /// The machine on its shoulder, drawn with the figure (BmHero, on `chest`): the pad, the arm when it reaches out, and itself.
        void MtMachine(Player p, BmBone chest)
        {
            if (!MtFigure(p))
                return;
            var m = MtOf(p);
            float gloss = msGloss;
            msGloss = 0.7f;
            Vector3 pad = chest.At(MtPad), c = pad + m.Off, x = chest.X, y = chest.Y, z = chest.Z;
            MsBox(pad - z * 5.2f - x * 0.5f, x, y, z, new Vector3(4.6f, 3.6f, 1.2f), 0.6f, MnDark);
            MsBlob(pad - z * 3.4f, x, y, z, 2.8f, 2.8f, 2.2f, MnBright);
            bool tail = m.Is == CallingId.ShoulderMinigun;  // (its own arm: SpMachine)
            if (m.Off.magnitude > 2f && !tail)
            {
                Vector3 mid = (pad + c) * 0.5f + new Vector3(-6f, 3f, 5f);
                MtTube(pad, mid, 1.7f, 1.4f, MnSteel);
                MsBlob(mid, x, y, z, 2.3f, 2.3f, 2.3f, CwAmber);
                MtTube(mid, c, 1.4f, 1.3f, MnSteel);
            }
            Vector3 w = new Vector3(Mathf.Cos(m.Look), Mathf.Sin(m.Look), 0.15f + 0.45f * (m.Is == CallingId.LifelineTether ? 0f : 1f - MtLet(m))).normalized;
            if (tail)
                w = m.Face;
            Vector3 s = Vector3.Cross(Vector3.forward, w).normalized, u = Vector3.Cross(w, s);
            switch (m.Is)
            {
                case CallingId.ShoulderMinigun: SpMachine(m, pad, c, x, y, z, w, s, u); break;
                case CallingId.FlakMount:
                {
                    float snap = Mathf.Clamp01(1f - (KtClock - m.KickT) / 0.16f);  // (the fingers shut on each one)
                    Rgba glow = MnRed.Mix(MnBlue, m.Heat);
                    MsBlob(c, w, s, u, 3.8f, 3.8f, 3.8f, MnSteel);
                    MtTube(c + w * 2f, c + w * 5.5f, 3f, 4.6f, MnDark);
                    for (int i = 0; i < 4; i++)
                    {
                        float a = i * MathX.Tau / 4f + 0.78f + m.Spin, open = 5.4f + 1.7f * m.Heat + 2f * MtWound(m) - 2.6f * snap + 2.5f * MtLet(m);
                        Vector3 d = s * Mathf.Cos(a) + u * Mathf.Sin(a), joint = c + w * 7f + d * open;
                        MtTube(c + w * 4f + d * 3.6f, joint, 1.1f, 0.9f, MnBright);
                        MtTube(joint, joint + w * 5f - d * (1.6f + 1.6f * snap), 0.9f, 0.35f, glow);
                    }
                    MsBlob(c + w * 5.8f, w, s, u, 2.2f, 2.2f, 2.2f, MnBlue.Mix(CwWhite, m.Heat), false);
                    break;
                }
                case CallingId.LifelineTether:  // a reel, its cable out through a nozzle
                {
                    MsBlob(c, w, s, u, 4f, 3.6f, 3.6f, MnSteel);
                    MtTube(c - s * 4.6f, c + s * 4.6f, 3.1f, 3.1f, MnDark);
                    MtTube(c - s * 2.6f, c + s * 2.6f, 3.7f, 3.7f, WrGreen.Mix(MnSteel, 0.35f));
                    for (int i = 0; i < 3; i++)
                    {
                        float a = m.Spin + i * MathX.Tau / 3f;
                        Vector3 d = (w * Mathf.Cos(a) + u * Mathf.Sin(a)) * 3.6f;
                        MtTube(c - s * 5f + d, c + s * 5f + d, 0.6f, 0.6f, MnBright, 6);
                    }
                    MtTube(c + w * 2f, c + w * 8f, 2f, 1.3f, MnBright);
                    MsBlob(c + w * 9f, w, s, u, 1.9f, 1.9f, 1.9f, WrGreen.Mix(CwWhite, 0.4f + 0.5f * m.Heat), false);
                    break;
                }
            }
            msGloss = gloss;
        }
    }
}
