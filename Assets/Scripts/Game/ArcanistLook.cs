using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Arcanist's looks (Core/Arcanist.cs): violet telekinesis and gold runes. Over the model: the Kinetic Field's faint ring,
    /// Shard Guard, Kinetic Grasp's knot and Runic Array's rift (KitLook.Body; the lock ring at your cursor, DrawArrayLock); its spectral blades (KitLook.Shot);
    /// the Orbit Shards and Dancing Blades (DrawMinion); the Grand Sigil, Sanctum Sigil and Telekinetic Crush's grip (DrawZone); the held
    /// stylus and casting glyphs (WeaponLook.Held, WeaponLooks.cs). Preview: `ARCANIST=tank|healer|dps shot.sh x hud` (Tools/Preview/ShotArcanist.cs).
    public partial class ArenaApp
    {
        public static readonly Rgba ArcViolet = new Rgba(0.72f, 0.55f, 1f), ArcGold = new Rgba(1f, 0.85f, 0.45f), ArcInk = new Rgba(0.16f, 0.12f, 0.32f);
        static readonly Rgba ArcPale = new Rgba(0.93f, 0.9f, 1f);
        static readonly Rgba ArcanistLookViolet = new Rgba(0.72f, 0.55f, 1f);  // (the model's eyes and hem studs: CharacterModels.cs)

        /// A small gold rune drifting round the Arcanist's head (the model's motes, CharacterModels.cs ModelHead).
        void DrawRuneMote(V2 at, float t) => DrawRune(at, 2.6f, t * 2f, Mc(ArcGold.WithAlpha(0.85f)));

        /// A small rune: a diamond with a cross through it, turned by `rot`.
        void DrawRune(V2 at, float r, float rot, Rgba c)
        {
            Polygon(at, r, 4, rot, c.WithAlpha(c.A * 0.25f));
            for (int k = 0; k < 4; k++)
                Line(at + V2.FromAngle(rot + MathX.Tau * k / 4f) * r, at + V2.FromAngle(rot + MathX.Tau * (k + 1) / 4f) * r, 1.4f, c);
            Line(at + V2.FromAngle(rot) * r * 0.55f, at - V2.FromAngle(rot) * r * 0.55f, 1.2f, c);
        }

        // --- KitLook.Body ---------------------------------------------------------------------

        void DrawArcanistBody(Player p, float r, float t, Rgba col)
        {
            // Kinetic Field: a faint dashed ring where enemy shots slow down.
            for (int k = 0; k < 16; k++)
            {
                float a = t * 0.4f + MathX.Tau * k / 16f;
                Arc(p.Disp, Game.FieldRadius, 1.2f, ArcViolet.WithAlpha(0.12f * col.A), 4, a, MathX.Tau / 32f);
            }
            DrawShardGuard(p, t);
            DrawPrismLance(p);
            DrawGlyphPips(p, col.A);  // the Glyph Stylus's two sets (GlyphStylusLook.cs)
            if (p.KgHeld.Count > 0 && game != null)
                DrawGraspKnot(p, r, t);  // Kinetic Grasp's knot
            if (p.CrushOn || p.CrushMeter < 0.995f)  // Telekinetic Crush's force meter, round your feet (TelekineticCrush.cs)
            {
                bool low = p.CrushMeter < Game.CrushMinOn;
                Rgba mc = p.CrushOn ? (low ? ArcViolet.Mix(CrushRed, 0.65f) : ArcViolet) : low ? CrushRed : ArcGold;
                Arc(p.Disp, r + 9f, 2.5f, mc.WithAlpha(0.15f * col.A), 32);
                Arc(p.Disp, r + 9f, 2.5f, mc.WithAlpha(0.9f * col.A), 32, -MathX.Pi / 2f, MathX.Tau * Mathf.Clamp01(p.CrushMeter));
            }
            if (p.ArrayT > 0f)  // Runic Array: the rift behind you
                DrawArrayRift(p, t);
            else
                arraySeen.Remove(p.Id);  // (the next one opens from shut)
        }

        // --- Runic Array -------------------------------------------------------------------

        readonly System.Collections.Generic.Dictionary<int, float> arraySeen = new System.Collections.Generic.Dictionary<int, float>();  // when this client first saw each player's rift

        public static float ArrayOpenPreview = -1f;  // Tools/Preview: how open the rift is (-1: timed as in the game)

        static float ArrayEase(float x) { x = Mathf.Clamp01(x); return 1f - (1f - x) * (1f - x) * (1f - x); }

        /// How open a player's rift is: eases open over Game.ArrayOpen from when this client first sees it, shuts over its last 0.4 s.
        float ArrayOpenness(Player p, float t)
        {
            if (ArrayOpenPreview >= 0f)
                return ArrayOpenPreview * Mathf.Clamp01(p.ArrayT / 0.4f);
            float seen;
            if (!arraySeen.TryGetValue(p.Id, out seen) || seen > t)
                arraySeen[p.Id] = seen = t;
            return ArrayEase((t - seen) / Game.ArrayOpen) * Mathf.Clamp01(p.ArrayT / 0.4f);
        }

        /// Runic Array's rift: an upright tear behind you, dark inside with light rippling up it, a gold rim and eight runes round it,
        /// a faint thread back to you.
        void DrawArrayRift(Player p, float t)
        {
            float open = ArrayOpenness(p, t), tall = ArrayEase(open * 1.5f);
            if (open <= 0.01f)
                return;
            V2 c = Game.ArrayRift(p.Disp, p.Aim);
            float rx = 15f * open, ry = Game.ArrayRiftH * tall;
            const int segs = 28;
            System.Func<int, float, float, V2> at = (i, sx, sy) =>
            {
                float a = MathX.Tau * i / segs, pinch = 1f - 0.35f * Mathf.Abs(Mathf.Cos(a));
                return c + new V2(Mathf.Sin(a) * sx * pinch, -Mathf.Cos(a) * sy);
            };
            SetColor(ArcViolet.WithAlpha(0.10f * open));
            for (int i = 0; i < segs; i++)
                Tri(c, at(i, rx + 14f, ry + 14f), at(i + 1, rx + 14f, ry + 14f));
            SetColor(ArcInk.WithAlpha(0.95f * open));
            for (int i = 0; i < segs; i++)
                Tri(c, at(i, rx, ry), at(i + 1, rx, ry));
            for (int k = 0; k < 4; k++)  // light rippling up the middle
            {
                float y = ((t * 0.8f + k * 0.25f) % 1f) * 2f - 1f;
                Line(c + new V2(-rx * 0.5f, y * ry * 0.8f), c + new V2(rx * 0.5f, y * ry * 0.8f - 4f), 1.2f, ArcViolet.WithAlpha(0.6f * open));
            }
            for (int i = 0; i < segs; i++)
                Line(at(i, rx, ry), at(i + 1, rx, ry), 2.2f, ArcGold.WithAlpha(0.95f * open));
            for (int k = 0; k < 8; k++)
                DrawRune(at(k * segs / 8 + 1, rx + 11f, ry + 9f), 3.8f, t * 1.4f + k, ArcPale.WithAlpha(0.95f * open));
            Line(p.Disp, c + new V2(0f, ry), 1f, ArcViolet.WithAlpha(0.35f * open));  // tethered to you
        }

        /// Your own Runic Array: a slow gold rune ring at the cursor (Game.ArrayLock: the blades go for enemies inside it) and a lock
        /// bracket on each of them.
        void DrawArrayLock(Player p, V2 cursor, float t)
        {
            float open = ArrayOpenness(p, t);
            if (open <= 0.01f || game == null)
                return;
            float R = Game.ArrayLock;
            Circle(cursor, R, ArcViolet.WithAlpha(0.05f * open), 48);
            for (int k = 0; k < 24; k++)
                Arc(cursor, R, 1.4f, ArcGold.WithAlpha(0.45f * open), 3, t * 0.3f + MathX.Tau * k / 24f, MathX.Tau / 60f);
            IndWall(cursor, R, 12f, ArcViolet.WithAlpha(0.3f * open));
            for (int k = 0; k < 4; k++)
                if (Ef3D)
                    IndGem(cursor + V2.FromAngle(-t * 0.5f + MathX.Tau * k / 4f) * R, 4.5f, ArcGold.WithAlpha(0.85f * open));
                else
                    DrawRune(cursor + V2.FromAngle(-t * 0.5f + MathX.Tau * k / 4f) * R, 4.5f, t, ArcGold.WithAlpha(0.8f * open));
            foreach (var e in game.Enemies.Values)
            {
                if (e.Hp <= 0f || game.IsSpawning(e) || !e.Disp.CloserThan(cursor, R + e.Radius))
                    continue;
                float r = e.Radius + 9f;
                if (Ef3D)
                    IndHold(e.Disp, r, 2f, ArcGold.WithAlpha(0.85f * open), 6, t * 1.5f - 0.3f, 4, 0.6f);
                else
                    for (int k = 0; k < 4; k++)
                        Arc(e.Disp, r, 2f, ArcGold.WithAlpha(0.85f * open), 6, t * 1.5f + MathX.Tau * k / 4f - 0.3f, 0.6f);
            }
        }

        // --- Kinetic Grasp (look A "Gravity knot", Docs/Mockups/kinetic-grasp-rework.html) ----------------------------------

        static readonly Rgba ArcWhite = new Rgba(1f, 0.98f, 0.94f);
        readonly Dictionary<int, V2> knotWas = new Dictionary<int, V2>();  // where each player's knot was drawn last frame (its flight trail)
        readonly Dictionary<int, V2> knotVel = new Dictionary<int, V2>();

        /// The knot: a violet sphere round the held enemies with a turning rim, two counter-turning outer arcs and three gold runes
        /// in orbit; wavy tethers from your hand (bright while they're still being dragged in); thrown, a trail of rings behind it.
        void DrawGraspKnot(Player p, float bodyR, float t)
        {
            V2 c = V2.Zero;
            float maxR = 0f;
            int n = 0;
            foreach (int id in p.KgHeld)
            {
                Enemy e;
                if (!game.Enemies.TryGetValue(id, out e))
                    continue;
                c += e.Disp;
                maxR = Mathf.Max(maxR, e.Radius);
                n++;
            }
            if (n == 0)
                return;
            c /= n;
            float spread = Game.KnotSpread(n, maxR), R = Game.KnotRadius(n, maxR);
            float pull = 0f;  // 1 while the enemies are still being dragged in, 0 once packed
            foreach (int id in p.KgHeld)
            {
                Enemy e;
                if (game.Enemies.TryGetValue(id, out e))
                    pull = Mathf.Max(pull, Mathf.Clamp01((e.Disp.DistanceTo(c) - spread - 6f) / 60f));
            }
            float shell = 1f - pull * 0.7f;

            V2 was;
            V2 vel = knotWas.TryGetValue(p.Id, out was) ? (c - was) : V2.Zero;
            V2 sm;
            knotVel[p.Id] = sm = knotVel.TryGetValue(p.Id, out sm) ? sm + (vel - sm) * 0.35f : vel;
            knotWas[p.Id] = c;

            if (p.KgThrown && sm.LengthSq > 1f)  // flying: a trail of fading rings behind it
            {
                V2 back = -sm.Normalized();
                for (int j = 1; j <= 6; j++)
                    Arc(c + back * (j * 15f), R - j * 2.5f, 1.4f, ArcViolet.WithAlpha(0.5f - j * 0.07f), 24);
            }
            else
            {
                V2 hand = p.Disp + V2.FromAngle(p.Aim) * (bodyR + 4f);
                SoftGlow(hand, 10f + pull * 8f, ArcViolet.WithAlpha(0.5f + pull * 0.4f));
                int k = 0;
                foreach (int id in p.KgHeld)
                {
                    Enemy e;
                    if (game.Enemies.TryGetValue(id, out e))
                        DrawGraspTether(hand, e.Disp, t, k++, 0.35f + pull * 0.65f);
                }
            }

            // the sphere
            SoftGlow(c, R * 1.7f, ArcViolet.WithAlpha(0.4f * shell));
            Circle(c, R, ArcViolet.WithAlpha(0.14f * shell), 40);
            float spin = t * 3.5f;
            Arc(c, R, 5f, ArcLite.WithAlpha(0.12f * shell), 32, spin, MathX.Pi * 1.4f);
            Arc(c, R, 2.2f, ArcLite.WithAlpha(0.95f * shell), 32, spin, MathX.Pi * 1.4f);
            Arc(c, R, 1f, ArcViolet.WithAlpha(0.6f * shell), 12, spin + MathX.Pi * 1.5f, MathX.Pi * 0.4f);
            for (int h = 0; h < 2; h++)
                Arc(c, R + 6f, 1.2f, ArcViolet.WithAlpha(0.7f * shell), 20, -t * 2.5f + h * MathX.Pi, MathX.Pi * 0.9f);
            for (int h = 0; h < 3; h++)
            {
                V2 at = c + V2.FromAngle(t * 1.8f + MathX.Tau * h / 3f) * (R + 13f);
                SoftGlow(at, 9f, ArcGold.WithAlpha(0.45f * shell));
                DrawRune(at, 3.8f, t * 3f, ArcGold.WithAlpha(0.95f * shell));
            }
            foreach (int id in p.KgHeld)  // each held enemy wrapped in a turning violet sliver
            {
                Enemy e;
                if (game.Enemies.TryGetValue(id, out e))
                    Arc(e.Disp, e.Radius + 2f, 1.3f, ArcLite.WithAlpha(0.7f), 12, t * 3f + id, MathX.Pi * 0.8f);
            }
        }

        float graspPickOn, graspPickT;  // the cursor ring's fade (0-1), and the clock it was last drawn at
        readonly List<Enemy> graspPickList = new List<Enemy>();

        /// Kinetic Grasp's pick ring at your cursor while it's ready and you hold nothing: a turning dashed violet ring the size of
        /// its reach, with gold brackets on the enemies a cast would lift (nearest first, up to 4, 5 mastered). Out of reach (450 px
        /// from you) it dims and marks nothing.
        void DrawGraspPick(Player p, V2 cursor, float t)
        {
            int slot = -1;
            for (int i = 0; i < p.Slots.Length; i++)
                if (p.Slots[i].Id == AbilityId.KineticGrasp)
                    slot = i;
            bool want = slot >= 0 && p.Slots[slot].Charges > 0 && p.KgHeld.Count == 0 && !p.Downed;
            float dt = graspPickT == 0f ? 1f : Mathf.Clamp(t - graspPickT, 0f, 0.1f);  // (the first frame: straight to it)
            graspPickT = t;
            graspPickOn = Mathf.MoveTowards(graspPickOn, want ? 1f : 0f, dt * 5f);
            if (graspPickOn <= 0.01f)
                return;
            bool inReach = cursor.CloserThan(p.Pos, Game.GraspRange);
            float a = graspPickOn * (inReach ? 1f : 0.35f), R = Game.GraspPick;
            SoftGlow(cursor, R, ArcViolet.WithAlpha(0.12f * a));
            for (int k = 0; k < 18; k++)
                Arc(cursor, R, 1.8f, ArcViolet.WithAlpha(0.8f * a), 3, t * 0.6f + MathX.Tau * k / 18f, MathX.Tau / 18f * 0.55f);
            for (int h = 0; h < 2; h++)
                Arc(cursor, R - 6f, 1.1f, ArcLite.WithAlpha(0.45f * a), 12, -t + h * MathX.Pi, MathX.Pi * 0.7f);
            IndWall(cursor, R, 12f, ArcViolet.WithAlpha(0.4f * a));
            if (!inReach)
                return;
            graspPickList.Clear();
            foreach (var e in game.Enemies.Values)
                if (e.Hp > 0f && !game.IsSpawning(e) && !e.Def.IsBoss && !e.Elite && e.Pos.CloserThan(cursor, R + e.Radius) && e.Pos.CloserThan(p.Pos, Game.GraspRange + e.Radius))
                    graspPickList.Add(e);
            graspPickList.Sort((x, y) => x.Pos.DistanceSq(cursor).CompareTo(y.Pos.DistanceSq(cursor)));
            int max = Game.Mastered(p, AbilityId.KineticGrasp) ? Game.GraspMaxMastered : Game.GraspMax;
            for (int k = 0; k < graspPickList.Count && k < max; k++)
            {
                var e = graspPickList[k];
                float s = e.Radius + 6f + Mathf.Sin(t * 7f + k) * 1.2f, l = 6f;
                var c = ArcGold.WithAlpha(0.9f * graspPickOn);
                if (Ef3D)
                    IndHold(e.Disp, s + 3f, 2f, c, 6, MathX.Pi / 4f - 0.3f, 4, 0.6f);
                for (int q = 0; q < 4 && !Ef3D; q++)
                {
                    V2 d = V2.FromAngle(MathX.Pi / 4f + q * MathX.Pi / 2f) * 1.4142f;  // the four corners
                    V2 corner = e.Disp + d * s;
                    Line(corner, corner - new V2(d.X, 0f) * l, 1.8f, c);
                    Line(corner, corner - new V2(0f, d.Y) * l, 1.8f, c);
                }
            }
        }

        /// A wavy violet beam from the hand to one held enemy: a faint wide pass, a coloured one and a white core.
        void DrawGraspTether(V2 a, V2 b, float t, int k, float al)
        {
            const int segs = 14;
            V2 d = b - a, nrm = d.Normalized().Orthogonal();
            V2 prev = a;
            for (int j = 1; j <= segs; j++)
            {
                float u = j / (float)segs;
                V2 at = a + d * u + nrm * (Mathf.Sin(u * 10f + t * 12f + k * 1.7f) * 4f * Mathf.Sin(u * MathX.Pi));
                Line(prev, at, 5f, ArcViolet.WithAlpha(0.12f * al));
                Line(prev, at, 2f, ArcViolet.WithAlpha(0.55f * al));
                Line(prev, at, 0.9f, ArcWhite.WithAlpha(0.8f * al));
                prev = at;
            }
        }

        /// The thrown knot landing (FxKind.GraspBurst): a violet flash, a bright ring racing out to the burst's reach, an inner
        /// ring, gold sparks and six runes riding the ring.
        void DrawGraspBurst(Effect fx, float f)
        {
            float k = 1f - (1f - f) * (1f - f) * (1f - f), a = 1f - f, R = Mathf.Lerp(14f, fx.Radius, k);
            SoftGlow(fx.Pos, R * 1.8f, ArcViolet.WithAlpha(0.6f * a));
            float flash = 1f - Mathf.Clamp01(f * 2.5f);
            if (flash > 0f)
                SoftGlow(fx.Pos, R * 0.7f, ArcWhite.WithAlpha(0.8f * flash));
            Arc(fx.Pos, R, 4f * a + 6f, ArcLite.WithAlpha(0.15f * a), 40);
            Arc(fx.Pos, R, 4f * a + 0.6f, ArcLite.WithAlpha(a), 40);
            Arc(fx.Pos, R * 0.72f, 1.2f, ArcViolet.WithAlpha(0.8f * a), 32);
            for (int s = 0; s < 10; s++)
            {
                V2 d = V2.FromAngle(MathX.Tau * s / 10f + 0.3f);
                Line(fx.Pos + d * (R * 0.8f), fx.Pos + d * (R + 10f * a), 1.6f, ArcGold.WithAlpha(a));
            }
            for (int s = 0; s < 6; s++)
                DrawRune(fx.Pos + V2.FromAngle(MathX.Tau * s / 6f + f * 1.5f) * (R * 0.9f), 4.5f, f * 6f, ArcGold.WithAlpha(a));
        }

        /// A spectral sword: pale blade, gold guard and grip, a violet ghost round it, pointing along `d`.
        void DrawSpectralSword(V2 at, V2 d, float len, float a)
        {
            if (AbThing("SpectralBlade"))
            {
                AbDart("SpectralBlade", at, AbShotZ, d.Angle, len / 30f, ArcViolet.WithAlpha(0.9f), a);  // (its Blender model: Views/Models/AbilitySpirits.cs)
                return;
            }
            V2 n = new V2(-d.Y, d.X);
            SetColor(ArcViolet.WithAlpha(0.28f * a));
            Tri(at + d * (len * 0.62f), at - d * (len * 0.5f) + n * 5f, at - d * (len * 0.5f) - n * 5f);
            SetColor(ArcPale.WithAlpha(0.95f * a));
            Tri(at + d * (len * 0.55f), at - d * (len * 0.12f) + n * 2.4f, at - d * (len * 0.12f) - n * 2.4f);
            Line(at, at + d * (len * 0.4f), 0.8f, ArcViolet.WithAlpha(0.6f * a));  // the fuller
            Line(at - d * (len * 0.14f) + n * 5.5f, at - d * (len * 0.14f) - n * 5.5f, 2f, ArcGold.WithAlpha(0.95f * a));
            Line(at - d * (len * 0.14f), at - d * (len * 0.38f), 2f, ArcGold.WithAlpha(0.7f * a));
            Circle(at - d * (len * 0.4f), 1.8f, ArcGold.WithAlpha(0.9f * a), 6);
        }

        // --- KitLook.Shot ---------------------------------------------------------------------

        bool DrawArcanistShot(Bullet b, Rgba c, float t)
        {
            if (b.Kind == Defs.SpectralBlade)  // a spectral sword along its flight, a fading violet trail behind
            {
                V2 f = b.Vel.LengthSq > 1f ? b.Vel.Normalized() : V2.FromAngle(0f);
                float trail = Mathf.Clamp(b.Vel.Length * 0.035f, 8f, 34f);
                for (int k = 6; k >= 1; k--)
                {
                    float w = 1f - k / 7f;
                    Line(b.Pos - f * (trail * k / 6f + 8f), b.Pos - f * (trail * (k - 1) / 6f + 8f), 3.2f * w, ArcViolet.WithAlpha(0.45f * w));
                }
                DrawSpectralSword(b.Pos, f, 30f, 1f);
                return true;
            }
            if (b.Kind == Defs.GrimoireBolt)
            {
                DrawGrimoireBolt(b, t);  // RiftGrimoireLook.cs
                return true;
            }
            return false;
        }

        // --- The Orbit Shards and Dancing Blades (DrawMinion) --------------------------------

        static readonly Rgba ArcLite = new Rgba(0.84f, 0.77f, 1f), ArcDeep = new Rgba(0.44f, 0.32f, 0.84f);
        static readonly V2 ShardLight = new V2(-0.6f, -0.8f);  // the light the crystals' facets catch, from up and left
        const float ShardTrailTime = 0.14f;                   // a flying shard's ribbon: how far back it reaches (seconds)

        readonly Dictionary<int, List<Vector3>> shardTrails = new Dictionary<int, List<Vector3>>();  // flying shard -> (x, y, time) behind it

        /// An Orbit Shard: a faceted violet crystal along its Aim (spinning while flung, Wind 0.5; still in Prism Lance, Wind 0.8)
        /// over a ribbon of light behind it. Its two facets swap light and dark as it turns; a gold glint runs round its edge and
        /// a star flares at its tip now and then.
        void DrawArcShard(Minion m, float t)
        {
            bool flung = m.Wind > 0.4f && m.Wind < 0.6f, lance = m.Wind > 0.7f && m.Wind < 0.9f;
            float fly = m.Wind > 0f ? 1f : 0f;
            DrawShardTrail(m, t, fly);
            float face = flung ? m.Aim + t * 24f + m.Id : m.Aim;
            V2 f = V2.FromAngle(face), s = new V2(-f.Y, f.X), o = m.Disp;
            Circle(o, 11f + 4f * fly, ArcViolet.WithAlpha(0.10f + 0.08f * fly), 14);
            if (MsMinion(m, t))  // (a figure in the 3D view: Models/SculptedFamiliars.cs)
                return;
            V2 tip = o + f * 13f, tail = o - f * 9f, shL = o + f * 1.5f + s * 5.2f, shR = o + f * 1.5f - s * 5.2f;
            SetColor(ArcInk);
            Tri(o + f * 15f, o + f * 1.5f + s * 7f, o - f * 11f);
            Tri(o + f * 15f, o + f * 1.5f - s * 7f, o - f * 11f);
            float lit = (s.X * ShardLight.X + s.Y * ShardLight.Y + 1f) * 0.5f;
            SetColor(ArcDeep.Mix(ArcLite, lit));
            Tri(tip, shL, tail);
            SetColor(ArcDeep.Mix(ArcLite, 1f - lit));
            Tri(tip, shR, tail);
            SetColor(ArcPale.WithAlpha(0.9f));
            Tri(tip, o + f * 3f + s * 1.8f, o + f * 3f - s * 1.8f);
            Line(tip, tail, 0.9f, ArcPale.WithAlpha(0.55f));
            float gu = (t * 0.9f + m.Id * 0.37f) % 1f;  // the glint, round the lit edge
            V2 gp = gu < 0.5f ? tip + (shL - tip) * (gu * 2f) : shL + (tail - shL) * ((gu - 0.5f) * 2f);
            Circle(gp, 1.8f, ArcGold.WithAlpha(0.95f), 6);
            float star = Mathf.Max(0f, Mathf.Sin(t * 2.2f + m.Id * 1.3f) - 0.86f) / 0.14f + (lance ? 0.6f : 0f);
            if (star > 0f)
            {
                float L = 8f * Mathf.Min(1f, star);
                Line(tip - new V2(L, 0f), tip + new V2(L, 0f), 1.1f, ArcPale.WithAlpha(Mathf.Min(1f, star)));
                Line(tip - new V2(0f, L), tip + new V2(0f, L), 1.1f, ArcPale.WithAlpha(Mathf.Min(1f, star)));
            }
        }

        /// The ribbon of light behind a shard, pale at the shard and fading to violet: round the orbit while it circles (worked out
        /// from where it is on its circle), along where it has been while it flies.
        void DrawShardTrail(Minion m, float t, float fly)
        {
            List<Vector3> pts;
            Player owner;
            if (m.Wind <= 0f)
            {
                shardTrails.Remove(m.Id);
                if (game == null || !game.Players.TryGetValue(m.Owner, out owner))
                    return;
                V2 c = owner.Disp, rel = m.Disp - c;
                float r = rel.Length, a0 = rel.Angle, spin = owner.ShardGuard ? Game.OsGuardSpin : Game.OsSpin;
                if (r < 8f)
                    return;
                const int n = 10;
                V2 prev = m.Disp;
                for (int k = 1; k <= n; k++)
                {
                    V2 at = c + V2.FromAngle(a0 - spin * ShardTrailTime * k / n) * r;
                    float u = (k - 1f) / n, w = 1f - u;
                    Line(prev, at, 2f + 5f * w, ArcPale.Mix(ArcViolet, u).WithAlpha(0.32f * w * w));
                    prev = at;
                }
                return;
            }
            if (!shardTrails.TryGetValue(m.Id, out pts))
            {
                if (shardTrails.Count > 64)
                    shardTrails.Clear();
                shardTrails[m.Id] = pts = new List<Vector3>();
            }
            if (pts.Count == 0 || (new V2(pts[pts.Count - 1].x, pts[pts.Count - 1].y) - m.Disp).LengthSq > 4f)
                pts.Add(new Vector3(m.Disp.X, m.Disp.Y, t));
            while (pts.Count > 2 && t - pts[0].z > ShardTrailTime * 1.6f)
                pts.RemoveAt(0);
            if (pts.Count < 3)  // (just thrown, or a still frame): a short streak back along its flight
            {
                V2 back = V2.FromAngle(m.Aim) * -1f;
                for (int k = 0; k < 4; k++)
                    Line(m.Disp + back * (8f + k * 7f), m.Disp + back * (15f + k * 7f), 6f - k * 1.3f, ArcPale.Mix(ArcViolet, k / 4f).WithAlpha(0.4f - k * 0.09f));
                return;
            }
            V2 prevP = m.Disp;
            for (int k = pts.Count - 1; k >= 0; k--)
            {
                V2 at = new V2(pts[k].x, pts[k].y);
                float u = Mathf.Clamp01((t - pts[k].z) / (ShardTrailTime * 1.6f)), w = 1f - u;
                Line(prevP, at, 2f + 6f * w, ArcPale.Mix(ArcViolet, u).WithAlpha(0.4f * w * w));
                prevP = at;
            }
        }

        static readonly Rgba ShardAmber = new Rgba(1f, 0.78f, 0.38f);

        /// An enemy shot just gone (Juice.cs ShotsGone): if an Orbit Shard was on it, it shatters into amber splinters with a pale
        /// flash; if it died on a Shard Guard ring, a small violet ring where it was caught. (Worked out on each screen: no message.)
        void ShardShatter(ShotSeen s)
        {
            if (game == null || !Defs.IsEnemyShot(s.Kind))
                return;
            bool cut = false;
            foreach (var m in game.Minions.Values)
                if (m.Kind == MinionKind.OrbitShard && m.Disp.CloserThan(s.Pos, Game.ShardCut + s.Radius + 12f))
                {
                    cut = true;
                    break;
                }
            if (!cut)
            {
                foreach (var p in game.Players.Values)
                    if (p.ShardGuard && Mathf.Abs((s.Pos - p.Disp).Length - Game.ShardGuardR) < s.Radius + 14f)
                    {
                        Ring(s.Pos, 12f, 0.2f, ArcViolet);
                        Sparks(s.Pos, ArcPale, 3, 80f, 0.2f, 1.2f);
                        return;
                    }
                return;
            }
            V2 heading = s.Vel.LengthSq > 1f ? s.Vel.Normalized() : V2.FromAngle(Rnd(0f, MathX.Tau));
            for (int k = 0; k < 5; k++)  // splinters, thrown on along the shot's way and out to the sides
            {
                float a = heading.Angle + Rnd(-1.3f, 1.3f), sp = Rnd(70f, 180f), a0 = Rnd(0.3f, 1.2f);
                AddPart(new Part { Kind = PShard, Pos = s.Pos, Vel = V2.FromAngle(a) * sp, A0 = a0, A1 = -a0 * Rnd(0.6f, 1f), Size = Rnd(4f, 6.5f),
                    Rot = a, Spin = Rnd(-14f, 14f), Life = 0.5f, Max = 0.5f, Col = ShardAmber });
            }
            Sparks(s.Pos, ArcPale, 4, 150f, 0.22f, 1.6f);
            Ring(s.Pos, 14f, 0.2f, ArcPale);
        }

        readonly Dictionary<int, float> guardSeen = new Dictionary<int, float>();  // player -> when this screen first saw their guard up

        /// Shard Guard: a turning rune ring at ShardGuardR with a hex lattice inside, three bright arcs running round it, and the shots
        /// it holds (Refract) riding it, each caught in a crystal diamond. Fades in over a moment, so a tap of Alt (Prism Lance) barely shows.
        void DrawShardGuard(Player p, float t)
        {
            float since;
            if (!p.ShardGuard)
            {
                guardSeen.Remove(p.Id);
                return;
            }
            if (!guardSeen.TryGetValue(p.Id, out since))
                guardSeen[p.Id] = since = t;
            float k = Mathf.SmoothStep(0f, 1f, (t - since - 0.08f) / 0.15f);
            if (t - since < 0.01f && p.ShardCaught > 0)
                k = 1f;  // (a still frame, or a guard already up when this screen first sees it)
            if (k <= 0.01f)
                return;
            V2 c = p.Disp;
            float R = Game.ShardGuardR;
            Circle(c, R, ArcViolet.WithAlpha(0.07f * k), 32);
            for (int j = 0; j < 6; j++)  // the hex lattice, turning the other way
            {
                V2 a = c + V2.FromAngle(-t * 0.6f + j * MathX.Tau / 6f) * 38f, b = c + V2.FromAngle(-t * 0.6f + (j + 1) * MathX.Tau / 6f) * 38f;
                Line(a, b, 1f, ArcViolet.WithAlpha(0.22f * k));
                if (j < 3)
                    Line(a, c * 2f - a, 1f, ArcViolet.WithAlpha(0.12f * k));
            }
            Arc(c, R, 2f, ArcViolet.WithAlpha(0.5f * k), 40);
            for (int j = 0; j < 3; j++)
                Arc(c, R, 3f, ArcPale.WithAlpha(0.6f * k), 8, t * 2.2f + j * MathX.Tau / 3f, 0.5f);
            for (int j = 0; j < 18; j++)  // rune ticks, every third a longer gold one
            {
                V2 d = V2.FromAngle(t * 0.9f + j * MathX.Tau / 18f);
                Line(c + d * (R + 3f), c + d * (R + (j % 3 == 0 ? 10f : 6f)), 1.5f, (j % 3 == 0 ? ArcGold : ArcViolet).WithAlpha(0.7f * k));
            }
            int n = p.ShardCaught;
            for (int j = 0; j < n; j++)
            {
                V2 at = c + V2.FromAngle(Game.RefractAngle(t, j, n)) * (R - 1f);
                Circle(at, 7f, ArcViolet.WithAlpha(0.3f), 10);
                float q = t * 2f + j * 1.7f;
                for (int e = 0; e < 4; e++)
                    Line(at + V2.FromAngle(q + e * MathX.Tau / 4f) * 5.5f, at + V2.FromAngle(q + (e + 1) * MathX.Tau / 4f) * 5.5f, 1.2f, ArcPale.WithAlpha(0.9f));
                Circle(at, 2.4f, ArcGold, 8);
            }
        }

        /// Prism Lance: the shards in a spear (Wind 0.8) joined by a shaft of light, a streak back to where it formed, a glow at its head.
        void DrawPrismLance(Player p)
        {
            if (game == null)
                return;
            V2 head = default, tail = default, f = default;
            float hi = float.MinValue, lo = float.MaxValue;
            int n = 0;
            foreach (var m in game.Minions.Values)
                if (m.Owner == p.Id && m.Kind == MinionKind.OrbitShard && m.Wind > 0.7f && m.Wind < 0.9f)
                {
                    f = V2.FromAngle(m.Aim);
                    float d = (m.Disp.X - p.Disp.X) * f.X + (m.Disp.Y - p.Disp.Y) * f.Y;
                    if (d > hi) { hi = d; head = m.Disp; }
                    if (d < lo) { lo = d; tail = m.Disp; }
                    n++;
                }
            if (n < 2)
                return;
            V2 h = head + f * 18f, tl = tail - f * 10f, from = p.Disp + f * Game.PrismBase;
            float run = (tl - from).Length;
            if (run > 12f && (tl - from).X * f.X + (tl - from).Y * f.Y > 0f)
                for (int k = 0; k < 6; k++)  // the streak back to where it formed, fading
                {
                    float u0 = k / 6f, u1 = (k + 1) / 6f;
                    Line(from + (tl - from) * u0, from + (tl - from) * u1, 10f, ArcViolet.WithAlpha(0.3f * u1 * u1));
                }
            Line(tl, h, 9f, ArcViolet.WithAlpha(0.3f));
            Line(tl, h, 2.2f, ArcPale.WithAlpha(0.85f));
            Circle(h, 6f, ArcPale.WithAlpha(0.35f), 12);
        }

        /// The glow pass (Visual effects on): a halo round each shard, brighter while it flies, and along a Prism Lance.
        void DrawArcShardGlow()
        {
            if (game == null)
                return;
            foreach (var m in game.Minions.Values)
                if (m.Kind == MinionKind.OrbitShard)
                    GlowDisc(m.Disp, m.Wind > 0f ? 26f : 18f, ArcViolet, m.Wind > 0f ? 0.45f : 0.28f);
        }

        /// A Dancing Blade: a gold-hilted sword pointing along its Aim; flying it leaves a short streak. Dancing (Wind 1) it is drawn
        /// over the enemies instead (DrawArcBladesOver).
        void DrawArcBlade(Minion m, float t)
        {
            if (BladeDanceU(m, t) >= 0f)
                return;
            V2 f = V2.FromAngle(m.Aim);
            if (m.Wind > 0f)  // flying out or home: a fading streak
                for (int k = 0; k < 3; k++)
                    Line(m.Disp - f * (10f + k * 12f), m.Disp - f * (22f + k * 12f), 3f - k * 0.8f, ArcGold.WithAlpha(0.3f - k * 0.09f));
            else
                Circle(m.Disp, 10f, ArcGold.WithAlpha(0.08f), 12);
            if (!MsMinion(m, t))  // (a figure in the 3D view: Models/SculptedFamiliars.cs)
                DrawBladeShape(m.Disp, m.Aim, 1f);
        }

        /// The dancing blades, over the enemies they cut through (WorldRenderer, after the enemies).
        void DrawArcBladesOver(float t)
        {
            foreach (var m in game.Minions.Values)
                if (m.Kind == MinionKind.DancingBlade && m.Wind >= 1f)
                    DrawBladeDance(m, BladeDanceU(m, t));
        }

        /// A blade's dance, the Crossing Cuts (Core BladeDanceAt): curved dashes through the enemy with a crescent trail, afterimages,
        /// a flip at each end and gold sparks on each cut. Timed from when this client first sees it dance (no snapshot field).
        void DrawBladeDance(Minion m, float u)
        {
            V2 at = m.Disp;
            float d0 = m.Aim, h;
            Circle(at, Game.BladeSlashR, ArcGold.WithAlpha(0.05f), 28);
            V2 pos = Game.BladeDanceAt(at, d0, u, out h);
            // the crescent trail: the blade's edge over the last BladeTrail seconds, fading to violet
            V2 prevTip = default, prevIn = default;
            for (int k = 0; k <= BladeTrailN; k++)
            {
                float back = BladeTrail * k / BladeTrailN, uk = Mathf.Max(0f, u - back / Game.BladeSlashTime), hk;
                V2 pk = Game.BladeDanceAt(at, d0, uk, out hk), tip = pk + V2.FromAngle(hk) * 22f, inner = pk + V2.FromAngle(hk) * 10f;
                if (k > 0)
                {
                    float age = (float)k / BladeTrailN, a = 1f - age;
                    SetColor(ArcPale.Mix(ArcViolet, age).WithAlpha(0.85f * a));
                    Tri(prevTip, tip, inner);
                    Tri(prevTip, inner, prevIn);
                    Line(prevTip, tip, 0.4f + 1.6f * (1f - age), ArcGold.WithAlpha(0.9f * (1f - age) * (1f - age)));
                }
                prevTip = tip;
                prevIn = inner;
            }
            // afterimages while it dashes, and gold motes shed from the tip
            float hb, speed = (pos - Game.BladeDanceAt(at, d0, Mathf.Max(0f, u - 0.01f), out hb)).Length / (0.01f * Game.BladeSlashTime);
            if (speed > 250f)
                for (int k = 1; k <= 3; k++)
                {
                    float hg;
                    V2 pg = Game.BladeDanceAt(at, d0, Mathf.Max(0f, u - 0.03f * k / Game.BladeSlashTime), out hg);
                    DrawBladeShape(pg, hg, 0.32f - k * 0.08f);
                }
            for (int k = 0; k < 8; k++)  // one mote every 0.04 s of the dance, drifting off for 0.3 s
            {
                float born = (Mathf.Floor(u * Game.BladeSlashTime / 0.04f) - k) * 0.04f, age = u * Game.BladeSlashTime - born;
                if (born < 0f || age > 0.3f)
                    continue;
                float hm, hm2;
                V2 pm = Game.BladeDanceAt(at, d0, born / Game.BladeSlashTime, out hm);
                if ((pm - Game.BladeDanceAt(at, d0, Mathf.Max(0f, born / Game.BladeSlashTime - 0.01f), out hm2)).Length < 2.5f)
                    continue;  // only where it was going fast
                float spin = (m.Id * 7.3f + born * 91f) % MathX.Tau, q = age / 0.3f;
                Circle(pm + V2.FromAngle(hm) * 20f + V2.FromAngle(spin) * (8f + 22f * q), 0.4f + 1.4f * (1f - q), ArcGold.WithAlpha(1f - q), 6);
            }
            // each slash tick (u = 0.25 ... 1): gold sparks thrown along the cut for 0.2 s
            for (int k = 1; k <= 4; k++)
            {
                float q = (u - k * 0.25f) * Game.BladeSlashTime / 0.2f;
                if (q < 0f || q > 1f)
                    continue;
                float dir = d0 + k * Game.BladeCutTurn;
                for (int i = 0; i < 6; i++)
                {
                    float a = dir + (i % 2 == 0 ? 1f : -1f) * (0.25f + 0.18f * i), d = 8f + 26f * Mathf.Sqrt(q);
                    Line(at + V2.FromAngle(a) * d, at + V2.FromAngle(a) * (d + 7f * (1f - q)), 1.6f, ArcGold.WithAlpha(1f - q));
                }
            }
            if (AbThing("DancingBlade"))  // (the 3D view: its model, Views/Models/AbilityFamiliars.cs)
                AbDanceBlade(m, pos, h, u * Game.BladeSlashTime);
            else
                DrawBladeShape(pos, h, 1f);
        }

        const float BladeTrail = 0.14f;  // seconds of trail behind a dancing blade
        const int BladeTrailN = 12;
        readonly System.Collections.Generic.Dictionary<int, float> bladeDanceFrom = new System.Collections.Generic.Dictionary<int, float>();
        /// Preview: a fixed time into every dance (Tools/Preview ShotArcanist.cs, `DANCE=<s>`); -1 off.
        public static float BladeDancePreview = -1f;

        /// How far into its dance (0..1) blade m is, from when this client first saw it dancing; -1 when it isn't.
        float BladeDanceU(Minion m, float t)
        {
            if (m.Wind < 1f)
            {
                bladeDanceFrom.Remove(m.Id);
                return -1f;
            }
            if (BladeDancePreview >= 0f)
                return Mathf.Clamp01(BladeDancePreview / Game.BladeSlashTime);
            float from;
            if (!bladeDanceFrom.TryGetValue(m.Id, out from))
            {
                if (bladeDanceFrom.Count > 32)
                    bladeDanceFrom.Clear();  // blades gone mid-dance
                bladeDanceFrom[m.Id] = from = t;
            }
            return Mathf.Clamp01((t - from) / Game.BladeSlashTime);
        }

        /// The blade itself at `p` pointing along `ang`, at `a` opacity (afterimages are fainter).
        void DrawBladeShape(V2 p, float ang, float a)
        {
            V2 f = V2.FromAngle(ang), s = new V2(-f.Y, f.X);
            V2 tip = p + f * 22f, guard = p - f * 6f;
            Line(guard, tip, 7f, ArcGold.WithAlpha(0.14f * a));                      // its glow
            SetColor(ArcInk.WithAlpha(a));
            Tri(tip + f * 2f, guard + s * 4.6f, guard - s * 4.6f);
            SetColor(ArcPale.WithAlpha(a));
            Tri(tip, guard + s * 3.3f, guard - s * 3.3f);
            Line(p + f * 16f, guard, 1.2f, ArcViolet.WithAlpha(0.85f * a));          // the fuller glows
            Line(guard + s * 7.5f, guard - s * 7.5f, 3.2f, ArcGold.WithAlpha(a));     // crossguard
            Line(guard, guard - f * 8f, 3f, new Rgba(0.42f, 0.28f, 0.16f, a));        // grip
            Circle(guard - f * 9.5f, 2.4f, ArcGold.WithAlpha(a), 8);                  // pommel
        }

        // --- The zones (DrawZone) -------------------------------------------------------------

        /// Grand Sigil (mockup Docs/Mockups/grand-sigil-rework.html): it opens with a shockwave, its rim runes light one by one
        /// and its star traces itself in; a ring of ticks and a turning inner arc, and its time left in gold round the edge.
        void DrawGrandSigil(Zone z, float t)
        {
            float age = z.Duration - z.T, grow = SigilEase(Mathf.Clamp01(age / 0.45f)), a = Mathf.Clamp01(z.T / 0.5f);
            float r = z.Radius * (0.15f + 0.85f * grow);
            if (age < 0.7f)  // the cast's shockwave
            {
                float f = age / 0.7f;
                Arc(z.Pos, z.Radius * (0.2f + SigilEase(f)), 1f + 6f * (1f - f), ArcPale.WithAlpha(0.7f * (1f - f)), 64);
            }
            Circle(z.Pos, r, ArcViolet.WithAlpha(0.07f * a), 64);
            Circle(z.Pos, r * 0.62f, ArcInk.WithAlpha(0.18f * a), 48);
            Arc(z.Pos, r, 3f, ArcViolet.WithAlpha(0.85f * a), 64);
            Arc(z.Pos, r - Game.SigilBand, 1.2f, ArcViolet.WithAlpha(0.45f * a), 64);
            int shown = Mathf.FloorToInt(18f * Mathf.Clamp01((age - 0.15f) / 0.6f));
            for (int k = 0; k < shown; k++)  // the rim runes, lit one by one
            {
                float ang = t * 0.15f + MathX.Tau * k / 18f;
                DrawSigilRune(z.Pos + V2.FromAngle(ang) * (r - Game.SigilBand * 0.5f), 5f, ang, k % 3, ArcGold.WithAlpha(0.8f * a));
            }
            float rot = -t * 0.25f, ir = r * 0.62f, tr = Mathf.Clamp01((age - 0.2f) / 0.8f);
            for (int k = 0; k < 6; k++)  // a six-point star of two triangles, traced in line by line
            {
                float e0 = Mathf.Clamp01(tr * 6f - k);
                if (e0 <= 0f)
                    continue;
                V2 p0 = z.Pos + V2.FromAngle(rot + MathX.Tau * k / 6f) * ir, p2 = z.Pos + V2.FromAngle(rot + MathX.Tau * (k + 2) / 6f) * ir;
                Line(p0, p0 + (p2 - p0) * e0, 1.6f, ArcGold.WithAlpha(0.5f * a));
            }
            Arc(z.Pos, ir, 1.4f, ArcGold.WithAlpha(0.4f * a), 48, rot, MathX.Tau * tr);
            for (int k = 0; k < 36; k++)  // a ring of ticks round the star
            {
                float an = t * 0.4f + MathX.Tau * k / 36f, l = k % 3 != 0 ? 4f : 8f;
                V2 d = V2.FromAngle(an);
                Line(z.Pos + d * (ir + 6f), z.Pos + d * (ir + 6f + l), 1f, ArcViolet.WithAlpha(0.4f * a * tr));
            }
            Arc(z.Pos, ir * 0.35f, 1.4f, ArcViolet.WithAlpha(0.6f * a), 24, t, MathX.Tau * 0.7f);
            Arc(z.Pos, r + 6f, 2f, ArcGold.WithAlpha(0.7f * a), 64, -MathX.Pi / 2f, MathX.Tau * Mathf.Clamp01(z.T / Mathf.Max(0.01f, z.Duration)));  // its time left
        }

        static float SigilEase(float x) => 1f - (1f - x) * (1f - x) * (1f - x);

        static float SigilBack(float x)
        {
            const float c = 1.7f;
            return 1f + (c + 1f) * (x - 1f) * (x - 1f) * (x - 1f) + c * (x - 1f) * (x - 1f);
        }

        /// One of the Grand Sigil's three rune shapes in a diamond: a cross, a triangle, or a ring with a stroke.
        void DrawSigilRune(V2 at, float r, float rot, int kind, Rgba c)
        {
            if (r <= 0.2f)
                return;
            Polygon(at, r * 1.05f, 4, rot, ArcInk.WithAlpha(0.7f * c.A));
            for (int k = 0; k < 4; k++)
                Line(at + V2.FromAngle(rot + MathX.Tau * k / 4f) * r, at + V2.FromAngle(rot + MathX.Tau * (k + 1) / 4f) * r, 1.4f, c);
            if (kind == 0)
            {
                Line(at + V2.FromAngle(rot - MathX.Pi / 2f) * r * 0.6f, at + V2.FromAngle(rot + MathX.Pi / 2f) * r * 0.6f, 1.3f, c);
                Line(at + V2.FromAngle(rot + MathX.Pi) * r * 0.45f, at + V2.FromAngle(rot) * r * 0.45f, 1.3f, c);
            }
            else if (kind == 1)
            {
                V2 p0 = at + V2.FromAngle(rot - MathX.Pi / 2f) * r * 0.6f, p1 = at + V2.FromAngle(rot + MathX.Pi / 6f) * r * 0.5f, p2 = at + V2.FromAngle(rot + 5f * MathX.Pi / 6f) * r * 0.5f;
                Line(p0, p1, 1.3f, c);
                Line(p1, p2, 1.3f, c);
                Line(p2, p0, 1.3f, c);
            }
            else
            {
                Arc(at, r * 0.38f, 1.3f, c, 12);
                Line(at + V2.FromAngle(rot - MathX.Pi / 2f) * r * 0.7f, at + V2.FromAngle(rot - MathX.Pi / 2f) * r * 0.38f, 1.3f, c);
            }
        }

        readonly System.Collections.Generic.Dictionary<int, float> sigilShown = new System.Collections.Generic.Dictionary<int, float>();

        /// The Grand Sigil's rune binds, over the enemies (WorldRenderer): runes rise from cracks round each, circle it faster and
        /// tighter, snap into a turning glyph chained to the floor while it's bound, then shatter. SigilT arrives in 1/60 s steps
        /// in snapshots, so it's run on here and only reset when it drifts.
        void DrawSigilBindsOver(float t)
        {
            if (sigilShown.Count > 64)
                sigilShown.Clear();
            foreach (var e in game.Enemies.Values)
            {
                float shown;
                if (e.SigilT <= 0f)
                {
                    sigilShown.Remove(e.Id);
                    continue;
                }
                if (!sigilShown.TryGetValue(e.Id, out shown) || Mathf.Abs(shown + Time.deltaTime - e.SigilT) > 0.15f)
                    shown = e.SigilT;
                else
                    shown += Time.deltaTime;
                sigilShown[e.Id] = shown;
                DrawSigilBind(e.Disp, Mathf.Max(1f, e.Def.Radius / 13f), shown, e.Id * 2.399f, t);
            }
        }

        /// Where rune k is at `u` s into its bind while it circles (out from the enemy, and its turn).
        static V2 SigilRuneAt(float u, float a0, int k, out float ang)
        {
            float q = Mathf.Clamp01((u - Game.SigilRise) / Game.SigilCircle);
            ang = a0 + MathX.Tau * k / 3f + MathX.Tau * 1.7f * Mathf.Pow(q, 1.7f);
            return V2.FromAngle(ang) * (36f - 12f * SigilEase(q));
        }

        /// One rune bind at `u` s (`s` scales it to the enemy's size; `a0` turns it).
        void DrawSigilBind(V2 at, float s, float u, float a0, float t)
        {
            if (u < Game.SigilRise)  // rise: cracks in the floor, runes lifting out of them with motes
            {
                float p = u / Game.SigilRise, sc = SigilBack(p);
                for (int k = 0; k < 3; k++)
                {
                    float a = a0 + MathX.Tau * k / 3f;
                    V2 c = at + V2.FromAngle(a) * 36f * s;
                    Arc(c, (4f + 9f * SigilEase(p)) * s, 1.2f, ArcViolet.WithAlpha(0.7f), 16);
                    for (int j = 0; j < 4; j++)
                    {
                        V2 d = V2.FromAngle(a + j * 1.57f + 0.4f);
                        Line(c + d * 3f * s, c + d * (5f + 7f * p) * s, 1f, ArcGold.WithAlpha(0.55f));
                    }
                    for (int m = 0; m < 3; m++)
                    {
                        float mp = Mathf.Repeat(p * 1.4f + m * 0.3f, 1f);
                        Circle(c + new V2((m - 1) * 4f, 4f - 18f * mp) * s, 1.4f, ArcGold.WithAlpha((1f - mp) * 0.8f), 6);
                    }
                    DrawSigilRune(c + new V2(0f, (1f - p) * 12f), 7f * s * sc, t * 2f + k, k, ArcGold.WithAlpha(p));
                }
                return;
            }
            if (u < Game.SigilSnap)  // circle: faster and tighter, with a trail
            {
                float q = (u - Game.SigilRise) / Game.SigilCircle, ang;
                Arc(at, (36f - 12f * SigilEase(q)) * s, 1f, ArcViolet.WithAlpha(0.25f + 0.3f * q), 32);
                for (int k = 0; k < 3; k++)
                {
                    for (int tr = 5; tr >= 1; tr--)
                    {
                        V2 o = SigilRuneAt(u - tr * 0.035f * (0.5f + q), a0, k, out ang);
                        Polygon(at + o * s, (4.5f - tr * 0.5f) * s, 4, ang, ArcViolet.WithAlpha((0.5f - tr * 0.08f) * (0.4f + q)));
                    }
                    V2 r0 = SigilRuneAt(u, a0, k, out ang);
                    DrawSigilRune(at + r0 * s, 7f * s, ang + t * 3f, k, ArcGold);
                }
                return;
            }
            float h = u - Game.SigilSnap;
            if (h < Game.SigilHold)  // bound: a turning glyph chained to the floor, its time left round it
            {
                float sn = SigilEase(Mathf.Clamp01(h / 0.2f)), rot = a0 + h * 0.5f, pulse = 0.85f + 0.15f * Mathf.Sin(t * 5f);
                float fl = Game.SigilHold - h < 0.6f ? 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(t * 28f)) : 1f;  // flickers as it wears off
                if (h < 0.45f)
                {
                    float f = h / 0.45f;
                    Arc(at, (16f + 50f * SigilEase(f)) * s, 0.5f + 3f * (1f - f), ArcPale.WithAlpha(0.9f * (1f - f)), 32);
                    Arc(at, (10f + 30f * SigilEase(f)) * s, 2f, ArcGold.WithAlpha(0.7f * (1f - f)), 32);
                }
                for (int k = 0; k < 3; k++)  // chains to pegs in the floor
                {
                    float a = rot + MathX.Tau * k / 3f + MathX.Pi / 3f;
                    V2 d = V2.FromAngle(a), c1 = at + d * 22f * s, c2 = at + d * (22f + 20f * sn) * s;
                    for (int j = 0; j < 4; j++)
                        Line(c1 + (c2 - c1) * (j / 4f + 0.06f), c1 + (c2 - c1) * ((j + 1) / 4f - 0.06f), 2f, ArcViolet.WithAlpha(0.8f * fl));
                    Polygon(c2, 3.2f * s, 4, a, ArcGold.WithAlpha(0.9f * fl * sn));
                }
                Circle(at, 26f * s * sn, ArcViolet.WithAlpha(0.14f * fl), 28);
                Arc(at, 26f * s, 2f, ArcViolet.WithAlpha(0.9f * fl * pulse), 32, rot, MathX.Tau * sn);
                Arc(at, 30f * s, 1f, ArcGold.WithAlpha(0.6f * fl), 32, -rot * 1.3f, MathX.Tau * sn);
                for (int k = 0; k < 12; k++)
                {
                    V2 d = V2.FromAngle(-rot * 1.3f + MathX.Tau * k / 12f);
                    Line(at + d * 30f * s, at + d * 33f * s, 1.2f, ArcGold.WithAlpha(0.7f * fl * sn));
                }
                float ed = Mathf.Clamp01((h - 0.05f) / 0.25f);
                V2 v0 = SigilCorner(at, s, a0, rot, sn, 0), v1 = SigilCorner(at, s, a0, rot, sn, 1), v2 = SigilCorner(at, s, a0, rot, sn, 2);
                Line(v0, v0 + (v1 - v0) * ed, 1.8f, ArcGold.WithAlpha(0.9f * fl));  // the triangle draws itself shut
                Line(v1, v1 + (v2 - v1) * ed, 1.8f, ArcGold.WithAlpha(0.9f * fl));
                Line(v2, v2 + (v0 - v2) * ed, 1.8f, ArcGold.WithAlpha(0.9f * fl));
                for (int k = 0; k < 3; k++)
                    Line(at + V2.FromAngle(rot + MathX.Tau * k / 3f + MathX.Pi / 2f) * 22f * s * ed, at, 1f, ArcViolet.WithAlpha(0.7f * fl));
                Arc(at, 7f * s, 1.4f, ArcPale.WithAlpha(0.8f * fl * sn), 16, t * 2f, MathX.Tau * 0.75f);
                DrawSigilRune(v0, 6.5f * s, rot - MathX.Pi / 4f, 0, ArcGold.WithAlpha(fl));
                DrawSigilRune(v1, 6.5f * s, rot + MathX.Tau / 3f - MathX.Pi / 4f, 1, ArcGold.WithAlpha(fl));
                DrawSigilRune(v2, 6.5f * s, rot + 2f * MathX.Tau / 3f - MathX.Pi / 4f, 2, ArcGold.WithAlpha(fl));
                Arc(at, 37f * s, 2f, ArcGold.WithAlpha(0.75f), 40, -MathX.Pi / 2f, MathX.Tau * (1f - h / Game.SigilHold));  // its time left
                return;
            }
            float v = Mathf.Clamp01((h - Game.SigilHold) / Game.SigilBreak), br = a0 + Game.SigilHold * 0.5f;  // break: shards fly out
            Arc(at, (26f + 20f * v) * s, 1.5f, ArcViolet.WithAlpha(1f - v), 32);
            for (int k = 0; k < 9; k++)
            {
                float a = br + MathX.Tau * k / 9f + 0.2f;
                Polygon(at + V2.FromAngle(a) * (18f + 40f * SigilEase(v)) * s, (3.5f * (1f - v) + 0.5f) * s, 3, a + v * 6f, (k % 3 != 0 ? ArcViolet : ArcGold).WithAlpha(1f - v));
            }
        }

        /// A corner of the bind's glyph: a rune flies there from where it was circling as the glyph snaps shut.
        static V2 SigilCorner(V2 at, float s, float a0, float rot, float sn, int k)
        {
            float ang;
            V2 from = SigilRuneAt(Game.SigilSnap, a0, k, out ang), to = V2.FromAngle(rot + MathX.Tau * k / 3f - MathX.Pi / 2f) * 22f;
            return at + (from + (to - from) * sn) * s;
        }

        /// Sanctum Sigil: a soft gold circle with the runes still up turning on its rim.
        void DrawSanctumSigil(Zone z, float t)
        {
            float age = z.Duration - z.T, grow = Mathf.Clamp01(age / 0.3f), fade = Mathf.Clamp01(z.T / 0.5f), a = grow * fade;
            float r = z.Radius * (0.7f + 0.3f * grow);
            Circle(z.Pos, r, ArcGold.WithAlpha((0.09f + 0.03f * Mathf.Sin(t * 3f)) * a), 56);
            Arc(z.Pos, r, 2f, ArcGold.WithAlpha(0.6f * a), 56);
            Arc(z.Pos, r * 0.55f, 1.2f, ArcGold.WithAlpha(0.35f * a), 40, -t * 0.4f, MathX.Tau * 0.8f);
            for (int i = 0; i < 4; i++)  // motes rising
            {
                float ph = Mathf.Repeat(t * 0.6f + i * 0.25f, 1f);
                V2 c = z.Pos + V2.FromAngle(i * 1.7f + 0.4f) * (r * 0.5f) + new V2(0f, -22f * ph);
                Circle(c, 2.2f, ArcGold.WithAlpha(Mathf.Sin(ph * MathX.Pi) * 0.8f * a), 8);
            }
            int left = (int)z.Aim;
            for (int k = 0; k < Game.SanctumRunes; k++)
                if ((left & (1 << k)) != 0)
                {
                    V2 at = Game.SanctumRune(z, k);
                    Circle(at, Game.SanctumRuneR, ArcGold.WithAlpha(0.12f * a), 16);
                    DrawRune(at, 8f, t * 1.5f + k, ArcGold.WithAlpha(a));
                }
            Arc(z.Pos, r + 5f, 2f, ArcGold.WithAlpha(0.6f * a), 56, -MathX.Pi / 2f, MathX.Tau * Mathf.Clamp01(z.T / Mathf.Max(0.01f, z.Duration)));
        }

        static readonly Rgba CrushRed = new Rgba(1f, 0.33f, 0.41f);
        readonly System.Collections.Generic.Dictionary<int, V2> crushShown = new System.Collections.Generic.Dictionary<int, V2>();
        readonly System.Collections.Generic.Dictionary<int, V2> crushShownVel = new System.Collections.Generic.Dictionary<int, V2>();
        int crushShownFrame = -1;

        /// Where a Telekinetic Crush grip is drawn: its replicated place, smoothed (it moves every tick on the host but arrives in
        /// snapshots), and how fast it's going (for its afterimages). Once a frame for each grip.
        V2 CrushShown(Zone z, out V2 vel)
        {
            V2 at;
            float dt = Time.deltaTime;
            if (crushShownFrame != Time.frameCount)
            {
                crushShownFrame = Time.frameCount;
                if (crushShown.Count > 8)
                {
                    crushShown.Clear();
                    crushShownVel.Clear();
                }
            }
            if (dt <= 0f || !crushShown.TryGetValue(z.Id, out at) || at.FartherThan(z.Pos, 300f))
                at = z.Pos;  // (the preview, or a fresh grip: straight there)
            V2 next = at + (z.Pos - at) * Mathf.Clamp01(dt * 24f);
            V2 v = dt > 0f ? (next - at) / dt : V2.Zero, pv;
            vel = crushShownVel.TryGetValue(z.Id, out pv) ? pv + (v - pv) * Mathf.Clamp01(dt * 10f) : v;
            crushShown[z.Id] = next;
            crushShownVel[z.Id] = vel;
            return next;
        }

        /// Telekinetic Crush's grip (TelekineticCrush.cs; mockup in its header): a violet ring with a turning gold halo of runes,
        /// ripples closing on a swirling core, the caster's force meter round it, the shots it has caught orbiting inside and a tether
        /// of motes back to the caster's hand. The enemies it holds glow in force. Under a quarter of the meter it flickers red.
        void DrawArcCrush(Zone z, float t)
        {
            V2 vel;
            V2 c = CrushShown(z, out vel);
            float R = z.Radius;
            Player owner = null;
            if (game != null)
                game.Players.TryGetValue(z.Owner, out owner);
            float meter = owner != null ? owner.CrushMeter : 1f;
            bool low = meter < Game.CrushMinOn;
            float flick = low ? (Mathf.Sin(t * 38f) > 0f ? 1f : 0.55f) : 1f;
            Rgba main = low ? ArcViolet.Mix(CrushRed, 0.65f) : ArcViolet;
            if (owner != null && !owner.Downed)
                DrawCrushTether(owner, c, R, t, main);
            float sp = vel.Length;
            if (sp > 150f)  // afterimages trailing a fast sweep
                for (int k = 1; k <= 3; k++)
                    Arc(c - vel * (0.02f * k), R, 2f, main.WithAlpha(0.2f * (1f - k / 4f) * flick * Mathf.Clamp01((sp - 150f) / 400f)), 40);
            GlowDisc(c, R * 1.7f, main, 0.3f * flick);
            Circle(c, R, main.WithAlpha(0.08f), 40);
            if (Ef3D)
                EfDome(c, R, R * 0.8f, main.WithAlpha(0.16f * flick));
            for (int i = 0; i < 3; i++)  // ripples closing on the middle (the old crush rings, now running all the time)
            {
                float ph = Mathf.Repeat(t * 0.8f + i / 3f, 1f);
                if (Ef3D)  // (up the inside of the dome)
                {
                    EfHoop(c, 2f + R * 0.76f * ph, R * Mathf.Sqrt(1f - ph * ph * 0.96f), 2f, main.WithAlpha(0.6f * ph * (1f - ph * ph) * 1.6f * flick), 36);
                    continue;
                }
                Arc(c, R * (1f - ph), 1.5f, main.WithAlpha(0.45f * ph * flick), 36);
            }
            for (int k = 0; k < 3; k++)  // three swirling arms
            {
                float a0 = t * 2.5f + MathX.Tau * k / 3f;
                V2 prev = c + V2.FromAngle(a0) * (R * 0.15f);
                for (int s = 1; s <= 12; s++)
                {
                    float u = s / 12f;
                    V2 at = c + V2.FromAngle(a0 + u * 1.9f) * (R * (0.15f + 0.6f * u));
                    Line(prev, at, 2f, ArcPale.WithAlpha(0.22f * flick * (0.4f + 0.6f * u)));
                    prev = at;
                }
            }
            Arc(c, R, 3f, main.WithAlpha(0.95f * flick), 48);
            Arc(c, R - 4f, 1f, ArcPale.WithAlpha(0.35f * flick), 48);
            for (int k = 0; k < 16; k++)  // the gold halo's dashes, turning the other way
                Arc(c, R + 9f, 1.6f, ArcGold.WithAlpha(0.6f * flick), 4, -t * 0.6f + MathX.Tau * k / 16f, MathX.Tau / 30f);
            for (int k = 0; k < 6; k++)  // six runes riding the halo
            {
                float a = -t * 0.7f + MathX.Tau * k / 6f;
                bool up = EfCard(c + V2.FromAngle(a) * (R + 20f), 20f + 4f * Mathf.Sin(t * 2f + k * 1.7f));
                DrawRune(c + V2.FromAngle(a) * (R + 20f), 5f * (1f + 0.15f * Mathf.Sin(t * 5f + k)), up ? Mathf.Sin(t + k) * 0.3f : a + t, ArcGold.WithAlpha(0.9f * flick));
                EfCardEnd(up);
            }
            Arc(c, R + 30f, 2f, main.WithAlpha(0.15f), 48);  // the force meter, hugging the grip
            Arc(c, R + 30f, 2.5f, (low ? CrushRed : ArcGold).WithAlpha(0.85f), 48, -MathX.Pi / 2f, MathX.Tau * Mathf.Clamp01(meter));
            bool core = EfCard(c, R * 0.8f + 12f);
            DrawRune(c, 7f + 1.5f * Mathf.Sin(t * 6f), t * 3f, ArcGold.WithAlpha(flick));
            EfCardEnd(core);
            for (int k = 0; k < 10; k++)  // motes drifting round
            {
                float a = t * (1.2f + k * 0.13f) + k, rr = R * (0.3f + 0.06f * ((k * 37) % 10));
                if (Ef3D)
                    EfUp(6f + R * 0.5f * Mathf.Repeat(k * 0.618f + t * 0.12f, 1f));
                Circle(c + V2.FromAngle(a) * rr, 1.4f, ArcPale.WithAlpha(0.7f * flick), 6);
            }
            int shots = (int)z.Aim;
            for (int k = 0; k < shots; k++)  // the shots it has caught, orbiting inside
            {
                V2 at = c + V2.FromAngle(t * 4f + MathX.Tau * k / shots) * (R * (0.25f + 0.035f * ((k * 37) % 10)));
                if (Ef3D)
                    EfUp(14f + R * 0.4f * Mathf.Repeat(k * 0.618f, 1f) + 4f * Mathf.Sin(t * 3f + k));
                GlowDisc(at, 9f, ArcGold, 0.7f);
                Circle(at, 3f, ArcGold, 8);
            }
            if (Ef3D)
                EfUp(EfHand);
            if (game == null)
                return;
            foreach (var e in game.Enemies.Values)  // what it holds, wrapped in force
            {
                if (e.Def.IsBoss || e.Def.Heavy || e.Disp.FartherThan(c, R + e.Radius * 0.4f + 6f))
                    continue;
                GlowDisc(e.Disp, e.Radius * 2.2f, ArcViolet, 0.35f);
                for (int k = 0; k < 8; k++)
                    EfHoop(e.Disp, e.Radius * (k % 2 == 0 ? 0.7f : 1.5f), e.Radius + 5f, 1.2f, ArcViolet.WithAlpha(0.8f), 3, t * 3f + MathX.Tau * k / 8f, MathX.Tau / 20f);
            }
        }

        /// The tether from the caster's hand to the grip: a soft curve that sways, and motes running down it.
        void DrawCrushTether(Player p, V2 c, float R, float t, Rgba main)
        {
            V2 hand = p.Disp + V2.FromAngle(p.Aim) * (p.Def.BodyR + 4f);
            V2 d = c - hand;
            float len = d.Length;
            if (len < R + 8f)
                return;
            V2 dir = d / len, n = new V2(-dir.Y, dir.X), end = c - dir * R;
            V2 ctl = (hand + end) * 0.5f + n * (Mathf.Sin(t * 2.7f) * 26f);
            V2 prev = hand;
            for (int s = 1; s <= 16; s++)
            {
                float u = s / 16f;
                V2 at = hand * ((1f - u) * (1f - u)) + ctl * (2f * (1f - u) * u) + end * (u * u);
                Line(prev, at, 5f, main.WithAlpha(0.16f));
                Line(prev, at, 1.2f, ArcPale.WithAlpha(0.35f));
                prev = at;
            }
            for (int i = 0; i < 18; i++)
            {
                float u = Mathf.Repeat(i / 18f + t * 0.9f, 1f), bulge = Mathf.Sin(u * MathX.Pi);
                V2 at = hand * ((1f - u) * (1f - u)) + ctl * (2f * (1f - u) * u) + end * (u * u);
                Circle(at, 1.2f + 2f * bulge, (i % 4 == 0 ? ArcGold : ArcViolet).WithAlpha(0.85f * bulge), 6);
            }
        }

        // --- The model's held things (BuildHeldDraws) ------------------------------------------

        /// Orbit Shards and Dancing Blades: an open palm with a turning glyph over it.
        void DrawHeldArcGlyph(Player p, float t, int hold)
        {
            float rot = t * 1.8f;
            Rgba c = p.Weapon.Id == WeaponId.DancingBlades ? ArcGold : ArcViolet;
            MCirc(6f, 0f, 7f, c.WithAlpha(0.14f), 14);
            for (int k = 0; k < 4; k++)  // a turning rune diamond with a bar through it
            {
                float a0 = rot + MathX.Tau * k / 4f, a1 = a0 + MathX.Tau / 4f;
                MLine(6f + Mathf.Cos(a0) * 5.5f, Mathf.Sin(a0) * 5.5f, 6f + Mathf.Cos(a1) * 5.5f, Mathf.Sin(a1) * 5.5f, 1.2f, c);
            }
            MLine(6f + Mathf.Cos(rot) * 3f, Mathf.Sin(rot) * 3f, 6f - Mathf.Cos(rot) * 3f, -Mathf.Sin(rot) * 3f, 1f, ArcPale);
            for (int k = 0; k < 6; k++)  // motes on a ring
            {
                float a = -rot * 0.7f + MathX.Tau * k / 6f;
                MCirc(6f + Mathf.Cos(a) * 9f, Mathf.Sin(a) * 9f, 0.9f, c.WithAlpha(0.8f), 6);
            }
        }

        /// Glyph Stylus: a long gold stylus with a glowing nib (gold with the Harm glyphs out, mint with the Mend ones).
        void DrawHeldGlyphStylus(Player p, float t, int hold)
        {
            bool mend;
            GlyphModeMend(p, out mend);
            Rgba nib = GlyphCol(mend);
            MLine(-4f, 0f, 18f, 0f, 3.2f, Hx(0x5a3e8a));
            MLine(-3f, 0f, 16f, 0f, 1.8f, ArcGold);
            MPoly(ArcGold, 18f, -1.8f, 24f, 0f, 18f, 1.8f);
            MCirc(25f, 0f, 2.2f, GlyphHot(mend), 8);
            MArc(25f, 0f, 4.5f + Mathf.Sin(t * 6f), 0f, MathX.Tau, 0.9f, nib.WithAlpha(0.6f));
            MCirc(-3f, 0f, 2f, ArcViolet, 8);
        }
    }
}
