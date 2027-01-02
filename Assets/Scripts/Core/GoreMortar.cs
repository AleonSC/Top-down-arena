using System;
using System.Collections.Generic;

namespace Arena
{
    /// When each of the Gore Mortar's presses and shells does what, in seconds: read by the rules below and by the look (Game/Views/Models/GoreMoves.cs).
    public static class GoreMotion
    {
        public const int Glob = 1, Bone = 2, Heart = 3, Broken = 0;  // the chain's steps; Broken takes the last press back
        /// From a press to the mortar going off, and to the next press (both at fire rate 1). [step - 1]
        public static readonly float[] Wind = { 0.28f, 0.38f, 0.58f }, Next = { 0.6f, 0.82f, 1.05f };
        public const float BoneFall = 0.16f, BoneEach = 0.014f, BoneHigh = 104f;  // from the burst to the first bone in the floor, between two, and how high up it bursts
        public static readonly float[] Beats = { 0.18f, 0.4f };   // the heart, from its landing
        public const float Burst = 0.63f, DrinkEnd = 0.61f;       // ...it bursts; the pools it drank are in it
        public const float Tail = 1.9f;                           // how long the look goes on after the last of it

        /// How long a shell is in the air: the glob and the heart till they land, the bone till it bursts overhead.
        public static float Flight(int step, float dist) => (0.24f + 0.33f * dist / Game.GoreFar) * (step == Bone ? 0.75f : 1f);

        /// From a shell's landing to the last of what it does.
        public static float After(int step, int bones) => step == Glob ? 0f : step == Heart ? Burst : BoneFall + BoneEach * bones;
    }

    /// The Gore Mortar (Tank Hemomancer): Three Shells (picked from Docs/GoreMortarRework.md). Each press of Fire, or Fire held, tears the next shell out of himself and lobs it
    /// at the cursor, over whoever is in the way; each costs ClotCost of his max health (never below the blood floor):
    ///   - the Glob bursts on them (GoreGlobR) and leaves a slowing pool;
    ///   - the Bone bursts overhead, and GoreBones bones come down all over the spot: GoreBoneHits at most on each enemy, pinning it GorePin s;
    ///   - the Heart beats twice, each beat pulling them in and drinking his pools there, then bursts (GoreHeartR), throws them up and leaves a pool of its own.
    /// The step is in Player.Combo, as the Twin Blades'; GoreWindow s without a press and it starts over at the Glob. It's aimed as it goes off, not at the press. A parry
    /// drops the one he's loading, free, and the chain keeps its place.
    /// Nothing of it is in the snapshot but the pools: FxKind.MortarWind tells of a press, FxKind.MortarShell of a shell leaving.
    public partial class Game
    {
        /// Its entry (HemomancerWeapons, Hemomancer.cs): its numbers, its place in the lobby and its text.
        static WeaponDef GoreMortarDef() => new WeaponDef
        {
            Damage = 27f, FireInterval = 0.82f, BotRange = 380f,
            Id = WeaponId.GoreMortar, Kit = Kit.Hemomancer, Role = Role.Tank, Choice = 1,
            BotAlt = GoreMortarBotAlt,
            Range = (g, p, w, x) => GoreReach(p),
            Name = "Gore Mortar",
            Desc = "Primary Fire: Three Shells, lobbed at your cursor for 3% health each: a glob that leaves a slowing pool, a bone that rains spikes and pins, a heart that pulls them in, then bursts and throws them.\n\nAlternative Fire: Red Leap, blast off the floor, shell your landing spot, then crash down on them: throws and taunts (9 s cooldown).",
            ExtraDesc = "+1 glob, +4 bones, and the heart bursts 15% harder",
            AreaDesc = "every blast and pool 25% wider",
        };

        /// Its upgrade card (HemomancerCards, Hemomancer.cs).
        static UpgradeDef GoreMortarCard() => new UpgradeDef { Rarity = Rarity.Rare, Weapons = new[] { WeaponId.GoreMortar }, MaxStacks = 2, Name = "Deep Pool", Desc = "The Gore Mortar's pools are 30% bigger and last 2 s longer",
            Apply = s => { s.PoolSizeMult += 0.3f; s.PoolBonusTime += 2f; } };

        /// What its ground does (Kits.Zones).
        internal static ZoneDef BloodPoolZone() => new ZoneDef { Name = "Blood Pool", Color = new Rgba(0.6f, 0.05f, 0.12f), Slow = 0.4f };  // a Gore Mortar's

        public const float PoolCongeal = 1f;  // (each weapon's main reach, speed and damage are in Defs)

        public const float GoreNear = 90f, GoreFar = 520f, GoreWindow = 0.8f, GoreGlobR = 70f, GoreBoneR = 74f, GoreHeartR = 110f, GorePin = 1f;
        public const int GoreBones = 13, GoreBoneHits = 3;
        public const float ClotPoolRadius = 130f, ClotGlobPool = 100f, ClotPoolTime = 4f, ClotCost = 0.03f;  // the Heart's pool (and the Red Leap's), the Glob's
        /// Each hit against the weapon's Damage (27): 27, 8 a bone, 60.
        public static readonly float[] GoreMult = { 1f, 8f / 27f, 60f / 27f };
        const float GoreFan = 0.2f, GoreMore = 0.15f, GoreBoneTouch = 22f, GorePull = 0.2f, GoreDrink = 0.55f, GoreGlobShove = 14f, GoreShove = 66f, GoreAir = 0.6f;
        const int GoreBonesMore = 4;

        /// Host: a press whose shell hasn't gone yet.
        class GoreWind
        {
            public int Owner, Step, Extra;
            public float Left, Dmg;
            public bool Free;  // (an ability fires it: no health, and nothing of the player's own takes it back)
        }

        /// Host: a shell, from the mouth to the last of what it does.
        class GoreShell
        {
            public int Owner, Step, Bones, Done;  // (Done: bones landed, or beats)
            public float T, Land, Dmg, R, PoolR, PoolT;
            public V2 At;
            public bool Down, Hit;
            public readonly Dictionary<int, int> Had = new Dictionary<int, int>();        // bones in each enemy
            public readonly Dictionary<int, float> Drunk = new Dictionary<int, float>();  // the pools it drinks: how big each was
        }

        readonly List<GoreWind> goreWinds = new List<GoreWind>();
        readonly List<GoreShell> goreShells = new List<GoreShell>();
        static Rgba GoreRed => Defs.BulletColor(Defs.ClotShot);

        /// How far he can lob one (Velocity Rounds: farther).
        public static float GoreReach(Player p) => GoreFar * p.Stats.ShotSpeedMult;
        public static float GoreRadius(Player p, int step) => (step == GoreMotion.Heart ? GoreHeartR : step == GoreMotion.Bone ? GoreBoneR : GoreGlobR) * AreaMult(p);

        /// Where a shell fired now would land: the cursor, no nearer than GoreNear and no farther than it goes.
        public V2 GoreSpot(Player p, V2 aimAt)
        {
            V2 d = aimAt - p.Pos;
            V2 dir = d.Length > 1f ? d.Normalized() : V2.FromAngle(p.Aim);
            return ClampToArena(p.Pos + dir * Math.Max(GoreNear, Math.Min(GoreReach(p), d.Length)), 8f);
        }

        /// Where bone `i` of `n` comes down, from the middle of a spot `r` across: a sunflower's seeds.
        public static V2 GoreBoneAt(int i, int n, float r)
        {
            V2 d = V2.FromAngle(i * 2.39996f) * (r * (0.16f + 0.84f * (float)Math.Sqrt((i + 0.5f) / n)));
            return new V2(d.X, d.Y * 0.9f);
        }

        /// FxKind.MortarShell's Radius: whose, which step, and how many bones are in it.
        static float GorePack(int owner, int step, int bones) => owner * 1000 + step * 100 + Math.Min(99, bones);
        public static void GoreUnpack(float packed, out int owner, out int step, out int bones)
        {
            int n = (int)(packed + 0.5f);
            owner = n / 1000; step = n / 100 % 10; bones = n % 100;
        }

        /// Host: one press of Fire (FireBloodWeapon). `extra`: extra projectiles, and Barrage's copies.
        void FireGoreMortar(Player p, float dmg, int extra)
        {
            int last = TwinBladesMotion.StepOf(p.Combo), step = casting ? GoreMotion.Glob : last >= 1 && last < 3 && p.ComboT > 0f ? last + 1 : 1;
            float pace = casting ? 1f : FireRate(p), wind = GoreMotion.Wind[step - 1] / pace;
            goreWinds.Add(new GoreWind { Owner = p.Id, Step = step, Extra = extra, Left = wind, Free = casting, Dmg = p.Weapon.Damage * dmg * HomingCost(p) * (casting && !firingWeapon ? castPower : 1f) });
            if (casting)
                return;
            p.Combo = ((((p.Combo >> 3) + 1) & 31) << 3) | step;
            p.FireCd = GoreMotion.Next[step - 1] / pace;
            p.ComboT = p.FireCd + GoreWindow;
            p.Run.ShotsFired++;
            BroadcastFx(FxKind.MortarWind, p.Pos, new V2(p.Id, step), GoreRed, wind, wind + 0.5f, step == GoreMotion.Bone ? Sfx.GoreRib : step == GoreMotion.Heart ? Sfx.GoreHeartOut : Sfx.None);
        }

        /// Host, every tick: shells loading, flying and doing their work.
        void TickGoreMortar(float dt)
        {
            if (goreWinds.Count == 0 && goreShells.Count == 0)
                return;
            string src = CreditTo("weapon");
            for (int i = goreWinds.Count - 1; i >= 0; i--)
            {
                var w = goreWinds[i];
                Player p;
                if (!Players.TryGetValue(w.Owner, out p) || p.Downed || !w.Free && p.Weapon.Id != WeaponId.GoreMortar)
                    goreWinds.RemoveAt(i);
                else if ((w.Left -= dt) <= 0.0001f)
                {
                    goreWinds.RemoveAt(i);
                    GoreFires(p, w);
                }
            }
            for (int i = goreShells.Count - 1; i >= 0; i--)
            {
                var s = goreShells[i];
                Player p;
                s.T += dt;
                if (!Players.TryGetValue(s.Owner, out p) || s.T >= s.Land && GoreWorks(p, s))
                    goreShells.RemoveAt(i);
            }
            dmgSrc = src;
        }

        /// The mortar goes off: paid for, and on its way.
        void GoreFires(Player p, GoreWind w)
        {
            if (!w.Free)  // (it's his own flesh; extra ones come free)
            {
                float paid = PayHealth(p, p.MaxHp * ClotCost, p.Weapon.Name);
                if (paid >= 1f)
                    BroadcastFx(FxKind.Bleed, p.Pos, new V2(p.Id, 0f), new Rgba(0.85f, 0.12f, 0.2f), paid, 0.55f, Sfx.None);
            }
            bool glob = w.Step == GoreMotion.Glob;
            V2 to = GoreSpot(p, p.AimAt) - p.Pos;
            for (int i = 0, n = glob ? 1 + w.Extra : 1; i < n; i++)
            {
                V2 at = ClampToArena(p.Pos + V2.FromAngle(Fanned(to.Angle, i, n, GoreFan)) * to.Length, 8f);
                var s = new GoreShell
                {
                    Owner = p.Id, Step = w.Step, At = at, R = GoreRadius(p, w.Step), Land = GoreMotion.Flight(w.Step, at.DistanceTo(p.Pos)),
                    Bones = w.Step == GoreMotion.Bone ? GoreBones + GoreBonesMore * w.Extra : 0,
                    Dmg = w.Dmg * GoreMult[w.Step - 1] * (w.Step == GoreMotion.Heart ? 1f + GoreMore * w.Extra : 1f),
                    PoolR = (glob ? ClotGlobPool : ClotPoolRadius) * AreaMult(p) * p.Stats.PoolSizeMult, PoolT = ClotPoolTime + p.Stats.PoolBonusTime,  // (Deep Pool)
                };
                goreShells.Add(s);
                BroadcastFx(FxKind.MortarShell, p.Pos, at, GoreRed.WithAlpha(Math.Min(1f, s.R / 400f)), GorePack(p.Id, w.Step, s.Bones), s.Land + GoreMotion.After(w.Step, s.Bones) + GoreMotion.Tail, i == 0 ? Sfx.GoreMortarLob : Sfx.None);
            }
        }

        /// A shell that's there. True: it's done.
        bool GoreWorks(Player p, GoreShell s)
        {
            bool first = !s.Down;
            float t = s.T - s.Land;
            s.Down = true;
            if (s.Step == GoreMotion.Glob)
            {
                GoreBlast(p, s, GoreGlobShove, 0f, Sfx.GoreSplat);
                return true;
            }
            if (s.Step == GoreMotion.Bone)
            {
                if (first)
                    BroadcastSound(Sfx.GoreBones);
                while (s.Done < s.Bones && t >= GoreMotion.BoneFall + GoreMotion.BoneEach * s.Done)
                    BoneLands(p, s, s.At + GoreBoneAt(s.Done++, s.Bones, s.R));
                return s.Done >= s.Bones;
            }
            if (first)
            {
                BroadcastSound(Sfx.GoreHeartLand);
                foreach (var z in Zones.Values)
                    if (z.Kind == ZoneKind.BloodPool && z.Owner == p.Id && z.Pos.CloserThan(s.At, z.Radius + s.R * 0.5f))
                        s.Drunk[z.Id] = z.Radius;
            }
            while (s.Done < GoreMotion.Beats.Length && t >= GoreMotion.Beats[s.Done])
            {
                s.Done++;
                BroadcastSound(Sfx.GoreHeartBeat);
                foreach (var e in FoesInCircle(s.At, s.R, by: p.Id))
                    if (!Targetable(e) || e.Stand != null)
                        continue;
                    else if (Heavy(e))
                        RockBack(e, (s.At - e.Pos) * GorePull);
                    else if (!StaysDown(e))
                        KnockEnemy(e, (s.At - e.Pos) * GorePull);
            }
            float k = MathX.Clamp01((t - GoreMotion.Beats[0]) / (GoreMotion.DrinkEnd - GoreMotion.Beats[0]));
            bool over = t >= GoreMotion.Burst;
            foreach (var q in s.Drunk)
            {
                Zone z;
                if (!Zones.TryGetValue(q.Key, out z))
                    continue;
                if (over)
                    Zones.Remove(z.Id);
                else
                    z.Radius = q.Value * (1f - GoreDrink * k);
            }
            if (over)
                GoreBlast(p, s, GoreShove, GoreAir, Sfx.GoreHeartBurst);
            return over;
        }

        /// The Glob and the Heart going off: everyone there hurt and thrown out (`air` s up), and a pool.
        void GoreBlast(Player p, GoreShell s, float shove, float air, Sfx sound)
        {
            BroadcastSound(sound);
            foreach (var e in FoesInCircle(s.At, s.R, by: p.Id))
            {
                if (!Targetable(e))
                    continue;
                GoreHurts(p, s, e);
                if (e.Hp <= 0f)
                    continue;
                PushFoeFrom(e, s.At, shove);
                if (Heavy(e))
                    continue;
                if (air > 0f)
                    Launch(e, air, true);
            }
            PropBlast(s.At, s.R, p.Id);
            GateLockBlast(s.At, s.R, p.Id);  // Warden.cs
            AddZone(ZoneKind.BloodPool, p, s.At, s.PoolR, s.PoolT);
        }

        void BoneLands(Player p, GoreShell s, V2 at)
        {
            foreach (var e in FoesInCircle(at, GoreBoneTouch * AreaMult(p), by: p.Id))
            {
                int had;
                if (!Targetable(e) || s.Had.TryGetValue(e.Id, out had) && had >= GoreBoneHits)
                    continue;
                s.Had.TryGetValue(e.Id, out had);
                s.Had[e.Id] = had + 1;
                GoreHurts(p, s, e);
                if (had == 0 && e.Hp > 0f && !Heavy(e) && e.Stand == null)
                    Slow(e, GorePin, 0f);
            }
            if (s.Done % 4 == 1)
                PropBlast(at, GoreBoneTouch, p.Id);
        }

        void GoreHurts(Player p, GoreShell s, Enemy e)
        {
            if (!s.Hit)
                p.Run.ShotsHit++;  // (one hit a shell, however many it touches)
            s.Hit = true;
            HurtEnemy(e, s.Dmg, p.Id);
            ModHit(e, p.Id, s.Dmg, Defs.ClotShot, AwayFrom(e.Pos, s.At, V2.FromAngle(p.Aim)));  // weapon mods ride it
        }

        /// A parry, or the Red Leap: the shell he's loading is dropped, unpaid, and the chain keeps its place.
        void ResetGoreMortar(Player p)
        {
            for (int i = goreWinds.Count - 1; i >= 0; i--)
            {
                var w = goreWinds[i];
                if (w.Owner != p.Id || w.Free)
                    continue;
                goreWinds.RemoveAt(i);
                p.Combo = (p.Combo & ~7) | (w.Step - 1);
                BroadcastFx(FxKind.MortarWind, p.Pos, new V2(p.Id, GoreMotion.Broken), GoreRed, 0f, 0.1f, Sfx.None);
            }
        }

        /// A Gore Mortar's pool sets: it crusts over with a thump (only the look: enemies in it are slowed, never stuck).
        void CongealPool(Zone z)
        {
            z.Congealed = true;
            BroadcastFx(FxKind.Ring, z.Pos, z.Def.Color, z.Radius, 0.3f, Sfx.None);
        }
    }
}
