using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The players' weapons made in Blender (Docs/BlenderModels.md, "The weapons"; Tools/Blender/weapons.py: a file a class) in the 3D view, in
    /// the hands of the figures made there (HeroBlender.cs). Every look keeps its own poses: where it would draw a flat weapon and arms it hands
    /// the same places to WpAdd and WpArm here (false: draw as before), and they are built as one figure with the body, so each hides the other
    /// where it should.
    ///   WpPose .. WpDone   a pose round `o` with its own arms (swords, poles, whips, gauntlets), held or mid-swing
    ///   WpHeld             what the model's own hands hold (guns, staffs, wands): HeldWeaponsBlender.cs
    ///   WpLoose            a weapon by itself, thrown
    /// Parts wait in `wpItems` until the relief or the effect they came from is done (WpFlush).
    public partial class ArenaApp
    {
        sealed class WpGroup { public BmModel M; public string Name; public float Reach = -1f; }  // (Reach: WpReachOf, Bodies.cs)
        static readonly Dictionary<string, WpGroup> wpGroups = new Dictionary<string, WpGroup>();
        static readonly string[] WpFiles = System.Array.ConvertAll(System.Enum.GetNames(typeof(Kit)), k => "Weapons" + k);

        /// A weapon's group by its name, in whichever class's file it is (a Wildcard holds any class's); null: none. `file`: a file to look in
        /// before the classes' (what is only ever thrown: "WeaponsThrown"; an enemy's own).
        static WpGroup WpFind(string name, Kit first, string file = null)
        {
            if (wpGroups.TryGetValue(name, out var g))
                return g;
            for (int i = file == null ? -1 : -2; i < WpFiles.Length && g == null; i++)
            {
                var m = BmModel.Get(i < -1 ? file : WpFiles[i < 0 ? (int)first : i]);
                if (m != null && m.Has(name))
                    g = new WpGroup { M = m, Name = name };
            }
            return wpGroups[name] = g;
        }

        /// Another group of the same file.
        static WpGroup WpIn(BmModel m, string name)
        {
            if (!wpGroups.TryGetValue(name, out var g) || g == null)
                wpGroups[name] = g = new WpGroup { M = m, Name = name };
            return g;
        }

        struct WpItem
        {
            public WpGroup G;            // null: an arm
            public Vector3 At, X;        // from the player's feet, px, in the arena's axes; what it points along
            public float Roll, Px, Sx, Wave, Flap, A;
            public bool Mirror;
            public Rgba Tint, Hot;
            public int Arm;              // 1 its right, -1 its left (At the hand, X what it holds)
        }
        readonly List<WpItem> wpItems = new List<WpItem>();

        /// What the last drawn body of a player leaves for its arms: its shoulders (in its own frame), and what its hands did last.
        internal sealed class WpBody { public V2 At; public Vector3 R, L, HandR, HandL; public float Thick = 1f, Aim, Alpha = 1f, White, BowUp, BowAt, BowDrawn = -99f; public int Frame = -99, Hands = -99; public BmBone Hips = BmBone.Root, Head = BmBone.Root; public float Lean, Wide = 1f; public Vector3 GoR, GoL, HeldR, HeldL; public int Gone = -99; public bool Free; public readonly HaBent[] Bent = { new HaBent(), new HaBent() }; }
        readonly Dictionary<int, WpBody> wpBodies = new Dictionary<int, WpBody>();
        readonly WpBody wpCopy = new WpBody();

        /// One of a dash's fading copies is drawn next (MoveFeel.cs): it has a body of its own, so the player's own weapon, drawn before its body, isn't left on the copy's.
        void WpCopyOf(int id, WpBody real, V2 at, float aim, float alpha)
        {
            if (real == null)
                return;
            wpCopy.R = real.R; wpCopy.L = real.L; wpCopy.Thick = real.Thick; wpCopy.Hands = 0;
            wpCopy.At = at; wpCopy.Aim = aim; wpCopy.Alpha = alpha; wpCopy.White = 0f; wpCopy.Frame = DrawnFrame;
            wpBodies[id] = wpCopy;
        }

        Player wpP;            // whose parts are waiting
        V2 wpO;                // the place their pose is round
        bool wpOn;             // a pose is being drawn
        Rgba wpTint = Rgba.White, wpHot;  // the next parts' colours (bmTint, bmHot)
        float wpFlap;  // over 0: WpLoose's next one beats its wings, this far into the beat (rad)
        bool wpMirror;  // WpLoose: a left hand of a right-hand part (the Brawler's fists)
        float wpA = 1f, wpZ, wpSlope, wpRoll;  // and their opacity, lift (px over the hands' height), rise along them, roll

        bool WpReady => pvProject && PvHeroes && HeroBlender && !pvEye && pvMode != 2;

        /// A pose round `o`: from here to WpDone, its parts go to WpAdd and its arms to WpArm. False: no figure of Blender's to hold it.
        bool WpPose(V2 o, float alpha, string part, Player p = null)
        {
            wpOn = false;
            if (!WpReady || game == null)
                return false;
            if (p == null)
            {
                float near = 60f;
                foreach (var q in game.Players.Values)
                {
                    float d = q.Disp.DistanceTo(o);
                    if (d < near && !q.Downed)
                    {
                        near = d;
                        p = q;
                    }
                }
            }
            if (p == null || HeroOf(p.Kit) == null || WpFind(part, p.Kit) == null)
                return false;
            if (wpItems.Count > 0 && wpP != p)
                WpFlush();
            wpP = p; wpO = o; wpOn = true; wpRested = false;
            WpPlain();
            wpA = alpha;
            return true;
        }

        void WpDone()
        {
            wpOn = false;
            if (wpRest >= 0)
                WpStance();  // (ReadyStance.cs)
        }

        void WpPlain()
        {
            wpTint = Rgba.White; wpHot = default(Rgba);
            wpA = 1f; wpZ = wpSlope = wpRoll = 0f;
        }

        /// A part of the pose: its origin at `at` (the arena), pointing along `dir`, `px` a unit, `sx` times as long. False: not drawn here.
        bool WpAdd(string part, V2 at, V2 dir, float px = 1f, float sx = 1f, bool mirror = false, float wave = 0f)
        {
            if (!wpOn)
                return false;
            var g = WpFind(part, wpP.Kit);
            if (g == null)
                return false;
            V2 d = at - wpO;
            wpItems.Add(new WpItem { G = g, At = new Vector3(d.X, d.Y, wpZ), X = new Vector3(dir.X, dir.Y, wpSlope).normalized, Roll = wpRoll, Px = px, Sx = sx, Wave = wave, A = wpA, Mirror = mirror, Tint = wpTint, Hot = wpHot });
            return true;
        }

        /// The pose's arm on that side (1 right, -1 left), its hand at `at` round something that points along `rod`.
        void WpArm(int s, V2 at, V2 rod)
        {
            if (!wpOn || wpA < 0.5f)
                return;
            V2 d = at - wpO;
            wpItems.Add(new WpItem { Arm = s, At = new Vector3(d.X, d.Y, wpZ), X = new Vector3(rod.X, rod.Y, wpSlope), A = wpA, Px = 1f, Sx = 1f, Tint = Rgba.White });
        }

        /// A chain of the pose from `a` to `b` (`drop` px higher there), `sag` px down at its middle: links `link` long, every other one on its side.
        void WpChain(V2 a, V2 b, float sag, float link = 6.4f, float px = 1f, string part = "ChainLink", float drop = 0f)
        {
            V2 to = b - a;
            float len = to.Length;
            if (len < 2f)
                return;
            float whole = drop == 0f ? len : Mathf.Sqrt(len * len + drop * drop);
            int n = Mathf.Clamp(Mathf.RoundToInt(whole / link), 1, 44);
            float keepZ = wpZ, keepRoll = wpRoll, keepSlope = wpSlope;
            for (int i = 0; i < n; i++)
            {
                float u = (i + 0.5f) / n;
                wpZ = keepZ + drop * u - sag * 4f * u * (1f - u);
                wpSlope = (drop - sag * 4f * (1f - 2f * u)) / len;
                wpRoll = i % 2 * 1.57f;
                WpAdd(part, a + to * u, to / len, px, whole / n / link);
            }
            wpZ = keepZ; wpRoll = keepRoll; wpSlope = keepSlope;
        }

        /// The Blood Lash of the pose: its grip at `hold` along `dir`, its joints from point to point, thinner to the barbed tip, hanging `droop`
        /// px at its end.
        void WpWhip(V2 hold, V2 dir, bool grip, V2[] pts, int from, int to, float droop, bool cracking)
        {
            if (grip)
                WpAdd("LashGrip", hold, dir);
            float keep = wpZ, zAt = 0f;
            for (int i = from + 1; i <= to; i++)
            {
                float f = (i - from) / (float)(to - from), z = -droop * f * f + 1.5f * Mathf.Sin(f * 9f), wide = 1.15f - 0.6f * f;
                V2 d = pts[i] - pts[i - 1];
                float len = d.Length;
                if (len < 0.3f)
                    continue;
                wpZ = keep + zAt; wpSlope = (z - zAt) / len;
                wpRoll = i * 1.1f;
                if (cracking && i > to - 4)
                    wpHot = Rgba.White;
                if (i < to)
                    WpAdd("LashLink", pts[i - 1], d / len, wide, len / (10f * wide));
                else
                    WpAdd("LashTip", pts[i - 1], d / len, 0.75f, Mathf.Max(0.6f, len / 9f));
                zAt = z;
            }
            wpZ = keep; wpSlope = wpRoll = 0f;
        }

        void WpArms(V2 right, V2 left, V2 rod)
        {
            WpArm(1, right, rod);
            WpArm(-1, left, rod);
        }

        /// The waiting parts as one figure at their player's place, in the body's slice of the depth.
        void WpFlush()
        {
            if (wpItems.Count == 0)
                return;
            var p = wpP;
            wpOn = false;
            if (p == null || MsHeroOff(p.Disp, p.Def.BodyR))
            {
                wpItems.Clear();
                return;
            }
            CfWear(p);
            MeleeFlow(p);  // (its moves flow into each other: MeleeFlow.cs)
            if (!wpBodies.TryGetValue(p.Id, out var body) || DrawnFrame - body.Frame > 8)
            {
                float wide = HeroWide[Mathf.Min((int)p.Role, 2)] * 10.4f;
                body = new WpBody { R = V3(0f, wide, 31.5f), L = V3(0f, -wide, 31.5f), Aim = p.Aim, At = p.Disp };
            }
            else if (body.Frame != DrawnFrame)
                body.At = p.Disp;  // (its body is drawn after it: where that will be, not where it was a frame ago)
            SeeSwing(p);  // (which way it swings: Bodies.cs)
            KmShape(p);  // (the Knight's: up, down and round with the body: KnightMoves.cs)
            WpBegin(body.At, body.Aim, p.Def.BodyR / 18f * MsHeroU, MsHeroEdge(p.Def.Color), out var keep);
            if (gmPose)  // (it shares the body's slice of the depth, so it's never sorted further back: what lay between the two, the glow on the floor say, would cover the body)
                pvDepth = Mathf.Min(pvDepth, (p.Disp.X - pvCam.x) * pvFwd.x + (p.Disp.Y - pvCam.y) * pvFwd.y);
            HeroLean(p);
            mAlpha = body.Alpha; mWhite = body.White;
            if (gmOn)
                gmAlpha = MsBase(Rgba.White).a;  // (a ghost among them is see-through by this)
            Vector3 hr = Vector3.zero, hl = Vector3.zero;
            int arms = 0;
            CmPalms(p);  // (SpellMoves.cs)
            WpFists(p);
            var cg = CgOf(p);  // (SharedCasts.cs)
            var cgRoot = cg != null ? CgRoot(cg) : BmBone.Root;
            bool nj = NjOn(p);  // (a Ninja's own body carries it: NinjaMoves.cs)
            if (nj)
                NjHold();
            haParts.Clear();
            foreach (var w in wpItems)
            {
                Vector3 at = V3(w.At.x * mDir.X + w.At.y * mDir.Y, w.At.x * mSide.X + w.At.y * mSide.Y, w.At.z) / mU + V3(0f, 0f, MsHeldZ);
                Vector3 x = V3(w.X.x * mDir.X + w.X.y * mDir.Y, w.X.x * mSide.X + w.X.y * mSide.Y, w.X.z).normalized;
                mAlpha = body.Alpha * w.A;
                if (nj && !NjPlace(p, w, ref at, ref x))
                    continue;
                if (cg != null)
                {
                    at = CgHand(p, cg, cgRoot, at, w.Arm < 0); x = cgRoot.Way(x);
                }
                if (w.Arm != 0)
                {
                    Vector3 sh = w.Arm > 0 ? body.R : body.L;
                    if (cg != null && w.Arm < 0 && !CgFull(p))  // (let go: as far as its arm goes, not back along the weapon)
                        at = Vector3.Lerp(WpReach(sh, at, x), sh + Vector3.ClampMagnitude(at - sh, 27.5f), cg.Now[KtGrip]);
                    else
                        at = WpReach(sh, at, x);
                }
                haParts.Add(new HaPart { W = w, At = at, X = x, Alpha = mAlpha });
            }
            HaClear(body);  // (the hands, and what they hold, out of the body: HeroArms.cs)
            foreach (var part in haParts)
            {
                var w = part.W;
                Vector3 at = part.At, x = part.X;
                mAlpha = part.Alpha;
                if (w.Arm != 0)
                {
                    bmM = HeroOf(p.Kit); bmLv = BmLevel;
                    bmTint = Rgba.White; bmHot = default(Rgba);
                    if (w.Arm > 0) hr = at; else hl = at;
                    arms |= w.Arm > 0 ? 1 : 2;
                    BmHeroArm(w.Arm, body, at, x);
                    continue;
                }
                if (p.Weapon.Id == WeaponId.Nodachi)
                    NodSee(p, w, at, x);  // (its wake: NodachiFxLook.cs)
                if (p.Weapon.Id == WeaponId.Nunchaku)
                    NunSee(p, w, at, x);  // (NunchakuFxLook.cs)
                var drawn = w;
                if (nj && p.Weapon.Id == WeaponId.BoStaff)
                {
                    BoSee(p, w, at, x);  // (its wake: BoStaffFxLook.cs)
                    drawn = BoGrown(p, w);
                }
                if (!FumaInHand(p, w, at))  // (drawn in the world: FumaLook.cs)
                    WpDraw(drawn, at, x, drawn.Px / mU);
            }
            TtFans(p);  // (the Twin Tessen, turned any way its hands turn: TwinTessenFxLook.cs)
            KtScabbard(p);  // (KatanaMoves.cs)
            if (arms == 3)
                NjFingers(p, hr, hl);
            if (arms == 3)
            {
                body.HandR = hr - body.GoR; body.HandL = hl - body.GoL; body.Hands = DrawnFrame;
                if (p.Weapon.Id == WeaponId.StaticShock)
                    MarkGunTip(p, 1, M3W((hr + hl) * 0.5f + V3(5f, 0f, 1f)));  // (its lightning starts between its palms: StaticShock3D.cs)
            }
            pvJoin = p.Id + 1 + msGhost * 100000;
            MsEnd(MsHeroKey(p.Id, 2), body.Aim, 0);
            pvJoin = 0;  // (nothing drawn, its weapon put away: what comes next isn't part of the body)
            WpEnd(keep);
            CnChain(p, body.Alpha);  // (the Censer on its chain: CenserMoves.cs)
            CfWear(null);
            wpItems.Clear();
        }

        /// A hand slid back along what it holds until its arm can reach it.
        static Vector3 WpReach(Vector3 sh, Vector3 hand, Vector3 rod)
        {
            const float arm = 27.5f;
            Vector3 d = hand - sh;
            if (d.sqrMagnitude <= arm * arm)
                return hand;
            float b = Vector3.Dot(d, rod), k = b * b - (d.sqrMagnitude - arm * arm);
            if (k < 0f)
                return hand - rod * b;
            k = Mathf.Sqrt(k);
            float t = -b + k, u = -b - k;
            return hand + rod * (Mathf.Abs(t) < Mathf.Abs(u) ? t : u);
        }

        float wpWave, wpWaveT;
        System.Func<Vector3, float, Vector3> wpWaves;

        /// One part between MsBegin and MsEnd.
        void WpDraw(WpItem w, Vector3 at, Vector3 x, float scale)
        {
            BmPlace(at, x, Vector3.forward);
            if (w.Roll != 0f)
            {
                float c = Mathf.Cos(w.Roll), s = Mathf.Sin(w.Roll);
                Vector3 y = bmY;
                bmY = y * c + bmZ * s; bmZ = bmZ * c - y * s;
            }
            if (w.Mirror)
                bmY = -bmY;
            bmScale = scale;
            bmTint = w.Tint; bmHot = w.Hot;
            if (w.Wave > 0f)
            {
                wpWave = w.Wave; wpWaveT = game != null ? game.AnimT : 0f;
                bmWarp = wpWaves ?? (wpWaves = WpWaveAt);
            }
            else if (w.Flap > 0f)
            {
                wpBeat = 0.25f + 0.75f * Mathf.Sin(w.Flap);
                bmWarp = wpFlaps ?? (wpFlaps = WpFlapAt);
            }
            var part = w.G.M.Part(w.G.Name, BmLevel);
            Rgba tint = mTintCol;
            float tintA = mTintA;
            CfWarmUp(part, w.Sx);  // (Overdrive: red hot; CardPlainMoves.cs)
            BmDraw(part, w.Sx, 0f);
            mTintCol = tint; mTintA = tintA;
            bmTint = Rgba.White; bmHot = default(Rgba); bmWarp = null;
        }

        float wpBeat;  // the wings' lift now, rad
        System.Func<Vector3, float, Vector3> wpFlaps;

        /// Wings beating up and down round x, bending more toward their tips.
        Vector3 WpFlapAt(Vector3 v, float w)
        {
            if (w <= 0f)
                return v;
            float a = wpBeat * (0.7f + 0.3f * w), y = Mathf.Abs(v.y);
            return new Vector3(v.x, Mathf.Sign(v.y) * y * Mathf.Cos(a), v.z + y * Mathf.Sin(a));
        }

        /// A ribbon rippling the more the further along.
        Vector3 WpWaveAt(Vector3 v, float w)
        {
            v.y += Mathf.Sin(wpWaveT * 9f - w * 4.4f) * 3.2f * wpWave * w;
            v.z += (Mathf.Sin(wpWaveT * 7f - w * 3.4f) * 1.6f - 3.5f * w) * wpWave * w;
            return v;
        }

        // The view's state and the figure frame round a figure built in the middle of something else
        struct WpKeep { public int Mode; public V2 Anchor, O, Dir, Side; public float Lift, Bend, Reach2, Depth, Clear, U, Alpha, White, TintA; public bool Model; }

        void WpBegin(V2 at, float face, float u, Rgba edge, out WpKeep k)
        {
            k = new WpKeep { Mode = pvMode, Anchor = pvAnchor, Lift = pvLift, Bend = pvBend, Reach2 = pvReach2, Depth = pvDepth, Clear = pvClear, Model = pvModelNow,
                O = mO, Dir = mDir, Side = mSide, U = mU, Alpha = mAlpha, White = mWhite, TintA = mTintA };
            pvMode = 0;
            pvGroup++;
            pvClear = PvCardClear;
            pvDepth = (at.X - pvCam.x) * pvFwd.x + (at.Y - pvCam.y) * pvFwd.y;
            pvModelNow = true;
            MsBegin(at, face, u, edge);
            mSide = new V2(-mDir.Y, mDir.X);  // (its right, as the bodies' frame has it)
        }

        void WpEnd(WpKeep k)
        {
            pvMode = k.Mode; pvAnchor = k.Anchor; pvLift = k.Lift; pvBend = k.Bend; pvReach2 = k.Reach2; pvDepth = k.Depth; pvClear = k.Clear; pvModelNow = k.Model;
            pvGroup++;
            mO = k.O; mDir = k.Dir; mSide = k.Side; mU = k.U; mAlpha = k.Alpha; mWhite = k.White; mTintA = k.TintA;
        }

        /// What was just drawn by itself, `far` long, is beside a player (it leaves the hand, or comes back to it): they share a slice of the depth, so each
        /// hides only what of the other is behind it. By the floor under them alone, one would cover all of the other.
        void WpBeside(V2 at, float z, float far)
        {
            if (!gmPose || z > 140f)
                return;
            float near = Mathf.Min(far, 60f) + 30f;
            foreach (var p in game.Players.Values)
                if (p.Disp.DistanceTo(at) < near && wpBodies.TryGetValue(p.Id, out var b) && DrawnFrame - b.Frame <= 1)
                {
                    near = p.Disp.DistanceTo(at);
                    pvJoin = p.Id + 1;
                    pvDepth = (p.Disp.X - pvCam.x) * pvFwd.x + (p.Disp.Y - pvCam.y) * pvFwd.y;
                }
        }

        int wpLoose, wpLooseFrame = -1;

        /// A weapon by itself at `at`, `z` px off the floor, pointing along `ang`: thrown, or lying there. False: draw it as before.
        /// `more`: another part of it (lit by `moreHot`); `edge`: its outline; `file`: as WpFind's.
        bool WpLoose(string part, V2 at, float ang, float z, float alpha = 1f, float px = 1f, float roll = 0f, float slope = 0f, string more = null, float spin = 0f, Rgba? edge = null, Rgba? moreHot = null, string file = null)
        {
            var g = WpReady && !rlOn ? WpFind(part, Kit.Knight, file) : null;
            if (g == null || alpha <= 0.02f)
                return false;
            if (MsHeroOff(at, 18f))
                return true;
            if (wpLooseFrame != Time.frameCount)
            {
                wpLooseFrame = Time.frameCount;
                wpLoose = 0;
            }
            WpBegin(at, ang, MsHeroU, edge ?? new Rgba(0.9f, 0.93f, 1f), out var keep);
            mAlpha = alpha;
            var w = new WpItem { G = g, Px = px, Sx = 1f, Tint = wpTint, Hot = wpHot, Roll = roll, Flap = wpFlap, Mirror = wpMirror };
            Vector3 up = V3(0f, 0f, z / mU), x = V3(Mathf.Cos(spin), Mathf.Sin(spin), slope).normalized;
            WpDraw(w, up, x, px / mU);
            if (more != null && (w.G = g.M.Has(more) ? WpIn(g.M, more) : WpFind(more, Kit.Knight)) != null)
            {
                w.Hot = moreHot ?? w.Hot;
                WpDraw(w, up, x, px / mU);
            }
            WpBeside(at, z, WpReachOf(g) * px);
            MsEnd(MsHeroIds - 4000000 - wpLoose++, ang, 0);
            pvJoin = 0;
            WpEnd(keep);
            wpTint = Rgba.White; wpHot = default(Rgba); wpFlap = 0f;
            return true;
        }
    }
}
