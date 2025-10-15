using UnityEngine;
using UnityEngine.EventSystems;

public class CharacterHoverZone : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Header("Body Part Reference")]
    public SO_CharacterBody characterBody;
    public int bodyPartIndex; // 0=Body, 1=Hair, 2=Torso, 3=Legs

    [Header("Zone Info")]
    public string bodyPartTypeName = "Body"; // Body, Hair, Torso, Legs

    private void Start()
    {
        // Ensure tooltip is hidden on startup
        if (TooltipManager._instance != null)
        {
            TooltipManager._instance.HideToolTip();
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (TooltipManager._instance != null && characterBody != null)
        {
            string message = GetCurrentBodyPartInfo();
            TooltipManager._instance.SetAndShowToolTip(message);
            Debug.Log("Tooltip should show: " + message);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (TooltipManager._instance != null)
        {
            TooltipManager._instance.HideToolTip();
        }
    }

    private string GetCurrentBodyPartInfo()
    {
        if (bodyPartIndex >= 0 && bodyPartIndex < characterBody.characterBodyParts.Length)
        {
            SO_BodyPart currentPart = characterBody.characterBodyParts[bodyPartIndex].bodyPart;
            if (currentPart != null)
            {
                if (!string.IsNullOrEmpty(currentPart.bodyPartDescription))
                {
                    return currentPart.bodyPartDescription;
                }
            }
        }
        return ""; // Return empty string if no description
    }
}