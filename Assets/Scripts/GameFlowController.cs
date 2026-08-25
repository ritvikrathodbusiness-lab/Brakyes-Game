using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Wires the UI around the kill/win-lose flow:
/// - the Terminate toggle button (enables kill mode + red overlay)
/// - the Next button (starts a fresh round after win/lose)
/// Attach to any scene GameObject and assign the references in the Inspector.
/// </summary>
public class GameFlowController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Image redOverlay;               // Full-screen red tint shown while kill mode is active
    [SerializeField] private Button nextButton;             // Shown after win/lose; starts a fresh round
    [SerializeField] private CircularCardLayout layout;     // The card circle manager, used to respawn the table

    private void Awake()
    {
        if (redOverlay != null)
            redOverlay.gameObject.SetActive(false);
        if (nextButton != null)
            nextButton.gameObject.SetActive(false);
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

    /// <summary>Resets the round and respawns the card circle. Wired to the Next button's OnClick.</summary>
    public void NextRound()
    {
        GameController.Instance.ResetGame();

        if (redOverlay != null)
            redOverlay.gameObject.SetActive(false);
        if (nextButton != null)
            nextButton.gameObject.SetActive(false);

        if (layout != null)
            layout.Respawn();
    }

    private void HandleGameEnded(bool won)
    {
        // Win/lose is logged by GameController; just reveal the Next button and hide the overlay.
        if (redOverlay != null)
            redOverlay.gameObject.SetActive(false);
        if (nextButton != null)
            nextButton.gameObject.SetActive(true);
    }
}
