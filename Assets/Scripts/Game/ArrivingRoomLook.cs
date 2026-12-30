using UnityEngine;

namespace Arena
{
    /// Arriving rooms (Core/ArrivingRooms.cs): each sealed door is a blast door in the wall: a dark steel plate with gold hazard
    /// stripes, clamps at both jambs, a glowing seam where its two halves meet and a gold glow on the side you stand on. As the wave
    /// starts it bursts: the plate flashes, its halves slam back into the wall, a shockwave and rubble roll out, and gold chevrons
    /// stream out of the room the way its enemies come. The build map marks each sealed door with a gold bar and a lock.
    public partial class ArenaApp
    {
        static readonly Rgba ArrivalGold = new Rgba(1f, 0.78f, 0.28f), ArrivalHot = new Rgba(1f, 0.95f, 0.75f),
            ArrivalSteel = new Rgba(0.07f, 0.08f, 0.1f), ArrivalSteelHi = new Rgba(0.2f, 0.21f, 0.24f);

        const float ArrivalBurstLife = 1.3f;  // seconds a burst draws for

        int arrivalSeen;  // Game.ArrivalOpenings last frame
        readonly System.Collections.Generic.Dictionary<long, float> sealSeen = new System.Collections.Generic.Dictionary<long, float>();  // each sealed door's first frame (AnimT): it slams shut

        bool sealPrimed;  // the first frame drawn: doors already there count as long shut (a join mid-break, the preview)
        const float SealDelay = 0.45f, SealSlam = 0.22f;  // a new sealed door waits (the build map's slam, a mystery door's slats), then its plates slam shut

        /// Each frame (ArenaApp.Update): the wave start that opened the arriving rooms plays its boom once, shakes your screen if you're
        /// near one, and throws a ring and rubble at every door.
        void TickArrivals()
        {
            TickArrivalTour();  // ArrivalTour.cs
            if (game.ArrivalOpenings == arrivalSeen)
                return;
            arrivalSeen = game.ArrivalOpenings;
            var me = game.Me;
            float nearest = float.MaxValue;
            foreach (var b in game.ArrivalBursts)
            {
                V2 at = b.Door.Pos;
                Ring(at, 150f, 0.55f, ArrivalGold);
                Ring(at + b.Out * 40f, 260f, 0.8f, ArrivalGold.WithAlpha(0.6f));
                Sparks(at + b.Out * 20f, ArrivalHot, 16, 520f, 0.5f, 3f);
                Sparks(at + b.Out * 20f, ArrivalSteelHi, 12, 300f, 0.8f, 5f);
                if (me != null)
                    nearest = Mathf.Min(nearest, me.Pos.DistanceTo(at));
            }
            sounds?.Play(Sfx.ArrivalBurst, nearest < 1200f ? 1f : 0.6f, Time.unscaledTime);
            if (nearest < 1200f)
                Shake(0.45f * (1f - nearest / 1200f) + 0.15f);
        }

        /// Every sealed door and every burst still playing, over the walls (after DrawMysteryDoors).
        void DrawArrivals(float t)
        {
            if (!game.ExpandingOn)
                return;
            var wd = game.CurrentWorld;
            if (wd.Arrivals.Length == 0)
                sealSeen.Clear();
            for (int i = 0; i < wd.Arrivals.Length; i++)
                DrawSealedDoor(wd.Arrivals[i], -wd.ArrivalInward(wd.Arrivals[i]), t, i * 1.3f);
            sealPrimed = true;
            foreach (var b in game.ArrivalBursts)
            {
                float age = game.AnimT - b.At;
                if (age >= 0f && age < ArrivalBurstLife)
                    DrawArrivalBurst(b, age, t);
            }
            DrawArrivalTourMark(wd, t);  // the room the tour is on (ArrivalTour.cs)
        }

        /// When sealed door d was first seen (AnimT): noted the first time it's asked for.
        float SealSeen(RoomDoor d)
        {
            long key = ((long)Mathf.RoundToInt(d.Pos.X) << 32) ^ (uint)Mathf.RoundToInt(d.Pos.Y);
            if (!sealSeen.TryGetValue(key, out float seen))
                sealSeen[key] = seen = sealPrimed ? game.AnimT : game.AnimT - 10f;
            return seen;
        }

        /// How far sealed door d's plates have slammed shut: 0 not yet there (its wall is whole) .. 1 shut.
        float SealShut(RoomDoor d) => MEaseIn((game.AnimT - SealSeen(d) - SealDelay) / SealSlam);

        /// One sealed blast door. `outward`: the way out of the arriving room (toward where you stand).
        void DrawSealedDoor(RoomDoor d, V2 outward, float t, float seed)
        {
            V2 c = d.Pos, al = d.Along, ac = d.Across;
            float half = d.W / 2f, wt = Rooms.WallT / 2f + 3f;
            float soon = game.State == MatchState.Intermission && game.StateTimer < 5f ? 1f - game.StateTimer / 5f : 0f;  // (the last seconds of the break: it strains)
            float pulse = 0.7f + 0.3f * Mathf.Sin(t * (2.5f + 6f * soon) + seed);
            // the glow on the outside, a gold wash fading off the wall
            for (int k = 0; k < 3; k++)
            {
                float reach = 18f + k * 16f;
                SetColor(ArrivalGold.WithAlpha((0.1f - k * 0.025f) * pulse));
                Quad(c - al * (half + 6f) + outward * wt, c + al * (half + 6f) + outward * wt, c + al * half + outward * (wt + reach), c - al * half + outward * (wt + reach));
            }
            float shut = SealShut(d);
            if (shut <= 0f)
                return;  // (not yet: the wall shows through)
            float flash = shut < 1f ? 0f : Mathf.Clamp01(1f - (game.AnimT - SealSeen(d) - SealDelay - SealSlam) / 0.25f);
            if (MsBlastDoor(c, ac, half, 1f - shut, pulse, flash))  // (the 3D view: Views/Models/BlastDoor.cs)
            {
                if (shut >= 1f)
                    MsPadlock(c + outward * (wt + 26f), 1.35f, 13f, ArrivalGold, new Rgba(0.8f, 0.84f, 0.92f), pulse, t);
                return;
            }
            DrawBlastPlate(c, al, ac, half, wt, 1f - shut, t, seed, pulse, flash);
            // clamps at both jambs, on both faces
            foreach (int sa in new[] { -1, 1 })
                foreach (int sc in new[] { -1, 1 })
                {
                    V2 k0 = c + al * (sa * (half - 2f)) + ac * (sc * wt), k1 = k0 - al * (sa * 12f) + ac * (sc * 6f);
                    SetColor(ArrivalGold.WithAlpha(0.95f));
                    Quad(k0, k0 - al * (sa * 12f), k1, k0 + ac * (sc * 6f));
                }
            // a padlock on the outside, breathing
            PvThingUp(c + outward * (wt + 26f) + new V2(0f, 14f), 11f, 8f);
            DrawPadlock(c + outward * (wt + 26f), 11f, pulse);
            PvFloor();
        }

        /// The plate across a door: two halves meeting at the seam, gold hazard stripes on dark steel. `open` 0..1 slides the halves
        /// back into the wall; `flash` washes it white-gold.
        void DrawBlastPlate(V2 c, V2 al, V2 ac, float half, float wt, float open, float t, float seed, float pulse, float flash)
        {
            float gap = half * open;  // how far each half has slid back from the middle
            foreach (int side in new[] { -1, 1 })
            {
                float lo = gap, hi = half;  // this half spans side*lo .. side*hi along the door
                if (hi - lo < 1f)
                    continue;
                V2 p0 = c + al * (side * lo), p1 = c + al * (side * hi);
                PvTall((p0 + p1) * 0.5f, half, PvWallH - 6f, true);  // (the 3D view: a steel slab, Views/Models/ReliefThings.cs)
                SetColor(ArrivalSteel.WithAlpha(0.96f));
                Quad(p0 - ac * wt, p1 - ac * wt, p1 + ac * wt, p0 + ac * wt);
                // the stripes: slanted bands slid along with the half, clipped to it
                const float sw = 9f, every = 22f;
                for (float u = -half - wt; u < half + wt; u += every)
                {
                    float a0 = u + side * gap, a1 = a0 + sw, b0 = a0 + wt * 1.4f, b1 = b0 + sw;  // (near face a, far face b)
                    float l = side > 0 ? lo : -hi, h = side > 0 ? hi : -lo;
                    float ca0 = Mathf.Clamp(a0, l, h), ca1 = Mathf.Clamp(a1, l, h), cb0 = Mathf.Clamp(b0, l, h), cb1 = Mathf.Clamp(b1, l, h);
                    if (ca1 - ca0 < 0.5f && cb1 - cb0 < 0.5f)
                        continue;
                    SetColor(ArrivalGold.WithAlpha(0.8f));
                    Quad(c + al * ca0 - ac * wt, c + al * ca1 - ac * wt, c + al * cb1 + ac * wt, c + al * cb0 + ac * wt);
                }
                Line(p0 - ac * wt, p1 - ac * wt, 2f, ArrivalSteelHi);  // the plate's edges
                Line(p0 + ac * wt, p1 + ac * wt, 2f, ArrivalSteelHi);
                Line(p0 - ac * wt, p0 + ac * wt, 3f, ArrivalHot.WithAlpha((open > 0f ? 0.9f : 0.75f * pulse)));  // the seam's edge
                if (flash > 0f)
                {
                    SetColor(ArrivalHot.WithAlpha(0.85f * flash));
                    Quad(p0 - ac * wt, p1 - ac * wt, p1 + ac * wt, p0 + ac * wt);
                }
            }
            PvTallEnd();
            if (open <= 0f)  // the seam's glow while shut
                Line(c - ac * (wt + 4f), c + ac * (wt + 4f), 7f, ArrivalGold.WithAlpha(0.3f * pulse));
        }

        /// A door bursting open, `age` seconds in.
        void DrawArrivalBurst(ArrivalBurst b, float age, float t)
        {
            var d = b.Door;
            V2 c = d.Pos, al = d.Along, ac = d.Across, o = b.Out;
            float half = d.W / 2f, wt = Rooms.WallT / 2f + 3f;
            float flash = 1f - Mathf.Clamp01(age / 0.16f);
            float open = MEaseOut((age - 0.06f) / 0.22f);
            if (!MsBlastDoor(c, ac, half, open, 1f, flash, Mathf.Clamp01((age - 0.3f) / 0.3f)) && open < 1f)  // (the 3D view: Views/Models/BlastDoor.cs)
                DrawBlastPlate(c, al, ac, half, wt, open, t, 0f, 1f, flash);
            // the shockwave: two half rings rolling out of the room
            float ang = Mathf.Atan2(o.Y, o.X);
            for (int w = 0; w < 2; w++)
            {
                float k = Mathf.Clamp01((age - w * 0.1f) / 0.6f);
                if (k <= 0f || k >= 1f)
                    continue;
                float r = 30f + 330f * MEaseOut(k);
                Arc(c, r, 12f * (1f - k) + 2f, ArrivalGold.WithAlpha((w == 0 ? 0.85f : 0.45f) * (1f - k)), 40, ang - Mathf.PI / 2f, Mathf.PI);
            }
            // dust: soft puffs thrown out of the doorway, drifting and thinning
            for (int i = 0; i < 7; i++)
            {
                float k = Mathf.Clamp01(age / 1.1f), spread = (i - 3f) / 3f;
                V2 dir = (o + al * (spread * 0.9f)).Normalized();
                V2 at = c + dir * (30f + (110f + 25f * (i % 3)) * MEaseOut(age / 0.7f)) + al * (spread * half * 0.6f);
                Circle(at, 30f + 34f * k, ArrivalSteelHi.WithAlpha(0.14f * (1f - k)), 18);
                Circle(at, 20f + 24f * k, ArrivalSteelHi.WithAlpha(0.16f * (1f - k)), 16);
                Circle(at, 14f + 16f * k, ArrivalGold.WithAlpha(0.12f * (1f - k)), 12);
            }
            if (flash > 0f)
                Circle(c + o * 10f, 70f * (1f - flash) + 30f, ArrivalHot.WithAlpha(0.5f * flash), 20);
            // chevrons streaming out, three lanes
            float run = 1f - Mathf.Clamp01((age - 0.5f) / 0.8f);
            for (int l = 0; l < 3 && run > 0f; l++)
            {
                V2 lane = c + al * ((l - 1) * half * 0.55f);
                for (int k = 0; k < 3; k++)
                {
                    float u = Mathf.Repeat(age * 1.6f + k / 3f, 1f);
                    V2 at = lane + o * (20f + u * 170f);
                    float f = Mathf.Sin(u * Mathf.PI) * run;
                    Chevron(at, o, 22f, 5f, ArrivalGold.WithAlpha(0.2f * f));
                    Chevron(at, o, 22f, 2.2f, ArrivalGold.WithAlpha(0.95f * f));
                }
            }
            // the jambs glow, then cool
            float jam = 1f - Mathf.Clamp01(age / ArrivalBurstLife);
            foreach (int sa in new[] { -1, 1 })
            {
                V2 j = c + al * (sa * half);
                Line(j - ac * wt, j + ac * wt, 7f, ArrivalGold.WithAlpha(0.3f * jam));
                Line(j - ac * wt, j + ac * wt, 3f, ArrivalHot.WithAlpha(0.9f * jam));
            }
        }

        /// The build map (BuildMapLook.cs): each sealed door as a gold bar across the doorway with a small padlock on it.
        void DrawHoloArrivals(World wd, System.Func<V2, V2> M, float k)
        {
            float t = game.AnimT;
            for (int i = 0; i < wd.Arrivals.Length; i++)
            {
                var d = wd.Arrivals[i];
                V2 c = M(d.Pos);
                float half = Mathf.Max(6f, d.W / 2f * k), pulse = 0.7f + 0.3f * Mathf.Sin(t * 2.5f + i);
                Line(c - d.Along * half, c + d.Along * half, 6f, ArrivalGold.WithAlpha(0.25f * pulse));
                Line(c - d.Along * half, c + d.Along * half, 3f, ArrivalGold.WithAlpha(0.95f));
                DrawPadlock(c, Mathf.Clamp(half * 0.5f, 4f, 7f), 1f);
            }
        }

        /// A padlock at c, s across: a dark plate, a gold body with a keyhole and an arched shackle (world or build map).
        void DrawPadlock(V2 c, float s, float glow)
        {
            SetColor(ArrivalSteel.WithAlpha(0.95f));
            Quad(c + new V2(-s * 1.15f, -s * 0.15f), c + new V2(s * 1.15f, -s * 0.15f), c + new V2(s * 1.15f, s * 1.05f), c + new V2(-s * 1.15f, s * 1.05f));
            SetColor(ArrivalGold.WithAlpha(0.95f));
            Quad(c + new V2(-s * 0.9f, 0f), c + new V2(s * 0.9f, 0f), c + new V2(s * 0.9f, s * 0.9f), c + new V2(-s * 0.9f, s * 0.9f));
            Arc(c, s * 0.62f, Mathf.Max(1.8f, s * 0.28f), ArrivalGold.WithAlpha(0.95f), 12, Mathf.PI, Mathf.PI);
            Circle(c + new V2(0f, s * 0.38f), s * 0.18f, ArrivalSteel, 8);
            if (glow > 0f)
                Circle(c + new V2(0f, s * 0.35f), s * 1.9f, ArrivalGold.WithAlpha(0.08f * glow), 16);
        }
    }
}
