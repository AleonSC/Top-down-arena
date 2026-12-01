using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Bazaar's shop on screen (Shop.cs): first two category panels (Upgrades and Services; the Black Market's Buildables and
    /// Services; the Arms Dealer and the Medic have one category each and open straight on its carousel), each opening a sideways carousel (like the lobby's tab carousel) of just that category; the one in the middle is big and shows what it changes as the picker's green readout on the card (Docs/Mockups/shop-carousel.html,
    /// layout A). Below it: who's done, the Done button and giving gold to teammates. Click a side card (or use the arrows, the wheel
    /// or the arrow keys) to bring it to the middle, click the one in the middle to buy it.
    public partial class ArenaApp
    {
        int shopSel = -1;          // carousel item in the middle: a shelf card (0..count-1), then the services
        readonly List<int> shopWheelOrder = new List<int>();
        readonly FarFromTurnFirst shopFarFirst = new FarFromTurnFirst();
        /// The shop wheel's draw order: the cards farthest from the carousel's position (Turn) first.
        sealed class FarFromTurnFirst : IComparer<int>
        {
            public float Turn;
            public int Compare(int a, int b) => Mathf.Abs(b - Turn).CompareTo(Mathf.Abs(a - Turn));
        }
        float shopTurn;            // the carousel's position, easing toward shopSel
        int shopCountSeen;         // how many shelf cards there were last frame (Add stock moves the middle to the new ones)
        int shopGiveTo;            // teammate whose Give popup is open (0 = none)
        bool shopSellOpen;       // choosing an upgrade to sell
        int shopCat = -1;          // the open category: -1 the two category panels, 0 upgrades (or buildables), 1 services
        int shopCatHover;          // the category panel the arrow keys point at

        static readonly string[] ServiceIcons = { "ricochet", "axe", "regen2", "halo", "floorkit", "compass" };
        // Service ids: 0-5 as named below, 6-9 the Black Market's buildables (6 + BuildKind), 40 up the Arms Dealer's mods.
        /// The Arms Dealer's list: every weapon mod (40 + its index in Game.ModIds).
        static int[] armsItems;
        static int[] ArmsItems
        {
            get
            {
                if (armsItems == null)
                {
                    var l = new List<int>();
                    for (int i = 0; i < Game.ModIds.Length; i++) l.Add(40 + i);
                    armsItems = l.ToArray();
                }
                return armsItems;
            }
        }

        bool shopAtArms, shopAtMedic;  // this frame's shop screen is the Arms Dealer's, or the Medic's
        bool shopSingle;               // this frame's shop has one category (the Arms Dealer, the Medic, the Black Market): no category panels

        // The Bazaar shop sells heals and revives; in the room shops only the Medic does (Medic.cs).
        static readonly int[] BazaarServices = { 0, 1, 2, 3 }, AllServices = { 0, 1, 2, 3, 4, 5 }, ShopRoomServices = { 0, 1, 4, 5 }, MarketItems = { 6, 7, 8, 9 }, MedicItems = { 2, 3 };
        static readonly string[] ServiceNames = { "Add stock", "Sell upgrade", "Full heal", "Revive token", "Floor kit", "Vector pack" };

        /// Esc in the shop or Black Market: closes a popup, then the open category, then leaves (Done shopping).
        void ShopEsc()
        {
            if (shopGiveTo != 0)
                shopGiveTo = 0;
            else if (shopSellOpen)
                shopSellOpen = false;
            else if (shopCat >= 0 && !shopSingle)
                shopCat = -1;
            else
                game.Shop(ShopAction.Done, 1);
        }

        void DrawShop(Player me, float t)
        {
            if (!game.ShopOpen)
            {
                shopSel = -1;
                shopCat = -1;
                shopGiveTo = 0;
                shopSellOpen = false;
                return;
            }
            bool popup = shopGiveTo != 0 || shopSellOpen;
            bool shopping = !me.ShopDone;
            RoundBackdrop(TNum("shop.dark", ShopDark, 0f, 1f));  // (RoundWindows.cs; UI Editor: "shop.*")
            const float x0 = 36f, areaW = W - 72f;

            // The room shops: upgrades in the shop room, buildables at the Black Market, mods at the Arms Dealer, heals and revives at the Medic (SvcAllowed).
            bool atShop = !game.ServiceRooms || game.InShopRoom(me), atBlackMarket = !game.ServiceRooms || game.InBlackMarketRoom(me);
            bool arms = shopAtArms = game.ServiceRooms && game.InArmsRoom(me);  // the Arms Dealer: every weapon mod for gold (Docs/ArmsDealer.md)
            bool medic = shopAtMedic = game.ServiceRooms && game.InMedicRoom(me);  // the Medic: heals and revive tokens (Medic.cs)
            bool market = game.ServiceRooms && !atShop && !arms && !medic;  // the Black Market is the Black Market (Docs/BlackMarket.md)
            var mk = (arms ? ArmsInk : medic ? MedicInk : BlackMarketInk).ToColor();

            // Heading and wallet.
            string tag = game.ServiceRooms ? (atShop ? "SHOP ROOM  ·  UPGRADES AND SERVICES" : arms ? "ARMS DEALER  ·  WEAPON MODS" : medic ? "MEDIC  ·  HEALS AND REVIVES" : "BLACK MARKET  ·  BUILDABLES AND SERVICES") : "BAZAAR  ·  BEFORE THE WAVE " + (game.Wave + 1) + " BOSS";
            float tagW = 30f + tag.Length * 7.5f;
            float headY = TNum("shop.head.y", 0f, -40f, 300f);
            var tagRect = new Rect(W / 2f - tagW / 2f, 24f + headY, tagW, 22f);
            NotePart("shop.head", new Rect(W / 2f - 300f, 24f + headY, 600f, 86f));
            Ui.Pill(tagRect, CrtStyle.Gold.WithAlpha(0.22f));
            Ui.Label(tagRect, tag, 11, CrtStyle.Gold, TextAnchor.MiddleCenter, true);
            DkTitle(new Rect(0f, 46f + headY, W, 44f), game.ServiceRooms ? (atShop ? "THE SHOP" : arms ? "THE ARMS DEALER" : medic ? "THE MEDIC" : "THE BLACK MARKET") : "THE BAZAAR", 34, market || arms || medic ? mk : CrtStyle.Gold, TextAnchor.MiddleCenter);
            if (TShow("shop.show.blurb"))
                Ui.Label(new Rect(0f, 92f + headY, W, 18f), arms ? "Every weapon mod, up to 3 stacks each. Each stack you hold makes the next one dearer." : medic ? "The only place that patches you up. A revive token gets you back up once." : market ? "Teleporters and traps wait in your stash until you place them." : game.ServiceRooms ? "Your gold and shelf stay with you between waves." : "Spend your gold before the boss. Whatever's left becomes XP.", 13, Ui.Muted, TextAnchor.MiddleCenter, true);
            var wallet = TRect("shop.wallet", new Rect(W - 210f, 22f, 190f, 54f), true);
            Ui.Pill(wallet, new Color(0.16f, 0.12f, 0.03f, 0.92f));
            Ui.Icon(new Rect(wallet.x + 12f, wallet.y + 13f, 28f, 28f), PixelArt.Get("ui_coin"));
            Ui.Label(new Rect(wallet.x + 48f, wallet.y + 5f, 80f, 44f), me.Gold.ToString(), 26, CrtStyle.Gold, TextAnchor.MiddleLeft, true);
            Ui.Label(new Rect(wallet.x + 112f, wallet.y + 7f, 74f, 40f), game.ServiceRooms ? "your gold" : "your gold\nleftover → XP", 10, new Color(1f, 0.85f, 0.6f, 0.75f), TextAnchor.MiddleLeft);

            // The list: the shelf's cards, then the services.
            int count = market || arms || medic ? 0 : Game.ShelfCount(me);  // (the Black Market, the Arms Dealer and the Medic have no shelf)
            int[] svc = arms ? ArmsItems : medic ? MedicItems : market ? MarketItems : game.ServiceRooms ? ShopRoomServices : game.ExpandingOn ? AllServices : BazaarServices;  // (the room kit and vector pack are sold in the Expanding arena)
            int nSvc = svc.Length, n = count + nSvc, split = arms || medic || market ? nSvc : count, nSecond = n - split;
            shopSingle = arms || medic || market;
            if (shopSingle)
                shopCat = 0;  // (one category: straight to its carousel)
            if (shopSel < 0)
            {
                shopSel = 0;
                shopTurn = 0f;
            }
            if (count > shopCountSeen && shopCountSeen > 0 && !market)
            {
                shopCat = 0;  // Add stock: back to the upgrades, the middle on the first new card
                shopSel = shopCountSeen;
            }
            shopCountSeen = count;
            if (shopCat == 0 && split == 0)
                shopCat = -1;  // (nothing on the shelf)
            int lo = shopCat == 1 ? split : 0, hi = shopCat == 1 ? n : split;  // the open category's items
            shopSel = Mathf.Clamp(shopSel, lo, Mathf.Max(lo, hi - 1));
            var ev = Event.current;
            if (ev.type == EventType.Repaint)
            {
                shopTurn += (shopSel - shopTurn) * (fxReduced ? 1f : 1f - Mathf.Exp(-Time.unscaledDeltaTime * 12f));
                if (Mathf.Abs(shopSel - shopTurn) < 0.004f)
                    shopTurn = shopSel;
            }

            float railY = TNum("shop.rail.y", 158f, 60f, 400f), cardW = TNum("shop.rail.w", 250f, 120f, 420f), cardH = TNum("shop.rail.h", 372f, 160f, 520f);
            float tabY = railY - 40f;
            float wheelStep = TNum("shop.rail.step", 232f, 120f, 420f);
            NotePart("shop.rail", new Rect(W / 2f - cardW / 2f, railY, cardW, cardH));
            string firstTab = arms ? "WEAPON MODS  (" + split + ")" : medic ? "MEDICINE  (" + split + ")" : market ? "BUILDABLES  (" + split + ")" : "UPGRADES  (" + count + ")", secondTab = "SERVICES  (" + nSecond + ")";
            if (shopCat < 0)
                DrawShopCategories(me, svc, count, split, market, railY, popup, t);
            else if (shopSingle)
                LobbyKit.QuietTab(new Rect(W / 2f - 90f, tabY, 180f, 26f), firstTab, true, false);  // (one category: its name, no Back)
            else
            {
                // Tabs: back to the categories, or switch to the other one.
                if (DkKey(new Rect(W / 2f - 250f, tabY, 92f, 26f), "< BACK", false, 12) && !popup)
                    shopCat = -1;
                bool onFirst = shopCat == 0;
                if (LobbyKit.QuietTab(new Rect(W / 2f - 150f, tabY, 148f, 26f), firstTab, onFirst, !popup && split > 0) && !onFirst)
                {
                    shopCat = 0;
                    shopSel = 0;
                    shopTurn = 0f;
                }
                if (LobbyKit.QuietTab(new Rect(W / 2f + 2f, tabY, 148f, 26f), secondTab, !onFirst, !popup) && onFirst)
                {
                    shopCat = 1;
                    shopSel = split;
                    shopTurn = split;
                }
                if (!popup && Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Backspace)
                {
                    shopCat = -1;
                    Event.current.Use();
                }
            }
            if (shopCat >= 0)
            {
                // The wheel: far cards first, so the middle one is on top. Each is drawn at full size, scaled about its own centre.
                var order = shopWheelOrder;  // (its own list: the cards' drawing may use DrawScratch)
                order.Clear();
                for (int i = lo; i < hi; i++)
                    order.Add(i);
                shopFarFirst.Turn = shopTurn;
                order.Sort(shopFarFirst);
                float oldAlpha = Ui.Alpha;
                int click = -1;
                foreach (int i in order)
                {
                    float d = i - shopTurn, ad = Mathf.Abs(d);
                    float s = 1f - 0.2f * Mathf.Min(ad, 1f) - 0.05f * Mathf.Max(0f, Mathf.Min(ad, 2f) - 1f);
                    float cx = W / 2f + Mathf.Sign(d) * (ad <= 1f ? wheelStep * ad : wheelStep + 150f * (ad - 1f));
                    float a = Mathf.Clamp01((3.2f - ad) / 1.4f) * (1f - 0.25f * Mathf.Min(ad, 1f));
                    if (a <= 0.02f)
                        continue;
                    var r = new Rect(cx - cardW / 2f, railY, cardW, cardH);
                    bool mid = i == shopSel;
                    var oldM = GUI.matrix;
                    Ui.Alpha = oldAlpha * a;
                    GUIUtility.ScaleAroundPivot(new Vector2(s, s), r.center);
                    if (i < count)
                    {
                        int u = me.Shelf[i];
                        if (u < 0)
                        {
                            DkBox(r, new Color(1f, 1f, 1f, 0.2f), 0.2f);
                            Ui.Label(r, "Sold out", 13, Ui.Muted, TextAnchor.MiddleCenter, true);
                        }
                        else
                            DrawShopCard(me, i, Upgrades.All[u], r, Game.Sold(me, i), mid, t, shopping && atShop);
                    }
                    else
                        DrawShopService(me, svc[i - count], r, mid, t, shopping, SvcAllowed(svc[i - count], atShop, atBlackMarket));
                    GUI.matrix = oldM;
                    Ui.Alpha = oldAlpha;
                    var hit = new Rect(r.center.x - r.width * s / 2f, r.center.y - r.height * s / 2f, r.width * s, r.height * s);
                    if (!popup && a > 0.3f && Ui.HitArea(hit))
                        click = i;
                }
                if (click >= 0)
                {
                    if (click != shopSel)
                        shopSel = click;
                    else if (shopping)
                        ShopUse(me, click, count, svc, atShop, atBlackMarket);
                }

                // Arrows, the mouse wheel and the arrow keys turn it.
                if (!popup)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var ab = new Rect(side < 0 ? 18f : W - 58f, railY, 40f, cardH);
                        bool dis = shopSel + side < lo || shopSel + side >= hi;
                        if (DkKey(ab, "", false, fxReduced) && !dis)
                            shopSel += side;
                        Chevron(ab.center, side, CrtKit.SoftText(CrtStyle.Ink, !dis && ab.Contains(ev.mousePosition)));
                    }
                    if (ev.type == EventType.ScrollWheel && ev.mousePosition.y > railY - 20f && ev.mousePosition.y < railY + cardH + 20f)
                    {
                        shopSel = Mathf.Clamp(shopSel + (ev.delta.y > 0f ? 1 : -1), lo, hi - 1);
                        ev.Use();
                    }
                    else if (ev.type == EventType.KeyDown && (ev.keyCode == KeyCode.LeftArrow || ev.keyCode == KeyCode.RightArrow))
                    {
                        shopSel = Mathf.Clamp(shopSel + (ev.keyCode == KeyCode.LeftArrow ? -1 : 1), lo, hi - 1);
                        ev.Use();
                    }
                }

                // Where you are in the list: a pip each, the services in gold.
                float px = W / 2f - ((hi - lo) * 24f) / 2f;
                for (int i = lo; i < hi; i++)
                {
                    var pr = new Rect(px + (i - lo) * 24f, railY + cardH + 14f, 18f, 4f);
                    bool second = i >= split;
                    Ui.Fill(pr, i == shopSel ? (second ? CrtStyle.Gold : Color.white) : (second ? CrtStyle.Gold.WithAlpha(0.3f) : CrtStyle.Ink.WithAlpha(0.3f)));
                    if (!popup && Ui.HitArea(new Rect(pr.x - 3f, pr.y - 6f, pr.width + 6f, pr.height + 12f)))
                        shopSel = i;
                }
            }

            // Who's done, the Done button and your teammates.
            float by = TNum("shop.done.y", 584f, 300f, 700f);
            int done = 0;
            var waiting = new List<string>();
            foreach (var p in game.Players.Values)
            {
                if (p.ShopDone)
                    done++;
                else
                    waiting.Add(p.Id == game.MyId ? "you" : p.Name);
            }
            string status = done + " of " + game.Players.Count + " done shopping" + (waiting.Count > 0 ? "  ·  waiting for " + string.Join(", ", waiting.ToArray()) : "");
            Ui.Label(new Rect(x0, by, areaW, 18f), status, 13, Ui.Muted, TextAnchor.MiddleLeft, true);
            if (session.IsHost && game.ShopT >= Game.ShopHostCloseAfter && waiting.Count > 0)
            {
                if (!popup && DkKey(new Rect(x0 + areaW - 245f, by - 4f, 240f, 26f), "Close the shop for everyone", CrtStyle.Danger, false, 13))
                    game.Shop(ShopAction.Close);
            }
            else if (!game.ServiceRooms)  // (the room shops keep your gold: nothing becomes XP)
                Ui.Label(new Rect(x0, by, areaW, 18f), "Leftover gold becomes XP when everyone is done", 13, Ui.Muted, TextAnchor.MiddleRight, true);
            var doneRect = new Rect(x0, by + 30f, TNum("shop.done.w", 320f, 160f, 600f), 48f);
            NotePart("shop.done", new Rect(x0, by, areaW, 78f));
            string doneText = me.ShopDone ? "Done ✓   (click to keep shopping)" : game.ServiceRooms ? "Done shopping" : "Done shopping  ·  " + me.Gold + " gold → +" + Mathf.RoundToInt(me.Gold * Game.GoldToXp) + " XP";
            if (DkKey(doneRect, doneText, Ui.Primary, me.ShopDone, 15) && !popup)
                game.Shop(ShopAction.Done, me.ShopDone ? 0 : 1);
            DrawShopTeam(me, new Rect(doneRect.xMax + 16f, doneRect.y + 6f, areaW - doneRect.width - 30f, 36f), popup);

            // Gift notices.
            for (int i = 0; i < game.ShopNotices.Count; i++)
            {
                var nt = game.ShopNotices[i];
                float w = Ui.TextWidth(nt.Text, 14, true) + 50f;
                var r = new Rect(W - 20f - w, 82f + i * 30f, w, 26f);  // under the wallet
                Ui.Pill(r, new Color(0.16f, 0.12f, 0.03f, 0.95f * Mathf.Clamp01(nt.Life * 2f)));
                Ui.Icon(new Rect(r.x + 10f, r.y + 5f, 16f, 16f), PixelArt.Get("ui_coin"), Mathf.Clamp01(nt.Life * 2f));
                Ui.Label(new Rect(r.x + 32f, r.y, w - 36f, r.height), nt.Text, 14, CrtStyle.Gold.WithAlpha(Mathf.Clamp01(nt.Life * 2f)), TextAnchor.MiddleLeft, true);
            }

            DrawUiLayer("shop");  // the elements built on the shop in the UI Editor (UiTuneDraw.cs)
            if (shopSellOpen)
                DrawSellUpgrade(me);
        }

        /// The middle item was clicked: buy the card, or use the service.
        void ShopUse(Player me, int item, int count, int[] svc, bool atShop, bool atBlackMarket)
        {
            if (item < count)
            {
                if (me.Shelf[item] >= 0 && !Game.Sold(me, item) && atShop)
                    game.Shop(ShopAction.Buy, item);
                return;
            }
            int k = svc[item - count];
            if (k >= 40)
            {
                int id = Game.ModIds[k - 40];
                if (shopAtArms && Upgrades.Available(id, game.OfferFor(me)) && me.Gold >= Game.RoomTypePrice(me, id))
                    game.Shop(ShopAction.BuyMod, id);
                return;
            }
            int price = ServicePrice(me, k, out bool used);
            if (used || me.Gold < price || !SvcAllowed(k, atShop, atBlackMarket))
                return;
            if (k >= 6)
                game.Shop(ShopAction.BuyBuild, k - 6);
            else if (k == 1)
                shopSellOpen = true;
            else
                game.Shop(k == 0 ? ShopAction.Restock : k == 2 ? ShopAction.Heal : k == 4 ? ShopAction.RoomKit : k == 5 ? ShopAction.Vectors : ShopAction.Revive);
        }

        /// Where a service is sold in the room shops (Game.ServiceAllowed): Add stock in the shop room, buildables at the Black Market, mods at the
        /// Arms Dealer, heals and revives at the Medic (anywhere in the Bazaar's shop), the rest at the shop or vendor.
        bool SvcAllowed(int k, bool atShop, bool atBlackMarket) => k >= 40 ? shopAtArms : k == 0 ? atShop : k >= 6 ? atBlackMarket : k == 2 || k == 3 ? !game.ServiceRooms || shopAtMedic : atShop || atBlackMarket;

        /// The two category panels the shop opens on: the upgrades (the Black Market's buildables) and the services, each with a peek
        /// at what's inside. Clicking one (or Enter on the one the arrow keys point at) opens its carousel.
        void DrawShopCategories(Player me, int[] svc, int count, int split, bool market, float railY, bool popup, float t)
        {
            float pw = TNum("shop.cats.w", 380f, 200f, 600f), ph = TNum("shop.cats.h", 330f, 160f, 500f), gap = TNum("shop.cats.gap", 44f, 0f, 200f);
            var ev = Event.current;
            if (!popup && ev.type == EventType.KeyDown)
            {
                if (ev.keyCode == KeyCode.LeftArrow || ev.keyCode == KeyCode.RightArrow)
                {
                    shopCatHover = ev.keyCode == KeyCode.LeftArrow ? 0 : 1;
                    ev.Use();
                }
                else if (ev.keyCode == KeyCode.Return || ev.keyCode == KeyCode.KeypadEnter || ev.keyCode == KeyCode.Space)
                {
                    OpenShopCat(shopCatHover, split);
                    ev.Use();
                }
            }
            for (int c = 0; c < 2; c++)
            {
                var r = new Rect(W / 2f + (c == 0 ? -gap / 2f - pw : gap / 2f), railY + 14f, pw, ph);
                bool empty = c == 0 && split == 0;
                bool hover = !popup && !empty && r.Contains(ev.mousePosition);
                if (hover)
                    shopCatHover = c;
                bool on = !empty && shopCatHover == c;
                Color ac = c == 1 ? CrtStyle.Gold : shopAtArms ? ArmsInk.ToColor() : market ? BlackMarketInk.ToColor() : new Color(0.45f, 0.75f, 1f);
                float lift = on && !fxReduced ? 3f * Mathf.Sin(t * 3f) : 0f;
                Ui.Glow(r, ac, on ? 0.5f + 0.1f * Mathf.Sin(t * 4f) : 0.16f);
                DrawHolo(r, ac, t);
                if (!on)
                    Ui.Fill(r, new Color(0.01f, 0.012f, 0.03f, 0.35f));
                CrtKit.Frame(r, on ? 2f : 1f, on ? Color.Lerp(ac, Color.white, 0.5f) : ac.WithAlpha(0.5f));

                // The heading: a ribbon, the name, what's inside.
                var ribbon = new Rect(r.center.x - 44f, r.y + 16f, 88f, 20f);
                Ui.Pill(ribbon, ac.WithAlpha(0.85f));
                Ui.Label(ribbon, "Category", 10, new Color(0.06f, 0.06f, 0.1f), TextAnchor.MiddleCenter, true);
                string name = c == 1 ? "SERVICES" : shopAtArms ? "WEAPON MODS" : market ? "BUILDABLES" : "UPGRADES";
                DkTitle(new Rect(r.x, r.y + 44f + lift, r.width, 44f), name, 32, ac, TextAnchor.MiddleCenter);
                int bought = 0;
                for (int i = 0; i < count; i++)
                    if (Game.Sold(me, i))
                        bought++;
                int maxed = 0;
                if (shopAtArms)
                    foreach (int id in Game.ModIds)
                        if (!Upgrades.Available(id, game.OfferFor(me))) maxed++;
                string sub = c == 1 ? (market ? "Sales, floor kits and vector packs." : game.ServiceRooms ? "Restock, sell, floor kits and vector packs." : "Restock, sell, heal, revive" + (svc.Length > 4 ? ", build" : "") + ".")
                    : shopAtArms ? Game.ModIds.Length + " mods" + (maxed > 0 ? "  ·  " + maxed + " maxed" : "") + "  ·  priced by your stacks" : market ? "Teleporters and traps for your stash." : count + " cards on your shelf" + (bought > 0 ? "  ·  " + bought + " bought" : "");
                Ui.Label(new Rect(r.x + 16f, r.y + 90f, r.width - 32f, 20f), sub, 13, Ui.Text, TextAnchor.MiddleCenter, true);
                Ui.Fill(new Rect(r.x + 50f, r.y + 120f, r.width - 100f, 1f), ac.WithAlpha(0.4f));

                // A peek: up to five tiles of what's inside.
                var peek = new List<int>();
                int from = c == 0 ? 0 : split, to = c == 0 ? split : count + svc.Length;
                for (int i = from; i < to && peek.Count < 5; i++)
                    peek.Add(i);
                const float tw = 56f, tg = 10f;
                float tx = r.center.x - (peek.Count * tw + (peek.Count - 1) * tg) / 2f, ty = r.y + 140f;
                int cheapest = int.MaxValue;
                for (int i = from; i < to; i++)
                {
                    int price = i < count ? (me.Shelf[i] >= 0 && !Game.Sold(me, i) ? Game.Price(me.Shelf[i]) : int.MaxValue) : ServicePrice(me, svc[i - count], out bool used);
                    if (price > 0 && price < cheapest)
                        cheapest = price;
                }
                for (int j = 0; j < peek.Count; j++)
                {
                    int i = peek[j];
                    var tile = new Rect(tx + j * (tw + tg), ty + (on && !fxReduced ? 2f * Mathf.Sin(t * 3f + j * 0.7f) : 0f), tw, tw);
                    Color tc = ac;
                    int k = i < count ? -1 : svc[i - count];
                    if (i < count && me.Shelf[i] >= 0)
                        tc = Upgrades.RarityColor(Upgrades.All[me.Shelf[i]].Rarity).ToColor();
                    else if (k >= 40)
                        tc = Upgrades.RarityColor(Rarity.Mod).ToColor();
                    else if (k >= 6)
                        tc = BlackMarketInk.ToColor();
                    float da = i < count && Game.Sold(me, i) ? 0.4f : 1f;
                    Ui.Pill(new Rect(tile.x - 2f, tile.y - 2f, tile.width + 4f, tile.height + 4f), tc.WithAlpha(0.3f * da));
                    Ui.Pill(tile, new Color(tc.r * 0.22f, tc.g * 0.22f, tc.b * 0.22f, 1f));
                    var icon = new Rect(tile.x + 8f, tile.y + 8f, tw - 16f, tw - 16f);
                    if (i < count)
                    {
                        if (me.Shelf[i] >= 0)
                            Ui.Icon(icon, PixelArt.ForUpgrade(Upgrades.All[me.Shelf[i]]), da);
                    }
                    else if (k >= 40)
                        Ui.Icon(icon, PixelArt.ForUpgrade(Upgrades.All[Game.ModIds[k - 40]]), Upgrades.Available(Game.ModIds[k - 40], game.OfferFor(me)) ? 1f : 0.4f);
                    else if (k >= 6)
                    {
                        var m = GUI.matrix;
                        GUIUtility.ScaleAroundPivot(new Vector2(0.62f, 0.62f), tile.center);
                        DrawBuildGlyph((BuildKind)(k - 6), new Rect(tile.center.x - 40f, tile.center.y - 40f, 80f, 80f), 1f);
                        GUI.matrix = m;
                    }
                    else
                        Ui.Icon(icon, PixelArt.Get(ServiceIcons[k]), 1f);
                }
                if (to - from > peek.Count)
                    Ui.Label(new Rect(r.x, ty + tw + 8f, r.width, 18f), "+" + (to - from - peek.Count) + " more", 12, Ui.Muted, TextAnchor.MiddleCenter, true);

                // The cheapest thing inside, and the open key.
                if (cheapest < int.MaxValue)
                    DrawPriceTag(new Rect(r.center.x - 70f, r.y + 226f, 140f, 26f), cheapest, me.Gold >= cheapest, "From ");
                else if (empty || c == 0)
                    Ui.Label(new Rect(r.x, r.y + 226f, r.width, 26f), empty ? "Nothing on the shelf" : "All bought", 13, Ui.Muted, TextAnchor.MiddleCenter, true);
                var key = new Rect(r.center.x - 90f, r.yMax - 52f, 180f, 36f);
                Ui.Pill(key, ac.WithAlpha(on ? 0.9f : 0.25f));
                Color kc = on ? new Color(0.06f, 0.06f, 0.1f) : ac;
                Ui.Label(new Rect(key.x, key.y, key.width - 18f, key.height), "Open", 15, kc, TextAnchor.MiddleCenter, true);
                Chevron(new Vector2(key.center.x + 30f, key.center.y), 1, kc);
                if (!popup && !empty && Ui.HitArea(r))
                    OpenShopCat(c, split);
            }
            Ui.Label(new Rect(0f, railY + ph + 26f, W, 18f), "Pick a category  ·  arrow keys and Enter work too", 12, Ui.Muted, TextAnchor.MiddleCenter, true);
        }

        void OpenShopCat(int c, int split)
        {
            if (c == 0 && split == 0)
                return;
            shopCat = c;
            shopSel = c == 0 ? 0 : split;
            shopTurn = shopSel;
        }

        /// A service's price, and whether it can't be used right now.
        int ServicePrice(Player me, int k, out bool used)
        {
            if (k >= 40)  // an Arms Dealer mod: maxed once you can't take another stack
            {
                int id = Game.ModIds[k - 40];
                used = !Upgrades.Available(id, game.OfferFor(me));
                return used ? int.MaxValue : Game.RoomTypePrice(me, id);
            }
            if (k >= 6)
            {
                used = me.Stash[k - 6] >= Market.StashMax;
                return Market.Prices[k - 6];
            }
            switch (k)
            {
                case 0: used = false; return Game.RestockPrice(me);
                case 1: used = me.Taken.Count == 0; return 0;  // (selling pays you)
                case 2: used = me.Hp >= me.MaxHp || me.Downed; return Game.HealPrice;
                case 4: used = game.RoomTokens.Count >= Expansion.MaxTokens; return Game.RoomKitPrice;
                case 5: used = false; return Game.VectorPackPrice;
                default: used = me.ReviveToken; return Game.RevivePrice;
            }
        }

        /// A Black Market buildable in the same frame as the cards, in the Black Market's teal: its glyph, what it does, how many you carry.
        void DrawBuildCard(Player me, int kind, Rect r, bool selected, float t, bool allowed)
        {
            int price = Market.Prices[kind], have = me.Stash[kind];
            bool full = have >= Market.StashMax, afford = me.Gold >= price && allowed && !full;
            Color rc = BlackMarketInk.ToColor();
            float dim = afford || full ? 1f : 0.5f;
            Ui.Glow(r, rc, selected ? 0.5f + 0.1f * Mathf.Sin(t * 4f) : 0.14f * dim);
            DkBox(r, rc, selected ? 0.9f : 0.4f);
            Ui.Fill(r, new Color(0.01f, 0.07f, 0.07f, 0.55f));
            CrtKit.Frame(r, selected ? 2f : 1f, selected ? Color.Lerp(rc, Color.white, 0.5f) : rc.WithAlpha(0.45f));
            var ribbon = new Rect(r.center.x - 40f, r.y + 12f, 80f, 20f);
            Ui.Pill(ribbon, rc.WithAlpha(0.85f * dim));
            Ui.Label(ribbon, kind == 0 ? "Teleport" : kind == (int)BuildKind.Turret ? "Sentry" : "Trap", 10, new Color(0.06f, 0.06f, 0.1f), TextAnchor.MiddleCenter, true);
            var tile = new Rect(r.center.x - 40f, r.y + 42f, 80f, 80f);
            Ui.Pill(new Rect(tile.x - 3f, tile.y - 3f, tile.width + 6f, tile.height + 6f), rc.WithAlpha(selected ? 0.35f : 0.18f));
            Ui.Pill(tile, new Color(rc.r * 0.22f, rc.g * 0.22f, rc.b * 0.22f, 1f));
            DrawBuildGlyph((BuildKind)kind, new Rect(tile.x, tile.y + (selected ? 2f * Mathf.Sin(t * 3f) : 0f), tile.width, tile.height), dim);
            Ui.Label(new Rect(r.x + 8f, r.y + 130f, r.width - 16f, 26f), Market.Names[kind], 18, new Color(1f, 1f, 1f, dim), TextAnchor.MiddleCenter, true);
            Ui.Fill(new Rect(r.x + 36f, r.y + 160f, r.width - 72f, 1f), rc.WithAlpha(0.4f));
            Ui.Label(new Rect(r.x + 14f, r.y + 166f, r.width - 28f, selected ? 78f : 130f), full ? "Your stash of these is full. Place some first." : Market.Blurbs[kind], 13, Ui.Text.WithAlpha(dim), TextAnchor.UpperCenter, false, true);
            if (selected && !full)
                DrawPickStrip(new Rect(r.x + 10f, r.yMax - 50f, r.width - 20f, 0f), 13, true, new List<string> { "Stash  " + have + " → " + (have + 1) }, -1, false);
            if (selected)
                DrawPriceTag(new Rect(r.center.x - 55f, r.yMax - 38f, 110f, 28f), price, me.Gold >= price, afford ? "Buy · " : "");
            else
                DrawPriceTag(new Rect(r.center.x - 34f, r.yMax - 38f, 68f, 26f), price, me.Gold >= price);
        }

        /// A buildable's mark, drawn with rings and bars in the middle of `tile` (the shop card, the draw screen's stash).
        static void DrawBuildGlyph(BuildKind kind, Rect tile, float alpha)
        {
            var ink = BlackMarketInk.ToColor();
            ink.a = alpha;
            float cx = tile.center.x, cy = tile.center.y;
            switch (kind)
            {
                case BuildKind.Teleporter:
                    Ui.Dot(new Rect(cx - 34f, cy - 14f, 28f, 28f), ink, true);
                    Ui.Dot(new Rect(cx - 27f, cy - 7f, 14f, 14f), ink, true);
                    Ui.Dot(new Rect(cx + 6f, cy - 14f, 28f, 28f), ink, true);
                    Ui.Dot(new Rect(cx + 13f, cy - 7f, 14f, 14f), ink, true);
                    for (int i = 0; i < 3; i++)
                        Ui.Fill(new Rect(cx - 3f + i * 0f, cy - 9f + i * 8f, 6f, 3f), ink);
                    break;
                case BuildKind.Turret:  // a sentry from above: four feet, the plate, the head and twin barrels
                    for (int i = 0; i < 4; i++)
                        Ui.Fill(new Rect(cx + (i % 2 == 0 ? -26f : 18f), cy + (i < 2 ? -26f : 18f), 8f, 8f), ink);
                    Ui.Dot(new Rect(cx - 22f, cy - 22f, 44f, 44f), ink, true);
                    Ui.Dot(new Rect(cx - 10f, cy - 10f, 20f, 20f), ink);
                    Ui.Fill(new Rect(cx + 4f, cy - 7f, 26f, 4f), ink);
                    Ui.Fill(new Rect(cx + 4f, cy + 3f, 26f, 4f), ink);
                    break;
                case BuildKind.Landmine:
                    Ui.Dot(new Rect(cx - 22f, cy - 22f, 44f, 44f), ink, true);
                    Ui.Dot(new Rect(cx - 8f, cy - 8f, 16f, 16f), ink);
                    break;
                default:  // the slow field: rings spreading out
                    Ui.Dot(new Rect(cx - 28f, cy - 28f, 56f, 56f), ink, true);
                    Ui.Dot(new Rect(cx - 17f, cy - 17f, 34f, 34f), ink, true);
                    Ui.Dot(new Rect(cx - 6f, cy - 6f, 12f, 12f), ink, true);
                    break;
            }
        }

        /// One shelf card: rarity ribbon, icon, name, description, price, and (in the middle) the green readout of what it changes.
        void DrawShopCard(Player me, int index, UpgradeDef u, Rect r, bool sold, bool selected, float t, bool canBuy)
        {
            Color rc = Upgrades.RarityColor(u.Rarity).ToColor();
            int price = Game.Price(me.Shelf[index]);
            bool afford = me.Gold >= price;
            float dim = sold || !afford ? 0.5f : 1f;
            // The picker's holographic screen (HudPicker.DrawHolo) in the rarity colour, with the same glow and outline.
            Ui.Glow(r, rc, selected ? 0.55f + 0.1f * Mathf.Sin(t * 4f) : 0.2f * dim);
            DrawHolo(r, rc, t);
            if (dim < 1f)  // sold or too dear: the screen dims
                Ui.Fill(r, new Color(0.01f, 0.012f, 0.03f, 0.5f));
            CrtKit.Frame(r, selected ? 2f : 1f, selected ? Color.Lerp(rc, Color.white, 0.55f) : rc.WithAlpha(0.5f * dim + 0.1f));
            string rarity = Upgrades.RarityName(u.Rarity);
            float rw = 24f + rarity.Length * 7.5f;
            var ribbon = new Rect(r.center.x - rw / 2f, r.y + 12f, rw, 20f);
            Ui.Pill(ribbon, rc.WithAlpha(0.85f * dim));
            Ui.Label(ribbon, rarity, 10, new Color(0.06f, 0.06f, 0.1f), TextAnchor.MiddleCenter, true);
            var tile = new Rect(r.center.x - 40f, r.y + 42f, 80f, 80f);
            Ui.Pill(new Rect(tile.x - 3f, tile.y - 3f, tile.width + 6f, tile.height + 6f), rc.WithAlpha(selected ? 0.35f : 0.18f));
            Ui.Pill(tile, new Color(rc.r * 0.22f, rc.g * 0.22f, rc.b * 0.22f, 1f));
            Ui.Icon(new Rect(tile.x + 10f, tile.y + 10f + (selected ? 2f * Mathf.Sin(t * 3f) : 0f), 60f, 60f), PixelArt.ForUpgrade(u), dim);
            Ui.Label(new Rect(r.x + 8f, r.y + 130f, r.width - 16f, 26f), u.Name, u.Name.Length > 16 ? 15 : 18, new Color(1f, 1f, 1f, dim), TextAnchor.MiddleCenter, true);
            Ui.Fill(new Rect(r.x + 36f, r.y + 160f, r.width - 72f, 1f), rc.WithAlpha(0.4f));
            string desc = Upgrades.DescFor(u, me.Weapon);
            var body = new Rect(r.x + 14f, r.y + 166f, r.width - 28f, selected ? 78f : 130f);
            if (u.Grants != AbilityId.None)  // an ability: what mastering it adds too (LobbyUi.cs)
                DrawDescAndMastery(body, desc, u.Grants, desc.Length > 70 ? 11 : 13, Ui.Text.WithAlpha(dim), true);
            else
                Ui.Label(body, desc, desc.Length > 70 ? 11 : 13, Ui.Text.WithAlpha(dim), TextAnchor.UpperCenter, false, true);
            if (selected && !sold)
            {
                var parts = ChangeParts(me, me.Shelf[index], 0, false);
                if (parts != null)
                    DrawPickStrip(new Rect(r.x + 10f, r.yMax - 50f, r.width - 20f, 0f), 13, true, parts, Upgrades.Count(me.Taken, me.Shelf[index]));
            }
            if (sold)
            {
                var stamp = new Rect(r.center.x - 60f, r.center.y - 18f, 120f, 36f);
                Ui.Pill(stamp, new Color(0.05f, 0.2f, 0.08f, 0.92f));
                Ui.Label(stamp, "BOUGHT", 19, Ui.Good, TextAnchor.MiddleCenter, true);
            }
            else if (selected)
                DrawPriceTag(new Rect(r.center.x - 55f, r.yMax - 38f, 110f, 28f), price, afford, afford && canBuy ? "Buy · " : "");
            else
                DrawPriceTag(new Rect(r.center.x - 34f, r.yMax - 38f, 68f, 26f), price, afford);
        }

        /// One of the Arms Dealer's weapon mods, in the mod teal: its icon, what it does, the stacks you hold and what the next one costs.
        void DrawModItem(Player me, int id, Rect r, bool selected, float t, bool allowed)
        {
            var u = Upgrades.All[id];
            Color rc = Upgrades.RarityColor(Rarity.Mod).ToColor(), ak = ArmsInk.ToColor();
            int held = Upgrades.Count(me.Taken, id), price = Game.RoomTypePrice(me, id);
            bool maxed = !Upgrades.Available(id, game.OfferFor(me)), afford = me.Gold >= price;
            float dim = maxed || !afford ? 0.5f : 1f;
            Ui.Glow(r, rc, selected ? 0.55f + 0.1f * Mathf.Sin(t * 4f) : 0.2f * dim);
            DrawHolo(r, rc, t);
            if (dim < 1f)
                Ui.Fill(r, new Color(0.01f, 0.012f, 0.03f, 0.5f));
            CrtKit.Frame(r, selected ? 2f : 1f, selected ? Color.Lerp(rc, Color.white, 0.55f) : rc.WithAlpha(0.5f * dim + 0.1f));
            var ribbon = new Rect(r.center.x - 48f, r.y + 12f, 96f, 20f);
            Ui.Pill(ribbon, ak.WithAlpha(0.85f * dim));
            Ui.Label(ribbon, "Weapon mod", 10, new Color(0.06f, 0.06f, 0.1f), TextAnchor.MiddleCenter, true);
            var tile = new Rect(r.center.x - 40f, r.y + 42f, 80f, 80f);
            Ui.Pill(new Rect(tile.x - 3f, tile.y - 3f, tile.width + 6f, tile.height + 6f), rc.WithAlpha(selected ? 0.35f : 0.18f));
            Ui.Pill(tile, new Color(rc.r * 0.22f, rc.g * 0.22f, rc.b * 0.22f, 1f));
            Ui.Icon(new Rect(tile.x + 10f, tile.y + 10f + (selected ? 2f * Mathf.Sin(t * 3f) : 0f), 60f, 60f), PixelArt.ForUpgrade(u), dim);
            // The stacks you hold: a square each, filled.
            for (int s = 0; s < u.MaxStacks; s++)
            {
                var sq = new Rect(r.center.x - u.MaxStacks * 7f + s * 14f + 2f, tile.yMax + 6f, 10f, 10f);
                Ui.Fill(sq, s < held ? rc : rc.WithAlpha(0.18f));
            }
            Ui.Label(new Rect(r.x + 8f, r.y + 140f, r.width - 16f, 24f), u.Name, u.Name.Length > 16 ? 15 : 18, new Color(1f, 1f, 1f, dim), TextAnchor.MiddleCenter, true);
            Ui.Fill(new Rect(r.x + 36f, r.y + 168f, r.width - 72f, 1f), rc.WithAlpha(0.4f));
            string desc = Upgrades.DescFor(u, me.Weapon);
            Ui.Label(new Rect(r.x + 14f, r.y + 174f, r.width - 28f, selected ? 72f : 124f), desc, desc.Length > 70 ? 11 : 13, Ui.Text.WithAlpha(dim), TextAnchor.UpperCenter, false, true);
            if (selected && !maxed)
            {
                var parts = ChangeParts(me, id, 0, false);
                if (parts != null)
                    DrawPickStrip(new Rect(r.x + 10f, r.yMax - 50f, r.width - 20f, 0f), 13, true, parts, held);
            }
            if (maxed)
            {
                var stamp = new Rect(r.center.x - 60f, r.yMax - 40f, 120f, 30f);
                Ui.Pill(stamp, new Color(0.05f, 0.2f, 0.08f, 0.92f));
                Ui.Label(stamp, held >= u.MaxStacks ? "MAXED" : "NOT FOR YOU", 15, Ui.Good, TextAnchor.MiddleCenter, true);
            }
            else if (selected)
                DrawPriceTag(new Rect(r.center.x - 55f, r.yMax - 38f, 110f, 28f), price, afford, afford && allowed ? "Buy · " : "");
            else
                DrawPriceTag(new Rect(r.center.x - 34f, r.yMax - 38f, 68f, 26f), price, afford);
        }

        /// One service in the same frame as the cards, in gold: Add stock, Sell upgrade, Full heal, Revive token, Floor kit, Vector pack.
        void DrawShopService(Player me, int k, Rect r, bool selected, float t, bool shopping, bool allowed)
        {
            if (k >= 40)
            {
                DrawModItem(me, Game.ModIds[k - 40], r, selected, t, shopping && allowed);
                return;
            }
            if (k >= 6)
            {
                DrawBuildCard(me, k - 6, r, selected, t, shopping && allowed);
                return;
            }
            int price = ServicePrice(me, k, out bool used);
            bool afford = me.Gold >= price && shopping && !used && allowed;
            Color rc = shopAtMedic ? MedicInk.ToColor() : CrtStyle.Gold;  // (the Medic's heals in its rose)
            float dim = afford || used ? 1f : 0.5f;
            string desc;
            List<string> parts;
            switch (k)
            {
                case 0:
                    desc = Game.ShelfCount(me) + Game.StockSize > Game.MaxShelf ? "Two more items join the shelf; the oldest bought ones make room." : "Two more items join the shelf. Each add costs more.";
                    parts = used ? null : new List<string> { "Cards  " + Game.ShelfCount(me) + " → " + Mathf.Min(Game.MaxShelf, Game.ShelfCount(me) + Game.StockSize), "Next add  " + price + " → " + (price + 25) };
                    break;
                case 1:
                    desc = me.Taken.Count == 0 ? "You have nothing to sell" : "Sell one stack for half its shelf price. Abilities it gave you go too.";
                    parts = me.Taken.Count == 0 ? null : new List<string> { "Upgrades  " + me.Taken.Count + " → " + (me.Taken.Count - 1) };
                    break;
                case 2:
                    desc = me.Hp >= me.MaxHp ? "You're at full health" : "Back to full health.";
                    parts = me.Hp >= me.MaxHp || me.Downed ? null : new List<string> { "HP  " + Mathf.CeilToInt(me.Hp) + " → " + Mathf.CeilToInt(me.MaxHp) };
                    break;
                case 4:
                    desc = used ? "Kit slots are full" : "Turn a room into a hazard floor.";
                    parts = used ? null : new List<string> { "Kit slots  " + game.RoomTokens.Count + "/" + Expansion.MaxTokens + " → " + (game.RoomTokens.Count + 1) + "/" + Expansion.MaxTokens };
                    break;
                case 5:
                    desc = Game.VectorPack + " more vectors to build with. Can go past your cap.";
                    parts = new List<string> { "Vectors  " + me.Vectors + " → " + (me.Vectors + Game.VectorPack) };
                    break;
                default:
                    desc = me.ReviveToken ? "You have one" : "Get back up once if you go down.";
                    parts = me.ReviveToken ? null : new List<string> { "Revive token  0 → 1" };
                    break;
            }
            Ui.Glow(r, rc, selected ? 0.5f + 0.1f * Mathf.Sin(t * 4f) : 0.14f * dim);
            DkBox(r, rc, selected ? 0.9f : 0.4f);
            Ui.Fill(r, new Color(0.1f, 0.08f, 0.02f, 0.55f));
            CrtKit.Frame(r, selected ? 2f : 1f, selected ? Color.Lerp(rc, Color.white, 0.5f) : rc.WithAlpha(0.45f));
            var ribbon = new Rect(r.center.x - 40f, r.y + 12f, 80f, 20f);
            Ui.Pill(ribbon, rc.WithAlpha(0.85f * dim));
            Ui.Label(ribbon, "Service", 10, new Color(0.06f, 0.06f, 0.1f), TextAnchor.MiddleCenter, true);
            var tile = new Rect(r.center.x - 40f, r.y + 42f, 80f, 80f);
            Ui.Pill(new Rect(tile.x - 3f, tile.y - 3f, tile.width + 6f, tile.height + 6f), rc.WithAlpha(selected ? 0.35f : 0.18f));
            Ui.Pill(tile, new Color(rc.r * 0.22f, rc.g * 0.22f, rc.b * 0.22f, 1f));
            Ui.Icon(new Rect(tile.x + 10f, tile.y + 10f + (selected ? 2f * Mathf.Sin(t * 3f) : 0f), 60f, 60f), PixelArt.Get(ServiceIcons[k]), used ? 0.4f : dim);
            Ui.Label(new Rect(r.x + 8f, r.y + 130f, r.width - 16f, 26f), ServiceNames[k], 18, new Color(1f, 1f, 1f, used ? 0.45f : dim), TextAnchor.MiddleCenter, true);
            Ui.Fill(new Rect(r.x + 36f, r.y + 160f, r.width - 72f, 1f), rc.WithAlpha(0.4f));
            Ui.Label(new Rect(r.x + 14f, r.y + 166f, r.width - 28f, selected ? 78f : 130f), desc, 13, Ui.Text.WithAlpha(used ? 0.6f : dim), TextAnchor.UpperCenter, false, true);
            if (selected && parts != null)
                DrawPickStrip(new Rect(r.x + 10f, r.yMax - 50f, r.width - 20f, 0f), 13, true, parts, -1, false);
            if (used && k >= 2)
                Ui.Icon(new Rect(r.center.x - 10f, r.yMax - 38f, 20f, 20f), PixelArt.Get("ui_check"), Ui.Good);
            else if (k == 1)
                Ui.Label(new Rect(r.x + 8f, r.yMax - 38f, r.width - 16f, 26f), "Sells for 50%", 14, CrtStyle.Gold, TextAnchor.MiddleCenter, true);
            else if (selected)
                DrawPriceTag(new Rect(r.center.x - 55f, r.yMax - 38f, 110f, 28f), price, me.Gold >= price, afford ? "Buy · " : "");
            else
                DrawPriceTag(new Rect(r.center.x - 34f, r.yMax - 38f, 68f, 26f), price, me.Gold >= price);
        }

        /// Above the wave panel, with the path chip: your Bazaar gold, while you're on the Bazaar or have some.
        bool DrawGoldChip(float x, float y)
        {
            var me = game.Me;
            if (me == null || (me.Gold <= 0 && game.CurrentPath != PathId.Bazaar))
                return false;
            string text = me.Gold + " gold";
            var chip = new Rect(x, y, 34f + Ui.TextWidth(text, 11, true) + 10f, 20f);
            Ui.Pill(chip, new Color(0f, 0f, 0f, 0.55f));
            Ui.Fill(new Rect(chip.x + 3f, chip.y + 4f, 3f, chip.height - 8f), CrtStyle.Gold);
            Ui.Icon(new Rect(chip.x + 12f, chip.y + 3f, 14f, 14f), PixelArt.Get("ui_coin"));
            Ui.Label(new Rect(chip.x + 30f, chip.y, chip.width - 30f, chip.height), text, 11, CrtStyle.Gold, TextAnchor.MiddleLeft, true);
            return true;
        }

        /// A gold price: a coin and the amount (red when you can't afford it).
        void DrawPriceTag(Rect r, int price, bool afford, string prefix = "")
        {
            Ui.Pill(r, afford ? CrtStyle.Gold.WithAlpha(prefix.Length > 0 ? 0.32f : 0.16f) : new Color(1f, 0.35f, 0.3f, 0.14f));
            Ui.Icon(new Rect(r.x + 8f, r.y + r.height / 2f - 7f, 14f, 14f), PixelArt.Get("ui_coin"), afford ? 1f : 0.6f);
            Ui.Label(new Rect(r.x + 26f, r.y, r.width - 30f, r.height), prefix + price, 13, afford ? CrtStyle.Gold : new Color(1f, 0.55f, 0.5f), TextAnchor.MiddleLeft, true);
        }

        /// Your teammates' gold and whether they're done, each with a Give button (and its popup).
        void DrawShopTeam(Player me, Rect area, bool popup)
        {
            float x = area.x;
            Player giving = null;
            Rect givingChip = default(Rect);
            foreach (var p in game.Players.Values)
            {
                if (p.Id == game.MyId)
                    continue;
                // [role] Name  Shopping  (coin) 112  [Give]
                string state = p.ShopDone ? "Done" : "Shopping", gold = p.Gold.ToString();
                float nw = Ui.TextWidth(p.Name, 12, true), sw2 = Ui.TextWidth(state, 11), gw = Ui.TextWidth(gold, 12, true);
                float w = 32f + nw + 8f + sw2 + 12f + 18f + gw + 10f + 48f;
                var chip = new Rect(x, area.y, w, area.height);
                DkHud(chip, p.ShopDone ? Ui.Good : (Color?)null);
                Ui.Icon(new Rect(chip.x + 8f, chip.y + 9f, 18f, 18f), PixelArt.Get(RoleIcons[(int)p.Role]), p.Def.Color.ToColor());
                float cx = chip.x + 32f;
                Ui.Label(new Rect(cx, chip.y, nw + 4f, chip.height), p.Name, 12, Color.white, TextAnchor.MiddleLeft, true);
                cx += nw + 8f;
                Ui.Label(new Rect(cx, chip.y, sw2 + 4f, chip.height), state, 11, p.ShopDone ? Ui.Good : Ui.Muted, TextAnchor.MiddleLeft);
                cx += sw2 + 12f;
                Ui.Icon(new Rect(cx, chip.y + 11f, 14f, 14f), PixelArt.Get("ui_coin"));
                Ui.Label(new Rect(cx + 18f, chip.y, gw + 4f, chip.height), gold, 12, CrtStyle.Gold, TextAnchor.MiddleLeft, true);
                if ((!popup || shopGiveTo == p.Id) && DkKey(new Rect(chip.xMax - 48f, chip.y + 7f, 40f, 22f), "Give", Ui.GoldButton, false, 11))
                    shopGiveTo = shopGiveTo == p.Id ? 0 : p.Id;
                if (shopGiveTo == p.Id)
                {
                    giving = p;
                    givingChip = chip;
                }
                x += w + 8f;
            }
            if (giving == null)
            {
                shopGiveTo = 0;
                return;
            }
            // The Give popup above the teammate's chip.
            var pop = new Rect(Mathf.Min(givingChip.x, W - 290f), givingChip.y - 104f, 270f, 96f);
            DkBox(pop, CrtStyle.Gold, 0.9f);
            Ui.Label(new Rect(pop.x + 12f, pop.y + 8f, pop.width - 24f, 18f), "Give " + giving.Name + " gold", 13, Color.white, TextAnchor.MiddleLeft, true);
            int[] amounts = { 10, 50, 100, me.Gold };
            for (int k = 0; k < amounts.Length; k++)
            {
                bool all = k == amounts.Length - 1;
                var b = new Rect(pop.x + 12f + k * 62f, pop.y + 32f, all ? 60f : 56f, 28f);
                bool ok = amounts[k] > 0 && me.Gold >= amounts[k];
                bool was = GUI.enabled;
                GUI.enabled = ok;
                if (DkKey(b, all ? "All " + me.Gold : amounts[k].ToString(), Ui.GoldButton, false, 12))
                {
                    game.Shop(ShopAction.Give, giving.Id, amounts[k]);
                    shopGiveTo = 0;
                }
                GUI.enabled = was;
            }
            Ui.Label(new Rect(pop.x + 12f, pop.y + 66f, pop.width - 24f, 24f), giving.ShopDone ? giving.Name + " is done: this reopens their shop." : "It goes straight into their wallet.", 11,
                giving.ShopDone ? CrtStyle.Gold : Ui.Muted, TextAnchor.MiddleLeft, false, true);
            if (Event.current.type == EventType.MouseDown && !pop.Contains(Event.current.mousePosition) && !givingChip.Contains(Event.current.mousePosition))
                shopGiveTo = 0;  // a click elsewhere closes it
        }

        /// Sell an upgrade: everything you've taken, as buttons; one click sells one stack for half its shelf price.
        void DrawSellUpgrade(Player me)
        {
            var seen = new List<int>();
            foreach (int u in me.Taken)
                if (!seen.Contains(u))
                    seen.Add(u);
            const int perRow = 4;
            float bw = 180f, bh = 34f, gap = 8f;
            int rows = (seen.Count + perRow - 1) / perRow;
            float pw = perRow * bw + (perRow - 1) * gap + 40f, ph = 110f + rows * (bh + gap);
            var r = new Rect(W / 2f - pw / 2f, Mathf.Max(30f, H / 2f - ph / 2f), pw, ph);
            Ui.Fill(new Rect(0, 0, W, H), new Color(0f, 0f, 0f, 0.5f));
            DkBox(r, CrtStyle.Gold, 0.9f);
            Ui.Label(new Rect(r.x + 20f, r.y + 14f, r.width - 40f, 24f), "Sell an upgrade  ·  50% of its shelf price", 17, Color.white, TextAnchor.MiddleLeft, true);
            Ui.Label(new Rect(r.x + 20f, r.y + 38f, r.width - 40f, 18f), "Sells one stack. Abilities it gave you go too.", 12, Ui.Muted);
            for (int i = 0; i < seen.Count; i++)
            {
                var u = Upgrades.All[seen[i]];
                int have = Upgrades.Count(me.Taken, seen[i]);
                var b = new Rect(r.x + 20f + (i % perRow) * (bw + gap), r.y + 64f + (i / perRow) * (bh + gap), bw, bh);
                var rc = Upgrades.RarityColor(u.Rarity).ToColor();
                bool over = b.Contains(Event.current.mousePosition);
                DkHud(b, over ? rc : (Color?)null);
                Ui.Icon(new Rect(b.x + 6f, b.y + 5f, 24f, 24f), PixelArt.ForUpgrade(u));
                Ui.Label(new Rect(b.x + 36f, b.y, b.width - 76f, b.height), u.Name + (have > 1 ? "  ×" + have : ""), 12, over ? Color.white : Ui.Text, TextAnchor.MiddleLeft, true);
                Ui.Label(new Rect(b.xMax - 44f, b.y, 38f, b.height), "+" + Game.SellPrice(seen[i]), 12, CrtStyle.Gold, TextAnchor.MiddleRight, true);
                if (Ui.HitArea(b))
                {
                    game.Shop(ShopAction.Sell, seen[i]);
                    shopSellOpen = false;
                }
            }
            if (DkKey(new Rect(r.xMax - 120f, r.yMax - 40f, 100f, 28f), "Cancel", Ui.Neutral))
                shopSellOpen = false;
        }
    }
}
