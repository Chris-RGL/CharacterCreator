using UnityEngine;
using UnityEngine.UI;

public class PublicShowcaseViewerUI : MonoBehaviour
{
    public static PublicShowcaseViewerUI Instance;

    [Header("UI References")]
    [SerializeField] private Text userEmailText;
    [SerializeField] private Button closeButton;

    [Header("Pedestal References")]
    [SerializeField] private PublicShowcasePedestalDisplay leftPedestal;
    [SerializeField] private PublicShowcasePedestalDisplay centerPedestal;
    [SerializeField] private PublicShowcasePedestalDisplay rightPedestal;

    private PublicShowcaseData currentShowcaseData;
    private bool isInitialized = false;


    private void Awake()
    {
        if (isInitialized) return;

        if (Instance == null)
        {
            Instance = this;
            isInitialized = true;
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
        }
    }

    private void OnEnable()
    {
        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(CloseViewer);
            closeButton.onClick.AddListener(CloseViewer);
        }
    }

    private void OnDisable()
    {
        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(CloseViewer);
        }
    }

    public void OpenViewer(PublicShowcaseData data)
    {
        if (data == null)
        {
            Debug.LogError("Cannot open viewer: data is null");
            return;
        }

        currentShowcaseData = data;

        gameObject.SetActive(true);

        // Display user info
        if (userEmailText != null)
        {
            string displayEmail = string.IsNullOrEmpty(data.userEmail) ? "Unknown User" : data.userEmail;
            userEmailText.text = $"{displayEmail}'s Showcase";
        }

        // Display each pedestal
        DisplayPedestal(leftPedestal, data.leftPedestal, data);
        DisplayPedestal(centerPedestal, data.centerPedestal, data);
        DisplayPedestal(rightPedestal, data.rightPedestal, data);

    }

    public void CloseViewer()
    {
        currentShowcaseData = null;
        gameObject.SetActive(false);
    }

    private void DisplayPedestal(PublicShowcasePedestalDisplay pedestal, ShowcasePedestalData pedestalData, PublicShowcaseData showcaseData)
    {
        if (pedestal == null)
        {
            Debug.LogWarning("Pedestal display component is null");
            return;
        }

        if (pedestalData == null || !pedestalData.hasOutfit)
        {
            pedestal.ShowEmpty();
            return;
        }

        // Get the outfit data
        SavedOutfitData outfitData = showcaseData.GetOutfitByIndex(pedestalData.assignedOutfitIndex);

        if (outfitData == null)
        {
            pedestal.ShowEmpty();
            return;
        }

        // Display the outfit
        pedestal.DisplayOutfit(outfitData);
    }

    private void OnDestroy()
    {
        if (closeButton != null)
        {
            closeButton.onClick.RemoveListener(CloseViewer);
        }
    }
}