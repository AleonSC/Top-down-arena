using UnityEngine;

namespace Arena
{
    /// Chest labels: the "+n VECTORS" tag over Vector chests in the arena, each chest kind's name and what it gives.
    public partial class ArenaApp
    {
        static string ChestKindName(ChestKind k) => k == ChestKind.Upgrade ? "UPGRADE CHEST" : k == ChestKind.Gold ? "GOLD CHEST" : k == ChestKind.Vector ? "VECTOR CHEST"
            : k == ChestKind.Relic ? "RELIC CHEST" : k == ChestKind.Piece ? "PIECE CHEST" : k == ChestKind.Gadget ? "GADGET CHEST" : k == ChestKind.Generic ? "GENERIC CHEST" : "BUILDABLES CHEST";

        /// What it gives each player, one line.
        string ChestGives(ChestKind k) => k == ChestKind.Gold || k == ChestKind.Vector ? game.VectorChestEach + " VECTORS EACH" : k == ChestKind.Piece ? "PIECE CARDS"
            : k == ChestKind.Buildable ? "A BUILD EACH" : k == ChestKind.Gadget ? "A GADGET" : k == ChestKind.Generic ? "A ROLL EACH" : "A CARD EACH";

        /// In the arena: over every unopened Vector chest, a small pill with what you get from it ("+44 VECTORS"; each
        /// player gets the same), bobbing gently. Other kinds have no number to show.
        void DrawChestRewardTags()
        {
            var me = game.Me;
            if (me == null)
                return;
            float t = Time.unscaledTime;
            foreach (var c in game.Props.Values)
            {
                if (c.Kind != PropKind.Chest || c.Open || c.Hp <= 0f || (c.Chest != ChestKind.Gold && c.Chest != ChestKind.Vector))
                    continue;
                int n = game.VectorChestEach;  // (the Gold chest is folded into the Vector chest: Docs/OneCurrency.md)
                float bob = FxCalm ? 0f : 2.5f * Mathf.Sin(t * 2.4f + c.Id);
                V2 at = ToUi(c.Pos + new V2(0f, -(Game.ChestH / 2f + 30f))) + new V2(0f, -16f + bob);  // (over the lid and its glow, at any zoom)
                if (at.X < -80f || at.X > W + 80f || at.Y < -30f || at.Y > H + 30f)
                    continue;
                var ink = CrtStyle.Vector;
                string text = "+" + n + " VECTORS";
                float tw = Ui.TextWidth(text, 14, true) + 30f;
                var r = new Rect(at.X - tw / 2f, at.Y - 12f, tw, 24f);
                Ui.Pill(r, CrtStyle.DeepShade.WithAlpha(0.82f));
                CrtKit.Frame(r, 1f, ink.WithAlpha(0.75f));
                // the vector pickup's plus at the left
                var m = new Rect(r.x + 8f, r.center.y - 4f, 8f, 8f);
                Ui.Fill(new Rect(m.x + 2f, m.y, 4f, 8f), ink);
                Ui.Fill(new Rect(m.x, m.y + 2f, 8f, 4f), ink);
                Ui.Label(new Rect(r.x + 18f, r.y, r.width - 22f, r.height), text, 14, ink, TextAnchor.MiddleCenter, true);
            }
        }
    }
}
