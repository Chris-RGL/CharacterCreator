using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class OutfitInventoryUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Transform gridContent;
    [SerializeField] private ScrollRect scrollRect;
    [SerializeField] private OutfitCell outfitCellPrefab;
    [SerializeField] private Button saveCurrentOutfitButton;
    [SerializeField] private Button closeButton;

    [Header("Grid Settings")]
    [SerializeField] private int cellsPerRow = 1;
    [SerializeField] private Vector2 cellSize = new Vector2(500, 600);
    [SerializeField] private float cellSpacing = 10f;

    private List<OutfitCell> activeCells = new List<OutfitCell>();

    private void Start()
    {
        SetupGridLayout();
        SetupButtons();
    }

    private void SetupGridLayout()
    {
        if (gridContent.GetComponent<GridLayoutGroup>() == null)
        {
            GridLayoutGroup grid = gridContent.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = cellSize;
            grid.spacing = new Vector2(cellSpacing, cellSpacing);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = cellsPerRow;
            grid.childAlignment = TextAnchor.UpperCenter;
        }
    }

    private void SetupButtons()
    {
        if (saveCurrentOutfitButton != null)
            saveCurrentOutfitButton.onClick.AddListener(OnSaveCurrentOutfit);

        if (closeButton != null)
            closeButton.onClick.AddListener(CloseInventory);
    }

    private void OnEnable()
    {
        // Refresh the list whenever the panel is opened/enabled
        RefreshOutfitList();
    }

    public void OpenInventory()
    {
        gameObject.SetActive(true);

        if (scrollRect != null)
        {
            scrollRect.verticalNormalizedPosition = 1f;
        }
    }

    private void RefreshOutfitList()
    {
        ClearOutfits();

        if (OutfitManager.Instance == null)
        {
            Debug.LogError("OutfitManager.Instance is null!");
            return;
        }

        List<OutfitData> outfits = OutfitManager.Instance.GetAllOutfits();

        for (int i = 0; i < outfits.Count; i++)
        {
            OutfitCell cell = Instantiate(outfitCellPrefab, gridContent);
            cell.Initialize(outfits[i], i);

            cell.OnLoadOutfit += OnLoadOutfit;
            cell.OnRenameOutfit += OnRenameOutfit;
            cell.OnDeleteOutfit += OnDeleteOutfit;

            activeCells.Add(cell);
        }
    }

    private void OnSaveCurrentOutfit()
    {
        if (OutfitManager.Instance != null)
        {
            OutfitManager.Instance.SaveCurrentOutfit();
            RefreshOutfitList();
        }
    }

    private void OnLoadOutfit(int index)
    {
        if (OutfitManager.Instance != null)
        {
            OutfitManager.Instance.LoadOutfit(index);
        }
    }

    private void OnRenameOutfit(int index, string newName)
    {
        if (OutfitManager.Instance != null)
        {
            OutfitManager.Instance.RenameOutfit(index, newName);
            // No need to refresh - the InputField already shows the new name
        }
    }

    private void OnDeleteOutfit(int index)
    {
        if (OutfitManager.Instance != null)
        {
            OutfitManager.Instance.DeleteOutfit(index);
            RefreshOutfitList();
        }
    }

    private void ClearOutfits()
    {
        foreach (OutfitCell cell in activeCells)
        {
            cell.OnLoadOutfit -= OnLoadOutfit;
            cell.OnRenameOutfit -= OnRenameOutfit;
            cell.OnDeleteOutfit -= OnDeleteOutfit;
            Destroy(cell.gameObject);
        }
        activeCells.Clear();
    }

    public void CloseInventory()
    {
        ClearOutfits();
        gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (saveCurrentOutfitButton != null)
            saveCurrentOutfitButton.onClick.RemoveListener(OnSaveCurrentOutfit);

        if (closeButton != null)
            closeButton.onClick.RemoveListener(CloseInventory);
    }
}