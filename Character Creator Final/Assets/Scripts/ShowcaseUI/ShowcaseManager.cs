using UnityEngine;
using UnityEngine.UI;

public class ShowcaseManager : MonoBehaviour
{
    public static ShowcaseManager Instance;

    [Header("UI References")]
    [SerializeField] private GameObject showcasePanel;
    [SerializeField] private Button closeButton;
    [SerializeField] private OutfitInventoryUI outfitInventoryUI;

    [Header("Pedestals")]
    [SerializeField] private ShowcasePedestal leftPedestal;
    [SerializeField] private ShowcasePedestal centerPedestal;
    [SerializeField] private ShowcasePedestal rightPedestal;

    private ShowcasePedestal currentEditingPedestal;
    private bool isShowcaseMode = false;

    // Store pedestal data to reapply when panel opens
    private ShowcasePedestalData pendingLeftData;
    private ShowcasePedestalData pendingCenterData;
    private ShowcasePedestalData pendingRightData;
    private bool hasPendingData = false;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        SetupButtons();

        // Initialize pedestals
        if (leftPedestal != null) leftPedestal.Initialize(0);
        if (centerPedestal != null) centerPedestal.Initialize(1);
        if (rightPedestal != null) rightPedestal.Initialize(2);

        // Subscribe to pedestal click events
        if (leftPedestal != null) leftPedestal.OnPedestalClicked += HandlePedestalClicked;
        if (centerPedestal != null) centerPedestal.OnPedestalClicked += HandlePedestalClicked;
        if (rightPedestal != null) rightPedestal.OnPedestalClicked += HandlePedestalClicked;

        // Subscribe to pedestal clear events (user clicking clear button)
        if (leftPedestal != null) leftPedestal.OnPedestalCleared += HandlePedestalCleared;
        if (centerPedestal != null) centerPedestal.OnPedestalCleared += HandlePedestalCleared;
        if (rightPedestal != null) rightPedestal.OnPedestalCleared += HandlePedestalCleared;
    }

    private void Start()
    {
        // Subscribe to OutfitManager's OnOutfitsLoaded event
        // This will refresh pedestals when outfits are added/deleted
        if (OutfitManager.Instance != null)
        {
            OutfitManager.Instance.OnOutfitsLoaded += HandleOutfitsChanged;
            Debug.Log("ShowcaseManager: Subscribed to OutfitManager.OnOutfitsLoaded");
        }
        else
        {
            Debug.LogWarning("ShowcaseManager: OutfitManager.Instance is null in Start()");
        }
    }

    private void SetupButtons()
    {
        if (closeButton != null)
        {
            closeButton.onClick.AddListener(CloseShowcase);
        }
    }

    private void OnEnable()
    {
        // If we have pending data, apply it now that the panel is active
        if (hasPendingData)
        {
            Debug.Log("ShowcaseManager: Panel enabled, refreshing pedestal displays");
            RefreshPedestalDisplays();
        }
    }

    public void OpenShowcase()
    {
        if (showcasePanel != null)
        {
            showcasePanel.SetActive(true);
        }

        // Refresh pedestals when opening
        if (hasPendingData)
        {
            Debug.Log("ShowcaseManager: OpenShowcase called, refreshing pedestals");
            RefreshPedestalDisplays();
        }

        if (OutfitManager.Instance != null && OutfitManager.Instance.GetOutfitCount() == 0)
        {
            if (LogManager.Instance != null)
            {
                LogManager.Instance.ShowWarningText("No saved outfits! Save some outfits first.");
            }
            Debug.LogWarning("No saved outfits available for showcase.");
        }
    }

    public void CloseShowcase()
    {
        if (showcasePanel != null)
        {
            showcasePanel.SetActive(false);
        }

        isShowcaseMode = false;

        if (outfitInventoryUI != null && outfitInventoryUI.gameObject.activeSelf)
        {
            outfitInventoryUI.CloseInventory();
        }
    }

    private void HandlePedestalClicked(ShowcasePedestal pedestal)
    {
        if (OutfitManager.Instance == null || OutfitManager.Instance.GetOutfitCount() == 0)
        {
            if (LogManager.Instance != null)
            {
                LogManager.Instance.ShowWarningText("No saved outfits available!");
            }
            return;
        }

        currentEditingPedestal = pedestal;
        isShowcaseMode = true;

        if (outfitInventoryUI != null)
        {
            outfitInventoryUI.OpenInventory();
        }
    }

    /// <summary>
    /// Handler for when user clicks the clear button on a pedestal
    /// </summary>
    private void HandlePedestalCleared(ShowcasePedestal pedestal)
    {
        Debug.Log($"Pedestal {pedestal.GetPedestalPosition()} cleared, saving to Firebase");
        SavePedestalsToFirebase();
    }

    public void HandleOutfitSelectedForShowcase(int outfitIndex)
    {
        if (!isShowcaseMode) return;

        if (currentEditingPedestal != null && OutfitManager.Instance != null)
        {
            var allOutfits = OutfitManager.Instance.GetAllOutfits();

            // Validate the outfit index
            if (outfitIndex >= 0 && outfitIndex < allOutfits.Count)
            {
                OutfitData outfit = allOutfits[outfitIndex];
                currentEditingPedestal.AssignOutfit(outfit, outfitIndex);

                Debug.Log($"Assigned {outfit.outfitName} to pedestal {currentEditingPedestal.GetPedestalPosition()}");

                // Save to Firebase
                SavePedestalsToFirebase();
            }
            else
            {
                Debug.LogError($"Invalid outfit index {outfitIndex}, total outfits: {allOutfits.Count}");
            }

            if (outfitInventoryUI != null)
            {
                outfitInventoryUI.CloseInventory();
            }
        }

        currentEditingPedestal = null;
        isShowcaseMode = false;
    }

    /// <summary>
    /// Called when outfits are added/deleted
    /// </summary>
    private void HandleOutfitsChanged()
    {
        Debug.Log("ShowcaseManager: Outfits changed, validating pedestal assignments");

        if (!hasPendingData) return;

        // Validate and refresh pedestals to handle deleted outfits
        ValidateAndRefreshPedestals();
    }

    /// <summary>
    /// Validate pedestal indices after outfit changes
    /// ✨ FIX: Use ClearPedestalSilent() to avoid triggering save during validation
    /// </summary>
    private void ValidateAndRefreshPedestals()
    {
        if (OutfitManager.Instance == null) return;

        var allOutfits = OutfitManager.Instance.GetAllOutfits();
        int outfitCount = allOutfits.Count;
        bool needsSave = false;

        Debug.Log($"Validating pedestals with {outfitCount} outfits available");

        // Validate left pedestal
        if (pendingLeftData.hasOutfit)
        {
            if (pendingLeftData.assignedOutfitIndex >= outfitCount || pendingLeftData.assignedOutfitIndex < 0)
            {
                Debug.LogWarning($"Left pedestal index {pendingLeftData.assignedOutfitIndex} is invalid, clearing");
                pendingLeftData.hasOutfit = false;
                pendingLeftData.assignedOutfitIndex = -1;
                leftPedestal.ClearPedestalSilent(); // ✨ SILENT CLEAR
                needsSave = true;
            }
        }

        // Validate center pedestal
        if (pendingCenterData.hasOutfit)
        {
            if (pendingCenterData.assignedOutfitIndex >= outfitCount || pendingCenterData.assignedOutfitIndex < 0)
            {
                Debug.LogWarning($"Center pedestal index {pendingCenterData.assignedOutfitIndex} is invalid, clearing");
                pendingCenterData.hasOutfit = false;
                pendingCenterData.assignedOutfitIndex = -1;
                centerPedestal.ClearPedestalSilent(); // ✨ SILENT CLEAR
                needsSave = true;
            }
        }

        // Validate right pedestal
        if (pendingRightData.hasOutfit)
        {
            if (pendingRightData.assignedOutfitIndex >= outfitCount || pendingRightData.assignedOutfitIndex < 0)
            {
                Debug.LogWarning($"Right pedestal index {pendingRightData.assignedOutfitIndex} is invalid, clearing");
                pendingRightData.hasOutfit = false;
                pendingRightData.assignedOutfitIndex = -1;
                rightPedestal.ClearPedestalSilent(); // ✨ SILENT CLEAR
                needsSave = true;
            }
        }

        // If any pedestals were cleared due to invalid indices, save to Firebase
        if (needsSave)
        {
            Debug.Log("ValidateAndRefreshPedestals: Saving cleared pedestals to Firebase");
            SavePedestalsToFirebase();
        }

        // Refresh the displays if the panel is active
        if (showcasePanel != null && showcasePanel.activeSelf)
        {
            RefreshPedestalDisplays();
        }
    }

    public bool IsShowcaseMode()
    {
        return isShowcaseMode;
    }

    // ===== FIREBASE INTEGRATION =====

    /// <summary>
    /// Save current pedestal assignments to Firebase
    /// </summary>
    private void SavePedestalsToFirebase()
    {
        if (FirebaseDataManager.Instance != null && FirebaseDataManager.Instance.IsDataLoaded())
        {
            ShowcasePedestalData leftData = new ShowcasePedestalData(
                leftPedestal.GetAssignedOutfitIndex(),
                leftPedestal.HasOutfit()
            );

            ShowcasePedestalData centerData = new ShowcasePedestalData(
                centerPedestal.GetAssignedOutfitIndex(),
                centerPedestal.HasOutfit()
            );

            ShowcasePedestalData rightData = new ShowcasePedestalData(
                rightPedestal.GetAssignedOutfitIndex(),
                rightPedestal.HasOutfit()
            );

            // Update pending data to match current state
            pendingLeftData = leftData;
            pendingCenterData = centerData;
            pendingRightData = rightData;

            FirebaseDataManager.Instance.UpdateShowcasePedestals(leftData, centerData, rightData);

            Debug.Log($"Saved pedestals: Left={leftData.assignedOutfitIndex}/{leftData.hasOutfit}, " +
                     $"Center={centerData.assignedOutfitIndex}/{centerData.hasOutfit}, " +
                     $"Right={rightData.assignedOutfitIndex}/{rightData.hasOutfit}");
        }
    }

    /// <summary>
    /// Load pedestal assignments from Firebase (called by FirebaseDataManager)
    /// </summary>
    public void LoadPedestalData(ShowcasePedestalData leftData, ShowcasePedestalData centerData, ShowcasePedestalData rightData)
    {
        Debug.Log($"ShowcaseManager: LoadPedestalData called - Left={leftData.assignedOutfitIndex}/{leftData.hasOutfit}, " +
                 $"Center={centerData.assignedOutfitIndex}/{centerData.hasOutfit}, " +
                 $"Right={rightData.assignedOutfitIndex}/{rightData.hasOutfit}");

        // Store the data to apply when panel opens
        pendingLeftData = leftData;
        pendingCenterData = centerData;
        pendingRightData = rightData;
        hasPendingData = true;

        // ✨ FIX: Only validate if outfits are already loaded
        // Don't validate immediately after loading from Firebase
        // Let RefreshPedestalDisplays handle it when the panel opens
        if (OutfitManager.Instance != null && OutfitManager.Instance.GetOutfitCount() > 0)
        {
            Debug.Log("ShowcaseManager: Outfits already loaded, validating now");
            ValidateAndRefreshPedestals();
        }
        else
        {
            Debug.Log("ShowcaseManager: Outfits not loaded yet, will validate when they are");
        }

        // If the panel is already active, refresh now
        if (showcasePanel != null && showcasePanel.activeSelf)
        {
            Debug.Log("ShowcaseManager: Panel already active, refreshing immediately");
            RefreshPedestalDisplays();
        }
        else
        {
            Debug.Log("ShowcaseManager: Panel not active, will refresh when opened");
        }
    }

    /// <summary>
    /// Refresh pedestal displays (called when panel opens)
    /// ✨ FIX: Use ClearPedestalSilent() instead of ClearPedestal()
    /// </summary>
    private void RefreshPedestalDisplays()
    {
        if (!hasPendingData)
        {
            Debug.Log("ShowcaseManager: No pending data to refresh");
            return;
        }

        if (OutfitManager.Instance == null)
        {
            Debug.LogWarning("ShowcaseManager: OutfitManager not available, cannot refresh pedestals");
            return;
        }

        var allOutfits = OutfitManager.Instance.GetAllOutfits();

        if (allOutfits.Count == 0)
        {
            Debug.Log("ShowcaseManager: No outfits available to display, clearing all pedestals silently");
            leftPedestal.ClearPedestalSilent(); // ✨ SILENT CLEAR
            centerPedestal.ClearPedestalSilent(); // ✨ SILENT CLEAR
            rightPedestal.ClearPedestalSilent(); // ✨ SILENT CLEAR
            return;
        }

        Debug.Log($"ShowcaseManager: Refreshing pedestals with {allOutfits.Count} available outfits");

        // Apply left pedestal
        if (pendingLeftData.hasOutfit && pendingLeftData.assignedOutfitIndex >= 0 && pendingLeftData.assignedOutfitIndex < allOutfits.Count)
        {
            Debug.Log($"Refreshing left pedestal with outfit '{allOutfits[pendingLeftData.assignedOutfitIndex].outfitName}' (index {pendingLeftData.assignedOutfitIndex})");
            leftPedestal.AssignOutfit(allOutfits[pendingLeftData.assignedOutfitIndex], pendingLeftData.assignedOutfitIndex);
        }
        else
        {
            leftPedestal.ClearPedestalSilent(); // ✨ SILENT CLEAR
        }

        // Apply center pedestal
        if (pendingCenterData.hasOutfit && pendingCenterData.assignedOutfitIndex >= 0 && pendingCenterData.assignedOutfitIndex < allOutfits.Count)
        {
            Debug.Log($"Refreshing center pedestal with outfit '{allOutfits[pendingCenterData.assignedOutfitIndex].outfitName}' (index {pendingCenterData.assignedOutfitIndex})");
            centerPedestal.AssignOutfit(allOutfits[pendingCenterData.assignedOutfitIndex], pendingCenterData.assignedOutfitIndex);
        }
        else
        {
            centerPedestal.ClearPedestalSilent(); // ✨ SILENT CLEAR
        }

        // Apply right pedestal
        if (pendingRightData.hasOutfit && pendingRightData.assignedOutfitIndex >= 0 && pendingRightData.assignedOutfitIndex < allOutfits.Count)
        {
            Debug.Log($"Refreshing right pedestal with outfit '{allOutfits[pendingRightData.assignedOutfitIndex].outfitName}' (index {pendingRightData.assignedOutfitIndex})");
            rightPedestal.AssignOutfit(allOutfits[pendingRightData.assignedOutfitIndex], pendingRightData.assignedOutfitIndex);
        }
        else
        {
            rightPedestal.ClearPedestalSilent(); // ✨ SILENT CLEAR
        }

        Debug.Log("ShowcaseManager: Finished refreshing pedestal displays");
    }

    private void OnDestroy()
    {
        // Unsubscribe from pedestal events
        if (leftPedestal != null)
        {
            leftPedestal.OnPedestalClicked -= HandlePedestalClicked;
            leftPedestal.OnPedestalCleared -= HandlePedestalCleared;
        }
        if (centerPedestal != null)
        {
            centerPedestal.OnPedestalClicked -= HandlePedestalClicked;
            centerPedestal.OnPedestalCleared -= HandlePedestalCleared;
        }
        if (rightPedestal != null)
        {
            rightPedestal.OnPedestalClicked -= HandlePedestalClicked;
            rightPedestal.OnPedestalCleared -= HandlePedestalCleared;
        }

        // Unsubscribe from OutfitManager event
        if (OutfitManager.Instance != null)
        {
            OutfitManager.Instance.OnOutfitsLoaded -= HandleOutfitsChanged;
        }

        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(CloseShowcase);
        }
    }
}