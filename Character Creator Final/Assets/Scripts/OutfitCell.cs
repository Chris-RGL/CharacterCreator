using UnityEngine;
using UnityEngine.UI;
using System;

public class OutfitCell : MonoBehaviour
{
    [SerializeField] private Text outfitNameText;
    [SerializeField] private Button loadButton;
    [SerializeField] private Button renameButton;
    [SerializeField] private Button deleteButton;
    [SerializeField] private Image backgroundImage;

    [Header("Highlight Settings")]
    [SerializeField] private Color normalColor = new Color(0.2f, 0.2f, 0.2f, 1f);
    [SerializeField] private Color hoverColor = new Color(0.3f, 0.3f, 0.3f, 1f);

    private OutfitData outfitData;
    private int outfitIndex;

    public event Action<int> OnLoadOutfit;
    public event Action<int> OnRenameOutfit;
    public event Action<int> OnDeleteOutfit;

    private void OnEnable()
    {
        if (loadButton != null)
            loadButton.onClick.AddListener(HandleLoad);

        if (renameButton != null)
            renameButton.onClick.AddListener(HandleRename);

        if (deleteButton != null)
            deleteButton.onClick.AddListener(HandleDelete);
    }

    private void OnDisable()
    {
        if (loadButton != null)
            loadButton.onClick.RemoveListener(HandleLoad);

        if (renameButton != null)
            renameButton.onClick.RemoveListener(HandleRename);

        if (deleteButton != null)
            deleteButton.onClick.RemoveListener(HandleDelete);
    }

    public void Initialize(OutfitData data, int index)
    {
        outfitData = data;
        outfitIndex = index;

        if (outfitNameText != null)
        {
            outfitNameText.text = data.outfitName;
        }

        if (backgroundImage != null)
        {
            backgroundImage.color = normalColor;
        }
    }

    private void HandleLoad()
    {
        OnLoadOutfit?.Invoke(outfitIndex);
    }

    private void HandleRename()
    {
        OnRenameOutfit?.Invoke(outfitIndex);
    }

    private void HandleDelete()
    {
        OnDeleteOutfit?.Invoke(outfitIndex);
    }

    public void UpdateName(string newName)
    {
        if (outfitNameText != null)
        {
            outfitNameText.text = newName;
        }
    }
}