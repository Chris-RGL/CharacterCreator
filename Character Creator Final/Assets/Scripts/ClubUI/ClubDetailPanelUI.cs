using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq;

public class ClubDetailPanelUI : MonoBehaviour
{
    // ~~ Manages club detail view and unlockable items display

    [Header("References")]
    [SerializeField] private ClubPanelUI clubPanelUI; // Reference to main club panel to disable/enable
    [SerializeField] private BodyPartsSelector bodyPartsSelector; // REUSE existing body parts system!

    [Header("Club Info UI")]
    [SerializeField] private Image clubLogoImage;
    [SerializeField] private Text clubNameText;
    [SerializeField] private Text clubDescriptionText;
    [SerializeField] private Text clubLocationText;
    [SerializeField] private Text clubContactText;
    [SerializeField] private Button websiteButton;
    [SerializeField] private Text websiteButtonText; // Optional: to show URL on button

    [Header("Unlockables UI")]
    [SerializeField] private Transform unlockablesGridContent; // Parent for unlockable item cells
    [SerializeField] private ScrollRect unlockablesScrollRect;
    [SerializeField] private UnlockableItemCell unlockableItemCellPrefab;
    [SerializeField] private GameObject noUnlockablesMessage; // Optional: "No items to unlock" message

    [Header("Grid Settings")]
    [SerializeField] private int cellsPerRow = 3;
    [SerializeField] private Vector2 cellSize = new Vector2(150, 150);
    [SerializeField] private float cellSpacing = 10f;

    [Header("Navigation")]
    [SerializeField] private Button closeButton;

    private SO_Club currentClub;
    private List<UnlockableItemCell> activeUnlockableCells = new List<UnlockableItemCell>();
    private bool isInitialized = false;

    private void OnEnable()
    {
        // Initialize when first enabled
        if (!isInitialized)
        {
            Initialize();
        }
    }

    private void Initialize()
    {
        // Setup close button
        if (closeButton != null)
        {
            closeButton.onClick.AddListener(CloseDetailPanel);
        }

        // Setup website button
        if (websiteButton != null)
        {
            websiteButton.onClick.AddListener(OnWebsiteButtonClicked);
        }

        // Setup grid layout
        SetupUnlockablesGrid();

        isInitialized = true;
    }

    private void SetupUnlockablesGrid()
    {
        if (unlockablesGridContent == null)
            return;

        // Ensure scroll content uses GridLayoutGroup
        GridLayoutGroup grid = unlockablesGridContent.GetComponent<GridLayoutGroup>();
        if (grid == null)
        {
            grid = unlockablesGridContent.gameObject.AddComponent<GridLayoutGroup>();
        }

        grid.cellSize = cellSize;
        grid.spacing = new Vector2(cellSpacing, cellSpacing);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = cellsPerRow;
        grid.childAlignment = TextAnchor.UpperLeft;
    }

    /// <summary>
    /// Show club details panel
    /// </summary>
    public void ShowClubDetails(SO_Club club)
    {
        if (club == null)
        {
            Debug.LogError("ClubDetailPanelUI: Attempted to show details for null club");
            return;
        }

        currentClub = club;

        // Disable club grid panel
        if (clubPanelUI != null)
        {
            clubPanelUI.gameObject.SetActive(false);
        }

        // Enable detail panel (this will trigger OnEnable and initialize if needed)
        gameObject.SetActive(true);

        // Populate club info
        PopulateClubInfo();

        // Populate unlockables
        PopulateUnlockables();
    }

    private void PopulateClubInfo()
    {
        if (currentClub == null)
            return;

        // Club logo
        if (clubLogoImage != null && currentClub.clubLogo != null)
        {
            clubLogoImage.sprite = currentClub.clubLogo;
            clubLogoImage.enabled = true;
        }
        else if (clubLogoImage != null)
        {
            clubLogoImage.enabled = false;
        }

        // Club name
        if (clubNameText != null)
        {
            clubNameText.text = currentClub.clubName;
        }

        // Club description
        if (clubDescriptionText != null)
        {
            clubDescriptionText.text = currentClub.clubDescription;
        }

        // Club location (formatted)
        if (clubLocationText != null)
        {
            clubLocationText.text = currentClub.GetFormattedLocation();
        }

        // Club contact info
        if (clubContactText != null)
        {
            clubContactText.text = currentClub.contactInfo;
        }

        // Website button
        if (websiteButton != null)
        {
            bool hasWebsite = !string.IsNullOrEmpty(currentClub.websiteURL);
            websiteButton.gameObject.SetActive(hasWebsite);

            if (hasWebsite && websiteButtonText != null)
            {
                websiteButtonText.text = "Visit Website";
            }
        }
    }

    private void PopulateUnlockables()
    {
        // Clear existing cells
        ClearUnlockableCells();

        if (currentClub == null)
            return;

        // Get all unlockable body parts for this club from BodyPartsSelector
        SO_BodyPart[] clubUnlockables = GetUnlockablesForClub(currentClub.clubID);

        // Show/hide no unlockables message
        if (noUnlockablesMessage != null)
        {
            noUnlockablesMessage.SetActive(clubUnlockables.Length == 0);
        }

        if (clubUnlockables.Length == 0)
        {
            Debug.Log($"ClubDetailPanelUI: No unlockables found for club {currentClub.clubName}");
            return;
        }

        // Create cells for each unlockable
        foreach (SO_BodyPart bodyPart in clubUnlockables)
        {
            if (bodyPart == null)
                continue;

            // Check if user has unlocked this item
            bool isUnlocked = IsItemUnlocked(bodyPart.unlockableID);

            UnlockableItemCell cell = Instantiate(unlockableItemCellPrefab, unlockablesGridContent);
            cell.Initialize(bodyPart, isUnlocked);

            activeUnlockableCells.Add(cell);
        }

        // Scroll to top
        if (unlockablesScrollRect != null)
        {
            Canvas.ForceUpdateCanvases();
            unlockablesScrollRect.verticalNormalizedPosition = 1f;
        }

        Debug.Log($"ClubDetailPanelUI: Displaying {activeUnlockableCells.Count} unlockable items");
    }

    /// <summary>
    /// Get all unlockable body parts for a specific club from BodyPartsSelector
    /// </summary>
    private SO_BodyPart[] GetUnlockablesForClub(string clubID)
    {
        List<SO_BodyPart> unlockables = new List<SO_BodyPart>();

        if (bodyPartsSelector == null)
        {
            Debug.LogWarning("ClubDetailPanelUI: BodyPartsSelector not assigned!");
            return unlockables.ToArray();
        }

        // Get all body part selections from the existing system
        BodyPartSelection[] selections = bodyPartsSelector.GetAllBodyPartSelections();

        if (selections == null || selections.Length == 0)
        {
            Debug.LogWarning("ClubDetailPanelUI: No body part selections found in BodyPartsSelector");
            return unlockables.ToArray();
        }

        // Iterate through all body part categories (Body, Hair, Torso, Legs)
        foreach (BodyPartSelection selection in selections)
        {
            if (selection == null || selection.bodyPartOptions == null)
                continue;

            // Check each body part option in this category
            foreach (SO_BodyPart bodyPart in selection.bodyPartOptions)
            {
                if (bodyPart == null)
                    continue;

                // Add if it's unlockable and belongs to this club
                if (bodyPart.isUnlockable && bodyPart.clubID == clubID)
                {
                    unlockables.Add(bodyPart);
                }
            }
        }

        return unlockables.ToArray();
    }

    /// <summary>
    /// Check if an item is unlocked for the current user
    /// </summary>
    private bool IsItemUnlocked(string unlockableID)
    {
        // Items that aren't unlockable (base items) are always "unlocked"
        if (string.IsNullOrEmpty(unlockableID))
            return true;

        // Check with UnlockableItemsManager
        if (UnlockableItemsManager.Instance != null)
        {
            return UnlockableItemsManager.Instance.IsItemUnlocked(unlockableID);
        }

        // Fallback if manager not available
        Debug.LogWarning("ClubDetailPanelUI: UnlockableItemsManager not found, assuming item is locked");
        return false;
    }

    private void OnWebsiteButtonClicked()
    {
        if (currentClub != null && !string.IsNullOrEmpty(currentClub.websiteURL))
        {
            Debug.Log($"Opening website: {currentClub.websiteURL}");
            Application.OpenURL(currentClub.websiteURL);
        }
    }

    /// <summary>
    /// Close the detail panel and return to club grid
    /// </summary>
    public void CloseDetailPanel()
    {
        // Clear unlockables
        ClearUnlockableCells();

        // Re-enable club grid panel
        if (clubPanelUI != null)
        {
            clubPanelUI.gameObject.SetActive(true);
        }

        // Hide detail panel
        gameObject.SetActive(false);

        currentClub = null;
    }

    private void ClearUnlockableCells()
    {
        foreach (UnlockableItemCell cell in activeUnlockableCells)
        {
            if (cell != null)
            {
                Destroy(cell.gameObject);
            }
        }
        activeUnlockableCells.Clear();
    }

    private void OnDestroy()
    {
        // Cleanup
        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(CloseDetailPanel);
        }

        if (websiteButton != null)
        {
            websiteButton.onClick.RemoveListener(OnWebsiteButtonClicked);
        }
    }
}