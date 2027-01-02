using System;
using System.Collections.Generic;
using System.IO;

namespace Arena
{
    /// The DPS Hemomancer's Vein Rush (was Hemo Nova), drawn (Docs/Mockups/vein-rush-drawn.html). A toggle:
    ///   - Press it: you sink into a pool of your own blood (rooted, untouchable, VeinPoolTime at most; `Player.VeinPoolT`,
    ///     replicated) and a vein follows your cursor out of it, up to VeinInkMax px (Crimson Tide adds 25%). Nothing is spent yet.
    ///   - Press it again (or let the pool time run out): you pour along the line you drew at VeinRushSpeed, untouchable, and pay
    ///     10% of your max health. Every enemy on the line is cut once (25, more with Blood Price), bleeds, and gives back 2% of
    ///     your max health. Behind you lies a trail of blood (`ZoneKind.VeinTrail`) that slows enemies 30% for 2 s; mastered,
    ///     it bursts after 1 s.
    ///   - Parry (or going down, a stun, the slot changing) closes the vein for free: no cost, no cooldown.
    /// The line is drawn and ridden on your own game (LocalVeinDraw, LocalVeinCarry); Msg.VeinRush tells the host the pool
    /// opened or closed, sends the vein as it grows (the host passes it on to everyone: VeinLines), and carries the line on release. Bots (and the loadout preview) rush straight at the cursor instead.
    /// Drawn in Game/VeinRushLook.cs.
    public partial class Game
    {
        /// Its entry (HemomancerAbilities, Hemomancer.cs): name, cooldown, text, and when a bot uses it.
        static AbilityDef VeinRushDef() => new AbilityDef
        {
            Id = AbilityId.VeinRush, Kit = Kit.Hemomancer, Role = Role.Dps, Choice = 2, Instant = true,
            Name = "Vein Rush", Cooldown = 6f, HealthCost = 0.1f, Desc = "Press to draw a line of blood, press again to rush along it untouchable, bleeding enemies on the way.",
            Capstone = "The trail bursts after 1 s for 20 to everything on it.",
            Bot = b => b.HaveTarget && b.TargetD < 260f && b.Me.Hp > b.Me.MaxHp * 0.3f,
        };

        /// Its upgrade card (HemomancerCards, Hemomancer.cs).
        static UpgradeDef VeinRushCard() => new UpgradeDef { Rarity = Rarity.Rare, RequiresAbility = AbilityId.VeinRush, MaxStacks = 2, Name = "Crimson Tide", Desc = "Vein Rush goes 25% farther, and each enemy it cuts gives back 1% more health",
            Apply = s => { s.RushReach += 0.25f; s.RushRefund += 0.01f; } };

        /// What its ground does (Kits.Zones).
        internal static ZoneDef VeinTrailZone() => new ZoneDef { Name = "Vein Trail", Color = new Rgba(0.85f, 0.12f, 0.2f), Slow = 0.3f };  // the blood a Vein Rush leaves behind (VeinRush.cs): slows enemies on it

        public const float VeinRushReach = 280f;           // a bot's straight rush (Crimson Tide adds 25%)
        public const float VeinInkMax = 720f, VeinPoolTime = 2.5f, VeinRushSpeed = 1900f, VeinTipSpeed = 1700f;  // the most vein you can draw; how long you can draw it; the rush's speed; how fast the vein's tip follows the cursor
        public const float VeinMinInk = 30f, VeinPointGap = 16f;  // less vein than this closes it for free; the gap between the line's points
        public const int VeinMaxPoints = 64;
        public const float VeinRushFxTime = 0.6f;          // the streak and its afterimages fade out after the rush passes
        public const float VeinCutFxTime = 1f;             // a cut's slash, and the blood flying back to the rusher
        public const float TrailBurstAtPublic = 1f;        // (for drawing: when a mastered trail bursts)
        public const float VeinFxChunk = 44f;              // the streak is sent as segments at least this long (FxKind.VeinRush, one each)
        const float RushWidth = 22f;                       // how near the path an enemy must be (plus its radius) to be cut
        const float RushDamage = 25f, RushBleed = 6f;      // the cut; bleed a second (3 stacks' worth, for 3 s)
        const float RushRefund = 0.02f;                    // each enemy cut gives back this share of your max health
        const float TrailTime = 2f, TrailRadius = 24f, TrailGap = 34f;
        const float TrailBurstAt = TrailBurstAtPublic, TrailBurst = 20f;   // mastered: the trail bursts this long after the rush, for this much

        /// How much vein this player can draw (Crimson Tide goes 25% farther).
        public static float VeinInkFor(Player p) => VeinInkMax * p.Stats.RushReach;

        /// Where a straight rush toward `aimAt` lands (bots, the loadout preview): up to its reach, along your aim if the cursor is on you.
        public V2 VeinRushLanding(Player p, V2 aimAt)
        {
            float reach = VeinRushReach * p.Stats.RushReach;
            V2 off = aimAt - p.Pos;
            V2 dir = off.Length > 1f ? off.Normalized() : V2.FromAngle(p.Aim);
            return ClampToArena(p.Pos + dir * reach, p.Def.BodyR);
        }

        // --- Your own game -------------------------------------------------------------------------------------------

        /// The slot whose vein you're drawing (-1: none), and the line so far (arena points; you are its start). Drawn by VeinRushLook.cs.
        public int VeinDrawSlot = -1;
        public readonly List<V2> VeinRoute = new List<V2>();
        public float VeinDrawT;                            // how long the pool has been open
        public V2 VeinTip;                                 // the vein's tip, chasing the cursor
        readonly List<V2> veinCarry = new List<V2>();      // the line you're pouring along (from where you stood)
        float veinCarryS, veinCarryLen;
        bool veinParryWas, veinLineDirty;
        float veinSendT;
        public const float VeinLineSendGap = 0.1f;

        /// Everyone else's veins as they draw them (owner id -> the line from their feet), from Msg.VeinRush host -> all.
        /// Drawn while that player's VeinPoolT is up (VeinRushLook.cs).
        public readonly Dictionary<int, List<V2>> VeinLines = new Dictionary<int, List<V2>>();

        /// A teammate's vein fading out once they rush (or close the pool): the line, where it started, and when (AnimT).
        public class VeinFade
        {
            public readonly List<V2> Line = new List<V2>();
            public V2 From;
            public float At;
        }
        public readonly Dictionary<int, VeinFade> VeinFades = new Dictionary<int, VeinFade>();
        public const float VeinFadeTime = 0.4f;

        /// The press that opens the vein: only when the rush could go (a charge, nothing holding you in place).
        bool CanOpenVein(Player me, int slot) => me.Slots[slot].Charges > 0 && !me.Downed && me.StunT <= 0f && !me.StandOn && !Seated(me)
            && !TankOn(me) && !ArmOn(me) && !Riding(me) && State != MatchState.GameOver && veinCarry.Count == 0;

        /// Pressing the key: you sink into the pool and the vein starts at your feet.
        void OpenVein(Player me, int slot)
        {
            VeinDrawSlot = slot;
            VeinRoute.Clear();
            VeinDrawT = 0f;
            VeinTip = me.Pos;
            veinParryWas = true;  // (a Parry already held doesn't close it at once)
            SendVein(me, 0, null);
        }

        /// Closing it for free: Parry, going down, a stun, the slot changing.
        void CancelVein(Player me)
        {
            if (VeinDrawSlot < 0)
                return;
            VeinDrawSlot = -1;
            VeinRoute.Clear();
            SendVein(me, 1, null);
        }

        /// The key again (or the pool running dry): pour along the line. Too little drawn closes it for free.
        void ReleaseVein(Player me)
        {
            int slot = VeinDrawSlot;
            if (slot < 0)
                return;
            if (InkLength(me.Pos, VeinRoute) < VeinMinInk || !Consume(me, slot, false))
            {
                CancelVein(me);
                return;
            }
            VeinDrawSlot = -1;
            veinCarry.Clear();
            veinCarry.Add(me.Pos);
            veinCarry.AddRange(VeinRoute);
            veinCarryS = 0f;
            veinCarryLen = InkLength(me.Pos, VeinRoute);
            SendVein(me, 2, VeinRoute, slot);
            VeinRoute.Clear();
        }

        /// Your own game, every tick, before you move. True while you're in the pool drawing (then you're rooted: no moving,
        /// firing, parrying or dodging).
        bool LocalVeinDraw(Player me, V2 aimAt, bool parryDown, float dt)
        {
            bool parryPress = parryDown && !veinParryWas;
            veinParryWas = parryDown;
            if (VeinDrawSlot < 0)
                return false;
            if (me.Downed || me.StunT > 0f || HoldControls || State == MatchState.GameOver || me.Slots[VeinDrawSlot].Id != AbilityId.VeinRush || parryPress)
            {
                CancelVein(me);
                return false;
            }
            VeinDrawT += dt;
            V2 want = ClampToArena(aimAt, me.Def.BodyR), off = want - VeinTip;
            float d = off.Length, step = Math.Min(d, VeinTipSpeed * dt);
            if (d > 0.5f)
                VeinTip += off / d * step;
            int had = VeinRoute.Count;
            AddVein(me.Pos, VeinTip, VeinInkFor(me));
            veinSendT -= dt;
            if (VeinRoute.Count != had)
                veinLineDirty = true;
            if (veinLineDirty && veinSendT <= 0f)  // teammates see the vein grow, ten times a second
            {
                SendVein(me, 3, VeinRoute);
                veinLineDirty = false;
                veinSendT = VeinLineSendGap;
            }
            if (VeinDrawT >= VeinPoolTime || InkLength(me.Pos, VeinRoute) >= VeinInkFor(me) - 1f)
                ReleaseVein(me);  // out of time, or out of vein
            return VeinDrawSlot >= 0;
        }

        /// The line goes on to the vein's tip, a point every VeinPointGap, until the vein runs out.
        void AddVein(V2 from, V2 at, float ink)
        {
            var r = VeinRoute;
            if (r.Count >= VeinMaxPoints)
                return;
            V2 last = r.Count > 0 ? r[r.Count - 1] : from;
            float d = last.DistanceTo(at), left = ink - InkLength(from, r);
            if (d < VeinPointGap || left <= 1f)
                return;
            r.Add(d > left ? last + (at - last) * (left / d) : at);
            if (d > left)
                VeinTip = r[r.Count - 1];
        }

        /// Your own game, every tick, before you move: carries you along the line you let go of.
        void LocalVeinCarry(Player me, float dt)
        {
            if (veinCarry.Count == 0)
                return;
            if (me.Downed)
            {
                veinCarry.Clear();
                return;
            }
            veinCarryS = Math.Min(veinCarryLen, veinCarryS + VeinRushSpeed * dt);
            V2 dir;
            me.Pos = PointAlong(veinCarry, veinCarryS, out dir);
            if (!dir.IsZero)
                me.Aim = dir.Angle;
            DashDir = dir;
            dashSpeed = 0f;  // (the dash below adds nothing: you're placed on the line)
            DashT = veinCarryS < veinCarryLen ? (veinCarryLen - veinCarryS) / VeinRushSpeed + dt : 0f;
            if (veinCarryS >= veinCarryLen)
                veinCarry.Clear();
        }

        /// The point `s` px along a line (and the direction it runs there).
        public static V2 PointAlong(List<V2> line, float s, out V2 dir)
        {
            dir = V2.Zero;
            for (int i = 1; i < line.Count; i++)
            {
                float seg = line[i - 1].DistanceTo(line[i]);
                if (seg <= 0f)
                    continue;
                dir = (line[i] - line[i - 1]) / seg;
                if (s <= seg || i == line.Count - 1)
                    return line[i - 1] + dir * Math.Min(s, seg);
                s -= seg;
            }
            return line.Count > 0 ? line[line.Count - 1] : V2.Zero;
        }

        /// Tells the host: 0 the pool opened, 1 it closed for free, 2 pour along this line (slot, count, points).
        void SendVein(Player me, byte op, List<V2> pts, int slot = 0)
        {
            if (IsHost)
            {
                HostVein(me, op, slot, pts);
                return;
            }
            var w = Proto.Begin(Msg.VeinRush);
            w.Write(op);
            if (op == 2 || op == 3)
            {
                int n = Math.Min(pts.Count, VeinMaxPoints);
                if (op == 2)
                    w.Write((byte)slot);
                w.Write((byte)n);
                for (int i = 0; i < n; i++)
                    w.Write(pts[i]);
            }
            session.SendToHost(Proto.End(w));
        }

        // --- Host ----------------------------------------------------------------------------------------------------

        readonly List<V2> veinPtsScratch = new List<V2>();
        List<V2> veinCastRoute;  // the line the cast in progress pours along (null: straight at the target)

        /// Host: a guest's Msg.VeinRush.
        public void OnVeinRush(int peer, BinaryReader r)
        {
            byte op = r.ReadByte();
            int slot = 0;
            veinPtsScratch.Clear();
            if (op == 2 || op == 3)
            {
                if (op == 2)
                    slot = r.ReadByte();
                int n = r.ReadByte();
                for (int i = 0; i < n; i++)
                {
                    V2 q = r.ReadV2();
                    if (q.IsFinite && i < VeinMaxPoints)
                        veinPtsScratch.Add(q);
                }
            }
            Player p;
            if (Players.TryGetValue(peer, out p))
                HostVein(p, op, slot, veinPtsScratch);
        }

        void HostVein(Player p, byte op, int slot, List<V2> pts)
        {
            if (op == 3)
            {
                if (p.VeinPoolT > 0f)
                    BroadcastVeinLine(p.Id, pts);  // the vein so far, for everyone else's screen
                return;
            }
            if (op == 0)
            {
                if (p.Downed || !HasAbility(p, AbilityId.VeinRush))
                    return;
                p.VeinPoolT = VeinPoolTime + 0.3f;  // (slack for the trip back)
                p.InvulnT = Math.Max(p.InvulnT, p.VeinPoolT);
                BroadcastFx(FxKind.Ring, p.Pos, new Rgba(0.85f, 0.12f, 0.2f), 30f, 0.3f, Sfx.VeinRushSink);
                return;
            }
            if (p.VeinPoolT > 0f)  // out of the pool: its own untouchability goes with it, and the vein comes off the other screens
            {
                BroadcastVeinLine(p.Id, null);
                if (p.InvulnT <= p.VeinPoolT + 0.01f)
                    p.InvulnT = 0f;
                p.VeinPoolT = 0f;
            }
            if (op != 2 || slot >= Upgrades.SlotCount || pts == null || pts.Count == 0 || p.Slots[slot].Id != AbilityId.VeinRush)
                return;
            veinCastRoute = pts;
            StepFrom = p.Pos;
            HostAbility(p.Id, slot, pts[pts.Count - 1], IsHost && p.Id == MyId);
            StepFrom = null;
            veinCastRoute = null;
        }

        /// Host: Vein Rush was cast, along the line in `veinCastRoute` or straight at `target` (where the player's own game is carrying them).
        void CastVeinRush(Player p, V2 target, float power, bool mastered)
        {
            V2 from = StepFrom.HasValue && StepFrom.Value.CloserThan(p.Pos, 120f) ? StepFrom.Value : p.Pos;
            var line = new List<V2> { from };
            if (veinCastRoute != null)
            {
                float left = VeinInkFor(p) + 1f;
                V2 at = from;
                foreach (var raw in veinCastRoute)
                {
                    V2 q = ClampToArena(raw, p.Def.BodyR);
                    float d = at.DistanceTo(q);
                    if (d < 0.5f)
                        continue;
                    if (d >= left)
                    {
                        line.Add(at + (q - at) * (left / d));
                        break;
                    }
                    line.Add(q);
                    left -= d;
                    at = q;
                }
            }
            else
                line.Add(target);
            float len = Math.Max(1f, InkLength(from, line));
            p.InvulnT = Math.Max(p.InvulnT, len / VeinRushSpeed + 0.12f);
            var s = p.Stats;
            float dmg = RushDamage * s.DmgMult * power, refund = p.MaxHp * (RushRefund + s.RushRefund);
            var blood = new Rgba(0.85f, 0.12f, 0.2f);
            foreach (var e in AllFoes(by: p.Id))
            {
                V2 dir;
                if (!NearLine(line, e.Pos, e.Radius + RushWidth, out dir))
                    continue;
                HurtEnemy(e, dmg, p.Id);
                ApplyBleed(e, RushBleed * power, p.Id);
                Heal(p, refund, p, "Vein Rush");
                castHits++;
                BroadcastFx(FxKind.VeinCut, e.Pos, dir, blood, p.Id * 1000f + e.Radius, VeinCutFxTime, Sfx.VeinRushCut);  // the slash, and its blood flying back to you
            }
            for (float d = TrailGap * 0.5f; d < len; d += TrailGap)  // the trail: a row of small pools along the line
            {
                V2 ignore;
                var z = AddZone(ZoneKind.VeinTrail, p, PointAlong(line, d, out ignore), TrailRadius, TrailTime);
                z.Bursts = mastered;
                z.Aim = mastered ? 1f : 0f;  // (replicated, so everyone sees it swell before it bursts)
            }
            // The streak: a segment of at least VeinFxChunk px per effect. Radius is the rusher's id plus 1000 × how far along
            // the line the segment starts, so each screen knows when the rush reaches it (VeinRushLook.cs).
            float along = 0f, seg = 0f;
            int a = 0;
            for (int i = 1; i < line.Count; i++)
            {
                seg += line[i - 1].DistanceTo(line[i]);
                if (seg < VeinFxChunk && i < line.Count - 1)
                    continue;
                BroadcastFx(FxKind.VeinRush, line[a], line[i], blood, p.Id + 1000f * (float)Math.Round(along), along / VeinRushSpeed + seg / VeinRushSpeed + VeinRushFxTime,
                    a == 0 ? Sfx.VeinRushPour : Sfx.None);
                along += seg;
                seg = 0f;
                a = i;
            }
        }

        /// Is `at` within `reach` of the line? `dir`: the way the line runs there.
        static bool NearLine(List<V2> line, V2 at, float reach, out V2 dir)
        {
            dir = V2.Zero;
            float best = reach;
            bool hit = false;
            for (int i = 1; i < line.Count; i++)
            {
                V2 a = line[i - 1], ab = line[i] - a;
                float l2 = ab.LengthSq;
                float u = l2 > 0f ? Math.Max(0f, Math.Min(1f, ((at.X - a.X) * ab.X + (at.Y - a.Y) * ab.Y) / l2)) : 0f;
                float d = at.DistanceTo(a + ab * u);
                if (d <= best)
                {
                    best = d;
                    hit = true;
                    dir = l2 > 0f ? ab / (float)Math.Sqrt(l2) : new V2(1f, 0f);
                }
            }
            return hit;
        }

        /// Host: tells everyone the vein a player has drawn so far (null or empty: it's gone).
        void BroadcastVeinLine(int owner, List<V2> pts)
        {
            SetVeinLine(owner, pts);
            var w = Proto.Begin(Msg.VeinRush);
            int n = pts == null ? 0 : Math.Min(pts.Count, VeinMaxPoints);
            w.Write(owner);
            w.Write((byte)n);
            for (int i = 0; i < n; i++)
                w.Write(pts[i]);
            session.Broadcast(Proto.End(w));
        }

        /// A client: Msg.VeinRush host -> all (owner, count, points).
        public void ReadVeinLine(BinaryReader r)
        {
            int owner = r.ReadInt32(), n = r.ReadByte();
            veinPtsScratch.Clear();
            for (int i = 0; i < n; i++)
            {
                V2 q = r.ReadV2();
                if (q.IsFinite)
                    veinPtsScratch.Add(q);
            }
            SetVeinLine(owner, veinPtsScratch);
        }

        void SetVeinLine(int owner, List<V2> pts)
        {
            List<V2> old;
            if (pts == null || pts.Count == 0)
            {
                Player p;
                if (VeinLines.TryGetValue(owner, out old) && old.Count > 0 && owner != MyId && Players.TryGetValue(owner, out p))
                {
                    VeinFade f;
                    if (!VeinFades.TryGetValue(owner, out f))
                        VeinFades[owner] = f = new VeinFade();
                    f.Line.Clear();
                    f.Line.AddRange(old);
                    f.From = p.Pos;
                    f.At = AnimT;
                }
                VeinLines.Remove(owner);
                return;
            }
            VeinFades.Remove(owner);
            List<V2> line;
            if (!VeinLines.TryGetValue(owner, out line))
                VeinLines[owner] = line = new List<V2>();
            line.Clear();
            line.AddRange(pts);
        }

        /// Host, from TickZones: a mastered trail bursts once, a second after the rush.
        void TickVeinTrail(Zone z)
        {
            if (!z.Bursts || z.Duration - z.T < TrailBurstAt)
                return;
            z.Bursts = false;
            foreach (var e in AllFoes(by: z.Owner))
                if (e.Pos.CloserThan(z.Pos, z.Radius + e.Radius + 6f))
                    HurtEnemy(e, TrailBurst * z.DmgMult, z.Owner);
            BroadcastFx(FxKind.Boom, z.Pos, z.Def.Color, z.Radius + 8f, 0.3f, Sfx.VeinRushBurst);
        }
    }
}
