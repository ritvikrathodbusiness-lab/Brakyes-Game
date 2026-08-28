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

    // Tracks which level is being played (1-4) so early levels can restrict grey characters.
    private int _currentLevel = 1;

    /// <summary>Read-only list of the currently spawned cards, ordered around the circle.</summary>
    public IReadOnlyList<CardView> SpawnedCards => _spawnedCards;

    /// <summary>
    /// Configures the card count + corrupted count for a round and spawns the circle.
    /// Used by RoundManager so progression controls these values.
    /// </summary>
    public void StartRound(int count, int corrupted, int level)
    {
        cardCount = Mathf.Clamp(count, 5, 8);
        corruptedCount = Mathf.Clamp(corrupted, 0, 3);
        _currentLevel = level;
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

        // Fill the circle: corrupted first, then distinct honest characters.
        List<CharacterData> picks = new List<CharacterData>();
        picks.AddRange(corrupted.GetRange(0, corruptedToUse));

        int honestNeeded = cards.Count - corruptedToUse;

        if (_currentLevel <= 2)
        {
            // Levels 1-2: exactly one grey (Splicer) and no Junk. The rest are citizens.
            CharacterData splicer = greys.Find(g => g != null && g.ability == AbilityType.RegistersEvil);
            List<CharacterData> citizensPool = new List<CharacterData>(citizens);
            Shuffle(citizensPool);

            if (splicer != null && honestNeeded > 0)
                picks.Add(splicer); // force Splicer into the round

            int citizenSlots = honestNeeded - (splicer != null ? 1 : 0);
            for (int i = 0; i < citizenSlots && i < citizensPool.Count; i++)
                picks.Add(citizensPool[i]);
        }
        else
        {
            // Levels 3+: citizens and greys mixed together as before.
            List<CharacterData> honestPool = new List<CharacterData>();
            honestPool.AddRange(citizens);
            honestPool.AddRange(greys);
            Shuffle(honestPool);

            for (int i = 0; i < honestNeeded && i < honestPool.Count; i++)
                picks.Add(honestPool[i]);
        }

        // Randomize which seat gets which identity.
        Shuffle(picks);

        // Disguise pool: any citizen or grey character from the full roster, not just the seated ones.
        // Junk (DisguiseLiar) is excluded so evil cards never pretend to be Junk.
        List<CharacterData> disguiseCharacters = new List<CharacterData>();
        disguiseCharacters.AddRange(citizens);          // all citizens
        foreach (CharacterData grey in greys)           // all greys except Junk
            if (grey.ability != AbilityType.DisguiseLiar)
                disguiseCharacters.Add(grey);

        // If a real Splicer is seated this round, keep it out of the disguise pool so
        // there are never two Splicers in play (a real one plus a corrupted disguised as one).
        CharacterData seatedSplicer = picks.Find(p => p != null && p.ability == AbilityType.RegistersEvil);
        if (seatedSplicer != null)
            disguiseCharacters.Remove(seatedSplicer);

        Shuffle(disguiseCharacters);

        int disguiseIndex = 0;
        for (int i = 0; i < cards.Count && i < picks.Count; i++)
        {
            CharacterData character = picks[i];
            string displayName = character.trueName;
            CharacterData disguise = null;

            // Corrupted cards and Junk take an honest card's identity and hide their own.
            bool disguised = character.status == CardStatus.Corrupted || character.ability == AbilityType.DisguiseLiar;
            if (disguised && disguiseCharacters.Count > 0)
            {
                disguise = disguiseCharacters[disguiseIndex++ % disguiseCharacters.Count];
                displayName = disguise.trueName;
            }

            // Lying defaults: corrupted + Junk always lie; everyone else is honest (Worm may flip one later).
            bool isLying = disguised;

            cards[i].SetState(new CardState
            {
                character = character,
                displayName = displayName,
                disguise = disguise,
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