using UnityEngine;

namespace Arena
{
    /// Bloom: what's bright in the fight (shots, blasts, neon edges) bleeds a soft glow over what's round it. The world is drawn into
    /// a picture of its own instead of the screen (`BloomBegin`), its bright parts are halved in size again and again and added back
    /// up (Assets/Resources/Shaders/Bloom.shader), and the two go on the screen together (`BloomEnd`); the HUD and menus come after,
    /// untouched. Settings > Visual effects > Bloom; as strong as the Glow setting says. Without the shader (the preview tools), or
    /// if any of it fails, the world is drawn straight on the screen as before.
    public partial class ArenaApp
    {
        const float BloomFrom = 0.55f;     // how bright a pixel is before it glows
        const float BloomStrength = 1.5f;  // at Glow "Full" (0.9 at Medium)
        const float BloomSmallest = 22.5f; // halve until about this many pixels high: the glow is as wide on every screen
        const int BloomMost = 8;
        static readonly float[] BloomShare = { 0.24f, 0.3f, 0.08f, 0.6f, 0.1f };  // each size's part of the glow, the smallest (widest glow) first; none for finer ones

        static readonly Color ScreenGround = new Color(0.02f, 0.02f, 0.03f);  // what the camera clears the screen to

        bool bloomOn = true, bloomBroken;
        Material bloomMat;
        RenderTexture bloomWorld, bloomScreen;  // the world's picture while it's drawn; where it goes
        readonly RenderTexture[] bloomSizes = new RenderTexture[BloomMost];

        bool BloomReady()
        {
            if (!bloomOn || !fxOn || bloomBroken)
                return false;
            if (bloomMat != null)
                return true;
            var shader = Resources.Load<Shader>("Shaders/Bloom");
            if (shader == null || !shader.isSupported)
            {
                bloomBroken = true;
                return false;
            }
            bloomMat = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            return true;
        }

        /// Before the world is drawn: into its own picture from here.
        void BloomBegin()
        {
            if (!BloomReady() || UnityEngine.Screen.width < 2 || UnityEngine.Screen.height < 2)  // (minimised: nothing to draw into)
                return;
            bloomScreen = RenderTexture.active;
            // (with a depth buffer: the 3D view's models hide their own far sides by it, GpuModels.cs)
            bloomWorld = RenderTexture.GetTemporary(UnityEngine.Screen.width, UnityEngine.Screen.height, 24, RenderTextureFormat.Default, RenderTextureReadWrite.Default, Mathf.Max(1, QualitySettings.antiAliasing));
            RenderTexture.active = bloomWorld;
            GL.Clear(false, true, ScreenGround);
        }

        /// After it: the picture and its glow onto the screen.
        void BloomEnd()
        {
            if (bloomWorld == null)
                return;
            var world = bloomWorld;
            bloomWorld = null;
            try
            {
                BloomJoin(world);
            }
            catch (System.Exception e)
            {
                bloomBroken = true;  // (this run draws without it)
                Debug.LogException(e);
                Graphics.Blit(world, bloomScreen);
            }
            finally
            {
                RenderTexture.active = bloomScreen;
                RenderTexture.ReleaseTemporary(world);
                for (int i = 0; i < BloomMost; i++)
                {
                    if (bloomSizes[i] != null)
                        RenderTexture.ReleaseTemporary(bloomSizes[i]);
                    bloomSizes[i] = null;
                }
            }
        }

        void BloomJoin(RenderTexture world)
        {
            var format = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf) ? RenderTextureFormat.ARGBHalf : RenderTextureFormat.Default;  // (finer steps: a wide faint glow doesn't band)
            int w = world.width, h = world.height, n = Mathf.Clamp(Mathf.RoundToInt(Mathf.Log(h / BloomSmallest, 2f)), 1, BloomMost);
            bool td = viewNow == ViewMode.ThreeD;  // (calmer there: Views/ThreeD/ThreeDLight.cs)
            bloomMat.SetFloat("_From", td ? TdBloomFrom : BloomFrom);
            for (int i = 0; i < n; i++)
            {
                w = Mathf.Max(1, w / 2);
                h = Mathf.Max(1, h / 2);
                bloomSizes[i] = BloomPicture(w, h, format);
                Graphics.Blit(i == 0 ? world : bloomSizes[i - 1], bloomSizes[i], bloomMat, i == 0 ? 0 : 1);
            }
            // Back up from the smallest: each size's share over the glow gathered so far
            RenderTexture glow = null;
            for (int i = n - 1; i >= 0; i--)
            {
                int k = n - 1 - i;
                var next = BloomPicture(bloomSizes[i].width, bloomSizes[i].height, format);
                bloomMat.SetTexture("_BloomTex", glow != null ? glow : (Texture)Texture2D.blackTexture);
                bloomMat.SetFloat("_Weight", k < BloomShare.Length ? BloomShare[k] : 0f);
                Graphics.Blit(bloomSizes[i], next, bloomMat, 2);
                if (glow != null)
                    RenderTexture.ReleaseTemporary(glow);
                glow = next;
            }
            bloomMat.SetTexture("_BloomTex", glow);
            bloomMat.SetFloat("_Amount", (td ? TdBloomStrength : BloomStrength) * GlowK);
            Graphics.Blit(world, bloomScreen, bloomMat, 3);
            RenderTexture.ReleaseTemporary(glow);
        }

        static RenderTexture BloomPicture(int w, int h, RenderTextureFormat format)
        {
            var p = RenderTexture.GetTemporary(w, h, 0, format, RenderTextureReadWrite.Default, 1);
            p.filterMode = FilterMode.Bilinear;
            p.wrapMode = TextureWrapMode.Clamp;
            return p;
        }
    }
}
