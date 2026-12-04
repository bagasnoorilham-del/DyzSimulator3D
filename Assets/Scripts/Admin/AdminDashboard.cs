using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using WarnetTycoon.Authentication;

namespace WarnetTycoon.Admin
{
    /// <summary>Admin controls are hidden until a trusted callable function validates the ADMIN custom claim.</summary>
    public sealed class AdminDashboard : MonoBehaviour
    {
        public bool IsVerifiedAdmin { get; private set; }
        public bool IsBusy { get; private set; }
        public string Status { get; private set; } = "Admin access not verified";
        private bool panelOpen;
        private string targetUid = "";
        private string amount = "100000";
        private string itemId = "";
        [Serializable] private sealed class VerifyResult { public VerifyData result; }
        [Serializable] private sealed class VerifyData { public bool isAdmin; }
        [Serializable] private sealed class CallableRequest { public object data; }
        [Serializable] private sealed class AdminAction { public string action; public string targetUid; public long amount; public string itemId; }

        private void OnEnable()
        {
            if (AuthService.Instance != null && AuthService.Instance.IsSignedIn) StartCoroutine(VerifyRole());
        }

        public void Verify() { if (!IsBusy) StartCoroutine(VerifyRole()); }

        private IEnumerator VerifyRole()
        {
            AuthService auth = AuthService.Instance;
            if (auth == null || !auth.IsSignedIn || auth.Config == null || string.IsNullOrEmpty(auth.Config.FunctionsBaseUrl))
            { IsVerifiedAdmin = false; Status = "Sign in; configure secure Admin Cloud Functions."; yield break; }
            IsBusy = true;
            yield return CallFunction("verifyAdmin", new AdminAction { action = "verify" }, response =>
            {
                VerifyResult parsed = JsonUtility.FromJson<VerifyResult>(response);
                IsVerifiedAdmin = parsed != null && parsed.result != null && parsed.result.isAdmin;
                Status = IsVerifiedAdmin ? "Server verified ADMIN" : "This account does not have ADMIN role.";
            });
            IsBusy = false;
        }

        private IEnumerator CallFunction(string function, AdminAction data, Action<string> onSuccess)
        {
            AuthService auth = AuthService.Instance;
            string url = auth.Config.FunctionsBaseUrl.TrimEnd('/') + "/" + function;
            byte[] body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(new CallableRequest { data = data }));
            using (UnityWebRequest request = new UnityWebRequest(url, "POST"))
            {
                request.uploadHandler = new UploadHandlerRaw(body);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("Authorization", "Bearer " + auth.IdToken);
                yield return request.SendWebRequest();
                if (request.result == UnityWebRequest.Result.Success) onSuccess?.Invoke(request.downloadHandler.text);
                else { IsVerifiedAdmin = false; Status = "Server rejected admin request (" + request.responseCode + ")."; }
            }
        }

        private void RunAdminAction(string function, string action, bool needsTarget = false)
        {
            if (!IsVerifiedAdmin || IsBusy || (needsTarget && string.IsNullOrWhiteSpace(targetUid))) return;
            StartCoroutine(AdminActionRoutine(function, new AdminAction { action = action, targetUid = targetUid, itemId = itemId, amount = ParseAmount() }));
        }

        private long ParseAmount() => long.TryParse(amount, out long value) ? value : 0;

        private IEnumerator AdminActionRoutine(string function, AdminAction data)
        {
            IsBusy = true;
            yield return CallFunction(function, data, response => Status = "Admin action accepted by server.");
            IsBusy = false;
        }

        private void OnGUI()
        {
            AuthService auth = AuthService.Instance;
            if (auth == null || !auth.IsSignedIn) return;
            GUI.skin.button.fontSize = Mathf.Max(14, Screen.height / 60);
            if (!IsVerifiedAdmin)
            {
                if (GUILayout.Button("Verify ADMIN (server)", GUILayout.Width(220), GUILayout.Height(42))) Verify();
                if (!string.IsNullOrEmpty(Status)) GUI.Label(new Rect(18, 165, 500, 35), Status);
                return;
            }
            if (GUILayout.Button(panelOpen ? "Tutup Admin" : "ADMIN PANEL", GUILayout.Width(220), GUILayout.Height(42))) panelOpen = !panelOpen;
            if (!panelOpen) return;
            Rect panel = new Rect(18, 205, Mathf.Min(440, Screen.width - 36), Mathf.Min(560, Screen.height - 220));
            GUI.Box(panel, "ADMIN DASHBOARD — SERVER AUTHORIZED");
            GUILayout.BeginArea(new Rect(panel.x + 12, panel.y + 32, panel.width - 24, panel.height - 42));
            GUILayout.Label("Target UID pemain"); targetUid = GUILayout.TextField(targetUid);
            GUILayout.Label("Jumlah uang / waktu game"); amount = GUILayout.TextField(amount);
            GUILayout.Label("Item ID"); itemId = GUILayout.TextField(itemId);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Tambah uang")) RunAdminAction("adminAddMoney", "addMoney", true);
            if (GUILayout.Button("Kurangi uang")) RunAdminAction("adminRemoveMoney", "removeMoney", true);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Unlimited on")) RunAdminAction("adminSetUnlimitedMoney", "enableUnlimited", true);
            if (GUILayout.Button("Unlimited off")) RunAdminAction("adminSetUnlimitedMoney", "disableUnlimited", true);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Unlock item")) RunAdminAction("adminUnlockItem", "unlock", true);
            if (GUILayout.Button("Max level")) RunAdminAction("adminMaxLevel", "maxLevel", true);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Spawn NPC")) RunAdminAction("adminSpawnNpc", "spawnNpc");
            if (GUILayout.Button("Set game time")) RunAdminAction("adminSetGameTime", "setTime");
            if (GUILayout.Button("Set customer count")) RunAdminAction("adminSetCustomerCount", "setCustomerCount");
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Unlock rooms")) RunAdminAction("adminUnlockRooms", "unlockRooms", true);
            if (GUILayout.Button("Set item price")) RunAdminAction("adminSetItemPrice", "setPrice");
            if (GUILayout.Button("Reset target progress")) RunAdminAction("adminResetPlayer", "resetProgress", true);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Disable account")) RunAdminAction("adminSetAccountDisabled", "disableAccount", true);
            if (GUILayout.Button("Enable account")) RunAdminAction("adminSetAccountDisabled", "enableAccount", true);
            GUILayout.EndHorizontal();
            if (GUILayout.Button("List accounts / statistics")) RunAdminAction("adminListPlayers", "listPlayers");
            if (GUILayout.Button("Read audit log")) RunAdminAction("adminAuditLog", "readAuditLog");
            GUILayout.Label(Status);
            GUILayout.EndArea();
        }
    }
}
