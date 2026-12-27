using System;

namespace Arena
{
    /// MOCK ONLY (previews of the Soldier gun shuffle; Tools/Preview/gunmock.sh sets GunMock, nothing in the game does): 0 off,
    /// 1 Twin Rifle whose streams meet on the first enemy in line, 2 Twin Rifle with parallel streams, both with a magazine and a reload,
    /// 3 the DPS's Twin Pistols, 4 the Healer's SMG as a held spray, 5 the Healer's SMG in bursts.
    public partial class Game
    {
        public static int GunMock;
        public const int MockMag = 32, MockBurst = 5;
        public const float MockReload = 0.9f, MockTwinDamage = 6f, MockParallelGap = 24f, MockBurstGap = 0.05f, MockBurstPause = 0.26f, MockPistolDamage = 14f, MockPistolGap = 0.13f;
        public int MockShots;  // fired since the last reload (or burst)

        public static bool MockTwin(Player p) => (GunMock == 1 || GunMock == 2) && p.Weapon.Id == WeaponId.TwinRifle;

        /// 0 when not reloading, else how far through it (0..1).
        public static float MockReloadAt(Player p) => MockTwin(p) && p.FireCd > 0.2f ? 1f - p.FireCd / MockReload : 0f;

        /// After a volley (FirePlayer): the magazine or the burst runs down, and the last round waits for longer.
        void MockFired(Player p)
        {
            if (MockTwin(p) && ++MockShots >= MockMag) { MockShots = 0; p.FireCd = MockReload; }
            if (GunMock == 3) p.FireCd = MockPistolGap;
            if (GunMock == 5) { MockShots++; p.FireCd = MockShots % MockBurst == 0 ? MockBurstPause : MockBurstGap; }
        }

        /// Where the streams meet: the first enemy they would run into, else your cursor.
        public float MockMeet(Player p)
        {
            float d = Math.Max(TwinCrossMin, Math.Min(p.Weapon.Speed * p.Weapon.Life, p.AimAt.DistanceTo(p.Pos)));
            V2.Axes(p.Aim, out V2 v, out V2 side);
            foreach (var e in Enemies.Values)
            {
                V2 to = e.Pos - p.Pos;
                if (to.Dot(v) > 40f && to.Dot(v) < d && Math.Abs(to.Dot(side)) < e.Radius + 12f) d = to.Dot(v);
            }
            return d;
        }

        void MockFireTwin(Player p, float aim, V2 muzzle, float dmg)
        {
            var w = p.Weapon;
            V2.Axes(aim + Rand(-TwinRifleSpread, TwinRifleSpread), out V2 v, out V2 side);
            float gap = GunMock == 2 ? MockParallelGap : TwinBarrelGap;
            V2 meet = p.Pos + v * MockMeet(p);
            for (int i = -1; i <= 1; i += 2)
            {
                V2 from = p.Pos + v * (p.Def.BodyR + TwinMuzzleOut) + side * (i * gap * 0.5f);
                SpawnBullet(Defs.DpsShot, from, (GunMock == 2 ? v : (meet - from).Normalized()) * w.Speed, 0f, w.Life, MockTwinDamage * dmg, p.Id);
            }
        }

        void MockFireSmg(Player p, float aim, V2 muzzle, float dmg)
        {
            var w = p.Weapon;
            float spray = GunMock == 4 ? 0.2f - 0.13f * p.SpinUp : 0.12f;
            var b = SpawnBullet(Defs.HealerShot, muzzle, V2.FromAngle(aim + Rand(-spray, spray)) * w.Speed, 0f, w.Life, (GunMock == 4 ? 3f * (1f + SmgSpinDamage * p.SpinUp) : 5.5f) * dmg, p.Id);
            b.Sheds = 0.08f;
        }
    }
}
