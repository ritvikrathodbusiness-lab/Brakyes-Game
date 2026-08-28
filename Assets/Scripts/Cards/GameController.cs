using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// The single authority for the board and all ability resolution.
/// Holds the ordered seated cards and answers every ability query.
/// Truth/lie rule: compute the true answer, then flip/distort it if the card is lying.
/// </summary>
public class GameController : MonoBehaviour
{
    private static GameController _instance;

    /// <summary>Singleton. Auto-creates itself if none exists in the scene.</summary>
    public static GameController Instance
    {
        get
        {
            if (_instance == null)
            {
                GameObject go = new GameObject("GameController");
                _instance = go.AddComponent<GameController>();
            }
            return _instance;
        }
    }

    private readonly List<CardView> _cards = new List<CardView>();

    /// <summary>All seated cards, in circle order (index 0 = top card).</summary>
    public IReadOnlyList<CardView> Cards => _cards;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(this);
            return;
        }
        _instance = this;
    }

    private void OnDestroy()
    {
        if (_instance == this)
            _instance = null;
    }

    /// <summary>Raised when the board is (re)built — e.g. spawn or respawn — so UI can refresh.</summary>
    public event Action OnBoardChanged;

    /// <summary>Replaces the board with a freshly spawned layout.</summary>
    public void RegisterLayoutCards(List<CardView> cards)
    {
        _cards.Clear();
        if (cards != null)
            _cards.AddRange(cards);
        OnBoardChanged?.Invoke();
    }

    // ---------- Kill mode / win-lose flow ----------

    /// <summary>Kill mode active flag. While active, card clicks kill instead of revealing info.</summary>
    public bool KillModeActive { get; private set; }

    /// <summary>True once the round has ended (win or lose).</summary>
    public bool IsGameOver { get; private set; }

    /// <summary>Raised when the round ends. Argument is true if the player won.</summary>
    public event Action<bool> OnGameEnded;

    /// <summary>Turns kill mode on/off. Ignored once the game is over.</summary>
    public void SetKillMode(bool on)
    {
        if (IsGameOver)
            return;
        KillModeActive = on;
    }

    /// <summary>
    /// Attempts to kill the given card and resolves the win/lose state.
    /// Chrome (KillImmunity) can't be killed unless evil.
    /// </summary>
    public string KillCard(CardView card)
    {
        if (card == null || card.State == null || !card.State.isAlive || IsGameOver)
            return null;

        // Chrome is immune to killing (unless evil).
        if (card.Character != null && card.Character.ability == AbilityType.KillImmunity && !card.IsEvil)
        {
            Debug.Log("[GameController] " + card.DisplayName + " can't be killed!");
            return "immune";
        }

        // Kill the card.
        card.State.isAlive = false;
        card.MarkDead();
        card.RevealIdentity(); // Reveal the card's true identity (a disguise drops when the card dies)

        if (card.IsEvil)
        {
            if (AllCorruptedDead())
            {
                KillModeActive = false; // round over
                IsGameOver = true;
                RevealRoundEndIdentities(); // Reveal the true identity of all hidden cards (incl. Junk) on a win
                Debug.Log("[GameController] You Win! All corrupted are dead.");
                OnGameEnded?.Invoke(true);
                return "win";
            }

            // Stay in kill mode so the player can keep hunting the remaining corrupted.
            Debug.Log("[GameController] " + card.DisplayName + " was corrupted. " + LivingCorruptedCount() + " corrupted left.");
            return "killed-evil";
        }

        // Killed an innocent: lose immediately.
        KillModeActive = false; // round over
        IsGameOver = true;
        Debug.Log("[GameController] You Lose! " + card.DisplayName + " was innocent.");
        RevealRoundEndIdentities(); // Show the true identity of all hidden cards after a loss
        OnGameEnded?.Invoke(false);
        return "lose";
    }

    /// <summary>True when every corrupted card is dead (or none are alive).</summary>
    public bool AllCorruptedDead()
    {
        foreach (CardView card in _cards)
        {
            if (card.State != null && card.State.IsEvil && card.State.isAlive)
                return false;
        }
        return true;
    }

    /// <summary>Number of corrupted cards still alive.</summary>
    public int LivingCorruptedCount()
    {
        int count = 0;
        foreach (CardView card in _cards)
        {
            if (card.State != null && card.State.IsEvil && card.State.isAlive)
                count++;
        }
        return count;
    }

    /// <summary>
    /// Reveals the true identity (name + portrait) of every hidden card at round end:
    /// corrupted cards and Junk (DisguiseLiar).
    /// </summary>
    private void RevealRoundEndIdentities()
    {
        foreach (CardView card in _cards)
        {
            if (card == null || card.State == null)
                continue;

            bool hidden = card.State.IsEvil ||
                (card.Character != null && card.Character.ability == AbilityType.DisguiseLiar);
            if (hidden)
                card.RevealIdentity();
        }
    }

    /// <summary>Resets the round state (kill mode, game over). The board is rebuilt by Respawn().</summary>
    public void ResetGame()
    {
        KillModeActive = false;
        IsGameOver = false;
    }

    /// <summary>Resolves a self-targeted (click) ability and returns its message. Passive abilities return null.</summary>
    public string ResolveSpawnAbility(CardView card)
    {
        if (card == null || card.Character == null)
            return null;

        // Resolve the ability this card is demonstrating: a disguised card acts like its disguise (but lies).
        switch (card.EffectiveAbility)
        {
            case AbilityType.TargetDistance:    return ResolveTargetDistance(card);
            case AbilityType.EvilSide:          return ResolveEvilSide(card);
            case AbilityType.SelfStatus:        return ResolveSelfStatus(card);
            case AbilityType.AdjacentEvil:      return ResolveAdjacentEvil(card);
            case AbilityType.DisguiseLiar:      return ResolveLiar(card);
            case AbilityType.AlwaysLieDisguise: return ResolveLiar(card);
            case AbilityType.CorruptCitizen:    return ResolveLiar(card);
            case AbilityType.CoverDaemon:       return ResolveLiar(card);
            default: return null; // None, KillImmunity, RegistersEvil, DetectLying: passive or action-only
        }
    }

    /// <summary>Resolves a click-target ability (Echo) against the given target card.</summary>
    public string ResolveActionAbility(CardView source, CardView target)
    {
        if (source == null || source.Character == null || target == null || target.Character == null)
            return null;

        if (source.EffectiveAbility == AbilityType.DetectLying)
        {
            bool targetLies = target.IsLying;
            // If Echo is itself lying (e.g. corrupted by Worm), report the opposite of the truth.
            bool reportedLies = source.IsLying ? !targetLies : targetLies;
            return "#" + target.CardIndex + (reportedLies ? " is lying." : " is telling the truth.");
        }

        return null;
    }

    // ---------- Query helpers (used by abilities + future mechanics) ----------

    /// <summary>Number of evil cards directly adjacent (left/right) to the given card.</summary>
    public int CountEvilAdjacent(CardView card)
    {
        int idx = _cards.IndexOf(card);
        if (idx < 0 || _cards.Count < 2)
            return 0;

        int prev = (idx - 1 + _cards.Count) % _cards.Count;
        int next = (idx + 1) % _cards.Count;

        int count = 0;
        // Scans see Splicer (RegistersEvil) as evil, so use ScanForEvil instead of IsEvil.
        if (ScanForEvil(_cards[prev])) count++;
        if (ScanForEvil(_cards[next])) count++;
        return count;
    }

    /// <summary>"Left" / "Right" / "Neither" — which side (relative to the given card's seat) holds more evil.</summary>
    public string WhichSideIsMoreEvil(CardView card)
    {
        int idx = _cards.IndexOf(card);
        int count = _cards.Count;
        if (idx < 0 || count < 3)
            return "Neither";

        // Split the other seats into two equal sides around the card. With an even number of other
        // seats, the directly-opposite card is assigned to the right side so no card is skipped.
        int sideSize = (count - 1) / 2;
        int left = 0;
        int right = 0;
        for (int step = 1; step <= sideSize; step++)
        {
            // Scans see Splicer (RegistersEvil) as evil, so use ScanForEvil instead of IsEvil.
            if (ScanForEvil(_cards[(idx - step + count) % count])) left++;   // one direction around the circle
            if (ScanForEvil(_cards[(idx + step) % count])) right++;          // the other direction
        }

        // Even total: the directly-opposite card is neither left nor right — assign it to the right.
        if (count % 2 == 0)
        {
            int opposite = (idx + count / 2) % count;
            if (ScanForEvil(_cards[opposite])) right++;
        }

        if (left > right) return "Left";
        if (right > left) return "Right";
        return "Neither";
    }

    /// <summary>
    /// Distance (in seats) to the nearest evil card, measured the shorter way around the circle.
    /// An adjacent evil card is 1 away. Returns 0 when no evil card exists.
    /// </summary>
    public int DistanceToTarget(CardView card)
    {
        int idx = _cards.IndexOf(card);
        int count = _cards.Count;
        if (idx < 0 || count < 2)
            return 0;

        int best = int.MaxValue;
        for (int i = 0; i < count; i++)
        {
            // Scans see Splicer (RegistersEvil) as evil, so use ScanForEvil instead of IsEvil.
            if (i == idx || !ScanForEvil(_cards[i]))
                continue;

            int diff = Mathf.Abs(i - idx);
            int dist = Mathf.Min(diff, count - diff); // shorter path around the circle
            if (dist < best)
                best = dist;
        }
        return best == int.MaxValue ? 0 : best;
    }

    /// <summary>What a scan sees: Splicer (RegistersEvil) always reads as evil; otherwise true alignment.</summary>
    public bool ScanForEvil(CardView card)
    {
        if (card == null || card.Character == null)
            return false;
        if (card.Character.ability == AbilityType.RegistersEvil)
            return true;
        return card.IsEvil;
    }

    // ---------- Individual ability resolvers ----------

    private string ResolveTargetDistance(CardView card)
    {
        int trueDistance = DistanceToTarget(card);

        if (card.IsLying)
        {
            // Lie with a wrong distance in the valid range (1..max circular distance).
            int max = Mathf.Max(1, _cards.Count / 2);
            int wrong = trueDistance;
            while (wrong == trueDistance)
                wrong = Random.Range(1, max + 1);
            return "The next target is " + wrong + " away.";
        }

        return "The next target is " + trueDistance + " away.";
    }

    private string ResolveEvilSide(CardView card)
    {
        string trueSide = WhichSideIsMoreEvil(card);

        if (card.IsLying)
        {
            // Lie with the opposite side; when both halves are equal, pick a random side.
            string wrongSide;
            if (trueSide == "Left") wrongSide = "Right";
            else if (trueSide == "Right") wrongSide = "Left";
            else wrongSide = Random.Range(0, 2) == 0 ? "Left" : "Right";
            return "The " + wrongSide + " half has more evil.";
        }

        if (trueSide == "Neither")
            return "Both halves are equally evil.";
        return "The " + trueSide + " half has more evil.";
    }

    private string ResolveSelfStatus(CardView card)
    {
        // Lying: Lumen (and anyone pretending to be Lumen) claims to be too exhausted to answer.
        if (card.IsLying)
            return "I'm exhausted from the day.";
        return "I am a " + card.Status + ".";
    }

    private string ResolveAdjacentEvil(CardView card)
    {
        int actual = CountEvilAdjacent(card);
        if (card.IsLying)
        {
            // Only 0..2 adjacent cards can exist; lie with a wrong count inside that range.
            int wrong = actual;
            while (wrong == actual)
                wrong = Random.Range(0, 3);
            return wrong + " evil " + (wrong == 1 ? "card is" : "cards are") + " next to me.";
        }
        return actual + " evil " + (actual == 1 ? "card is" : "cards are") + " next to me.";
    }

    private string ResolveLiar(CardView card)
    {
        // Junk, Daemon, Worm, Phish are always lying. Use authored lines if present.
        string line = PickRandomLine(card.Character.lyingLines);
        return string.IsNullOrEmpty(line) ? "I'm just a normal citizen, I swear." : line;
    }

    // ---------- Small helpers ----------

    private static string PickRandomLine(List<DialogueLine> lines)
    {
        if (lines == null || lines.Count == 0)
            return null;
        return lines[Random.Range(0, lines.Count)].text;
    }
}
