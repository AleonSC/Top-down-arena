using UnityEngine;

namespace Arena
{
    /// The lobby's Saved loadouts drawer (Core/Favorites.cs): the star key beside the Loadout key
    /// opens it over the right column (the preview and stats stay beside it, so a load shows at once). One card per
    /// saved loadout with LOAD, a pencil to rename it, the home key (the default: every new lobby starts with it, ApplyDefaultFavorite),
    /// and delete (click X, then SURE?), SAVE CURRENT LOADOUT (type a name, Enter saves), and dashed empty slots up to Favorites.Slots.
    public partial class ArenaApp
    {
        bool favOpen;          // the drawer is open (over the loadout's right column)
        bool favNaming;        // typing a name for the current loadout
        string favNameText = "";
        int favSure = -1;      // the card whose X was clicked once (a second click deletes)
        int favRenaming = -1;  // the card whose name is being typed over (its pencil key)
        string favRenameText = "";
        string favNote = "";
        float favNoteUntil;

        /// The Saved star: a square key just right of the Loadout key (LobbyLayout.cs), lit while the drawer is open.
        void DrawFavoritesKey(Rect key, bool calm)
        {
            var prof = session.Game.Profile;
            int n = prof != null ? prof.Favorites.Count : 0;
            bool on = favOpen && lobbyTab == 0;
            bool hit = LobbyKit.FolderTab(key, "", on, PixelArt.Get("ui_star"), n > 0 ? CrtStyle.Gold : on ? Color.white : CrtStyle.Ink.WithAlpha(0.7f));  // gold once anything is saved
            if (key.Contains(Event.current.mousePosition))
            {
                lockedTip = key;  // (LobbyUi.cs's hover tip, drawn last)
                lockedTipOn = true;
                lockedTipText = "Saved loadouts  " + n + "/" + Favorites.Slots;
            }
            if (hit && favOpen && lobbyTab == 0)
                CloseFavorites();  // (lit: a second click goes back to the loadout)
            else if (hit)
            {
                lobbyTab = 0;  // (from another tab: back to the loadout, drawer open)
                favOpen = true;
                favNaming = false;
                favRenaming = -1;
                favSure = -1;
            }
        }

        void CloseFavorites()
        {
            favOpen = false;
            favNaming = false;
            favRenaming = -1;
            favSure = -1;
        }

        void DrawFavorites(LobbyEntry me, Rect r, bool calm)
        {
            var prof = session.Game.Profile;
            Ui.Fill(r, CrtStyle.DeepShade.WithAlpha(0.97f));  // (covers the picks under it)
            LobbyKit.Panel(r);
            int count = prof != null ? prof.Favorites.Count : 0;
            LobbyKit.Heading(r.x + 16f, r.y + 10f, r.width - 32f, "Saved loadouts", count + " of " + Favorites.Slots, calm);
            if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape && !favNaming && favRenaming < 0 && favOpen)
            {
                CloseFavorites();  // (the star or the Loadout key also close it)
                Event.current.Use();
                return;
            }
            float cardH = Mathf.Min(78f, (r.height - 60f) / Favorites.Slots - 8f);
            float y = r.y + 52f;
            for (int i = 0; i < Favorites.Slots; i++)
            {
                var c = new Rect(r.x + 16f, y, r.width - 32f, cardH);
                if (i < count)
                {
                    if (FavCard(c, prof.Favorites[i], i, me, calm))
                        return;  // (deleted: the list changed under the loop)
                }
                else if (i == count)
                    FavSaveSlot(c, me, prof, calm);
                else
                    DkKey(c, "EMPTY SLOT", false, calm, size: 13, locked: true);
                y += cardH + 8f;
            }
            if (Time.unscaledTime < favNoteUntil)
                Ui.Label(new Rect(r.x + 16f, r.yMax - 26f, r.width - 32f, 20f), favNote, 12, CrtStyle.Gold, TextAnchor.MiddleLeft, true);
        }

        /// One saved loadout. True when it was deleted.
        bool FavCard(Rect c, FavLoadout f, int index, LobbyEntry me, bool calm)
        {
            var col = (Defs.Get(f.Role).Color).ToColor();
            bool on = f.Matches(me);
            bool locked = f.Role == Role.Wildcard && !WildcardOpen || Favorites.UsesHidden(f);
            DkKey(c, "", on, calm, accent: col, enabled: false);
            Ui.Fill(new Rect(c.x, c.y, 3f, c.height), col.WithAlpha(0.85f));
            float isz = Mathf.Min(40f, c.height - 20f);
            Ui.Icon(new Rect(c.x + 14f, c.center.y - isz / 2f, isz, isz), PixelArt.Get(f.Role == Role.Wildcard ? "role_dps" : Classes.Get(f.Kit).Icon), Color.white);
            float tx = c.x + 66f, tw = c.width - 66f - 148f;
            float line = c.height / 3.4f;
            FavNameLine(new Rect(tx, c.y + 4f, tw, line + 4f), f, index, calm);
            Ui.Label(new Rect(tx, c.y + 4f + line, tw, line), FavKitText(f), 13, Color.Lerp(col, Color.white, 0.15f), TextAnchor.MiddleLeft, true);
            Ui.Label(new Rect(tx, c.y + 4f + line * 2f, tw, line), LobbyKit.Truncate(FavGearText(f), 11, tw, false), 11, CrtStyle.CardSub, TextAnchor.MiddleLeft);
            var kr = new Rect(c.xMax - 104f, c.center.y - 17f, 92f, 34f);
            FavDefaultKey(new Rect(kr.x - 32f, kr.y, 26f, kr.height), index, locked, calm);
            if (on)
            {
                DkKey(kr, "EQUIPPED", true, calm, PixelArt.Get("ui_check"), size: 12, minSize: 9, accent: CrtStyle.Good, enabled: false);
                return false;
            }
            if (favSure == index)
            {
                if (DkKey(kr, "SURE?", true, calm, size: 13, minSize: 9, danger: true))
                {
                    favSure = -1;
                    var prof = session.Game.Profile;
                    favRenaming = -1;
                    if (Favorites.Delete(prof, index))
                        prof.Save();
                    return true;
                }
                return false;
            }
            if (DkKey(new Rect(kr.x, kr.y, 62f, kr.height), "LOAD", false, calm, size: 14, minSize: 10, locked: locked))
                LoadFavorite(f);
            if (DkKey(new Rect(kr.xMax - 26f, kr.y, 26f, kr.height), "X", false, calm, size: 12, minSize: 9, danger: true))
                favSure = index;
            return false;
        }

        /// The card's name with a pencil key after it; renaming, a text box in its place (Enter or the tick keeps it, Esc cancels).
        void FavNameLine(Rect r, FavLoadout f, int index, bool calm)
        {
            if (favRenaming != index)
            {
                string shown = LobbyKit.Truncate(f.Name, 18, r.width - 30f);
                Ui.Label(r, shown, 18, Color.white, TextAnchor.MiddleLeft, true);
                float nw = Mathf.Min(Ui.TextWidth(shown, 18, true), r.width - 30f);
                var prof = session.Game.Profile;
                if (prof != null && prof.DefaultFav == index && r.x + nw + 100f < r.xMax + 30f)
                {
                    var tag = new Rect(r.x + nw + 36f, r.center.y - 8f, 58f, 16f);  // (the default loadout's tag, after the pencil)
                    Ui.Fill(tag, CrtStyle.Gold.WithAlpha(0.85f));
                    Ui.Label(tag, "DEFAULT", 10, CrtStyle.DeepShade, TextAnchor.MiddleCenter, true);
                }
                if (FavIconKey(new Rect(r.x + nw + 8f, r.center.y - 11f, 22f, 22f), "ui_pencil", Color.white, calm))
                {
                    favRenaming = index;
                    favRenameText = f.Name;
                    favNaming = false;
                    favSure = -1;
                }
                return;
            }
            var box = new Rect(r.x - 4f, r.y, r.width - 26f, r.height);
            Ui.Fill(box, new Color(1f, 1f, 1f, 0.08f));
            GUI.SetNextControlName("fav_rename");
            favRenameText = Ui.BareField(new Rect(box.x + 4f, box.y, box.width - 8f, box.height), favRenameText, Favorites.NameMax, 17);
            if (GUI.GetNameOfFocusedControl() != "fav_rename" && Event.current.type == EventType.Repaint)
                GUI.FocusControl("fav_rename");
            bool enter = Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter);
            bool esc = Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape;
            if (FavIconKey(new Rect(box.xMax + 4f, r.center.y - 11f, 22f, 22f), "ui_check", CrtStyle.Good, calm) || enter)
            {
                var prof = session.Game.Profile;
                if (Favorites.Rename(prof, index, favRenameText))
                    prof.Save();
                favRenaming = -1;
                GUI.FocusControl(null);
                if (enter) Event.current.Use();
            }
            else if (esc)
            {
                favRenaming = -1;
                GUI.FocusControl(null);
                Event.current.Use();
            }
        }

        /// The card's default key: a star, gold while this is the loadout every new lobby starts with; a click sets or clears it.
        void FavDefaultKey(Rect k, int index, bool locked, bool calm)
        {
            var prof = session.Game.Profile;
            bool isDefault = prof != null && prof.DefaultFav == index;
            if (FavIconKey(k, "ui_star", isDefault ? CrtStyle.Gold : new Color(0.6f, 0.6f, 0.65f, 0.45f), calm) && !locked && Favorites.ToggleDefault(prof, index))
            {
                prof.Save();
                favNote = prof.DefaultFav == index ? "\"" + prof.Favorites[index].Name + "\" loads in every new lobby" : "No default loadout";
                favNoteUntil = Time.unscaledTime + 2.5f;
            }
            if (k.Contains(Event.current.mousePosition))
            {
                lockedTip = k;  // (LobbyUi.cs's hover tip, drawn last)
                lockedTipOn = true;
                lockedTipText = isDefault ? "Default loadout: click to clear" : "Make this the default loadout for every new lobby";
            }
        }

        /// A new lobby (Host or Join) starts with the default saved loadout: its picks seed the lobby's own choices and its
        /// perks are equipped. Skipped while it's a Wildcard and Wildcard is still locked, or uses a hidden class.
        void ApplyDefaultFavorite()
        {
            var prof = session.Game.Profile;
            var f = Favorites.Default(prof);
            if (f == null || (f.Role == Role.Wildcard && !WildcardOpen) || Favorites.UsesHidden(f))
                return;
            hostRole = f.Role;
            joinRole = f.Role;
            if (f.Role != Role.Wildcard) kitChoice = f.Kit;
            weaponChoice = f.Weapon;
            abilityChoice = f.Ability;
            ultChoice = f.Ult;
            wildSecond = Defs.WildSecond(f.Wild);
            if (Favorites.EquipPerks(prof, f))
                prof.Save();
        }

        /// A small square key with just an icon, centred.
        static bool FavIconKey(Rect k, string icon, Color tint, bool calm)
        {
            bool hit = DkKey(k, "", false, calm, size: 11);
            Ui.Icon(new Rect(k.center.x - 7f, k.center.y - 7f, 14f, 14f), PixelArt.Get(icon), tint.WithAlpha(k.Contains(Event.current.mousePosition) ? 1f : 0.75f));
            return hit;
        }

        void FavSaveSlot(Rect c, LobbyEntry me, Profile prof, bool calm)
        {
            if (!favNaming)
            {
                if (DkKey(c, "SAVE CURRENT LOADOUT", false, calm, PixelArt.Get("ui_star"), colorIcon: true, size: 15, minSize: 10, sub: FavKitText(me) + "  ·  " + Defs.Weapon(me.Role, me.Kit, me.Weapon).Name))
                {
                    favNaming = true;
                    favNameText = Favorites.DefaultName(me);
                    favSure = -1;
                    favRenaming = -1;
                }
                return;
            }
            // Naming it: a text box with the default name ready, SAVE and cancel.
            DkKey(c, "", true, calm, enabled: false);
            Ui.Label(new Rect(c.x + 14f, c.y + 6f, 200f, 16f), "NAME THIS LOADOUT", 10, CrtStyle.Head, TextAnchor.MiddleLeft, true);
            var box = new Rect(c.x + 14f, c.y + 24f, c.width - 150f, c.height - 32f);
            Ui.Fill(box, new Color(1f, 1f, 1f, 0.08f));
            GUI.SetNextControlName("fav_name");
            favNameText = Ui.BareField(new Rect(box.x + 6f, box.y, box.width - 12f, box.height), favNameText, Favorites.NameMax, 17);
            if (GUI.GetNameOfFocusedControl() != "fav_name" && Event.current.type == EventType.Repaint)
                GUI.FocusControl("fav_name");
            bool enter = Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter);
            bool esc = Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape;
            var kr = new Rect(c.xMax - 126f, c.center.y - 17f, 80f, 34f);
            if (DkKey(kr, "SAVE", false, calm, PixelArt.Get("ui_check"), size: 13, minSize: 10, accent: CrtStyle.Good) || enter)
            {
                if (Favorites.Save(prof, favNameText, me))
                {
                    prof.Save();
                    favNote = "Saved \"" + prof.Favorites[prof.Favorites.Count - 1].Name + "\"";
                    favNoteUntil = Time.unscaledTime + 2.5f;
                }
                favNaming = false;
                GUI.FocusControl(null);
                if (enter) Event.current.Use();
            }
            else if (DkKey(new Rect(kr.xMax + 6f, kr.y, 34f, 34f), "X", false, calm, size: 12, minSize: 9, danger: true) || esc)
            {
                favNaming = false;
                GUI.FocusControl(null);
                if (esc) Event.current.Use();
            }
        }

        void LoadFavorite(FavLoadout f)
        {
            var prof = session.Game.Profile;
            if (Favorites.Load(session, prof, f))
            {
                prof.Save();
                session.ShareCosmetics();  // (the perks it was saved with: your seat shows them)
            }
            // The lobby's own picks follow, as if each key had been pressed (they seed the next Host / Join).
            hostRole = f.Role;
            joinRole = f.Role;
            if (f.Role != Role.Wildcard) kitChoice = f.Kit;
            weaponChoice = f.Weapon;
            abilityChoice = f.Ability;
            ultChoice = f.Ult;
            wildSecond = Defs.WildSecond(f.Wild);
            wildPickOpen = -1;
            detailSel = 0;
            favNote = "Loaded \"" + f.Name + "\"";
            favNoteUntil = Time.unscaledTime + 2.5f;
        }

        static string FavKitText(FavLoadout f) => f.Role == Role.Wildcard ? "Wildcard" : Defs.KitName(f.Kit) + " " + Defs.Get(f.Role).Name;
        static string FavKitText(LobbyEntry e) => e.Role == Role.Wildcard ? "Wildcard" : Defs.KitName(e.Kit) + " " + Defs.Get(e.Role).Name;

        static string FavGearText(FavLoadout f)
        {
            string ab = Upgrades.Ability(Upgrades.FirstAbility(f.Role, f.Kit, f.Ability)).Name;
            string ult = Upgrades.Ability(Upgrades.Ultimate(f.Role, Upgrades.UltKitOf(f.Role, f.Kit, f.Ult), f.Ult)).Name;
            return Defs.Weapon(f.Role, f.Kit, f.Weapon).Name + "  ·  " + ab + "  ·  " + ult;
        }
    }
}
