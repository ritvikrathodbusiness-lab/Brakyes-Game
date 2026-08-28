using TMPro;
using UnityEngine;

/// <summary>
/// Drives the round progression for the game.
/// Round 1-3: 5 cards, 1 corrupted | 4-6: 6 cards, 1 corrupted
/// 7-9: 7 cards, 2 corrupted | 10-12: 8 cards, 2 corrupted
/// Attach this to a GameObject in the Level scene and assign the layout + status text.
/// </summary>
public class RoundManager : MonoBehaviour
{
    public static RoundManager Instance { get; private set; }

    [Header("References")]
    [SerializeField] private CircularCardLayout layout; // The card circle manager
    [SerializeField] private TMP_Text statusText;       // Top-left text showing Level / Round / Corrupted Cards

    /// <summary>Current round, 1-based. Advances on a correct kill.</summary>
    public int CurrentRound { get; private set; } = 1;

    /// <summary>Which level group this round belongs to (1-4).</summary>
    public int Level => (CurrentRound - 1) / 3 + 1;

    /// <summary>Round number within the current level (1-3).</summary>
    public int RoundInLevel => (CurrentRound - 1) % 3 + 1;

    /// <summary>Total cards for this round.</summary>
    public int CardCount => 4 + Level;

    /// <summary>How many corrupted cards are in play this round.</summary>
    public int CorruptedCount => Level <= 2 ? 1 : 2;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Start()
    {
        StartRound(CurrentRound);
    }

    /// <summary>Sets up and spawns the given round, then refreshes the status text.</summary>
    public void StartRound(int round)
    {
        CurrentRound = round;

        if (layout != null)
            layout.StartRound(CardCount, CorruptedCount, Level);

        UpdateStatusText();
    }

    /// <summary>Advances to the next round. After round 12, just logs the win for now.</summary>
    public void AdvanceRound()
    {
        if (CurrentRound >= 12)
        {
            Debug.Log("You beat the game!");
            return;
        }

        StartRound(CurrentRound + 1);
    }

    private void UpdateStatusText()
    {
        if (statusText == null)
            return;

        statusText.text = "Level: " + Level +
                          "\nRound: " + RoundInLevel +
                          "\nCorrupted Cards: " + CorruptedCount;
    }
}
