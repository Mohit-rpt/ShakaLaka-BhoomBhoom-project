using System;
using System.Globalization;

namespace ShakaLaka.Settings
{
    /// <summary>PlayerPrefs keys for the accessibility options. Kept beside the other settings.</summary>
    public static class AccessibilityKeys
    {
        public const string TextScale = "shakalaka.a11y.text-scale";
        public const string ReduceMotion = "shakalaka.a11y.reduce-motion";
    }

    /// <summary>
    /// The child's (or grown-up's) comfort settings: bigger labels and less movement. Both are
    /// stored like the backend address, so they survive a restart, and both are clamped so a
    /// corrupted preference cannot make the UI unreadable.
    /// </summary>
    public sealed class AccessibilitySettings
    {
        public const float MinimumTextScale = 1f;
        public const float MaximumTextScale = 1.3f;
        public const float LargeTextScale = 1.3f;

        private readonly ISettingsStorage _storage;

        public AccessibilitySettings(ISettingsStorage storage)
        {
            if (storage == null)
            {
                throw new ArgumentNullException(nameof(storage));
            }

            _storage = storage;
        }

        public AccessibilitySettings()
            : this(new PlayerPrefsSettingsStorage())
        {
        }

        public float TextScale
        {
            get
            {
                string raw = _storage.GetString(AccessibilityKeys.TextScale, null);
                float parsed;
                if (string.IsNullOrEmpty(raw) ||
                    !float.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed))
                {
                    return MinimumTextScale;
                }

                return ClampTextScale(parsed);
            }
        }

        public bool ReduceMotion
        {
            get
            {
                return string.Equals(
                    _storage.GetString(AccessibilityKeys.ReduceMotion, null),
                    "1",
                    StringComparison.Ordinal);
            }
        }

        public void SetTextScale(float scale)
        {
            float clamped = ClampTextScale(scale);
            _storage.SetString(
                AccessibilityKeys.TextScale,
                clamped.ToString("0.00", CultureInfo.InvariantCulture));
            _storage.Save();
        }

        public void SetReduceMotion(bool enabled)
        {
            _storage.SetString(AccessibilityKeys.ReduceMotion, enabled ? "1" : "0");
            _storage.Save();
        }

        public void Reset()
        {
            _storage.DeleteKey(AccessibilityKeys.TextScale);
            _storage.DeleteKey(AccessibilityKeys.ReduceMotion);
            _storage.Save();
        }

        public static float ClampTextScale(float value)
        {
            if (float.IsNaN(value) || value < MinimumTextScale)
            {
                return MinimumTextScale;
            }

            return value > MaximumTextScale ? MaximumTextScale : value;
        }
    }
}
