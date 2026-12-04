using UnityEngine;

namespace WarnetTycoon.Authentication
{
    /// <summary>Non-secret Firebase project identifiers. Web API keys identify a project; never put service-account keys here.</summary>
    [CreateAssetMenu(fileName = "FirebaseProjectConfig", menuName = "Warnet Tycoon/Firebase Project Config")]
    public sealed class FirebaseProjectConfig : ScriptableObject
    {
        [Tooltip("Firebase Web API key (project identifier; restrict API usage in Google Cloud). Not a service-account secret.")]
        public string WebApiKey;
        [Tooltip("Firebase project ID, for example warnet-tycoon-prod.")]
        public string ProjectId;
        [Tooltip("Optional HTTPS Cloud Functions base URL, e.g. https://REGION-PROJECT.cloudfunctions.net")]
        public string FunctionsBaseUrl;
    }
}
