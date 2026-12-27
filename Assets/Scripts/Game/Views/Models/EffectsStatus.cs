using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The elemental statuses on an enemy in the 3D view ("Living", the owner's pick, Dec 27): the element itself on the body, built from the
    /// effects' solids (EffectSolids.cs). Burning: flames climbing it, embers. Chilled: frost feathers on the floor, small crystals, mist, snow.
    /// Frozen: long crystals round the block of ice (EfIceBlock, EffectsIce.cs). Wet: a puddle, water running off. Charged: bolts crawling over it and
    /// biting the floor; wet too, it shorts out: more of them, blue-white, from the puddle's rim. Brittle: a stone crust with glowing seams, the floor cracked;
    /// its shatter throws the stones off (ElStones). Dazzled: a burst of light in its face, motes. Bleeding (no element, the same way): gashes open on its
    /// front, blood spurting in heartbeats and pooling under it, more of all three the more it bleeds;
    /// a drop circles it for each stack. Venomed: slime running off it in strands, bubbles, green fumes, the dart in its shoulder. Marked (Mark for Death): red blades
    /// turning round it and pointing in, the time left as a ring on the floor, a skull over it. Open (a perfect parry left it so): a broken gold ring
    /// standing round it, a crack down its front. An enemy's own drawing is one standing model, so what stands round it
    /// waits for DrawStatuses3D. Each grows in and dies away over ElFade s. Fewer pieces with effects off, Reduced effects or a crowd.
    /// Top-down draws its flat marks as ever (DrawEnemyStatus). Preview: ELEMROW=1 (Tools/Preview/ShotElem.cs).
    public partial class ArenaApp
    {
        const int ElBurn = 0, ElChill = 1, ElIce = 2, ElWet = 3, ElCharge = 4, ElBrittle = 5, ElDazzle = 6, ElBleed = 7, ElVenom = 8, ElMark = 9, ElOpen = 10, ElKinds = 11;
        const float ElFade = 0.22f;      // s: a status growing in, or dying away
        const int ElCrowd = 14;          // more bodies than this with a status: fewer pieces on each

        sealed class ElState { public float Seen = -1f; public float MarkAge; public readonly float[] K = new float[ElKinds]; }
        struct ElOn { public Enemy E; public V2 Pos; public float R; public ElState S; }

        readonly Dictionary<int, ElState> elStates = new Dictionary<int, ElState>();
        readonly List<ElOn> elOn = new List<ElOn>();
        readonly List<int> elGone = new List<int>();
        V2 elRight, elNear;              // on the floor: right on the screen, and toward the camera
        bool elLite;

        static readonly Rgba ElFire = Hx(0xff6a1a), ElFireHot = Hx(0xffe27a), ElFireTip = Hx(0xc81e08), ElFrost = Hx(0x9fdcff), ElFrostHot = Hx(0xf2fbff),
            ElWater = Hx(0x2f8fe8), ElWaterHot = Hx(0xa8e6ff), ElVolt = Hx(0xffe04a), ElSeam = Hx(0xe0913c), ElSeamHot = Hx(0xffc46a),
            ElLight = Hx(0xfff0b0), ElStoneLow = Hx(0x4a3a2c), ElStoneTop = Hx(0x9a7f62), ElBlood = Hx(0xc4101f), ElBloodHot = Hx(0xff5a5f), ElBloodDark = Hx(0x4a040c);

        static float ElFrac(float x) => x - Mathf.Floor(x);
        static float ElRnd(int i) => 0.5f + 0.5f * EfNoise(i * 37 + 11);
        int ElN(int n) => elLite ? (n + 1) / 2 : n;
        static bool ElHas(Enemy e, int kind)
        {
            switch (kind)
            {
                case ElBurn: return e.Burning;
                case ElChill: return e.Chilled && !e.Frozen;
                case ElWet: return e.Wet;
                case ElCharge: return e.Charged;
                case ElBrittle: return e.Brittle;
                case ElDazzle: return e.Dazzled;
                case ElBleed: return e.Bleeding || e.BleedStacks > 0;
                case ElVenom: return e.Venomed;
                case ElMark: return e.Marked;
                case ElOpen: return e.Open;
                default: return e.Frozen;
            }
        }

        /// The 3D view: e's elemental statuses wait for DrawStatuses3D, and `col` is tinted for them. False in Top-down (its flat marks are drawn instead).
        bool ElStand(Enemy e, V2 pos, float r, ref Rgba col, float t)
        {
            if (!Ef3D)
                return false;
            bool any = false;
            for (int k = 0; k < ElKinds; k++)
                any |= ElHas(e, k);
            if (!elStates.TryGetValue(e.Id, out var s))
            {
                if (!any)
                    return true;
                elStates[e.Id] = s = new ElState();
            }
            float step = s.Seen < 0f ? 0f : Mathf.Clamp(t - s.Seen, 0f, 0.1f) / ElFade;
            s.Seen = t;
            for (int k = 0; k < ElKinds; k++)
            {
                s.K[k] = Mathf.Clamp01(s.K[k] + (ElHas(e, k) ? step : -step));
                any |= s.K[k] > 0f;
            }
            if (!any)
            {
                elStates.Remove(e.Id);
                return true;
            }
            if (e.Marked)
                s.MarkAge = MarkAge(e, t);
            col = col.Mix(VenomBody, (fxReduced ? 0.55f : 0.55f + 0.08f * Mathf.Sin(t * 4.5f + e.Id)) * s.K[ElVenom]);
            col = col.Mix(MarkRed, 0.2f * s.K[ElMark]);
            col = col.Mix(ElBlood, 0.28f * s.K[ElBleed]);
            col = col.Mix(ElFrost, 0.42f * s.K[ElChill]);
            col = col.Mix(ElWater, 0.42f * s.K[ElWet]);
            col = col.Mix(ElSeam, 0.45f * s.K[ElBrittle]);
            col = col.Mix(ElLight, 0.35f * s.K[ElDazzle]);
            col = col.Mix(ElFire, (0.38f + (fxReduced ? 0f : 0.12f * Mathf.Sin(t * 15f + e.Id))) * s.K[ElBurn]);
            col = col.Mix(e.Wet ? ShortColor : ElVolt, (0.22f + (!fxReduced && Mathf.Sin(t * 37f + e.Id) > 0.6f ? 0.3f : 0f)) * s.K[ElCharge]);
            float w = r * 2.5f;
            if (!PvOffScreen(pos.X - w, pos.Y - w, 0f, pos.X + w, pos.Y + w, r * 3f))
                elOn.Add(new ElOn { E = e, Pos = pos, R = r, S = s });
            return true;
        }

        void DrawStatuses3D(float t)
        {
            if (elOn.Count == 0)
            {
                if (elStates.Count > 0)
                    ElPrune(t);
                return;
            }
            elLite = !fxOn || fxReduced || elOn.Count > ElCrowd;
            elRight = new V2(pvRight.x, pvRight.y).Normalized();
            elNear = new V2(-pvFwd.x, -pvFwd.y).Normalized();
            foreach (var o in elOn)
            {
                PvAloft(LiftOf(o.E));  // (thrown in the air: what's on the body goes with it, what's on the floor waits)
                EfBegin(o.Pos, EfHand);
                float H = o.R * 1.95f;
                var k = o.S.K;
                bool floor = pvAloft < 4f;
                // what lies on the floor first, so one element's never covers another's body
                if (k[ElWet] > 0f && floor) ElPuddle(o.Pos, o.R, k[ElWet], t);
                if (k[ElBleed] > 0f && floor) ElBloodPool(o.Pos, o.R, o.E.Id, ElBleedOf(o.E), k[ElBleed], t);
                if (k[ElVenom] > 0f && floor) ElSlime(o.Pos, o.R, o.E.Id, k[ElVenom], t);
                if (k[ElBurn] > 0f) ElFlames(o.Pos, o.R, H, o.E.Id, k[ElBurn], floor, t);
                if (k[ElIce] > 0f && !LeapCaged(o.E) && !(fxOn && (bfStates.ContainsKey(o.E.Id) || tombStates.ContainsKey(o.E.Id)))) ElFrozen(o.Pos, o.R, H, o.E.Id, k[ElIce], floor, t);  // (a Blood Freeze and a Glacial Tomb have their own ice)
                if (k[ElChill] > 0f) ElChilled(o.Pos, o.R, H, o.E.Id, k[ElChill], floor, t);
                if (k[ElBrittle] > 0f) ElCrust(o.Pos, o.R, H, o.E.Id, k[ElBrittle], floor, t);
                if (k[ElWet] > 0f) ElDrops(o.Pos, o.R, H, k[ElWet], floor, t);
                if (k[ElCharge] > 0f) ElBolts(o.Pos, o.R, H, o.E.Id, k[ElCharge], floor, o.E.Wet, t);
                if (k[ElBleed] > 0f) ElWounds(o.Pos, o.R, H, o.E.Id, ElBleedOf(o.E), k[ElBleed], floor, t);
                if (o.E.BleedStacks > 0) ElStacks(o.Pos, o.R, H, o.E.Id, o.E.BleedStacks, t);
                if (k[ElVenom] > 0f) ElOoze(o.Pos, o.R, H, o.E.Id, k[ElVenom], dartStuck.Contains(o.E.Id), t);
                if (k[ElDazzle] > 0f) ElGlare(o.Pos, o.R, H, k[ElDazzle], floor, t);
                if (k[ElMark] > 0f) ElReticle(o.Pos, o.R, H, o.S.MarkAge, k[ElMark], o.E.Flash > 0f, floor, t);
                if (k[ElOpen] > 0f) ElOpened(o.Pos, o.R, H, k[ElOpen], t);
                EfEnd();
                PvAloft(0f);
            }
            elOn.Clear();
            if (elStates.Count > 80)
                ElPrune(t);
        }

        /// Enemies gone (or not drawn) for a second lose their state.
        void ElPrune(float t)
        {
            elGone.Clear();
            foreach (var kv in elStates)
                if (Mathf.Abs(t - kv.Value.Seen) > 1f)
                    elGone.Add(kv.Key);
            foreach (int id in elGone)
                elStates.Remove(id);
        }

        /// A soft pool of light on the floor.
        void ElPool(V2 p, float r, Rgba c, float a)
        {
            EfDown();
            GlowDisc(p, r, c, a);
            EfUp();
        }

        void ElFlames(V2 p, float r, float H, int id, float k, bool floor, float t)
        {
            if (floor)
            {
                EfDown(); Circle(p, r * 1.25f, new Rgba(0.05f, 0.02f, 0.01f, 0.6f * k), 28); EfUp();
                ElPool(p, r * 3f, ElFire, (0.6f + (fxReduced ? 0f : 0.1f * Mathf.Sin(t * 13f + id))) * k);
            }
            int n = ElN(11);
            float z = pvAloft, wide = n < 11 ? 1.4f : 1f;
            for (int i = 0; i < n; i++)  // round its feet, licking up its sides
            {
                float up = (0.8f + 0.3f * Mathf.Sin(t * 7f + i * 2.1f)) * k;
                V2 at = p + V2.FromAngle(i * MathX.Tau / n + 0.3f) * (r * 1.12f);
                EfFlame(at, z, r * 0.85f * wide, H * 1.05f * up, ElFire.WithAlpha(0.8f), ElFireTip.WithAlpha(0.55f), t, i + id);
                EfFlame(at, z, r * 0.46f * wide, H * 0.6f * up, ElFireHot.WithAlpha(0.95f), ElFire.WithAlpha(0.7f), t, i + id + 0.5f);
            }
            for (int i = 0; i < 4; i++)  // off its shoulders and head
                EfFlame(p + elRight * ((i - 1.5f) * r * 0.55f) + elNear * (r * 0.1f), z + H * (i == 1 || i == 2 ? 0.82f : 0.6f), r * 0.7f, H * 0.7f * (0.8f + 0.2f * Mathf.Sin(t * 9f + i)) * k,
                    ElFireHot.Mix(ElFire, 0.45f).WithAlpha(0.85f), Hx(0xe03a0a, 0.6f), t, i * 3 + id);
            for (int i = 0, m = ElN(10); i < m; i++)  // embers
            {
                float f = ElFrac(t * 0.8f + ElRnd(i));
                EfBall(p + V2.FromAngle(i * 2.4f + f * 1.5f) * (r * (1.05f + 0.35f * f)), z + H * (0.4f + 1.2f * f), 1.5f * (1f - f) + 0.5f, ElFireHot.Mix(ElFire, f).WithAlpha((1f - f * f) * k), 6);
            }
            if (elLite)
                return;
            for (int i = 0; i < 3; i++)  // smoke
            {
                float f = ElFrac(t * 0.45f + i / 3f);
                EfPuff(p + elRight * (5f * Mathf.Sin(t + i * 2f)), z + H * (1.1f + 0.7f * f), r * (0.35f + 0.5f * f), new Rgba(0.16f, 0.13f, 0.12f, 0.35f * (1f - f) * k));
            }
        }

        void ElChilled(V2 p, float r, float H, int id, float k, bool floor, float t)
        {
            if (floor)
            {
                ElPool(p, r * 2.4f, ElFrost, 0.54f * k);
                ElFeathers(p, r * 1.9f * k, id, ElFrostHot, 0.65f);
                for (int i = 0; i < 6; i++)
                {
                    float a = i * MathX.Tau / 6f + id * 0.7f;
                    EfIceSpike(p + V2.FromAngle(a) * (r * 1.1f), r * (0.55f + 0.25f * EfNoise(i * 7 + id)) * k, a, 0.9f, i + id, Hx(0x5fa8d8), ElFrostHot);
                }
                for (int i = 0, m = ElN(7); i < m; i++)  // mist
                    EfPuff(p + V2.FromAngle(i * MathX.Tau / m + t * 0.35f) * (r * 1.15f), r * (0.35f + 0.15f * Mathf.Sin(t * 1.3f + i)), r * 0.55f, ElFrost.WithAlpha(0.2f * k));
            }
            for (int i = 0, m = ElN(12); i < m; i++)  // snow
            {
                float f = ElFrac(t * 0.4f + ElRnd(i));
                EfBall(p + V2.FromAngle(i * 2.4f + t * 0.6f) * (r * (0.8f + 0.5f * ElRnd(i + 40))), pvAloft + H * 1.35f * (1f - f), 1.25f, ElFrostHot.WithAlpha(0.95f * Mathf.Sin(f * MathX.Pi) * k), 6);
            }
        }

        /// Round the block of ice (DrawFrozen3D): frost, crystals bursting out (short ones in front, so you see who's in it), glints.
        void ElFrozen(V2 p, float r, float H, int id, float k, bool floor, float t)
        {
            if (floor)
            {
                ElPool(p, r * 3f, IceColor, 0.6f * k);
                ElFeathers(p, r * 2.4f * k, id, ElFrostHot, 0.8f);
            }
            for (int i = 0, m = ElN(9); i < m; i++)
            {
                float a = i * MathX.Tau / m + id * 0.4f;
                V2 d = V2.FromAngle(a);
                EfIceSpike(p + d * (r * 1.45f), r * (d.Dot(elNear) > 0.2f ? 0.75f : 1.2f) * (1f + 0.35f * EfNoise(i * 11 + id)) * EaseOut3(k), a, 0.95f, i * 3 + id, Hx(0x3f8fd0), Rgba.White);
            }
            if (elLite)
                return;
            for (int i = 0; i < 4; i++)
                ElStar(p + elRight * ((i - 1.5f) * r * 0.6f) + elNear * (r * 0.8f), pvAloft + H * (0.35f + 0.2f * i), r * 0.45f * Mathf.Sin(ElFrac(t * 0.7f + i * 0.27f) * MathX.Pi) * k, Rgba.White);
        }

        void ElPuddle(V2 p, float r, float k, float t)
        {
            EfDown();
            float R = r * 1.62f * EaseOut3(k);
            Circle(p, R * 1.08f, Hx(0x0d3f78, 0.75f * k), 40);
            Circle(p, R, Hx(0x1f6fc0, 0.6f * k), 40);
            Arc(p, R, 1.6f, ElWaterHot.WithAlpha(0.65f * k), 30, 3.5f, 2f);
            for (int i = 0; i < 3; i++)  // rings spreading
            {
                float f = ElFrac(t * 0.8f + i / 3f);
                Arc(p, R * (0.5f + 0.5f * f), 1.5f, ElWaterHot.WithAlpha(0.8f * (1f - f) * k), 36);
            }
            EfUp();
        }

        void ElDrops(V2 p, float r, float H, float k, bool floor, float t)
        {
            for (int i = 0, m = ElN(12); i < m; i++)  // running down it, longer as they fall
            {
                float f = ElFrac(t * 1.3f + i * 0.47f), z = pvAloft + H * 0.95f * (1f - f * f);
                V2 at = p + V2.FromAngle(i * MathX.Tau / m + 0.2f) * (r * (0.75f + 0.25f * f));
                EfStick(EfV(at, z + 4f + 9f * f), EfV(at, z), 0.6f, 2.8f, ElWaterHot.WithAlpha(0.3f * k), ElWaterHot.Mix(ElWater, 0.35f).WithAlpha(0.95f * k));
                EfBall(at, Mathf.Max(1.2f, z), 1.9f, ElWaterHot.Mix(ElWater, 0.25f).WithAlpha(k), 8);
            }
            if (!floor || elLite)
                return;
            for (int i = 0; i < 9; i++)  // splashes
            {
                float f = ElFrac(t * 1.6f + (i % 3) * 0.33f);
                EfBall(p + V2.FromAngle(i * MathX.Tau / 9f + 0.5f) * (r * (1.1f + 0.5f * f)), EfArcUp(f, 0f, r * 0.55f), 1.7f * (1f - 0.5f * f), ElWaterHot.WithAlpha((1f - f * 0.7f) * k), 6);
            }
        }

        /// `wet`: shorting out.
        void ElBolts(V2 p, float r, float H, int id, float k, bool floor, bool wet, float t)
        {
            int hop = Mathf.FloorToInt(t * (fxReduced ? 3f : 11f)) * 31 + id;
            Rgba c = wet ? ShortColor : ElVolt;
            float z = pvAloft;
            if (floor)
                ElPool(p, r * 2.6f, c, (0.45f + (fxReduced ? 0f : 0.2f * Mathf.Abs(EfNoise(hop)))) * k);
            for (int i = 0, m = ElN(wet ? 7 : 5); i < m; i++)  // over the body
            {
                float a = MathX.Pi * EfNoise(hop + i * 17), b = a + 1.6f + 0.6f * EfNoise(hop + i * 5), u = (i + 0.5f) / m;
                EfBolt(EfV(p + V2.FromAngle(a) * (r * 0.95f), z + H * (0.1f + 0.75f * u)), EfV(p + V2.FromAngle(b) * (r * 0.95f), z + H * (0.3f + 0.7f * u)), 1.5f, r * 0.24f, c.WithAlpha(0.4f * k), Rgba.White.WithAlpha(k), hop + i, 6);
            }
            for (int i = 0, m = floor ? ElN(wet ? 5 : 3) : 0; i < m; i++)  // to the floor
            {
                V2 d = V2.FromAngle(MathX.Pi * EfNoise(hop + i * 41 + 3)), f = p + d * (r * (wet ? 1.62f : 1.95f));
                EfBolt(EfV(p + d * (r * 0.6f), H * 0.6f), EfV(f, 1f), 1.6f, r * 0.22f, c.WithAlpha(0.45f * k), Rgba.White.WithAlpha(k), hop + i * 7, 6);
                EfPuff(f, 3f, r * 0.3f, c.WithAlpha(0.4f * k));
            }
            for (int i = 0, m = ElN(9); i < m; i++)  // sparks
            {
                float f = ElFrac(t * 1.9f + i * 0.37f), h = z + EfArcUp(f, H * 0.5f, r * 0.5f);
                V2 d = V2.FromAngle(i * 2.4f);
                EfStick(EfV(p + d * (r * (0.8f + f)), h), EfV(p + d * (r * (0.95f + f)), h - 2.5f), 1.1f, 0.5f, Rgba.White.WithAlpha((1f - f) * k), c.WithAlpha((1f - f) * k));
            }
        }

        void ElCrust(V2 p, float r, float H, int id, float k, bool floor, float t)
        {
            if (floor)
                ElCracks(p, r * 2f * k, id, k, t);
            for (int i = 0, m = ElN(11); i < m; i++)  // stones over its body, glowing seams between them
            {
                float u = i / (float)m, z = pvAloft + H * (0.14f + 0.82f * u), n = EfNoise(i * 13 + id);
                V2 d = V2.FromAngle(i * 2.4f + id), at = p + d * (r * (0.88f - 0.25f * u));
                var tip = EfV(at + d * (r * 0.38f * k), z + r * (0.28f + 0.1f * n) * k);
                EfCrystal(EfV(at - d * (r * 0.1f), z - r * 0.18f), tip, r * (0.27f + 0.06f * n) * k, ElStoneLow, ElStoneTop, 0.5f, 0.9f, 0.5f, 5);
                if (i % 2 == 0)
                    EfStick(EfV(at + d * (r * 0.2f), z - r * 0.2f), tip, 1.4f, 0.8f, ElSeamHot.WithAlpha((0.75f + 0.25f * Mathf.Sin(t * 4f + i)) * k), ElSeam.WithAlpha(k));
            }
            if (elLite || !floor)
                return;
            for (int i = 0; i < 8; i++)  // chips falling off
            {
                float f = ElFrac(t * 0.9f + ElRnd(i));
                EfShard(EfV(p + V2.FromAngle(i * 2.1f + 1f) * (r * (0.9f + 0.6f * f)), EfArcUp(f, H * 0.6f, r * 0.3f) + 1f), r * 0.17f * k, t * 4f + i, Hx(0xa88c6c), 0.7f);
            }
            for (int i = 0; i < 5; i++)  // dust
                EfPuff(p + V2.FromAngle(i * 1.26f + t * 0.2f) * (r * 1.2f), r * 0.25f, r * 0.45f, Hx(0x8a7258, 0.22f * k));
        }

        void ElGlare(V2 p, float r, float H, float k, bool floor, float t)
        {
            float z = pvAloft;
            if (floor)
            {
                ElPool(p, r * 2.9f, ElLight, 0.6f * k);
                EfPillar(p, r * 2.4f, H * 1.9f, ElLight.WithAlpha(0.28f * k));
            }
            EfPuff(p, z + H * 0.95f, r * 1.1f, ElLight.WithAlpha(0.55f * k));
            V2 face = p + elNear * (r * 0.7f);
            float R = r * 1.9f * k * (fxReduced ? 0.9f : 0.9f + 0.1f * Mathf.Sin(t * 11f));
            bool card = EfCard(face, z + H * 0.85f);
            for (int i = 0; i < 12; i++)  // the burst in its face, turning
            {
                V2 d = V2.FromAngle(t * 0.8f + i * MathX.Tau / 12f), s = d.Orthogonal() * (R * 0.055f);
                VTri(face + s, Rgba.White.WithAlpha(0.85f * k), face - s, Rgba.White.WithAlpha(0.85f * k), face + d * (R * (i % 2 == 0 ? 1f : 0.62f)), ElLight.WithAlpha(0f));
            }
            Circle(face, R * 0.16f, Rgba.White.WithAlpha(k), 16);
            EfCardEnd(card);
            for (int i = 0, m = ElN(6); i < m; i++)
                ElStar(p + V2.FromAngle(t * 1.6f + i * MathX.Tau / m) * (r * 1.35f), z + H * (0.45f + 0.25f * Mathf.Sin(i * 2f + t)), r * 0.42f * Mathf.Sin(ElFrac(t * 1.4f + i * 0.31f) * MathX.Pi) * k, Rgba.White);
        }

        /// How badly it bleeds, 0 to 1: its stacked hits.
        static float ElBleedOf(Enemy e) => Mathf.Clamp01(Mathf.Max(e.BleedHits, e.BleedStacks) / Game.MaxBleed);

        /// Its heartbeat, 0 to 1: two quick knocks, then a rest.
        static float ElBeat(float t)
        {
            float f = ElFrac(t * 1.15f);
            return Mathf.Max(Mathf.Clamp01(1f - f / 0.18f), 0.7f * Mathf.Clamp01(1f - Mathf.Abs(f - 0.28f) / 0.12f));
        }

        void ElBloodPool(V2 p, float r, int id, float bad, float k, float t)
        {
            float R = r * (0.95f + 0.45f * bad) * EaseOut3(k);
            EfDown();
            for (int pass = 0; pass < 2; pass++)  // a dark rim, then the blood: lobes, not a round disc
            {
                Rgba c = pass == 0 ? ElBloodDark.WithAlpha(0.9f * k) : ElBlood.Mix(ElBloodDark, 0.62f).WithAlpha(k);
                float grow = pass == 0 ? 1.8f : 0f;
                Circle(p, R * 0.85f + grow, c, 32);
                for (int i = 0; i < 7; i++)
                {
                    float n = ElRnd(i + id * 3);
                    Circle(p + V2.FromAngle(i * MathX.Tau / 7f + n + id) * (R * (0.62f + 0.22f * n)), R * (0.24f + 0.16f * n) + grow, c, 18);
                }
                for (int i = 0, m = 3 + Mathf.RoundToInt(4f * bad); i < m; i++)  // spatter round it
                {
                    float n = ElRnd(i * 7 + id);
                    Circle(p + V2.FromAngle(i * 2.4f + id * 1.3f) * (R * (1.25f + 0.4f * n)), r * (0.06f + 0.08f * n) + grow * 0.5f, c, 10);
                }
            }
            Arc(p, R * 0.72f, 1.6f, ElBloodHot.WithAlpha(0.55f * k), 24, 3.5f, 1.5f);  // the light on it
            float f = ElFrac(t * 1.15f);
            Arc(p, R * (0.3f + 0.5f * f), 1.3f, ElBloodHot.WithAlpha(0.5f * (1f - f) * k), 28);
            EfUp();
        }

        /// Gashes on its near side, drops running from them, spurts on each heartbeat.
        void ElWounds(V2 p, float r, float H, int id, float bad, float k, bool floor, float t)
        {
            float z = pvAloft, beat = fxReduced ? 0.3f : ElBeat(t + id * 0.13f);
            V2 near = p + elNear * (r * 0.75f);
            int cuts = 1 + Mathf.RoundToInt(2f * bad);
            bool card = EfCard(near, z + H * 0.55f);
            for (int i = 0; i < cuts; i++)
            {
                V2 d = V2.FromAngle(-0.62f + 0.12f * EfNoise(id + i)), s = d.Orthogonal(), m = near + s * ((i - (cuts - 1) * 0.5f) * r * 0.34f) + d * (r * 0.12f * EfNoise(i * 5 + id));
                float len = r * (0.44f + 0.08f * EfNoise(i * 3 + id)) * k, w = r * (0.06f + 0.015f * beat);
                ElGash(m, d, s, len, w * 1.7f, ElBloodDark.WithAlpha(k));
                ElGash(m, d, s, len * 0.92f, w, ElBlood.Mix(ElBloodHot, 0.15f + 0.5f * beat).WithAlpha(k));
            }
            EfCardEnd(card);
            for (int i = 0, m = ElN(3 + Mathf.RoundToInt(4f * bad)); i < m; i++)  // drops falling, long as they go
            {
                float f = ElFrac(t * 1.2f + ElRnd(i + id)), h = z + H * (0.35f + 0.35f * ElRnd(i + 20)) * (1f - f * f);
                V2 at = p + elNear * (r * (0.75f + 0.3f * ElRnd(i + 50))) + elRight * (r * (1.5f * ElFrac(i * 0.618f + id * 0.3f) - 0.75f));
                EfStick(EfV(at, h + 3f + 7f * f), EfV(at, h), 0.5f, 2.2f, ElBlood.WithAlpha(0.4f * k), ElBlood.WithAlpha(k));
                EfBall(at, Mathf.Max(1.2f, h), 1.5f, ElBlood.Mix(ElBloodDark, 0.2f).WithAlpha(k), 8);
            }
            if (!floor || elLite)
                return;
            float g = ElFrac((t + id * 0.13f) * 1.15f) / 0.75f;  // a spurt, thrown on the beat
            for (int i = 0, m = 4 + Mathf.RoundToInt(6f * bad); g < 1f && i < m; i++)
            {
                float n = ElRnd(i * 3 + Mathf.FloorToInt((t + id * 0.13f) * 1.15f));
                V2 d = (elNear + elRight * (1.8f * EfNoise(i * 11 + id))).Normalized();
                EfBall(p + d * (r * (0.8f + (0.5f + 0.7f * n) * g)), Mathf.Max(1f, EfArcUp(g, H * 0.55f, r * (0.3f + 0.5f * n))), (1.2f + 1.3f * n) * (1f - 0.4f * g), ElBlood.Mix(ElBloodHot, 0.4f * (1f - g)).WithAlpha(k * (1f - g * g * 0.6f)), 7);
            }
        }

        /// Its bleed stacks: a drop each, circling its body, closer and faster as they build toward the Needle Swarm's burst; one short of it they throb (as Top-down's DrawBleedDrops).
        void ElStacks(V2 p, float r, float H, int id, int n, float t)
        {
            float k = (float)n / Game.BleedBurstAt, z = pvAloft + H * 0.55f, ring = r * (1.55f - 0.25f * k);
            bool primed = n >= Game.BleedBurstAt - 1;
            float s = Mathf.Clamp(r * 0.17f, 2.4f, 5f) * (primed ? 1f + 0.35f * Mathf.Abs(Mathf.Sin(t * (fxReduced ? 4f : 12f))) : 1f);
            for (int i = 0; i < n; i++)
            {
                float a = t * (2f + 3f * k) + MathX.Tau * i / Game.BleedBurstAt + id;
                V2 at = p + V2.FromAngle(a) * ring, tail = p + V2.FromAngle(a - 0.42f) * ring;
                EfStick(EfV(tail, z), EfV(at, z), 0.3f, s * 1.7f, ElBloodDark.WithAlpha(0.5f), ElBlood);
                EfBall(at, z, s, primed ? ElBlood.Mix(ElBloodHot, 0.35f) : ElBlood.Mix(ElBloodDark, 0.25f), 10);
            }
        }

        /// A slash: a sliver, thick in its middle.
        void ElGash(V2 m, V2 d, V2 s, float len, float w, Rgba c)
        {
            VTri(m - d * len, c, m + s * w, c, m - s * w, c);
            VTri(m + d * len, c, m + s * w, c, m - s * w, c);
        }

        /// Under a venomed enemy: a patch of slime, bubbles swelling and bursting in it.
        void ElSlime(V2 p, float r, int id, float k, float t)
        {
            ElPool(p, r * 2.5f, VenomGlow, 0.38f * k);
            float R = r * 1.25f * EaseOut3(k);
            EfDown();
            for (int pass = 0; pass < 2; pass++)
            {
                Rgba c = pass == 0 ? VenomDark.WithAlpha(0.92f * k) : VenomDeep.Mix(VenomGreen, 0.3f).WithAlpha(k);
                float grow = pass == 0 ? 1.8f : 0f;
                Circle(p, R * 0.8f + grow, c, 28);
                for (int i = 0; i < 8; i++)
                {
                    float n = ElRnd(i * 5 + id);
                    Circle(p + V2.FromAngle(i * MathX.Tau / 8f + 0.5f * n + id) * (R * (0.66f + 0.24f * n)), R * (0.2f + 0.12f * n) + grow, c, 16);
                }
            }
            for (int i = 0, m = ElN(5); i < m; i++)
            {
                float f = ElFrac(t * 0.7f + ElRnd(i + id)), br = r * 0.2f * Mathf.Min(1f, f / 0.7f);
                V2 at = p + V2.FromAngle(i * 2.4f + id) * (R * (0.75f + 0.25f * ElRnd(i + 9)));
                if (f < 0.75f)
                    Circle(at, br, VenomGreen.WithAlpha(0.75f * k), 12);
                Arc(at, f < 0.75f ? br : br * (1f + 2.4f * (f - 0.75f)), 1.2f, VenomLime.WithAlpha((f < 0.75f ? 0.9f : 3.6f * (1f - f)) * k), 14);
            }
            EfUp();
        }

        /// The venom on its body: strands of slime letting go, bubbles rising off it and popping, fumes, and the dart that started it.
        void ElOoze(V2 p, float r, float H, int id, float k, bool dart, float t)
        {
            float z = pvAloft;
            for (int i = 0, m = ElN(9); i < m; i++)  // it hangs, stretches, then drops
            {
                float f = ElFrac(t * 0.65f + ElRnd(i + id)), top = z + H * (0.5f + 0.35f * ElRnd(i + 30)), hang = Mathf.Min(1f, f / 0.6f), drop = Mathf.Max(0f, (f - 0.6f) / 0.4f);
                V2 at = p + V2.FromAngle(i * MathX.Tau / m + 0.4f * ElRnd(i)) * (r * 0.98f);
                float low = Mathf.Max(z + 1.2f, top - H * 0.28f * hang - H * 0.8f * drop * drop), high = Mathf.Lerp(top, low + 5f, drop);
                EfStick(EfV(at, high), EfV(at, low), 1.6f * (1f - 0.6f * drop), 2.6f, VenomGreen.WithAlpha(0.75f * k), VenomGreen.WithAlpha(0.95f * k));
                EfBall(at, low, r * 0.12f * (0.6f + 0.4f * hang), VenomGreen.Mix(VenomLime, 0.3f).WithAlpha(k), 8);
            }
            for (int i = 0, m = ElN(7); i < m; i++)  // bubbles
            {
                float f = ElFrac(t * 0.6f + i / (float)m + 0.21f * id), br = r * (0.1f + 0.13f * f);
                V2 at = p + V2.FromAngle(i * 2.4f + id) * (r * 0.8f) + elRight * (r * 0.12f * Mathf.Sin(t * 4f + i * 1.7f));
                float h = z + H * (0.55f + 0.95f * f);
                if (f < 0.88f)
                {
                    EfBall(at, h, br, VenomGreen.WithAlpha(0.5f * k), 10);
                    EfBall(at + elNear * (br * 0.5f) - elRight * (br * 0.35f), h + br * 0.5f, br * 0.28f, Rgba.White.WithAlpha(0.85f * k), 6);
                }
                else
                    ElStar(at, h, br * 0.9f, VenomLime.WithAlpha((1f - f) / 0.12f * k));
            }
            if (dart)
            {
                V2 side = (elNear * 0.5f - elRight).Normalized(), at = p + side * (r * 0.55f);
                float h = z + H * 0.72f, len = r * 0.95f;
                Vector3 tip = EfV(at, h), tail = EfV(at + side * (len * 0.75f), h + len * 0.6f), end = EfV(at + side * (len * 1.05f), h + len * 0.84f);
                EfStick(tip, tail, 2f, 2f, DartSteel.WithAlpha(k), Rgba.White.WithAlpha(k));
                EfStick(tail, end, 2f, 7f, DartFletch.WithAlpha(k), VenomLime.WithAlpha(k));
                EfBall(at, h, r * 0.13f, VenomLime.WithAlpha(k), 8);
            }
            if (elLite)
                return;
            for (int i = 0; i < 5; i++)  // fumes
            {
                float f = ElFrac(t * 0.35f + i * 0.2f);
                EfPuff(p + V2.FromAngle(i * 2.4f + t * 0.5f) * (r * (0.7f + 0.4f * f)), z + H * (0.3f + 1.1f * f), r * (0.35f + 0.45f * f), VenomGlow.WithAlpha(0.2f * Mathf.Sin(f * MathX.Pi) * k));
            }
        }

        /// Mark for Death: blades turning round it, snapping in as it lands and again at each hit; the time left in a ring round its feet; a skull. It blinks through its last second.
        void ElReticle(V2 p, float r, float H, float age, float k, bool hit, bool floor, float t)
        {
            float rem = Mathf.Clamp01(1f - age / MarkLife), z = pvAloft;
            k *= rem > 0.17f || fxReduced || MathX.Fmod(t, 0.2f) < 0.1f ? 1f : 0.3f;
            float sc = (age < MarkSnap ? 2.4f - 1.4f * EaseOut3(age / MarkSnap) : 1f) + (hit ? 0.15f : 0f), R = r * 1.7f * sc;
            Rgba dark = MarkRed.Mix(new Rgba(0.15f, 0f, 0.02f), 0.6f), hot = MarkRed.Mix(Rgba.White, hit ? 0.5f : 0.15f);
            if (floor)
            {
                ElPool(p, r * 2.6f, MarkRed, 0.4f * k);
                EfDown();
                IndRing(p, r * 1.85f, 2f, dark.WithAlpha(0.6f * k), 3.2f, hot.WithAlpha(k), rem, 40, elNear.Angle - MathX.Pi * rem);  // time left, its last on your side of the body
                EfUp();
            }
            for (int i = 0; i < 4; i++)
            {
                float a = t * 0.9f + i * MathX.Pi / 2f, h = z + H * 0.5f;
                V2 d = V2.FromAngle(a);
                EfHoop(p, h, R, 2.2f, MarkRed.WithAlpha(0.9f * k), 8, a + 0.3f, MathX.Pi / 2f - 0.6f);
                EfCrystal(EfV(p + d * (R + r * 0.45f), h), EfV(p + d * (R - r * 0.42f), h), r * 0.17f, dark.WithAlpha(k), (hit ? hot : MarkRed.Mix(dark, 0.4f)).WithAlpha(k), 0.35f, 0.3f, 0.25f, 4);
            }
            ElSkull(p, z + H * 1.5f + r * 0.08f * Mathf.Sin(t * 3f), Mathf.Clamp(r * 0.4f, 6f, 15f) * (age < 0.3f ? EaseOut3(age / 0.3f) : 1f), k, hit);
        }

        /// Left open by a perfect parry (DrawOpenMark, SkillLook.cs, is Top-down's): a broken gold ring standing round it, its pieces turning, and a crack down its near side.
        void ElOpened(V2 p, float r, float H, float k, float t)
        {
            float z = pvAloft, beat = (fxReduced ? 0.9f : 0.75f + 0.25f * Mathf.Sin(t * 11f)) * k, h = Mathf.Clamp(r * 0.5f, 7f, 16f) * k;
            for (int i = 0; i < 4; i++)
                IndBand(p, r + 7f + (i % 2 == 0 ? 2.5f : 0f), 2.6f, t * 1.6f + i * MathX.Pi / 2f, 0.95f, z + 1.5f, z + 1.5f + h, OpenGold.WithAlpha(beat), OpenGold.Mix(Rgba.White, 0.5f).WithAlpha(beat));
            V2 near = p + elNear * (r * 0.8f);
            bool card = EfCard(near, z + H * 0.55f);
            float c = Mathf.Min(r * 0.8f, 34f), w = Mathf.Clamp(c * 0.13f, 2f, 4.5f);  // (a boss's stays on its chest)
            DrawOpenCrack(near, c, w + 2f, new Rgba(0.2f, 0.1f, 0f, 0.7f * k));
            DrawOpenCrack(near, c, w, OpenGold.WithAlpha(beat));
            EfCardEnd(card);
        }

        /// A skull looking at you, its eyes flaring at a hit.
        void ElSkull(V2 p, float z, float s, float k, bool hit)
        {
            if (s < 0.5f)
                return;
            Rgba bone = MarkBone.WithAlpha(k), socket = new Rgba(0.06f, 0.02f, 0.03f, k);
            EfPuff(p, z, s * 2.2f, MarkRed.WithAlpha((hit ? 0.55f : 0.28f) * k));
            EfBall(p + elNear * (s * 0.3f), z - s * 0.72f, s * 0.6f, MarkBone.Mix(socket, 0.25f).WithAlpha(k), 12);  // jaw
            EfBall(p, z, s, bone, 16);
            for (int i = -1; i <= 1; i++)  // teeth
                EfStick(EfV(p + elNear * (s * 0.85f) + elRight * (i * s * 0.22f), z - s * 0.55f), EfV(p + elNear * (s * 0.85f) + elRight * (i * s * 0.22f), z - s * 0.95f), s * 0.07f, s * 0.07f, socket, socket);
            for (int i = -1; i <= 1; i += 2)
            {
                EfBall(p + elNear * (s * 0.72f) + elRight * (i * s * 0.4f), z + s * 0.12f, s * 0.33f, socket, 10);
                EfBall(p + elNear * (s * 0.98f) + elRight * (i * s * 0.4f), z + s * 0.2f, s * (hit ? 0.26f : 0.17f), MarkRed.Mix(Rgba.White, hit ? 0.5f : 0.2f).WithAlpha(k), 8);
            }
        }

        /// Frost growing over the floor: branching feathers.
        void ElFeathers(V2 p, float R, int id, Rgba c, float a)
        {
            EfDown();
            for (int i = 0, m = ElN(10); i < m; i++)
            {
                float an = i * MathX.Tau / m + id * 0.31f, len = R * (0.8f + 0.2f * EfNoise(i * 3 + id));
                V2 d = V2.FromAngle(an);
                Line(p + d * (R * 0.3f), p + d * len, 1.3f, c.WithAlpha(a));
                for (int k = 0; k < 3; k++)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        V2 at = p + d * (len * (0.5f + 0.17f * k));
                        Line(at, at + V2.FromAngle(an + s * 0.9f) * (len * (0.24f - 0.05f * k)), 0.9f, c.WithAlpha(a * 0.8f));
                    }
            }
            EfUp();
        }

        /// The floor cracked round it: dark splits with a glow down in them.
        void ElCracks(V2 p, float R, int id, float a, float t)
        {
            ElPool(p, R * 1.1f, ElSeam, 0.36f * a);
            EfDown();
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < 7; i++)
                {
                    float an = i * MathX.Tau / 7f + 0.35f * EfNoise(i * 5 + id);
                    V2 q = p + V2.FromAngle(an) * (R * 0.35f);
                    for (int k = 1; k <= 3; k++)
                    {
                        V2 n = p + V2.FromAngle(an + 0.22f * EfNoise(i * 19 + k * 7 + id)) * (R * (0.35f + 0.22f * k));
                        float w = 4.4f - k;
                        Line(q, n, pass == 0 ? w + 1.6f : w * 0.45f, pass == 0 ? new Rgba(0.06f, 0.04f, 0.03f, 0.9f * a) : ElSeamHot.Mix(ElSeam, 0.3f + 0.3f * Mathf.Sin(t * 3f + i)).WithAlpha(0.95f * a));
                        q = n;
                    }
                }
            EfUp();
        }

        /// A four-point star facing you.
        void ElStar(V2 at, float z, float s, Rgba c)
        {
            if (s < 0.4f)
                return;
            bool card = EfCard(at, z);
            Line(at - new V2(s, 0f), at + new V2(s, 0f), 1.2f, c.WithAlpha(0.8f));
            Line(at - new V2(0f, s * 1.4f), at + new V2(0f, s * 1.4f), 1.2f, c.WithAlpha(0.8f));
            Circle(at, s * 0.24f, Rgba.White, 8);
            EfCardEnd(card);
        }

        /// Brittle and frozen: it shatters (Core/Brittle.cs). Its stones fly off among the ice (DrawFrostBurstFx), `c` s after.
        void ElStones(V2 p, float c, float seed)
        {
            if (!Ef3D || c > 0.75f)
                return;
            float f = c / 0.75f, go = 1f - (1f - f) * (1f - f);
            int id = Mathf.RoundToInt(seed);
            for (int i = 0, m = fxOn && !fxReduced ? 16 : 8; i < m; i++)
            {
                float n = ElRnd(i + id);
                V2 at = p + V2.FromAngle(i * 2.4f + seed) * (12f + (45f + 45f * n) * go);
                EfShard(EfV(at, 1f + EfArcUp(f, 22f, 16f + 26f * n)), (4f + 4f * n) * (1f - 0.5f * f), c * 11f + i, ElStoneLow.Mix(ElStoneTop, 0.4f + 0.6f * n), 0.75f);
            }
            for (int i = 0; i < 5; i++)
                EfPuff(p + V2.FromAngle(i * 1.26f + seed) * (14f + 40f * go), 8f + 10f * f, 12f + 14f * f, Hx(0x8a7258, 0.4f * (1f - f)));
            ElPool(p, 70f, ElSeamHot, 0.7f * (1f - f));
        }
    }
}
