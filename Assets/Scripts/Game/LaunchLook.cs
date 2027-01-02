using UnityEngine;

namespace Arena
{
    /// How an enemy thrown in the air looks (Core/Launch.cs has the rule), whichever weapon threw it: the body rises off its shadow (LiftOf: drawn
    /// further up the screen from above, really lifted in the 3D view, PvAloft), limp till it lands, a gold double chevron over it
    /// (DrawAirMark) while hits on it count for more, and dust as it leaves the floor and as it comes down (LaunchSeen).
    public partial class ArenaApp
    {
        /// How high (px) an enemy is off the floor: thrown up, on a Greatsword's blade (GreatswordMoves.cs) or a Lance's point (LanceFxLook.cs), under an Implosion's moons or its Dead Weight (ImplosionLook.cs, DeadWeightLook.cs), swung by the Leech Tendrils (LeechMoves.cs), strung up by Exsanguinate (ExsanguinateLook.cs), in a Lamprey's mouth (VeinMoves.cs), thrown off a Blood Wall (BloodWallLook.cs) or by the Blood Widow (BloodWidowLook.cs), on top of a low wall (LowWalls.cs), or hovering out of a squad's hatch (FloorShaftLook.cs).
        float LiftOf(Enemy e) => hopOn == e ? hopUp : DwHangs(e, out float hung) ? hung : LtHolds(e, out float swung) ? swung : ExsHolds(e, out float strung) ? strung : VtHolds(e, out float drunk) ? drunk : SgGrips(e) ? SgLift(e) : Mathf.Max(Mathf.Max(Game.AirHeight(e), LnLift(e)), Mathf.Max(Mathf.Max(Mathf.Max(OaLift(e), SgLift(e)), Mathf.Max(GfLift(e), BfLift(e))), Mathf.Max(ImLift(e), Mathf.Max(Mathf.Max(BwLift(e), RwLift(e)), game.LowWallLift(e)))));

        static readonly Rgba AirGold = CrtStyle.Gold.ToRgba(1f);
        const float AirLimp = 0.22f;  // how much of a body's stiffness (Bodies.cs Flinch) it keeps in the air

        /// Two gold chevrons pointing up over its head, above its health bar, one after the other, standing on `at`. How tall they are.
        float DrawAirMark(V2 at, float r, float t)
        {
            float w = Mathf.Clamp(r * 0.5f, 7f, 12f);
            for (int k = 0; k < 2; k++)
            {
                float beat = 0.55f + 0.45f * Mathf.Sin(t * 14f - k * 1.6f);
                V2 tip = at - new V2(0f, w * (0.2f + 0.8f * k));
                var ink = new Rgba(0.1f, 0.07f, 0.02f, 0.6f);
                var gold = AirGold.WithAlpha(0.45f + 0.55f * beat);
                for (int side = -1; side <= 1; side += 2)
                    Line(tip + new V2(side * w, w * 0.75f), tip, 5f, ink);
                for (int side = -1; side <= 1; side += 2)
                    Line(tip + new V2(side * w, w * 0.75f), tip, 2.8f, gold);
            }
            return w * 1.9f;
        }

        /// SeeEnemy, each frame: dust in a ring as it leaves the floor, and more as it lands.
        void LaunchSeen(Enemy e, EnemySeen s, bool fresh)
        {
            bool up = Game.Airborne(e);
            if (up == s.Up)
                return;
            s.Up = up;
            if (fresh || FxCalm)
                return;
            int n = up ? 7 : 10;
            float speed = up ? 70f : 120f;
            for (int i = 0; i < n; i++)
            {
                V2 way = V2.FromAngle((i + Rnd(-0.3f, 0.3f)) * MathX.Tau / n);
                AddPart(new Part { Kind = PDust, Pos = e.Disp + way * (e.Radius * 0.7f), Vel = way * (speed * Rnd(0.7f, 1f)), Life = 0.4f * Rnd(0.8f, 1.1f),
                    Max = 0.4f, Size = (up ? 6f : 8f) * Rnd(0.75f, 1.15f), Col = DustColor });
            }
        }
    }
}
