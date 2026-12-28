using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Players' steps: each player's feet (WalkMotion.cs) follow their drawn position on this screen, and everything about a step comes from the foot that
    /// lands: the legs in the 3D view (BmHero), its sound (FootstepSoundBank.cs: louder and brighter the faster you go; your own at full level, allies'
    /// quieter and fading out with distance), its dust (MoveFeel.cs) and its pulse in a Circuit floor (FloorStylesLook.cs). Local only, never sent.
    /// The Arcanist takes no steps: it floats (Floats, FloatLift).
    public partial class ArenaApp
    {
        const float StepMaxSpeed = 620f, AllyStepGain = 0.45f, AllyStepFar = 700f;  // (faster than this, a dash or a blink isn't walking)

        class WalkSeen { public readonly WalkMotion Motion = new WalkMotion(); public V2 Last; public bool Seen; public int Fell; }  // Fell: the feet landed since the last sound
        readonly Dictionary<int, WalkSeen> walks = new Dictionary<int, WalkSeen>();
        Game walkGame;

        /// UpdateJuice, once a frame before anything is drawn (with Visual effects off too).
        void TickWalks()
        {
            if (walkGame != game)
            {
                walkGame = game;
                walks.Clear();
            }
            float dt = Time.deltaTime * EndSpeed;
            if (game.Paused || dt <= 0f)
                return;
            foreach (var p in game.Players.Values)
            {
                if (!walks.TryGetValue(p.Id, out var s))
                    walks[p.Id] = s = new WalkSeen();
                V2 d = s.Seen ? p.Disp - game.CarryOnFloors(s.Last, dt) : V2.Zero;  // (riding a platform isn't walking)
                s.Last = p.Disp;
                s.Seen = true;
                if (d.Length > FeelJump)
                    d = V2.Zero;  // (a blink, a respawn, round the edge: its feet come along)
                var w = s.Motion;
                if (Floats(p))
                    w.Float(d, p.Aim, HeroUnit(p), dt);
                else
                {
                    WalkStance(p, w);
                    w.Update(d, p.Aim, HeroUnit(p), dt, d.Length > StepMaxSpeed * dt || p.Downed);
                }
                s.Fell |= w.Landed;
            }
        }

        /// A unit of a player's figure (BmHero), px.
        static float HeroUnit(Player p) => p.Def.BodyR / 18f * MsHeroU;

        const float FloatUp = 7.5f, FloatBob = 1.3f, FloatRate = 1.9f;  // how high it floats, how far it rises and sinks (the figure's units), how quickly (radians a second)

        /// A class that floats just off the floor instead of walking: drawing only, it moves and falls down pits as anyone does. (Not while it possesses
        /// an enemy: that one walks, and its own body is a statue.)
        static bool Floats(Player p) => p.Kit == Kit.Arcanist && !p.Downed && !p.Recruit && !Game.PsOn(p);

        /// The 3D view: how high off the floor that has it now, px.
        float FloatLift(Player p, float t) =>
            !Pv3D || !Floats(p) || FormHides(p) || PvHoloOn ? 0f : HeroUnit(p) * (FloatUp + (FxCalm ? 0f : FloatBob * Mathf.Sin(t * FloatRate + p.Id)));

        /// Where its feet stand: under its hips, or as its weapon's guard has them.
        void WalkStance(Player p, WalkMotion w)
        {
            w.Turn[0] = w.Turn[1] = 0f;
            w.Glide = Mathf.MoveTowards(w.Glide, SdGlides(p) ? 1f : 0f, Time.deltaTime / 0.15f);  // (SoldierPose3D.cs)
            if (NjHas(p))
            {
                NjFeet(p, w);  // (NinjaMoves.cs)
                return;
            }
            if (GfHas(p) && In3D)
            {
                GfStand(out w.Stand[0], out w.Stand[1]);  // (GreatswordMoves.cs)
                w.Stand[0].Y *= -1f; w.Stand[1].Y *= -1f;  // (KtMirrors)
                return;
            }
            if (KtHas(p))
            {
                KtStand(out w.Stand[1], out w.Stand[0]);
                if (KtMirrors(p))
                {
                    V2 right = w.Stand[1];
                    w.Stand[1] = new V2(w.Stand[0].X, -w.Stand[0].Y); w.Stand[0] = new V2(right.X, -right.Y);
                }
                return;
            }
            if (KmHas(p) && In3D)
            {
                KmStand(p, out w.Stand[1], out w.Stand[0]);  // (KnightMoves.cs)
                return;
            }
            if (KnHas(p) && In3D)
            {
                w.Stand[0] = new V2(-7f, -7f); w.Stand[1] = new V2(8f, 6f);  // (KnMoves' guard)
                return;
            }
            if (BearHas(p))
            {
                w.Stand[0] = new V2(8f, -7f); w.Stand[1] = new V2(-6f, 8f);  // (BearMoves' guard)
                return;
            }
            if (SmHas(p))
            {
                SmFeet(p, out w.Stand[1], out w.Stand[0]);  // (SummonerMoves.cs)
                return;
            }
            if (HmHas(p))
            {
                w.Stand[0] = new V2(5.5f, -6f); w.Stand[1] = new V2(-5f, 6.5f);  // (its guards: HemoClips.cs)
                return;
            }
            if (CmHas(p))
            {
                w.Stand[0] = new V2(4f, -5.5f); w.Stand[1] = new V2(-3.5f, 6f);  // (a caster's, half turned: SpellMoves.cs)
                return;
            }
            if (In3D && BowStance(p, w))
                return;  // (side on: BowPose3D.cs)
            if (In3D && SdStance(p, w))
                return;  // (SoldierPose3D.cs)
            float gap = HeroGap(p) * 1.12f;
            w.Stand[0] = new V2(-0.4f, -gap); w.Stand[1] = new V2(-0.4f, gap);
        }

        /// Half the gap between a player's hips: narrower under a robe.
        static float HeroGap(Player p) =>
            (p.Kit == Kit.Soldier || p.Kit == Kit.Engineer || p.Kit == Kit.Knight || p.Kit == Kit.Ninja ? 5.2f : 4.2f) * HeroWide[Mathf.Min((int)p.Role, 2)];

        /// Each frame (ArenaApp.Update): the steps that landed are heard.
        void TickFootsteps()
        {
            var me = game.Me;
            if (me == null || walkGame != game)
                return;
            foreach (var p in game.Players.Values)
            {
                if (!walks.TryGetValue(p.Id, out var s) || s.Fell == 0)
                    continue;
                float gain = p == me ? 1f : AllyStepGain * Mathf.Clamp01(1f - p.Disp.DistanceTo(me.Disp) / AllyStepFar);
                if (gain > 0f)
                    sounds.PlayFootstep(Mathf.Min(s.Motion.Pace * HeroUnit(p), 360f), gain, (s.Fell & 2) != 0 ? 1 : -1);
                s.Fell = 0;
            }
        }

        /// A player's feet; null: not one of the game's (a menu's figure), so it stands.
        WalkMotion WalkOf(Player p) => walkGame == game && walks.TryGetValue(p.Id, out var s) && game.Players.TryGetValue(p.Id, out var q) && q == p ? s.Motion : null;
    }
}
