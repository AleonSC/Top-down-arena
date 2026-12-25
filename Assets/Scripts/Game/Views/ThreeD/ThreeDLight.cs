namespace Arena
{
    /// The 3D view's light, turned down from Top-down's (the owner's pick "B: Calm", Dec 25): bloom, halos, floor light and hit
    /// flashes add up there over figures that are lit already, and washed out a fifth of the picture in a boss fight. How the
    /// figures themselves are lit and edged: MsLight, MsRimLight and MsEdgeA (Views/Models/Sculpt.cs).
    /// See a change with its bloom: out/<name>-bloom.png of Tools/Preview/gpu.py.
    public partial class ArenaApp
    {
        const float TdBloomFrom = 0.75f, TdBloomStrength = 0.9f;  // in place of BloomFrom and BloomStrength (BloomLook.cs)
        // Against Top-down's:
        const float TdHaloK = 0.6f;         // the halos of shots, enemies, bosses and players
        const float TdFloorLightK = 0.45f;  // the lights on the floor (LightingLook.cs)
        const float TdHazeK = 0.5f;         // and their haze over the bodies
        const float TdHitFlashK = 0.55f;    // how white a hit turns an enemy (HitFlashMix, Juice.cs)

        /// In the glow pass: what's drawn from here glows `k` times as strong in the 3D view (at the Glow setting's strength in both).
        void TdGlow(float k) => glGlowK = Pv3D ? GlowK * k : GlowK;
    }
}
