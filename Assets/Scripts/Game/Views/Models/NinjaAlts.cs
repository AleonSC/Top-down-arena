using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// What the Ninja's body does with its weapons' Alts in the 3D view, as the owner picked them (Docs/NinjaMoves3D.md); the Katana's dash is KatanaMoves.cs's.
    /// NinjaMoves.cs plays them, from what every screen sees anyway. Tools/Preview/ninja.sh shows them (alt:<WeaponId>).
    public partial class ArenaApp
    {
        /// An Alt's moves.
        sealed class NjAlt
        {
            public NjMove Go, End;      // as it's pressed (what's held: as it's let go), and as it's switched back or done
            public NjMove Hold;         // what it keeps to while it's on, in the time NjAltTime tells
            public float Leaves;        // s: when what's thrown leaves the hand, in Go
            public float Reach = 999f;  // how far ahead its staff goes at most: as far as its arms
        }

        static readonly Dictionary<WeaponId, NjAlt> NjAlts = new Dictionary<WeaponId, NjAlt>
        {
            [WeaponId.BoStaff] = new NjAlt  // the gate slammed: sunk back, then the whole body behind the bar, a long low step under it
            {
                Reach = 33f,
                Go = "c 0 7,.09 11,.17 13,.3 12.5,.5 7|n 0 10,.09 -14,.17 44,.3 40,.5 13|w 0 30,.09 0,.17 0,.3 0,.5 44|s 0 0|B 0 0 0,.09 -8 0,.17 6 0,.5 0 0|E 0 0,.09 3,.17 0"
                    + "|R 0 -10 11 0,.09 -13 10 0,.17 -20 10 0,.3 -20 10 0,.5 -14 8 0|L 0 11 -8 0,.05 9 -8 6,.09 8 -8 6,.17 21 -9 0,.3 21 -9 0,.5 12 -6 0",
            },
            [WeaponId.FumaShuriken] = new NjAlt  // flung up into its circle off a turn; then a hand leads it round, and it's snatched out of the air
            {
                Hold = "g 0 1|h 0 23 9 42,1 7 27 42,2 -15 13 46,3 6 -8 50,4 23 9 42|b 0 0 0|l 0 10 -5 30|c 0 6,2 4,4 6|n 0 14,1 5,2 -9,3 4,4 14|w 0 0,1 48,2 80,3 -36,4 0|s 0 0,1 8,2 0,3 -8,4 0|R 0 -12 9 0|L 0 11 -7 0",
                Go = "h 0 -14 20 20,.09 -10 24 18,.2 24 12 40,.3 8 10 58,.45 6 12 56|b 0 100 0|l 0 14 -8 26,.2 -8 -18 24,.45 10 -5 30|y 0 0,.09 26,.36 -360|u .08 0,.2 8,.36 0|c 0 9,.09 11,.2 1,.36 9,.5 5|n 0 24,.09 28,.2 0,.3 -14,.5 0|w 0 30,.09 44,.2 -20,.5 0|s 0 0"
                    + "|R 0 -10 12 0,.2 -4 8 8,.36 -12 10 0|L 0 10 -11 0,.2 6 -7 6,.36 12 -9 0",
                End = "h 0 25 10 44,.07 26 8 42,.16 6 22 34,.28 -14 24 24,.5 -8 19 33|b 0 0 20,.16 60 20,.28 140 0,.5 150 40|l 0 6 -14 30,.28 18 -6 26|c 0 3,.07 2,.28 12,.5 7|n 0 14,.07 20,.28 24,.5 12|w 0 -24,.07 -34,.28 56,.5 44|s 0 0|g 0 0"
                    + "|R 0 -12 9 0,.07 -10 9 4,.16 -18 12 0,.28 -18 12 0,.5 -14 8 0|L 0 13 -7 0,.5 12 -6 0",
            },
            [WeaponId.Nodachi] = new NjAlt  // the blood flicked off it, and the point brought up by the ear, side on; then over the head and stamped down behind
            {
                Hold = "c 0 8,2 8.8,4 8|n 0 6|w 0 40|s 0 -6|B 0 -2 0|E 0 13,2 13.8,4 13|R 0 -15 7 0|L 0 14 -5 0",
                Go = "c 0 4,.08 9,.2 5,.34 8|n 0 0,.08 26,.2 0,.34 6|w 0 40,.08 -44,.2 0,.34 40|s 0 -8,.08 10,.34 -6|B 0 -14 0,.08 30 -14,.2 -8 0,.34 -2 0|E 0 4,.08 -8,.34 13|u 0 0|R 0 -8 9 0,.12 -8 9 5,.24 -16 7 0,.34 -15 7 0|L 0 10 -8 0,.34 14 -5 0",
                End = "c 0 4,.12 -1,.24 12,.36 10,.5 7|n 0 -4,.12 -18,.24 34,.36 26,.5 12|w 0 0,.12 0,.24 48,.5 44|s 0 0|B 0 -20 0,.12 -46 0,.24 12 0,.5 0 0|E 0 10,.12 18,.24 -4,.5 0|u .05 0,.12 5,.2 0|R 0 -12 8 0,.24 -15 10 0,.5 -14 8 0|L 0 12 -5 5,.12 10 -5 13,.22 14 -8 0,.5 12 -6 0",
            },
            [WeaponId.AcupunctureNeedles] = new NjAlt  // drawn from crossed arms and flung open, dropped into a long low step
            {
                Leaves = 0.1f,
                Go = "h 0 10 -11 37,.05 10 -12 38,.1 25 4 32,.17 17 25 34,.4 14 27 32,.62 13 15 33|b 0 -80 30,.05 -90 30,.1 0 0,.17 60 0,.4 60 5,.62 -10 20|l 0 10 11 33,.05 10 12 34,.1 25 -4 30,.17 17 -25 34,.4 14 -27 32,.62 -2 -25 33"
                    + "|c 0 2,.1 9,.17 11,.4 10.5,.62 -1|n 0 6,.05 10,.1 30,.17 26,.4 22,.62 3|w 0 0|s 0 0|u 0 0|R 0 -4 4 0,.1 -17 6 0,.4 -17 6 0,.62 0 1.5 0|L 0 8 -4 6,.1 18 -5 0,.4 18 -5 0,.5 12 -5 5,.62 5 -4 10.5",
            },
            [WeaponId.SpiritFan] = new NjAlt  // the Great Fan: raised as it grows, wound right round, and swept across with the whole body
            {
                Go = "h 0 13 15 33,.12 8 16 20,.26 2 12 56,.44 -2 14 57,.56 -12 20 38,.64 14 16 30,.72 22 -6 28,.82 4 -20 28,1.2 0 -20 28,1.5 12 6 32|b 0 -10 20,.12 40 -10,.26 60 70,.44 80 74,.56 130 32,.64 50 24,.72 -30 20,.82 -110 18,1.2 -116 10,1.5 -10 20|l 0 -2 -25 33,.12 10 -12 20,.26 4 -4 50,.44 0 4 52,.56 -4 12 36,.64 12 8 28,.72 16 -12 27,.82 0 -22 30,1.2 -4 -24 32,1.5 -2 -25 33"
                    + "|y 0 0,.12 10,.44 24,.56 54,.72 -30,.82 -58,1.2 -54,1.5 0|u .12 0,.26 3,.44 3,.52 0|c 0 0,.12 10,.26 -2,.44 -2,.56 9,.72 12,.82 11,1.2 9,1.5 0|n 0 4,.12 16,.26 -12,.44 -14,.56 -4,.72 30,.82 22,1.2 16,1.5 4|w 0 0,.44 14,.56 32,.72 -18,.82 -34,1.2 -30,1.5 0"
                    + "|R 0 0 1.5 0,.12 -4 7 0,.44 -4 7 0,.56 -13 9 0,.66 -2 13 4,.74 9 11 0,1.2 9 11 0,1.5 0 1.5 0|L 0 5 -4 10,.12 6 -7 0,.44 7 -7 0,.56 13 -8 0,.74 -4 -11 0,1.2 -4 -11 0,1.5 5 -4 9",
            },
            [WeaponId.Ofuda] = new NjAlt  // the Torii Gate slapped out of the floor and called up; Hold: the Paper Serpent led about, both hands swaying, more charms drawn out of the sleeve
            {
                Hold = "h 0 24 14 27,.3 23 -10 38,.6 20 -18 40,.9 24 -4 28,1.2 24 14 32,1.5 25 -8 36,1.8 24 14 27|b 0 30 0,.3 -30 20,.6 -50 20,.9 0 -10,1.2 30 10,1.5 -30 20,1.8 30 0"
                    + "|l 0 14 0 24,.15 4 -12 24,.3 14 -14 32,.45 4 -12 24,.6 12 -20 34,.75 4 -12 26,.9 14 -8 25,1.05 4 -12 24,1.2 14 2 28,1.35 4 -12 24,1.5 15 -12 32,1.65 4 -10 24,1.8 14 0 24"
                    + "|c 0 9,.3 6,.6 5,.9 9,1.5 8,1.8 9|n 0 16,.3 10,.6 6,.9 20,1.5 14,1.8 16|w 0 14,.3 -26,.6 -38,.9 0,1.2 24,1.5 -28,1.8 14|s 0 7,.3 -8,.6 -10,.9 0,1.2 8,1.5 -8,1.8 7|g 0 0|u 0 0|R 0 -13 9 0|L 0 13 -7 0",
                Go = "h 0 4 16 44,.12 0 12 54,.2 -2 10 55,.3 22 4 5,.58 21 5 5,.76 24 8 44,1.05 24 8 42|b 0 90 60,.2 120 70,.3 0 -30,.58 0 -30,.76 0 60|l 0 10 -8 34,.2 14 -10 30,.3 6 -18 20,.58 6 -18 20,.76 -6 -18 30"
                    + "|c 0 2,.2 -2,.3 15,.58 14,.76 4,1.05 5|n 0 0,.2 -16,.3 50,.58 46,.76 -2|w 0 0,.2 20,.3 -14,.58 -14,.76 -18|s 0 0|u .08 0,.2 9,.3 0|g 0 0|R 0 -6 5 0,.2 -4 4 6,.3 -15 9 0,.58 -15 9 0,.76 -11 8 0|L 0 8 -6 0,.2 6 -5 8,.3 12 -8 0",
            },
            [WeaponId.TwinTessen] = new NjAlt  // wound down and round like a spring; let go, it's up in the air and round
            {
                Hold = "u 0 0|c 0 3,.4 9,1 13|n 0 8,1 30|w 0 0,.4 -40,1 -72|s 0 0,1 -8|B 0 0 0,1 10 -16|E 0 0,1 -4|R 0 -6 9 0|L 0 8 -9 0",
                Go = "y 0 -40,.42 360|u 0 1,.12 15,.24 15,.4 0|c 0 9,.06 0,.3 -2,.42 11,.7 0|n 0 24,.08 -8,.3 0,.42 26,.7 3|w 0 -40,.1 30,.42 0|s 0 0|B 0 0 0,.12 -10 0,.42 10 0,.7 0 0|E 0 -2,.12 5,.42 -3,.7 0"
                    + "|R 0 -6 9 0,.14 -5 5 6,.3 -8 6 8,.42 -13 9 0,.6 -8 6 0,.7 0 1.5 0|L 0 8 -9 0,.14 8 -8 13,.3 3 -8 12,.42 13 -9 0,.6 9 -6 4,.7 5 -4 10.5",
            },
            [WeaponId.Shuriken] = new NjAlt  // drawn off the back like a great sword, swung down and round, and laid on the shoulder; and slung back
            {
                Hold = "g 0 0|h 0 5 14 36,2 5 14 37,4 5 14 36|b 0 165 40|l 0 13 -10 21|c 0 4,2 3.2,4 4|n 0 8,2 6,4 8|w 0 26|s 0 6|R 0 -11 8 0|L 0 10 -8 0",
                Go = "h 0 -8 6 46,.08 -9 5 50,.18 14 6 56,.28 27 8 28,.38 6 24 20,.56 5 14 36|b 0 180 70,.08 180 80,.18 60 70,.28 0 -10,.38 110 -20,.56 165 40|l 0 14 -8 22,.18 12 -10 30,.28 -6 -18 24,.56 13 -10 21|c 0 7,.08 9,.18 1,.28 11,.38 10,.56 4|n 0 20,.08 24,.18 -10,.28 38,.38 24,.56 8"
                    + "|w 0 30,.08 40,.28 -30,.38 34,.56 26|s 0 0,.56 6|u .1 0,.19 5,.28 0|R 0 -11 8 0,.28 -14 9 0|L 0 9 -8 0,.14 10 -8 6,.28 14 -8 0",
                End = "h 0 10 18 40,.1 16 14 58,.2 -8 7 52,.3 -8 8 44,.5 -11 15 27|b 0 150 40,.1 90 80,.2 180 80,.5 160 25|l 0 13 -10 21,.3 6 -16 30,.5 15 -9 6|c 0 4,.1 1,.24 6,.5 8|n 0 8,.1 -10,.24 24,.5 44|w 0 20,.1 -10,.24 34,.5 24|s 0 0|u 0 0|R 0 -11 8 0|L 0 9 -8 0",
            },
            [WeaponId.DragonFangKunai] = new NjAlt  // out of the air onto the mark, the kunai first, in both hands
            {
                Go = "h 0 10 2 56,.05 14 2 52,.12 20 2 14,.34 19 2 13,.6 -11 15 27|b 0 0 -50,.05 0 -64,.12 0 -74,.34 0 -72,.6 160 25|l 0 9 -2 58,.05 13 -2 54,.12 19 -2 17,.34 18 -2 16,.5 14 -10 14,.6 15 -9 6"
                    + "|u 0 26,.05 18,.12 0|c 0 -2,.05 0,.12 14,.34 13.5,.6 8|n 0 -14,.05 6,.12 52,.34 50,.6 44|w 0 0,.34 0,.6 24|s 0 0|R 0 -9 5 9,.05 -10 5 9,.12 -15 8 0,.6 -11 8 0|L 0 -5 -5 13,.05 4 -6 10,.12 11 -10 0,.6 9 -8 0",
            },
            [WeaponId.Nunchaku] = new NjAlt  // light on its feet: it bounces from one to the other behind the discs; then all of it goes into the lash
            {
                Hold = "u 0 0,.5 4,1 0,1.5 4,2 0|c 0 7,.5 2,1 7,1.5 2,2 7|n 0 14|w 0 16,1 -16,2 16|s 0 -8,1 8,2 -8|B 0 0 0|E 0 0|R 0 -8 8 0,.5 -9 8 3,1 -10 7 0,1.5 -9 8 5,2 -8 8 0|L 0 9 -7 0,.5 9 -7 5,1 8 -8 0,1.5 9 -7 3,2 9 -7 0",
                Go = "u 0 0,.12 5,.22 0|c 0 7,.1 3,.25 12,.4 11,.6 6|n 0 4,.1 -14,.25 46,.4 42,.6 14|w 0 0|s 0 0|B 0 0 0,.12 -12 0,.25 10 0,.6 0 0|E 0 0,.12 6,.25 0|R 0 -9 8 0,.25 -19 8 0,.4 -19 8 0,.6 -9 8 0|L 0 9 -7 0,.12 11 -7 9,.25 20 -7 0,.4 20 -7 0,.6 9 -7 0",
            },
        };

        static NjAlt NjAltOf(Player p) => NjAlts.TryGetValue(p.Weapon.Id, out var a) ? a : null;

        /// Its Alt is on: held, or its other stance.
        bool NjAltOn(Player p, NjBody b)
        {
            switch (p.Weapon.Id)
            {
                case WeaponId.FumaShuriken: return p.FumaStance == 1;
                case WeaponId.Nodachi: return p.NodStance == 1;
                case WeaponId.Shuriken: return p.StarStance == 1;
                case WeaponId.TwinTessen: return p.TtCharging;
                case WeaponId.Nunchaku: return p.NunGuard;
                case WeaponId.Ofuda: return b.Charm;
                default: return false;
            }
        }

        /// Where in its Hold it is: a turn of the weight or the star (0 to 4, from ahead to its right), a charge (0 to 1), or time going round.
        float NjAltTime(Player p, float now)
        {
            switch (p.Weapon.Id)
            {
                case WeaponId.FumaShuriken: return Mathf.Repeat((Game.FumaBaseAng(p, p.FumaClock) - p.Aim) / MathX.Tau, 1f) * 4f;
                case WeaponId.TwinTessen: return Mathf.Clamp01(p.TtCharge / Game.TtChargeFull) * (1f - 0.03f * (0.5f + 0.5f * Mathf.Sin(now * 50f)));
                case WeaponId.Nunchaku: return now * 2.6f % 2f;
                case WeaponId.Ofuda: return now % 1.8f;
                default: return now % 4f;
            }
        }

        /// The newest effect of a kind `p` made here (they don't say whose they are: not one made nearer to another with the same weapon).
        Effect NjAltFx(Player p, FxKind kind)
        {
            Effect best = null;
            foreach (var fx in FxOf(kind))
                if (fx.Kind == kind && fx.Pos.CloserThan(p.Pos, 60f) && (best == null || fx.T < best.T) && !NjAltTheirs(p, fx.Pos))
                    best = fx;
            return best;
        }

        bool NjAltTheirs(Player p, V2 at)
        {
            foreach (var o in game.Players.Values)
                if (o.Id != p.Id && o.Weapon.Id == p.Weapon.Id && (o.Pos - at).LengthSq < (p.Pos - at).LengthSq)
                    return true;
            return false;
        }

        /// A teammate is on its Dragon Fang Kunai's mark, and still drawn far from it.
        static bool NjBlinks(Player p) => p.Weapon.Id == WeaponId.DragonFangKunai && p.Pos.CloserThan(p.KunaiMark, 40f) && p.Pos.FartherThan(p.Disp, 40f);

        /// Its Alt has just been pressed, let go or switched back: which move, and how long ago. Null: no.
        KtClip NjAltBegan(Player p, NjBody b, float now, bool fresh, out float age)
        {
            age = 0f;
            var a = NjAltOf(p);
            if (a == null)
                return null;
            bool on = NjAltOn(p, b), was = fresh ? on : b.AltOn;
            b.AltOn = on;
            NjMove move = null;
            Effect fx = null;
            switch (p.Weapon.Id)
            {
                case WeaponId.FumaShuriken: move = on == was ? null : on ? a.Go : a.End; break;
                case WeaponId.Shuriken:
                    var star = SrBegan(p, b, fresh);  // (onto the Great Star, or off it: StarMoves.cs)
                    if (star != null)
                        return star;
                    move = on == was ? null : on ? a.Go : a.End;
                    break;
                case WeaponId.Nodachi:  // (Ebb or Surge when the switch has its move: NjFire; the turn of the blade when it hasn't)
                    fx = NodFxOf(p.Id);
                    move = on == was || fx != null && fx.T < 0.25f && NodachiMotion.IsChange(Mathf.RoundToInt(fx.Radius) % 100) ? null : on ? a.Go : a.End;
                    fx = null;
                    break;
                case WeaponId.BoStaff: meleeNewest.TryGetValue(p.Id, out fx); fx = fx != null && fx.Kind == FxKind.StaffShove ? fx : null; break;
                case WeaponId.SpiritFan: fx = CmFx(FxKind.GreatFan, p, 0); break;
                case WeaponId.TwinTessen: fx = NjAltFx(p, FxKind.TessenGust); break;
                case WeaponId.Nunchaku: fx = NunFxOf(p.Id); fx = fx != null && Mathf.RoundToInt(fx.Radius) % 10 == 5 ? fx : null; break;
                case WeaponId.Ofuda:
                    var gate = ToriiOf(p);  // (SerpentMoves.cs)
                    if (gate != null && gate.Id != b.Gate && gate.Duration - gate.T < 0.25f)
                    {
                        b.Gate = gate.Id; age = gate.Duration - gate.T;
                        return a.Go.Clip;
                    }
                    break;
                case WeaponId.AcupunctureNeedles:
                    if (b.AltThrew && b.Threw > b.Took)
                    {
                        b.Took = b.Threw; b.AltThrew = false;
                        age = now - b.Threw + a.Leaves - NjSnap;
                        return a.Go.Clip;
                    }
                    if (was && !on)
                        move = a.End;
                    break;
                case WeaponId.DragonFangKunai:  // (a jump onto its mark; a mate's place and mark needn't come together)
                    if (!fresh && now - b.MarkAt < 0.3f && p.Pos.CloserThan(b.Mark, 40f) && p.Pos.FartherThan(b.MarkBy, 40f))
                    {
                        move = a.Go; b.MarkAt = -9f;
                    }
                    else if (p.KunaiMarkT > 0f)
                    {
                        b.MarkAt = now; b.Mark = p.KunaiMark;
                    }
                    b.MarkBy = p.Pos;
                    break;
            }
            if (fx != null && fx != b.AltFx && fx.T < 0.25f)
            {
                b.AltFx = fx; b.Step = p.Weapon.Id == WeaponId.Nunchaku ? fx : b.Step;
                move = a.Go; age = fx.T;
            }
            return move?.Clip;
        }

        /// Its rest is what it keeps to while its Alt is on; how far it is in it.
        float NjAltKeep(Player p, NjBody b, float now, float dt, float[] v)
        {
            var a = NjAltOf(p);
            if (a?.Hold == null || PwLone || game == null)
                return 0f;
            b.AltKeep = Mathf.MoveTowards(b.AltKeep, NjAltOn(p, b) ? 1f : 0f, dt / 0.2f);
            float on = KtSoft(b.AltKeep), t = NjAltTime(p, now);
            if (on <= 0f)
                return p.Weapon.Id == WeaponId.Shuriken ? SrKeep(p, b, now, dt, v) : 0f;
            var c = a.Hold.Clip;
            for (int k = 0; k < KtN; k++)
                if (c.T[k] != null)
                    v[k] += (c.At(k, t, v[k]) - v[k]) * on * (k >= KtYaw && k < KtFootR ? 1f - 0.5f * b.Run : 1f);
            return p.Weapon.Id == WeaponId.Shuriken ? Mathf.Max(on, SrKeep(p, b, now, dt, v)) : on;
        }
    }
}
