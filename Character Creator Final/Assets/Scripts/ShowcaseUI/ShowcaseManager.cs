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
    }

    private void SetupButtons()
    {
        if (closeButton != null)
        {
            closeButton.onClick.AddListener(CloseShowcase);
        }
    }

    // CRITICAL FIX: Just like OutfitInventoryUI, refresh when panel opens!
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

        // CRITICAL FIX: Refresh pedestals when opening, just like OutfitInventoryUI does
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

    public void HandleOutfitSelectedForShowcase(int outfitIndex)
    {
        if (!isShowcaseMode) return;

        if (currentEditingPedestal != null && OutfitManager.Instance != null)
        {
            OutfitData outfit = OutfitManager.Instance.GetAllOutfits()[outfitIndex];
            currentEditingPedestal.AssignOutfit(outfit, outfitIndex);

            Debug.Log($"Assigned {outfit.outfitName} to pedestal {currentEditingPedestal.GetPedestalPosition()}");

            if (outfitInventoryUI != null)
            {
                outfitInventoryUI.CloseInventory();
            }

            // Save to Firebase
            SavePedestalsToFirebase();
        }

        currentEditingPedestal = null;
        isShowcaseMode = false;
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

            FirebaseDataManager.Instance.UpdateShowcasePedestals(leftData, centerData, rightData);
        }
    }

    /// <summary>
    /// Load pedestal assignments from Firebase (called by FirebaseDataManager)
    /// </summary>
    public void LoadPedestalData(ShowcasePedestalData leftData, ShowcasePedestalData centerData, ShowcasePedestalData rightData)
    {
        Debug.Log("ShowcaseManager: LoadPedestalData called - storing pending data");

        // Store the data to apply when panel opens (like OutfitInventoryUI does)
        pendingLeftData = leftData;
        pendingCenterData = centerData;
        pendingRightData = rightData;
        hasPendingData = true;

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
    /// CRITICAL FIX: Refresh pedestal displays (called when panel opens, just like OutfitInventoryUI)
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
            Debug.Log("ShowcaseManager: No outfits available to display");
            return;
        }

        Debug.Log($"ShowcaseManager: Refreshing pedestals with {allOutfits.Count} available outfits");

        // Apply left pedestal
        if (pendingLeftData.hasOutfit && pendingLeftData.assignedOutfitIndex >= 0 && pendingLeftData.assignedOutfitIndex < allOutfits.Count)
        {
            Debug.Log($"Refreshing left pedestal with outfit '{allOutfits[pendingLeftData.assignedOutfitIndex].outfitName}'");
            leftPedestal.AssignOutfit(allOutfits[pendingLeftData.assignedOutfitIndex], pendingLeftData.assignedOutfitIndex);
        }

        // Apply center pedestal
        if (pendingCenterData.hasOutfit && pendingCenterData.assignedOutfitIndex >= 0 && pendingCenterData.assignedOutfitIndex < allOutfits.Count)
        {
            Debug.Log($"Refreshing center pedestal with outfit '{allOutfits[pendingCenterData.assignedOutfitIndex].outfitName}'");
            centerPedestal.AssignOutfit(allOutfits[pendingCenterData.assignedOutfitIndex], pendingCenterData.assignedOutfitIndex);
        }

        // Apply right pedestal
        if (pendingRightData.hasOutfit && pendingRightData.assignedOutfitIndex >= 0 && pendingRightData.assignedOutfitIndex < allOutfits.Count)
        {
            Debug.Log($"Refreshing right pedestal with outfit '{allOutfits[pendingRightData.assignedOutfitIndex].outfitName}'");
            rightPedestal.AssignOutfit(allOutfits[pendingRightData.assignedOutfitIndex], pendingRightData.assignedOutfitIndex);
        }

        Debug.Log("ShowcaseManager: Finished refreshing pedestal displays");
    }

    private void OnDestroy()
    {
        if (leftPedestal != null) leftPedestal.OnPedestalClicked -= HandlePedestalClicked;
        if (centerPedestal != null) centerPedestal.OnPedestalClicked -= HandlePedestalClicked;
        if (rightPedestal != null) rightPedestal.OnPedestalClicked -= HandlePedestalClicked;

        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(CloseShowcase);
        }
    }
}