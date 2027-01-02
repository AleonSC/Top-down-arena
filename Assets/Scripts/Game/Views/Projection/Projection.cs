using System;
using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The projection (Docs/Views.md): the shared engine of every view that sees the arena through a camera (First
    /// person now; 3D next). Purely local drawing over the same game, network and rules. A view sets the camera each frame
    /// (PvBegin, from ViewBeginWorld in ViewMode.cs) and the arena's drawing goes through it:
    ///   floor    Px (WorldRenderer.cs) sends every arena point through PvPx: the whole top-down picture becomes the floor.
    ///   stand    PvStand round a body (an enemy, minion, player or shot) stands its top-down drawing up as a card facing the
    ///            camera (its far side up; past its body, a trail or a lane lies flat at its height), lifted off the floor with a
    ///            shadow under it, fading out right in front of the camera; PvFloor lays the drawing flat again.
    ///            With the eye in your body (pvEye: first person) your own body and its floor drawing aren't drawn.
    ///   walls    the floor plan's walls and pillars (and a walled arena's edges) stand PvWallH high (PvWalls).
    ///   order    Vtx (Juice.cs) collects the triangles instead of drawing them; PvEnd draws the floor first, then the
    ///            cards and wall pieces far to near (painter's order), each cut at the near plane, the glow pass's triangles
    ///            with the additive material. A hit-pause keeps what was collected (pvHeld) and draws it again (ReplayHeldFrame, Juice.cs);
    ///            first person has none.
    ///   HUD      ToUi (CameraLean.cs) projects too (PvToUi), so damage numbers and labels follow.
    public partial class ArenaApp
    {
        const float PvNear = 3f, PvWallH = 72f, PvSeg = 48f;
        // The walls stay darker than the bodies in front of them (the visual audit, Dec 24: they gave 62% of the picture's light).
        const float PvLidK = 0.62f, PvLidEdgeA = 0.42f, PvLidEdgeW = 2f;  // the lid against the wall's fill, its lit edge's strength and width
        const float PvFaceEdgeA = 0.75f, PvFaceEdgeH = 2.6f, PvFaceFootA = 0.22f, PvFaceSeamA = 0.1f;  // a face's lit top edge, its foot line and its seams
        const float PvCardClear = 52f, PvMyShotClear = 110f;  // a card fades out nearer than this (your own shots, from the eye: further, they leave from it)
        const float PvLightNear = 30f, PvLightFar = 140f;  // PvLightK: lights nearer you than this are dimmed (eye in your body)
        const float PvShotLift = 18f;
        const float PvWallLightReach = 1.25f, PvWallLightK = 0.9f, PvWallLightMax = 0.85f;  // the 3D view's lit walls (PvWallLight)
        const float PvLidLightReach = 0.8f, PvWallLidLight = 0.35f, PvPropLidLight = 0.8f;  // lit tops (PvLidLight): less reach and light up high
        static readonly Rgba PvFog = new Rgba(0.03f, 0.035f, 0.055f, 1f);
        const float PvFogMost = 0.65f;  // how thick it gets

        bool pvProject;         // while the arena is drawn through the camera (PvBegin .. PvEnd)
        bool pvCamReady;        // the camera below was set by a frame drawn in a projected view
        bool pvEye;             // the camera is in your body (first person): your body, its floor drawing and the lights at your feet left out
        float pvFogFrom = 600f, pvFogSpan = 1600f;  // the haze: from this far ahead, full (0.65) this much further
        Vector3 pvCardUp = new Vector3(0f, 0f, 1f);  // which way a card stands: straight up (first person), or leaning back to face the camera (3D)
        float pvShakeX, pvShakeY;  // the screen shake in a view seen from outside (3D), in pixels
        float pvFadeY;  // 3D: walls and props fade toward the bottom of the screen (over the HUD), full from this many pixels up; 0: none
        bool pvWallNow;  // what's collected now is a wall or its lid
        const float PvWallFadeMin = 0.4f, PvPropFadeMin = 0.06f;  // at the screen's bottom edge (props: their neon edges stay bright over the HUD, so nearly gone)
        const float PvFadeLow = 0.06f;  // (of the fade's height: already at its least this far up)
        // The run being drawn: its fade toward the bottom (its least, 1: none) and how much the hole round you opens in it
        // (0: none), both worked out per corner in PvOut so the fades run smoothly across a wall.
        float pvRunLow = 1f, pvRunHole;
        bool pvModelNow;  // a model's solids are being collected (PvModelBegin .. PvModelEnd)
        bool pvPropNow;  // what's collected now is a prop (PvProp .. PvFloor): it fades over the HUD like the near walls
        // X-ray (3D): walls and props between the camera and you turn see-through round you, and a body a wall hides is
        // drawn over it as an outline (PvMarkBody from PvStandPlayer/PvStandEnemy, checked and drawn in PvFlush).
        bool pvXray;
        const float PvSeeThrough = 0.22f, PvXrayPad = 10f;
        const float PvHoleIn = 1.7f, PvHoleSoft = 3.5f, PvHoleDepth = 40f;  // the hole round you: clear to this many body widths, soft over this many more; opening over this much depth in front of you
        const float PvGhostOnce = 0.76f;  // (PvGhostA where only the nearest of its faces shows, as the graphics card draws it: as strong as several over one another)
        const float PvGhostTint = 0.22f, PvGhostA = 0.62f;  // a hidden enemy's drawing over the wall: this much toward red (little: its own colours tell you what it is), at this much of its alpha (PvDrawGhost)
        const float PvSplitMinPx = 12f;  // a wall triangle round the hole smaller than this on the screen isn't cut finer (PvNearHole)
        const float PvOutlineMinW = 8f;  // a hidden body's outline: at least this many pixels across (a far zoom)
        int pvMe = -1;  // your body in pvBodies (-1: not marked)
        float pvHoleR0, pvHoleR1;  // the hole's clear and soft radii, in pixels
        float pvBodyDeepest;  // the furthest marked body on the screen (PvFlush): a run behind it hides none
        struct PvBody { public V2 At; public float R, Depth, X0, Y0, X1, Y1, Cx, Yb, Yt, W; public Color Col; public bool Me, Hid, On, Ghost; public int Group, GroupEnd; }  // Ghost: drawn as its own drawing tinted, not a capsule (an enemy)
        readonly List<PvBody> pvBodies = new List<PvBody>(128);

        // The camera of the frame being drawn (arena x, y; z up).
        Vector3 pvCam, pvFwd, pvRight, pvUp;
        float pvCx, pvCy, pvFocal;
        // What Px is drawing now: 0 the floor, 1 a standing card round pvAnchor, 2 your own body (left out), 3 a prop's top
        // (flat at pvLift, moved down by pvTopShift: the drop-in's lift), 4 an upright sprite round pvAnchor (the drawing as
        // the top-down view shows it, its x across and its y down, whichever way you look: coins, drops, the Rioter's figure),
        // 5 a relief (Models/Relief.cs), 6 an effect in the air (Models/EffectsAir.cs).
        int pvMode;
        V2 pvAnchor;
        float pvLift, pvReach2, pvBend;  // pvBend: how far from its middle a card stands; past that it lies flat at its height
        V2 pvTopShift;
        bool pvBad;  // a corner of the triangle being drawn lies far from its card (a body's copy across a wrap): dropped

        // The collected frame: corners (camera space) and their colours, which three of them each triangle has (pvT), and runs of triangles by group.
        struct PvRun { public int Group, Seq, From, To, V0, V1; public float Depth, Clear; public bool Lit, Plain; public bool Card, Wall, Prop, Model, Whole, Glow; public int Fig; public ArPiece Still; public int FloorFrom, FloorTo; }  // V0 to V1: its corners; Lit, Plain: some of its triangles add light, some don't; Fig: a figure on the graphics card (pvFigs, from 1; no triangles here), Glow: it adds light  // Model: a model's solids (PvModelBegin .. PvModelEnd)  // Whole: all of it on the screen, clear of the near plane and the haze (PvFigure)  // Clear: the depth a card shows fully at; Still: a piece of wall kept on the card, its triangles there (ArenaStill.cs); FloorTo over FloorFrom: some of its floor (arStFloor)
        readonly PvList<Vector3> pvV = new PvList<Vector3>(1 << 16);
        readonly PvList<Color> pvC = new PvList<Color>(1 << 16);
        readonly PvList<int> pvT = new PvList<int>(1 << 17);
        readonly PvList<bool> pvGlowOf = new PvList<bool>(1 << 15);
        int pvWeld, pvWeldRun = -1, pvTriFrom;  // a triangle may share the corners from pvWeld on while that run goes on (PvVtx); the corners there were before the triangle being collected
        bool pvWeldGlow;
        readonly PvList<PvRun> pvRuns = new PvList<PvRun>(2048);
        int pvGroup;
        float pvDepth;
        bool pvGlowNow;
        float pvFade = 1f;  // the run being drawn: its opacity
        float pvClear = PvCardClear;  // the card being collected: how far ahead it shows fully (nearer, it fades out)
        readonly Vector3[] pvPolyV = new Vector3[10], pvClipV = new Vector3[10];
        readonly Color[] pvPolyC = new Color[10], pvClipC = new Color[10];

        /// Start drawing the arena through a camera at `cam` looking along `fwd` (`right`, `up` its screen axes; z up, arena
        /// y down) with a vertical field of view of `fov` degrees; `eye`: the camera is in your body; `fogFrom`/`fogSpan`:
        /// the haze into the dark from that far ahead, full that much further; `shiftY`: the picture moved up the screen by
        /// that many pixels (a lens shift: the 3D view centres the arena's trapezoid).
        void PvBegin(Vector3 cam, Vector3 fwd, Vector3 right, Vector3 up, float fov, bool eye, float fogFrom, float fogSpan, float shiftY = 0f)
        {
            pvFogFrom = fogFrom;
            pvFogSpan = fogSpan;
            pvCardUp = eye ? new Vector3(0f, 0f, 1f) : up;
            pvShakeX = eye ? 0f : shakeX;
            pvShakeY = eye ? 0f : shakeY;
            pvFadeY = 0f;
            pvXray = false;
            pvBodies.Clear();
            if (pvRuns.Count > 0)
                PvForget();  // (an error cut the last frame short)
            pvGpu = !eye && PvGpuReady();
            gmPose = pvGpu && GmReady();  // (GpuModels.cs)
            gmFrameN = 0;
            pvPropNow = false;
            pvProject = true;
            pvEye = eye;
            pvMode = 0;
            pvGroup = 0;
            pvDepth = float.MaxValue;
            pvGlowNow = false;
            pvBad = false;
            pvFallIn = null;
            PvHoleEnd();
            pvBoxesGot = false;
            if (eye && recording)
            {
                recording = false;  // (first person: no hit-pause)
                recVerts.Clear(); recCols.Clear(); recGlowFrom.Clear(); recGlowTo.Clear();
            }
            pvCam = cam;
            pvFwd = fwd;
            pvRight = right;
            pvUp = up;
            pvCx = UnityEngine.Screen.width / 2f;
            pvCy = UnityEngine.Screen.height / 2f + shiftY;
            pvFocal = UnityEngine.Screen.height / 2f / Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad);
            pvCamReady = true;
        }

        /// The picture `k` times as big round the arena point `at` (what stands there stays put): the punches of TwinRifleFx.cs and
        /// ChargeCameraFx.cs, which Px makes in Top-down. All that's drawn and aimed goes through this lens, so nothing needs undoing.
        void PvPunch(V2 at, float k)
        {
            var c = PvToCam(at.X, at.Y, 20f);
            if (c.z < PvNear)
                return;
            float x = pvCx + c.x / c.z * pvFocal, y = pvCy + c.y / c.z * pvFocal;
            pvCx = x + (pvCx - x) * k;
            pvCy = y + (pvCy - y) * k;
            pvFocal *= k;
        }

        /// After the arena: raise the walls, then draw everything collected, far to near.
        void PvEnd()
        {
            if (!pvProject)
                return;
            pvMode = 0;
            pvWallNow = true;
            PvWalls();
            pvWallNow = false;
            pvProject = false;
            if (recording)
                recPvAt = recVerts.Count;
            PvFlush();
        }

        /// ToUi in a projected view: an arena point a little off the floor (or `z` up), on the HUD canvas (far off the screen when behind you).
        V2 PvToUi(V2 p, float z = 20f)
        {
            var me = game.Me;
            if (pvEye && me != null && (p - me.Disp).Length < 0.5f)
                return new V2(W / 2f, H * 0.64f);  // (your own body, the eye inside it: its labels, DOWNED and LEVEL UP, below the crosshair)
            var c = PvToCam(p.X, p.Y, z);
            if (c.z < PvNear)
                return new V2(-9999f, -9999f);
            float sx = pvCx + c.x / c.z * pvFocal, sy = pvCy + c.y / c.z * pvFocal;
            return new V2((sx - offX) / scale, (UnityEngine.Screen.height - sy - offY) / scale);
        }

        /// Stand what's drawn next up round `at` (a body of radius r), its centre `lift` off the floor (default: on the floor).
        void PvStand(V2 at, float r, float lift = -1f)
        {
            if (!pvProject)
                return;
            PvReliefEnd();
            pvMode = 0;
            if (pvFallIn == null)  // (falling down a pit: none)
            {
                bool off = PvOffHoles(at, r * 3f + pvAloft);  // (and over one there's no floor to fall on: Holes.cs)
                PvBodyShadow(at + PvShadowDir * (pvAloft * PvCastLen), r * (1f - Mathf.Min(0.5f, pvAloft / 240f)));  // (CastShadows.cs; off the floor, it slips out from under the body)
                if (off)
                    PvHoleEnd();
            }
            pvMode = 1;
            pvAnchor = at;
            pvLift = lift >= 0f ? lift : r + 2f;
            pvBend = r * 1.25f + 2f;
            float reach = Mathf.Max(150f, r * 5f);
            pvReach2 = reach * reach;
            PvGroupAt((at.X - pvCam.x) * pvFwd.x + (at.Y - pvCam.y) * pvFwd.y);
        }

        /// An upright sprite round `at` (its centre `lift` off the floor): drawn as the flat view shows it, facing you,
        /// with a shadow of radius `shadow` on the floor under it (none at 0).
        void PvStandSprite(V2 at, float shadow, float lift)
        {
            if (!pvProject)
                return;
            PvReliefEnd();
            pvMode = 0;
            if (shadow > 0f)
                Circle(at, shadow, new Rgba(0f, 0f, 0f, 0.3f), 12);
            pvMode = 4;
            pvAnchor = at;
            pvLift = lift;
            pvReach2 = 200f * 200f;
            PvGroupAt((at.X - pvCam.x) * pvFwd.x + (at.Y - pvCam.y) * pvFwd.y);
        }

        /// A coin, vector pickup or orb: an upright sprite at knee height, bobbing, its shadow on the floor under it.
        void PvStandPickup(V2 at, int id, float r)
        {
            if (pvProject)
                PvStandSprite(at, r * 0.8f, r + 5f + 2.5f * Mathf.Sin(game.AnimT * 2.6f + id * 0.9f));
        }

        /// A light's strength in this view by how near you it is: seen from eye height, the floor at your feet fills the
        /// bottom of the screen, so a light there (your own shots leaving, your muzzle) would wash it out. Full past PvLightFar.
        float PvLightK(V2 at)
        {
            if (!pvView || !pvEye)
                return 1f;
            var me = game.Me;
            if (me == null)
                return 1f;
            float d = (at - me.Disp).Length;
            float k = Mathf.Clamp01((d - PvLightNear) / (PvLightFar - PvLightNear));
            return k * k;
        }

        /// Is what's drawn now stood up off the floor (a card or a sprite)? Floor-only touches (contact shadows) skip it.
        bool PvCard => pvProject && (pvMode == 1 || pvMode == 4 || pvMode == 5);

        /// What's drawn next lies flat `lift` off the floor (a turret's laser pointer at barrel height), up to `reach` from `at`.
        void PvRaise(V2 at, float lift, float reach)
        {
            if (!pvProject)
                return;
            pvMode = 1;
            pvAnchor = at;
            pvLift = lift;
            pvBend = 0f;
            pvReach2 = reach * reach;
            PvGroupAt((at.X - pvCam.x) * pvFwd.x + (at.Y - pvCam.y) * pvFwd.y);
        }

        /// Back to a card PvStand began round `at` (radius r) after drawing something else in between: no second shadow.
        /// (Your own body with the eye in it began none: still left out.)
        void PvCardAgain(V2 at, float r)
        {
            if (!pvProject || pvMode == 2)
                return;
            pvMode = 1;
            pvAnchor = at;
            pvLift = r + 2f;
            pvBend = r * 1.25f + 2f;
            float reach = Mathf.Max(150f, r * 5f);
            pvReach2 = reach * reach;
            PvGroupAt((at.X - pvCam.x) * pvFwd.x + (at.Y - pvCam.y) * pvFwd.y);
        }

        // --- Real 3D models (Models/) ------------------------------------------------------------------------------------

        int pvKeepMode;
        V2 pvKeepAnchor;
        float pvKeepLift, pvKeepBend, pvKeepReach2, pvKeepDepth, pvKeepClear;

        /// A real 3D model (Models/) is drawn round `at` instead of the card it stands in: from here what's drawn lies on the
        /// floor (its shadow), and its solids go straight in through PvModelTri, one group at its depth. False: draw
        /// nothing (your own body, with the eye in it). Pair with PvModelEnd.
        bool PvModelBegin(V2 at)
        {
            pvKeepMode = pvMode; pvKeepAnchor = pvAnchor; pvKeepLift = pvLift; pvKeepBend = pvBend;
            pvKeepReach2 = pvReach2; pvKeepDepth = pvDepth; pvKeepClear = pvClear;
            if (pvMode == 2)
                return false;
            pvMode = 0;
            PvGroupAt((at.X - pvCam.x) * pvFwd.x + (at.Y - pvCam.y) * pvFwd.y);
            pvModelNow = true;
            return true;
        }

        /// One triangle of a model, corners in the arena (x, y; z up), in the current colour.
        void PvModelTri(Vector3 a, Vector3 b, Vector3 c)
        {
            PvVtx(PvToCam(a.x, a.y, a.z));
            PvVtx(PvToCam(b.x, b.y, b.z));
            PvVtx(PvToCam(c.x, c.y, c.z));
        }

        /// Back to the card the model stood in (what's drawn after the body still stands with it).
        void PvModelEnd()
        {
            pvMode = pvKeepMode; pvAnchor = pvKeepAnchor; pvLift = pvKeepLift; pvBend = pvKeepBend; pvReach2 = pvKeepReach2;
            pvModelNow = false;
            pvGroup++;
            pvDepth = pvKeepDepth;
            pvClear = pvKeepClear;
        }

        /// A shot stands at chest height.
        void PvStandShot(Bullet b)
        {
            if (Pv3D)
            {
                PvShotAt(b.Pos, b.Radius, TeammateShotAlpha(b), PvShotLift + GunRise(b, PvShotLift));  // (the 3D view: solid, Models/ReliefShots.cs; a gun's leaves its barrel, Models/GunMuzzle.cs)
                pvShotRise = GunRise(b, Mathf.Max(3f, b.Radius));
                return;
            }
            PvStand(b.Pos, Mathf.Max(3f, b.Radius), PvShotLift);
            if (pvProject && pvEye && b.Owner == game.MyId)
                pvClear = PvMyShotClear;
        }

        /// A player stands up; with the eye in your body, your own isn't drawn (you look out of it).
        void PvStandPlayer(Player p)
        {
            if (!pvProject)
                return;
            if (p.Id != game.MyId || !pvEye)
            {
                PvStand(p.Disp, p.Def.BodyR);
                bool me = p.Id == game.MyId;
                PvMarkBody(p.Disp, p.Def.BodyR, me ? CrtStyle.Gold : CrtStyle.Ink, me);
                return;
            }
            pvMode = 2;
            PvGroupAt(float.MaxValue);
        }

        /// An enemy stands up (WorldRenderer.cs); in 3D it shows through a wall that hides it.
        void PvStandEnemy(Enemy e)
        {
            if (!pvProject)
                return;
            var stood = ShowPoseOf(BossShowOf(e));  // (a boss coming or falling: its shadow by how much of it is there, and how high; BossShow.cs)
            PvStand(e.Disp, e.Def.Radius * stood.A * stood.K * Mathf.Clamp01(1f - Mathf.Abs(stood.Z) / 420f));
            PvMarkBody(e.Disp, e.Def.Radius, CrtStyle.HudDanger, false, true);
            PvReliefEnemy(e);  // (its drawing raised into solids: Models/Relief.cs)
        }

        /// An enemy is drawn (after PvStandEnemy and its look): back on the floor, and the x-ray knows which of the drawing's
        /// groups were its (its look may start more: an upright sprite, a model).
        void PvEnemyDone()
        {
            pvFigure = false;  // (Views/Models/OfficerModels.cs)
            if (!pvProject)
                return;
            PvReliefEnd();
            int n = pvBodies.Count;
            if (pvXray && n > 0 && pvBodies[n - 1].Ghost && pvBodies[n - 1].GroupEnd == int.MaxValue)
            {
                var b = pvBodies[n - 1];
                b.GroupEnd = pvGroup + 1;
                pvBodies[n - 1] = b;
            }
            PvFloor();
        }

        /// A body (radius r) the x-ray looks out for: walls in front of you fade, a hidden body is outlined (3D only).
        void PvMarkBody(V2 at, float r, Color col, bool me, bool ghost = false)
        {
            if (!pvXray || pvFallIn != null)
                return;
            pvBodies.Add(new PvBody { At = at, R = r, Col = col, Me = me, Ghost = ghost, Group = pvGroup, GroupEnd = int.MaxValue, Depth = (at.X - pvCam.x) * pvFwd.x + (at.Y - pvCam.y) * pvFwd.y });
        }

        /// Your own body's floor drawing (auras, rings) with the eye in your body: left out, it would fill the screen from your feet.
        bool PvHidesMe(Player p) => pvProject && pvEye && p.Id == game.MyId;

        /// A crate, barrel or chest (PropsLook.cs, drawn at `at`, lifted while it drops in): its sides raised as a solid box
        /// or drum, then its top-down drawing laid on its top.
        void PvProp(Prop p, V2 at)
        {
            if (!pvProject)
                return;
            pvPropNow = true;  // (until PvFloor, after its top-down drawing)
            if (ArCrated(p))  // (a boss's own arena has its own crates: Views/Arena)
            {
                ArCrate(p, at, out float tall);
                PvPropLight(p, p.Pos.Y - at.Y, tall);
                pvMode = 3;
                pvLift = tall + p.Pos.Y - at.Y;
                pvTopShift = new V2(0f, p.Pos.Y - at.Y);
                return;
            }
            if (PvPropModel(p, at))
            {
                PvPropLight(p, p.Pos.Y - at.Y);
                return;  // its real model (Views/Models/PropModels.cs)
            }
            float hw = Game.HalfW(p), hh = Game.HalfH(p), lift = p.Pos.Y - at.Y;
            float h = p.Kind == PropKind.Chest ? 16f : p.Kind == PropKind.Crate ? 20f : 22f;
            var ink = p.Kind == PropKind.Crate ? Rgba.Gold : p.Kind == PropKind.HeavyCrate ? new Rgba(1f, 0.55f, 0.2f)
                : p.Kind == PropKind.Barrel ? new Rgba(1f, 0.35f, 0.25f) : new Rgba(1f, 0.85f, 0.35f);
            PvGroupAt((p.Pos.X - pvCam.x) * pvFwd.x + (p.Pos.Y - pvCam.y) * pvFwd.y);  // one group: a prop is small
            if (Game.Round(p))
            {
                const int n = 14;
                for (int i = 0; i < n; i++)
                {
                    V2 d0 = V2.FromAngle(MathX.Tau * i / n), d1 = V2.FromAngle(MathX.Tau * (i + 1) / n);
                    PvPropSide(p.Pos + d0 * hw, p.Pos + d1 * hw, V2.FromAngle(MathX.Tau * (i + 0.5f) / n), lift, h, ink, i % 2 == 0);
                }
            }
            else
            {
                float x0 = p.Pos.X - hw, y0 = p.Pos.Y - hh, x1 = p.Pos.X + hw, y1 = p.Pos.Y + hh;
                PvPropSide(new V2(x0, y0), new V2(x1, y0), new V2(0f, -1f), lift, h, ink, true);
                PvPropSide(new V2(x1, y1), new V2(x0, y1), new V2(0f, 1f), lift, h, ink, true);
                PvPropSide(new V2(x0, y1), new V2(x0, y0), new V2(-1f, 0f), lift, h, ink, true);
                PvPropSide(new V2(x1, y0), new V2(x1, y1), new V2(1f, 0f), lift, h, ink, true);
            }
            PvPropLight(p, lift);
            pvMode = 3;
            pvLift = h + lift;
            pvTopShift = new V2(0f, lift);
            FillRect(at.X - hw, at.Y - hh, hw * 2f, hh * 2f, new Rgba(0.06f, 0.07f, 0.1f, 0.92f));  // the lid under the drawing
        }

        /// The 3D view: this frame's lights on a prop's sides facing the camera and its top, in a group of their own just in
        /// front of it (then back to the depth it was drawing at).
        void PvPropLight(Prop p, float lift, float tall = 0f)
        {
            if (pvEye || lightTake == 0)
                return;
            float hw = Game.HalfW(p), hh = Game.HalfH(p);
            float h = tall > 0f ? tall : p.Kind == PropKind.Chest ? 16f : p.Kind == PropKind.Crate ? 20f : 22f;
            int mode = pvMode;
            float depth = pvDepth, clear = pvClear;
            pvMode = 0;
            PvGroupAt((p.Pos.X - pvCam.x) * pvFwd.x + (p.Pos.Y - pvCam.y) * pvFwd.y - 0.5f);
            float x0 = p.Pos.X - hw, y0 = p.Pos.Y - hh, x1 = p.Pos.X + hw, y1 = p.Pos.Y + hh;
            PvPropSideLight(new V2(x0, y0), new V2(x1, y0), new V2(0f, -1f), lift, h);
            PvPropSideLight(new V2(x1, y1), new V2(x0, y1), new V2(0f, 1f), lift, h);
            PvPropSideLight(new V2(x0, y1), new V2(x0, y0), new V2(-1f, 0f), lift, h);
            PvPropSideLight(new V2(x1, y0), new V2(x1, y1), new V2(1f, 0f), lift, h);
            PvLidLight(x0, y0, x1, y1, lift + h + 0.5f, PvPropLidLight);
            pvMode = mode;
            pvGroup++;
            pvDepth = depth;
            pvClear = clear;
        }

        void PvPropSideLight(V2 a, V2 b, V2 outward, float lift, float h)
        {
            if ((pvCam.x - a.X) * outward.X + (pvCam.y - a.Y) * outward.Y > 0f)
                PvWallLight(a, b, outward, lift, lift + h);
        }

        /// One side of a prop, `lift` off the floor: a dark face with a lit rim top and bottom (`edges`: corner lines too).
        void PvPropSide(V2 a, V2 b, V2 outward, float lift, float h, Rgba ink, bool edges)
        {
            if ((pvCam.x - a.X) * outward.X + (pvCam.y - a.Y) * outward.Y <= 0f)
                return;  // its back
            float shade = 0.65f + 0.35f * Mathf.Abs(outward.X);
            var fill = new Rgba(0.08f, 0.08f, 0.1f, 1f).Mix(ink, 0.18f);
            var face = new Color(fill.R * shade, fill.G * shade, fill.B * shade, 1f);
            var rim = ink.ToColor().WithAlpha(1f);
            PvWallQuad(a, b, lift, lift + h, face);
            PvWallQuad(a, b, lift + h - 2f, lift + h, rim);
            PvWallQuad(a, b, lift, lift + 1.5f, rim.WithAlpha(0.6f));
            if (edges)
                PvWallQuad(a, a + (b - a).Normalized() * 1.5f, lift, lift + h, rim.WithAlpha(0.7f));
        }

        /// Back to drawing on the floor.
        void PvFloor()
        {
            if (!pvProject)
                return;
            pvMode = 0;
            pvPropNow = false;
            pvEnemyLid = false;
            PvGroupAt(float.MaxValue);
        }

        void PvGroupAt(float depth)
        {
            if (rlOn)
                PvReliefEnd();  // (whatever comes next, the body being raised is done: Models/Relief.cs)
            pvGroup++;
            pvClear = PvCardClear;
            pvDepth = depth;
        }

        Vector3 PvToCam(float x, float y, float z)
        {
            float dx = x - pvCam.x, dy = y - pvCam.y, dz = z - pvCam.z;
            return new Vector3(dx * pvRight.x + dy * pvRight.y, dx * pvUp.x + dy * pvUp.y + dz * pvUp.z, dx * pvFwd.x + dy * pvFwd.y + dz * pvFwd.z);
        }

        /// Px while pvProject: an arena point in camera space (x right, y up, z ahead).
        Vector3 PvPx(V2 p)
        {
            if (pvMode == 0)
                return PvToCam(p.X, p.Y, pvFloorZ);
            if (pvMode == 3)
                return PvToCam(p.X + pvTopShift.X, p.Y + pvTopShift.Y, pvLift > 1f ? pvLift + pvAloft : pvLift);  // (its ring and tells stay on the floor)
            if (pvMode == 5)
            {
                var w = rlDiscOn ? RlOnDisc(p + rlShift) : RlWorld(p + rlShift, rlFlatZ);  // (a relief's glow: Models/Relief.cs)
                return PvToCam(w.x, w.y, w.z + pvAloft);
            }
            if (pvMode == PvAir)
                return EfPx(p);  // (an effect off the floor: Models/EffectsAir.cs)
            float dx = p.X - pvAnchor.X, dy = p.Y - pvAnchor.Y;
            if (pvMode == 4)
            {
                if (dx * dx + dy * dy > pvReach2)
                    pvBad = true;
                return PvToCam(pvAnchor.X + pvRight.x * dx - pvCardUp.x * dy, pvAnchor.Y + pvRight.y * dx - pvCardUp.y * dy, pvLift + pvAloft - pvCardUp.z * dy);
            }
            if (pvMode == 2 || dx * dx + dy * dy > pvReach2)
                pvBad = true;  // (your own body, or a corner far from its card: the triangle is dropped)
            // The card faces the camera: across stays across, the far side goes up; past pvBend (a shot's trail, an aim
            // lane) the rest lies flat at the card's height, so it still points the way it really does.
            float hx = pvFwd.x, hy = pvFwd.y, hl = Mathf.Sqrt(hx * hx + hy * hy);
            if (hl > 1e-4f) { hx /= hl; hy /= hl; }
            float side = dx * pvRight.x + dy * pvRight.y, along = dx * hx + dy * hy;
            float up = Mathf.Clamp(along, -pvBend, pvBend), flat = along - up;
            return PvToCam(pvAnchor.X + pvRight.x * side + hx * flat + pvCardUp.x * up, pvAnchor.Y + pvRight.y * side + hy * flat + pvCardUp.y * up,
                pvLift + pvAloft + pvCardUp.z * up);
        }

        float pvAloft;  // the 3D view: how high the body being drawn is off the floor (thrown up, leaping, vaulting): all of it but its shadow, its ring and its tells

        /// What's drawn from here on is a body `z` off the floor (0: back on it).
        void PvAloft(float z)
        {
            pvAloft = Pv3D ? z : 0f;
            m3Rise = pvAloft;
        }

        /// The floor point (height z) under a screen pixel (GL pixels, y up) through the last frame's camera; false when it
        /// points at or above the horizon.
        bool PvScreenToFloor(V2 px, float z, out V2 at)
        {
            at = default(V2);
            if (!pvCamReady)
                return false;
            float a = (px.X - pvCx) / pvFocal, b = (px.Y - pvCy) / pvFocal;
            Vector3 d = pvRight * a + pvUp * b + pvFwd;
            if (d.z > -1e-4f)
                return false;
            float t = (z - pvCam.z) / d.z;
            at = new V2(pvCam.x + d.x * t, pvCam.y + d.y * t);
            return true;
        }

        /// Vtx while pvProject: keep the corner; a finished triangle joins the current group's run. A corner just like one of the last few of that
        /// run (a quad's, a strip's, a fan's middle) is that one: kept, and sent to the graphics card, once.
        void PvVtx(Vector3 v)
        {
            int n = pvV.Count, at = n, t = pvT.Count, k = t % 3;
            if (k == 0)
            {
                pvTriFrom = n;
                int last = pvRuns.Count - 1;
                if (last < 0 || pvWeldRun != last || pvWeldGlow != pvGlowNow || pvRuns.Items[last].Group != pvGroup || pvRuns.Items[last].To * 3 != t)
                {
                    pvWeld = n;  // (a run of its own, or the first to add light: none of its corners is another's)
                    pvWeldGlow = pvGlowNow;
                }
            }
            var had = pvV.Items;
            for (int i = n - 1, to = Mathf.Max(pvWeld, n - 4); i >= to; i--)
                if (had[i].x == v.x && had[i].y == v.y && had[i].z == v.z && PvSameColor(pvC.Items[i]))
                {
                    at = i;
                    break;
                }
            if (at == n && k == 0 && n > pvWeld)  // (a fan's middle: the last triangle began there)
            {
                int i = pvT.Items[t - 3];
                if (i >= pvWeld && had[i].x == v.x && had[i].y == v.y && had[i].z == v.z && PvSameColor(pvC.Items[i]))
                    at = i;
            }
            pvT.Add(at);
            if (at == n)
            {
                pvV.Add(v);
                pvC.Add(glCur);
            }
            if (k != 2)
                return;
            if (pvBad || pvMode == 2)  // (mode 2: your own body, whole. A quad's corners are worked out before its first triangle, so pvBad alone dropped only that one)
            {
                PvDropLast();
                pvBad = false;
                return;
            }
            if (pvCut != PvCut.None && !PvCutWhole(pvV[pvT[t - 2]], pvV[pvT[t - 1]], v))
            {
                PvCutLast();  // (at a hole in the floor: Holes.cs)
                return;
            }
            pvGlowOf.Add(pvGlowNow);
            PvRunOn(t / 3, 1, pvTriFrom);
        }

        static bool PvSameColor(in Color c) => c.r == glCur.r && c.g == glCur.g && c.b == glCur.b && c.a == glCur.a;

        /// The triangle just finished goes, and the corners it brought.
        void PvDropLast()
        {
            pvT.Drop(3);
            pvV.Count = pvC.Count = pvTriFrom;
        }

        /// A square's two triangles, a b c and a c d, each corner once and none shared with another shape (there is more to them than place and colour: dsAt, arAt).
        /// Not cut at a hole in the floor. False: left out.
        bool PvFour(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color ca, Color cb, Color cc, Color cd)
        {
            if (pvBad || pvMode == 2)
            {
                pvBad = false;
                return false;
            }
            int at = pvV.Count, tri = pvT.Count / 3;
            pvV.Add(a); pvV.Add(b); pvV.Add(c); pvV.Add(d);
            pvC.Add(ca); pvC.Add(cb); pvC.Add(cc); pvC.Add(cd);
            pvT.Add(at); pvT.Add(at + 1); pvT.Add(at + 2);
            pvT.Add(at); pvT.Add(at + 2); pvT.Add(at + 3);
            pvGlowOf.Add(pvGlowNow); pvGlowOf.Add(pvGlowNow);
            PvRunOn(tri, 2, at);
            pvWeld = pvV.Count;
            return true;
        }

        /// The last `more` triangles, from `tri` on, join the current group's run; their own corners start at `from`.
        void PvRunOn(int tri, int more, int from)
        {
            int n = pvRuns.Count;
            if (n > 0)
            {
                ref var last = ref pvRuns[n - 1];
                if (last.Group == pvGroup && last.To == tri && last.Still == null)
                {
                    last.To = tri + more;
                    last.V1 = pvV.Count;
                    last.Lit |= pvGlowNow;
                    last.Plain |= !pvGlowNow;
                    pvWeldRun = n - 1;
                    return;
                }
            }
            pvWeldRun = n;
            pvRuns.Add(new PvRun { Group = pvGroup, Seq = n, From = tri, To = tri + more, V0 = from, V1 = pvV.Count, Lit = pvGlowNow, Plain = !pvGlowNow, Depth = pvDepth, Clear = pvClear, Card = pvMode == 1 || pvMode == 4, Wall = pvWallNow, Prop = pvPropNow || (pvMode == 3 && !pvEnemyLid), Model = pvModelNow });
        }

        // --- Walls -------------------------------------------------------------------------------------------------------

        /// The floor plan's walls and pillars, and a walled arena's edges, raised as solid pieces. Boxes that touch or overlap
        /// read as one block: a side or lit lid edge against another box isn't drawn (`PvOpen`), so no seam shows between them.
        void PvWalls()
        {
            PvGatherWalls();
            if (arNow != null)  // (a boss's own arena: Views/Arena)
            {
                PvFloorStyle();
                ArWalls();
                return;
            }
            var d = game.ActiveLayout;
            if (d != null)
                foreach (var s in d.Solids)
                    if (s.Round && !(s.Edge && game.Walled))
                        PvPillar(s.Pos, s.R);
            PvFloorStyle();
            for (int i = 0; i < pvBoxes.Count; i++)
            {
                var r = pvBoxes[i];
                if (!PvOffScreen(r.X0, r.Y0, 0f, r.X1, r.Y1, PvWallH))
                    PvBox(r);
            }
        }

        /// This frame's wall boxes, into pvBoxes (once a frame: the 3D view's wall shadows ask first, CastShadows.cs).
        void PvGatherWalls()
        {
            if (pvBoxesGot)
                return;
            pvBoxesGot = true;
            var d = game.ActiveLayout;
            pvBoxes.Clear();
            if (d != null)
                foreach (var s in d.Solids)
                    if (!s.Round && !(s.Edge && game.Walled))
                        PvMysteryDoorCut(s.Pos.X - s.HW, s.Pos.Y - s.HH, s.Pos.X + s.HW, s.Pos.Y + s.HH);  // (a mystery door's doorway left open for its model: Models/MysteryDoorModel.cs)
            if (game.Walled && !game.RoomsOn && !game.BossArenaOn)  // (a boss arena's rim is in its solids)
            {
                V2 lo = game.ArenaMin, hi = game.ArenaMax;
                const float T = 40f;
                pvBoxes.Add(new PvRect(lo.X - T, lo.Y - T, hi.X + T, lo.Y));
                pvBoxes.Add(new PvRect(lo.X - T, hi.Y, hi.X + T, hi.Y + T));
                pvBoxes.Add(new PvRect(lo.X - T, lo.Y, lo.X, hi.Y));
                pvBoxes.Add(new PvRect(hi.X, lo.Y, hi.X + T, hi.Y));
            }
            PvOpenKeep();
        }

        /// Is an arena box (x0..x1, y0..y1, z0..z1) wholly off the screen, so nothing drawn inside it would show? Its eight
        /// corners all behind the near plane, or all past one edge of the screen (with `slack` of the screen's height to spare:
        /// half, so a body's x-ray outline at the edge still sees the walls in front of it). The edges are planes through the camera, so this
        /// holds at any tilt, even looking at the horizon: what PvEmit would drop anyway, triangle by triangle.
        bool PvOffScreen(float x0, float y0, float z0, float x1, float y1, float z1, float slack = 0.5f)
        {
            float w = UnityEngine.Screen.width, h = UnityEngine.Screen.height, m = h * slack, f = pvFocal;
            bool near = true, left = true, right = true, below = true, above = true;
            for (int i = 0; i < 8; i++)
            {
                var v = PvToCam((i & 1) == 0 ? x0 : x1, (i & 2) == 0 ? y0 : y1, (i & 4) == 0 ? z0 : z1);
                near &= v.z < PvNear;
                left &= f * v.x + (pvCx + m) * v.z < 0f;       // (sx < -m where z > 0)
                right &= f * v.x + (pvCx - w - m) * v.z > 0f;  // (sx > w + m)
                below &= f * v.y + (pvCy + m) * v.z < 0f;
                above &= f * v.y + (pvCy - h - m) * v.z > 0f;
            }
            return near || left || right || below || above;
        }

        struct PvRect
        {
            public float X0, Y0, X1, Y1;
            public PvRect(float x0, float y0, float x1, float y1) { X0 = x0; Y0 = y0; X1 = x1; Y1 = y1; }
        }

        readonly List<PvRect> pvBoxes = new List<PvRect>(256);  // this frame's wall boxes (x0, y0, x1, y1)
        bool pvBoxesGot;  // they're gathered (PvGatherWalls)
        readonly List<Vector2> pvOpen = new List<Vector2>(16);
        readonly List<Vector2> pvOpenTmp = new List<Vector2>(16);
        // PvOpen's answers, kept while the wall boxes stay the same (each one tests every box: B x B a frame otherwise).
        readonly List<PvRect> pvBoxesWere = new List<PvRect>(256);
        readonly Dictionary<PvOpenAsk, Vector2[]> pvOpenKept = new Dictionary<PvOpenAsk, Vector2[]>(1024);

        struct PvOpenAsk : IEquatable<PvOpenAsk>
        {
            public bool AlongX;
            public float At, A, B, Outward;
            public bool Equals(PvOpenAsk o) => AlongX == o.AlongX && At == o.At && A == o.A && B == o.B && Outward == o.Outward;
            public override bool Equals(object o) => o is PvOpenAsk k && Equals(k);
            public override int GetHashCode() => ((At.GetHashCode() * 31 + A.GetHashCode()) * 31 + B.GetHashCode()) * 31 + Outward.GetHashCode() * 2 + (AlongX ? 1 : 0);
        }

        /// This frame's wall boxes against last frame's: any change (a new floor plan, a mystery door opening) forgets the
        /// kept open edges.
        void PvOpenKeep()
        {
            bool same = pvBoxesWere.Count == pvBoxes.Count;
            for (int i = 0; same && i < pvBoxes.Count; i++)
            {
                PvRect a = pvBoxes[i], b = pvBoxesWere[i];
                same = a.X0 == b.X0 && a.Y0 == b.Y0 && a.X1 == b.X1 && a.Y1 == b.Y1;
            }
            if (same)
                return;
            pvOpenKept.Clear();
            pvBoxesWere.Clear();
            pvBoxesWere.AddRange(pvBoxes);
            pvOpenRows.Clear(); pvOpenCols.Clear();
            for (int k = 0; k < pvBoxes.Count; k++)
            {
                PvOpenBand(pvOpenRows, pvBoxes[k].Y0, pvBoxes[k].Y1, k);
                PvOpenBand(pvOpenCols, pvBoxes[k].X0, pvBoxes[k].X1, k);
            }
        }

        // The wall boxes by band of the arena, PvBandW wide (rows by y, columns by x): an edge only asks those on its line. A new room asks
        // thousands of edges at once (ArLay), and each against every wall of a grown map was a good part of the freeze.
        const float PvBandW = 64f;
        readonly Dictionary<int, List<int>> pvOpenRows = new Dictionary<int, List<int>>(), pvOpenCols = new Dictionary<int, List<int>>();

        static void PvOpenBand(Dictionary<int, List<int>> bands, float from, float to, int box)
        {
            for (int i = Mathf.FloorToInt(from / PvBandW), last = Mathf.FloorToInt(to / PvBandW); i <= last; i++)
            {
                if (!bands.TryGetValue(i, out var on))
                    bands[i] = on = new List<int>();
                on.Add(box);
            }
        }

        /// The parts of a box's edge (along x at y when `alongX`, else along y at x; from `a` to `b`, facing `outward`)
        /// no other wall box covers on its outer side, into `pvOpen` (worked out once while the boxes stay: PvOpenKeep).
        void PvOpen(bool alongX, float at, float a, float b, float outward)
        {
            var ask = new PvOpenAsk { AlongX = alongX, At = at, A = a, B = b, Outward = outward };
            pvOpen.Clear();
            if (pvOpenKept.TryGetValue(ask, out var kept))
            {
                pvOpen.AddRange(kept);
                return;
            }
            pvOpen.Add(new Vector2(a, b));
            float o = at + outward;  // just outside the edge
            (alongX ? pvOpenRows : pvOpenCols).TryGetValue(Mathf.FloorToInt(o / PvBandW), out var near);
            for (int k = 0; near != null && k < near.Count && pvOpen.Count > 0; k++)
            {
                var r = pvBoxes[near[k]];
                float r0 = alongX ? r.Y0 : r.X0, r1 = alongX ? r.Y1 : r.X1;   // across the edge
                float c0 = alongX ? r.X0 : r.Y0, c1 = alongX ? r.X1 : r.Y1;   // along it
                if (o <= r0 || o >= r1)
                    continue;
                pvOpenTmp.Clear();
                foreach (var iv in pvOpen)
                {
                    if (c1 <= iv.x || c0 >= iv.y) { pvOpenTmp.Add(iv); continue; }
                    if (c0 > iv.x + 0.5f) pvOpenTmp.Add(new Vector2(iv.x, c0));
                    if (c1 < iv.y - 0.5f) pvOpenTmp.Add(new Vector2(c1, iv.y));
                }
                pvOpen.Clear();
                pvOpen.AddRange(pvOpenTmp);
            }
            pvOpenKept[ask] = pvOpen.ToArray();
        }

        void PvBox(PvRect r)
        {
            float x0 = r.X0, y0 = r.Y0, x1 = r.X1, y1 = r.Y1;
            PvOpen(true, y0, x0, x1, -1f);
            foreach (var iv in pvOpen) PvFace(new V2(iv.x, y0), new V2(iv.y, y0), new V2(0f, -1f));
            PvOpen(true, y1, x0, x1, 1f);
            foreach (var iv in pvOpen) PvFace(new V2(iv.y, y1), new V2(iv.x, y1), new V2(0f, 1f));
            PvOpen(false, x0, y0, y1, -1f);
            foreach (var iv in pvOpen) PvFace(new V2(x0, iv.y), new V2(x0, iv.x), new V2(-1f, 0f));
            PvOpen(false, x1, y0, y1, 1f);
            foreach (var iv in pvOpen) PvFace(new V2(x1, iv.x), new V2(x1, iv.y), new V2(1f, 0f));
            if (!pvEye)
                PvBoxTop(x0, y0, x1, y1);
        }

        /// A wall's lid, seen from above (the 3D view; first person's eye is below it): cut into strips along its length so
        /// each sorts on its own, its open edges lit (none where another wall box joins it).
        void PvBoxTop(float x0, float y0, float x1, float y1)
        {
            bool alongX = x1 - x0 >= y1 - y0;
            float len = alongX ? x1 - x0 : y1 - y0;
            int n = Mathf.Max(1, Mathf.CeilToInt(len / PvSeg));
            var lid = PvLidColor();
            var ink = Ink.ToColor().WithAlpha(PvLidEdgeA);
            const float E = PvLidEdgeW;  // the lit edge
            for (int i = 0; i < n; i++)
            {
                float a = (float)i / n, b = (float)(i + 1) / n;
                float sx0 = alongX ? Mathf.Lerp(x0, x1, a) : x0, sx1 = alongX ? Mathf.Lerp(x0, x1, b) : x1;
                float sy0 = alongX ? y0 : Mathf.Lerp(y0, y1, a), sy1 = alongX ? y1 : Mathf.Lerp(y0, y1, b);
                if (PvOffScreen(sx0, sy0, PvWallH, sx1, sy1, PvWallH))
                    continue;  // (its lit edges and lights lie inside it)
                PvGroupAt(((sx0 + sx1) * 0.5f - pvCam.x) * pvFwd.x + ((sy0 + sy1) * 0.5f - pvCam.y) * pvFwd.y);
                PvLid(sx0, sy0, sx1, sy1, lid);
                PvLidLight(sx0, sy0, sx1, sy1, PvWallH, PvWallLidLight);
                // the long edges, this strip's stretch of them
                if (alongX)
                {
                    PvLidEdge(true, y0, sx0, sx1, -1f, E, ink);
                    PvLidEdge(true, y1, sx0, sx1, 1f, E, ink);
                }
                else
                {
                    PvLidEdge(false, x0, sy0, sy1, -1f, E, ink);
                    PvLidEdge(false, x1, sy0, sy1, 1f, E, ink);
                }
                if (i == 0)
                {
                    if (alongX) PvLidEdge(false, x0, y0, y1, -1f, E, ink); else PvLidEdge(true, y0, x0, x1, -1f, E, ink);
                }
                if (i == n - 1)
                {
                    if (alongX) PvLidEdge(false, x1, y0, y1, 1f, E, ink); else PvLidEdge(true, y1, x0, x1, 1f, E, ink);
                }
            }
            PvGroupAt(float.MaxValue);
        }

        /// A lid's lit edge (E wide, inside the box) on the parts of it no other wall box joins.
        void PvLidEdge(bool alongX, float at, float a, float b, float outward, float E, Color ink)
        {
            PvOpen(alongX, at, a, b, outward);
            float i0 = outward < 0f ? at : at - E, i1 = i0 + E;
            foreach (var iv in pvOpen)
                if (alongX) PvLid(iv.x, i0, iv.y, i1, ink); else PvLid(i0, iv.x, i1, iv.y, ink);
        }

        Color PvLidColor()
        {
            var fill = new Rgba(0.07f, 0.08f, 0.12f, 1f).Mix(WallFill, 0.3f);
            return new Color(fill.R * PvLidK, fill.G * PvLidK, fill.B * (PvLidK + 0.06f), 1f);
        }

        /// A flat rectangle on top of the walls (PvWallH up).
        void PvLid(float x0, float y0, float x1, float y1, Color c)
        {
            glCur = c;
            Vector3 a = PvToCam(x0, y0, PvWallH), b = PvToCam(x1, y0, PvWallH), d = PvToCam(x1, y1, PvWallH), e = PvToCam(x0, y1, PvWallH);
            PvVtx(a); PvVtx(b); PvVtx(d);
            PvVtx(a); PvVtx(d); PvVtx(e);
        }

        void PvPillar(V2 c, float r)
        {
            if (PvOffScreen(c.X - r, c.Y - r, 0f, c.X + r, c.Y + r, PvWallH))
                return;
            int n = Mathf.Clamp(Mathf.CeilToInt(MathX.Tau * r / PvSeg), 10, 32);
            for (int i = 0; i < n; i++)
            {
                V2 a = c + V2.FromAngle(MathX.Tau * i / n) * r, b = c + V2.FromAngle(MathX.Tau * (i + 1) / n) * r;
                PvFace(a, b, V2.FromAngle(MathX.Tau * (i + 0.5f) / n));
            }
            if (pvEye)
                return;
            // Its lid (the 3D view): a fan, lit round the rim.
            PvGroupAt((c.X - pvCam.x) * pvFwd.x + (c.Y - pvCam.y) * pvFwd.y);
            var lid = PvLidColor();
            var ink = Ink.ToColor().WithAlpha(PvLidEdgeA);
            Vector3 mid = PvToCam(c.X, c.Y, PvWallH);
            for (int i = 0; i < n; i++)
            {
                V2 da = V2.FromAngle(MathX.Tau * i / n), db = V2.FromAngle(MathX.Tau * (i + 1) / n);
                Vector3 a = PvToCam(c.X + da.X * r, c.Y + da.Y * r, PvWallH), b = PvToCam(c.X + db.X * r, c.Y + db.Y * r, PvWallH);
                Vector3 ai = PvToCam(c.X + da.X * (r - 2.5f), c.Y + da.Y * (r - 2.5f), PvWallH), bi = PvToCam(c.X + db.X * (r - 2.5f), c.Y + db.Y * (r - 2.5f), PvWallH);
                glCur = lid;
                PvVtx(mid); PvVtx(ai); PvVtx(bi);
                glCur = ink;
                PvVtx(ai); PvVtx(a); PvVtx(b);
                PvVtx(ai); PvVtx(b); PvVtx(bi);
            }
            PvGroupAt(float.MaxValue);
        }

        /// One side of a wall, from a to b, facing `outward`: cut into pieces so each sorts on its own against the cards.
        void PvFace(V2 a, V2 b, V2 outward)
        {
            if ((pvCam.x - a.X) * outward.X + (pvCam.y - a.Y) * outward.Y <= 0f)
                return;  // its back
            float len = (b - a).Length;
            int n = Mathf.Max(1, Mathf.CeilToInt(len / PvSeg));
            for (int i = 0; i < n; i++)
            {
                V2 p = V2.Lerp(a, b, (float)i / n), q = V2.Lerp(a, b, (float)(i + 1) / n), m = (p + q) * 0.5f;
                if (PvOffScreen(Mathf.Min(p.X, q.X), Mathf.Min(p.Y, q.Y), 0f, Mathf.Max(p.X, q.X), Mathf.Max(p.Y, q.Y), PvWallH))
                    continue;
                PvGroupAt((m.X - pvCam.x) * pvFwd.x + (m.Y - pvCam.y) * pvFwd.y);
                PvFacePart(p, q, outward);
                PvWallLight(p, q, outward);
            }
            PvGroupAt(float.MaxValue);
        }

        /// One stretch of a face, p to q, its lines `lit` of the way up (1: full; the arena rendering in, Views/Arena/ArenaCrash.cs).
        void PvFacePart(V2 p, V2 q, V2 outward, float lit = 1f)
        {
            float shade = 0.7f + 0.3f * Mathf.Abs(outward.X);
            var fill = new Rgba(0.07f, 0.08f, 0.12f, 1f).Mix(WallFill, 0.22f);
            var face = new Color(fill.R * shade, fill.G * shade, fill.B * shade, 1f);
            // (from the eye the bright lines are what shows where the walls run: those stay)
            var ink = Ink.ToColor().WithAlpha(pvEye ? 1f : PvFaceEdgeA * lit);
            var seam = Ink.ToColor().WithAlpha(pvEye ? 0.22f : PvFaceSeamA * lit);
            float edgeH = pvEye ? 4f : PvFaceEdgeH, footA = pvEye ? 0.7f : PvFaceFootA * lit;
            PvWallQuad(p, q, 0f, PvWallH, face);
            PvWallQuad(p, q, PvWallH - edgeH, PvWallH, ink);
            if (pvEye)
                PvWallQuad(p, q, PvWallH - 2.5f, PvWallH - 1.5f, NeonCore.ToColor().WithAlpha(1f));
            PvWallQuad(p, q, 0f, 2.5f, ink.WithAlpha(footA));
            PvWallQuad(p, p + (q - p).Normalized() * 1.5f, 0f, PvWallH, seam);
            PvFaceStyle(p, q);
        }

        /// The 3D view: this frame's lights (shots, blasts, fire, muzzles: LightingLook.cs) on a piece of wall or a prop's side
        /// (from z0 up to z1; or down, a pit's) facing them, an added glow strongest at the floor where they are and fading up, worked out at
        /// both ends of the piece; a light another wall stands in front of doesn't reach it.
        void PvWallLight(V2 p, V2 q, V2 outward, float z0 = 0f, float z1 = PvWallH)
        {
            if (!PvWallLightOf(p, q, outward, out var col, out float ap, out float aq))
                return;
            bool was = pvGlowNow;
            pvGlowNow = true;
            Color p0 = col.WithAlpha(ap), q0 = col.WithAlpha(aq), p1 = col.WithAlpha(ap * PvWallLightMid), q1 = col.WithAlpha(aq * PvWallLightMid);
            Color p2 = col.WithAlpha(0f), q2 = col.WithAlpha(0f);
            float zm = z1 < z0 ? z0 + (z1 - z0) * 0.4f : Mathf.Min(z1, z0 + PvWallH * 0.4f);
            Vector3 a0 = PvToCam(p.X, p.Y, z0), b0 = PvToCam(q.X, q.Y, z0), a1 = PvToCam(p.X, p.Y, zm), b1 = PvToCam(q.X, q.Y, zm);
            glCur = p0; PvVtx(a0); glCur = q0; PvVtx(b0); glCur = q1; PvVtx(b1);
            glCur = p0; PvVtx(a0); glCur = q1; PvVtx(b1); glCur = p1; PvVtx(a1);
            if (z1 > zm + 0.5f || z1 < z0)
            {
                Vector3 a2 = PvToCam(p.X, p.Y, z1), b2 = PvToCam(q.X, q.Y, z1);
                glCur = p1; PvVtx(a1); glCur = q1; PvVtx(b1); glCur = q2; PvVtx(b2);
                glCur = p1; PvVtx(a1); glCur = q2; PvVtx(b2); glCur = p2; PvVtx(a2);
            }
            pvGlowNow = was;
        }

        const float PvWallLightMid = 0.55f;  // how much of it is left 0.4 of the way up

        /// Its colour, and how strong it is at the foot of each end; false: none to speak of.
        bool PvWallLightOf(V2 p, V2 q, V2 outward, out Color col, out float ap, out float aq)
        {
            col = default(Color);
            ap = aq = 0f;
            if (pvEye || lightTake == 0)
                return false;
            V2 m = (p + q) * 0.5f, along = (q - p).Normalized();
            V2 ps = p + along * 2f + outward * 3f, qs = q - along * 2f + outward * 3f;  // (just off the face: its own wall isn't in the way)
            float hp = 0f, hq = 0f, r = 0f, g = 0f, b = 0f;
            for (int i = 0; i < lightTake; i++)
            {
                var l = lightSrc[i];
                float reach = l.Reach * PvWallLightReach;
                V2 to = l.Pos - m;
                if (to.X * outward.X + to.Y * outward.Y <= 0f || to.Length > reach + PvSeg)
                    continue;  // (behind the wall, or out of reach)
                float kp = PvLightAt(l.Pos - p, outward, reach), kq = PvLightAt(l.Pos - q, outward, reach);
                if (kp > 0f && PvLightBlocked(l.Pos, ps))
                    kp = 0f;
                if (kq > 0f && PvLightBlocked(l.Pos, qs))
                    kq = 0f;
                if (kp + kq <= 0f)
                    continue;
                kp *= l.A; kq *= l.A;
                hp += kp; hq += kq;
                float w = kp + kq;
                r += l.Col.R * w; g += l.Col.G * w; b += l.Col.B * w;
            }
            float sum = hp + hq;
            if (sum < 0.02f)
                return false;
            col = new Color(r / sum, g / sum, b / sum, 1f);
            ap = Mathf.Min(PvWallLightMax, hp * PvWallLightK); aq = Mathf.Min(PvWallLightMax, hq * PvWallLightK);
            return true;
        }

        /// The 3D view: this frame's lights on a flat top (a wall's lid, a prop's top) `z` up, by how near each corner is to
        /// them (`k`: how much reaches that high), an added glow.
        void PvLidLight(float x0, float y0, float x1, float y1, float z, float k)
        {
            if (!PvLidLightOf(x0, y0, x1, y1, k, out var col, out var a))
                return;
            bool was = pvGlowNow;
            pvGlowNow = true;
            Color c00 = col.WithAlpha(a.x), c10 = col.WithAlpha(a.y), c11 = col.WithAlpha(a.z), c01 = col.WithAlpha(a.w);
            Vector3 v00 = PvToCam(x0, y0, z), v10 = PvToCam(x1, y0, z), v11 = PvToCam(x1, y1, z), v01 = PvToCam(x0, y1, z);
            glCur = c00; PvVtx(v00); glCur = c10; PvVtx(v10); glCur = c11; PvVtx(v11);
            glCur = c00; PvVtx(v00); glCur = c11; PvVtx(v11); glCur = c01; PvVtx(v01);
            pvGlowNow = was;
        }

        /// Its colour, and how strong it is at x0 y0, x1 y0, x1 y1 and x0 y1; false: none to speak of.
        bool PvLidLightOf(float x0, float y0, float x1, float y1, float k, out Color col, out Vector4 strong)
        {
            col = default(Color);
            strong = default(Vector4);
            if (pvEye || lightTake == 0)
                return false;
            float h00 = 0f, h10 = 0f, h11 = 0f, h01 = 0f, r = 0f, g = 0f, b = 0f;
            float cx = (x0 + x1) * 0.5f, cy = (y0 + y1) * 0.5f, half = Mathf.Max(x1 - x0, y1 - y0) * 0.5f;
            for (int i = 0; i < lightTake; i++)
            {
                var l = lightSrc[i];
                float reach = l.Reach * PvLidLightReach;
                if (Mathf.Abs(l.Pos.X - cx) > reach + half || Mathf.Abs(l.Pos.Y - cy) > reach + half)
                    continue;
                float a = PvLidAt(l.Pos, x0, y0, reach), c = PvLidAt(l.Pos, x1, y0, reach), d = PvLidAt(l.Pos, x1, y1, reach), e = PvLidAt(l.Pos, x0, y1, reach);
                float w = (a + c + d + e) * l.A;
                if (w <= 0f)
                    continue;
                h00 += a * l.A; h10 += c * l.A; h11 += d * l.A; h01 += e * l.A;
                r += l.Col.R * w; g += l.Col.G * w; b += l.Col.B * w;
            }
            float sum = h00 + h10 + h11 + h01;
            if (sum < 0.02f)
                return false;
            col = new Color(r / sum, g / sum, b / sum, 1f);
            float kk = PvWallLightK * k;
            strong = new Vector4(Mathf.Min(PvWallLightMax, h00 * kk), Mathf.Min(PvWallLightMax, h10 * kk), Mathf.Min(PvWallLightMax, h11 * kk), Mathf.Min(PvWallLightMax, h01 * kk));
            return true;
        }

        static float PvLidAt(V2 light, float x, float y, float reach)
        {
            float dx = light.X - x, dy = light.Y - y, d = Mathf.Sqrt(dx * dx + dy * dy);
            if (d >= reach)
                return 0f;
            float fall = 1f - d / reach;
            return fall * fall;
        }

        /// Does a wall or pillar (the edge wall aside) stand between a light and a point?
        bool PvLightBlocked(V2 a, V2 b)
        {
            var d = game.ActiveLayout;
            if (d == null || d.Solids == null)
                return false;
            var grid = SolidGrid.For(d);
            if (grid != null)
                return grid.Blocks(a, b, 0f);
            foreach (var s in d.Solids)
                if (!s.Edge && Game.SolidBlocks(s, a, b, 0f))
                    return true;
            return false;
        }

        /// How much a light `to` away (from a wall's foot) lights it: falling off to its reach, softer at a glancing angle.
        static float PvLightAt(V2 to, V2 outward, float reach)
        {
            float d = to.Length;
            if (d >= reach)
                return 0f;
            float fall = 1f - d / reach, face = d > 1f ? Mathf.Clamp01((to.X * outward.X + to.Y * outward.Y) / d) : 1f;
            return fall * fall * (0.35f + 0.65f * face);
        }

        void PvWallQuad(V2 p, V2 q, float z0, float z1, Color c)
        {
            glCur = c;
            Vector3 a = PvToCam(p.X, p.Y, z0), b = PvToCam(q.X, q.Y, z0), d = PvToCam(q.X, q.Y, z1), e = PvToCam(p.X, p.Y, z1);
            PvVtx(a); PvVtx(b); PvVtx(d);
            PvVtx(a); PvVtx(d); PvVtx(e);
        }

        /// A figure's kept triangles (Sculpt.cs), three corners each from `o` (camera space): one run, and whether all of it is in plain
        /// view, so PvFlush can put it on the screen without looking at each triangle.
        void PvFigure(Vector3[] p, Color[] c, int n, Vector3 o)
        {
            float rx = pvRight.x, ry = pvRight.y, ux = pvUp.x, uy = pvUp.y, uz = pvUp.z, wx = pvFwd.x, wy = pvFwd.y, wz = pvFwd.z;
            float x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue;
            int from = pvT.Count / 3, v0 = pvV.Count;
            for (int i = 0; i < n; i++)
            {
                float px = p[i].x, py = p[i].y, pz = p[i].z;
                Vector3 v;
                v.x = o.x + px * rx + py * ry; v.y = o.y + px * ux + py * uy + pz * uz; v.z = o.z + px * wx + py * wy + pz * wz;
                x0 = v.x < x0 ? v.x : x0; x1 = v.x > x1 ? v.x : x1;
                y0 = v.y < y0 ? v.y : y0; y1 = v.y > y1 ? v.y : y1;
                z0 = v.z < z0 ? v.z : z0; z1 = v.z > z1 ? v.z : z1;
                pvT.Add(v0 + i);
                pvV.Add(v);
                pvC.Add(c[i]);
            }
            for (int i = 0; i < n; i += 3)
                pvGlowOf.Add(pvGlowNow);
            bool card = pvMode == 1 || pvMode == 4;
            bool whole = !pwCuts && !card && !pvWallNow && !pvPropNow && z0 >= PvNear && z1 <= pvFogFrom
                && pvCx + x0 / (x0 < 0f ? z0 : z1) * pvFocal >= 0f && pvCx + x1 / (x1 > 0f ? z0 : z1) * pvFocal <= UnityEngine.Screen.width
                && pvCy + y0 / (y0 < 0f ? z0 : z1) * pvFocal >= 0f && pvCy + y1 / (y1 > 0f ? z0 : z1) * pvFocal <= UnityEngine.Screen.height;
            pvRuns.Add(new PvRun { Group = pvGroup, Seq = pvRuns.Count, From = from, To = from + n / 3, V0 = v0, V1 = v0 + n, Lit = pvGlowNow, Plain = !pvGlowNow, Depth = pvDepth, Clear = pvClear, Card = card, Wall = pvWallNow, Prop = pvPropNow || (pvMode == 3 && !pvEnemyLid), Model = pvModelNow, Whole = whole });
        }

        /// A Whole run straight onto the screen.
        void PvEmitWhole(PvRun run)
        {
            int from = run.V0, n = run.V1 - from, at = Gl.Room(n);  // (PvFigure shares no corners)
            var to = Gl.Verts;
            float cx = pvCx, cy = pvCy, f = pvFocal, sx = pvShakeX, sy = pvShakeY;
            for (int i = 0; i < n; i++)
            {
                Vector3 v = pvV[from + i], s;
                s.x = cx + v.x / v.z * f + sx; s.y = cy + v.y / v.z * f + sy; s.z = 0f;
                to[at + i] = s;
            }
            System.Array.Copy(pvC.Items, from, Gl.Cols, at, n);
            Gl.Take(n);
        }

        // --- Drawing the collected frame ---------------------------------------------------------------------------------

        sealed class PvFarFirst : IComparer<PvRun>
        {
            public int Compare(PvRun x, PvRun y) => x.Depth != y.Depth ? y.Depth.CompareTo(x.Depth) : x.Seq.CompareTo(y.Seq);
        }
        static readonly PvFarFirst pvFarFirst = new PvFarFirst();

        void PvFlush()
        {
            pvRuns.Sort(pvFarFirst);
            PvShow();
            if (recording)
                pvHeld = true;  // (a hit-pause: the frames after it show this one again)
            else
                PvForget();
        }

        bool pvHeld;  // what was collected is kept for a hit-pause

        /// The collected frame onto the screen.
        void PvShow()
        {
            if (pvXray)
                PvBodyBoxes();
            pvBodyDeepest = float.MinValue;
            foreach (var b in pvBodies)
                if (b.On && b.Depth > pvBodyDeepest)
                    pvBodyDeepest = b.Depth;
            if (pvGpu)
                PvDrawGpu();  // (ProjectionGpu.cs)
            else
                PvDrawRuns();
            pvRunLow = 1f;
            pvRunHole = 0f;
            if (pvXray)
                PvDrawOutlines();
        }

        /// The collected frame drawn, or given up.
        void PvForget()
        {
            pvHeld = false;
            pvV.Clear();
            pvC.Clear();
            pvT.Clear();
            pvWeld = 0;
            pvWeldRun = -1;
            pvGlowOf.Clear();
            arAt.Clear();
            arUv.Clear();
            dsAt.Clear();
            dsUv.Clear();
            arStFloor.Clear();
            pvRuns.Clear();
            foreach (var f in pvFigs)
                f.Kept.Queued = false;
            pvFigs.Clear();
            foreach (var k in msLent)
                msFree.Push(k);
            msLent.Clear();
        }

        /// How a run is drawn (pvFade, pvRunLow, pvRunHole); false: not at all.
        bool PvRunLook(PvRun run)
        {
            pvFade = run.Card ? Mathf.Clamp01((run.Depth - 12f) / (run.Clear - 12f)) : 1f;  // a card right in your face fades out
            pvFade *= pvFade;
            pvRunLow = PvLowOf(run.Wall, run.Prop);
            pvRunHole = pvXray && (run.Wall || run.Prop) ? PvRunHides(run) : 0f;  // (in front of you)
            return pvFade > 0f;
        }

        /// How much of a wall or a prop is left at the bottom of the screen (3D: the near ones see-through, so the fight behind them and the HUD read).
        float PvLowOf(bool wall, bool prop) => (wall || prop) && pvFadeY > 0f ? (wall ? PvWallFadeMin : PvPropFadeMin) : 1f;

        /// The runs through the camera here and onto the screen, triangle by triangle.
        void PvDrawRuns()
        {
            bool glow = false;
            foreach (var run in pvRuns)
            {
                if (run.Whole && !run.Prop && pvGlowOf[run.From] == glow)  // (a figure is all glow or none)
                {
                    PvEmitWhole(run);
                    continue;
                }
                if (!PvRunLook(run))
                    continue;
                bool split = pvRunHole > 0f;
                for (int i = run.From; i < run.To; i++)
                {
                    if (pvGlowOf[i] != glow)
                    {
                        glow = pvGlowOf[i];
                        Gl.End();
                        Gl.Use(glow ? GlowMaterial() : glMaterial);
                        Gl.Begin();
                    }
                    int a = pvT[i * 3], b = pvT[i * 3 + 1], c = pvT[i * 3 + 2];
                    if (split)
                        PvSplit(pvV[a], pvV[b], pvV[c], pvC[a], pvC[b], pvC[c], glow, 2);
                    else
                        PvEmit(pvV[a], pvV[b], pvV[c], pvC[a], pvC[b], pvC[c], glow);
                }
            }
            if (glow)
            {
                Gl.End();
                Gl.Use(glMaterial);
                Gl.Begin();
            }
            if (PvAnyGhost())
                foreach (var run in pvRuns)
                    if (PvGhostOf(run, out Color tint))
                        PvDrawGhost(run, tint);
        }

        /// A triangle cut in four, `levels` times (a wall round the hole: its corners are where the fade is worked out).
        void PvSplit(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc, bool glow, int levels)
        {
            if (levels <= 0 || !PvNearHole(a, b, c))
            {
                PvEmit(a, b, c, ca, cb, cc, glow);
                return;
            }
            Vector3 ab = (a + b) * 0.5f, bc = (b + c) * 0.5f, ca2 = (c + a) * 0.5f;
            Color cab = Color.Lerp(ca, cb, 0.5f), cbc = Color.Lerp(cb, cc, 0.5f), cca = Color.Lerp(cc, ca, 0.5f);
            levels--;
            PvSplit(a, ab, ca2, ca, cab, cca, glow, levels);
            PvSplit(ab, b, bc, cab, cb, cbc, glow, levels);
            PvSplit(ca2, bc, c, cca, cbc, cc, glow, levels);
            PvSplit(ab, bc, ca2, cab, cbc, cca, glow, levels);
        }

        /// Whether a triangle (camera space) reaches the hole round you on the screen, so cutting it changes its fade: one wholly
        /// outside the hole's soft edge fades the same at every point, and one smaller than PvSplitMinPx is fine whole. (A wall
        /// run behind the hole used to be cut into 16 everywhere: ~20k of the 3D view's vertices.)
        bool PvNearHole(Vector3 a, Vector3 b, Vector3 c)
        {
            if (pvMe < 0 || a.z < PvNear || b.z < PvNear || c.z < PvNear)
                return true;  // (near-plane cuts: keep the old split)
            float ax = pvCx + a.x / a.z * pvFocal, ay = pvCy + a.y / a.z * pvFocal;
            float bx = pvCx + b.x / b.z * pvFocal, by = pvCy + b.y / b.z * pvFocal;
            float cx = pvCx + c.x / c.z * pvFocal, cy = pvCy + c.y / c.z * pvFocal;
            float x0 = Mathf.Min(ax, Mathf.Min(bx, cx)), x1 = Mathf.Max(ax, Mathf.Max(bx, cx));
            float y0 = Mathf.Min(ay, Mathf.Min(by, cy)), y1 = Mathf.Max(ay, Mathf.Max(by, cy));
            if (x1 - x0 < PvSplitMinPx && y1 - y0 < PvSplitMinPx)
                return false;
            var me = pvBodies[pvMe];
            float r = pvHoleR1;
            return x1 >= me.Cx - r && x0 <= me.Cx + r && y1 >= Mathf.Min(me.Yb, me.Yt) - r && y0 <= Mathf.Max(me.Yb, me.Yt) + r;
        }

        /// One collected triangle: cut at the near plane, then onto the screen as a fan.
        void PvEmit(Vector3 a, Vector3 b, Vector3 c, Color ca, Color cb, Color cc, bool glow)
        {
            if (a.z < PvNear && b.z < PvNear && c.z < PvNear)
                return;
            int n = 3;
            pvPolyV[0] = a; pvPolyV[1] = b; pvPolyV[2] = c;
            pvPolyC[0] = ca; pvPolyC[1] = cb; pvPolyC[2] = cc;
            if (a.z < PvNear || b.z < PvNear || c.z < PvNear)
            {
                int m = 0;
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    Vector3 p = pvPolyV[i], q = pvPolyV[j];
                    bool pin = p.z >= PvNear, qin = q.z >= PvNear;
                    if (pin)
                    {
                        pvClipV[m] = p; pvClipC[m] = pvPolyC[i]; m++;
                    }
                    if (pin != qin)
                    {
                        float f = (PvNear - p.z) / (q.z - p.z);
                        pvClipV[m] = new Vector3(p.x + (q.x - p.x) * f, p.y + (q.y - p.y) * f, p.z + (q.z - p.z) * f);
                        pvClipC[m] = Color.Lerp(pvPolyC[i], pvPolyC[j], f);
                        m++;
                    }
                }
                n = m;
                for (int i = 0; i < n; i++)
                {
                    pvPolyV[i] = pvClipV[i];
                    pvPolyC[i] = pvClipC[i];
                }
            }
            if (n < 3)
                return;
            // Off one side of the screen: skip it.
            float w = UnityEngine.Screen.width, h = UnityEngine.Screen.height;
            bool left = true, right = true, below = true, above = true;
            for (int i = 0; i < n; i++)
            {
                var v = pvPolyV[i];
                float sx = pvCx + v.x / v.z * pvFocal, sy = pvCy + v.y / v.z * pvFocal;
                pvPolyV[i] = new Vector3(sx, sy, v.z);
                left &= sx < 0f; right &= sx > w; below &= sy < 0f; above &= sy > h;
            }
            if (left || right || below || above)
                return;
            if (pwCuts)
                n = PwCutTo(n);  // (a menu preview: Views/ThreeD/PreviewPane.cs)
            for (int i = 1; i + 1 < n; i++)
            {
                PvOut(0, glow);
                PvOut(i, glow);
                PvOut(i + 1, glow);
            }
        }

        /// A projected corner, faded into the dark with distance.
        void PvOut(int i, bool glow)
        {
            var v = pvPolyV[i];
            var c = pvPolyC[i];
            c.a *= pvFade * pwFade;
            if (pvRunLow < 1f)  // toward the bottom of the screen
                c.a *= Mathf.Lerp(pvRunLow, 1f, Mathf.Clamp01((v.y / pvFadeY - PvFadeLow) / (1f - PvFadeLow)));
            if (pvRunHole > 0f)  // round you: how far this corner is from your body's middle line on the screen
            {
                var me = pvBodies[pvMe];
                float dy = v.y < me.Yb ? me.Yb - v.y : v.y > me.Yt ? v.y - me.Yt : 0f, dx = v.x - me.Cx;
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Mathf.Sqrt(dx * dx + dy * dy) - pvHoleR0) / (pvHoleR1 - pvHoleR0)));
                c.a *= Mathf.Lerp(1f, Mathf.Lerp(PvSeeThrough, 1f, k), pvRunHole);
            }
            float f = Mathf.Clamp01((v.z - pvFogFrom) / pvFogSpan) * PvFogMost;
            if (f > 0f)
            {
                if (glow)
                    c.a *= 1f - f;
                else
                    c = new Color(c.r + (PvFog.R - c.r) * f, c.g + (PvFog.G - c.g) * f, c.b + (PvFog.B - c.b) * f, c.a);
            }
            Gl.Color(c);
            Gl.Vertex(new Vector3(v.x + pvShakeX, v.y + pvShakeY, 0f));
        }

        // --- X-ray (3D) -----------------------------------------------------------------------------------------------

        /// Each marked body's box on the screen (GL pixels): from its feet to a head's height, its width across.
        void PvBodyBoxes()
        {
            pvMe = -1;
            for (int i = 0; i < pvBodies.Count; i++)
            {
                var b = pvBodies[i];
                Vector3 lo = PvToCam(b.At.X, b.At.Y, 0f), hi = PvToCam(b.At.X, b.At.Y, b.R * 2.3f + 4f);
                b.On = lo.z > PvNear && hi.z > PvNear;
                if (b.On)
                {
                    b.Cx = pvCx + lo.x / lo.z * pvFocal;
                    b.Yb = pvCy + lo.y / lo.z * pvFocal;
                    b.Yt = pvCy + hi.y / hi.z * pvFocal;
                    b.W = b.R * pvFocal / lo.z;
                    float pad = b.Me ? PvXrayPad : 0f;
                    b.X0 = b.Cx - b.W - pad; b.X1 = b.Cx + b.W + pad;
                    b.Y0 = Mathf.Min(b.Yb, b.Yt) - pad; b.Y1 = Mathf.Max(b.Yb, b.Yt) + pad;
                }
                pvBodies[i] = b;
                if (b.Me && b.On)
                {
                    pvMe = i;
                    pvHoleR0 = b.W * PvHoleIn;
                    pvHoleR1 = pvHoleR0 + Mathf.Max(30f, b.W * PvHoleSoft);
                }
            }
        }

        /// A wall or prop run drawn over a marked body (nearer than it, over its box on the screen): marks the body hidden.
        /// Returns how far the hole round you opens in it (0 to 1, by how far in front of you it stands; 0 off the hole).
        float PvRunHides(PvRun run)
        {
            if (run.Depth >= pvBodyDeepest)
                return 0f;  // (behind every marked body, yours too: it hides none and opens no hole)
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            var fig = run.Fig > 0 ? pvFigs[run.Fig - 1] : default(PvFig);
            int from = run.Fig > 0 ? 0 : run.Still != null ? run.Still.StillFrom : run.V0, to = run.Fig > 0 ? fig.Kept.N : run.Still != null ? run.Still.StillTo : run.V1;
            for (int k = from; k < to; k++)
            {
                Vector3 v;
                if (run.Fig > 0)
                {
                    Vector3 p = fig.Kept.P[k];
                    v = fig.At + new Vector3(Vector3.Dot(p, pvRight), Vector3.Dot(p, pvUp), Vector3.Dot(p, pvFwd));
                }
                else
                    v = run.Still != null ? ArStillAt(k) : pvV[k];
                if (v.z < PvNear)
                    return 0f;  // (cut by the near plane: right in front of the camera, below the screen)
                float sx = pvCx + v.x / v.z * pvFocal, sy = pvCy + v.y / v.z * pvFocal;
                if (sx < x0) x0 = sx;
                if (sx > x1) x1 = sx;
                if (sy < y0) y0 = sy;
                if (sy > y1) y1 = sy;
            }
            float hole = 0f;
            if (pvMe >= 0)
            {
                var me = pvBodies[pvMe];
                float r = pvHoleR1;
                if (run.Depth < me.Depth && x1 > me.Cx - r && x0 < me.Cx + r && y1 > me.Yb - r && y0 < me.Yt + r)
                    hole = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((me.Depth - run.Depth) / PvHoleDepth));
            }
            for (int i = 0; i < pvBodies.Count; i++)
            {
                var b = pvBodies[i];
                if (!b.On || run.Depth >= b.Depth || x1 < b.X0 || x0 > b.X1 || y1 < b.Y0 || y0 > b.Y1)
                    continue;
                // Most of the body's box covered, or any of yours (its padding: the wall round you fades too).
                float cover = (Mathf.Min(x1, b.X1) - Mathf.Max(x0, b.X0)) * (Mathf.Min(y1, b.Y1) - Mathf.Max(y0, b.Y0));
                if (!b.Me && cover < 0.3f * (b.X1 - b.X0) * (b.Y1 - b.Y0))
                    continue;
                b.Hid = true;
                pvBodies[i] = b;
            }
            return hole;
        }

        // The bodies a wall hides, over everything: an enemy as its own drawing tinted red (PvGhostOf), so a crowd behind
        // a wall reads as who's there (it was a red capsule each); a player as an outline (PvDrawOutlines).

        bool PvAnyGhost()
        {
            if (pvXray)
                foreach (var b in pvBodies)
                    if (b.On && b.Hid && b.Ghost)
                        return true;
            return false;
        }

        /// Whether a run is part of an enemy a wall hides, and its tint.
        bool PvGhostOf(PvRun run, out Color tint)
        {
            tint = default(Color);
            if (!run.Card && !run.Model)
                return false;
            foreach (var b in pvBodies)
                if (b.On && b.Hid && b.Ghost && run.Group >= b.Group && run.Group < b.GroupEnd)
                {
                    tint = b.Col;
                    return true;
                }
            return false;
        }

        /// The hidden players: a capsule each in its colour with a faint fill.
        void PvDrawOutlines()
        {
            const int n = 10;  // points per round end
            foreach (var b in pvBodies)
            {
                if (!b.On || !b.Hid || b.Ghost || b.Me && pvGpu)  // (yours: the wall opens instead, PvGlitch in View.cginc)
                    continue;
                float w = Mathf.Max(PvOutlineMinW * 0.5f, b.W * 0.85f), top = Mathf.Max(b.Yt, b.Yb + 2.6f * w), cx = b.Cx + pvShakeX, yb = b.Yb + pvShakeY, yt = top + pvShakeY;
                float a = b.Me ? 0.9f : 0.8f;
                var fill = b.Col.WithAlpha(0.2f);
                var line = b.Col.WithAlpha(a);
                float th = Mathf.Max(2f, w * 0.14f);
                for (int i = 0; i < 2 * n; i++)
                {
                    V2 p0 = PvCapsule(cx, yb, yt, w, i, n), p1 = PvCapsule(cx, yb, yt, w, i + 1, n);
                    V2 q0 = PvCapsule(cx, yb, yt, w - th, i, n), q1 = PvCapsule(cx, yb, yt, w - th, i + 1, n);
                    V2 mid = new V2(cx, (yb + yt) * 0.5f);
                    PvScreenTri(mid, q0, q1, fill);
                    PvScreenTri(q0, p0, p1, line);
                    PvScreenTri(q0, p1, q1, line);
                }
            }
        }

        /// A hidden enemy's card again over the wall: each triangle of its drawing (not its glow) in its own shade pulled toward
        /// `tint`, at PvGhostA of its alpha, so its shape and parts read through the wall.
        void PvDrawGhost(PvRun run, Color tint)
        {
            for (int i = run.From; i < run.To; i++)
            {
                if (pvGlowOf[i])
                    continue;
                int k = i * 3;
                Vector3 a = pvV[pvT[k]], b = pvV[pvT[k + 1]], c = pvV[pvT[k + 2]];
                if (a.z < PvNear || b.z < PvNear || c.z < PvNear)
                    continue;
                for (int j = 0; j < 3; j++)
                {
                    var v = pvV[pvT[k + j]];
                    var col = pvC[pvT[k + j]];
                    Gl.Color(new Color(col.r + (tint.r - col.r) * PvGhostTint, col.g + (tint.g - col.g) * PvGhostTint,
                        col.b + (tint.b - col.b) * PvGhostTint, col.a * PvGhostA));
                    Gl.Vertex(new Vector3(pvCx + v.x / v.z * pvFocal + pvShakeX, pvCy + v.y / v.z * pvFocal + pvShakeY, 0f));
                }
            }
        }

        /// Point i of 2n round a capsule standing from yb to yt (its ends round, radius r), on the screen.
        static V2 PvCapsule(float cx, float yb, float yt, float r, int i, int n)
        {
            i %= 2 * n;
            bool upper = i < n;
            float ang = Mathf.PI * (i % n) / n + (upper ? 0f : Mathf.PI);
            float cy = upper ? yt - r : yb + r;
            if (cy < yb + r) cy = yb + r;
            return new V2(cx + Mathf.Cos(ang) * r, cy + Mathf.Sin(ang) * r);
        }

        void PvScreenTri(V2 a, V2 b, V2 c, Color col)
        {
            Gl.Color(col);
            Gl.Vertex(new Vector3(a.X, a.Y, 0f));
            Gl.Vertex(new Vector3(b.X, b.Y, 0f));
            Gl.Vertex(new Vector3(c.X, c.Y, 0f));
        }
    }
}
