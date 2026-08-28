using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A grid in the corner showing portraits of the corrupted + grey characters
/// that are actually seated this round. Rebuilds whenever the board changes.
/// </summary>
public class RosterGrid : MonoBehaviour
{
    [SerializeField] private GameObject cellPrefab;  // A prefab with RosterCell on it
    [SerializeField] private RectTransform gridRoot; // The container (GridLayoutGroup) cells spawn into

    private readonly List<RosterCell> _cells = new List<RosterCell>();

    private void Start()
    {
        Build();
    }

    private void OnEnable()
    {
        if (Application.isPlaying && GameController.Instance != null)
            GameController.Instance.OnBoardChanged += Build;
    }

    private void OnDisable()
    {
        if (Application.isPlaying && GameController.Instance != null)
            GameController.Instance.OnBoardChanged -= Build;
    }

    /// <summary>Rebuilds the grid from the currently seated cards (corrupted + grey only).</summary>
    public void Build()
    {
        Clear();

        if (cellPrefab == null || gridRoot == null)
            return;

        foreach (CardView card in GameController.Instance.Cards)
        {
            if (card == null || card.Character == null)
                continue;

            CardStatus status = card.Character.status;
            if (status != CardStatus.Corrupted && status != CardStatus.Grey)
                continue;

            // Spawn a cell for each seated corrupted/grey character.
            GameObject cellObj = Instantiate(cellPrefab, gridRoot);
            RosterCell cell = cellObj.GetComponent<RosterCell>();
            if (cell != null)
            {
                cell.Setup(card.Character);
                _cells.Add(cell);
            }
        }
    }

    /// <summary>Destroys all spawned cells.</summary>
    private void Clear()
    {
        foreach (RosterCell cell in _cells)
        {
            if (cell != null)
                Destroy(cell.gameObject);
        }
        _cells.Clear();
    }
}
