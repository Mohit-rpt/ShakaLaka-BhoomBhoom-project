using ShakaLaka.Core;
using UnityEngine;

namespace ShakaLaka.AI
{
    /// <summary>
    /// Where the backend lives on the network. Stored in PlayerPrefs so a developer can point
    /// a phone at their machine without rebuilding; a settings screen arrives in Phase 8.
    ///
    /// The default is the Android emulator's alias for the host machine. On a real device,
    /// set the computer's LAN address, e.g. http://192.168.1.20:8080.
    /// </summary>
    public static class RecognitionSettings
    {
        // The canonical key and default live in Core, shared with the Phase 8 settings screen.
        public const string BaseUrlPreferenceKey = BackendDefaults.PlayerPrefsKey;
        public const string DefaultBaseUrl = BackendDefaults.BaseUrl;

        public static string GetBaseUrl()
        {
            string value = PlayerPrefs.GetString(BaseUrlPreferenceKey, DefaultBaseUrl);
            return string.IsNullOrWhiteSpace(value) ? DefaultBaseUrl : value.Trim();
        }

        public static void SetBaseUrl(string baseUrl)
        {
            if (string.IsNullOrWhiteSpace(baseUrl))
            {
                PlayerPrefs.DeleteKey(BaseUrlPreferenceKey);
            }
            else
            {
                PlayerPrefs.SetString(BaseUrlPreferenceKey, baseUrl.Trim());
            }

            PlayerPrefs.Save();
        }

        public static void ResetBaseUrl()
        {
            PlayerPrefs.DeleteKey(BaseUrlPreferenceKey);
            PlayerPrefs.Save();
        }
    }
}
