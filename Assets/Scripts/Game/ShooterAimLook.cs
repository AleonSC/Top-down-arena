using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The shooting line every enemy that shoots straight at you shares (Docs/EnemyReadability.md section 2). While a shooter
    /// winds up (Enemy.Winding, the beat before a volley) a slim lane fills from the muzzle out to where the shot will go,
    /// amber, then red when it's nearly due (DrawAimLane): Sniper, Shard,
    /// Shade, Taser Guard and Security Guard one lane along the shot, the Grunt its three-shot fan. Rings, spirals and lobs
    /// have their own (Spinner, Mortar). A shooter's Facing is the aim. Front end only.
    public partial class ArenaApp
    {
        readonly Dictionary<int, float> aimSince = new Dictionary<int, float>();

        /// How far the line reaches, and the half-angle of its fan (0 = a single line); false if this type has no aim line.
        static bool AimLineInfo(EnemyType type, out float reach, out float fan)
        {
            fan = 0f;
            switch (Game.SharesWith(type))
            {
                case EnemyType.Sniper: reach = 420f; return true;
                case EnemyType.Shard: reach = 300f; return true;
                case EnemyType.Shade: reach = 300f; return true;
                case EnemyType.Grunt: reach = 230f; fan = 0.22f; return true;
                case EnemyType.TaserGuard: reach = 420f; return true;
            }
            reach = 0f;
            return false;
        }

        /// The shared shooting line in the warnings' one look (ZoneLook.cs): a lane 7 px wide from `from` along `dir` for `reach`, filling with the wind-up `p` (0-1).
        /// `alpha` dims it (the Grunt's outer shots).
        void DrawAimLane(V2 from, V2 dir, float reach, float p, float t, float alpha) =>
            ZnWarnLine(from, from + dir * reach, 3.5f, SecEase(p), ZnLate(p), t, alpha);

        /// DrawVarietyUnder (the foreach over enemies): the aim line, while the enemy winds up to fire.
        void DrawShooterAim(Enemy e, V2 pos, float t)
        {
            if (!e.Winding || !AimLineInfo(e.Type, out float reach, out float fan))
            {
                aimSince.Remove(e.Id);
                return;
            }
            if (!aimSince.TryGetValue(e.Id, out float since))
            {
                if (aimSince.Count > 128)
                    aimSince.Clear();  // dead enemies leave entries behind
                since = aimSince[e.Id] = t;
            }
            if (foeQuiet)
                return;  // (no lane in the lobby's preview: FoeShotLook.cs; its ring still reads aimSince)
            float p = MathX.Clamp01((t - since) / Game.WindUpOf(e.Type));
            V2 from = pos + V2.FromAngle(e.Facing) * e.Radius;
            if (fan <= 0f)
                DrawAimLane(from, V2.FromAngle(e.Facing), reach - e.Radius, p, t, 1f);
            else
                for (int k = -1; k <= 1; k++)
                    DrawAimLane(from, V2.FromAngle(e.Facing + k * fan), reach - e.Radius, p, t, k == 0 ? 1f : 0.6f);
        }
    }
}
