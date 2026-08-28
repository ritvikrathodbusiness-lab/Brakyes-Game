using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// CardView is attached to the root of a Card prefab (a RectTransform).
/// It holds the card's placeholder art (a UI Image), index/name/dialogue labels,
/// the live CardState, and forwards clicks to the interaction controller.
/// </summary>
public class CardView : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    [Header("References")]
    [SerializeField] private Image cardImage; // The card's placeholder art (swap the sprite later for real art)
    [SerializeField] private Image portraitImage; // Displays the character's portrait sprite
    [SerializeField] private TMP_Text indexLabel; // Shows the card's number, e.g. "# 3"
    [SerializeField] private TMP_Text nameLabel;  // Shows the card's displayed name
    [SerializeField] private TMP_Text dialogueLabel; // Shows the card's spoken dialogue/ability info
    [SerializeField] private RectTransform dialogueBubble; // The dialogue box (Image container) shown when speaking

    [Header("Dialogue Bubble")]
    [SerializeField] private float dialogueOffset = 120f; // Distance from the card's center to the dialogue bubble

    [Header("Opacity Pulse")]
    [SerializeField] private bool pulseEnabled = true;                 // Toggle the opacity pulsing on/off
    [SerializeField, Range(0f, 1f)] private float pulseStrength = 0.15f; // How deep the opacity dips (0 = none, 1 = fully transparent at the bottom)
    [SerializeField] private float pulseDuration = 2f;                 // Seconds for one full pulse cycle
    [SerializeField] private float pulseOffset = 0.5f;                 // Seconds the portrait pulse is shifted relative to the card image
    [SerializeField] private bool randomizePulsePhase = true;          // Give each card its own pulse phase at Awake so they desync
    [SerializeField, Range(0f, 1f)] private float pulsePhase = 0f;     // Fraction of a cycle to shift this card's pulse (used when randomization is off)

    [Header("Hover")]
    [SerializeField] private float hoverScale = 1.2f;            // Multiplier applied to the card's normal scale while hovered
    [SerializeField] private Color hoverColor = Color.blue;      // Tint applied to the card image while hovered
    [SerializeField] private float hoverDuration = 0.15f;        // Seconds to reach/leave the hovered state

    /// <summary>Read-only index assigned to this card.</summary>
    public int CardIndex { get; private set; }

    /// <summary>Live, per-round state for this card (identity, displayed name, lying, alive).</summary>
    public CardState State { get; private set; }

    /// <summary>The character identity behind this card (null until assigned).</summary>
    public CharacterData Character => State != null ? State.character : null;

    /// <summary>The character this card is pretending to be (null when not disguised).</summary>
    public CharacterData Disguise => State != null ? State.disguise : null;

    /// <summary>
    /// The ability this card currently demonstrates: the disguise's ability when pretending to be someone,
    /// otherwise the true character's ability. Lying cards act like their disguise but give wrong info.
    /// </summary>
    public AbilityType EffectiveAbility =>
        Disguise != null ? Disguise.ability
        : (Character != null ? Character.ability : AbilityType.None);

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

    private float cardBaseAlpha = 1f;
    private float portraitBaseAlpha = 1f;

    private Vector3 baseScale = Vector3.one;
    private Color cardBaseColor = Color.white;
    private float hoverAmount;    // 0 = normal, 1 = fully hovered (smoothed)
    private bool hovered;         // True while the pointer is over the card

    private void Awake()
    {
        // Text labels shouldn't intercept pointer events, or they cause hover wobble
        // when the cursor crosses them (flickering enter/exit).
        if (indexLabel != null) indexLabel.raycastTarget = false;
        if (nameLabel != null) nameLabel.raycastTarget = false;
        if (dialogueLabel != null) dialogueLabel.raycastTarget = false;

        // Remember the starting alpha of each image so the pulse dips from that value.
        if (cardImage != null)
            cardBaseAlpha = cardImage.color.a;
        if (portraitImage != null)
            portraitBaseAlpha = portraitImage.color.a;

        // Remember the starting scale + card image color for the hover effect.
        baseScale = transform.localScale;
        if (cardImage != null)
            cardBaseColor = cardImage.color;

        // Randomize the pulse phase so cards don't all pulse in sync.
        if (randomizePulsePhase)
            pulsePhase = Random.value;

        // The dialogue bubble appears dynamically when the card speaks.
        if (dialogueBubble != null)
            dialogueBubble.gameObject.SetActive(false);
    }

    /// <summary>
    /// Smoothly animates the hover scale + card-image tint, and drives the opacity pulse.
    /// The card image color is tinted toward the hover color, while its alpha still pulses.
    /// </summary>
    private void Update()
    {
        // Smoothly ease the hover amount toward the hovered state.
        float target = hovered ? 1f : 0f;
        float speed = hoverDuration > 0f ? 1f / hoverDuration : float.MaxValue;
        hoverAmount = Mathf.MoveTowards(hoverAmount, target, speed * Time.deltaTime);

        // Scale the card between its normal size and the hover size.
        transform.localScale = Vector3.Lerp(baseScale, baseScale * hoverScale, hoverAmount);

        // Compute pulse alphas (only when pulsing is enabled).
        float cardAlpha = cardBaseAlpha;
        float portraitAlpha = portraitBaseAlpha;
        if (pulseEnabled)
        {
            // Avoid dividing by zero if duration is left at 0.
            float duration = Mathf.Max(pulseDuration, 0.0001f);

            // Phase offset in radians (fraction of a cycle). Each card has its own value,
            // so cards pulse at different times instead of in sync.
            float phaseRad = pulsePhase * Mathf.PI * 2f;

            // Sine wave in 0..1 (top of the pulse down to the bottom of the dip and back).
            float cardWave = 0.5f + 0.5f * Mathf.Sin((Time.time / duration) * Mathf.PI * 2f + phaseRad);
            float portraitWave = 0.5f + 0.5f * Mathf.Sin(((Time.time + pulseOffset) / duration) * Mathf.PI * 2f + phaseRad);

            cardAlpha = cardBaseAlpha - pulseStrength * cardWave;
            portraitAlpha = portraitBaseAlpha - pulseStrength * portraitWave;
        }

        // Portrait: only pulses opacity (no hover tint).
        SetImageAlpha(portraitImage, portraitAlpha);

        // Card image: tint toward the hover color, then apply the pulse alpha.
        if (cardImage != null)
        {
            Color c = Color.Lerp(cardBaseColor, hoverColor, hoverAmount);
            c.a = Mathf.Clamp01(cardAlpha);
            cardImage.color = c;
        }
    }

    /// <summary>Sets only the alpha channel of the given image, clamping it to a valid range.</summary>
    private void SetImageAlpha(Image image, float alpha)
    {
        if (image == null)
            return;

        Color c = image.color;
        c.a = Mathf.Clamp01(alpha);
        image.color = c;
    }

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

    /// <summary>Assigns the card's live runtime state and updates the name label + portrait.</summary>
    public void SetState(CardState state)
    {
        State = state;
        if (nameLabel != null)
            nameLabel.text = state != null ? state.displayName : "";

        // Show the portrait of who this card is pretending to be (disguise), else the true character.
        CharacterData shown = state != null && state.disguise != null ? state.disguise : state != null ? state.character : null;
        if (shown != null && shown.portrait != null && portraitImage != null)
            portraitImage.sprite = shown.portrait;
    }

    /// <summary>Reveals the card's true identity: real name + real portrait (called when the card is killed or the round ends).</summary>
    public void RevealIdentity()
    {
        if (Character == null)
            return;

        // Show the true identity: real name + real portrait.
        State.displayName = Character.trueName;
        if (nameLabel != null)
            nameLabel.text = Character.trueName;
        if (Character.portrait != null && portraitImage != null)
            portraitImage.sprite = Character.portrait;
    }

    /// <summary>Writes a line into this card's dialogue box and shows the bubble next to the card.</summary>
    public void Speak(string message)
    {
        if (dialogueLabel != null)
            dialogueLabel.text = message;

        PositionDialogueBubble();
        if (dialogueBubble != null)
            dialogueBubble.gameObject.SetActive(true);
    }

    /// <summary>Clears this card's dialogue box and hides the bubble.</summary>
    public void ClearDialogue()
    {
        if (dialogueLabel != null)
            dialogueLabel.text = "";
        if (dialogueBubble != null)
            dialogueBubble.gameObject.SetActive(false);
    }

    /// <summary>
    /// Places the dialogue bubble relative to the card based on where the card sits on the circle.
    /// Only the top card (straight up) and the bottom card (straight down) open vertically:
    /// top opens downward, bottom opens upward. Every other card (left, right, and all diagonals)
    /// opens horizontally on the X axis only.
    /// </summary>
    private void PositionDialogueBubble()
    {
        if (dialogueBubble == null)
            return;

        // The card's anchored position (relative to the circle center) tells us which side it's on.
        RectTransform rect = transform as RectTransform;
        Vector2 dir = rect != null ? rect.anchoredPosition : Vector2.zero;

        // Angle of the card around the circle (0 = right, 90 = up, -90 = down).
        // We compare against the vertical axis instead of |x| vs |y|, because diagonal cards
        // (e.g. top-left at 135°) have |x| == |y| and floating-point rounding made them flip
        // between horizontal and vertical. Now only near-straight up/down cards are vertical.
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        // Cards within 30° of straight up or straight down count as top/bottom.
        // Diagonals (45° away for 8 cards, 60° for 6) are clearly outside this range.
        const float verticalThreshold = 30f;
        bool isTopOrBottom =
            Mathf.Abs(Mathf.DeltaAngle(angle, 90f)) <= verticalThreshold ||
            Mathf.Abs(Mathf.DeltaAngle(angle, -90f)) <= verticalThreshold;

        Vector2 bubbleDir;
        if (isTopOrBottom)
        {
            // Vertical: open toward the center (top opens below, bottom opens above).
            bubbleDir = new Vector2(0f, -Mathf.Sign(dir.y));
        }
        else
        {
            // Horizontal: open toward the outer side (left -> left, right -> right).
            bubbleDir = new Vector2(Mathf.Sign(dir.x), 0f);
        }

        dialogueBubble.anchoredPosition = bubbleDir * dialogueOffset;
    }

    /// <summary>Marks the card as dead and tints it grey.</summary>
    public void MarkDead()
    {
        // Also update the hover base color so the death tint persists (Update() recolor uses it).
        cardBaseColor = new Color(0.45f, 0.45f, 0.45f, 1f);
        if (cardImage != null)
            cardImage.color = cardBaseColor;
    }

    /// <summary>Forwards clicks to the interaction controller (info reveal / Echo targeting).</summary>
    public void OnPointerClick(PointerEventData eventData)
    {
        // Hide the ability tooltip when the card is clicked. It stays hidden until
        // the pointer leaves the card and re-enters it (OnPointerEnter re-shows it).
        if (CardTooltip.Instance != null)
            CardTooltip.Instance.Hide();

        if (CardInteractionController.Instance != null)
            CardInteractionController.Instance.HandleCardClick(this);
    }

    /// <summary>Shows the ability tooltip while the pointer is over the card (dead cards included).</summary>
    public void OnPointerEnter(PointerEventData eventData)
    {
        hovered = true;
        if (CardTooltip.Instance != null)
            CardTooltip.Instance.Show(BuildTooltipText(), GetScreenPosition());
    }

    /// <summary>Hides the tooltip when the pointer leaves the card.</summary>
    public void OnPointerExit(PointerEventData eventData)
    {
        hovered = false;
        if (CardTooltip.Instance != null)
            CardTooltip.Instance.Hide();
    }

    private void OnDestroy()
    {
        // In case the card is removed while hovered (e.g. respawn), hide the tooltip.
        if (CardTooltip.Instance != null)
            CardTooltip.Instance.Hide();
    }

    /// <summary>
    /// Builds the tooltip line. Uses the displayed name and the effective ability
    /// (the disguise's ability when disguised), so disguised characters show the tooltip
    /// for who they are pretending to be.
    /// </summary>
    private string BuildTooltipText()
    {
        string name = string.IsNullOrEmpty(DisplayName)
            ? (Character != null ? Character.trueName : "Unknown")
            : DisplayName;
        return name + " — " + AbilityInfo.GetDescription(EffectiveAbility);
    }

    /// <summary>The card's screen position (RectTransform position works for Screen Space - Overlay).</summary>
    private Vector3 GetScreenPosition()
    {
        RectTransform rect = transform as RectTransform;
        return rect != null ? rect.position : transform.position;
    }
}