/// <summary>
/// Human-readable descriptions for each ability, used by the hover tooltip.
/// </summary>
public static class AbilityInfo
{
    public static string GetDescription(AbilityType ability)
    {
        switch (ability)
        {
            case AbilityType.TargetDistance:    return "Tells you how close the next target is.";
            case AbilityType.EvilSide:          return "Tells you which side is more evil.";
            case AbilityType.KillImmunity:      return "Can't be killed.";
            case AbilityType.DetectLying:       return "Click, then click another card to check if they're lying.";
            case AbilityType.SelfStatus:        return "Reveals their own status.";
            case AbilityType.AdjacentEvil:      return "Tells you how many evil cards are adjacent.";
            case AbilityType.RegistersEvil:     return "Registers as evil to scans.";
            case AbilityType.DisguiseLiar:      return "Disguises as others and lies, but is never evil.";
            case AbilityType.AlwaysLieDisguise: return "Always lies and may disguise as a good character.";
            case AbilityType.CorruptCitizen:    return "Always lies and makes another citizen lie.";
            case AbilityType.CoverDaemon:       return "Evil, disguises as a citizen and always lies.";
            default:                            return "No special ability.";
        }
    }
}
