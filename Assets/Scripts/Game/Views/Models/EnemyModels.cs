using UnityEngine;

namespace Arena
{
    /// The basic faction's enemies as real models in the camera views (Docs/Views.md, 3D audit Dec 12): the Grunt, Sniper,
    /// Spinner, Mortar, Shielder, Brute and Lunger (flat polygons from above; the melee ones spiked), in place of the stood-up
    /// polygon card (from DrawEnemy, WorldEnemies.cs). Their details (the Brute's face, the Shielder's shield, the Mortar's
    /// barrel, the job marker) lie on the model's top (`pvEnemyLid`). Top-down is never touched.
    /// Styles for the owner's pick (`pvEnemyStyle`; preview ENEMYSTYLE=<n> ENEMYROW=1): 0 the card (off), 1 Prism (the shape
    /// raised as a solid block), 2 Gem (a floating crystal: the shape at its waist), 3 Sentry (a column with the shape as a
    /// spinning head over it).
    public partial class ArenaApp
    {
        int pvEnemyStyle = 1;  // (0 card, 1 Prism, 2 Gem, 3 Sentry: Docs/Views.md)
        bool pvEnemyLid;  // the enemy's details lie on its model's top (until PvFloor): not a prop (no HUD fade, no hole)

        /// Whether `e` is drawn as a model in this view (a basic-faction polygon enemy in a camera view).
        bool PvEnemyHasModel(Enemy e)
        {
            if (!pvProject || pvEnemyStyle == 0 || pvMode != 1)
                return false;
            switch (e.Type)
            {
                case EnemyType.Grunt: case EnemyType.Sniper: case EnemyType.Spinner: case EnemyType.Mortar:
                case EnemyType.Shielder: case EnemyType.Brute: case EnemyType.Lunger:
                    return true;
            }
            return false;
        }

        /// The model in place of the polygon card (false: draw the card). Its details, drawn next, lie on its top.
        bool PvEnemyModel(Enemy e, V2 pos, float r, Rgba col, float rot, float t)
        {
            if (!PvEnemyHasModel(e) || !PvModelBegin(pos))
                return false;
            mO = pos; mDir = V2.FromAngle(rot); mSide = new V2(-mDir.Y, mDir.X); mU = 1f;
            mAlpha = 1f; mWhite = 0f; mTintA = 0f;
            M3Begin();
            int n = Mathf.Max(3, e.Def.Sides);
            Rgba dark = col.Mix(new Rgba(0.05f, 0.05f, 0.08f, col.A), 0.55f), light = col.Mix(new Rgba(1f, 1f, 1f, col.A), 0.25f);
            float top;
            switch (pvEnemyStyle)
            {
                case 2:  // Gem: a crystal hovering at chest height, bobbing, the shape round its waist
                {
                    float mid = r * 1.35f + 2.5f * Mathf.Sin(t * 2.2f + e.Id), up = r * 1.05f, down = r * 0.9f;
                    M3Cyl(0f, 0f, mid, r, r * 0.35f, up * 0.6f, n, col);
                    M3Cyl(0f, 0f, mid + up * 0.6f, r * 0.35f, 0f, up * 0.4f, n, light);
                    M3Cyl(0f, 0f, mid - down, 0f, r, down, n, dark);
                    if (e.Def.Melee)
                        EnemySpikes(n, r, mid, dark);
                    top = mid + up * 0.6f;
                    break;
                }
                case 3:  // Sentry: a dark column, the shape as a head spinning over it
                {
                    float colH = r * 0.95f, headZ = colH + r * 0.22f, headH = r * 0.62f;
                    M3Cyl(0f, 0f, 0f, r * 0.55f, r * 0.42f, colH * 0.25f, n, dark);
                    M3Cyl(0f, 0f, colH * 0.25f, r * 0.3f, r * 0.26f, colH * 0.75f, Mathf.Min(n, 8), dark);
                    M3Cyl(0f, 0f, headZ, r * 0.8f, r, headH * 0.55f, n, col);
                    M3Cyl(0f, 0f, headZ + headH * 0.55f, r, r * 0.75f, headH * 0.45f, n, light);
                    if (e.Def.Melee)
                        EnemySpikes(n, r, headZ + headH * 0.4f, dark);
                    top = headZ + headH;
                    break;
                }
                default:  // Prism: the shape raised as a solid block on a dark plinth
                {
                    float h = r * 1.5f;
                    M3Cyl(0f, 0f, 0f, r * 1.04f, r, h * 0.16f, n, dark);
                    M3Cyl(0f, 0f, h * 0.16f, r, r * 0.86f, h * 0.84f, n, col);
                    if (e.Def.Melee)
                        EnemySpikes(n, r * 0.95f, h * 0.55f, dark);
                    top = h;
                    break;
                }
            }
            M3Flush();
            PvModelEnd();
            pvMode = 3;  // (what's drawn next, its details, lies on its top)
            pvLift = top + 0.3f;
            pvTopShift = V2.Zero;
            pvEnemyLid = true;
            return true;
        }

        /// A melee enemy's spikes: a short cone out of each corner of its shape, at height z.
        void EnemySpikes(int n, float r, float z, Rgba col)
        {
            int k = Mathf.Min(n, 8);
            for (int i = 0; i < k; i++)
            {
                float a = MathX.Tau * i / k;
                var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                M3Tube(d * (r * 0.8f) + new Vector3(0f, 0f, z), d * (r * 1.45f) + new Vector3(0f, 0f, z), r * 0.2f, 0f, 5, col);
            }
        }
    }
}
