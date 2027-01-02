using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Tank Soldier's Roar (AbilityId.Roar), as the owner picked it: Iron Lion (Docs/RoarRework.md). The press turns every enemy on you at
    /// once (Player.TauntT; its damage cut is in Combat.cs) and you draw breath. RoarYell s later a lion's head of hot iron roars out of you at your
    /// cursor for RoarLasts s: a front runs down the cone at RoarSpeed px/s, burning up every enemy shot in it. Who it reaches takes RoarDamage, is
    /// blown back and stunned, and takes RoarBurn from each of the two waves behind it. Heavy enemies and bosses are hurt and dazed, not
    /// moved: each wave rocks them back on their heels (RockBack.cs), the first the hardest.
    /// You walk and shoot on: the lion goes with you, but keeps to the way it first roared. Downed, it's gone (host).
    ///
    /// Screens see FxKind.IronLion twice: the breath (Radius 0), then the roar (Pos2 = (the player's id, its way), Radius = its reach).
    public partial class Game
    {
        /// Its entry (SoldierAbilities, Soldier.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef RoarDef() => new AbilityDef
        {
            Id = AbilityId.Roar, Kit = Kit.Soldier, Role = Role.Tank, Choice = 1, Instant = true,
            Name = "Roar", Cooldown = 14f, Desc = "Every enemy targets you, and you take less damage. Then a lion of hot iron roars at your cursor: it burns up shots, blows enemies back and stuns them.",
            Capstone = "Also knocks enemies within 250 px back and slows them for 2 s.",
            Bot = b => b.HaveTarget && (b.Players > 1 && (b.AllyThreatened || b.Me.Hp < b.Me.MaxHp * 0.5f)  // draw the enemies off a teammate in trouble,
                || b.TargetD < 260f && b.NearEnemies >= 3),  // or blow a crowd off itself
        };

        /// Its upgrade card (SoldierCards, Soldier.cs).
        static UpgradeDef RoarCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.Roar, MaxStacks = 2, Name = "Bellow", Desc = "Roar lasts 2 s longer and blocks 15% more damage",
            Apply = s => { s.RoarBonusTime += 2f; s.RoarExtraReduction += 0.15f; } };

        const float RoarTime = 5f, RoarReduction = 0.4f;          // s it holds the enemies on you (Player.TauntT), and the damage it cuts meanwhile
        public const float RoarYell = 0.42f, RoarLasts = 1.08f;   // the breath drawn in, then the roar
        public const float RoarReach = 330f, RoarHalf = 0.6f;     // its cone: how far, and radians either side
        public const float RoarSpeed = 720f;                      // how fast a wave runs down it, px/s
        public const float RoarDamage = 20f, RoarBurn = 15f, RoarStun = 1.5f;
        public const float RoarShove = 150f, RoarShoveFar = 68f;  // thrown this far beside you, this far at its end
        public const float RoarRockOn = 0.6f;                     // how hard the waves behind the first rock somebody it can't throw, against it
        public const float RoarCapReach = 250f, RoarCapShove = 120f, RoarCapSlow = 2f;  // the capstone: everyone round you too
        public const float RoarFx = 1.7f;                         // FxKind.IronLion's life
        public static readonly float[] RoarWaves = { 0f, 0.34f, 0.62f };
        static readonly Rgba RoarColor = new Rgba(1f, 0.47f, 0.13f);

        class RoarRun
        {
            public int Owner;
            public float Age, Aim, Power;
            public bool Out, Mastered;  // it has roared; its capstone
            public readonly HashSet<int>[] Hit = { new HashSet<int>(), new HashSet<int>(), new HashSet<int>() };  // by wave
        }
        readonly List<RoarRun> roarRuns = new List<RoarRun>();

        /// How far wave `k` has run `age` s into the roar; negative: not out yet.
        public static float RoarFront(float age, int k) => Math.Min(RoarReach, (age - RoarWaves[k]) * RoarSpeed);

        /// The cast (inside BeginCast/EndCast). Its hits land after the cast is over, so its mastery XP counts who is in its way now.
        void CastRoar(Player p, bool cap, float pw)
        {
            p.TauntT = (RoarTime + p.Stats.RoarBonusTime) * pw;
            foreach (var e in Enemies.Values)
                TauntEnemy(p, e, p.TauntT);
            roarRuns.RemoveAll(r => r.Owner == p.Id);
            roarRuns.Add(new RoarRun { Owner = p.Id, Power = pw, Mastered = cap });
            foreach (var e in FoesInCone(p.Pos, p.Aim, RoarHalf, RoarReach, by: p.Id))
                castHits++;
            BroadcastFx(FxKind.IronLion, p.Pos, new V2(p.Id, p.Aim), RoarColor, 0f, RoarFx, Sfx.RoarBreath);  // (SoldierAbilitySoundBank.cs)
        }

        /// Host, every tick.
        void TickRoars(float dt)
        {
            for (int i = roarRuns.Count - 1; i >= 0; i--)
            {
                var r = roarRuns[i];
                Player p;
                r.Age += dt;
                if (!Players.TryGetValue(r.Owner, out p) || p.Downed || r.Age >= RoarYell + RoarLasts)
                {
                    roarRuns.RemoveAt(i);
                    continue;
                }
                if (r.Age < RoarYell)
                    continue;
                string was = CreditTo("ability:" + Upgrades.Ability(AbilityId.Roar).Name);  // (the session recording)
                if (!r.Out)
                    RoarOut(p, r);
                RoarBlows(p, r, r.Age - RoarYell);
                dmgSrc = was;
            }
        }

        /// It roars: at the cursor, as it is now.
        void RoarOut(Player p, RoarRun r)
        {
            r.Out = true;
            r.Aim = p.Aim;
            if (r.Mastered)
                Knockback(p.Pos, RoarCapReach, RoarCapShove, RoarCapSlow);
            BroadcastFx(FxKind.IronLion, p.Pos, new V2(p.Id, r.Aim), RoarColor, RoarReach, RoarFx, Sfx.RoarLion);
        }

        void RoarBlows(Player p, RoarRun r, float age)
        {
            float front = RoarFront(age, 0);
            var burnt = eraseScratch;
            burnt.Clear();
            foreach (var b in Bullets.Values)
                if (Defs.IsEnemyShot(b.Kind) && MathX.InCone(p.Pos, r.Aim, RoarHalf, front, b.Pos, b.Radius, inner: p.Def.BodyR + b.Radius, padBody: true))
                    burnt.Add(b.Id);
            foreach (int id in burnt)
                KillBullet(id);

            V2 way = V2.FromAngle(r.Aim);
            for (int k = 0; k < RoarWaves.Length; k++)
            {
                float far = RoarFront(age, k);
                if (far <= 0f || age - RoarWaves[k] > RoarReach / RoarSpeed + 0.05f)
                    continue;  // (not out yet; or gone by: nobody walks into it late)
                foreach (var e in FoesInCone(p.Pos, r.Aim, RoarHalf, far, by: p.Id))
                {
                    if (!r.Hit[k].Add(e.Id))
                        continue;
                    HurtEnemy(e, (k == 0 ? RoarDamage : RoarBurn) * p.Stats.DmgMult * r.Power, p.Id);
                    if (e.Hp <= 0f)
                        continue;
                    V2 off = e.Pos - p.Pos, blown = off.Normalized() * 0.55f + way * 0.45f;  // out from you, and along with it
                    blown = blown.Normalized() * MathX.Lerp(RoarShove, RoarShoveFar, MathX.Clamp01(off.Length / RoarReach));
                    RockBack(e, blown * (k == 0 ? 1f : RoarRockOn));  // (only the ones too heavy to blow back)
                    if (k > 0)
                        continue;
                    if (Heavy(e))
                    {
                        Daze(e);
                        continue;
                    }
                    KnockEnemy(e, blown);
                    Stun(e, RoarStun);
                    Launch(e, 0.5f);  // off its feet (Launch.cs)
                }
            }
        }
    }
}
