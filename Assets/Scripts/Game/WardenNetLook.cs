using UnityEngine;

namespace Arena
{
    /// How the Warden's net looks (Core/WardenNet.cs).
    ///   shadow   on the floor where it comes down, from the throw on: a red ring as wide as the net, inside it the net's own shadow growing and
    ///            darkening as it falls, and brackets closing in on the ring that meet it as it lands.
    ///   net      from the Warden's hand, high over the arena and spinning open to its full width, then down. Whoever is under it: it pulls tight
    ///            round each of them. Nobody: it lies there flat and fades. Top-down from above, in the 3D view a model (MsYardNet, WardenYard.cs).
    ///   HUD      "GET OUT!" under the shadow while you're in it, "MISSED" under an empty net, and the boss bar's note (HudBossBars.cs).
    /// Preview: HOLDNET=<s> shot.sh x hud 10 1 2 (ShotHoldingCell.cs).
    public partial class ArenaApp
    {
        static readonly Rgba NetCol = new Rgba(0.8f, 0.68f, 0.45f), NetLead = new Rgba(0.5f, 0.52f, 0.56f);
        const int NetKnots = 16, NetRows = 5;  // knots round it, and rows of meshes from its middle to its rim
        const float NetSky = 260f, NetPull = 0.24f;  // the top of its flight; how long it takes to pull tight round the ones it caught

        /// The net in the air: where it is, how high, how wide it has opened and how far it has turned.
        static void NetFlightPose(WardenNet n, out V2 at, out float z, out float r, out float turn)
        {
            float k = Mathf.Clamp01(n.T / Game.NetFlight), go = 1f - Mathf.Clamp01(k / 0.62f);
            at = V2.Lerp(n.From, n.At, 1f - go * go);
            float fall = Mathf.Clamp01((k - 0.42f) / 0.58f);
            z = k < 0.42f ? Mathf.Lerp(46f, NetSky, Mathf.Sin(k / 0.42f * MathX.Pi / 2f)) : NetSky * (1f - fall * fall);
            r = Mathf.Lerp(9f, Game.NetR, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((k - 0.06f) / 0.62f)));
            turn = 4.5f * (1f - (1f - k) * (1f - k));
        }

        /// On the floor, under everyone.
        void DrawNetShadow(WardenState w, float t)
        {
            var n = w.Net;
            if (n == null)
                return;
            float r = Game.NetR, since = n.T - Game.NetFlight;
            if (since >= 0f)
            {
                float left = n.Caught.Count > 0 ? 1f - Mathf.Clamp01(since / NetPull) : 1f - Mathf.Clamp01(since / Game.NetLie);
                Circle(n.At, r * (n.Caught.Count > 0 ? left : 1f), CageShade.WithAlpha(0.3f * left), 48);
                return;
            }
            NetFlightPose(n, out _, out _, out float wide, out float turn);
            float k = Mathf.Clamp01(n.T / Game.NetFlight), dark = 0.5f + 0.5f * k, rr = Mathf.Max(r * 0.62f, wide);
            Circle(n.At, r, CageSet.WithAlpha(0.24f + 0.1f * k), 56);  // (red underneath, or a shadow hardly shows on a dark floor)
            for (int q = 0; q < 5; q++)  // the shadow, soft at its edge
                Circle(n.At, rr * (1.04f - q * 0.08f), CageShade.WithAlpha(0.14f * dark), 48);
            NetFlat(n.At, rr, turn, CageShade.WithAlpha(0.85f * dark), 5f, false);
            NetRing(n, k, turn, 1f);
        }

        /// The ring to be out of, and the brackets that meet it as the net lands.
        void NetRing(WardenNet n, float k, float turn, float a)
        {
            Arc(n.At, Game.NetR, 4.5f, CageSet.WithAlpha(0.95f * a), 72);
            for (int q = 0; q < 6; q++)
                Arc(n.At, Game.NetR + 6f + 74f * (1f - k), 5f, CageSet.WithAlpha((0.45f + 0.5f * k) * a), 8, turn * 0.4f + q * MathX.Tau / 6f - 0.17f, 0.34f);
        }

        /// Over the bodies: the net itself.
        void DrawWardenNet(float t)
        {
            var n = game.TheWarden()?.Warden?.Net;
            if (n == null)
                return;
            float since = n.T - Game.NetFlight;
            if (since < 0f)
            {
                NetFlightPose(n, out V2 at, out float z, out float r, out float turn);
                if (Pv3D && PvModelBegin(n.At + YardToMe * (Game.NetR + 160f)))  // the ring again, faint, over the walls that hide some of it
                {
                    NetRing(n, Mathf.Clamp01(n.T / Game.NetFlight), turn, 0.4f);
                    PvModelEnd();
                }
                if (MsYardNet(0, at, z, r, 16f + r * 0.32f, turn, 1f, t))
                    return;
                float near = 1f + z / 700f;  // (from above: the higher, the closer to you)
                for (float f = 0f; f < 1f; f += 0.05f)  // the rope trailing back to his hand
                    Circle(V2.Lerp(n.From, at, f), 1.8f, NetCol.WithAlpha(0.5f), 6);
                NetFlat(at, r * near, turn, CageShade.WithAlpha(0.35f), 4f, true);
                NetFlat(at, r * near, turn, NetCol.WithAlpha(1f - 0.45f * Mathf.Clamp01(z / NetSky)), 2f, true);
                return;
            }
            const float turned = 4.5f;
            if (n.Caught.Count == 0)
            {
                float a = 1f - Mathf.Clamp01(since / Game.NetLie);
                a = 1f - (1f - a) * (1f - a);
                if (MsYardNet(0, n.At, 0f, Game.NetR, 3f + 48f * Mathf.Exp(-since * 16f), turned, a, 0f))
                    return;
                NetFlat(n.At, Game.NetR, turned, NetCol.WithAlpha(a), 2f, true);
                return;
            }
            float pull = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(since / NetPull));
            for (int i = 0; i < n.Caught.Count; i++)
            {
                Player p;
                if (!game.Players.TryGetValue(n.Caught[i], out p) || Game.InCellZone(p.Disp))
                    continue;
                float squirm = Mathf.Sin(t * 14f + i * 2f) * 0.05f * pull;
                V2 at = V2.Lerp(n.At, p.Disp, pull);
                if (MsYardNet(1 + i, at, 0f, Mathf.Lerp(Game.NetR, p.Def.BodyR + 9f, pull), Mathf.Lerp(40f, 74f, pull), turned + squirm, 1f, t))
                    continue;
                float r = Mathf.Lerp(Game.NetR, p.Def.BodyR + 8f, pull);
                NetFlat(at, r, turned + squirm, CageShade.WithAlpha(0.5f), 2.6f, true);
                NetFlat(at, r, turned + squirm, NetCol, 1.3f, true);
            }
        }

        /// The angle of knot `k` in row `row` of a net turned by `turn` (every other row sits between the knots of the last: the meshes are diamonds),
        /// and how far out that row is (0..1).
        static float NetAngle(float turn, int row, int k) => turn + (k + (row & 1) * 0.5f) * MathX.Tau / NetKnots;
        static float NetOut(int row) => Mathf.Pow(row / (float)NetRows, 0.8f);

        /// A round net from above, a lead weight at each knot of its rim.
        void NetFlat(V2 c, float r, float turn, Rgba col, float w, bool weights)
        {
            for (int row = 1; row <= NetRows; row++)
                for (int k = 0; k < NetKnots; k++)
                {
                    V2 knot = c + V2.FromAngle(NetAngle(turn, row, k)) * (r * NetOut(row));
                    if (row == 1)
                        Line(c, knot, w * 0.8f, col);
                    else
                        for (int s = 0; s < 2; s++)  // to the two it hangs from
                            Line(c + V2.FromAngle(NetAngle(turn, row - 1, k + s - ((row & 1) == 0 ? 1 : 0))) * (r * NetOut(row - 1)), knot, w, col);
                    if (row < NetRows)
                        continue;
                    Line(knot, c + V2.FromAngle(NetAngle(turn, row, k + 1)) * r, w * 1.4f, col);
                    if (weights)
                        Circle(knot, w * 1.9f, col.Mix(NetLead, 0.6f).WithAlpha(col.A), 10);
                }
        }

        /// HUD: what to do about its shadow, or that it missed.
        void DrawNetTag(WardenState w)
        {
            var n = w.Net;
            var me = game.Me;
            if (n == null || me == null)
                return;
            bool down = Game.NetDown(n);
            if (down ? n.Caught.Count > 0 : me.Downed || me.Pos.FartherThan(n.At, Game.NetR))
                return;
            V2 at = ToUi(n.At + UnrotateView(new V2(0f, Game.NetR)));  // (under its near edge, clear of the net)
            var ink = down ? (Color)CrtStyle.Good : CrtStyle.StatDamage;
            float a = down ? 1f - Mathf.Clamp01((n.T - Game.NetFlight) / Game.NetLie) : 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 26f);
            Ui.Shadowed(new Rect(at.X - 120f, at.Y + 8f, 240f, 28f), down ? "MISSED" : "GET OUT!", 22, ink.WithAlpha(a));
        }
    }
}
