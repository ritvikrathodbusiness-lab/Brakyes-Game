using UnityEngine;

/// <summary>
/// Routes card clicks: info cards speak when clicked; action abilities (Echo)
/// enter a "select target" mode that waits for a second click on another card.
/// </summary>
public class CardInteractionController : MonoBehaviour
{
    private static CardInteractionController _instance;

    public static CardInteractionController Instance
    {
        get
        {
            if (_instance == null)
            {
                GameObject go = new GameObject("CardInteractionController");
                _instance = go.AddComponent<CardInteractionController>();
            }
            return _instance;
        }
    }

    private CardView _actionSource;

    /// <summary>True while the player must pick a target for an action ability (Echo).</summary>
    public bool IsTargeting => _actionSource != null;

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

    /// <summary>Entry point for every card click.</summary>
    public void HandleCardClick(CardView card)
    {
        if (card == null || card.Character == null || card.IsDead)
            return;

        // Kill mode takes priority: clicking a card kills it.
        if (GameController.Instance.KillModeActive)
        {
            GameController.Instance.KillCard(card);
            return;
        }

        // Ignore clicks once the round is over.
        if (GameController.Instance.IsGameOver)
            return;

        // A card that has used its once-per-round action ability is no longer interactable.
        if (card.State != null && card.State.abilityUsed)
            return;

        if (IsTargeting)
        {
            // Clicking the same source again cancels targeting.
            if (card == _actionSource)
            {
                CancelTargeting();
                return;
            }

            string result = GameController.Instance.ResolveActionAbility(_actionSource, card);
            if (!string.IsNullOrEmpty(result))
            {
                _actionSource.Speak(result);
                _actionSource.State.abilityUsed = true; // Echo reveals only once per round
            }
            CancelTargeting();
            return;
        }

        // Action ability (Echo): wait for a target card. A disguised card acts like its disguise.
        if (card.EffectiveAbility == AbilityType.DetectLying)
        {
            _actionSource = card;
            return;
        }

        // Normal info ability: speak into the dialogue box.
        string message = GameController.Instance.ResolveSpawnAbility(card);
        if (!string.IsNullOrEmpty(message))
            card.Speak(message);
    }

    /// <summary>Exits "select target" mode without resolving.</summary>
    public void CancelTargeting()
    {
        _actionSource = null;
    }
}
