using System.Collections.Generic;

namespace Arena
{
    /// What the smart bot was thinking on its last step, for the Boss Lab's overlay (BossLabLook.cs). Filled only while
    /// Game.BotDebugOn (the lab's DEBUG switch), so normal play pays nothing for it.
    public class BotDebugInfo
    {
        public bool Valid;
        public V2 Pos, Anchor, AimAt, Move, RouteWay;
        public float Pref, Danger, GateX, GateUrg;
        public readonly float[] DirDanger = new float[9];  // the 8 WASD ways and standing still (index 8): the danger it scored
        public readonly float[] DirCost = new float[9];    // danger + where it wants to be
        public int Best = 8;                               // the way it picked
        public int TargetId = -1, ShootId = -1, DownedId = -1;
        public readonly List<V2> Threats = new List<V2>();  // the enemy shots it noticed when it last chose a way (where they were then)
        public bool Firing, Parry, Dodge, Route, Gate, Downed;
        public string Doing = "";

        /// The direction a way index stands for (8: standing still).
        public static V2 Dir(int i) => i >= 8 ? V2.Zero : V2.FromAngle(MathX.Tau * i / 8f);
    }

    public partial class Game
    {
        public bool BotDebugOn;  // fill BotDbg each bot step (the Boss Lab's overlay)
        public readonly BotDebugInfo BotDbg = new BotDebugInfo();

        /// The end of a SmartBot step: what it chose and why, in a few words (BotBrain.cs).
        void NoteBotDebug(Player me, V2 anchor, float pref, V2 routeWay, Enemy target, Enemy shootAt, Player downed, V2 move, V2 aimAt, bool firing, bool parry, bool dodge)
        {
            var d = BotDbg;
            d.Valid = true;
            d.Downed = me.Downed;
            d.Pos = me.Pos;
            d.Anchor = anchor;
            d.Pref = pref;
            d.RouteWay = routeWay;
            d.Route = !routeWay.IsZero && BotDanger < 1.2f;
            d.Danger = BotDanger;
            d.Move = move;
            d.AimAt = aimAt;
            d.Firing = firing;
            d.Parry = parry;
            d.Dodge = dodge;
            d.TargetId = target != null ? target.Id : -1;
            d.ShootId = shootAt != null ? shootAt.Id : -1;
            d.DownedId = downed != null ? downed.Id : -1;
            d.Gate = moveScene.gates != null && moveScene.gateUrg > 0.05f;
            d.GateX = moveScene.gateX;
            d.GateUrg = moveScene.gateUrg;
            d.Doing = me.Downed ? "down: waiting for a revive"
                : parry ? "parrying a shot it can't step out of"
                : dodge ? "dodging through danger"
                : downed != null && anchor.DistanceSq(downed.Pos) < 90f * 90f ? "going to revive " + downed.Name
                : BotDanger > 1.5f ? "evading (danger " + BotDanger.ToString("0.0") + ")"
                : d.Gate && moveScene.gateUrg > 0.3f ? "lining up with the gate's door"
                : d.Route ? "walking round a wall"
                : firing && shootAt != null ? "attacking " + shootAt.Def.Name
                : target != null ? "closing in on " + target.Def.Name
                : "holding position";
        }

        /// ChooseMove's scores for one way (index c), kept for the overlay.
        void NoteBotDir(int c, float danger, float cost)
        {
            BotDbg.DirDanger[c] = danger;
            BotDbg.DirCost[c] = cost;
        }
    }
}
