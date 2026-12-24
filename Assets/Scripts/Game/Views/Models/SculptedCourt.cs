using UnityEngine;

namespace Arena
{
    /// The Duelist's court as sculpted figures in the 3D view (Docs/Models3D.md; the kit: Sculpt.cs): masked fencers in dark coats
    /// piped in their colour, told apart by hat, cape and what they hold. Their blades point and draw back as in CourtLook.cs.
    ///   Fencer        a plumed hat, a half cape, the foil          Blade Dancer  a crimson cape and head scarf, a sabre
    ///   Parrier       a broad guard: a buckler, main-gauche        Second        a tricorne, a fan of three daggers
    ///   Marshal       a bicorne, a gold sash and cape, the baton   Gallant       tall, a steel cape and high plume, a longsword
    ///   Harlequin     a jester's cap, chequered, two swords        Mummer        a violet hood and cape, a painted tear
    public partial class ArenaApp
    {
        static readonly Rgba MsBlade = new Rgba(0.95f, 0.96f, 1f), MsCoat = new Rgba(0.17f, 0.19f, 0.3f);

        void MsCourt(Enemy e, Rgba col, float t)
        {
            if (BmCourt(e, t))
                return;  // (made in Blender: CourtBlender.cs)
            var type = e.Type;
            bool mummer = type == EnemyType.Mummer || type == EnemyType.MummerCopy, jester = type == EnemyType.Harlequin, big = type == EnemyType.Gallant || jester || type == EnemyType.Marshal;
            var duel = e.Duel;
            bool hop = type == EnemyType.Fencer || mummer;
            bool wind = hop ? e.Phase == 1 : type == EnemyType.Second || type == EnemyType.Marshal ? e.Winding : duel != null && duel.Dash != DuelDash.None && duel.DashWarn > 0f;
            bool leap = hop ? e.Phase == 2 : duel != null && duel.Dash != DuelDash.None && duel.DashWarn <= 0f;
            bool salute = duel != null && duel.SaluteT > 0f, stagger = duel != null && duel.StaggerT > 0f;
            Rgba pipe = mummer ? Game.MummerViolet : stagger ? CourtCrimson : col, coat = jester ? CourtCrimson.Mix(MsBoot, 0.25f) : mummer ? new Rgba(0.2f, 0.15f, 0.3f) : MsCoat, hose = jester ? new Rgba(0.14f, 0.14f, 0.2f) : new Rgba(0.78f, 0.8f, 0.9f);
            Rgba cape = type == EnemyType.BladeDancer ? CourtCrimson : type == EnemyType.Marshal ? CourtGold : type == EnemyType.Gallant ? CourtSteel : mummer ? Game.MummerViolet : new Rgba(0.6f, 0.13f, 0.25f);
            MsWalk(e, out float swing, out float amt, out V2 mv);
            float b = MsLegs(e, 19f, 4.6f, 2.5f, hose, jester ? CourtCrimson : hose, MsBoot, 10f), lean = stagger ? 0.35f + 0.1f * Mathf.Sin(t * 14f) : salute ? -0.08f : leap ? 0.5f : wind ? -0.2f : 0.05f;
            float broad = type == EnemyType.Parrier || jester ? 1.18f : 1f;
            msGloss = 0.12f;
            for (int s = -1; s <= 1; s += 2)                                  // the coat's tails
            {
                float fl = Mathf.Sin(t * 5f + s) * (0.6f + amt) + amt * 5f + (leap ? 6f : 0f);
                MsE(V3(-3f, s * 0.6f, 21f + b), V3(-2f, s * 7f, 21f + b));
                MsE(V3(-7f - fl * 0.5f, s * 1.2f, 13f + b), V3(-5f - fl * 0.4f, s * 8.4f, 14f + b));
                MsE(V3(-10f - fl, s * 3.4f, 5f + fl * 0.5f), V3(-8.5f - fl, s * 6f, 6f + fl * 0.5f));
                MsSheet(jester && s > 0 ? hose : coat);
            }
            MsPart(V3(0f, 0f, 17f + b), lean);
            MsO(0f, 0f, 5.4f, 6.8f * broad); MsO(0f, 4f, 4.8f, 6f * broad); MsO(0.6f, 11f, 6f, 8.6f * broad); MsO(0f, 15.5f, 4.4f, 6.8f * broad); MsO(0f, 18f, 2.4f, 3f);
            MsLathe(coat);
            m3Bias = 1f;
            if (jester)                                                       // the lozenges
                for (int q = 0; q < 6; q++)
                {
                    float y = ((q % 3) - 1) * 4.4f + (q > 2 ? 2.2f : 0f), z = q > 2 ? 11.6f : 6.6f;
                    MsBox(V3(5.1f - Mathf.Abs(y) * 0.18f, y, z), Vector3.right, V3(0f, 0.7f, 0.7f), V3(0f, -0.7f, 0.7f), V3(1f, 1.7f, 1.7f), 0.4f, hose);
                }
            else
                MsBox(5.6f, 0f, 9.5f, 0.9f, 1f, 6.5f, 0.4f, pipe);            // the row of buttons
            if (type == EnemyType.Marshal)
                MsLimb(V3(5.6f, 6.5f, 15f), V3(5.4f, -5f, 4f), 1.3f, 1.3f, CourtGold, 6);  // the sash
            MsBlob(4.4f, 0f, 16.5f, 2.6f, 3.4f, 2.4f, jester ? CourtGold : Rgba.White);  // the cravat
            MsO(0f, 3.4f, 5.5f, 6.7f * broad); MsO(0f, 5f, 5.5f, 6.7f * broad); MsLathe(CourtGold);
            m3Bias = 0f;
            if (big && !jester)
                for (int s = -1; s <= 1; s += 2)
                    MsBlob(0f, s * 8.6f, 15.4f, 3.6f, 3f, 1.7f, CourtGold);  // epaulettes
            float cw = Mathf.Sin(t * 4f + e.Id) * 1.2f + amt * 5f + (leap ? 5f : 0f);
            if (type == EnemyType.Fencer)                                     // the half cape off its left shoulder
            {
                MsE(V3(3f, -7.5f, 16.5f), V3(-4f, -2f, 17.5f)); MsE(V3(2f, -11.5f, 11f), V3(-7f, -5f, 11f)); MsE(V3(-1f - cw, -13.5f, 2f), V3(-10f - cw, -6f, 3f));
                MsE(V3(-3f - cw * 1.6f, -14f, -7f), V3(-12f - cw * 1.6f, -6.5f, -6f));
                MsSheet(cape, 0.5f);
            }
            else if (type != EnemyType.Parrier && type != EnemyType.Second && !jester)  // a full one down its back, in three folds
                for (int q = -1; q <= 1; q++)
                {
                    float y = q * 5.4f, fold = q == 0 ? 1.4f : 0f, sw = cw * (1f + 0.2f * q);
                    MsE(V3(-3.6f - fold, y - 2.7f, 16.5f), V3(-3.6f - fold, y + 2.7f, 16.5f));
                    MsE(V3(-6.5f - fold - sw * 0.4f, y * 1.25f - 3.3f, 8f), V3(-6.5f - fold - sw * 0.4f, y * 1.25f + 3.3f, 8f));
                    MsE(V3(-9f - fold - sw, y * 1.5f - 4f, -2f), V3(-9f - fold - sw, y * 1.5f + 4f, -2f));
                    MsE(V3(-11f - fold - sw * 1.7f, y * 1.7f - 4.5f, -12f + sw * 0.4f), V3(-11f - fold - sw * 1.7f, y * 1.7f + 4.5f, -12f + sw * 0.4f));
                    MsSheet(q == 0 ? cape.Mix(MsBoot, 0.2f) : cape, -1f);
                }
            // the arms and what they hold
            float len = MsBladeLen(type) * MsUnits;
            Vector3 shR = V3(0f, 8f * broad, 14f), shL = V3(0f, -8f * broad, 14f);
            if (type == EnemyType.Second)
            {
                float draw = wind ? 1.1f : 0.5f;
                Vector3 hand = wind ? V3(-3f, 13f, 19f) : V3(9f, 9f, 9f);
                MsReach(shR, hand, coat);
                for (int k = -1; k <= 1; k++)
                    MsSword(hand, V3(Mathf.Cos(k * 0.45f), Mathf.Sin(k * 0.45f) + 0.2f * draw, wind ? 0.5f : 0.1f), 11f, 1.6f, 0.8f);
                MsReach(shL, V3(8f, -7f, 7f), coat);
                MsSword(V3(8f, -7f, 7f), V3(0.9f, 0.3f, 0.2f), 10f, 1.6f, 0.8f);
            }
            else if (type == EnemyType.Marshal)
            {
                Vector3 hand = wind ? V3(3f, 9f, 27f) : V3(10f, 9f, 9f), d = (wind ? V3(0.25f, 0f, 1f) : V3(1f, -0.2f, 0.25f)).normalized;
                MsReach(shR, hand, coat);
                msGloss = 0.7f;
                MsLimb(hand - d * 4f, hand + d * 21f, 1.3f, 1.3f, new Rgba(0.85f, 0.75f, 0.54f));
                MsBlob(hand.x + d.x * 22f, hand.y + d.y * 22f, hand.z + d.z * 22f, 2.7f, 2.7f, 2.7f, CourtGold);
                MsBlob(hand.x - d.x * 5f, hand.y - d.y * 5f, hand.z - d.z * 5f, 1.8f, 1.8f, 1.8f, CourtGold);
                MsReach(shL, V3(-7f, -6f, 7f), coat);
            }
            else if (type == EnemyType.Parrier)
            {
                bool broken = Game.RiotCrack(e) >= Game.RiotCracked, low = Game.RiotState(e) == Game.RiotLow, push = Game.RiotState(e) == Game.RiotLunging;
                Vector3 hand = V3(broken ? 3f : push ? 16f : 12f, -3f, broken || low ? 3f : 10f);
                MsReach(shL, hand, coat);
                if (!broken)
                {
                    msGloss = 1f;
                    MsPart(MsAt(hand + V3(2f, 0f, 0f)), lean + 1.57f - 0.15f);  // the buckler, faced ahead
                    MsO(0f, 0f, 7.5f, 7.5f); MsO(0f, 1.6f, 7f, 7f); MsO(0f, 2.6f, 4f, 4f); MsO(0f, 4f, 1.4f, 1.4f);
                    MsLathe(CourtGold, 16);
                    MsPart(V3(0f, 0f, 17f + b), lean);
                }
                Vector3 h2 = V3(8f, 11f, 9f);
                MsReach(shR, h2, coat);
                MsSword(h2, V3(0.75f, 0.62f, 0.35f), len, 3f, 1f);
            }
            else if (jester)
                for (int s = -1; s <= 1; s += 2)
                {
                    float a = wind ? 0.35f : leap ? 0.1f : 1.1f;
                    Vector3 hand = V3(wind || leap ? 11f : 4f, s * 14f, wind ? 14f : 9f);
                    MsReach(s > 0 ? shR : shL, hand, s > 0 ? coat : hose);
                    MsSword(hand, V3(Mathf.Cos(a), s * Mathf.Sin(a) * 0.7f, 0.25f), len, 3.4f, 1.3f);
                }
            else
            {
                float ang = leap ? 0f : wind ? type == EnemyType.BladeDancer ? 1.1f : 0.6f : 0.25f;
                Vector3 hand = salute ? V3(7f, 4f, 15f) : leap ? V3(17f, 5f, 13f) : wind ? V3(-2f, 14f, 15f) : V3(12f, 9f, 9f);
                MsReach(shR, hand, coat);
                MsReach(shL, leap ? V3(-12f, -11f, 17f) : V3(-6f, -10f, 5.5f), coat);
                Vector3 fd = salute ? V3(0.1f, 0f, 1f) : V3(Mathf.Cos(ang), Mathf.Sin(ang) * 0.6f, Mathf.Sin(lean) + (wind ? 0.25f : 0f));
                MsSword(hand, fd, len, 3.4f, type == EnemyType.Gallant ? 1.3f : type == EnemyType.BladeDancer ? 1.05f : 0.75f);
            }
            // the head
            msGloss = 0.3f;
            MsPart(MsAt(V3(1f, 0f, 22.5f)), stagger ? 0.3f : 0f);
            MsBlob(0f, 0f, 0f, 5f, 5f, 5.8f, new Rgba(0.12f, 0.12f, 0.17f));
            m3Bias = 1.5f;
            MsBlob(1.8f, 0f, -0.4f, 4.2f, 4.5f, 5.3f, jester ? new Rgba(0.1f, 0.1f, 0.13f) : CourtMask);
            m3Bias = 2.6f;
            for (int s = -1; s <= 1; s += 2)
                if (jester)
                    MsGlow(5.6f, s * 2f, 0.3f, 0.9f, 1.4f, 1f, CourtGold);
                else
                    MsBlob(V3(5.4f, s * 2f, 0.3f), Vector3.right, V3(0f, 1f, 0.25f * s), Vector3.forward, 0.8f, 1.4f, 0.8f, new Rgba(0.04f, 0.04f, 0.07f), false);
            if (mummer)
                MsLimb(V3(5.7f, 2.2f, -0.8f), V3(5f, 2.4f, -3.4f), 0.7f, 0.5f, Game.MummerViolet, 5);  // the painted tear
            MsSpike(V3(5.4f, 0f, -0.6f), V3(jester || type == EnemyType.Second ? 11f : 8.6f, 0f, -2.2f), 1f, jester ? CourtGold : CourtMask, 5);  // its beak
            m3Bias = 0f;
            msGloss = 0.1f;
            MsCourtHat(e, type, coat, pipe, hose, cape, amt, t);
            MsWhole();
        }

        /// How long each one's blade is, in its radii (as in CourtLook.cs).
        static float MsBladeLen(EnemyType t)
        {
            switch (t)
            {
                case EnemyType.BladeDancer: return 1.9f;
                case EnemyType.Gallant: return 2f;
                case EnemyType.Parrier: return 1.1f;
                case EnemyType.Harlequin: return 1.3f;
                case EnemyType.Mummer: case EnemyType.MummerCopy: return 1.4f;
            }
            return 1.6f;
        }

        void MsReach(Vector3 shoulder, Vector3 hand, Rgba sleeve)
        {
            msGloss = 0.12f;
            MsArm(shoulder, hand, V3(-0.4f, shoulder.y > 0f ? 1f : -1f, -0.4f), 18.5f, 2.7f, 2.3f, 2f, sleeve, sleeve);
            MsBlob(hand.x, hand.y, hand.z, 2.2f, 2.2f, 2.2f, Rgba.White);
        }

        /// A sword from a hand along `d`: the cross-guard, the blade, its point.
        void MsSword(Vector3 hand, Vector3 d, float len, float guard, float thick)
        {
            d = d.normalized;
            msGloss = 1f;
            Vector3 side = Vector3.Cross(Vector3.forward, d);
            side = side.sqrMagnitude < 0.01f ? Vector3.up : side.normalized;
            MsBlob(hand + d * 2.6f, d, side, Vector3.Cross(d, side), 0.9f, guard, guard, CourtGold);
            MsLimb(hand + d * 3f, hand + d * (len * 0.7f), thick, thick * 0.85f, MsBlade, 6);
            MsSpike(hand + d * (len * 0.7f), hand + d * len, thick * 0.85f, MsBlade, 5);
        }

        void MsCourtHat(Enemy e, EnemyType type, Rgba coat, Rgba pipe, Rgba hose, Rgba cape, float amt, float t)
        {
            float sway = Mathf.Sin(t * 4f + e.Id);
            switch (type)
            {
                case EnemyType.BladeDancer:  // a head scarf, its tails flying
                    MsBlob(-0.6f, 0f, 1.6f, 5.5f, 5.5f, 5f, cape);
                    m3Bias = 1f; MsO(0f, 1.6f, 5.7f, 5.7f); MsO(0f, 3f, 5.6f, 5.6f); MsLathe(CourtGold); m3Bias = 0f;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        MsE(V3(-5f, s * 0.4f, 2.6f), V3(-5f, s * 2f, 1.4f));
                        MsE(V3(-11f - amt * 3f, s * 2f, 1f + sway), V3(-11f - amt * 3f, s * 4.4f, -0.4f + sway));
                        MsE(V3(-17f - amt * 6f, s * 3f, -2f + sway * 2f), V3(-16f - amt * 6f, s * 4.6f, -3f + sway * 2f));
                        MsSheet(cape);
                    }
                    break;
                case EnemyType.Mummer: case EnemyType.MummerCopy:  // a hood
                    MsBlob(-1.6f, 0f, 1f, 5.8f, 6f, 6.6f, cape.Mix(MsBoot, 0.25f));
                    MsSpike(V3(-3f, 0f, 4f), V3(-10f, 0f, 5f), 4.4f, cape.Mix(MsBoot, 0.25f), 9);
                    break;
                case EnemyType.Harlequin:  // the cap: two horns out and one back, a bell on each
                    MsBlob(-0.8f, 0f, 2f, 5.7f, 5.7f, 4.8f, hose);
                    for (int s = -1; s <= 1; s++)
                    {
                        Rgba c = s == 0 ? hose : s > 0 ? CourtCrimson : new Rgba(0.2f, 0.2f, 0.28f);
                        Vector3 a = V3(s == 0 ? -3f : -0.5f, s * 3f, 4.6f), m = s == 0 ? V3(-9f, 0f, 9f) : V3(-0.5f, s * 9f, 10f), z = s == 0 ? V3(-15f, 0f, 5f + sway) : V3(0f, s * 15f, 5f + sway * s);
                        MsLimb(a, m, 3.4f, 2.4f, c);
                        MsLimb(m, z, 2.4f, 1f, c);
                        MsBlob(z.x, z.y, z.z - 1f, 1.8f, 1.8f, 1.8f, CourtGold);
                    }
                    break;
                case EnemyType.Marshal:  // a bicorne, worn across
                    MsO(-0.5f, 3f, 5f, 10.5f); MsO(-0.5f, 5f, 4.4f, 10f); MsO(-0.5f, 8.6f, 3.4f, 6f); MsO(-0.5f, 11f, 1.8f, 2.6f);
                    MsLathe(coat);
                    m3Bias = 1f; MsO(-0.5f, 2.8f, 5.3f, 10.9f); MsO(-0.5f, 3.9f, 5.1f, 10.7f); MsLathe(CourtGold); m3Bias = 1.6f;
                    MsBlob(3.4f, 0f, 7f, 1.2f, 1.9f, 1.9f, CourtCrimson); m3Bias = 0f;
                    break;
                case EnemyType.Second:  // a tricorne
                    msTri = 0.2f;
                    MsO(-0.5f, 3.2f, 8.6f, 8.6f); MsO(-0.5f, 4.6f, 9.6f, 9.6f); MsO(-0.6f, 5.2f, 6f, 6f); MsLathe(coat, 18);
                    msTri = 0f;
                    MsO(-0.6f, 4.6f, 5f, 5f); MsO(-0.8f, 8f, 4.4f, 4.4f); MsO(-0.8f, 9.4f, 2f, 2f); MsLathe(coat);
                    m3Bias = 1f; MsO(-0.6f, 5.2f, 5.3f, 5.3f); MsO(-0.6f, 6.4f, 5.1f, 5.1f); MsLathe(pipe); m3Bias = 0f;
                    break;
                default:  // a wide brim, a band and a plume (the Gallant's high)
                    MsO(-0.5f, 3.2f, 10.5f, 9.5f); MsO(-0.5f, 4.2f, 10.8f, 9.8f); MsO(-0.8f, 4.8f, 5.6f, 5.4f); MsO(-1.2f, 9f, 4.6f, 4.6f); MsO(-1.4f, 9.8f, 2.6f, 2.6f);
                    MsLathe(coat);
                    MsO(-0.8f, 4.9f, 5.8f, 5.6f); MsO(-0.9f, 6.3f, 5.5f, 5.3f);
                    m3Bias = 1f; MsLathe(pipe); m3Bias = 0f;
                    if (type == EnemyType.Parrier)
                        break;
                    float up = type == EnemyType.Gallant ? 7f : 0f;
                    MsLimb(V3(-1f, 5.4f, 6f), V3(-7f, 7f, 10f + up), 1.6f, 2.2f, pipe);
                    MsSpike(V3(-7f, 7f, 10f + up), V3(-16f, 6f, 7f + up - amt * 2f), 2.3f, pipe);
                    break;
            }
        }

        /// The court's warnings round the body, as in CourtLook.cs: the Parrier's guard, the Second's dagger lanes, the Gallant's salute.
        void MsCourtTells(Enemy e, V2 pos, float r, float t)
        {
            float face = e.Facing;
            if (e.Type == EnemyType.Parrier && Game.RiotCrack(e) < Game.RiotCracked)
            {
                byte st = Game.RiotState(e);
                float a = (1f - 0.18f * Game.RiotCrack(e)) * (st == Game.RiotLow ? 0.4f : 1f);
                if (st == Game.RiotWinding)
                    a = Mathf.Sin(t * 50f) > 0f ? 1f : 0.35f;
                Arc(pos, r + 10f, 9f, CourtGold.WithAlpha(0.22f * a), 20, face - 1.15f, 2.3f);
                Arc(pos, r + 10f, 2.5f, CourtGold.WithAlpha(0.95f * a), 20, face - 1.15f, 2.3f);
            }
            else if (e.Type == EnemyType.Second && e.Winding)
                for (int i = 0; i < Game.SecondFan; i++)
                {
                    V2 d = V2.FromAngle(face + (i - (Game.SecondFan - 1) / 2f) * Game.SecondSpread);
                    for (float u = r + 14f; u < 230f; u += 22f)
                        Line(pos + d * u, pos + d * (u + 10f), 1.5f, CourtSteel.WithAlpha(0.28f));
                }
            else if (e.Type == EnemyType.Harlequin && e.Duel != null && e.Duel.Dash != DuelDash.None && e.Duel.DashWarn > 0f)
                Circle(pos, r + 6f + 2f * Mathf.Sin(t * 30f), CourtCrimson.WithAlpha(0.25f), 24);
            else if (e.Type == EnemyType.Gallant && e.Duel != null && e.Duel.SaluteT > 0f)
            {
                float k = Mathf.Clamp01(1f - e.Duel.SaluteT / Game.GallantTell);
                Circle(pos, r + 18f, CourtGold.WithAlpha(0.12f + 0.1f * k), 24);
                Arc(pos, r + 26f - 16f * k, 2.5f, CourtGold.WithAlpha(0.5f + 0.4f * Mathf.Sin(t * 30f)), 28);
            }
            else if (e.Type == EnemyType.Gallant && e.Duel != null && e.Duel.StaggerT > 0f)
                Circle(pos, r + 6f, CourtCrimson.WithAlpha(0.2f + 0.1f * Mathf.Sin(t * 10f)), 20);
        }
    }
}
