using System;
using System.Collections.Generic;

namespace Arena
{
    /// Torii Gate, the Ofuda's Alt (picked from Docs/OfudaRework.md; WeaponAlt.ToriiGate, 9 s): a charm slapped on the floor slides out towards your cursor
    /// (ToriiNear to ToriiFar px) and ToriiRise later a red gate stands there for ToriiTime, across your aim, ToriiHalf px to each side.
    ///   - Enemy shots that cross it burn, big ones too (not the red aimed ones, nor what's lobbed over it).
    ///   - Your side's shots that cross it, from either side, hit and heal ToriiBoost harder, once each; so does a Paper Serpent led through, while the gate stands.
    ///   - Each player who walks through heals ToriiHeal and is swift (Player.SwiftT) for ToriiSwift s, once a gate.
    /// One gate each. On the wire: ZoneKind.ToriiGate (Aim the way it faces, Radius half its width, T of Duration) and FxKind.ToriiPass; every screen works out the
    /// shots that cross for itself (Bullet.Gilt). Looks: Game/Views/Models/SerpentMoves.cs.
    public partial class Game
    {
        public const float ToriiCd = 9f, ToriiTime = 4f, ToriiRise = 0.5f, ToriiHalf = 60f, ToriiNear = 60f, ToriiFar = 150f;
        public const float ToriiBoost = 1.4f, ToriiHeal = 15f, ToriiSwift = 3f, ToriiPassTime = 0.6f;
        const float ToriiStep = 120f;  // px in one tick: further is a blink, not a walk or a dash

        float toriiLocalCd;  // your own game: until the Alt can go again (the ring under your feet)
        public float ToriiLocalCd => toriiLocalCd;

        public static float ToriiHalfOf(Player p) => ToriiHalf * AreaMult(p) * p.Stats.ToriiWidthMult;

        /// Your own game: Alt with the Ofuda. True when the weapon is out (the Alt is its own).
        bool LocalToriiGate(Player me, bool pressed, V2 aimAt, float dt)
        {
            toriiLocalCd = Math.Max(0f, toriiLocalCd - dt);
            if (me.Weapon.Id != WeaponId.Ofuda)
                return false;
            if (pressed && toriiLocalCd <= 0f)
            {
                toriiLocalCd = ToriiCd;
                SendWeaponAlt(WeaponAlt.ToriiGate, aimAt);  // (FlameStream.cs: Msg.WeaponDash, or straight in on the host)
            }
            return true;
        }

        readonly Dictionary<int, V2> toriiWas = new Dictionary<int, V2>();  // where each player was last tick

        void HostToriiGate(Player p, V2 target)
        {
            if (AltBlocked(p, WeaponId.Ofuda, p.ToriiReadyAt) || p.SwallowT > 0f)
                return;
            p.ToriiReadyAt = hostClock + ToriiCd - 0.1f;  // (a little slack for the caster's own timer)
            foreach (var z in new List<Zone>(Zones.Values))
                if (z.Kind == ZoneKind.ToriiGate && z.Owner == p.Id)
                    Zones.Remove(z.Id);
            V2 to = target - p.Pos;
            float aim = to.Length > 1f ? to.Angle : p.Aim;
            V2 dir = V2.FromAngle(aim);
            float far = Math.Max(ToriiNear, Math.Min(ToriiFar, to.Length));
            while (far > 20f && SerpentWalled(p.Pos, p.Pos + dir * far))
                far -= 10f;  // (this side of a wall)
            var gate = AddZone(ZoneKind.ToriiGate, p, ClampToArena(p.Pos + dir * far, 20f), ToriiHalfOf(p), ToriiRise + ToriiTime);
            gate.Aim = aim;
            BroadcastSound(Sfx.ToriiDrop);
            p.Run.ShotsFired++;
        }

        static bool ToriiUp(Zone z) => z.Kind == ZoneKind.ToriiGate && z.Duration - z.T >= ToriiRise;

        /// Does the way from `a` to `b` cross that gate?
        static bool ToriiCrossed(Zone z, V2 a, V2 b, float r)
        {
            V2 d = V2.FromAngle(z.Aim);
            float da = (a - z.Pos).Dot(d), db = (b - z.Pos).Dot(d);
            if (da > 0f == db > 0f)
                return false;
            V2 at = a + (b - a) * (da / (da - db));
            return Math.Abs((at - z.Pos).Dot(d.Orthogonal())) <= z.Radius + r;
        }

        readonly List<Zone> toriiUp = new List<Zone>();

        /// Before the shots move: the gates that stand.
        void PrepareToriiGates()
        {
            toriiUp.Clear();
            foreach (var z in Zones.Values)
                if (ToriiUp(z))
                    toriiUp.Add(z);
        }

        /// On every screen, as a shot has moved: true if it burns on a gate. One of ours comes out of it harder.
        bool ToriiTakes(Bullet b)
        {
            bool foe = Defs.IsEnemyShot(b.Kind);
            if (foe ? Defs.Unblockable(b.Kind) || Lobbed(b.Kind) : b.Gilt)
                return false;
            foreach (var z in toriiUp)
            {
                if (!ToriiCrossed(z, b.Prev, b.Pos, b.Radius))
                    continue;
                if (foe)
                {
                    AddFx(FxKind.Spark, b.Pos, OfudaRed, b.Radius + 9f, 0.3f);
                    if (IsHost && Players.TryGetValue(z.Owner, out var p))
                        HeldCue(p, Sfx.ToriiBurn, 0.08f);
                    return true;
                }
                b.Gilt = true;
                b.Dmg *= ToriiBoost;
                b.HealAlly *= ToriiBoost;
                return false;
            }
            return false;
        }

        /// Whether that ribbon, its head first, is gilt: it's through a standing gate, or it was and there is still one.
        public bool ToriiGilds(bool gilt, List<V2> body, int charms, V2 head)
        {
            foreach (var z in Zones.Values)
            {
                if (!ToriiUp(z))
                    continue;
                if (gilt)
                    return true;
                V2 a = head;
                for (int i = body.Count - 1, k = 0; i >= 0 && k < charms; i--, k++)
                {
                    if (ToriiCrossed(z, a, body[i], 0f))
                        return true;
                    a = body[i];
                }
            }
            return false;
        }

        /// Host, every tick: who has walked through.
        void TickToriiGates()
        {
            foreach (var q in Players.Values)
            {
                bool before = toriiWas.TryGetValue(q.Id, out V2 was);
                toriiWas[q.Id] = q.Pos;
                if (!before || q.Downed || q.WarpT > 0f || was.FartherThan(q.Pos, ToriiStep))
                    continue;
                foreach (var z in Zones.Values)
                {
                    if (!ToriiUp(z) || !ToriiCrossed(z, was, q.Pos, 0f) || z.Passed != null && z.Passed.Contains(q.Id))
                        continue;
                    (z.Passed ?? (z.Passed = new HashSet<int>())).Add(q.Id);
                    Players.TryGetValue(z.Owner, out var p);
                    string src = CreditTo("weapon");
                    Heal(q, ToriiHeal * z.DmgMult * (p != null ? p.Stats.SerpentHealMult : 1f), p);
                    dmgSrc = src;
                    q.SwiftT = Math.Max(q.SwiftT, ToriiSwift);
                    BroadcastFx(FxKind.ToriiPass, q.Pos, new V2(q.Id, z.Id), OfudaGreen, q.Def.BodyR, ToriiPassTime, Sfx.ToriiPass);
                }
            }
        }

        /// WeaponDef.BotAlt (BotWeaponAlt.cs): a gate between itself and what it shoots
        static bool OfudaBotAlt(Game g, AltView v, float dt, bool late, ref bool firing, ref V2 aimAt)
        {
            return !late && v.ShootAt != null && v.ShootD < SerpentReach && g.Tap(g.ToriiLocalCd <= 0f, 1.5f);
        }
    }

    public partial class Player
    {
        public float ToriiReadyAt;  // host, on its clock: when the Torii Gate is ready again
    }
}
