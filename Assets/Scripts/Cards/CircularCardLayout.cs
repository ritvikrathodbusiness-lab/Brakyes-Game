using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// CircularCardLayout spawns card instances in a circle around layoutRoot's center
/// and assigns each spawned card a number via its CardView.
/// Attach this to a manager GameObject.
/// </summary>
public class CircularCardLayout : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject cardPrefab;   // The Card prefab (its root must have a CardView + RectTransform)
    [SerializeField] private RectTransform layoutRoot; // UI element whose anchored origin is the circle's center

    [Header("Circle Settings")]
    [Range(5, 8)] [SerializeField] private int cardCount = 5; // Number of cards around the circle (allowed range: 5..8)
    [SerializeField] private float radius = 320f;             // Distance from the circle's center to each card
    [SerializeField] private float startAngleDeg = 90f;       // 90 = straight up
    [SerializeField] private bool clockwise = true;           // Direction the cards are laid out around the circle

    [Header("Numbering")]
    [SerializeField] private bool topGetsHighestNumber = true; // Top card gets the highest number; the rest run clockwise

    private readonly List<CardView> _spawnedCards = new List<CardView>();

    /// <summary>Read-only list of the currently spawned cards, ordered around the circle.</summary>
    public IReadOnlyList<CardView> SpawnedCards => _spawnedCards;

    private void Start()
    {
        SpawnCircle(cardCount);
    }

    /// <summary>
    /// Spawns <paramref name="count"/> cards evenly spaced around <see cref="layoutRoot"/>'s center.
    /// The count is clamped to the allowed 5..8 range.
    /// </summary>
    public void SpawnCircle(int count)
    {
        // Keep the count inside the allowed range.
        count = Mathf.Clamp(count, 5, 8);

        // Remove any cards left over from a previous spawn.
        ClearChildren();
        _spawnedCards.Clear();

        // Evenly spaced angle between consecutive cards.
        float step = 360f / count;
        float startRad = startAngleDeg * Mathf.Deg2Rad;
        float stepRad = step * Mathf.Deg2Rad;

        for (int i = 0; i < count; i++)
        {
            // Clockwise means decreasing angle; counterclockwise means increasing angle.
            float direction = clockwise ? -1f : 1f;
            float angle = startRad + direction * i * stepRad;

            // Convert the angle to a UI position around the circle's center.
            Vector2 pos = new Vector2(
                Mathf.Cos(angle) * radius,
                Mathf.Sin(angle) * radius
            );

            // Spawn the card as a child of the layout root so it lives in the same UI space.
            GameObject spawned = Instantiate(cardPrefab, layoutRoot);
            RectTransform rect = spawned.GetComponent<RectTransform>();
            if (rect != null)
                rect.anchoredPosition = pos;

            // Assign the card's number.
            CardView cardView = spawned.GetComponent<CardView>();
            if (cardView != null)
            {
                int number;
                if (topGetsHighestNumber)
                {
                    // Slot 0 (the top card) gets the highest number; the rest run 1..count-1 clockwise.
                    number = (i == 0) ? count : i;
                }
                else
                {
                    // Just number the slots 1..count in order.
                    number = i + 1;
                }

                cardView.SetIndex(number);
                _spawnedCards.Add(cardView);
            }
        }
    }

    /// <summary>Re-triggers SpawnCircle from the Inspector using the current cardCount, without entering Play mode.</summary>
    [ContextMenu("Respawn With Current Count")]
    private void RespawnWithCurrentCount()
    {
        SpawnCircle(cardCount);
    }

    /// <summary>Destroys all existing children of the layout root.</summary>
    private void ClearChildren()
    {
        if (layoutRoot == null)
            return;

        for (int i = layoutRoot.childCount - 1; i >= 0; i--)
        {
            Transform child = layoutRoot.GetChild(i);
            // Destroy() only works during Play mode; use DestroyImmediate for the editor context menu flow.
            if (Application.isPlaying)
                Destroy(child.gameObject);
            else
                DestroyImmediate(child.gameObject);
        }
    }
}