using UnityEngine;
using System.Collections.Generic;

public class ShowcaseManager : MonoBehaviour
{
    public static ShowcaseManager Instance;

    [Header("Pedestal References")]
    [SerializeField] private ShowcasePedestal leftPedestal;
    [SerializeField] private ShowcasePedestal centerPedestal;
    [SerializeField] private ShowcasePedestal rightPedestal;

    [Header("UI References")]
    [SerializeField] private GameObject showcasePanel;
    [SerializeField] private OutfitInventoryUI outfitInventoryUI;

    private bool isShowcaseMode = false;
    private ShowcasePedestal selectedPedestal;
    private bool isInitialized = false;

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
        InitializePedestals();
        SubscribeToOutfitManager();
    }

    private void OnEnable()
    {
        SubscribeToOutfitManager();
    }

    private void OnDisable()
    {
        UnsubscribeFromOutfitManager();
    }

    private void SubscribeToOutfitManager()
    {
        if (OutfitManager.Instance != null)
        {
            OutfitManager.Instance.OnOutfitsLoaded -= HandleOutfitsLoaded;
            OutfitManager.Instance.OnOutfitsLoaded += HandleOutfitsLoaded;
        }
    }

    private void UnsubscribeFromOutfitManager()
    {
        if (OutfitManager.Instance != null)
        {
            OutfitManager.Instance.OnOutfitsLoaded -= HandleOutfitsLoaded;
        }
    }

    private void HandleOutfitsLoaded()
    {
        Debug.Log("ShowcaseManager: Outfits loaded/changed - refreshing pedestals");
        RefreshAllPedestals();
    }

    private void InitializePedestals()
    {
        if (isInitialized) return;

        if (leftPedestal != null)
        {
            leftPedestal.Initialize(0);
            leftPedestal.OnPedestalClicked += HandlePedestalClicked;
            leftPedestal.OnPedestalCleared += HandlePedestalCleared;
        }

        if (centerPedestal != null)
        {
            centerPedestal.Initialize(1);
            centerPedestal.OnPedestalClicked += HandlePedestalClicked;
            centerPedestal.OnPedestalCleared += HandlePedestalCleared;
        }

        if (rightPedestal != null)
        {
            rightPedestal.Initialize(2);
            rightPedestal.OnPedestalClicked += HandlePedestalClicked;
            rightPedestal.OnPedestalCleared += HandlePedestalCleared;
        }

        isInitialized = true;
        Debug.Log("ShowcaseManager: Pedestals initialized");
    }

    public void OpenShowcasePanel()
    {
        if (showcasePanel != null)
        {
            showcasePanel.SetActive(true);
        }

        RefreshAllPedestals();
    }

    public void CloseShowcasePanel()
    {
        if (showcasePanel != null)
        {
            showcasePanel.SetActive(false);
        }

        ExitShowcaseMode();
    }

    private void HandlePedestalClicked(ShowcasePedestal pedestal)
    {
        selectedPedestal = pedestal;
        EnterShowcaseMode();

        // Directly use the serialized field 'outfitInventoryUI'
        if (outfitInventoryUI != null)
        {
            outfitInventoryUI.OpenInventory();
        }
        else
        {
            // Use Debug.LogError to remind you that the reference hasn't been set
            Debug.LogError("OutfitInventoryUI reference is NOT set in the Inspector!");
        }
    }

    private void HandlePedestalCleared(ShowcasePedestal pedestal)
    {
        Debug.Log($"Pedestal {pedestal.GetPedestalPosition()} cleared - saving to Firebase");
        SavePedestalsToFirebase();
    }

    public void HandleOutfitSelectedForShowcase(int outfitIndex)
    {
        if (selectedPedestal == null)
        {
            Debug.LogError("No pedestal selected!");
            return;
        }

        if (OutfitManager.Instance == null)
        {
            Debug.LogError("OutfitManager.Instance is null!");
            return;
        }

        List<OutfitData> allOutfits = OutfitManager.Instance.GetAllOutfits();

        if (outfitIndex < 0 || outfitIndex >= allOutfits.Count)
        {
            Debug.LogError($"Invalid outfit index: {outfitIndex}");
            return;
        }

        OutfitData selectedOutfit = allOutfits[outfitIndex];
        selectedPedestal.AssignOutfit(selectedOutfit, outfitIndex);

        SavePedestalsToFirebase();

        if (outfitInventoryUI != null)
        {
            outfitInventoryUI.CloseInventory();
        }

        ExitShowcaseMode();

        if (LogManager.Instance != null)
        {
            LogManager.Instance.ShowWarningText($"Added '{selectedOutfit.outfitName}' to showcase");
        }
    }

    private void EnterShowcaseMode()
    {
        isShowcaseMode = true;
        Debug.Log("Entered showcase selection mode");
    }

    private void ExitShowcaseMode()
    {
        isShowcaseMode = false;
        selectedPedestal = null;
        Debug.Log("Exited showcase selection mode");
    }

    public bool IsShowcaseMode()
    {
        return isShowcaseMode;
    }

    private void SavePedestalsToFirebase()
    {
        if (FirebaseDataManager.Instance == null || !FirebaseDataManager.Instance.IsDataLoaded())
        {
            Debug.LogWarning("Cannot save pedestals: Firebase not ready");
            return;
        }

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

        Debug.Log("Saved showcase pedestals to Firebase");
    }

    public void LoadPedestalData(ShowcasePedestalData leftData, ShowcasePedestalData centerData, ShowcasePedestalData rightData)
    {
        if (!isInitialized)
        {
            Debug.LogWarning("Pedestals not initialized yet - deferring load");
            Invoke(nameof(RetryLoadPedestalData), 0.2f);
            return;
        }

        Debug.Log("Loading pedestal data from Firebase...");

        LoadSinglePedestal(leftPedestal, leftData);
        LoadSinglePedestal(centerPedestal, centerData);
        LoadSinglePedestal(rightPedestal, rightData);
    }

    private void RetryLoadPedestalData()
    {
        if (FirebaseDataManager.Instance != null && FirebaseDataManager.Instance.IsDataLoaded())
        {
            UserProfileData profile = FirebaseDataManager.Instance.GetCurrentProfile();
            if (profile != null)
            {
                LoadPedestalData(profile.leftPedestal, profile.centerPedestal, profile.rightPedestal);
            }
        }
    }

    private void LoadSinglePedestal(ShowcasePedestal pedestal, ShowcasePedestalData data)
    {
        if (pedestal == null)
        {
            Debug.LogWarning("Pedestal is null");
            return;
        }

        if (data == null || !data.hasOutfit)
        {
            pedestal.ClearPedestalSilent();
            return;
        }

        if (OutfitManager.Instance == null)
        {
            Debug.LogError("OutfitManager.Instance is null!");
            pedestal.ClearPedestalSilent();
            return;
        }

        List<OutfitData> allOutfits = OutfitManager.Instance.GetAllOutfits();

        if (data.assignedOutfitIndex < 0 || data.assignedOutfitIndex >= allOutfits.Count)
        {
            Debug.LogWarning($"Invalid outfit index {data.assignedOutfitIndex} for pedestal. Clearing pedestal.");
            pedestal.ClearPedestalSilent();
            return;
        }

        OutfitData outfit = allOutfits[data.assignedOutfitIndex];

        if (outfit == null || !outfit.IsValid())
        {
            Debug.LogWarning($"Outfit at index {data.assignedOutfitIndex} is invalid. Clearing pedestal.");
            pedestal.ClearPedestalSilent();
            return;
        }

        pedestal.AssignOutfit(outfit, data.assignedOutfitIndex);
        Debug.Log($"Loaded outfit '{outfit.outfitName}' to pedestal position {pedestal.GetPedestalPosition()}");
    }

    private void RefreshAllPedestals()
    {
        Debug.Log("Refreshing all pedestals...");

        if (FirebaseDataManager.Instance != null && FirebaseDataManager.Instance.IsDataLoaded())
        {
            UserProfileData profile = FirebaseDataManager.Instance.GetCurrentProfile();
            if (profile != null)
            {
                LoadSinglePedestal(leftPedestal, profile.leftPedestal);
                LoadSinglePedestal(centerPedestal, profile.centerPedestal);
                LoadSinglePedestal(rightPedestal, profile.rightPedestal);
            }
        }
    }

    private void OnDestroy()
    {
        UnsubscribeFromOutfitManager();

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
    }
}