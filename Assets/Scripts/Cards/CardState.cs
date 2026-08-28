using System;

/// <summary>
/// Live, per-round state for a single card.
/// Holds the character identity, the displayed (possibly stolen) name, and runtime flags.
/// </summary>
[Serializable]
public class CardState
{
    public CharacterData character;
    public string displayName;
    public CharacterData disguise; // Who this card is pretending to be (null when not disguised)
    public bool isLying;
    public bool isAlive = true;
    public bool abilityUsed; // true after a once-per-round action ability (e.g. Echo) is used

    /// <summary>True if this card is on the evil team (only Corrupted characters are evil).</summary>
    public bool IsEvil => character != null && character.status == CardStatus.Corrupted;
}
