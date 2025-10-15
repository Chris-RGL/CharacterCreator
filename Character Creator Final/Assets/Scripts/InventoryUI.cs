using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class InventoryUI : MonoBehaviour
{
    // ~~ Manages body part inventory grid display and selection

    [SerializeField] private SO_CharacterBody characterBody;
    [SerializeField] private BodyPartsSelector bodyPartsSelector;

    [Header("UI References")]
    [SerializeField] private Transform gridContent; // Parent of grid cells (inside ScrollRect)
    [SerializeField] private ScrollRect scrollRect;
    [SerializeField] private InventoryCell inventoryCellPrefab;

    [Header("Grid Settings")]
    [SerializeField] private int cellsPerRow = 4;
    [SerializeField] private Vector2 cellSize = new Vector2(100, 100);
    [SerializeField] private float cellSpacing = 10f;

    private List<InventoryCell> activeCells = new List<InventoryCell>();
    private int currentBodyPartIndex = -1;

    private void Start()
    {
        // Ensure scroll content uses GridLayoutGroup
        if (gridContent.GetComponent<GridLayoutGroup>() == null)
        {
            GridLayoutGroup grid = gridContent.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = cellSize;
            grid.spacing = new Vector2(cellSpacing, cellSpacing);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = cellsPerRow;
        }
    }

    public void OpenInventory(int bodyPartIndex)
    {
        if (!ValidateBodyPartIndex(bodyPartIndex))
            return;

        // Enable the inventory panel
        gameObject.SetActive(true);

        currentBodyPartIndex = bodyPartIndex;

        // Clear existing cells
        ClearInventory();

        // Populate inventory with body part options
        PopulateInventory(bodyPartIndex);

        // Scroll to top
        scrollRect.verticalNormalizedPosition = 1f;
    }

    private void PopulateInventory(int bodyPartIndex)
    {
        // Get the BodyPartSelection for this category
        BodyPartSelection selection = GetBodyPartSelectionByIndex(bodyPartIndex);

        if (selection == null)
        {
            Debug.LogError($"Could not find BodyPartSelection at index {bodyPartIndex}");
            return;
        }

        // Get current selection index for highlighting
        int currentIndex = selection.bodyPartCurrentIndex;

        // Create a cell for each body part option
        for (int i = 0; i < selection.bodyPartOptions.Length; i++)
        {
            SO_BodyPart bodyPart = selection.bodyPartOptions[i];

            InventoryCell cell = Instantiate(inventoryCellPrefab, gridContent);
            cell.Initialize(bodyPart, bodyPartIndex, i, currentIndex == i);
            cell.OnCellSelected += OnCellSelected;

            activeCells.Add(cell);
        }
    }

    private void OnCellSelected(int bodyPartIndex, int optionIndex)
    {
        // Update body part selection
        bodyPartsSelector.SelectBodyPart(bodyPartIndex, optionIndex);

        // Update visual highlights
        UpdateCellHighlights(optionIndex);
    }

    private void UpdateCellHighlights(int selectedIndex)
    {
        for (int i = 0; i < activeCells.Count; i++)
        {
            activeCells[i].SetSelected(i == selectedIndex);
        }
    }

    private void ClearInventory()
    {
        foreach (InventoryCell cell in activeCells)
        {
            cell.OnCellSelected -= OnCellSelected;
            Destroy(cell.gameObject);
        }
        activeCells.Clear();
    }

    private bool ValidateBodyPartIndex(int index)
    {
        // This should match your BodyPartSelection array length
        // Adjust this validation to match your actual setup
        if (index < 0)
        {
            Debug.LogError($"Invalid body part index: {index}");
            return false;
        }
        return true;
    }

    private BodyPartSelection GetBodyPartSelectionByIndex(int index)
    {
        // NOTE: You'll need to expose your BodyPartSelection array from BodyPartsSelector
        // or pass it directly. This is a placeholder that assumes you have access to it.
        // See the modified BodyPartsSelector below.
        return bodyPartsSelector.GetBodyPartSelection(index);
    }

    public void CloseInventory()
    {
        ClearInventory();
        currentBodyPartIndex = -1;
        gameObject.SetActive(false);
    }
}