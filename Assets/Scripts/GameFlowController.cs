using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Wires the UI around the kill/win-lose flow:
/// - the Terminate toggle button (enables kill mode + red overlay)
/// - the Next button (advances to the next round after a win, or restarts the game after a loss)
/// Attach to any scene GameObject and assign the references in the Inspector.
/// </summary>
public class GameFlowController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Image redOverlay;               // Full-screen red tint shown while kill mode is active
    [SerializeField] private Button nextButton;             // Shown at round end; advances or restarts depending on the outcome
    [SerializeField] private TMP_Text nextButtonLabel;      // The label on the Next button ("Next" after a win, "Restart" after a loss)

    private bool _restartMode; // True when the Next button acts as a "Restart" after a loss

    private void Awake()
    {
        if (redOverlay != null)
            redOverlay.gameObject.SetActive(false);
        if (nextButton != null)
            nextButton.gameObject.SetActive(false);

        // Fall back to the button's own label if it wasn't assigned in the Inspector.
        if (nextButtonLabel == null && nextButton != null)
            nextButtonLabel = nextButton.GetComponentInChildren<TMP_Text>();
    }

    private void OnEnable()
    {
        if (Application.isPlaying && GameController.Instance != null)
            GameController.Instance.OnGameEnded += HandleGameEnded;
    }

    private void OnDisable()
    {
        if (Application.isPlaying && GameController.Instance != null)
            GameController.Instance.OnGameEnded -= HandleGameEnded;
    }

    /// <summary>Toggles kill mode on/off. Wired to the Terminate button's OnClick.</summary>
    public void ToggleKillMode()
    {
        if (GameController.Instance.IsGameOver)
            return;

        bool on = !GameController.Instance.KillModeActive;
        GameController.Instance.SetKillMode(on);

        if (redOverlay != null)
            redOverlay.gameObject.SetActive(on);
    }

    /// <summary>
    /// Advances to the next round (after a win) or restarts from round 1 (after a loss).
    /// Wired to the Next button's OnClick.
    /// </summary>
    public void NextRound()
    {
        GameController.Instance.ResetGame();

        if (redOverlay != null)
            redOverlay.gameObject.SetActive(false);
        if (nextButton != null)
            nextButton.gameObject.SetActive(false);

        if (RoundManager.Instance != null)
        {
            if (_restartMode)
            {
                // Loss: restart the whole game from Level 1, 5 cards.
                _restartMode = false;
                RoundManager.Instance.StartRound(1);
            }
            else
            {
                // Win: move to the next round.
                RoundManager.Instance.AdvanceRound();
            }
        }
    }

    private void HandleGameEnded(bool won)
    {
        // Hide the overlay either way.
        if (redOverlay != null)
            redOverlay.gameObject.SetActive(false);

        // Show the button and label it for what it will do.
        if (nextButton != null)
            nextButton.gameObject.SetActive(true);
        if (nextButtonLabel != null)
            nextButtonLabel.text = won ? "Next" : "Restart";

        _restartMode = !won;
    }
}

