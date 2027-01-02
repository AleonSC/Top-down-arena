using System;
using System.Collections.Generic;

namespace Arena
{
    /// What the card abilities' looks need told that no zone, minion or shot already tells (Docs/CardAbilityRework.md; the looks: Game/Views/Models/CardPlainMoves.cs,
    /// CardBossMoves.cs). One `FxKind.CardMove` each: Pos = where, Pos2 = (or the other end), Radius = whose * 16 + the CardPart.
    public enum CardPart { Blink, TaserBarb, TaserSwitch, SaluteMark, DiveHit }

    public partial class Game
    {
        void CardFx(CardPart part, int owner, V2 at, V2 to, Rgba col, float dur, Sfx sound = Sfx.None) =>
            BroadcastFx(FxKind.CardMove, at, to, col, owner * 16 + (int)part, dur, sound);

        public static CardPart CardPartOf(Effect fx) => (CardPart)((int)fx.Radius & 15);
        public static int CardOwnerOf(Effect fx) => (int)fx.Radius >> 4;

        // --- Blink: you go as lightning ----------------------------------------------------

        public const float BlinkFxTime = 0.9f;
        public static readonly Rgba BlinkColor = new Rgba(0.45f, 0.82f, 1f);

        // --- Stun Gun: barbs on wires, then the switch -------------------------------------

        public const float TaserWait = 0.9f, TaserLast = 0.45f, TaserFxTime = 1.5f;  // from your last shot to the switch: some left in the gun, and none
        public static readonly Rgba TaserColor = new Rgba(1f, 0.92f, 0.4f);

        /// Host: whoever's barbs are in someone.
        class TaserRun { public float T; public readonly List<int> Wired = new List<int>(); }
        readonly Dictionary<int, TaserRun> tasers = new Dictionary<int, TaserRun>();

        /// A barb went in: the wire runs from your gun to it until you throw the switch.
        void TaserWires(Bullet b, Enemy e)
        {
            TaserRun r;
            Player p;
            if (!tasers.TryGetValue(b.Owner, out r))
                tasers[b.Owner] = r = new TaserRun();
            r.T = Players.TryGetValue(b.Owner, out p) && p.StunShots > 0 ? TaserWait : TaserLast;
            if (r.Wired.Contains(e.Id))
                return;
            r.Wired.Add(e.Id);
            CardFx(CardPart.TaserBarb, b.Owner, e.Pos, new V2(e.Id, r.Wired.Count), TaserColor, 3f);
        }

        /// A shot went off: the switch waits for it.
        void TaserFired(Player p)
        {
            TaserRun r;
            if (tasers.TryGetValue(p.Id, out r))
                r.T = p.StunShots > 0 ? TaserWait : TaserLast;
        }

        /// Host, every tick: the switch is thrown, and everyone on a wire lights up at once. Regular enemies are stunned, bosses slowed.
        void TickTasers(float dt)
        {
            if (tasers.Count == 0)
                return;
            List<int> done = null;
            foreach (var kv in tasers)
            {
                var r = kv.Value;
                r.T -= dt;
                if (r.T > 0f)
                    continue;
                (done ?? (done = new List<int>())).Add(kv.Key);
                bool first = true;
                foreach (int id in r.Wired)
                {
                    Enemy e;
                    if (!Enemies.TryGetValue(id, out e) || e.Hp <= 0f)
                        continue;
                    if (e.Def.IsBoss)
                        Slow(e, StunGunStun, 1f - StunBossSlow);
                    else
                        Hold(e, StunGunStun);
                    CardFx(CardPart.TaserSwitch, kv.Key, e.Pos, new V2(id, first ? 1f : 0f), TaserColor, TaserFxTime);
                    first = false;
                }
            }
            if (done != null)
                foreach (int id in done)
                    tasers.Remove(id);
        }
    }
}
