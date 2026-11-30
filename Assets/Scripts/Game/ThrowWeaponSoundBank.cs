namespace Arena
{
    /// The thrown weapons' and Summoner staffs' own sounds (Docs/WeaponSounds.md, steps 1 and 3): weapons that used the shared throw, summon and swing cues, or none.
    public partial class SoundBank
    {
        /// This bank's sounds on the Weapons volume (Categories, SoundBank.cs); everything else here is on Effects.
        static Sfx[] ThrowWeaponsVolume() => new Sfx[] { };

        void BuildThrowWeapons()
        {
        }
    }
}
