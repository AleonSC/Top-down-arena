using System;
using System.Collections.Generic;

namespace Arena
{
    /// The DPS Arcanist's Grimoire (weapon 3; Docs/Arcanist.md). A spellbook floats at your shoulder (MinionKind.Grimoire, a
    /// weapon companion). Each Fire casts the open page, then turns to the next:
    ///   Bolt: a piercing arcane bolt (the weapon's damage; through GrBoltPierce enemies);
    ///   Chain arc: hits the enemy nearest the cursor (within GrArcPick of it, GrArcReach of you) for GrArcDmg, then jumps to
    ///     GrArcJumps more within GrArcHop of the last one;
    ///   Nova: a GrNovaR ring round you, GrNovaDmg and a small shove.
    /// Alt holds the page: it stays open and Fire repeats it at GrHeldMult damage until Alt again. Each extra projectile: Bolt +1
    /// bolt (fanned), Chain +1 jump, Nova +1 ring (wider, GrNovaEcho later).
    /// The page lives in the book (Minion.Stacks: page | GrHeldBit; Wind 1 as a page is cast, falling back to 0: the flip), so
    /// every game sees it with no protocol field. Look: Game/RiftGrimoireLook.cs. Test: `run.sh 1 1 arcanist`.
    public partial class Game
    {
        /// Its entry (ArcanistWeapons, Arcanist.cs): its numbers, its place in the lobby and its text.
        // Damage: the Bolt page (Grimoire.cs)
        static WeaponDef GrimoireDef() => new WeaponDef
        {
            Damage = 40f, FireInterval = 0.25f, Speed = GrBoltSpeed, Life = GrBoltLife, CompanionCount = 1, BotRange = 360f,
            Id = WeaponId.Grimoire, Kit = Kit.Arcanist, Role = Role.Dps, Choice = 2, Companion = MinionKind.Grimoire, Sound = Sfx.GrimoireBolt,
            BotAlt = GrimoireBotAlt,
            Range = (g, p, w, x) => GrBoltSpeed * GrBoltLife,
            Name = "Grimoire",
            Desc = "Primary Fire: Cast the open page of your spellbook, then turn to the next: a piercing Bolt, a Chain arc that jumps between enemies, then a Nova round you.\n\nAlternative Fire: Hold the open page so every cast repeats it, at 60% damage; again to let go.",
            ExtraDesc = "Bolt +1 bolt, Chain +1 jump, Nova +1 ring",
        };

        /// Its minion: speed, attack, damage, reach and health (Kits.Minions).
        internal static MinionDef GrimoireMinion() => new MinionDef { Name = "Grimoire", Radius = 9f, Sides = 4, Color = new Rgba(0.72f, 0.55f, 1f), Move = MinionMove.Static };  // the floating spellbook, Stacks its page (Grimoire.cs, MoveGrimoire)

        public const int GrBolt = 0, GrArc = 1, GrNova = 2, GrPages = 3, GrHeldBit = 4;
        public const float GrBoltSpeed = 820f, GrBoltLife = 0.55f, GrFan = 0.12f;
        public const int GrBoltPierce = 2, GrArcJumps = 2;
        public const float GrArcDmg = 34f, GrArcPick = 120f, GrArcReach = 440f, GrArcHop = 120f;
        public const float GrNovaR = 90f, GrNovaDmg = 30f, GrNovaShove = 30f, GrNovaEcho = 0.15f, GrNovaStep = 1.35f;
        public const float GrHeldMult = 0.6f, GrHover = 36f, GrFlip = 4f;

        /// The page a book is open at, and whether it's held (every game: from the replicated minion).
        public static int GrimoirePage(Minion m) => m != null ? Math.Max(0, Math.Min(GrPages - 1, m.Stacks & 3)) : GrBolt;
        public static bool GrimoireHeld(Minion m) => m != null && (m.Stacks & GrHeldBit) != 0;

        /// A player's book (null while none is summoned yet).
        public Minion GrimoireOf(Player p)
        {
            foreach (var m in Minions.Values)
                if (m.Owner == p.Id && m.Kind == MinionKind.Grimoire && m.Companion)
                    return m;
            return null;
        }

        class GrEcho { public int Owner; public float T, Dmg, R; }
        readonly List<GrEcho> grEchoes = new List<GrEcho>();
        readonly HashSet<int> grHit = new HashSet<int>();

        /// Host, Fire: cast the open page (held: at GrHeldMult), then turn to the next unless it's held.
        void FireGrimoire(Player p, float aim, V2 muzzle, float dmgMult, int extra)
        {
            var book = GrimoireOf(p);
            int page = GrimoirePage(book);
            bool held = GrimoireHeld(book);
            float k = dmgMult * (held ? GrHeldMult : 1f);
            V2 from = book != null ? book.Pos : muzzle;
            switch (page)
            {
                case GrBolt:
                    float toward = p.AimAt.FartherThan(from, 30f) ? (p.AimAt - from).Angle : aim;  // from the book, at the cursor
                    for (int i = 0; i <= extra; i++)
                    {
                        float a = toward + (i - extra / 2f) * GrFan;
                        shotSfx = i == 0 ? Sfx.GrimoireBolt : Sfx.None;
                        var b = SpawnBullet(Defs.GrimoireBolt, from, V2.FromAngle(a) * GrBoltSpeed, 0f, GrBoltLife, p.Weapon.Damage * k, p.Id);
                        shotSfx = null;
                        b.Pierce = Math.Max(b.Pierce, GrBoltPierce);
                    }
                    break;
                case GrArc:
                    CastGrimoireArc(p, from, GrArcDmg * k, GrArcJumps + extra);
                    break;
                case GrNova:
                    GrimoireNova(p.Id, p.Pos, GrNovaDmg * k, GrNovaR * AreaMult(p), true);
                    for (int i = 1; i <= extra; i++)
                        grEchoes.Add(new GrEcho { Owner = p.Id, T = GrNovaEcho * i, Dmg = GrNovaDmg * k, R = GrNovaR * AreaMult(p) * (float)Math.Pow(GrNovaStep, i) });
                    break;
            }
            p.Run.ShotsFired++;
            if (book != null)
            {
                book.Wind = 1f;
                if (!held)
                    book.Stacks = (page + 1) % GrPages;
            }
        }

        /// The Chain arc: from the book to the enemy nearest the cursor, then hop by hop to the nearest not yet hit.
        void CastGrimoireArc(Player p, V2 from, float dmg, int jumps)
        {
            Enemy first = null;
            foreach (var e in AllFoes(by: p.Id))
                if (Targetable(e) && e.Pos.CloserThan(p.AimAt, GrArcPick + e.Radius) && e.Pos.CloserThan(p.Pos, GrArcReach + e.Radius)
                    && (first == null || e.Pos.DistanceSq(p.AimAt) < first.Pos.DistanceSq(p.AimAt)))
                    first = e;
            if (first == null)
            {
                V2 to = p.Pos + (p.AimAt - p.Pos).LimitLength(GrArcReach * 0.6f);
                BroadcastFx(FxKind.GrimoireArc, from, to, ArcanistArc, 0f, 0.22f, Sfx.GrimoireArc);  // a fizzle at the cursor
                return;
            }
            grHit.Clear();
            Enemy cur = first;
            V2 at = from;
            for (int j = 0; j <= jumps && cur != null; j++)
            {
                HurtEnemy(cur, dmg, p.Id);
                BroadcastFx(FxKind.GrimoireArc, at, cur.Pos, ArcanistArc, j, 0.3f, j == 0 ? Sfx.GrimoireArc : Sfx.None);
                grHit.Add(cur.Id);
                at = cur.Pos;
                Enemy next = null;
                foreach (var e in AllFoes(by: p.Id))
                    if (!grHit.Contains(e.Id) && Targetable(e) && e.Pos.CloserThan(at, GrArcHop + e.Radius)
                        && (next == null || e.Pos.DistanceSq(at) < next.Pos.DistanceSq(at)))
                        next = e;
                cur = next;
            }
        }

        static readonly Rgba ArcanistArc = new Rgba(0.72f, 0.55f, 1f);

        /// A Nova ring round `at`: everything within `r` takes `dmg`, regular enemies are shoved out.
        void GrimoireNova(int owner, V2 at, float dmg, float r, bool first)
        {
            foreach (var e in AllFoes(by: owner))
                if (Targetable(e) && e.Pos.CloserThan(at, r + e.Radius))
                {
                    HurtEnemy(e, dmg, owner);
                    PushFoeFrom(e, at, GrNovaShove);
                }
            BroadcastFx(FxKind.GrimoireNova, at, ArcanistArc, r, 0.4f, first ? Sfx.GrimoireNova : Sfx.None);
        }

        /// Host, Alt: hold the open page, or let it go.
        bool ToggleGrimoireHold(Player p)
        {
            var book = GrimoireOf(p);
            if (book == null || p.Downed)
                return false;
            book.Stacks ^= GrHeldBit;
            BroadcastFx(FxKind.Ring, book.Pos, GrimoireHeld(book) ? Kits.Get(MinionKind.Grimoire).Color : ArcanistArc, 16f, 0.25f, Sfx.SpellArcane);
            return true;
        }

        /// Host, from TickMinions: the book hovers at your shoulder, its page flip easing out.
        void MoveGrimoire(Minion m, Player owner, float dt)
        {
            V2 side = V2.FromAngle(owner.Aim + MathX.Pi * 0.6f);  // beside and a little behind, below the health bar
            V2 slot = owner.Pos + side * GrHover + new V2(0f, (float)Math.Sin(arcClock * 2.2f) * 2.5f);
            m.Pos += (slot - m.Pos).LimitLength(900f * dt);
            m.Aim = owner.Aim;
            m.Wind = Math.Max(0f, m.Wind - GrFlip * dt);
            if (owner.Weapon.Id != WeaponId.Grimoire)
                m.Stacks = 0;
        }

        /// Host, from TickArcanist: the later rings of a Nova with extra projectiles.
        void TickGrimoire(float dt)
        {
            for (int i = grEchoes.Count - 1; i >= 0; i--)
            {
                var g = grEchoes[i];
                if ((g.T -= dt) > 0f)
                    continue;
                grEchoes.RemoveAt(i);
                Player p;
                if (Players.TryGetValue(g.Owner, out p) && !p.Downed)
                    GrimoireNova(p.Id, p.Pos, g.Dmg, g.R, false);
            }
        }

        /// WeaponDef.BotAlt: hold the Nova while three enemies crowd you; let go of any hold otherwise.
        static bool GrimoireBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            if (late)
                return false;
            var book = g.GrimoireOf(v.Me);
            if (book == null)
                return false;
            int near = 0;
            foreach (var e in g.Enemies.Values)
                if (e.Hp > 0f && e.Pos.CloserThan(v.Me.Pos, GrNovaR + e.Radius))
                    near++;
            bool held = GrimoireHeld(book), want = near >= 3;
            if (held)
                return g.Tap(!want || GrimoirePage(book) != GrNova, 1f);
            return g.Tap(want && GrimoirePage(book) == GrNova, 1f);
        }
    }
}
