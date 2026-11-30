namespace Arena
{
    /// The spell weapons' own sounds (Docs/WeaponSounds.md, steps 4 and 5): weapons that shared SpellArcane, SpellZap, SpellFire or SpellFrost, or borrowed an ability's cue.
    public partial class SoundBank
    {
        /// This bank's sounds on the Weapons volume (Categories, SoundBank.cs); everything else here is on Effects.
        static Sfx[] SpellWeaponsVolume() => new Sfx[] { };

        void BuildSpellWeapons()
        {
        }
    }
}
