using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The basic faction made in Blender (Docs/BlenderModels.md; Tools/Blender/basic.py, drawn by BlenderModel.cs) in the 3D view, one recon squad
    /// in the Sniper's plate, each in its own colour, in place of the figures built in code (MsGrunt, MsBrute in SculptedEnemies.cs; the others
    /// in SculptedBasic.cs), with the same size and tells. F1, World: Blender basic enemies switches between the two.
    ///   the Grunt    its blaster is low while it walks, comes up level as it winds up, its coils lighting; the shots leave the three barrels
    ///                (a round's way from the muzzle: GunShotOf, GunMuzzle.cs), which flash, the breech kicks back, and it rocks with the
    ///                recoil; then the pack's vents glow and fade. The shot is known by its rounds, so it is the same on every screen.
    ///   the Sniper   its rail rifle is across its chest while it walks, at its shoulder as it winds up, the coils charging and the scope glinting;
    ///                the shot leaves the rails with a long flash and a hard kick, then it draws the bolt and lowers the rifle.
    ///   the Brute    its gauntlets hang; near you they go up, and both come down as it reaches you. Rage: redder, lower, fire out of its exhausts.
    ///   the Lunger   lance low; back on its haunches as it winds up, jets and blade lighting; stretched out behind the lance as it leaps.
    ///   the Spinner  hangs on a jet in a ring of six barrels, which whirls in a burst, a barrel on every round that leaves it.
    ///   the Mortar   a tube on its shoulder: it squats, the bomb hops out of the mouth, it rocks back and loads a shell off its back.
    ///   the Shielder behind a wall of plates, its gun through the port; the wall cracks, goes dark, hangs loose, is gone.
    ///   the Swarmer  a helmet on two legs with a jaw under it, wider open the nearer it is; it snaps when it has you.
    /// Preview: `MODELSHEET=enemies:Grunt,Grunt~wind,Grunt~shot0.03,Grunt~shot0.2` (Sniper too: ~shot0.52 is the bolt drawn; ~hold0.5/0.2: caught
    /// between low and aiming; Lunger~p1~wind1, Lunger~p2; Spinner~p1~shot0.01; Mortar~shot1; Shielder~p2; Swarmer~hold1; Brute~h0.2); moving:
    /// foeclip.sh; in the lobby, `shot.sh x lobby`.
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

        /// One of the faction as last drawn: where its barrels end (the first, if it has one), and when it last fired (or struck).
        class FoeGun
        {
            public readonly GunTip[] Tips = new GunTip[3];
            public float ShotT = -99f;
            public int Frame;
            public float Aim, AimT, Turn, TurnT;  // a Spinner's: the way its last ring of rounds went and when; its own ring's turn (rad in the arena) and when that was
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
            if (!BmBasic("Grunt"))
                return false;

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
            if (!BmBasic("Sniper"))
                return false;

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

        // --- The rest of the squad, in the Sniper's kit ---

        /// One of the basic faction to pose, or false: none, or switched off (the figure built in code then).
        bool BmBasic(string name)
        {
            bmM = BasicBlender ? BmModel.Get(name) : null;
            if (bmM == null)
                return false;
            bmLv = BossLevel >= 0 ? BossLevel : BmLevel;
            bmTint = Rgba.White; bmHot = default(Rgba); bmRoot = BmBone.Root;
            return true;
        }

        /// Its two shoulder plates, `y` out and `z` up on its chest, tipped up by `roll`.
        void BasicPads(BmBone chest, float y, float z, float roll)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                var pad = chest.Turn(Vector3.zero, 0f, 0f, s * roll, V3(-0.2f, s * y, z));
                BmHang("pad", s > 0 ? pad : pad.Mirror(), 0.8f);
            }
        }

        /// A group lit in `hot`, as brightly as `k` (0 to 1).
        void BasicLit(string group, BmBone on, Rgba hot, float k, float bias = 0.3f)
        {
            bmHot = hot.WithAlpha(Mathf.Clamp01(k));
            BmHang(group, on, bias);
            bmHot = default(Rgba);
        }

        /// A flame from `at` along `way`: a tongue of fire, a hot middle, its glow.
        void FoeFlame(Vector3 at, Vector3 way, float len, float wide, Rgba fire, Rgba hot)
        {
            MsSpike(at, at + way * len, wide, fire, 6);
            MsSpike(at, at + way * (0.62f * len), 0.62f * wide, hot, 5);
            MsGlow(at.x, at.y, at.z, 1.7f * wide, 1.7f * wide, 1.7f * wide, fire.WithAlpha(0.35f));
        }

        /// Where the round that leaves `at` (in its figure) starts, kept for FoeShotOf.
        void MarkFoeTip(Enemy e, FoeGun own, int k, Vector3 at)
        {
            Vector3 w = MsW(at);
            V2 d = new V2(w.x, w.y) - e.Disp, f = V2.FromAngle(e.Facing);
            own.Tips[k] = new GunTip { Along = d.Dot(f), Across = f.X * d.Y - f.Y * d.X, Z = w.z };
        }

        const float FoeNear = 60f, BruteBlow = 0.85f, BruteReach = 5f;  // px from its edge to yours: a Brute's fists go up; seconds between two blows; how near it strikes
        static readonly Rgba BruteHot = new Rgba(1f, 0.74f, 0.32f), BruteRaged = new Rgba(1f, 0.56f, 0.20f), BruteFlame = new Rgba(1f, 0.38f, 0.10f), BruteRed = new Rgba(1.15f, 0.50f, 0.42f);

        /// How far a foe's edge is from the nearest player on their feet.
        float FoeGap(Enemy e)
        {
            float gap = 999f;
            foreach (var p in game.Players.Values)
                if (!p.Downed)
                    gap = Mathf.Min(gap, p.Disp.DistanceTo(e.Disp) - e.Radius - p.Def.HitR);
            return gap;
        }

        /// The Brute: it trudges with its gauntlets hanging, rears up as it gets near you and brings both down when it reaches you. The more of its
        /// health is gone the redder it is, the lower it leans and the higher the fire out of its power cells.
        bool BmBrute(Enemy e, float t)
        {
            if (!BmBasic("Brute"))
                return false;
            float unit = mU;
            mU *= 1.10f;  // (as bulky as the one built in code)
            var own = FoeGunOf(e);
            float gap = FoeGap(e), rage = Game.BruteRage(e), breath = Mathf.Sin(t * (2f + 3f * rage) + e.Id);
            if (gap < BruteReach && t - own.ShotT > BruteBlow)
                own.ShotT = t;
            float blow = t - own.ShotT, slam = blow < 0f || blow > 0.6f ? 0f : blow < 0.08f ? blow / 0.08f : 1f - Mathf.SmoothStep(0f, 1f, (blow - 0.16f) / 0.44f);
            bmTint = Rgba.White.Mix(BruteRed, 0.8f * rage);  // redder as it is shot
            CultEaseFor(e, t, 7f);
            float up = CultEase(0, V3(gap < FoeNear ? 1f : 0f, 0f, 0f)).x * (1f - slam);
            MsWalk(e, out float swing, out float amt, out V2 mv);
            float sway = swing * amt;
            var chest = BmCrew(e, t, 17.5f, 6.6f, V3(0.12f + 0.10f * rage + 0.03f * breath - 0.26f * up + 0.24f * slam, -0.04f * sway, 0.05f * sway), 9f, false);
            BmCloth("cape", chest, V3(0f, 0f, 35f), V3(-4f * mv.X, -4f * mv.Y + 1.2f * swing, 0f) * amt - V3(3f * up, 0f, 0f), 0.5f + 0.6f * amt, t + e.Id, 1f + 0.04f * amt * Mathf.Abs(swing), 0.7f);
            Rgba fire = BruteHot.Mix(BruteRaged, rage);
            BasicLit("vents", chest, fire, 0.35f + 0.1f * breath + 0.65f * Mathf.Max(rage, up));
            BmHang("helm", chest.Turn(V3(3.4f, 0f, 38f), -0.14f - 0.08f * rage + 0.12f * up - 0.10f * slam, 0.12f * Mathf.Sin(t * 0.8f + e.Id) * (1f - up)), 0.3f);
            BasicPads(chest, 16.6f, 35f, -0.20f * up + 0.10f * slam);
            for (int s = -1; s <= 1; s += 2)
            {
                float k = -sway * s * 5f;
                Vector3 low = V3(11f + k + 2f * rage, s * (19.5f + 0.4f * breath), 9.5f + Mathf.Max(0f, k) * 0.5f), high = V3(8f, s * 13f, 58f + 0.8f * breath), down = V3(22f, s * 8.5f, 12f);
                Vector3 to = Vector3.Lerp(Vector3.Lerp(low, high, up) + V3(9f, s * 7f, 0f) * (4f * up * (1f - up)), down, slam);
                Vector3 bend = Vector3.Lerp(Vector3.Lerp(V3(-0.8f, s * 0.6f, 0.1f), V3(-0.3f, s * 1f, -0.1f), up), V3(-0.3f, s * 0.9f, 0.4f), slam);
                Vector3 from = chest.At(V3(0.5f, s * 15.2f, 33f)), end;
                to = BmLimb("upper", "fore", 10.4f, 13f, from, to, bend, out end, 0.4f);
                BasicLit("coils", BmBone.Along(to - end * 13f, end, bend), fire, 0.25f + 0.75f * Mathf.Max(rage, Mathf.Max(up, slam)), 0.6f);
            }
            m3Bias = 2f;
            float burn = Mathf.Max(rage, 0.35f * up);
            if (burn > 0.05f)  // out of its exhausts, higher the angrier it is
                for (int s = -1; s <= 1; s += 2)
                    FoeFlame(chest.At(V3(-13.4f, s * 4.4f, 44.6f)), V3(-0.18f - 0.3f * mv.X * amt, 0.12f * Mathf.Sin(t * 9f + s), 1f), 15f * burn * (0.8f + 0.2f * Mathf.Sin(t * (23f + 4f * s) + e.Id)), 1.2f + 1.3f * burn, BruteFlame, BruteHot);
            m3Bias = 0f;
            bmTint = Rgba.White;
            mU = unit;
            own.Frame = Time.frameCount;
            return true;
        }

        static readonly Rgba LungerHot = new Rgba(1f, 0.80f, 0.95f), LungerFlame = new Rgba(1f, 0.36f, 0.72f);
        const float LungerBlow = 0.45f;  // seconds its lance stays out after the leap

        /// The Lunger: it runs with its lance low; winding up it drops back on its haunches, the lance drawn back, its jets and blade lighting; then
        /// it flies, stretched out behind the lance, the jets roaring.
        bool BmLunger(Enemy e, float t)
        {
            if (!BmBasic("Lunger"))
                return false;
            float unit = mU;
            mU *= 1.12f;
            var own = FoeGunOf(e);
            float w = Mathf.Max(0f, LungeWindT(e, t));
            bool leap = e.Phase == 2;
            if (leap)
                own.ShotT = t;
            float since = t - own.ShotT;
            CultEaseFor(e, t, leap ? 26f : 11f);
            float fly = CultEase(0, V3(leap ? 1f : 0f, 0f, 0f)).x, coil = CultEase(1, V3(w, 0f, 0f)).x * (1f - fly), run = 1f - Mathf.Max(fly, coil);
            float cool = since >= 0f ? Mathf.Clamp01(1f - since / LungerBlow) : 0f, shake = coil > 0.7f ? 0.3f * Mathf.Sin(t * 71f + e.Id) : 0f, breath = Mathf.Sin(t * 2.4f + e.Id);
            MsWalk(e, out float swing, out float amt, out V2 mv);
            float hip = 18f - 5.5f * coil + 1.5f * fly, bob = Mathf.Abs(swing) * amt * 1.5f * run;
            var hips = BmBone.Root.Turn(V3(0f, 0f, 18f), 0.05f + 0.30f * coil + 0.62f * fly, -0.30f * coil + 0.10f * fly + 0.09f * swing * amt * run, 0f, V3(-3.5f * coil + 2f * fly, 0f, hip - 18f + bob));
            var chest = hips.Turn(V3(0f, 0f, 22f), 0.10f + 0.16f * amt * run + 0.18f * coil + 0.16f * fly, -0.30f * coil + 0.34f * fly - 0.16f * swing * amt * run, 0f, V3(0f, 0f, 0.25f * breath));
            for (int s = -1; s <= 1; s += 2)
            {
                float k = MsFoot(s, 9.5f, 4.6f, amt, out float high);
                Vector3 step = V3(mv.X * k, s * 5.8f + mv.Y * k, 4f + high), set = V3(s > 0 ? 9f : -10f, s * 7f, 4f), air = V3(s > 0 ? -13f : -20f, s * 4.6f, s > 0 ? 8f : 13f);
                Vector3 foot = Vector3.Lerp(Vector3.Lerp(step, set, coil), air, fly);
                foot = BmLimb("thigh", "shin", 7.5f, 7.5f, hips.At(V3(0f, s * 5.0f, 17.5f)), foot, V3(1f, 0.15f * s, 0f), out _);
                BmHang("boot", BmAt(foot, 0.07f * high * run + 1.0f * fly, 0.13f * s));
            }
            BmHang("hips", hips);
            BmHang("chest", chest);
            BmCloth("cape", chest, V3(0f, 0f, 34.6f), V3(-6f * mv.X, -5f * mv.Y + 1.6f * swing, 0f) * (amt * run) + V3(-13f * fly, 0f, 7f * fly), 0.6f + 0.8f * amt + 1.2f * fly, t + e.Id, 1f, 0.7f);
            BmHang("helm", chest.Turn(V3(0.6f, 0f, 35.4f), -0.06f - 0.34f * coil - 0.62f * fly, 0.60f * coil - 0.44f * fly + 0.1f * run * Mathf.Sin(t * 0.9f + e.Id)), 0.3f);
            BasicPads(chest, 10.6f, 32f, 0f);

            var lance = BmAt(Vector3.Lerp(Vector3.Lerp(V3(5.5f, -9.5f, 22.5f + 1.4f * bob), V3(-5.5f + shake, -9.5f, 21.5f + shake), coil), V3(7f, -6f, 23.5f), fly),
                0.05f * run - 0.03f * coil + 0.03f * swing * amt * run, 0.20f * run + 0.14f * coil + 0.05f * fly);
            BmHang("lance", lance);
            BasicLit("glass", lance, LungerHot, 0.35f + 0.1f * breath + 0.65f * Mathf.Max(coil, Mathf.Max(fly, cool)));
            BmGrip(chest, 1, V3(0f, 9.4f, 31f), lance.At(V3(Mathf.Lerp(6.5f, 0.5f, fly), 0f, 0f)), lance.Way(V3(1f, 0f, 0f)));
            BmGrip(chest, -1, V3(0f, 9.4f, 31f), lance.At(V3(-6f - 3f * fly, 0f, 0f)), lance.Way(V3(1f, 0f, 0f)));
            float jet = Mathf.Max(fly, Mathf.Max(0.55f * coil * coil, 0.16f * amt * run));
            BasicLit("jets", chest, LungerHot, 0.25f + 0.75f * jet, 1f);
            m3Bias = 2f;
            Vector3 back = chest.Way(V3(-0.82f, 0f, -0.57f));
            if (jet > 0.1f)
                for (int s = -1; s <= 1; s += 2)
                    FoeFlame(chest.At(V3(-13f, s * 5.2f, 25.7f)), Vector3.Lerp(back, V3(-1f, 0f, 0f), 0.6f * fly).normalized, 27f * jet * (0.85f + 0.15f * Mathf.Sin(t * (47f + 6f * s) + e.Id)), 1.3f + 1.7f * jet, LungerFlame, LungerHot);
            Vector3 point = lance.At(V3(44f, 0f, 0f)), on = lance.Way(V3(1f, 0f, 0f)), side = lance.Way(V3(0f, 1f, 0f)), high1 = lance.Way(V3(0f, 0f, 1f));
            if (fly > 0.1f)  // the air it splits: four blades of light swept back from its point
                for (int k = 0; k < 4; k++)
                {
                    Vector3 v = side * Mathf.Cos(k * MathX.Tau / 4f + 0.785f) + high1 * Mathf.Sin(k * MathX.Tau / 4f + 0.785f);
                    MsSpike(point + on * 2f, point - on * (17f * fly) + v * (9f * fly), 1.3f * fly, k % 2 == 0 ? LungerHot : LungerFlame, 4);
                }
            m3Bias = 0f;
            mU = unit;
            own.Frame = Time.frameCount;
            return true;
        }

        const float SpinnerReach = 28.6f, SpinnerRing = 21f;  // where its ring's barrels end (BARRELS in basic.py), how high the ring turns
        const float SpinnerStep = 0.27f / 0.11f, SpinnerSixth = MathX.Tau / 6f;  // its spiral, rad a second (SpinnerFire, BasicBrains.cs); from one barrel to the next
        const float SpinnerFast = SpinnerStep + SpinnerSixth / 0.11f;  // the ring at full speed: one barrel on each shot, so a barrel is always where a round leaves
        static readonly Rgba SpinnerHot = new Rgba(1f, 0.92f, 0.62f), SpinnerFlame = new Rgba(1f, 0.58f, 0.16f);

        /// The Spinner: it hangs on its jet, the ring idling round it; in a burst the ring whirls and every round leaves a barrel.
        bool BmSpinner(Enemy e, float t)
        {
            if (!BmBasic("Spinner"))
                return false;
            var own = FoeGunOf(e);
            bool firing = e.Phase == 1;
            float shot = t - own.ShotT, dt = Mathf.Clamp(t - own.TurnT, 0f, 0.1f);
            own.TurnT = t;
            CultEaseFor(e, t, 10f);
            float burst = CultEase(0, V3(firing ? 1f : 0f, 0f, 0f)).x, heat = firing ? 0.5f + 0.5f * Mathf.Sin(t * 26f) : 0f;
            own.Turn += Mathf.Lerp(1.3f, SpinnerFast, burst) * dt;
            if (firing && shot >= 0f && shot < 0.2f)  // onto its rounds: one barrel along each
            {
                float off = MathX.WrapPi((own.Aim + SpinnerFast * (t - own.AimT) - own.Turn) * 6f) / 6f;
                own.Turn += off * (1f - Mathf.Exp(-dt * 60f));
            }
            own.Turn = MathX.WrapPi(own.Turn);
            MsWalk(e, out _, out float amt, out V2 mv);
            float hover = 3.5f + 1.3f * Mathf.Sin(t * 2f + e.Id), lean = 0.13f * mv.X * amt, tip = -0.10f * mv.Y * amt, shake = burst * 0.25f * Mathf.Sin(t * 83f);
            var body = BmBone.Root.Turn(V3(0f, 0f, 16f), lean + 0.05f * burst, 0f, tip, V3(shake, 0f, hover));
            var chest = body.Turn(V3(0f, 0f, 22f), 0.05f + 0.06f * burst, 0.05f * Mathf.Sin(t * 1.1f + e.Id) * (1f - burst));
            BmHang("hips", body);
            BmHang("chest", chest);
            BasicLit("jet", body, SpinnerHot, 0.7f + 0.3f * burst);
            BmHang("helm", chest.Turn(V3(0.6f, 0f, 35.4f), 0.05f + 0.06f * burst, 0.16f * Mathf.Sin(t * 0.8f + e.Id) * (1f - burst)), 0.3f);
            BasicPads(chest, 11f, 32f, -0.12f * burst);

            V2 turn = V2.FromAngle(own.Turn);
            var ring = body.Turn(Vector3.zero, 0f, Mathf.Atan2(turn.Dot(mSide), turn.Dot(mDir)), 0f, V3(0f, 0f, SpinnerRing));
            BmHang("ring", ring);
            BasicLit("glass", ring, SpinnerHot, 0.3f + 0.7f * burst * (0.75f + 0.25f * heat));
            for (int s = -1; s <= 1; s += 2)  // its hands out over the ring, on nothing: the ring is theirs to turn
                BmGrip(chest, s, V3(0f, 9.6f, 31f), body.At(V3(11f + 1.5f * burst, s * (17f + 1.5f * burst), SpinnerRing + 6.2f + 1f * burst + 0.4f * Mathf.Sin(t * 3f + s))), V3(0.9f, -s * 0.4f, 0f));

            Vector3 mid = body.At(V3(0f, 0f, SpinnerRing)), w = MsW(mid);
            own.Tips[0] = new GunTip { Along = SpinnerReach * mU, Z = w.z };
            m3Bias = 2f;
            float under = 9f + 5f * burst;
            FoeFlame(body.At(V3(0f, 0f, 4.6f)), body.Way(V3(-0.25f * amt, 0f, -1f)), under * (0.9f + 0.1f * Mathf.Sin(t * 41f)) * 0.8f, 2.6f + 0.5f * burst, SpinnerFlame, SpinnerHot);
            float flash = Mathf.Clamp01(1f - shot / 0.075f);
            if (shot >= 0f && flash > 0f)
                for (int k = 0; k < 3; k++)  // (on the barrels that fired, as they turn on)
                {
                    float gone = own.Aim + SpinnerFast * (t - own.AimT), off = MathX.WrapPi((gone - own.Turn) * 6f) / 6f;
                    V2 d = V2.FromAngle(gone - off + k * MathX.Tau / 3f);
                    Vector3 way = body.Way(V3(d.Dot(mDir), d.Dot(mSide), 0f)), at = mid + way * SpinnerReach;
                    FoeFlame(at, way, 5f + 11f * flash, 2.7f * flash, SpinnerFlame, SpinnerHot);
                    MsSpike(at - way, at - way + V3(0f, 0f, 8f * flash), 1.7f * flash, SpinnerFlame, 4);
                }
            m3Bias = 0f;
            own.Frame = Time.frameCount;
            return true;
        }

        static readonly Vector3 MortarMouth = new Vector3(23.4f, 0f, 0f);  // on its tube (TUBE in basic.py)
        const float MortarFlash = 0.22f, MortarLoad = 0.55f, MortarLoaded = 1.45f;  // seconds after its shot: the flash is out, a new shell comes off its back, is in the tube
        static readonly Rgba MortarHot = new Rgba(1f, 0.90f, 0.58f), MortarFire1 = new Rgba(1f, 0.55f, 0.20f);

        /// The Mortar: its tube on its shoulder, tipped at the sky; it squats as it winds up, the coils lighting, and the bomb goes off with a kick
        /// that rocks it back; then it takes a shell off its back and loads the next.
        bool BmMortar(Enemy e, float t)
        {
            if (!BmBasic("Mortar"))
                return false;
            var own = FoeGunOf(e);
            float shot = t - own.ShotT, kick = GruntKick(shot, 7f), jolt = GruntKick(shot, 4.5f);
            MsWalk(e, out float swing, out float amt, out V2 mv);
            bool up = e.Winding || shot >= 0f && shot < 0.4f;
            CultEaseFor(e, t, e.Winding ? 12f : 7f);
            float aim = CultEase(0, V3(up ? 1f : 0f, 0f, 0f)).x, wind = CultEase(1, V3(e.Winding ? 1f : 0f, 0f, 0f)).x, breath = Mathf.Sin(t * 1.9f + e.Id * 1.3f);
            float load = shot < MortarLoad || shot > MortarLoaded + 0.25f ? 0f : Mathf.Clamp01((shot - MortarLoad) / (MortarLoaded - MortarLoad));  // the shell's way from the rack to the tube
            float hand = shot < MortarLoad - 0.25f || shot > MortarLoaded + 0.25f ? 0f : Mathf.Clamp01(Mathf.Min((shot - MortarLoad + 0.25f) / 0.25f, (MortarLoaded + 0.25f - shot) / 0.25f));  // off its grip
            float squat = 2.6f * aim + 2.4f * jolt;
            var chest = BmCrew(e, t, 17.6f - squat, 6.2f, V3(0.03f + 0.05f * aim - 0.16f * jolt, -0.26f, 0f), 8f, false);
            BmHang("helm", chest.Turn(V3(0.8f, 0f, 35.2f), -0.10f * aim - 0.08f * jolt, 0.26f + 0.12f * (1f - aim) * Mathf.Sin(t * 0.7f + e.Id), 0.10f, V3(0f, 1.4f, 0f)), 0.3f);
            BasicPads(chest, 12.6f, 31.6f, 0.08f * jolt);

            var gun = chest.Turn(Vector3.zero, -0.62f - 0.16f * aim - 0.10f * kick + 0.03f * swing * amt, 0.26f, 0f, V3(3f - 5f * kick, -13.6f, 45f + 0.2f * breath + 0.15f * wind * Mathf.Sin(t * 47f)));
            BmHang("tube", gun);
            float heat = shot < 0f ? 0f : 0.7f * Mathf.Clamp01(1f - shot / 1.1f);
            BasicLit("glass", gun, MortarHot, 0.2f + 0.8f * Mathf.Max(wind * (0.85f + 0.15f * Mathf.Sin(t * 39f)), Mathf.Max(kick, heat)));
            BmGrip(chest, 1, V3(0f, 10.6f, 31f), gun.At(V3(10f, 1.5f, -7.4f)), gun.Way(V3(0f, 0f, 1f)));
            Vector3 hold = gun.At(V3(-2.2f, 0f, -8.6f)), rack = chest.At(V3(-13.6f, -9.5f, 33f)), breech = gun.At(V3(-16f, 0f, 0f));
            Vector3 carry = Vector3.Lerp(rack, breech, Mathf.SmoothStep(0f, 1f, load)) + V3(-2.5f, -3f, 0f) * (4f * load * (1f - load));
            BmGrip(chest, -1, V3(0f, 10.6f, 31f), Vector3.Lerp(hold, carry, Mathf.SmoothStep(0f, 1f, hand)), Vector3.Lerp(gun.Way(V3(0.2f, 0f, 1f)), gun.Way(V3(0f, 1f, 0f)), hand).normalized);
            if (shot > MortarLoad && load < 1f && load > 0f)
                BmHang("shell", BmBone.Along(carry, Vector3.Lerp(V3(0f, 0f, 1f), gun.Way(V3(1f, 0f, 0f)), load), V3(1f, 0f, 0f)), 0.5f, 0.85f);

            Vector3 at = gun.At(MortarMouth), way = gun.Way(V3(1f, 0f, 0f)), side = gun.Way(V3(0f, 1f, 0f)), high = gun.Way(V3(0f, 0f, 1f));
            MarkFoeTip(e, own, 0, at);
            float flash = Mathf.Clamp01(1f - shot / MortarFlash), big = flash * (2f - flash);
            m3Bias = 2f;
            if (shot >= 0f && flash > 0f)  // a column of fire up out of it, a crown of tongues round its mouth
            {
                FoeFlame(at, way, 34f * big, 5.6f * big, MortarFire1, MortarHot);
                for (int k = 0; k < 7; k++)
                {
                    float r = k * MathX.Tau / 7f + e.Id;
                    MsSpike(at, at + (side * Mathf.Cos(r) + high * Mathf.Sin(r) + way * 0.7f) * (15f * big), 2.4f * big, MortarFire1, 4);
                }
                MsGlow(at.x, at.y, at.z, 13f * big, 13f * big, 13f * big, MortarFire1.WithAlpha(0.28f * flash));
            }
            else if (wind > 0.05f)
            {
                float r = 4.4f * wind * (1f + 0.1f * Mathf.Sin(t * 53f));
                MsGlow(at.x - way.x, at.y - way.y, at.z - way.z, r, r, r, MortarHot.WithAlpha(0.55f * wind));
            }
            m3Bias = 0f;
            own.Frame = Time.frameCount;
            return true;
        }

        static readonly Vector3 ShielderMuzzle = new Vector3(13f, 0f, 0.4f);  // on its gun (SCATTER in basic.py)
        const float ShielderPort = 26f, ShielderFlash = 0.11f, ShielderFan = 0.30f;  // the port's height; seconds; how far its outer shots go to the side (ShielderFire, BasicBrains.cs)
        static readonly Rgba ShielderHot = new Rgba(0.82f, 0.95f, 1f), ShielderFire1 = new Rgba(0.42f, 0.72f, 1f), ShielderDull = new Rgba(0.80f, 0.82f, 0.90f);

        /// The Shielder: it walks behind its wall, its gun through the port; winding up it braces, the slits and the gun's coils lighting. The wall
        /// cracks in three steps, its light going out and a plate hanging loose; then it is gone, and it fights on with the gun in both hands.
        bool BmShielder(Enemy e, float t)
        {
            if (!BmBasic("Shielder"))
                return false;
            var own = FoeGunOf(e);
            bool broken = e.Phase >= Game.ShieldBroken;
            float shot = t - own.ShotT, kick = GruntKick(shot, 11f), jolt = GruntKick(shot, 6f);
            MsWalk(e, out float swing, out float amt, out V2 mv);
            bool up = e.Winding || shot >= 0f && shot < 0.35f;
            CultEaseFor(e, t, e.Winding ? 15f : 8f);
            float aim = CultEase(0, V3(up ? 1f : 0f, 0f, 0f)).x, wind = CultEase(1, V3(e.Winding ? 1f : 0f, 0f, 0f)).x, low = 1f - aim, bare = CultEase(2, V3(broken ? 1f : 0f, 0f, 0f)).x;
            float breath = Mathf.Sin(t * 2f + e.Id * 1.3f), bob = Mathf.Abs(swing) * amt * 1.2f;
            var chest = BmCrew(e, t, 17.4f - 1.4f * aim * (1f - bare), 5.8f, V3(0.12f - 0.06f * bare + 0.06f * aim - 0.10f * jolt, 0.05f + 0.15f * bare, 0f), 8.5f, false);
            BasicLit("lights", chest, ShielderHot, 0.5f + 0.2f * breath + 0.3f * wind);
            BmHang("helm", chest.Turn(V3(0.6f, 0f, 35.4f), -0.08f + 0.05f * bare - 0.10f * jolt, -0.05f - 0.15f * bare + 0.08f * low * Mathf.Sin(t * 0.8f + e.Id)), 0.3f);
            BasicPads(chest, 11.4f, 32f, 0.08f * jolt);

            var port = BmAt(V3(ShielderPortX - 6f * kick - 1.5f * low, 0f, ShielderPort - 0.4f + 0.5f * bob));
            var held = BmAt(V3(13.5f - 1.2f * low - 4f * kick, 4.2f, 24.6f - 2f * low + bob + 0.3f * breath), 0.22f * low - 0.16f * kick, 0.08f * low);
            var gun = broken ? held : port;
            BmHang("gun", gun);
            BasicLit("glass", gun, ShielderHot, 0.25f + 0.75f * Mathf.Max(wind * (0.85f + 0.15f * Mathf.Sin(t * 43f)), kick), 0.3f);
            BmGrip(chest, -1, V3(0f, 9.8f, 31f), gun.At(V3(-2.4f, 0f, -4.6f)), gun.Way(V3(0.17f, 0f, 1f)));
            if (broken)
                BmGrip(chest, 1, V3(0f, 9.8f, 31f), gun.At(V3(5.3f, 0f, -4f)), gun.Way(V3(0.05f, 0f, 1f)));
            else
            {
                var wall = BmBone.Root.Turn(V3(0f, 0f, 4f), -0.02f * jolt + 0.02f * swing * amt, 0f, 0.015f * swing * amt, V3(-0.8f * jolt, 0f, 0.6f * bob + 0.8f * low - 0.8f));
                BmGrip(chest, 1, V3(0f, 9.8f, 31f), wall.At(V3(25.5f, 7f, 25.2f)), V3(0f, 0f, 1f));
                int worn = e.Phase;
                bmTint = Rgba.White.Mix(ShielderDull, worn / 3f);
                float over = MsFront() ? 7f : 0f;  // (from the front it hides the gloves behind it)
                BmHang("plate0", wall, over);
                for (int s = -1; s <= 1; s += 2)
                {
                    var half = s > 0 ? wall : wall.Mirror();
                    var loose = worn >= 3 && s < 0 ? half.Turn(V3(ShielderWall * 0.89f, ShielderWall * 0.45f, 38f), 0f, 0.08f, 0.13f + 0.02f * Mathf.Sin(t * 5f), V3(0.6f, 0.6f, -2.4f)) : half;
                    BmHang("plate1", half, over);
                    BmHang("plate2", loose, over);
                }
                bmTint = Rgba.White;
                float lit = (worn == 0 ? 0.65f : worn == 1 ? 0.5f : worn == 2 ? 0.3f : 0.12f) + 0.35f * wind;
                if (worn >= 2)
                    lit *= Mathf.Sin(t * 23f + e.Id) + Mathf.Sin(t * 37f) > 0.9f ? 0.3f : 1f;  // (it flickers)
                BasicLit("slit0", wall, ShielderHot, lit, over + 0.6f);
                BasicLit("slit1", wall, ShielderHot, lit, over + 0.6f);
                BasicLit("slit1", wall.Mirror(), ShielderHot, worn >= 2 ? 0.4f * lit : lit, over + 0.6f);
                for (int k = 1; k <= Mathf.Min(3, worn); k++)
                    BmHang(k == 1 ? "crack1" : k == 2 ? "crack2" : "crack3", wall, over + 1f);
            }

            Vector3 at = gun.At(ShielderMuzzle), way = gun.Way(V3(1f, 0f, 0f)), side = gun.Way(V3(0f, 1f, 0f));
            MarkFoeTip(e, own, 0, at);
            float flash = Mathf.Clamp01(1f - shot / ShielderFlash), big = flash * (2f - flash);
            m3Bias = MsFront() ? 9f : 2f;
            if (shot >= 0f && flash > 0f)  // five tongues, one along each shot
            {
                for (int k = -2; k <= 2; k++)
                    MsSpike(at, at + (way * Mathf.Cos(k * 0.15f) + side * Mathf.Sin(k * 0.15f)) * ((k == 0 ? 20f : 16f) * big), 2.2f * big, k % 2 == 0 ? ShielderHot : ShielderFire1, 5);
                for (int k = 0; k < 6; k++)
                {
                    float r = k * MathX.Tau / 6f;
                    MsSpike(at, at + (side * Mathf.Cos(r) + V3(0f, 0f, Mathf.Sin(r)) + way * 0.3f) * (10f * big), 1.7f * big, ShielderFire1, 4);
                }
                MsGlow(at.x, at.y, at.z, 7f * big, 7f * big, 7f * big, ShielderFire1.WithAlpha(0.35f * flash));
            }
            else if (wind > 0.05f)
            {
                float r = 1.9f * wind * (1f + 0.15f * Mathf.Sin(t * 53f));
                MsGlow(at.x, at.y, at.z, r, r, r, ShielderHot.WithAlpha(0.85f * wind));
                MsGlow(at.x, at.y, at.z, 2.2f * r, 2.2f * r, 2.2f * r, ShielderFire1.WithAlpha(0.28f * wind));
            }
            m3Bias = 0f;
            own.Frame = Time.frameCount;
            return true;
        }
        const float ShielderWall = 32.5f, ShielderPortX = 22.5f;  // how far ahead its wall stands (SHIELD in basic.py), its gun behind it

        static readonly Vector3 SwarmerHinge = new Vector3(-9f, 0f, 12.6f);  // its jaw's (JAW in basic.py)
        const float SwarmerBite = 0.42f;  // seconds between two bites

        /// The Swarmer: a helmet on two quick legs; it scurries with its jaw chattering, gapes as it closes on you, and snaps when it has you.
        bool BmSwarmer(Enemy e, float t)
        {
            if (!BmBasic("Swarmer"))
                return false;
            var own = FoeGunOf(e);
            float gap = FoeGap(e);
            if (gap < 4f && t - own.ShotT > SwarmerBite)
                own.ShotT = t;
            float bite = t - own.ShotT, snap = bite < 0f || bite > 0.34f ? 0f : bite < 0.07f ? bite / 0.07f : 1f - Mathf.SmoothStep(0f, 1f, (bite - 0.12f) / 0.22f);
            CultEaseFor(e, t, 9f);
            float near = CultEase(0, V3(Mathf.Clamp01(1f - gap / 110f), 0f, 0f)).x, chew = 0.5f + 0.5f * Mathf.Sin(t * 13f + e.Id * 1.7f);
            float open = (0.12f + 0.16f * chew + near * (0.42f + 0.30f * chew)) * (1f - snap);
            MsWalk(e, out float swing, out float amt, out V2 mv);
            float hop = Mathf.Abs(swing) * amt * 2.6f, breath = Mathf.Sin(t * 3f + e.Id);
            var body = BmBone.Root.Turn(V3(0f, 0f, 13f), 0.10f * mv.X * amt + 0.16f * snap - 0.05f * near, 0f, 0.07f * swing * amt - 0.06f * mv.Y * amt, V3(6f * snap - 1.5f * near * (1f - snap), 0f, 5f + hop + 0.4f * breath + 2.5f * open));
            for (int s = -1; s <= 1; s += 2)
            {
                float k = MsFoot(s, 8f, 5f, amt, out float high);
                Vector3 foot = V3(-3f + mv.X * k, s * 9.6f + mv.Y * k, 4f + high);
                foot = BmLimb("thigh", "shin", 5.4f, 7.5f, body.At(V3(-4.5f, s * 8f, 11f)), foot, V3(1f, 0.4f * s, 0f), out _);
                BmHang("boot", BmAt(foot, 0.07f * high, 0.18f * s));
            }
            BmHang("head", body.Turn(SwarmerHinge, -0.42f * open), 0.4f);
            BmHang("jaw", body.Turn(Vector3.zero, 0.62f * open, 0f, 0f, SwarmerHinge));
            own.Frame = Time.frameCount;
            return true;
        }

        /// Could a round of this kind, flying along `ang`, be a shot of `e`'s?
        static bool FoeFires(Enemy e, byte kind, float ang)
        {
            float off = Mathf.Abs(MathX.WrapPi(ang - e.Facing));
            switch (e.Type)
            {
                case EnemyType.Grunt: return kind == Defs.SmallShot && off < GruntFan + 0.3f;
                case EnemyType.Shielder: return kind == Defs.SmallShot && off < ShielderFan + 0.3f;
                case EnemyType.Spinner: return kind == Defs.SmallShot;  // (all round it)
                case EnemyType.Sniper: return kind == Defs.FastShot && off < 0.5f;
                case EnemyType.Mortar: return kind == Defs.MineShot;
            }
            return false;
        }

        /// A foe's round first seen: it left the barrel that points its way, and that is when it fired. False: not a drawn foe's.
        bool FoeShotOf(Bullet b, V2 from, out GunTip tip, out V2 at)
        {
            tip = default(GunTip);
            at = V2.Zero;
            var foeGuns = Guns.Foes;
            if (b.Kind != Defs.SmallShot && b.Kind != Defs.FastShot && b.Kind != Defs.MineShot || b.FromBoss || foeGuns.Count == 0)
                return false;
            Enemy best = null;
            float near = FoeShotNear, ang = b.Vel.Angle;
            foreach (int id in foeGuns.Keys)
            {
                if (!game.Enemies.TryGetValue(id, out var e) || !FoeFires(e, b.Kind, ang))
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
            tip = own.Tips[best.Type != EnemyType.Grunt || Mathf.Abs(side) < GruntFan * 0.5f ? 0 : side > 0f ? 2 : 1];  // (the arena's angles turn the other way from the figure's y)
            V2 f = V2.FromAngle(best.Type == EnemyType.Spinner ? ang : best.Facing);
            at = best.Disp + f * tip.Along + new V2(-f.Y, f.X) * tip.Across;
            if (PvLightBlocked(best.Disp, at))
                return false;  // (its barrel pokes through a wall)
            own.ShotT = game.AnimT;
            own.Aim = ang;
            own.AimT = game.AnimT - (b.Life0 - b.Life);
            tip.Foe = best.Type;
            return true;
        }

        /// How much higher a Mortar's bomb hops as it leaves the tube (`left`: how much of its way from the tip it still has, GunShotLeft).
        static float FoeHop(Bullet b, float left) => b.Kind == Defs.MineShot ? 15f * Mathf.Sin(left * Mathf.PI) : 0f;

        /// Juice.cs, a foe's round first seen: sparks and a puff of smoke off its barrel, and (once a volley) its light on the floor.
        void OnFoeShot(Bullet b, GunShotSeen g)
        {
            V2 dir = b.Vel.Normalized();
            Rgba fire;
            int sparks = 3;
            float speed = 200f, puff = 1f, reach = 0.8f;
            switch (g.Foe)
            {
                case EnemyType.Sniper: fire = SniperFire1; sparks = 7; speed = 260f; reach = 1.1f; break;
                case EnemyType.Spinner: fire = SpinnerFlame; sparks = 1; puff = 0.6f; reach = 0.6f; break;
                case EnemyType.Mortar: fire = MortarFire1; sparks = 10; speed = 230f; puff = 2f; reach = 1.3f; break;
                case EnemyType.Shielder: fire = ShielderFire1; sparks = 2; break;
                default: fire = GruntFire1; break;
            }
            partZ = g.Z;
            Sparks(g.Tip, fire, sparks, speed, 0.12f, 1.1f);
            for (int k = 0; k < (puff > 1.5f ? 5 : 1); k++)
            {
                float life = Rnd(0.35f, 0.55f) * Mathf.Max(1f, 0.7f * puff);
                V2 way = k == 0 ? dir : V2.FromAngle(b.Vel.Angle + k * 1.4f);
                AddPart(new Part { Kind = PDust, Pos = g.Tip + way * 3f, Vel = way * Rnd(26f, 48f), Life = life, Max = life, Size = Rnd(3f, 4.5f) * puff, Col = SmokeCol });
            }
            partZ = 0f;
            if (juiceClock - foeLit > 0.02f || g.Tip.DistanceTo(foeLitAt) > 12f)
                NoteMuzzleLight(g.Tip, fire, MuzzleLightReach * reach);  // LightingLook.cs
            foeLit = juiceClock;
            foeLitAt = g.Tip;
        }
        float foeLit = -9f;
        V2 foeLitAt;

        const float FoeShotNear = 16f;  // px: how far from its shooter's edge a round may start and still be theirs (a guest sees it a little late)
    }
}
