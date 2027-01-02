using System.Collections.Generic;
using UnityEngine;

namespace Arena
{
    /// The figures the menus show in 3D (PreviewPane.cs draws them): a player with their weapon, an enemy, a minion. Each is drawn as the
    /// arena draws it (stood up, its model, what it holds). Enemies and minions are measured the first time (`PwFitOf`: how wide they
    /// turn and how tall they stand), so each fills its box whichever way it faces; players all keep one size. Each faces you on a turntable
    /// of its own (PreviewTurn.cs).
    public partial class ArenaApp
    {
        const float PwHeroUp = 24f, PwHeroZoom = 1.18f, PwHeroReach = 62f;  // where the camera looks, how much bigger than flat, how far it reaches (with its weapon)
        const float PwAcross = 0.3f;       // the way a figure looks with a trail behind it or an aim line ahead (they run across the picture)
        const int PwGenericId = -101;      // the neutral figure's, beside previewPlayer's
        const float PwFitMost = 2.4f;      // no figure is drawn bigger than this (a small enemy stays small)
        const float PwFitPad = 1.3f;       // the picture against the box asked for: a wing or a glow may reach past it

        /// How far a figure reaches from the middle of its foot as it turns, and how high it starts and ends.
        struct PwFit { public float Wide, Low, High; }
        readonly Dictionary<int, PwFit> pwFits = new Dictionary<int, PwFit>();

        /// A boss on the Game Mode page whose reach is mostly a blade or a tail: fitted whole it would stand there small, so it's drawn
        /// `Grow` times as big, in a picture `Across` times as wide, and turns round a point `Back` behind its foot (the middle of a long body).
        struct PwNear { public float Grow, Across, Back; }
        static readonly Dictionary<EnemyType, PwNear> PwNearer = new Dictionary<EnemyType, PwNear>
        {
            [EnemyType.Duelist] = new PwNear { Grow = 1.75f, Across = 1.6f },
            [EnemyType.Devourer] = new PwNear { Grow = 1.8f, Across = 1.6f, Back = 65f },
        };

        readonly List<Vector2> pwPoints = new List<Vector2>();

        // --- Players ---------------------------------------------------------------------------------------------------

        /// DrawPreviewPlayer's in 3D: where UiModelAt put it.
        void PwPlayer(Role role, Kit kit, int weapon, float t)
        {
            int emote = emoteBodyFor;
            float reach = glZoom * PwHeroZoom * PwHeroReach;
            var box = new Rect(glShift.X - reach, glShift.Y - reach, reach * 2f, reach * 2f);
            var shot = new PwShot { On = glShift, Zoom = glZoom * PwHeroZoom, Up = PwHeroUp, Tilt = PwTiltFigure };
            PwShow("player " + (int)role + " " + (int)kit + " " + weapon, PwOnTable(shot, "player", ((int)role * 31 + (int)kit) * 97 + weapon, box), box,
                () => PwDrawPlayer(role, kit, weapon, t, emote, PwLook(t)));
        }

        /// The previews' player as that class, at (0, 0).
        Player PwPose(Role role, Kit kit, int weapon, float aim)
        {
            var p = previewPlayer;
            p.Role = role;
            p.Def = Defs.Get(role);
            p.Kit = kit;
            p.Weapon = Defs.Weapon(role, kit, weapon);
            p.Hp = p.MaxHp = 1f;
            p.Disp = p.Pos = V2.Zero;
            p.Aim = aim;
            return p;
        }

        void PwDrawPlayer(Role role, Kit kit, int weapon, float t, int emote, float aim)
        {
            var p = PwPose(role, kit, weapon, aim);
            int keep = emoteBodyFor;
            emoteBodyFor = emote;
            PvAloft(FloatLift(p, t));  // (Footsteps.cs)
            PvStandPlayer(p);
            DrawPlayer(p, t, true);
            DrawHeld(p, t);
            PvFloor();
            PvAloft(0f);
            emoteBodyFor = keep;
        }

        /// DrawGenericPlayer's in 3D: a neutral figure of no class (its aim: DrawGenericPlayer's, or the way it swings its head toward you).
        void PwGeneric(float t, float? aim)
        {
            if (pvProject)
            {
                PwDrawGeneric(t, aim ?? PwLook(t));
                return;
            }
            float zoom = glZoom * PwHeroZoom, reach = zoom * 40f;
            var box = new Rect(glShift.X - reach, glShift.Y - reach, reach * 2f, reach * 2f);
            PwShow("figure", PwOnTable(new PwShot { On = glShift, Zoom = zoom, Up = PwHeroUp, Tilt = PwTiltFigure }, "figure", 0, box), box, () => PwDrawGeneric(t, aim ?? PwLook(t)));
        }

        void PwDrawGeneric(float t, float aim)
        {
            Rgba skin = new Rgba(0.86f, 0.88f, 0.95f), cloth = new Rgba(0.5f, 0.58f, 0.76f), dark = new Rgba(0.2f, 0.24f, 0.36f), pad = new Rgba(0.62f, 0.7f, 0.88f);
            PvStand(V2.Zero, 18f);
            if (!PvModelBegin(V2.Zero))
                return;
            MsBegin(V2.Zero, aim, MsHeroU, pad.Mix(Rgba.White, 0.3f));
            int key = MsHeroKey(PwGenericId, 0);
            if (!MsAgain(key, aim, 0))
            {
                float b = MsHeroLegs(0f, 0f, new V2(1f, 0f), 1f, dark, cloth.Darkened(0.35f), dark.Darkened(0.4f), true) + Mathf.Sin(t * 2.2f) * 0.35f;
                msGloss = 0.15f;
                MsHeroTorso(cloth, 1f, b);
                m3Bias = 0.6f;
                MsO(0f, 16.6f + b, 6.7f, 8.3f); MsO(0f, 18.8f + b, 6.7f, 8.2f); MsLathe(dark, 16);  // a belt
                m3Bias = 0f;
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 sh = V3(0f, s * 10.4f, 31.5f + b), h = V3(8f, s * 9f, 17f + b);
                    MsArm(sh, h, V3(-0.7f, s * 0.55f, -0.9f), 19.5f, 3f, 2.7f, 2.5f, cloth, cloth.Darkened(0.2f));
                    m3Bias = 1f;
                    MsBlob(0f, s * 10.6f, 33f + b, 4.6f, 4.4f, 3.6f, pad);
                    m3Bias = 0.8f;
                    MsHeroFist(h, (h - sh).normalized, skin);
                    m3Bias = 0f;
                }
                msGloss = 0.3f;
                MsBlob(0.6f, 0f, 41f + b, 6.4f, 6f, 6.8f, skin);  // the head, a visor across it
                m3Bias = 1.6f;
                msGloss = 1f;
                MsBlob(3.6f, 0f, 41.4f + b, 3.8f, 5.2f, 2.2f, new Rgba(0.1f, 0.14f, 0.24f));
                m3Bias = 3f;
                MsGlow(6.6f, 0f, 41.5f + b, 1f, 3.2f, 0.6f, new Rgba(0.48f, 0.82f, 1f));
                m3Bias = 0f;
                MsEnd(key, aim, 0);
            }
            PvModelEnd();
            PvFloor();
        }

        /// The skin picker's stage in 3D: whoever holds the weapon, firing a stream in the skin's tint, or playing the Twin Blades' chain.
        void PwDrawSkin(WeaponDef weapon, WeaponSkinDef shown, Role role, Kit kit, int choice, float t)
        {
            bool twin = weapon != null && weapon.Id == WeaponId.TwinBlades;
            float aim = twin ? 0.9f : PwLook(t, 0.25f, 0.35f);
            if (weapon == null)
            {
                PwDrawGeneric(t, aim);
                return;
            }
            if (twin)
            {
                var p = PwPose(role, kit, choice, aim);
                bool chicken = shown != null && shown.Id == Expertise.RubberChicken;
                chickenShown = chicken;
                p.Combo = TmChainAt(KtClock);
                PvStandPlayer(p);
                DrawPlayer(p, t, true);
                PvReliefWeapon(p);
                if (TmSabres(p))  // (TwinMoves.cs)
                {
                    PvFloor();
                    EfBegin(p.Disp);
                    TmTrails(KtOf(p), false);
                    EfEnd();
                }
                else
                    DrawTwinSkinPreview(chicken, t, aim);
                p.Combo = 0;
                chickenShown = false;
                PvFloor();
                return;
            }
            PwDrawPlayer(role, kit, choice, t, -1, aim);
            PvRaise(V2.Zero, MsHeldZ, 400f);  // (from the gun)
            DrawSkinShots(shown == null ? Expertise.StandardTint : shown.Tint, aim, 150f, t, true);
            PvFloor();
        }

        // --- Enemies ---------------------------------------------------------------------------------------------------

        /// DrawEnemyPreview's in 3D.
        void PwEnemy(EnemyType type, V2 center, float size, float t, bool lively, float? facing)
        {
            bool pair = type == EnemyType.ReaperOfDusk;  // (the Twin Reapers, side by side)
            var fit = PwFitOf(type, pair);
            float zoom = Mathf.Min(PwFitMost, PwZoomFor(fit, size)), reach = size * 0.5f * PwFitPad, across = reach, face = facing ?? ModeFacing0;
            var mid = V2.Zero;
            if (facing.HasValue && PwNearer.TryGetValue(type, out var near))
            {
                zoom *= near.Grow;
                across *= near.Across;
                mid = V2.FromAngle(face) * -near.Back;
            }
            var box = new Rect(center.X - across, center.Y - reach, across * 2f, reach * 2f);
            var shot = new PwShot { At = mid, On = center, Zoom = zoom, Up = (fit.Low + fit.High) * 0.5f, Tilt = PwTiltFigure };
            if (pwLent != null)
                shot = PwOnTable(shot, pwLent);
            else if (!facing.HasValue)
                shot = PwOnTable(shot, "enemy", (int)type, box);
            PwShow("enemy " + (int)type, shot, box, () => PwDrawEnemy(type, pair, face, t, lively));
        }

        /// It faces just that way, also one that would look at you or turn by itself (the Hive Queen, the Singularity...).
        void PwDrawEnemy(EnemyType type, bool pair, float face, float t, bool lively)
        {
            var e = PreviewEnemy(type);
            float speed = lively ? 1f : 0.35f;
            e.Facing = face;
            e.Phase = (byte)(type == EnemyType.Spinner && lively && t % 3.3f < 1.3f ? 1 : 0);
            e.Disp = V2.Zero;
            if (pair)
            {
                var b = PreviewEnemy(EnemyType.ReaperOfDawn);
                b.Facing = face;
                e.Disp = new V2(-e.Radius * 1.25f, 0f);
                b.Disp = -e.Disp;
                PwStandEnemy(b, t * speed);
            }
            PwStandEnemy(e, t * speed);
            e.Disp = V2.Zero;
        }

        void PwStandEnemy(Enemy e, float t)
        {
            PvStandEnemy(e);
            pwHeld = e.Facing;
            menuPreview = true;  // e.g. a Shade doesn't flicker out of sight in its tile
            try
            {
                DrawEnemy(e, t);
            }
            finally
            {
                menuPreview = false;
                pwHeld = null;
                PvEnemyDone();
            }
        }

        // --- Minions ---------------------------------------------------------------------------------------------------

        /// DrawMinionPreview's in 3D.
        void PwMinion(Minion m, V2 center, float size, float t)
        {
            int key = -1 - (int)m.Kind;
            if (!pwFits.TryGetValue(key, out var fit))
                pwFits[key] = fit = PwMeasure(() => PwDrawMinion(m, 1f));
            float reach = size * 0.5f * PwFitPad;
            var box = new Rect(center.X - reach, center.Y - reach, reach * 2f, reach * 2f);
            var shot = new PwShot { On = center, Zoom = Mathf.Min(PwFitMost, PwZoomFor(fit, size)), Up = (fit.Low + fit.High) * 0.5f, Tilt = PwTiltFigure };
            PwShow("minion " + (int)m.Kind, PwOnTable(shot, "minion", (int)m.Kind, box), box, () => PwDrawMinion(m, t));
        }

        void PwDrawMinion(Minion m, float t)
        {
            m.Pos = m.Disp = V2.Zero;
            m.Aim = m.Ang = ModeFacing0;
            menuPreview = true;
            try
            {
                PvStandMinion(m);
                DrawMinion(m, t);
            }
            finally
            {
                menuPreview = false;
                PvFloor();
            }
        }

        // --- Their size -------------------------------------------------------------------------------------------------

        /// The zoom that fits a figure into a box `size` across.
        static float PwZoomFor(PwFit f, float size)
        {
            float tilt = PwTiltFigure * Mathf.Deg2Rad;
            float high = (f.High - f.Low) * Mathf.Sin(tilt) + f.Wide * 2f * Mathf.Cos(tilt);
            return size / Mathf.Max(1f, Mathf.Max(high, f.Wide * 2f));
        }

        PwFit PwFitOf(EnemyType type, bool pair)
        {
            if (!pwFits.TryGetValue((int)type, out var fit))
                pwFits[(int)type] = fit = PwMeasure(() => PwDrawEnemy(type, pair, 0.6f, 1f, false));
            return fit;
        }

        /// How big a scene round (0, 0) stands: collected as triangles, looked at and thrown away.
        PwFit PwMeasure(System.Action draw)
        {
            var s = new PwShot { Zoom = 1f, Tilt = PwTiltFigure };
            var fit = new PwFit { Wide = 20f, High = 40f };
            pwPoints.Clear();
            pwMeasures = true;
            PwOpen(s, Vector2.zero, PwMeasureSalt);
            try
            {
                draw();
                PvReliefEnd();
                foreach (var run in pvRuns)
                    if (run.From >= 0 && run.Depth != float.MaxValue)  // (not what lies on the floor)
                        for (int i = run.From; i < run.To; i++)
                            for (int k = i * 3; k < i * 3 + 3 && !pvGlowOf[i]; k++)
                                if (pvC[pvT[k]].a > 0.4f)
                                {
                                    Vector3 v = pvV[pvT[k]], w = pvCam + pvRight * v.x + pvUp * v.y + pvFwd * v.z;
                                    pwPoints.Add(new Vector2(Mathf.Sqrt(w.x * w.x + w.y * w.y), w.z));
                                }
            }
            finally
            {
                PvForget();
                PwClose();
                pwMeasures = false;
            }
            if (pwPoints.Count > 20)
            {
                int far = (int)(pwPoints.Count * 0.985f), low = (int)(pwPoints.Count * 0.01f);  // (a stray spike may reach past)
                pwPoints.Sort((a, b) => a.x.CompareTo(b.x));
                fit.Wide = Mathf.Max(4f, pwPoints[far].x);
                pwPoints.Sort((a, b) => a.y.CompareTo(b.y));
                fit.Low = pwPoints[low].y;
                fit.High = Mathf.Max(fit.Low + 4f, pwPoints[far].y);
            }
            return fit;
        }
    }
}
