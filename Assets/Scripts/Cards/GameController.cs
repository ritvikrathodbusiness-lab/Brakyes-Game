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

    /// <summary>Replaces the board with a freshly spawned layout.</summary>
    public void RegisterLayoutCards(List<CardView> cards)
    {
        _cards.Clear();
        if (cards != null)
            _cards.AddRange(cards);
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
        KillModeActive = false;

        if (card.IsEvil)
        {
            if (AllCorruptedDead())
            {
                IsGameOver = true;
                Debug.Log("[GameController] You Win! All corrupted are dead.");
                OnGameEnded?.Invoke(true);
                return "win";
            }

            Debug.Log("[GameController] " + card.DisplayName + " was corrupted. " + LivingCorruptedCount() + " corrupted left.");
            return "killed-evil";
        }

        // Killed an innocent: lose immediately.
        IsGameOver = true;
        Debug.Log("[GameController] You Lose! " + card.DisplayName + " was innocent.");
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

        switch (card.Character.ability)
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

        if (source.Character.ability == AbilityType.DetectLying)
        {
            bool targetLies = target.IsLying;
            string verdict = targetLies ? "They are lying." : "They are telling the truth.";
            // If the source is itself lying (e.g. corrupted by Worm), report the opposite.
            return source.IsLying ? FlipVerdict(verdict) : verdict;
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
        if (_cards[prev].IsEvil) count++;
        if (_cards[next].IsEvil) count++;
        return count;
    }

    /// <summary>"Left" / "Right" / "Neither" — which half of the circle holds more evil.</summary>
    public string WhichSideIsMoreEvil()
    {
        int count = _cards.Count;
        if (count < 2)
            return "Neither";

        int half = count / 2;
        int left = 0;
        int right = 0;
        for (int i = 0; i < count; i++)
        {
            if (i < half)
            {
                if (_cards[i].IsEvil) left++;
            }
            else
            {
                if (_cards[i].IsEvil) right++;
            }
        }

        if (left > right) return "Left";
        if (right > left) return "Right";
        return "Neither";
    }

    /// <summary>Distance (in seats) to the current "next target". STUB until a target/kill system exists.</summary>
    public int DistanceToTarget(CardView card)
    {
        return Random.Range(1, Mathf.Max(2, _cards.Count));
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
        if (card.IsLying)
            return "The next target is " + Random.Range(1, Mathf.Max(2, _cards.Count)) + " away.";
        return "The next target is " + DistanceToTarget(card) + " away.";
    }

    private string ResolveEvilSide(CardView card)
    {
        if (card.IsLying)
        {
            string wrongSide = Random.Range(0, 2) == 0 ? "Left" : "Right";
            return "The " + wrongSide + " half has more evil.";
        }

        string trueSide = WhichSideIsMoreEvil();
        if (trueSide == "Neither")
            return "Both halves are equally evil.";
        return "The " + trueSide + " half has more evil.";
    }

    private string ResolveSelfStatus(CardView card)
    {
        if (card.IsLying)
        {
            string line = PickRandomLine(card.Character.lyingLines);
            return string.IsNullOrEmpty(line) ? "I'm exhausted... can't talk right now." : line;
        }
        return "I am a " + card.Status + ".";
    }

    private string ResolveAdjacentEvil(CardView card)
    {
        int actual = CountEvilAdjacent(card);
        if (card.IsLying)
        {
            int wrong = Random.Range(0, _cards.Count + 1);
            if (wrong == actual)
                wrong = (wrong + 1) % (_cards.Count + 1);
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

    private string FlipVerdict(string verdict)
    {
        return verdict.Contains("lying") ? "They are telling the truth." : "They are lying.";
    }

    private static string PickRandomLine(List<DialogueLine> lines)
    {
        if (lines == null || lines.Count == 0)
            return null;
        return lines[Random.Range(0, lines.Count)].text;
    }
}
