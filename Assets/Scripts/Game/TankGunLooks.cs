using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Tank Soldier's three guns with Visual effects on (Docs/Mockups/tank-gun-animations.html). Drawing only: rounds,
    /// damage and timing stay in Core/Weapons.cs. With the effects off nothing here runs and the old models and shots draw
    /// as before. The lobby's loadout preview runs the same Juice pass, so it shows all of this too.
    ///   Scattergun      a shock ring, sparks and smoke; your own shot kicks the view along your aim (easing
    ///                   back) over a light rumble; a 13 px recoil kick over 0.14 s, then a pump: the front hand slides back and
    ///                   forward (0.14 to 0.34 s) and a red shell drops out of the side. The flechette shots are ShotLooks.cs's. That is from
    ///                   above; the 3D view's Slamfire is Views/Models/ScatterMoves.cs.
    ///   Flak Cannon     sparks and smoke (no muzzle flash), your own shot panning the view, a 0.3 s breech recoil, the orange bands glowing hot and cooling over
    ///                   0.8 s. The shell is lifted off the ground on an arc with a shadow (it flies over enemies), and its
    ///                   airburst is a flash, an orange disc, two rings, shrapnel and smoke (the glow is Juice.cs's).
    ///   Riot Repeater   no muzzle flash, your own shots panning the view, harder for the Beanbag; its body, balls and bags in the 3D view are
    ///                   Views/Models/RiotMoves.cs. From above: a kick, a case out of the side, one magazine rib lighting up, and its balls glowing orbs with a tapered tracer.
    public partial class ArenaApp
    {
        internal class TankSeen { public float T = -99f; public bool Ejected = true; }

        const float ScatterKick = 0.14f, ScatterKickPx = 13f, ScatterShake = 0.15f, ScatterPushPx = 11f, ScatterPump = 0.2f, ScatterEject = 0.24f, FlakKick = 0.3f, FlakPushPx = 9f, FlakShake = 0.12f, FlakHeat = 0.8f, RiotKick = 0.16f, RiotPushPx = 6f, RiotShake = 0.07f, RiotBagPushPx = 14f, RiotBagShake = 0.22f, FlakLiftMax = 34f;

        static readonly Rgba FlakHotOrange = new Rgba(1f, 0.7f, 0.36f), FlakWhiteHot = new Rgba(1f, 0.95f, 0.77f), FlakGrey = new Rgba(0.54f, 0.57f, 0.61f),
            ShellRed = new Rgba(0.78f, 0.25f, 0.18f),
            ScatHot = new Rgba(1f, 0.78f, 0.4f);

        readonly Dictionary<int, TankSeen> tankSeen = new Dictionary<int, TankSeen>();

        void ClearTankGunLooks() => tankSeen.Clear();

        /// A Scattergun, Flak Cannon or Riot Repeater shot has just appeared at its muzzle (Juice's new-shots pass).
        void OnTankGunShot(Player owner, Bullet b)
        {
            TankSeen s;
            if (!tankSeen.TryGetValue(owner.Id, out s))
                tankSeen[owner.Id] = s = new TankSeen();
            if (juiceClock - s.T < 0.04f)
                return;  // one volley (a Scattergun's pellets all appear together)
            s.T = juiceClock;
            V2 dir = V2.FromAngle(owner.Aim), side = dir.Orthogonal(), at = ShotMuzzle(b);
            LookOf(owner.Weapon.Id)?.TankShot?.Invoke(this, owner, s, new GunShot { Dir = dir, Side = side, At = at, Kind = b.Kind });  // the weapon's own (WeaponLook.TankShot)
        }

        /// WeaponLook.TankShot of the Scattergun, the "Breacher" shot (artifact "Scattergun Impact Rework", without its muzzle
        /// flash and pellet streaks): a shock ring and a smoke ring, sparks and smoke; your own shot also pans the
        /// view along your aim, easing back, over a light rumble (TankGunPan) (the shell drops out after the pump).
        void ScattergunShot(Player owner, TankSeen s, GunShot g)
        {
            V2 dir = g.Dir, side = g.Side, at = g.At;
            s.Ejected = false;
            if (In3D)
            {
                ScFired(owner, new Vector3(at.X, at.Y, partZ > 1f ? partZ : 34f));  // (ScatterMoves.cs: its own light, sparks and smoke)
                return;
            }
            Ring(at, 64f, 0.2f, ScatHot);                                                                            // the shock ring
            AddPart(new Part { Kind = PRing, Pos = at + dir * 10f, Life = 0.45f, Max = 0.45f, Size = 30f, Col = SmokeCol });  // the smoke ring
            Sparks(at + dir * 8f, ScatHot, 8, 380f, 0.14f, 1.4f);
            for (int i = 0; i < 12; i++)
            {
                float life = Rnd(0.5f, 0.9f);
                AddPart(new Part { Kind = PDust, Pos = at + dir * Rnd(0f, 14f), Vel = dir * Rnd(60f, 200f) + side * Rnd(-70f, 70f), Life = life, Max = life, Size = Rnd(7f, 14f), Col = SmokeCol });
            }
            if (owner == game.Me)
                TankGunPan(dir, ScatterPushPx, ScatterShake);
        }

        /// Your own shot along `dir`: the camera jumps back toward you in one frame (no ease in) and eases forward again, over a
        /// light rumble (the Grenade Launcher). Uses the Twin Rifle's screen push (TwinRifleFx.cs); Screen shake scales it (Off: none).
        void TankGunSnap(V2 dir, float px, float shake)
        {
            Shake(shake);
            if (fxShake == 0 || fxReduced)
                return;
            V2 v = dir * (px * (fxShake == 1 ? 1f : 1.4f));  // the picture jumps the way you fire, as if the camera were kicked back
            twinPush += v;
            twinPushIn += v;
        }

        /// Your own Tank gun fired along `dir`: a quick pan of the view along the shot that eases back (no zoom), over a light
        /// rumble. Uses the Twin Rifle's screen push (TwinRifleFx.cs); the Screen shake setting scales it (Off: none).
        void TankGunPan(V2 dir, float px, float shake)
        {
            Shake(shake);
            if (fxShake > 0 && !fxReduced)
                twinPushIn += dir * (px * (fxShake == 1 ? 1f : 1.4f));  // Low (the default) 1x, Full a harder pan
        }

        /// WeaponLook.TankShot of the Flak Cannon: a few sparks and smoke (no muzzle flash); your own shot pans the view (TankGunPan).
        void FlakCannonShot(Player owner, TankSeen s, GunShot g)
        {
            V2 dir = g.Dir, side = g.Side, at = g.At;
            Sparks(at, FlakHotOrange, 5, 260f, 0.14f, 1.4f);
            for (int i = 0; i < 8; i++)
            {
                float life = Rnd(0.5f, 0.9f);
                AddPart(new Part { Kind = PDust, Pos = at, Vel = dir * Rnd(40f, 140f) + side * Rnd(-60f, 60f), Life = life, Max = life, Size = Rnd(6f, 10f), Col = SmokeCol });
            }
            if (owner == game.Me)
                TankGunPan(dir, FlakPushPx, FlakShake);
        }

        /// WeaponLook.TankShot of the Riot Repeater: the body's own in the 3D view (RiotMoves.cs), else a puff and a spent case; your own shots pan the view (TankGunPan).
        void RiotRepeaterShot(Player owner, TankSeen s, GunShot g)
        {
            V2 dir = g.Dir, side = g.Side, at = g.At;
            bool bag = g.Kind == Defs.Beanbag;
            if (!RrFired(owner, bag))
            {
                AddPart(new Part { Kind = PDust, Pos = at, Vel = dir * 30f, Life = 0.4f, Max = 0.4f, Size = bag ? 8f : 4f, Col = SmokeCol });
                AddPart(new Part { Kind = PCasing, Pos = owner.Disp + dir * 8f + side * 8f, Vel = side * Rnd(90f, 140f) + dir * Rnd(-15f, 15f), Rot = Rnd(0f, MathX.Tau), Spin = Rnd(-16f, 16f), Life = 0.7f, Max = 0.7f, Size = 4f, Col = BrassCol });
            }
            if (owner == game.Me)
                TankGunPan(dir, bag ? RiotBagPushPx : RiotPushPx, bag ? RiotBagShake : RiotShake);
        }

        /// Each frame: a pumped Scattergun's shell drops out at the back of the stroke.
        void UpdateTankGunLooks()
        {
            foreach (var kv in tankSeen)
            {
                var s = kv.Value;
                Player p;
                if (s.Ejected || !game.Players.TryGetValue(kv.Key, out p) || juiceClock - s.T < (In3D ? ScEject(p) : ScatterEject))
                    continue;
                s.Ejected = true;
                V2.Axes(p.Aim, out V2 dir, out V2 side);
                partZ = GunHeight(p);
                AddPart(new Part { Kind = PCasing, Pos = p.Disp + dir * 14f + side * 8f, Vel = side * Rnd(90f, 110f), Rot = p.Aim, Spin = 11f, Life = 0.9f, Max = 0.9f, Size = 4f, Col = ShellRed });
                partZ = 0f;
            }
        }

        /// How the model's gun and hands sit with the effects on: `kick` slides both hands (and the gun) back along the aim,
        /// `pump` slides the front hand back (Scattergun), `heat` is the Flak Cannon's glow (0..1) and `lit` the Riot
        /// Repeater's lit magazine rib (-1 for none).
        void TankGunPose(Player p, out float kick, out float pump, out float heat, out int lit)
        {
            kick = pump = heat = 0f;
            lit = -1;
            TankSeen s;
            if (!Juicy || !tankSeen.TryGetValue(p.Id, out s))
                return;
            float age = juiceClock - s.T;
            var o = new TankGunPoseOut { Lit = -1 };
            LookOf(p.Weapon.Id)?.TankPose?.Invoke(this, p, age, ref o);  // the weapon's own (WeaponLook.TankPose)
            kick = o.Kick; pump = o.Pump; heat = o.Heat; lit = o.Lit;
        }

        /// What a WeaponLook.TankPose sets: TankGunPose's out values (it starts them at no kick, pump or heat and no lit rib, -1).
        internal struct TankGunPoseOut { public float Kick, Pump, Heat; public int Lit; }

        /// WeaponLook.TankPose of the Scattergun: the recoil kick, then the pump.
        void ScattergunPose(Player p, float age, ref TankGunPoseOut o)
        {
            if (In3D)
            {
                o.Pump = 8f * ScPump(p, age); o.Heat = ScOf(p).Heat;  // (its kick is the body's: SoldierPose3D.cs)
                return;
            }
            if (age < ScatterKick)
                o.Kick = ScatterKickPx * Sq(1f - age / ScatterKick);
            float tp = (age - ScatterKick) / ScatterPump;
            if (tp > 0f && tp < 1f)
                o.Pump = 11f * Mathf.Sin(MathX.Pi * tp);
            TankAltPose(p, ref o.Kick, ref o.Pump);  // a Skeet shot kicks harder (TankAltFx.cs)
        }

        /// WeaponLook.TankPose of the Flak Cannon: the breech recoil and the bands' heat.
        void FlakCannonPose(Player p, float age, ref TankGunPoseOut o)
        {
            if (age < FlakKick)
                o.Kick = 8f * Sq(1f - age / FlakKick);
            o.Heat = Mathf.Clamp01(1f - age / FlakHeat);
        }

        /// WeaponLook.TankPose of the Riot Repeater: the kick and the lit magazine rib.
        void RiotRepeaterPose(Player p, float age, ref TankGunPoseOut o)
        {
            if (age < RiotKick)
                o.Kick = 6f * Sq(1f - age / RiotKick);
            if (age < 0.13f)
                o.Lit = Mathf.Min(3, (int)(age / 0.03f));
        }

        static float Sq(float x) => x * x;

        // --- the shells and rounds in flight --------------------------------------------------------------------------

        /// How high a Flak shell is above the ground (0 at the muzzle and where it bursts, FlakLiftMax halfway).
        float FlakLift(Bullet b)
        {
            float flight = Mathf.Max(0.01f, b.Life0), k = 1f - MathX.Clamp01(b.Life / flight);
            return FlakLiftMax * Mathf.Sin(k * MathX.Pi);
        }

        /// The Flak shell: its shadow on the ground, and the glowing shell itself lifted along its arc, swelling as it climbs.
        void DrawFlakShell(Bullet b, Rgba c)
        {
            float lift = FlakLift(b), sc = 1f + lift / 70f;
            V2 at = b.Pos + new V2(0f, -lift);
            Circle(b.Pos + new V2(0f, 3f), b.Radius * 0.75f, new Rgba(0f, 0f, 0f, 0.35f), 12);
            PvShotUp(lift);
            Circle(at, b.Radius * sc, c, 14);
            Circle(at, b.Radius * sc * 0.5f, Rgba.White.WithAlpha(0.9f), 10);
        }

        /// A Riot Repeater ball or bag from above (the 3D view: RrBall, RiotMoves.cs): a glowing orb with a white core and a tracer tapering away behind it.
        void DrawRiotRound(Bullet b, Rgba c)
        {
            if (Ef3D)
                return;
            TaperTrail(b, 8, 5f, c, 0.8f);
            Circle(b.Pos, b.Radius, c, 12);
            Circle(b.Pos, b.Radius * 0.5f, Rgba.White.WithAlpha(0.9f), 10);
        }

        // --- the Flak airburst ----------------------------------------------------------------------------------------

        /// A Flak shell's burst: the Boom Combat.cs sends in the shell's colour (nothing else uses it).
        bool IsFlakBoom(Effect fx)
        {
            if (!fxOn || fx.Kind != FxKind.Boom)
                return false;
            var c = Defs.BulletColor(Defs.FlakShell);
            return fx.Color.R == c.R && fx.Color.G == c.G && fx.Color.B == c.B;
        }

        /// The burst over the arena for its 0.25 to 0.3 s: a white flash, an orange disc, a hard ring and a softer inner one.
        void DrawFlakBlast(Effect fx, float f)
        {
            float R = fx.Radius, k = EaseOut3(Mathf.Clamp01(f / 0.7f));
            if (f < 0.33f)
                Circle(fx.Pos, R * 0.9f * EaseOut3(f / 0.33f), FlakWhiteHot.WithAlpha(0.85f * (1f - f / 0.33f)), 28);
            Circle(fx.Pos, R * 0.7f * k, FlakHotOrange.WithAlpha(0.3f * (1f - f)), 28);
            Arc(fx.Pos, R * k, 2f + 4f * (1f - f), FlakHotOrange.WithAlpha(1f - f), 40);
            Arc(fx.Pos, R * 0.6f * k, 2f, FlakWhiteHot.WithAlpha(0.8f * (1f - f)), 32);
        }

        /// What the burst leaves flying (once, from Juice's new-effects pass): shrapnel streaks and smoke.
        void FlakBurstParts(Effect fx)
        {
            float R = fx.Radius, off = Rnd(0f, MathX.Tau);
            const int n = 16;
            for (int i = 0; i < n; i++)
            {
                V2 d = V2.FromAngle(off + MathX.Tau * i / n + Rnd(-0.1f, 0.1f));
                AddPart(new Part { Kind = PFrag, Pos = fx.Pos + d * 6f, Vel = d * Rnd(R * 2.4f, R * 4f), Life = 0.28f, Max = 0.28f, Size = 14f, Col = FlakHotOrange });
            }
            for (int i = 0; i < 6; i++)
            {
                V2 d = V2.FromAngle(Rnd(0f, MathX.Tau));
                float life = Rnd(0.6f, 1f);
                AddPart(new Part { Kind = PDust, Pos = fx.Pos + d * R * 0.4f, Vel = d * Rnd(10f, 60f), Life = life, Max = life, Size = R * 0.16f, Col = FlakGrey });
            }
        }
    }
}
