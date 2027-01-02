using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The arrival tour (owner Dec 3 2026): right after you place a piece (or buy a mystery room) in a break, the build map steps aside,
    /// your camera flies to the new room (Core/ArrivingRooms.cs), holds while gold brackets slam down round it and its blast doors lock
    /// (ArrivalSeal), flies back to you and the build map comes back. Rooms placed with the map closed are toured at once. Letterbox bars
    /// and the scan band read ROOM SEALED. Only your own screen: teammates play on undisturbed. A room is toured once; the tour stops if
    /// the wave starts or you open the build map yourself. The camera zooms out on the way so the whole room fits the screen (`FitZoom`,
    /// CameraZoom.cs), and holds on a mystery room until it has drawn itself in (the Twin Trace and Tile build, MysteryDoorLook.cs).
    public partial class ArenaApp
    {
        const float ArrTourPan = 0.45f, ArrTourBack = 0.45f;

        readonly List<V2> arrTourSpots = new List<V2>();
        readonly List<V2[]> arrTourBoxes = new List<V2[]>();  // (min, max)  // each toured room's bounds (world), for the brackets
        readonly List<float> arrTourHolds = new List<float>();  // each stop's hold (s): longer for a mystery room still drawing itself in
        readonly HashSet<long> arrToured = new HashSet<long>();  // rooms already shown (by their box's corner)
        System.Predicate<long> arrGone;  // is the room with this key off the map? (made once)
        float arrTourAt = -1f;  // unscaled time the tour began (below 0: none)
        int arrTourLit = -1;    // the room whose seal last played
        float arrPendingAt = -1f;  // a fresh room of yours was seen (unscaled time): the tour waits for the map's own slam first
        bool arrReturn;            // the tour hid the build map: bring it back after

        const float ArrPlaceDelay = 0.55f;  // the build map's slam-in (BuildMotion.cs) plays before it steps aside

        float ArrTourTotal => ArrStopAt(arrTourSpots.Count) + ArrTourBack;

        /// Seconds into the tour that stop i's pan starts (i = the stop count: the flight back).
        float ArrStopAt(int i)
        {
            float t = 0f;
            for (int j = 0; j < i && j < arrTourHolds.Count; j++)
                t += ArrTourPan + arrTourHolds[j];
            return t;
        }

        /// The stop the tour is at, `t` seconds in (its pan or its hold; the stop count: flying back), and how long into it.
        int ArrStopOf(float t, out float into)
        {
            int i = 0;
            float at = 0f;
            while (i < arrTourHolds.Count && t >= at + ArrTourPan + arrTourHolds[i])
                at += ArrTourPan + arrTourHolds[i++];
            into = t - at;
            return i;
        }
        bool ArrTouring => arrTourAt >= 0f && arrTourSpots.Count > 0;

        /// Each frame (from TickArrivals): starts the tour as the build window closes in a break, plays each room's seal as the
        /// camera reaches it, and ends it.
        void TickArrivalTour()
        {
            float now = Time.unscaledTime;
            if (arrToured.Count > 0)  // (rooms gone, by a new run or a map reset: a room built on that spot later is new. The map is never empty in between: it gets its core at once)
                arrToured.RemoveWhere(arrGone ?? (arrGone = ArrGone));
            if (game.State != MatchState.Intermission)
            {
                arrPendingAt = -1f;
                arrReturn = false;
            }
            else if (!ArrTouring && ArrFreshMine())
            {
                if (arrPendingAt < 0f)
                    arrPendingAt = now;
                if (now - arrPendingAt >= ArrPlaceDelay || !expOpen)
                {
                    arrPendingAt = -1f;
                    if (expOpen)
                    {
                        arrReturn = true;  // (it steps aside for the tour and comes back after)
                        expOpen = false;
                        expDrawing = expDragging = false;
                    }
                    StartArrivalTour();
                }
            }
            if (!ArrTouring)
                return;
            float age = now - arrTourAt;
            if (game.State != MatchState.Intermission || age > ArrTourTotal || expOpen)
            {
                bool back = arrReturn && !expOpen && age > ArrTourTotal && game.State == MatchState.Intermission && game.ExpandOpen;
                arrTourAt = -1f;
                arrTourLit = -1;
                arrReturn = false;
                if (back)
                    expOpen = true;  // the build map comes back
                return;
            }
            float k;
            int at = ArrTourHolding(out k);
            if (at >= 0 && at != arrTourLit)
            {
                arrTourLit = at;
                sounds?.Play(Sfx.ArrivalSeal, 0.8f, now);
                Shake(0.12f);
                Ring(arrTourSpots[at], 220f, 0.5f, ArrivalGold.WithAlpha(0.7f));
            }
        }

        bool ArrGone(long key)
        {
            foreach (var r in game.Expanded)
                if (ArrKey(r) == key)
                    return false;
            return true;
        }

        static long ArrKey(ExpansionRoom r) => ((long)r.X << 32) ^ (uint)r.Y;

        /// A room of yours still sealed that the tour hasn't shown yet?
        bool ArrFreshMine()
        {
            foreach (var r in game.Expanded)
                if (r.Arriving && r.Owner == game.MyId && !arrToured.Contains(ArrKey(r)))
                    return true;
            return false;
        }

        /// The rooms you placed this break that haven't been shown yet, one stop per piece (its boxes together).
        void StartArrivalTour()
        {
            var wd = game.CurrentWorld;
            var spots = new Dictionary<int, V2[]>();
            var order = new List<int>();
            for (int i = 0; i < game.Expanded.Count && i + 1 < wd.Areas.Length; i++)
            {
                var r = game.Expanded[i];
                if (!r.Arriving || r.Owner != game.MyId || !arrToured.Add(ArrKey(r)))
                    continue;
                var a = wd.Areas[i + 1];
                int key = a.Group != 0 ? a.Group : i + 1;
                var box = new[] { a.Min, a.Max };
                if (spots.TryGetValue(key, out var had))
                    box = new[] { new V2(Mathf.Min(had[0].X, a.Min.X), Mathf.Min(had[0].Y, a.Min.Y)), new V2(Mathf.Max(had[1].X, a.Max.X), Mathf.Max(had[1].Y, a.Max.Y)) };
                else
                    order.Add(key);
                spots[key] = box;
            }
            if (order.Count == 0)
                return;
            arrTourSpots.Clear();
            arrTourBoxes.Clear();
            arrTourHolds.Clear();
            float hold = Mathf.Clamp(1.8f / order.Count, 0.4f, 0.75f), at = 0f;
            foreach (int key in order)
            {
                arrTourBoxes.Add(spots[key]);
                arrTourSpots.Add((spots[key][0] + spots[key][1]) * 0.5f);
                // A mystery room still drawing itself in: hold until its reveal is done (plus a beat).
                float h = Mathf.Max(hold, ArrRevealLeft(key, wd) + 0.2f - at - ArrTourPan);
                arrTourHolds.Add(h);
                at += ArrTourPan + h;
            }
            arrTourAt = Time.unscaledTime;
            arrTourLit = -1;
        }

        /// Seconds left of the mystery reveal playing over the piece `key` (its group, or its area index), 0 if none.
        float ArrRevealLeft(int key, World wd)
        {
            float left = 0f;
            foreach (var rv in game.MysteryOpened)
            {
                float age = game.AnimT - rv.At;
                if (age < 0f || age >= Game.RevealTime)
                    continue;
                for (int r = rv.RoomsFrom; r < rv.RoomsTo && r + 1 < wd.Areas.Length; r++)
                {
                    var a = wd.Areas[r + 1];
                    if ((a.Group != 0 ? a.Group : r + 1) == key)
                        left = Mathf.Max(left, Game.RevealTime - age);
                }
            }
            return left;
        }

        /// The room the tour holds on now (-1: flying), and how far into the hold (0-1).
        int ArrTourHolding(out float k)
        {
            k = 0f;
            if (!ArrTouring)
                return -1;
            float s;
            int i = ArrStopOf(Time.unscaledTime - arrTourAt, out s);
            if (i >= arrTourSpots.Count || s < ArrTourPan)
                return -1;
            k = (s - ArrTourPan) / arrTourHolds[i];
            return i;
        }

        /// The tour's camera this frame (false: not touring): its focus, and its zoom, out far enough for the whole room. `home` and
        /// `homeZoom` are where and how close the camera would look at you.
        bool ArrivalTourFocus(V2 home, float homeZoom, out V2 focus, out float zoom)
        {
            focus = home;
            zoom = homeZoom;
            if (!ArrTouring)
                return false;
            float s;
            int n = arrTourSpots.Count, i = ArrStopOf(Time.unscaledTime - arrTourAt, out s);
            if (i >= n)
            {
                float b = TourEase(Mathf.Clamp01(s / ArrTourBack));
                float zb = ArrStopZoom(n - 1, homeZoom);
                focus = V2.Lerp(ArrStopFocus(n - 1, zb), home, b);
                zoom = Mathf.Lerp(zb, homeZoom, b);
                return true;
            }
            float e = TourEase(Mathf.Clamp01(s / ArrTourPan));
            float z0 = i == 0 ? homeZoom : ArrStopZoom(i - 1, homeZoom), z1 = ArrStopZoom(i, homeZoom);
            focus = V2.Lerp(i == 0 ? home : ArrStopFocus(i - 1, z0), ArrStopFocus(i, z1), e);
            zoom = Mathf.Lerp(z0, z1, e);
            return true;
        }

        /// Arena units at the top of the screen the ROOM SEALED band covers, and at the bottom the letterbox bar (DrawArrivalTour): the
        /// rooms are framed between them.
        float ArrBandCover => (54f + BandRect.height) / H * AH;
        float ArrBarCover => 30f / H * AH;

        /// Stop i's zoom: the whole room on screen below the band, never closer than you had it.
        float ArrStopZoom(int i, float homeZoom) => Mathf.Min(homeZoom, FitZoom(arrTourBoxes[i][0], arrTourBoxes[i][1], ArrBandCover + ArrBarCover));

        /// Stop i's focus at zoom z: the room in the middle of the screen below the band.
        V2 ArrStopFocus(int i, float z) => FitFocus(arrTourSpots[i], z, ArrBandCover - ArrBarCover);

        /// A mystery room of yours drawing itself in with no tour to show it (a vendor, or opened mid-wave): the camera eases out
        /// until the room and you are both on screen, holds while it draws, and eases back (false: none playing).
        bool MysteryRevealFocus(V2 home, float homeZoom, out V2 focus, out float zoom)
        {
            focus = home;
            zoom = homeZoom;
            var wd = game.CurrentWorld;
            var me = game.Me;
            float best = -1f;
            V2 lo = default(V2), hi = default(V2);
            if (game.State == MatchState.Fighting)
                return false;  // (mid-wave the camera stays on you: a zoom-out there loses you in the fight; owner Dec 12)
            foreach (var rv in game.MysteryOpened)
            {
                float age = game.AnimT - rv.At;
                if (age < 0f || age >= Game.RevealTime || rv.RoomsTo <= rv.RoomsFrom || rv.RoomsTo > game.Expanded.Count || rv.RoomsTo >= wd.Areas.Length)
                    continue;
                var first = game.Expanded[rv.RoomsFrom];
                if (first.Owner != game.MyId || first.Arriving || rv.At < best)
                    continue;  // (someone else's, or sealed in the break: the arrival tour shows it)
                best = rv.At;
                lo = hi = rv.Door.Pos;
                for (int r = rv.RoomsFrom; r < rv.RoomsTo; r++)
                {
                    var a = wd.Areas[r + 1];
                    lo = new V2(Mathf.Min(lo.X, a.Min.X), Mathf.Min(lo.Y, a.Min.Y));
                    hi = new V2(Mathf.Max(hi.X, a.Max.X), Mathf.Max(hi.Y, a.Max.Y));
                }
                if (me != null && me.Disp.CloserThan(rv.Door.Pos, 900f))  // (you by the door: you stay on screen too)
                {
                    lo = new V2(Mathf.Min(lo.X, me.Disp.X - 60f), Mathf.Min(lo.Y, me.Disp.Y - 60f));
                    hi = new V2(Mathf.Max(hi.X, me.Disp.X + 60f), Mathf.Max(hi.Y, me.Disp.Y + 60f));
                }
            }
            if (best < 0f)
                return false;
            float t = game.AnimT - best, k = TourEase(Mathf.Clamp01(Mathf.Min(t / 0.5f, (Game.RevealTime - t) / 0.5f)));
            focus = V2.Lerp(home, (lo + hi) * 0.5f, k);
            zoom = Mathf.Lerp(homeZoom, Mathf.Min(homeZoom, FitZoom(lo, hi)), k);
            return true;
        }

        /// In the world (from DrawArrivals): gold corner brackets slam down round the room the tour holds on, a scan line runs down it.
        void DrawArrivalTourMark(World wd, float t)
        {
            float k;
            int i = ArrTourHolding(out k);
            if (i < 0)
                return;
            V2 lo = arrTourBoxes[i][0], hi = arrTourBoxes[i][1], size = hi - lo;
            float slam = MEaseOut(k / 0.3f), grow = 1f + 0.25f * (1f - slam), fade = 1f - Mathf.Clamp01((k - 0.8f) / 0.2f);
            V2 mid = (lo + hi) * 0.5f, hw = new V2(size.X / 2f * grow, 0f), hh = new V2(0f, size.Y / 2f * grow);
            float arm = Mathf.Min(size.X, size.Y) * 0.18f;
            foreach (int sx in new[] { -1, 1 })
                foreach (int sy in new[] { -1, 1 })
                {
                    V2 corner = mid + hw * sx + hh * sy;
                    Line(corner, corner - new V2(sx * arm, 0f), 12f, ArrivalGold.WithAlpha(0.2f * slam * fade));
                    Line(corner, corner - new V2(0f, sy * arm), 12f, ArrivalGold.WithAlpha(0.2f * slam * fade));
                    Line(corner, corner - new V2(sx * arm, 0f), 4f, ArrivalGold.WithAlpha(0.95f * slam * fade));
                    Line(corner, corner - new V2(0f, sy * arm), 4f, ArrivalGold.WithAlpha(0.95f * slam * fade));
                }
            float y = lo.Y + size.Y * Mathf.Clamp01(k / 0.7f);  // the scan line
            Line(new V2(lo.X + 10f, y), new V2(hi.X - 10f, y), 3f, ArrivalHot.WithAlpha(0.5f * fade * (1f - Mathf.Clamp01(k / 0.7f))));
        }

        /// The HUD half: letterbox bars while the camera is away and the ROOM SEALED band at the top.
        void DrawArrivalTour()
        {
            if (!ArrTouring)
                return;
            float age = Time.unscaledTime - arrTourAt, total = ArrTourTotal;
            float inOut = Mathf.Clamp01(Mathf.Min(age / 0.3f, (total - age) / 0.4f));
            float bar = 30f * TourEase(inOut);
            Ui.Fill(new Rect(0f, 0f, W, bar), Color.black);
            Ui.Fill(new Rect(0f, H - bar, W, bar), Color.black);
            float k;
            int at = ArrTourHolding(out k);
            float into;
            int n = arrTourSpots.Count, shown = Mathf.Clamp(ArrStopOf(age, out into), 0, n - 1);
            string title = n == 1 ? "ROOM SEALED" : "ROOM " + (shown + 1) + "/" + n + " SEALED";
            var gold = CrtStyle.Gold;
            DrawScanBand(title, "BLAST DOORS LOCKED  ·  OPENS AS THE WAVE STARTS  ·  WHAT'S INSIDE COMES OUT", "SYS> ROOM PLACED\nSYS> SEAL " + (shown + 1).ToString("00"),
                "WAVE " + game.ShownWave.ToString("00") + "\nCLEARED", age / total, gold, inOut, at >= 0 && k < 0.18f, 54f);
        }
    }
}
