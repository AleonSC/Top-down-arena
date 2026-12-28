using UnityEngine;

namespace Arena
{
    /// A Ninja with the Katana as it casts, in the 3D view (Docs/NinjaMoves3D.md): the same moves as with any other weapon (NjCasts, NjUlts, NjKeeps, NjPress), laid
    /// over the sword's own pose as a Knight's casts are (KnightCasts.cs). The sword waits in its scabbard while the hands are at it; a swing begun meanwhile takes
    /// it, and half of the body, back.
    public partial class ArenaApp
    {
        const float NjSheathe = 0.06f;  // s: the sword into the scabbard, or out again

        bool NjKatana(Player p) => In3D && fxOn && HeroBlender && p != null && p.Weapon != null && p.Kit == Kit.Ninja && p.Weapon.Id == WeaponId.Katana && !p.Downed;

        /// The body that does its casts, whatever it holds; null: none.
        NjBody NjCaster(Player p) => NjOn(p) ? NjOf(p)
            : NjKatana(p) && KtOf(p) != null && njBodies.TryGetValue(unchecked(p.Id + pwSalt), out var b) && b.Weapon == WeaponId.Katana ? b : null;

        /// KtTickAll, KtOf (`old`: only if it is an earlier moment's): last frame's cast taken off the sword's pose again.
        void NjOff(Player p, bool old = false)
        {
            if (p == null || p.Kit != Kit.Ninja || !njBodies.TryGetValue(unchecked(p.Id + pwSalt), out var b) || b.On == null || old && b.Clock == KtClock)
                return;
            for (int i = 0; i < KtN; i++)
                b.On.Now[i] -= b.On.Over[i];
            System.Array.Clear(b.On.Over, 0, KtN);
            b.On.Off = b.On.Stand = b.On.Knees = 0f;
            b.On = null;
        }

        /// KtOf: what it casts laid over its pose this frame, once. (Nothing for a lone figure in a menu.)
        KtBody NjLay(Player p, KtBody k)
        {
            if (k == null || PwLone || game == null || !NjKatana(p))
                return k;
            var b = NjBodyFor(p);
            if (b.On == k)
                return k;
            float now = KtClock, dt = now - b.Clock;
            bool fresh = dt > 0.2f || dt < 0f;
            float[] v = b.Rest, n = b.K.Now, over = k.Over;
            System.Array.Copy(k.Now, v, KtN);  // (what it goes on from, and back to)
            v[KtGrip] = v[KtCut] = 0f;  // (a Ninja's own way with these two: a hand sign, the weapon away)
            if (fresh)
            {
                b.Kind = 0; b.At = b.Set = now - 9f; b.Swing = 0f;
                System.Array.Copy(v, n, KtN);
            }
            b.Clock = b.K.Clock = now;
            var w = WalkOf(p);
            b.Run += ((w == null ? 0f : Mathf.Clamp01(w.Pace * HeroUnit(p) / FeelWalkRef)) - b.Run) * (fresh ? 1f : 1f - Mathf.Exp(-dt * 14f));
            float keep = NjKeep(p, b, now, fresh ? 1f : dt, v);  // (an ultimate it is in)
            System.Array.Copy(n, b.Was, KtN);
            var clip = NjCast(p, b, out float age) ?? NjPressed(p, b, out age);
            if (clip != null)
            {
                NjFrom(b);
                b.Kind = 2; b.Clip = clip; b.Into = 0.035f; b.At = now - age; b.Set = now - Mathf.Min(dt, 0.017f);
            }
            float act = 1f - NjActed(b, now, v, n), how = Mathf.Max(act, keep);
            NjInto(b, now, n);

            bool swings = k.Stepped && now - k.At < KtClipOf(1 + k.Step).End && (b.Kind != 2 || act <= 0f || k.At > b.At);  // (one it cast out of gives way)
            b.Swing = Mathf.MoveTowards(b.Swing, swings && how > 0f ? 1f : 0f, Mathf.Clamp(dt, 0f, 0.1f) / 0.08f);
            b.HandR = Mathf.MoveTowards(b.HandR, how, Mathf.Clamp(dt, 0f, 0.1f) / NjSheathe);
            float all = 1f - Mathf.Clamp01(DodgeTuck(p) * 4f), free = all * (1f - b.Swing), body = all * (1f - 0.5f * b.Swing);
            for (int i = 0; i < KtCut; i++)
            {
                float by = n[i] - k.Now[i];
                if (i == KtYaw || i == KtPitch || i == KtRoll)
                    by -= 360f * Mathf.Round(by / 360f);
                over[i] = by * (i < KtYaw || i >= KtFootR ? free : body);
            }
            k.Off = free * b.HandR;
            over[KtGrip] = -k.Now[KtGrip] * k.Off;  // (both hands leave the sword)
            for (int i = 0; i < KtCut; i++)
                k.Now[i] += over[i];
            k.Stand = free * Mathf.Max(keep, b.Kind == 2 && b.Clip.T[KtFootR] != null ? act : 0f);
            k.Knees = free * b.K.Knees;
            b.On = k;
            return k;
        }

        /// What hung at its belt as it stood on guard, where the hips have it now.
        static BmBone KtBelt(float[] v)
        {
            var g = KtClipOf(0);
            BmBone was = KtHipsAt(g.At(KtLean, 0f, 0f), g.At(KtTwist, 0f, 0f), g.At(KtSide, 0f, 0f), g.At(KtCrouch, 0f, 0f)), now = KtHipsAt(v[KtLean], v[KtTwist], v[KtSide], v[KtCrouch]);
            Vector3 X = new Vector3(was.X.x, was.Y.x, was.Z.x), Y = new Vector3(was.X.y, was.Y.y, was.Z.y), Z = new Vector3(was.X.z, was.Y.z, was.Z.z), o = was.O;  // (turned back)
            return new BmBone { O = now.At(-(X * o.x + Y * o.y + Z * o.z)), X = now.Way(X), Y = now.Way(Y), Z = now.Way(Z) };
        }

        /// The figure's hips in a pose (as in BmHero).
        static BmBone KtHipsAt(float lean, float twist, float side, float crouch) =>
            BmBone.Root.Turn(new Vector3(0f, 0f, 17.5f), 0.5f * lean * Mathf.Deg2Rad, 0.7f * twist * Mathf.Deg2Rad, -side * Mathf.Deg2Rad, new Vector3(0f, 0f, -crouch));
    }
}
