using System;
using System.Collections.Generic;
using System.Linq;
using Arena;

// The loadout preview shows what every ability and ultimate does (ShowcaseAbility.cs), instead of just casting it.
static partial class Program
{
    // Those that mend or guard teammates: the demo has to heal (or shield) someone.
    static readonly HashSet<AbilityId> showcaseMends = new HashSet<AbilityId>
    {
        AbilityId.ArcaneTether, AbilityId.BloodGift, AbilityId.BlossomStorm, AbilityId.ChakraReserves, AbilityId.ChaliceOfLife, AbilityId.Consecrate,
        AbilityId.FieldHospital, AbilityId.GuardiansOath, AbilityId.HealingDash, AbilityId.HealingRain, AbilityId.HeartOfTheSwarm,
        AbilityId.LayOnHands, AbilityId.Lifeline, AbilityId.LumenWard, AbilityId.Martyr, AbilityId.MedPylon, AbilityId.Medkit,
        AbilityId.PilgrimsStandard, AbilityId.SafeRoom, AbilityId.Sanctum, AbilityId.SanctumGlass, AbilityId.SanguineRain,
        AbilityId.ShadowCloneMedics, AbilityId.SleepyCat, AbilityId.SpiritWard, AbilityId.Substitution, AbilityId.WorldTree,
    };

    // Those that block, slow or hide and hurt nobody by themselves: they're only cast.
    static readonly HashSet<AbilityId> showcaseGuards = new HashSet<AbilityId>
    {
        AbilityId.AegisStandard, AbilityId.BloodFreeze, AbilityId.BloodShell, AbilityId.BloodTotem, AbilityId.CeremonialArmor, AbilityId.ClotCrystals,
        AbilityId.DragPylon, AbilityId.Fortress, AbilityId.GustGate, AbilityId.HazardFoam, AbilityId.IceArmor, AbilityId.LastStand, AbilityId.ShadowClone,
        AbilityId.ShieldWall, AbilityId.SmokeBomb, AbilityId.VectorWall,
    };

    static void ShowcaseAbilitiesTest(float dt)
    {
        var silent = new List<string>();  // (an ability, and what its demo did)
        int hits = 0, mends = 0, guards = 0;
        foreach (Role role in new[] { Role.Tank, Role.Healer, Role.Dps })
            for (int c = 0; c < Defs.KitCount; c++)
                for (int k = 0; k < 8; k++)
                {
                    var kit = (Kit)c;
                    bool ult = k >= 4;
                    int pick = k % 4;
                    if (ult ? pick == 0 && Upgrades.UltGap(role, kit) : pick >= Upgrades.AbilityLimit(role, kit) || Upgrades.AbilityGap(role, kit, pick))
                        continue;
                    var id = !ult ? Upgrades.FirstAbility(role, kit, pick) : pick == 0 ? Upgrades.Ultimate(role, kit) : Upgrades.AltUltimate(role, kit, pick);
                    if (id == AbilityId.None)
                        continue;
                    var sc = new Showcase();
                    sc.Show(role, kit, 0, ult ? Upgrades.FirstAbility(role, kit, 0) : id, true, ult, pick);
                    float dealt = 0f, over = 0f;
                    var hp = new Dictionary<int, float>();
                    for (int f = 0; f < 12f / dt; f++)
                    {
                        sc.Step(dt);
                        foreach (var e in sc.Game.Enemies.Values)
                        {
                            float was;
                            if (hp.TryGetValue(e.Id, out was))
                                dealt += Math.Max(0f, was - e.Hp);
                            hp[e.Id] = e.Hp;
                        }
                        foreach (int gone in hp.Keys.Where(i => !sc.Game.Enemies.ContainsKey(i)).ToList())
                        {
                            dealt += hp[gone];
                            hp.Remove(gone);
                        }
                        over = Math.Max(over, sc.Game.Players.Values.Max(p => p.OverHp));
                    }
                    float healed = sc.Me.Run.HealingDone + over;
                    bool cast = sc.Me.Run.AbilitiesUsed > 0;
                    sc.Stop();
                    // (what you fight as or with has to fight, not only land: the golem's own burst isn't enough)
                    float want = ShowcaseAbility.Of(id).On != null ? 150f : 30f;
                    bool ok = cast && (showcaseGuards.Contains(id) || (showcaseMends.Contains(id) ? healed >= 30f : dealt >= want));
                    if (!ok)
                        silent.Add(string.Format("{0} (cast {1}, {2:0} damage, {3:0} healed)", id, cast, dealt, healed));
                    else if (showcaseGuards.Contains(id)) guards++;
                    else if (showcaseMends.Contains(id)) mends++;
                    else hits++;
                }
        Console.WriteLine("  showcase abilities: {0} hurt the dummies, {1} heal, {2} only guard{3}", hits, mends, guards, silent.Count > 0 ? "; silent: " + string.Join(", ", silent) : "");
        Check(silent.Count == 0, "the loadout preview: every ability and ultimate shows what it does (add a line to ShowcaseAbility.Table, or to this suite's lists if it hurts nobody)");

        // The Blood Golem's demo walks it up to the dummies, and it throws its fists and its clot (the owner's report: it stood still).
        {
            var sc = new Showcase();
            sc.Show(Role.Tank, Kit.Hemomancer, 0, Upgrades.FirstAbility(Role.Tank, Kit.Hemomancer, 0), true, true, 2);
            float reach = 0f, up = 0f;
            for (int f = 0; f < 10f / dt; f++)
            {
                sc.Step(dt);
                if (Game.GolStanding(sc.Me))
                {
                    up += dt;
                    reach = Math.Max(reach, Showcase.Home.Y - sc.Me.Pos.Y);
                }
            }
            sc.Stop();
            Console.WriteLine("  showcase golem: up {0:0.0} s, walked {1:0} px at the dummies", up, reach);
            Check(up > 3f && reach > 60f, "the Blood Golem's preview walks at the dummies");
        }

        // Rooted players stop dead: one who was running when Astral Projection rooted them used to slide on for as long as it lasted.
        {
            var sc = new Showcase();
            sc.Show(Role.Healer, Kit.Ninja, 0, Upgrades.FirstAbility(Role.Healer, Kit.Ninja, 0), true, true, 1);
            V2? body = null;
            float slid = 0f;
            for (int f = 0; f < 6f / dt; f++)
            {
                sc.Step(dt);
                if (!Game.ApOn(sc.Me))
                    continue;
                if (body == null)
                    body = sc.Me.Pos;
                slid = Math.Max(slid, sc.Me.Pos.DistanceTo(body.Value));
            }
            sc.Stop();
            Console.WriteLine("  rooted: out of body {0}, the body slid {1:0.0} px", body != null, slid);
            Check(body != null && slid < 12f, "a rooted player stops dead instead of sliding on at their old speed");
        }
    }
}
