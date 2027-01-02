using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Arena;

// The weapon damage audit (report, not a test): what each weapon does to one enemy, a boss, a tight pack and a loose crowd, with Fire alone and with its Alt as often as it comes back.
static partial class Program
{
    // Where the enemies stand from the middle one. All are held in place, dazed, and never die.
    static readonly Dictionary<string, V2[]> AuditFights = new Dictionary<string, V2[]>
    {
        ["solo"] = new[] { V2.Zero },
        ["boss"] = new[] { V2.Zero },
        ["pack"] = new[] { V2.Zero, new V2(38f, 24f), new V2(36f, -26f), new V2(-8f, 44f), new V2(-6f, -46f) },
        ["crowd"] = new[] { V2.Zero, new V2(0f, 120f), new V2(0f, -120f), new V2(115f, 60f), new V2(115f, -60f), new V2(200f, 0f) },
    };

    // ShowcaseAlt would hand these what their Alt spends; here they have to earn it, so the key is just tapped.
    static readonly HashSet<WeaponId> AuditEarnsAlt = new HashSet<WeaponId> { WeaponId.TwinRifle, WeaponId.Railgun, WeaponId.Scattergun, WeaponId.BoneGuard, WeaponId.WolfWhistle, WeaponId.IronFist, WeaponId.StasisGun,
        WeaponId.VectorBlade, WeaponId.SpriteStaff, WeaponId.Censer, WeaponId.Quarterstaff, WeaponId.SanguineOrb, WeaponId.Lightbringer, WeaponId.TwinTessen, WeaponId.DragonFangKunai, WeaponId.Stonespear };

    // run.sh 1 1 weaponaudit [kit=<0-7>] [only=<WeaponId>]: a line per weapon, damage a second:
    //   AUDIT|class|role|weapon|solo|boss|pack|crowd|solo+alt|boss+alt|pack+alt|crowd+alt
    static void WeaponAuditReport(float dt, int kit, string only)
    {
        for (int k = 0; k < Defs.KitCount; k++)
            for (int r = 0; r < 3; r++)
            {
                if (kit >= 0 && k != kit)
                    continue;
                for (int wi = 0; wi < Defs.WeaponLimit((Role)r, (Kit)k); wi++)
                    if (!Defs.WeaponGap((Role)r, (Kit)k, wi))
                        AuditWeapon(dt, (Kit)k, (Role)r, wi, Defs.Weapon((Role)r, (Kit)k, wi), CallingId.None, only);
                if ((Kit)k == Kit.Soldier)
                    for (var c = CallingId.SiegeCannon; c <= CallingId.ShoulderMinigun; c++)
                        if (Game.CallingRole(c) == (Role)r)
                            AuditWeapon(dt, (Kit)k, (Role)r, 0, null, c, only);
            }
    }

    static void AuditWeapon(float dt, Kit kit, Role role, int index, WeaponDef weapon, CallingId call, string only)
    {
        string name = weapon != null ? weapon.Id.ToString() : call.ToString();
        if (only != "" && name != only)
            return;
        bool charge = weapon != null && Game.ChargeWeapon(weapon.Id) || call == CallingId.Railspike;
        float[] holds = charge ? new[] { 0.3f, 0.6f, 0.9f, 1.2f } : name == "ChainLight" ? new[] { 0f, 2.2f } : new[] { 0f };
        float[] dists = weapon != null && weapon.Melee ? new[] { 0f } : new[] { 0.3f, 0.55f, 0.85f };
        var fire = new List<float>(); var both = new List<float>(); var at = new List<string>();
        foreach (var fight in AuditFights.Keys)
        {
            float best = 0f, hold = 0f, dist = 0f;
            foreach (float h in holds)
                foreach (float d in dists)
                {
                    float v = AuditRun(dt, kit, role, index, call, fight, h, d, false, 10f);
                    if (v > best) { best = v; hold = h; dist = d; }
                }
            fire.Add(best); at.Add(string.Format("{0}s@{1}", hold, dist));
            both.Add(AuditRun(dt, kit, role, index, call, fight, hold, dist, true, 20f));
        }
        Console.WriteLine("AUDIT|{0}|{1}|{2}|{3}|{4}|{5}", kit, role, name, string.Join("|", fire.Select(v => v.ToString("0"))), string.Join("|", both.Select(v => v.ToString("0"))), string.Join(" ", at));
    }

    static float AuditRun(float dt, Kit kit, Role role, int index, CallingId call, string fight, float hold, float dist, bool alt, float secs)
    {
        const BindingFlags inst = BindingFlags.NonPublic | BindingFlags.Instance;
        Game.SeedForTests(7000 + NameSeed(kit + role.ToString() + index + call) % 100000);
        var host = new Session { AutoStart = 1, StartWave = 3 };
        for (int tries = 0; !host.Host(nextPort++, "A", role, index, 0, kit); tries++)
            if (tries >= 200)
                throw new Exception("weaponaudit: no free port near " + nextPort);
        host.StartMatch();
        var g = host.Game;
        for (int i = 0; i < 300 && !g.Running; i++) { host.Poll(); g.FixedStep(dt, new PlayerInput()); }
        var me = g.Players[1];
        g.DevSetGod(1, true);
        g.DevSetLayout(LayoutId.Open);
        if (call != CallingId.None)
        {
            me.Taken.Clear();
            g.GrantUpgrade(1, Array.FindIndex(Upgrades.All, u => u.Calling == call && u.CallingTier == 1));
            if (Game.WayOf(call) == Game.CallingWay.SecondSlot)
                typeof(Game).GetMethod("DoSwap", inst).Invoke(g, new object[] { me });
        }
        var weapon = me.Weapon;
        bool mount = Game.WayOf(call) == Game.CallingWay.AutoFire && call != CallingId.None;
        foreach (var e in g.Enemies.Values) e.Hp = 0f;
        for (int f = 0; f < 3; f++) { host.Poll(); g.FixedStep(dt, new PlayerInput()); }
        V2 mid = new V2(800f, 450f);
        var spots = AuditFights[fight];
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", inst);
        var foes = spots.Select(s => (Enemy)spawn.Invoke(g, new object[] { fight == "boss" ? EnemyType.Thunderhead : EnemyType.Brute, mid + s, 0f, 0, false })).ToArray();
        foreach (var e in foes) { e.MaxHp = e.Hp = 1e6f; e.SpawnT = 0f; }
        float reach = mount ? 150f : weapon.Melee ? Game.MeleeRange(weapon.Id) * 0.7f + foes[0].Radius : Math.Max(60f, Math.Min(440f, g.WeaponRange(me) * dist));
        V2 from = mid - new V2(reach, 0f);
        float dealt = 0f;
        var last = foes.Select(e => e.Hp).ToArray();
        int settle = 120, frames = settle + (int)(secs / dt + 0.5f);
        for (int f = 0; f < frames; f++)
        {
            float t = f * dt;
            if (g.Layout != LayoutId.Open) g.DevSetLayout(LayoutId.Open);
            for (int j = 0; j < foes.Length; j++)
            {
                var e = foes[j];
                if (f >= settle) dealt += Math.Max(0f, last[j] - e.Hp);
                e.Hp = last[j] = 1e6f;
                if (!g.Enemies.ContainsKey(e.Id)) g.Enemies[e.Id] = e;
                e.Pos = mid + spots[j]; e.DazeT = 1f; e.FireT = 99f;
            }
            foreach (var e in g.Enemies.Values) if (Array.IndexOf(foes, e) < 0) e.Hp = 0f;
            foreach (var b in g.Bullets.Values.Where(b => Defs.IsEnemyShot(b.Kind)).ToList()) g.Bullets.Remove(b.Id);
            if (!weapon.Melee && !alt || f % 30 == 0) me.Pos = from;
            bool pull = true, key = false;
            if (hold > 0f) pull = f % (int)((hold + 0.05f) / dt + 1f) < hold / dt;
            if (weapon.Id == WeaponId.ImpCaller) pull = f % 180 < 132 ? f % 12 < 4 : f % 180 >= 138 && f % 180 < 174;
            if (weapon.Id == WeaponId.Revolver) pull = f % 15 < 3;
            if (weapon.Id == WeaponId.SlugBreacher && g.SlugAway(me)) pull = g.SlugComing(me, 130f);
            if (weapon.Id == WeaponId.HeartFlail) pull = f % 30 < 4;  // clicked: held it only spins
            if (mount) pull = false;
            V2 aim = spots.Length > 1 && fight == "crowd" ? foes[f / 45 % foes.Length].Pos : mid;  // (a crowd: one after the other)
            if (alt)
                key = AuditEarnsAlt.Contains(weapon.Id) ? f % 60 < 2 : ShowcaseAlt.Held(g, me, t, dt);
            g.State = MatchState.Fighting;
            host.Poll();
            g.FixedStep(dt, new PlayerInput { Fire = pull, WeaponAction = key, AimAt = aim });
        }
        host.Leave("");
        return dealt / secs;
    }
}
