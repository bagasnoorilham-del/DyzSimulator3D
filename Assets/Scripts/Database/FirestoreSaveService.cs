using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using WarnetTycoon.Authentication;

namespace WarnetTycoon.Database
{
    /// <summary>Stores an owner-scoped JSON save in Firestore using the signed-in Firebase ID token.</summary>
    public sealed class FirestoreSaveService : MonoBehaviour
    {
        public static FirestoreSaveService Instance { get; private set; }
        public bool IsBusy { get; private set; }
        public string Status { get; private set; } = "Cloud save idle";
        public Action<string> SaveLoaded;
        [Serializable] private sealed class FirestoreString { public string stringValue; }
        [Serializable] private sealed class FirestoreFields { public FirestoreString payload; }
        [Serializable] private sealed class FirestoreDocument { public FirestoreFields fields; }
        [Serializable] private sealed class SaveBody { public string payload; }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        public void Save(string json) { if (!string.IsNullOrEmpty(json)) StartCoroutine(WriteRoutine(json)); }
        public void Load() { StartCoroutine(ReadRoutine()); }

        private string DocumentUrl()
        {
            AuthService auth = AuthService.Instance;
            if (auth == null || !auth.IsSignedIn || auth.Config == null || string.IsNullOrEmpty(auth.Config.ProjectId)) return null;
            return "https://firestore.googleapis.com/v1/projects/" + UnityWebRequest.EscapeURL(auth.Config.ProjectId) + "/databases/(default)/documents/users/" + UnityWebRequest.EscapeURL(auth.UserId) + "/gameSaves/current";
        }

        private IEnumerator WriteRoutine(string json)
        {
            string url = DocumentUrl();
            if (url == null) { Status = "Sign in and configure Firebase before cloud saving."; yield break; }
            IsBusy = true;
            string payload = JsonUtility.ToJson(new SaveBody { payload = json });
            string firestoreJson = JsonUtility.ToJson(new FirestoreDocument { fields = new FirestoreFields { payload = new FirestoreString { stringValue = payload } } });
            using (UnityWebRequest request = new UnityWebRequest(url + "?updateMask.fieldPaths=payload", "PATCH"))
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(firestoreJson));
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("Authorization", "Bearer " + AuthService.Instance.IdToken);
                yield return request.SendWebRequest();
                Status = request.result == UnityWebRequest.Result.Success ? "Cloud save complete" : "Cloud save failed: " + request.responseCode;
            }
            IsBusy = false;
        }

        private IEnumerator ReadRoutine()
        {
            string url = DocumentUrl();
            if (url == null) { Status = "Sign in and configure Firebase before loading cloud save."; yield break; }
            IsBusy = true;
            using (UnityWebRequest request = UnityWebRequest.Get(url))
            {
                request.SetRequestHeader("Authorization", "Bearer " + AuthService.Instance.IdToken);
                yield return request.SendWebRequest();
                if (request.result == UnityWebRequest.Result.Success)
                {
                    FirestoreDocument document = JsonUtility.FromJson<FirestoreDocument>(request.downloadHandler.text);
                    try
                    {
                        SaveBody save = document != null && document.fields != null && document.fields.payload != null
                            ? JsonUtility.FromJson<SaveBody>(document.fields.payload.stringValue) : null;
                        if (save == null || string.IsNullOrEmpty(save.payload)) Status = "No cloud save found.";
                        else { SaveLoaded?.Invoke(save.payload); Status = "Cloud save loaded."; }
                    }
                    catch (Exception) { Status = "Cloud save data could not be decoded."; }
                }
                else Status = request.responseCode == 404 ? "No cloud save found." : "Cloud load failed: " + request.responseCode;
            }
            IsBusy = false;
        }
    }
}
