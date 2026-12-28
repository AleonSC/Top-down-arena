using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The basic faction made in Blender (Docs/BlenderModels.md; Tools/Blender/basic.py, drawn by BlenderModel.cs) in the 3D view: the Grunt and
    /// the Sniper so far, in place of the figures built in code (MsGrunt, SculptedEnemies.cs; MsSniper, SculptedBasic.cs), with the same size
    /// and tells. F1, World: Blender basic enemies switches between the two.
    ///   the Grunt    its blaster is low while it walks, comes up level as it winds up, its coils lighting; the shots leave the three barrels
    ///                (a round's way from the muzzle: GunShotOf, GunMuzzle.cs), which flash, the breech kicks back, and it rocks with the
    ///                recoil; then the pack's vents glow and fade. The shot is known by its rounds, so it is the same on every screen.
    ///   the Sniper   its rail rifle is across its chest while it walks, at its shoulder as it winds up, the coils charging and the scope glinting;
    ///                the shot leaves the rails with a long flash and a hard kick, then it draws the bolt and lowers the rifle.
    /// Preview: `MODELSHEET=enemies:Grunt,Grunt~wind,Grunt~shot0.03,Grunt~shot0.2` (Sniper too: ~shot0.52 is the bolt drawn; ~hold0.5/0.2: caught
    /// between low and aiming); in the lobby, `shot.sh x lobby`.
    public partial class ArenaApp
    {
        static bool basicBlenderRead, basicBlender;

        internal static bool BasicBlender
        {
            get
            {
                if (!basicBlenderRead)
                {
                    basicBlenderRead = true;
                    basicBlender = PlayerPrefs.GetInt("basic_blender", 1) != 0;
                }
                return basicBlender;
            }
            set
            {
                basicBlenderRead = true;
                basicBlender = value;
                PlayerPrefs.SetInt("basic_blender", value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        const float GruntFlash = 0.12f, GruntAim = 0.32f, GruntCool = 0.9f;  // seconds after its shots: the flash is out, the blaster starts down again, the vents are dark
        static readonly Vector3[] GruntMuzzles = { new Vector3(17.6f, 0f, 0.5f), new Vector3(15.9f, 4.05f, 0.5f), new Vector3(15.9f, -4.05f, 0.5f) };  // on its blaster (basic.py MUZZLES)
        const float GruntFan = 0.22f;  // how far its outer barrels point to the side, as its shots do (GruntFire, BasicBrains.cs)
        static readonly Rgba GruntHot = new Rgba(1f, 0.93f, 0.66f), GruntFire1 = new Rgba(1f, 0.5f, 0.22f);

        /// A Grunt or a Sniper as last drawn: where its barrels end (a Sniper's one is the first), and when it last fired.
        class FoeGun
        {
            public readonly GunTip[] Tips = new GunTip[3];
            public float ShotT = -99f;
            public int Frame;
        }

        FoeGun FoeGunOf(Enemy e)
        {
            var foeGuns = Guns.Foes;  // GunMuzzle.cs
            if (foeGuns.Count > 128 && !foeGuns.ContainsKey(e.Id))
                foeGuns.Clear();  // dead ones leave entries behind
            if (!foeGuns.TryGetValue(e.Id, out var g))
                foeGuns[e.Id] = g = new FoeGun();
            return g;
        }

        /// The kick of a shot `s` seconds ago: there at once, then easing out.
        static float GruntKick(float s, float fade) => s < 0f ? 0f : s < 0.025f ? s / 0.025f : Mathf.Exp((0.025f - s) * fade);

        bool BmGrunt(Enemy e, float t)
        {
            bmM = BasicBlender ? BmModel.Get("Grunt") : null;
            if (bmM == null)
                return false;
            bmLv = BossLevel >= 0 ? BossLevel : BmLevel;
            bmTint = Rgba.White; bmHot = default(Rgba); bmRoot = BmBone.Root;

            var own = FoeGunOf(e);
            float shot = t - own.ShotT, kick = GruntKick(shot, 13f), jolt = GruntKick(shot, 7f);
            MsWalk(e, out float swing, out float amt, out _);
            bool up = e.Winding || shot >= 0f && shot < GruntAim;
            CultEaseFor(e, t, e.Winding ? 16f : 9f);
            float aim = CultEase(0, V3(up ? 1f : 0f, 0f, 0f)).x, wind = CultEase(1, V3(e.Winding ? 1f : 0f, 0f, 0f)).x;
            float shake = wind * 0.22f * Mathf.Sin(t * 67f + e.Id), breath = Mathf.Sin(t * 2.1f + e.Id * 1.3f);

            var chest = BmCrew(e, t, 18f, 5.8f, V3(0.05f + 0.09f * aim - 0.17f * jolt, 0.2f + 0.05f * aim - 0.05f * jolt, 0f));
            BmHang("vents", chest);
            bmHot = GruntHot.WithAlpha(Mathf.Clamp01(0.25f + 0.1f * breath + 0.75f * wind));
            BmHang("core", chest.Turn(Vector3.zero, -0.12f, 0f, 0f, V3(9.6f, 0f, 29f)));
            bmHot = default(Rgba);
            BmHang("helm", chest.Turn(V3(0f, 0f, 35.6f), 0.07f * aim - 0.14f * jolt, -0.19f + (1f - aim) * 0.1f * Mathf.Sin(t * 0.8f + e.Id)), 0.3f);
            for (int s = -1; s <= 1; s += 2)
            {
                var pad = chest.Turn(Vector3.zero, 0f, 0f, 0.1f * s * jolt, V3(-0.2f, s * 11.8f, 32.2f));
                BmHang("pad", s > 0 ? pad : pad.Mirror(), 0.8f);
            }

            // the blaster: low as it walks, level as it aims, thrown back by its shots
            float low = 1f - aim;
            var gun = BmAt(V3(14.2f - 1.2f * low - 3.6f * kick, 4.6f - 0.6f * low, 24.6f - 2.6f * low + Mathf.Abs(swing) * amt * 1.3f + 0.3f * breath * low + shake), 0.24f * low - 0.17f * kick, 0.1f * low + 0.02f * swing * amt);
            BmHang("blaster", gun);
            BmHang("breech", gun.Turn(Vector3.zero, 0f, 0f, 0f, V3(-3.4f * GruntKick(shot, 20f), 0f, 0f)), 0.2f);
            bmHot = GruntHot.WithAlpha(Mathf.Clamp01(Mathf.Max(wind * (0.8f + 0.2f * Mathf.Sin(t * 41f)), 1.2f * kick)));
            BmHang("coils", gun, 0.3f);
            bmHot = default(Rgba);
            BmGrip(chest, 1, V3(0f, 10.6f, 31f), gun.At(V3(-4.9f, 0f, -5f)), gun.Way(V3(0.17f, 0f, 1f)));
            BmGrip(chest, -1, V3(0f, 10.6f, 31f), gun.At(V3(5.6f, 0f, -4.8f)), gun.Way(V3(0.08f, 0f, 1f)));

            float flash = Mathf.Clamp01(1f - shot / GruntFlash);
            m3Bias = 2f;
            for (int k = 0; k < 3; k++)
            {
                float a = k == 0 ? 0f : k == 1 ? GruntFan : -GruntFan;
                Vector3 at = gun.At(GruntMuzzles[k]), way = gun.Way(V3(Mathf.Cos(a), Mathf.Sin(a), 0f));
                Vector3 w = MsW(at);  // (where its next round starts)
                V2 d = new V2(w.x, w.y) - e.Disp, f = V2.FromAngle(e.Facing);
                own.Tips[k] = new GunTip { Along = d.Dot(f), Across = f.X * d.Y - f.Y * d.X, Z = w.z };
                if (shot >= 0f && flash > 0f)  // the flash off the muzzle: a tongue of fire, a white middle, its glow
                {
                    float big = k == 0 ? 1f : 0.8f;
                    MsSpike(at, at + way * ((5f + 12f * flash) * big), 2.7f * flash * big, GruntFire1, 6);
                    MsSpike(at, at + way * ((3f + 7f * flash) * big), 1.6f * flash * big, GruntHot, 5);
                    MsGlow(at.x + way.x, at.y + way.y, at.z, 4.6f * flash * big, 4.6f * flash * big, 4.6f * flash * big, GruntFire1.WithAlpha(0.45f));
                }
                if (k == 0 && shot >= 0f && flash > 0f)  // its star, all round the muzzles: seen past the rounds whichever way it faces
                {
                    Vector3 mid = at - way * 1.5f, side = gun.Way(V3(0f, 1f, 0f)), high = gun.Way(V3(0f, 0f, 1f));
                    float big = flash * (2f - flash);
                    for (int q = 0; q < 6; q++)
                    {
                        float r = q * Mathf.PI / 3f + e.Id, len = (q % 2 == 0 ? 20f : 13f) * big;
                        Vector3 w1 = side * (Mathf.Cos(r) * 1.15f) + high * Mathf.Sin(r) + way * 0.35f;
                        MsSpike(mid, mid + w1 * len, 2.5f * big, GruntFire1, 4);
                        MsSpike(mid, mid + w1 * (0.72f * len), 1.9f * big, GruntHot, 4);
                    }
                    MsGlow(mid.x, mid.y, mid.z, 12f * big, 15f * big, 12f * big, GruntFire1.WithAlpha(0.3f * flash));
                }
                if (wind > 0.02f && flash <= 0f)  // the charge gathering in it
                {
                    float r = (0.5f + 0.9f * wind) * (1f + 0.15f * Mathf.Sin(t * 53f + k));
                    MsGlow(at.x, at.y, at.z, r, r, r, GruntHot.WithAlpha(0.9f * wind));
                    MsGlow(at.x, at.y, at.z, 2.2f * r, 2.2f * r, 2.2f * r, GruntFire1.WithAlpha(0.28f * wind));
                }
            }
            float heat = shot < 0f ? 0f : Mathf.Clamp01(1f - shot / GruntCool);
            if (heat > 0f)  // what the pack's vents let out
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 at = chest.At(V3(-13.6f, s * 3.3f, 26.8f));
                    MsGlow(at.x, at.y, at.z, 1f, 1.5f, 4.4f, GruntHot.WithAlpha(0.65f * heat * heat));
                }
            m3Bias = 0f;
            own.Frame = Time.frameCount;
            return true;
        }

        const float SniperFlash = 0.13f, SniperAim = 0.95f;  // seconds after its shot: the flash is out, the rifle comes down again (its bolt worked)
        static readonly Vector3 SniperMuzzle = new Vector3(42.3f, 0f, 0.7f);  // (RAILS in basic.py)
        static readonly Rgba SniperHot = new Rgba(1f, 0.96f, 0.72f), SniperFire1 = new Rgba(1f, 0.78f, 0.26f);

        /// The Sniper: its rail rifle across its chest as it walks; levelled at the shoulder as it takes aim, the coils charging and its scope
        /// glinting; thrown back by the shot, then the bolt drawn by hand, the rails cooling, and the rifle down again.
        bool BmSniper(Enemy e, float t)
        {
            bmM = BasicBlender ? BmModel.Get("Sniper") : null;
            if (bmM == null)
                return false;
            bmLv = BossLevel >= 0 ? BossLevel : BmLevel;
            bmTint = Rgba.White; bmHot = default(Rgba); bmRoot = BmBone.Root;

            var own = FoeGunOf(e);
            float shot = t - own.ShotT, kick = GruntKick(shot, 9f), jolt = GruntKick(shot, 5.5f);
            MsWalk(e, out float swing, out float amt, out V2 mv);
            bool up = e.Winding || shot >= 0f && shot < SniperAim;
            CultEaseFor(e, t, e.Winding ? 15f : 7f);
            float aim = CultEase(0, V3(up ? 1f : 0f, 0f, 0f)).x, wind = CultEase(1, V3(e.Winding ? 1f : 0f, 0f, 0f)).x, low = 1f - aim;
            float breath = Mathf.Sin(t * 1.9f + e.Id * 1.3f);
            float work = shot < 0.28f || shot > 0.8f ? 0f : Mathf.Sin((shot - 0.28f) / 0.52f * Mathf.PI);  // the bolt drawn back and shut

            var chest = BmCrew(e, t, 18f, 5.2f, V3(0.04f + 0.08f * aim - 0.15f * jolt, 0.16f + 0.42f * aim - 0.10f * jolt, 0f), 10f, false);
            BmCloth("cape", chest, V3(0f, 0f, 34f), V3(-4f * mv.X, -4f * mv.Y + 1.2f * swing, 0f) * amt + V3(3f * jolt, 0f, 0f), 0.5f + 0.6f * amt, t + e.Id, 1f + 0.04f * amt * Mathf.Abs(swing), 0.7f);
            float turn = 0.16f + 0.42f * aim - 0.10f * jolt;
            BmHang("helm", chest.Turn(V3(0f, 0f, 35.6f), 0.08f * aim - 0.12f * jolt, -turn + low * 0.22f * Mathf.Sin(t * 0.7f + e.Id), -0.10f * aim, V3(0f, 1.2f * aim, -0.8f * aim)), 0.3f);
            for (int s = -1; s <= 1; s += 2)
            {
                var pad = chest.Turn(Vector3.zero, 0f, 0f, 0.1f * s * jolt, V3(-0.2f, s * 11f, 32f));
                BmHang("pad", s > 0 ? pad : pad.Mirror(), 0.8f);
            }

            var gun = BmAt(Vector3.Lerp(V3(11.5f, 1.5f, 24f + Mathf.Abs(swing) * amt * 1.3f + 0.3f * breath), V3(13.5f - 4.2f * kick, 6f, 32.2f + 0.12f * wind * Mathf.Sin(t * 47f)), aim), -0.5f * low - 0.16f * kick, -0.62f * low + 0.03f * swing * amt * low, 0.25f * low);
            BmHang("rifle", gun);
            BmHang("bolt", gun.Turn(Vector3.zero, 0f, 0f, 0f, V3(-3.4f * work, 0f, 0f)), 0.3f);
            float heat = shot < 0f ? 0f : 0.8f * Mathf.Clamp01(1f - shot / SniperAim);
            bmHot = SniperHot.WithAlpha(Mathf.Clamp01(0.15f + 0.85f * Mathf.Max(wind * (0.85f + 0.15f * Mathf.Sin(t * 43f)), Mathf.Max(kick, heat))));
            BmHang("glass", gun, 0.3f);
            bmHot = default(Rgba);
            BmGrip(chest, 1, V3(0f, 9.6f, 31f), Vector3.Lerp(gun.At(V3(-3f, 0f, -4f)), gun.At(V3(-2.4f - 3.4f * work, 3.4f, 1.4f)), Mathf.Clamp01(work * 2.2f)), gun.Way(V3(0.17f, 0f, 1f)));
            BmGrip(chest, -1, V3(0f, 9.6f, 31f), gun.At(V3(9f, 0f, -1.6f)), gun.Way(V3(1f, 0f, 0f)));

            Vector3 at = gun.At(SniperMuzzle), way = gun.Way(V3(1f, 0f, 0f)), side = gun.Way(V3(0f, 1f, 0f)), high = gun.Way(V3(0f, 0f, 1f)), w = MsW(at);
            V2 d = new V2(w.x, w.y) - e.Disp, f = V2.FromAngle(e.Facing);
            own.Tips[0] = new GunTip { Along = d.Dot(f), Across = f.X * d.Y - f.Y * d.X, Z = w.z };
            float flash = Mathf.Clamp01(1f - shot / SniperFlash);
            m3Bias = 2f;
            if (shot >= 0f && flash > 0f)  // a long white needle down its line, a tongue of fire round it, one out of each side of the rails
            {
                float big = flash * (2f - flash);
                for (int k = 0; k < 4; k++)
                {
                    Vector3 v = k == 0 ? way : k == 3 ? high * 0.9f + way * 0.5f : side * (k == 1 ? 1f : -1f) + way * 0.35f;
                    float len = k == 0 ? 26f : k == 3 ? 9f : 15f, wide = k == 0 ? 3f : k == 3 ? 1.8f : 2.3f;
                    MsSpike(at, at + v * (len * big), wide * big, SniperFire1, 5);
                    MsSpike(at, at + v * (0.7f * len * big), 0.7f * wide * big, SniperHot, 4);
                }
                MsSpike(at, at + way * (44f * big), 1.2f * big, SniperHot, 4);
                MsGlow(at.x, at.y, at.z, 5f * big, 5f * big, 5f * big, SniperFire1.WithAlpha(0.35f * flash));
            }
            else if (wind > 0.3f && e.Winding)  // the glint off its glass: a thin cross of light, growing to the shot
            {
                Vector3 eye = gun.At(V3(9f, 0f, 4.8f)), sx = side, sz = high;
                float g = Mathf.Clamp01((wind - 0.3f) / 0.7f) * (1f + 0.15f * Mathf.Sin(t * 60f));
                for (int k = -1; k <= 1; k += 2)
                {
                    MsSpike(eye, eye + sx * (k * 13f * g), 0.9f * g, SniperHot, 4);
                    MsSpike(eye, eye + sz * (k * 9f * g), 0.9f * g, SniperHot, 4);
                }
                MsGlow(eye.x, eye.y, eye.z, 3f * g, 3f * g, 3f * g, SniperHot.WithAlpha(0.55f));
            }
            m3Bias = 0f;
            own.Frame = Time.frameCount;
            return true;
        }

        /// A foe's round first seen: it left the barrel that points its way, and that is when the Grunt fired. False: not a drawn Grunt's.
        bool FoeShotOf(Bullet b, V2 from, out GunTip tip, out V2 at)
        {
            tip = default(GunTip);
            at = V2.Zero;
            var foeGuns = Guns.Foes;
            var shooter = b.Kind == Defs.SmallShot ? EnemyType.Grunt : EnemyType.Sniper;
            if (b.Kind != Defs.SmallShot && b.Kind != Defs.FastShot || b.FromBoss || foeGuns.Count == 0)
                return false;
            Enemy best = null;
            float near = FoeShotNear, ang = b.Vel.Angle;
            foreach (int id in foeGuns.Keys)
            {
                if (!game.Enemies.TryGetValue(id, out var e) || e.Type != shooter || Mathf.Abs(MathX.WrapPi(ang - e.Facing)) > GruntFan + 0.3f)
                    continue;
                float d = from.DistanceTo(e.Disp + V2.FromAngle(ang) * e.Radius);  // (EnemyShot starts it there)
                if (d < near)
                {
                    near = d;
                    best = e;
                }
            }
            if (best == null || Time.frameCount - foeGuns[best.Id].Frame > 2)  // (nobody near, or it isn't drawn: off the screen, or far off and small)
                return false;
            var own = foeGuns[best.Id];
            float side = MathX.WrapPi(ang - best.Facing);
            tip = own.Tips[shooter != EnemyType.Grunt || Mathf.Abs(side) < GruntFan * 0.5f ? 0 : side > 0f ? 2 : 1];  // (the arena's angles turn the other way from the figure's y)
            V2 f = V2.FromAngle(best.Facing);
            at = best.Disp + f * tip.Along + new V2(-f.Y, f.X) * tip.Across;
            if (PvLightBlocked(best.Disp, at))
                return false;  // (its barrel pokes through a wall)
            own.ShotT = game.AnimT;
            return true;
        }

        /// Juice.cs, a Grunt's or a Sniper's round first seen: sparks and a puff of smoke off its barrel, and (once a volley) its light on the floor.
        void OnFoeShot(Bullet b, GunShotSeen g)
        {
            V2 dir = b.Vel.Normalized();
            bool sniper = b.Kind == Defs.FastShot;
            Rgba fire = sniper ? SniperFire1 : GruntFire1;
            partZ = g.Z;
            Sparks(g.Tip, fire, sniper ? 7 : 3, sniper ? 260f : 200f, 0.12f, 1.1f);
            float life = Rnd(0.35f, 0.55f);
            AddPart(new Part { Kind = PDust, Pos = g.Tip + dir * 3f, Vel = dir * Rnd(26f, 48f), Life = life, Max = life, Size = Rnd(3f, 4.5f), Col = SmokeCol });
            partZ = 0f;
            if (juiceClock - foeLit > 0.02f || g.Tip.DistanceTo(foeLitAt) > 12f)
                NoteMuzzleLight(g.Tip, fire, MuzzleLightReach * (sniper ? 1.1f : 0.8f));  // LightingLook.cs
            foeLit = juiceClock;
            foeLitAt = g.Tip;
        }
        float foeLit = -9f;
        V2 foeLitAt;

        const float FoeShotNear = 16f;  // px: how far from its shooter's edge a round may start and still be theirs (a guest sees it a little late)
    }
}
