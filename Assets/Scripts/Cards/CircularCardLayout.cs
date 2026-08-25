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

    [Header("Characters")]
    [SerializeField] private CardRoster roster;                    // The preselected list of all characters in the game
    [SerializeField, Range(0, 3)] private int corruptedCount = 1; // How many corrupted cards are in play this round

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

        // Deal out character identities after all cards exist.
        AssignCharacters(_spawnedCards);
    }

    /// <summary>
    /// Picks distinct characters from the roster and assigns them to the spawned cards.
    /// Corrupted cards disguise as a random honest (citizen/grey) name, so that name can appear twice.
    /// </summary>
    private void AssignCharacters(List<CardView> cards)
    {
        if (roster == null || roster.characters == null || roster.characters.Count == 0 || cards.Count == 0)
            return;

        // Split the roster by true status.
        List<CharacterData> citizens = new List<CharacterData>();
        List<CharacterData> greys = new List<CharacterData>();
        List<CharacterData> corrupted = new List<CharacterData>();
        foreach (CharacterData character in roster.characters)
        {
            if (character == null)
                continue;
            switch (character.status)
            {
                case CardStatus.Citizen: citizens.Add(character); break;
                case CardStatus.Grey: greys.Add(character); break;
                case CardStatus.Corrupted: corrupted.Add(character); break;
            }
        }

        // Number of corrupted cards can't exceed the pool or the card count.
        int corruptedToUse = Mathf.Min(corruptedCount, Mathf.Min(corrupted.Count, cards.Count));

        // Shuffled pool of honest characters (citizens first, then greys).
        List<CharacterData> honestPool = new List<CharacterData>();
        honestPool.AddRange(citizens);
        honestPool.AddRange(greys);
        Shuffle(honestPool);

        // Fill the circle: corrupted first, then distinct honest characters.
        List<CharacterData> picks = new List<CharacterData>();
        picks.AddRange(corrupted.GetRange(0, corruptedToUse));
        for (int i = 0; i < cards.Count - corruptedToUse && i < honestPool.Count; i++)
            picks.Add(honestPool[i]);

        // Randomize which seat gets which identity.
        Shuffle(picks);

        // Names that non-disguised cards show; corrupted cards and Junk disguise as one of these.
        List<string> disguiseNames = new List<string>();
        foreach (CharacterData pick in picks)
            if (pick.status != CardStatus.Corrupted && pick.ability != AbilityType.DisguiseLiar)
                disguiseNames.Add(pick.trueName);
        Shuffle(disguiseNames);

        int disguiseIndex = 0;
        for (int i = 0; i < cards.Count && i < picks.Count; i++)
        {
            CharacterData character = picks[i];
            string displayName = character.trueName;

            // Corrupted cards and Junk take an honest card's name and hide their own.
            bool disguised = character.status == CardStatus.Corrupted || character.ability == AbilityType.DisguiseLiar;
            if (disguised && disguiseNames.Count > 0)
                displayName = disguiseNames[disguiseIndex++ % disguiseNames.Count];

            // Lying defaults: corrupted + Junk always lie; everyone else is honest (Worm may flip one later).
            bool isLying = character.status == CardStatus.Corrupted || character.ability == AbilityType.DisguiseLiar;

            cards[i].SetState(new CardState
            {
                character = character,
                displayName = displayName,
                isLying = isLying,
                isAlive = true,
            });
        }

        // Worm's passive effect: make one seated citizen lie.
        ApplyWormCorruption(cards);

        // Give the game controller the fresh board so abilities can resolve.
        if (Application.isPlaying)
            GameController.Instance.RegisterLayoutCards(_spawnedCards);
    }

    /// <summary>
    /// Worm (CorruptCitizen) makes one random seated citizen lie,
    /// even though that citizen would otherwise tell the truth.
    /// </summary>
    private void ApplyWormCorruption(List<CardView> cards)
    {
        CardView worm = null;
        foreach (CardView card in cards)
        {
            if (card.Character != null && card.Character.ability == AbilityType.CorruptCitizen)
            {
                worm = card;
                break;
            }
        }

        if (worm == null)
            return;

        // Pick a seated citizen who isn't already lying.
        List<CardView> candidates = new List<CardView>();
        foreach (CardView card in cards)
        {
            if (card == worm || card.State == null || card.State.isLying)
                continue;
            if (card.Character != null && card.Character.status == CardStatus.Citizen)
                candidates.Add(card);
        }

        if (candidates.Count == 0)
            return;

        CardView victim = candidates[Random.Range(0, candidates.Count)];
        victim.State.isLying = true;
    }

    /// <summary>Fisher-Yates shuffle, in place.</summary>
    private static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            T temp = list[i];
            list[i] = list[j];
            list[j] = temp;
        }
    }

    /// <summary>Starts a fresh round with the current cardCount (used by the "Next" button).</summary>
    public void Respawn()
    {
        SpawnCircle(cardCount);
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