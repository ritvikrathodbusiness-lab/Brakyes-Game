using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Static identity for a card: the character's true name, their role (status),
/// whether they tell the truth, and their dialogue lines.
/// Create one asset per character via Assets > Create > Card > Character.
/// </summary>
[CreateAssetMenu(fileName = "Character", menuName = "Card/Character")]
public class CharacterData : ScriptableObject
{
    [Tooltip("The character's true name.")]
    public string trueName;

    [Tooltip("The character's role: Citizen, Grey, or Corrupted.")]
    public CardStatus status = CardStatus.Citizen;

    [Tooltip("The unique ability this character uses.")]
    public AbilityType ability = AbilityType.None;

    [Tooltip("The portrait sprite shown on this character's card.")]
    public Sprite portrait;

    [Tooltip("Whether this character tells the truth. Corrupted characters typically lie.")]
    public bool isHonest = true;

    [Tooltip("Lines spoken when the character is honest (correct info).")]
    public List<DialogueLine> honestLines = new List<DialogueLine>();

    [Tooltip("Lines spoken when the character is lying (wrong info).")]
    public List<DialogueLine> lyingLines = new List<DialogueLine>();
}
