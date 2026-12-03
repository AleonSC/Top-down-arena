using UnityEngine;

namespace Arena
{
    /// Scrapping's front end (Core/Scrap.cs): the cyan of vectors on the chest item card's scrap key (PropsLook.cs DrawLootCard),
    /// and by a floor gadget its name over two keys: Interact to pick it up (BAG FULL when there's no room) and Discard to scrap it.
    public partial class ArenaApp
    {
        static readonly Color ScrapInk = new Color(0.3f, 0.88f, 1f);

        /// DrawHud: by a floor gadget, its name and the pick-up and scrap keys over it.
        void DrawGadgetFloorHint()
        {
            var me = game.Me;
            if (me == null || me.Downed || tabHeld || game.MyLootInReach != null)
                return;
            var g = game.MyGadgetInReach;
            if (g == null)
                return;
            bool room = Game.CanHoldGadget(me);
            Color tone = GadgetTone(g.Kind).ToColor();
            V2 at = ToUi(g.Disp);  // (over the gadget, and clear of your head and health pips above it)
            float w = 128f, gap = 6f, y = Mathf.Min(ToUi(g.Disp - new V2(0f, 30f)).Y, ToUi(me.Disp - new V2(0f, me.Def.BodyR + 26f)).Y) - 24f;
            var name = new Rect(at.X - w - gap / 2f, y - 22f, w * 2f + gap, 18f);
            Ui.Label(name, Game.GadgetName(g.Kind).ToUpperInvariant(), 12, tone, TextAnchor.MiddleCenter, true);
            var take = new Rect(at.X - w - gap / 2f, y, w, 22f);
            var scrap = new Rect(at.X + gap / 2f, y, w, 22f);
            string interact = Keybinds.KeyName(Keybinds.Get(KeyAction.Interact)).ToUpperInvariant();
            string discard = Keybinds.KeyName(Keybinds.Get(KeyAction.DiscardItem)).ToUpperInvariant();
            if (room)
            {
                Ui.Pill(take, tone.WithAlpha(0.9f));
                Ui.Label(take, interact + "   PICK UP", 11, new Color(0.06f, 0.05f, 0.05f), TextAnchor.MiddleCenter, true);
            }
            else
            {
                Ui.Pill(take, new Color(0f, 0f, 0f, 0.6f));
                Ui.Label(take, "BAG FULL", 11, CrtStyle.Dim, TextAnchor.MiddleCenter, true);
            }
            Ui.Pill(scrap, new Color(0.02f, 0.1f, 0.13f, 0.85f));
            Ui.Label(scrap, discard + "   SCRAP +" + game.GadgetScrapValue(g), 11, ScrapInk, TextAnchor.MiddleCenter, true);
        }
    }
}
