// Code written by tutmo (youtube.com/tutmo)
// Modified to cache sprites for runtime use

using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

[CreateAssetMenu(fileName = "New Body Part", menuName = "Body Part")]
public class SO_BodyPart : ScriptableObject
{
    // Body Part Details
    public string bodyPartName;
    public int bodyPartAnimationID;

    [Header("Tooltip Information")]
    [TextArea(2, 4)]
    public string bodyPartDescription = "";

    [Header("Unlockable Settings")] // NEW
    public bool isUnlockable = false; // false = base/default item (unlocked for everyone)
    public string unlockableID; // Unique identifier for this unlockable (e.g., "unlock_body_001")
    public string clubID; // Which club unlocks this (empty if base item or unlocked by default)

    // List Containing All Body Part Animations
    public List<AnimationClip> allBodyPartAnimations = new List<AnimationClip>();

    [Header("Runtime Cache")]
    [SerializeField] private Sprite cachedInventorySprite;

    // Public accessor for the cached sprite
    public Sprite GetInventorySprite()
    {
#if UNITY_EDITOR
        // In editor, extract if not cached
        if (cachedInventorySprite == null && allBodyPartAnimations.Count > 0)
        {
            cachedInventorySprite = ExtractSpriteFromAnimation();
            EditorUtility.SetDirty(this);
        }
#endif

        return cachedInventorySprite;
    }

    /// <summary>
    /// Get the unlock description for this body part
    /// </summary>
    public string GetUnlockDescription()
    {
        if (!isUnlockable)
            return "Default item (Unlocked)";

        if (!string.IsNullOrEmpty(bodyPartDescription))
            return bodyPartDescription;

        return "Complete club activities to unlock";
    }

#if UNITY_EDITOR
    // Extract sprite from first animation clip
    private Sprite ExtractSpriteFromAnimation()
    {
        if (allBodyPartAnimations == null || allBodyPartAnimations.Count == 0)
            return null;

        AnimationClip clip = allBodyPartAnimations[0];
        if (clip == null)
            return null;

        EditorCurveBinding[] bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);

        foreach (EditorCurveBinding binding in bindings)
        {
            if (binding.propertyName == "m_Sprite")
            {
                ObjectReferenceKeyframe[] keyframes = AnimationUtility.GetObjectReferenceCurve(clip, binding);

                if (keyframes.Length > 0 && keyframes[0].value is Sprite sprite)
                {
                    return sprite;
                }
            }
        }

        return null;
    }

    // Add menu item to cache all sprites in project
    [MenuItem("Tools/Cache All Body Part Sprites")]
    private static void CacheAllBodyPartSprites()
    {
        string[] guids = AssetDatabase.FindAssets("t:SO_BodyPart");
        int cached = 0;

        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            SO_BodyPart bodyPart = AssetDatabase.LoadAssetAtPath<SO_BodyPart>(path);

            if (bodyPart != null)
            {
                Sprite sprite = bodyPart.ExtractSpriteFromAnimation();
                if (sprite != null)
                {
                    bodyPart.cachedInventorySprite = sprite;
                    EditorUtility.SetDirty(bodyPart);
                    cached++;
                }
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"Cached sprites for {cached} body parts");
    }
#endif
}