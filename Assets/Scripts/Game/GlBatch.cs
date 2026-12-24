using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Arena
{
    /// Every GL triangle the game draws goes through here (`Gl.Use`, `Gl.Begin`, `Gl.Color`, `Gl.Vertex`, `Gl.End`, the same
    /// shape as Unity's GL). Batched (the default), a Begin..End's vertices are collected in arrays and drawn at End as one mesh
    /// (`Graphics.DrawMeshNow`, under the same GL matrices and material), instead of two native calls a vertex in GL immediate
    /// mode: a busy wave is 100k+ vertices a frame. Each End in a frame gets a mesh of its own from a pool, so a mesh is never
    /// changed after it was drawn that frame. Not batched (PlayerPrefs `gl_batch` 0, or after a mesh draw fails once), it's plain
    /// GL immediate mode, as before. The preview tools (Tools/Preview, RenderCheck) draw unbatched: they call DrawWorld without
    /// OnPostRender's Begin..End, so the batch still open at its end would never be drawn.
    public static class Gl
    {
        /// Draw through meshes (false: GL immediate mode). Read at each Begin.
        public static bool Batched = true;

        /// Set while drawing GL inside OnGUI (WorldRenderer's BeginUiGl..EndUiGl): GL immediate mode there, as a mesh drawn
        /// with DrawMeshNow during an IMGUI repaint doesn't show in Unity (the LED colour ring, the menu cursor). Small draws.
        public static bool InGui;

        static Material pass;
        static bool segBatched;
        static UnityEngine.Color cur = UnityEngine.Color.white;
        static Vector3[] verts = new Vector3[1 << 15];
        static UnityEngine.Color[] cols = new UnityEngine.Color[1 << 15];
        static int[] seq = new int[0];
        static int n;
        static readonly MeshPool meshes = new MeshPool();

        /// Meshes for one frame: each asked for once, so none is changed after it was drawn that frame.
        public sealed class MeshPool
        {
            readonly List<Mesh> all = new List<Mesh>();
            int used, frame = -1;

            public Mesh Next()
            {
                if (Time.frameCount != frame)
                {
                    frame = Time.frameCount;
                    used = 0;
                }
                if (used == all.Count)
                    all.Add(NewMesh());
                return all[used++];
            }
        }

        public static Mesh NewMesh()
        {
            var made = new Mesh { indexFormat = IndexFormat.UInt32, hideFlags = HideFlags.HideAndDontSave };
            made.MarkDynamic();
            return made;
        }

        /// The first `count` corners as `mesh`'s triangles (`more`: four more numbers a corner, for a shader).
        public static void Fill(Mesh mesh, Vector3[] v, UnityEngine.Color[] c, int count, Vector4[] more = null)
        {
            if (seq.Length < count)
            {
                seq = new int[Math.Max(count, seq.Length * 2)];
                for (int i = 0; i < seq.Length; i++)
                    seq[i] = i;
            }
            mesh.Clear();
            mesh.SetVertices(v, 0, count);
            mesh.SetColors(c, 0, count);
            if (more != null)
                mesh.SetUVs(0, more, 0, count);
            mesh.SetIndices(seq, 0, count, MeshTopology.Triangles, 0, false);
        }

        /// The material for what's drawn next (in place of `material.SetPass(0)`): set now, and again at End when batched.
        public static void Use(Material m)
        {
            pass = m;
            if (m != null)
                m.SetPass(0);
        }

        public static void Begin()
        {
            segBatched = Batched && !InGui;
            n = 0;
            if (!segBatched)
                GL.Begin(GL.TRIANGLES);
        }

        /// While set, every colour drawn becomes this one, solid (faint glows and haze are left out): the lobby's blacked-out
        /// silhouettes of bosses you haven't met (ModeTabKit.cs).
        public static UnityEngine.Color? Silhouette;

        public static void Color(UnityEngine.Color c)
        {
            if (Silhouette is UnityEngine.Color sc)
                c = new UnityEngine.Color(sc.r, sc.g, sc.b, Mathf.Clamp01((c.a - 0.12f) / 0.1f) * sc.a);
            if (!segBatched)
            {
                GL.Color(c);
                return;
            }
            cur = c;
        }

        public static void Vertex(Vector3 v)
        {
            if (!segBatched)
            {
                GL.Vertex(v);
                return;
            }
            if (n == verts.Length)
            {
                Array.Resize(ref verts, n * 2);
                Array.Resize(ref cols, n * 2);
            }
            verts[n] = v;
            cols[n] = cur;
            n++;
        }

        /// For many triangles at once: room for `count` vertices, to be written into Verts and Cols from the place returned; then Take.
        public static int Room(int count)
        {
            if (n + count > verts.Length)
            {
                Array.Resize(ref verts, (n + count) * 2);
                Array.Resize(ref cols, (n + count) * 2);
            }
            return n;
        }

        public static Vector3[] Verts => verts;
        public static UnityEngine.Color[] Cols => cols;

        /// Draws the `count` vertices written since Room.
        public static void Take(int count)
        {
            if (segBatched && Silhouette == null)
            {
                n += count;
                return;
            }
            int from = n;  // (one by one: the colour changed, or GL immediate mode)
            for (int i = from; i < from + count; i++)
            {
                Color(cols[i]);
                Vertex(verts[i]);
            }
        }

        public static void End()
        {
            if (!segBatched)
            {
                GL.End();
                return;
            }
            int count = n - n % 3;  // (whole triangles only, as GL draws them)
            n = 0;
            if (count == 0)
                return;
            try
            {
                Draw(count);
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                Batched = false;  // GL immediate mode from now on (this batch is lost: one frame)
            }
        }

        static void Draw(int count)
        {
            var mesh = meshes.Next();
            Fill(mesh, verts, cols, count);
            if (pass != null)
                pass.SetPass(0);
            Graphics.DrawMeshNow(mesh, Matrix4x4.identity);
        }
    }
}
