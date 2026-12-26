using UnityEngine;

namespace Arena
{
    /// The Knight's works, made in Blender (AbilityBlender.cs, whose switch they share; Tools/Blender/relics.py), posed on the clocks of the looks they
    /// stand in for: the Trojan Horse, the Ballista, the Siege Bell, the three standards, the Hallowed Blade, Excalibur, the Chalice of Life, the
    /// Drawbridge, the plates of Shield Wall, Last Stand and Fortress, the Sanctum Glass, Cavalry Call's lancers, Cannon Call's ball, the Warhorn
    /// Volley's horn, Holy Lance Rain's lances; and the caltrops, the Decoy Dummy and Breach's hammer. What is only light (beams, rings, glows, the
    /// Fortress's dome) stays as its look draws it.
    public partial class ArenaApp
    {
        const int KwThings = 70000000;  // (theirs, for the kept triangles, past the zones' ids: + a zone's or a player's, or KwId's)
        int kwN;
        float kwAt = -1f;

        /// An id for one that has none of its own (a plate, an effect's): the next of this frame's.
        int KwId()
        {
            if (kwAt != game.AnimT)
            {
                kwAt = game.AnimT;
                kwN = 0;
            }
            return KwThings + 5000000 + kwN++;
        }

        /// A place of the arena's, `z` px over the floor, in the frame of the figure begun.
        Vector3 KwAt(V2 p, float z) => V3(((p.X - mO.X) * mDir.X + (p.Y - mO.Y) * mDir.Y) / mU, ((p.X - mO.X) * mSide.X + (p.Y - mO.Y) * mSide.Y) / mU, z / mU);

        static BmBone KwMoved(BmBone b, float x, float y, float z) => new BmBone { O = b.At(V3(x, y, z)), X = b.X, Y = b.Y, Z = b.Z };

        /// Facing you, turned a little by `off`.
        float KwFace(V2 at, float off) => new V2(pvCam.x - at.X, pvCam.y - at.Y).Angle + off;

        // --- What stands there ------------------------------------------------------------------------------------------

        void AbHorse(Zone z, float bob, bool litL, bool litR, float t)
        {
            float roll = z.Marched / 9f, rock = bob * 0.012f;
            BmHang("cart", BmBone.Root);
            for (int i = 0; i < 4; i++)
            {
                float s = i % 2 == 0 ? 1f : -1f;
                AbPut("wheel", V3(i < 2 ? -31f : 23f, s * 23.2f, 9.6f), V3(Mathf.Cos(roll), 0f, -Mathf.Sin(roll)), V3(0f, s, 0f), V3(Mathf.Sin(roll), 0f, Mathf.Cos(roll)));
            }
            var body = BmBone.Root.Turn(V3(-6f, 0f, 20f), rock, 0f, 0.4f * rock, V3(0f, 0f, 0.35f * bob));
            BmHang("barrel", body);
            bmHot = HorseGoldC.WithAlpha(1f);
            if (litL)
                BmHang("slit", body, 1f);
            if (litR)
                BmHang("slit", body.Mirror(), 1f);
            var neck = body.Turn(V3(20f, 0f, 54f), 0.05f * bob, 0.02f * Mathf.Sin(t * 0.9f));
            BmHang("neckF", neck);
            var head = neck.Turn(V3(36f, 0f, 86f), 0.09f * bob);
            BmHang("head", head);
            bmHot = (game.HorseHunted(z) ? BeastRage : new Rgba(1f, 0.9f, 0.62f)).WithAlpha(1f);
            BmHang("eyes", head, 0.6f);
            bmHot = default(Rgba);
            BmHang("rope", body.Turn(V3(-44f, 0f, 52.5f), 0.06f * bob, 0f, Mathf.Sin(t * 3f) * 0.16f));
        }

        /// Its stand square to the arena, its bow turning with the aim on it: `h` px up as it comes down.
        void AbBallista(Zone z, BaVis v, float h, float scale, float alpha)
        {
            float hit = v.HitT > 0f ? 0.5f * v.HitT / 0.12f : 0f;
            if (!MsThingBegin(z.Id, z.Pos, z.Aim, BaK * scale, Game.BaGold, 96f, 0, alpha, hit, h))
                return;
            if (BmAb("Ballista"))
            {
                float pull = z.BoltsLeft > 0 ? 1f - Mathf.Clamp01(z.GunCd / Mathf.Max(0.01f, Game.BaReload)) : 1f, nut = -34f + (1f - pull) * 34f, kick = v.Recoil * 8f;
                BmHang("base", BmBone.Root.Turn(Vector3.zero, 0f, z.Aim));
                var f = BmBone.Root.Turn(V3(0f, 0f, 14f), -0.004f * kick, 0f, 0f, V3(-kick * 0.6f, 0f, 0f));
                BmHang("frame", f);
                BmHang("windlass", KwMoved(f, -62f, 0f, 17f).Turn(Vector3.zero, nut * 0.16f));
                Vector3 at = V3(nut, 0f, 28f);
                BmHang("nut", KwMoved(f, at.x, at.y, at.z));
                for (int s = -1; s <= 1; s += 2)
                {
                    var side = s > 0 ? f.Mirror() : f;
                    Vector3 root = V3(66f, -13.4f, 27f), tip = V3(22f + (1f - pull) * 15f, -92f - (1f - pull) * 5f, 27f);  // (the right one, as modelled)
                    var arm = BmBone.Along(root, tip - root, Vector3.forward);
                    BmHang("arm", new BmBone { O = side.At(arm.O), X = side.Way(arm.X), Y = side.Way(arm.Y), Z = side.Way(arm.Z) });
                    Vector3 a = side.At(root + (tip - root) * 0.985f), d = f.At(at) - a;
                    BmHang("string", BmBone.Along(a, d, Vector3.forward), 0.6f, 1f, d.magnitude / 10f);
                }
                if (z.BoltsLeft > 0 && pull > 0.95f)
                    BmHang("bolt", KwMoved(f, nut + 2f, 0f, 28.4f), 0.8f, 0.9f);
            }
            MsThingEnd();
        }

        /// A bolt of its in flight: its tail 100 px behind the shot.
        void AbBallistaBolt(Bullet b, V2 dir)
        {
            if (MsThingBegin(KwThings + b.Id % 1000000, b.Pos - dir * 100f, dir.Angle, 1.1f, Game.BaGold, 60f, 0, 1f, 0f, 27f))
            {
                if (BmAb("BallistaBolt"))
                    BmHang("bolt", BmBone.Root.Turn(Vector3.zero, 0f, 0f, game.AnimT * 14f));
                MsThingEnd();
            }
        }

        /// The ghostly bell on its yoke, across the screen, swinging; white as it tolls.
        void AbBell(Effect fx, float alpha, float lift, float swing, float flash)
        {
            if (!MsThingBegin(KwId(), fx.Pos, KwFace(fx.Pos, 0.95f), 1f, BellGhost, 80f, 0, 0.8f * alpha, 0.5f * flash, lift))
                return;
            if (BmAb("SiegeBell"))
            {
                bmTint = new Rgba(0.70f, 0.80f, 0.82f);
                bmHot = BellHi.WithAlpha(flash);
                BmHang("yoke", BmBone.Root);
                var on = BmBone.Root.Turn(V3(0f, 0f, 64f), 0f, 0f, swing);
                BmHang("clapper", on.Turn(V3(0f, 0f, 48f), 0f, 0f, -swing * 1.1f - 0.5f * Mathf.Sin(swing * 2.2f)));
                BmHang("bell", on);
                bmHot = default(Rgba);
            }
            MsThingEnd();
        }

        /// A standard planted, its cloth in the wind; `fold` 0-1: it droops and gathers up.
        void AbStandard(Zone z, float t, float fold, float alpha, float up, float kick)
        {
            string name = z.Kind == ZoneKind.AegisStandard ? "AegisStandard" : z.Kind == ZoneKind.PilgrimsStandard ? "PilgrimsStandard" : "WarStandard";
            if (!MsThingBegin(z.Id, z.Pos, KwFace(z.Pos, 0.35f), 1f, BnGlow(z.Kind), 90f, 0, alpha, 0f, up))
                return;
            if (BmAb(name))
            {
                var on = BmBone.Root.Turn(Vector3.zero, 0.012f * Mathf.Sin(t * 1.7f) - 0.02f * kick, 0f, 0.03f * kick, V3(0f, 0f, -0.7f * kick));
                BmHang("pole", on);
                float s = 1f - 0.55f * fold;
                on.O += on.Z * (68f * (1f - s)); on.Z *= s;
                BmCloth("cloth", on, V3(0f, 0f, 67f), V3(3f + 2.4f * Mathf.Sin(t * 1.3f) + Mathf.Min(14f, up * 0.3f), 1.6f * Mathf.Sin(t * 0.9f), Mathf.Min(20f, up * 0.4f)), 2.1f, t * 0.75f, 1f - 0.2f * fold, 0f, 0f, 0.4f);
            }
            MsThingEnd();
        }

        /// The Hallowed Blade point down `up` px over the floor, `glow` 0-1.
        void AbHallowed(V2 at, float up, float s, float a, float glow, float t)
        {
            if (!MsThingBegin(KwId(), at, KwFace(at, 0.3f + 0.10f * Mathf.Sin(t * 0.6f)), s, HbGold, 185f, 0, a, 0.10f + 0.14f * glow, up - (up > 1f ? 0f : 5f)))
                return;
            if (BmAb("HallowedBlade"))
                BmHang("sword", BmBone.Root);
            MsThingEnd();
        }

        /// Excalibur from the knight's hands along `ang`, `len` long: growing as it is drawn, raised (seen shorter) before the Judgement.
        void AbExcalibur(Player p, V2 hilt, float ang, float len, float flash)
        {
            float full = Game.ExcSwordLen, z = (PvHeroes ? MsHeldZ * MsHeroU : FigChest + 3f) * p.Def.BodyR / 18f;
            bool drawn = p.ExcAge >= Game.ExcDraw;
            float big = full / 190f * Mathf.Max(1f, len / full), nose = drawn && len < full * 0.995f ? Mathf.Acos(Mathf.Clamp01(len / full)) : 0f;
            if (!MsThingBegin(KwThings + 2000000 + p.Id, hilt, ang, big, Game.ExcGold, 195f, 0, 1f, 0.35f * flash, z))
                return;
            if (BmAb("Excalibur"))
            {
                bmHot = new Rgba(1f, 0.97f, 0.8f, 0.6f * flash);
                var on = BmBone.Root.Turn(Vector3.zero, -nose);
                BmHang("hilt", on);
                float k = drawn ? 1f : Mathf.Clamp((len - 25f) / (full - 25f), 0.05f, 1f);
                on.O += on.X * (25f * (1f - k));
                BmHang("blade", on, 0f, 1f, k);
                bmHot = default(Rgba);
            }
            MsThingEnd();
        }

        /// The Chalice `lift` px up, `level` 0-1 of it left.
        void AbChalice(V2 at, float lift, float s, float a, float level, float t)
        {
            if (MsThingBegin(KwId(), at, KwFace(at, 0.5f), s, ChGold, 52f, 0, a, 0f, lift))
            {
                if (BmAb("Chalice"))
                {
                    if (level > 0.02f)
                        BmHang("wine", KwMoved(BmBone.Root, 0f, 0f, 23f + 14f * level).Turn(Vector3.zero, 0.03f * Mathf.Sin(t * 2.6f), t * 0.4f, 0.03f * Mathf.Cos(t * 2.1f)), 0f, 0.62f + 0.38f * Mathf.Sqrt(level));
                    BmHang("cup", BmBone.Root);
                }
                MsThingEnd();
            }
            EfUp();
        }

        // --- The Drawbridge ---------------------------------------------------------------------------------------------

        /// The gatehouse, risen `up` of its way: two towers and the beam between them.
        void AbGatehouse(Zone z, float up)
        {
            V2 at = BW(z, -12f, 0f);
            if (up < 0.02f || !MsThingBegin(KwThings + z.Id % 1000000, at, z.Aim, 1f, OakGlint, 110f, 0, Mathf.Clamp01(up * 2f)))
                return;
            if (BmAb("Drawbridge"))
            {
                float wide = Game.BridgeHalfWidth + 16f;
                var on = KwMoved(BmBone.Root, 0f, 0f, -68f * (1f - up));
                BmHang("tower", KwMoved(on, 0f, wide, 0f));
                BmHang("tower", KwMoved(on, 0f, -wide, 0f));
                BmHang("lintel", on);
            }
            MsThingEnd();
        }

        /// The deck, hinged at the gate and still `theta` from down, on its chains until they snap; at the end its planks drop out from the far end.
        void AbBridge(Zone z, float age, float theta, float alpha)
        {
            float len = Game.BridgeLength, crumble = BridgeCrumbleAt(z), wide = Game.BridgeHalfWidth;
            if (!MsThingBegin(z.Id, BW(z, 0f, 0f), z.Aim, 1f, OakGlint, len, 0, alpha))
                return;
            if (BmAb("Drawbridge"))
            {
                bmLv = Mathf.Max(bmLv, 1);  // (twenty-three lengths of it)
                var deck = BmBone.Root.Turn(Vector3.zero, -theta);
                int n = Mathf.CeilToInt(len / BridgePlank);
                for (int i = 0; i < n; i++)
                {
                    float gone = age >= crumble ? Mathf.Clamp01((age - (crumble + (1f - i / (float)n) * 0.55f)) / 0.3f) : 0f, w = Mathf.Min(BridgePlank, len - i * BridgePlank) / BridgePlank;
                    if (gone >= 1f)
                        continue;
                    mAlpha = alpha * (1f - gone);
                    var on = KwMoved(deck, i * BridgePlank, 0f, 0f);
                    if (gone > 0f)
                        on = on.Turn(V3(11f, 0f, 0f), 0.9f * gone * (KHash(i) - 0.5f), 0.5f * gone * (KHash(i * 2.3f) - 0.5f), 0.5f * gone * (KHash(i * 5.1f) - 0.5f), V3(0f, 0f, -14f * gone * gone));
                    BmHang("plank", on, 0f, 1f, w);
                    if (theta > 0.03f)
                        BmHang("under", on, 0f, 1f, w);
                }
                mAlpha = alpha;
                float snapped = Mathf.Clamp01((age - Game.BridgeChainsSnap) / 0.5f), slack = 1f - KEo(snapped);
                for (int s = -1; s <= 1 && age < Game.BridgeSlam + 0.1f; s += 2)
                {
                    Vector3 from = V3(-1f, s * (wide + 16f), 51.6f), to = deck.At(V3(len * 0.62f, s * (wide - 4f), 6f)), mid = (from + to) * 0.5f;
                    if (age < Game.BridgeChainsSnap)
                    {
                        AbChain(from, to);
                        continue;
                    }
                    mAlpha = alpha * (1f - snapped * 0.9f);
                    AbChain(from, Vector3.Lerp(from + V3(6f, 0f, -44f), mid, slack));
                    AbChain(to, Vector3.Lerp(to, mid, slack));
                }
            }
            MsThingEnd();
        }

        void AbChain(Vector3 from, Vector3 to)
        {
            Vector3 d = to - from;
            float far = d.magnitude;
            if (far < 6f)
                return;
            int n = Mathf.Max(1, Mathf.RoundToInt(far / 48f));
            for (int i = 0; i < n; i++)
                BmHang("chain", BmBone.Along(from + d * (i / (float)n), d, Vector3.forward), 0f, 1f, far / n / 48f);
        }

        // --- Walls ------------------------------------------------------------------------------------------------------

        /// A plate of Shield Wall's or Last Stand's standing on the floor (EfPlate3D, whose arguments these are); false: no model.
        bool AbPlate(V2 c, V2 radial, float jolt, float wide, float z, Rgba col, Rgba rim, bool crest, float worn, float cracked)
        {
            if (!AbThing("ShieldPlate"))
                return false;
            float white = Mathf.Clamp01(Mathf.Min(col.R, Mathf.Min(col.G, col.B)) * 2.2f - 1.3f);
            if (MsThingBegin(KwId(), c, radial.Angle + MathX.Pi / 2f + jolt, 1f, rim, 40f, 0, col.A, 0.7f * white, z))
            {
                if (BmAb("ShieldPlate"))
                {
                    float w = wide / 10f;
                    bmTint = new Rgba(col.R * 0.95f, col.G * 0.95f, col.B * 0.97f);
                    BmHang("plate", BmBone.Root, 0f, 1f, w);
                    bmTint = Rgba.White;
                    bmHot = rim.WithAlpha(1f);
                    BmHang("rim", BmBone.Root, 0f, 1f, w);
                    if (cracked > 0f)
                    {
                        bmHot = new Rgba(1f, 0.55f, 0.24f);
                        mAlpha = col.A * Mathf.Clamp01(0.35f + worn * 0.65f);
                        BmHang("wear", BmBone.Root, 0.3f, 1f, w);
                        mAlpha = col.A;
                    }
                    bmHot = default(Rgba);
                    if (crest)
                        BmHang("crest", BmBone.Root, 0.5f);
                }
                MsThingEnd();
            }
            EfUp();
            return true;
        }

        /// A stake behind Last Stand's wall, driven in at a slant from `top` px up at `from` to the floor at `to`.
        void AbStake(V2 from, float top, V2 to, float alpha)
        {
            if (MsThingBegin(KwId(), to, (from - to).Angle, 0.85f, StandRim, 44f, 0, alpha))
            {
                if (BmAb("ShieldPlate"))
                {
                    Vector3 up = KwAt(from, top);
                    bmTint = new Rgba(0.62f, 0.72f, 0.88f);
                    BmHang("stake", BmBone.Along(V3(0f, 0f, -2f), Vector3.Cross(V3(0f, 1f, 0f), up), up));
                }
                MsThingEnd();
            }
            EfUp();
        }

        /// A length of the Fortress's rampart at `mid`, its face outward along `a`.
        void AbRampart(V2 mid, float a, float wide, float z, Rgba body, Rgba rim, bool flash)
        {
            if (!MsThingBegin(KwId(), mid, a + MathX.Pi / 2f, 1f, rim, 40f, 0, Mathf.Min(1f, rim.A), flash ? 0.55f : 0f, z))
                return;
            if (BmAb("RampartPlate"))
            {
                bmTint = new Rgba(Mathf.Min(1f, body.R * 1.4f), Mathf.Min(1f, body.G * 1.4f), Mathf.Min(1f, body.B * 1.4f));
                BmHang("plate", BmBone.Root, 0f, 1f, wide / 40f);
                bmTint = Rgba.White;
                bmHot = rim.WithAlpha(1f);
                BmHang("rim", BmBone.Root, 0f, 1f, wide / 40f);
                bmHot = default(Rgba);
            }
            MsThingEnd();
        }

        /// The Sanctum Glass: its seven panes in their leads, `half` to each side, risen `boot`; each lights as it heals, and cracks as `crack` fills.
        void AbGlass(Player p, float half, float boot, float crack)
        {
            float seg = 2f * half / Game.GlassPanels, k = seg / 32f, tall = Mathf.Max(0.05f, boot);
            if (!MsThingBegin(KwThings + 3000000 + p.Id, p.GlassPos, Game.GlassAcross(p).Angle, 1f, Game.GlassGold, 150f))
                return;
            if (BmAb("SanctumGlass"))
            {
                Vector3 y = V3(0f, 1f, 0f), up = V3(0f, 0f, tall);
                for (int i = 0; i < Game.GlassPanels; i++)
                {
                    Vector3 at = V3(-half + (i + 0.5f) * seg, 0f, 0f);
                    float lit = glassFlash[i];
                    bmTint = Game.GlassColors[i].Mix(Rgba.White, 0.35f * lit);
                    mWhite = 0.35f * lit;
                    AbPut("pane", at, Vector3.right, y, up, sx: k);
                    bmTint = Rgba.White; mWhite = 0f;
                    AbPut("lead", at, Vector3.right, y, up, sx: k);
                    bmHot = Game.GlassColors[i].Mix(Rgba.White, 0.3f + 0.5f * lit).WithAlpha(1f);
                    AbPut("gem", at, Vector3.right, y, up, sx: k);
                    bmHot = default(Rgba);
                    if (crack > 0.33f)
                        AbPut("crack", at, i % 2 == 0 ? Vector3.right : -Vector3.right, y, up, sx: k);
                    if (crack > 0.75f)
                        AbPut("crackB", at, i % 2 == 0 ? Vector3.right : -Vector3.right, y, up, sx: k);
                }
                for (int s = -1; s <= 1; s += 2)
                    AbPut("post", V3(s * (half + 1.5f), 0f, 0f), Vector3.right, y, up);
            }
            MsThingEnd();
        }

        // --- Riders and shot --------------------------------------------------------------------------------------------

        static readonly AbGait lancerGait = new AbGait { Fore = V3(14.6f, 6.2f, 23f), Hind = V3(-18f, 6.4f, 25f), ForeA = 10.5f, ForeB = 10.6f, HindA = 11.5f, HindB = 11.8f, Ankle = 3.6f, Stride = 11.5f, Lift = 6.5f, Gallop = true };

        /// Cavalry Call's lancer at a gallop, his lance couched (MsCavLancer, whose clocks these are).
        void AbLancer(float run, float going, float t)
        {
            float beat = Mathf.Sin(run), rise = Mathf.Abs(beat) * 3f * going;
            var body = BmBone.Root.Turn(V3(0f, 0f, 28f), 0.07f * going * Mathf.Sin(run + 0.6f), 0f, 0f, V3(0f, 0f, rise));
            BmHang("body", body);
            AbLegs(lancerGait, body, run, going);
            BmCloth("cap", body, V3(0f, 0f, 27f), V3(-3.4f * going, 0f, 1.2f * going), 0.5f + 0.9f * going, run * 0.8f + t * 0.5f, 1f + 0.10f * going * Mathf.Max(0f, -beat), 0.1f);
            var neck = body.Turn(V3(16f, 0f, 32f), 0.10f * going - 0.10f * going * beat);
            BmHang("neckF", neck);
            BmHang("head", neck.Turn(V3(29f, 0f, 50f), 0.04f + 0.08f * going * Mathf.Sin(run - 0.8f)));
            float wag = Mathf.Sin(run * 1.3f) * 3f;
            abC[0] = body.At(V3(-27.6f, 0f, 33.5f)); abC[1] = abC[0] + V3(-8.5f, wag * 0.3f, 2.6f * going - 1f); abC[2] = abC[0] + V3(-17f, wag * 0.8f, 1.6f * going - 8f * (1f - going) - 2f); abC[3] = abC[0] + V3(-24f - 3f * going, wag * 1.4f, -5f - 14f * (1f - going));
            AbAlong("tail", 4, 30f, Vector3.forward);
            var rider = body.Turn(V3(-2.4f, 0f, 41f), 0.10f * going - 0.05f * going * Mathf.Sin(run + 0.2f), 0f, 0f, V3(0f, 0f, 0.8f * going * Mathf.Max(0f, Mathf.Sin(run - 0.7f))));
            BmHang("rider", rider);
            float back = 2f + 17f * going, flap = Mathf.Sin(run * 1.7f) * 3f;
            BmCloth("cape", rider, V3(-7f, 0f, 57f), V3(-back, flap * 0.4f, 9f * going + flap * 0.3f), 1.8f, t + run * 0.5f, 1f + 0.15f * going, 0.6f);
            var lance = rider.Turn(V3(4f, 11.4f, 47f), 0.012f * going * Mathf.Sin(run * 2f));
            BmHang("lance", lance);
            Vector3 at = lance.At(V3(81f, 6.35f, 44.7f)), w = lance.Way(V3(-0.97f, 0.20f, 0.12f));
            for (int i = 0; i < 5; i++)
                abC[i] = at + w * (7.4f * i) + V3(0f, (0.4f + 0.55f * i) * Mathf.Sin(run * 1.9f + t * 5f - i * 1.15f), -0.22f * i * i * (1.6f - going));
            AbAlong("pennant", 5, 30f, V3(0f, -0.35f, 1f), 0.8f, 0.4f);
        }

        /// Cannon Call's ball, its middle `z` up and `size` of the full one's; its fuse burns until it lands.
        void AbCannonball(V2 at, float z, float size, float spin, bool fuse, float alpha = 1f)
        {
            if (MsThingBegin(KwId(), at, 0.6f, size, CcEmber, 24f, 0, alpha, 0f, z))
            {
                if (BmAb("Cannonball"))
                {
                    var on = BmBone.Root.Turn(Vector3.zero, 0.5f * Mathf.Sin(spin), 0f, 0.35f + spin);
                    BmHang("body", on);
                    if (fuse)
                        BmHang("fuse", on);
                }
                MsThingEnd();
            }
            EfUp();
        }

        /// The war horn along its curve from the hand at `a` by `c` to its mouth at `b`, `z` up and rising.
        void AbWarhorn(V2 a, V2 c, V2 b, float z, float alpha)
        {
            if (MsThingBegin(KwId(), a, (b - a).Angle, 1f, VolHornBand, 50f, 0, alpha))
            {
                if (BmAb("Warhorn"))
                {
                    for (int i = 0; i < 5; i++)
                    {
                        float s = i / 4f;
                        abC[i] = KwAt(VolBezier(a, c, b, s), z + 7f * s * s);
                    }
                    AbAlong("horn", 5, 60f, Vector3.forward);
                    Vector3 way = (abC[1] - abC[0]).normalized;
                    BmHang("glove", BmBone.Along(abC[0] - Vector3.forward * 3f, V3(0f, 0f, 1f), way), 0.4f);
                }
                MsThingEnd();
            }
            EfUp();
        }

        /// A holy lance, its point `up` px over the floor (at rest a little in it, leaning).
        void AbHolyLance(V2 at, float up, float s, float a, float lean)
        {
            if (MsThingBegin(KwId(), at, KwFace(at, 0.2f + lean), s, LrGold, 50f, 0, a, 0.12f, up))
            {
                if (BmAb("HolyLance"))
                    BmHang("body", BmBone.Root.Turn(Vector3.zero, 0.14f * Mathf.Sin(lean * 5f), 0f, 0.16f * Mathf.Cos(lean * 3f) * (up > 1f ? 0f : 1f), V3(0f, 0f, up > 1f ? 0f : -2.5f)));
                MsThingEnd();
            }
            EfUp();
        }

        // --- What others put down ---------------------------------------------------------------------------------------

        void AbCaltrop(bool bent)
        {
            BmHang("legs", BmBone.Root);
            BmHang(bent ? "bent" : "spike", BmBone.Root);
        }

        /// The dummy, squashed by `sx` and `sy`, its head rolling with `sway` and turned up at you.
        void AbDecoy(float sx, float sy, float sway)
        {
            AbPut("body", Vector3.zero, V3(sx, 0f, 0f), V3(0f, sx, 0f), V3(0f, 0.06f * sway, sy));
            var head = BmBone.Root.Turn(V3(0f, 0f, 28f), -0.26f, 0f, -0.16f * sway, V3(0f, sway * 2.6f, 28f * (sy - 1f)));
            BmHang("head", head, 0.3f, 0.5f + 0.5f * sx);
        }

        /// The canister it comes in, thrown: tumbling `z` up.
        void AbDecoyCanister(Zone z, V2 at, float up, float turn)
        {
            if (!MsThingBegin(z.Id, at, z.Aim, 1f, DecoyCross, 20f, 0, 1f, 0f, up + 5f))
                return;
            if (BmAb("DecoyDummy"))
                BmHang("canister", BmBone.Root.Turn(Vector3.zero, turn, 0.4f * turn));
            MsThingEnd();
        }

        /// Breach's hammer of light, swung flat from `pivot` along `ang`, drawn in as `draw` goes to 1.
        void AbBreachHammer(V2 pivot, float ang, float draw, float alpha)
        {
            if (MsThingBegin(KwId(), pivot, ang, 1f, EngAmber, 155f, 0, alpha, 0f, 30f))
            {
                if (BmAb("BreachHammer"))
                {
                    float far = Mathf.Clamp01(draw * 1.6f), full = Mathf.Clamp01(draw * 2f - 0.8f);
                    var on = BmBone.Root.Turn(Vector3.zero, 0f, 0f, 0.35f * (1f - draw));
                    on.Y *= Mathf.Max(0.05f, far); on.Z *= Mathf.Max(0.05f, far);
                    BmHang("lines", on, 0.4f, 1f, Mathf.Max(0.1f, far));
                    mAlpha = alpha * full;
                    if (full > 0.03f)
                        BmHang("core", on);
                }
                MsThingEnd();
            }
            EfUp();
        }
    }
}
