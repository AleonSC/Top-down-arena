using UnityEngine;

namespace Arena
{
    /// Thrown things that fly as the model the hand held, in the 3D view (WeaponBlender.cs has the models). A shot is drawn as a relief of its
    /// flat look (ReliefShots.cs), which turns a star or a charm into a block, so a look that has a model swaps it in where it would draw the body:
    ///   trails (still raised) .. if (ShotFlies(part)) { glows (now on the floor); ShotPart(part, b, at, ...); return; } .. the flat body
    /// The top-down view, and a shot with no model, draw the flat body as before. What nobody holds is in WeaponsThrown.bytes (ThrownFile;
    /// Tools/Blender/weapon_thrown.py): the earth spear, the grenade, the senbon, the caltrop, the crane and the Rioter's bottle.
    public partial class ArenaApp
    {
        const string ThrownFile = "WeaponsThrown";

        float shotZ;     // how high the shot flies, px, and how far down the arena from where its look draws it that is (a lobbed one: PvShotUp)
        V2 shotUp;

        /// Whether shot `b`, being drawn, flies as `part` (from `file`, or its owner's class's). If so the relief is over: what the look draws
        /// next lies on the floor, till ShotPart.
        bool ShotFlies(string part, Bullet b, string file = null)
        {
            if (!rlOn || !rlShot || !WpReady || WpFind(part, game.Players.TryGetValue(b.Owner, out var p) ? p.Kit : Kit.Knight, file) == null)
                return false;
            shotZ = rlZ0;
            shotUp = rlShift;
            PvFloor();
            return true;
        }

        /// The shot's model (or one part of it), after ShotFlies: its origin at `at`, pointing along `ang`, `px` world px a unit, outlined in `edge`
        /// (its owner's colour), `drop` px lower.
        void ShotPart(string part, Bullet b, V2 at, float ang, float px, float spin = 0f, float roll = 0f, float slope = 0f, string more = null, Rgba? moreHot = null, float drop = 0f, Rgba? edge = null)
        {
            if (edge == null)
                edge = game.Players.TryGetValue(b.Owner, out var p) ? MsHeroEdge(p.Def.Color) : Defs.BulletColor(b.Kind);
            WpLoose(part, at + shotUp, ang, shotZ - drop, 1f, px, roll, slope, more, spin, edge, moreHot);
        }

        /// ShotPart for something round, rolled `turn` rad forward along `ang`.
        void ShotRolling(string part, Bullet b, V2 at, float ang, float px, float turn, string more = null, Rgba? moreHot = null, Rgba? edge = null)
        {
            float c = Mathf.Cos(turn), s = Mathf.Sin(turn);
            bool over = c < 0f;  // (past upright: the same way round, seen from the other end)
            ShotPart(part, b, at, ang, px, over ? Mathf.PI : 0f, over ? Mathf.PI : 0f, -s / Mathf.Max(0.02f, Mathf.Abs(c)), more, moreHot, 0f, edge);
        }
    }
}
