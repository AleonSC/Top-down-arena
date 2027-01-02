using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The Twin Pistols in the 3D view (rules: Core/TwinPistols.cs, Core/Downpour.cs; what was picked: Docs/TwinPistolsRework.md). KatanaMoves.cs's pose clips, `h b` the
    /// right hand and the way its gun points, `l B` the left's.
    ///   Juggler   PmJuggle, played through the Soldier's own pose (PmClipOf, PmPose from SdTick) so it walks, casts and dodges on: one turn throws the right gun up, the next
    ///             the left. The gun in the air is drawn where PmTossAt has it, its hand empty (PmToss); its rounds leave from there (PmTossTip, from GunShotOf).
    ///   Downpour  PmPour, the whole body (PmSoldier, KtPose), laid along the leap: up, over, round and round upside down, down on one knee facing where you aim.
    ///             It comes out of the pose the Soldier is in and hands its last one back to it.
    ///   PmDraw    in both passes: every round's tracer, the light, smoke and brass at the gun (no flash drawn), the blur of a gun in the air, Downpour's rounds and dust.
    /// Standing by, twirls and kicks: TwinPistols3D.cs. The view from above (retired): TwinPistolsLook.cs.
    public partial class ArenaApp
    {
        // The turn that throws the right gun, then the left's; a turn is Game.TpTurn long, its first round at PmFirst
        const string PmJuggleMove =
            "h .5 6 15 15,.6 11 12 49,.75 4 15 24,1 3 15 25,1.14 11 12 50,1.24 24 8 29,1.42 28 4 30,1.52 28 4 30,2.06 28 4 30,2.16 22 8 29,2.34 6 15 15,2.44 11 12 49"
            + "|b .5 0 20,.6 0 80,.75 0 60,1 0 60,1.14 0 60,1.24 0 0,1.42 0 0,1.52 0 0,2.06 0 0,2.16 0 0,2.34 0 20,2.44 0 80"
            + "|l .5 28 -4 30,.6 28 -4 30,1.14 28 -4 30,1.24 22 -8 29,1.42 6 -15 15,1.52 11 -12 49,1.67 4 -15 24,1.92 3 -15 25,2.06 11 -12 50,2.16 24 -8 29,2.34 28 -4 30,2.44 28 -4 30"
            + "|B .5 0 0,.6 0 0,1.14 0 0,1.24 0 0,1.42 0 20,1.52 0 80,1.67 0 60,1.92 0 60,2.06 0 60,2.16 0 0,2.34 0 0,2.44 0 0"
            + "|w .5 38,.6 38,1.14 38,1.24 0,1.42 -38,1.52 -38,2.06 -38,2.16 0,2.34 38,2.44 38|n .5 6,.6 6,1.14 6,1.42 6,1.52 6,2.06 6,2.34 6,2.44 6"
            + "|c .5 5,.6 5,1.14 5,1.24 7,1.42 5,1.52 5,2.06 5,2.16 7,2.34 5,2.44 5"
            + "|L .5 14 -7 0,.6 14 -7 0,1.14 14 -7 0,1.42 -10 -9 0,1.52 -10 -9 0,2.06 -10 -9 0,2.34 14 -7 0,2.44 14 -7 0"
            + "|R .5 -10 9 0,.6 -10 9 0,1.14 -10 9 0,1.42 14 7 0,1.52 14 7 0,2.06 14 7 0,2.34 -10 9 0,2.44 -10 9 0";
        const string PmPourMove =
            "h 0 21 9 29,.12 4 12 20,.24 14 12 40,.56 5 11 54,.98 5 11 54,1.1 14 14 38,1.24 16 13 26,1.34 23 8 28,1.6 23 8 28"
            + "|b 0 0 0,.12 0 -20,.24 0 50,.56 70 72,.98 70 72,1.1 20 20,1.24 10 0,1.34 -5 0,1.6 -5 0"
            + "|l 0 21 -9 29,.12 4 -12 20,.24 14 -12 40,.56 5 -11 54,.98 5 -11 54,1.1 14 -14 38,1.24 16 -13 26,1.34 23 -8 28,1.6 23 -8 28"
            + "|B 0 0 0,.12 0 -20,.24 0 50,.56 -70 72,.98 -70 72,1.1 -20 20,1.24 -10 0,1.34 5 0,1.6 5 0|w 0 0|n 0 7,.12 16,.24 2,.46 4,.56 0,1.24 18,1.34 16,1.6 12"
            + "|c 0 4,.12 9,.24 0,1.24 15,1.34 13,1.6 11|s 0 0|R 0 -9 9 0,.12 14 7 0,.24 2 7 0,.46 4 6 9,.56 2 7 3,.98 2 7 3,1.1 8 7 9,1.24 15 9 0,1.6 15 9 0"
            + "|L 0 10 -8 0,.12 -10 -7 0,.24 -6 -7 6,.46 8 -6 12,.56 6 -6 11,.98 6 -6 11,1.1 8 -7 9,1.24 -12 -9 0,1.6 -12 -9 0|u 0 0,.12 0,.24 0,.46 88,.56 97,.98 94,1.1 50,1.24 0"
            + "|p 0 0,.12 0,.24 6,.46 128,.56 180,.98 186,1.1 282,1.24 360|y 0 0,.56 0,.98 860,1.1 900,1.24 900";
        static readonly KtClip PmJuggle = new KtClip(PmJuggleMove), PmPour = new KtClip(PmPourMove);

        const float PmFirst = 0.54f, PmUpAt = PmFirst + Game.TpTossLead, PmCatch = PmUpAt + Game.TpTossTime;  // s into a turn: its first round, the gun leaving the hand, caught again
        const float PmBothA = 1.25f, PmBothB = 1.33f;  // ... and both guns' rounds
        const float PmHigh = 46f, PmTilt = -0.28f;     // px the gun goes up; how far down it points up there (radians)
        const float PmBarrel = 11.5f * SdK, PmOver = 1.8f * SdK;  // the muzzle from the grip: ahead, up
        const float PmRise = 0.08f;                    // s Downpour takes to come out of the last pose

        static readonly Rgba PmInk = new Rgba(0.03f, 0.03f, 0.05f), PmGold = new Rgba(1f, 0.8f, 0.36f), PmPale = new Rgba(1f, 0.96f, 0.82f), PmDust = new Rgba(0.6f, 0.57f, 0.53f), PmBrass = new Rgba(1f, 0.76f, 0.3f);

        /// A round gone: what it leaves at the muzzle, and (Downpour's) its way down.
        struct PmShot
        {
            public float T, Fly, Big;    // when; Fly: s to `To`, 0 for a real round (it draws itself)
            public Vector3 From, To, Way;
            public int Gun, Seed;
            public bool Hit;             // ... into somebody
        }
        struct PmKick { public float T, R; public V2 At; }

        sealed class PmState
        {
            public float Clock = -9f, U, Caught = -9f, Feet;  // U: s into the turn being played
            public int Side = 1;                              // the gun it throws up
            public bool Up;                                   // it's up there
            public float PourT = -1f, Way, Turn;              // Downpour: s into it; the way it leaps; how far round it ends up (degrees)
            public int Fired;                                 // ... its rounds so far
            public bool Off, Down;                            // ... it has jumped, landed
            public readonly KtBody K = new KtBody();
            public readonly List<PmShot> Shots = new List<PmShot>();
            public readonly List<PmKick> Dust = new List<PmKick>();
        }
        readonly Dictionary<int, PmState> pmStates = new Dictionary<int, PmState>();

        readonly List<Enemy> pmUnder = new List<Enemy>();
        int pmToss = -1;             // the Soldier being drawn: the gun it has in the air (0 left, 1 right; -1: none)
        Vector3 pmAt; float pmYaw;   // where that is (the figure's units) and which way it points

        void ClearPistolMoves() => pmStates.Clear();

        PmState PmOf(Player p)
        {
            int key = unchecked(p.Id + pwSalt);  // (a menu preview's own)
            if (!pmStates.TryGetValue(key, out var s))
                pmStates[key] = s = new PmState();
            return s;
        }

        PmState PmSeen(Player p) => !PwLone && pmStates.TryGetValue(unchecked(p.Id + pwSalt), out var s) && juiceClock - s.Clock < 0.5f ? s : null;

        bool PmHas(Player p) => In3D && msOn && HeroBlender && p != null && p.Weapon != null && p.Weapon.Id == WeaponId.TwinPistols && !p.Downed && !IsChicken(p) && !Game.FoamOn(p) && !Game.RocketOn(p) && !Game.TankOn(p);

        /// In a Downpour: its body is this file's.
        bool PmPouring(Player p) => WpReady && PmHas(p) && PmSeen(p) is PmState s && s.PourT >= 0f;

        // --- Each frame ----------------------------------------------------------------------------------------------------------

        /// UpdateJuice: where everybody with the Twin Pistols is in their turn, or in a Downpour.
        void UpdatePistolMoves()
        {
            foreach (var p in game.Players.Values)
            {
                if (!PmHas(p))
                    continue;
                var s = PmOf(p);
                float dt = juiceClock - s.Clock;
                if (dt > 0.5f || dt < 0f)  // (out of sight till now)
                {
                    s.Up = false; s.Caught = -9f; s.PourT = -1f; s.Shots.Clear(); s.Dust.Clear();
                }
                dt = Mathf.Clamp(dt, 0f, 0.05f);
                s.Clock = juiceClock;
                PmTurn(p, s, dt);
                PmLeap(p, s, dt);
                s.Shots.RemoveAll(b => juiceClock - b.T > 1.1f || b.T > juiceClock);
                s.Dust.RemoveAll(b => juiceClock - b.T > 0.6f || b.T > juiceClock);
            }
        }

        /// The turn: by the toss's own clock while the gun is up, then on to each of the last two rounds as they come.
        void PmTurn(Player p, PmState s, float dt)
        {
            s.U += dt * game.FireRate(p);
            if (p.TpToss > 0f)
            {
                float on = PmCatch - p.TpToss;
                s.U = !s.Up || s.Side != p.TpSide || Mathf.Abs(on - s.U) > 0.1f ? on : s.U + (on - s.U) * 0.2f;
                s.Up = true; s.Side = p.TpSide;
                return;
            }
            if (s.Up)
                s.Caught = juiceClock;
            s.Up = false;
            bool next = p.TpSide != s.Side;  // (both have fired: the other hand goes down for its throw)
            float from = next ? PmBothB : p.TpStep == Game.TpShots - 1 ? PmBothA : 0f, to = next ? PmFirst + Game.TpTurn - 0.01f : from > 0f ? PmBothB - 0.02f : PmBothA - 0.02f;
            s.U = Mathf.Clamp(s.U, from, to);
        }

        /// Where in the clip it is; null: in none (aiming, standing by, running: SoldierPose3D.cs).
        KtClip PmClipOf(Player p, out float at)
        {
            at = 0f;
            var s = PmSeen(p);
            if (s == null || s.PourT >= 0f)
                return null;
            bool hand = p.TpStep == 0 && p.TpSide == s.Side || p.TpStep > 0 && p.TpStep < Game.TpHandShots;  // (let go of early, and shooting on with nothing in the air)
            if (!s.Up && juiceClock - s.Caught > 0.12f && (hand || !SdFiring(p) || SdShotAge(p) > 0.4f))
                return null;
            at = s.Side == 1 ? s.U : s.U + Game.TpTurn;
            return PmJuggle;
        }

        static Vector3 PmV(KtClip c, int k, float t) => new Vector3(c.At(k, t, 0f), c.At(k + 1, t, 0f), c.At(k + 2, t, 0f));

        /// SdTick: its pose in clip `c` at `t`.
        SdPose PmPose(KtClip c, float t)
        {
            float bend = c.At(KtLean, t, 0f) * Mathf.Deg2Rad;
            scFootR = PmV(c, KtFootR, t); scFootL = PmV(c, KtFootL, t);
            return new SdPose
            {
                R = PmV(c, KtHand, t), Yaw = c.At(KtBlade, t, 0f) * Mathf.Deg2Rad, Pitch = c.At(KtBlade + 1, t, 0f) * Mathf.Deg2Rad,
                L = PmV(c, KtLeft, t), YawL = c.At(TmBlade, t, 0f) * Mathf.Deg2Rad, PitchL = c.At(TmBlade + 1, t, 0f) * Mathf.Deg2Rad,
                Twist = c.At(KtTwist, t, 0f) * Mathf.Deg2Rad, Lean = bend / 1.35f, Nod = 0.14f * bend, Crouch = c.At(KtCrouch, t, 0f), Bob = 0.5f, Sway = 0.15f,
            };
        }

        /// SdTick, whatever it's doing: its feet go into the clip's places and out of them (ScStand's, for these).
        void PmStand(Player p, bool on)
        {
            var s = PmSeen(p);
            if (s == null)
                return;
            s.Feet = Mathf.MoveTowards(s.Feet, on ? 1f : 0f, Time.deltaTime / 0.12f);
            scFeet = KtSoft(s.Feet);
            if (!on)
            {
                scFootR = new Vector3(-7f, 6.6f, 0f); scFootL = new Vector3(6.8f, -4.6f, 0f);
            }
        }

        // --- The gun in the air --------------------------------------------------------------------------------------------------

        bool PmFlying(PmState s) => s.Up && s.U >= PmUpAt && s.U < PmCatch;

        /// The gun in the air `u` s into its turn: its grip (the figure's units) and the way it points, turned from the aim.
        static Vector3 PmTossAt(Player p, PmState s, float u, out float yaw)
        {
            float f = Mathf.Clamp01((u - PmUpAt) / Game.TpTossTime), on = s.Side == 1 ? 0f : Game.TpTurn; int hand = s.Side == 1 ? KtHand : KtLeft;
            yaw = Game.TpTossAim(0f, s.Side, u - PmUpAt);
            return Vector3.Lerp(PmV(PmJuggle, hand, PmUpAt + on), PmV(PmJuggle, hand, PmCatch + on), f) + new Vector3(0f, 0f, PmHigh / HeroUnit(p) * 4f * f * (1f - f));
        }

        static Vector3 PmTossWay(float yaw) => SdWay(yaw, PmTilt);

        /// SdTick's last word: has it thrown one up? (In a roll it keeps both.)
        void PmToss(Player p)
        {
            var s = PmSeen(p);
            if (s == null || !PmFlying(s) || DodgeTuck(p) > 0f)
                return;
            pmToss = s.Side;
            pmAt = PmTossAt(p, s, s.U, out pmYaw);
        }

        /// GunShotOf: the muzzle of the gun in the air.
        bool PmTossTip(Player p, out V2 at, out float z)
        {
            at = V2.Zero; z = 0f;
            var s = PmSeen(p);
            if (s == null || !PmFlying(s))
                return false;
            Vector3 w = PmTossAt(p, s, s.U, out float yaw);
            w = PmArena(p.Disp, p.Aim, (w + PmTossWay(yaw) * PmBarrel) * HeroUnit(p));
            at = new V2(w.x, w.y); z = w.z;
            return true;
        }

        /// px from its feet (ahead, right, up) out in the arena.
        static Vector3 PmArena(V2 feet, float aim, Vector3 px)
        {
            KtAxes(aim, out V2 dir, out V2 side);
            V2 q = feet + dir * px.x + side * px.y;
            return new Vector3(q.X, q.Y, Mathf.Max(1f, px.z));
        }

        // --- Rounds --------------------------------------------------------------------------------------------------------------

        /// A round has just left a gun (OnTwinPistolShot).
        void PmFired(Player p, Bullet b, int gun, bool air)
        {
            if (!GunShotOf(b, out var g))
                return;
            V2 d = b.Vel.Normalized();
            var s = PmOf(p);
            s.Shots.Add(new PmShot { T = juiceClock, From = new Vector3(g.Tip.X, g.Tip.Y, g.Z), Way = new Vector3(d.X, d.Y, 0f), Gun = gun, Seed = b.Id * 7 % 9973, Big = p.TpStep == 0 || p.TpStep >= Game.TpShots - 1 ? 1.3f : air ? 0.6f : 0.9f });
            NoteMuzzleLight(g.Tip, PmGold, air ? 90f : 150f);  // LightingLook.cs
            if (p == game.Me && !air)
                PistolShot(d, p.TpStep == 0 || p.TpStep >= Game.TpShots - 1);  // ClipFeel.cs
        }

        // --- Downpour ------------------------------------------------------------------------------------------------------------

        void PmLeap(Player p, PmState s, float dt)
        {
            float t = p.Id == game.MyId ? game.PourNow : p.TpPour > 0f ? Game.PourTime - p.TpPour : -1f;
            if (t < 0f)
            {
                s.PourT = -1f;
                return;
            }
            if (s.PourT < 0f || Mathf.Abs(t - s.PourT) > 0.15f)
            {
                if (s.PourT < 0f)
                {
                    s.Way = p == game.Me ? game.DashDir.Angle : p.Aim;
                    s.Turn = 180f; s.Fired = 0; s.Off = s.Down = false; s.Up = false; s.Caught = -9f;
                    PmFrom(p, s.K.From);
                }
                s.PourT = t;
            }
            else
                s.PourT += dt + (t - s.PourT - dt) * 0.15f;
            t = s.PourT;
            if (t > 0.5f)  // (round to where it's aiming by the time it's down)
                s.Turn += Mathf.Clamp(MathX.WrapPi(p.Aim - s.Way - s.Turn * Mathf.Deg2Rad) * Mathf.Rad2Deg, -720f * dt, 720f * dt);
            PmPosed(s, t);

            bool mine = p == game.Me;
            if (!s.Off && t >= Game.PourWind)
            {
                s.Off = true;
                s.Dust.Add(new PmKick { T = juiceClock, R = 26f, At = p.Disp });
                if (mine)
                    PistolBeat(0);
            }
            int rounds = game.PourCount(p);
            while (s.Fired < rounds && t >= Game.PourWhen(s.Fired, rounds))
                PmPourRound(p, s, s.Fired++);
            if (!s.Down && t >= Game.PourWind + Game.PourFlight)
            {
                s.Down = true;
                s.Dust.Add(new PmKick { T = juiceClock, R = 36f, At = p.Disp });
                if (mine)
                    PistolBeat(1);
            }
        }

        /// The pose the Soldier is in, as a clip has it.
        void PmFrom(Player p, float[] v)
        {
            var q = SdBodyOf(p).Now;
            System.Array.Clear(v, 0, KtN);
            System.Action<int, Vector3> put = (k, at) => { v[k] = at.x; v[k + 1] = at.y; v[k + 2] = at.z; };
            put(KtHand, q.R); put(KtLeft, q.L); put(KtFootR, new Vector3(-7f, 6.6f, 0f)); put(KtFootL, new Vector3(6.8f, -4.6f, 0f));
            v[KtBlade] = q.Yaw * Mathf.Rad2Deg; v[KtBlade + 1] = q.Pitch * Mathf.Rad2Deg; v[TmBlade] = q.YawL * Mathf.Rad2Deg; v[TmBlade + 1] = q.PitchL * Mathf.Rad2Deg;
            v[KtTwist] = q.Twist * Mathf.Rad2Deg; v[KtLean] = q.Lean * 1.35f * Mathf.Rad2Deg; v[KtCrouch] = q.Crouch;
        }

        /// The body `t` s into it, its guns kicking.
        void PmPosed(PmState s, float t)
        {
            var k = s.K; var v = k.Now;
            float into = KtSoft(t / PmRise);
            for (int i = 0; i < KtN; i++)
                v[i] = Mathf.Lerp(k.From[i], PmPour.At(i, t, 0f), into);
            v[KtYaw] *= (720f + s.Turn) / 900f;
            foreach (var b in s.Shots)
            {
                float a = (juiceClock - b.T) / 0.1375f;
                if (b.Fly <= 0f || a < 0f || a >= 1f)
                    continue;
                float kick = 0.6f * (1f - a) * (1f - a); int hand = b.Gun == 1 ? KtHand : KtLeft, gun = b.Gun == 1 ? KtBlade : TmBlade; Vector3 way = KtWay(v[gun], v[gun + 1]);
                v[hand] -= way.x * 5.5f * kick; v[hand + 1] -= way.y * 5.5f * kick; v[hand + 2] -= way.z * 4f * kick;
            }
            k.Weapon = WeaponId.TwinPistols; k.Stepped = true; k.Walks = false; k.Legs = 9f; k.LegsOn = 1f; k.Loose = 0f; k.At = juiceClock - 1f; k.Clock = juiceClock;
        }

        /// A point of the figure in a Downpour, out in the arena.
        Vector3 PmOut(Player p, PmState s, Vector3 fig) => PmArena(p.Disp, s.Way, TgPx(s.K.Now, fig, HeroUnit(p)));

        /// One of its rounds: into whoever is under it by turns, every third (all of them, with nobody there) into the floor.
        void PmPourRound(Player p, PmState s, int i)
        {
            var v = s.K.Now; int gun = i % 2, seed = i * 37 + (int)(p.Disp.X * 3f + p.Disp.Y);
            Vector3 way = gun == 1 ? KtWay(v[KtBlade], v[KtBlade + 1]) : KtWay(v[TmBlade], v[TmBlade + 1]);
            Vector3 from = PmOut(p, s, KtV(v, gun == 1 ? KtHand : KtLeft) + way * PmBarrel);
            pmUnder.Clear();
            if (i % 3 != 2)
                foreach (var e in game.Enemies.Values)
                    if (e.Hp > 0f && e.SpawnT <= 0f && e.Disp.DistanceTo(p.Disp) < Game.PourRadius * p.Stats.ShotSizeMult + e.Radius)
                        pmUnder.Add(e);
            var on = pmUnder.Count > 0 ? pmUnder[i % pmUnder.Count] : null;
            V2 floor = on != null ? on.Disp : p.Disp + V2.FromAngle(i * 2.4f + EfNoise(seed)) * (14f + 40f * Mathf.Abs(EfNoise(seed + 5)));
            Vector3 to = new Vector3(floor.X, floor.Y, on != null ? 22f + Game.AirHeight(on) : 1f);
            s.Shots.Add(new PmShot { T = juiceClock, Fly = Mathf.Max(0.02f, (to - from).magnitude / 1500f), From = from, To = to, Way = (to - from).normalized, Gun = gun, Seed = seed, Big = 0.8f, Hit = on != null });
            if (i % 2 == 0)
                NoteMuzzleLight(p.Disp, PmGold, 130f, MuzzleLightA * 0.55f);
        }

        /// The whole Soldier in it (PvSoldier3D).
        bool PmSoldier(Player p, float r, float t, Rgba col)
        {
            var s = PmOf(p);
            EngFrame(p.Disp, s.Way, r, t, col.A, 0f);
            if (!PvModelBegin(mO))
                return false;
            float unit = mU;
            MsBeginHere(unit * M3Scale, MsHeroEdge(p.Def.Color));
            HeroLean(p);
            msCast = true;
            var v = s.K.Now;
            Vector3 rh = KtV(v, KtHand), lh = KtV(v, KtLeft);
            var body = WpBodyOf(p.Id);
            if (body.R.sqrMagnitude > 1f)  // (no further than the arms go)
            {
                rh = body.R + Vector3.ClampMagnitude(rh - body.R, 27f); lh = body.L + Vector3.ClampMagnitude(lh - body.L, 27f);
            }
            mU = unit * MsHeroU;
            heroRodR = KtWay(v[KtBlade], v[KtBlade + 1]); heroRodL = KtWay(v[TmBlade], v[TmBlade + 1]); heroTwist = float.NaN; heroBrace = 0f; heroElbowR = Vector3.zero;
            sdOn = false; sdMoveNow = null;
            HaGun(body, 0f, ref rh, ref lh);  // (nor in its own body: HeroArms.cs)
            MsHero(p, Mathf.Min((int)p.Role, 2), rh, lh, true, true, t);
            heroRodL = heroRodR = Vector3.right;
            mU = unit * M3Scale;
            msGloss = 0.7f; m3Bias = 0f;
            WpPlain();
            SdFrame(rh / SdK, v[KtBlade] * Mathf.Deg2Rad, v[KtBlade + 1] * Mathf.Deg2Rad); GnPut("Pistol");
            SdFrame(lh / SdK, v[TmBlade] * Mathf.Deg2Rad, v[TmBlade + 1] * Mathf.Deg2Rad); GnPut("Pistol");
            msCast = false;
            MsEnd(MsHeroKey(p.Id, 0), s.Way, Time.frameCount);
            PvModelEnd();
            // the pose the Soldier goes on from
            var sd = SdBodyOf(p);
            sd.Now = PmPose(PmPour, Mathf.Max(s.PourT, Game.PourWind + Game.PourFlight)); sd.Clock = KtClock; sd.WasUp = true;
            s.Feet = 1f;
            return true;
        }

        // --- What's in the air ---------------------------------------------------------------------------------------------------

        /// KtTrails: everything of the Twin Pistols'; `glow`: the additive pass.
        void PmDraw(bool glow)
        {
            foreach (var p in game.Players.Values)
            {
                if (!PmHas(p) || !(PmSeen(p) is PmState s))
                    continue;
                foreach (var b in s.Shots)
                    PmGone(b, juiceClock - b.T, glow);
                foreach (var d in s.Dust)
                    PmKickUp(d.At, d.R, juiceClock - d.T, (int)(d.R * 7f), glow);
                if (PmFlying(s) && !glow && DodgeTuck(p) <= 0f)
                    PmBlur(p, s);
            }
            foreach (var b in game.Bullets.Values)
                if (b.Kind == Defs.DpsShot && game.Players.TryGetValue(b.Owner, out var p) && PmHas(p))
                    PmRound(b, Game.TpFromAir(b) ? 0.75f : 1f, glow);
        }

        /// A real round: a gold tracer from where it was a moment ago.
        void PmRound(Bullet b, float big, bool glow)
        {
            float speed = b.Vel.Length, age = b.Life0 - b.Life;
            if (speed < 1f || age < 0f)
                return;
            Vector3 h = PmRoundAt(b, 0f), o = PmRoundAt(b, Mathf.Min(age, 46f / speed));
            PmTracer(o, h, big, glow);
        }

        /// Where it was `back` s ago: out of the drawn muzzle, onto its real path.
        Vector3 PmRoundAt(Bullet b, float back)
        {
            V2 at = b.Pos - b.Vel * back;
            if (!GunShotOf(b, out var g))
                return new Vector3(at.X, at.Y, PvShotLift);
            float k = Mathf.Clamp01((b.Life0 - b.Life - back - g.Born) / g.Ease), left = 1f - k * k * (3f - 2f * k);
            at += g.Off * left;
            return new Vector3(at.X, at.Y, PvShotLift + (g.Z - PvShotLift) * left);
        }

        void PmTracer(Vector3 b, Vector3 h, float big, bool glow)
        {
            if ((h - b).sqrMagnitude < 1f)
                return;
            V2 mid = new V2(h.x, h.y);
            EfBegin(mid, h.z);
            if (glow)
                EfPuff(mid, h.z, 15f * big, PmGold.WithAlpha(0.4f));
            else
            {
                EfBar(b, h, 0.6f, 5.6f * big, PmGold.WithAlpha(0f), PmGold.WithAlpha(0.6f));
                EfBar(b, h, 0.4f, 3f * big, PmGold.WithAlpha(0.1f), PmGold);
                EfBar(Vector3.Lerp(b, h, 0.5f), h, 0.3f, 1.8f * big, PmPale.WithAlpha(0f), Rgba.White);
            }
            EfEnd();
        }

        /// A round gone `a` s ago: light and smoke at the muzzle, its casing; Downpour's too: the round itself and what it does down there.
        void PmGone(PmShot s, float a, bool glow)
        {
            if (a < 0f || a > 1.1f)
                return;
            Vector3 o = s.From, d = s.Way; V2 c = new V2(o.x, o.y); int seed = s.Seed;
            if (s.Fly > 0f)
            {
                float far = (s.To - o).magnitude, run = far * a / s.Fly, len = Mathf.Min(far, 46f), after = a - s.Fly;
                if (run - len < far)
                    PmTracer(o + d * Mathf.Clamp(run - len, 0f, far), o + d * Mathf.Min(run + 10f, far), s.Big, glow);
                V2 at = new V2(s.To.x, s.To.y);
                if (after >= 0f && s.Hit)
                {
                    oaCol = OaGold;
                    EfBegin(at, s.To.z); OaHit(s.To, seed, 0.55f, after, seed, glow); EfEnd();
                }
                else if (after >= 0f)
                {
                    EfBegin(at, 6f); PmChip(at, after, seed, glow); EfEnd();
                }
            }
            EfBegin(c, Mathf.Max(6f, o.z));
            if (glow)
            {
                float u = a / 0.09f;
                if (u < 1f)
                {
                    EfPuff(c, o.z, 24f * Mathf.Sqrt(s.Big) * (1f - 0.3f * u), PmGold.WithAlpha(0.6f * (1f - u))); EfPuff(c, 3f, 34f * s.Big, PmGold.WithAlpha(0.16f * (1f - u)));
                }
                EfEnd();
                return;
            }
            for (int i = 0; i < 3 + 2 * s.Big; i++)
            {
                float v = Mathf.Clamp01(a / (0.3f + 0.2f * Mathf.Abs(EfNoise(seed + i * 5))));
                if (v >= 1f)
                    continue;
                Vector3 q = o + d * (4f + 13f * KnUp(v)) + new Vector3(EfNoise(seed + i * 3) * 6f * v, EfNoise(seed + i * 11) * 6f * v, 12f * v);
                EfPuff(new V2(q.x, q.y), Mathf.Max(3f, q.z), 2f + 5f * v, new Rgba(0.82f, 0.8f, 0.77f, 0.26f * (1f - v)));
            }
            EfEnd();
            PmCasing(s, a);
        }

        /// Its brass: out to the gun's own side, down, a hop or two, and it lies there.
        void PmCasing(PmShot s, float a)
        {
            Vector3 o = s.From, d = s.Way; int seed = s.Seed;
            float side = s.Gun == 1 ? 1f : -1f, vz = 95f + 30f * EfNoise(seed), z = o.z + vz * a - 330f * a * a, t = a;
            if (z < 1.5f)
            {
                t = (vz + Mathf.Sqrt(vz * vz + 1320f * Mathf.Max(0f, o.z - 1.5f))) / 660f;
                z = 1.5f + 7f * Mathf.Abs(Mathf.Sin((a - t) * 16f)) * Mathf.Clamp01(1f - (a - t) * 4f);
                t = Mathf.Min(a, t + 0.12f);
            }
            Vector3 k = o - d * 9f + (new Vector3(-d.y * side, d.x * side, 0f) * (52f + 22f * EfNoise(seed + 3)) - d * 22f) * t;
            k.z = z;
            float turn = a > t ? seed : seed + a * 26f, fade = Mathf.Clamp01((1.1f - a) / 0.3f);
            Vector3 way = new Vector3(Mathf.Cos(turn), Mathf.Sin(turn * 0.7f), a > t ? 0f : Mathf.Sin(turn)) * 2.3f;
            EfBegin(new V2(k.x, k.y), k.z);
            EfBar(k - way * 1.15f, k + way * 1.15f, 3.4f, 3.4f, PmInk.WithAlpha(0.8f * fade), PmInk.WithAlpha(0.8f * fade)); EfBar(k - way, k + way, 2.2f, 2.2f, PmBrass.WithAlpha(fade), PmPale.WithAlpha(fade));
            EfEnd();
        }

        /// A round into the floor: a hole, a few sparks, dust.
        void PmChip(V2 c, float a, int seed, bool glow)
        {
            if (glow)
            {
                if (a < 0.08f)
                    EfPuff(c, 4f, 12f, PmGold.WithAlpha(0.5f * (1f - a / 0.08f)));
                return;
            }
            EfDown(); Circle(c, 3f, PmInk.WithAlpha(0.6f * Mathf.Clamp01(1.4f - a / 0.8f)), 10); EfUp();
            float u = a / 0.22f, v = a / 0.45f;
            for (int i = 0; i < 5 && u < 1f; i++)
            {
                float g = i * 1.26f + EfNoise(seed + i);
                Vector3 d = new Vector3(Mathf.Cos(g) * 0.7f, Mathf.Sin(g) * 0.7f, 1f), o = new Vector3(c.X, c.Y, 1f) + d * (18f * KnUp(u));
                EfBar(o, o + d * (6f * (1f - u)), 1.8f * (1f - u), 0.3f, PmPale, PmGold.WithAlpha(0f));
            }
            for (int i = 0; i < 3 && v < 1f; i++)
                EfPuff(c + V2.FromAngle(i * 2.1f + seed) * (6f * v), 3f + 12f * v, 3f + 5f * v, PmDust.WithAlpha(0.3f * (1f - v)));
        }

        /// Boots off the floor, or onto it.
        void PmKickUp(V2 c, float r, float a, int seed, bool glow)
        {
            float v = a / 0.6f;
            if (v < 0f || v >= 1f || glow)
                return;
            EfBegin(c, 6f);
            if (a < 0.24f)
                EfWave(c, r * 1.3f * KnUp(a / 0.24f), 8f * (1f - a / 0.24f) + 1f, new Rgba(0.9f, 0.86f, 0.78f, 0.5f * (1f - a / 0.24f)));
            for (int i = 0; i < 10; i++)
                EfPuff(c + V2.FromAngle(i * MathX.Tau / 10f + 0.5f * EfNoise(seed + i)) * (r * (0.3f + 0.9f * KnUp(v))), 4f + 9f * v, r * (0.2f + 0.24f * v), PmDust.WithAlpha(0.36f * (1f - v)));
            EfEnd();
        }

        /// The blur of the gun turning up there: where its muzzle has just been.
        void PmBlur(Player p, PmState s)
        {
            const int many = 14;
            float u = HeroUnit(p);
            Vector3 at = PmTossAt(p, s, s.U, out _) * u, c = PmArena(p.Disp, p.Aim, at), was = c;
            EfBegin(new V2(c.x, c.y), c.z);
            for (int i = 0; i <= many; i++)
            {
                PmTossAt(p, s, s.U - 0.007f * i, out float yaw);
                Vector3 e = PmArena(p.Disp, p.Aim, at + PmTossWay(yaw) * 13f);
                float a = 1f - (float)i / many, b = 1f - (i - 1f) / many;
                if (i > 0)
                    EfBar(was, e, 3f * b, 3f * a, PmGold.WithAlpha(0.6f * b), PmGold.WithAlpha(0.6f * a));
                was = e;
            }
            EfEnd();
        }
    }
}
