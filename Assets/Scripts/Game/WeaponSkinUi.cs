using UnityEngine;

namespace Arena
{
    /// The Look tab's Weapon skin section (CosmeticsUi.cs opens it as section 7): keys for any class and role (starting on the lobby's), a key per weapon,
    /// that weapon's skins to equip (Expertise.cs; one per weapon) and your expertise in the class. Equipping saves the profile.
    public partial class ArenaApp
    {
        const int SkinSection = 7;  // the Look tab's Weapon skin option
        string SkinIcon => "class_" + kitChoice.ToString().ToLowerInvariant();
        int skinWeapon = -1;  // the weapon key picked in the section (-1: the lobby's class, role and weapon, set when it opens)
        Kit skinKit;          // the class and role browsed in the section (any of them, not just the lobby's)
        Role skinRole;


        /// The lobby's weapons for your role and class.
        static WeaponDef[] LobbyWeapons(Role role, Kit kit)
        {
            int n = Defs.WeaponCount(role, kit);
            var l = new WeaponDef[n];
            for (int i = 0; i < n; i++)
                l[i] = Defs.Weapon(role, kit, i);
            return l;
        }

        /// The Look tab's line for the section: the class's expertise level.
        string SkinLine(Profile p) => Defs.KitName(kitChoice) + " expertise " + p.ExpertiseLevel(kitChoice);

        /// A short stream of shots from the hand along the aim, in a skin's tint (model space).
        void DrawSkinShots(Rgba tint, float aim, float reach, float t, bool flash)
        {
            var dir = new V2(Mathf.Cos(aim), Mathf.Sin(aim));
            var side = new V2(-dir.Y, dir.X);
            var from = dir * 30f + side * -7f;
            for (int i = 0; i < 5; i++)
            {
                float f = ((i + t * 2.3f) % 5f) / 5f;
                var at = from + dir * (reach * f);
                GlowDisc(at, 8f, tint, 0.45f);
                Line(at - dir * 7f, at + dir * 3f, 3f, tint);
            }
            if (flash)
                GlowDisc(from + dir * 3f, 11f, tint, 0.6f);
        }

        /// The Twin Blades' preview from above (in 3D, the chickens' only: PwDrawSkin): the Crescent Waltz on a loop (each step, then its settle), with the sabres or the chickens
        /// (model space, facing right).
        void DrawTwinSkinPreview(bool chicken, float t, float aim = 0f)
        {
            float loop = 0f;
            foreach (var st in TwinBladesMotion.Steps)
                loop += st.Dur + TwinBladesMotion.Recover;
            float c = Mathf.Repeat(t, loop + 0.4f);
            var arm = new Rgba(0.5f, 0.58f, 0.76f);
            if (!pvProject)  // (3D: a figure of its own under it, PwDrawSkin)
            {
                Circle(V2.Zero, 17f, arm, 24);  // the body and head (the pose draws the arms and shoulders)
                Circle(new V2(1f, 0f), 9f, new Rgba(0.86f, 0.88f, 0.95f), 16);
            }
            chickenOn = chicken;
            foreach (var st in TwinBladesMotion.Steps)
            {
                float len = st.Dur + TwinBladesMotion.Recover;
                if (c < len)
                {
                    float sc = Mathf.Min(c, st.Dur);
                    if (chicken)
                    {
                        DrawChickenTrail(st, V2.Zero, aim, c, true);
                        DrawChickenTrail(st, V2.Zero, aim, c, false);
                        chickR = ChickAt(st, sc, true);
                        chickL = ChickAt(st, sc, false);
                    }
                    DrawTwinPose(V2.Zero, aim, TwinBladesMotion.At(st, sc), arm, true, true, 1f);
                    chickenOn = false;
                    return;
                }
                c -= len;
            }
            chickR = ChickIdle(t, true);  // a breath at the ready before it starts again
            chickL = ChickIdle(t, false);
            DrawTwinPose(V2.Zero, aim, TwinBladesMotion.Ready, arm, true, true, 1f);
            chickenOn = false;
        }

        /// The class, role and weapon the skin picker shows (the lobby's when it opens) and its weapons.
        WeaponDef SkinWeaponNow(out WeaponDef[] weapons)
        {
            if (skinWeapon < 0)  // just opened: start on the lobby's class, role and weapon
            {
                skinKit = kitChoice;
                skinRole = hostRole == Role.Wildcard ? Role.Dps : hostRole;
                skinWeapon = hostRole == Role.Wildcard ? 0 : weaponChoice;
            }
            weapons = LobbyWeapons(skinRole, skinKit);
            if (skinWeapon >= weapons.Length)
                skinWeapon = Mathf.Clamp(skinWeapon, 0, Mathf.Max(0, weapons.Length - 1));
            return weapons.Length > 0 ? weapons[skinWeapon] : null;
        }

        /// A skin's small picture: the Twin Blades' sabre or chicken lying across it, or a short stream of shots in its tint.
        void SkinThumb(Rect th, WeaponDef weapon, WeaponSkinDef c, bool ok)
        {
            Ui.Pill(th, CrtStyle.PanelShade.WithAlpha(0.95f));
            if (!BeginUiGl())
                return;
            UiClip(th);
            if (weapon != null && weapon.Id == WeaponId.TwinBlades)
            {
                UiModelAt(new V2(th.x + 8f, th.center.y + 2f), 0.72f);
                chickenOn = c != null && c.Id == Expertise.RubberChicken;
                chickCur = ChickIdle(1.2f, true);
                DrawSabre(new V2(0f, 0f), -0.12f, ok ? 1f : 0.4f, false);
                chickenOn = false;
            }
            else
            {
                UiModelAt(new V2(th.x + 4f, th.center.y + 2f), 0.5f);
                var tint = c == null ? Expertise.StandardTint : c.Tint;
                DrawSkinShots(ok ? tint : tint.WithAlpha(0.35f), 0f, Mathf.Max(70f, (th.width - 10f) / 0.5f), 0.4f, true);
            }
            EndUiGl();
        }

        /// The skin preview on a stage (model space at `at`): the Twin Blades' waltz, or you firing a stream in the skin's tint.
        void DrawSkinOnStage(V2 at, float zoom, WeaponDef weapon, WeaponSkinDef shown, float t)
        {
            if (PwOn)  // (whoever holds it, standing up: Views/ThreeD/PreviewFigures.cs)
            {
                Role role = skinRole;
                Kit kit = skinKit;
                int choice = skinWeapon;
                bool leaps = weapon != null && weapon.Id == WeaponId.TwinBlades;  // (Moonfall goes high over the stage)
                var shot = PwAbout(new PwShot { On = leaps ? at + new V2(0f, 16f) : at, Zoom = zoom * (leaps ? 0.95f : 1.1f), Up = PwHeroUp, Tilt = PwTiltFigure }, HbScope.center.x);  // (it turns round the scope's middle, its shots with it)
                PwShow("skin", PwOnTable(shot, "skin", ((int)role * 31 + (int)kit) * 97 + choice, HbScope), HbScope, () => PwDrawSkin(weapon, shown, role, kit, choice, t));
                return;
            }
            if (weapon != null && weapon.Id == WeaponId.TwinBlades)
            {
                UiModelAt(at, zoom * 1.35f);
                DrawTwinSkinPreview(shown != null && shown.Id == Expertise.RubberChicken, t);
            }
            else
            {
                UiModelAt(at, zoom);
                float aim = -0.5f + 0.9f * Mathf.Sin(t * 0.7f);  // (DrawGenericPlayer's aim)
                DrawSkinShots(shown == null ? Expertise.StandardTint : shown.Tint, aim, 150f, t, true);
                DrawGenericPlayer(t);
            }
        }

        /// Your expertise in a class: level, pips, the bar and what is next.
        void DrawExpertiseCard(Rect mc, Profile p, Kit kit)
        {
            var ink = CrtStyle.Ink;
            var mi = Expertise.Of(p.ExpertiseXp(kit));
            DkSub(mc);
            CrtKit.Frame(mc, 1f, ink.WithAlpha(0.5f));
            Ui.Label(new Rect(mc.x + 14f, mc.y + 8f, 100f, 34f), mi.Maxed ? "MAX" : "LV " + mi.Level, 26, CrtStyle.Gold, TextAnchor.MiddleLeft, true);
            float pw = Mathf.Min(21f, (mc.width - 126f) / Expertise.MaxLevel);
            for (int i = 0; i < Expertise.MaxLevel; i++)
            {
                var pip = new Rect(mc.x + 112f + i * pw, mc.y + 18f, pw - 6f, 15f);
                if (i < mi.Level)
                    Ui.Fill(pip, CrtStyle.Gold);
                else
                    CrtKit.Frame(pip, 1f, ink.WithAlpha(0.4f));
            }
            var bar = new Rect(mc.x + 14f, mc.y + 50f, mc.width - 28f, 6f);
            Ui.Fill(bar, ink.WithAlpha(0.12f));
            Ui.Fill(new Rect(bar.x, bar.y, bar.width * mi.Fraction, bar.height), CrtStyle.Gold.WithAlpha(0.85f));
            var next = Expertise.NextFor(kit, mi.Level);
            string nextLine = mi.Maxed ? "Top level reached" : next != null ? "Next at LV " + next.Level + ": " + next.Name : "Next: LV " + (mi.Level + 1);
            Ui.Label(new Rect(mc.x + 14f, mc.y + 60f, mc.width - 28f, 20f), nextLine, 13, CabSoft, TextAnchor.MiddleLeft);
            if (!mi.Maxed)
                Ui.Label(new Rect(mc.x + 14f, mc.y + 60f, mc.width - 28f, 20f), mi.Into.ToString("N0") + " / " + mi.Need.ToString("N0") + " XP", 13, CabSoft, TextAnchor.MiddleRight);
        }
    }
}
