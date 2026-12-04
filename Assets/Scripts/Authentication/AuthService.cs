using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace WarnetTycoon.Authentication
{
    /// <summary>Firebase Identity Toolkit email/password REST client; role is never accepted at signup.</summary>
    public sealed class AuthService : MonoBehaviour
    {
        public static AuthService Instance { get; private set; }
        public string IdToken { get; private set; }
        public string UserId { get; private set; }
        public string Email { get; private set; }
        public bool IsSignedIn => !string.IsNullOrEmpty(IdToken);
        public bool IsBusy { get; private set; }
        public string Status { get; private set; } = "Sign in or create an account";
        public FirebaseProjectConfig Config { get; private set; }
        private string emailInput = "";
        private string passwordInput = "";
        private bool showRegister;

        [Serializable] private sealed class AuthRequest { public string email; public string password; public bool returnSecureToken = true; }
        [Serializable] private sealed class AuthResponse { public string idToken; public string localId; public string email; public string error; }
        [Serializable] private sealed class ErrorEnvelope { public ErrorDetail error; }
        [Serializable] private sealed class ErrorDetail { public string message; }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            Config = Resources.Load<FirebaseProjectConfig>("FirebaseProjectConfig");
            if (Config == null || string.IsNullOrWhiteSpace(Config.WebApiKey))
                Status = "Firebase config missing. Create Resources/FirebaseProjectConfig asset.";
        }

        public void Register(string email, string password) => StartCoroutine(AuthRequestRoutine("accounts:signUp", email, password));
        public void Login(string email, string password) => StartCoroutine(AuthRequestRoutine("accounts:signInWithPassword", email, password));
        public void Logout()
        {
            IdToken = null; UserId = null; Email = null;
            PlayerPrefs.DeleteKey("warnet.uid");
            Status = "Logged out";
        }

        private IEnumerator AuthRequestRoutine(string method, string email, string password)
        {
            if (IsBusy) yield break;
            if (Config == null || string.IsNullOrWhiteSpace(Config.WebApiKey)) { Status = "Firebase project configuration is required."; yield break; }
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password) || password.Length < 6) { Status = "Enter a valid email and password (minimum 6 characters)."; yield break; }
            IsBusy = true;
            Status = showRegister ? "Creating account…" : "Signing in…";
            string url = "https://identitytoolkit.googleapis.com/v1/" + method + "?key=" + UnityWebRequest.EscapeURL(Config.WebApiKey);
            byte[] body = System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(new AuthRequest { email = email.Trim(), password = password }));
            using (UnityWebRequest request = new UnityWebRequest(url, "POST"))
            {
                request.uploadHandler = new UploadHandlerRaw(body);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                yield return request.SendWebRequest();
                if (request.result == UnityWebRequest.Result.Success)
                {
                    AuthResponse response = JsonUtility.FromJson<AuthResponse>(request.downloadHandler.text);
                    IdToken = response.idToken; UserId = response.localId; Email = response.email;
                    PlayerPrefs.SetString("warnet.uid", UserId);
                    Status = showRegister ? "Account created and signed in." : "Signed in.";
                }
                else Status = ParseError(request.downloadHandler != null ? request.downloadHandler.text : request.error);
            }
            IsBusy = false;
        }

        private static string ParseError(string json)
        {
            try
            {
                ErrorEnvelope parsed = JsonUtility.FromJson<ErrorEnvelope>(json);
                if (parsed != null && parsed.error != null && !string.IsNullOrEmpty(parsed.error.message)) return parsed.error.message;
            }
            catch (Exception) { }
            return "Authentication request failed. Check connection and Firebase configuration.";
        }

        private void OnGUI()
        {
            if (IsSignedIn || IsBusy || Config == null || !string.IsNullOrEmpty(PlayerPrefs.GetString("warnet.uid", ""))) return;
            float w = Mathf.Min(420f, Screen.width - 30f);
            Rect rect = new Rect((Screen.width - w) * 0.5f, (Screen.height - 310f) * 0.5f, w, 310f);
            GUI.Box(rect, showRegister ? "REGISTER" : "LOGIN");
            GUILayout.BeginArea(new Rect(rect.x + 18, rect.y + 35, rect.width - 36, rect.height - 50));
            GUILayout.Label("WARNET TYCOON 3D  •  akun cloud");
            GUILayout.Space(10);
            GUILayout.Label("Email"); emailInput = GUILayout.TextField(emailInput);
            GUILayout.Label("Password"); passwordInput = GUILayout.PasswordField(passwordInput, '●');
            GUILayout.Space(8);
            if (GUILayout.Button(showRegister ? "Buat akun" : "Login", GUILayout.Height(38)))
            {
                if (showRegister) Register(emailInput, passwordInput); else Login(emailInput, passwordInput);
            }
            if (GUILayout.Button(showRegister ? "Sudah punya akun? Login" : "Belum punya akun? Register")) showRegister = !showRegister;
            GUILayout.Label(Status);
            GUILayout.EndArea();
        }
    }
}
