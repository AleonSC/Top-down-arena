using UnityEngine;

namespace Arena
{
    /// Deployable Cover's plates and sounds (the Tank Soldier's 4th choice, Core/DeployableCover.cs; "Rampart", Docs/CoverRework.md), drawn from the
    /// replicated zone (`ZoneKind.Cover`: Pos, Aim, its age, Marched, Bones). Each plate springs up as its turn comes (Game.CoverUpFor) and, when the
    /// row marches, sinks where it was just before; a shot ringing off it (FxKind.CoverHit) flashes it, and it cracks, its panels bend and its lamp goes
    /// from gold to red as its health runs out. The models: MsCover (Views/Models/SculptedDeployables.cs); what they throw up, and the Soldier's moves:
    /// Views/Models/RampartMoves.cs. From above (retired for now) each is a plain steel bar.
    public partial class ArenaApp
    {
        static readonly Rgba CoverTop = new Rgba(0.557f, 0.596f, 0.639f), CoverWorn = new Rgba(0.345f, 0.369f, 0.396f), CoverSide = new Rgba(0.227f, 0.255f, 0.29f);
        static readonly Rgba CoverLamp = new Rgba(1f, 0.74f, 0.22f), CoverHurt = new Rgba(1f, 0.26f, 0.16f);
        const float CoverWide = 21f, CoverTall = 30f;  // half a plate's width as drawn, and how tall it stands
        const float CoverGrow = 0.17f, CoverGone = 0.16f;  // s: up out of the floor; back into it

        static float CoverHash(float n) => Mathf.Repeat(Mathf.Sin(n * 127.1f + 311.7f) * 43758.5453f, 1f);
        /// Up with a spring to it: past its height and back.
        static float CoverBack(float x) { x = Mathf.Clamp01(x); const float c = 2.2f; float u = x - 1f; return 1f + (c + 1f) * u * u * u + c * u * u; }
        static float CoverPh(float t, float a, float b) => Mathf.Clamp01((t - a) / (b - a));

        /// Every frame: a crash, a fold or a ting for each FxKind.CoverBreak, CoverFold and CoverHit (CoverSoundBank.cs).
        void UpdateCoverSound()
        {
            foreach (var fx in game.Effects)
            {
                if (fx.Heard || fx.Kind != FxKind.CoverBreak && fx.Kind != FxKind.CoverFold && fx.Kind != FxKind.CoverHit)
                    continue;
                fx.Heard = true;
                if (fx.T >= 0.3f)
                    continue;  // (an old one, seen late)
                var sfx = fx.Kind == FxKind.CoverBreak ? Sfx.CoverBreak : fx.Kind == FxKind.CoverFold ? Sfx.CoverFold : Sfx.CoverTing;
                sounds?.Play(new SoundCue { Sfx = sfx, Quiet = game.QuietAt(fx.Pos) }, Time.unscaledTime);
            }
        }

        /// A row, from the zone layer (DrawZone): each plate where it is now, and where it's sinking from.
        void DrawCover(Zone z)
        {
            if (z.T <= 0f)
                return;
            for (int i = 0; i < Game.CoverPlates; i++)
            {
                float frac = Game.CoverFrac(z, i), t = Game.CoverUpFor(z, i);
                if (frac <= 0f)
                    continue;
                float flash = 0f;
                if (fxOn)
                    foreach (var fx in FxOf(FxKind.CoverHit))
                    {
                        float most = fx.Radius > 12f ? 0.9f : 0.5f, time = fx.Radius > 12f ? 0.2f : 0.09f;  // (a boss walking into it, against a shot)
                        if (fx.T < time && Mathf.RoundToInt(fx.Pos2.X) == z.Id && Mathf.RoundToInt(fx.Pos2.Y) == i)
                            flash = Mathf.Max(flash, most * (1f - fx.T / time));
                    }
                if (Game.CoverMoved(z) && t < CoverGone - Game.CoverSink)
                {
                    V2 was = Game.CoverPlate(Game.CoverWas(z), z.Aim, i, out float old);
                    DrawCoverPlate(z.Id * 32 + 8 + i, was, old, 1f - CoverPh(t, -Game.CoverSink, CoverGone - Game.CoverSink), 1f - frac, flash, 1f);
                }
                if (t < 0f)
                    continue;
                V2 at = Game.CoverPlate(z.Pos, z.Aim, i, out float face);
                DrawCoverPlate(z.Id * 32 + i, at, face, CoverBack(t / CoverGrow), 1f - frac, fxOn ? Mathf.Max(flash, 0.56f * (1f - CoverPh(t, 0f, 0.16f))) : 0f, CoverPh(t, 0.1f, 0.2f));
            }
        }

        void DrawCoverPlate(int id, V2 at, float face, float up, float dmg, float flash, float led)
        {
            if (MsThings)
            {
                MsCover(id, at, face, up, dmg, flash, led);
                return;
            }
            V2 f = V2.FromAngle(face) * (Game.CoverThick * Mathf.Min(1f, up)), s = new V2(-f.Y, f.X).Normalized() * CoverWide;
            Quad(at - f - s, at + f - s, at + f + s, at - f + s, CoverTop.Mix(CoverWorn, dmg).Mix(Rgba.White, flash));
            Line(at - s * 0.5f, at + s * 0.5f, 2f, CoverLamp.Mix(CoverHurt, dmg).WithAlpha(led));
        }

        /// FxKind.CoverFold: the plates in it (Radius, a bit each) sink away.
        void DrawCoverFoldFx(Effect fx)
        {
            float up = 1f - CoverPh(fx.T, 0f, 0.3f), aim = (fx.Pos2 - fx.Pos).Angle;
            if (up <= 0f)
                return;
            int which = (int)fx.Radius, id = (int)(CoverHash(fx.Pos.X + fx.Pos.Y * 0.37f) * 1000000f) * 8;
            for (int i = 0; i < Game.CoverPlates; i++)
                if ((which & 1 << i) != 0)
                {
                    V2 at = Game.CoverPlate(fx.Pos, aim, i, out float face);
                    DrawCoverPlate(150000000 + id + i, at, face, up * up * (3f - 2f * up), 0f, 0f, up);
                }
        }
    }
}
