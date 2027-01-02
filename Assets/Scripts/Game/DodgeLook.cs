using UnityEngine;

namespace Arena
{
    /// The Dodge in the 3D view: each class has a move of its own instead of sliding upright, body and weapon together, whichever way it goes:
    ///   Soldier       rolls low over a shoulder            Engineer      slides in feet first, leaning back
    ///   Ninja         flips over in the air                Knight        drops its shoulder and barges through
    ///   Hemomancer    swoops along flat above the floor    Summoner      bounds over with its knees up
    ///   Arcanist      lies back on the air, carried along by its own force
    ///   Elementalist  by role (DodgeSpell): a Tank surges along low on its feet and rocks back as it digs in, a Healer is lifted over on a gust and set down,
    ///                 a DPS darts low and drawn out like a bolt and snaps upright
    /// Drawing only, and only the figure: where you are, what can hit you and where you aim are as they were (Core/Dodge.cs). It runs on past the
    /// dash (DodgeMove), quick at first. Your own from game.Dodges, a teammate's from a dash that can't be hurt. Phase Shift and Grapple have none.
    /// Reduced effects keeps the upright slide.
    public partial class ArenaApp
    {
        const float DodgeMove = 0.32f;  // s, the whole move (the dash itself is Game.DodgeTime)

        /// TickMoveFeel, once a frame a player: a Dodge just made?
        void SeeDodge(Player p, FeelState s, bool dashStarts)
        {
            if (dashStarts)
                s.DashAt = juiceClock;
            if (p.Stats.Dodge != DodgeKind.Dodge)
                return;
            if (p.Id == game.MyId)
            {
                if (s.Dodges >= 0 && game.Dodges > s.Dodges)
                    StartDodgeMove(s, game.DashDir);
                s.Dodges = game.Dodges;
            }
            else if (NjBlinks(p))
                s.BlinkAt = juiceClock;  // (slid to its Kunai's mark: no Dodge)
            else if (juiceClock - s.BlinkAt > 0.15f && s.Dashing && juiceClock - s.DashAt < 0.1f && juiceClock - s.DodgeAt > 0.4f && p.InvulnT > 0.02f && p.InvulnT <= Game.DodgeInvuln + 0.01f)
                StartDodgeMove(s, s.RawDir.IsZero ? s.Dir : s.RawDir);
        }

        void StartDodgeMove(FeelState s, V2 way)
        {
            s.DodgeAt = juiceClock;
            s.DodgeWay = way.IsZero ? s.Dir : way.Normalized();
        }

        /// How far through its move a player is (0-1); false: not dodging.
        bool DodgeK(Player p, out float k, out V2 way)
        {
            k = 0f;
            way = V2.Zero;
            if (!In3D || FxCalm || p == null || p.Downed || PwLone || !feel.TryGetValue(p.Id, out var s))
                return false;
            k = (juiceClock - s.DodgeAt) / DodgeMove;
            way = s.DodgeWay;
            return k >= 0f && k < 1f;
        }

        /// In quick, held, out slow: how much of a pose shows.
        static float DodgeIn(float k) => k < 0.18f ? Mathf.Sin(k / 0.18f * MathX.Pi * 0.5f) : 0.5f + 0.5f * Mathf.Cos(MathX.Pi * Mathf.Clamp01((k - 0.35f) / 0.65f));

        /// How tucked up it is (0-1), for the figure's own pose (BmHero): knees up, head down.
        float DodgeTuck(Player p)
        {
            if (!DodgeK(p, out float k, out V2 way))
                return 0f;
            return DodgeIn(k) * (p.Kit == Kit.Knight ? 0.55f : p.Kit == Kit.Engineer ? 0.7f * DodgeBack(p, way) : p.Kit == Kit.Soldier ? 1f : p.Kit == Kit.Ninja ? 0.85f : p.Kit == Kit.Summoner ? 0.75f : p.Kit == Kit.Elementalist ? 0.3f : 0f);
        }

        /// How far it goes away from its aim: 0 ahead or to a side, 1 straight back. Backwards you keep facing your aim, and no one goes over onto its back or face.
        static float DodgeBack(Player p, V2 way) => Mathf.Max(0f, -V2.FromAngle(p.Aim).Dot(way));

        /// An Elementalist's or an Arcanist's: nobody spins, so what it holds stays ahead of it. Backwards it tips less, or it looks like it's falling.
        void DodgeSpell(Player p, V2 way, float k, float on, float hop, float side, float u)
        {
            float back = 0.5f - 0.5f * V2.FromAngle(p.Aim).Dot(way), end = k < 0.45f ? 0f : Mathf.Sin(MathX.Pi * (k - 0.45f) / 0.55f);  // (back: 1 straight back; end: as it stops)
            if (p.Kit == Kit.Arcanist)
                LeanAbout(way, (0.3f * back - 1.1f) * on + 0.12f * end, 0.2f * side * on, 1f, 1f, 21f * u, 21f * u + 9f * u * hop);  // (far back: its float leans it forward)
            else if (p.Role == Role.Tank)
                LeanAbout(way, (0.49f - 0.2f * back) * on - 0.28f * end, 0.15f * side * on, 1f - 0.07f * on, 1f + 0.04f * on, 4f * u, 4f * u);
            else if (p.Role == Role.Healer)
                LeanAbout(way, (0.36f - 0.12f * back) * on - 0.24f * end, 0.25f * side * on, 1f + 0.04f * hop, 1f, 21f * u, 21f * u + 15f * u * hop);
            else
                LeanAbout(way, (0.9f - 0.4f * back) * on - 0.2f * end, 0.35f * side * on, 1f + 0.12f * on, 1f - 0.08f * on, 6f * u, 6f * u);
        }

        /// HeroLean: the figure (or its weapon, about the same place) turned for its move. False: not dodging.
        bool DodgeLean(Player p)
        {
            if (!DodgeK(p, out float k, out V2 way))
                return false;
            float on = DodgeIn(k), turn = MathX.Tau * (1f - (1f - k) * (1f - k)), hop = Mathf.Sin(MathX.Pi * Mathf.Min(1f, k * 1.15f)), u = p.Def.BodyR / 18f * MsHeroU, mid = 21f * u;
            float side = V2.FromAngle(p.Aim).Dot(way.Orthogonal()) >= 0f ? 1f : -1f, back = DodgeBack(p, way);
            switch (p.Kit)
            {
                case Kit.Soldier:
                    LeanAbout(way, turn, 0f, 1f - 0.26f * on, 1f, mid, Mathf.Lerp(mid, 13f * u, on));
                    break;
                case Kit.Ninja:
                    if (!NjDodgeLean(p, k, way))  // (NinjaMoves.cs)
                        LeanAbout(way, turn, 0f, 1f - 0.2f * on, 1f, mid, mid + 24f * u * hop);
                    break;
                case Kit.Knight:
                    LeanAbout(way, (0.3f - 0.1f * back) * on, 0.22f * side * on, 1f - 0.08f * on, 1f + 0.05f * on, 6f * u, 6f * u);  // (bent over in DodgeTuck, not here: a long weapon would swing off its aim and into the floor)
                    break;
                case Kit.Engineer:
                    LeanAbout(way, Mathf.Lerp(-1.02f, 0.46f, back) * on, 0f, 1f, 1f, 9f * u, Mathf.Lerp(9f * u, 6.5f * u, on * (1f - back)));  // (back: scooting, low)
                    break;
                case Kit.Hemomancer:
                    LeanAbout(way, Mathf.Lerp(1.22f, 0.38f, back) * on, 0f, 1f + 0.08f * on, 1f, mid, Mathf.Lerp(mid, 17f * u, on * (1f - back)) + 9f * u * hop * back);  // (back: drifting off the floor)
                    break;
                case Kit.Summoner:
                    LeanAbout(way, 0.4f * on, 0f, 1f - 0.08f * on, 1f, mid, mid + 19f * u * hop);
                    break;
                default:
                    DodgeSpell(p, way, k, on, hop, side, u);
                    break;
            }
            return true;
        }

        /// After MsBegin: the figure turned `yaw` about its upright and tipped `pitch` toward `way` about the point `h` up it, which comes to `at` off the floor;
        /// `tall` and `wide`: how squashed.
        void LeanAbout(V2 way, float pitch, float yaw, float tall, float wide, float h, float at)
        {
            float c = Mathf.Cos(pitch), s = Mathf.Sin(pitch);
            V2 ax = V2.FromAngle(yaw) * wide, ay = ax.Orthogonal();
            Vector3 up = new Vector3(way.X * s, way.Y * s, c) * tall;
            M3Lean(Tipped(ax, way, c, s), Tipped(ay, way, c, s), up, new Vector3(0f, 0f, at) - up * h);
        }

        /// A way along the floor, tipped with the figure (the turn's cosine and sine).
        static Vector3 Tipped(V2 v, V2 way, float c, float s)
        {
            float a = v.Dot(way), b = v.Dot(way.Orthogonal());
            V2 flat = way * (a * c) + way.Orthogonal() * b;
            return new Vector3(flat.X, flat.Y, -a * s);
        }
    }
}
