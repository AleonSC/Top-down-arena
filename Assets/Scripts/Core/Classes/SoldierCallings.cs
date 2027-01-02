using System;
using System.Collections.Generic;

namespace Arena
{
    /// The Soldier's Callings (Docs/Callings.md, "Soldier"): three per role, each a weapon that exists only for that Calling,
    /// with two cards and a Very Rare capstone. Each role's three come one of each way:
    ///   - **Replace** (Siege Cannon, Defib Cannon, Railspike): a massive weapon that takes the lobby weapon's place for the
    ///     rest of the run (Recalc sets `Player.Weapon`; every game works it out from the cards, nothing new is sent).
    ///   - **Second slot** (Slug Breacher, Nano Sprayer, Rocket Pod): you keep the lobby weapon and the Swap weapon key
    ///     (`Msg.CallingSwap`) puts the Calling's weapon in your hands, or back (`Player.SecondOut`, replicated).
    ///   - **Auto-fire** (Flak Mount, Lifeline Tether, Shoulder Minigun): a shoulder mount that works on its own beside your
    ///     weapon (TickSoldierCallings; `Player.MountAim`, `MountSpin` and `TetherTo` replicated for the look).
    /// Look: Game/SoldierCallingsLook.cs. Test suite `soldiercallings`; preview `SOLDIERCALL=<calling>[,<s>]`.
    public partial class Game
    {
        // --- What each Calling is ----------------------------------------------------------------------------------------

        public enum CallingWay : byte { None, Replace, SecondSlot, AutoFire }

        /// Is this one of the Soldier's Callings?
        public static bool SoldierCalling(CallingId c) => c >= CallingId.SiegeCannon && c <= CallingId.ShoulderMinigun;

        public static CallingWay WayOf(CallingId c)
        {
            switch (c)
            {
                case CallingId.SiegeCannon: case CallingId.DefibCannon: case CallingId.Railspike: return CallingWay.Replace;
                case CallingId.SlugBreacher: case CallingId.NanoSprayer: case CallingId.RocketPod: return CallingWay.SecondSlot;
                case CallingId.FlakMount: case CallingId.LifelineTether: case CallingId.ShoulderMinigun: return CallingWay.AutoFire;
                default: return CallingWay.None;
            }
        }

        /// The weapon a Calling gives (null for the mounts and the Summoner's minions).
        public static WeaponDef CallingWeapon(CallingId c)
        {
            switch (c)
            {
                case CallingId.SiegeCannon: return Defs.WeaponOf(WeaponId.SiegeCannon);
                case CallingId.SlugBreacher: return Defs.WeaponOf(WeaponId.SlugBreacher);
                case CallingId.DefibCannon: return Defs.WeaponOf(WeaponId.DefibCannon);
                case CallingId.NanoSprayer: return Defs.WeaponOf(WeaponId.NanoSprayer);
                case CallingId.Railspike: return Defs.WeaponOf(WeaponId.Railspike);
                case CallingId.RocketPod: return Defs.WeaponOf(WeaponId.RocketPod);
                default: return null;
            }
        }

        /// The player's run Calling, from their cards.
        public static CallingId CallingNow(Player p) => Upgrades.CallingOf(p.Taken);

        /// Can this player swap weapons (a second-slot Calling)?
        public static bool HasSecondSlot(Player p) => WayOf(CallingNow(p)) == CallingWay.SecondSlot;

        /// Recalc: the weapon in the player's hands. The lobby weapon is kept (`LobbyWeapon`) so a swap can go back to it.
        static void PickCallingWeapon(Player p)
        {
            if (p.Weapon == null || p.Weapon.Calling == CallingId.None)
                p.LobbyWeapon = p.Weapon;  // (whatever set it last: the lobby, a drill, a dev tool)
            var c = CallingNow(p);
            var cw = CallingWeapon(c);
            if (WayOf(c) != CallingWay.SecondSlot)
                p.SecondOut = false;
            p.Weapon = cw != null && (WayOf(c) == CallingWay.Replace || p.SecondOut) ? cw : p.LobbyWeapon ?? p.Weapon;
        }

        // --- Weapons ------------------------------------------------------------------------------------------------------

        /// Never in a lobby place (WeaponDef.Calling): Defs.WeaponRegistry keeps them aside.
        internal static readonly WeaponDef[] SoldierCallingWeapons =
        {
            SiegeCannonDef(),
            SlugBreacherDef(),
            DefibCannonDef(),
            NanoSprayerDef(),
            RailspikeDef(),
            RocketPodDef(),
        };

        // --- Cards ---------------------------------------------------------------------------------------------------------

        static UpgradeDef Call(Role r, CallingId c, string name, string desc, Action<Stats> also = null) =>
            new UpgradeDef { Rarity = Rarity.Rare, Kit = Arena.Kit.Soldier, Role = r, Calling = c, CallingTier = 1, MaxStacks = 1, Name = name, Desc = desc,
                Apply = s => { s.Calling = (int)c; if (also != null) also(s); } };

        static UpgradeDef CallCard(Role r, CallingId c, string name, string desc, Action<Stats> apply) =>
            new UpgradeDef { Rarity = Rarity.Rare, Kit = Arena.Kit.Soldier, Role = r, Calling = c, CallingTier = 2, MaxStacks = 2, Name = name, Desc = desc, Apply = apply };

        static UpgradeDef Capstone(Role r, CallingId c, string name, string desc, Action<Stats> apply) =>
            new UpgradeDef { Rarity = Rarity.VeryRare, Kit = Arena.Kit.Soldier, Role = r, Calling = c, CallingTier = 3, MaxStacks = 1, Name = name, Desc = desc, Apply = apply };

        /// Several lists as one, in order.
        static UpgradeDef[] AllCards(params UpgradeDef[][] lists)
        {
            var all = new List<UpgradeDef>();
            foreach (var l in lists)
                all.AddRange(l);
            return all.ToArray();
        }

        /// Tier 1 the Calling, tier 2 its cards (2 stacks), tier 3 the capstone. Each role sees only its own three.
        internal static readonly UpgradeDef[] SoldierCallingCards = AllCards(
            // Tank
            SiegeCannonCards(),
            SlugBreacherCards(),
            FlakMountCards(),
            // Healer
            DefibCannonCards(),
            NanoSprayerCards(),
            LifelineTetherCards(),
            // DPS
            RailspikeCards(),
            RocketPodCards(),
            ShoulderMinigunCards());

        // --- Fire ------------------------------------------------------------------------------------------------------------

        /// A full charge (or a batted slug): every screen knows by Msg.Spawn's Full bit.
        static void MarkFull(Bullet b)
        {
            b.Full = true;
            if (b.Sent != null)
                b.Sent.Full = true;
        }

        /// Host: a held weapon's repeating cue (the Nano Sprayer's hiss, the Stasis Gun's hum, the Leech Tendrils' drain, the Vein Tether's throb, Static Shock's crackle, the Wyvern's breath), at most every `every` seconds a player.
        readonly Dictionary<long, float> heldCueAt = new Dictionary<long, float>();

        /// `silent`: only start the wait (a held weapon whose first moment has a sound of its own).
        void HeldCue(Player p, Sfx sfx, float every, bool silent = false)
        {
            long key = ((long)p.Id << 16) | (ushort)sfx;
            float at;
            if (heldCueAt.TryGetValue(key, out at) && hostClock - at < every && hostClock >= at)
                return;
            heldCueAt[key] = hostClock;
            if (!silent)
                BroadcastSound(sfx);
        }

        static bool InArc(V2 from, float aim, float half, V2 at) => Math.Abs(MathX.WrapPi((at - from).Angle - aim)) <= half;

        // --- Shots landing (Combat.cs) ------------------------------------------------------------------------------------

        /// A Calling shot hit an enemy (OnBulletHit).
        void CallShotHit(Bullet b, Enemy e)
        {
            Player p;
            if (b.CallShot == 0 || !Players.TryGetValue(b.Owner, out p))
                return;
            switch ((CallingId)b.CallShot)
            {
                case CallingId.SlugBreacher:
                    SlugHits(p, b, e);  // (SlugBreacher.cs)
                    break;
                case CallingId.FlakMount:
                    MittHits(p, b, e);  // (FlakMount.cs)
                    break;
                case CallingId.DefibCannon:
                    BeatHits(p, b, e);  // (DefibCannon.cs)
                    break;
                case CallingId.Railspike:
                    SpikeHits(p, b, e);  // (Railspike.cs)
                    break;
            }
        }

        /// A Calling shot's splash went off on what it hit (the splash loop): the Siege Cannon's knockback, stun and bomblets.
        void CallShotBurst(Bullet b)
        {
            Player p;
            if (!Players.TryGetValue(b.Owner, out p))
                return;
            if (b.CallShot == (byte)CallingId.RocketPod)
                CallFx(p, CallCircusHit, b.Pos, b.Splash, Sfx.CircusLand);
            if (b.CallShot != (byte)CallingId.SiegeCannon)
                return;
            foreach (var e in FoesInCircle(b.Pos, b.Splash, by: p.Id))
            {
                V2 away = e.Pos - b.Pos;
                Shove(e, (away.Length > 1f ? away.Normalized() : V2.FromAngle(b.Vel.Angle)) * SiegeKnock * (1f - 0.5f * away.Length / Math.Max(1f, b.Splash)));
                if (p.Stats.SiegeStun > 0f)
                    StunFor(e, p.Stats.SiegeStun);
            }
            CallFx(p, CallShell, b.Pos, b.Splash);
            for (int i = 0; i < b.Frags; i++)
            {
                V2 d = V2.FromAngle(MathX.Tau * i / b.Frags + Rand(-0.3f, 0.3f));
                var nb = SpawnBullet(Defs.GrenadeShot, b.Pos + d * 8f, d * 240f, 0f, 0.35f, b.Dmg * 0.35f, b.Owner);
                nb.Splash = 40f * AreaMult(p);
                nb.Bomblet = true;
                nb.Burst = 1;
            }
            b.Frags = 0;
        }

        /// A Calling shot's flight ended without a hit (the landed loop). True: handled.
        bool CallShotLanded(Bullet b)
        {
            if (b.CallShot == 0)
                return false;
            Player p;
            if (b.CallShot == (byte)CallingId.SlugBreacher)
            {
                if (Players.TryGetValue(b.Owner, out p))
                    SlugBoom(p, b.Pos, b.Dmg, 0);
                return true;
            }
            foreach (var e in FoesInCircle(b.Pos, b.Splash, by: b.Owner))
                HurtEnemy(e, b.Dmg * SiegeCloseShare, b.Owner);
            BroadcastFx(FxKind.Boom, b.Pos, Defs.BulletColor(b.Kind), b.Splash, 0.3f, Sfx.Explode);
            PropBlast(b.Pos, b.Splash, b.Owner);
            CallShotBurst(b);
            return true;
        }

        void StunFor(Enemy e, float t) => Stun(e, e.Def.IsBoss ? t * 0.35f : t);

        void Shove(Enemy e, V2 by) => PushFoe(e, by);

        // --- The swap (second-slot Callings) ------------------------------------------------------------------------------

        /// Your game: the Swap weapon key was pressed.
        void LocalSwap(Player me)
        {
            if (!HasSecondSlot(me) || me.Downed)
                return;
            Sounds.Add(Sfx.DiskClick);
            if (IsHost)
            {
                DoSwap(me);
                return;
            }
            session.SendToHost(Proto.End(Proto.Begin(Msg.CallingSwap)));
        }

        public void OnCallingSwap(int peer)
        {
            Player p;
            if (Players.TryGetValue(peer, out p) && HasSecondSlot(p) && !p.Downed)
                DoSwap(p);
        }

        /// Host: the other weapon into the player's hands (Recalc picks it; the snapshot tells everyone).
        void DoSwap(Player p)
        {
            p.SecondOut = !p.SecondOut;
            p.FireCd = Math.Max(p.FireCd, 0.2f);
            p.BowRelease = 0f;
            if (p.SecondOut && p.Stats.BreachClear && CallingNow(p) == CallingId.SlugBreacher)
                p.CallingN = BreachLoads;  // Breach and Clear
            Recalc(p);
            BroadcastFx(FxKind.Ring, p.Pos, Rgba.Gold, p.Def.BodyR + 12f, 0.2f, Sfx.None);
        }

        void SyncSoldierCalling(NetSync s, Player p)
        {
            bool was = p.SecondOut;
            s.Bool(ref p.SecondOut);
            s.Float(ref p.MountAim);
            s.Byte(ref p.MountSpin);
            s.Byte(ref p.TetherTo);
            s.Byte(ref p.CallingN);
            if (s.Reading && was != p.SecondOut)
                Recalc(p);  // (the weapon in their hands)
        }

        // --- The mounts (host) --------------------------------------------------------------------------------------------

        void TickSoldierCallings(float dt)
        {
            TickLocusts(dt);  // (NanoSprayer.cs)
            TickCircus();     // (RocketPod.cs)
            foreach (var p in Players.Values)
            {
                var c = CallingNow(p);
                if (!SoldierCalling(c))
                    continue;
                if (p.CallingT > 0f)
                    p.CallingT -= dt;
                if (c != CallingId.ShoulderMinigun)
                    p.MountSpin = 0;
                if (c != CallingId.LifelineTether)
                    p.TetherTo = 0;
                if (p.Downed || !Battle)
                {
                    p.MountSpin = 0;
                    p.TailT = p.TailLands = 0f;  // (ShoulderMinigun.cs)
                    p.TetherTo = 0;
                    continue;
                }
                if (c == CallingId.FlakMount) TickFlakMount(p, dt);
                else if (c == CallingId.LifelineTether) TickTether(p, dt);
                else if (c == CallingId.ShoulderMinigun) TickMinigun(p, dt);
                else if (c == CallingId.DefibCannon) TickBeats(p);  // (DefibCannon.cs)
            }
        }

        /// Where a mount sits: over the right shoulder.
        public static V2 MountPos(Player p) => p.Pos + V2.FromAngle(p.Aim + MathX.Pi * 0.5f) * (p.Def.BodyR * 0.8f) + new V2(0f, -6f);

    }
}
