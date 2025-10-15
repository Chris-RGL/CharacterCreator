using UnityEngine;
using UnityEngine.UI;

public class TooltipManager : MonoBehaviour
{
    public static TooltipManager _instance;

    [SerializeField] private Image tooltipImage; // Your tooltip UI panel/image
    [SerializeField] private RectTransform tooltipRectTransform; // RectTransform of the tooltip
    [SerializeField] private Canvas canvas; // Reference to your Canvas
    [SerializeField] private Vector2 tooltipOffset = new Vector2(15f, -15f); // Offset from cursor

    private bool isTooltipActive = false;

    private void Awake()
    {
        if (_instance == null)
        {
            _instance = this;

            // Auto-assign canvas if not already assigned
            if (canvas == null)
            {
                canvas = GetComponentInParent<Canvas>();
            }
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Update()
    {
        if (isTooltipActive)
        {
            UpdateTooltipPosition();
        }
    }

    public void SetAndShowToolTip(string message)
    {
        if (tooltipImage != null)
        {
            // Set the tooltip text if you have a Text component
            Text tooltipText = tooltipImage.GetComponentInChildren<Text>();
            if (tooltipText != null)
            {
                tooltipText.text = message;
            }
            else
            {
                Debug.LogWarning("No Text component found in tooltip children!");
            }

            tooltipImage.gameObject.SetActive(true);
            isTooltipActive = true;
            Debug.Log("Tooltip shown at position: " + Input.mousePosition);
            UpdateTooltipPosition(); // Set initial position
        }
        else
        {
            Debug.LogError("Tooltip Image is not assigned in TooltipManager!");
        }
    }

    public void HideToolTip()
    {
        if (tooltipImage != null)
        {
            tooltipImage.gameObject.SetActive(false);
            isTooltipActive = false;
        }
    }

    private void UpdateTooltipPosition()
    {
        Vector2 mousePos = Input.mousePosition;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvas.GetComponent<RectTransform>(),
            mousePos,
            canvas.GetComponent<Canvas>().worldCamera,
            out Vector2 localPoint
        );

        tooltipRectTransform.anchoredPosition = localPoint + tooltipOffset;
    }
}