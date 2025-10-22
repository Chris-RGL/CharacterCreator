using UnityEngine;
using UnityEngine.UI;
using System;

public class ClubCell : MonoBehaviour
{
    // ~~ Individual club grid cell for club selection

    [SerializeField] private Image logoDisplay;
    [SerializeField] private Text clubNameText;
    [SerializeField] private Button cellButton;

    [Header("Visual Feedback (Optional)")]
    [SerializeField] private Image selectionHighlight;
    [SerializeField] private Color hoverColor = new Color(1f, 1f, 1f, 0.1f);
    [SerializeField] private Color normalColor = new Color(1f, 1f, 1f, 0f);

    private SO_Club club;
    private bool isSelected = false;

    public event Action<SO_Club> OnClubCellClicked;

    private void OnEnable()
    {
        if (cellButton != null)
            cellButton.onClick.AddListener(HandleClick);
    }

    private void OnDisable()
    {
        if (cellButton != null)
            cellButton.onClick.RemoveListener(HandleClick);
    }

    /// <summary>
    /// Initialize the club cell with club data
    /// </summary>
    public void Initialize(SO_Club clubData)
    {
        club = clubData;

        if (club == null)
        {
            Debug.LogError("ClubCell: Attempted to initialize with null club data");
            return;
        }

        // Set club logo
        if (logoDisplay != null && club.clubLogo != null)
        {
            logoDisplay.sprite = club.clubLogo;
            logoDisplay.enabled = true;
        }
        else
        {
            if (logoDisplay != null)
                logoDisplay.enabled = false;
            Debug.LogWarning($"ClubCell: Missing logo for club {club.clubName}");
        }

        // Set club name
        if (clubNameText != null)
        {
            clubNameText.text = club.clubName;
        }

        // Reset selection state
        SetSelected(false);
    }

    private void HandleClick()
    {
        if (club != null)
        {
            Debug.Log($"Club cell clicked: {club.clubName}");
            OnClubCellClicked?.Invoke(club);
        }
    }

    /// <summary>
    /// Set visual selection state (for future use)
    /// </summary>
    public void SetSelected(bool selected)
    {
        isSelected = selected;

        if (selectionHighlight != null)
        {
            selectionHighlight.color = selected ? hoverColor : normalColor;
        }
    }

    /// <summary>
    /// Get the club data this cell represents
    /// </summary>
    public SO_Club GetClub()
    {
        return club;
    }
}