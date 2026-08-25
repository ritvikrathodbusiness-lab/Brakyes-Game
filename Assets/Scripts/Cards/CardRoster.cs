using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A reusable list of all characters in the game (the "preselected list").
/// Create via Assets > Create > Card > Roster.
/// </summary>
[CreateAssetMenu(fileName = "CardRoster", menuName = "Card/Roster")]
public class CardRoster : ScriptableObject
{
    [Tooltip("All characters available to the game.")]
    public List<CharacterData> characters = new List<CharacterData>();
}
