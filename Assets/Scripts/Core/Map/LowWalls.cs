using System;
using System.Collections.Generic;

namespace Arena
{
    /// Low walls (Docs/Height.md): waist-high cover inside a grid cell, placed with the Cell Editor's LOW WALL (`CellLayout.LowWalls`,
    /// `CellLayouts.AddLowWalls`; `World.LowWalls`). Kept apart from the walls (as pits are), so they hide nothing: no fog, no shadowed
    /// aim, and swings, blasts and lobbed shots reach over them.
    /// - Shots stop on one, yours and theirs, unless whoever fired stood within `LowWallOver` of it (`LowWallStops`, from WorldStops).
    /// - It blocks walking. Any dash goes over and lands on the far side (`LowWallLocal`, your own game; no wall kick), as do a grapple
    ///   swing and a phase shift.
    /// - A regular enemy climbs over after `ClimbWait` pressed against it (`LowWallEnemy`, host); Heavies, mini-bosses and bosses smash it, and it's gone
    ///   for the rest of the wave (`lowGone`, in the snapshot by where it stood). One shoved into it slams, as on a wall; one in the air flies over.
    /// Every screen draws the hop over it from where a body is (`LowWallLift`).
    public partial class Game
    {
        public const int LowWallThick = 25, LowWallLongest = 200;  // cell units (px at the cell's scale)
        public const float LowWallOver = 60f;   // a shot fired from this near one goes over it
        public const float LowWallHigh = 22f;   // how tall it stands, and how far a body rises going over
        public const float ClimbWait = 0.4f;    // a regular enemy pressed against it this long climbs
        public const float ClimbTime = 0.4f;    // ...and takes this long to get over
        const float ClimbMost = 1.2f;           // stuck on top this long (a wall or pit behind it): back down
        const float VaultSpeed = 560f;          // the rest of the way over, once a dash ends on top
        const float VaultMost = 0.3f;

        /// Host: where the pieces smashed this wave stood (guests: from the snapshot).
        readonly List<V2> lowGone = new List<V2>();
        int lowVer;                     // goes up as lowGone changes
        public int LowSmashes, Climbs;  // host (tests)
        public int Vaults;              // your own game: low walls vaulted

        static readonly Solid[] noLowWalls = new Solid[0];
        Solid[] lowBuilt, lowNow = noLowWalls;
        SolidGrid lowGrid;
        int lowSeen = -1;

        /// The low walls standing now.
        public Solid[] LowWallsNow
        {
            get
            {
                var built = RoomsOn && !BossArenaOn ? CurrentWorld.LowWalls : noLowWalls;
                if (built.Length == 0)
                    return noLowWalls;
                if (built != lowBuilt || lowSeen != lowVer)
                {
                    lowBuilt = built;
                    lowSeen = lowVer;
                    lowNow = lowGone.Count == 0 ? built : Array.FindAll(built, s => !lowGone.Exists(g => g.CloserThan(s.Pos, 1f)));
                    lowGrid = SolidGrid.Over(lowNow);
                }
                return lowNow;
            }
        }

        /// The low wall something of radius r at p touches (its index in LowWallsNow), or -1.
        public int LowWallAt(V2 p, float r)
        {
            var walls = LowWallsNow;
            if (walls.Length == 0)
                return -1;
            if (r <= SolidGrid.Margin)
            {
                foreach (int i in lowGrid.CellAt(p))
                    if (Layouts.Inside(walls[i], p, r))
                        return i;
                return -1;
            }
            for (int i = 0; i < walls.Length; i++)
                if (Layouts.Inside(walls[i], p, r))
                    return i;
            return -1;
        }

        /// The way across it (its thin side), pointing from p's side to the other.
        static V2 LowAcross(Solid s, V2 p) => s.HW < s.HH ? new V2(p.X < s.Pos.X ? 1f : -1f, 0f) : new V2(0f, p.Y < s.Pos.Y ? 1f : -1f);

        /// p moved out of it by its nearest side.
        static V2 LowWallOut(Solid s, V2 p, float r)
        {
            float dx = s.HW + r - Math.Abs(p.X - s.Pos.X), dy = s.HH + r - Math.Abs(p.Y - s.Pos.Y);
            if (dx <= 0f || dy <= 0f)
                return p;
            return dx < dy ? new V2(p.X + (p.X < s.Pos.X ? -dx : dx), p.Y) : new V2(p.X, p.Y + (p.Y < s.Pos.Y ? -dy : dy));
        }

        /// How high a body of radius r stands at p: over a low wall it's on its way across.
        public float LowWallLift(V2 p, float r)
        {
            int i = LowWallAt(p, r);
            if (i < 0)
                return 0f;
            var s = lowNow[i];
            float x = 1f - Math.Abs(p.X - s.Pos.X) / (s.HW + r), y = 1f - Math.Abs(p.Y - s.Pos.Y) / (s.HH + r);
            float k = Math.Min(1f, (s.HW < s.HH ? x : y) * 1.5f) * Math.Min(1f, (s.HW < s.HH ? y : x) * 6f);
            return LowWallHigh * k * (2f - k);
        }

        /// The same for a body as it's drawn: an enemy climbing over, a player vaulting.
        public float LowWallLift(Enemy e) => LowWallLift(e.Disp, e.Radius * 0.8f);
        public float LowWallLift(Player p) => LowWallLift(p.Disp, p.Def.HitR + PropPad);

        // --- Shots ----------------------------------------------------------------------------------------------------------

        /// Was this fired from right behind it, so it goes over?
        static bool LowWallClears(Solid s, V2 from) => Layouts.Inside(s, from, LowWallOver);

        /// Where the shot at `muzzle` was fired from: its shooter's spot, when it left them (a turret's or a fragment's: its own).
        V2 ShotFrom(int owner, V2 muzzle)
        {
            Player p;
            V2 at = owner != 0 ? Players.TryGetValue(owner, out p) ? p.Pos : muzzle : actingEnemy != null ? actingEnemy.Pos : muzzle;
            return at.CloserThan(muzzle, 90f) ? at : muzzle;
        }

        /// A low wall stops this shot (from WorldStops, which lobbed shots skip).
        bool LowWallStops(Bullet b)
        {
            var walls = LowWallsNow;
            if (walls.Length == 0)
                return false;
            foreach (int i in lowGrid.CellAt(b.Pos))
                if (SolidBlocks(walls[i], b.HasPrev ? b.Prev : b.Pos, b.Pos, b.Radius) && !LowWallClears(walls[i], b.From))
                {
                    AddFx(FxKind.Ring, b.Pos, Defs.BulletColor(b.Kind), 7f, 0.18f);  // a spark on it, as on a wall
                    return true;
                }
            return false;
        }

        /// Would a straight shot from `from` to `to` stop on a low wall? (Shooters come up to it, bots pick another target.)
        public bool LowWallCuts(V2 from, V2 to)
        {
            var walls = LowWallsNow;
            if (walls.Length == 0 || !lowGrid.Blocks(from, to, 3f))
                return false;
            foreach (var s in walls)
                if (!LowWallClears(s, from) && SolidBlocks(s, from, to, 3f))
                    return true;
            return false;
        }

        // --- You ------------------------------------------------------------------------------------------------------------

        V2 vaultDir;      // your own game: the way over the one you're vaulting (zero: none)
        float vaultT;     // ...and how long since the dash ended on top of it
        float lowPressT;  // how long you've walked into one (a bot vaults it)
        V2 lowPressDir;

        /// Your own game, after the walls' push: a low wall holds a walker, and a dash carries you over.
        void LowWallLocal(Player me, V2 before, float dt)
        {
            float r = me.Def.HitR + PropPad;
            int i = LowWallAt(me.Pos, r);
            if (i < 0)
            {
                vaultDir = V2.Zero;
                lowPressT = Math.Max(0f, lowPressT - dt * 3f);
                return;
            }
            var s = lowNow[i];
            V2 across = LowAcross(s, before);
            if (DashT > 0f)
            {
                if (vaultDir.IsZero && DashDir.Dot(across) >= KickFacing)
                {
                    vaultDir = across;
                    vaultT = 0f;
                    Vaults++;
                    AddFx(FxKind.Ring, me.Pos, new Rgba(0.75f, 0.85f, 1f), 18f, 0.2f);
                }
                if (!vaultDir.IsZero)
                    return;  // over it
            }
            else if (swingOn || glideOn || Phased(me) || SacSpirit(me))
                return;  // on a grapple swing, or not all there
            else if (!vaultDir.IsZero)
            {
                V2 to = before + vaultDir * (VaultSpeed * dt);  // the dash ended on top: on to the far side
                me.Pos = PushOutOfProps(to, r);
                if ((vaultT += dt) < VaultMost && me.Pos.CloserThan(to, 0.5f))
                    return;
                vaultDir = V2.Zero;  // (a wall behind it: back out)
            }
            V2 walked = (me.Pos - before).Normalized();
            me.Pos = LowWallOut(s, me.Pos, r);
            if (walked.Dot(across) < KickFacing)
                return;
            lowPressT += dt;
            lowPressDir = across;
            if (Bot && BotLevel != BotSkill.Off && lowPressT > ClimbWait * 1.5f)
            {
                vaultDir = across;  // a bot with no dash to vault with climbs
                vaultT = 0f;
                lowPressT = 0f;
            }
        }

        /// A bot walking into a low wall dodges over it.
        bool BotVault(ref V2 move, ref bool dodge)
        {
            if (lowPressT < 0.08f || LowWallsNow.Length == 0)
                return false;
            move = lowPressDir;
            dodge = true;
            lowPressT = 0f;
            return true;
        }

        // --- Enemies --------------------------------------------------------------------------------------------------------

        /// Goes through one rather than over it.
        static bool SmashesLowWalls(Enemy e) => Heavy(e) || e.Def.Mini;

        /// Host, after an enemy's own step from `before`: held by a low wall, climbing over it, or through it.
        void LowWallEnemy(Enemy e, V2 before, float dt)
        {
            if (LowWallsNow.Length == 0 || e.Dormant || e.SpawnT > 0f || e.Def.Speed <= 0f || e.Type == EnemyType.SpawnPortal || Airborne(e) || QueenAirborne(e) || DevourUnder(e))
                return;
            float r = e.Radius * 0.8f;
            int i = LowWallAt(e.Pos, r);
            if (i < 0)
            {
                e.LowT = Math.Max(0f, e.LowT - dt * 2f);
                e.LowDir = V2.Zero;
                return;
            }
            if (SmashesLowWalls(e))
            {
                for (; i >= 0; i = LowWallAt(e.Pos, r))
                    SmashLowWall(i);
                return;
            }
            var s = lowNow[i];
            if (!e.LowDir.IsZero)
            {
                e.LowT += dt;
                V2 to = before + e.LowDir * ((Math.Min(s.HW, s.HH) * 2f + r * 2f) / ClimbTime * dt);
                e.Pos = PushOutOfProps(ClampToArena(to, e.Radius), r);
                if (e.LowT < ClimbMost && e.Pos.CloserThan(to, 0.5f) && PitAt(e.Pos, 4f) < 0)
                    return;
                e.LowDir = V2.Zero;  // (a wall or a pit behind it: back down, and a while before it tries again)
                e.LowT = -ClimbMost;
                e.Pos = LowWallOut(s, before, r);
                return;
            }
            V2 across = LowAcross(s, before), walked = (e.Pos - before).Normalized();
            bool end = s.HW < s.HH ? Math.Abs(before.Y - s.Pos.Y) >= s.HH + r - 0.5f : Math.Abs(before.X - s.Pos.X) >= s.HW + r - 0.5f;
            float walk = e.Pos.DistanceTo(before);
            e.Pos = LowWallOut(s, e.Pos, r);
            if (end)
            {
                e.Pos -= across * walk;  // at its narrow end: round it
                return;
            }
            if (walked.Dot(across) < WallHeadOn)
                return;  // along it
            e.LowT += dt;
            if (e.LowT < ClimbWait)
                return;
            e.LowDir = across;
            e.LowT = 0f;
            Climbs++;
        }

        /// Host: a shove carried e into a low wall: kept out, or through it.
        void LowWallKnock(Enemy e)
        {
            if (Airborne(e) || HeldUp(e) || !e.LowDir.IsZero)
                return;
            int i = LowWallAt(e.Pos, e.Radius * 0.8f);
            if (i < 0)
                return;
            if (SmashesLowWalls(e))
                SmashLowWall(i);
            else
                e.Pos = LowWallOut(lowNow[i], e.Pos, e.Radius * 0.8f);
        }

        /// Host: the piece is gone till the next wave.
        void SmashLowWall(int i)
        {
            var s = lowNow[i];
            lowGone.Add(s.Pos);
            lowVer++;
            LowSmashes++;
            BroadcastFx(FxKind.LowWallSmash, s.Pos, new V2(s.HW, s.HH), new Rgba(0.45f, 0.95f, 1f), 0f, 0.8f, Sfx.GolemWallCrumble);
        }

        /// Host, as a wave starts (and a new run): every smashed piece stands again.
        void LowWallsBack()
        {
            if (lowGone.Count == 0)
                return;
            lowGone.Clear();
            lowVer++;
        }

        /// The smashed pieces, by where they stood (the snapshot).
        void SyncLowWalls(NetSync s)
        {
            byte n = (byte)Math.Min(255, lowGone.Count);
            s.Byte(ref n);
            bool changed = s.Reading && n != lowGone.Count;
            for (int i = 0; i < n; i++)
            {
                V2 at = i < lowGone.Count ? lowGone[i] : V2.Zero;
                V2 was = at;
                s.Vec(ref at);
                if (!s.Reading)
                    continue;
                changed |= at.FartherThan(was, 0.01f);
                if (i < lowGone.Count)
                    lowGone[i] = at;
                else
                    lowGone.Add(at);
            }
            if (!s.Reading || !changed)
                return;
            if (lowGone.Count > n)
                lowGone.RemoveRange(n, lowGone.Count - n);
            lowVer++;
        }
    }
}
