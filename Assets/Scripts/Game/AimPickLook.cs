using UnityEngine;

namespace Arena
{
    public partial class ArenaApp
    {
        static readonly Rgba AimGhost = new Rgba(0.44f, 0.69f, 0.94f), AimGhostFoe = new Rgba(1f, 0.42f, 0.36f), AimGhostAlly = new Rgba(0.45f, 0.95f, 0.6f);

        /// The aim pick's setting: Settings → Gameplay → "Aim abilities first" (PlayerPrefs "aim_picks", on by default).
        bool aimPicks = true;

        void LoadAimPicks() => aimPicks = PlayerPrefs.GetInt("aim_picks", 1) == 1;

        void SetAimPicks(bool on)
        {
            aimPicks = on;
            PlayerPrefs.SetInt("aim_picks", on ? 1 : 0);
            PlayerPrefs.Save();
            if (!on)
                game.CancelPicks();
        }

        /// Over the floor, while a ghost is up (Game.AimPickSlot, AimPick.cs): the dashed reach ring round you, a dotted tether
        /// to the ghost, and the ghost itself: the ring of what lands (a spot), the player or enemy it would go to, where a dash
        /// would put you, or the lane the Airstrike's jet will fly.
        void DrawAimPick(Player me, float t)
        {
            int slot = game.AimPickSlot;
            if (slot < 0)
                return;
            var spec = Game.AimSpecOf(me.Slots[slot].Id);
            float pulse = fxOn ? 0.5f + 0.5f * Mathf.Sin(t * 6f) : 0.5f;
            float spin = fxOn ? t * 0.25f : 0f;
            Rgba col = spec.Shape == Game.AimShape.Foe ? AimGhostFoe : spec.Shape == Game.AimShape.Ally || spec.Shape == Game.AimShape.Mate ? AimGhostAlly : AimGhost;
            if (spec.Range > 0f)
            {
                const int dashes = 64;
                for (int i = 0; i < dashes; i++)
                    Arc(me.Disp, spec.Range, 1.3f, col.WithAlpha(0.3f), 3, spin * 0.5f + i * MathX.Tau / dashes, MathX.Tau / dashes * 0.45f);
            }
            V2 at = game.AimPickSpot(me, me.AimAt);
            float ringR;
            switch (spec.Shape)
            {
                case Game.AimShape.Ally:
                case Game.AimShape.Mate:
                {
                    var q = game.AimPickAlly(me, me.AimAt);
                    if (q == null)
                    {
                        AimCross(me.AimAt, 10f, col.WithAlpha(0.5f));
                        return;  // nobody to send it to (it falls back on its own rule)
                    }
                    at = q.Disp;
                    ringR = q.Def.BodyR + 10f + 2f * pulse;
                    Circle(at, ringR, col.WithAlpha(0.14f), 28);
                    Arc(at, ringR, 3f, col.WithAlpha(0.95f), 28);
                    IndWall(at, ringR, 12f, col.WithAlpha(0.55f));  // (the 3D view: standing, Views/Models/Indicators.cs)
                    for (int k = 0; k < 4; k++)
                        Arc(at, ringR + 7f, 2f, col.WithAlpha(0.8f), 4, -spin * 3f + k * MathX.Tau / 4f, 0.5f);
                    break;
                }
                case Game.AimShape.Foe:
                {
                    var e = game.AimPickFoe(me, me.AimAt);
                    if (e == null)
                    {
                        AimCross(me.AimAt, 10f, col.WithAlpha(0.5f));
                        return;
                    }
                    at = e.Disp;
                    ringR = e.Radius + 8f + 2f * pulse;
                    Arc(at, ringR, 2.5f, col.WithAlpha(0.95f), 32);
                    IndWall(at, ringR, 12f, col.WithAlpha(0.45f));
                    if (Ef3D)
                        IndHold(at, ringR + 6f, 2.5f, col.WithAlpha(0.95f), 6, spin * 2f - 0.2f, 4, 0.4f);
                    for (int k = 0; k < 4 && !Ef3D; k++)  // the reticle's four ticks, turning
                    {
                        V2 d = V2.FromAngle(spin * 2f + k * MathX.Tau / 4f);
                        Line(at + d * (ringR + 3f), at + d * (ringR + 12f), 2.5f, col.WithAlpha(0.95f));
                    }
                    break;
                }
                case Game.AimShape.Dash:
                    ringR = me.Def.BodyR;
                    Circle(at, ringR, col.WithAlpha(0.22f + 0.1f * pulse), 24);  // you, where you'd land
                    Arc(at, ringR, 2f, col.WithAlpha(0.9f), 24);
                    Arc(at, ringR + 6f + 3f * pulse, 1.3f, col.WithAlpha(0.45f), 24);
                    IndWall(at, ringR, 16f, col.WithAlpha(0.5f));
                    float slam = game.AimPickRadius(me);
                    if (slam > 0f)
                    {
                        // the slam where you land: a soft fill, its edge and turning ticks, like a placed spot's ring
                        ZnWarnDisc(at, slam, 0f, false, t, 1f, -1, col);  // (ZoneLook.cs)
                        IndWall(at, slam, 13f, col.WithAlpha(0.4f));
                        for (int k = 0; k < 4; k++)
                            Arc(at, slam + 6f, 2f, col.WithAlpha(0.7f), 6, spin + k * MathX.Tau / 4f, 0.35f);
                    }
                    break;
                case Game.AimShape.Lane:
                    ringR = 12f;
                    for (int k = Game.Mastered(me, me.Slots[slot].Id) ? 1 : 0; k >= 0; k--)  // (mastered: the second wall further out, fainter)
                    {
                        if (!game.AirLane(me.Disp, me.Aim, me.AimAt, k == 1, out V2 mid, out V2 a, out V2 b))
                            continue;
                        float run = a.DistanceTo(b), on = k == 1 ? 0.5f : 1f;
                        ZnWarnLane(a, (b - a) / run, run, spec.Radius, 0f, false, t, on, col);  // (its arrows run the jet's way; ZoneLook.cs)
                        IndLane(a, b, spec.Radius, 13f, col.WithAlpha((0.4f + 0.1f * pulse) * on));
                    }
                    Arc(at, ringR, 2f, col.WithAlpha(0.9f), 20);  // where the flare lands
                    AimCross(at, 7f, col.WithAlpha(0.9f));
                    break;
                default:
                    ringR = spec.Radius;
                    ZnWarnDisc(at, ringR, 0f, false, t, 1f, -1, col);  // (ZoneLook.cs)
                    IndWall(at, ringR, 13f, col.WithAlpha(0.4f + 0.1f * pulse));
                    for (int k = 0; k < 4; k++)  // a turning tick on each quarter
                        Arc(at, ringR + 6f, 2f, col.WithAlpha(0.7f), 6, spin + k * MathX.Tau / 4f, 0.35f);
                    AimCross(at, Mathf.Min(12f, ringR * 0.5f), col.WithAlpha(0.9f));
                    break;
            }
            if (spec.Shape == Game.AimShape.Ally && at.CloserThan(me.Disp, 2f))
                return;  // (on you: no tether)
            V2 to = at - me.Disp;
            float len = to.Length;
            if (len < 1f)
                return;
            V2 dir = to / len;
            float from = me.Def.BodyR + 6f, until = len - (spec.Shape == Game.AimShape.Spot ? Mathf.Min(ringR, len * 0.5f) : ringR) - 4f;
            for (float u = from + (fxOn ? MathX.Fmod(t * 40f, 10f) : 0f); u < until; u += 10f)  // the tether's dots creep out to the ghost
                if (Ef3D)
                    EfBall(me.Disp + dir * u, 5f, 1.8f, col.WithAlpha(0.75f), 6);
                else
                    Circle(me.Disp + dir * u, 1.4f, col.WithAlpha(0.55f), 4);
        }

        void AimCross(V2 at, float r, Rgba c)
        {
            Line(at - new V2(r, 0f), at + new V2(r, 0f), 1.5f, c);
            Line(at - new V2(0f, r), at + new V2(0f, r), 1.5f, c);
        }

        /// DrawHud, while a ghost is up: under you, the ability's name and the keys.
        void DrawAimPickHint()
        {
            var me = game.Me;
            if (me == null || game.AimPickSlot < 0)
                return;
            int slot = game.AimPickSlot;
            var act = slot == 0 ? KeyAction.Ability1 : slot == 1 ? KeyAction.Ability2 : slot == 2 ? KeyAction.Ability3 : slot == 3 ? KeyAction.Ability4 : KeyAction.Ultimate;
            string key = Keybinds.KeyName(Keybinds.Get(act)).ToUpperInvariant();
            string cancel = Keybinds.KeyName(Keybinds.Get(KeyAction.Parry)).ToUpperInvariant();
            string name = Upgrades.Ability(me.Slots[slot].Id).Name.ToUpperInvariant();
            V2 over = ToUi(me.Disp);
            var r = new Rect(over.X - 220f, over.Y + 40f, 440f, 22f);
            Ui.Pill(r, new Color(0f, 0f, 0f, 0.72f));
            Ui.Label(r, name + "   ·   CLICK  CAST   ·   " + cancel + " / ESC / " + key + "  CANCEL", 11, CrtStyle.Ink, TextAnchor.MiddleCenter, true);
        }
    }
}
