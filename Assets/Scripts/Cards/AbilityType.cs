/// <summary>The unique ability a character uses.</summary>
public enum AbilityType
{
    None,
    TargetDistance,    // Cipher  : tells how close the next target is
    EvilSide,          // Ghost   : tells which side is more evil
    KillImmunity,      // Chrome  : can't be killed (unless evil)
    DetectLying,       // Echo    : click a target to check if they're lying
    SelfStatus,        // Lumen   : reveals own status, or says "exhausted" if lying
    AdjacentEvil,      // Byte    : tells how many evil are adjacent
    RegistersEvil,     // Splicer : registers as evil to scans (but isn't)
    DisguiseLiar,      // Junk    : disguises as others and lies, but never evil
    AlwaysLieDisguise, // Daemon  : always lies, may disguise (double-up)
    CorruptCitizen,    // Worm    : always lies, makes one citizen lie
    CoverDaemon,       // Phish   : always lies, covers for Daemon
}
