using UnityEngine;

namespace WarnetTycoon.Authentication
{
    /// <summary>Firebase project identifiers only; never place service-account credentials in the client.</summary>
    [CreateAssetMenu(fileName = "FirebaseProjectConfig", menuName = "Warnet Tycoon/Firebase Project Config")]
    public sealed class FirebaseProjectConfig : ScriptableObject
    {
        [Tooltip("Firebase Web API key. It identifies a project; restrict API usage. Never put service-account keys here.")]
        public string WebApiKey;
        [Tooltip("Firebase project ID, for example warnet-tycoon-prod.")]
        public string ProjectId;
        [Tooltip("HTTPS Cloud Functions base URL, e.g. https://REGION-PROJECT.cloudfunctions.net")]
        public string FunctionsBaseUrl;
    }
}
