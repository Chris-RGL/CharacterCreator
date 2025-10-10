using UnityEngine;
using UnityEngine.UI;

public class LoginController : MonoBehaviour
{
    [Header("Login Panel References")]
    [SerializeField] private InputField loginEmailInput;
    [SerializeField] private InputField loginPasswordInput;
    [SerializeField] private Button loginButton;
    [SerializeField] private Button createAccountButton;

    [Header("Registration Panel References")]
    [SerializeField] private InputField registerEmailInput;
    [SerializeField] private InputField registerPasswordInput;
    [SerializeField] private InputField registerConfirmPasswordInput;
    [SerializeField] private Button registerButton;
    [SerializeField] private Button alreadyHaveAccountButton;

    private void Start()
    {
        SetupButtonListeners();
    }

    private void SetupButtonListeners()
    {
        // Login panel buttons
        if (loginButton != null)
            loginButton.onClick.AddListener(OnLoginButtonClicked);

        if (createAccountButton != null)
            createAccountButton.onClick.AddListener(OnCreateAccountButtonClicked);

        // Registration panel buttons
        if (registerButton != null)
            registerButton.onClick.AddListener(OnRegisterButtonClicked);

        if (alreadyHaveAccountButton != null)
            alreadyHaveAccountButton.onClick.AddListener(OnAlreadyHaveAccountClicked);
    }

    // === LOGIN PANEL METHODS ===

    private void OnLoginButtonClicked()
    {
        string email = loginEmailInput.text.Trim();
        string password = loginPasswordInput.text;

        if (!ValidateLoginInputs(email, password))
            return;

        if (FirebaseAuthManager.Instance != null)
        {
            FirebaseAuthManager.Instance.SignIn(email, password);
        }
        else
        {
            ShowError("Authentication system not available");
        }
    }

    private bool ValidateLoginInputs(string email, string password)
    {
        if (string.IsNullOrEmpty(email))
        {
            ShowError("Please enter your email");
            return false;
        }

        if (string.IsNullOrEmpty(password))
        {
            ShowError("Please enter your password");
            return false;
        }

        if (!IsValidEmail(email))
        {
            ShowError("Please enter a valid email address");
            return false;
        }

        return true;
    }

    private void OnCreateAccountButtonClicked()
    {
        if (UIManager.Instance != null)
        {
            UIManager.Instance.OpenRegistrationPanel();
            ClearAllInputs();
        }
    }

    // === REGISTRATION PANEL METHODS ===

    private void OnRegisterButtonClicked()
    {
        string email = registerEmailInput.text.Trim();
        string password = registerPasswordInput.text;
        string confirmPassword = registerConfirmPasswordInput.text;

        if (!ValidateRegistrationInputs(email, password, confirmPassword))
            return;

        if (FirebaseAuthManager.Instance != null)
        {
            FirebaseAuthManager.Instance.CreateAccount(email, password);
        }
        else
        {
            ShowError("Authentication system not available");
        }
    }

    private bool ValidateRegistrationInputs(string email, string password, string confirmPassword)
    {
        if (string.IsNullOrEmpty(email))
        {
            ShowError("Please enter an email address");
            return false;
        }

        if (!IsValidEmail(email))
        {
            ShowError("Please enter a valid email address");
            return false;
        }

        if (string.IsNullOrEmpty(password))
        {
            ShowError("Please enter a password");
            return false;
        }

        if (password.Length < 6)
        {
            ShowError("Password must be at least 6 characters");
            return false;
        }

        if (password != confirmPassword)
        {
            ShowError("Passwords do not match");
            return false;
        }

        return true;
    }

    private void OnAlreadyHaveAccountClicked()
    {
        if (UIManager.Instance != null)
        {
            UIManager.Instance.OpenLoginPanel();
            ClearAllInputs();
        }
    }

    // === UTILITY METHODS ===

    private bool IsValidEmail(string email)
    {
        if (string.IsNullOrEmpty(email))
            return false;

        // Basic email validation
        return email.Contains("@") && email.Contains(".");
    }

    private void ClearAllInputs()
    {
        if (loginEmailInput != null) loginEmailInput.text = "";
        if (loginPasswordInput != null) loginPasswordInput.text = "";
        if (registerEmailInput != null) registerEmailInput.text = "";
        if (registerPasswordInput != null) registerPasswordInput.text = "";
        if (registerConfirmPasswordInput != null) registerConfirmPasswordInput.text = "";
    }

    private void ShowError(string message)
    {
        Debug.LogWarning(message);

        if (LogManager.Instance != null)
        {
            LogManager.Instance.ShowWarningText(message);
        }
    }
}