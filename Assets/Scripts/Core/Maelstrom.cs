using System;
using System.Collections.Generic;

namespace Arena
{
    /// Maelstrom (Docs/MoveSwaps.md step 5), the Parry swap card: hold the Parry key and enemy shots near you bend in and are
    /// caught, circling you; let go and they're flung along your aim as your own.
    ///   - Host: enemy shots within MaelstromPull of someone holding it curve toward them (at least MaelstromBend rad/s, tighter the closer and faster, so they spiral in; host only, in
    ///     MoveBullets) and are caught when they reach MaelstromCatch (ShieldsStop, Combat.cs), up to MaelstromCap. A shot past
    ///     the cap, a red aimed shot, or a blow hits you as usual. No perfect parry; you move at the parry's speed and can't shoot.
    ///   - Let go (or go down): every caught shot flies along your aim in a tight fan (MaelstromFan apart), MaelstromSpeed px/s,
    ///     MaelstromMult x the parry's needle damage, as white needles; then the key rests MaelstromRest s (ParryBroken).
    ///   - Player.MaelstromN (replicated) says how many circle you, for the look (MoveSwapsLook.cs).
    public partial class Game
    {
        public const float MaelstromPull = 110f, MaelstromCatch = 40f, MaelstromBend = 9f, MaelstromSpeed = 700f, MaelstromMult = 1.5f, MaelstromRest = 0.8f, MaelstromFan = 0.07f;
        public const int MaelstromCap = 8;
        public static readonly Rgba MaelstromInk = new Rgba(1f, 0.45f, 0.55f);

        public static bool InMaelstrom(Player p) => p.Stats.Parry == ParryKind.Maelstrom;
        public static bool MaelstromOn(Player p) => p.ParryActive && InMaelstrom(p);

        readonly List<Player> maelstroms = new List<Player>();

        void PrepareMaelstroms()
        {
            maelstroms.Clear();
            foreach (var p in Players.Values)
                if (MaelstromOn(p) && p.MaelstromN < MaelstromCap)
                    maelstroms.Add(p);
        }

        /// Host, in MoveBullets: an enemy shot inside a Maelstrom's field curves toward its holder.
        void BendToMaelstroms(Bullet b, float dt)
        {
            if (!IsHost || maelstroms.Count == 0 || !Defs.IsEnemyShot(b.Kind) || Defs.Unblockable(b.Kind))
                return;
            foreach (var p in maelstroms)
            {
                V2 to = p.Pos - b.Pos;
                if (to.LengthSq > MaelstromPull * MaelstromPull || to.IsZero)
                    continue;
                float speed = b.Vel.Length;
                if (speed < 1f)
                    return;
                float want = to.Angle, have = b.Vel.Angle;
                float turn = MathX.WrapPi(want - have);
                float max = Math.Max(MaelstromBend, 2.2f * speed / Math.Max(10f, to.Length)) * dt;  // (tighter than its distance: a fast shot spirals in instead of circling you)
                b.Vel = V2.FromAngle(have + Math.Max(-max, Math.Min(max, turn))) * speed;
                b.Pulled = true;  // the host sends its new course (SendSteer): clients don't bend it, so they'd keep it on the old one
                return;
            }
        }

        /// Host, in ShieldsStop: a shot reaching a held Maelstrom is caught (true), up to the cap.
        bool MaelstromCatches(Player p, Bullet b)
        {
            if (!MaelstromOn(p) || p.MaelstromN >= MaelstromCap || !Defs.IsEnemyShot(b.Kind) || Defs.Unblockable(b.Kind) || !Enters(b, p.Pos, MaelstromCatch))
                return false;
            scratchIds.Add(b.Id);
            p.MaelstromN++;
            BroadcastFx(FxKind.Ring, b.Pos, MaelstromInk, 10f, 0.2f, Sfx.MaelstromCatch);
            return true;
        }

        /// Host, every tick (from TickParry): let go with shots held, and they fly.
        void TickMaelstrom(Player p)
        {
            if (p.MaelstromN == 0 || (MaelstromOn(p) && !p.Downed))
                return;
            int n = p.MaelstromN;
            p.MaelstromN = 0;
            if (p.Downed)
                return;  // (they drop)
            p.ParryBroken = Math.Max(p.ParryBroken, MaelstromRest);
            float dmg = 12f * MaelstromMult * p.Stats.DmgMult;
            for (int i = 0; i < n; i++)
            {
                float a = p.Aim + (i - (n - 1) * 0.5f) * MaelstromFan;
                V2 from = p.Pos + V2.FromAngle(a) * (p.Def.BodyR + 6f);
                SpawnBullet(Defs.ParryNeedle, from, V2.FromAngle(a) * MaelstromSpeed, 0f, 0.8f, dmg, p.Id);
            }
            BroadcastFx(FxKind.Ring, p.Pos + V2.FromAngle(p.Aim) * 20f, MaelstromInk, 26f, 0.25f, Sfx.MaelstromFling);
        }
    }
}
