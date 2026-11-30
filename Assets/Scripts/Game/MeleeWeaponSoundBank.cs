namespace Arena
{
    /// The melee weapons' own sounds (Docs/WeaponSounds.md, steps 2 and 4): weapons that used the shared swings or borrowed other weapons' cues.
    public partial class SoundBank
    {
        /// This bank's sounds on the Weapons volume (Categories, SoundBank.cs); everything else here is on Effects.
        static Sfx[] MeleeWeaponsVolume() => new Sfx[] { };

        void BuildMeleeWeapons()
        {
        }
    }
}
