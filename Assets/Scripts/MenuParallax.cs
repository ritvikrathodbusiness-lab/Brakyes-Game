using UnityEngine;

/// <summary>
/// Gives UI elements a subtle parallax movement based on the mouse position.
/// Each layer stores its rest (anchored) position at Start and offsets it
/// by a mouse-derived -1..1 vector multiplied by that layer's strength.
/// </summary>
public class MenuParallax : MonoBehaviour
{
    [System.Serializable]
    public class ParallaxLayer
    {
        public RectTransform target;      // the title image
        [Range(0f, 50f)] public float strength = 10f;
    }

    [SerializeField] private ParallaxLayer[] layers;

    private Vector2[] restPositions;

    private void Start()
    {
        restPositions = new Vector2[layers != null ? layers.Length : 0];
        for (int i = 0; i < restPositions.Length; i++)
            if (layers[i].target != null)
                restPositions[i] = layers[i].target.anchoredPosition;
    }

    private void Update()
    {
        if (layers == null)
            return;

        // Map the mouse position to a -1..1 range across the screen.
        float nx = (Input.mousePosition.x / Screen.width) * 2f - 1f;
        float ny = (Input.mousePosition.y / Screen.height) * 2f - 1f;

        for (int i = 0; i < layers.Length; i++)
        {
            if (layers[i].target == null)
                continue;

            Vector2 offset = new Vector2(nx, ny) * layers[i].strength;
            layers[i].target.anchoredPosition = restPositions[i] + offset;
        }
    }
}
