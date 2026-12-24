using UnityEngine;

namespace Arena
{
    /// The other nine bosses made in Blender (Docs/BlenderModels.md; Tools/Blender/), in the 3D view: models to look at, standing as they
    /// were modelled, without the poses of the figures built in code (their wind-ups show there). So it is off until each has its poses:
    /// F1, World: Blender bosses.
    public partial class ArenaApp
    {
        static bool bossBlenderRead, bossBlender;

        internal static bool BossBlender
        {
            get
            {
                if (!bossBlenderRead)
                {
                    bossBlenderRead = true;
                    bossBlender = PlayerPrefs.GetInt("boss_blender", 0) != 0;
                }
                return bossBlender;
            }
            set
            {
                bossBlenderRead = true;
                bossBlender = value;
                PlayerPrefs.SetInt("boss_blender", value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        internal static float BossTurn = float.NaN;  // (previews: their facing, whatever the figure's own)
        internal static int BossLevel = -1;          // (previews: their fineness, whatever their size)

        /// The boss's model in place of its figure, all its groups as modelled; false: none, or switched off. `facing`: it was modelled as
        /// you see it (x toward you, z up the screen), `lift` its middle's height.
        bool BmStand(string name, float lift = 0f, bool facing = false)
        {
            var m = BossBlender ? BmModel.Get(name) : null;
            if (m == null)
                return false;
            if (!float.IsNaN(BossTurn) && !facing)
            {
                float hand = mDir.X * mSide.Y - mDir.Y * mSide.X;
                mDir = V2.FromAngle(Mathf.PI / 2f + BossTurn);
                mSide = new V2(-mDir.Y, mDir.X) * hand;
            }
            int lv = BossLevel >= 0 ? BossLevel : BmLevel;
            Vector3 at = V3(0f, 0f, lift), up = Vector3.forward, to = Vector3.right;
            if (facing)
                MsScreen(at, out _, out up, out to);
            foreach (string g in m.Groups)
            {
                BmPlace(at, to, up);
                BmDraw(m.Part(g, lv));
            }
            return true;
        }
    }
}
