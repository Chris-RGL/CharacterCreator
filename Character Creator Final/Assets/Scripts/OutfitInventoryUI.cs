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

    [Header("Rename Panel")]
    [SerializeField] private GameObject renamePanel;
    [SerializeField] private InputField renameInputField;
    [SerializeField] private Button confirmRenameButton;
    [SerializeField] private Button cancelRenameButton;

    [Header("Grid Settings")]
    [SerializeField] private int cellsPerRow = 1;
    [SerializeField] private Vector2 cellSize = new Vector2(400, 80);
    [SerializeField] private float cellSpacing = 10f;

    private List<OutfitCell> activeCells = new List<OutfitCell>();
    private int currentRenamingIndex = -1;

    private void Start()
    {
        SetupGridLayout();
        SetupButtons();

        if (renamePanel != null)
        {
            renamePanel.SetActive(false);
        }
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

        if (confirmRenameButton != null)
            confirmRenameButton.onClick.AddListener(OnConfirmRename);

        if (cancelRenameButton != null)
            cancelRenameButton.onClick.AddListener(OnCancelRename);
    }

    public void OpenInventory()
    {
        gameObject.SetActive(true);
        RefreshOutfitList();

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

    private void OnRenameOutfit(int index)
    {
        currentRenamingIndex = index;

        if (renamePanel != null)
        {
            renamePanel.SetActive(true);

            if (renameInputField != null)
            {
                List<OutfitData> outfits = OutfitManager.Instance.GetAllOutfits();
                if (index >= 0 && index < outfits.Count)
                {
                    renameInputField.text = outfits[index].outfitName;
                    renameInputField.ActivateInputField();
                }
            }
        }
    }

    private void OnConfirmRename()
    {
        if (currentRenamingIndex >= 0 && OutfitManager.Instance != null)
        {
            string newName = renameInputField != null ? renameInputField.text : "";
            OutfitManager.Instance.RenameOutfit(currentRenamingIndex, newName);
            RefreshOutfitList();
        }

        if (renamePanel != null)
        {
            renamePanel.SetActive(false);
        }

        currentRenamingIndex = -1;
    }

    private void OnCancelRename()
    {
        if (renamePanel != null)
        {
            renamePanel.SetActive(false);
        }

        currentRenamingIndex = -1;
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

        if (confirmRenameButton != null)
            confirmRenameButton.onClick.RemoveListener(OnConfirmRename);

        if (cancelRenameButton != null)
            cancelRenameButton.onClick.RemoveListener(OnCancelRename);
    }
}