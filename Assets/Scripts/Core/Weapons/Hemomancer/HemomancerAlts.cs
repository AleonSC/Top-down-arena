using System;

namespace Arena
{
    /// The Hemomancer's late Alts' host state (LateAlts.cs).
    public partial class Player
    {
        public float HmLeapAt, HmSwallowAt, HmDrawAt, HmMawAt, HmLampreyAt;  // host: the host clock when each Alt is ready again
        public readonly ThirstPlay Thirst = new ThirstPlay();  // host: the Transfusion Darts' chain (TransfusionDarts.cs)
    }

    /// The Hemomancer's late Alts (the hub: LateAlts.cs), each on the weapon-action key over Msg.WeaponDash like the Rivet Fan
    /// (RivetGun.cs): your own game keeps the cooldown (hemoAltCd) and sends the press; the host checks it again on its clock.
    ///   - Gore Mortar, the Red Leap (WeaponAlt.RedLeap): its own file and effect, RedLeap.cs.
    ///   - Leech Tendrils, Swallow Whole (WeaponAlt.SwallowWhole): its own file and effect, SwallowWhole.cs.
    ///   - Transfusion Darts, Full Draw (WeaponAlt.FullDraw): FullDraw.cs has its rules; only the press and the cooldown are here.
    ///   - Sanguine Orb, the Crimson Maw (WeaponAlt.CrimsonMaw): its own file and effect, CrimsonMaw.cs.
    ///   - Vein Tether, Lamprey (WeaponAlt.Lamprey): its own file and effect, Lamprey.cs.
    ///   - Blood Lash, Thousand Lashes (WeaponAlt.ThousandLashes): its own file and effects, BloodLash.cs.
    public partial class Game
    {
        static readonly WeaponId[] HaWeapons = { WeaponId.GoreMortar, WeaponId.LeechTendrils, WeaponId.TransfusionDarts, WeaponId.SanguineOrb, WeaponId.VeinTether, WeaponId.BloodLash };
        static readonly byte[] HaKinds = { WeaponAlt.RedLeap, WeaponAlt.SwallowWhole, WeaponAlt.FullDraw, WeaponAlt.CrimsonMaw, WeaponAlt.Lamprey, WeaponAlt.ThousandLashes };
        static readonly float[] HaCds = { RedLeapCd, SwallowCd, DrawCd, CrimsonMawCd, LampreyCd, LashAltCd };
        readonly float[] hemoAltCd = new float[6];  // your own game: until each is ready again

        static int HaSlot(WeaponId id) => Array.IndexOf(HaWeapons, id);

        /// Your own game: Alt with one of these. True when it sent something.
        bool LocalHemomancerAlts(Player me, V2 aimAt, bool held, bool pressed, bool released, float dt)
        {
            for (int i = 0; i < hemoAltCd.Length; i++)
                hemoAltCd[i] = Math.Max(0f, hemoAltCd[i] - dt);
            LocalFullDraw(me, dt);  // the dash of one under way (FullDraw.cs)
            int k = HaSlot(me.Weapon.Id);
            if (!pressed || k < 0 || hemoAltCd[k] > 0f || !HaCanLocal(me, k, aimAt))
                return false;
            hemoAltCd[k] = HaCds[k];
            if (k == 0)
                BeginRedLeap(me, aimAt = RedLeapSpot(me, aimAt));  // (RedLeap.cs)
            else if (k == 2)
            {
                var e = DrawPick(me, aimAt);
                StartFullDraw(e);
                aimAt = e.Pos;  // (so the host picks the same one)
            }
            if (IsHost)
                HostWeaponDash(MyId, HaKinds[k], aimAt);
            else
            {
                var w = Proto.Begin(Msg.WeaponDash);
                w.Write(HaKinds[k]);
                w.Write(aimAt);
                session.SendToHost(Proto.End(w));
            }
            return true;
        }

        /// The Blood Golem and the Sacrificial Ritual's spirit put your weapon away, its Alt too: the key is theirs.
        static bool HaPutAway(Player p) => GolOn(p) || SacOn(p);

        /// Your own game: would the press do anything? (Those that need something do nothing, and spend no cooldown, without it.)
        bool HaCanLocal(Player me, int k, V2 aimAt)
        {
            if (HaPutAway(me))
                return false;
            switch (k)
            {
                case 0: return RedLeapReady(me);
                case 2: return CanFullDraw(me, aimAt);
                case 5: return !me.Parrying && !me.Downed && me.StunT <= 0f;
                default: return true;
            }
        }

        /// Host: a Msg.WeaponDash of one of these. True when the kind was one of them (whether or not it went off).
        bool HostHemomancerAlts(Player p, int kind, V2 target)
        {
            int k = Array.IndexOf(HaKinds, (byte)kind);
            if (k < 0)
                return false;
            if (p.Weapon.Id != HaWeapons[k] || p.Downed || p.StunT > 0f || HaPutAway(p) || State == MatchState.GameOver)
                return true;
            switch (k)
            {
                case 0: HostRedLeap(p, target); break;
                case 1: HostSwallow(p); break;
                case 2: HostFullDraw(p, target); break;
                case 3: HostCrimsonMaw(p, target); break;
                case 4: HostLamprey(p); break;
                case 5: HostThousandLashes(p); break;
            }
            return true;
        }

        /// Your own game: how much of the weapon's Alt cooldown is left (1 just used, 0 ready or not one of these).
        public float HemomancerAltCd(WeaponId id)
        {
            int k = HaSlot(id);
            return k < 0 ? 0f : hemoAltCd[k] / HaCds[k];
        }

        /// The cooldown ring's colour: each weapon's own blood.
        public static Rgba? HemomancerAltColor(WeaponId id)
        {
            switch (id)
            {
                case WeaponId.BloodLash: return LashRed;
                case WeaponId.GoreMortar: return Defs.BulletColor(Defs.ClotShot);
                case WeaponId.LeechTendrils: return Defs.BulletColor(Defs.LeechShot);
                case WeaponId.TransfusionDarts: return Defs.BulletColor(Defs.TransfuseShot);
                case WeaponId.SanguineOrb: return Defs.BulletColor(Defs.SanguineShot);
                case WeaponId.VeinTether: return Defs.BulletColor(Defs.VeinShot);
            }
            return null;
        }

        /// Host, every tick.
        void TickHemomancerAlts(float dt)
        {
            TickDartsOut(dt);    // the Transfusion Darts in somebody, and those on their way down (TransfusionDarts.cs)
            TickFullDraws(dt);   // FullDraw.cs
            TickCrimsonMaws(dt);  // CrimsonMaw.cs
            TickGulps(dt);       // the great leeches: SwallowWhole.cs
            TickRedLeaps(dt);     // RedLeap.cs
            TickLampreys(dt);    // Lamprey.cs
        }
    }
}
