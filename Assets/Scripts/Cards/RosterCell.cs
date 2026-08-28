using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// A single portrait cell in the RosterGrid. Shows a character's portrait
/// and, on hover, displays a tooltip below with the character's name + ability.
/// </summary>
public class RosterCell : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Image portraitImage;

    /// <summary>The character this cell represents.</summary>
    public CharacterData Character { get; private set; }

    /// <summary>Offsets the tooltip below the cell.</summary>
    [SerializeField] private Vector2 tooltipOffset = new Vector2(0f, -70f);

    public void Setup(CharacterData character)
    {
        Character = character;
        if (portraitImage != null)
            portraitImage.sprite = character != null ? character.portrait : null;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (CardTooltip.Instance == null || Character == null)
            return;

        string message = Character.trueName + " — " + AbilityInfo.GetDescription(Character.ability);
        CardTooltip.Instance.Show(message, GetScreenPosition(), tooltipOffset);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (CardTooltip.Instance != null)
            CardTooltip.Instance.Hide();
    }

    private void OnDestroy()
    {
        // In case the cell is removed while hovered (e.g. round reset), hide the tooltip.
        if (CardTooltip.Instance != null)
            CardTooltip.Instance.Hide();
    }

    private Vector3 GetScreenPosition()
    {
        RectTransform rect = transform as RectTransform;
        return rect != null ? rect.position : transform.position;
    }
}
