using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class PublicShowcaseSearchUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private InputField searchInputField;
    [SerializeField] private Button searchButton;
    [SerializeField] private Button browseAllButton;
    [SerializeField] private Button closeButton;
    [SerializeField] private Transform resultsGridContent;
    [SerializeField] private ScrollRect scrollRect;
    [SerializeField] private GameObject loadingIndicator;
    [SerializeField] private Text statusText;

    [Header("Prefabs")]
    [SerializeField] private ShowcaseSearchResultCell resultCellPrefab;

    [Header("Grid Settings")]
    [SerializeField] private int cellsPerRow = 3;
    [SerializeField] private Vector2 cellSize = new Vector2(200, 250);
    [SerializeField] private float cellSpacing = 10f;

    private List<ShowcaseSearchResultCell> activeCells = new List<ShowcaseSearchResultCell>();

    private void Start()
    {
        SetupGridLayout();
        SetupButtons();
    }

    private void SetupGridLayout()
    {
        if (resultsGridContent.GetComponent<GridLayoutGroup>() == null)
        {
            GridLayoutGroup grid = resultsGridContent.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = cellSize;
            grid.spacing = new Vector2(cellSpacing, cellSpacing);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = cellsPerRow;
            grid.childAlignment = TextAnchor.UpperCenter;
        }
    }

    private void SetupButtons()
    {
        if (searchButton != null)
            searchButton.onClick.AddListener(OnSearchButtonClicked);

        if (browseAllButton != null)
            browseAllButton.onClick.AddListener(OnBrowseAllClicked);

        if (closeButton != null)
            closeButton.onClick.AddListener(ClosePanel);
    }

    public void OpenPanel()
    {
        gameObject.SetActive(true);
        ClearResults();
        UpdateStatusText("Enter an email or user ID to search, or browse all showcases");
    }

    public void ClosePanel()
    {
        ClearResults();
        gameObject.SetActive(false);
    }

    private void OnSearchButtonClicked()
    {
        string searchQuery = searchInputField.text.Trim();

        if (string.IsNullOrEmpty(searchQuery))
        {
            UpdateStatusText("Please enter an email or user ID");
            return;
        }

        SearchForUser(searchQuery);
    }

    private void OnBrowseAllClicked()
    {
        BrowseAllShowcases();
    }

    private void SearchForUser(string query)
    {
        ClearResults();
        ShowLoading(true);
        UpdateStatusText("Searching...");

        if (PublicShowcaseManager.Instance != null)
        {
            PublicShowcaseManager.Instance.SearchUserShowcase(query, OnSearchComplete);
        }
        else
        {
            Debug.LogError("PublicShowcaseManager.Instance is null!");
            ShowLoading(false);
            UpdateStatusText("Error: Search system not available");
        }
    }

    private void BrowseAllShowcases()
    {
        ClearResults();
        ShowLoading(true);
        UpdateStatusText("Loading all showcases...");

        if (PublicShowcaseManager.Instance != null)
        {
            PublicShowcaseManager.Instance.BrowseAllShowcases(OnBrowseComplete);
        }
        else
        {
            Debug.LogError("PublicShowcaseManager.Instance is null!");
            ShowLoading(false);
            UpdateStatusText("Error: Browse system not available");
        }
    }

    private void OnSearchComplete(List<PublicShowcaseData> results)
    {
        ShowLoading(false);
        DisplayResults(results);

        if (results.Count == 0)
        {
            UpdateStatusText("No results found");
        }
        else if (results.Count == 1)
        {
            UpdateStatusText("1 showcase found");
        }
        else
        {
            UpdateStatusText($"{results.Count} showcases found");
        }
    }

    private void OnBrowseComplete(List<PublicShowcaseData> results)
    {
        ShowLoading(false);
        DisplayResults(results);

        if (results.Count == 0)
        {
            UpdateStatusText("No showcases available");
        }
        else if (results.Count == 1)
        {
            UpdateStatusText("1 showcase available");
        }
        else
        {
            UpdateStatusText($"{results.Count} showcases available");
        }
    }

    private void DisplayResults(List<PublicShowcaseData> results)
    {
        ClearResults();

        foreach (PublicShowcaseData data in results)
        {

            // Only show users who have at least one outfit on display
            if (!data.HasAnyOutfit())
            {
                continue;
            }

            ShowcaseSearchResultCell cell = Instantiate(resultCellPrefab, resultsGridContent);

            cell.Initialize(data);

            cell.OnCellClicked += OnResultCellClicked;
            activeCells.Add(cell);
        }

        // Reset scroll position
        if (scrollRect != null)
        {
            scrollRect.verticalNormalizedPosition = 1f;
        }

    }

    private void OnResultCellClicked(PublicShowcaseData data)
    {
        // Try to get instance, if null find it in scene
        PublicShowcaseViewerUI viewer = PublicShowcaseViewerUI.Instance;

        if (viewer == null)
        {
            // Search for the viewer even if it's disabled
            viewer = FindObjectOfType<PublicShowcaseViewerUI>(true); // true includes inactive objects

        }

        if (viewer != null)
        {
            viewer.OpenViewer(data);
        }
        else
        {
            Debug.LogError("PublicShowcaseViewerUI not found in scene!");
        }

    }

    private void ClearResults()
    {
        foreach (ShowcaseSearchResultCell cell in activeCells)
        {
            if (cell != null)
            {
                cell.OnCellClicked -= OnResultCellClicked;
                Destroy(cell.gameObject);
            }
        }
        activeCells.Clear();
    }

    private void ShowLoading(bool show)
    {
        if (loadingIndicator != null)
        {
            loadingIndicator.SetActive(show);
        }
    }

    private void UpdateStatusText(string message)
    {
        if (statusText != null)
        {
            statusText.text = message;
        }
    }

    private void OnDestroy()
    {
        if (searchButton != null)
            searchButton.onClick.RemoveListener(OnSearchButtonClicked);

        if (browseAllButton != null)
            browseAllButton.onClick.RemoveListener(OnBrowseAllClicked);

        if (closeButton != null)
            closeButton.onClick.RemoveListener(ClosePanel);

        ClearResults();
    }
}