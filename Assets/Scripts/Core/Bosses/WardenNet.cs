using System;
using System.Collections.Generic;

namespace Arena
{
    /// The net the Warden throws at whoever his searchlight caught (WardenState.Net while it's out).
    public class WardenNet
    {
        public V2 From, At;   // replicated: where it was thrown from, and where it comes down (the middle of its shadow)
        public float T;       // replicated: seconds since the throw; it lands at Game.NetFlight
        public readonly List<int> Caught = new List<int>();  // replicated: who it came down on

        public bool Holds(int id) => Caught.Contains(id);
    }

    /// The Warden's net (WardenTurn.Light, Warden.cs): the searchlight's lock-on ends in a throw. Its shadow lies on the floor from the throw on,
    /// NetR across to each side, at one spot that doesn't follow you: a little short of where you're heading (NetLead), so running straight on is
    /// no way out, but turning back, off to the side or, from standing, any way at once just is. It lands NetFlight seconds later: a class walks out
    /// if it starts within about 0.3 s (the Tank) to 0.45 s (the DPS). A dodge as it lands gets you out from under it too.
    ///   caught   everyone under it as it lands: held (HoldNetted) and safe for NetHold seconds, then each in a Holding Cell (HoldingCell.cs).
    ///   missed   it lies there for NetLie seconds, and the searchlight comes back on.
    ///   stuns    nothing stuns you while it's in the air, and the throw shakes off the stun of the one it's thrown at: you can always run.
    /// How it looks: Game/WardenNetLook.cs. Test suite `wardennet`.
    public partial class Game
    {
        public const float NetR = 120f;                             // the net's radius, and its shadow's
        public const float NetFlight = 0.95f;
        public const float NetHold = 1.05f, NetMoveAt = NetFlight + NetHold;  // the screen fades (HoldingCellLook.cs) and they're moved at NetMoveAt
        public const float NetLie = 0.7f;
        const float NetLead = 0.8f, NetLeadMax = 260f;              // it's aimed this much of the way to where you'd be as it lands, at this speed at most
        const float NetWall = 40f;                                  // never aimed closer to a wall than this

        public static bool NetDown(WardenNet n) => n.T >= NetFlight;

        /// The net while it's still in the air (null: none).
        WardenNet NetInAir
        {
            get
            {
                var n = TheWarden()?.Warden?.Net;
                return n != null && !NetDown(n) ? n : null;
            }
        }

        // --- The host --------------------------------------------------------------------------------

        void ThrowNet(Enemy e, WardenState w, Player at)
        {
            V2 v;
            quarryVel.TryGetValue(at.Id, out v);  // (QuarryFaction.cs: how they've been moving)
            w.LightMode = WardenLight.Net;
            w.Net = new WardenNet { From = e.Pos, At = ClampToArena(at.Pos + v.LimitLength(NetLeadMax) * (NetFlight * NetLead), NetWall) };
            at.StunT = 0f;
            BroadcastSound(Sfx.Throw);
            DoLog("the Warden throws his net at player " + at.Id);
        }

        /// The light is dark while the net is out: it flies, lands, and the ones under it are taken to a Holding Cell.
        void TickNet(WardenState w, float dt)
        {
            var n = w.Net;
            if (n != null)
            {
                bool flying = !NetDown(n);
                n.T += dt;
                if (flying && NetDown(n))
                    LandNet(n);
                for (int i = n.Caught.Count - 1; i >= 0; i--)
                {
                    Player p;
                    if (!Players.TryGetValue(n.Caught[i], out p) || p.Downed)
                        n.Caught.RemoveAt(i);
                }
                if (!NetDown(n) || n.T < (n.Caught.Count > 0 ? NetMoveAt : NetFlight + NetLie))
                    return;
                foreach (int id in n.Caught)
                    JailPlayer(Players[id], Players[id].Pos);
            }
            w.Net = null;
            w.LightMode = WardenLight.Follow;
            w.LightT = 0f;
            w.Light = TowerLightStart;
        }

        void LandNet(WardenNet n)
        {
            foreach (var p in Players.Values)
                if (CageCatches(p) && !InCellZone(p.Pos) && p.Pos.CloserThan(n.At, NetR))  // (the cage's rule, WardenCage.cs: a dodge gets you out, the grace after a hit doesn't)
                {
                    n.Caught.Add(p.Id);
                    p.InvulnT = Math.Max(p.InvulnT, NetHold + 0.2f);  // wrapped up: nothing else lands on them
                    DoLog("the net comes down on player " + p.Id);
                }
            BroadcastFx(FxKind.Ring, n.At, new Rgba(0.82f, 0.74f, 0.55f), NetR + 14f, 0.35f, n.Caught.Count > 0 ? Sfx.BossCage : Sfx.Clang);
            if (n.Caught.Count == 0)
                DoLog("the net misses");
        }

        // --- Every game -------------------------------------------------------------------------------

        static void SyncNet(NetSync s, WardenState w)
        {
            bool has = w.Net != null;
            s.Bool(ref has);
            if (!has)
            {
                w.Net = null;
                return;
            }
            var net = w.Net ?? (w.Net = new WardenNet());
            s.Vec(ref net.From);
            s.Vec(ref net.At);
            s.Float(ref net.T);
            int n = net.Caught.Count;
            s.Byte(ref n);
            if (s.Reading)
                net.Caught.Clear();
            for (int i = 0; i < n; i++)
            {
                int id = s.Reading ? 0 : net.Caught[i];
                s.Int(ref id);
                if (s.Reading)
                    net.Caught.Add(id);
            }
        }

        // --- Bots -------------------------------------------------------------------------------------

        /// How far under a net on its way `p` is (0: out of its shadow, 1: its middle), once a bot has had `react` seconds to see it.
        static float NetDepth(WardenNet n, V2 p, float pad, float react) =>
            n == null || NetDown(n) || n.T < react ? 0f : Math.Max(0f, 1f - p.DistanceTo(n.At) / (NetR + pad));
    }
}
