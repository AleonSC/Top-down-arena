using System;

namespace Arena
{
    /// The Dancing Blades (DPS Arcanist). Blades wait behind you; Fire sends one to dance on an enemy, slashing as it turns. Alt calls them home.
    /// Sending and flying out, shared with the Orbit Shards: Arcanist.cs (SendArcane, MoveArcane).
    public partial class Game
    {
        /// Its entry (ArcanistWeapons, Arcanist.cs): its numbers, its place in the lobby and its text.
        static WeaponDef DancingBladesDef() => new WeaponDef
        {
            Damage = 10f, FireInterval = 0.3f, Speed = BladeOut, Life = BladeReach / BladeOut, CompanionCount = 3, BotRange = 300f,
            Id = WeaponId.DancingBlades, Kit = Kit.Arcanist, FillsGaps = true, Role = Role.Dps, Choice = 0, Companion = MinionKind.DancingBlade, Sound = Sfx.DancingBladeCut,
            BotAlt = DancingBladesBotAlt,
            Range = (g, p, w, x) => BladeReach * PierceReach(p),
            Name = "Dancing Blades",
            Desc = "Primary Fire: Launch a floating sword that cuts, dances on the enemy, then returns.\n\nAlternative Fire: Call every sword home at once, cutting on the way.",
            ExtraDesc = "+1 blade",
        };

        /// Its minion: speed, attack, damage, reach and health (Kits.Minions).
        internal static MinionDef DancingBladeMinion() => new MinionDef { Name = "Dancing Blade", Radius = 8f, Sides = 3, Color = new Rgba(1f, 0.83f, 0.42f), Move = MinionMove.Static };  // flown by Arcanist.cs (MoveArcane)

        public const float BladeOut = 950f, BladeBack = 1000f, BladeReach = 380f, BladeHover = 30f, BladeSlashR = 42f;
        public const float BladeSlashTime = 1f, BladeSlashEvery = 0.25f, BladePassMult = 0.5f, BladePick = 70f;
        public const float BladeCutTurn = MathX.Pi - 0.55f;  // ~148°: four cuts draw a star

        /// A dancing blade's slash: everything within BladeSlashR.
        void BladeSlash(Minion m, Player owner, float dmg)
        {
            if (owner.Downed)
                return;
            bool any = false;
            foreach (var e in FoesInCircle(m.Pos, BladeSlashR, by: owner.Id))
            {
                WeaponHurt(e, dmg, owner.Id);
                ModHit(e, owner.Id, dmg, Defs.ArcaneShot, (e.Pos - m.Pos).Normalized());
                any = true;
            }
            if (any)
                owner.Run.ShotsHit++;
            BroadcastFx(FxKind.Spark, m.Pos, m.Def.Color, BladeSlashR * 0.5f, 0.18f, any ? Sfx.DancingBladeCut : Sfx.None);  // the cut itself is the look's
        }

        /// The Dancing Blades' dance, Crossing Cuts (drawn by ArcanistLook.cs DrawArcBlade; the host only times the slashes): where a
        /// blade is `u` (0..1) into its dance round `at`, having come in heading `d0`, and which way it points. Five curved cuts through
        /// the middle, each turned BladeCutTurn from the last: the arrival's at u = 0, then one on each slash tick (u = 0.25 ... 1). Each
        /// ends on the rim (BladeSlashR), where the blade flips round for the next; through the middle it goes about as fast as it flew in.
        public static V2 BladeDanceAt(V2 at, float d0, float u, out float heading)
        {
            float w = u * 4f;
            int k = (int)Math.Floor(w + 0.5f);
            float s = w - k + 0.5f;  // 0..1 along cut k, its middle on the tick
            V2 pos = BladeCut(at, d0, k, BladeEase(s), out heading);
            const float flip = 0.18f;  // the flip at each end of a cut, as a share of it on either side
            if (s < flip || s > 1f - flip)
            {
                int j = s < flip ? k : k + 1;  // the cut it flips into
                float x = s < flip ? 0.5f + s / (2f * flip) : (s - (1f - flip)) / (2f * flip), hOut, hIn;
                BladeCut(at, d0, j - 1, 1f, out hOut);
                BladeCut(at, d0, j, 0f, out hIn);
                heading = hOut + MathX.WrapPi(hIn - hOut) * x * x * (3f - 2f * x);
            }
            return pos;
        }

        /// Cut k of the dance at `e` (0..1) along it: a curve from the rim through `at` to the rim a turn on, heading d0 + k * BladeCutTurn in the middle.
        static V2 BladeCut(V2 at, float d0, int k, float e, out float heading)
        {
            float a0 = d0 - MathX.Pi / 2f - BladeCutTurn / 2f + k * BladeCutTurn;
            V2 s = at + V2.FromAngle(a0) * BladeSlashR, end = at + V2.FromAngle(a0 + BladeCutTurn) * BladeSlashR;
            V2 c = at * 2f - (s + end) * 0.5f;  // so the middle of the curve is `at`
            heading = ((c - s) * (2f * (1f - e)) + (end - c) * (2f * e)).Angle;
            return s * ((1f - e) * (1f - e)) + c * (2f * e * (1f - e)) + end * (e * e);
        }

        static float BladeEase(float s) => s < 0.5f ? 4f * s * s * s : 1f - (float)Math.Pow(2f - 2f * s, 3) / 2f;

        /// WeaponDef.BotAlt: call the blades home when things turn dangerous and they're all out (the host's blades; a
        /// guest's game doesn't know which are out, so it leaves them to come back on their own).
        static bool DancingBladesBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            if (late || g.BotDanger < 2f)
                return false;
            int home = 0, outward = 0;
            foreach (var m in g.Minions.Values)
                if (m.Owner == v.Me.Id && m.Kind == MinionKind.DancingBlade)
                {
                    if (m.Sent && !m.Returning) outward++;
                    else if (!m.Sent) home++;
                }
            return g.Tap(outward > 0 && home == 0, 2f);
        }
    }
}
