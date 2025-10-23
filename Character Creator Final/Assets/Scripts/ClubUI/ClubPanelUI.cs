using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class ClubPanelUI : MonoBehaviour
{
    // ~~ Manages club grid display and selection

    [Header("Data Source")]
    [SerializeField] private SO_ClubDatabase clubDatabase;

    [Header("Detail Panel Reference")]
    [SerializeField] private ClubDetailPanelUI clubDetailPanel; // Direct reference to detail panel

    [Header("UI References")]
    [SerializeField] private Transform gridContent; // Parent of grid cells (inside ScrollRect)
    [SerializeField] private ScrollRect scrollRect;
    [SerializeField] private ClubCell clubCellPrefab;

    [Header("Search/Filter")]
    [SerializeField] private InputField searchInputField;
    [SerializeField] private Button clearSearchButton;

    [Header("Grid Settings")]
    [SerializeField] private int cellsPerRow = 3;
    [SerializeField] private Vector2 cellSize = new Vector2(150, 150);
    [SerializeField] private float cellSpacing = 10f;

    [Header("Empty State")]
    [SerializeField] private GameObject emptyStatePanel;
    [SerializeField] private Text emptyStateText;

    private List<ClubCell> activeCells = new List<ClubCell>();
    private SO_Club currentlySelectedClub = null;
    private string currentSearchTerm = "";

    private void Start()
    {
        SetupGridLayout();
        SetupSearchFunctionality();

        // Initially populate with all active clubs
        RefreshClubGrid();
    }

    private void SetupGridLayout()
    {
        // Ensure scroll content uses GridLayoutGroup
        GridLayoutGroup grid = gridContent.GetComponent<GridLayoutGroup>();
        if (grid == null)
        {
            grid = gridContent.gameObject.AddComponent<GridLayoutGroup>();
        }

        grid.cellSize = cellSize;
        grid.spacing = new Vector2(cellSpacing, cellSpacing);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = cellsPerRow;
        grid.childAlignment = TextAnchor.UpperLeft;
    }

    private void SetupSearchFunctionality()
    {
        if (searchInputField != null)
        {
            searchInputField.onValueChanged.AddListener(OnSearchValueChanged);
        }

        if (clearSearchButton != null)
        {
            clearSearchButton.onClick.AddListener(ClearSearch);
        }
    }

    /// <summary>
    /// Refresh the club grid with current filters
    /// </summary>
    public void RefreshClubGrid()
    {
        if (clubDatabase == null)
        {
            Debug.LogError("ClubPanelUI: Club Database is not assigned!");
            ShowEmptyState("No club database assigned");
            return;
        }

        // Clear existing cells
        ClearAllCells();

        // Get filtered clubs
        SO_Club[] clubsToDisplay = GetFilteredClubs();

        if (clubsToDisplay.Length == 0)
        {
            ShowEmptyState(string.IsNullOrEmpty(currentSearchTerm)
                ? "No clubs available"
                : $"No clubs found for '{currentSearchTerm}'");
            return;
        }

        HideEmptyState();

        // Create cells for each club
        foreach (SO_Club club in clubsToDisplay)
        {
            if (club == null || !club.IsValid())
            {
                Debug.LogWarning("ClubPanelUI: Skipping invalid club");
                continue;
            }

            ClubCell cell = Instantiate(clubCellPrefab, gridContent);
            cell.Initialize(club);
            cell.OnClubCellClicked += OnClubCellClicked;

            activeCells.Add(cell);
        }

        // Scroll to top
        if (scrollRect != null)
        {
            Canvas.ForceUpdateCanvases();
            scrollRect.verticalNormalizedPosition = 1f;
        }

        Debug.Log($"ClubPanelUI: Displaying {activeCells.Count} clubs");
    }

    private SO_Club[] GetFilteredClubs()
    {
        if (string.IsNullOrEmpty(currentSearchTerm))
        {
            return clubDatabase.GetActiveClubs();
        }
        else
        {
            return clubDatabase.SearchClubsByName(currentSearchTerm);
        }
    }

    private void OnClubCellClicked(SO_Club club)
    {
        currentlySelectedClub = club;

        Debug.Log($"Club selected: {club.clubName}");

        // MODIFIED: Open club detail panel using direct reference
        if (clubDetailPanel != null)
        {
            clubDetailPanel.ShowClubDetails(club);
        }
        else
        {
            Debug.LogError("ClubPanelUI: ClubDetailPanel reference is not assigned! Please assign it in the Inspector.");
        }

        // Optional: Update visual selection state
        UpdateCellSelection(club);
    }

    private void UpdateCellSelection(SO_Club selectedClub)
    {
        foreach (ClubCell cell in activeCells)
        {
            cell.SetSelected(cell.GetClub() == selectedClub);
        }
    }

    private void OnSearchValueChanged(string searchTerm)
    {
        currentSearchTerm = searchTerm.Trim();
        RefreshClubGrid();
    }

    public void ClearSearch()
    {
        if (searchInputField != null)
        {
            searchInputField.text = "";
        }
        currentSearchTerm = "";
        RefreshClubGrid();
    }

    private void ClearAllCells()
    {
        foreach (ClubCell cell in activeCells)
        {
            if (cell != null)
            {
                cell.OnClubCellClicked -= OnClubCellClicked;
                Destroy(cell.gameObject);
            }
        }
        activeCells.Clear();
    }

    private void ShowEmptyState(string message)
    {
        if (emptyStatePanel != null)
        {
            emptyStatePanel.SetActive(true);
        }

        if (emptyStateText != null)
        {
            emptyStateText.text = message;
        }
    }

    private void HideEmptyState()
    {
        if (emptyStatePanel != null)
        {
            emptyStatePanel.SetActive(false);
        }
    }

    /// <summary>
    /// Open the club panel
    /// </summary>
    public void OpenPanel()
    {
        gameObject.SetActive(true);
        RefreshClubGrid();
    }

    /// <summary>
    /// Close the club panel
    /// </summary>
    public void ClosePanel()
    {
        ClearAllCells();
        currentlySelectedClub = null;
        currentSearchTerm = "";

        if (searchInputField != null)
        {
            searchInputField.text = "";
        }

        gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        // Cleanup
        if (searchInputField != null)
        {
            searchInputField.onValueChanged.RemoveListener(OnSearchValueChanged);
        }

        if (clearSearchButton != null)
        {
            clearSearchButton.onClick.RemoveListener(ClearSearch);
        }
    }

#if UNITY_EDITOR
    [ContextMenu("Force Refresh Grid")]
    private void ForceRefresh()
    {
        RefreshClubGrid();
    }
#endif
}