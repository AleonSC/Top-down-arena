using UnityEngine;

namespace Arena
{
    /// How each effect stands in the 3D view (EffectsAir.cs does the standing): a blast domes up over its middle, a swing's rings are hoops at
    /// the height of the blade, a warning is a mark on the floor. One not named here is level at hand height, its rings waves on the floor.
    public partial class ArenaApp
    {
        static readonly EfShape EfPlain = new EfShape { Z = EfHand };
        static EfShape[] efShapes;

        static EfShape EfShapeOf(FxKind k)
        {
            if (efShapes == null)
            {
                var s = new EfShape[System.Enum.GetValues(typeof(FxKind)).Length];
                for (int i = 0; i < s.Length; i++)
                    s[i] = EfPlain;
                foreach (var f in new[] { FxKind.Target, FxKind.RedWarn, FxKind.SquadWarn, FxKind.PitFall, FxKind.PhaseRune, FxKind.OrbitalLaser })
                    s[(int)f] = new EfShape { Floor = true };
                efShapes = s;
            }
            return efShapes[(int)k];
        }

        /// A particle is drawn next: in the 3D view one that came off a body or a blast flies up and falls (a gun's: PvStandPart, GunMuzzle.cs).
        /// Same for the same particle all its life (its own numbers seed it), so its glow follows it.
        float EfPartZ(ref Part p)
        {
            float u = 1f - p.Life / Mathf.Max(0.001f, p.Max), seed = p.Max * 37.7f + p.A0 * 3.1f;
            seed -= Mathf.Floor(seed);
            switch (p.Kind)
            {
                case PShard: case PTumble: case PFrag:
                    return 2f + EfArcUp(u, 12f, 10f + 26f * seed);
                case PDust:
                    return 7f + p.Size * 0.5f + 16f * u;
                case PRing: case PFlash: case PKillPop:
                    return EfHand;
                case PFade: case PSplash:
                    return PvShotLift;
                case PPool:
                    return 0f;
            }
            return 3f + EfArcUp(u, 13f, 8f + 22f * seed);
        }
    }
}
