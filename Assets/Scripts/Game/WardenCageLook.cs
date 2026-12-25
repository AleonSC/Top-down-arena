using UnityEngine;

namespace Arena
{
    /// How the Warden's cage drop looks (Core/WardenCage.cs): the shadow growing on the floor, its ring turning red once it stands still, the
    /// cage from above in Top-down (standing in the 3D view: MsYardCage, Views/Models/WardenYard.cs), the ring round it that runs down as it
    /// opens, and what to do about it written over it.
    public partial class ArenaApp
    {
        static readonly Rgba CageShade = new Rgba(0.02f, 0.02f, 0.04f), CageAim = new Rgba(1f, 0.74f, 0.3f), CageSet = new Rgba(1f, 0.28f, 0.22f), CageSteel = new Rgba(0.66f, 0.72f, 0.84f);

        /// How high over the floor a cage is, 0 down to 1 out of sight (above 1: not on its way yet).
        static float CageHeight(WardenCage c)
        {
            if (!Game.CageDown(c))
            {
                float left = (Game.CageWarn - c.T) / YardCageFall;
                return left > 1f ? 2f : 1f - (1f - left) * (1f - left);
            }
            float up = c.Prisoner == 0 ? Mathf.Clamp01(c.Up / Game.CageUpTime) : 0f;
            return up * up;
        }

        /// On the floor, under everyone; in the 3D view the cages too.
        void DrawWardenCages(WardenState w, float t)
        {
            for (int i = 0; i < w.Cages.Count; i++)
            {
                var c = w.Cages[i];
                float r = Game.CageR, high = CageHeight(c);
                if (!Game.CageDown(c))
                {
                    float k = Mathf.Clamp01(c.T / Game.CageWarn);
                    bool set = c.T >= Game.CageWarn - Game.CageLock;
                    var ink = set ? CageSet : CageAim;
                    for (int q = 0; q < 4; q++)  // the shadow, soft at its edge
                        Circle(c.Pos, r * (0.35f + 0.65f * k) * (1.12f - q * 0.1f), CageShade.WithAlpha(0.09f + 0.1f * k), 32);
                    Arc(c.Pos, r, set ? 4f : 2.5f, ink.WithAlpha(set ? 0.95f : 0.6f), 48);
                    for (int q = 0; q < 4; q++)  // brackets closing in as it comes
                        Arc(c.Pos, r + 8f + 34f * (1f - k), 4f, ink.WithAlpha(0.8f), 8, t * (set ? 0f : 1.4f) + q * MathX.Pi / 2f - 0.28f, 0.56f);
                    if (set)
                        Circle(c.Pos, r, CageSet.WithAlpha(0.14f), 40);
                }
                else
                {
                    float fade = 1f - high;
                    Circle(c.Pos, r + 4f, CageShade.WithAlpha(0.3f * fade), 40);
                    if (c.Prisoner != 0)
                    {
                        Arc(c.Pos, r + 11f, 2f, CageShade.WithAlpha(0.7f), 56);
                        Arc(c.Pos, r + 11f, 4.5f, YardGold.WithAlpha(0.95f), 56, -MathX.Pi / 2f, MathX.Tau * Mathf.Clamp01(c.Left / Game.CageHold));
                    }
                }
                if (Pv3D && high <= 1f)
                {
                    float amber = c.Prisoner != 0 ? 0.45f + 0.35f * Mathf.Sin(t * 6f) : 0f, since = c.T - Game.CageWarn;
                    float shake = Game.CageDown(c) && since < 0.45f ? 4f * Mathf.Sin(since * 40f) * (1f - since / 0.45f) : 0f;
                    if (!MsYardCage(i, c.Pos, high * YardCageSky, amber, Mathf.Clamp01((1f - high) * 4f), shake))
                        DrawCageTop(c, high);
                }
            }
        }

        /// Top-down: the cages over whoever's in them.
        void DrawCageTops(WardenState w)
        {
            if (!Pv3D)
                foreach (var c in w.Cages)
                    if (CageHeight(c) <= 1f)
                        DrawCageTop(c, CageHeight(c));
        }

        /// A cage from above: its hoop, the bars over the top and the ring they meet at; bigger and fainter the higher it is.
        void DrawCageTop(WardenCage c, float high)
        {
            float r = Game.CageR * (1f + 0.9f * high), a = 1f - 0.85f * high;
            var bar = c.Prisoner != 0 ? CageSteel.Mix(YardGold, 0.35f) : CageSteel;
            const int bars = 12;
            for (int pass = 0; pass < 2; pass++)
            {
                var ink = pass == 0 ? CageShade.WithAlpha(0.75f * a) : bar.WithAlpha(a);
                float w = pass == 0 ? 6f : 3f;
                for (int k = 0; k < bars; k++)
                {
                    V2 d = V2.FromAngle((k + 0.5f) * MathX.Tau / bars);
                    Line(c.Pos + d * (r * 0.16f), c.Pos + d * r, w, ink);
                }
                Arc(c.Pos, r * 0.58f, w * 0.8f, ink, 40);
                Arc(c.Pos, r, w + 2f, ink, 56);
            }
            Circle(c.Pos, r * 0.16f, CageShade.WithAlpha(0.9f * a), 16);
            Circle(c.Pos, r * 0.12f, bar.WithAlpha(a), 16);
        }

        /// HUD: over a cage with somebody in it, how to open it.
        void DrawCageTags(WardenState w)
        {
            var me = game.Me;
            foreach (var c in w.Cages)
            {
                if (c.Prisoner == 0)
                    continue;
                bool mine = me != null && c.Prisoner == me.Id;
                V2 at = ToUi(c.Pos);
                Ui.Shadowed(new Rect(at.X - 160f, at.Y - (Game.CageR + 46f) * UiWorldScale, 320f, 20f), mine ? "CAGED  ·  ABILITIES OPEN IT SOONER" : "SHOOT THE CAGE OPEN", 14,
                    ((Color)YardGold.ToColor()).WithAlpha(0.85f + 0.15f * Mathf.Sin(Time.unscaledTime * 8f)));
            }
        }
    }
}
