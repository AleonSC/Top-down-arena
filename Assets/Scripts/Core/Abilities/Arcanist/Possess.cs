using System;

namespace Arena
{
    /// Possess: the Healer Arcanist's second 1st ability (lobby key 2; mockup Docs/Mockups/arcanist-possess.html).
    ///   - Your spirit takes over the regular enemy nearest your cursor (within PsReach of you; Force Pact's rule, CanPact) for
    ///     PsTime s. You move it (you stand where it stands: your own game moves you, the host pins the enemy to you), and Fire
    ///     is its attack (ThrallAttack's roster, PsRateMult faster, no thrall cut). Your weapon is put away.
    ///   - Soul Siphon: PsSiphon of what the host deals heals the most-hurt teammate within PsSiphonR, your statue included.
    ///   - Your body stays where you cast as a statue (Player.PsBody). Enemies never target you or the host (PickTarget skips
    ///     you; solo they wander and hold fire); stray shots still land: on the host in full, on the statue at PsStatueTaken.
    ///     Anything else that would hurt you hurts the host. The statue breaking downs you.
    ///   - Ends on time, the key again, the host's death, you going down, or the wave's end. Your spirit snaps back to the
    ///     statue, and a host still alive is hollowed: PsHollow of its max health lost and stunned PsHollowStun s.
    /// Mastered: PsTimeMastered s. Replicated: Player.PsT, PsEnemy and PsBody (SyncPossess). Look: Game/PossessLook.cs.
    public partial class Game
    {
        /// Its entry (ArcanistAbilities, Arcanist.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef PossessDef() => new AbilityDef
        {
            Id = AbilityId.Possess, Kit = Kit.Arcanist, Role = Role.Healer, Choice = 1,
            Name = "Possess", Cooldown = 14f,
            Desc = "Take over the regular enemy nearest your cursor for 5 s and fight with its attack; half its damage heals your most-hurt ally. Your body is left behind as a statue, and enemies ignore you both.",
            Capstone = "It lasts 7 s.",
            Bot = b => b.HaveTarget && b.TargetD < PsReach,
        };

        /// Its upgrade card (ArcanistCards, Arcanist.cs).
        static UpgradeDef PossessCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.Possess, MaxStacks = 2, Name = "Deep Possession", Desc = "Possess lasts 1.5 s longer and its siphon heals 30% more",
            Apply = s => { s.PsBonusTime += 1.5f; s.PsSiphonMult += 0.3f; } };

        public const float PsTime = 5f, PsTimeMastered = 7f, PsReach = 360f;
        public const float PsRateMult = 0.5f, PsSiphon = 0.5f, PsSiphonR = 300f, PsStatueTaken = 0.5f;
        public const float PsHollow = 0.3f, PsHollowStun = 1.5f, PsLinkEvery = 0.15f, PsShowcase = 3f;

        public static readonly Rgba PsViolet = new Rgba(0.66f, 0.48f, 1f), PsGold = new Rgba(0.95f, 0.76f, 0.31f), PsMend = new Rgba(0.44f, 0.95f, 0.72f);

        /// Your spirit is in an enemy.
        public static bool PsOn(Player p) => p.PsT > 0f && !p.Downed;

        bool psAny;              // host: someone is possessing an enemy (enemies with no one to target wander)
        bool psStatueHit;        // host: Damage is hitting the statue itself, not the host

        /// The enemy p is in, on any game (null: none, or not seen yet).
        public Enemy PsHostOf(Player p)
        {
            Enemy e;
            return p.PsT > 0f && Enemies.TryGetValue(p.PsEnemy, out e) ? e : null;
        }

        /// The ability pressed again while you're in an enemy: you let go (no cooldown spent).
        public bool PsRelease(Player p, int slot) => p.PsT > 0f && p.Slots[slot].Id == AbilityId.Possess;

        void CastPossess(Player p, V2 target)
        {
            Enemy e = NearestEnemy(target, x => CanPact(x) && x.Pos.WithinReach(p.Pos, PsReach + x.Radius));
            if (e == null)
            {
                CutCooldown(p, AbilityId.Possess, 0.8f);  // nobody to take: most of it back
                BroadcastFx(FxKind.Ring, p.Pos, new Rgba(0.6f, 0.6f, 0.7f), 40f, 0.3f, Sfx.None);
                return;
            }
            castHits++;
            p.PsUp = true;
            p.PsT = ShowcaseMode ? PsShowcase : (castMastered ? PsTimeMastered : PsTime) + p.Stats.PsBonusTime;  // (Deep Possession: longer)  // (the loadout preview: short, so its 3.5 s loop shows the snap-back and casts again)
            p.PsEnemy = e.Id;
            p.PsBody = p.Pos;
            p.PsFireCd = 0.15f;
            e.PsBy = p.Id;
            e.StunT = 0f;
            BroadcastFx(FxKind.Link, p.Pos, e.Pos, PsViolet, 0f, 0.35f, Sfx.PossessTake);
            BroadcastFx(FxKind.Ring, e.Pos, PsGold, e.Radius + 26f, 0.45f, Sfx.None);
            MovePlayer(p, ClampToArena(e.Pos, p.Def.BodyR));
            PsLoseThem(p);
        }

        /// Enemies after you look for someone else.
        void PsLoseThem(Player p)
        {
            foreach (var e in Enemies.Values)
                if (e.TargetId == p.Id)
                    e.RetargetT = 0f;
        }

        /// Your spirit snaps back to the statue; the host, if it lived, is hollowed.
        void EndPossess(Player p, Enemy e)
        {
            p.PsUp = false;
            p.PsT = 0f;
            V2 from = p.Pos;
            if (e != null)
            {
                e.PsBy = 0;
                HurtEnemy(e, e.MaxHp * PsHollow, p.Id);
                if (e.Hp > 0f)
                    Stun(e, PsHollowStun);
                BroadcastFx(FxKind.Ring, e.Pos, new Rgba(0.45f, 0.42f, 0.5f), e.Radius + 14f, 0.4f, Sfx.None);
            }
            MovePlayer(p, p.PsBody);
            BroadcastFx(FxKind.Link, from, p.PsBody, PsViolet, 0f, 0.3f, Sfx.None);
            BroadcastFx(FxKind.Ring, p.PsBody, PsViolet, p.Def.BodyR + 16f, 0.45f, Sfx.PossessRelease);
        }

        static bool HasAbility(Player p, AbilityId id)
        {
            foreach (var s in p.Slots)
                if (s.Id == id)
                    return true;
            return false;
        }

        /// Host, every tick: the clock, the host pinned to you, the end.
        void TickPossess(float dt)
        {
            psAny = false;
            foreach (var p in Players.Values)
            {
                if (!p.PsUp)
                    continue;
                p.PsT = Math.Max(0f, p.PsT - dt);
                p.PsFireCd -= dt;
                p.PsLinkCd -= dt;
                Enemy e;
                bool lost = !Enemies.TryGetValue(p.PsEnemy, out e) || e.Hp <= 0f || e.PsBy != p.Id;
                if (lost || p.PsT <= 0f || p.Downed || !AbilitiesRun || !HasAbility(p, AbilityId.Possess))
                {
                    EndPossess(p, lost ? null : e);
                    continue;
                }
                psAny = true;
                e.Pos = e.Disp = ClampToArena(p.Pos, e.Radius);
                e.Facing = p.Aim;
                e.StunT = 0f;
                PsLoseThem(p);
            }
            foreach (var e in Enemies.Values)
            {
                Player q;
                if (e.PsBy != 0 && (!Players.TryGetValue(e.PsBy, out q) || !q.PsUp || q.PsEnemy != e.Id))
                    e.PsBy = 0;  // (its player left)
            }
        }

        /// TickPlayers' fire branch while you're in an enemy: Fire is its attack (the weapon is put away).
        void PsTrigger(Player p)
        {
            Enemy e = PsHostOf(p);
            if (e == null || !p.Firing || p.PsFireCd > 0f || !Battle || State == MatchState.GameOver)
                return;
            var atk = ThrallAttack(e.Type);
            float dmg = atk.Dmg * p.Stats.DmgMult;
            p.PsFireCd = atk.Interval * PsRateMult / FireRate(p);
            p.PsAttacks++;
            V2 aim = p.AimAt - p.Pos;
            float ang = aim.Length > 1f ? aim.Angle : p.Aim;
            if (atk.Melee)
            {
                float reach = e.Radius + 46f;
                foreach (var f in FoesInCone(p.Pos, ang, 1f, reach, by: p.Id))
                {
                    ModHit(f, p.Id, dmg, Defs.ArcaneShot, (f.Pos - p.Pos).Normalized());
                    PsSiphonFrom(p, dmg);
                }
                BroadcastFx(FxKind.Slash, p.Pos, p.Pos + V2.FromAngle(ang) * reach, PsViolet, 0.9f, 0.2f, Sfx.Hit);
                return;
            }
            int n = Math.Max(1, atk.Shots);
            for (int i = 0; i < n; i++)
            {
                shotSfx = i == 0 ? Sfx.PossessShot : Sfx.None;  // (one sound a volley)
                V2 dir = atk.Ring ? V2.FromAngle(MathX.Tau * i / n + AnimT) : V2.FromAngle(ang + (i - (n - 1) * 0.5f) * atk.Spread);
                var b = SpawnBullet(Defs.ArcaneShot, p.Pos + dir * e.Radius, dir * 650f, 0f, atk.Range / 650f, dmg, p.Id);
                shotSfx = null;
                if (b != null)
                    b.Siphon = true;
            }
        }

        /// OnBulletHit: a possessed enemy's shot landed.
        void PsShotHit(Bullet b)
        {
            Player p;
            if (b.Siphon && Players.TryGetValue(b.Owner, out p))
                PsSiphonFrom(p, b.Dmg);
        }

        /// Soul Siphon: part of the damage heals the most-hurt teammate near the host, your statue included.
        void PsSiphonFrom(Player p, float dmg)
        {
            if (!p.PsUp)
                return;
            Player best = null;
            float frac = 1f;
            foreach (var q in Players.Values)
            {
                if (q.Downed || q.Hp >= q.MaxHp)
                    continue;
                V2 at = q.Id == p.Id ? p.PsBody : q.Pos;
                if (at.FartherThan(p.Pos, PsSiphonR))
                    continue;
                float f = q.Hp / q.MaxHp;
                if (f < frac)
                {
                    frac = f;
                    best = q;
                }
            }
            if (best == null)
                return;
            p.PsHealed += Heal(best, dmg * PsSiphon * p.Stats.PsSiphonMult, p);  // (Deep Possession: more)
            if (p.PsLinkCd <= 0f)
            {
                p.PsLinkCd = PsLinkEvery;
                BroadcastFx(FxKind.Link, p.Pos, best.Id == p.Id ? p.PsBody : best.Pos, PsMend, 0f, 0.3f, Sfx.None);
            }
        }

        /// Combat.Damage: what would hurt you while you're in an enemy hurts the host instead (the statue's own hits pass).
        bool PsRedirect(Player p, float amount)
        {
            if (!PsOn(p) || psStatueHit)
                return false;
            Enemy e = PsHostOf(p);
            if (e != null)
                HurtEnemy(e, amount, 0);
            return true;
        }

        /// EnemyShotHits: an enemy shot near a possessing player hits the host (in full) or the statue (PsStatueTaken).
        bool PsShotHits(Player p, Bullet b)
        {
            Enemy e = PsHostOf(p);
            if (e != null && b.Pos.CloserThan(p.Pos, e.Radius + b.Radius))
            {
                scratchIds.Add(b.Id);
                HurtEnemy(e, b.Dmg, 0);
                return true;
            }
            if (b.Pos.CloserThan(p.PsBody, p.Def.BodyR * 0.8f + b.Radius))
            {
                scratchIds.Add(b.Id);
                psStatueHit = true;
                Damage(p, b.Dmg * PsStatueTaken, ShotSource(b));
                psStatueHit = false;
                return true;
            }
            return false;
        }

        /// EnemyAI: with no one to target while someone possesses an enemy, an enemy wanders near where it is.
        V2 PsWander(Enemy e) => ClampToArena(e.Pos + V2.FromAngle(e.Id * 1.7f + AnimT * 0.35f) * 60f, e.Radius);

        /// Every game: the possessed enemy is drawn where its player stands.
        void PsPinDisp()
        {
            foreach (var p in Players.Values)
            {
                var e = PsHostOf(p);
                if (e != null)
                    e.Disp = p.Disp;
            }
        }

        // --- Network: the player's Possess fields (SyncPlayer) ---

        void SyncPossess(NetSync s, Player p)
        {
            s.Float(ref p.PsT);
            if (p.PsT > 0f)
            {
                s.Int(ref p.PsEnemy);
                s.Vec(ref p.PsBody);
            }
        }
    }
}
