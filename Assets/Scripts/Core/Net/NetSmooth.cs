using System;

namespace Arena
{
    public partial class Enemy
    {
        // A guest's snapshot interpolation (NetSmooth.cs): its last NetKeep positions from the host, each with its host clock
        // (a ring, NetN of them, the newest at NetHead).
        public V2[] NetPos;
        public float[] NetT;
        public int NetN, NetHead;
    }

    /// A guest's enemies move smoothly between snapshots (20 Hz) instead of easing toward the newest one, which showed every
    /// late or bunched-up packet as a stop and a jump (rubber banding over a slow or jittery link, such as a VPN relay).
    ///
    /// Each snapshot carries the host's clock. A guest keeps the last two positions of every enemy with their host times
    /// and draws it at a "render clock" a little behind the host: one snapshot gap plus the jitter it has measured, so the
    /// next position is nearly always already there to slide toward. A late packet runs out the buffer and the enemy
    /// carries on along its last motion for a moment (NetExtrapMax) before it holds. Draw only: the host's positions
    /// (Enemy.Pos) are untouched. The host draws its own enemies as before.
    public partial class Game
    {
        /// The snapshot gap (SnapshotEvery ticks at 60 Hz) and the delay's limits on top of it.
        public const float NetSnapGap = 3f / 60f, NetDelayMin = 0.06f, NetDelayMax = 0.35f;
        /// How far past the newest snapshot a late one lets an enemy keep moving (in snapshot gaps), and the jitter's fade (/s).
        public const float NetExtrapMax = 1.5f, NetJitterFade = 0.5f;
        /// A clock jump this big (a pause, a rejoin) resets the timeline instead of easing.
        const float NetClockReset = 0.5f;

        float netLocal;        // a guest: local seconds (Update)
        float netOffset = float.NaN;  // host clock - local clock, from the least delayed snapshots
        float netJitter;       // how late snapshots arrive against the least delayed one (s), a peak that fades
        float netRender = float.NaN;  // the host-clock time enemies are drawn at

        /// The current interpolation delay (s): for the lag chart and the tests.
        public float NetDelay => Math.Max(NetDelayMin, Math.Min(NetDelayMax, NetSnapGap + netJitter + 0.01f));

        /// A guest, as a snapshot's header is read: its host clock against ours.
        void NoteSnapClock(float clock)
        {
            float sample = clock - netLocal;
            if (float.IsNaN(netOffset) || sample > netOffset + NetClockReset || sample < netOffset - NetClockReset)
            {
                netOffset = sample;  // the first snapshot, or the clock jumped (a pause, a rejoin): start over
                netJitter = 0f;
                netRender = float.NaN;
                return;
            }
            if (sample > netOffset)
                netOffset = sample;  // a less delayed snapshot than any so far
            float late = netOffset - sample;
            netJitter = Math.Max(netJitter, Math.Min(NetDelayMax, late));
        }

        /// Snapshots kept per enemy: NetDelayMax of them and a few more.
        public const int NetKeep = 10;

        /// A guest, as an enemy's position is read from a snapshot (clock: that snapshot's host clock).
        static void NoteNetPos(Enemy e, V2 pos, float clock, bool fresh)
        {
            if (e.NetPos == null)
            {
                e.NetPos = new V2[NetKeep];
                e.NetT = new float[NetKeep];
            }
            if (fresh || e.NetN == 0 || clock < e.NetT[e.NetHead] || pos.FartherThan(e.NetPos[e.NetHead], 600f))
            {
                e.NetN = 1;  // new, a portal jump or a reset clock: no slide from where it was
                e.NetHead = 0;
                e.NetPos[0] = pos;
                e.NetT[0] = clock;
                return;
            }
            if (clock == e.NetT[e.NetHead])
            {
                e.NetPos[e.NetHead] = pos;
                return;
            }
            e.NetHead = (e.NetHead + 1) % NetKeep;
            e.NetPos[e.NetHead] = pos;
            e.NetT[e.NetHead] = clock;
            e.NetN = Math.Min(NetKeep, e.NetN + 1);
        }

        /// A guest, once a frame (Update): moves the render clock on and places every enemy on it.
        void NetSmoothEnemies(float dt)
        {
            netLocal += dt;
            netJitter -= netJitter * Math.Min(1f, NetJitterFade * dt);  // (fades; a late snapshot raises it again at once)
            if (float.IsNaN(netOffset))
                return;
            float want = netLocal + netOffset - NetDelay;
            // Ease the render clock to where it should be (no jumps when the delay or offset changes), never backwards.
            if (float.IsNaN(netRender) || Math.Abs(want - netRender) > NetClockReset)
                netRender = want;
            else
                netRender = Math.Max(netRender, netRender + dt + (want - netRender) * Math.Min(1f, dt * 4f));
            foreach (var e in Enemies.Values)
                e.Disp = NetPlace(e, netRender);
        }

        /// Where an enemy is drawn at host time t: between the two snapshots either side of it, a little past the newest
        /// (NetExtrapMax gaps, along its last motion), else held at the newest; before the oldest kept, at the oldest.
        static V2 NetPlace(Enemy e, float t)
        {
            if (e.NetN == 0)
                return e.Pos;
            int h = e.NetHead;
            if (e.NetN == 1)
                return e.NetPos[h];
            for (int k = 0; k < e.NetN - 1; k++)  // newest pair first: the render clock is usually near the front
            {
                int b = (h - k + NetKeep) % NetKeep, a = (b - 1 + NetKeep) % NetKeep;
                float ta = e.NetT[a], tb = e.NetT[b], span = tb - ta;
                if (t < ta && k < e.NetN - 2)
                    continue;
                if (span <= 0.0001f)
                    return e.NetPos[b];
                float f = (t - ta) / span;
                if (k == 0)
                    f = Math.Min(f, 1f + NetExtrapMax * NetSnapGap / span);  // past the newest: carry on a little, then hold
                else
                    f = Math.Min(f, 1f);
                return V2.Lerp(e.NetPos[a], e.NetPos[b], Math.Max(0f, f));
            }
            return e.NetPos[h];
        }
    }
}
