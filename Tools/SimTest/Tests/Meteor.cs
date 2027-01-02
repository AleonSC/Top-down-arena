using System;
using System.Linq;
using Arena;

// Meteor (Meteor.cs): the key casts at once (no ghost) and holds it; it grows over the cursor, follows it and drags light enemies in while you
// walk at half speed; let go it drops where it hangs. A tap and a full one, Brittle first, light ones thrown and heavies not; Cataclysm's reach;
// it drops by itself after MeteorHoldMax or when you go down; a guest's key; mastered, only a full one burns the floor; a bot lets it grow.
static partial class Program
{
    static void MeteorTest(float dt)
    {
        const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var spawn = typeof(Game).GetMethod("SpawnEnemyAt", flags);
        var mastered = typeof(Game).GetMethod("CallMeteor", flags);
        int port = nextPort++;
        var host = new Session { AutoStart = 2, StartWave = 3 };
        host.Host(port, "Rock", Role.Dps, 0, 0, Kit.Elementalist);
        var client = new Session();
        client.Join("127.0.0.1", port, "Guest", Role.Dps, 0, 0, Kit.Elementalist);
        WaitForGame(host, client, dt);
        var g = host.Game; var cg = client.Game;
        int cid = cg.MyId;
        var me = g.Players[1]; var guest = g.Players[cid];
        g.DevSetGod(1, true); g.DevSetGod(cid, true);
        g.AimPicksOn = cg.AimPicksOn = true;

        V2 home = new V2(400f, 450f), away = new V2(400f, 750f), mark = new V2(700f, 450f);
        var hin = new PlayerInput { AimAt = mark };
        var cin = new PlayerInput { AimAt = new V2(700f, 750f) };
        bool pin = true;
        Action<int> frames = n =>
        {
            for (int f = 0; f < n; f++)
            {
                foreach (var e in g.Enemies.Values) { e.FireT = 99f; e.StunT = Math.Max(e.StunT, 0.1f); }
                if (pin) { me.Pos = home; if (cg.Players.ContainsKey(cid)) cg.Players[cid].Pos = away; }
                host.Poll(); client.Poll();
                g.FixedStep(dt, hin); cg.FixedStep(dt, cin);
                Nap(1);
            }
        };
        Action<float> run = s => frames((int)Math.Round(s / dt));
        Func<EnemyType, V2, Enemy> make = (type, at) =>
        {
            var e = (Enemy)spawn.Invoke(g, new object[] { type, at, 0f, 0, false });
            e.SpawnT = 0f; e.Spawning = false; e.Hp = e.MaxHp = 100000f; e.Pos = e.Disp = at; e.Speed = 0f;
            return e;
        };
        Action clear = () =>
        {
            g.Enemies.Clear(); g.Zones.Clear(); g.Bullets.Clear();
            foreach (var p in new[] { me, guest }) { p.Slots[0].Id = AbilityId.Meteor; p.Slots[0].Charges = 1; p.Slots[0].Timer = 0f; }
            hin.Ability = cin.Ability = false; frames(2);
        };
        Func<Zone> rock = () => g.Zones.Values.FirstOrDefault(z => z.Kind == ZoneKind.Meteor);

        var def = Upgrades.Ability(AbilityId.Meteor);
        Check(def.Cooldown == 12f && Game.AimSpecOf(AbilityId.Meteor).Shape == Game.AimShape.None, "12 s, and it has no ghost: the rock is its own");

        // --- Held ---
        clear();
        var light = make(EnemyType.Grunt, mark + new V2(100f, 0f));
        var heavy = make(EnemyType.RiotCaptain, mark + new V2(-60f, 60f));
        V2 heavyAt = heavy.Pos;
        float walk = me.Speed;
        hin.Ability = true; frames(1);
        var m = rock();
        Check(m != null && m.Held && me.Slots[0].Charges == 0 && m.Pos.DistanceTo(mark) < 1f, "the key calls it over the cursor and spends the charge");
        Check(me.MetHeld && Math.Abs(me.Speed / walk - Game.MeteorWalk) < 0.01f, "you walk at half speed while you hold it");
        run(0.75f);
        Check(m.Held && Math.Abs(m.Marched - 0.5f) < 0.05f && Math.Abs(m.Radius - 125f) < 5f, "half way it reaches 125 px (" + m.Radius.ToString("0") + ")");
        hin.AimAt = mark + new V2(0f, -120f); run(0.8f);
        Check(m.Marched == 1f && Math.Abs(m.Radius - Game.MeteorFullR) < 0.5f && m.Pos.DistanceTo(hin.AimAt) < 5f, "full it reaches 170 px, and it has followed the cursor");
        var seen = cg.Zones.Values.FirstOrDefault(z => z.Kind == ZoneKind.Meteor);
        Check(seen != null && seen.Held && seen.Marched > 0.9f, "the other player sees it held and grown");
        Check(light.Pos.DistanceTo(m.Pos) < 110f && heavy.Pos.DistanceTo(heavyAt) < 15f, "it drags the light one in (now " + light.Pos.DistanceTo(m.Pos).ToString("0") + " px off) and not the heavy one");

        // --- Let go, full ---
        float l0 = light.Hp, h0 = heavy.Hp; V2 lightAt = light.Pos, landed = m.Pos;
        hin.Ability = false; frames(2);
        Check(!m.Held && !me.MetHeld && Math.Abs(me.Speed - walk) < 0.01f, "the key up drops it and frees your feet");
        run(Game.MeteorFall + 0.05f);
        float want = Game.MeteorFullDmg * m.DmgMult * Game.BrittleMult;
        Check(rock() == null && Math.Abs(l0 - light.Hp - want) < 2f, "a full one does 300, cracked first (" + (l0 - light.Hp).ToString("0") + " of " + want.ToString("0") + ")");
        Check(heavy.Hp < h0 && !Game.Airborne(heavy) && Game.Airborne(light), "both are hurt, only the light one is thrown");
        run(0.4f);
        Check(light.Pos.DistanceTo(landed) > lightAt.DistanceTo(landed) + 30f, "it's thrown outward");
        Check(!g.Zones.Values.Any(z => z.Kind == ZoneKind.BurningGround), "not mastered: no burning ground");

        // --- A tap ---
        clear(); hin.AimAt = mark;
        light = make(EnemyType.Grunt, mark + new V2(40f, 0f));
        var outside = make(EnemyType.Grunt, mark + new V2(0f, 130f));
        hin.Ability = true; frames(1); m = rock(); hin.Ability = false; l0 = light.Hp; run(0.25f);
        Check(m != null && !m.Held && light.Hp == l0, "a tap is still seen coming");
        run(0.4f);
        want = Game.MeteorDamage(m.Marched) * m.DmgMult * Game.BrittleMult;
        Check(rock() == null && Math.Abs(l0 - light.Hp - want) < 2f && m.Marched < 0.05f && outside.Hp == outside.MaxHp, "a tap does about 90 in 80 px (" + (l0 - light.Hp).ToString("0") + ")");

        // --- It can't be held for ever, nor by someone who's down ---
        clear();
        hin.Ability = true; run(Game.MeteorHoldMax + Game.MeteorFall + 0.2f);
        Check(rock() == null && !me.MetHeld, "held too long it drops by itself");
        me.Slots[0].Charges = 1; frames(5);
        Check(rock() == null, "and the key still down doesn't call another");
        clear();
        hin.Ability = true; frames(5); m = rock();
        me.Downed = true; frames(2);
        Check(m != null && !m.Held, "you go down: it drops");
        me.Downed = false; me.Hp = me.MaxHp;

        // --- A guest's key ---
        clear();
        cin.Ability = true; frames(4); m = rock();
        Check(m != null && m.Held && m.Owner == cid && cg.Players[cid].MetHeld, "a guest calls one");
        run(1.6f);
        Check(m.Held && m.Marched == 1f, "it grows for as long as the guest holds the key");
        cin.Ability = false; frames(6);
        Check(!m.Held && !cg.Players[cid].MetHeld, "and drops as the guest lets go");
        run(0.5f);
        guest.Slots[0].Charges = 1; guest.Slots[0].Timer = 0f;
        g.OnAbilityUp(cid); frames(2);
        Check(rock() == null && guest.Slots[0].Charges == 1, "a key up with none held does nothing");

        // --- Mastered: only a full one burns the floor ---
        foreach (bool full in new[] { false, true })
        {
            clear();
            mastered.Invoke(g, new object[] { me, mark, true });
            m = rock(); m.HeldT = full ? Game.MeteorFull : 0.5f; frames(1);
            g.OnAbilityUp(1); run(Game.MeteorFall + 0.1f);
            Check(g.Zones.Values.Any(z => z.Kind == ZoneKind.BurningGround && z.Radius == Game.MeteorBurnR) == full, full ? "mastered, a full one leaves burning ground" : "mastered, a half grown one doesn't");
        }

        // --- Cataclysm ---
        clear();
        me.Stats.MeteorRadiusMult = 1.3f;
        hin.Ability = true; run(1.6f); m = rock();
        Check(Math.Abs(m.Radius - Game.MeteorFullR * 1.3f) < 1f, "Cataclysm: a full one reaches 30% wider");
        hin.Ability = false; me.Stats.MeteorRadiusMult = 1f; run(0.5f);

        // --- A bot lets it grow ---
        clear();
        light = make(EnemyType.Grunt, mark);
        g.Bot = true; g.BotLevel = BotSkill.Good;
        float grown = 0f;
        for (int k = 0; k < 900 && !(grown > 0f && rock() == null); k++)
        {
            frames(1);
            if (rock() != null) grown = Math.Max(grown, rock().Marched);
        }
        g.Bot = false;
        Check(grown >= 0.3f && rock() == null, "a bot holds it, then lets go (grown " + grown.ToString("0.00") + ")");
        host.Leave(""); client.Leave("");
    }
}
