using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// CardView is attached to the root of a Card prefab (a RectTransform).
/// It holds the card's placeholder art (a UI Image) and an index label (TMP_Text),
/// and exposes an immutable CardIndex so other code can ask "what number is this card?"
/// </summary>
public class CardView : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Image cardImage; // The card's placeholder art (swap the sprite later for real art)
    [SerializeField] private TMP_Text indexLabel; // Shows the card's number, e.g. "# 3"

    /// <summary>Read-only index assigned to this card.</summary>
    public int CardIndex { get; private set; }

    /// <summary>Stores the given index and updates the displayed label.</summary>
    public void SetIndex(int index)
    {
        CardIndex = index;
        if (indexLabel != null)
            indexLabel.text = "# " + index;
    }

    /// <summary>Sets the card's art sprite. Used later when real card art is added.</summary>
    public void SetSprite(Sprite sprite)
    {
        if (cardImage != null)
            cardImage.sprite = sprite;
    }
}