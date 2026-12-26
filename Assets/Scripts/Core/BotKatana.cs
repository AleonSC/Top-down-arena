using System;

namespace Arena
{
    /// The smart bot's Katana (Docs/KatanaCombo.md), played like a person would:
    /// - Cancel: with one or two enemies in reach it taps the parry after the last quick slash, so the slashes start again. Its
    ///   skill sets how often it manages it (rolled once a combo).
    /// - Play out: with three or more round it, it lets Engetsu and the Momentum Burst come.
    /// - Dash: at an enemy just out of reach, with nothing dangerous in the way (the dash protects it from nothing).
    /// The dash is called from the Katana's Alt rule (BotWeaponAlt.cs), the cancel from SmartBot beside its parry (BotBrain.cs).
    public partial class Game
    {
        float botKatTap, botKatDashIn;
        bool botKatRolled;
        Random botKatRng;
        public int BotKatanaCancels, BotKatanaDashes, BotKatanaBursts;  // (tests)

        /// Tap the parry now (after BotParry had nothing to block)?
        bool BotKatanaCancel(Player me, float dt)
        {
            if (me.Weapon.Id != WeaponId.Katana)
                return false;
            if (botKatTap > 0f)
            {
                botKatTap -= dt;
                botParryDown = 0f;  // (the shield was up: the next raise isn't a perfect one)
                return true;
            }
            if (me.KatanaNext != KatanaMoon)
            {
                botKatRolled = false;
                return false;
            }
            if (botKatRolled || me.KatanaIdle < 0.05f || me.ParryBroken > 0f || me.StunT > 0f)
                return false;  // (the last slash lands first)
            botKatRolled = true;
            if (botKatRng == null)
                botKatRng = NewRng();
            if (EnemiesNear(me.Pos, KatanaBurstRadius) >= 3 || botKatRng.NextDouble() > (BotLevel == BotSkill.Expert ? 0.95 : BotLevel == BotSkill.Casual ? 0.3 : 0.7))
            {
                BotKatanaBursts++;
                return false;
            }
            BotKatanaCancels++;
            botKatTap = 0.06f;
            return true;
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): the dash, at an enemy just out of reach.
        static bool KatanaBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            var me = v.Me;
            g.botKatDashIn -= dt;
            float reach = MeleeReach(me, me.Weapon.Reach), gap = v.ShootAt == null ? 0f : v.ShootD - v.ShootAt.Radius;
            if (late || v.ShootAt == null || g.botKatDashIn > 0f || g.BotDanger > 1f || gap < reach || gap > reach + KatanaDashLen * 1.4f)
                return false;
            if (g.botKatRng == null)
                g.botKatRng = NewRng();
            aimAt = v.ShootAt.Pos;
            if (Math.Abs(MathX.WrapPi((aimAt - me.Pos).Angle - me.Aim)) > 0.3f || !g.Tap(true, KatanaDashCd + 0.05f))
                return false;  // (it dashes the way it faces: turned to it first)
            g.botKatDashIn = 0.3f + (float)g.botKatRng.NextDouble() * 0.8f;
            g.BotKatanaDashes++;
            return true;
        }
    }
}
