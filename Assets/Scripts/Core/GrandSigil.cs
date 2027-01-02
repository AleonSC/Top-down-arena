using System;
using System.Collections.Generic;

namespace Arena
{
    /// Grand Sigil (Tank Arcanist's ultimate): a rune circle that binds and taunts enemies inside and freezes enemy shots at its rim (ArcShotSpeed,
    /// Arcanist.cs); as it ends they fly back out as spectral blades. Mastered: it lasts longer.
    public partial class Game
    {
        /// Its entry (ArcanistAbilities, Arcanist.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef GrandSigilDef() => new AbilityDef
        {
            Id = AbilityId.GrandSigil, Kit = Kit.Arcanist, Role = Role.Tank, Choice = AbilityDef.Ult, FillsGaps = true,
            Name = "Grand Sigil", Cooldown = 75f,
            Desc = "A rune circle around you slows enemies, binds each one inside in a rune glyph for 2.5 s (no moving or shooting) and freezes their bullets, then fires them back.",
            Capstone = "It lasts 12 s.",
        };

        const float SigilTimeMastered = 12f;
        public const float SigilRadius = 200f, SigilTime = 8f, SigilBand = 24f, SigilSlow = 0.5f, SigilBossSlow = 0.8f;
        public const float SigilRise = 0.35f, SigilCircle = 0.8f, SigilHold = 2.5f, SigilBreak = 0.35f, SigilRebind = 3f;  // a rune bind's steps (SigilT)
        public const float SigilSnap = SigilRise + SigilCircle, SigilEnd = SigilSnap + SigilHold + SigilBreak;
        public const float SigilShotSpeed = 650f, SigilShotLife = 0.7f, SigilShotDmg = 14f;
        public const int SigilShotMax = 80;

        void CastGrandSigil(Player p)
        {
            var z = AddZone(ZoneKind.GrandSigil, p, p.Pos, SigilRadius, castMastered ? SigilTimeMastered : SigilTime);
            foreach (var e in AllFoes(by: p.Id))
                if (e.Pos.CloserThan(z.Pos, z.Radius + e.Radius))
                    StartSigilBind(e);
            BroadcastFx(FxKind.Ring, p.Pos, z.Def.Color, SigilRadius, 0.6f, Sfx.GrandSigilInscribe);
        }

        /// Runes rise round `e` (inside a Grand Sigil): they circle it SigilCircle s (slowed), then bind it SigilHold s (no moving or
        /// shooting; it still takes damage), then break. Not bosses, nor one freed less than SigilRebind s ago.
        void StartSigilBind(Enemy e)
        {
            if (e.SigilT > 0f || e.SigilImmuneT > 0f || e.Def.IsBoss || !Targetable(e))
                return;
            e.SigilT = SigilStarted;
        }

        const float SigilStarted = 0.0001f;  // (SigilT 0 is none)

        /// Is `e` held by a Grand Sigil's glyph now?
        public static bool SigilBound(Enemy e) => e.SigilT >= SigilSnap && e.SigilT < SigilSnap + SigilHold;

        /// Each tick, for each enemy (KitDef.TickEnemy): a rune bind's steps.
        void TickSigilBind(Enemy e, float dt)
        {
            e.SigilImmuneT = Math.Max(0f, e.SigilImmuneT - dt);
            if (e.SigilT <= 0f)
                return;
            float was = e.SigilT;
            e.SigilT += dt;
            if (e.SigilT < SigilSnap)
                Slow(e, 0.1f, SigilSlow);  // rising and circling
            else if (was < SigilSnap)
            {
                Stun(e, SigilHold);  // the glyph snaps shut (no daze stars: GameNet hides them while SigilBound)
                e.Winding = false;
                BroadcastFx(FxKind.Ring, e.Pos, Kits.Get(ZoneKind.GrandSigil).Color, e.Radius + 24f, 0.25f, Sfx.GrandSigilBind);
            }
            if (e.SigilT >= SigilEnd)
            {
                e.SigilT = 0f;
                e.SigilImmuneT = SigilRebind;
            }
        }

        /// Is `at` on a Grand Sigil's rim (where enemy shots freeze)?
        static bool OnSigilRim(Zone z, V2 at)
        {
            float d = at.DistanceTo(z.Pos);
            return d >= z.Radius - SigilBand && d <= z.Radius + 8f;
        }

        /// TickZones, as a Grand Sigil ends: its frozen shots fly back out as spectral blades.
        void ReleaseSigil(Zone z)
        {
            Player owner;
            if (!Players.TryGetValue(z.Owner, out owner))
                return;
            graspCut.Clear();
            foreach (var b in Bullets.Values)
                if (Defs.IsEnemyShot(b.Kind) && OnSigilRim(z, b.Pos) && graspCut.Count < SigilShotMax)
                    graspCut.Add(b.Id);
            var spots = new List<V2>();
            foreach (int id in graspCut)
            {
                Bullet b;
                if (Bullets.TryGetValue(id, out b))
                    spots.Add(b.Pos);
                KillBullet(id);
            }
            shotSfx = Sfx.None;  // (the release is one sound)
            foreach (var at in spots)
            {
                V2 out1 = at - z.Pos;
                var s = SpawnBullet(Defs.SpectralBlade, at, (out1.Length > 1f ? out1.Normalized() : V2.FromAngle(RandAngle())) * SigilShotSpeed, 0f, SigilShotLife, SigilShotDmg * z.DmgMult, owner.Id);
                s.Pierce += 1;
            }
            shotSfx = null;
            BroadcastFx(FxKind.Ring, z.Pos, z.Def.Color, z.Radius + 30f, 0.45f, Sfx.GrandSigilRelease);
        }

        /// Host, each tick for a Grand Sigil (TickArcanist): what steps in gets its runes, is slowed and taunted.
        void TickGrandSigil(Zone z)
        {
            Player owner = PlayerOrNull(z.Owner);
            foreach (var e in AllFoes(by: z.Owner))
                if (Targetable(e) && e.Pos.CloserThan(z.Pos, z.Radius + e.Radius))
                {
                    StartSigilBind(e);  // stepped in: runes rise round it
                    Slow(e, 0.25f, e.Def.IsBoss ? SigilBossSlow : SigilSlow);
                    if (owner != null && !owner.Downed)
                        TauntEnemy(owner, e, 0.4f);
                }
        }
    }
}
