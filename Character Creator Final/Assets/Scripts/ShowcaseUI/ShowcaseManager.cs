using UnityEngine;
using UnityEngine.UI;

public class ShowcaseManager : MonoBehaviour
{
    public static ShowcaseManager Instance;

    [Header("UI References")]
    [SerializeField] private GameObject showcasePanel;
    [SerializeField] private Button closeButton;
    [SerializeField] private OutfitInventoryUI outfitInventoryUI; // Reuse existing system

    [Header("Pedestals")]
    [SerializeField] private ShowcasePedestal leftPedestal;
    [SerializeField] private ShowcasePedestal centerPedestal;
    [SerializeField] private ShowcasePedestal rightPedestal;

    // Track which pedestal is being edited
    private ShowcasePedestal currentEditingPedestal;

    // Flag to know we're in showcase mode
    private bool isShowcaseMode = false;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        SetupButtons();

        // Initialize pedestals with their positions (0=left, 1=center, 2=right)
        if (leftPedestal != null) leftPedestal.Initialize(0);
        if (centerPedestal != null) centerPedestal.Initialize(1);
        if (rightPedestal != null) rightPedestal.Initialize(2);

        // Subscribe to pedestal click events
        if (leftPedestal != null) leftPedestal.OnPedestalClicked += HandlePedestalClicked;
        if (centerPedestal != null) centerPedestal.OnPedestalClicked += HandlePedestalClicked;
        if (rightPedestal != null) rightPedestal.OnPedestalClicked += HandlePedestalClicked;

        // Start with showcase closed
        if (showcasePanel != null)
        {
            showcasePanel.SetActive(false);
        }
    }

    private void SetupButtons()
    {
        if (closeButton != null)
        {
            closeButton.onClick.AddListener(CloseShowcase);
        }
    }

    public void OpenShowcase()
    {
        if (showcasePanel != null)
        {
            showcasePanel.SetActive(true);
        }

        // Check if user has any saved outfits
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

        // Reset showcase mode
        isShowcaseMode = false;

        // Close outfit inventory if it's open
        if (outfitInventoryUI != null && outfitInventoryUI.gameObject.activeSelf)
        {
            outfitInventoryUI.CloseInventory();
        }
    }

    private void HandlePedestalClicked(ShowcasePedestal pedestal)
    {
        // Check if there are any saved outfits
        if (OutfitManager.Instance == null || OutfitManager.Instance.GetOutfitCount() == 0)
        {
            if (LogManager.Instance != null)
            {
                LogManager.Instance.ShowWarningText("No saved outfits available!");
            }
            return;
        }

        // Store which pedestal is being edited
        currentEditingPedestal = pedestal;

        // Set showcase mode flag
        isShowcaseMode = true;

        // Open the existing OutfitInventoryUI
        if (outfitInventoryUI != null)
        {
            outfitInventoryUI.OpenInventory();
        }
    }

    // This should be called by OutfitCell when an outfit is clicked in showcase mode
    public void HandleOutfitSelectedForShowcase(int outfitIndex)
    {
        if (!isShowcaseMode) return;

        if (currentEditingPedestal != null && OutfitManager.Instance != null)
        {
            // Get the outfit data
            OutfitData outfit = OutfitManager.Instance.GetAllOutfits()[outfitIndex];

            // Assign it to the pedestal
            currentEditingPedestal.AssignOutfit(outfit, outfitIndex);

            Debug.Log($"Assigned {outfit.outfitName} to pedestal {currentEditingPedestal.GetPedestalPosition()}");

            // Close the outfit inventory
            if (outfitInventoryUI != null)
            {
                outfitInventoryUI.CloseInventory();
            }
        }

        // Clear the current editing reference and reset mode
        currentEditingPedestal = null;
        isShowcaseMode = false;
    }

    public bool IsShowcaseMode()
    {
        return isShowcaseMode;
    }

    private void OnDestroy()
    {
        // Unsubscribe from events
        if (leftPedestal != null) leftPedestal.OnPedestalClicked -= HandlePedestalClicked;
        if (centerPedestal != null) centerPedestal.OnPedestalClicked -= HandlePedestalClicked;
        if (rightPedestal != null) rightPedestal.OnPedestalClicked -= HandlePedestalClicked;

        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(CloseShowcase);
        }
    }
}