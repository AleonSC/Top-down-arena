namespace Arena
{
    /// The guns' own sounds (Docs/WeaponSounds.md, steps 1, 4 and 6): guns that shared a gunshot or borrowed another weapon's cue.
    public partial class SoundBank
    {
        /// This bank's sounds on the Weapons volume (Categories, SoundBank.cs); everything else here is on Effects.
        static Sfx[] GunWeaponsVolume() => new Sfx[] { };

        void BuildGunWeapons()
        {
        }
    }
}
