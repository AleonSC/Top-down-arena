namespace Arena
{
    /// The hub for the Alts of the seventeen weapons that had none (owner, Dec 1 2026): each class group keeps its Alts in its own
    /// file and plugs in here, so the groups never edit the same lines.
    ///   - SoldierElementAlts.cs: Burst SMG (Mag Dump), Radiant Orb (Supernova), Chain Light (Chain Wheel)
    ///   - SummonerAlts.cs: Golem Staff (Rally), Sprite Staff (Bloom), Treant Rod (Uproot), Wisp Lantern (Lock-Up, LockUp.cs), Spirit Chalk (Whale Breach, SpiritChalk.cs), Imp Caller (Ring Dance, ImpCaller.cs)
    ///   - HemomancerAlts.cs: Gore Mortar (Red Leap, RedLeap.cs), Leech Tendrils (Swallow Whole), Transfusion Darts (Full Draw, FullDraw.cs), Sanguine Orb (Crimson Maw),
    ///     Vein Tether (Snap)
    ///   - NinjaEngineerAlts.cs: Spirit Fan (Great Fan, GreatFan.cs), Iron Fist (Ram), Stasis Gun (Triage), Vector Blade (Overdrive)
    ///   - CallingAlts.cs: the Soldier's Calling weapons (WeaponAlt.Calling)
    /// Each goes over Msg.WeaponDash with its WeaponAlt kind (85-101): LocalWeaponDash calls LocalLateAlts, HostWeaponDash calls
    /// HostLateAlts, the host tick calls TickLateAlts, and the HUD's cooldown ring under you (TankAltLook.cs) asks LateAltCd/LateAltColor.
    public partial class Game
    {
        /// Your own game: the weapon-action key this frame (`held`, `pressed` already false while downed or stunned, `released`).
        /// True when one of the late Alts handled it (LocalWeaponDash stops there).
        bool LocalLateAlts(Player me, V2 aimAt, bool held, bool pressed, bool released, float dt)
        {
            bool done = LocalSoldierElementAlts(me, aimAt, held, pressed, released, dt);
            done |= !done && LocalSummonerAlts(me, aimAt, held, pressed, released, dt);
            done |= !done && LocalHemomancerAlts(me, aimAt, held, pressed, released, dt);
            done |= !done && LocalNinjaEngineerAlts(me, aimAt, held, pressed, released, dt);
            done |= LocalCallingAlts(me, aimAt, pressed && !done, dt);
            return done;
        }

        /// Host: a Msg.WeaponDash of one of the late Alts' kinds. True when it was one.
        bool HostLateAlts(Player p, int kind, V2 target)
        {
            return HostSoldierElementAlts(p, kind, target) || HostSummonerAlts(p, kind, target)
                || HostHemomancerAlts(p, kind, target) || HostNinjaEngineerAlts(p, kind, target) || HostCallingAlts(p, kind, target);
        }

        /// Host, every tick.
        void TickLateAlts(float dt)
        {
            TickSoldierElementAlts(dt);
            TickSummonerAlts(dt);
            TickHemomancerAlts(dt);
            TickNinjaEngineerAlts(dt);
            TickCallingAlts(dt);
        }

        /// Your own game: how much of the weapon's late Alt cooldown is left (1 just used, 0 ready), for the ring under you.
        public float LateAltCd(WeaponId id)
        {
            float f = SoldierElementAltCd(id);
            if (f <= 0f) f = SummonerAltCd(id);
            if (f <= 0f) f = HemomancerAltCd(id);
            if (f <= 0f) f = NinjaEngineerAltCd(id);
            if (f <= 0f) f = CallAltLeft(id);
            return f;
        }

        public static bool HasLateAlt(WeaponId id)
        {
            if (HasCallAlt(id))
                return true;
            switch (id)
            {
                case WeaponId.RadiantOrb: case WeaponId.ChainLight: case WeaponId.BurstSmg:
                case WeaponId.GolemStaff: case WeaponId.SpriteStaff: case WeaponId.TreantRod: case WeaponId.WispLantern: case WeaponId.ImpCaller: case WeaponId.SpiritChalk:
                case WeaponId.GoreMortar: case WeaponId.LeechTendrils: case WeaponId.TransfusionDarts: case WeaponId.SanguineOrb: case WeaponId.VeinTether:
                case WeaponId.SpiritFan: case WeaponId.IronFist: case WeaponId.StasisGun: case WeaponId.VectorBlade:
                    return true;
            }
            return false;
        }

        /// The colour of the cooldown ring under you (each group's own tone).
        public static Rgba LateAltColor(WeaponId id) => SoldierElementAltColor(id) ?? SummonerAltColor(id) ?? HemomancerAltColor(id) ?? NinjaEngineerAltColor(id) ?? CallAltColor(id) ?? new Rgba(1f, 1f, 1f);
    }
}
