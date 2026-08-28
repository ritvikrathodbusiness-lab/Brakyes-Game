using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A small popup shown next to a hovered card that describes the card's ability.
/// Attach this to a tooltip panel (Image + TMP_Text child) under your Canvas.
/// </summary>
public class CardTooltip : MonoBehaviour
{
    /// <summary>Singleton reference. Null if no tooltip is present in the scene.</summary>
    public static CardTooltip Instance { get; private set; }

    [Header("References")]
    [SerializeField] private RectTransform panel; // The tooltip background
    [SerializeField] private TMP_Text text;       // The tooltip text

    [Header("Settings")]
    [SerializeField] private Vector2 offset = new Vector2(90f, 0f); // Position offset next to the card

    private void Awake()
    {
        Instance = this;

        // The tooltip must never intercept pointer events, or it steals the hover
        // from the card (causing enter/exit flicker). Disable raycastTarget on everything.
        if (panel != null)
        {
            Image panelImage = panel.GetComponent<Image>();
            if (panelImage != null)
                panelImage.raycastTarget = false;
            panel.gameObject.SetActive(false);
        }
        if (text != null)
            text.raycastTarget = false;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    /// <summary>Shows the tooltip at the given screen position (offset to the side).</summary>
    public void Show(string message, Vector3 screenPosition)
    {
        Show(message, screenPosition, offset);
    }

    /// <summary>Shows the tooltip at the given screen position with a custom offset (e.g. below a grid cell).</summary>
    public void Show(string message, Vector3 screenPosition, Vector2 customOffset)
    {
        if (panel == null || text == null)
            return;

        text.text = message;

        // Determine the camera that renders the tooltip's canvas (null for Overlay).
        Canvas canvas = panel.GetComponentInParent<Canvas>();
        Camera cam = (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            ? canvas.worldCamera
            : null;

        // The passed-in position is world-space. Convert it to screen pixels so the
        // pixel-based offset behaves the same in Overlay and Screen Space - Camera modes.
        Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(cam, screenPosition) + customOffset;

        // Place the panel back onto the canvas at that screen point.
        RectTransformUtility.ScreenPointToWorldPointInRectangle(panel, screenPoint, cam, out Vector3 worldPoint);
        panel.position = worldPoint;
        panel.gameObject.SetActive(true);
    }

    /// <summary>Hides the tooltip.</summary>
    public void Hide()
    {
        if (panel != null)
            panel.gameObject.SetActive(false);
    }
}
