using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Handles the main menu UI. Wire the Start button's OnClick to OnStartPressed.
/// </summary>
public class MainMenuController : MonoBehaviour
{
    /// <summary>Loads the Level scene. Wired to the Start button's OnClick.</summary>
    public void OnStartPressed()
    {
        SceneManager.LoadScene("Level");
    }
}
