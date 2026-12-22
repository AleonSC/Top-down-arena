using System.Collections.Generic;
using Arena;
using UnityEngine;

namespace Arena
{
    /// Ice Shards in orbit, and the Shard Spin (Core/IceShardSpin.cs): at rest they circle slowly, rocking; while Alt is held
    /// they spin up (`spinLook`: client-side phase and blend, no wire) out to Game.SpinR, turned along their path, each with a
    /// frost streak behind it, over a faint ring of rime that marks what they cut.
    public partial class ArenaApp
    {
        readonly Dictionary<int, Vector2> spinLook = new Dictionary<int, Vector2>();  // x: the ring's turn (radians), y: 0 at rest .. 1 spinning

        void DrawIceOrbit(Player p, float t)
        {
            int n = p.Orbiters;
            Vector2 s;
            float dt = Time.deltaTime, want = p.ShardSpin ? 1f : 0f;
            if (dt <= 0f || !spinLook.TryGetValue(p.Id, out s))
                s = new Vector2(game.AnimT * Mathf.Lerp(3f, Game.SpinTurn, want), want);  // (no frame time, or first seen: straight there)
            else
            {
                s.y = Mathf.MoveTowards(s.y, want, dt * (want > s.y ? 5f : 3f));  // spins up fast, winds down a little slower
                s.x += dt * Mathf.Lerp(3f, Game.SpinTurn, s.y * s.y);
            }
            spinLook[p.Id] = s;
            float spin = s.y, r = Mathf.Lerp(Game.OrbitRadius, Game.SpinR, spin);
            if (spin > 0.02f)  // the rime ring: what the spin cuts
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(t * 14f);
                Circle(p.Disp, r + Game.SpinShardR, IceCol.WithAlpha(0.06f * spin), 40);
                Arc(p.Disp, r, 2f, IceLight.WithAlpha((0.18f + 0.1f * pulse) * spin), 48);
                Arc(p.Disp, r + Game.SpinShardR, 1f, IceCol.WithAlpha(0.35f * spin), 48);
            }
            for (int i = 0; i < n; i++)
            {
                float a = s.x + MathX.Tau * i / Mathf.Max(1, n);
                V2 d = V2.FromAngle(a), at = p.Disp + d * r;
                float rock = Mathf.Sin(t * 2f + i) * 0.5f * (1f - spin);  // at rest each tumbles a little round its own centre
                V2 pt = (d.Orthogonal() * -Mathf.Cos(rock) + d * Mathf.Sin(rock)).Normalized();  // pointing the way it turns
                if (spin > 0.02f)  // the frost streak: an arc behind it, wider and brighter the faster it goes
                {
                    float tail = 0.9f * spin;
                    Arc(p.Disp, r, 7f, IceCol.WithAlpha(0.10f * spin), 10, a - tail, tail);
                    Arc(p.Disp, r, 3.5f, IceCol.WithAlpha(0.28f * spin), 8, a - tail * 0.55f, tail * 0.55f);
                    Arc(p.Disp, r, 1.6f, IceLight.WithAlpha(0.6f * spin), 6, a - tail * 0.25f, tail * 0.25f);
                }
                PvShotAt(at, 6f);  // (the 3D view: in the air, Views/Models/ReliefShots.cs)
                Circle(at, 6f + 2f * spin, IceCol.WithAlpha(0.25f + 0.15f * spin), 8);
                IceShard(at, pt, 7f + 2f * spin, 2.8f, 1f);
                PvFloor();
            }
        }

        /// Every frame: the Shard Spin's whirl (IceSpinSoundBank.cs) for the loudest spinning ring in sight: yours at full
        /// volume, an ally's quieter and fainter with distance; off when nothing spins or the game isn't heard.
        void TickIceSpinSound(bool heard)
        {
            float level = 0f, shards = 0f;
            if (heard)
                foreach (var p in game.Players.Values)
                {
                    if (!p.ShardSpin || p.Orbiters <= 0 || p.Downed)
                        continue;
                    bool mine = p.Id == game.MyId;
                    float l = mine ? 1f : 0.35f * (1f - game.QuietAt(p.Disp));
                    if (l > level)
                    {
                        level = l;
                        shards = Mathf.Clamp01(p.Orbiters / (float)Game.OrbitCap(0, p));
                    }
                }
            sounds?.SetIceSpin(level, shards);
        }
    }
}
