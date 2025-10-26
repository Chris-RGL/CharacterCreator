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

        // CRITICAL FIX: Wait for Firebase data to load before populating
        StartCoroutine(WaitForDataAndPopulate());
    }

    /// <summary>
    /// Wait for Firebase data to load, then populate the panel
    /// </summary>
    private System.Collections.IEnumerator WaitForDataAndPopulate()
    {
        Debug.Log("ClubDetailPanelUI: Starting wait for Firebase data...");

        // Wait up to 5 seconds for data to load
        float timeout = 5f;
        float elapsed = 0f;
        int checkCount = 0;

        while (elapsed < timeout)
        {
            checkCount++;

            // Check if both managers are ready
            bool firebaseExists = FirebaseDataManager.Instance != null;
            bool firebaseReady = firebaseExists && FirebaseDataManager.Instance.IsDataLoaded();
            bool unlockableManagerExists = UnlockableItemsManager.Instance != null;
            bool unlockableManagerReady = unlockableManagerExists && UnlockableItemsManager.Instance.IsFirebaseDataLoaded();

            // Log detailed status every 30 checks (~0.5 seconds)
            if (checkCount % 30 == 0)
            {
                Debug.Log($"ClubDetailPanelUI: Waiting... Firebase: {(firebaseExists ? (firebaseReady ? "READY" : "NOT READY") : "NULL")}, " +
                         $"UnlockableManager: {(unlockableManagerExists ? (unlockableManagerReady ? "READY" : "NOT READY") : "NULL")} " +
                         $"(elapsed: {elapsed:F1}s)");
            }

            if (firebaseReady && unlockableManagerReady)
            {
                Debug.Log("ClubDetailPanelUI: Firebase data loaded, populating panel");
                break;
            }

            // Wait a frame and try again
            yield return null;
            elapsed += Time.deltaTime;
        }

        if (elapsed >= timeout)
        {
            bool firebaseExists = FirebaseDataManager.Instance != null;
            bool firebaseReady = firebaseExists && FirebaseDataManager.Instance.IsDataLoaded();
            bool unlockableManagerExists = UnlockableItemsManager.Instance != null;
            bool unlockableManagerReady = unlockableManagerExists && UnlockableItemsManager.Instance.IsFirebaseDataLoaded();

            Debug.LogWarning($"ClubDetailPanelUI: Timeout waiting for Firebase data. Populating anyway (items may show as locked). " +
                           $"Final status - Firebase: {(firebaseExists ? (firebaseReady ? "READY" : "NOT READY") : "NULL")}, " +
                           $"UnlockableManager: {(unlockableManagerExists ? (unlockableManagerReady ? "READY" : "NOT READY") : "NULL")}");
        }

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
    /// IMPORTANT: This returns ALL items for the club (both locked and unlocked)
    /// The visual lock state is handled by UnlockableItemCell
    /// </summary>
    private SO_BodyPart[] GetUnlockablesForClub(string clubID)
    {
        List<SO_BodyPart> unlockables = new List<SO_BodyPart>();

        if (bodyPartsSelector == null)
        {
            Debug.LogWarning("ClubDetailPanelUI: BodyPartsSelector not assigned!");
            return unlockables.ToArray();
        }

        // CRITICAL FIX: Use GetAllBodyPartSelectionsUnfiltered() to get ALL body parts
        // including locked ones. The regular GetAllBodyPartSelections() filters out locked items.
        BodyPartSelection[] selections = bodyPartsSelector.GetAllBodyPartSelectionsUnfiltered();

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
                // Don't check unlock status here - we want to show ALL items
                if (bodyPart.isUnlockable && bodyPart.clubID == clubID)
                {
                    unlockables.Add(bodyPart);
                }
            }
        }

        Debug.Log($"ClubDetailPanelUI: Found {unlockables.Count} total items for club {clubID}");
        return unlockables.ToArray();
    }

    /// <summary>
    /// Check if an item is unlocked for the current user
    /// </summary>
    private bool IsItemUnlocked(string unlockableID)
    {
        // Items that aren't unlockable (base items) are always "unlocked"
        if (string.IsNullOrEmpty(unlockableID))
        {
            return true;
        }

        // CRITICAL: Check if UnlockableItemsManager exists
        if (UnlockableItemsManager.Instance == null)
        {
            Debug.LogError("ClubDetailPanelUI: UnlockableItemsManager.Instance is NULL! Cannot check unlock status.");
            return false;
        }

        // CRITICAL: Check if Firebase data has been loaded
        if (!UnlockableItemsManager.Instance.IsFirebaseDataLoaded())
        {
            Debug.LogWarning($"ClubDetailPanelUI: Firebase data not loaded yet when checking '{unlockableID}'. Assuming locked.");
            return false;
        }

        // Check unlock status
        bool isUnlocked = UnlockableItemsManager.Instance.IsItemUnlocked(unlockableID);

        // Debug log for verification
        Debug.Log($"ClubDetailPanelUI: Item '{unlockableID}' unlock status = {isUnlocked}");

        return isUnlocked;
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

    /// <summary>
    /// Refresh the unlockables display (useful if unlock status changes)
    /// </summary>
    public void RefreshUnlockables()
    {
        if (currentClub != null && gameObject.activeInHierarchy)
        {
            Debug.Log("ClubDetailPanelUI: Refreshing unlockables display");
            PopulateUnlockables();
        }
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