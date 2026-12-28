using UnityEngine;

namespace Arena
{
    /// What a player turns into in the 3D view (the kit: Sculpt.cs), each in place of its flat look: the Stone Colossus, the Blood Golem,
    /// the Iron Armadillo's ball, A Literal Tank, Spirit Avatar's ink giant and the Oni Mask on the head; the shadows of the Five Shadow
    /// Gong and a beating heart (Heart of the Swarm's, Sacrificial Ritual's) too. Each is called by its look's own file and does nothing in Top-down.
    public partial class ArenaApp
    {
        const int FormThings = 53000000;  // (their ids for MsThingBegin: + 16 a player)

        /// This player isn't its own body now: nothing in its hands (the 3D view).
        bool FormHides(Player p) => Ef3D && (ColossusStanding(p) || GolemStanding(p) || SacSpiritShown(p)
            || p.TankT > 0f && tankVis.TryGetValue(p.Id, out var tank) && tank.Up && game.AnimT - tank.OnAt >= Game.TankDrop
            || p.ArmT > 0f && armVis.TryGetValue(p.Id, out var ball) && ball.Up);

        /// On to the floor from a player's body, and back with FormDone (the 3D view; Top-down: nothing changes).
        int FormFloor()
        {
            int mode = pvMode;
            if (Ef3D)
                PvFloor();
            return mode;
        }

        /// After a form's figure: drawing goes on as it was before it.
        void FormDone(V2 at, int mode)
        {
            if (!Ef3D)
                return;
            if (mode == PvAir && efIn)
            {
                EfUp();
                return;
            }
            pvMode = mode;
            PvGroupAt(mode == 0 ? float.MaxValue : (at.X - pvCam.x) * pvFwd.x + (at.Y - pvCam.y) * pvFwd.y);
        }

        static int FormPose(float t) => (int)(t * 30f) & 0xfffff;

        /// The Stone Colossus: the Titan's body in earth. `step`: its stride, `wind`: its slam (TitanBody has the same).
        void MsColossusForm(Player p, V2 at, float unit, float step, float wind, float alpha)
        {
            int mode = pvMode;
            if (MsThingBegin(FormThings + p.Id * 16, at, p.Aim, unit, TitanLite.Mix(TitanGlow, 0.4f), 52f, FormPose(step * 3f + wind * 9f), alpha))
            {
                MsTitanBody(Mathf.Sin(step), 1f, new V2(1f, 0f), wind);
                MsThingEnd();
            }
            FormDone(at, mode);
        }

        /// The Blood Golem: a dripping hulk of clots round its beating heart, darker the more coats it wears; it punches in turn and slams on every third.
        void MsBloodGolemForm(Player p, V2 at, float R, float coats, float white, float t, float alpha)
        {
            int mode = pvMode;
            if (!MsThingBegin(FormThings + p.Id * 16 + 1, at, p.Aim, R / 21f, GolLit, 56f, FormPose(t), alpha, white))
            {
                FormDone(at, mode);
                return;
            }
            if (BmAb("BloodGolem"))  // (AbilityStones.cs)
            {
                BmBloodGolem(p, coats, t);
                MsThingEnd();
                FormDone(at, mode);
                return;
            }
            float worn = coats / Game.GolCoatsMax, b = Mathf.Sin(t * 2.6f) * 0.7f, beat = 1f + 0.22f * Mathf.Max(0f, Mathf.Sin(t * 9f));
            int k0 = Mathf.Clamp(Mathf.RoundToInt((1f - worn) * 5f), 0, 5);
            Rgba deep = GolCoat[k0], mid = GolCoat[k0 + 3], fresh = GolCoat[k0 + 6];
            msGloss = 0.6f;
            for (int s = -1; s <= 1; s += 2)  // the legs, melting into the floor
            {
                float w = Mathf.Sin(t * 5f + s) * 0.6f;
                MsLimb(V3(0f, s * 7f, 24f + b), V3(1f, s * 9f, 5f), 6.6f, 6.4f, deep, 9);
                MsBlob(2f, s * 9.5f, 2.6f, 9f + w, 8f - w * 0.5f, 3.4f, deep);
            }
            MsBlob(-1f, 0f, 24f + b, 10f, 11.5f, 8f, deep);
            MsBlob(0f, 0f, 33f + b, 12f + worn * 1.5f, 15f + worn * 2f, 11.5f, deep);
            for (int ring = 0; ring < 4; ring++)  // its coats, in overlapping sheets of clots from the shoulders down, working
            {
                int n = ring == 0 ? 9 : 11;
                float z = 41f - ring * 5.6f, wide = ring == 0 ? 0.86f : ring == 3 ? 0.9f : 1.04f;
                for (int i = 0; i < n; i++)
                {
                    float a = (i + (ring % 2) * 0.5f) * MathX.Tau / n, w = 1f + 0.1f * Mathf.Sin(t * 3f + i * 1.9f + ring), ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                    Vector3 o = V3(ca, sa, 0.35f).normalized, across = V3(-sa, ca, 0f);
                    MsBlob(V3(ca * (11.4f + worn) * wide, sa * (14.4f + worn * 1.6f) * wide, z + b), o, across, Vector3.Cross(o, across), 2.2f * w, 4.6f * w, 4.8f * w, ring == 0 ? fresh : ring == 1 ? mid : ring == 2 ? mid.Mix(deep, 0.5f) : deep);
                }
            }
            MsBlob(6f, 0f, 47f + b, 6f, 6.6f, 6.2f, mid);  // the head, sunk between the shoulders, a brow over its eyes
            MsBlob(9.6f, 0f, 50.6f + b, 2.4f, 5.4f, 1.3f, deep);
            m3Bias = 2f;
            MsBlob(11f, 0f, 44.4f + b, 2.4f, 3.6f, 1.6f, GolEdge);
            m3Bias = 3f;
            for (int s = -1; s <= 1; s += 2)
                MsGlow(11.8f, s * 2.8f, 48.4f + b, 0.8f, 1.5f, 0.9f, GolPale);
            MsGlow(12.6f + worn, 0f, 35f + b, 1.2f, 3.2f * beat, 3.4f * beat, GolLit);  // the heart
            MsGlow(13.6f + worn, 0f, 35f + b, 0.8f, 1.5f * beat, 1.6f * beat, GolPale);
            for (int i = 0; i < 6; i++)  // its veins across the chest
            {
                float a = i * MathX.Tau / 6f + 0.3f;
                MsVein(V3(12.6f, Mathf.Cos(a) * 3f, 35f + b + Mathf.Sin(a) * 3f), V3(9.6f, Mathf.Cos(a) * 10f, 35f + b + Mathf.Sin(a) * 7.4f), 0.45f, GolLit);
            }
            m3Bias = 0f;
            int no = Game.GolPunchNo(p);
            float swing = p.GolPunch - no;
            bool slam = Game.GolIsSlam(no) && swing > 0f;
            for (int s = -1; s <= 1; s += 2)
            {
                bool mine = slam || swing > 0f && (no % 2 == 1 ? -1 : 1) == s;
                Vector3 rest = V3(9f, s * 21f, 14f + b + Mathf.Sin(t * 2.6f + s) * 0.8f), hand = rest;
                if (mine && slam)
                {
                    Vector3 high = V3(5f, s * 10f, 58f), low = V3(28f, s * 8f, 6f);
                    hand = swing < 0.1f ? Vector3.Lerp(rest, high, swing / 0.1f) : swing < 0.2f ? Vector3.Lerp(high, low, (swing - 0.1f) / 0.1f) : Vector3.Lerp(low, rest, GolEase((swing - 0.2f) / 0.8f));
                }
                else if (mine)
                    hand = Vector3.Lerp(rest, V3(37f, s * 8f, 30f), swing < 0.2f ? swing / 0.2f : 1f - (swing - 0.2f) / 0.8f);
                MsBlob(-1f, s * 17f, 41f + b, 7.4f, 7f, 6.8f, mid);
                for (int i = 0; i < 5; i++)  // the shoulder's clots, hanging over the arm
                    MsBlob(-1f + Mathf.Cos(i * 1.257f) * 5f, s * 17.6f + Mathf.Sin(i * 1.257f) * 4.8f, 42.6f + b - 1.6f * Mathf.Sin(i * 2.1f + t * 2f) * 0.5f, 3.4f, 3.2f, 3.8f, i % 2 == 0 ? fresh : deep);
                MsArm(V3(0f, s * 18f, 38f + b), hand, V3(-0.6f, s, 0f), Mathf.Max(28f, (hand - V3(0f, s * 18f, 38f + b)).magnitude + 0.5f), 4.6f, 5f, 5.8f, deep, mid);
                float fr = mine ? 8.4f : 7.4f;
                MsBlob(hand.x, hand.y, hand.z, fr, fr, fr * 0.95f, mid);
                for (int k = -1; k <= 1; k++)
                    MsBlob(hand.x + fr * 0.75f, hand.y + k * fr * 0.55f, hand.z + 0.6f, fr * 0.34f, fr * 0.3f, fr * 0.34f, fresh);
                float drip = Mathf.Repeat(t * 0.9f + s * 0.3f, 1f);
                MsLimb(V3(hand.x - 3f, hand.y, hand.z - fr + 1f), V3(hand.x - 3f, hand.y, hand.z - fr - 2.4f - drip * 3f), 1.7f, 0.9f, deep, 6);
                MsBlob(hand.x - 3f, hand.y, Mathf.Max(1f, hand.z - fr - 6f - drip * 9f), 1.1f, 1.1f, 1.7f * (1f - drip) + 0.4f, mid);
            }
            MsWhole();
            MsThingEnd();
            FormDone(at, mode);
        }

        /// The Iron Armadillo's ball, radius R, rolled `dist` px toward `head`: bands of plates over a dark core, each with its scutes.
        void MsArmBallForm(int owner, V2 at, float R, float head, float dist, bool glow, float alpha)
        {
            int mode = pvMode;
            float turned = dist / Game.ArmR;
            if (!MsThingBegin(FormThings + owner * 16 + 2, at, head, R / 20f, glow ? Game.ArmSpirit : new Rgba(0.36f, 0.29f, 0.2f), 44f, FormPose(turned), alpha))
            {
                FormDone(at, mode);
                return;
            }
            if (BmAb("IronArmadillo"))
            {
                BmHang("ball", BmBone.Root.Turn(Vector3.zero, turned, 0f, 0f, V3(0f, 0f, 20f)));  // (AbilityBlender.cs)
                MsThingEnd();
                FormDone(at, mode);
                return;
            }
            const float mid = 20f, D = MathX.Pi / ArmBands;
            msGloss = 0.35f;
            MsBlob(0f, 0f, mid, 18.8f, 18.8f, 18.8f, ArmGap.Mix(ArmCore, 0.6f));
            for (int k = 0; k < ArmBands * 2; k++)
            {
                float a = turned + k * D, sa = Mathf.Sin(a), ca = Mathf.Cos(a);
                Vector3 outward = V3(sa, 0f, ca), along = V3(ca, 0f, -sa);
                Rgba plate = (k % 2 == 1 ? ArmPlateDark : ArmPlate).Darkened(0.3f);
                for (int j = -3; j <= 3; j++)
                {
                    float lat = j * 0.37f, cl = Mathf.Cos(lat), sl = Mathf.Sin(lat);
                    Vector3 n = outward * cl + V3(0f, sl, 0f), across = V3(0f, cl, 0f) - outward * sl;
                    MsBox(V3(0f, 0f, mid) + n * 18.9f, along, across, n, V3(20f * Mathf.Sin(D * 0.5f) * cl * 0.93f, 3.75f, 1.3f), 0.5f, plate);
                    if (j % 2 == 0)  // (a scute on every other plate)
                        MsBlob(V3(0f, 0f, mid) + n * 20f, along, across, n, 1.7f * cl, 1.5f, 0.7f, plate.Mix(ArmLite, 0.45f));
                }
            }
            for (int s = -1; s <= 1; s += 2)  // the hubs it rolls round
            {
                MsBlob(0f, s * 17.4f, mid, 8f, 2.8f, 8f, ArmPlateDark);
                MsBlob(0f, s * 19.6f, mid, 3.4f, 1.2f, 3.4f, ArmLite.Mix(ArmPlate, 0.4f));
            }
            MsWhole();
            MsThingEnd();
            FormDone(at, mode);
        }

        /// A Literal Tank, `up` px off the floor: hull along `hull`, turret on the player's aim, kicked back by the shot; burnt out: `wreck`.
        void MsTankForm(Player p, V2 at, float hull, float sc, float alpha, float kick, float up, float sway, bool wreck)
        {
            int mode = pvMode;
            Rgba soot = new Rgba(0.09f, 0.085f, 0.08f);
            System.Func<Rgba, Rgba> C = c => wreck ? c.Mix(soot, 0.82f) : LtkWarn ? c.Mix(TankWarn, 0.55f) : c;
            float along = p.Disp.X * Mathf.Cos(hull) + p.Disp.Y * Mathf.Sin(hull), roll = Mathf.Repeat(along / sc, 8f);
            if (!MsThingBegin(FormThings + p.Id * 16 + 3, at, hull, sc, LtkWarn ? TankWarn : LTkTurretTop, 90f, FormPose(roll * 0.4f + Mathf.Repeat(p.Aim - hull, MathX.Tau) * 3f + kick * 5f + sway), alpha, 0f, up))
            {
                FormDone(at, mode);
                return;
            }
            if (BmAb("LiteralTank"))
            {
                AbLiteralTank(hull - p.Aim, kick, roll, sway, wreck, LtkWarn);
                MsThingEnd();
                FormDone(at, mode);
                return;
            }
            msGloss = 0.3f;
            for (int s = -1; s <= 1; s += 2)
            {
                float y = s * 31f;
                MsBox(0f, y, 9f, 41f, 8.6f, 8.4f, 3f, C(LTkTread));  // the track, its two ends round the sprockets
                MsLimb(V3(41f, y - 8.4f, 10f), V3(41f, y + 8.4f, 10f), 8.2f, 8.2f, C(LTkTread), 11);
                MsLimb(V3(-41f, y - 8.4f, 9f), V3(-41f, y + 8.4f, 9f), 7.6f, 7.6f, C(LTkTread), 11);
                for (float x = -46f + roll; x < 46f; x += 8f)
                    MsBox(x, y, 17.9f, 1.7f, 8.9f, 1f, 0.4f, C(LTkCleat));
                for (int k = 0; k < 6; k++)  // the road wheels
                {
                    float x = -39f + k * 15.8f, r = k == 0 || k == 5 ? 6f : 5.4f;
                    MsLimb(V3(x, y + s * 7f, 7.4f), V3(x, y + s * 9.4f, 7.4f), r, r, C(LTkRim), 10);
                    MsBlob(x, y + s * 9.8f, 7.4f, 2.2f, 1f, 2.2f, C(LTkCleat));
                }
                MsBox(-3f, y + s * 0.6f, 20.4f, 48f, 9.6f, 1f, 0.5f, C(LTkHull));  // the fender, a toolbox on it
                MsBox(s * 14f - 6f, y, 23.4f, 11f, 5f, 2.4f, 0.9f, C(LTkDeck));
                MsLimb(V3(-44f, s * 14f, 21f), V3(-54f, s * 14f, 23f), 3.4f, 3.2f, C(LTkDark), 8);  // the exhaust
                MsBlob(46f, s * 19f, 21.6f, 3f, 3.4f, 3.4f, C(LTkRim));
                if (!wreck)
                {
                    m3Bias = 1.5f;
                    MsGlow(48.4f, s * 19f, 21.6f, 1.4f, 2.4f, 2.4f, LTkLight);
                    m3Bias = 0f;
                }
            }
            MsBox(-3f, 0f, 15f, 44f, 22f, 8f, 2.4f, C(LTkHull));
            MsBox(V3(41f, 0f, 19f), V3(0.77f, 0f, -0.64f), V3(0f, 1f, 0f), V3(0.64f, 0f, 0.77f), V3(10f, 21.6f, 2f), 0.8f, C(LTkTop));  // the glacis
            MsBox(-8f, 0f, 24.6f, 40f, 21.6f, 2f, 1f, C(LTkTop));
            for (int k = 0; k < 6; k++)  // the engine's grille
                MsBox(-44f + k * 3.4f, 0f, 26.8f, 0.9f, 15f, 0.7f, 0.2f, C(LTkDark));
            // the turret
            float back = kick * 9f, turn = hull - p.Aim;  // (the kit's side is on its left)
            MsPart(V3(-kick * 2f * Mathf.Cos(turn), -kick * 2f * Mathf.Sin(turn), 27f), wreck ? 0.08f : 0f, turn);
            MsLimb(V3(0f, 0f, -1f), V3(0f, 0f, 1.4f), 18f, 18f, C(LTkDark), 14);
            MsBox(-3f, 0f, 7.4f, 18f, 18.6f, 6.2f, 3.4f, C(LTkTurret));
            MsBox(-22f, 0f, 7.8f, 5f, 12f, 4.6f, 1.6f, C(LTkDeck));
            MsBox(-4f, 0f, 14.2f, 15f, 15f, 1.2f, 0.8f, C(LTkTurretTop));
            MsBox(17.6f, 0f, 7.6f, 4.6f, 9.4f, 5f, 2f, C(LTkBarrel));
            MsLimb(V3(19f - back, 0f, 8f), V3(64f - back, 0f, 8.6f), 3.6f, 3.2f, C(LTkBarrel), 10);
            MsLimb(V3(40f - back, 0f, 8.3f), V3(50f - back, 0f, 8.4f), 5f, 5f, C(LTkBarrel), 10);
            MsLimb(V3(62f - back, 0f, 8.6f), V3(73f - back, 0f, 8.7f), 5.8f, 5.4f, C(LTkRim), 10);
            m3Bias = 1f;
            MsBox(67.5f - back, 0f, 8.6f, 1.2f, 6f, 2.2f, 0.4f, C(LTkDark));
            MsBlob(74.4f - back, 0f, 8.7f, 0.9f, 3.4f, 3.4f, C(LTkDark));
            m3Bias = 0f;
            MsLimb(V3(-7f, 8f, 14f), V3(-7f, 8f, 18.4f), 7.4f, 6.8f, C(LTkTurret), 12);  // the cupola, its hatch
            MsLimb(V3(-7f, 8f, 18f), V3(-7f, 8f, 19.6f), 5f, 4.6f, C(LTkHull), 12);
            MsBox(-8f, -8.6f, 15.8f, 4.4f, 4.4f, 1f, 0.4f, C(LTkHull));
            MsBox(6f, 8.6f, 16.6f, 1.6f, 3f, 2f, 0.5f, C(LTkDark));
            MsLimb(V3(-18f, -13f, 14f), V3(-24f, -14f + sway * 0.6f, 44f), 0.7f, 0.4f, C(LTkDark), 5);
            m3Bias = 1.6f;
            for (int k = 0; k < 5; k++)  // the star
            {
                float a = MathX.Tau * k / 5f;
                MsSpike(V3(6f, -8.4f, 15.6f), V3(6f + Mathf.Cos(a) * 5f, -8.4f + Mathf.Sin(a) * 5f, 15.6f), 1.7f, C(LTkStar), 4);
            }
            m3Bias = 0f;
            MsWhole();
            MsThingEnd();
            FormDone(at, mode);
        }

        /// Spirit Avatar's ink giant: it rises out of the Ninja's back, so you still see who's under it, both hands on the brush; `blade`: the brush's
        /// angle from its heading, its tip down at the floor.
        void MsSpiritForm(Player p, V2 at, float heading, float size, float blade, float t, float alpha)
        {
            int mode = pvMode;
            V2 stand = at - V2.FromAngle(heading) * (10f * size);
            if (!MsThingBegin(FormThings + p.Id * 16 + 4, stand, heading, size, SpPaperC.WithAlpha(0.7f), 130f, FormPose(t), alpha * 0.86f))
            {
                FormDone(at, mode);
                return;
            }
            Rgba ink = SpInkC.Mix(new Rgba(0.3f, 0.32f, 0.42f), 0.3f), pale = ink.Mix(SpPaperC, 0.16f);
            blade = -blade;  // (the kit's side is on its left)
            if (BmAb("SpiritAvatar"))
            {
                AbAvatar(blade, t);
                MsThingEnd();
                FormDone(at, mode);
                return;
            }
            float b = Mathf.Sin(t * 1.8f) * 2f, lean = Mathf.Clamp(blade, -1.6f, 1.6f) * 0.22f;
            msGloss = 0.5f;
            Vector3 last = V3(-4f, 0f, 62f + b);  // the tail of ink it rises on
            for (int i = 1; i <= 5; i++)
            {
                float u = i / 5f;
                Vector3 q = V3(-4f - 14f * u * u, Mathf.Sin(t * 3f + u * 5f) * 7f * u, 62f + b - 54f * u);
                MsLimb(last, q, 15f * (1.08f - u), 15f * (1.02f - u) + 0.6f, ink, 9);
                last = q;
            }
            MsPart(V3(0f, 0f, 70f + b), 0.12f, lean);
            MsBlob(0f, 0f, 0f, 16f, 23f, 17f, ink);
            MsBlob(2f, 0f, 9f, 15f, 27f, 12f, pale);
            MsBox(-15.6f, 0f, 5f, 1.4f, 11f, 11f, 0.7f, SpSealC);  // the seal on its back
            m3Bias = 1f;
            for (int s = -1; s <= 1; s += 2)
            {
                MsBox(-17f, s * 6.8f, 5f, 0.4f, 1f, 7.8f, 0.2f, SpInkC); MsBox(-17f, 0f, 5f + s * 6.8f, 0.4f, 7.8f, 1f, 0.2f, SpInkC);
            }
            m3Bias = 0f;
            for (int i = 0; i < 9; i++)  // the prayer beads
            {
                float a = -1.5f + 3f * i / 8f;
                MsBlob(9f + Mathf.Cos(a) * 9f, Mathf.Sin(a) * 19f, 15f - Mathf.Cos(a) * 13f, 3.2f, 3.2f, 3.2f, i == 4 ? SpSealC : SpInkC);
            }
            // the head, a paper mask on it
            MsBlob(4f, 0f, 33f, 11f, 11f, 12f, ink);
            MsBlob(-3f, 0f, 43f, 5f, 4.6f, 5f, ink);
            m3Bias = 1.5f;
            MsBlob(11f, 0f, 32f, 5f, 9.4f, 11f, SpPaperC);
            m3Bias = 3f;
            for (int s = -1; s <= 1; s += 2)
            {
                MsLimb(V3(14.6f, s * 7f, 39f), V3(16f, s * 1.6f, 35.4f), 1.2f, 0.9f, SpSealC, 6);
                MsBlob(15.6f, s * 3.8f, 32.6f, 0.9f, 2.2f, 1.1f, SpInkC);
            }
            MsBlob(15.4f, 0f, 26f, 0.8f, 2.6f, 0.8f, SpSealC);
            m3Bias = 0f;
            MsWhole();
            // the brush, held out and down, and the arms to it
            float c = Mathf.Cos(blade), s2 = Mathf.Sin(blade);
            System.Func<float, float, Vector3> B = (r, z) => V3(10f + c * r, s2 * r, z);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 sh = V3(0f, s * 25f, 80f + b), hand = B(s > 0 ? 34f : 50f, s > 0 ? 62f : 55f);
                MsBlob(sh.x, sh.y, sh.z, 10f, 10f, 9.4f, ink);
                MsArm(sh, hand, V3(-0.5f, s, -0.3f), Mathf.Max(54f, (hand - sh).magnitude + 1f), 6.6f, 6f, 5.6f, ink, pale);
                MsBlob(hand.x, hand.y, hand.z, 6.4f, 6.4f, 6.4f, ink);
            }
            MsLimb(B(22f, 68f), B(108f, 30f), 2.8f, 3f, SpWood, 9);
            MsLimb(B(102f, 32.4f), B(112f, 28f), 4.4f, 4.6f, SpSealC, 10);
            MsLimb(B(110f, 29f), B(132f, 18.6f), 4.6f, 7.4f, SpInkC, 10);
            MsSpike(B(131f, 19f), B(164f, 3f), 7.4f, SpInkC, 10);
            MsWhole();
            MsThingEnd();
            FormDone(at, mode);
        }

        /// The Oni Mask on a player's face, `up` px over it as it drops.
        void MsOniForm(Player p, float unit, float up, float glow, bool cracked, float alpha)
        {
            int mode = pvMode;
            const float Ahead = 3f;  // (how far in front of the body it stands)
            V2 at = p.Disp + V2.FromAngle(p.Aim) * (Ahead * unit);
            var kt = KtOf(p);  // (a body with moves of its own: on its head, wherever that is)
            var head = BmBone.Root;
            if (kt != null)
            {
                head = KtCarried(kt.Now, kt.Head);
                head.O = head.At(V3(Ahead, 0f, 0f)) - V3(Ahead, 0f, 0f);
            }
            if (!MsThingBegin(FormThings + p.Id * 16 + 5, at, p.Aim, unit, Game.OmRed, 24f, kt != null ? FormPose(KtClock) * 2 + (cracked ? 1 : 0) : (int)(glow * 12f) + (cracked ? 64 : 0), alpha, 0f, up))
            {
                FormDone(p.Disp, mode);
                return;
            }
            if (BmAb("OniMask"))
            {
                AbOni(head, glow, cracked);
                MsThingEnd();
                FormDone(p.Disp, mode);
                return;
            }
            msGloss = 0.8f;
            MsPart(V3(2.6f, 0f, 41f), 0f);
            MsBlob(0f, 0f, 0f, 5.4f, 8.2f, 9f, OmFace);
            MsBlob(1.6f, 0f, -6f, 4.4f, 5.4f, 4.4f, OmFace.Darkened(0.12f));
            MsBlob(5.2f, 0f, -1.4f, 1.7f, 1.6f, 2.2f, OmFace.Mix(Rgba.White, 0.1f));  // the nose
            for (int s = -1; s <= 1; s += 2)
            {
                MsLimb(V3(1.6f, s * 4.4f, 6.4f), V3(2.6f, s * 8.2f, 12f), 2.1f, 1.5f, OmHorn, 8);
                MsSpike(V3(2.6f, s * 8.2f, 12f), V3(1.4f, s * 8.8f, 20f), 1.5f, OmHorn, 7);
                MsBlob(4f, s * 4.6f, -1.6f, 1.8f, 2.4f, 2f, OmFace.Mix(Rgba.White, 0.06f));
                m3Bias = 1.5f;
                MsLimb(V3(4.2f, s * 6.6f, 4.8f), V3(6.2f, s * 1.4f, 2f), 1.1f, 0.9f, OmShade, 6);
                m3Bias = 2f;
                MsGlow(5.6f, s * 3.4f, 1.2f, 0.7f, 1.9f, 0.9f, Game.OmGold.Mix(Rgba.White, 0.3f * glow));
                MsSpike(V3(6f, s * 2.6f, -4.4f), V3(6.6f, s * 2.8f, -8.4f), 0.9f, OmHorn, 5);
                m3Bias = 0f;
            }
            m3Bias = 1.4f;
            MsBlob(5.2f, 0f, -5.4f, 1f, 4.2f, 1.5f, OmShade);
            if (cracked)
            {
                MsVein(V3(4.4f, 1.6f, 7.4f), V3(5.6f, -0.6f, 3.6f), 0.35f, OmShade);
                MsVein(V3(5.6f, -0.6f, 3.6f), V3(5.8f, 2.2f, 0f), 0.35f, OmShade);
            }
            m3Bias = 0f;
            MsWhole();
            MsThingEnd();
            FormDone(p.Disp, mode);
        }

        /// A shadow of the Five Shadow Gong: a ninja in ink (`ghost`: the pale one it leaves behind), its red scarf streaming, blade drawn.
        void MsShadowForm(V2 at, float face, float alpha, bool ghost, float t)
        {
            int mode = pvMode, id = FormCopy();
            Rgba ink = ghost ? new Rgba(0.82f, 0.78f, 0.95f) : Game.FsgInk;
            if (!MsThingBegin(id, at, face, MsHeroU, ghost ? Game.FsgLilac : new Rgba(0.85f, 0.8f, 1f), 50f, FormPose(t), alpha))
            {
                FormDone(at, mode);
                return;
            }
            var p = msDouble;
            p.Id = -5000;  // (no walk of its own)
            p.Kit = Kit.Ninja;
            p.Role = Role.Dps;
            p.Def = Defs.Get(p.Role);
            p.MaxHp = p.Hp = 1f;
            mTintCol = ink; mTintA = 0.78f;
            MsHero(p, (int)p.Role, V3(16f, 9f, 27f), V3(12f, -8f, 24f), true, true, t);
            mTintA = 0f;
            msGloss = 0.2f;
            float sway = Mathf.Sin(t * 11f + at.X * 0.05f) * 3f;
            for (int s = -1; s <= 1; s += 2)
                MsSpike(V3(-5f, s * 1.6f, 36f), V3(-24f, s * 6f + sway, 33f + s * 3f), 2.2f, FsgRed, 5);
            m3Bias = 2f;
            for (int s = -1; s <= 1; s += 2)
                MsGlow(7f, s * 2.4f, 41f, 0.6f, 1.6f, 0.7f, Rgba.White);
            m3Bias = 0f;
            msGloss = 0.95f;
            MsLimb(V3(13f, 9f, 26f), V3(19f, 9f, 29f), 0.9f, 0.9f, FsgLacquer, 6);
            MsSpike(V3(19f, 9f, 29f), V3(44f, 7f, 39f), 1.5f, new Rgba(0.93f, 0.92f, 1f), 5);
            MsWhole();
            MsThingEnd();
            FormDone(at, mode);
        }

        /// An id for a copy (a shadow, a shade) that no player owns: in turn, from the start each frame.
        int FormCopy()
        {
            if (formCopyAt != Time.frameCount)
            {
                formCopyAt = Time.frameCount;
                formCopies = 0;
            }
            return FormThings + 900000 + (++formCopies & 0xfff);
        }
        int formCopies, formCopyAt = -1;

        /// Forbidden Path's beast, `up` px off the floor: a long black hunter in a red glow, low on four clawed legs, `ph` its stride; `shade`: Shadow Rend's copy.
        void MsBeastForm(int id, V2 at, float face, float unit, float up, float ph, bool moving, bool shade, float t, float alpha)
        {
            int mode = pvMode;
            if (!MsThingBegin(id, at, face, unit, shade ? Game.FpRed : BeastRim.Mix(Game.FpRed, 0.6f), 60f, FormPose(ph + t * 0.3f), alpha * (shade ? 0.8f : 1f), 0f, up))
            {
                FormDone(at, mode);
                return;
            }
            Rgba ink = Game.FpInk.Mix(new Rgba(0.3f, 0.1f, 0.16f), 0.45f), dark = Game.FpInk.Mix(ink, 0.4f), claw = Game.FpRed;
            float gait = up > 6f ? 0f : 1f, bob = Mathf.Sin(ph * 2f) * 1.1f * (moving ? 1f : 0.3f), leap = Mathf.Clamp01(up / 40f);
            if (BmAb("ForbiddenBeast"))
            {
                AbBeast(ph, moving, leap, t);
                MsThingEnd();
                FormDone(at, mode);
                return;
            }
            msGloss = 0.45f;
            MsBlob(-20f, 0f, 24f + bob, 13f, 10f, 9.6f, ink);  // haunches, belly, chest
            MsBlob(-4f, 0f, 24.6f + bob * 0.6f, 17f, 9f, 8.4f, ink);
            MsBlob(13f, 0f, 26f - bob * 0.5f, 13.6f, 11f, 11f, ink);
            MsLimb(V3(18f, 0f, 30f - bob * 0.5f), V3(31f, 0f, 36f - bob), 8f, 6.4f, ink, 10);
            for (int i = 0; i < 9; i++)  // the hackles down its spine, a red one between the black
            {
                float x = 22f - i * 6.2f, h = 9f * (1f - 0.07f * i) * (1f + 0.12f * Mathf.Sin(t * 6f + i));
                MsSpike(V3(x, 0f, 32f + (i < 3 ? 4f - i : 0f)), V3(x - 8f, (i % 2 == 0 ? 1f : -1f) * 1.8f, 32f + h), 3.2f, i % 2 == 0 ? dark : BeastSpine, 5);
            }
            MsPart(V3(35f, 0f, 38f - bob), 0.14f);  // the head
            MsBlob(0f, 0f, 0f, 8.6f, 7.4f, 7f, ink);
            MsLimb(V3(4f, 0f, -0.6f), V3(15f, 0f, -2.6f), 5f, 3.2f, ink, 9);
            MsLimb(V3(3f, 0f, -4.4f), V3(13f, 0f, -7f - 1.4f * Mathf.Abs(Mathf.Sin(t * 3f))), 3.4f, 2.2f, dark, 8);  // the jaw
            for (int s = -1; s <= 1; s += 2)
            {
                MsSpike(V3(-2f, s * 4.6f, 4f), V3(-10f, s * 8.6f, 15f), 3f, dark, 6);
                m3Bias = 2f;
                MsGlow(6f, s * 4.2f, 2.4f, 2f, 1.5f, 1.2f, BeastEye);
                MsSpike(V3(4.6f, s * 4.8f, 2.8f), V3(-7f, s * 8f, 5.4f), 0.7f, BeastEye, 4);
                MsSpike(V3(13f, s * 1.8f, -4f), V3(13.4f, s * 1.9f, -8f), 0.8f, new Rgba(1f, 0.86f, 0.84f), 5);
                m3Bias = 0f;
            }
            MsWhole();
            for (int l = 0; l < 4; l++)
            {
                bool front = l < 2;
                float s = l % 2 == 0 ? -1f : 1f, off = (front ? 0f : MathX.Pi) + (l % 2) * 0.6f, sw = Mathf.Sin(ph + off) * 14f * gait + (front ? 13f : -15f) * leap;
                float lift = Mathf.Max(0f, Mathf.Cos(ph + off)) * 6f * gait * (moving ? 1f : 0f) + 7f * leap;
                Vector3 hip = V3(front ? 14f : -21f, s * 8f, 24f + bob * 0.5f), foot = V3((front ? 19f : -20f) + (moving || leap > 0f ? sw : 0f), s * 11f, 2.4f + lift);
                MsBlob(hip.x, hip.y, hip.z, front ? 7f : 8.4f, 4.6f, 8f, ink);
                MsArm(hip, foot, V3(front ? -1f : 1f, s * 0.2f, 0f), Mathf.Max(26f, (foot - hip).magnitude + 0.6f), 5f, 3.8f, 2.8f, ink, dark);
                MsBlob(foot.x + 2f, foot.y, foot.z, 5f, 3.8f, 2.6f, dark);
                for (int j = -1; j <= 1; j++)
                    MsSpike(V3(foot.x + 5f, foot.y + j * 2.2f, foot.z), V3(foot.x + 11f, foot.y + j * 3f, Mathf.Max(0.6f, foot.z - 1.6f)), 1f, claw, 4);
            }
            Vector3 tail = V3(-31f, 0f, 27f + bob);
            for (int i = 1; i <= 7; i++)
            {
                float u = i / 7f;
                Vector3 q = V3(-31f - 38f * u, Mathf.Sin(ph * 0.5f + t * 2f + u * 4f) * 9f * u, 27f + bob - 9f * u + 20f * u * u);
                MsLimb(tail, q, 4.6f * (1.1f - u) + 0.6f, 4.6f * (1f - u) + 0.6f, i > 5 ? BeastSpine : dark, 7);
                tail = q;
            }
            MsWhole();
            MsThingEnd();
            FormDone(at, mode);
        }

        /// A heart `s` px across each lobe, its point `z` off the floor, turned to the camera; `sq`: how hard it squeezes.
        void MsHeartForm(int id, V2 at, float s, float z, Rgba body, float sq, float t, float alpha)
        {
            int mode = pvMode;
            V2 cam = new V2(pvCam.x - at.X, pvCam.y - at.Y);
            if (!MsThingBegin(FormThings + 800000 + id, at, cam.Angle + 0.25f, s / 10f, Game.HbCrest, 34f, FormPose(t), alpha, 0f, z))
            {
                FormDone(at, mode);
                return;
            }
            if (BmAb("BloodHeart"))  // (AbilityStones.cs)
            {
                BmHeart(body, sq, t);
                MsThingEnd();
                FormDone(at, mode);
                return;
            }
            Rgba lit = body.Mix(Game.HbCrest, 0.3f + 0.4f * sq), dark = body.Mix(HsVein, 0.35f);
            msGloss = 0.95f;
            for (int k = -1; k <= 1; k += 2)
            {
                MsBlob(0f, k * 4.7f, 15.4f, 6.2f, 6.4f, 6.4f, body);
                MsBlob(1.4f, k * 4.9f, 16.4f, 5.4f, 5f, 5f, lit);
            }
            MsBlob(0f, 0f, 11.4f, 6.4f, 8.6f, 6.6f, body);
            MsLimb(V3(0f, 0f, 9.4f), V3(0f, 0f, 1.4f), 7.4f, 1.1f, body, 12);
            Vector3 a0 = V3(-0.8f, 0.6f, 18f);  // the aorta, arched over, and two vessels off it
            for (int i = 1; i <= 5; i++)
            {
                float a = MathX.Pi * 0.9f * i / 5f;
                Vector3 a1 = V3(-0.8f, 0.6f - 3f * (1f - Mathf.Cos(a)), 20f + 5f * Mathf.Sin(a));
                MsLimb(a0, a1, 2.1f, 2f, dark, 9);
                a0 = a1;
            }
            MsLimb(V3(-0.8f, -1.4f, 24f), V3(-1.4f, -1f, 27.6f), 1f, 0.9f, dark, 7);
            MsLimb(V3(-0.8f, 3f, 19f), V3(-0.8f, 5.4f, 23.4f), 1.5f, 1.3f, HsVein, 8);
            m3Bias = 2f;
            MsVein(V3(6.6f, -0.6f, 15.4f), V3(7f, -2.2f, 10.6f), 0.4f, HsVein);
            MsVein(V3(7f, -2.2f, 10.6f), V3(4.2f, -0.4f, 4.4f), 0.4f, HsVein);
            MsVein(V3(6.8f, -1.6f, 13f), V3(5.4f, -6.4f, 14.4f), 0.32f, HsVein);
            MsVein(V3(7f, -1.6f, 10f), V3(5.4f, 5.6f, 13.4f), 0.32f, HsVein);
            m3Bias = 0f;
            MsWhole();
            MsThingEnd();
            FormDone(at, mode);
        }
    }
}
