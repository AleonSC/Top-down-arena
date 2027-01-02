using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// A boss's own arena in the 3D view (Docs/Views.md, "Arena looks"): its walls, floor and crates from a kit of pictures made in Blender
    /// (Tools/Blender/ArenaKit, one sheet a theme), laid by rule along whatever walls the map has, so any room gets it. `ArThemeOf` says
    /// which boss has one; the others keep the plain walls. This file: picking the theme, its sheet, and putting its pieces in the frame;
    /// ArenaLay.cs lays walls, tops and floor and lights them; ArenaParts.cs has what the built themes share; CellblockArena.cs is the Warden's
    /// theme, CombArena.cs the Hive Queen's, CathedralArena.cs the Twin Reapers', SunMoonArena.cs the Eclipse's, OperaArena.cs
    /// the Duelist's, BasaltArena.cs the Colossus's, GraveyardArena.cs the Lich's, HorizonArena.cs the Singularity's, StormCoastArena.cs the Storm Herald's
    /// (its storm: StormCoastWeather.cs), ThroatArena.cs the Devourer's.
    public partial class ArenaApp
    {
        /// A theme: its sheet's pieces by name, what goes where (the rest is its own code: Dress, Crate), and its light.
        abstract partial class ArTheme
        {
            public string Kit;            // Assets/Resources/Arena/<Kit>.bytes
            public string[] Slabs, Tops;  // floor slabs and wall tops, one picked for each place
            public string Ground, Crust;  // or one picture each that carries on into itself: the floor's, GroundOver slabs a side; the tops', CrustOver panels
            public int GroundOver = 1, CrustOver = 1;
            public float FaceHigh = PvWallH;  // how high a wall's face is drawn: lower where a cornice hides the rest of it anyway (it'd show at the joints, over the next panel's)
            public bool Joined;           // panels carry on into each other: what's left over at a run's start is the end of one
            public string Drain;          // now and then a slab like this
            public float DrainShare;
            public PvRect LidBox;         // the wall whose top is being laid (DressTop)
            public V2 Middle;             // of the arena, or of the room a run began in (set as it's laid)
            public float Wide;            // from there to its side wall
            public Color South, West, East, North, Up, Floor;  // the light with no lamp near, on each side of a wall (arena y down: South faces the unturned camera), a wall's top, the floor
            public Color LampLight;       // what a lamp adds right under it
            public readonly Dictionary<string, Color> Tints = new Dictionary<string, Color>();  // a piece's (its name without its number) own share of the light, where it isn't all of it
            public float Deep = 1.45f, Gain = 1.7f;  // its pictures' contrast, once they're lit (to that power, times that: View.shader; ArFilm)
            public float EaveLow, EaveOut;  // what stands out along the top of its walls throws a shadow down them: how high its underside is, how far out it reaches (0: nothing does)
            public float FootStands;      // how far their foot stands out
            public bool Shining;          // its walls are all light: none throws a shadow on another
            public float LampReach, LampZ;
            public Color Edge;            // a wall top's worn edge
            public Color Beyond;          // the ground past the arena's edge
            /// A slab that's seldom laid, where nothing stands on it, or null for a common one (the slab's middle; its own steady 0..1).
            public virtual string Rare(float x, float y, float dice) => dice < DrainShare ? Drain : null;
            /// The tile of a top whose middle is x, y (cx, cy: its own place for the dice).
            public virtual string TopAt(float x, float y, float cx, float cy) => ArOneOf(Tops, cx, cy, 11);
            /// The piece for the stretch of wall `w` wide from `s` (a whole panel, or what's left over at an end; a pillar's side: a run of no length).
            public abstract string Panel(ArRun r, float s, float w, bool whole);
            /// What's on a panel, s0..s1 of its run (half of one, or less).
            public virtual void DressPanel(ArenaApp a, ArPiece p, ArRun r, float s0, float s1) { }
            /// A top's open edge from..to on the line y (alongX) or x, the drop on its `way` side: true if the theme lays its own (else it's worn pale).
            public virtual bool DressEdge(ArenaApp a, ArPiece top, bool alongX, float line, float from, float to, float way) => false;
            /// What else stands along a stretch of wall (lamps), on top of the walls and on the floor.
            public abstract void DressRun(ArenaApp a, ArRun r);
            public abstract void DressTop(ArenaApp a, ArPiece top, float x0, float y0, float x1, float y1, bool alongX, float length);
            public abstract void DressFloor(ArenaApp a);
            /// What else is on a pillar's ith side and on its lid (its middle, how wide).
            public virtual void DressPillar(ArenaApp a, ArPiece side, ArPiece lid, V2 c, float r, int i) { }
            /// A crate's pieces: its top, its side; its height.
            public abstract void Crate(Prop p, out string top, out string side, out float h);
            /// What else is on a crate, whose top is at z: always as many quads for one crate (pushed a little, each keeps its light);
            /// what stands up out of it, turned to the camera, is its Wires.
            public virtual void DressCrate(ArenaApp a, ArPiece k, Prop p, float z) { }
        }

        static readonly ArTheme ArCellblock = new CellblockTheme(), ArComb = new CombTheme(), ArCathedral = new CathedralTheme(), ArSunMoon = new SunMoonTheme(), ArOpera = new OperaTheme(), ArBasalt = new BasaltTheme(), ArGraveyard = new GraveyardTheme(), ArHorizon = new HorizonTheme(), ArStormCoast = new StormCoastTheme(), ArThroat = new ThroatTheme();

        /// The bosses with an arena of their own (the others: the plain walls, for now).
        static ArTheme ArThemeOf(EnemyType boss)
        {
            switch (boss)
            {
                case EnemyType.Warden: return ArCellblock;
                case EnemyType.HiveQueen: return ArComb;
                case EnemyType.ReaperOfDusk:
                case EnemyType.ReaperOfDawn:
                case EnemyType.DualReaper: return ArCathedral;
                case EnemyType.Colossus: return ArBasalt;
                case EnemyType.Duelist: return ArOpera;
                case EnemyType.Lich: return ArGraveyard;
                case EnemyType.Eclipse: return ArSunMoon;
                case EnemyType.Singularity: return ArHorizon;
                case EnemyType.StormHerald: return ArStormCoast;
                case EnemyType.Devourer: return ArThroat;
                default: return null;
            }
        }

        /// One picture of a sheet: its corners (v runs up), its middle colour, and whether it's paint (how much of it there is, in any colour)
        /// or a cut-out (how much of it there is lies arCutDown under it).
        struct ArPic { public float U0, V0, U1, V1; public Color Mid, Tint; public bool Paint, Cut; }

        ArTheme arNow;    // this frame's theme (null: the plain walls)
        ArTheme arHeld;   // the one whose sheet is loaded
        Texture2D arSheet, arBumps;  // its pictures; their relief
        readonly Dictionary<string, ArPic> arPics = new Dictionary<string, ArPic>();
        float arCutDown;
        ArTheme arBroken;  // (its sheet can't be read)
        float arShow;      // its lights coming up (0..1) as it takes over from the plain walls
        const float ArLightsUp = 0.7f;  // seconds

        /// Picks this frame's theme (DrawWorldFrame, once the view's camera is set): the coming boss's, as the walls' colour is (WallInk).
        void ArPick()
        {
            ArTheme want = null;
            arFloorDone = false;
            arLightLeft = ArLightQuads;
            OcGather();  // has an Orbital Laser corrupted it? (OrbitalCorrupt.cs)
            ArTick();  // is it crashed, rendering in, slipping? (ArenaCrash.cs)
            if (Pv3D && !MeInPocket && !game.CellEdOn && !(game.SurvivalOn && WallBossOverride == null))
            {
                want = ArThemeOf(WallBossOverride ?? ArBossNext());
                if (want != null && want != arHeld && !ArLoad(want))
                    want = null;
                if (want == null && ArFxOn)
                    want = ArPlainTheme;  // (the plain walls, in pieces)
            }
            if (want != arNow)
                arShow = arNow == null && game.LayoutAge > 0.9f && WallBossOverride == null ? 0f : 1f;  // (a new map: lit from the start)
            arNow = want;
            float neon = ArOwn || ArPlain && (ArAllHolo || ArLoadAge >= 0f && ArLoadAge < 1.2f) ? 0f : 1f;
            arNeon = arNeon < 0f || !ArFxOn ? neon : Mathf.MoveTowards(arNeon, neon, Time.deltaTime * (neon > arNeon ? 1f : 3f));
            arShow = Mathf.Min(1f, arShow + Time.deltaTime / ArLightsUp);
            if (want != null)
                ArLay();
        }

        /// A theme's sheet: "KIT1", its pieces (Tools/Blender/ArenaKit/bake.py says how they're written), a JPEG and its relief, another.
        bool ArLoad(ArTheme t)
        {
            if (arBroken == t)
                return false;
            var file = Resources.Load<TextAsset>("Arena/" + t.Kit);
            if (file == null || file.bytes == null || file.bytes.Length < 12)
            {
                arBroken = t;
                Debug.LogWarning("No arena kit " + t.Kit);
                return false;
            }
            arPics.Clear();
            arCutDown = 0f;
            if (arSheet != null) Destroy(arSheet);  // (the last boss's: tens of MB)
            if (arBumps != null) Destroy(arBumps);
            using (var b = new System.IO.BinaryReader(new System.IO.MemoryStream(file.bytes)))
            {
                b.ReadInt32();
                float w = b.ReadInt32(), h = b.ReadInt32();
                for (int n = b.ReadInt32(); n > 0; n--)
                {
                    string name = System.Text.Encoding.ASCII.GetString(b.ReadBytes(b.ReadByte()));
                    float x = b.ReadInt16(), y = b.ReadInt16(), pw = b.ReadInt16(), ph = b.ReadInt16();
                    var pic = new ArPic { U0 = x / w, V0 = 1f - (y + ph) / h, U1 = (x + pw) / w, V1 = 1f - y / h,
                        Mid = new Color(b.ReadByte() / 255f, b.ReadByte() / 255f, b.ReadByte() / 255f, 1f) };
                    int kind = b.ReadByte();
                    pic.Paint = kind == 1; pic.Cut = kind == 2;
                    pic.Tint = t.Tints.TryGetValue(name.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9'), out var tint) ? tint : Color.white;
                    arPics[name] = pic;
                    if (name == "cut")
                        arCutDown = ph / h;
                }
                arSheet = ArPicture(b);
                arBumps = b.BaseStream.Position < b.BaseStream.Length ? ArPicture(b) : null;  // (an older sheet has none)
            }
            arHeld = t;
            arLaid = null;
            return true;
        }

        static Texture2D ArPicture(System.IO.BinaryReader b)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, true, true);
            t.LoadImage(b.ReadBytes(b.ReadInt32()), true);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = 8;  // (the floor is seen at a slant)
            return t;
        }

        // --- A piece's quads ----------------------------------------------------------------------------------------------------------------

        /// Four corners (as you look at it: bottom left, bottom right, top right, top left), a stretch of a picture on them (none: plain
        /// colour), and each corner's own colour once it's lit.
        struct ArQuad
        {
            public Vector3 A, B, C, D;
            public float U0, V0, U1, V1;  // U0 0: plain; negative: paint; V0 negative: a cut-out
            public bool Turn;             // the picture lies on its side
            public bool Side;             // on a wall's face, but not flat on it: left out when it turns its back
            public bool Bare;             // a cut-out that throws no shadow on the wall (ArenaShade.cs)
            public float UA, UB;          // where on the sheet the whole of its picture begins and ends
            public Color Own, La, Lb, Lc, Ld;
            public Vector2 Ga, Gb, Gc, Gd;  // each corner's light from the lamps, for the picture's relief: its colour, and where it comes from (ArPack); 0: no relief, L is all its light
            public Vector3 Out;           // which way it faces; zero: its colour is what it is, whatever the light
            public bool Glow;             // it adds its light to what's there
            public float Base, Loop, Flow;    // Loop over 0: its picture runs along, Flow of the sheet a second, from Base on round again every Loop
            public float Lean0, Lean1;    // how much further along the picture its corners D and C are than A and B
        }

        /// A picture's stretch u0..u1, v0..v1 (each 0..1) on a quad in colour c (white: as it was made).
        ArQuad ArOf(string pic, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 facing, Color own, float u0 = 0f, float v0 = 0f, float u1 = 1f, float v1 = 1f)
        {
            var q = new ArQuad { A = a, B = b, C = c, D = d, Out = facing, Own = own };
            if (pic == null || !arPics.TryGetValue(pic, out var p))
                return q;
            float s = p.Paint ? -1f : 1f, up = p.Cut ? -1f : 1f;
            q.U0 = s * Mathf.Lerp(p.U0, p.U1, u0); q.U1 = s * Mathf.Lerp(p.U0, p.U1, u1);
            q.V0 = up * Mathf.Lerp(p.V0, p.V1, v0); q.V1 = up * Mathf.Lerp(p.V0, p.V1, v1);
            q.UA = p.U0; q.UB = p.U1;
            q.Own = own = new Color(own.r * p.Tint.r, own.g * p.Tint.g, own.b * p.Tint.b, own.a);
            if (!p.Paint && !pvGpu)
                q.Own = new Color(own.r * p.Mid.r, own.g * p.Mid.g, own.b * p.Mid.b, own.a);  // (no pictures without the graphics card: its middle colour)
            return q;
        }

        readonly List<int> arAt = new List<int>(4096);            // the frame's corners with a picture on them (in pvV)
        readonly List<Vector4> arUv = new List<Vector4>(4096);    // and where in the sheet each is, and its lamps' light (ArQuad.G)
        Vector4[] arCorner = new Vector4[0];                      // every corner's, for the card (ProjectionGpu.cs)

        /// Three numbers 0..1 in one, as the shader takes them (View.shader, PvThree).
        static float ArPack(float x, float y, float z) => Mathf.Round(Mathf.Clamp01(x) * 255f) * 65536f + Mathf.Round(Mathf.Clamp01(y) * 255f) * 256f + Mathf.Round(Mathf.Clamp01(z) * 255f);

        static Vector3 ArUnpack(float v)
        {
            float r = Mathf.Floor(v / 65536f), g = Mathf.Floor((v - r * 65536f) / 256f);
            return new Vector3(r, g, v - r * 65536f - g * 256f) * (1f / 255f);
        }

        /// The lamps' light, k times as bright.
        static float ArDim(float lamps, float k)
        {
            var c = ArUnpack(lamps) * Mathf.Sqrt(k);  // (packed as its root)
            return ArPack(c.x, c.y, c.z);
        }

        /// Between two corners' light from the lamps.
        static Vector2 ArBetween(Vector2 a, Vector2 b, float f)
        {
            if (a.y == 0f)
                return a;
            Vector3 c = Vector3.Lerp(ArUnpack(a.x), ArUnpack(b.x), f), w = Vector3.Lerp(ArUnpack(a.y - 1f), ArUnpack(b.y - 1f), f);
            return new Vector2(ArPack(c.x, c.y, c.z), ArPack(w.x, w.y, w.z) + 1f);
        }

        void ArPut(in ArQuad q)
        {
            Vector3 a = PvToCam(q.A.x, q.A.y, q.A.z), b = PvToCam(q.B.x, q.B.y, q.B.z), c = PvToCam(q.C.x, q.C.y, q.C.z), d = PvToCam(q.D.x, q.D.y, q.D.z);
            ArPut(q, a, b, c, d);
        }

        /// A quad into the frame, its corners already in the camera's space.
        void ArPut(in ArQuad q, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            bool pic = q.U0 != 0f;
            if (pic && (q.U0 < 0f || q.V0 < 0f) && !pvGpu)
                return;  // (paint, a cut-out: only the shader knows its shape)
            float k = q.Glow ? arShow * arDim : q.Out.x == 0f && q.Out.y == 0f && q.Out.z == 0f ? arDim : (0.2f + 0.8f * arShow) * arDim;
            bool was = pvGlowNow;
            pvGlowNow |= q.Glow;
            Color ca = ArDim(q.La, k), cb = ArDim(q.Lb, k), cc = ArDim(q.Lc, k), cd = ArDim(q.Ld, k);
            bool cut = pvCut != PvCut.None && pic && pvGpu && !(PvCutWhole(a, b, c) && PvCutWhole(a, c, d));  // (down a pit: Projection/Holes.cs)
            if (!cut)
            {
                bool put = true;
                if (pvCut == PvCut.None || pic && pvGpu)
                    put = PvFour(a, b, c, d, ca, cb, cc, cd);
                else
                {
                    glCur = ca; PvVtx(a); glCur = cb; PvVtx(b); glCur = cc; PvVtx(c);
                    glCur = ca; PvVtx(a); glCur = cc; PvVtx(c); glCur = cd; PvVtx(d);
                }
                pvGlowNow = was;
                if (!pic || !pvGpu || !put)
                    return;
                int n = pvV.Count;
                for (int i = n - 4; i < n; i++)
                    arAt.Add(i);
            }
            float u = q.Loop > 0f && !arCalm ? Mathf.Repeat(q.U0 - q.Base + Time.time * q.Flow, q.Loop) - (q.U0 - q.Base) : 0f;
            bool dim = k != 1f && q.Ga.y != 0f;
            var ua = new Vector4(q.U0 + u, q.V0, dim ? ArDim(q.Ga.x, k) : q.Ga.x, q.Ga.y);
            var ub = new Vector4(q.Turn ? q.U0 : q.U1 + u, q.Turn ? q.V1 : q.V0, dim ? ArDim(q.Gb.x, k) : q.Gb.x, q.Gb.y);
            var uc = new Vector4(q.U1 + q.Lean1 + u, q.V1, dim ? ArDim(q.Gc.x, k) : q.Gc.x, q.Gc.y);
            var ud = new Vector4(q.Turn ? q.U1 : q.U0 + q.Lean0 + u, q.Turn ? q.V0 : q.V1, dim ? ArDim(q.Gd.x, k) : q.Gd.x, q.Gd.y);
            if (cut)
            {
                PvCutPicture(a, b, c, d, ca, cb, cc, cd, ua, ub, uc, ud);
                pvGlowNow = was;
                return;
            }
            arUv.Add(ua); arUv.Add(ub); arUv.Add(uc); arUv.Add(ud);
        }

        static Color ArDim(Color c, float k) => k == 1f ? c : new Color(c.r * k, c.g * k, c.b * k, c.a);

        /// Does a quad in the camera's space turn its back to it?
        static bool ArBack(Vector3 a, Vector3 b, Vector3 d)
        {
            Vector3 u = b - a, v = d - a;
            return (u.y * v.z - u.z * v.y) * a.x + (u.z * v.x - u.x * v.z) * a.y + (u.x * v.y - u.y * v.x) * a.z <= 0f;
        }

        /// The view's four sides, for ArSeen: one over how long each side's plane is.
        float arSideL, arSideR, arSideB, arSideT;

        void ArSides()
        {
            float w = UnityEngine.Screen.width, h = UnityEngine.Screen.height, f = pvFocal;
            arSideL = 1f / Mathf.Sqrt(f * f + pvCx * pvCx);
            arSideR = 1f / Mathf.Sqrt(f * f + (w - pvCx) * (w - pvCx));
            arSideB = 1f / Mathf.Sqrt(f * f + pvCy * pvCy);
            arSideT = 1f / Mathf.Sqrt(f * f + (h - pvCy) * (h - pvCy));
        }

        /// Is any of a ball of radius r round c (the camera's space) on the screen?
        bool ArSeen(Vector3 c, float r)
        {
            float w = UnityEngine.Screen.width, h = UnityEngine.Screen.height, f = pvFocal;
            return c.z > PvNear - r && (f * c.x + pvCx * c.z) * arSideL > -r && ((w - pvCx) * c.z - f * c.x) * arSideR > -r
                && (f * c.y + pvCy * c.z) * arSideB > -r && ((h - pvCy) * c.z - f * c.y) * arSideT > -r;
        }
    }
}
