using System;
using System.Linq;
using Arena;

// Live Chain, Chain Light's Fire (Assets/Scripts/Core/Weapons/Elementalist/ChainLight.cs). Its Alt, the Chain Wheel: SoldierElementAlts.cs.
static partial class Program
{
    static void LiveChainTest(float dt)
    {
        var r = AltRigFor(Role.Healer, Kit.Elementalist, 1);
        var me = r.Me; var friend = r.G.Players[2]; var seen = r.Client.Game.Players[1];
        V2 at = r.MePos;
        var one = AltDummy(r, at + new V2(200f, 0f));
        r.FriendPos = at + new V2(-250f, 300f);
        AltPlay(r, 0.2f, false, one.Pos);
        me.Stats.CritChance = 0f;

        // One enemy: 10 damage, 5 times a second.
        AltPlay(r, 0.5f, true, one.Pos);
        Check(me.LiveLinks.SequenceEqual(new[] { one.Id }) && seen.LiveLinks.SequenceEqual(me.LiveLinks), "held, the chain locks on to the enemy at your cursor, and your friend sees who is on it");
        float h0 = one.Hp;
        AltPlay(r, 2f, true, one.Pos);
        float burn = (h0 - one.Hp) / 2f;
        h0 = one.Hp;
        AltPlay(r, 0.6f, false, one.Pos);
        float pop = h0 - one.Hp;
        Console.WriteLine("  live chain on one: {0:0.0} a second, {1:0.0} let go", burn, pop);
        Check(Math.Abs(burn - 50f) < 6f, "it burns one enemy for 50 a second");
        Check(Math.Abs(pop - 30f) < 0.5f && me.LiveLinks.Count == 0 && seen.LiveLinks.Count == 0 && ClientSees(r, FxKind.LiveBlast), "let go, its link goes off for 30, and your friend sees it");

        // It grows a link about every 0.4 s, to 5, a hurt ally first, and burns 10% harder a link.
        r.FriendPos = at + new V2(210f, 110f);
        foreach (var d in new[] { new V2(300f, 30f), new V2(390f, -20f), new V2(480f, 20f), new V2(570f, -10f), new V2(660f, 0f) })
            AltDummy(r, at + d);
        AltPlay(r, 0.2f, false, one.Pos);
        friend.Hp = friend.MaxHp * 0.3f;
        AltPlay(r, 0.25f, true, one.Pos);
        int first = me.LiveLinks.Count;
        AltPlay(r, 0.4f, true, one.Pos);
        int second = me.LiveLinks.Count;
        Check(first == 1 && second == 2 && me.LiveLinks[1] == -friend.Id, "the next link goes to a hurt ally near its end");
        AltPlay(r, 1.5f, true, one.Pos);
        Check(me.LiveLinks.Count == Game.LiveLinkMax && seen.LiveLinks.SequenceEqual(me.LiveLinks), "it grows to 5 links and no more (" + me.LiveLinks.Count + ")");
        h0 = one.Hp; float f0 = friend.Hp;
        AltPlay(r, 1f, true, one.Pos);
        burn = h0 - one.Hp;
        float heal = friend.Hp - f0;
        Console.WriteLine("  live chain of five: {0:0.0} a second on each, +{1:0.0} on your friend", burn, heal);
        Check(Math.Abs(burn - 70f) < 1f, "with 5 links it burns 40% harder (" + burn.ToString("0.0") + " a second)");
        Check(heal > 10f && heal < 16f, "an ally on it is healed 12 a second (" + heal.ToString("0.0") + ")");

        // Let go: every enemy on it is burst, the last in a bigger ring, and only then.
        var on = me.LiveLinks.Where(id => id > 0).Select(id => r.G.Enemies[id]).ToArray();
        var hp = on.Select(e => e.Hp).ToArray();
        AltPlay(r, Game.LiveWind - 0.05f, false, one.Pos);
        bool early = on.Select((e, i) => e.Hp < hp[i]).Any(x => x);
        AltPlay(r, 0.5f, false, one.Pos);
        Check(!early && on.Select((e, i) => hp[i] - e.Hp > 29f).All(x => x), "let go, the light takes a moment to run down it, then every link goes off");

        // A parry drops it with nothing going off; so does putting it away.
        AltPlay(r, 0.6f, true, one.Pos);
        Check(me.LiveLinks.Count > 0, "it's out again");
        h0 = one.Hp;
        me.StunT = 0.5f;
        AltPlay(r, 0.4f, false, one.Pos);
        Check(me.LiveLinks.Count == 0 && one.Hp == h0, "a stun drops it, and nothing goes off");
        me.StunT = 0f;
        AltPlay(r, 0.8f, true, one.Pos);
        int had = me.LiveLinks.Count;
        me.Weapon = Defs.Weapon(Role.Healer, Kit.Elementalist, 0);
        AltPlay(r, 0.1f, false, one.Pos);
        Check(had > 0 && me.LiveLinks.Count == 0, "putting Chain Light away takes the chain with it");

        // A link that dies: the chain closes over the gap. One pulled away: what's past it drops off.
        me.Weapon = Defs.WeaponOf(WeaponId.ChainLight);
        r.FriendPos = at + new V2(-250f, 300f);
        AltPlay(r, 2.2f, true, one.Pos);
        int[] chain = me.LiveLinks.ToArray();
        var gone = r.G.Enemies[chain[1]];
        r.Keep.Remove(gone); gone.Hp = 0f;
        AltPlay(r, 0.1f, true, one.Pos);
        Check(chain.Length == 5 && me.LiveLinks.Contains(chain[0]) && !me.LiveLinks.Contains(chain[1]), "a dead enemy comes off the chain");
        int third = me.LiveLinks[1];
        r.At[r.G.Enemies[third]] = at + new V2(200f, 420f);
        AltPlay(r, 0.05f, true, one.Pos);
        Check(me.LiveLinks.Count == 1, "an enemy pulled out of its reach drops off with everyone after it (" + me.LiveLinks.Count + ")");

        // Barrage and Prism: more links; Prism and Piercing Rounds: farther.
        var q = new Player { Stats = new Stats() };
        float reach = Game.LiveReachOf(q); int links = Game.LiveLinksOf(q);
        q.Stats.Fan = 1;
        Check(links == 5 && Game.LiveLinksOf(q) == 7, "a Barrage adds 2 links");
        q.Stats.Fan = 9;
        Check(Game.LiveLinksOf(q) == Game.LiveLinkCap && reach == Game.LiveReach, "at most 9");
        r.Host.Leave(""); r.Client.Leave("");
    }
}
