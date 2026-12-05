using System;
using ShakaLaka.Core;
using UnityEngine;

namespace ShakaLaka.Settings
{
    /// <summary>
    /// The tiny key/value surface the settings need. Android PlayerPrefs implements it on the
    /// device; tests supply an in-memory version, so nothing here has to touch real preferences.
    /// </summary>
    public interface ISettingsStorage
    {
        string GetString(string key, string fallback);

        void SetString(string key, string value);

        void DeleteKey(string key);

        void Save();
    }

    /// <summary>PlayerPrefs, the app's existing home for the backend address.</summary>
    public sealed class PlayerPrefsSettingsStorage : ISettingsStorage
    {
        public string GetString(string key, string fallback)
        {
            return PlayerPrefs.GetString(key, fallback);
        }

        public void SetString(string key, string value)
        {
            PlayerPrefs.SetString(key, value);
        }

        public void DeleteKey(string key)
        {
            PlayerPrefs.DeleteKey(key);
        }

        public void Save()
        {
            PlayerPrefs.Save();
        }
    }

    /// <summary>
    /// Reads and writes the app's settings. Only the backend address exists today, stored under
    /// the same PlayerPrefs key recognition already uses, so the two can never disagree.
    /// </summary>
    public sealed class AppSettingsStore
    {
        private readonly ISettingsStorage _storage;

        public AppSettingsStore()
            : this(new PlayerPrefsSettingsStorage())
        {
        }

        public AppSettingsStore(ISettingsStorage storage)
        {
            if (storage == null)
            {
                throw new ArgumentNullException(nameof(storage));
            }

            _storage = storage;
        }

        public string BackendUrl
        {
            get
            {
                string value = _storage.GetString(BackendDefaults.PlayerPrefsKey, BackendDefaults.BaseUrl);
                return string.IsNullOrWhiteSpace(value) ? BackendDefaults.BaseUrl : value.Trim();
            }
        }

        /// <summary>Saves a checked address. Returns false with a child-facing reason otherwise.</summary>
        public bool TrySetBackendUrl(string input, out string error)
        {
            string normalized;
            if (!BackendAddress.TryNormalize(input, out normalized, out error))
            {
                return false;
            }

            _storage.SetString(BackendDefaults.PlayerPrefsKey, normalized);
            _storage.Save();
            error = null;
            return true;
        }

        /// <summary>Removes the saved address, so the default is used again.</summary>
        public void ResetBackendUrl()
        {
            _storage.DeleteKey(BackendDefaults.PlayerPrefsKey);
            _storage.Save();
        }
    }
}
