using UnityEngine;

public class GameManager : MonoBehaviour
{
    void Start()
    {
        // Ensure the ability + interaction controllers exist before the game starts.
        _ = GameController.Instance;
        _ = CardInteractionController.Instance;
    }
}
