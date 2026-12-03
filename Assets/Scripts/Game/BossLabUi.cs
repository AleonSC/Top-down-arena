using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Arena
{
    /// The Boss Lab in Unity (Docs/BossLabWatch.md): pick any boss and 1-3 seats, START drops you straight into the fight
    /// with bots in every seat. Watch any seat (the view follows its session), take it over and hand it back at any moment,
    /// change the speed, and read the bots: the debug overlay and heatmaps are BossLabLook.cs; the lab bar, graphs and the
    /// end card are here. The fight itself is Core/BossLab.cs on the game's own session, the other seats in-process
    /// sessions over the in-memory network (NetPeer.Loopback).
    public partial class ArenaApp
    {
        UiScreen screenLab;
        readonly BossLab lab = new BossLab { Quick = true, Wave = 20, PlayerCount = 3 };
        Session labHome;            // the app's own session (the lab's host); `session` points at the seat on screen
        GameMode labHomeMode;
        int labFocus;               // the seat on screen
        int labBoss;                // index into Defs.Bosses
        int labSpeed = 2;           // into LabSpeeds
        float labAcc;
        bool labStepOnce;
        bool labDebug = true, labDebugAll;  // the bots' plan: the seat on screen, or every bot seat
        int labHeat;                // 0 off, 1 where they stood, 2 where they were hit, 3 where they went down
        int labHeatSeat = -1;       // -1 every seat
        bool labGraphs;
        int labRuns = 1;            // fights in a batch (RUN xN)
        int labRunsDone;
        readonly LabBatch labBatch = new LabBatch();
        int labPortN;
        bool labCardHidden;         // the end card put away (H) to look at the arena

        static readonly float[] LabSpeeds = { 0f, 0.5f, 1f, 2f, 4f, 8f };
        static readonly string[] LabSpeedNames = { "II", ".5×", "1×", "2×", "4×", "8×" };
        static readonly int[] LabWaves = { 10, 20, 30, 40, 50 };
        static readonly int[] LabRunChoices = { 1, 5, 10, 25 };
        static readonly string[] LabHeatNames = { "HEAT OFF", "STOOD", "HIT", "DOWNS" };
        static readonly Rgba[] LabSeatInk = { new Rgba(1f, 0.8f, 0.35f), new Rgba(0.35f, 0.82f, 0.95f), new Rgba(0.69f, 0.55f, 1f) };
        const int LabBatchSteps = 12;  // fixed steps a physics tick while a batch runs (as fast as it goes)

        bool LabRunning => lab.Active;
        bool LabBatchOn => labRuns > 1 && labRunsDone < labRuns;
        bool LabControlling => lab.Active && lab.IsHuman(labFocus);
        LabRecord LabRec => lab.Record;

        void InitLabScreen()
        {
            if (screenLab == null)
                screenLab = new UiScreen("bossLab", DrawLabSetup) { EscNeedsFreeFocus = true };
        }

        void OpenBossLab()
        {
            InitScreens();
            InitLabScreen();
            devMenuOpen = false;
            if (lab.Active)
                LabStop();
            int i = Array.IndexOf(Defs.Bosses, lab.QuickBoss);
            labBoss = i < 0 ? 0 : i;
            OpenScreen(screenLab);
        }

        // --- Start, restart, stop ------------------------------------------------------------------------------------

        void LabStart(bool keepBatch)
        {
            InitLabScreen();
            CloseScreen(screenLab);
            devMenuOpen = false;
            if (!keepBatch)
            {
                labBatch.Clear();
                labRunsDone = 0;
            }
            if (lab.Active)
                lab.Stop();
            if (labHome == null)
                labHome = session;
            LabShow(labHome);
            if (session.Screen != AppScreen.Menu)
                session.Leave("");
            labHomeMode = session.Mode;
            NetPeer.Loopback = true;  // the seats talk in memory: no ports, no firewall, every message there on the next Poll
            lab.Quick = true;
            lab.QuickBoss = Defs.Bosses[Mathf.Clamp(labBoss, 0, Defs.Bosses.Length - 1)];
            lab.Seed = LabBatchOn ? 1000 + labRunsDone * 7 : 0;
            lab.BotDebug = labDebug;
            lab.Start(session, 47200 + labPortN++ % 200);
            labFocus = 0;
            for (int s = 0; s < lab.PlayerCount; s++)
                if (lab.Seats[s].Human)
                {
                    labFocus = s;
                    break;
                }
            LabShow(lab.SessionOf(labFocus) ?? labHome);
            labAcc = 0f;
            labCardHidden = false;
            pauseMenuOpen = false;
        }

        /// Ends the fight and puts the app back on its own session (the menu under the setup screen).
        void LabStop()
        {
            if (lab.Active)
                lab.Stop();
            if (labHome != null)
            {
                LabShow(labHome);
                labHome.Mode = labHomeMode;
            }
            NetPeer.Loopback = false;
        }

        void LabBackToSetup()
        {
            LabStop();
            InitScreens();
            InitLabScreen();
            OpenScreen(screenLab);
        }

        /// Draw and steer this seat's session.
        void LabShow(Session s)
        {
            session = s;
            game = s.Game;
        }

        void LabFocus(int seat)
        {
            if (!lab.Active || lab.SessionOf(seat) == null || seat == labFocus)
                return;
            if (LabControlling)
            {
                lab.SetHuman(labFocus, false);  // you go with the view: the old seat's bot takes back over
                lab.SetHuman(seat, true);
            }
            labFocus = seat;
            LabShow(lab.SessionOf(seat));
        }

        void LabToggleControl()
        {
            if (lab.Active)
                lab.SetHuman(labFocus, !lab.IsHuman(labFocus));
        }

        // --- Stepping (ArenaApp.FixedUpdate / Update) ------------------------------------------------------------------------

        /// The lab's physics tick: the seat on screen with your input (none while its bot plays), every other seat with none,
        /// as many steps as the speed asks. False when no lab is running.
        bool LabFixedStep(PlayerInput input)
        {
            if (!lab.Active)
                return false;
            float dt = Time.fixedDeltaTime;
            if (!LabControlling)
                input = new PlayerInput { AimAt = input.AimAt };  // the bot drives; your keys do nothing
            bool over = lab.Outcome != LabOutcome.Running;
            int n;
            if (LabBatchOn)
                n = over ? 0 : LabBatchSteps;
            else if (over)
                n = 0;  // frozen on the last moment under the end card
            else if (!game.Running)
                n = 1;  // joining and the opening: always at 1x
            else if (labStepOnce)
                n = 1;
            else
            {
                labAcc += LabSpeeds[labSpeed];
                n = (int)labAcc;
                labAcc -= n;
            }
            labStepOnce = false;
            for (int i = 0; i < n && lab.Outcome == LabOutcome.Running; i++)
            {
                session.Poll();
                game.AimPicksOn = aimPicks;
                game.FixedStep(dt, input);
                lab.StepOthers(session, dt);
                lab.Watch(dt);
            }
            if (lab.Outcome != LabOutcome.Running && LabBatchOn)
            {
                labBatch.Add(lab);
                labRunsDone++;
                if (labRunsDone < labRuns)
                    LabStart(true);
            }
            return true;
        }

        /// Per frame: the other seats' updates, and the lab's keys.
        void LabFrame(float dt)
        {
            if (!lab.Active)
                return;
            lab.UpdateOthers(session, dt);
            if (session.Screen != AppScreen.Game || ModalScreenOpen || Keybinds.Busy || chatOpen)
                return;
            if (Input.GetKeyDown(KeyCode.F10))
                LabToggleControl();
            if (Input.GetKeyDown(KeyCode.PageDown))
                LabFocus((labFocus + 1) % lab.SeatCount);
            if (Input.GetKeyDown(KeyCode.PageUp))
                LabFocus((labFocus + lab.SeatCount - 1) % lab.SeatCount);
            if (Input.GetKeyDown(KeyCode.Minus))
                labSpeed = Mathf.Max(0, labSpeed - 1);
            if (Input.GetKeyDown(KeyCode.Equals))
                labSpeed = Mathf.Min(LabSpeeds.Length - 1, labSpeed + 1);
            if (Input.GetKeyDown(KeyCode.Backspace))
                labSpeed = labSpeed == 0 ? 2 : 0;
            if (Input.GetKeyDown(KeyCode.Period) && labSpeed == 0)
                labStepOnce = true;
            if (Input.GetKeyDown(KeyCode.Home))
                LabStart(false);
            if (Input.GetKeyDown(KeyCode.End))
                labHeat = (labHeat + 1) % LabHeatNames.Length;
            if (Input.GetKeyDown(KeyCode.Insert))
                labGraphs = !labGraphs;
            if (Input.GetKeyDown(KeyCode.Delete))
                LabSetDebug(!labDebug);
        }

        void LabSetDebug(bool on)
        {
            labDebug = on;
            if (lab.Active)
                lab.SetBotDebug(on);
        }

        /// Esc in a lab fight: back to the setup (no pause menu, no end-of-run keys).
        bool LabEsc(bool escPressed, bool escTaken)
        {
            if (!lab.Active)
                return false;
            if (escPressed && !escTaken)
                LabBackToSetup();
            return true;
        }

        // --- The setup screen ----------------------------------------------------------------------------------------------

        void DrawLabSetup()
        {
            var panel = DevPanel;
            var body = DkWindow(panel, "BOSS LAB", "Pick a boss and the seats, then START: bots fight it straight away. Watch any seat, take it over, change the speed.",
                () => CloseScreen(screenLab), CrtStyle.Gold);
            var bosses = Defs.Bosses;
            labBoss = Mathf.Clamp(labBoss, 0, bosses.Length - 1);

            // Left: the bosses, and the picked one in a scope.
            var left = new Rect(body.x, body.y, 250f, body.height);
            DkTitle(new Rect(left.x, left.y, left.width, 18f), "BOSS", 12, CrtStyle.Gold);
            var list = DkStack.Column(new Rect(left.x, left.y + 22f, left.width, 32f * bosses.Length), 4f);
            for (int i = 0; i < bosses.Length; i++)
                if (DkChoice(list.Next(28f), Defs.Get(bosses[i]).Name, i == labBoss, Defs.Get(bosses[i]).Color.ToColor()))
                    labBoss = i;
            var scope = new Rect(left.x, left.y + 26f + 32f * bosses.Length, left.width, Mathf.Max(60f, body.yMax - (left.y + 26f + 32f * bosses.Length)));
            DkSub(scope);
            if (BeginUiGl())
            {
                UiClip(scope);
                DrawEnemyPreview(bosses[labBoss], new V2(scope.center.x, scope.center.y), Mathf.Min(scope.height, scope.width) * 0.62f, Time.unscaledTime, true);
                EndUiGl();
            }

            // Right: strength, team, seats, START.
            var right = new Rect(left.xMax + 18f, body.y, body.xMax - left.xMax - 18f, body.height);
            var col = DkStack.Column(right, 6f);
            LabChoiceRow(col.Next(28f), "AFTER WAVE", LabWaves.Select(w => w.ToString()).ToArray(), Array.IndexOf(LabWaves, lab.Wave), i => lab.Wave = LabWaves[i]);
            Ui.Label(col.Next(14f), "Builds, levels and boss health as in Quick Play after that wave (its fight is tuned to about 2 minutes).", 10, CrtStyle.Desc);
            LabChoiceRow(col.Next(28f), "SEATS", new[] { "1", "2", "3" }, lab.PlayerCount - 1, i => lab.PlayerCount = i + 1);
            LabChoiceRow(col.Next(28f), "BOT SKILL", new[] { "CASUAL", "GOOD", "EXPERT" }, (int)lab.Skill - 1, i => lab.Skill = (BotSkill)(i + 1));
            LabChoiceRow(col.Next(28f), "FIGHTS", LabRunChoices.Select(n => n == 1 ? "1" : "×" + n).ToArray(), Array.IndexOf(LabRunChoices, labRuns), i => labRuns = LabRunChoices[i]);
            Ui.Label(col.Next(14f), labRuns > 1 ? "A batch: " + labRuns + " fights back to back at top speed; the heatmaps and the end card add them all up." : "One fight, at the speed you pick.", 10, CrtStyle.Desc);
            var sw = DkStack.Cells(col.Next(26f), 2, 10f);
            bool dbg = DkSwitch(sw[0], labDebug, "Bot debug overlay");
            if (dbg != labDebug)
                LabSetDebug(dbg);
            labDebugAll = DkSwitch(sw[1], labDebugAll, "Overlay on every bot");
            col.Next(4f);
            DkTitle(col.Next(18f), "SEATS  ·  role, class, weapon, ability; YOU starts that seat in your hands", 11, CrtStyle.Gold);
            for (int s = 0; s < 3; s++)
                LabSeatRow(col.Next(34f), s, s < lab.PlayerCount);
            var go = col.Rest();
            var startR = new Rect(go.xMax - 260f, go.yMax - 52f, 260f, 48f);
            string bossName = Defs.Get(bosses[labBoss]).Name;
            if (DkTintKey(startR, "START  ·  " + bossName.ToUpperInvariant(), CrtStyle.Gold, true, 15))
                LabStart(false);
            Ui.Label(new Rect(go.x, go.yMax - 52f, go.width - 280f, 48f),
                "In the fight: PgUp / PgDn watch another seat · F10 take it over / hand it back · - / = speed · Backspace pause · . one step · End heatmap · Insert graphs · Del debug · Home restart · Esc back here",
                10, CrtStyle.Desc, TextAnchor.MiddleLeft, false, true);
        }

        void LabChoiceRow(Rect r, string label, string[] names, int on, Action<int> pick)
        {
            Ui.Label(new Rect(r.x, r.y, 110f, r.height), label, 11, CrtStyle.Body, TextAnchor.MiddleLeft, true);
            float w = Mathf.Min(96f, (r.width - 116f - 6f * (names.Length - 1)) / names.Length);
            for (int i = 0; i < names.Length; i++)
                if (DkChoice(new Rect(r.x + 116f + i * (w + 6f), r.y, w, r.height), names[i], i == on, CrtStyle.Gold))
                    pick(i);
        }

        void LabSeatRow(Rect r, int s, bool used)
        {
            var seat = lab.Seats[s];
            var ink = LabSeatInk[s].ToColor();
            DkSub(r, used ? ink.WithAlpha(0.06f) : new Color(0f, 0f, 0f, 0.2f));
            Ui.Label(new Rect(r.x + 8f, r.y, 40f, r.height), (s + 1).ToString(), 16, used ? ink : CrtStyle.Desc, TextAnchor.MiddleLeft, true);
            if (!used)
            {
                Ui.Label(new Rect(r.x + 40f, r.y, 300f, r.height), "empty  (SEATS above)", 11, CrtStyle.Desc);
                return;
            }
            var cells = DkStack.Cells(new Rect(r.x + 34f, r.y + 3f, r.width - 40f, r.height - 6f), 5, 6f);
            int role = (int)seat.Role;
            if (DkTintKey(cells[0], Defs.Roles[role].Name.ToUpperInvariant(), ink, false, 11))
            {
                seat.Role = (Role)((role + 1) % 3);
                LabClampSeat(seat);
            }
            if (DkTintKey(cells[1], Defs.KitName(seat.Kit).ToUpperInvariant(), ink, false, 11))
            {
                seat.Kit = (Kit)(((int)seat.Kit + 1) % Defs.KitCount);
                LabClampSeat(seat);
            }
            if (DkTintKey(cells[2], Defs.Weapon(seat.Role, seat.Kit, seat.Weapon).Name, ink, false, 11))
                seat.Weapon = (seat.Weapon + 1) % Mathf.Max(1, Defs.WeaponCount(seat.Role, seat.Kit));
            if (DkTintKey(cells[3], Upgrades.Ability(Upgrades.FirstAbility(seat.Role, seat.Kit, seat.Ability)).Name, ink, false, 11))
                seat.Ability = (seat.Ability + 1) % LabAbilityCount(seat);
            if (DkTintKey(cells[4], seat.Human ? "YOU" : "BOT", seat.Human ? CrtStyle.Gold : ink, seat.Human, 11))
            {
                seat.Human = !seat.Human;
                if (seat.Human)
                    for (int o = 0; o < lab.Seats.Count; o++)
                        if (o != s)
                            lab.Seats[o].Human = false;  // one pair of hands
            }
        }

        static int LabAbilityCount(LabSeat seat) =>
            Upgrades.FirstAbility(seat.Role, seat.Kit, Upgrades.FirstAbilityChoices) != Upgrades.FirstAbility(seat.Role, seat.Kit, 0) ? Upgrades.FirstAbilityChoices + 1 : Upgrades.FirstAbilityChoices;

        static void LabClampSeat(LabSeat seat)
        {
            seat.Weapon = Mathf.Clamp(seat.Weapon, 0, Mathf.Max(0, Defs.WeaponCount(seat.Role, seat.Kit) - 1));
            seat.Ability = Mathf.Clamp(seat.Ability, 0, LabAbilityCount(seat) - 1);
        }

        // --- The main menu's key ------------------------------------------------------------------------------------------

        /// BOSS LAB at the bottom right of the main menu.
        void DrawLabMenuKey()
        {
            if (whoOpen || ProfileBooting || profTr || pacOpen || MenuIntroPlaying)
                return;
            if (DkTintKey(new Rect(W - 176f, H - 46f, 160f, 32f), "BOSS LAB", CrtStyle.Gold, false, 13))
                OpenBossLab();
        }

        // --- In the fight: the lab bar, labels, graphs, the end card -------------------------------------------------------

        static Rect LabBarRect => new Rect(W / 2f - 380f, 6f, 760f, 92f);

        bool MouseOnLabBar()
        {
            if (!lab.Active || session.Screen != AppScreen.Game)
                return false;
            Vector3 m = Input.mousePosition;
            var p = new Vector2((m.x - offX) / scale, (UnityEngine.Screen.height - m.y - offY) / scale);
            return LabBarRect.Contains(p) || labGraphs && LabGraphRect.Contains(p) || lab.Outcome != LabOutcome.Running && !labCardHidden && LabCardRect.Contains(p);
        }

        void DrawLabHud()
        {
            if (!lab.Active)
                return;
            Ui.MenuFont = true;
            DrawLabLabels();
            DrawLabBar();
            if (labGraphs)
                DrawLabGraphs(LabGraphRect);
            if (lab.Outcome != LabOutcome.Running && !LabBatchOn && !labCardHidden)
                DrawLabEndCard();
            Ui.MenuFont = false;
        }

        void DrawLabBar()
        {
            var r = LabBarRect;
            DkPanel(r);
            float t = lab.FightTime;
            string boss = lab.BossName.Length > 0 ? lab.BossName : Defs.Get(lab.QuickBoss).Name;
            DkTitle(new Rect(r.x + 12f, r.y + 6f, 200f, 18f), "BOSS LAB  ·  " + boss.ToUpperInvariant(), 12, CrtStyle.Gold);
            string state = LabBatchOn ? "batch " + (labRunsDone + 1) + "/" + labRuns + "  ·  won " + labBatch.Won + "/" + labBatch.Runs
                : lab.Outcome == LabOutcome.Won ? "WON" : lab.Outcome == LabOutcome.Lost ? "LOST" : lab.Outcome == LabOutcome.TimedOut ? "TIMED OUT" : "";
            Ui.Label(new Rect(r.x + 12f, r.y + 24f, 200f, 14f), RunClock(t) + "  ·  boss " + Mathf.RoundToInt(lab.BossHpFrac * 100f) + "%" + (state.Length > 0 ? "  ·  " + state : ""), 10, CrtStyle.Body);
            Ui.Bar(new Rect(r.x + 12f, r.y + 42f, labCardHidden && lab.Outcome != LabOutcome.Running ? 120f : 190f, 8f), lab.BossHpFrac, CrtStyle.Danger);
            if (labCardHidden && lab.Outcome != LabOutcome.Running && !LabBatchOn && DkTintKey(new Rect(r.x + 138f, r.y + 36f, 66f, 20f), "RESULTS", CrtStyle.Gold, false, 9))
                labCardHidden = false;

            // The seats: click one to watch it.
            float x = r.x + 214f;
            for (int s = 0; s < lab.SeatCount; s++)
            {
                var cell = new Rect(x + s * 132f, r.y + 6f, 126f, 46f);
                var ss = lab.SessionOf(s);
                Player p;
                ss.Game.Players.TryGetValue(ss.MyId, out p);
                var ink = LabSeatInk[s].ToColor();
                bool on = s == labFocus, you = lab.IsHuman(s);
                Ui.Fill(cell, ink.WithAlpha(on ? 0.18f : 0.05f));
                CrtKit.Frame(cell, on ? 2f : 1f, ink.WithAlpha(on ? 0.9f : 0.3f));
                Ui.Label(new Rect(cell.x + 6f, cell.y + 2f, cell.width - 44f, 16f), (s + 1) + "  " + (p == null ? "Seat" : p.Def.Name.ToUpperInvariant()), 10, ink, TextAnchor.MiddleLeft, true);
                Ui.Label(new Rect(cell.xMax - 40f, cell.y + 2f, 34f, 16f), you ? "YOU" : "BOT", 9, you ? CrtStyle.Gold : CrtStyle.Desc, TextAnchor.MiddleRight, true);
                if (p != null)
                {
                    Ui.Bar(new Rect(cell.x + 6f, cell.y + 21f, cell.width - 12f, 6f), p.Downed ? 0f : p.Hp / Mathf.Max(1f, p.MaxHp), p.Downed ? CrtStyle.Danger : CrtStyle.StatHealth);
                    string line = p.Downed ? "DOWN" : Defs.KitName(p.Kit) + (!you && ss.Game.BotDebugOn && ss.Game.BotDbg.Valid ? "  ·  danger " + ss.Game.BotDanger.ToString("0.0") : "");
                    Ui.Label(new Rect(cell.x + 6f, cell.y + 29f, cell.width - 12f, 14f), line, 9, p.Downed ? CrtStyle.Danger : CrtStyle.Desc);
                }
                if (Ui.HitArea(cell))
                    LabFocus(s);
            }
            var take = new Rect(r.xMax - 128f, r.y + 6f, 116f, 46f);
            if (DkTintKey(take, LabControlling ? "HAND BACK" : "TAKE OVER", CrtStyle.Gold, LabControlling, 12))
                LabToggleControl();

            // The second row: speed and the tools.
            float y2 = r.y + 60f;
            Ui.Label(new Rect(r.x + 12f, y2, 50f, 24f), "SPEED", 10, CrtStyle.Desc, TextAnchor.MiddleLeft, true);
            for (int i = 0; i < LabSpeeds.Length; i++)
                if (DkChoice(new Rect(r.x + 60f + i * 44f, y2, 40f, 24f), LabSpeedNames[i], i == labSpeed && !LabBatchOn, CrtStyle.Gold))
                    labSpeed = i;
            var tools = DkStack.Cells(new Rect(r.x + 60f + LabSpeeds.Length * 44f + 14f, y2, r.xMax - 12f - (r.x + 60f + LabSpeeds.Length * 44f + 14f), 24f), 5, 6f);
            if (DkChoice(tools[0], "DEBUG", labDebug, CrtStyle.Ink))
                LabSetDebug(!labDebug);
            if (DkChoice(tools[1], LabHeatNames[labHeat], labHeat > 0, CrtStyle.Ink))
                labHeat = (labHeat + 1) % LabHeatNames.Length;
            if (DkChoice(tools[2], "GRAPHS", labGraphs, CrtStyle.Ink))
                labGraphs = !labGraphs;
            if (DkTintKey(tools[3], "RESTART", CrtStyle.Gold, false, 11))
                LabStart(false);
            if (DkDangerKey(tools[4], "SETUP", false, 11))
                LabBackToSetup();
        }

        /// Above each bot the overlay covers: what it's doing and how much danger it sees.
        void DrawLabLabels()
        {
            if (!labDebug)
                return;
            for (int s = 0; s < lab.SeatCount; s++)
            {
                if (!LabDebugSeat(s))
                    continue;
                var d = lab.SessionOf(s).Game.BotDbg;
                Player p;
                if (!game.Players.TryGetValue(lab.SessionOf(s).MyId, out p))
                    continue;
                var at = ToUi(p.Pos + new V2(0f, -p.Def.HitR - 46f));
                var box = new Rect(at.X - 110f, at.Y - 18f, 220f, 30f);
                Ui.Fill(box, new Color(0f, 0f, 0f, 0.55f));
                CrtKit.Frame(box, 1f, LabSeatInk[s].ToColor().WithAlpha(0.6f));
                Ui.Label(new Rect(box.x + 4f, box.y + 1f, box.width - 8f, 15f), d.Doing, 10, CrtStyle.BrightText, TextAnchor.MiddleCenter, true);
                string sub = "danger " + d.Danger.ToString("0.0") + "  ·  " + d.Threats.Count + " shots seen" + (d.Parry ? "  ·  PARRY" : "") + (d.Dodge ? "  ·  DODGE" : "") + (d.Gate ? "  ·  gate" : "");
                Ui.Label(new Rect(box.x + 4f, box.y + 15f, box.width - 8f, 13f), sub, 9, d.Danger > 1.5f ? CrtStyle.HudDanger : CrtStyle.Desc, TextAnchor.MiddleCenter);
            }
        }

        /// Is this seat's bot drawn by the overlay?
        bool LabDebugSeat(int s)
        {
            if (!labDebug || lab.IsHuman(s))
                return false;
            var g = lab.SessionOf(s).Game;
            return g.BotDebugOn && g.BotDbg.Valid && (labDebugAll || s == labFocus);
        }

        static Rect LabGraphRect => new Rect(12f, 110f, 420f, 420f);

        /// Three charts over the fight: boss and team health, each seat's damage a second, each bot's danger; downs marked.
        void DrawLabGraphs(Rect r)
        {
            DkPanel(r);
            var rec = LabRec;
            DkTitle(new Rect(r.x + 12f, r.y + 6f, r.width - 24f, 18f), "GRAPHS  ·  " + rec.Samples.Count + " samples", 11, CrtStyle.Gold);
            if (rec.Samples.Count < 2)
            {
                Ui.Label(new Rect(r.x + 12f, r.y + 30f, r.width - 24f, 18f), "Waiting for the boss...", 11, CrtStyle.Desc);
                return;
            }
            float tmax = Mathf.Max(10f, rec.Samples[rec.Samples.Count - 1].T);
            int seats = rec.Samples[rec.Samples.Count - 1].Hp.Length;
            float h = (r.height - 34f) / 3f;
            var b1 = new Rect(r.x + 8f, r.y + 28f, r.width - 16f, h - 4f);
            var b2 = new Rect(b1.x, b1.yMax + 4f, b1.width, h - 4f);
            var b3 = new Rect(b1.x, b2.yMax + 4f, b1.width, h - 4f);

            var p1 = ChartFrame(b1, "HEALTH", "boss red · seats in their colours");
            GridY(p1, 100f, "%");
            AxisTime(p1, tmax);
            float dmax = 1f;
            for (int i = 1; i < rec.Samples.Count; i++)
                for (int s = 0; s < seats; s++)
                    dmax = Mathf.Max(dmax, rec.Dps(i, s));
            dmax = NiceMax(dmax);
            var p2 = ChartFrame(b2, "BOSS DAMAGE A SECOND", "5 s average");
            GridY(p2, dmax, "");
            AxisTime(p2, tmax);
            var p3 = ChartFrame(b3, "DANGER THE BOT SAW", "above 2.5: get out");
            GridY(p3, 5f, "");
            AxisTime(p3, tmax);
            if (BeginUiGl())
            {
                LabSeries(p1, rec, tmax, 1f, GRed, i => rec.Samples[i].BossHp, true);
                for (int s = 0; s < seats; s++)
                {
                    int seat = s;
                    LabSeries(p1, rec, tmax, 1f, LabSeatInk[s], i => seat < rec.Samples[i].Hp.Length ? rec.Samples[i].Hp[seat] : 0f, false);
                    LabSeries(p2, rec, tmax, dmax, LabSeatInk[s], i => rec.Dps(i, seat), false);
                    LabSeries(p3, rec, tmax, 5f, LabSeatInk[s], i => seat < rec.Samples[i].Danger.Length ? rec.Samples[i].Danger[seat] : 0f, false);
                }
                foreach (var d in rec.Downs)
                    foreach (var p in new[] { p1, p2, p3 })
                        Circle(P2(p.x + p.width * d.T / tmax, p.yMax - 3f), 4f, d.Seat >= 0 && d.Seat < 3 ? LabSeatInk[d.Seat] : GRed, 10);
                EndUiGl();
            }
        }

        void LabSeries(Rect plot, LabRecord rec, float tmax, float ymax, Rgba c, Func<int, float> v, bool fill)
        {
            V2 prev = V2.Zero;
            for (int i = 0; i < rec.Samples.Count; i++)
            {
                var pt = P2(plot.x + plot.width * rec.Samples[i].T / tmax, plot.yMax - plot.height * Mathf.Clamp01(v(i) / ymax));
                if (i > 0)
                {
                    if (fill)
                    {
                        SetColor(c.WithAlpha(0.14f));
                        Quad(prev, pt, P2(pt.X, plot.yMax), P2(prev.X, plot.yMax));
                    }
                    Line(prev, pt, 1.6f, c);
                }
                prev = pt;
            }
        }

        static Rect LabCardRect => new Rect(W / 2f - 330f, 112f, 660f, 380f);

        /// The fight's result: outcome, each seat's numbers, what hurt them, the batch's totals.
        void DrawLabEndCard()
        {
            var r = LabCardRect;
            DkPanel(r);
            bool batch = labBatch.Runs > 1;
            string title = batch ? "BATCH OF " + labBatch.Runs + ": WON " + labBatch.Won + "  ·  LOST " + labBatch.Lost + "  ·  TIMED OUT " + labBatch.TimedOut
                : lab.Outcome == LabOutcome.Won ? "WON" : lab.Outcome == LabOutcome.Lost ? "LOST" : "TIMED OUT";
            Color tc = batch ? CrtStyle.Gold : lab.Outcome == LabOutcome.Won ? CrtStyle.StatHealth : CrtStyle.Danger;
            DkTitle(new Rect(r.x + 18f, r.y + 12f, r.width - 36f, 28f), title, 20, tc);
            string sub = batch
                ? "win rate " + Mathf.RoundToInt(labBatch.WinRate * 100f) + "%  ·  average fight " + RunClock(labBatch.TimeSum / labBatch.Runs) + "  ·  boss health left " + Mathf.RoundToInt(labBatch.HpLeftSum / labBatch.Runs * 100f) + "%  ·  downs a fight " + ((float)labBatch.Downs / labBatch.Runs).ToString("0.0")
                : lab.BossName + " after wave " + lab.Wave + "  ·  " + RunClock(lab.FightTime) + "  ·  boss health left " + Mathf.RoundToInt(lab.BossHpFrac * 100f) + "%  ·  team boss DPS " + Mathf.RoundToInt(lab.TeamBossDps) + "  ·  peak enemy shots " + lab.PeakBullets;
            Ui.Label(new Rect(r.x + 18f, r.y + 42f, r.width - 36f, 16f), sub, 10, CrtStyle.Body);

            // Each seat (the last fight).
            float y = r.y + 68f;
            string[] heads = { "SEAT", "BOSS DMG", "DPS", "TAKEN", "HEALED", "DOWNS", "ABILITIES" };
            float[] xs = { 0f, 250f, 330f, 390f, 460f, 530f, 590f };
            for (int i = 0; i < heads.Length; i++)
                Ui.Label(new Rect(r.x + 18f + xs[i], y, 90f, 14f), heads[i], 9, CrtStyle.Desc, TextAnchor.MiddleLeft, true);
            y += 18f;
            foreach (var kv in lab.Stats)
            {
                int s = lab.SeatOf(kv.Key);
                var st = kv.Value;
                Color ink = s >= 0 && s < 3 ? LabSeatInk[s].ToColor() : CrtStyle.Body;
                string[] cells = { st.Name, ShortNumber(st.BossDamage), lab.FightTime > 0f ? Mathf.RoundToInt(st.BossDamage / lab.FightTime).ToString() : "0", ShortNumber(st.DamageTaken), ShortNumber(st.Healing), st.Downs.ToString(), st.Abilities.ToString() };
                for (int i = 0; i < cells.Length; i++)
                    Ui.Label(new Rect(r.x + 18f + xs[i], y, i == 0 ? 245f : 70f, 16f), cells[i], 10, i == 0 ? ink : CrtStyle.BrightText, TextAnchor.MiddleLeft, i == 0);
                y += 20f;
            }

            // What hurt them most.
            y += 8f;
            DkTitle(new Rect(r.x + 18f, y, 300f, 16f), batch ? "HURT MOST BY (ALL FIGHTS)" : "HURT MOST BY", 11, CrtStyle.Gold);
            y += 20f;
            var from = new Dictionary<string, float>();
            if (batch)
                foreach (var kv in labBatch.TakenFrom) from[kv.Key] = kv.Value;
            else
                foreach (var st in lab.Stats.Values)
                    foreach (var kv in st.TakenFrom)
                    {
                        float had;
                        from.TryGetValue(kv.Key, out had);
                        from[kv.Key] = had + kv.Value;
                    }
            float total = Mathf.Max(1f, from.Values.Sum());
            foreach (var kv in from.OrderByDescending(k => k.Value).Take(6))
            {
                Ui.Label(new Rect(r.x + 18f, y, 220f, 15f), kv.Key, 10, CrtStyle.Body);
                Ui.Bar(new Rect(r.x + 240f, y + 4f, 300f, 7f), kv.Value / total, CrtStyle.Danger);
                Ui.Label(new Rect(r.x + 548f, y, 90f, 15f), Mathf.RoundToInt(kv.Value / total * 100f) + "%", 10, CrtStyle.Desc);
                y += 17f;
            }
            if (from.Count == 0)
                Ui.Label(new Rect(r.x + 18f, y, 300f, 15f), "Nothing hit them.", 10, CrtStyle.Desc);

            var keys = DkStack.Cells(new Rect(r.x + 18f, r.yMax - 44f, r.width - 36f, 30f), 5, 8f);
            if (DkTintKey(keys[0], labRuns > 1 ? "RUN THE BATCH AGAIN" : "RESTART", CrtStyle.Gold, true, 11))
                LabStart(false);
            if (DkChoice(keys[1], LabHeatNames[labHeat], labHeat > 0, CrtStyle.Ink))
                labHeat = (labHeat + 1) % LabHeatNames.Length;
            if (DkChoice(keys[2], "GRAPHS", labGraphs, CrtStyle.Ink))
                labGraphs = !labGraphs;
            if (DkTintKey(keys[3], "HIDE CARD", CrtStyle.Ink, false, 11))
                labCardHidden = true;  // (to look at the heatmap on the arena; RESULTS on the bar brings it back)
            if (DkDangerKey(keys[4], "SETUP", false, 11))
                LabBackToSetup();
        }
    }
}
