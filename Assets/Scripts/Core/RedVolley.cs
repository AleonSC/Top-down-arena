using System;
using System.Collections.Generic;

namespace Arena
{
    /// Warned red volleys (gameplay audit, Nov 30 2026): a boss's red aimed shots (Defs.PierceShot, unblockable) used to
    /// leave the gun with no warning on every boss but the Warden. A boss now calls WarnedShot for each shot of such a
    /// volley: the shots wait RedWarnTime while red lanes show where each red one will go (aimed now, so stepping aside
    /// dodges them), then leave from wherever the boss stands. The other shots of the same volley wait with them, so
    /// the volley keeps its shape. The Warden keeps its own fan warning (Warden.cs); the Duelist's mask shot stays a
    /// guess on purpose. A volley whose boss changes turn or phase before it leaves is called off.
    /// The look is Game/RedVolleyLook.cs (FxKind.RedWarn: Pos = the boss then, Pos2 = the lane's far end, Radius = the
    /// boss's id, so the lane follows the boss, Dur = RedWarnTime).
    public partial class Game
    {
        public const float RedWarnTime = 0.3f, RedWarnLength = 320f;

        struct PendingShot { public int Enemy, Step; public float Ang, Speed, T; public byte Kind; }

        readonly List<PendingShot> pendingShots = new List<PendingShot>();
        int warnedEnemy = -1;  // host: the enemy and frame of the last lane sent, so shots on one lane send one
        float warnedAng;
        long warnedFrame = -1;
        long redFrame;

        /// Host: one shot of a warned volley. Red shots draw a lane; every shot leaves RedWarnTime later.
        void WarnedShot(Enemy e, float ang, float speed, byte kind)
        {
            pendingShots.Add(new PendingShot { Enemy = e.Id, Step = e.Boss?.Step ?? -1, Ang = ang, Speed = speed, Kind = kind, T = RedWarnTime });
            if (kind != Defs.PierceShot)
                return;
            if (warnedFrame == redFrame && warnedEnemy == e.Id && Math.Abs(warnedAng - ang) < 0.01f)
                return;  // (a streak along one lane: one warning)
            warnedFrame = redFrame; warnedEnemy = e.Id; warnedAng = ang;
            bool first = !pendingShots.Exists(s => s.Enemy == e.Id && s.T < RedWarnTime);
            BroadcastFx(FxKind.RedWarn, e.Pos, e.Pos + V2.FromAngle(ang) * RedWarnLength, new Rgba(1f, 0.15f, 0.12f), e.Id,
                RedWarnTime, first && warnSoundT <= 0f ? Sfx.BossLaserWarn : Sfx.None);
            if (first && warnSoundT <= 0f)
                warnSoundT = 2.5f;  // (the warning sound at most every 2.5 s: lanes are seen, not heard)
        }

        float warnSoundT;

        /// Host, each tick: the warned shots whose time is up leave their boss; a boss gone takes its shots with it.
        void TickRedVolleys(float dt)
        {
            redFrame++;
            warnSoundT -= dt;
            for (int i = pendingShots.Count - 1; i >= 0; i--)
            {
                var s = pendingShots[i];
                s.T -= dt;
                if (s.T > 0f)
                {
                    pendingShots[i] = s;
                    continue;
                }
                pendingShots.RemoveAt(i);
                if (Enemies.TryGetValue(s.Enemy, out var e) && e.Hp > 0f && State == MatchState.Fighting
                    && (e.Boss == null || e.Boss.Step == s.Step && e.Boss.TransT <= 0f))  // (a turn or phase changed under it: the volley is called off)
                    EnemyShot(e, s.Ang, s.Speed, s.Kind);
            }
        }

        /// Host: seconds until the shots `e` has warned of leave; below 0 when there are none.
        float WarnedLeft(Enemy e)
        {
            foreach (var s in pendingShots)
                if (s.Enemy == e.Id && s.Step == (e.Boss?.Step ?? -1))
                    return s.T;
            return -1f;
        }

        /// Host: drop the warned shots still waiting (a wave or a match ending).
        void ClearRedVolleys() => pendingShots.Clear();
    }
}
