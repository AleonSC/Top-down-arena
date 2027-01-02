using System;

namespace Arena
{
    /// The Healer Arcanist's Glyph Stylus (mockup Docs/Mockups/glyph-stylus-rework.html): two sets of glyphs, Harm and Mend
    /// (MinionKind.Glyph companions, GlyphSet + 1 per extra projectile each). One set circles you; the other is stowed in the stylus.
    /// Fire sends a ringed glyph arcing at the target nearest your cursor: a Harm glyph brands an enemy (GlyphBurn a second for
    /// GlyphStick, then seals for GlyphSealDmg), a Mend glyph sticks to an ally (GlyphMendTick a second, then GlyphMendSeal). Up to
    /// GlyphStack of yours on one target. Spent glyphs leave an empty socket: the set in the ring never reloads. Alt (WeaponAlt.
    /// GlyphSwap) folds the ring into the stylus and unfolds the other set (GlyphSwapTime); the stowed set re-inscribes a glyph every
    /// GlyphReloadEach after GlyphReloadWait. Bots switch on their own (TickGlyphs).
    ///
    /// No snapshot field of its own: each glyph's state rides its minion. Stacks = state (Gly*) | 8 for a Mend glyph | 16 when its
    /// owner's Mend set is in the ring; LinkTo = what it flies at or sticks to (an enemy for Harm, a player for Mend, 0 a point);
    /// Wind = its ink (1 written, less while being re-inscribed); Duration = a stuck glyph's time left (0..1 of GlyphStick).
    public partial class Game
    {
        /// Its entry (ArcanistWeapons, Arcanist.cs): its numbers, its place in the lobby and its text.
        // Damage: a Harm glyph's burn each second (GlyphStylus.cs)
        static WeaponDef GlyphStylusDef() => new WeaponDef
        {
            Damage = 6f, FireInterval = 0.22f, Speed = GlyphSpeed, Life = GlyphReach / GlyphSpeed, CompanionCount = GlyphSet, BotRange = 380f,
            Id = WeaponId.GlyphStylus, Kit = Kit.Arcanist, FillsGaps = true, Role = Role.Healer, Choice = 0, Companion = MinionKind.Glyph, Sound = Sfx.GlyphScribe,
            Range = (g, p, w, x) => GlyphReach,
            Name = "Glyph Stylus",
            Desc = "Primary Fire: Send one of the glyphs circling you at your cursor. Harm glyphs stick to an enemy and burn it, then seal in a burst; Mend glyphs stick to an ally and heal them.\n\nAlternative Fire: Switch between the Harm and Mend glyphs. Each set has its own five glyphs and only reloads while it is put away.",
            ExtraDesc = "+1 glyph in each set",
        };

        /// Its minion: speed, attack, damage, reach and health (Kits.Minions).
        internal static MinionDef GlyphMinion() => new MinionDef { Name = "Glyph", Radius = 6f, Sides = 4, Color = new Rgba(1f, 0.85f, 0.45f), Move = MinionMove.Static };  // flown by GlyphStylus.cs (MoveGlyph)

        public const int GlyphSet = 5, GlyphStack = 3;
        public const float GlyphOrbit = 46f, GlyphSpin = 1.96f, GlyphSpeed = 520f, GlyphReach = 420f, GlyphPick = 120f;
        public const float GlyphStick = 4f, GlyphTick = 1f, GlyphSealDmg = 10f, GlyphMendTick = 5f, GlyphMendSeal = 8f;
        public const float GlyphSwapTime = 0.35f, GlyphReloadWait = 0.25f, GlyphReloadEach = 0.3f;
        public const byte GlyRing = 0, GlyFly = 1, GlyStuck = 2, GlyEmpty = 3, GlyStowed = 4;  // Stacks & 7
        public const byte GlyMendBit = 8, GlyModeBit = 16;
        public static readonly Rgba GlyphHarmColor = new Rgba(1f, 0.85f, 0.45f), GlyphMendColor = new Rgba(0.49f, 1f, 0.77f);

        public static byte GlyphState(Minion m) => (byte)(m.Stacks & 7);
        public static bool GlyphIsMend(Minion m) => (m.Stacks & GlyMendBit) != 0;
        public static bool GlyphModeMend(Minion m) => (m.Stacks & GlyModeBit) != 0;

        static void SetGlyph(Minion m, byte state, bool mend, bool modeMend) =>
            m.Stacks = state | (mend ? GlyMendBit : 0) | (modeMend ? GlyModeBit : 0);

        /// The glyph's set (by its place among its owner's glyphs: every other one is Mend), its slot in that set and the set's size.
        void GlyphSlot(Minion m, out bool mend, out int slot, out int count)
        {
            int i, n;
            ArcSlot(m, out i, out n);
            mend = (i & 1) == 1;
            slot = i / 2;
            count = mend ? n / 2 : (n + 1) / 2;
        }

        /// Where ring slot `slot` of `count` is now, folded in by `fold` (1 out on the ring, 0 in the stylus).
        V2 GlyphRingAt(Player owner, int slot, int count, float fold, out float ang)
        {
            ang = arcClock * GlyphSpin + MathX.Tau * slot / Math.Max(1, count) + (1f - fold) * 1.6f;
            return owner.Pos + new V2((float)Math.Cos(ang), (float)Math.Sin(ang) * 0.82f) * (GlyphOrbit * fold);
        }

        /// How far out the ring is for a set: the active one unfolds over the second half of a switch, the stowed one folds over the first.
        static float GlyphFold(Player p, bool active)
        {
            float u = p.GlyphSwap <= 0f ? 1f : 1f - p.GlyphSwap / GlyphSwapTime;  // 0..1 through the switch
            if (active)
                return u < 0.5f ? 0f : (u - 0.5f) * 2f;
            return u < 0.5f ? 1f - u * 2f : 0f;
        }

        /// Host, from FireArcanist: one ringed glyph of the set in the ring goes out (the one nearest your aim). A Harm glyph with no
        /// enemy near the cursor flies at the cursor and brands the first enemy it passes; a Mend glyph needs an ally to go to.
        void SendGlyph(Player p)
        {
            if (p.GlyphSwap > 0f || p.Downed)
                return;
            bool mend = p.GlyphMend;
            Minion pick = null;
            float best = 99f;
            foreach (var m in Minions.Values)
            {
                if (m.Owner != p.Id || m.Kind != MinionKind.Glyph || !m.Companion || GlyphState(m) != GlyRing || GlyphIsMend(m) != mend)
                    continue;
                float d = Math.Abs(MathX.WrapPi((m.Pos - p.Pos).Angle - p.Aim));
                if (d < best)
                {
                    best = d;
                    pick = m;
                }
            }
            if (pick == null)
                return;
            int target = mend ? GlyphAlly(p) : GlyphFoe(p);
            if (mend && target == 0)
                return;  // nobody to mend: nothing is spent
            pick.LinkTo = target;
            pick.Goal = pick.Pos;  // where the arc starts
            pick.Vel = ClampToArena(p.Pos + (p.AimAt - p.Pos).LimitLength(GlyphReach), 10f);  // a Harm glyph with no enemy: the point it flies at
            pick.SentT = 0f;
            pick.Cd = (pick.Id & 1) == 0 ? 1f : -1f;  // which side it bows out to
            pick.Duration = 1f;
            SetGlyph(pick, GlyFly, mend, p.GlyphMend);
            p.Run.ShotsFired++;
            BroadcastSound(Sfx.GlyphScribe);  // (SpellWeaponSoundBank.cs)
        }

        /// The enemy nearest the cursor (within GlyphPick of it and GlyphReach of you) that doesn't carry GlyphStack of your glyphs; 0 none.
        int GlyphFoe(Player p)
        {
            Enemy best = null;
            float bd = float.MaxValue;
            foreach (var e in AllFoes(by: p.Id))
            {
                if (!Targetable(e) || !e.Pos.CloserThan(p.Pos, GlyphReach + e.Radius) || GlyphsOn(p.Id, e.Id, false) >= GlyphStack)
                    continue;
                float d = e.Pos.DistanceSq(p.AimAt);
                if (d < bd && d < (GlyphPick + e.Radius) * (GlyphPick + e.Radius))
                {
                    bd = d;
                    best = e;
                }
            }
            return best != null ? best.Id : 0;
        }

        /// The ally nearest the cursor (within GlyphPick of it and GlyphReach of you; a bot takes the most hurt in reach); 0 none.
        int GlyphAlly(Player p)
        {
            Player best = null;
            float bd = float.MaxValue;
            foreach (var q in Players.Values)
            {
                if (q.Id == p.Id || q.Downed || !q.Pos.CloserThan(p.Pos, GlyphReach) || GlyphsOn(p.Id, q.Id, true) >= GlyphStack)
                    continue;
                float d = p.IsBot ? q.Hp / Math.Max(1f, q.MaxHp) : q.Pos.DistanceSq(p.AimAt);
                if (d < bd && (p.IsBot || d < GlyphPick * GlyphPick))
                {
                    bd = d;
                    best = q;
                }
            }
            return best != null ? best.Id : 0;
        }

        /// How many of `owner`'s glyphs of a set are flying at or stuck to `target`.
        int GlyphsOn(int owner, int target, bool mend)
        {
            int n = 0;
            foreach (var m in Minions.Values)
                if (m.Owner == owner && m.Kind == MinionKind.Glyph && m.LinkTo == target && GlyphIsMend(m) == mend)
                {
                    byte s = GlyphState(m);
                    if (s == GlyFly || s == GlyStuck)
                        n++;
                }
            return n;
        }

        /// Host, from HostArcanistDash: Alt switches the set in the ring. Ringed glyphs of the old set are stowed written, its empty
        /// sockets stowed to be re-inscribed; the new set's written glyphs take the ring, its unwritten ones come out as sockets.
        void SwapGlyphs(Player p)
        {
            if (p.GlyphSwap > 0f || p.Downed || p.Weapon.Id != WeaponId.GlyphStylus)
                return;
            p.GlyphMend = !p.GlyphMend;
            p.GlyphSwap = GlyphSwapTime;
            p.GlyphWait = GlyphReloadWait;
            foreach (var m in Minions.Values)
            {
                if (m.Owner != p.Id || m.Kind != MinionKind.Glyph || !m.Companion)
                    continue;
                bool mend = GlyphIsMend(m), active = mend == p.GlyphMend;
                byte s = GlyphState(m);
                if (!active && (s == GlyRing || s == GlyEmpty))
                    s = GlyStowed;
                else if (active && s == GlyStowed)
                    s = m.Wind >= 1f ? GlyRing : GlyEmpty;
                SetGlyph(m, s, mend, p.GlyphMend);
            }
            BroadcastSound(Sfx.SpellArcane);
        }

        /// Host, from TickArcanist: the switch, the stowed set's reload, and a bot's choice of set.
        void TickGlyphs(Player p, float dt)
        {
            if (p.Weapon.Id != WeaponId.GlyphStylus)
            {
                p.GlyphMend = false;
                p.GlyphSwap = 0f;
                return;
            }
            if (p.GlyphSwap > 0f)
            {
                float was = p.GlyphSwap;
                p.GlyphSwap = Math.Max(0f, p.GlyphSwap - dt);
                if (was > GlyphSwapTime / 2f && p.GlyphSwap <= GlyphSwapTime / 2f)  // the flash as the new set unfolds
                    BroadcastFx(FxKind.Ring, p.Pos, p.GlyphMend ? GlyphMendColor : GlyphHarmColor, GlyphOrbit + 14f, 0.3f, Sfx.None);
            }
            if (p.GlyphWait > 0f)
                p.GlyphWait -= dt;
            else
            {
                Minion next = null;  // the stowed set re-inscribes one glyph at a time, lowest id first
                foreach (var m in Minions.Values)
                    if (m.Owner == p.Id && m.Kind == MinionKind.Glyph && m.Companion && GlyphIsMend(m) != p.GlyphMend && GlyphState(m) == GlyStowed
                        && m.Wind < 1f && (next == null || m.Id < next.Id))
                        next = m;
                if (next != null)
                    next.Wind = Math.Min(1f, next.Wind + dt / GlyphReloadEach);
            }
            if (p.IsBot && p.GlyphSwap <= 0f && !p.Downed)
            {
                int ready = GlyphsReady(p, p.GlyphMend), other = GlyphsReady(p, !p.GlyphMend);
                bool hurt = false, allFine = true;
                foreach (var q in Players.Values)
                    if (q.Id != p.Id && !q.Downed && q.Pos.CloserThan(p.Pos, GlyphReach))
                    {
                        float f = q.Hp / Math.Max(1f, q.MaxHp);
                        hurt |= f < 0.55f;
                        allFine &= f > 0.85f;
                    }
                if (ready == 0 && other >= 3 || !p.GlyphMend && hurt && other >= 2 || p.GlyphMend && allFine && other >= 2)
                    SwapGlyphs(p);
            }
        }

        /// A player's written glyphs of a set that wait in the ring or the stylus.
        int GlyphsReady(Player p, bool mend)
        {
            int n = 0;
            foreach (var m in Minions.Values)
                if (m.Owner == p.Id && m.Kind == MinionKind.Glyph && m.Companion && GlyphIsMend(m) == mend)
                {
                    byte s = GlyphState(m);
                    if (s == GlyRing || s == GlyStowed && m.Wind >= 1f)
                        n++;
                }
            return n;
        }

        /// Host, each tick for a glyph (from TickMinions, instead of the usual moves).
        void MoveGlyph(Minion m, Player owner, float dt)
        {
            bool mend, active;
            int slot, count;
            GlyphSlot(m, out mend, out slot, out count);
            active = mend == owner.GlyphMend;
            byte s = GlyphState(m);
            if (m.Stacks == 0 && m.Wind <= 0f && s == GlyRing)  // just summoned: written, in its set's place
            {
                m.Wind = 1f;
                s = active ? GlyRing : GlyStowed;
            }
            if (s == GlyRing && !active || s == GlyStowed && active)
                s = active ? (m.Wind >= 1f ? GlyRing : GlyEmpty) : GlyStowed;  // (a set that changed under it: a weapon swap)
            if ((s == GlyFly || s == GlyStuck) && owner.Downed)
                s = GlyphSpent(m, owner, mend, false);
            float ang;
            V2 slotAt = GlyphRingAt(owner, slot, count, GlyphFold(owner, active), out ang);
            if (s == GlyFly)
                s = FlyGlyph(m, owner, mend, dt);
            else if (s == GlyStuck)
                s = StuckGlyph(m, owner, mend, dt);
            if (s == GlyRing || s == GlyEmpty || s == GlyStowed)
            {
                m.Pos = slotAt;
                m.Aim = ang;
                m.LinkTo = 0;
                m.Duration = 0f;
                if (s == GlyEmpty && m.Wind >= 1f)
                    m.Wind = 0f;
                if (s == GlyRing)
                    m.Wind = 1f;
            }
            SetGlyph(m, s, mend, owner.GlyphMend);
        }

        /// A glyph in flight: along a bowed arc to its target (it follows them), GlyphSpeed. It sticks on arrival.
        byte FlyGlyph(Minion m, Player owner, bool mend, float dt)
        {
            V2 to;
            float r;
            Enemy e = null;
            Player q = null;
            if (m.LinkTo == 0)
            {
                to = m.Vel;
                r = 2f;
            }
            else if (mend ? Players.TryGetValue(m.LinkTo, out q) && !q.Downed : TryFoe(m.LinkTo, out e) && Targetable(e))
            {
                to = mend ? q.Pos : e.Pos;
                r = mend ? q.Def.BodyR : e.Radius;
            }
            else
                return GlyphSpent(m, owner, mend, false);  // its target is gone
            float dist = Math.Max(60f, to.DistanceTo(m.Goal));
            m.SentT = Math.Min(1f, m.SentT + dt * GlyphSpeed / dist);
            float u = m.SentT, iu = 1f - u;
            V2 line = to - m.Goal, side = line.Length > 1f ? new V2(-line.Y, line.X) / line.Length : V2.FromAngle(owner.Aim + MathX.Pi / 2f);
            V2 bow = (m.Goal + to) * 0.5f + side * (Math.Min(110f, line.Length * 0.35f) * m.Cd);
            V2 was = m.Pos;
            m.Pos = m.Goal * (iu * iu) + bow * (2f * iu * u) + to * (u * u);
            if ((m.Pos - was).LengthSq > 0.01f)
                m.Aim = (m.Pos - was).Angle;
            if (!mend && e == null)  // a free Harm glyph brands the first enemy it passes
                foreach (var o in AllFoes(by: owner.Id))
                    if (Targetable(o) && o.Pos.CloserThan(m.Pos, o.Radius + 8f) && GlyphsOn(owner.Id, o.Id, false) < GlyphStack)
                    {
                        e = o;
                        m.LinkTo = o.Id;
                        u = 1f;
                        break;
                    }
            bool arrived = u >= 1f || m.LinkTo != 0 && m.Pos.DistanceTo(to) <= r + 4f;
            if (!arrived)
                return GlyFly;
            if (m.LinkTo == 0)  // reached the point with nothing there: it fizzles
            {
                BroadcastFx(FxKind.Spark, m.Pos, GlyphHarmColor, 10f, 0.2f, Sfx.None);
                return GlyphSpent(m, owner, mend, false);
            }
            V2 at = mend ? q.Pos : e.Pos;
            m.Ang = (m.Pos - at).Angle;
            m.Cd = GlyphStick;
            m.Hold = 0f;  // the first tick lands with it
            m.BiteN = 0;
            m.Duration = 1f;
            if (!mend)
            {
                ModHit(e, owner.Id, owner.Weapon.Damage * owner.Stats.DmgMult, Defs.ArcaneShot, (e.Pos - m.Goal).Normalized());  // the weapon's mods ride the brand
                owner.Run.ShotsHit++;
            }
            BroadcastFx(FxKind.Ring, at, mend ? GlyphMendColor : GlyphHarmColor, r + 22f, 0.3f, mend ? Sfx.SpellHoly : Sfx.GlyphBrand);
            return GlyStuck;
        }

        /// A glyph stuck to its target: it creeps round their rim, works as it sticks and each GlyphTick after (4 in all), and seals as
        /// GlyphStick runs out.
        byte StuckGlyph(Minion m, Player owner, bool mend, float dt)
        {
            Enemy e = null;
            Player q = null;
            if (!(mend ? Players.TryGetValue(m.LinkTo, out q) && !q.Downed : TryFoe(m.LinkTo, out e) && Targetable(e)))
                return GlyphSpent(m, owner, mend, false);
            V2 at = mend ? q.Pos : e.Pos;
            float r = mend ? q.Def.BodyR : e.Radius;
            m.Ang += dt * 0.7f;
            m.Pos = at + V2.FromAngle(m.Ang) * (r + 6f);
            m.Aim = m.Ang;
            m.Cd -= dt;
            m.Hold -= dt;
            m.Duration = Math.Max(0f, m.Cd / GlyphStick);
            float mult = owner.Stats.DmgMult;  // (damage upgrades mend more too)
            if (m.Hold <= 0f && m.BiteN < (int)Math.Round(GlyphStick / GlyphTick))  // a tick on sticking, then each GlyphTick
            {
                m.Hold += GlyphTick;
                m.BiteN++;
                if (mend)
                    Heal(q, GlyphMendTick * mult, owner);
                else
                    WeaponHurt(e, owner.Weapon.Damage * mult, owner.Id);
            }
            if (m.Cd > 0f)
                return GlyStuck;
            if (mend)
                Heal(q, GlyphMendSeal * mult, owner);
            else
                WeaponHurt(e, GlyphSealDmg * mult, owner.Id);
            return GlyphSpent(m, owner, mend, true);
        }

        /// A glyph is used up: an empty socket in the ring, or (its set stowed) one to re-inscribe.
        byte GlyphSpent(Minion m, Player owner, bool mend, bool sealed_)
        {
            if (sealed_)
                BroadcastFx(FxKind.Ring, m.Pos, mend ? GlyphMendColor : GlyphHarmColor, 30f, 0.35f, Sfx.None);
            m.Wind = 0f;
            m.LinkTo = 0;
            m.Duration = 0f;
            return mend == owner.GlyphMend ? GlyEmpty : GlyStowed;
        }
    }
}
