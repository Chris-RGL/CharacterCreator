using UnityEngine;

public class FirebaseAuthManager : MonoBehaviour
{
    public static FirebaseAuthManager Instance { get; private set; }

    [Header("Auth Status")]
    public bool isSignedIn = false;
    public string currentUserEmail = "";
    public string currentUserData = "";

    [Header("Debug")]
    public bool showDebugLogs = true;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            SetupAuthListener();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void SetupAuthListener()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        FirebaseBridge.OnAuthStateChanged(
            gameObject.name,
            "OnUserSignedIn",
            "OnUserSignedOut"
        );
        if (showDebugLogs) Debug.Log("Firebase Auth listener setup complete");
#else
        if (showDebugLogs) Debug.LogWarning("Firebase only works in WebGL builds");
#endif
    }

    // === PUBLIC METHODS TO CALL FROM YOUR CODE ===

    public void SignInAnonymously()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        FirebaseBridge.SignInAnonymously(
            gameObject.name,
            "OnSignInSuccess",
            "OnSignInFailed"
        );
        if (showDebugLogs) Debug.Log("Attempting anonymous sign in...");
#else
        if (showDebugLogs) Debug.LogWarning("SignInAnonymously only works in WebGL build");
#endif
    }

    public void CreateAccount(string email, string password)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        FirebaseBridge.CreateUserWithEmailAndPassword(
            email,
            password,
            gameObject.name,
            "OnSignUpSuccess",
            "OnSignUpFailed"
        );
        if (showDebugLogs) Debug.Log($"Attempting to create account for: {email}");
#else
        if (showDebugLogs) Debug.LogWarning("CreateAccount only works in WebGL build");
#endif
    }

    public void SignIn(string email, string password)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        FirebaseBridge.SignInWithEmailAndPassword(
            email,
            password,
            gameObject.name,
            "OnSignInSuccess",
            "OnSignInFailed"
        );
        if (showDebugLogs) Debug.Log($"Attempting to sign in: {email}");
#else
        if (showDebugLogs) Debug.LogWarning("SignIn only works in WebGL build");
#endif
    }

    public void SignInWithGoogle()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        FirebaseBridge.SignInWithGoogle(
            gameObject.name,
            "OnSignInSuccess",
            "OnSignInFailed"
        );
        if (showDebugLogs) Debug.Log("Attempting Google sign in...");
#else
        if (showDebugLogs) Debug.LogWarning("SignInWithGoogle only works in WebGL build");
#endif
    }

    public void SignInWithFacebook()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        FirebaseBridge.SignInWithFacebook(
            gameObject.name,
            "OnSignInSuccess",
            "OnSignInFailed"
        );
        if (showDebugLogs) Debug.Log("Attempting Facebook sign in...");
#else
        if (showDebugLogs) Debug.LogWarning("SignInWithFacebook only works in WebGL build");
#endif
    }

    // === CALLBACKS FROM JAVASCRIPT (DO NOT CALL DIRECTLY) ===

    void OnSignInSuccess(string result)
    {
        if (showDebugLogs) Debug.Log($"Sign in success: {result}");

        // Extract email from result string
        if (result.Contains("Success: signed in for "))
        {
            currentUserEmail = result.Replace("Success: signed in for ", "");
        }
        else if (result.Contains("Success: signed up for "))
        {
            currentUserEmail = result.Replace("Success: signed up for ", "");
        }

        // Add your custom logic here (load user data, change scenes, etc.)
    }

    void OnSignInFailed(string error)
    {
        Debug.LogError($"Sign in failed: {error}");

        // Parse error for user-friendly messages
        if (error.Contains("auth/wrong-password"))
        {
            Debug.LogError("Incorrect password");
        }
        else if (error.Contains("auth/user-not-found"))
        {
            Debug.LogError("User not found");
        }
        else if (error.Contains("auth/invalid-email"))
        {
            Debug.LogError("Invalid email format");
        }
        else if (error.Contains("auth/invalid-credential"))
        {
            Debug.LogError("Invalid credentials");
        }

        // Add your custom error handling here
    }

    void OnSignUpSuccess(string result)
    {
        if (showDebugLogs) Debug.Log($"Sign up success: {result}");

        if (result.Contains("Success: signed up for "))
        {
            currentUserEmail = result.Replace("Success: signed up for ", "");
        }

        // Add your custom logic here
    }

    void OnSignUpFailed(string error)
    {
        Debug.LogError($"Sign up failed: {error}");

        // Parse error for user-friendly messages
        if (error.Contains("auth/email-already-in-use"))
        {
            Debug.LogError("Email already in use");
        }
        else if (error.Contains("auth/weak-password"))
        {
            Debug.LogError("Password is too weak (minimum 6 characters)");
        }
        else if (error.Contains("auth/invalid-email"))
        {
            Debug.LogError("Invalid email format");
        }

        // Add your custom error handling here
    }

    void OnUserSignedIn(string userData)
    {
        isSignedIn = true;
        currentUserData = userData;
        if (showDebugLogs) Debug.Log($"User signed in: {userData}");

        // Parse the JSON userData if needed
        // You can use Unity's JsonUtility or a JSON library here

        // Add your custom logic here (show main menu, load player data, etc.)
    }

    void OnUserSignedOut(string message)
    {
        isSignedIn = false;
        currentUserEmail = "";
        currentUserData = "";
        if (showDebugLogs) Debug.Log($"User signed out: {message}");

        // Add your custom logic here (return to login screen, etc.)
    }
}