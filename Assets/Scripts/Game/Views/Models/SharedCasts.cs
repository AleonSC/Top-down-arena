using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// Body moves for the abilities any class can hold (boss loot, shared picks) and for the Arcanist's and the Engineer's own, in the 3D view
    /// (Docs/SharedCasts3D.md): a short move laid over whatever pose the class has, begun by the ability's callout. The torso turns round the hips and takes
    /// the weapon with it, the free left hand makes the gesture, the feet step while it stands still. The Soldier plays the same table through its own
    /// engine (SoldierCasts.cs); the Summoner has a move of its own for these (SmAnyCast).
    public partial class ArenaApp
    {
        /// A move a line, in KtClip's letters (KatanaMoves.cs): `l` where the left hand goes (ahead, to the right, up) and `g` how far it has let go; the
        /// rest is added to the pose: `w` turned, left shoulder first (degrees), `n` leaning in, `s` to its right, `c` down, `u` up, `R`, `L` the feet.
        static readonly Dictionary<AbilityId, string> CgMoves = new Dictionary<AbilityId, string>
        {
            // --- Anyone's
            // wound right back, and let go across the body
            [AbilityId.ScytheThrow] = "l 0 9 -10 28,.13 -2 -15 36,.27 21 2 31,.45 19 3 29|g 0 0,.08 1,.45 1,.68 0|w 0 0,.13 -36,.27 40,.45 30,.68 0|n 0 0,.13 -8,.27 18,.45 12,.68 0|c 0 0,.13 4,.27 6,.68 0|L 0 0 0,.13 0 0 4,.24 7 0 0,.45 7 0 0,.68 0 0",
            // a hand to the storm, and it's brought down
            [AbilityId.RodCage] = "l 0 10 -10 30,.15 4 -9 55,.25 5 -9 55,.4 19 -9 14,.54 18 -9 16|g 0 0,.09 1,.54 1,.76 0|n 0 0,.14 -15,.24 -16,.36 28,.54 22,.76 0|c 0 0,.14 -1,.36 10,.54 8,.76 0|w 0 0,.14 12,.36 24,.54 18,.76 0|u .1 0,.2 2,.3 0",
            // clenched, then flung wide
            [AbilityId.Overdrive] = "l 0 11 -9 28,.12 11 -3 29,.28 0 -23 35,.5 1 -22 33|g 0 0,.07 1,.5 1,.7 0|n 0 0,.12 22,.28 -16,.5 -12,.7 0|c 0 0,.12 10,.28 -1,.5 0|w 0 0,.12 -14,.28 14,.7 0|u .14 0,.28 3,.42 0",
            // sunk low, and up
            [AbilityId.RoyalDive] = "l 0 10 -10 28,.12 4 -16 18,.26 8 -11 55,.42 8 -11 54|g 0 0,.08 1,.42 1,.64 0|n 0 0,.12 28,.26 -10,.42 -8,.64 0|c 0 0,.12 12,.24 -1,.42 0|u .12 0,.28 8,.44 6,.58 0",
            // gathered at the belt, thrown up and out
            [AbilityId.Starburst] = "l 0 10 -9 26,.13 13 0 19,.28 6 -17 53,.5 5 -18 50|g 0 0,.08 1,.5 1,.72 0|w 0 0,.13 -30,.28 34,.5 24,.72 0|n 0 0,.13 22,.28 -14,.5 -10,.72 0|c 0 0,.13 9,.28 0|u .16 0,.28 4,.42 0",
            // ducked out of one place, and up in the next
            [AbilityId.Blink] = "l 0 10 -9 28,.06 13 -2 25,.2 2 -18 30,.4 9 -11 28|g 0 0,.05 1,.24 1,.4 0|c 0 6,.05 11,.18 -1,.4 0|n 0 14,.05 26,.18 -10,.4 0|w 0 0,.05 -26,.18 14,.4 0|u .06 0,.18 3,.3 0",
            // the sun taken in the fist and put out
            [AbilityId.Totality] = "l 0 10 -9 30,.18 4 -7 57,.42 7 -6 56,.56 12 -4 38,.72 12 -4 36|g 0 0,.12 1,.72 1,.95 0|n 0 0,.18 -18,.42 -18,.56 16,.72 12,.95 0|c 0 0,.18 -1,.42 0,.56 7,.72 6,.95 0|w 0 0,.18 16,.56 4,.95 0",
            // a stamp
            [AbilityId.Shockwave] = "l 0 9 -10 28,.12 2 -17 42,.22 9 -19 19,.38 9 -18 21|g 0 0,.08 1,.38 1,.58 0|L 0 0 0,.12 5 0 11,.21 6 0 0,.38 6 0 0,.58 0 0|n 0 0,.12 -12,.22 24,.38 18,.58 0|c 0 0,.12 -1,.22 11,.38 9,.58 0|w 0 0,.12 -12,.22 14,.58 0",
            // drawn, fired, kicked up
            [AbilityId.StunGun] = "l 0 6 -11 18,.09 25 -5 34,.15 26 -5 34,.2 21 -7 41,.4 24 -6 36|g 0 0,.06 1,.4 1,.58 0|w 0 0,.09 32,.15 34,.2 24,.4 28,.58 0|n 0 0,.09 8,.2 -6,.4 4,.58 0|c 0 0,.09 3,.58 0",
            // heels together, two fingers to the brow
            [AbilityId.Salute] = "l 0 10 -9 30,.12 9 -7 45,.42 9 -7 45,.52 18 -14 40,.62 17 -14 36|g 0 0,.08 1,.6 1,.8 0|n 0 0,.12 -9,.42 -9,.52 8,.8 0|w 0 0,.12 10,.42 10,.52 18,.8 0|u 0 0,.12 1.5,.42 1.5,.6 0",
            // set down on the floor in front, and patted
            [AbilityId.Turret] = "l 0 11 -9 26,.16 20 -5 9,.3 20 -5 10,.38 19 -5 17,.46 20 -5 13,.56 18 -6 18|g 0 0,.1 1,.56 1,.78 0|c 0 0,.16 13,.46 12,.78 0|n 0 0,.16 36,.46 32,.78 0|w 0 0,.16 18,.46 16,.78 0|L 0 0 0,.12 7 0 3,.18 9 0 0,.5 9 0 0,.76 0 0",
            // hauled up out of the ground, and shut
            [AbilityId.BonePrison] = "l 0 11 -9 26,.12 19 -9 10,.3 18 -7 45,.38 15 -5 40,.54 15 -5 39|g 0 0,.08 1,.54 1,.76 0|n 0 0,.12 32,.3 -12,.38 4,.54 2,.76 0|c 0 0,.12 11,.3 0,.38 4,.54 3,.76 0|w 0 0,.12 22,.3 30,.38 14,.76 0",
            // reared back, and bitten shut
            [AbilityId.Swallow] = "l 0 10 -10 28,.15 5 -21 45,.27 22 -3 28,.44 19 -3 27|g 0 0,.09 1,.44 1,.66 0|n 0 0,.15 -20,.27 34,.44 24,.66 0|c 0 0,.15 -1,.27 9,.44 7,.66 0|L 0 0 0,.15 -3 0 4,.26 9 0 0,.44 9 0 0,.64 0 0",
            // pointed out of the sky, down to where it lands
            [AbilityId.MeteorCall] = "l 0 10 -9 30,.16 1 -8 57,.28 2 -8 57,.42 24 -9 21,.6 23 -9 22|g 0 0,.1 1,.6 1,.84 0|n 0 0,.16 -20,.28 -20,.42 26,.6 20,.84 0|c 0 0,.28 -1,.42 9,.6 7,.84 0|w 0 0,.16 -8,.28 -8,.42 32,.6 26,.84 0",

            // --- The Arcanist's: written on the air
            // a ring drawn in front of it, and pushed out
            [AbilityId.GrandSigil] = "l 0 14 -8 34,.09 17 -8 50,.18 18 3 43,.27 19 1 28,.36 17 -13 30,.45 13 -10 44,.56 26 -6 37,.7 25 -6 36|g 0 0,.07 1,.7 1,.92 0|w 0 0,.09 6,.2 -12,.36 14,.45 -6,.56 32,.7 26,.92 0|n 0 0,.09 -8,.27 8,.45 -8,.56 18,.7 14,.92 0|c .45 0,.56 5,.92 0",
            // reached for, closed on, dragged in
            [AbilityId.KineticGrasp] = "l 0 12 -9 30,.1 26 -4 35,.2 26 -4 34,.32 7 -11 31,.48 8 -11 30|g 0 0,.07 1,.48 1,.68 0|w 0 0,.1 34,.2 34,.32 -20,.48 -14,.68 0|n 0 0,.1 18,.2 18,.32 -12,.48 -8,.68 0|c 0 0,.1 3,.32 6,.68 0",
            // everything this side of the hand is mine
            [AbilityId.MyDomain] = "l 0 11 -8 28,.13 12 6 27,.34 6 -24 37,.56 5 -24 38|g 0 0,.08 1,.56 1,.8 0|w 0 0,.13 -26,.34 30,.56 26,.8 0|n 0 0,.13 14,.34 -12,.56 -12,.8 0|c 0 0,.13 7,.34 -1,.8 0|u .16 0,.34 4,.56 3,.76 0",
            // a shoulder first, and through
            [AbilityId.PhaseStep] = "l 0 10 -9 28,.07 12 1 30,.2 -5 -17 27,.36 8 -11 28|g 0 0,.05 1,.24 1,.4 0|w 0 14,.07 38,.2 -16,.4 0|n 0 10,.07 26,.2 6,.4 0|s 0 0,.07 12,.2 -6,.4 0|c 0 4,.07 9,.2 1,.4 0",
            // three runes set in the air, one, two, three
            [AbilityId.RunicArray] = "l 0 13 -9 32,.09 22 -14 40,.15 17 -10 41,.23 24 -5 48,.29 19 -2 45,.37 22 5 39,.5 20 4 37|g 0 0,.07 1,.5 1,.72 0|w 0 0,.09 30,.23 18,.37 -14,.5 -10,.72 0|n 0 0,.09 10,.15 2,.23 10,.29 2,.37 12,.72 0",
            // pressed into the floor
            [AbilityId.SanctumSigil] = "l 0 11 -9 32,.12 9 -8 48,.27 16 -7 11,.5 16 -7 12|g 0 0,.08 1,.5 1,.74 0|n 0 0,.12 -10,.27 32,.5 28,.74 0|c 0 0,.12 -1,.27 12,.5 11,.74 0|w 0 0,.27 16,.5 14,.74 0",
            // thrown like a line, and made fast
            [AbilityId.ArcaneTether] = "l 0 10 -10 30,.11 -3 -17 44,.22 26 -3 32,.34 20 -7 27,.5 19 -7 27|g 0 0,.07 1,.5 1,.7 0|w 0 0,.11 -30,.22 36,.34 18,.5 14,.7 0|n 0 0,.11 -10,.22 18,.34 2,.7 0|c 0 0,.22 3,.34 5,.7 0",
            // struck through, and crushed
            [AbilityId.SigilOfRuin] = "l 0 12 -9 32,.1 18 -14 49,.21 21 4 29,.33 21 -3 40,.42 15 -5 27,.58 15 -5 27|g 0 0,.07 1,.58 1,.8 0|w 0 0,.1 28,.21 -20,.33 20,.42 8,.8 0|n 0 0,.1 -10,.21 16,.33 0,.42 22,.58 18,.8 0|c 0 0,.33 0,.42 8,.58 7,.8 0",
            // lifted, held, and shut like a fist
            [AbilityId.TelekineticCrush] = "l 0 12 -9 28,.14 21 -9 49,.3 21 -9 50,.4 17 -5 33,.56 17 -5 33|g 0 0,.08 1,.56 1,.78 0|n 0 0,.14 -12,.3 -14,.4 20,.56 14,.78 0|c 0 4,.14 -1,.3 -1,.4 8,.56 6,.78 0|w 0 0,.14 16,.3 18,.4 6,.78 0|u .06 0,.2 2,.36 0",

            // --- The Engineer's: set down, bolted, switched on
            // dug in behind the forearm
            [AbilityId.Bastion] = "l 0 11 -9 28,.12 5 -14 44,.24 19 -3 33,.5 18 -3 32|g 0 0,.08 1,.5 1,.74 0|w 0 0,.12 -14,.24 34,.5 30,.74 0|n 0 0,.12 -8,.24 14,.5 12,.74 0|c 0 0,.12 -1,.24 10,.5 9,.74 0|L 0 0 0,.12 4 0 7,.22 8 0 0,.5 8 0 0,.72 0 0",
            // driven in, and pulled on
            [AbilityId.DragPylon] = "l 0 10 -9 30,.11 8 -10 47,.22 19 -6 12,.32 19 -6 13,.46 6 -11 26,.58 7 -11 26|g 0 0,.08 1,.58 1,.78 0|n 0 0,.11 -10,.22 34,.32 32,.46 -10,.58 -6,.78 0|c 0 0,.22 12,.32 11,.46 5,.78 0|w 0 0,.22 20,.32 20,.46 -16,.78 0",
            // set down with care, and a palm on top
            [AbilityId.MedPylon] = "l 0 11 -9 28,.17 19 -5 10,.3 19 -5 11,.42 18 -5 24,.6 18 -5 23|g 0 0,.1 1,.6 1,.82 0|c 0 0,.17 13,.3 12,.42 7,.6 6,.82 0|n 0 0,.17 34,.3 32,.42 20,.6 18,.82 0|w 0 0,.17 16,.6 14,.82 0",
            // a key on the wrist, and the roof comes over
            [AbilityId.SafeRoom] = "l 0 11 -8 28,.1 13 4 29,.17 14 5 26,.24 13 4 29,.42 4 -12 56,.6 4 -13 55|g 0 0,.07 1,.6 1,.84 0|n 0 0,.1 14,.24 14,.42 -14,.6 -12,.84 0|w 0 0,.1 16,.24 16,.42 0|c 0 0,.1 3,.24 5,.42 -1,.84 0",
            // the door kicked in
            [AbilityId.Breach] = "R 0 0 0,.11 2 -1 12,.21 20 -4 15,.27 19 -4 14,.4 6 0 4,.5 3 0 0,.68 0 0|l 0 9 -10 28,.12 14 -8 32,.21 -2 -18 34,.4 8 -13 29|g 0 0,.08 1,.4 1,.66 0|n 0 0,.11 8,.21 -20,.27 -18,.42 14,.66 0|w 0 0,.11 14,.21 -24,.27 -20,.42 0|c 0 0,.11 3,.21 1,.42 6,.66 0",
            // drawn out flat across the front
            [AbilityId.VectorWall] = "l 0 11 -8 28,.12 17 9 31,.32 14 -21 33,.5 13 -21 32|g 0 0,.08 1,.5 1,.72 0|w 0 0,.12 -28,.32 32,.5 26,.72 0|n 0 0,.12 10,.32 4,.72 0|c 0 0,.12 5,.32 3,.72 0",
        };

        static readonly Dictionary<AbilityId, KtClip> cgClips = new Dictionary<AbilityId, KtClip>();

        static KtClip CgClipOf(AbilityId id)
        {
            if (!cgClips.TryGetValue(id, out var c))
                cgClips[id] = c = CgMoves.TryGetValue(id, out string s) ? new KtClip(s) : null;
            return c;
        }

        /// A player's gesture: what it plays, and its channels this frame.
        sealed class CgBody
        {
            public Effect Cast;
            public KtClip Clip;
            public float At = -9f, Clock = -9f;
            public bool On;
            public readonly float[] Now = new float[KtN], From = new float[KtN];
        }
        readonly Dictionary<int, CgBody> cgBodies = new Dictionary<int, CgBody>();

        const float CgIn = 0.07f;  // s: out of a gesture cut short, into the next

        /// Both hands hold something of their own: the left one keeps it, and only the body moves.
        static bool CgFull(Player p)
        {
            switch (p.Weapon.Id)
            {
                case WeaponId.ArcKnuckles: case WeaponId.DragonFangKunai: case WeaponId.TwinBlades: case WeaponId.TwinPistols:
                    return true;
            }
            return false;
        }

        /// `p`'s gesture now; null: none.
        CgBody CgOf(Player p)
        {
            if (p == null || p.Weapon == null || p.Kit == Kit.Soldier || p.Kit == Kit.Summoner || p.Downed || PwLone || game == null || drawingStatue)
                return null;
            if (!cgBodies.TryGetValue(p.Id, out var b))
                cgBodies[p.Id] = b = new CgBody();
            float now = KtClock;
            if (b.Clock == now)
                return b.On ? b : null;
            b.Clock = now;
            var cast = CalloutOf(p);
            if (cast != null && cast != b.Cast)
            {
                b.Cast = cast;
                var clip = cast.T > 0.15f ? null : CgClipOf((AbilityId)(int)cast.Pos2.Y);
                if (clip != null)
                {
                    System.Array.Copy(b.Now, b.From, KtN);
                    b.Clip = clip; b.At = now - cast.T;
                }
            }
            float t = now - b.At;
            b.On = b.Clip != null && t >= 0f && t < b.Clip.End;
            if (!b.On && CshBody(p, b.Now))  // behind its parry shield (ParryShields.cs)
            {
                b.On = true;
                return b;
            }
            if (!b.On)
            {
                System.Array.Clear(b.Now, 0, KtN);
                return null;
            }
            CshLetGo(p);  // (a gesture comes before the pose behind its shield)
            float into = GlSmooth(Mathf.Clamp01(t / CgIn));
            for (int k = 0; k < KtN; k++)
            {
                float to = b.Clip.At(k, t, 0f);
                b.Now[k] = k >= KtLeft && k < KtLeft + 3 && b.From[KtGrip] <= 0.01f ? to : Mathf.Lerp(b.From[k], to, into);  // (a hand that hadn't let go starts where the move does)
            }
            return b;
        }

        /// The torso's frame under the gesture, round the hips.
        static BmBone CgRoot(CgBody b) => BmBone.Root.Turn(new Vector3(0f, 0f, 17.5f), b.Now[KtLean] * Mathf.Deg2Rad, b.Now[KtTwist] * Mathf.Deg2Rad, b.Now[KtSide] * Mathf.Deg2Rad,
            new Vector3(0f, 0f, b.Now[KtUp] - b.Now[KtCrouch]));

        /// A hand or a piece of the weapon goes with the body; the left hand to its gesture.
        static Vector3 CgHand(Player p, CgBody b, in BmBone root, Vector3 at, bool left)
        {
            at = root.At(at);
            return left && !CgFull(p) ? Vector3.Lerp(at, new Vector3(b.Now[KtLeft], b.Now[KtLeft + 1], b.Now[KtLeft + 2]), b.Now[KtGrip]) : at;
        }

        /// PvFigureArms: the hands it has when its weapon's look doesn't place them (WpFlush does those), so what's drawn in them goes along.
        void CgHands(Player p)
        {
            var b = CgOf(p);
            if (b == null)
                return;
            var root = CgRoot(b);
            figR = CgHand(p, b, root, figR, false); figL = CgHand(p, b, root, figL, true);
            heroRodR = root.Way(heroRodR); heroRodL = Vector3.Lerp(root.Way(heroRodL), Vector3.right, b.Now[KtGrip]).normalized;
        }

        /// The same move for the Soldier's own engine (SdMoveOf), its gun hanging in the right hand meanwhile.
        static readonly Dictionary<AbilityId, SdMove> cgSoldier = new Dictionary<AbilityId, SdMove>();
        static SdMove CgSoldier(AbilityId id)
        {
            if (cgSoldier.TryGetValue(id, out var m))
                return m;
            var c = CgClipOf(id);
            if (c != null)
            {
                var keys = new List<SdKey>();
                int n = Mathf.CeilToInt(c.End / 0.04f);
                for (int i = 0; i <= n; i++)
                {
                    float t = c.End * i / n;
                    var hand = Vector3.Lerp(new Vector3(12f, -6f, 24f), new Vector3(c.At(KtLeft, t, 12f), c.At(KtLeft + 1, t, -6f), c.At(KtLeft + 2, t, 24f)), c.At(KtGrip, t, 0f));
                    keys.Add(Sk(t, c.At(KtTwist, t, 0f) * Mathf.Deg2Rad, c.At(KtLean, t, 0f) * Mathf.Deg2Rad, c.At(KtCrouch, t, 0f) - c.At(KtUp, t, 0f), 0f, hand.x, hand.y, hand.z, -1f, 0f));
                }
                m = new SdMove { Keys = keys.ToArray() };
            }
            return cgSoldier[id] = m;
        }
    }
}
