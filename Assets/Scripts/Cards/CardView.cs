using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// CardView is attached to the root of a Card prefab (a RectTransform).
/// It holds the card's placeholder art (a UI Image), index/name/dialogue labels,
/// the live CardState, and forwards clicks to the interaction controller.
/// </summary>
public class CardView : MonoBehaviour, IPointerClickHandler
{
    [Header("References")]
    [SerializeField] private Image cardImage; // The card's placeholder art (swap the sprite later for real art)
    [SerializeField] private TMP_Text indexLabel; // Shows the card's number, e.g. "# 3"
    [SerializeField] private TMP_Text nameLabel;  // Shows the card's displayed name
    [SerializeField] private TMP_Text dialogueLabel; // Shows the card's spoken dialogue/ability info

    /// <summary>Read-only index assigned to this card.</summary>
    public int CardIndex { get; private set; }

    /// <summary>Live, per-round state for this card (identity, displayed name, lying, alive).</summary>
    public CardState State { get; private set; }

    /// <summary>The character identity behind this card (null until assigned).</summary>
    public CharacterData Character => State != null ? State.character : null;

    /// <summary>The name shown on the card. May be a stolen name if this card is corrupted/disguised.</summary>
    public string DisplayName => State != null ? State.displayName : "";

    /// <summary>The card's true status (Citizen / Grey / Corrupted).</summary>
    public CardStatus Status => Character != null ? Character.status : CardStatus.Citizen;

    /// <summary>True if this card is on the evil team (only Corrupted characters are evil).</summary>
    public bool IsEvil => State != null && State.IsEvil;

    /// <summary>True if this card is currently lying (Corrupted, Junk, or flipped by Worm).</summary>
    public bool IsLying => State != null && State.isLying;

    /// <summary>True if this card has been killed this round.</summary>
    public bool IsDead => State != null && !State.isAlive;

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

    /// <summary>Assigns the card's live runtime state and updates the name label.</summary>
    public void SetState(CardState state)
    {
        State = state;
        if (nameLabel != null)
            nameLabel.text = state != null ? state.displayName : "";
    }

    /// <summary>Writes a line into this card's dialogue box.</summary>
    public void Speak(string message)
    {
        if (dialogueLabel != null)
            dialogueLabel.text = message;
    }

    /// <summary>Clears this card's dialogue box.</summary>
    public void ClearDialogue()
    {
        if (dialogueLabel != null)
            dialogueLabel.text = "";
    }

    /// <summary>Marks the card as dead and tints it grey.</summary>
    public void MarkDead()
    {
        if (cardImage != null)
            cardImage.color = new Color(0.45f, 0.45f, 0.45f, 1f);
    }

    /// <summary>Forwards clicks to the interaction controller (info reveal / Echo targeting).</summary>
    public void OnPointerClick(PointerEventData eventData)
    {
        if (CardInteractionController.Instance != null)
            CardInteractionController.Instance.HandleCardClick(this);
    }
}