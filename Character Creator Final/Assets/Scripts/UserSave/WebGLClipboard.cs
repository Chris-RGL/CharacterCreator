using System.Runtime.InteropServices;
using UnityEngine;

/// <summary>
/// WebGL-compatible clipboard utility
/// Handles copying text to clipboard in WebGL builds
/// </summary>
public static class WebGLClipboard
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void CopyToClipboard(string text);
#endif

    /// <summary>
    /// Copy text to clipboard - works in both Editor and WebGL
    /// </summary>
    public static void Copy(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            Debug.LogWarning("WebGLClipboard: Attempted to copy empty text");
            return;
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        try
        {
            CopyToClipboard(text);
            Debug.Log($"WebGLClipboard: Copied to clipboard: {text}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"WebGLClipboard: Failed to copy - {e.Message}");
        }
#else
        // Editor and other platforms use GUIUtility
        GUIUtility.systemCopyBuffer = text;
        Debug.Log($"WebGLClipboard (Editor): Copied to clipboard: {text}");
#endif
    }

    /// <summary>
    /// Check if clipboard functionality is available
    /// </summary>
    public static bool IsAvailable()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        return true; // Always available in WebGL builds
#else
        return true; // Always available in Editor
#endif
    }
}