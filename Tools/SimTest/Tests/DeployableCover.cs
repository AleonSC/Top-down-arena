using System.Linq;
using System;
using System.Collections.Generic;
using Arena;

// Deployable Cover (DeployableCover.cs), the Tank Soldier's 4th choice: the table (two charges, 12 s); the key raising a row of seven plates, the middle
// one first, each throwing whoever stands there once; the key again marching it on, twice, for nothing, and then a new row; enemy shots
// stopping on a plate and wearing that one; enemies kept off; your own shots passing; plates left out where a wall or a crate is, and the key doing
// nothing with no room; two rows at most; a guest's row and march reaching the host, and everyone seeing them; folding as the wave ends; mastery and its card.
static partial class Program
{
    static void DeployableCoverTest(float dt)
    {
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var hostAbility = typeof(Game).GetMethod("HostAbility", flags);
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var shoot = typeof(Game).GetMethod("SpawnBullet", flags);
        const int N = Game.CoverPlates, Mid = N / 2;

        var def = Upgrades.Ability(AbilityId.DeployableCover);
        Check(def.Name == "Deployable Cover" && def.Choice == AbilityDef.Fourth && def.Kit == Kit.Soldier && def.Role == Role.Tank && def.Cooldown == 12f && def.ExtraCharges == 1,
            "Deployable Cover: a 12 s, two-charge Tank Soldier 1st ability on the 4th key");
        Check(Upgrades.AbilityLimit(Role.Tank, Kit.Soldier) == 4 && Upgrades.FirstAbility(Role.Tank, Kit.Soldier, 3) == AbilityId.DeployableCover
            && Upgrades.FirstAbility(Role.Tank, Kit.Soldier, 2) == AbilityId.Bulldoze, "the Tank Soldier's 4th key is Deployable Cover; its first three are unchanged");

        int port = nextPort++;
        var host = HostAs(new Session { AutoStart = 2, StartWave = 3 }, port, false, "Tank", Role.Tank, 0, 3, Kit.Soldier);
        var client = JoinAs(port, false, "Friend", Role.Tank, 0, 3, Kit.Soldier);
        WaitForGame(host, client, dt);
        var g = host.Game; var cg = client.Game;
        Run(new[] { host, client }, dt, 6, () => g.State == MatchState.Fighting);
        var me = g.Players[1];
        int cid = cg.MyId;
        var cme = g.Players[cid];
        Check(me.Slots[0].Id == AbilityId.DeployableCover && me.Slots[0].MaxCharges == 2 && cg.Players[1].Slots[0].Id == AbilityId.DeployableCover,
            "the 4th choice reaches the run as the 1st ability, with two charges");
        g.DevSetGod(1, true); g.DevSetGod(cid, true);

        V2 mePos = new V2(400f, 450f), cPos = new V2(400f, 800f);
        var hin = new PlayerInput { AimAt = new V2(900f, 450f) };
        var cin = new PlayerInput { AimAt = new V2(900f, 800f) };
        var spots = new Dictionary<Enemy, V2>();
        Func<EnemyType, V2, bool, Enemy> make = (type, at, pinned) =>
        {
            var e = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false });
            e.Hp = e.MaxHp = 1e6f; e.SpawnT = 0f; e.FireT = 99f;
            if (pinned) spots[e] = at;
            return e;
        };
        Action<float> step = secs =>
        {
            for (int f = 0; f < Math.Max(1, (int)Math.Round(secs / dt)); f++)
            {
                foreach (var kv in spots) kv.Key.Pos = kv.Value;
                foreach (var e in g.Enemies.Values) e.FireT = 99f;
                me.Pos = mePos; cme.Pos = cPos;
                if (cg.Players.ContainsKey(cid)) cg.Players[cid].Pos = cPos;
                host.Poll(); client.Poll();
                g.FixedStep(dt, hin); cg.FixedStep(dt, cin);
            }
        };
        Action press = () => { hin.Ability = true; step(0f); hin.Ability = false; step(0f); };
        Action fill = () => { me.Slots[0].Charges = 2; me.Slots[0].Timer = 0f; };
        Action reset = () =>
        {
            g.Enemies.Clear(); spots.Clear(); g.Bullets.Clear(); g.Effects.Clear(); g.Zones.Clear(); g.Props.Clear();
            fill(); me.MasteryXp.Remove(AbilityId.DeployableCover);
            make(EnemyType.Grunt, new V2(1500f, 900f), true);  // out of the way, so the wave goes on
            step(0.6f);
        };
        Func<List<Zone>> covers = () => g.Zones.Values.Where(z => z.Kind == ZoneKind.Cover && z.T > 0f).OrderBy(z => z.Id).ToList();
        Func<Zone, int> standing = z => Enumerable.Range(0, N).Count(i => Game.CoverStands(z, i, out V2 q0, out float q1));
        Action<V2, V2, float> shot = (from, vel, dmg) => shoot.Invoke(g, new object[] { Defs.SmallShot, from, vel, 0f, 6f, dmg, 0, false, 0f });

        // --- The key: a row ahead, from the middle out; whoever is there is thrown, once.
        g.DevSetLayout(LayoutId.Open);
        reset();
        V2 spot = mePos + new V2(Game.CoverAhead, 0f);
        var grunt = make(EnemyType.Grunt, spot, false);
        var beside = make(EnemyType.Grunt, spot + new V2(-20f, 2f * Game.CoverGap), false);
        var clear = make(EnemyType.Grunt, mePos + new V2(-60f, 0f), true);
        press();
        var c0 = covers().FirstOrDefault();
        Check(c0 != null && c0.Pos.DistanceTo(spot) < 1f && Math.Abs(c0.Aim) < 0.01f && c0.Bones.Length == N && c0.Bones.All(b => b == 255) && c0.BoneMax == Game.CoverHp,
            "the key raises a row of seven plates 92 px ahead along your aim, 120 health each");
        Check(me.Slots[0].Charges == 1 && standing(c0) == 0, "it spends one of two charges; no plate is up yet");
        step(Game.CoverWind + Game.CoverSolid);
        int first = standing(c0);
        Check(first > 0 && first < N && Game.CoverStands(c0, Mid, out V2 _, out float ___), "the middle plate comes up first (" + first + " up)");
        step(0.3f);
        Check(standing(c0) == N, "then all seven");
        Check(grunt.Pos.X > spot.X + 50f && beside.Pos.X > spot.X + 30f, "whoever stands there is thrown out past it");
        Check(Math.Abs(1e6f - grunt.Hp - Game.CoverDamage * c0.DmgMult) < 1f && clear.Hp == 1e6f, "for 40 damage, once; nobody behind you is touched");

        // --- Shots stop on a plate and wear that one; yours pass; enemies can't walk through.
        g.Enemies.Remove(grunt.Id); g.Enemies.Remove(beside.Id);
        g.Bullets.Clear(); g.Effects.Clear();
        float scale = g.EnemyDamageScale(Math.Max(1, g.Wave));
        for (int i = 0; i < 4; i++) shot(c0.Pos + new V2(120f + 8f * i, 0f), new V2(-400f, 0f), 5f);
        step(0.5f);
        Check(!g.Bullets.Values.Any(b => b.Owner == 0), "every enemy shot that reaches it stops there");
        Check(Math.Abs(c0.BoneMax - c0.BoneHp[Mid] - 20f * scale) < 0.5f && c0.BoneHp.Where((h, i) => i != Mid).All(h => h == c0.BoneMax), "wearing the plate it hit, by what it would have hit for, and no other");
        Check(g.Effects.Any(e => e.Kind == FxKind.CoverHit && (int)e.Pos2.X == c0.Id && (int)e.Pos2.Y == Mid), "each hit is sent as a look");
        step(0.1f);
        var cc = cg.Zones.Values.FirstOrDefault(z => z.Kind == ZoneKind.Cover);
        Check(cc != null && cc.Bones.SequenceEqual(c0.Bones) && cc.BoltsLeft == c0.BoltsLeft && Math.Abs(cc.Aim - c0.Aim) < 0.01f && standing(cc) == N, "other screens see the row, each plate's health and its marches left");
        g.Bullets.Clear();
        shoot.Invoke(g, new object[] { Defs.TankShot, mePos + new V2(20f, 0f), new V2(600f, 0f), 0f, 6f, 10f, 1, false, 0f });
        step(0.25f);
        Check(g.Bullets.Values.Any(b => b.Owner == 1 && b.Pos.X > c0.Pos.X + 20f), "your own shots pass through");
        g.Bullets.Clear();
        var walker = make(EnemyType.Grunt, c0.Pos + new V2(6f, 10f), false);
        step(0.05f);
        Check(!Enumerable.Range(0, N).Any(i => Game.CoverStands(c0, i, out V2 at, out float f) && Game.CoverTouches(at, f, walker.Pos, walker.Radius - 1f)), "an enemy is pushed out of the plates");

        // --- A boss walking into a plate: it rings and the boss rocks back, once a touch; it's kept off all the same.
        g.Enemies.Remove(walker.Id);
        var boss = make(EnemyType.Warden, c0.Pos + new V2(300f, 0f), true);
        step(0.8f);
        g.Effects.Clear();
        Func<FxKind, int> sent = kind => g.Effects.Count(e => e.Kind == kind && e.T < 0.25f && (kind == FxKind.CoverHit || (int)e.Pos2.Y == boss.Id));
        float worn0 = c0.BoneHp.Sum(), bossHp = boss.Hp;
        spots[boss] = c0.Pos + new V2(boss.Radius + Game.CoverThick - 3f, 0f);
        step(0.05f);
        int rang = sent(FxKind.CoverHit), rocked = sent(FxKind.RockBack);
        bool mid = g.Effects.Any(e => e.Kind == FxKind.CoverHit && (int)e.Pos2.X == c0.Id && (int)e.Pos2.Y == Mid);
        g.Effects.Clear(); step(0.8f);
        Check(rang == 1 && rocked == 1 && mid, "a boss walking into a plate rings it and rocks back (" + rang + ", " + rocked + ")");
        Check(sent(FxKind.CoverHit) == 0 && sent(FxKind.RockBack) == 0 && boss.Hp == bossHp && boss.KnockLeft.IsZero && c0.BoneHp.Sum() == worn0, "not again while it leans on it, and neither is hurt");
        spots[boss] = c0.Pos + new V2(300f, 0f); step(0.8f);
        g.Effects.Clear(); spots[boss] = c0.Pos + new V2(boss.Radius, 0f); step(0.05f);
        Check(sent(FxKind.CoverHit) == 1 && sent(FxKind.RockBack) == 1, "gone and back, it does so again");
        spots.Remove(boss); g.Enemies.Remove(boss.Id);

        // --- The key again: it marches on, twice, for nothing; a broken plate stays gone, wear is kept.
        c0.BoneHp[0] = 1f;
        V2 end = Game.CoverPlate(c0.Pos, c0.Aim, 0, out float _f);
        g.Effects.Clear();
        shot(end + new V2(60f, 0f), new V2(-400f, 0f), 5f);
        step(0.3f);
        Check(c0.Bones[0] == 0 && standing(c0) == N - 1 && g.Effects.Any(e => e.Kind == FxKind.CoverBreak), "a plate at 0 health breaks; the rest stand");
        float worn = c0.BoneHp[Mid];
        var next = make(EnemyType.Grunt, c0.Pos + new V2(40f, 0f), false);
        int charges = me.Slots[0].Charges; float timer = me.Slots[0].Timer;
        press();
        Check(covers().Count == 1 && c0.Pos.DistanceTo(spot + new V2(Game.CoverStep, 0f)) < 1f && c0.BoltsLeft == 1, "the key again marches the row 84 px on");
        Check(me.Slots[0].Charges == charges && me.Slots[0].Timer <= timer, "and spends nothing");
        Check(standing(c0) == N - 1 && Game.CoverStands(c0, Mid, out V2 still, out float _g) && still.DistanceTo(spot) < 1f, "the plates stand where they were until they drop");
        step(0.5f);
        Check(standing(c0) == N - 1 && Game.CoverStands(c0, Mid, out V2 now, out float _h) && now.DistanceTo(c0.Pos) < 1f && c0.BoneHp[Mid] == worn && c0.Bones[0] == 0, "then a step on, as worn as they were");
        Check(next.Pos.X > c0.Pos.X + 40f && next.Hp < 1e6f, "throwing whoever was in the way");
        g.Enemies.Remove(next.Id);
        mePos = c0.Pos - new V2(90f, 0f); step(0f);
        press(); hin.Ability = true; step(0f); hin.Ability = false;  // (a press too soon waits its turn)
        Check(covers().Count == 1 && c0.BoltsLeft == 0, "a second march; a press too soon after it waits");
        step(0.6f);
        Check(covers().Count == 2 && me.Slots[0].Charges == charges - 1, "with no marches left, the key raises a new row");

        // --- Two rows at most; out of reach of yours the key raises a new one.
        reset(); mePos = new V2(400f, 450f);
        press(); step(0.5f); c0 = covers()[0];
        mePos = new V2(400f, 800f); hin.AimAt = new V2(0f, 800f); step(0.1f);
        Check(g.CoverToMarch(me) == null, "a row far off isn't marched");
        press(); step(0.5f);
        Check(covers().Count == 2, "two rows can stand at once");
        mePos = new V2(900f, 450f); hin.AimAt = new V2(900f, 900f); fill(); step(0.1f);
        g.Effects.Clear();
        press();
        Check(covers().Count == 2 && !covers().Contains(c0) && g.Effects.Any(e => e.Kind == FxKind.CoverFold), "a third folds away the oldest");
        step(0.2f);
        Check(!g.Zones.ContainsKey(c0.Id), "which is gone");

        // --- Crates and walls: a plate with no room is left out; with no room at all the key does nothing.
        reset(); mePos = new V2(400f, 450f); hin.AimAt = new V2(900f, 450f); step(0.1f);
        V2 crate = Game.CoverPlate(mePos + new V2(Game.CoverAhead, 0f), 0f, 1, out float _i);
        g.Props[9001] = new Prop { Id = 9001, Kind = PropKind.Crate, Pos = crate, Hp = 50f };
        int left = g.CoverRoom(mePos, 0f);
        Check((left & 2) == 0 && (left & 120) == 120, "a crate takes the place of the plate it stands on (" + Convert.ToString(left, 2) + "), not of those further off");
        g.Props.Clear();
        g.DevSetLayout(HubTwinLanes); step(0.1f);
        V2 part = V2.Zero, none = V2.Zero; float partAim = 0f, noneAim = 0f;
        for (float x = 120f; x < 1500f; x += 30f)
            for (float y = 120f; y < 950f; y += 30f)
                for (int a = 0; a < 8; a++)
                {
                    V2 at = new V2(x, y); float aim = a * MathX.Pi / 4f;
                    if (g.NearSolid(at, 24f)) continue;
                    int room = g.CoverRoom(at, aim), n = Enumerable.Range(0, N).Count(i => (room & 1 << i) != 0);
                    if (n == 0 && none.IsZero) { none = at; noneAim = aim; }
                    if (n >= 2 && n <= 5 && part.IsZero) { part = at; partAim = aim; }
                }
        Check(!part.IsZero && !none.IsZero, "(a spot with room for some of the row, and one with none)");
        reset(); g.DevSetLayout(HubTwinLanes);
        mePos = part; hin.AimAt = part + V2.FromAngle(partAim) * 300f; step(0.1f);
        press(); step(0.5f);
        var cut = covers().FirstOrDefault();
        int want = g.CoverRoom(part, partAim);
        Check(cut != null && Enumerable.Range(0, N).All(i => (cut.Bones[i] > 0) == ((want & 1 << i) != 0)) && standing(cut) < N, "near a wall the row is shorter: " + (cut != null ? standing(cut) : 0) + " plates");
        Check(cut != null && Enumerable.Range(0, N).All(i => !Game.CoverStands(cut, i, out V2 at, out float _j) || !g.NearSolid(at, 0f)), "none of them in the wall");
        reset(); g.DevSetLayout(HubTwinLanes);
        mePos = none; hin.AimAt = none + V2.FromAngle(noneAim) * 300f; step(0.1f);
        press(); step(0.2f);
        Check(covers().Count == 0 && me.Slots[0].Charges == 2, "right up against one the key does nothing, and nothing is spent");
        // (a march into a wall: whatever still has room goes on)
        int dropped = 0;
        for (int a = 0; a < 8 && dropped == 0; a++)
            for (float x = 150f; x < 1450f && dropped == 0; x += 70f)
            {
                V2 at = new V2(x, 450f); float aim = a * MathX.Pi / 4f;
                if (g.NearSolid(at, 24f) || g.CoverRoom(at, aim) == 0) continue;
                g.Zones.Clear(); fill(); mePos = at;
                hostAbility.Invoke(g, new object[] { 1, 0, at + V2.FromAngle(aim) * 300f, true });
                var row = covers().FirstOrDefault();
                if (row == null) continue;
                int has = row.Bones.Count(b => b > 0), goes = Enumerable.Range(0, N).Count(i => (g.CoverNextRoom(row) & 1 << i) != 0);
                V2 was = row.Pos;
                typeof(Game).GetMethod("MarchCover", flags).Invoke(g, new object[] { row });
                if (goes > 0 && goes < has) { dropped++; Check(row.Pos.DistanceTo(was) > 80f && row.Bones.Count(b => b > 0) == goes, "a march into a wall leaves behind the plates it has no room for (" + has + " to " + goes + ")"); }
            }
        Check(dropped > 0, "(tried)");
        g.DevSetLayout(LayoutId.Open); reset();
        mePos = new V2(g.ArenaMax.X - Game.CoverAhead - 30f, 450f); hin.AimAt = mePos + new V2(300f, 0f); step(0.1f);
        press(); step(0.6f);
        var held = covers().FirstOrDefault();
        V2 stood = held != null ? held.Pos : V2.Zero;
        Check(held != null && g.CoverToMarch(me) == null, "a row against the arena's edge has nowhere to march");
        me.Slots[0].Charges = 0; press(); step(0.3f);
        Check(held != null && held.Pos.DistanceTo(stood) < 0.01f && held.BoltsLeft == Game.CoverMarches && standing(held) == N, "so it stays");

        // --- A guest's own: its row and its march reach the host.
        reset(); mePos = new V2(400f, 450f); hin.AimAt = new V2(900f, 450f);
        cme.Slots[0].Charges = 2; cme.Slots[0].Timer = 0f; step(0.5f);
        cin.Ability = true; step(0f); cin.Ability = false; step(0.7f);
        var gr = covers().FirstOrDefault(z => z.Owner == cid);
        Check(gr != null && gr.Pos.DistanceTo(cPos + new V2(Game.CoverAhead, 0f)) < 3f && cme.Slots[0].Charges == 1, "a guest's row comes up on the host");
        cin.Ability = true; step(0f); cin.Ability = false; step(0.3f);
        Check(gr != null && covers().Count == 1 && gr.BoltsLeft == 1 && cme.Slots[0].Charges == 1, "and the guest's second press marches it, for nothing");

        // --- Mastered, and Reinforced Plating.
        reset();
        me.MasteryXp[AbilityId.DeployableCover] = 1e9f;
        press();
        var m0 = covers().FirstOrDefault();
        Check(m0 != null && m0.BoneMax == Game.CoverHpMastered, "mastered: 180 health a plate");
        float plain = Game.CoverCooldown * me.Stats.CdMult * Game.MasteryCooldown(me, AbilityId.DeployableCover);
        Check(Math.Abs(g.Cooldown(me, 0) - plain * Game.CoverCdMastered) < 0.01f, "mastered: each charge comes back 25% sooner");
        var card = Upgrades.All.FirstOrDefault(u => u.Name == "Reinforced Plating");
        Check(card != null && card.Rarity == Rarity.Rare && card.RequiresAbility == AbilityId.DeployableCover && card.MaxStacks == 2, "Reinforced Plating: a Rare card for Deployable Cover, two stacks");
        reset();
        var st = new Stats();
        card.Apply(st);
        me.Stats.CoverHpMult = st.CoverHpMult; me.Stats.CoverExtra = st.CoverExtra;
        for (int k = 0; k < 4; k++)
        {
            hostAbility.Invoke(g, new object[] { 1, 0, mePos + V2.FromAngle(k * 1.5f) * 300f, true });
            step(0.1f);
        }
        Check(covers().Count == 3 && Game.CoverCap(me) == 3 && covers().All(z => Math.Abs(z.BoneMax - Game.CoverHp * 1.4f) < 0.5f), "with it, three rows stand at once, 168 health a plate");
        me.Stats.CoverHpMult = 1f; me.Stats.CoverExtra = 0;

        // --- The fight ends: they fold away.
        int rows = covers().Count;
        g.Effects.Clear();
        typeof(Game).GetMethod("WaveCleared", flags).Invoke(g, null);
        Check(covers().Count == 0 && g.Effects.Count(e => e.Kind == FxKind.CoverFold) == rows, "they fold away when the wave is cleared");

        host.Leave(""); client.Leave("");
    }
}
