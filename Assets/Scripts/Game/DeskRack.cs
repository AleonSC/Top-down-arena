using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The disk rack and the light bar on the 3D desk (owner, Nov 29). Left of the PC a smoked desktop rack holds a neat row of floppy
    /// disks standing on end; hovering it lights its rim, lifts the disks a little in a ripple and names it; clicking it (or Enter or an
    /// arrow key) brings the disk carousel out, which stays hidden until then (DeskCarouselOut); BACK or Esc puts it away. Right of the
    /// PC a tall neon light bar balances it. The carousel's floating arrows are drawn here too (DrawDeskFloatArrows).
    public partial class ArenaApp
    {
        bool deskRackOpen;            // the carousel is out (the rack was clicked)
        float deskRackOpenK;          // its rise: 0 hidden, 1 out
        bool deskRackHover;
        float deskRackGlowK;          // the hover's light, eased
        static readonly D3 DeskRackAt = new D3(-2.95f, 0f, -1.05f);   // the rack's foot, on the desk left of the drive
        const float RackHx = 0.36f, RackHz = 0.48f, RackH = 0.4f;
        Material deskRackRim;
        readonly List<GameObject> deskRackDisks = new List<GameObject>();
        const int RackMax = 8;  // the rack's slots (more profiles than this: the first eight)

        /// One disk in the rack: its object, its face's mesh and material, its cell on the disk atlas, which profile it shows.
        class RackSlot
        {
            public GameObject go;
            public Mesh face;
            public Material faceMat;
            public Rect cell;
            public int profile = -1;
            public bool on;
        }
        readonly List<RackSlot> deskRackSlots = new List<RackSlot>();
        static readonly D3 DeskBarAt = new D3(2.95f, 0f, -1.05f);     // the light bar's foot, right of the drive
        const float BarH = 1.7f;

        /// The carousel shows: opened from the rack, or while a disk is being named or goes in or out.
        bool DeskCarouselOut => deskRackOpen || whoEdit != null || deskLoad || deskEject;

        void BuildDeskRack()
        {
            var r = DeskRackAt;
            var smoke = DeskMat(new Color(0.04f, 0.05f, 0.065f), 0.92f, 0.4f);
            var dark = DeskMat(new Color(0.02f, 0.024f, 0.03f), 0.6f, 0.5f);
            DeskPart("Rack base", DeskBox(new D3(r.x, 0.02f, r.z), new D3(RackHx, 0.02f, RackHz)), dark);
            DeskPart("Rack side", DeskBox(new D3(r.x - RackHx + 0.015f, RackH / 2f, r.z), new D3(0.015f, RackH / 2f, RackHz)), smoke);
            DeskPart("Rack side", DeskBox(new D3(r.x + RackHx - 0.015f, RackH / 2f, r.z), new D3(0.015f, RackH / 2f, RackHz)), smoke);
            DeskPart("Rack back", DeskBox(new D3(r.x, RackH / 2f + 0.05f, r.z + RackHz - 0.015f), new D3(RackHx, RackH / 2f + 0.05f, 0.015f)), smoke);
            DeskPart("Rack front", DeskBox(new D3(r.x, 0.09f, r.z - RackHz + 0.015f), new D3(RackHx, 0.09f, 0.015f)), smoke);
            deskRackRim = DeskMat(BarCyan, 0.9f, 0f);
            deskRackRim.SetColor("_EmissionColor", BarCyan * 0.6f);
            DeskPart("Rack rim", DeskBox(new D3(r.x, 0.185f, r.z - RackHz + 0.005f), new D3(RackHx - 0.01f, 0.006f, 0.008f)), deskRackRim);
            // a slot a disk, up to RackMax: each a disk standing on end whose face is the profile's own disk art (the carousel's atlas,
            // cells beside the carousel's: DrawDeskTextures), shown or hidden as profiles come and go (TickDeskRack)
            var body = DeskMat(new Color(0.08f, 0.09f, 0.11f), 0.5f, 0.1f);
            deskRackDisks.Clear();
            deskRackSlots.Clear();
            for (int i = 0; i < RackMax; i++)
            {
                var go = new GameObject("Rack disk") { layer = DeskLayer };
                go.transform.SetParent(deskRoot.transform, false);
                const float hw = 0.29f, ht = 0.012f;
                DeskPart("Disk", DeskBox(new D3(0f, 0f, 0f), new D3(hw, hw, ht)), body, go);
                var slot = new RackSlot { go = go, cell = new Rect(760f + (i % 4) * 125f, 258f + (i / 4) * 125f, 120f, 120f) };
                slot.face = DeskQuad(new D3(0f, 0f, -ht - 0.002f), hw, hw);
                slot.faceMat = Instantiate(deskGlassBase);  // unlit, as the carousel's faces
                DeskPart("Disk face", slot.face, slot.faceMat, go);
                go.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 0.17f, 1f), new Vector3(0f, 1f, -0.17f));  // leaning back
                go.SetActive(false);
                deskRackSlots.Add(slot);
                deskRackDisks.Add(go);
            }
            BuildDeskLightBar();
        }

        /// The light bar: a slim neon bar on a weighted foot, with its own light.
        void BuildDeskLightBar()
        {
            var b = DeskBarAt;
            var dark = DeskMat(new Color(0.03f, 0.035f, 0.045f), 0.7f, 0.7f);
            DeskPart("Bar foot", DeskBox(new D3(b.x, 0.03f, b.z), new D3(0.17f, 0.03f, 0.17f)), dark);
            DeskPart("Bar cap", DeskBox(new D3(b.x, 0.08f, b.z), new D3(0.05f, 0.02f, 0.05f)), dark);
            var neon = DeskMat(Color.Lerp(BarCyan, Color.white, 0.6f), 0.9f, 0f);
            neon.SetColor("_EmissionColor", BarCyan * 3.2f);
            deskBarMat = neon;  // (its colour follows the phone's hue, DeskPhone.cs)
            DeskPart("Light bar", DeskBox(new D3(b.x, 0.1f + BarH / 2f, b.z), new D3(0.035f, BarH / 2f, 0.035f)), neon);
            DeskPart("Bar top", DeskBox(new D3(b.x, 0.1f + BarH + 0.015f, b.z), new D3(0.045f, 0.015f, 0.045f)), dark);
            var l = DeskLight(LightType.Point, new D3(b.x - 0.25f, 0.1f + BarH * 0.55f, b.z - 0.35f), default, BarCyan, 2.2f, 5f, 0f, false);
            l.renderMode = LightRenderMode.ForcePixel;
            deskBarLight = l;
        }

        /// Every frame: the hover's glow and the disks' lift, and the carousel coming out or going away.
        void TickDeskRack(float dt)
        {
            if (deskRackRim == null)
                return;
            bool still = fxReduced || !fxOn;
            float target = deskRackHover ? 1f : 0f;
            deskRackGlowK = still ? target : Mathf.MoveTowards(deskRackGlowK, target, dt * 6f);
            deskRackRim.SetColor("_EmissionColor", BarCyan * (0.6f + 2.6f * deskRackGlowK));
            float t = Time.unscaledTime;
            // one disk a profile, spread evenly front to back (the first profile at the front)
            int n = Mathf.Min(RackMax, whoList.Count);
            var r = DeskRackAt;
            for (int i = 0; i < deskRackSlots.Count; i++)
            {
                var slot = deskRackSlots[i];
                bool on = i < n;
                slot.profile = on ? i : -1;
                if (slot.on != on)
                {
                    slot.on = on;
                    slot.go.SetActive(on);
                }
                if (!on)
                    continue;
                float z = n == 1 ? r.z : Mathf.Lerp(r.z - RackHz + 0.12f, r.z + RackHz - 0.12f, i / (n - 1f));
                float lift = deskRackGlowK * (0.05f + 0.025f * Mathf.Sin(t * 5f - i * 0.7f));
                slot.go.transform.position = new D3(r.x, 0.04f + 0.29f + lift, z).V;
            }
            float open = DeskCarouselOut ? 1f : 0f;
            deskRackOpenK = still ? open : Mathf.MoveTowards(deskRackOpenK, open, dt * 3.2f);
        }

        /// The ray under the pointer is on the rack (and the carousel is put away).
        bool DeskRackUnder(D3 o, D3 d) => !deskHueOpen && !DeskCarouselOut && DeskZoom < 0.01f && whoOpen
            && DeskHitBox(o, d, new D3(DeskRackAt.x, 0.36f, DeskRackAt.z), new D3(RackHx + 0.06f, 0.38f, RackHz + 0.06f), out _);

        void OpenDeskRack()
        {
            if (deskRackOpen)
                return;
            deskRackOpen = true;
            deskRackHover = false;
            MenuSound(Sfx.MenuKey);
        }

        void CloseDeskRack()
        {
            if (!deskRackOpen)
                return;
            deskRackOpen = false;
            whoManage = false;
            whoArmed = null;
            MenuSound(Sfx.MenuKey, 0.6f);
        }

        /// Keys for the rack (from DeskGuiBegin, before the carousel reads them): put away, Enter or an arrow opens it; out, Esc
        /// puts it away (managing: Esc ends managing first, as DONE does).
        bool DeskRackKey(KeyCode c)
        {
            if (deskHueOpen)  // the phone's colour picker is up (DeskPhone.cs): Esc closes it, nothing else gets through
            {
                if (c == KeyCode.Escape || c == KeyCode.Return || c == KeyCode.KeypadEnter)
                    CloseDeskHue();
                return true;
            }
            if (!whoOpen || whoEdit != null || deskLoad || deskEject)
                return false;
            if (!deskRackOpen)
            {
                if (c == KeyCode.Return || c == KeyCode.KeypadEnter || c == KeyCode.Space || c == KeyCode.LeftArrow || c == KeyCode.RightArrow)
                {
                    OpenDeskRack();
                    return true;
                }
                return false;
            }
            if (c == KeyCode.Escape)
            {
                if (whoManage)
                {
                    whoManage = false;
                    whoArmed = null;
                }
                else
                    CloseDeskRack();
                return true;
            }
            return false;
        }

        /// On the UI under the menus: the rack's hover halo and name, and the light bar's glow (no bloom in the built-in pipeline).
        void DrawDeskRackGlow()
        {
            float a = 1f - DeskZoom;
            if (a <= 0.01f || deskRackRim == null)
                return;
            // the light bar: a tall soft halo along it
            var b0 = DeskToCanvas(DeskBarAt + new D3(0f, 0.1f, 0f));
            var b1 = DeskToCanvas(DeskBarAt + new D3(0f, 0.1f + BarH, 0f));
            float bh = Mathf.Abs(b0.y - b1.y);
            if (bh > 1f && !deskCreamOn)
            {
                float cy = (b0.y + b1.y) / 2f;
                Ui.RadialGlow(new Rect(b0.x - bh * 0.45f, cy - bh * 0.85f, bh * 0.9f, bh * 1.7f), BarCyan.WithAlpha(0.34f * a));
                Ui.RadialGlow(new Rect(b0.x - bh * 0.12f, cy - bh * 0.62f, bh * 0.24f, bh * 1.24f), BarCyan.WithAlpha(0.4f * a));
            }
            // the rack, hovered: a glow round it and its name under it
            float k = deskRackGlowK * a * (1f - deskRackOpenK);
            if (k > 0.01f)
            {
                var c = DeskToCanvas(DeskRackAt + new D3(0f, 0.36f, 0f));
                var e = DeskToCanvas(DeskRackAt + new D3(RackHx, 0.36f, 0f));
                float rw = Mathf.Abs(e.x - c.x) * 2.6f;
                Ui.RadialGlow(new Rect(c.x - rw, c.y - rw * 0.9f, rw * 2f, rw * 1.8f), BarCyan.WithAlpha(0.3f * k));
                var foot = DeskToCanvas(DeskRackAt + new D3(0f, 0f, -RackHz));
                Ui.Label(new Rect(foot.x - 120f, foot.y + 6f, 240f, 18f), "DISK RACK  ·  CLICK TO CHOOSE", 11, BarCyan.WithAlpha(k), TextAnchor.MiddleCenter, true);
            }
        }

        /// The carousel's arrows: glowing chevrons floating either side of the middle disk, bobbing outward; click to turn it.
        void DrawDeskFloatArrows(bool live)
        {
            if (CarCount < 2)
                return;
            float t = Time.unscaledTime, bob = fxReduced || !fxOn ? 0f : Mathf.Sin(t * 2.6f) * 4f;
            var mid = DeskCarRect(0f, out _);
            float cy = mid.center.y;
            for (int s = -1; s <= 1; s += 2)
            {
                float cx = W / 2f + s * (mid.width / 2f + 56f) + s * bob;
                var hit = new Rect(cx - 30f, cy - 46f, 60f, 92f);
                bool over = live && hit.Contains(Event.current.mousePosition);
                float g = over ? 1f : 0.65f;
                if (Event.current.type == EventType.Repaint)
                {
                    Ui.RadialGlow(new Rect(cx - 40f, cy - 50f, 80f, 100f), BarCyan.WithAlpha(0.22f * g));
                    if (BeginUiGl())
                    {
                        UiModelAt(V2.Zero, 1f);
                        float w = 14f, h = 24f;
                        var tip = new V2(cx + s * w / 2f, cy);
                        var top = new V2(cx - s * w / 2f, cy - h);
                        var bot = new V2(cx - s * w / 2f, cy + h);
                        var halo = BarCyan.ToRgba(0.25f * g);
                        Line(top, tip, 10f, halo);
                        Line(tip, bot, 10f, halo);
                        var core = Color.Lerp(BarCyan, Color.white, 0.5f * g).ToRgba(g);
                        Line(top, tip, 3.5f, core);
                        Line(tip, bot, 3.5f, core);
                        EndUiGl();
                    }
                }
                if (live && Ui.HitArea(hit))
                    CarStep(s);
            }
        }

        /// The rack's faces on the disk atlas (from DrawDeskTextures, with the atlas as the render target).
        void DrawDeskRackFaces()
        {
            foreach (var slot in deskRackSlots)
                if (slot.on && slot.profile >= 0)
                    DrawCarDisk(slot.cell, slot.profile);
        }

        /// The rack faces' texture and their cells' texture points (from EnsureDeskTextures when the atlas is made or resized).
        void DeskRackTextures(bool newRt, int w, int h)
        {
            foreach (var slot in deskRackSlots)
            {
                if (newRt)
                    slot.faceMat.mainTexture = deskDiskRt;
                slot.face.uv = CellUv(slot.cell, w, h);
            }
        }
    }
}
