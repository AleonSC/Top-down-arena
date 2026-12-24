using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The cream 3D desk (owner, Dec 24: "do cream"; Docs/DeskMenu3D.md): the computer, its keyboard and mouse, the desk and the server
    /// room as Blender made and lit them (Tools/Blender/Desk), in place of the boxes built in code. The camera of Who's playing? hardly
    /// moves, so each part keeps the picture Blender took of it from there, laid back onto its real shape (Shaders/Desk.shader): the lamps'
    /// light and the LEDs' apart, so the phone's picker still colours the LEDs. Read once from Resources/Desk/CreamDesk.bytes (pack.py).
    /// What lives stays the game's own, at the same places: the glass, the disks, the phone's screen, the clicks, the zoom. The keys move
    /// and brighten here (TickDeskCream), the servers' lights blink; the mouse is DeskMouse.cs. F1, World: Cream 3D desk switches back to the
    /// old one, which also shows if the file or the shader isn't there.
    public partial class ArenaApp
    {
        static bool deskCreamRead, deskCream;

        internal static bool DeskCream
        {
            get
            {
                if (!deskCreamRead)
                {
                    deskCreamRead = true;
                    deskCream = PlayerPrefs.GetInt("desk_cream", 1) != 0;
                }
                return deskCream;
            }
            set
            {
                deskCreamRead = true;
                deskCream = value;
                PlayerPrefs.SetInt("desk_cream", value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        GameObject deskPlainRoot, deskCreamRoot;  // the desk built in code, and this one: one of them shows
        GameObject deskBuildRoot;                 // where the parts being built go
        bool deskCreamTried, deskCreamOn;
        readonly Dictionary<string, Material> creamParts = new Dictionary<string, Material>();
        Material creamServers, creamRead, creamReady, creamRim, creamBar;
        Color deskPlainLamp;

        class CreamPicture { public Texture2D lamp, led; public Vector4 window; }

        /// Shows the desk that's picked (each frame the scene is up): the cream one is read the first time it's wanted.
        void PickDeskLook()
        {
            bool want = DeskCream;
            if (want && !deskCreamTried)
            {
                deskCreamTried = true;
                deskPlainLamp = deskKeyLight.color;
                BuildDeskCream();
            }
            want = want && deskCreamRoot != null;
            if (want == deskCreamOn)
                return;
            deskCreamOn = want;
            deskPlainRoot.SetActive(!want);
            if (deskCreamRoot != null)
                deskCreamRoot.SetActive(want);
            deskKeyLight.color = want ? new Color(1f, 0.87f, 0.7f) : deskPlainLamp;  // (what's left for it to light: the disks' sides)
        }

        void BuildDeskCream()
        {
            var file = Resources.Load<TextAsset>("Desk/CreamDesk");
            var shader = Resources.Load<Shader>("Shaders/Desk");
            var lights = Resources.Load<Shader>("Shaders/DeskLights");
            if (file == null || shader == null || !shader.isSupported || lights == null || !lights.isSupported)
                return;
            deskCreamRoot = new GameObject("Cream desk") { layer = DeskLayer };
            deskCreamRoot.transform.SetParent(deskRoot.transform, false);
            // the camera Blender's pictures were taken from: this one, at rest
            var eye = DeskLook + DeskDir * (4f / Mathf.Tan(DeskFov * 0.5f * Mathf.Deg2Rad));
            var f = DeskDir * -1f;
            var r = D3.Cross(new D3(0f, 1f, 0f), f).Norm;
            Shader.SetGlobalVector("_DeskEye", CreamVector(eye));
            Shader.SetGlobalVector("_DeskRight", CreamVector(r));
            Shader.SetGlobalVector("_DeskUp", CreamVector(D3.Cross(f, r)));
            Shader.SetGlobalVector("_DeskFwd", CreamVector(f));

            var b = new System.IO.BinaryReader(new System.IO.MemoryStream(file.bytes));
            b.ReadBytes(4);  // ("DSK1")
            var pictures = new Dictionary<string, CreamPicture>();
            for (int n = b.ReadInt32(); n > 0; n--)
            {
                string name = CreamName(b);
                float x0 = b.ReadSingle(), x1 = b.ReadSingle(), y0 = b.ReadSingle(), y1 = b.ReadSingle();
                pictures[name] = new CreamPicture
                {
                    window = new Vector4(x0, y0, 1f / (x1 - x0), 1f / (y1 - y0)),
                    lamp = CreamTexture(b.ReadBytes(b.ReadInt32())),
                    led = CreamTexture(b.ReadBytes(b.ReadInt32())),
                };
            }
            creamParts.Clear();
            for (int n = b.ReadInt32(); n > 0; n--)
            {
                string name = CreamName(b), picture = CreamName(b);
                var v = new Vector3[b.ReadInt32()];
                var share = new Vector2[v.Length];
                for (int i = 0; i < v.Length; i++)
                {
                    v[i] = new Vector3(b.ReadInt16() / 2000f, b.ReadInt16() / 2000f, b.ReadInt16() / 2000f);
                    share[i] = new Vector2(b.ReadInt16() / 32767f, 0f);
                }
                var t = new int[b.ReadInt32()];
                for (int i = 0; i < t.Length; i++)
                    t[i] = b.ReadUInt16();
                var mesh = new Mesh { vertices = v, uv = share, triangles = t };
                mesh.RecalculateBounds();
                var p = pictures[picture];
                var m = new Material(shader);
                m.SetTexture("_LampTex", p.lamp);
                m.SetTexture("_LedTex", p.led);
                m.SetVector("_Window", p.window);
                m.SetVector("_Move", new Vector4(0f, 0f, 0f, 0f));
                m.SetVector("_Gain", new Vector4(1f, 1f, 1f, name == "shade" ? 1f : 0f));
                if (name == "shade")
                    CreamBlend(m, 0, 3, 2450);   // the mouse's shadow, multiplied onto the mat (Zero, SrcColor)
                else if (name == "panes" || name == "front")
                    CreamBlend(m, 1, 10, name == "panes" ? 2990 : 3000);  // the disk rack's clear sides, over its disks (One, OneMinusSrcAlpha)
                else if (name == "glass")
                {
                    CreamBlend(m, 1, 1, 3000);   // what the monitor's glass reflects, added to its picture
                    m.SetVector("_Move", new Vector4(0f, 0f, -0.015f, 0f));  // (a hair in front of the glass itself)
                }
                creamParts[name] = m;
                DeskPart("Cream " + name, mesh, m, deskCreamRoot);
            }
            // the servers' lights: each its own blink
            int count = b.ReadInt32();
            var spots = new CreamSpots(count, CreamGlow);
            for (int i = 0; i < count; i++)
            {
                var at = new D3(b.ReadSingle(), b.ReadSingle(), b.ReadSingle());
                float hw = b.ReadSingle(), hh = b.ReadSingle(), dark = b.ReadSingle(), kind = b.ReadSingle();
                var c = kind == 1f ? LampGreen : DriveAmber;
                spots.Add(at, hw, hh, kind == 0f ? new Color(0f, 0f, 0f, 0f) : new Color(c.r * dark, c.g * dark, c.b * dark, 1f), 0.7f + Hash(i * 7) * 4f, Hash(i * 3 + 1) * 6.28f);
            }
            creamServers = new Material(lights);
            creamServers.SetVector("_Glow", new Vector4(CreamGlow, 1f, 0f, 0f));
            DeskPart("Cream servers' lights", spots.Patches(), creamServers, deskCreamRoot);
            // the light bar's glow (its tube is in the pictures), the drive's read and ready lights, the rack's rim when it's pointed at
            creamBar = CreamLamp(lights, DeskBarAt + new D3(0f, 0.1f + BarH / 2f, 0f), 0.022f, BarH / 2f, new Color(0f, 0f, 0f, 0f), 7f, 0f);
            creamRead = CreamLamp(lights, new D3(-0.7f, 0.27f, DeskDriveFront - 0.01f), 0.013f, 0.013f, DriveAmber);
            creamReady = CreamLamp(lights, new D3(-0.63f, 0.27f, DeskDriveFront - 0.01f), 0.013f, 0.013f, LampGreen);
            creamRim = CreamLamp(lights, new D3(DeskRackAt.x, 0.2f, DeskRackAt.z - 0.49f), 0.325f, 0.005f, new Color(0f, 0f, 0f, 0f));
        }

        static Vector4 CreamVector(D3 v) => new Vector4(v.x, v.y, v.z, 0f);
        static string CreamName(System.IO.BinaryReader b) => System.Text.Encoding.ASCII.GetString(b.ReadBytes(b.ReadByte()));

        static Texture2D CreamTexture(byte[] file)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, true, true);
            t.LoadImage(file, true);  // (its size comes from the file; the image conversion module, Packages/manifest.json)
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = 4;
            return t;
        }

        static void CreamBlend(Material m, int own, int behind, int queue)
        {
            m.SetFloat("_Src", own);
            m.SetFloat("_Dst", behind);
            m.SetFloat("_Write", 0f);
            m.renderQueue = queue;
        }

        const float CreamGlow = 34f;  // how fast a little light's glow falls off

        Material CreamLamp(Shader s, D3 at, float hw, float hh, Color c, float glow = CreamGlow, float core = 1f)
        {
            var one = new CreamSpots(1, glow);
            one.Add(at, hw, hh, c, 0f, 1f);
            var m = new Material(s);
            m.SetVector("_Gain", new Vector4(0f, 0f, 0f, 0f));
            m.SetVector("_Glow", new Vector4(glow, core, 0f, 0f));
            DeskPart("Cream light", one.Patches(), m, deskCreamRoot);
            return m;
        }

        /// Little lights in one mesh (Shaders/DeskLights.shader): each a patch facing the front, as wide as its glow.
        class CreamSpots
        {
            readonly float wide;
            readonly Vector3[] v;
            readonly Vector2[] off, bar, beat;
            readonly Color[] c;
            readonly int[] t;
            int n;

            public CreamSpots(int count, float glow)
            {
                wide = 4f / glow;  // (where the glow ends)
                v = new Vector3[count * 4]; c = new Color[count * 4]; t = new int[count * 6];
                off = new Vector2[count * 4]; bar = new Vector2[count * 4]; beat = new Vector2[count * 4];
            }

            public void Add(D3 at, float hw, float hh, Color color, float rate, float from)
            {
                int k = n * 4;
                for (int i = 0; i < 4; i++)
                {
                    float x = (i == 1 || i == 2 ? 1f : -1f) * (hw + wide), y = (i >= 2 ? 1f : -1f) * (hh + wide);
                    v[k + i] = new Vector3(at.x + x, at.y + y, at.z);
                    off[k + i] = new Vector2(x, y);
                    bar[k + i] = new Vector2(hw, hh);
                    beat[k + i] = new Vector2(rate, from);
                    c[k + i] = color;
                }
                int j = n * 6;
                t[j] = k; t[j + 1] = k + 2; t[j + 2] = k + 1; t[j + 3] = k; t[j + 4] = k + 3; t[j + 5] = k + 2;
                n++;
            }

            public Mesh Patches()
            {
                var m = new Mesh { vertices = v, colors = c, uv = off, uv2 = bar, uv3 = beat, triangles = t };
                m.RecalculateBounds();
                return m;
            }
        }

        /// Every frame: the LEDs' colour, the keys pressed and pointed at, the lights.
        void TickDeskCream()
        {
            if (!deskCreamOn)
                return;
            var led = DeskLed(0.8f);
            Shader.SetGlobalVector("_DeskLed", new Vector4(Mathf.Pow(led.r, 2.2f), Mathf.Pow(led.g, 2.2f), Mathf.Pow(led.b, 2.2f), 1f));
            float t = Time.unscaledTime, beat = fxReduced ? 0f : 0.5f + 0.5f * Mathf.Sin(t * 4f);
            foreach (var k in deskKeys)
            {
                if (k.cream == null && !creamParts.TryGetValue("key" + k.row + "_" + Mathf.RoundToInt(k.col * 4f), out k.cream))
                    continue;
                float lamp = 1f + 0.4f * k.hover + 0.15f * k.press, glow = 1f + 1.4f * k.hover + 2f * k.press;
                if (k.code == KeyCode.Return && whoOpen)
                {
                    lamp += 0.16f * beat;   // the key that puts the disk in, breathing
                    glow += 1.6f * beat;
                }
                if (k.code == KeyCode.Delete && whoOpen)
                    lamp *= 0.6f;           // (dark until the menu is up)
                k.cream.SetVector("_Move", new Vector4(0f, -DeskKeyDown(k), 0f, 0f));
                k.cream.SetVector("_Gain", new Vector4(lamp, glow, 1f, 0f));
            }
            float stay = 1f - DeskZoom;
            if (creamParts.TryGetValue("glass", out var glass))
                glass.SetVector("_Gain", new Vector4(1f, 1f, stay * stay, 0f));  // gone as the zoom ends on the menu
            creamServers.SetVector("_Gain", new Vector4(1f, fxReduced ? 0f : t % 3600f, 0f, 0f));
            bool on = DeskReading && Mathf.FloorToInt(t * 8f) % 2 == 0;
            creamRead.SetVector("_Gain", new Vector4(on ? 1f : 0f, 0f, 0f, 0f));
            creamReady.SetVector("_Gain", new Vector4(DeskLoaded ? 1f : 0f, 0f, 0f, 0f));
            creamRim.SetVector("_Gain", new Vector4(deskRackGlowK, 0f, 0f, 0f));
            creamBar.SetVector("_Gain", new Vector4(1.4f, 0f, 0f, 0f));
            TickDeskMouse(Time.unscaledDeltaTime);
        }
    }
}
