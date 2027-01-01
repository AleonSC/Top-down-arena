using System;

namespace Arena
{
    /// Moon Howl, the Wolf Whistle's Alt (picked from Docs/WolfWhistleRework.md; WeaponAlt.Howl, MoonHowlCd): a breath in, and at MoonHowlAt you and the
    /// pack howl at the moon: the sound runs out (MoonHowlWave px/s) and stuns everyone within MoonHowlRadius (not bosses). From MoonHunt the pack hunts
    /// by itself for MoonTime: each wolf leaps at the nearest enemy (MoonReach from you), every MoonEvery, and everything it bites hurts MoonBite as
    /// much, what you call it onto too. No whistling until the howl is over (PackPlay.Howling); marks made before it are dropped.
    /// The look: FxKind.MoonHowl (Game/Views/Models/WolfWhistleMoves.cs).
    public partial class Game
    {
        public const float MoonHowlCd = 10f, MoonHowlRadius = 230f, MoonHowlWave = 900f, MoonStun = 0.8f, MoonBite = 1.5f;
        public const float MoonHowlAt = 0.5f, MoonHunt = 1.3f, MoonTime = 5f, MoonFade = 0.4f;  // s after the press; how long they hunt; how long the moon takes to go
        const float MoonEvery = 0.5f, MoonReach = 420f, MoonShove = 16f;
        public static readonly Rgba MoonColor = new Rgba(0.6f, 0.8f, 1f);

        float howlLocalCd;  // your own game: until it's ready again (LocalSummonerAlts)
        public float HowlLocalCd => howlLocalCd;

        void HostMoonHowl(Player p)
        {
            if (AltBlocked(p, WeaponId.WolfWhistle, p.HowlReadyAt))
                return;
            p.HowlReadyAt = hostClock + MoonHowlCd - 0.1f;  // (a little slack for the caster's own timer)
            var o = p.Pack;
            o.HowlT = 0f;
            o.Marks.Clear();
            o.Calls.RemoveAll(c => c.Wolf == 0);  // (those in the air land first)
            o.Stunned.Clear();
            BroadcastFx(FxKind.MoonHowl, p.Pos, new V2(p.Id, 0f), MoonColor, MoonHowlRadius, MoonHunt + MoonTime + MoonFade, Sfx.MoonHowl);
        }

        /// From TickWhistle.
        void TickMoonHowl(Player p, float dt)
        {
            var o = p.Pack;
            p.MoonT = Math.Max(0f, p.MoonT - dt);
            if (!o.Howling)
                return;
            float was = o.HowlT;
            o.HowlT += dt;
            if (was < MoonHowlAt)
                o.HowlAt = p.Pos;
            if (o.HowlT >= MoonHowlAt)
                foreach (var e in FoesInCircle(o.HowlAt, Math.Min(MoonHowlRadius, (o.HowlT - MoonHowlAt) * MoonHowlWave), by: p.Id))
                {
                    if (!Targetable(e) || !o.Stunned.Add(e.Id) || e.Def.IsBoss)
                        continue;
                    Stun(e, MoonStun + p.Stats.HowlStunBonus);
                    if (!Heavy(e))
                        ShoveFrom(e, o.HowlAt, MoonShove);
                }
            if (o.HowlT < MoonHunt)
                return;
            o.HowlT = -1f;
            p.MoonT = MoonTime;
        }

        /// In the moonlight: who this wolf goes for, one the fewest others are on first, then the nearest.
        Enemy MoonPrey(Player p, Minion m)
        {
            Enemy best = null;
            float bestAt = 0f;
            foreach (var e in AllFoes(by: p.Id))
            {
                if (!Targetable(e) || e.Pos.FartherOrAt(p.Pos, MoonReach + e.Radius))
                    continue;
                float at = e.Pos.DistanceTo(m.Pos);
                foreach (var r in p.Pack.Runs)
                    if (r.Foe == e.Id)
                        at += 300f;
                if (best == null || at < bestAt)
                {
                    best = e;
                    bestAt = at;
                }
            }
            return best;
        }
    }

    public partial class Player
    {
        public float MoonT;        // host: how much longer the pack hunts by itself
        public float HowlReadyAt;  // host: when Moon Howl is ready again, on the host clock
    }
}
