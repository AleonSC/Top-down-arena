using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The arrival tour (owner Dec 3 2026): right after you place a piece (or buy a mystery room) in a break, the build map steps aside,
    /// your camera flies to the new room (Core/ArrivingRooms.cs), holds while gold brackets slam down round it and its blast doors lock
    /// (ArrivalSeal), flies back to you and the build map comes back. Rooms placed with the map closed are toured at once. Letterbox bars
    /// and the scan band read ROOM SEALED. Only your own screen: teammates play on undisturbed. A room is toured once; the tour stops if
    /// the wave starts or you open the build map yourself.
    public partial class ArenaApp
    {
        const float ArrTourPan = 0.45f, ArrTourBack = 0.45f;

        readonly List<V2> arrTourSpots = new List<V2>();
        readonly List<V2[]> arrTourBoxes = new List<V2[]>();  // (min, max)  // each toured room's bounds (world), for the brackets
        readonly HashSet<long> arrToured = new HashSet<long>();  // rooms already shown (by their box's corner)
        float arrTourAt = -1f;  // unscaled time the tour began (below 0: none)
        int arrTourLit = -1;    // the room whose seal last played
        float arrPendingAt = -1f;  // a fresh room of yours was seen (unscaled time): the tour waits for the map's own slam first
        bool arrReturn;            // the tour hid the build map: bring it back after

        const float ArrPlaceDelay = 0.55f;  // the build map's slam-in (BuildMotion.cs) plays before it steps aside

        float ArrTourHold => Mathf.Clamp(1.8f / Mathf.Max(1, arrTourSpots.Count), 0.4f, 0.75f);
        float ArrTourTotal => arrTourSpots.Count * (ArrTourPan + ArrTourHold) + ArrTourBack;
        bool ArrTouring => arrTourAt >= 0f && arrTourSpots.Count > 0;

        /// Each frame (from TickArrivals): starts the tour as the build window closes in a break, plays each room's seal as the
        /// camera reaches it, and ends it.
        void TickArrivalTour()
        {
            float now = Time.unscaledTime;
            if (game.Expanded.Count == 0)
                arrToured.Clear();  // (a map reset: start afresh)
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
            foreach (int key in order)
            {
                arrTourBoxes.Add(spots[key]);
                arrTourSpots.Add((spots[key][0] + spots[key][1]) * 0.5f);
            }
            arrTourAt = Time.unscaledTime;
            arrTourLit = -1;
        }

        /// The room the tour holds on now (-1: flying), and how far into the hold (0-1).
        int ArrTourHolding(out float k)
        {
            k = 0f;
            if (!ArrTouring)
                return -1;
            float t = Time.unscaledTime - arrTourAt, step = ArrTourPan + ArrTourHold;
            int i = (int)(t / step);
            if (i >= arrTourSpots.Count)
                return -1;
            float s = t - i * step;
            if (s < ArrTourPan)
                return -1;
            k = (s - ArrTourPan) / ArrTourHold;
            return i;
        }

        /// The tour's camera focus this frame (false: not touring). `home` is where the camera would look at you.
        bool ArrivalTourFocus(V2 home, out V2 focus)
        {
            focus = home;
            if (!ArrTouring)
                return false;
            float t = Time.unscaledTime - arrTourAt, step = ArrTourPan + ArrTourHold;
            int n = arrTourSpots.Count, i = (int)(t / step);
            if (i >= n)
            {
                focus = V2.Lerp(arrTourSpots[n - 1], home, TourEase(Mathf.Clamp01((t - n * step) / ArrTourBack)));
                return true;
            }
            V2 from = i == 0 ? home : arrTourSpots[i - 1];
            focus = V2.Lerp(from, arrTourSpots[i], TourEase(Mathf.Clamp01((t - i * step) / ArrTourPan)));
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
            int n = arrTourSpots.Count, shown = Mathf.Clamp((int)(age / (ArrTourPan + ArrTourHold)), 0, n - 1);
            string title = n == 1 ? "ROOM SEALED" : "ROOM " + (shown + 1) + "/" + n + " SEALED";
            var gold = CrtStyle.Gold;
            DrawScanBand(title, "BLAST DOORS LOCKED  ·  OPENS AS THE WAVE STARTS  ·  WHAT'S INSIDE COMES OUT", "SYS> ROOM PLACED\nSYS> SEAL " + (shown + 1).ToString("00"),
                "WAVE " + game.ShownWave.ToString("00") + "\nCLEARED", age / total, gold, inOut, at >= 0 && k < 0.18f, 54f);
        }
    }
}
